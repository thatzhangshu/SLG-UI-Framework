using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SLG.Editor.UI.Binding;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace SLG.Tests.EditMode
{
    public class UIBindingStageThreeTests
    {
        private const string Folder = "Assets/__UIBindingStage3Tests";
        private UIBindingManifest a;
        private bool enabledBefore;
        private bool prefabAutoSaveBefore;

        [SetUp]
        public void Setup()
        {
            enabledBefore = UIBindingAutoSync.Enabled;
            prefabAutoSaveBefore = EditorSettings.prefabModeAllowAutoSave;
            UIBindingAutoSync.AllowBatchProcessing(false);
            UIBindingAutoSync.ClearQueue();
            Assert.IsFalse(AssetDatabase.IsValidFolder(Folder));
            AssetDatabase.CreateFolder("Assets", "__UIBindingStage3Tests");
            AssetDatabase.CreateFolder(Folder, "Editor");
            var original = AssetDatabase.LoadAssetAtPath<UIBindingManifest>(UIBindingStageTwoSetup.ItemManifestPath);
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(original.prefab), Folder + "/A.prefab");
            a = Mapping("A", AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/A.prefab"), original.script);
            UIBindingPipeline.Bind(a);
        }

        [TearDown]
        public void Teardown()
        {
            UIBindingAutoSync.AllowBatchProcessing(false);
            UIBindingAutoSync.ClearQueue();
            EditorSettings.prefabModeAllowAutoSave = prefabAutoSaveBefore;
            if (UIBindingPipeline.HasFailedJob) UIBindingPipeline.DiscardFailedJob();
            StageUtility.GoToMainStage();
            AssetDatabase.DeleteAsset(Folder);
            UIBindingAutoSync.SetEnabled(enabledBefore);
        }

        private static UIBindingManifest Mapping(string name, GameObject prefab, MonoScript script)
        {
            var manifest = ScriptableObject.CreateInstance<UIBindingManifest>();
            manifest.prefab = prefab;
            manifest.script = script;
            AssetDatabase.CreateAsset(manifest, Folder + "/Editor/" + name + ".asset");
            UIBindingCandidates.ImportExisting(manifest);
            return manifest;
        }

        private UIBindingManifest CopyMapping(string name)
        {
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(a.prefab), Folder + "/" + name + ".prefab");
            return Mapping(name, AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/" + name + ".prefab"), a.script);
        }

        private static void ClearReference(UIBindingManifest manifest, string field)
        {
            Edit(manifest, (root, owner) => {
                owner.FindProperty(field).objectReferenceValue = null;
                owner.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        private static void Edit(UIBindingManifest manifest, Action<GameObject, SerializedObject> action)
        {
            string path = AssetDatabase.GetAssetPath(manifest.prefab);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                using var owner = new SerializedObject(root.GetComponent(manifest.script.GetClass()));
                action(root, owner);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [Test]
        public void SameScriptGroupHasCanonicalCodeAndIndependentReferences()
        {
            var b = CopyMapping("B");
            b.entries.Reverse();
            Assert.AreEqual(UIBindingGenerator.BuildSource(a), UIBindingGenerator.BuildSource(b));
            ClearReference(a, "btnClick");
            ClearReference(b, "btnClick");
            UIBindingPipeline.GenerateAndBind(a);
            Assert.IsTrue(UIBindingProject.IsCurrent(a));
            Assert.IsTrue(UIBindingProject.IsCurrent(b));
            Assert.AreNotEqual(a.entries.Single(e => e.fieldName == "btnClick").target, b.entries.Single(e => e.fieldName == "btnClick").target);
        }

        [TestCase("missing")]
        [TestCase("type")]
        [TestCase("duplicate")]
        public void ConflictingGroupFailsBeforeAnyWrite(string conflict)
        {
            var b = CopyMapping("B");
            string code = File.ReadAllText(UIBindingGenerator.OutputPath(a));
            string prefab = File.ReadAllText(AssetDatabase.GetAssetPath(a.prefab));
            if (conflict == "missing") b.entries.RemoveAt(0);
            if (conflict == "type") b.entries.Single(e => e.fieldName == "btnClick").typeName = UIBindingGenerator.TypeName(typeof(Component));
            if (conflict == "duplicate") b.prefab = a.prefab;
            Assert.Throws<ArgumentException>(() => UIBindingPipeline.GenerateAndBind(a));
            Assert.AreEqual(code, File.ReadAllText(UIBindingGenerator.OutputPath(a)));
            Assert.AreEqual(prefab, File.ReadAllText(AssetDatabase.GetAssetPath(a.prefab)));
            Assert.IsFalse(UIBindingPipeline.IsPending);
        }

        [Test]
        public void VariantWritesLocalOverrideAndLeavesBaseIntact()
        {
            string before = File.ReadAllText(AssetDatabase.GetAssetPath(a.prefab));
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(a.prefab);
            var buttonType = UIBindingGenerator.FieldType(a.entries.Single(e => e.fieldName == "btnClick"));
            var replacement = new GameObject("VariantButton", typeof(RectTransform));
            replacement.transform.SetParent(instance.transform, false);
            replacement.AddComponent(buttonType);
            GameObject variant;
            try { variant = PrefabUtility.SaveAsPrefabAsset(instance, Folder + "/Variant.prefab"); }
            finally { Object.DestroyImmediate(instance); }
            var b = Mapping("Variant", variant, a.script);
            b.entries.Single(e => e.fieldName == "btnClick").target = variant.transform.Find("VariantButton").GetComponent(buttonType);
            Assert.IsTrue(UIBindingPipeline.Bind(b));
            Assert.AreEqual(PrefabAssetType.Variant, PrefabUtility.GetPrefabAssetType(variant));
            Assert.IsTrue(UIBindingProject.IsCurrent(b));
            Assert.AreEqual(before, File.ReadAllText(AssetDatabase.GetAssetPath(a.prefab)));
            StringAssert.Contains("propertyPath: btnClick", File.ReadAllText(Folder + "/Variant.prefab"));
            Assert.IsFalse(UIBindingPipeline.Bind(b));
        }

        [Test]
        public void OuterPrefabBindsNestedComponentWithoutChangingNestedAsset()
        {
            var type = UIBindingGenerator.FieldType(a.entries.Single(e => e.fieldName == "btnClick"));
            var root = new GameObject("Nested", typeof(RectTransform));
            root.AddComponent(type);
            var nested = PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Nested.prefab");
            Object.DestroyImmediate(root);
            string before = File.ReadAllText(Folder + "/Nested.prefab");
            Edit(a, (outer, owner) => {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(nested, outer.transform);
                instance.name = "Nested";
            });
            a.entries.Single(e => e.fieldName == "btnClick").target = a.prefab.transform.Find("Nested").GetComponent(type);
            Assert.IsTrue(UIBindingPipeline.Bind(a));
            Assert.IsTrue(UIBindingProject.IsCurrent(a));
            Assert.AreEqual(before, File.ReadAllText(Folder + "/Nested.prefab"));
            Assert.IsTrue(PrefabUtility.IsPartOfPrefabInstance(a.prefab.transform.Find("Nested")));
        }

        [Test]
        public void CandidateScanIsReadOnlyAndConfirmationAddsOnlyChosenComponent()
        {
            string code = File.ReadAllText(UIBindingGenerator.OutputPath(a));
            var candidates = UIBindingCandidates.Scan(a);
            Assert.IsNotEmpty(candidates);
            Assert.IsTrue(candidates.All(c => !c.selected));
            Assert.AreEqual(6, a.entries.Count);
            Assert.AreEqual(code, File.ReadAllText(UIBindingGenerator.OutputPath(a)));
            candidates[0].selected = true;
            candidates[0].fieldName = "confirmedGraphic";
            UIBindingCandidates.AddSelected(a, candidates);
            Assert.AreEqual(7, a.entries.Count);
            Assert.IsNotEmpty(a.entries.Last().id);
            Assert.AreEqual(code, File.ReadAllText(UIBindingGenerator.OutputPath(a)), "Confirmation saves configuration; generation belongs to the pipeline.");
        }

        [Test]
        public void BuildHookRejectsStaleReferencesAndUnmappedCopies()
        {
            Assert.DoesNotThrow(() => new UIBindingBuildCheck().OnPreprocessBuild(null));
            ClearReference(a, "btnClick");
            StringAssert.Contains("A.asset", Assert.Throws<BuildFailedException>(() => new UIBindingBuildCheck().OnPreprocessBuild(null)).Message);
            UIBindingPipeline.Bind(a);
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(a.prefab), Folder + "/Unmapped.prefab");
            StringAssert.Contains("Unmapped.prefab", Assert.Throws<BuildFailedException>(() => new UIBindingBuildCheck().OnPreprocessBuild(null)).Message);
        }

        [UnityTest]
        public IEnumerator SavedPrefabAutomaticallyRepairsAndSettlesWithoutSaveLoop()
        {
            UIBindingAutoSync.AllowBatchProcessing(true);
            UIBindingAutoSync.SetEnabled(true);
            yield return Settle();
            ClearReference(a, "btnClick");
            yield return Settle();
            Assert.IsTrue(UIBindingProject.IsCurrent(a));
            string path = AssetDatabase.GetAssetPath(a.prefab);
            var timestamp = File.GetLastWriteTimeUtc(path);
            UIBindingAutoSync.NotifyAssets(Enumerable.Repeat(path, 12));
            yield return Settle();
            Assert.AreEqual(timestamp, File.GetLastWriteTimeUtc(path));
            Assert.IsFalse(UIBindingPipeline.IsPending);
            Assert.IsEmpty(UIBindingAutoSync.Errors);
        }

        [UnityTest]
        public IEnumerator CleanOpenPrefabStageRefreshesAfterBinding()
        {
            ClearReference(a, "btnClick");
            var stage = PrefabStageUtility.OpenPrefab(AssetDatabase.GetAssetPath(a.prefab));
            yield return null;
            Assert.IsFalse(stage.scene.isDirty);
            Assert.IsTrue(UIBindingPipeline.Bind(a));
            for (int i = 0; i < 20; i++) yield return null;
            stage = PrefabStageUtility.GetCurrentPrefabStage();
            Assert.IsFalse(stage.scene.isDirty);
            using var owner = new SerializedObject(stage.prefabContentsRoot.GetComponent(a.script.GetClass()));
            Assert.IsNotNull(owner.FindProperty("btnClick").objectReferenceValue);
        }

        [UnityTest]
        public IEnumerator DirtyPrefabStageDefersAutomaticBindingAndPreservesEdits()
        {
            ClearReference(a, "btnClick");
            EditorSettings.prefabModeAllowAutoSave = false;
            var stage = PrefabStageUtility.OpenPrefab(AssetDatabase.GetAssetPath(a.prefab));
            stage.prefabContentsRoot.transform.GetChild(0).name = "UnsavedUserEdit";
            EditorSceneManager.MarkSceneDirty(stage.scene);
            UIBindingAutoSync.AllowBatchProcessing(true);
            UIBindingAutoSync.SetEnabled(true);
            double until = EditorApplication.timeSinceStartup + .7;
            while (EditorApplication.timeSinceStartup < until) yield return null;
            Assert.IsTrue(UIBindingAutoSync.HasQueuedWork);
            Assert.IsTrue(stage.scene.isDirty);
            Assert.AreEqual("UnsavedUserEdit", stage.prefabContentsRoot.transform.GetChild(0).name);
            Assert.Throws<InvalidOperationException>(() => UIBindingPipeline.GenerateAndBind(a));
            // Re-enable Unity's normal save flow; our queue must wait until that save finishes.
            EditorSettings.prefabModeAllowAutoSave = true;
            yield return Settle();
            Assert.IsTrue(UIBindingProject.IsCurrent(a));
            Assert.AreEqual("UnsavedUserEdit", a.prefab.transform.GetChild(0).name);
        }

        [UnityTest]
        public IEnumerator InvalidSavedConfigurationReportsOnceAndRecoversAfterFix()
        {
            UIBindingAutoSync.AllowBatchProcessing(true);
            UIBindingAutoSync.SetEnabled(true);
            yield return Settle();
            string code = File.ReadAllText(UIBindingGenerator.OutputPath(a));
            Object previous = a.entries[0].target;
            a.entries[0].target = null;
            EditorUtility.SetDirty(a);
            AssetDatabase.SaveAssetIfDirty(a);
            UIBindingAutoSync.NotifyAssets(new[] { AssetDatabase.GetAssetPath(a) });
            yield return Settle();
            Assert.AreEqual(1, UIBindingAutoSync.Errors.Count);
            Assert.AreEqual(code, File.ReadAllText(UIBindingGenerator.OutputPath(a)));
            Assert.IsFalse(UIBindingPipeline.IsPending);
            a.entries[0].target = previous;
            EditorUtility.SetDirty(a);
            AssetDatabase.SaveAssetIfDirty(a);
            UIBindingAutoSync.NotifyAssets(new[] { AssetDatabase.GetAssetPath(a) });
            yield return Settle();
            Assert.IsEmpty(UIBindingAutoSync.Errors);
            Assert.IsTrue(UIBindingProject.IsCurrent(a));
        }

        [UnityTest]
        public IEnumerator GlobalSwitchDisablesAutomaticWritesAndReenableCatchesUp()
        {
            UIBindingAutoSync.AllowBatchProcessing(true);
            UIBindingAutoSync.SetEnabled(false);
            ClearReference(a, "btnClick");
            yield return Settle();
            Assert.IsFalse(UIBindingAutoSync.HasQueuedWork);
            Assert.IsFalse(UIBindingProject.IsCurrent(a));
            UIBindingAutoSync.SetEnabled(true);
            yield return Settle();
            Assert.IsTrue(UIBindingProject.IsCurrent(a));
        }

        [UnityTest]
        public IEnumerator UnsavedManifestDraftIsNotGeneratedUntilExplicitlySaved()
        {
            string name = a.entries[0].fieldName;
            string source = File.ReadAllText(UIBindingGenerator.OutputPath(a));
            a.entries[0].fieldName = "unconfirmedDraft";
            EditorUtility.SetDirty(a);
            UIBindingAutoSync.AllowBatchProcessing(true);
            UIBindingAutoSync.SetEnabled(true);
            double until = EditorApplication.timeSinceStartup + .7;
            while (EditorApplication.timeSinceStartup < until) yield return null;
            Assert.IsTrue(EditorUtility.IsDirty(a));
            Assert.IsTrue(UIBindingAutoSync.HasQueuedWork);
            Assert.IsEmpty(UIBindingAutoSync.Errors);
            Assert.AreEqual(source, File.ReadAllText(UIBindingGenerator.OutputPath(a)));
            a.entries[0].fieldName = name;
            AssetDatabase.SaveAssetIfDirty(a);
            yield return Settle();
            Assert.IsTrue(UIBindingProject.IsCurrent(a));
        }

        private static IEnumerator Settle()
        {
            double deadline = EditorApplication.timeSinceStartup + 15;
            double minimum = EditorApplication.timeSinceStartup + .65;
            do
            {
                if (EditorApplication.timeSinceStartup > deadline) Assert.Fail("Automatic queue did not settle: " + UIBindingAutoSync.Status + "\n" + UIBindingPipeline.Status);
                yield return null;
            } while (EditorApplication.timeSinceStartup < minimum || UIBindingAutoSync.HasQueuedWork || UIBindingPipeline.IsPending);
        }
    }
}
