using UnityEngine;
using UnityEngine.InputSystem;

namespace Deadlock.Gameplay
{
    /// <summary>
    /// Контроллер игрока от первого лица на CharacterController.
    /// Использует новый Input System (Keyboard.current / Mouse.current) —
    /// не требует InputActionAsset и работает при Active Input Handling = New.
    ///
    /// Управление:
    ///   WASD — ходьба, Shift — бег, Space — прыжок, Esc — отпустить курсор.
    ///   Ctrl (удерживать) — приседание: капсула сжимается, камера опускается,
    ///   скорость падает. Встать под низким препятствием нельзя, пока над
    ///   головой есть место — «можно ли встать» проверяется запросом OverlapCapsule.
    ///   Покачивание камеры в духе Amnesia: привязано к пройденному расстоянию,
    ///   а не ко времени — поэтому всегда совпадает с темпом шагов.
    ///
    /// Настройка:
    ///   1. Повесить на объект с CharacterController (например, FpsController).
    ///   2. Старый CharController_Motor выключить или удалить — два контроллера
    ///      будут конфликтовать за движение и камеру.
    ///   3. Камера должна быть дочерним объектом игрока; поле Camera Pivot
    ///      оставь пустым — скрипт найдёт дочернюю камеру с именем "Camera" сам.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Движение")]
        [Tooltip("Скорость ходьбы, м/с")]
        [SerializeField] private float moveSpeed = 4f;

        [Tooltip("Скорость бега с зажатым Shift, м/с")]
        [SerializeField] private float runSpeed = 7f;

        [Header("Прыжок и гравитация")]
        [Tooltip("Ускорение падения, м/с^2")]
        [SerializeField] private float gravity = -20f;

        [Tooltip("Высота прыжка в метрах (0 — прыжок отключён)")]
        [SerializeField] private float jumpHeight = 1.2f;

        [Header("Приседание (Ctrl)")]
        [Tooltip("Высота капсулы в приседе, м (минимум — два радиуса капсулы)")]
        [SerializeField] private float crouchHeight = 1.2f;

        [Tooltip("Скорость передвижения в приседе, м/с")]
        [SerializeField] private float crouchSpeed = 2.2f;

        [Tooltip("Как быстро капсула меняет высоту, м/с (больше = резче присед)")]
        [SerializeField] private float crouchChangeSpeed = 6f;

        [Header("Покачивание камеры (Amnesia-style)")]
        [Tooltip("Включить покачивание при ходьбе")]
        [SerializeField] private bool enableHeadBob = true;

        [Tooltip("Циклов покачивания на метр пути (больше = чаще шаги)")]
        [SerializeField] private float bobFrequency = 0.5f;

        [Tooltip("Вертикальный размах покачивания, м")]
        [SerializeField] private float bobAmplitude = 0.04f;

        [Tooltip("Боковой сдвиг камеры, м (период — два шага, как перенос веса)")]
        [SerializeField] private float bobSway = 0.03f;

        [Tooltip("Крен камеры вбок, градусы (период — два шага)")]
        [SerializeField] private float bobRoll = 0.8f;

        [Header("Обзор")]
        [Tooltip("Чувствительность мыши")]
        [SerializeField] private float lookSensitivity = 0.1f;

        [Tooltip("Максимальный наклон камеры вверх/вниз, градусы")]
        [SerializeField] private float pitchLimit = 89f;

        [Tooltip("Объект, который вращается по вертикали (обычно камера). Пусто — ищется дочерний объект 'Camera'")]
        [SerializeField] private Transform cameraPivot;

        [Header("Курсор")]
        [Tooltip("Захватывать курсор в окне игры. Esc — отпустить")]
        [SerializeField] private bool lockCursor = true;

        private CharacterController character;
        private float pitch;              // текущий наклон камеры (взгляд вверх/вниз)
        private float verticalVelocity;   // вертикальная скорость (падение/прыжок)
        private bool cursorLocked;        // включён ли захват курсора

        // --- приседание ---
        private float standHeight;        // высота капсулы в полный рост (запоминаем один раз)
        private Vector3 standCenter;      // центр капсулы в полный рост
        private float currentHeight;      // текущая высота капсулы (плавно меняется)

        // --- покачивание камеры ---
        private Vector3 camBasePos;       // исходная локальная позиция камеры
        private float bobPhase;           // фаза покачивания (накапливается от пройденного пути)
        private float bobWeight;          // 0..1 — плавное включение/выключение покачивания
        private float landBounce;         // «проседание» камеры после жёсткого приземления
        private bool wasGrounded = true;  // стояли ли мы на земле в прошлом кадре

        // Буфер для проверки «можно ли встать» — создаётся один раз,
        // чтобы не плодить мусор для сборщика мусора каждый кадр
        private static readonly Collider[] OverlapBuffer = new Collider[8];

        private void Awake()
        {
            character = GetComponent<CharacterController>();

            // Запоминаем «эталонную» позу стоя — от неё будем считать присед
            standHeight = character.height;
            standCenter = character.center;
            currentHeight = standHeight;

            // Защита от глупого значения: Unity не позволяет капсуле быть ниже
            // двух радиусов, поэтому зажимаем высоту приседа в разумных пределах
            crouchHeight = Mathf.Clamp(crouchHeight, character.radius * 2f + 0.05f, standHeight);

            if (cameraPivot == null)
                cameraPivot = transform.Find("Camera");

            if (cameraPivot != null)
                camBasePos = cameraPivot.localPosition;
        }

        private void Start()
        {
            cursorLocked = lockCursor;
            ApplyCursorState();
        }

        /// <summary>
        /// Применяет состояние курсора. Вызывается каждый кадр: в редакторе Unity
        /// захват курсора эмулируется и слетает при потере фокуса окна Game
        /// или по Esc — поэтому его нужно восстанавливать.
        /// </summary>
        private void ApplyCursorState()
        {
            Cursor.lockState = cursorLocked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !cursorLocked;
        }

        private void Update()
        {
            Rotate();
            Move();
        }

        /// <summary>
        /// Обзор от мыши: тело игрока вращается по горизонтали, вертикальный
        /// наклон запоминается в pitch, а применяется в UpdateCamera — она
        /// единственная, кто трогает трансформ камеры (позиция + поворот + крен).
        /// </summary>
        private void Rotate()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            // Смещение мыши за этот кадр в пикселях
            Vector2 mouseDelta = mouse.delta.ReadValue() * lookSensitivity;

            // Горизонталь вращает сам объект игрока (вместе с камерой)
            transform.Rotate(0f, mouseDelta.x, 0f);

            // Вертикаль наклоняет только камеру. В Input System у Mouse.delta
            // ось Y направлена ВНИЗ (экранные координаты), поэтому вычитаем:
            // мышь вверх — взгляд вверх, мышь вниз — взгляд вниз
            pitch = Mathf.Clamp(pitch - mouseDelta.y, -pitchLimit, pitchLimit);
        }

        /// <summary>
        /// Ходьба (WASD), бег (Shift), присед (Ctrl), гравитация и прыжок (Пробел).
        /// Всё движение делается одним вызовом CharacterController.Move.
        /// </summary>
        private void Move()
        {
            var keyboard = Keyboard.current;

            // Направление WASD в локальных координатах игрока:
            // X — вправо/влево (D - A), Z — вперёд/назад (W - S)
            float x = 0f, z = 0f;
            bool isRunning = false;
            bool wantCrouch = false;

            if (keyboard != null)
            {
                x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                z = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
                isRunning = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                wantCrouch = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            }

            // Сначала меняем капсулу — тогда Move сразу учтёт новую высоту
            HandleCrouch(wantCrouch);

            // Приседаем ли мы ФАКТИЧЕСКИ (капсула сжата), а не просто держим Ctrl:
            // если Ctrl отпущен, но над головой препятствие — мы всё ещё «сидим»
            bool isCrouching = currentHeight < standHeight - 0.05f;

            // Диагональ (W+D) даёт длину sqrt(2) — нормализуем, чтобы не бегать быстрее по диагонали
            Vector3 input = new Vector3(x, 0f, z);
            if (input.sqrMagnitude > 1f)
                input.Normalize();

            // Присед медленнее всего, бег быстрее всего; в приседе бег не работает
            float speed = isCrouching ? crouchSpeed : (isRunning ? runSpeed : moveSpeed);

            // Переводим направление из локальных координат в мировые
            Vector3 move = transform.TransformDirection(input) * speed;

            // --- Гравитация и прыжок ---
            if (character.isGrounded)
            {
                // Только что приземлились с большой высоты — запоминаем «удар»,
                // чтобы камера коротко просела (деталь в духе Amnesia)
                if (!wasGrounded && verticalVelocity < -4f)
                    landBounce = Mathf.Clamp(-verticalVelocity * 0.04f, 0.04f, 0.3f);

                // Лёгкое прижимание вниз, чтобы isGrounded не мигал на склонах
                verticalVelocity = -1f;

                // Прыжок: начальная скорость из формулы h = v^2 / (2g).
                // Из приседа не прыгаем — сначала встань
                bool wantJump = keyboard != null && jumpHeight > 0f &&
                                keyboard.spaceKey.wasPressedThisFrame;
                if (wantJump && !isCrouching)
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            else
            {
                verticalVelocity += gravity * Time.deltaTime;
            }

            // Собираем итоговый вектор и двигаем капсулу
            Vector3 velocity = move + new Vector3(0f, verticalVelocity, 0f);
            character.Move(velocity * Time.deltaTime);
            wasGrounded = character.isGrounded;

            // Esc — отпустить курсор (редактор Unity и сам сбрасывает захват по Esc)
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                cursorLocked = false;

            // Восстанавливаем захват каждый кадр, чтобы курсор не «утекал»
            // на рабочий стол после потери фокуса окна игры
            ApplyCursorState();

            // Камеру обновляем в самом конце — со всеми данными этого кадра
            UpdateCamera();
        }

        /// <summary>
        /// Приседание: плавно меняем высоту капсулы и сдвигаем её центр так,
        /// чтобы НОГИ остались на месте (иначе капсула «вырастет» из пола).
        /// Встать можно только если над головой нет препятствий.
        /// </summary>
        private void HandleCrouch(bool wantCrouch)
        {
            // Приседаем, если держат Ctrl, ИЛИ если встать физически нельзя
            float targetHeight = wantCrouch || !CanStandUp() ? crouchHeight : standHeight;

            currentHeight = Mathf.MoveTowards(currentHeight, targetHeight,
                                              crouchChangeSpeed * Time.deltaTime);

            character.height = currentHeight;
            // Центр уезжает вниз ровно на половину изменения высоты:
            // низ капсулы (ноги) остаётся на месте, опускается только «голова»
            character.center = standCenter + Vector3.down * ((standHeight - currentHeight) * 0.5f);
        }

        /// <summary>
        /// Поместится ли капсула в полный рост на текущем месте?
        /// Рисуем невидимую капсулу стоя и ищем чужие коллайдеры внутри неё.
        /// Свою капсулу и всё, что прикреплено к игроку (например, лампа в руках),
        /// игнорируем — они всегда «внутри».
        /// </summary>
        private bool CanStandUp()
        {
            // Уже стоим — проверять нечего
            if (currentHeight >= standHeight - 0.01f)
                return true;

            // Мировой центр капсулы В ПОЛНЫЙ РОСТ (учитывает поворот игрока)
            Vector3 worldCenter = transform.TransformPoint(standCenter);

            // Центры верхнего и нижнего «шаров» капсулы
            float half = standHeight * 0.5f - character.radius;

            // Нижний шар проверочной капсулы поднимаем на отступ: игрок стоит
            // на полу практически вплотную, и капсула полного роста касалась бы
            // пола нижним краем. Unity считает касание пересечением — и проверка
            // «запретила» бы вставать из-за самого пола, навсегда застряв в приседе.
            // Потолки и столешницы выше отступа ловятся как прежде
            const float bottomMargin = 0.12f;
            Vector3 top = worldCenter + Vector3.up * half;
            Vector3 bottom = worldCenter - Vector3.up * (half - bottomMargin);

            // Радиус заметно меньше капсулы, чтобы не цеплять стены впритык
            int count = Physics.OverlapCapsuleNonAlloc(
                top, bottom, character.radius * 0.9f,
                OverlapBuffer, ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider hit = OverlapBuffer[i];

                if (hit == character) continue;                        // наша капсула
                if (hit.transform.IsChildOf(transform)) continue;      // наши дети (предмет в руках)
                return false;                                          // чужой коллайдер — встать нельзя
            }

            return true;
        }

        /// <summary>
        /// Позиция и поворот камеры за один кадр:
        ///   - присед опускает камеру вместе с «головой» капсулы;
        ///   - покачивание: вертикальный «шаг» (sin фазы), боковой свей и крен
        ///     на половинной частоте — как перенос веса тела с ноги на ногу;
        ///   - амплитуда растёт со скоростью и плавно гаснет при остановке;
        ///   - после жёсткого приземления камера коротко проседает.
        /// </summary>
        private void UpdateCamera()
        {
            if (cameraPivot == null) return;

            float swayX = 0f, bobY = 0f, rollDeg = 0f;

            if (enableHeadBob)
            {
                // Реальная горизонтальная скорость из самой капсулы: у стены
                // упёрлись — скорость нулевая, покачивание честно затихает
                Vector3 horizontalVelocity = character.velocity;
                horizontalVelocity.y = 0f;
                float horizontalSpeed = horizontalVelocity.magnitude;

                bool moving = character.isGrounded && horizontalSpeed > 0.1f;

                // Плавный разгон/затухание покачивания — без резких включений
                bobWeight = Mathf.MoveTowards(bobWeight, moving ? 1f : 0f,
                                              Time.deltaTime * (moving ? 5f : 3f));

                // Фаза капает от ПУТИ, а не от времени: шаг всегда совпадает с шагом
                if (moving)
                    bobPhase += Time.deltaTime * horizontalSpeed * bobFrequency * Mathf.PI * 2f;

                // В приседе шаги короче — покачивание автоматически слабее
                float ampScale = Mathf.Clamp01(horizontalSpeed / moveSpeed) * bobWeight;

                bobY = Mathf.Sin(bobPhase) * bobAmplitude * ampScale;
                swayX = Mathf.Sin(bobPhase * 0.5f) * bobSway * ampScale;
                rollDeg = Mathf.Sin(bobPhase * 0.5f) * bobRoll * ampScale;
            }

            // Проседание после приземления плавно уходит в ноль
            landBounce = Mathf.Lerp(landBounce, 0f, Time.deltaTime * 6f);

            // Присед опустил «голову» капсулы на (stand - current) / 2 —
            // ровно настолько же опускаем камеру
            float heightDelta = (currentHeight - standHeight) * 0.5f;

            cameraPivot.localPosition = camBasePos +
                new Vector3(swayX, heightDelta + bobY - landBounce, 0f);

            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, rollDeg);
        }
    }
}
