#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Команды в меню Tools → Optimize.
/// ВАЖНО: этот файл должен лежать в папке Assets/Editor (создай её, если нет).
/// </summary>
public static class OptimizeTools
{
    [MenuItem("Tools/Optimize/Mark static geometry in scene")]
    private static void MarkStaticGeometry()
    {
        int marked = 0;
        const StaticEditorFlags flags = StaticEditorFlags.BatchingStatic |
                                        StaticEditorFlags.OccluderStatic |
                                        StaticEditorFlags.OccludeeStatic;

        foreach (var r in FindAll<MeshRenderer>())
        {
            GameObject go = r.gameObject;

            // Не трогаем всё, что может двигаться или управляется скриптами (двери, ящики, маньяк, предметы)
            if (go.GetComponentInParent<Rigidbody>() != null) continue;
            if (go.GetComponentInParent<Animator>() != null) continue;
            if (go.GetComponentInParent<MonoBehaviour>() != null) continue;

            StaticEditorFlags current = GameObjectUtility.GetStaticEditorFlags(go);
            if ((current & flags) == flags) continue;

            Undo.RecordObject(go, "Mark static");
            GameObjectUtility.SetStaticEditorFlags(go, current | flags);
            EditorUtility.SetDirty(go);
            marked++;
        }

        if (marked > 0)
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        EditorUtility.DisplayDialog("Optimize",
            $"Помечено статичными объектов: {marked}.\n\n" +
            "Двери, ящики, предметы со скриптами и физикой не затронуты.\n" +
            "Сохрани сцену (Ctrl+S).", "OK");
    }

    [MenuItem("Tools/Optimize/Limit texture size to 2048")]
    private static void LimitTextureSize()
    {
        const int maxSize = 2048;

        if (!EditorUtility.DisplayDialog("Optimize",
                $"Все текстуры в Assets больше {maxSize}px будут уменьшены до {maxSize}px в настройках импорта " +
                "(исходные файлы не меняются). Это может занять время. Продолжить?", "Да", "Отмена"))
            return;

        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" });
        int changed = 0;

        try
        {
            AssetDatabase.StartAssetEditing();
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                EditorUtility.DisplayProgressBar("Optimize textures", path, (float)i / guids.Length);

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null || importer.maxTextureSize <= maxSize) continue;

                importer.maxTextureSize = maxSize;
                importer.SaveAndReimport();
                changed++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
        }

        EditorUtility.DisplayDialog("Optimize", $"Изменено текстур: {changed}.", "OK");
    }

    private static T[] FindAll<T>() where T : Object
    {
#if UNITY_2023_1_OR_NEWER
        return Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#else
        return Object.FindObjectsOfType<T>();
#endif
    }
}
#endif
