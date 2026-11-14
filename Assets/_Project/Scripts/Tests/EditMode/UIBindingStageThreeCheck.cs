using System;
using System.IO;
using System.Linq;
using SLG.Editor.UI.Binding;
using UnityEditor;
using UnityEngine;

namespace SLG.Tests.EditMode
{
    /// <summary>Isolated real compiler/reload integration. Run without -quit.</summary>
    [InitializeOnLoad]
    public static class UIBindingStageThreeCheck
    {
        private const string State = "SLG.Binding3.Check";
        private const string Recovery = "SLG.Binding3.Recovery";
        private const string Error = "SLG.Binding3.Error";
        private const string Folder = "Assets/__UIBindingStage3Check";
        private const string Script = Folder + "/UIBindingCompileProbe.cs";
        private const string Broken = Folder + "/ExpectedError.cs";
        private const string ManifestA = Folder + "/Editor/A.asset";
        private const string ManifestB = Folder + "/Editor/B.asset";
        private static double started;

        static UIBindingStageThreeCheck()
        {
            started = EditorApplication.timeSinceStartup;
            if (!string.IsNullOrEmpty(SessionState.GetString(State, ""))) EditorApplication.update += Tick;
        }

        public static void SetupSamples()
        {
            UIBindingAutoSync.AllowBatchProcessing(false);
            UIBindingAutoSync.SetEnabled(true);
            SessionState.SetString(Error, "");
            Begin("setup");
        }

        public static void Run() => Start(false);
        public static void RunWithRecovery() => Start(true);
        private static void Start(bool recovery)
        {
            if (AssetDatabase.IsValidFolder(Folder) || UIBindingPipeline.IsPending || UIBindingPipeline.HasFailedJob)
                throw new InvalidOperationException("Check requires clean tasks and an unused temporary folder.");
            SessionState.SetBool(Recovery, recovery);
            SessionState.SetString(Error, "");
            UIBindingAutoSync.AllowBatchProcessing(false);
            UIBindingAutoSync.ClearQueue();
            AssetDatabase.CreateFolder("Assets", "__UIBindingStage3Check");
            AssetDatabase.CreateFolder(Folder, "Editor");
            File.WriteAllText(Script, "public partial class UIBindingCompileProbe : UnityEngine.MonoBehaviour { }\n");
            Begin("create");
            AssetDatabase.Refresh();
        }

        private static void Begin(string state)
        {
            Directory.CreateDirectory("Logs/UIBinding-Stage3");
            SessionState.SetString(State, state);
            started = EditorApplication.timeSinceStartup;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private static UIBindingManifest Load(string path) => AssetDatabase.LoadAssetAtPath<UIBindingManifest>(path);

        private static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            string state = SessionState.GetString(State, "");
            if (string.IsNullOrEmpty(state)) return;
            if (EditorApplication.timeSinceStartup - started > 180) { Fail("Timed out in " + state); return; }
            try
            {
                if (state == "setup")
                {
                    if (UIBindingPipeline.HasFailedJob) throw new Exception(UIBindingPipeline.Status);
                    if (UIBindingPipeline.IsPending) return;
                    var stale = UIBindingProject.FindAll().FirstOrDefault(m => !UIBindingProject.IsCurrent(m));
                    if (stale) { UIBindingPipeline.GenerateAndBind(stale); return; }
                    UIBindingProject.ValidateAll();
                    Finish("setup");
                    return;
                }
                if (state == "cleanup") { Finish(SessionState.GetBool(Recovery, false) ? "recovery" : "compilation"); return; }
                if (state == "create")
                {
                    var script = AssetDatabase.LoadAssetAtPath<MonoScript>(Script);
                    if (!script || script.GetClass() == null) return;
                    foreach (string name in new[] { "A", "B" })
                    {
                        var root = new GameObject(name, typeof(RectTransform));
                        root.AddComponent(script.GetClass());
                        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/" + name + ".prefab");
                        UnityEngine.Object.DestroyImmediate(root);
                        var manifest = ScriptableObject.CreateInstance<UIBindingManifest>();
                        manifest.prefab = prefab;
                        manifest.script = script;
                        manifest.entries.Add(new UIBindingManifest.Entry { fieldName = "rootRect", target = prefab.transform,
                            typeName = UIBindingGenerator.TypeName(typeof(RectTransform)) });
                        AssetDatabase.CreateAsset(manifest, Folder + "/Editor/" + name + ".asset");
                    }
                    File.Copy(Folder + "/A.prefab", "Logs/UIBinding-Stage3/compile-prefab-before.txt", true);
                    if (SessionState.GetBool(Recovery, false)) File.WriteAllText(Broken, "#error Expected binding recovery check\n");
                    SessionState.SetString(State, SessionState.GetBool(Recovery, false) ? "failure" : "waiting");
                    UIBindingPipeline.GenerateAndBind(Load(ManifestA));
                    AssetDatabase.Refresh();
                    return;
                }
                if (state == "failure")
                {
                    if (UIBindingPipeline.IsPending) return;
                    if (!UIBindingPipeline.HasFailedJob || !EditorUtility.scriptCompilationFailed) throw new Exception("Failed job was not retained.");
                    if (File.ReadAllText(Folder + "/A.prefab") != File.ReadAllText("Logs/UIBinding-Stage3/compile-prefab-before.txt"))
                        throw new Exception("Prefab changed while compilation failed.");
                    Debug.Log("[Binding3 Check] Real compiler failure retained; prefab unchanged.");
                    SessionState.SetString(State, "repair");
                    AssetDatabase.DeleteAsset(Broken);
                    AssetDatabase.Refresh();
                    return;
                }
                if (state == "repair")
                {
                    if (EditorUtility.scriptCompilationFailed) return;
                    if (!UIBindingPipeline.HasFailedJob) throw new Exception("Failed job lost across reload.");
                    var manifest = Load(ManifestA);
                    manifest.entries[0].fieldName = "unexpectedChange";
                    bool rejected = false;
                    try { UIBindingPipeline.Retry(); }
                    catch (InvalidOperationException) { rejected = true; }
                    finally { manifest.entries[0].fieldName = "rootRect"; }
                    if (!rejected) throw new Exception("Stale task was accepted.");
                    UIBindingPipeline.Retry();
                    SessionState.SetString(State, "waiting");
                    return;
                }
                if (state == "waiting")
                {
                    if (UIBindingPipeline.IsPending) return;
                    if (UIBindingPipeline.HasFailedJob) throw new Exception(UIBindingPipeline.Status);
                    VerifyBoth();
                    foreach (var manifest in new[] { Load(ManifestA), Load(ManifestB) })
                    {
                        manifest.entries.Add(new UIBindingManifest.Entry { fieldName = "rootNode", target = manifest.prefab,
                            typeName = UIBindingGenerator.TypeName(typeof(GameObject)) });
                        EditorUtility.SetDirty(manifest);
                    }
                    UIBindingAutoSync.AllowBatchProcessing(true);
                    UIBindingAutoSync.SetEnabled(true);
                    SessionState.SetString(State, "automatic");
                    AssetDatabase.SaveAssets();
                    return;
                }
                if (state == "automatic")
                {
                    if (UIBindingPipeline.IsPending || UIBindingAutoSync.HasQueuedWork) return;
                    if (UIBindingPipeline.HasFailedJob || UIBindingAutoSync.Errors.Count > 0) throw new Exception(UIBindingPipeline.Status + string.Join("\n", UIBindingAutoSync.Errors));
                    VerifyBoth();
                    using (var owner = new SerializedObject(Load(ManifestB).prefab.GetComponent(Load(ManifestB).script.GetClass())))
                        if (owner.FindProperty("rootNode")?.objectReferenceValue != Load(ManifestB).prefab) throw new Exception("Automatic compilation did not bind the new field.");
                    UIBindingProject.ValidateAll();
                    Debug.Log("[Binding3 Check] Two prefabs bound after real compilation; automatic queue survived reload; second run unchanged.");
                    Cleanup("");
                }
            }
            catch (Exception error) { Fail(error.ToString()); }
        }

        private static void VerifyBoth()
        {
            foreach (var manifest in new[] { Load(ManifestA), Load(ManifestB) })
            {
                if (!UIBindingProject.IsCurrent(manifest)) throw new Exception("Mapping is not current: " + manifest.name);
                using var owner = new SerializedObject(manifest.prefab.GetComponent(manifest.script.GetClass()));
                if (owner.FindProperty("rootRect")?.objectReferenceValue != manifest.prefab.transform) throw new Exception("Wrong prefab reference.");
            }
            string output = UIBindingGenerator.OutputPath(Load(ManifestA));
            var timestamp = File.GetLastWriteTimeUtc(output);
            UIBindingPipeline.GenerateAndBind(Load(ManifestA));
            if (UIBindingPipeline.IsPending || File.GetLastWriteTimeUtc(output) != timestamp) throw new Exception("Generation was not idempotent.");
        }

        private static void Fail(string error)
        {
            string state = SessionState.GetString(State, "");
            if (state == "setup" || state == "cleanup") { SessionState.SetString(Error, error); Finish("failed"); return; }
            Cleanup(error);
        }

        private static void Cleanup(string error)
        {
            SessionState.SetString(Error, error);
            UIBindingAutoSync.AllowBatchProcessing(false);
            UIBindingAutoSync.ClearQueue();
            if (UIBindingPipeline.HasFailedJob) UIBindingPipeline.DiscardFailedJob();
            SessionState.SetString(State, "cleanup");
            // Only the exact temporary folder created by Start.
            AssetDatabase.DeleteAsset(Folder);
            AssetDatabase.Refresh();
        }

        private static void Finish(string report)
        {
            string error = SessionState.GetString(Error, "");
            SessionState.EraseString(State);
            SessionState.EraseString(Error);
            SessionState.EraseBool(Recovery);
            EditorApplication.update -= Tick;
            File.WriteAllText("Logs/UIBinding-Stage3/" + report + "-check.txt", string.IsNullOrEmpty(error) ? "Passed" : error);
            if (!string.IsNullOrEmpty(error)) Debug.LogError(error);
            EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
        }
    }
}
