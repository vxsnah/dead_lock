using UnityEngine;
using UnityEngine.InputSystem;

namespace Deadlock.Gameplay
{
    /// <summary>
    /// «Руки» игрока. E — взять предмет, на который наведён прицел
    /// (луч из центра экрана в пределах дальности подбора),
    /// G — положить его на пол перед собой. Предмет в руках привязан к камере
    /// и двигается вместе с взглядом. Вешается на FpsController.
    /// </summary>
    public class PlayerPickup : MonoBehaviour
    {
        [Header("Наведение прицелом")]
        [Tooltip("С какой дистанции можно взять предмет, на который смотришь, м")]
        [SerializeField] private float pickupRadius = 2.5f;

        [Header("Где держать предмет (смещение от камеры)")]
        [Tooltip("Точка, куда встаёт ЦЕНТР предмета: X — вправо, Y — вниз, Z — вперёд")]
        [SerializeField] private Vector3 holdLocalPosition = new Vector3(0.4f, -0.5f, 0.7f);
        [Tooltip("Дополнительный наклон предмета в руках, градусы (поверх его исходной ориентации)")]
        [SerializeField] private Vector3 holdLocalEuler = Vector3.zero;

        [Header("Бросок (клавиша G)")]
        [SerializeField] private float dropForwardDistance = 1f;
        [SerializeField] private float dropMaxFall = 3f;

        private Transform cameraTransform;
        private PickableItem held;
        private Transform heldOriginalParent;
        private Quaternion heldOriginalLocalRotation; // исходный поворот предмета (в его прежнем родителе)
        private Vector3 heldOriginalLocalScale;       // исходный масштаб предмета
        private Rigidbody heldRigidbody;
        private Collider[] heldColliders = System.Array.Empty<Collider>();
        private bool[] heldColliderStates = System.Array.Empty<bool>();
        private bool heldWasKinematic;

        private void Awake()
        {
            cameraTransform = transform.Find("Camera");
            if (cameraTransform == null)
                Debug.LogError("PlayerPickup: не нашёл дочернюю камеру 'Camera'");
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || cameraTransform == null) return;

            if (keyboard.eKey.wasPressedThisFrame && held == null)
                TryPickup();

            if (held != null && keyboard.gKey.wasPressedThisFrame)
                Drop();
        }

        private void TryPickup()
        {
            // Наведение прицелом: луч из центра экрана (камеры).
            // Взять можно ТОЛЬКО предмет, на который смотришь, — не «ближайший вокруг»
            if (!Physics.Raycast(
                    cameraTransform.position,
                    cameraTransform.forward,
                    out RaycastHit hit,
                    pickupRadius,
                    ~0,
                    QueryTriggerInteraction.Ignore))
            {
                Debug.Log("На прицеле пусто — в пределах рук нет предметов");
                return;
            }

            // Коллайдер может принадлежать детали, а маркер висеть на корне —
            // поэтому ищем маркер вверх по иерархии
            PickableItem item = hit.collider.GetComponentInParent<PickableItem>();
            if (item == null)
            {
                Debug.Log("На прицеле нет предмета, который можно взять");
                return;
            }

            held = item;
            heldOriginalParent = held.transform.parent;
            heldOriginalLocalRotation = held.transform.localRotation;
            heldOriginalLocalScale = held.transform.localScale;
            Vector3 originalWorldScale = held.transform.lossyScale;

            // Выключаем коллайдеры — иначе предмет в руках будет мешать ходьбе
            heldColliders = held.GetComponentsInChildren<Collider>(true);
            heldColliderStates = new bool[heldColliders.Length];
            for (int i = 0; i < heldColliders.Length; i++)
            {
                heldColliderStates[i] = heldColliders[i].enabled;
                heldColliders[i].enabled = false;
            }

            // Если у предмета есть физика — отключаем её на время носки
            heldRigidbody = held.GetComponent<Rigidbody>();
            if (heldRigidbody != null)
            {
                heldWasKinematic = heldRigidbody.isKinematic;
                heldRigidbody.isKinematic = true;
            }

            // Привязываем к камере
            held.transform.SetParent(cameraTransform, false);

            // Сначала ориентация и масштаб, пивот временно в начале координат камеры
            held.transform.localPosition = Vector3.zero;
            // Сохраняем исходную ориентацию предмета (как он стоял в мире),
            // поверх неё — ручная подстройка из инспектора
            held.transform.localRotation = heldOriginalLocalRotation * Quaternion.Euler(holdLocalEuler);
            // Сохраняем мировой масштаб: FBX-ассеты таскают неочевидные
            // масштабы в иерархии — предмет в руках должен быть ровно
            // такого же размера, каким лежал в мире (камера здесь масштаба 1)
            held.transform.localScale = originalWorldScale;

            // Держим предмет за ГЕОМЕТРИЧЕСКИЙ ЦЕНТР, а не за пивот.
            // У ассетов пивот бывает сильно смещён (меш экспортирован вдали
            // от origin) — без этой поправки предмет «висит» в стороне от
            // точки хвата и при повороте описывает дугу вокруг пивота
            Vector3 centerLocal = ComputeHeldBoundsCenterLocal(held.transform);
            // Куда сместится центр геометрии при текущем повороте и масштабе
            Vector3 centerInCamera = held.transform.localRotation *
                                     Vector3.Scale(centerLocal, held.transform.localScale);
            // Сдвигаем пивот так, чтобы ЦЕНТР предмета встал ровно в точку хвата
            held.transform.localPosition = holdLocalPosition - centerInCamera;

            Debug.Log($"Взяли: {held.name}");
        }

        private void Drop()
        {
            if (held == null) return;

            // Отвязываем от камеры (мировая позиция сохраняется)
            held.transform.SetParent(heldOriginalParent, true);

            // Возвращаем предмету исходные поворот и масштаб — иначе он упадёт
            // повёрнутым/деформированным, как держался в руках
            held.transform.localRotation = heldOriginalLocalRotation;
            held.transform.localScale = heldOriginalLocalScale;

            // Ставим на пол перед игроком: точка на метр вперёд + луч вниз.
            // Опускаем не пивот, а НИЖНЮЮ ТОЧКУ меша — иначе предметы
            // с пивотом не в основании (как эта лампа) проваливаются в пол
            Vector3 origin = cameraTransform.position + cameraTransform.forward * dropForwardDistance;
            Vector3 spot = origin;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, dropMaxFall, ~0, QueryTriggerInteraction.Ignore))
            {
                float bottomOffset = 0.02f;
                var renderers = held.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    Bounds bounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                        bounds.Encapsulate(renderers[i].bounds);
                    bottomOffset = held.transform.position.y - bounds.min.y;
                }
                spot = new Vector3(held.transform.position.x, hit.point.y + bottomOffset, held.transform.position.z);
            }
            held.transform.position = spot;

            for (int i = 0; i < heldColliders.Length; i++)
                if (heldColliders[i] != null) heldColliders[i].enabled = heldColliderStates[i];
            heldColliders = System.Array.Empty<Collider>();
            heldColliderStates = System.Array.Empty<bool>();

            if (heldRigidbody != null)
            {
                heldRigidbody.isKinematic = heldWasKinematic;
                heldRigidbody = null;
            }

            Debug.Log($"Положили: {held.name}");
            held = null;
        }

        /// <summary>
        /// Центр общего bbox всех рендереров предмета — в ЛОКАЛЬНЫХ координатах
        /// его корня. Берём не пивот, а середину «облака» геометрии: тогда предмет
        /// в руках всегда оказывается ровно в точке хвата, каким бы кривым ни был
        /// пивот у исходной модели.
        /// </summary>
        private static Vector3 ComputeHeldBoundsCenterLocal(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return Vector3.zero;

            // Обходим 8 углов bbox каждого рендерера и переводим их в локальные
            // координаты корня — так суммарный бокс честно учитывает повороты
            // и масштабы вложенных объектов
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            foreach (var r in renderers)
            {
                Bounds localBounds = r.localBounds;
                Vector3 c = localBounds.center, e = localBounds.extents;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = c + new Vector3(
                        (i & 1) == 0 ? -e.x : e.x,
                        (i & 2) == 0 ? -e.y : e.y,
                        (i & 4) == 0 ? -e.z : e.z);
                    Vector3 p = root.InverseTransformPoint(r.transform.TransformPoint(corner));
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
            }
            return (min + max) * 0.5f;
        }

        /// <summary>Радиус подбора — прицел сверяется с ним, подсвечивая достижимые предметы.</summary>
        public float PickupRadius => pickupRadius;

        /// <summary>Что сейчас в руках (null — руки пустые). Пригодится другим скриптам.</summary>
        public PickableItem Held => held;
    }
}
