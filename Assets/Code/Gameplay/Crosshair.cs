using UnityEngine;

namespace Deadlock.Gameplay
{
    /// <summary>
    /// Прицел — точка в центре экрана. Рисуется через IMGUI (OnGUI), поэтому
    /// НЕ требует Canvas и любых настроек в редакторе: повесил на камеру — работает.
    ///
    /// Поведение:
    ///   - виден только при захваченном курсоре (в игре), прячется в меню/Esc;
    ///   - тёмная обводка под точкой, чтобы её было видно на светлых стенах;
    ///   - подсвечивается, когда в центре экрана предмет с PickableItem
    ///     в радиусе рук игрока — «это можно взять».
    /// </summary>
    public class Crosshair : MonoBehaviour
    {
        [Header("Вид")]
        [Tooltip("Диаметр точки, пиксели")]
        [SerializeField] private float dotSize = 5f;

        [Tooltip("Цвет точки в обычном состоянии")]
        [SerializeField] private Color dotColor = new Color(1f, 1f, 1f, 0.85f);

        [Header("Наведение на предмет")]
        [Tooltip("Цвет точки, когда на прицеле предмет, который можно взять")]
        [SerializeField] private Color highlightColor = new Color(1f, 0.78f, 0.25f, 1f);

        [Tooltip("Во сколько раз точка увеличивается при наведении на предмет")]
        [SerializeField] private float highlightScale = 1.6f;

        private Camera cameraComponent;
        private PlayerPickup playerPickup;
        private bool aimingAtPickable;   // на прицеле предмет, который можно взять

        private void Awake()
        {
            // Штатный случай — скрипт висит прямо на камере
            cameraComponent = GetComponent<Camera>();

            // Запасной: висит на чём-то другом — берём главную камеру сцены
            if (cameraComponent == null)
                cameraComponent = Camera.main;

            if (cameraComponent == null)
                Debug.LogError("Crosshair: повесь скрипт на камеру (или пометь камеру тегом MainCamera)");

            // Руки игрока — выше по иерархии (камера ребёнок FpsController)
            playerPickup = GetComponentInParent<PlayerPickup>();
        }

        private void Update()
        {
            aimingAtPickable = false;

            if (cameraComponent == null) return;

            // Руки заняты — подсветка не нужна: E всё равно ничего не возьмёт
            if (playerPickup != null && playerPickup.Held != null) return;

            // Луч из центра экрана — ровно туда, куда «смотрит» прицел
            float radius = playerPickup != null ? playerPickup.PickupRadius : 2.5f;
            if (Physics.Raycast(
                    cameraComponent.transform.position,
                    cameraComponent.transform.forward,
                    out RaycastHit hit,
                    radius,
                    ~0,
                    QueryTriggerInteraction.Ignore))
            {
                aimingAtPickable = hit.collider.GetComponentInParent<PickableItem>() != null;
            }
        }

        private void OnGUI()
        {
            // Показываем только в игре (курсор захвачен), прячем в меню/Esc
            if (Cursor.lockState != CursorLockMode.Locked) return;

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float size = aimingAtPickable ? dotSize * highlightScale : dotSize;

            // Тёмная обводка чуть большего размера — контраст на любом фоне
            Color outline = new Color(0f, 0f, 0f, dotColor.a * 0.6f);
            DrawDot(cx, cy, size + 2f, outline);
            DrawDot(cx, cy, size, aimingAtPickable ? highlightColor : dotColor);
        }

        /// <summary>Рисует квадратную точку заданного размера и цвета в точке (x, y).</summary>
        private static void DrawDot(float x, float y, float size, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            // Texture2D.whiteTexture — встроенная белая текстура 4x4, ничего импортировать не нужно
            GUI.DrawTexture(new Rect(x - size * 0.5f, y - size * 0.5f, size, size), Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
