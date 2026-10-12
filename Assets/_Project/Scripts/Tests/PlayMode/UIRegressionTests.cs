using SLG.Bootstrap;
using SLG.Diagnostics.UI;
using SLG.Framework.Events;
using SLG.Framework.RedPoints;
using SLG.Framework.UI.Base;
using SLG.Framework.UI.Core;
using SLG.Framework.UI.Layers;
using SLG.Framework.UI.Loading;
using SLG.Game.Configuration.UI;
using SLG.Game.Features.Mail.Data;
using SLG.Game.Features.Mail.Services;
using SLG.Game.Features.Mail.UI;
using SLG.Game.Shared.Events;
using SLG.Game.Shared.RedPoints;
using SLG.Game.Shared.UI;
using SLG.Game.Shared.UI.Dialogs;

namespace SLG.Tests.PlayMode
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;
    using UnityEngine.UI;
    #if UNITY_EDITOR
    using UnityEditor;
    using UnityEditor.SceneManagement;
    #endif

    public class UIRegressionTests
    {
        private UIManager Manager => UIManager.Instance;
        [UnitySetUp]
        public IEnumerator Setup()
        {
    #if UNITY_EDITOR
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Main/Demo_Main.unity", new LoadSceneParameters(LoadSceneMode.Single));
    #else
            yield return SceneManager.LoadSceneAsync("Demo_Main");
    #endif
            yield return null;
            yield return null;
            foreach (var diagnostic in UnityEngine.Object.FindObjectsOfType<DemoDiagnostics>())
                UnityEngine.Object.Destroy(diagnostic.gameObject);
            yield return null;
            Manager.SetResourceLoader(new ResourcesUIResourceLoader());
            MailDataManager.Reset("A", 100);
        }
        [Test]
        public void MainSceneOwnsProjectDialogsAndHasNoMissingScripts()
        {
            Assert.IsNotNull(GameUIService.Instance);
#if UNITY_EDITOR
            var service = new SerializedObject(GameUIService.Instance);
            Assert.IsNotNull(service.FindProperty("toastPrefab").objectReferenceValue);
            Assert.IsNotNull(service.FindProperty("confirmPopupPrefab").objectReferenceValue);
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var child in root.GetComponentsInChildren<Transform>(true))
                    Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject), child.name);
#endif
        }
        [UnityTearDown]
        public IEnumerator Teardown()
        {
            if (Manager) Manager.ResetSession();
            yield return null;
            // Unity Test Runner automatically fails unexpected errors/exceptions.
            // Informational diagnostic logs are expected in this demo.
        }
        [Test]
        public void MailStateIsIdempotentAndBatchCountsAgree()
        {
            MailDataManager.Reset("A",1000);
            int id=MailDataManager.GetAt(1).MailId, unread=MailDataManager.GetUnreadCount(), changes=0;
            Action<MailChange> listener=_=>changes++;
            MailDataManager.Changed+=listener;
            MailDataManager.MarkMailRead(id); MailDataManager.MarkMailRead(id);
            Assert.AreEqual(unread-1,MailDataManager.GetUnreadCount());
            Assert.AreEqual(1,changes);
            Assert.IsTrue(MailDataManager.ClaimReward(id));
            Assert.IsFalse(MailDataManager.ClaimReward(id));
            using(MailDataManager.BeginBatch()) { MailDataManager.DeleteMail(id); MailDataManager.AddMail(); }
            Assert.AreEqual(1000,MailDataManager.Count);
            Assert.AreEqual(unread,MailDataManager.GetUnreadCount());
            MailDataManager.Changed-=listener;
        }
        [UnityTest]
        public IEnumerator RapidOpenCloseOpenReusesAndFinishesOpened()
        {
            var panel=Manager.OpenUI<MailPanel>(UIKeys.MailPanel);
            Manager.CloseUI(panel);
            var reopened=Manager.OpenUI<MailPanel>(UIKeys.MailPanel);
            Assert.AreSame(panel,reopened);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.AreEqual(UIState.Opened,panel.State);
            Assert.AreEqual(1,MailDataManager.ListenerCount);
            Manager.CloseUI(panel);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(UIState.Closed,panel.State);
            Assert.AreEqual(0,MailDataManager.ListenerCount);
        }
        [UnityTest]
        public IEnumerator DirectDestroyUnsubscribes()
        {
            var panel=Manager.OpenUI<MailPanel>(UIKeys.MailPanel);
            yield return null;
            UnityEngine.Object.Destroy(panel.gameObject);
            yield return null;
            Assert.AreEqual(0,MailDataManager.ListenerCount);
            MailDataManager.AddMail();
            yield return null;
        }
        [UnityTest]
        public IEnumerator MultiInstancesAreIndependentAndCacheReusesOne()
        {
            var fixture=new GameObject("fixture",typeof(RectTransform),typeof(UIBase));
            var prefab=fixture.GetComponent<UIBase>();
            prefab.uiLayer=UILayer.Panel;prefab.uiType=UIType.Panel;prefab.IsSingleton=false;prefab.NeedPlayOpenAnimation=false;
            var first=Manager.OpenUI(prefab);var second=Manager.OpenUI(prefab);
            Assert.AreNotSame(first,second);
            Manager.CloseUI(first);
            Assert.IsTrue(second.IsOpen);
            Assert.AreSame(first,Manager.OpenUI(prefab));
            Manager.ReleaseUI(first);Manager.ReleaseUI(second);
            UnityEngine.Object.Destroy(fixture);
            yield return null;
        }
        [UnityTest]
        public IEnumerator PopupStackBlocksLowerAndRestoresInput()
        {
            int id=MailDataManager.GetAt(1).MailId;
            var detail=Manager.OpenUI<MailDetailPopup>(UIKeys.MailDetailPopup,id);
            yield return new WaitForSecondsRealtime(.2f);
            GameUIService.Instance.ShowConfirm("确认删除","是否删除？");
            yield return new WaitForSecondsRealtime(.2f);
            Assert.IsFalse(detail.GetComponent<CanvasGroup>().interactable);
            Assert.IsInstanceOf<ConfirmPopup>(Manager.TopPopup);
            Manager.Back();
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreSame(detail,Manager.TopPopup);
            Assert.IsTrue(detail.GetComponent<CanvasGroup>().interactable);
        }
        [UnityTest]
        public IEnumerator VirtualListIsBoundedAndSingleReadIsIncremental()
        {
            MailDataManager.Reset("A",10000);
            var panel=Manager.OpenUI<MailPanel>(UIKeys.MailPanel);
            yield return null; yield return null;
            Assert.Less(panel.ActiveItemCount,40);
            int before=panel.BindCount;
            MailDataManager.MarkMailRead(MailDataManager.GetAt(1).MailId);
            yield return null;yield return null;
            Assert.AreEqual(1,panel.BindCount-before);
            before=panel.BindCount;
            MailDataManager.MarkMailRead(MailDataManager.GetAt(9998).MailId);
            yield return null;yield return null;
            Assert.AreEqual(before,panel.BindCount);
        }
        [UnityTest]
        public IEnumerator StructuralChangePreservesScrollAnchorAndEmptyListWorks()
        {
            MailDataManager.Reset("A",1000);
            var panel=Manager.OpenUI<MailPanel>(UIKeys.MailPanel);
            yield return null;yield return null;
            var scroll=panel.GetComponentInChildren<ScrollRect>();
            scroll.content.anchoredPosition=new Vector2(0,5600);
            scroll.onValueChanged.Invoke(Vector2.zero);
            yield return null;yield return null;
            float before=scroll.content.anchoredPosition.y;
            using(MailDataManager.BeginBatch()) for(int i=0;i<10;i++) MailDataManager.AddMail();
            yield return null;yield return null;
            Assert.AreEqual(before+1120,scroll.content.anchoredPosition.y,2);
            MailDataManager.ClearAll();
            yield return null;yield return null;
            Assert.AreEqual(0,panel.ActiveItemCount);
            Assert.LessOrEqual(panel.PooledItemCount,4);
        }
        [UnityTest]
        public IEnumerator CloseCyclesDoNotGrowListenersOrPools()
        {
            int baseline=Manager.InstanceCount;
            for(int i=0;i<200;i++)
            {
                var panel=Manager.OpenUI<MailPanel>(UIKeys.MailPanel);
                Manager.ReleaseUI(panel);
                yield return null;
            }
            Assert.AreEqual(0,MailDataManager.ListenerCount);
            Assert.AreEqual(baseline,Manager.InstanceCount);
        }
        [UnityTest]
        public IEnumerator SessionSwitchDropsOldMailAndUI()
        {
            var launcher=UnityEngine.Object.FindObjectOfType<GameLauncher>();
            for(int i=0;i<20;i++)
            {
                Manager.OpenUI<MailPanel>(UIKeys.MailPanel);
                int old=MailDataManager.GetAt(1).MailId;
                launcher.SwitchSession(i%2==0?"B":"A",100);
                yield return null;
                Assert.IsNull(MailDataManager.GetMail(old));
                Assert.AreEqual(0,MailDataManager.ListenerCount);
                Assert.AreEqual(1,EventManager.GetListenerCount(GameEvents.MailUnreadCountChanged));
                Assert.AreEqual(MailDataManager.GetUnreadCount(),RedPointManager.GetCount(RedPointKeys.MailUnread));
            }
        }
        private sealed class ControlledLoader : IUIResourceLoader
        {
            public readonly List<TaskCompletionSource<UIBase>> Requests=new();
            public T LoadUI<T>(string path) where T:UIBase => Resources.Load<GameObject>(path).GetComponent<T>();
            public async Task<T> LoadUIAsync<T>(string path,CancellationToken cancellation) where T:UIBase
            {
                var source=new TaskCompletionSource<UIBase>();Requests.Add(source);
                return (T)await source.Task; // Intentionally ignores cancellation to test late results.
            }
        }
        [UnityTest]
        public IEnumerator ClosingMailCancelsItsPendingDetail()
        {
            var panel=Manager.OpenUI<MailPanel>(UIKeys.MailPanel);
            yield return null;yield return null;
            var loader=new ControlledLoader();Manager.SetResourceLoader(loader);
            panel.GetComponentInChildren<MailItem>().GetComponentInChildren<Button>().onClick.Invoke();
            yield return null;yield return null;
            Assert.AreEqual(1,loader.Requests.Count);
            Manager.CloseUI(panel);
            loader.Requests[0].SetResult(Resources.Load<GameObject>("UI/Features/Mail/Views/MailDetailPopup").GetComponent<MailDetailPopup>());
            yield return null;yield return null;
            Assert.IsNull(Manager.TopPopup);
            Assert.AreEqual(0,Manager.PendingCount);
        }
        [UnityTest]
        public IEnumerator PanelBackRestoresPreviousAndCacheStaysBounded()
        {
            var fixture=new GameObject("panel-fixture",typeof(RectTransform),typeof(UIBase));
            var prefab=fixture.GetComponent<UIBase>();
            prefab.uiLayer=UILayer.Panel;prefab.uiType=UIType.Panel;prefab.IsSingleton=false;prefab.NeedPlayOpenAnimation=false;
            var first=Manager.OpenUI(prefab);var second=Manager.OpenUI(prefab);
            Assert.AreEqual(0,first.GetComponent<CanvasGroup>().alpha);
            Manager.Back();yield return new WaitForSecondsRealtime(.25f);
            Assert.IsTrue(first.GetComponent<CanvasGroup>().interactable);
            Assert.AreEqual(UIState.Closed,second.State);
            var opened=new List<UIBase>();
            for(int i=0;i<20;i++)opened.Add(Manager.OpenUI(prefab));
            foreach(var ui in opened)Manager.CloseUI(ui);
            yield return new WaitForSecondsRealtime(.25f);
            Assert.LessOrEqual(Manager.CacheCount,12);
            UnityEngine.Object.Destroy(fixture);
        }
        [UnityTest]
        public IEnumerator DuplicateAsyncRequestSharesInstanceAndLatestData()
        {
            var loader=new ControlledLoader();Manager.SetResourceLoader(loader);
            var first=Manager.OpenUIAsync<MailDetailPopup>(UIKeys.MailDetailPopup,MailDataManager.GetAt(1).MailId);
            var second=Manager.OpenUIAsync<MailDetailPopup>(UIKeys.MailDetailPopup,MailDataManager.GetAt(2).MailId);
            yield return null;yield return null;
            Assert.AreEqual(1,loader.Requests.Count);
            loader.Requests[0].SetResult(Resources.Load<GameObject>("UI/Features/Mail/Views/MailDetailPopup").GetComponent<MailDetailPopup>());
            yield return new WaitUntil(()=>first.IsCompleted&&second.IsCompleted);
            Assert.AreSame(first.Result.UI,second.Result.UI);
            Assert.IsTrue(MailDataManager.GetAt(2).IsRead);
            Assert.IsFalse(MailDataManager.GetAt(1).IsRead);
        }
        [UnityTest]
        public IEnumerator CancelledLateRequestDoesNotReplaceNewRequest()
        {
            var loader=new ControlledLoader();Manager.SetResourceLoader(loader);
            var old=Manager.OpenUIAsync<MailPanel>(UIKeys.MailPanel);
            yield return null;yield return null;
            Manager.CancelOpen<MailPanel>(UIKeys.MailPanel);
            var latest=Manager.OpenUIAsync<MailPanel>(UIKeys.MailPanel);
            yield return null;yield return null;
            var prefab=Resources.Load<GameObject>("UI/Features/Mail/Views/MailPanel").GetComponent<MailPanel>();
            loader.Requests[1].SetResult(prefab);
            yield return new WaitUntil(()=>latest.IsCompleted);
            loader.Requests[0].SetResult(prefab);
            yield return new WaitUntil(()=>old.IsCompleted);
            Assert.AreEqual(UIOpenStatus.Cancelled,old.Result.Status);
            Assert.AreEqual(UIOpenStatus.Success,latest.Result.Status);
            Assert.AreEqual(1,MailDataManager.ListenerCount);
            Assert.AreEqual(0,Manager.PendingCount);
        }
        [UnityTest]
        public IEnumerator LoadFailureCanRetryAndSessionInvalidatesLateCompletion()
        {
            var loader=new ControlledLoader();Manager.SetResourceLoader(loader);
            var failed=Manager.OpenUIAsync<MailPanel>(UIKeys.MailPanel);
            yield return null;yield return null;
            loader.Requests[0].SetException(new InvalidOperationException("Test failure"));
            yield return new WaitUntil(()=>failed.IsCompleted);
            Assert.AreEqual(UIOpenStatus.Failed,failed.Result.Status);
            var retry=Manager.OpenUIAsync<MailPanel>(UIKeys.MailPanel);
            yield return null;yield return null;
            Manager.ResetSession();
            loader.Requests[1].SetResult(Resources.Load<GameObject>("UI/Features/Mail/Views/MailPanel").GetComponent<MailPanel>());
            yield return new WaitUntil(()=>retry.IsCompleted);
            Assert.AreEqual(UIOpenStatus.Cancelled,retry.Result.Status);
            Assert.AreEqual(0,Manager.InstanceCount);
        }
    }
}
