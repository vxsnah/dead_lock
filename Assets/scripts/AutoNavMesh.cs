using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Строит NavMesh в заданных границах автоматически при старте игры.
/// Не требует пакета AI Navigation и ручного Bake.
///
/// Как использовать: создай пустой объект в сцене, повесь на него этот скрипт, нажми Play.
/// Пол и стены должны иметь Collider (пол обязательно).
/// Игрок, маньяк и двери в навмеш не попадают — проёмы остаются проходимыми.
/// </summary>
[DefaultExecutionOrder(-500)]
public class AutoNavMesh : MonoBehaviour
{
    [Header("Размеры агента (как у NavMeshAgent маньяка)")]
    public float agentRadius = 0.3f;
    public float agentHeight = 1.8f;
    public float stepHeight = 0.4f;
    public float maxSlope = 45f;
    [Tooltip("ID профиля агента из Project Settings > Navigation. В pristroyka это профиль maniac.")]
    public int agentTypeId = -334000983;

    [Header("Что учитывать при построении")]
    [Tooltip("Строить по Collider'ам (рекомендуется)")]
    public bool useColliders = true;
    [Tooltip("Дополнительно учитывать меши (если у пола нет Collider)")]
    public bool useRenderMeshes = false;
    public LayerMask includeLayers = ~0;
    [Tooltip("Двери не мешают навмешу — маньяк откроет их сам")]
    public bool excludeDoors = true;
    [Tooltip("Исключить из навмеша маньяка (NavMeshAgent) и игрока (тег Player)")]
    public bool excludeAgentsAndPlayer = true;
    public Transform[] extraExcluded;
    [Tooltip("Запас вокруг сцены, метры")]
    public float boundsPadding = 10f;
    [Tooltip("Корень для расчёта границ сборки. Внутри границ учитывается геометрия всей сцены.")]
    public Transform boundsRoot;
    [Tooltip("Дополнительные поверхности, которые нужно включить в границы, например Terrain двора.")]
    public Collider[] additionalBounds;

    [Header("Запуск")]
    public bool bakeOnAwake = true;

    private NavMeshData data;
    private NavMeshDataInstance instance;

    private void Awake()
    {
        if (bakeOnAwake) Bake();
    }

    private void OnDestroy() => Clear();

    private void Clear()
    {
        if (instance.valid) NavMesh.RemoveNavMeshData(instance);
        instance = default;
    }

    [ContextMenu("Bake NavMesh")]
    public void Bake()
    {
        Clear();

        Bounds bounds = CalculateBounds();

        // Объекты, которые не должны попасть в навмеш
        var markups = new List<NavMeshBuildMarkup>();
        if (excludeAgentsAndPlayer)
        {
            foreach (var a in FindAll<NavMeshAgent>()) Exclude(markups, a.transform);
            // The map contains other objects tagged Player; exclude the actual
            // controller rather than an arbitrary tagged door or prop.
            foreach (var controller in FindAll<CharacterController>())
                if (controller.CompareTag("Player")) Exclude(markups, controller.transform);
        }
        if (excludeDoors)
            foreach (var d in FindAll<Door>()) Exclude(markups, d.transform);
        if (extraExcluded != null)
            foreach (var t in extraExcluded) if (t != null) Exclude(markups, t);

        // Геометрия карты
        var sources = new List<NavMeshBuildSource>();
        if (useColliders)
            NavMeshBuilder.CollectSources(bounds, includeLayers.value,
                NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
        if (useRenderMeshes)
        {
            var renderSources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(bounds, includeLayers.value,
                NavMeshCollectGeometry.RenderMeshes, 0, markups, renderSources);
            sources.AddRange(renderSources);
        }

        if (sources.Count == 0)
        {
            Debug.LogError("[AutoNavMesh] Не найдено геометрии. Проверь, что у пола есть Collider " +
                           "(или включи useRenderMeshes).", this);
            return;
        }

        // Используем профиль maniac из pristroyka, а не старый Humanoid-профиль.
        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(agentTypeId);
        settings.agentRadius = agentRadius;
        settings.agentHeight = agentHeight;
        settings.agentClimb = stepHeight;
        settings.agentSlope = maxSlope;

        data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        if (data == null)
        {
            Debug.LogError("[AutoNavMesh] Не удалось построить NavMesh для собранной геометрии.", this);
            return;
        }
        instance = NavMesh.AddNavMeshData(data);

        RefreshAgents();
        Debug.Log($"[AutoNavMesh] NavMesh построен ({sources.Count} источников геометрии).", this);
    }

    /// <summary>Агенты, включившиеся до построения, нужно «посадить» на новый навмеш.</summary>
    private void RefreshAgents()
    {
        foreach (var agent in FindAll<NavMeshAgent>())
        {
            if (!agent.isActiveAndEnabled) continue;
            if (agent.isOnNavMesh) continue;

            Vector3 pos = agent.transform.position;
            agent.enabled = false;
            agent.enabled = true;

            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!agent.isOnNavMesh && NavMesh.SamplePosition(pos, out NavMeshHit hit, 5f, filter))
                agent.Warp(hit.position);
            else if (!agent.isOnNavMesh)
                Debug.LogWarning($"[AutoNavMesh] '{agent.name}' стоит слишком далеко от пола (рядом нет навмеша).", agent);
        }
    }

    private Bounds CalculateBounds()
    {
        bool has = false;
        Bounds b = new Bounds(Vector3.zero, Vector3.zero);

        var colliders = boundsRoot != null
            ? boundsRoot.GetComponentsInChildren<Collider>(true)
            : FindAll<Collider>();
        foreach (var col in colliders)
        {
            if (!col.enabled || !col.gameObject.activeInHierarchy || col.isTrigger) continue;
            if (!has) { b = col.bounds; has = true; }
            else b.Encapsulate(col.bounds);
        }
        if (additionalBounds != null)
            foreach (var col in additionalBounds)
            {
                if (col == null || !col.enabled || !col.gameObject.activeInHierarchy || col.isTrigger) continue;
                if (!has) { b = col.bounds; has = true; }
                else b.Encapsulate(col.bounds);
            }
        if (useRenderMeshes)
        {
            var renderers = boundsRoot != null
                ? boundsRoot.GetComponentsInChildren<Renderer>(true)
                : FindAll<Renderer>();
            foreach (var r in renderers)
            {
                if (!has) { b = r.bounds; has = true; }
                else b.Encapsulate(r.bounds);
            }
        }

        if (!has) b = new Bounds(transform.position, new Vector3(100f, 20f, 100f));
        b.Expand(boundsPadding);
        return b;
    }

    private static void Exclude(List<NavMeshBuildMarkup> list, Transform t)
    {
        list.Add(new NavMeshBuildMarkup
        {
            root = t,
            ignoreFromBuild = true,
            applyToChildren = true
        });
    }

    private static T[] FindAll<T>() where T : Object
    {
#if UNITY_2023_1_OR_NEWER
        return FindObjectsByType<T>(FindObjectsSortMode.None);
#else
        return FindObjectsOfType<T>();
#endif
    }
}
