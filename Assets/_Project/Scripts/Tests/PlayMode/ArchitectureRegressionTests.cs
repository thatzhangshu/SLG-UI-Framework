using System;
using System.Linq;
using NUnit.Framework;
using SLG.Framework.RedPoints;
using SLG.Framework.UI.Configuration;
using SLG.Framework.UI.Core;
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
            try
            {
                UIRegistry.Clear();
                Assert.AreEqual(0, UIRegistry.Count);
                var definition = new UIDefinition("test.view", "test/path");
                UIRegistry.Register(definition);
                Assert.AreSame(definition, UIRegistry.GetConfig("test.view"));
                Assert.Throws<InvalidOperationException>(() => UIRegistry.Register(definition));
                Assert.Throws<ArgumentException>(() => UIRegistry.Register(new UIDefinition("", "")));
                Assert.IsNull(UIRegistry.GetConfig("missing"));
            }
            finally { GameUIRegistration.RegisterAll(); }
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
            GameUIRegistration.RegisterAll();
            foreach (var key in new[] { UIKeys.MailPanel, UIKeys.MailDetailPopup })
                Assert.IsNotNull(Resources.Load<GameObject>(UIRegistry.GetConfig(key).PrefabPath), key);
        }
#endif
    }
}
