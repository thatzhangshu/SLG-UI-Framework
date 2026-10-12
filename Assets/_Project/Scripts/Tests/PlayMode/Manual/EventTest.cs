using SLG.Framework.Events;
using SLG.Game.Shared.Events;

namespace SLG.Tests.PlayMode.Manual
{
    using UnityEngine;

    /// <summary>
    /// EventManager 测试脚本。
    /// 测试完成后可以删除。
    /// </summary>
    public class EventTest : MonoBehaviour
    {
        private void OnEnable()
        {
            EventManager.AddListener(GameEvents.MailListChanged, OnMailListChanged);

            EventManager.AddListener<int>(
                GameEvents.MailUnreadCountChanged,
                OnMailUnreadCountChanged
            );
        }

        private void Start()
        {
            EventManager.Dispatch(GameEvents.MailListChanged);

            EventManager.Dispatch(GameEvents.MailUnreadCountChanged, 3);

            EventManager.DebugPrint();
        }

        private void OnDisable()
        {
            EventManager.RemoveListener(GameEvents.MailListChanged, OnMailListChanged);

            EventManager.RemoveListener<int>(
                GameEvents.MailUnreadCountChanged,
                OnMailUnreadCountChanged
            );
        }

        private void OnMailListChanged()
        {
            Debug.Log("[EventTest] MailListChanged received.");
        }

        private void OnMailUnreadCountChanged(int count)
        {
            Debug.Log($"[EventTest] MailUnreadCountChanged received. Count = {count}");
        }
    }
}
