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
    public class UIBindingTests
    {
        public const string ManifestPath = "Assets/_Project/Scripts/Editor/UI/Binding/Manifests/MailDetailPopupBindings.asset";
        private UIBindingManifest copy;

        [SetUp]
        public void Setup() => copy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<UIBindingManifest>(ManifestPath));

        [TearDown]
        public void Teardown() => Object.DestroyImmediate(copy);

        [Test]
        public void MailBindingsMatchPrefabAndGenerationIsIdempotent()
        {
            Assert.AreEqual(8, copy.entries.Count);
            string code = File.ReadAllText(UIBindingGenerator.OutputPath(copy)).Replace("\r\n", "\n");
            Assert.AreEqual(code, UIBindingGenerator.BuildSource(copy));
            string businessPath = AssetDatabase.GetAssetPath(copy.script);
            string business = File.ReadAllText(businessPath);
            var timestamp = File.GetLastWriteTimeUtc(UIBindingGenerator.OutputPath(copy));
            Assert.IsFalse(UIBindingGenerator.WriteSource(copy));
            Assert.IsFalse(UIBindingGenerator.WriteSource(copy));
            Assert.AreEqual(timestamp, File.GetLastWriteTimeUtc(UIBindingGenerator.OutputPath(copy)));
            Assert.IsFalse(UIBindingPipeline.Bind(copy), "引用正确时不应重新保存 Prefab");
            using var serialized = new SerializedObject(copy.prefab.GetComponent(copy.script.GetClass()));
            foreach (var entry in copy.entries)
                Assert.AreEqual(entry.target, serialized.FindProperty(entry.fieldName).objectReferenceValue, entry.fieldName);
            Assert.AreEqual(business, File.ReadAllText(businessPath));
        }

        [TestCase("Duplicate")]
        [TestCase("Keyword")]
        [TestCase("InvalidName")]
        [TestCase("Missing")]
        [TestCase("WrongType")]
        [TestCase("MemberConflict")]
        public void InvalidEntriesAreRejectedBeforeWriting(string problem)
        {
            string previous = File.ReadAllText(UIBindingGenerator.OutputPath(copy));
            var entry = copy.entries[0];
            switch (problem)
            {
                case "Duplicate": entry.fieldName = copy.entries[1].fieldName; break;
                case "Keyword": entry.fieldName = "class"; break;
                case "InvalidName": entry.fieldName = "title text"; break;
                case "Missing": entry.target = null; break;
                case "WrongType": entry.typeName = UIBindingGenerator.TypeName(typeof(GameObject)); break;
                case "MemberConflict": entry.fieldName = "currentData"; break;
            }
            Assert.Throws<ArgumentException>(() => UIBindingGenerator.WriteSource(copy));
            Assert.AreEqual(previous, File.ReadAllText(UIBindingGenerator.OutputPath(copy)));
        }

        [Test]
        public void NewFieldCanBeRenderedWithoutChangingBusinessSource()
        {
            string business = File.ReadAllText(AssetDatabase.GetAssetPath(copy.script));
            copy.entries.Add(new UIBindingManifest.Entry {
                fieldName = "rootRect", target = copy.prefab.transform,
                typeName = UIBindingGenerator.TypeName(typeof(RectTransform))
            });
            StringAssert.Contains("private global::UnityEngine.RectTransform rootRect;", UIBindingGenerator.BuildSource(copy));
            Assert.AreEqual(business, File.ReadAllText(AssetDatabase.GetAssetPath(copy.script)));
        }

        [Test]
        public void RemovalRequiresLaterMigrationAndDoesNotOverwriteFile()
        {
            string path = UIBindingGenerator.OutputPath(copy);
            string previous = File.ReadAllText(path);
            copy.entries.RemoveAt(0);
            Assert.Throws<InvalidOperationException>(() => UIBindingGenerator.WriteSource(copy));
            Assert.AreEqual(previous, File.ReadAllText(path));
        }

        [Test]
        public void ToolCanRepairAReferenceAndSaveItBackToPrefab()
        {
            // Use an isolated prefab copy so failure cannot damage the shipping asset.
            const string path = "Assets/__UIBindingTest.prefab";
            Assert.IsFalse(File.Exists(path));
            AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(copy.prefab), path);
            try
            {
                copy.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                using (var original = new SerializedObject(copy.prefab.GetComponent(copy.script.GetClass())))
                    foreach (var entry in copy.entries)
                        entry.target = original.FindProperty(entry.fieldName).objectReferenceValue;
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    using var owner = new SerializedObject(root.GetComponent(copy.script.GetClass()));
                    owner.FindProperty("btnClose").objectReferenceValue = null;
                    owner.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                Assert.IsTrue(UIBindingPipeline.Bind(copy));
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                using var result = new SerializedObject(prefab.GetComponent(copy.script.GetClass()));
                Assert.AreEqual(copy.entries.Single(e => e.fieldName == "btnClose").target,
                    result.FindProperty("btnClose").objectReferenceValue);
                Assert.IsFalse(UIBindingPipeline.Bind(copy));
            }
            finally { AssetDatabase.DeleteAsset(path); }
        }
    }
}
