using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SLG.Editor.UI.Binding;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SLG.Tests.EditMode
{
    public class UIBindingStageTwoTests
    {
        private const string TestPrefab = "Assets/__UIBindingStageTwo.prefab";
        private UIBindingManifest manifest;

        [SetUp]
        public void Setup()
        {
            manifest = Object.Instantiate(AssetDatabase.LoadAssetAtPath<UIBindingManifest>(UIBindingTests.ManifestPath));
            Assert.IsFalse(File.Exists(TestPrefab));
            Assert.IsTrue(AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(manifest.prefab), TestPrefab));
            manifest.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TestPrefab);
            using var owner = new SerializedObject(manifest.prefab.GetComponent(manifest.script.GetClass()));
            foreach (var entry in manifest.entries) entry.target = owner.FindProperty(entry.fieldName).objectReferenceValue;
            UIBindingChanges.RecordSuccess(manifest);
        }

        [TearDown]
        public void Teardown()
        {
            Object.DestroyImmediate(manifest);
            AssetDatabase.DeleteAsset(TestPrefab);
        }

        private UIBindingManifest.Entry Close => manifest.entries.Single(e => e.fieldName == "btnClose");

        private void EditPrefab(Action<GameObject, SerializedObject> edit)
        {
            var root = PrefabUtility.LoadPrefabContents(TestPrefab);
            try
            {
                using var owner = new SerializedObject(root.GetComponent(manifest.script.GetClass()));
                edit(root, owner);
                PrefabUtility.SaveAsPrefabAsset(root, TestPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [Test]
        public void RenameMoveAndDuplicateNodeNamesPreserveIdentityAndBusinessCode()
        {
            string targetId = UIBindingChanges.TargetId(Close.target);
            string entryId = Close.id;
            string source = File.ReadAllText(UIBindingGenerator.OutputPath(manifest));
            string business = File.ReadAllText(AssetDatabase.GetAssetPath(manifest.script));
            EditPrefab((root, owner) => {
                var button = (Component)owner.FindProperty("btnClose").objectReferenceValue;
                var parent = new GameObject("Moved", typeof(RectTransform));
                parent.transform.SetParent(root.transform, false);
                button.name = "SameName";
                button.transform.SetParent(parent.transform, false);
                var duplicate = new GameObject("SameName", typeof(RectTransform));
                duplicate.transform.SetParent(parent.transform, false);
                duplicate.AddComponent(button.GetType());
                duplicate.transform.SetAsFirstSibling();
            });
            Assert.AreEqual(targetId, UIBindingChanges.TargetId(Close.target));
            StringAssert.Contains("节点改名或移动", UIBindingGenerator.CheckChanges(manifest).ToString());
            Assert.IsFalse(UIBindingGenerator.WriteSource(manifest));
            Assert.IsFalse(UIBindingPipeline.Bind(manifest));
            Assert.AreEqual(entryId, Close.id);
            using var result = new SerializedObject(manifest.prefab.GetComponent(manifest.script.GetClass()));
            Assert.AreEqual(Close.target, result.FindProperty("btnClose").objectReferenceValue);
            Assert.AreEqual(source, File.ReadAllText(UIBindingGenerator.OutputPath(manifest)));
            Assert.AreEqual(business, File.ReadAllText(AssetDatabase.GetAssetPath(manifest.script)));
        }

        [Test]
        public void DeletedComponentRequiresExplicitReplacementAndBindsSameType()
        {
            string fieldId = Close.id;
            string oldTargetId = UIBindingChanges.TargetId(Close.target);
            string source = File.ReadAllText(UIBindingGenerator.OutputPath(manifest));
            EditPrefab((root, owner) => {
                var button = (Component)owner.FindProperty("btnClose").objectReferenceValue;
                Type type = button.GetType();
                Object.DestroyImmediate(button);
                var replacement = new GameObject("Replacement", typeof(RectTransform));
                replacement.transform.SetParent(root.transform, false);
                replacement.AddComponent(type);
            });
            Assert.IsFalse(Close.target);
            StringAssert.Contains("组件丢失 btnClose", UIBindingChanges.Analyze(manifest).ToString());
            Assert.Throws<ArgumentException>(() => UIBindingGenerator.WriteSource(manifest));
            Close.target = manifest.prefab.transform.Find("Replacement").GetComponent(UIBindingGenerator.FieldType(Close));
            StringAssert.Contains("替换引用 btnClose", UIBindingGenerator.CheckChanges(manifest).ToString());
            Assert.IsTrue(UIBindingPipeline.Bind(manifest));
            Assert.IsFalse(UIBindingPipeline.Bind(manifest));
            Assert.AreEqual(fieldId, Close.id);
            Assert.AreNotEqual(oldTargetId, UIBindingChanges.TargetId(Close.target));
            using var result = new SerializedObject(manifest.prefab.GetComponent(manifest.script.GetClass()));
            Assert.AreEqual(Close.target, result.FindProperty("btnClose").objectReferenceValue);
            Assert.AreEqual(source, File.ReadAllText(UIBindingGenerator.OutputPath(manifest)));
        }

        [TestCase("rename")]
        [TestCase("remove")]
        [TestCase("type")]
        public void BreakingChangeIncludesFieldAndLeavesFilesIntact(string change)
        {
            string before = File.ReadAllText(UIBindingGenerator.OutputPath(manifest));
            string prefab = File.ReadAllText(TestPrefab);
            if (change == "rename") Close.fieldName = "closeButton";
            if (change == "remove") manifest.entries.Remove(Close);
            if (change == "type") Close.typeName = UIBindingGenerator.TypeName(typeof(Component));
            StringAssert.Contains("btnClose", UIBindingChanges.Analyze(manifest).ToString());
            Assert.Throws<InvalidOperationException>(() => UIBindingGenerator.WriteSource(manifest));
            Assert.AreEqual(before, File.ReadAllText(UIBindingGenerator.OutputPath(manifest)));
            Assert.AreEqual(prefab, File.ReadAllText(TestPrefab));
        }

        [Test]
        public void DuplicateIdsAreRejectedAndReorderingDoesNotChangeIdentity()
        {
            manifest.entries.Reverse();
            Assert.AreEqual("", UIBindingChanges.Analyze(manifest).ToString());
            manifest.entries[0].id = manifest.entries[1].id;
            StringAssert.Contains("ID 重复", Assert.Throws<ArgumentException>(() => UIBindingGenerator.Validate(manifest)).Message);
        }

        [Test]
        public void TargetSelectionKeepsDeclaredBaseTypeAndDoesNotHideIncompatibleChange()
        {
            var title = manifest.entries.Single(e => e.fieldName == "txtTitle");
            Assert.AreEqual(title.typeName, UIBindingChanges.TypeAfterSelection(title.typeName, title.target));
            Assert.AreEqual(title.typeName, UIBindingChanges.TypeAfterSelection(title.typeName, Close.target));
            Assert.AreEqual(title.typeName, UIBindingChanges.TypeAfterSelection(title.typeName, null));
            title.target = Close.target;
            Assert.Throws<ArgumentException>(() => UIBindingGenerator.Validate(manifest));
        }

        [Test]
        public void MissingLegacyIdsAreAssignedOnceAndStableAcrossSerialization()
        {
            foreach (var entry in manifest.entries) entry.id = "";
            UIBindingChanges.EnsureIds(manifest);
            var ids = manifest.entries.Select(e => e.id).ToArray();
            Assert.AreEqual(ids.Length, ids.Distinct().Count());
            UIBindingChanges.EnsureIds(manifest);
            var reloaded = ScriptableObject.CreateInstance<UIBindingManifest>();
            try
            {
                EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(manifest), reloaded);
                CollectionAssert.AreEqual(ids, reloaded.entries.Select(e => e.id));
            }
            finally { Object.DestroyImmediate(reloaded); }
        }

        [Test]
        public void MailItemFieldsMatchPrefabAndGeneratedCode()
        {
            var item = AssetDatabase.LoadAssetAtPath<UIBindingManifest>(UIBindingStageTwoSetup.ItemManifestPath);
            Assert.AreEqual(6, item.entries.Count);
            Assert.AreEqual(6, item.lastBindings.Count);
            Assert.AreEqual(UIBindingGenerator.BuildSource(item), File.ReadAllText(UIBindingGenerator.OutputPath(item)).Replace("\r\n", "\n"));
            Assert.IsFalse(UIBindingPipeline.Bind(item));
            using var owner = new SerializedObject(item.prefab.GetComponent(item.script.GetClass()));
            foreach (var entry in item.entries) Assert.AreEqual(entry.target, owner.FindProperty(entry.fieldName).objectReferenceValue);
        }
    }
}
