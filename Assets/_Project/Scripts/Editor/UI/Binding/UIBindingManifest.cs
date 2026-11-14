using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SLG.Editor.UI.Binding
{
    [CreateAssetMenu(menuName = "SLG/UI/Binding Manifest", fileName = "UIBindingManifest")]
    public sealed class UIBindingManifest : ScriptableObject
    {
        public GameObject prefab;
        public MonoScript script;
        public bool autoSync = true;
        public List<Entry> entries = new();
        [HideInInspector] public List<Snapshot> lastBindings = new();

        [Serializable]
        public sealed class Entry
        {
            [HideInInspector] public string id;
            public string fieldName;
            public Object target;
            public string typeName;
        }

        [Serializable]
        public sealed class Snapshot
        {
            public string id;
            public string fieldName;
            public string typeName;
            public string targetId;
            public string targetPath;
        }
    }
}
