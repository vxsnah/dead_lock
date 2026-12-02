using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// ИИ маньяка: патруль -> заметил игрока -> погоня -> потерял -> поиск -> патруль.
/// Двери открывает через готовый скрипт Door (Door.Open).
/// Вешается на корневой объект маньяка вместе с NavMeshAgent.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class ManiacAI : MonoBehaviour
{
    public enum State { Patrol, Chase, Search }
    public enum WanderMode { AroundStart, AroundSelf, NearPlayer }

    [Header("Цель")]
    [Tooltip("Если пусто — ищется объект с тегом Player")]
    public Transform player;
    [Tooltip("Точка глаз (необязательно). Иначе — 1.6 м над корнем")]
    public Transform eyes;

    [Header("Скорость")]
    public float walkSpeed = 1.8f;
    public float runSpeed = 4.5f;

    [Header("Обнаружение")]
    public float sightRange = 18f;
    [Range(10f, 360f)] public float fieldOfView = 120f;
    [Tooltip("В этом радиусе маньяк «слышит» игрока даже за спиной")]
    public float hearRange = 4f;
    [Tooltip("Слои, которые перекрывают обзор (стены, закрытые двери)")]
    public LayerMask sightMask = ~0;
    [Tooltip("Сколько секунд продолжать погоню после потери из виду")]
    public float loseSightTime = 1.5f;
    public float searchTime = 6f;

    [Header("Поимка")]
    public float catchDistance = 1.3f;
    public UnityEvent onCatchPlayer;

    [Header("Звук скримера")]
    [SerializeField, InspectorName("Аудиоклип")] private AudioClip jumpscareClip;
    [SerializeField, Range(0f, 1f), InspectorName("Громкость")] private float jumpscareVolume = 0.8f;

    [Header("Звуки экрана проигрыша")]
    [Tooltip("Клипы играют по очереди, затем список повторяется.")]
    [SerializeField, InspectorName("Фоновые звуки")] private AudioClip[] defeatClips;
    [SerializeField, Range(0f, 1f), InspectorName("Громкость фона")] private float defeatVolume = 0.45f;

    [Header("Патруль")]
    [Tooltip("Если пусто — маньяк бродит случайно вокруг стартовой точки")]
    public Transform[] patrolPoints;
    [Tooltip("Где бродить, если нет точек патруля:\n" +
             "AroundStart — вокруг места спавна\n" +
             "AroundSelf — вокруг того места, где он сейчас (не возвращается на спавн)\n" +
             "NearPlayer — вокруг игрока (ищет тебя по всей карте)")]
    public WanderMode wanderMode = WanderMode.NearPlayer;
    public float wanderRadius = 12f;
    public float patrolWaitTime = 2f;

    [Header("Двери")]
    public bool openDoors = true;
    [Tooltip("Ломать запертые двери (Door.Open(force: true))")]
    public bool breakLockedDoors = true;
    public float doorCheckRadius = 1.2f;
    [Tooltip("Сколько секунд стоять, пока дверь открывается")]
    public float doorOpenWait = 0.6f;
    public LayerMask doorMask = ~0;

    public State CurrentState { get; private set; } = State.Patrol;
    public NavMeshAgent Agent { get; private set; }

    private Vector3 lastKnownPos;
    private Vector3 startPos;
    private float lostTimer, stateTimer, doorTimer;
    private int patrolIndex;
    private bool waiting, caught;
    private readonly Collider[] doorBuffer = new Collider[32];

    private void Awake()
    {
        Agent = GetComponent<NavMeshAgent>();
        startPos = transform.position;
        if (player == null)
        {
            // Several map props are tagged Player; select the controller,
            // not an arbitrary tagged object such as a door.
#if UNITY_2023_1_OR_NEWER
            var controllers = FindObjectsByType<CharacterController>(FindObjectsSortMode.None);
#else
            var controllers = FindObjectsOfType<CharacterController>();
#endif
            foreach (var controller in controllers)
                if (controller.CompareTag("Player")) { player = controller.transform; break; }
        }
    }

    private void Start()
    {
        if (Agent.isOnNavMesh) GoToNextPatrolPoint();
    }

    private void Update()
    {
        // Navigation may be unavailable until a suitably bounded mesh is built.
        if (caught || !Agent.isOnNavMesh) return;

        bool seen = player != null && CanSeePlayer();

        SearchLook = 0f;
        switch (CurrentState)
        {
            case State.Patrol: UpdatePatrol(seen); break;
            case State.Chase:  UpdateChase(seen);  break;
            case State.Search: UpdateSearch(seen); break;
        }

        float targetChase = CurrentState == State.Chase ? 1f : 0f;
        chaseProgress = Mathf.MoveTowards(chaseProgress, targetChase, Time.deltaTime / 0.65f);
        if (CurrentState == State.Chase)
            Agent.speed = Mathf.Lerp(walkSpeed, runSpeed, ChaseWeight);

        if (openDoors) HandleDoors();

        if (player != null && CurrentState == State.Chase &&
            Vector3.Distance(transform.position, player.position) <= catchDistance)
        {
            caught = true;
            Agent.isStopped = true;
            Agent.velocity = Vector3.zero;
            var movement = player.GetComponent<PlayerMovement>();
            if (movement != null) movement.enabled = false;

            if (jumpscareClip != null)
            {
                var sound = gameObject.AddComponent<AudioSource>();
                sound.playOnAwake = false;
                sound.spatialBlend = 0f;
                sound.volume = jumpscareVolume;
                sound.clip = jumpscareClip;
                sound.PlayDelayed(0.10f); // Рывок начинается через 0,10 с после поимки.
            }

            var pose = GetComponent<ManiacRunAnimator>();
            var view = player.GetComponentInChildren<Camera>();
            if (pose != null && pose.isActiveAndEnabled && view != null)
                pose.BeginCatch(view, FinishCatch);
            else
                FinishCatch();
        }
    }

    // ───────────── Состояния ─────────────

    private bool showCaughtScreen;
    private Font defeatFont;
    private GUIStyle defeatTitle;
    private GUIStyle retryStyle;

    private void FinishCatch()
    {
        onCatchPlayer?.Invoke();
        if (onCatchPlayer != null && onCatchPlayer.GetPersistentEventCount() > 0) return;
        showCaughtScreen = true;
        var view = player != null ? player.GetComponentInChildren<Camera>() : null;
        if (view != null)
        {
            view.cullingMask = 0;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Color.black;
        }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        defeatFont = Font.CreateDynamicFontFromOSFont(new[] { "Impact", "Arial Black", "Arial" }, 80);
        if (defeatClips != null && Array.Exists(defeatClips, clip => clip != null))
            StartCoroutine(PlayDefeatAmbience());
    }

    private System.Collections.IEnumerator PlayDefeatAmbience()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = defeatVolume;
        while (showCaughtScreen)
        {
            foreach (var clip in defeatClips)
            {
                if (clip == null) continue;
                source.clip = clip;
                source.Play();
                do { yield return null; } while (source.isPlaying && showCaughtScreen);
                if (!showCaughtScreen) yield break;
            }
            yield return null;
        }
    }

    private void OnGUI()
    {
        if (!showCaughtScreen) return;
        GUI.depth = -100;
        float width = Screen.width;
        float height = Screen.height;
        Color previousColor = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, width, height), Texture2D.whiteTexture, ScaleMode.StretchToFill, false);
        GUI.color = previousColor;
        if (defeatTitle == null)
        {
            defeatTitle = new GUIStyle(GUI.skin.label) {
                font = defeatFont, alignment = TextAnchor.MiddleCenter, padding = new RectOffset()
            };
            retryStyle = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter };
        }

        int size = Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(height * 0.13f, width * 0.105f)));
        defeatTitle.fontSize = size;
        var titleRect = new Rect(0, (height - size * 2f) * 0.5f, width, size * 2f);
        const string message = "ОН НАШЕЛ ТЕБЯ";
        var shadow = titleRect;
        shadow.position += new Vector2(size * 0.026f, size * 0.035f);
        defeatTitle.normal.textColor = new Color32(84, 12, 17, 255);
        GUI.Label(shadow, message, defeatTitle);
        defeatTitle.normal.textColor = new Color32(221, 213, 203, 255);
        GUI.Label(titleRect, message, defeatTitle);

        float buttonHeight = Mathf.Clamp(height * 0.06f, 30f, 72f);
        float buttonWidth = Mathf.Min(width * 0.9f, buttonHeight * 5.2f);
        retryStyle.fontSize = Mathf.RoundToInt(buttonHeight * 0.39f);
        var button = new Rect((width - buttonWidth) * 0.5f, height * 0.80f - buttonHeight * 0.5f,
                              buttonWidth, buttonHeight);
        if (GUI.Button(button, "Попробовать снова", retryStyle))
        {
            showCaughtScreen = false;
            Cursor.visible = false;
            UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.path);
        }
    }

    private void UpdatePatrol(bool seen)
    {
        if (seen) { StartChase(); return; }

        Agent.speed = walkSpeed;
        if (!HasReachedDestination()) return;

        if (!waiting) { waiting = true; stateTimer = patrolWaitTime; }
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f) { waiting = false; GoToNextPatrolPoint(); }
    }

    private void StartChase()
    {
        CurrentState = State.Chase;
        lostTimer = 0f;
        lastKnownPos = player.position;
        waiting = false;
        Agent.isStopped = doorTimer > 0f;

    }

    private float chaseProgress;
    public float ChaseWeight => Mathf.SmoothStep(0f, 1f, chaseProgress);

    private void UpdateChase(bool seen)
    {


        if (seen)
        {
            lostTimer = 0f;
            lastKnownPos = player.position;
        }
        else
        {
            lostTimer += Time.deltaTime;
            if (lostTimer >= loseSightTime)
            {
                CurrentState = State.Search;
                waiting = false;
                Agent.speed = walkSpeed + (runSpeed - walkSpeed) * 0.5f;
                SetDestinationSafe(lastKnownPos);
                return;
            }
        }
        if (doorTimer <= 0f) SetDestinationSafe(seen ? player.position : lastKnownPos);
    }

    public float SearchLook { get; private set; }

    private static float ScanYaw(float time)
    {
        float t = Mathf.Repeat(Mathf.Max(0f, time), 5.2f);
        return 58f * Mathf.SmoothStep(0f, 1f, t / 0.95f)
             - 123f * Mathf.SmoothStep(0f, 1f, (t - 1.65f) / 1.55f)
             + 65f * Mathf.SmoothStep(0f, 1f, (t - 4.1f) / 1.1f);
    }

    private void UpdateSearch(bool seen)
    {
        if (seen) { StartChase(); return; }

        if (!HasReachedDestination()) return;

        // Пришли на место — осматриваемся
        if (!waiting) { waiting = true; stateTimer = searchTime; }
        stateTimer -= Time.deltaTime;
        float elapsed = searchTime - stateTimer;
        float bodyYaw = ScanYaw(elapsed - 0.30f);
        float previousYaw = ScanYaw(elapsed - Time.deltaTime - 0.30f);
        transform.Rotate(0f, bodyYaw - previousYaw, 0f);
        SearchLook = Mathf.Clamp(ScanYaw(elapsed) - bodyYaw, -38f, 38f);

        if (stateTimer <= 0f)
        {
            waiting = false;
            CurrentState = State.Patrol;
            GoToNextPatrolPoint();
        }
    }

    private void GoToNextPatrolPoint()
    {
        Agent.isStopped = false;
        Agent.speed = walkSpeed;

        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
            SetDestinationSafe(patrolPoints[patrolIndex].position);
        }
        else
        {
            Vector3 center = startPos;
            if (wanderMode == WanderMode.AroundSelf) center = transform.position;
            else if (wanderMode == WanderMode.NearPlayer && player != null) center = player.position;

            Vector3 random = center + UnityEngine.Random.insideUnitSphere * wanderRadius;
            if (NavMesh.SamplePosition(random, out NavMeshHit hit, wanderRadius, AgentFilter()))
                SetDestinationSafe(hit.position);
        }
    }

    private void SetDestinationSafe(Vector3 pos)
    {
        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 3f, AgentFilter()))
            Agent.SetDestination(hit.position);
        else
            Agent.ResetPath();
    }

    private NavMeshQueryFilter AgentFilter()
    {
        return new NavMeshQueryFilter { agentTypeID = Agent.agentTypeID, areaMask = Agent.areaMask };
    }

    private bool HasReachedDestination()
    {
        if (Agent.pathPending) return false;
        if (!Agent.hasPath) return true;
        if (Agent.pathStatus != NavMeshPathStatus.PathComplete) return true;
        return Agent.remainingDistance <= Agent.stoppingDistance + 0.3f;
    }

    // ───────────── Зрение ─────────────

    private bool CanSeePlayer()
    {
        Vector3 eye = eyes != null ? eyes.position : transform.position + Vector3.up * 1.6f;
        Vector3 target = player.position + Vector3.up * 1.2f;
        Vector3 dir = target - eye;
        float dist = dir.magnitude;

        if (dist > sightRange) return false;

        bool heard = dist <= hearRange;
        if (!heard)
        {
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (Vector3.Angle(transform.forward, flat) > fieldOfView * 0.5f) return false;
        }

        // Первое препятствие на пути луча (кроме самого маньяка)
        RaycastHit[] hits = Physics.RaycastAll(eye, dir.normalized, dist, sightMask,
                                               QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var h in hits)
        {
            if (h.transform.IsChildOf(transform)) continue;
            return h.transform == player || h.transform.IsChildOf(player);
        }
        return true;
    }

    // ───────────── Двери ─────────────

    private void HandleDoors()
    {
        if (doorTimer > 0f)
        {
            doorTimer -= Time.deltaTime;
            if (doorTimer <= 0f) Agent.isStopped = false;
            return;
        }

        Vector3 dir = Agent.desiredVelocity;
        dir.y = 0f;

        // Агент стоит (нет пути/упёрся в проём) — смотрим на двери перед собой
        bool stuck = dir.sqrMagnitude < 0.01f;
        if (stuck)
        {
            bool wantsToMove = Agent.pathPending || Agent.pathStatus != NavMeshPathStatus.PathComplete
                               || Agent.remainingDistance > Agent.stoppingDistance + 0.5f;
            if (!wantsToMove) return;
            dir = transform.forward;
            dir.y = 0f;
        }
        dir.Normalize();

        Vector3 origin = transform.position + Vector3.up;
        Vector3 center = origin + dir * 0.8f;
        int count = Physics.OverlapSphereNonAlloc(center, doorCheckRadius, doorBuffer,
                                                  doorMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Door door = doorBuffer[i].GetComponentInParent<Door>();
            if (door == null || door.IsOpen) continue;
            if (door.isLocked && !breakLockedDoors) continue;

            // Дверь должна быть впереди, а не сбоку/сзади
            Collider collider = doorBuffer[i];
            // Unity cannot compute Collider.ClosestPoint for concave mesh colliders.
            Vector3 nearest = collider is MeshCollider mesh && !mesh.convex
                ? collider.bounds.ClosestPoint(origin)
                : collider.ClosestPoint(origin);
            Vector3 to = nearest - origin;
            to.y = 0f;
            float minDot = stuck ? -0.2f : 0.2f;
            if (to.sqrMagnitude > 0.0001f && Vector3.Dot(to.normalized, dir) < minDot) continue;

            Debug.Log($"[ManiacAI] Открываю дверь: {door.name}", door);
            door.Open(breakLockedDoors);
            doorTimer = Mathf.Max(0f, doorOpenWait);
            Agent.isStopped = doorTimer > 0f;
            return;
        }
    }
}
