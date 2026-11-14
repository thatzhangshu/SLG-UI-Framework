using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SLG.Editor.UI.Binding
{
    [InitializeOnLoad]
    public static class UIBindingPipeline
    {
        private static UIBindingJobStore Store => UIBindingJobStore.instance;
        public static bool IsPending => Store.Current != null && !Store.Current.failed;
        public static bool HasFailedJob => Store.Current != null && Store.Current.failed;
        public static string Status => Store.Status;
        private static double started;

        static UIBindingPipeline()
        {
            if (IsPending) Subscribe();
        }

        public static void GenerateAndBind(UIBindingManifest manifest)
        {
            if (IsPending) throw new InvalidOperationException("请等待当前绑定任务完成。");
            if (HasFailedJob) throw new InvalidOperationException("有失败任务待处理，请先重试，或清除任务后按当前配置重新生成。");
            EnsureEditable();
            string path = AssetDatabase.GetAssetPath(manifest);
            if (string.IsNullOrEmpty(path) || !path.Contains("/Editor/"))
                throw new ArgumentException("请先将绑定配置保存为 Editor 文件夹下的资产。");
            var group = UIBindingProject.GroupFor(manifest);
            UIBindingProject.ValidateGroup(group);
            foreach (var item in group)
            {
                string itemPath = AssetDatabase.GetAssetPath(item);
                if (string.IsNullOrEmpty(itemPath) || !itemPath.Contains("/Editor/"))
                    throw new ArgumentException("组内配置必须保存到 Editor 目录：" + itemPath);
                UIBindingChanges.EnsureIds(item);
                UIBindingGenerator.CheckChanges(item);
                EnsurePrefabSaved(item);
            }
            foreach (var item in group)
            {
                if (EditorUtility.IsDirty(item)) AssetDatabase.SaveAssetIfDirty(item);
            }
            var job = new UIBindingJobStore.Job
            {
                targets = group.Select(m => new UIBindingJobStore.Target {
                    manifestGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m)), signature = Signature(m)
                }).ToArray(),
                source = UIBindingGenerator.BuildSource(manifest)
            };
            Store.Set(job, "生成绑定代码，等待 Unity 编译后填写引用……");
            try
            {
                bool changed = UIBindingGenerator.WriteSource(manifest);
                if (!changed && group.All(FieldsCompiled) && !EditorUtility.scriptCompilationFailed)
                {
                    bool bound = false;
                    foreach (var item in group) bound |= Bind(item);
                    EndJob(bound ? "绑定成功，已更新 Prefab 引用。" : "绑定已是最新，代码和 Prefab 均无需修改。");
                    return;
                }
                Subscribe();
                AssetDatabase.ImportAsset(UIBindingGenerator.OutputPath(manifest), ImportAssetOptions.ForceUpdate);
            }
            catch (Exception error) { FailJob(error.Message); throw; }
        }

        private static void Subscribe()
        {
            started = EditorApplication.timeSinceStartup;
            EditorApplication.update -= CompletePending;
            EditorApplication.update += CompletePending;
        }

        public static void Retry()
        {
            EnsureEditable();
            if (!HasFailedJob) throw new InvalidOperationException("没有可重试的失败任务。");
            if (EditorUtility.scriptCompilationFailed) throw new InvalidOperationException("请先修复 Console 中的编译错误，等待编译成功后再重试。");
            ValidateJob(Store.Current);
            Store.Current.failed = false;
            Store.Set(Store.Current, "正在重试原任务……");
            Subscribe();
        }

        public static void DiscardFailedJob()
        {
            if (!HasFailedJob) throw new InvalidOperationException("只能清除失败任务。");
            EndJob("已清除失败任务记录。现有代码和 Prefab 保留，可检查当前配置后重新生成。");
        }

        private static System.Collections.Generic.List<UIBindingManifest> ValidateJob(UIBindingJobStore.Job job)
        {
            if (job.targets == null || job.targets.Length == 0) throw new InvalidOperationException("任务格式不完整，请清除后重新生成。");
            var group = new System.Collections.Generic.List<UIBindingManifest>();
            foreach (var target in job.targets)
            {
                var manifest = AssetDatabase.LoadAssetAtPath<UIBindingManifest>(AssetDatabase.GUIDToAssetPath(target.manifestGuid));
                if (!manifest || Signature(manifest) != target.signature)
                    throw new InvalidOperationException("等待期间配置已改变。请清除失败任务，检查当前配置后重新生成。");
                group.Add(manifest);
            }
            var currentGroup = UIBindingProject.GroupFor(group[0]);
            if (currentGroup.Count != group.Count || currentGroup.Any(m => !group.Contains(m)))
                throw new InvalidOperationException("同脚本的 Prefab 配置集合已改变，请清除任务后重新生成。");
            UIBindingProject.ValidateGroup(group);
            string output = UIBindingGenerator.OutputPath(group[0]);
            if (!File.Exists(output) || File.ReadAllText(output).Replace("\r\n", "\n") != job.source)
                throw new InvalidOperationException("等待期间生成文件已改变。请清除失败任务，检查后重新生成。");
            return group;
        }

        private static void CompletePending()
        {
            if (!IsPending)
            {
                EditorApplication.update -= CompletePending;
                return;
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) return;
            try
            {
                if (EditorUtility.scriptCompilationFailed)
                    throw new InvalidOperationException("脚本编译失败。任务已保留，修复 Console 中的错误后点击“重试失败任务”。");
                var group = ValidateJob(Store.Current);
                if (group.Any(HasUnsavedStage)) return;
                if (!group.All(FieldsCompiled))
                {
                    if (EditorApplication.timeSinceStartup - started > 120)
                        throw new InvalidOperationException("等待编译超时，请检查 Console 后重新生成。");
                    return;
                }
                foreach (var item in group) UIBindingGenerator.CheckChanges(item);
                foreach (var item in group) Bind(item);
                EndJob("编译完成，Prefab 组件引用已绑定并保存。");
            }
            catch (Exception error)
            {
                FailJob(error.Message);
                Debug.LogError("[UI Binding] " + error.Message);
            }
        }

        private static void EndJob(string status)
        {
            Store.Set(null, status);
            EditorApplication.update -= CompletePending;
        }

        private static void FailJob(string message)
        {
            if (Store.Current != null) Store.Current.failed = true;
            Store.Set(Store.Current, "绑定失败（任务已保留）：" + message);
            EditorApplication.update -= CompletePending;
        }

        private static string Signature(UIBindingManifest manifest)
        {
            var text = new StringBuilder();
            text.Append(AssetDatabase.GetAssetPath(manifest.prefab)).Append('|');
            text.Append(AssetDatabase.GetAssetPath(manifest.script)).Append('|');
            foreach (var entry in manifest.entries)
            {
                if (entry == null) { text.AppendLine("null"); continue; }
                text.Append(entry.id).Append('|').Append(entry.fieldName).Append('|').Append(entry.typeName).Append('|').Append(UIBindingChanges.TargetId(entry.target)).AppendLine();
            }
            return text.ToString();
        }

        public static bool FieldsCompiled(UIBindingManifest manifest)
        {
            var ownerType = manifest.script.GetClass();
            if (ownerType == null) return false;
            foreach (var entry in manifest.entries)
            {
                var field = ownerType.GetField(entry.fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field == null || field.FieldType != UIBindingGenerator.FieldType(entry)) return false;
            }
            return true;
        }

        private static void EnsureEditable()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("请在编辑模式并等待导入、编译完成后执行。");
        }

        public static bool HasUnsavedStage(UIBindingManifest manifest)
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            return stage != null && stage.assetPath == AssetDatabase.GetAssetPath(manifest.prefab) && stage.scene.isDirty;
        }

        private static void EnsurePrefabSaved(UIBindingManifest manifest)
        {
            if (HasUnsavedStage(manifest)) throw new InvalidOperationException("请先保存当前 Prefab 的修改，再填写引用。");
        }

        public static bool Bind(UIBindingManifest manifest)
        {
            EnsureEditable();
            var ownerType = UIBindingGenerator.Validate(manifest);
            UIBindingGenerator.CheckChanges(manifest);
            UIBindingProject.ValidateGroup(UIBindingProject.GroupFor(manifest));
            EnsurePrefabSaved(manifest);
            if (!FieldsCompiled(manifest)) throw new InvalidOperationException("生成字段尚未编译。");
            string path = AssetDatabase.GetAssetPath(manifest.prefab);
            // Write a separate prefab-content scene. Unity refreshes a clean open PrefabStage on asset import.
            // Never dirty or force-save the user's editing scene, and never call internal PrefabStage APIs.
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var owner = root.GetComponent(ownerType);
                using var serialized = new SerializedObject(owner);
                serialized.Update();
                bool changed = false;
                foreach (var entry in manifest.entries)
                {
                    var property = serialized.FindProperty(entry.fieldName);
                    if (property == null || property.propertyType != SerializedPropertyType.ObjectReference)
                        throw new InvalidOperationException("字段不可序列化：" + entry.fieldName);
                    Object target = ResolveTarget(manifest, root, entry.target);
                    if (!target || !UIBindingGenerator.FieldType(entry).IsInstanceOfType(target))
                        throw new InvalidOperationException("无法在 Prefab 内容中定位组件：" + entry.fieldName);
                    if (property.objectReferenceValue == target) continue;
                    property.objectReferenceValue = target;
                    changed = true;
                }
                if (!changed) { UIBindingChanges.RecordSuccess(manifest); return false; }
                serialized.ApplyModifiedPropertiesWithoutUndo();
                if (PrefabUtility.IsPartOfPrefabInstance(owner)) PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
                if (!success) throw new IOException("Prefab 保存失败：" + path);
                UIBindingChanges.RecordSuccess(manifest);
                return true;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static Object ResolveTarget(UIBindingManifest manifest, GameObject loadedRoot, Object original)
        {
            // Derive indices from the current asset on each bind; duplicate node names are allowed.
            var source = UIBindingGenerator.TargetObject(original).transform;
            var indices = new Stack<int>();
            while (source != manifest.prefab.transform)
            {
                indices.Push(source.GetSiblingIndex());
                source = source.parent;
            }
            var destination = loadedRoot.transform;
            while (indices.Count > 0) destination = destination.GetChild(indices.Pop());
            if (original is GameObject) return destination.gameObject;
            var components = UIBindingGenerator.TargetObject(original).GetComponents(original.GetType());
            int index = Array.IndexOf(components, original);
            var loaded = destination.GetComponents(original.GetType());
            return index >= 0 && index < loaded.Length ? loaded[index] : null;
        }
    }
}
