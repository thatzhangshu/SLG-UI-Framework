using SLG.Framework.UI.Base;
using SLG.Framework.UI.Core;
using SLG.Game.Features.Mail.Data;
using SLG.Game.Features.Mail.Services;
using SLG.Game.Shared.UI;

namespace SLG.Game.Features.Mail.UI
{
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>
    /// 邮件详情弹窗。
    ///
    /// 职责：
    /// 1. 显示邮件详情
    /// 2. 打开时标记邮件已读
    /// 3. 删除邮件前弹出 ConfirmPopup
    /// 4. 删除成功后显示 Toast
    ///
    /// 注意：
    /// MailDetailPopup 不保存邮件列表，
    /// 邮件真实数据仍由 MailDataManager 管理。
    /// </summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "", sourceAssembly: "SLG.Runtime", sourceClassName: "MailDetailPopup")]
    public partial class MailDetailPopup : UIPopupBase
    {
        private MailData currentData;

        protected override void OnEnter(object data) => BindData(data);
        protected override void OnRefresh(object data) => BindData(data);

        private void BindData(object data)
        {
            SetData(data is int id ? MailDataManager.GetMail(id) : data as MailData);
        }

        protected override void OnCreate()
        {
            if (btnClose != null)
            {
                btnClose.onClick.AddListener(OnClickClose);
            }

            if (btnDelete != null)
            {
                btnDelete.onClick.AddListener(OnClickDelete);
            }

            if (btnReceiveReward != null)
            {
                btnReceiveReward.onClick.AddListener(OnClickReceiveReward);
            }
        }

        protected override void OnClosed()
        {
            currentData = null;
        }

        protected override void OnDispose()
        {
            currentData = null;
            if (btnClose != null)
            {
                btnClose.onClick.RemoveListener(OnClickClose);
            }

            if (btnDelete != null)
            {
                btnDelete.onClick.RemoveListener(OnClickDelete);
            }

            if (btnReceiveReward != null)
            {
                btnReceiveReward.onClick.RemoveListener(OnClickReceiveReward);
            }
        }

        public void SetData(MailData mailData)
        {
            currentData = mailData;

            if (currentData == null)
            {
                GameUIService.Instance.ShowToast("邮件不存在或已删除");
                UIManager.Instance.CloseUI(this);
                return;
            }

            if (!currentData.IsRead)
            {
                MailDataManager.MarkMailRead(currentData.MailId);
            }

            RefreshView();
        }

        private void RefreshView()
        {
            if (currentData == null)
            {
                return;
            }

            if (txtTitle != null)
            {
                txtTitle.text = currentData.Title;
            }

            if (txtSender != null)
            {
                txtSender.text = currentData.Sender;
            }

            if (txtTime != null)
            {
                txtTime.text = currentData.TimeText;
            }

            if (txtContent != null)
            {
                txtContent.text = currentData.Content;
            }

            if (rewardNode != null)
            {
                rewardNode.SetActive(currentData.HasReward);
            }

            if (btnReceiveReward != null)
            {
                btnReceiveReward.gameObject.SetActive(currentData.HasReward);
            }
        }

        private void OnClickClose()
        {
            UIManager.Instance.CloseUI(this);
        }

        private void OnClickDelete()
        {
            if (currentData == null)
            {
                return;
            }

            int mailId = currentData.MailId;
            string title = currentData.Title;

            GameUIService.Instance.ShowConfirm(
                "确认删除",
                $"是否删除邮件：{title}？",
                () =>
                {
                    MailDataManager.DeleteMail(mailId);

                    UIManager.Instance.CloseUI(this);

                    GameUIService.Instance.ShowToast("邮件已删除");
                },
                () =>
                {
                    GameUIService.Instance.ShowToast("已取消删除");
                }
            );
        }

        private void OnClickReceiveReward()
        {
            if (currentData == null)
            {
                return;
            }

            if (!currentData.HasReward)
            {
                GameUIService.Instance.ShowToast("当前邮件没有可领取奖励");
                return;
            }

            if (!MailDataManager.ClaimReward(currentData.MailId))
            {
                GameUIService.Instance.ShowToast("奖励已领取或邮件已删除");
                return;
            }

            RefreshView();

            GameUIService.Instance.ShowToast("奖励已领取");
        }
    }
}
