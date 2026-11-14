using System;
using System.Collections.Generic;
using System.CodeDom.Compiler;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SLG.Editor.UI.Binding
{
    public static class UIBindingCandidates
    {
        public sealed class Candidate
        {
            public bool selected;
            public Object target;
            public string fieldName;
            public string typeName;
        }

        public static List<Candidate> Scan(UIBindingManifest manifest)
        {
            if (!manifest || !manifest.prefab) throw new ArgumentException("请先选择目标 Prefab。");
            var names = new HashSet<string>(manifest.entries.Select(e => e.fieldName), StringComparer.Ordinal);
            var result = new List<Candidate>();
            foreach (var component in manifest.prefab.GetComponentsInChildren<Component>(true))
            {
                if (!component || !(component is Graphic || component is Selectable || component is ScrollRect) ||
                    manifest.entries.Any(e => e.target == component)) continue;
                string prefix = component is Button ? "btn" : component is TMP_Text || component is Text ? "txt" :
                    component is Image || component is RawImage ? "img" : component is Toggle ? "toggle" :
                    component is Slider ? "slider" : component is ScrollRect ? "scroll" : "ui";
                string name = Regex.Replace(component.name, @"^(Btn|Txt|Img|Button|Text|Image)[_\s-]*", "", RegexOptions.IgnoreCase);
                name = Regex.Replace(name, @"[^A-Za-z0-9_]", "");
                if (string.IsNullOrEmpty(name)) name = component.GetType().Name;
                name = prefix + char.ToUpperInvariant(name[0]) + name.Substring(1);
                string unique = name;
                for (int suffix = 2; !names.Add(unique); suffix++) unique = name + suffix;
                result.Add(new Candidate { target = component, fieldName = unique,
                    typeName = UIBindingGenerator.TypeName(component is TMP_Text ? typeof(TMP_Text) : component.GetType()) });
            }
            return result;
        }

        public static void AddSelected(UIBindingManifest manifest, IEnumerable<Candidate> candidates)
        {
            var entries = candidates.Where(c => c.selected).Select(c => new UIBindingManifest.Entry {
                id = Guid.NewGuid().ToString("N"), fieldName = c.fieldName, target = c.target, typeName = c.typeName
            }).ToList();
            if (entries.Count == 0) return;
            var draft = Object.Instantiate(manifest);
            try
            {
                draft.entries.AddRange(entries);
                UIBindingGenerator.Validate(draft);
            }
            finally { Object.DestroyImmediate(draft); }
            Undo.RecordObject(manifest, "确认新增 UI 绑定");
            manifest.entries.AddRange(entries);
            EditorUtility.SetDirty(manifest);
            AssetDatabase.SaveAssetIfDirty(manifest);
            UIBindingAutoSync.NotifyAssets(new[] { AssetDatabase.GetAssetPath(manifest) });
        }

        // For another prefab/variant using the same script: import only generated fields, preserving the contract.
        public static void ImportExisting(UIBindingManifest manifest)
        {
            if (!manifest || !manifest.prefab || !manifest.script || manifest.script.GetClass() == null)
                throw new ArgumentException("请先选择 Prefab 和已编译的业务脚本。");
            var owner = manifest.prefab.GetComponent(manifest.script.GetClass());
            if (!owner) throw new ArgumentException("Prefab 根节点没有目标业务组件。");
            using var serialized = new SerializedObject(owner);
            var candidates = new List<Candidate>();
            foreach (var field in owner.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (field.GetCustomAttribute<GeneratedCodeAttribute>()?.Tool != UIBindingGenerator.ToolName ||
                    manifest.entries.Any(e => e.fieldName == field.Name)) continue;
                var property = serialized.FindProperty(field.Name);
                candidates.Add(new Candidate { selected = true, fieldName = field.Name,
                    typeName = UIBindingGenerator.TypeName(field.FieldType), target = property?.objectReferenceValue });
            }
            AddSelected(manifest, candidates);
        }
    }

}
