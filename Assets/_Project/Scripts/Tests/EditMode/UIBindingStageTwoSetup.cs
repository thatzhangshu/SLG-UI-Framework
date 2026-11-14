using System;
using SLG.Editor.UI.Binding;
using UnityEditor;
using UnityEngine;

namespace SLG.Tests.EditMode
{
    /// <summary>Explicit one-time sample migration. Never runs on editor startup.</summary>
    public static class UIBindingStageTwoSetup
    {
        public const string ItemManifestPath = "Assets/_Project/Scripts/Editor/UI/Binding/Manifests/MailItemBindings.asset";
        public const string ItemPrefabPath = "Assets/_Project/Prefabs/UI/Features/Mail/Items/MailItem.prefab";

        public static void Run()
        {
            const string folder = "Assets/_Project/Scripts/Editor/UI/Binding/Manifests";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/_Project/Scripts/Editor/UI/Binding", "Manifests");
            const string moved = "Assets/_Project/Scripts/Runtime/Manifests/MailDetailPopupBindings.asset";
            if (!AssetDatabase.LoadAssetAtPath<UIBindingManifest>(UIBindingTests.ManifestPath))
            {
                string error = AssetDatabase.MoveAsset(moved, UIBindingTests.ManifestPath);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
            }
            var detail = AssetDatabase.LoadAssetAtPath<UIBindingManifest>(UIBindingTests.ManifestPath);
            UIBindingPipeline.GenerateAndBind(detail);
            if (UIBindingPipeline.IsPending) throw new InvalidOperationException("Detail should already be compiled.");

            var item = AssetDatabase.LoadAssetAtPath<UIBindingManifest>(ItemManifestPath);
            if (!item)
            {
                item = ScriptableObject.CreateInstance<UIBindingManifest>();
                item.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ItemPrefabPath);
                item.script = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/_Project/Scripts/Runtime/Game/Features/Mail/UI/MailItem.cs");
                using var owner = new SerializedObject(item.prefab.GetComponent(item.script.GetClass()));
                foreach (string name in new[] { "txtTitle", "txtSender", "txtTime", "unreadNode", "rewardNode", "btnClick" })
                {
                    var field = item.script.GetClass().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    item.entries.Add(new UIBindingManifest.Entry {
                        fieldName = name, typeName = UIBindingGenerator.TypeName(field.FieldType),
                        target = owner.FindProperty(name).objectReferenceValue
                    });
                }
                AssetDatabase.CreateAsset(item, ItemManifestPath);
            }
            UIBindingPipeline.GenerateAndBind(item);
            if (UIBindingPipeline.IsPending) throw new InvalidOperationException("Item should already be compiled.");
            Debug.Log("[UI Binding Stage2] Both samples initialized; stable IDs and successful binding snapshots saved.");
        }
    }
}
