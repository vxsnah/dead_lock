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

        switch (CurrentState)
        {
            case State.Patrol: UpdatePatrol(seen); break;
            case State.Chase:  UpdateChase(seen);  break;
            case State.Search: UpdateSearch(seen); break;
        }

        if (openDoors) HandleDoors();

        if (player != null && CurrentState == State.Chase &&
            Vector3.Distance(transform.position, player.position) <= catchDistance)
        {
            caught = true;
            Agent.isStopped = true;
            Agent.velocity = Vector3.zero;
            onCatchPlayer?.Invoke();
        }
    }

    // ───────────── Состояния ─────────────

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
        Agent.speed = runSpeed;
    }

    private void UpdateChase(bool seen)
    {
        Agent.speed = runSpeed;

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

    private void UpdateSearch(bool seen)
    {
        if (seen) { StartChase(); return; }

        if (!HasReachedDestination()) return;

        // Пришли на место — осматриваемся
        if (!waiting) { waiting = true; stateTimer = searchTime; }
        stateTimer -= Time.deltaTime;
        transform.Rotate(0f, 70f * Time.deltaTime, 0f);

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
