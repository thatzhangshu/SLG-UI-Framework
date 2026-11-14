using System;
using System.Linq;
using NUnit.Framework;
using SLG.Editor.UI;
using SLG.Framework.UI.Base;
using SLG.Framework.UI.Configuration;
using SLG.Framework.UI.Core;
using SLG.Framework.UI.Layers;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SLG.Tests.EditMode
{
    public class UICatalogTests
    {
        private UICatalog copy;
        private SerializedObject serialized;
        private const string Path = "Assets/_Project/Data/UI/UICatalog.asset";

        [SetUp]
        public void Setup()
        {
            copy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<UICatalog>(Path));
            serialized = new SerializedObject(copy);
        }

        [TearDown]
        public void Teardown() { serialized.Dispose(); Object.DestroyImmediate(copy); }

        private SerializedProperty Entry(string key)
        {
            var entries = serialized.FindProperty("entries");
            for (int i = 0; i < entries.arraySize; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("key").stringValue == key) return entry;
            }
            throw new InvalidOperationException(key);
        }

        [Test]
        public void AllShippingAndSampleCatalogsValidate()
        {
            UICatalogValidator.ValidateAll();
            Assert.AreEqual(9, copy.CreateDefinitions().Count);
            Assert.AreEqual(2, copy.CreateDefinitions().Count(d => d.Source == UIResourceSource.Resources));
        }

        [Test]
        public void RuntimeSnapshotDoesNotChangeWhenAssetIsEdited()
        {
            UIRegistry.Initialize(copy);
            var old = UIRegistry.GetRequired("MailPanel");
            Entry("MailPanel").FindPropertyRelative("key").stringValue = "Renamed";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual("Renamed", copy.CreateDefinitions().Single(d => d.Source == UIResourceSource.Resources && d.ResourcePath.EndsWith("/MailPanel")).Key);
            Assert.AreSame(old, UIRegistry.GetRequired("MailPanel"));
            Assert.AreEqual("MailPanel", old.Key);
        }

        [Test]
        public void InvalidCatalogDoesNotReplacePreviousRegistry()
        {
            UIRegistry.Initialize(copy);
            var old = UIRegistry.GetRequired("MailPanel");
            Entry("HeroPanel").FindPropertyRelative("key").stringValue = "MailPanel";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.Throws<ArgumentException>(() => UIRegistry.Initialize(copy));
            Assert.AreEqual(9, UIRegistry.Count);
            Assert.AreSame(old, UIRegistry.GetRequired("MailPanel"));
        }

        [TestCase("DirectPath")]
        [TestCase("ResourcesReference")]
        [TestCase("MissingDirect")]
        [TestCase("Layer")]
        [TestCase("Mask")]
        [TestCase("Back")]
        [TestCase("DuplicatePath")]
        [TestCase("DuplicatePrefab")]
        [TestCase("MissingResource")]
        [TestCase("SourceAlias")]
        public void RejectsInvalidConfigurations(string problem)
        {
            var hero = Entry("HeroPanel");
            var mail = Entry("MailPanel");
            switch (problem)
            {
                case "DirectPath": hero.FindPropertyRelative("resourcePath").stringValue = "invalid"; break;
                case "ResourcesReference": mail.FindPropertyRelative("prefab").objectReferenceValue = hero.FindPropertyRelative("prefab").objectReferenceValue; break;
                case "MissingDirect": hero.FindPropertyRelative("prefab").objectReferenceValue = null; break;
                case "Layer": hero.FindPropertyRelative("layer").intValue = (int)UILayer.Popup; break;
                case "Mask": hero.FindPropertyRelative("closeByMask").boolValue = true; break;
                case "Back": Entry("MainHUD").FindPropertyRelative("backPolicy").intValue = (int)UIBackPolicy.Default; break;
                case "DuplicatePath": Entry("MailDetailPopup").FindPropertyRelative("resourcePath").stringValue = mail.FindPropertyRelative("resourcePath").stringValue; break;
                case "DuplicatePrefab": Entry("ChatPanel").FindPropertyRelative("prefab").objectReferenceValue = hero.FindPropertyRelative("prefab").objectReferenceValue; break;
                case "MissingResource": mail.FindPropertyRelative("resourcePath").stringValue = "Missing/UI"; break;
                case "SourceAlias": hero.FindPropertyRelative("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Resources/UI/Features/Mail/Views/MailPanel.prefab").GetComponent<UIBase>(); break;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.Throws<ArgumentException>(() => UICatalogValidator.Validate(copy));
        }

        [TestCase("")]
        [TestCase(" leading")]
        public void RejectsInvalidKey(string key) => Assert.Throws<ArgumentException>(() =>
            new UIDefinition(key, UIResourceSource.Resources, null, "UI/Test", UIType.Panel, UILayer.Panel));

        [TestCase("Assets/UI/Test")]
        [TestCase("Resources/UI/Test")]
        [TestCase("UI/Test.prefab")]
        [TestCase("UI/../Test")]
        [TestCase("UI\\Test")]
        public void RejectsInvalidResourcePath(string path) => Assert.Throws<ArgumentException>(() =>
            new UIDefinition("test", UIResourceSource.Resources, null, path, UIType.Panel, UILayer.Panel));

        [Test]
        public void SceneObjectCannotBeUsedAsAssetReference()
        {
            var sceneObject = new GameObject("Invalid", typeof(RectTransform), typeof(UIBase));
            try
            {
                Entry("HeroPanel").FindPropertyRelative("prefab").objectReferenceValue = sceneObject.GetComponent<UIBase>();
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.Throws<ArgumentException>(() => UICatalogValidator.Validate(copy));
            }
            finally { Object.DestroyImmediate(sceneObject); }
        }
    }
}
