using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SLG.Editor.UI.Binding
{
    [InitializeOnLoad]
    public static class UIBindingAutoSync
    {
        private const string BatchKey = "SLG.UIBinding.AllowBatchAutomation";
        private static UIBindingQueue Store => UIBindingQueue.instance;
        private static double lastChange;
        private static bool processing;
        public static bool Enabled => UIBindingSettings.instance.enabled;
        public static bool HasQueuedWork => Store.rescanAll || Store.paths.Count > 0 || Store.manifests.Count > 0;
        public static string Status => $"自动同步：{(Enabled ? "开启" : "关闭")}；待检查资产 {Store.paths.Count}，待同步配置 {Store.manifests.Count}";
        public static IReadOnlyList<string> Errors => Store.errors;
        private static bool Allowed => !Application.isBatchMode || SessionState.GetBool(BatchKey, false);

        static UIBindingAutoSync()
        {
            EditorApplication.update += Tick;
            PrefabStage.prefabSaved += root => NotifyAssets(new[] { PrefabStageUtility.GetCurrentPrefabStage()?.assetPath });
            EditorApplication.delayCall += () => { if (Enabled && Allowed) EnqueueAll(); };
        }

        // CI validation stays read-only. Integration tests explicitly enable real callbacks in batch mode.
        public static void AllowBatchProcessing(bool enabled) => SessionState.SetBool(BatchKey, enabled);

        public static void SetEnabled(bool enabled)
        {
            UIBindingSettings.instance.SetEnabled(enabled);
            if (enabled && Allowed) EnqueueAll();
            else ClearQueue();
        }

        public static void ClearQueue()
        {
            Store.paths.Clear();
            Store.manifests.Clear();
            Store.errors.Clear();
            Store.rescanAll = false;
            Store.Flush();
        }

        public static void NotifyAssets(IEnumerable<string> paths)
        {
            if (!Enabled || !Allowed) return;
            bool changed = false;
            foreach (string path in paths)
            {
                if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal) ||
                    !(path.EndsWith(".prefab") || path.EndsWith(".asset") || path.EndsWith(".cs"))) continue;
                if (!Store.paths.Contains(path)) { Store.paths.Add(path); changed = true; }
            }
            lastChange = EditorApplication.timeSinceStartup;
            if (changed) Store.Flush();
        }

        public static void EnqueueAll()
        {
            foreach (var manifest in UIBindingProject.FindAll().Where(m => m.autoSync)) Enqueue(manifest);
            Store.errors.Clear();
            Store.Flush();
            lastChange = EditorApplication.timeSinceStartup;
        }

        public static void RequestFullScan()
        {
            if (!Enabled || !Allowed) return;
            Store.rescanAll = true;
            Store.Flush();
            lastChange = EditorApplication.timeSinceStartup;
        }

        private static void Enqueue(UIBindingManifest manifest)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(manifest));
            if (!Store.manifests.Contains(guid)) Store.manifests.Add(guid);
        }

        private static void Tick()
        {
            if (!Enabled || !Allowed || processing || !HasQueuedWork || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer || UIBindingPipeline.IsPending || UIBindingPipeline.HasFailedJob ||
                EditorUtility.scriptCompilationFailed || EditorApplication.timeSinceStartup - lastChange < .35) return;
            processing = true;
            try
            {
                if (Store.paths.Count > 0 || Store.rescanAll)
                {
                    bool all = Store.rescanAll;
                    Store.rescanAll = false;
                    var paths = new HashSet<string>(Store.paths, StringComparer.Ordinal);
                    Store.paths.Clear();
                    foreach (var item in UIBindingProject.FindAll().Where(m => m.autoSync))
                    {
                        string prefabPath = AssetDatabase.GetAssetPath(item.prefab);
                        if (all || paths.Contains(AssetDatabase.GetAssetPath(item)) || paths.Contains(AssetDatabase.GetAssetPath(item.script)) ||
                            (item.script && paths.Contains(UIBindingGenerator.OutputPath(item))) ||
                            (!string.IsNullOrEmpty(prefabPath) && AssetDatabase.GetDependencies(prefabPath).Any(paths.Contains))) Enqueue(item);
                    }
                    Store.Flush();
                }
                foreach (string guid in Store.manifests.ToArray())
                {
                    var manifest = AssetDatabase.LoadAssetAtPath<UIBindingManifest>(AssetDatabase.GUIDToAssetPath(guid));
                    if (!manifest || !manifest.autoSync) { Store.manifests.Remove(guid); Store.Flush(); continue; }
                    var group = UIBindingProject.GroupFor(manifest);
                    if (group.Any(m => EditorUtility.IsDirty(m) || UIBindingPipeline.HasUnsavedStage(m))) continue;
                    // Remove before executing: imports caused by this run can enqueue a fresh check.
                    foreach (var item in group) Store.manifests.Remove(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(item)));
                    string prefix = AssetDatabase.GetAssetPath(manifest.script) + ": ";
                    try
                    {
                        UIBindingProject.ValidateGroup(group);
                        if (!group.All(UIBindingProject.IsCurrent)) UIBindingPipeline.GenerateAndBind(manifest);
                        Store.errors.RemoveAll(e => e.StartsWith(prefix, StringComparison.Ordinal));
                    }
                    catch (Exception error)
                    {
                        string message = prefix + error.Message;
                        if (!Store.errors.Contains(message)) Debug.LogWarning("[UI Binding Auto] " + message, manifest);
                        Store.errors.RemoveAll(e => e.StartsWith(prefix, StringComparison.Ordinal));
                        Store.errors.Add(message);
                    }
                    Store.Flush();
                    break; // one script group per update, compilation may start here
                }
            }
            finally { processing = false; }
        }
    }

    public sealed class UIBindingAssetPostprocessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            UIBindingAutoSync.NotifyAssets(imported.Concat(deleted).Concat(moved).Concat(movedFrom));
            if (deleted.Concat(movedFrom).Any(p => p.EndsWith(".prefab") || p.EndsWith(".asset") || p.EndsWith(".cs")))
                UIBindingAutoSync.RequestFullScan();
        }
    }
}
