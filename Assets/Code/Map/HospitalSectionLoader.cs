using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deadlock.Map
{
    /// <summary>
    /// Loads extra hospital sections additively. Do not attach this to HospitalMap
    /// for floors that are already in the glue scene — that would duplicate geometry.
    /// Put it on a bootstrap object, or use Deadlock/Hospital Map editor menus.
    /// </summary>
    public class HospitalSectionLoader : MonoBehaviour
    {
        public HospitalSectionCatalog catalog;
        public bool loadOnAwake = true;

        void Awake()
        {
            if (loadOnAwake)
                LoadExtras();
        }

        public void LoadExtras()
        {
            if (catalog == null || catalog.sections == null)
                return;

            foreach (var section in catalog.sections)
            {
                if (section == null || !section.loadAdditivelyOnGlue)
                    continue;
                if (string.IsNullOrEmpty(section.sectionScenePath))
                    continue;
                if (section.alreadyInGlueScene)
                    continue;
                if (SceneIsLoaded(section.sectionScenePath))
                    continue;
                SceneManager.LoadScene(section.sectionScenePath, LoadSceneMode.Additive);
            }
        }

        static bool SceneIsLoaded(string path)
        {
            var name = System.IO.Path.GetFileNameWithoutExtension(path);
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.path == path || scene.name == name)
                    return true;
            }
            return false;
        }
    }
}
