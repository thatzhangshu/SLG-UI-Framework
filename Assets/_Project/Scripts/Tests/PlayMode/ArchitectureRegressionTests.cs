using System;
using System.Linq;
using NUnit.Framework;
using SLG.Framework.RedPoints;
using SLG.Framework.UI.Configuration;
using SLG.Framework.UI.Core;
using SLG.Framework.UI.Layers;
using System.Collections.Generic;
using SLG.Game.Configuration.RedPoints;
using SLG.Game.Configuration.UI;
using SLG.Game.Shared.UI;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SLG.Tests.PlayMode
{
    public class ArchitectureRegressionTests
    {
        [Test]
        public void FrameworkAssemblyDoesNotDependOnGameOrEditor()
        {
            var references = typeof(UIManager).Assembly.GetReferencedAssemblies();
            Assert.AreEqual("SLG.Framework", typeof(UIManager).Assembly.GetName().Name);
            Assert.AreEqual("SLG.Game", typeof(GameUIService).Assembly.GetName().Name);
            Assert.IsFalse(references.Any(a => a.Name == "SLG.Game" || a.Name == "SLG.Editor"));
        }

        [Test]
        public void UIRegistryAcceptsProjectIndependentDefinitionsAndRejectsDuplicateKeys()
        {
            var definition = new UIDefinition("test.view", UIResourceSource.Resources, null, "test/path", UIType.Panel, UILayer.Panel);
            UIRegistry.Initialize(new[] { definition });
            Assert.AreSame(definition, UIRegistry.GetRequired("test.view"));
            Assert.Throws<ArgumentException>(() => UIRegistry.Initialize(new[] { definition, definition }));
            Assert.AreSame(definition, UIRegistry.GetRequired("test.view"), "失败不能清空上一份有效快照");
            Assert.Throws<KeyNotFoundException>(() => UIRegistry.GetRequired("missing"));
        }

        [Test]
        public void RedPointResetSupportsIndependentRootsWithoutGameKeys()
        {
            try
            {
                RedPointManager.Initialize();
                RedPointManager.RegisterNode("first", null);
                RedPointManager.RegisterNode("leaf", "first");
                RedPointManager.RegisterNode("second", null);
                RedPointManager.SetCount("leaf", 2);
                RedPointManager.SetCount("second", 3);
                Assert.AreEqual(2, RedPointManager.GetCount("first"));
                RedPointManager.ResetAllCounts();
                Assert.AreEqual(0, RedPointManager.GetCount("first"));
                Assert.AreEqual(0, RedPointManager.GetCount("leaf"));
                Assert.AreEqual(0, RedPointManager.GetCount("second"));
            }
            finally
            {
                RedPointManager.Initialize();
                GameRedPointRegistration.RegisterAll();
            }
        }

#if UNITY_EDITOR
        [Test]
        public void ProjectPrefabsHaveNoMissingScriptsAndResourceKeysResolve()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var child in prefab.GetComponentsInChildren<Transform>(true))
                    Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject), path);
            }
            UIRegistry.Initialize(AssetDatabase.LoadAssetAtPath<UICatalog>("Assets/_Project/Data/UI/UICatalog.asset"));
            foreach (var key in new[] { UIKeys.MailPanel, UIKeys.MailDetailPopup })
                Assert.IsNotNull(Resources.Load<GameObject>(UIRegistry.GetRequired(key).ResourcePath), key);
        }
#endif
    }
}
