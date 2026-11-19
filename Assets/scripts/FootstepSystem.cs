using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(AudioSource))]
public class FootstepSystem : MonoBehaviour
{
    [Header("Звуки")]
    public AudioClip[] footstepClips;

    [Header("Режим")]
    [Tooltip("Включи, если звук это длинная запись ходьбы (много шагов в одном файле)")]
    public bool loopMode = false;

    [Header("Режим шагов: интервал (сек)")]
    public float walkInterval = 0.5f;
    public float runInterval = 0.25f;
    [Tooltip("Обрезать звук шага через столько секунд (0 = не обрезать)")]
    public float maxStepDuration = 0.4f;

    [Header("Режим петли: скорость воспроизведения")]
    public float walkPitch = 1f;
    public float runPitch = 1.5f;

    [Header("Определение бега")]
    [Tooltip("Считать бегом, пока зажат Shift")]
    public bool runWithShift = true;
    [Tooltip("Или когда скорость выше этого значения (0 = не использовать)")]
    public float runSpeedThreshold = 0f;
    public float minSpeed = 0.5f;

    [Header("Звук")]
    [Range(0f, 1f)] public float volume = 0.6f;
    public Vector2 pitchRange = new Vector2(0.95f, 1.05f);
    [Tooltip("Во сколько раз выше тон шага при беге")]
    public float runPitchMultiplier = 1.2f;

    [Header("Проверка земли")]
    public float groundCheckDistance = 1.5f;
    public LayerMask groundMask = ~0;

    [Header("Отладка")]
    [Tooltip("Показывать скорость и режим в углу экрана")]
    public bool showOnScreen = true;

    AudioSource source;
    float timer;
    float stopAt = -1f;
    int lastIndex = -1;
    Vector3 lastPos;
    float speed;
    bool running;
    bool moving;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = volume;
        lastPos = transform.position;
    }

    void Update()
    {
        // Скорость по смещению позиции
        Vector3 delta = transform.position - lastPos;
        lastPos = transform.position;
        delta.y = 0f;
        speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);

        bool grounded = Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down,
                                        groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore);
        moving = grounded && speed >= minSpeed && footstepClips.Length > 0;

        // Бег: Shift (новая Input System) или порог скорости
        bool shift = runWithShift && Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
        bool fast = runSpeedThreshold > 0f && speed >= runSpeedThreshold;
        running = shift || fast;

        // Обрезка длинного звука шага
        if (stopAt > 0f && Time.time >= stopAt)
        {
            source.Stop();
            stopAt = -1f;
        }

        if (!moving)
        {
            if (source.isPlaying) source.Stop();
            stopAt = -1f;
            timer = 0f;
            return;
        }

        if (loopMode) UpdateLoop();
        else UpdateSteps();
    }

    void UpdateLoop()
    {
        if (!source.isPlaying || !source.loop)
        {
            source.clip = footstepClips[Random.Range(0, footstepClips.Length)];
            source.loop = true;
            source.volume = volume;
            source.Play();
        }
        source.pitch = running ? runPitch : walkPitch;
    }

    void UpdateSteps()
    {
        source.loop = false;
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        int index = Random.Range(0, footstepClips.Length);
        if (footstepClips.Length > 1 && index == lastIndex)
            index = (index + 1) % footstepClips.Length;
        lastIndex = index;

        source.Stop();
        source.clip = footstepClips[index];
        source.volume = running ? Mathf.Min(1f, volume * 1.2f) : volume;
        source.pitch = Random.Range(pitchRange.x, pitchRange.y) * (running ? runPitchMultiplier : 1f);
        source.Play();

        if (maxStepDuration > 0f) stopAt = Time.time + maxStepDuration;
        timer = running ? runInterval : walkInterval;
    }

  
}