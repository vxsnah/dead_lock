using System.IO;
using Deadlock.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deadlock.Map.Editor
{
    public static class HospitalMapCollabMenus
    {
        const string Menu = "Deadlock/Hospital Map/";

        [MenuItem(Menu + "Open Glue Scene (HospitalMap)", false, 0)]
        public static void OpenGlueScene()
        {
            OpenSingle(HospitalSectionCatalog.GlueScenePath);
        }

        [MenuItem(Menu + "Open Section/Floor1", false, 20)]
        public static void OpenFloor1() => OpenSectionById("Floor1");

        [MenuItem(Menu + "Open Section/Floor2", false, 21)]
        public static void OpenFloor2() => OpenSectionById("Floor2");

        [MenuItem(Menu + "Open Section/Basement", false, 22)]
        public static void OpenBasement() => OpenSectionById("Basement");

        [MenuItem(Menu + "Open Section/Archive", false, 23)]
        public static void OpenArchive() => OpenSectionById("Archive");

        [MenuItem(Menu + "Open Section/ToiletKitchen", false, 24)]
        public static void OpenToiletKitchen() => OpenSectionById("ToiletKitchen");

        [MenuItem(Menu + "Load Extra Sections Additive", false, 40)]
        public static void LoadExtrasAdditive()
        {
            var catalog = LoadCatalog();
            OpenSingle(catalog.glueScenePath);
            foreach (var section in catalog.sections)
            {
                if (section == null || !section.loadAdditivelyOnGlue || section.alreadyInGlueScene)
                    continue;
                if (string.IsNullOrEmpty(section.sectionScenePath) || !File.Exists(section.sectionScenePath))
                    continue;
                EditorSceneManager.OpenScene(section.sectionScenePath, OpenSceneMode.Additive);
            }
        }

        [MenuItem(Menu + "Create Section From Template", false, 60)]
        public static void CreateSectionFromTemplate()
        {
            var catalog = LoadCatalog();
            EnsureTemplate(catalog);
            var path = EditorUtility.SaveFilePanelInProject(
                "New hospital section scene",
                "Section_New",
                "unity",
                "Owner-editable additive section. Do not save over HospitalMap.",
                HospitalSectionCatalog.SectionsFolder);
            if (string.IsNullOrEmpty(path))
                return;

            AssetDatabase.CopyAsset(catalog.templateScenePath, path);
            var id = Path.GetFileNameWithoutExtension(path);
            var prefabPath = $"Assets/Maps/Hospital/Prefabs/{id}.prefab";
            ArrayUtility.Add(ref catalog.sections, new HospitalSectionEntry
            {
                id = id,
                owner = "unassigned",
                sectionScenePath = path,
                prefabPath = prefabPath,
                alreadyInGlueScene = false,
                glueParentOffset = Vector3.zero,
                loadAdditivelyOnGlue = true
            });
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            OpenSingle(path);
            Debug.Log(
                $"Created {path}. Edit this scene / its prefab. It loads additively onto HospitalMap; do not paste into SampleScene or HospitalMap YAML. Register the prefab path on the catalog entry when you have one.");
        }

        [MenuItem(Menu + "Rebuild Owner Scenes From Prefabs", false, 80)]
        public static void RebuildOwnerScenesFromPrefabs()
        {
            var catalog = LoadCatalog();
            EnsureFolders();
            EnsureTemplate(catalog);

            var glueWasOpen = SceneManager.GetActiveScene().path == catalog.glueScenePath;
            foreach (var section in catalog.sections)
            {
                if (section == null || string.IsNullOrEmpty(section.sectionScenePath))
                    continue;
                if (string.IsNullOrEmpty(section.prefabPath) || !File.Exists(section.prefabPath))
                {
                    Debug.LogWarning($"Skip {section.id}: missing prefab {section.prefabPath}");
                    continue;
                }

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(section.prefabPath);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var root = new GameObject(section.id);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                instance.name = Path.GetFileNameWithoutExtension(section.prefabPath);
                root.transform.position = section.glueParentOffset;
                Directory.CreateDirectory(Path.GetDirectoryName(section.sectionScenePath) ?? HospitalSectionCatalog.SectionsFolder);
                EditorSceneManager.SaveScene(scene, section.sectionScenePath);
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (glueWasOpen)
                OpenSingle(catalog.glueScenePath);
            Debug.Log("Rebuilt owner section scenes. HospitalMap.unity was not modified.");
        }

        [MenuItem(Menu + "Ensure Catalog Asset", false, 81)]
        public static HospitalSectionCatalog LoadCatalog()
        {
            EnsureFolders();
            var catalog = AssetDatabase.LoadAssetAtPath<HospitalSectionCatalog>(HospitalSectionCatalog.DefaultAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<HospitalSectionCatalog>();
                catalog.glueScenePath = HospitalSectionCatalog.GlueScenePath;
                catalog.templateScenePath = HospitalSectionCatalog.TemplateScenePath;
                catalog.sections = DefaultSections();
                AssetDatabase.CreateAsset(catalog, HospitalSectionCatalog.DefaultAssetPath);
                AssetDatabase.SaveAssets();
            }
            else if (catalog.sections == null || catalog.sections.Length == 0)
            {
                catalog.sections = DefaultSections();
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }
            return catalog;
        }

        static HospitalSectionEntry[] DefaultSections()
        {
            return new[]
            {
                Entry("Floor1", "Assets/Maps/Hospital/Prefabs/Floor1.prefab", Vector3.zero, true),
                Entry("Floor2", "Assets/Maps/Hospital/Prefabs/Floor2.prefab", Vector3.zero, true),
                Entry("Basement", "Assets/Maps/Hospital/Prefabs/Basement.prefab", new Vector3(-604.8175f, -3.7320926f, -1572.826f), true),
                Entry("Archive", "Assets/Maps/Hospital/Prefabs/Archive.prefab", new Vector3(-610.3804f, -1.9690378f, -1580.0068f), true),
                Entry("ToiletKitchen", "Assets/Maps/Hospital/Prefabs/ToiletKitchen.prefab", Vector3.zero, true),
            };
        }

        static HospitalSectionEntry Entry(string id, string prefab, Vector3 offset, bool inGlue)
        {
            return new HospitalSectionEntry
            {
                id = id,
                owner = "unassigned",
                sectionScenePath = $"{HospitalSectionCatalog.SectionsFolder}/{id}.unity",
                prefabPath = prefab,
                alreadyInGlueScene = inGlue,
                glueParentOffset = offset,
                loadAdditivelyOnGlue = !inGlue
            };
        }

        static void OpenSectionById(string id)
        {
            var catalog = LoadCatalog();
            foreach (var section in catalog.sections)
            {
                if (section == null || section.id != id)
                    continue;
                if (!File.Exists(section.sectionScenePath))
                    RebuildOwnerScenesFromPrefabs();
                OpenSingle(section.sectionScenePath);
                return;
            }
            Debug.LogError($"No catalog entry named {id}.");
        }

        static void OpenSingle(string path)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }

        static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Maps"))
                AssetDatabase.CreateFolder("Assets", "Maps");
            if (!AssetDatabase.IsValidFolder("Assets/Maps/Hospital"))
                AssetDatabase.CreateFolder("Assets/Maps", "Hospital");
            if (!AssetDatabase.IsValidFolder(HospitalSectionCatalog.SectionsFolder))
                AssetDatabase.CreateFolder("Assets/Maps/Hospital", "Sections");
        }

        static void EnsureTemplate(HospitalSectionCatalog catalog)
        {
            if (File.Exists(catalog.templateScenePath))
                return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("SectionRoot");
            var note = new GameObject("_README");
            note.transform.SetParent(root.transform, false);
            EditorSceneManager.SaveScene(scene, catalog.templateScenePath);
        }
    }
}
