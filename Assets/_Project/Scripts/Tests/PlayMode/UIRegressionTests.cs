using SLG.Bootstrap;
using SLG.Diagnostics.UI;
using SLG.Framework.Events;
using SLG.Framework.RedPoints;
using SLG.Framework.UI.Base;
using SLG.Framework.UI.Core;
using SLG.Framework.UI.Configuration;
using SLG.Framework.UI.Layers;
using SLG.Framework.UI.Loading;
using SLG.Game.Configuration.UI;
using SLG.Game.Features.Hero.Data;
using SLG.Game.Features.Hero.UI;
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
        [UnityTest]
        public IEnumerator GeneratedMailItemBindingsSurvivePoolReuseWithoutDuplicateClicks()
        {
            #if UNITY_EDITOR
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/Features/Mail/Items/MailItem.prefab").GetComponent<MailItem>();
            var parent = new GameObject("BindingPoolTest", typeof(RectTransform));
            var pool = new SLG.Framework.UI.Pooling.UIItemPool<MailItem>(prefab, parent.transform);
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            T Field<T>(MailItem item, string name) => (T)typeof(MailItem).GetField(name, flags).GetValue(item);
            int firstClicks = 0;
            int laterClicks = 0;
            try
            {
                var item = pool.Get();
                var first = new MailData(90001, "First", "Content", "Sender", "12:00", false, true);
                item.SetData(first, data => { Assert.AreSame(first, data); firstClicks++; });
                Assert.AreEqual(first.Title, Field<TMPro.TMP_Text>(item, "txtTitle").text);
                Assert.AreEqual(first.Sender, Field<TMPro.TMP_Text>(item, "txtSender").text);
                Assert.AreEqual(first.TimeText, Field<TMPro.TMP_Text>(item, "txtTime").text);
                Assert.IsTrue(Field<GameObject>(item, "unreadNode").activeSelf);
                Assert.IsTrue(Field<GameObject>(item, "rewardNode").activeSelf);
                Field<Button>(item, "btnClick").onClick.Invoke();
                pool.Release(item);
                Assert.AreEqual("", Field<TMPro.TMP_Text>(item, "txtTitle").text);
                Field<Button>(item, "btnClick").onClick.Invoke();
                Assert.AreEqual(1, firstClicks, "回收后不应保留业务回调");
                for (int i = 0; i < 20; i++)
                {
                    var reused = pool.Get();
                    Assert.AreSame(item, reused);
                    var next = new MailData(90002 + i, "Next " + i, "", "Next sender", "13:00", true, false);
                    reused.SetData(next, data => { Assert.AreSame(next, data); laterClicks++; });
                    Assert.AreEqual(next.Title, Field<TMPro.TMP_Text>(reused, "txtTitle").text);
                    Assert.IsFalse(Field<GameObject>(reused, "unreadNode").activeSelf);
                    Assert.IsFalse(Field<GameObject>(reused, "rewardNode").activeSelf);
                    Field<Button>(reused, "btnClick").onClick.Invoke();
                    pool.Release(reused);
                }
                Assert.AreEqual(1, firstClicks);
                Assert.AreEqual(20, laterClicks);
                Assert.AreEqual(1, pool.TotalCount);
            }
            finally { pool.Clear(); UnityEngine.Object.Destroy(parent); }
            #endif
            yield return null;
        }

        [UnityTest]
        public IEnumerator GeneratedMailBindingsDisplayClaimRewardAndClose()
        {
            var mail = MailDataManager.GetAt(1);
            Assert.IsTrue(mail.HasReward);
            var detail = Manager.OpenUI<MailDetailPopup>(UIKeys.MailDetailPopup, mail.MailId);
            yield return new WaitForSecondsRealtime(.2f);
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var title = (TMPro.TMP_Text)typeof(MailDetailPopup).GetField("txtTitle", flags).GetValue(detail);
            Assert.AreEqual(mail.Title, title.text);
            var claim = (Button)typeof(MailDetailPopup).GetField("btnReceiveReward", flags).GetValue(detail);
            claim.onClick.Invoke();
            Assert.IsFalse(mail.HasReward);
            Assert.IsFalse(claim.gameObject.activeSelf);
            var close = (Button)typeof(MailDetailPopup).GetField("btnClose", flags).GetValue(detail);
            close.onClick.Invoke();
            yield return new WaitForSecondsRealtime(.2f);
            Assert.AreEqual(UIState.Closed, detail.State);
            Assert.IsNull(Manager.TopPopup);
        }

        [UnityTest]
        public IEnumerator LifecycleSeparatesRefreshInterruptedCloseCacheAndDestroy()
        {
            const string key = "test.lifecycle";
            var template = new GameObject("lifecycle", typeof(RectTransform), typeof(LifecycleProbe));
            try
            {
                var prefab = template.GetComponent<LifecycleProbe>();
                UIRegistry.Initialize(new[] { new UIDefinition(key, UIResourceSource.DirectPrefab, prefab, null, UIType.Panel, UILayer.Panel) });
                var view = Manager.OpenUI<LifecycleProbe>(key, "first");
                Manager.OpenUI<LifecycleProbe>(key, "during-opening");
                Manager.CloseUI(view);
                Manager.CloseUI(view);
                Manager.OpenUI<LifecycleProbe>(key, "interrupted");
                yield return new WaitForSecondsRealtime(.35f);
                Assert.AreEqual(UIState.Opened, view.State);
                Assert.AreEqual(0, Manager.CacheCount);
                Manager.OpenUI<LifecycleProbe>(key, "while-open");
                Assert.AreEqual(UIState.Opened, view.State);
                view.NeedPlayOpenAnimation = false;
                Manager.CloseUI(view);
                Assert.AreEqual(1, Manager.CacheCount);
                Assert.AreSame(view, Manager.OpenUI<LifecycleProbe>(key, "cached"));
                view.ClosedAction = () => Manager.OpenUI<LifecycleProbe>(key, "inside-closed");
                Manager.CloseUI(view);
                Assert.AreEqual(0, Manager.CacheCount);
                Assert.IsTrue(view.gameObject.activeSelf);
                var calls = view.Calls;
                UnityEngine.Object.Destroy(view.gameObject);
                yield return null;
                CollectionAssert.AreEqual(new[] {
                    "create:" + key, "enter:first", "refresh:during-opening", "closing",
                    "enter:interrupted", "refresh:while-open", "closing", "closed",
                    "enter:cached", "closing", "closed", "enter:inside-closed", "dispose"
                }, calls);
                int before = Manager.InstanceCount;
                Action reject = () => throw new InvalidOperationException("enter failed");
                Assert.Throws<InvalidOperationException>(() => Manager.OpenUI<LifecycleProbe>(key, reject));
                Assert.AreEqual(before, Manager.InstanceCount);
                Assert.AreEqual(0, Manager.CacheCount);
            }
            finally { UnityEngine.Object.Destroy(template); }
        }

        [UnityTest]
        public IEnumerator InvalidMailCanCloseItselfDuringEnter()
        {
            var view = Manager.OpenUI<MailDetailPopup>(UIKeys.MailDetailPopup, -1);
            yield return new WaitForSecondsRealtime(.35f);
            Assert.AreEqual(UIState.Closed, view.State);
            Assert.IsFalse(view.gameObject.activeSelf);
            Assert.IsNull(Manager.TopPopup);
        }

        [UnityTest]
        public IEnumerator ReopeningMailAcceptsNewDetailAndIgnoresOldCompletion()
        {
            var view = Manager.OpenUI<MailPanel>(UIKeys.MailPanel);
            yield return null;
            var loader = new ControlledLoader();
            Manager.SetResourceLoader(loader);
            var item = view.GetComponentInChildren<MailItem>().GetComponentInChildren<Button>();
            item.onClick.Invoke();
            yield return null;
            yield return null;
            Manager.CloseUI(view);
            Assert.AreSame(view, Manager.OpenUI<MailPanel>(UIKeys.MailPanel));
            view.GetComponentInChildren<MailItem>().GetComponentInChildren<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual(2, loader.Requests.Count);
            var prefab = Resources.Load<GameObject>(UIRegistry.GetRequired(UIKeys.MailDetailPopup).ResourcePath).GetComponent<MailDetailPopup>();
            loader.Requests[0].SetResult(prefab);
            yield return null;
            yield return null;
            Assert.IsNull(Manager.TopPopup);
            Assert.AreEqual(1, Manager.PendingCount);
            loader.Requests[1].SetResult(prefab);
            yield return new WaitForSecondsRealtime(.35f);
            Assert.IsInstanceOf<MailDetailPopup>(Manager.TopPopup);
            Assert.AreEqual(1, MailDataManager.ListenerCount);
            Assert.AreEqual(UIState.Opened, view.State);
        }

        [UnityTest]
        public IEnumerator DirectSourceSupportsAsyncAndReusesSyncInstance()
        {
            Manager.SetResourceLoader(new ControlledLoader());
            var sync = Manager.OpenUI<ConfirmPopup>(UIKeys.ConfirmPopup, new ConfirmPopupData("Title", "Body"));
            var request = Manager.OpenUIAsync<ConfirmPopup>(UIKeys.ConfirmPopup, new ConfirmPopupData("Updated", "Body"));
            yield return new WaitUntil(() => request.IsCompleted);
            Assert.AreEqual(UIOpenStatus.Success, request.Result.Status);
            Assert.AreSame(sync, request.Result.UI);
            Assert.AreSame(UIRegistry.GetRequired(UIKeys.ConfirmPopup), sync.Definition);
        }

        [UnityTest]
        public IEnumerator InvalidRequestsDoNotCreateInstancesOrPendingEntries()
        {
            int before = Manager.InstanceCount;
            Assert.Throws<KeyNotFoundException>(() => Manager.OpenUI<UIBase>("missing"));
            Assert.Throws<InvalidOperationException>(() => Manager.OpenUI<MailPanel>(UIKeys.ConfirmPopup));
            var unknown = Manager.OpenUIAsync<UIBase>("missing");
            var wrongType = Manager.OpenUIAsync<MailPanel>(UIKeys.ConfirmPopup);
            yield return new WaitUntil(() => unknown.IsCompleted && wrongType.IsCompleted);
            Assert.AreEqual(UIOpenStatus.Failed, unknown.Result.Status);
            Assert.AreEqual(UIOpenStatus.Failed, wrongType.Result.Status);
            StringAssert.Contains(UIKeys.ConfirmPopup, wrongType.Result.Error);
            Assert.AreEqual(before, Manager.InstanceCount);
            Assert.AreEqual(0, Manager.PendingCount);
        }

        [UnityTest]
        public IEnumerator CatalogPoliciesControlBackAndDestruction()
        {
            var fixture = new GameObject("policy fixture", typeof(RectTransform), typeof(UIBase));
            var prefab = fixture.GetComponent<UIBase>();
            prefab.NeedPlayOpenAnimation = false;
            try
            {
                UIRegistry.Initialize(new[] { new UIDefinition("test.policy", UIResourceSource.DirectPrefab, prefab, null,
                    UIType.Panel, UILayer.Panel, cachePolicy: UICachePolicy.DestroyOnClose, backPolicy: UIBackPolicy.Block) });
                int before = Manager.InstanceCount;
                var ui = Manager.OpenUI<UIBase>("test.policy");
                Manager.Back();
                Assert.IsTrue(ui.IsOpen, "Block 不应关闭当前页面");
                Manager.CloseUI(ui);
                Assert.IsTrue(ui.IsDisposed);
                Assert.AreEqual(before, Manager.InstanceCount);
                Assert.AreEqual(0, Manager.CacheCount);
            }
            finally { UnityEngine.Object.Destroy(fixture); }
            yield return null;
        }

        [Test]
        public void MissingLayerFailsBeforeInstantiation()
        {
            Manager.ResetSession();
            Manager.Configure(null, new ResourcesUIResourceLoader());
            var error = Assert.Throws<InvalidOperationException>(() => Manager.OpenUI<ConfirmPopup>(UIKeys.ConfirmPopup));
            StringAssert.Contains(UIKeys.ConfirmPopup, error.Message);
            Assert.AreEqual(0, Manager.InstanceCount);
        }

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
            Assert.IsNotNull(UnityEngine.Object.FindObjectOfType<GameLauncher>().Catalog);
            Assert.IsNotNull(UIRegistry.GetRequired(UIKeys.Toast).Prefab);
            Assert.IsNotNull(UIRegistry.GetRequired(UIKeys.ConfirmPopup).Prefab);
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
            prefab.NeedPlayOpenAnimation=false;
            UIRegistry.Initialize(new[] { new UIDefinition("test.fixture", UIResourceSource.DirectPrefab, prefab, null, UIType.Panel, UILayer.Panel, UIInstancePolicy.Multiple) });
            var first=Manager.OpenUI<UIBase>("test.fixture");var second=Manager.OpenUI<UIBase>("test.fixture");
            Assert.AreNotSame(first,second);
            Manager.CloseUI(first);
            Assert.IsTrue(second.IsOpen);
            Assert.AreSame(first,Manager.OpenUI<UIBase>("test.fixture"));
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
        public IEnumerator HeroRowRebindClearsUnusedSlotsAndReplacesEachClick()
        {
            var panel = Manager.OpenUI<HeroPanel>(UIKeys.HeroPanel);
            yield return null;
            var row = panel.GetComponentInChildren<HeroRow>();
            var cards = row.GetComponentsInChildren<HeroCardItem>(true);
            Assert.AreEqual(4, cards.Length);
            var heroes = new List<HeroData>();
            for (int i = 0; i < 6; i++) heroes.Add(new HeroData(1001, i + 1, 100));
            var received = new List<HeroData>();
            row.Bind(heroes, 0, received.Add);
            row.OnReleaseToPool();
            row.Bind(heroes, 1, received.Add);
            for (int i = 0; i < cards.Length; i++)
            {
                Assert.AreEqual(i < 2, cards[i].gameObject.activeSelf);
                cards[i].GetComponentInChildren<Button>(true).onClick.Invoke();
            }
            CollectionAssert.AreEqual(new[] { heroes[4], heroes[5] }, received);
            row.Bind(heroes, 0, received.Add);
            Assert.IsTrue(cards[3].gameObject.activeSelf);
            cards[3].GetComponentInChildren<Button>().onClick.Invoke();
            CollectionAssert.AreEqual(new[] { heroes[4], heroes[5], heroes[3] }, received);
        }

        [UnityTest]
        public IEnumerator HeroScrollingAndReleaseAreIndependentOfMail()
        {
            var mail = Manager.OpenUI<MailPanel>(UIKeys.MailPanel);
            var hero = Manager.OpenUI<HeroPanel>(UIKeys.HeroPanel);
            hero.NeedPlayOpenAnimation = false;
            var heroes = (List<HeroData>)typeof(HeroPanel).GetField("heroDataList",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(hero);
            Manager.CloseUI(hero);
            while (heroes.Count < 402) heroes.Add(new HeroData(1001, heroes.Count, 100));
            Assert.AreSame(hero, Manager.OpenUI<HeroPanel>(UIKeys.HeroPanel));
            yield return null;
            yield return null;
            var scroll = hero.GetComponentInChildren<ScrollRect>();
            var mailScroll = mail.GetComponentInChildren<ScrollRect>();
            var mailPosition = mailScroll.content.anchoredPosition;
            int mailBindings = mail.BindCount;
            var initialRows = hero.GetComponentsInChildren<HeroRow>();
            Assert.Less(initialRows.Length, 101);
            scroll.verticalNormalizedPosition = 0;
            scroll.onValueChanged.Invoke(Vector2.zero);
            yield return null;
            yield return null;
            Assert.AreEqual(mailPosition, mailScroll.content.anchoredPosition);
            Assert.AreEqual(mailBindings, mail.BindCount);
            var finalRows = hero.GetComponentsInChildren<HeroRow>();
            HeroRow last = null;
            foreach (var row in finalRows)
                if (!last || row.transform.localPosition.y < last.transform.localPosition.y) last = row;
            Assert.IsNotNull(last);
            Assert.IsTrue(Array.Exists(finalRows, row => Array.IndexOf(initialRows, row) >= 0),
                "Scrolling to the tail should reuse rows that left the viewport.");
            Assert.AreEqual(2, last.GetComponentsInChildren<HeroCardItem>().Length);
            var cards = hero.GetComponentsInChildren<HeroCardItem>(true);
            var mailItems = mail.GetComponentsInChildren<MailItem>(true);
            Manager.ReleaseUI(mail);
            yield return null;
            foreach (var item in mailItems) Assert.IsTrue(item == null);
            Assert.AreEqual(0, MailDataManager.ListenerCount);
            last.GetComponentsInChildren<HeroCardItem>()[1].GetComponentInChildren<Button>().onClick.Invoke();
            var detail = UnityEngine.Object.FindObjectOfType<HeroDetailPanel>();
            Assert.IsNotNull(detail);
            var selected = typeof(HeroDetailPanel).GetField("currentHeroData",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(detail);
            Assert.AreSame(heroes[401], selected);
            Manager.CloseUI(hero);
            Assert.AreEqual(0, hero.GetComponentsInChildren<HeroCardItem>().Length);
            Manager.ReleaseUI(hero);
            yield return null;
            foreach (var card in cards) Assert.IsTrue(card == null);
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
            prefab.NeedPlayOpenAnimation=false;
            UIRegistry.Initialize(new[] { new UIDefinition("test.fixture", UIResourceSource.DirectPrefab, prefab, null, UIType.Panel, UILayer.Panel, UIInstancePolicy.Multiple) });
            var first=Manager.OpenUI<UIBase>("test.fixture");var second=Manager.OpenUI<UIBase>("test.fixture");
            Assert.AreEqual(0,first.GetComponent<CanvasGroup>().alpha);
            Manager.Back();yield return new WaitForSecondsRealtime(.25f);
            Assert.IsTrue(first.GetComponent<CanvasGroup>().interactable);
            Assert.AreEqual(UIState.Closed,second.State);
            var opened=new List<UIBase>();
            for(int i=0;i<20;i++)opened.Add(Manager.OpenUI<UIBase>("test.fixture"));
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
