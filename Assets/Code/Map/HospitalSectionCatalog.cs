using System;
using UnityEngine;

namespace Deadlock.Map
{
    [Serializable]
    public class HospitalSectionEntry
    {
        public string id;
        public string owner;
        public string sectionScenePath;
        public string prefabPath;
        [Tooltip("Already instanced inside HospitalMap.unity — do not load this scene additively on top of the glue scene.")]
        public bool alreadyInGlueScene = true;
        public Vector3 glueParentOffset;
        [Tooltip("Load this section additively onto HospitalMap (new wings only).")]
        public bool loadAdditivelyOnGlue;
    }

    [CreateAssetMenu(fileName = "HospitalSectionCatalog", menuName = "Deadlock/Hospital Section Catalog")]
    public class HospitalSectionCatalog : ScriptableObject
    {
        public const string DefaultAssetPath = "Assets/Maps/Hospital/HospitalSectionCatalog.asset";
        public const string GlueScenePath = "Assets/Maps/Hospital/HospitalMap.unity";
        public const string TemplateScenePath = "Assets/Maps/Hospital/Sections/Section_Template.unity";
        public const string SectionsFolder = "Assets/Maps/Hospital/Sections";

        public string glueScenePath = GlueScenePath;
        public string templateScenePath = TemplateScenePath;
        public HospitalSectionEntry[] sections;
    }
}
