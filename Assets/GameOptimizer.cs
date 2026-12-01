using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Оптимизация во время игры. Вешается на любой объект сцены (например, пустой "Optimizer").
/// Делает: ограничение FPS, настройки качества, дальность камеры,
/// отключение дальних ламп и их теней, отключение теней у мелких объектов.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class GameOptimizer : MonoBehaviour
{
    [Header("Кадры")]
    public int targetFrameRate = 60;
    [Tooltip("Если включено — FPS ограничивает вертикальная синхронизация монитора")]
    public bool useVSync = false;

    [Header("Качество (Built-in; в URP/HDRP тени и свет настраиваются в Render Pipeline Asset)")]
    public bool applyQualitySettings = true;
    public float shadowDistance = 20f;
    public int pixelLightCount = 4;
    public float lodBias = 1f;
    public bool disableRealtimeReflectionProbes = true;

    [Header("Камера")]
    [Tooltip("Если пусто — Camera.main")]
    public Camera cam;
    [Tooltip("Дальность отрисовки. 0 = не менять")]
    public float cameraFarClip = 60f;

    [Header("Свет")]
    public bool optimizeLights = true;
    [Tooltip("Лампа выключается, когда игрок дальше, чем (range лампы + это значение)")]
    public float lightCullDistance = 25f;
    [Tooltip("Тени лампы работают только ближе этого расстояния")]
    public float shadowLightDistance = 12f;
    public float checkInterval = 0.3f;
    [Tooltip("Эти лампы не трогаем (фонарик и т.п.). Лампы внутри камеры/игрока игнорируются сами")]
    public Light[] alwaysOnLights;

    [Header("Мелкие объекты")]
    public bool disableShadowsOnSmallObjects = true;
    [Tooltip("Размер (метры), меньше которого объект не отбрасывает тень")]
    public float smallObjectSize = 0.4f;

    private class LightEntry
    {
        public Light light;
        public LightShadows shadows;
    }

    private readonly List<LightEntry> lights = new List<LightEntry>();
    private float timer;

    private void Awake()
    {
        Application.targetFrameRate = targetFrameRate;
        QualitySettings.vSyncCount = useVSync ? 1 : 0;

        if (applyQualitySettings)
        {
            QualitySettings.shadowDistance = shadowDistance;
            QualitySettings.pixelLightCount = pixelLightCount;
            QualitySettings.lodBias = lodBias;
            if (disableRealtimeReflectionProbes) QualitySettings.realtimeReflectionProbes = false;
        }
    }

    private void Start()
    {
        if (cam == null) cam = Camera.main;
        if (cam != null && cameraFarClip > 0f) cam.farClipPlane = cameraFarClip;

        if (optimizeLights) CollectLights();
        if (disableShadowsOnSmallObjects) DisableSmallShadows();
    }

    // ───────────── Свет ─────────────

    private void CollectLights()
    {
        // Prefer the camera's player controller: other map objects may also
        // carry the Player tag, so a global tag lookup is not deterministic.
        var player = cam != null ? cam.GetComponentInParent<CharacterController>() : null;
        var ignore = new HashSet<Light>(alwaysOnLights ?? new Light[0]);

        foreach (var l in FindAll<Light>())
        {
            if (!l.enabled || l.type == LightType.Directional || ignore.Contains(l)) continue;
            // Запечённые лампы ничего не стоят — не трогаем
            if (l.bakingOutput.lightmapBakeType == LightmapBakeType.Baked) continue;
            // Фонарик и всё, что висит на камере/игроке
            if (cam != null && l.transform.IsChildOf(cam.transform)) continue;
            if (player != null && l.transform.IsChildOf(player.transform)) continue;

            lights.Add(new LightEntry { light = l, shadows = l.shadows });
        }
    }

    private void Update()
    {
        if (!optimizeLights || cam == null || lights.Count == 0) return;

        timer -= Time.unscaledDeltaTime;
        if (timer > 0f) return;
        timer = checkInterval;

        Vector3 p = cam.transform.position;
        float shadowSqr = shadowLightDistance * shadowLightDistance;

        foreach (var e in lights)
        {
            if (e.light == null) continue;

            float limit = lightCullDistance + e.light.range;
            float d = (e.light.transform.position - p).sqrMagnitude;
            bool on = d <= limit * limit;

            if (e.light.enabled != on) e.light.enabled = on;
            if (!on) continue;

            LightShadows want = d <= shadowSqr ? e.shadows : LightShadows.None;
            if (e.light.shadows != want) e.light.shadows = want;
        }
    }

    // ───────────── Мелкие объекты ─────────────

    private void DisableSmallShadows()
    {
        foreach (var r in FindAll<MeshRenderer>())
        {
            if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) continue;
            if (r.bounds.size.magnitude < smallObjectSize)
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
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
