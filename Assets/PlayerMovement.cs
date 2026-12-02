using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Движение")]
    public float speed = 5f;
    public float sprintSpeed = 8f;
    public float crouchSpeed = 2.5f;
    public float acceleration = 12f;       // плавный разгон/торможение
    public float gravity = -20f;
    public float jumpHeight = 1.2f;

    [Header("Приседание")]
    public float crouchHeight = 1.2f;      // минимум 2 * radius
    public float crouchSmoothTime = 0.12f; // больше = медленнее и мягче
    public bool toggleCrouch = false;      // true = по нажатию, false = пока зажата клавиша

    [Header("Покачивание камеры")]
    public bool enableHeadBob = true;
    public float walkBobFrequency = 1.6f;   // шагов-циклов в секунду при ходьбе
    public float sprintBobFrequency = 2.3f; // при беге чуть чаще
    public float crouchBobFrequency = 1.1f;
    public float walkBobAmplitude = 0.035f; // размах вверх-вниз (метры)
    public float sprintBobAmplitude = 0.055f;
    public float crouchBobAmplitude = 0.02f;
    public float bobSideFactor = 0.6f;      // качание вбок относительно вертикального
    public float bobTilt = 0.4f;            // лёгкий наклон камеры (градусы)
    public float bobBlendSpeed = 6f;        // как быстро покачивание появляется/затихает

    [Header("Камера")]
    public float mouseSensitivity = 0.1f;
    public Transform cameraTransform;

    [Header("Фоновая музыка")]
    [SerializeField, InspectorName("Трек")] private AudioClip backgroundMusic;
    [SerializeField, Range(0f, 1f), InspectorName("Громкость")] private float musicVolume = 0.35f;
    private AudioSource musicSource;

    CharacterController controller;
    Vector3 velocity;
    float xRotation;
    float currentSpeed;

    // Приседание
    float standHeight;
    float feetLocalY;
    float eyeFromTop;
    float heightVelocity;
    bool crouchToggled;

    // Камера
    float camBaseX, camBaseZ, camBaseY;

    // Покачивание
    float bobPhase;
    float bobBlend;
    float bobFrequency;
    float bobAmplitude;

    private void OnEnable()
    {
        if (backgroundMusic == null) return;
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
        }

        musicSource.clip = backgroundMusic;
        musicSource.volume = musicVolume;
        musicSource.Play();
    }

    private void OnDisable()
    {
        if (musicSource != null) musicSource.Stop();
    }

    void Start()
    {
        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;

        standHeight = controller.height;
        feetLocalY = controller.center.y - standHeight / 2f;
        eyeFromTop = controller.center.y + standHeight / 2f - cameraTransform.localPosition.y;
        crouchHeight = Mathf.Max(crouchHeight, controller.radius * 2f + 0.01f);
        currentSpeed = speed;

        camBaseX = cameraTransform.localPosition.x;
        camBaseZ = cameraTransform.localPosition.z;
        camBaseY = cameraTransform.localPosition.y;
        bobFrequency = walkBobFrequency;
        bobAmplitude = walkBobAmplitude;
    }

    void Update()
    {
        var kb = Keyboard.current;

        // Поворот мышью
        Vector2 look = Mouse.current.delta.ReadValue() * mouseSensitivity;
        xRotation = Mathf.Clamp(xRotation - look.y, -85f, 85f);
        transform.Rotate(Vector3.up * look.x);

        HandleCrouch(kb);

        // Движение WASD
        float x = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
        float z = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);

        bool isCrouching = controller.height < standHeight - 0.05f;
        bool isSprinting = !isCrouching && kb.leftShiftKey.isPressed;

        float targetSpeed = speed;
        if (isCrouching) targetSpeed = crouchSpeed;
        else if (isSprinting) targetSpeed = sprintSpeed;

        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.deltaTime);

        Vector3 move = transform.right * x + transform.forward * z;
        controller.Move(move.normalized * currentSpeed * Time.deltaTime);

        // Гравитация и прыжок (из приседа не прыгаем)
        if (controller.isGrounded && velocity.y < 0) velocity.y = -2f;
        if (controller.isGrounded && !isCrouching && kb.spaceKey.wasPressedThisFrame)
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);

        bool isMoving = move.sqrMagnitude > 0.01f && controller.isGrounded;
        UpdateCamera(isMoving, isCrouching, isSprinting);
    }

    void HandleCrouch(Keyboard kb)
    {
        bool crouchKey = kb.cKey.isPressed || kb.leftCtrlKey.isPressed;
        bool crouchPressed = kb.cKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame;

        bool wantCrouch;
        if (toggleCrouch)
        {
            if (crouchPressed) crouchToggled = !crouchToggled;
            wantCrouch = crouchToggled;
        }
        else
        {
            wantCrouch = crouchKey;
        }

        // Над головой потолок: встать нельзя
        if (!wantCrouch && !CanStandUp())
        {
            wantCrouch = true;
            if (toggleCrouch) crouchToggled = true;
        }

        float targetHeight = wantCrouch ? crouchHeight : standHeight;

        float h = Mathf.SmoothDamp(controller.height, targetHeight, ref heightVelocity, crouchSmoothTime);
        controller.height = h;

        Vector3 c = controller.center;
        c.y = feetLocalY + h / 2f;
        controller.center = c;

        // Базовая высота камеры (без покачивания)
        camBaseY = feetLocalY + h - eyeFromTop;
    }

    void UpdateCamera(bool isMoving, bool isCrouching, bool isSprinting)
    {
        float offsetX = 0f, offsetY = 0f, roll = 0f;

        if (enableHeadBob)
        {
            float targetFreq = isCrouching ? crouchBobFrequency : (isSprinting ? sprintBobFrequency : walkBobFrequency);
            float targetAmp = isCrouching ? crouchBobAmplitude : (isSprinting ? sprintBobAmplitude : walkBobAmplitude);

            // Плавный переход между ходьбой и бегом
            bobFrequency = Mathf.MoveTowards(bobFrequency, targetFreq, 4f * Time.deltaTime);
            bobAmplitude = Mathf.MoveTowards(bobAmplitude, targetAmp, 0.15f * Time.deltaTime);

            // Плавное появление и затухание покачивания
            bobBlend = Mathf.MoveTowards(bobBlend, isMoving ? 1f : 0f, bobBlendSpeed * Time.deltaTime);

            if (isMoving) bobPhase += bobFrequency * Mathf.PI * 2f * Time.deltaTime;

            // Вертикаль качается дважды за цикл (левый и правый шаг), вбок и наклон один раз
            offsetY = Mathf.Sin(bobPhase * 2f) * bobAmplitude * bobBlend;
            offsetX = Mathf.Sin(bobPhase) * bobAmplitude * bobSideFactor * bobBlend;
            roll = Mathf.Sin(bobPhase) * bobTilt * bobBlend;
        }

        cameraTransform.localPosition = new Vector3(camBaseX + offsetX, camBaseY + offsetY, camBaseZ);
        cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, roll);
    }

    bool CanStandUp()
    {
        float r = controller.radius * 0.95f;
        Vector3 origin = transform.position + Vector3.up * (feetLocalY + controller.height - r);
        float distance = standHeight - controller.height + 0.05f;
        return !Physics.SphereCast(origin, r, Vector3.up, out _, distance, ~0, QueryTriggerInteraction.Ignore);
    }
}