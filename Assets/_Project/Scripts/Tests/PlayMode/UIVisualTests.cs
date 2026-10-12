using SLG.Bootstrap;
using SLG.Diagnostics.UI;
using SLG.Framework.UI.Base;
using SLG.Framework.UI.Core;
using SLG.Framework.UI.Layers;
using SLG.Game.Configuration.UI;
using SLG.Game.Features.Mail.Services;
using SLG.Game.Features.Mail.UI;
using SLG.Game.Shared.UI;

namespace SLG.Tests.PlayMode
{
    using System.Collections;
    using System.Diagnostics;
    using System.IO;
    using System.Text;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.TestTools;
    using UnityEngine.UI;
    #if UNITY_EDITOR
    using UnityEditor;
    using UnityEditor.SceneManagement;
    #endif

    /// <summary>Produces actual rendered previews and a reproducible editor-only list comparison.</summary>
    public class UIVisualTests
    {
        [UnityTest]
        public IEnumerator CaptureScreensAndCompareListModes()
        {
    #if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Main/Demo_Main.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
    #endif
            yield return null;yield return null;
            foreach(var d in Object.FindObjectsOfType<DemoDiagnostics>()) Object.Destroy(d.gameObject);
            yield return null;
            Directory.CreateDirectory("Logs/UIReview");
            MailDataManager.Reset("A",1000);
            var timer=Stopwatch.StartNew();
            var panel=UIManager.Instance.OpenUI<MailPanel>(UIKeys.MailPanel);
            yield return null;yield return null;
            timer.Stop();
            var report=new StringBuilder("Editor comparison; elapsed includes frame scheduling; not Android results.\nMode,Rows,ActiveItems,Bindings,ElapsedMs\n");
            report.AppendLine($"Virtual,1000,{panel.ActiveItemCount},{panel.BindCount},{timer.Elapsed.TotalMilliseconds:F2}");
            Assert.Less(panel.ActiveItemCount,40);
            int visible=panel.ActiveItemCount;
            panel.SetVirtualized(false);timer.Restart();
            yield return null;yield return null;
            timer.Stop();
            report.AppendLine($"FullPool,1000,{panel.ActiveItemCount},{panel.BindCount},{timer.Elapsed.TotalMilliseconds:F2}");
            Assert.AreEqual(1000,panel.ActiveItemCount);
            panel.SetVirtualized(true);
            yield return null;yield return null;
            Assert.AreEqual(visible,panel.ActiveItemCount);
            MailDataManager.Reset("A",10000);
            yield return null;yield return null;
            report.AppendLine($"Virtual,10000,{panel.ActiveItemCount},{panel.BindCount},n/a");
            File.WriteAllText("Logs/UIReview/list-comparison.csv",report.ToString());
            yield return new WaitForSecondsRealtime(.3f);
            Capture("mail");
            var popup=UIManager.Instance.OpenUI<MailDetailPopup>(UIKeys.MailDetailPopup,MailDataManager.GetAt(1).MailId);
            yield return new WaitForSecondsRealtime(.3f);
            Capture("mail-detail");
            GameUIService.Instance.ShowConfirm("确认删除","删除后无法恢复，是否继续？");
            yield return new WaitForSecondsRealtime(.3f);
            Capture("confirm");
            UIManager.Instance.ResetSession();
            Object.FindObjectOfType<GameLauncher>().SwitchSession("A",100);
            yield return new WaitForSecondsRealtime(.3f);
            Capture("hud");
    #if UNITY_EDITOR
            foreach(var path in new[] {
                "Assets/_Project/Prefabs/UI/Features/Hero/Views/HeroPanel.prefab",
                "Assets/_Project/Prefabs/UI/Features/Chat/Views/ChatPanel.prefab",
                "Assets/_Project/Prefabs/UI/Features/Activity/Views/ActivityPanel.prefab" })
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<UIBase>();
                var ui=UIManager.Instance.OpenUI(prefab);
                yield return new WaitForSecondsRealtime(.3f);
                Capture(prefab.name);
                UIManager.Instance.ReleaseUI(ui);
                yield return null;
            }
    #endif
        }
        private static void Capture(string name)
        {
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            Camera camera=Camera.main;
            var target=new RenderTexture(1920,1080,24);
            var oldTarget=camera.targetTexture;
            var oldActive=RenderTexture.active;
            var canvas=Object.FindObjectOfType<UIRoot>().GetComponent<Canvas>();
            var oldMode=canvas.renderMode;
            var oldCamera=canvas.worldCamera;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
            camera.targetTexture=target;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active=target;
            var texture=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            texture.ReadPixels(new Rect(0,0,1920,1080),0,0);texture.Apply();
            File.WriteAllBytes("Logs/UIReview/"+name+".png",texture.EncodeToPNG());
            camera.targetTexture=oldTarget; RenderTexture.active=oldActive;
            canvas.renderMode=oldMode;canvas.worldCamera=oldCamera;
            Object.Destroy(texture);target.Release();Object.Destroy(target);
        }
    }
}
