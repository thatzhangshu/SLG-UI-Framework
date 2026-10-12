using SLG.Framework.Events;
using SLG.Game.Features.Mail.Services;
using SLG.Game.Shared.Events;

namespace SLG.Tests.PlayMode.Manual
{
    using UnityEngine;

    /// <summary>
    /// MailDataManager 测试脚本。
    /// Day 1 测试完成后可以删除或禁用。
    /// </summary>
    public class MailDataManagerTest : MonoBehaviour
    {
        private void OnEnable()
        {
            EventManager.AddListener(GameEvents.MailListChanged, OnMailListChanged);

            EventManager.AddListener<int>(
                GameEvents.MailUnreadCountChanged,
                OnMailUnreadCountChanged
            );

            EventManager.AddListener<int>(
                GameEvents.MailRead,
                OnMailRead
            );

            EventManager.AddListener<int>(
                GameEvents.MailDeleted,
                OnMailDeleted
            );
        }

        private void Start()
        {
            Debug.Log("[MailDataManagerTest] Start Test");

            MailDataManager.DebugPrint();

            MailDataManager.MarkMailRead(1001);

            MailDataManager.DeleteMail(1002);

            MailDataManager.DebugPrint();
        }

        private void OnDisable()
        {
            EventManager.RemoveListener(GameEvents.MailListChanged, OnMailListChanged);

            EventManager.RemoveListener<int>(
                GameEvents.MailUnreadCountChanged,
                OnMailUnreadCountChanged
            );

            EventManager.RemoveListener<int>(
                GameEvents.MailRead,
                OnMailRead
            );

            EventManager.RemoveListener<int>(
                GameEvents.MailDeleted,
                OnMailDeleted
            );
        }

        private void OnMailListChanged()
        {
            Debug.Log("[MailDataManagerTest] Event Received: MailListChanged");
        }

        private void OnMailUnreadCountChanged(int unreadCount)
        {
            Debug.Log($"[MailDataManagerTest] Event Received: MailUnreadCountChanged = {unreadCount}");
        }

        private void OnMailRead(int mailId)
        {
            Debug.Log($"[MailDataManagerTest] Event Received: MailRead. MailId = {mailId}");
        }

        private void OnMailDeleted(int mailId)
        {
            Debug.Log($"[MailDataManagerTest] Event Received: MailDeleted. MailId = {mailId}");
        }
    }
}
