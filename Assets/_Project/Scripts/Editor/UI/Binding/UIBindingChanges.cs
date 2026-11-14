using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SLG.Editor.UI.Binding
{
    /// <summary>Binding identity belongs to the field; Unity GUID/fileID identifies its target.</summary>
    public static class UIBindingChanges
    {
        public sealed class Report
        {
            public readonly List<string> Changes = new();
            public readonly List<string> Errors = new();
            public override string ToString() => string.Join("\n", Errors.Concat(Changes));
        }

        public static void EnsureIds(UIBindingManifest manifest)
        {
            bool changed = false;
            foreach (var entry in manifest.entries)
                if (entry != null && string.IsNullOrEmpty(entry.id))
                {
                    entry.id = Guid.NewGuid().ToString("N");
                    changed = true;
                }
            if (changed) EditorUtility.SetDirty(manifest);
        }

        public static string TargetId(Object target)
        {
            if (!target || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(target, out string guid, out long id)) return "";
            return guid + ":" + id;
        }

        // Sibling indices disambiguate names for display only. They are never persisted as identity.
        public static string TargetPath(Object target)
        {
            var node = UIBindingGenerator.TargetObject(target);
            if (!node) return "(missing)";
            var parts = new Stack<string>();
            for (var current = node.transform; current; current = current.parent)
                parts.Push(current.name + "[" + current.GetSiblingIndex() + "]");
            return string.Join("/", parts) + " / " + target.GetType().Name;
        }

        public static Report Analyze(UIBindingManifest manifest)
        {
            var report = new Report();
            foreach (var previous in manifest.lastBindings)
            {
                var entry = manifest.entries.Find(e => e != null && e.id == previous.id);
                if (entry == null)
                {
                    report.Errors.Add($"删除字段 {previous.fieldName}：业务引用和序列化数据需要人工迁移，已阻止覆盖。");
                    continue;
                }
                if (entry.fieldName != previous.fieldName)
                    report.Errors.Add($"字段改名 {previous.fieldName} → {entry.fieldName}：请先规划业务引用及序列化迁移，已阻止覆盖。");
                if (entry.typeName != previous.typeName)
                    report.Errors.Add($"字段 {entry.fieldName} 类型改变：{previous.typeName} → {entry.typeName}，已阻止覆盖。");
                if (!entry.target)
                    report.Errors.Add($"组件丢失 {entry.fieldName}，原位置：{previous.targetPath}。请选择替代组件或人工迁移字段。");
                else if (TargetId(entry.target) != previous.targetId)
                    report.Changes.Add($"替换引用 {entry.fieldName}：{previous.targetPath} → {TargetPath(entry.target)}；保留业务字段名。");
                else if (TargetPath(entry.target) != previous.targetPath)
                    report.Changes.Add($"节点改名或移动 {entry.fieldName}：{previous.targetPath} → {TargetPath(entry.target)}；对象身份未变。");
            }
            foreach (var entry in manifest.entries)
                if (entry != null && !manifest.lastBindings.Any(s => !string.IsNullOrEmpty(entry.id) && s.id == entry.id))
                    report.Changes.Add("新增 / 首次记录：" + entry.fieldName);
            return report;
        }

        public static void RecordSuccess(UIBindingManifest manifest)
        {
            EnsureIds(manifest);
            var snapshots = manifest.entries.Select(e => new UIBindingManifest.Snapshot {
                id = e.id, fieldName = e.fieldName, typeName = e.typeName,
                targetId = TargetId(e.target), targetPath = TargetPath(e.target)
            }).ToList();
            // Do not dirty a manifest on an unchanged re-run.
            if (JsonUtility.ToJson(new SnapshotList { items = manifest.lastBindings }) ==
                JsonUtility.ToJson(new SnapshotList { items = snapshots })) return;
            manifest.lastBindings = snapshots;
            EditorUtility.SetDirty(manifest);
            if (EditorUtility.IsPersistent(manifest)) AssetDatabase.SaveAssetIfDirty(manifest);
        }

        [Serializable] private sealed class SnapshotList { public List<UIBindingManifest.Snapshot> items; }

        public static string TypeAfterSelection(string existing, Object target)
        {
            // Replacing TMP_Text with another TextMeshProUGUI must not change the public field contract.
            if (!string.IsNullOrEmpty(existing)) return existing;
            return target ? UIBindingGenerator.TypeName(target.GetType()) : "";
        }
    }
}
