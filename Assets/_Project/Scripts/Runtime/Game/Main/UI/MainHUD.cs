using SLG.Framework.RedPoints;
using SLG.Framework.UI.Base;
using SLG.Framework.UI.Core;
using SLG.Framework.UI.Loading;
using SLG.Game.Configuration.UI;
using SLG.Game.Features.Activity.UI;
using SLG.Game.Features.Chat.UI;
using SLG.Game.Features.Hero.UI;
using SLG.Game.Features.Mail.UI;
using SLG.Game.Shared.RedPoints;
using SLG.Game.Shared.UI;

namespace SLG.Game.Main.UI
{
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>
    /// SLG 主界面 HUD。
    /// 负责承载常驻入口按钮，例如邮件、武将、聊天、活动。
    /// </summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "", sourceAssembly: "SLG.Runtime", sourceClassName: "MainHUD")]
    public class MainHUD : UIBase
    {
        [Header("Panel Prefabs")]
        [SerializeField] private MailPanel mailPanelPrefab;
        [SerializeField] private HeroPanel heroPanelPrefab;

        [SerializeField] private ChatPanel chatPanel;
        [SerializeField] private ActivityPanel activityPanel;

        [Header("Buttons")]
        [SerializeField] private Button btnMail;
        [SerializeField] private Button btnHero;
        [SerializeField] private Button btnChat;
        [SerializeField] private Button btnActivity;
        [SerializeField] private Button btnBack;
        [SerializeField] private TMPro.TMP_Text loadingStatus;
        private bool loading;
        private void Update()
        {
            bool pending = UIManager.Instance && UIManager.Instance.PendingCount > 0;
            if (pending == loading) return;
            loading = pending;
            if (loadingStatus) loadingStatus.gameObject.SetActive(pending);
            if (btnBack) btnBack.gameObject.SetActive(pending);
        }
        public override void OnInit()
        {
            base.OnInit();

            BindButtons();
        }

        /// <summary>
        /// 绑定主界面按钮事件。
        /// </summary>
        private void BindButtons()
        {
            if (btnMail != null)
            {
                btnMail.onClick.AddListener(OpenMailPanel);
            }

            if (btnHero != null)
            {
                btnHero.onClick.AddListener(OpenHeroPanel);
            }

            if (btnChat != null)
            {
                btnChat.onClick.AddListener(OnClickChat);
            }

            if (btnActivity != null)
            {
                btnActivity.onClick.AddListener(OnClickActivity);
            }

            if (btnBack != null)
            {
                btnBack.onClick.AddListener(OnClickBack);
            }
        }

        private async void OpenMailPanel()
        {
            var manager = UIManager.Instance;
            var result = await manager.OpenUIAsync<MailPanel>(UIKeys.MailPanel);
            if (manager && GameUIService.Instance && result.Status == UIOpenStatus.Failed) GameUIService.Instance.ShowToast("加载失败，请重试");
        }

        private void OpenHeroPanel()
        {
            UIManager.Instance.OpenUI(heroPanelPrefab);
            RedPointManager.ClearSubTree(RedPointKeys.Hero);
        }

        private void OnClickChat()
        {
            UIManager.Instance.OpenUI(chatPanel);
            RedPointManager.ClearSubTree(RedPointKeys.Chat);
        }

        private void OnClickActivity()
        {
            UIManager.Instance.OpenUI(activityPanel);
            RedPointManager.ClearSubTree(RedPointKeys.Activity);
        }

        private void OnClickBack()
        {
            UIManager.Instance.Back();
        }

        protected override void OnDispose()
        {
            UnbindButtons();
            base.OnDispose();
        }
        private void UnbindButtons()
        {
            if (btnBack != null) btnBack.onClick.RemoveListener(OnClickBack);
            if (btnMail != null)
            {
                btnMail.onClick.RemoveListener(OpenMailPanel);
            }

            if (btnHero != null)
            {
                btnHero.onClick.RemoveListener(OpenHeroPanel);
            }

            if (btnChat != null)
            {
                btnChat.onClick.RemoveListener(OnClickChat);
            }

            if (btnActivity != null)
            {
                btnActivity.onClick.RemoveListener(OnClickActivity);
            }
        }
    }
}
