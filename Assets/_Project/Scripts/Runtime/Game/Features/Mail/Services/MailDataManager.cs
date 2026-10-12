using SLG.Framework.Events;
using SLG.Game.Features.Mail.Data;
using SLG.Game.Shared.Events;

namespace SLG.Game.Features.Mail.Services
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>Session data owner. UI receives stable IDs and never mutates mail state.</summary>

    public static class MailDataManager
    {
        private static readonly List<MailData> mails = new();
        private static readonly Dictionary<int, MailData> byId = new();
        private static readonly List<MailChange> batch = new();
        private static int unread, batchDepth, nextId;
        public static bool IsInitialized { get; private set; }
        public static int Count => mails.Count;
        public static string Account { get; private set; } = "A";
        public static event Action<MailChange> Changed;
        public static MailData GetAt(int index) => mails[index];
        public static List<MailData> GetMailList() => new(mails);
        public static MailData GetMail(int id) => byId.TryGetValue(id, out var mail) ? mail : null;
        public static int GetUnreadCount() => unread;
        public static int IndexOf(int id)
        {
            for (int i = 0; i < mails.Count; i++) if (mails[i].MailId == id) return i;
            return -1;
        }
        public static int ListenerCount => Changed?.GetInvocationList().Length ?? 0;
        public static void InitMockData() { if (!IsInitialized) Reset("A", 100); }
        public static void Reset(string account, int count)
        {
            mails.Clear(); byId.Clear(); batch.Clear(); batchDepth = 0; unread = 0;
            Account = account;
            nextId = account == "B" ? 200000 : 100000;
            string[] titles = { "系统公告", "登录奖励", "战报通知", "同盟邀请", "资源补给" };
            for (int i = 0; i < Mathf.Clamp(count, 0, 10000); i++)
            {
                var mail = new MailData(++nextId, titles[i % titles.Length] + (i < 5 ? "" : " · " + (i + 1)),
                    $"领主 {account}：\n\n今日的消息已送达。请查看邮件内容与附件。\n\n感谢参与 SLG UI 原型演示。",
                    i % 2 == 0 ? "系统" : "活动中心", i == 0 ? "刚刚" : $"{i + 1} 分钟前", i % 3 == 0, i % 5 == 1);
                mails.Add(mail); byId.Add(mail.MailId, mail);
                if (!mail.IsRead) unread++;
            }
            IsInitialized = true;
            Publish(new MailChange(MailChangeKind.Reset));
        }
        public static int AddMail(string title = "新的系统邮件")
        {
            var mail = new MailData(++nextId, title, "新增消息，用于验证增量更新与滚动锚点。", "系统", "刚刚", false, false);
            mails.Insert(0, mail); byId.Add(mail.MailId, mail); unread++;
            Publish(new MailChange(MailChangeKind.Insert, mail.MailId));
            return mail.MailId;
        }
        public static void MarkMailRead(int id)
        {
            var mail = GetMail(id);
            if (mail == null || mail.IsRead) return;
            mail.MarkRead(); unread--;
            EventManager.Dispatch(GameEvents.MailRead, id);
            Publish(new MailChange(MailChangeKind.Update, id));
        }
        public static bool DeleteMail(int id)
        {
            var mail = GetMail(id);
            if (mail == null) return false;
            mails.Remove(mail); byId.Remove(id);
            if (!mail.IsRead) unread--;
            EventManager.Dispatch(GameEvents.MailDeleted, id);
            Publish(new MailChange(MailChangeKind.Remove, id));
            return true;
        }
        public static bool ClaimReward(int id)
        {
            var mail = GetMail(id);
            if (mail == null || !mail.HasReward) return false;
            mail.ClearReward();
            Publish(new MailChange(MailChangeKind.Update, id));
            return true;
        }
        public static IDisposable BeginBatch() { batchDepth++; return new BatchScope(); }
        private sealed class BatchScope : IDisposable
        {
            private bool disposed;
            public void Dispose()
            {
                if (disposed) return;
                disposed = true;
                if (--batchDepth != 0) return;
                foreach (var change in batch) Changed?.Invoke(change);
                batch.Clear();
                NotifyLegacy();
            }
        }
        private static void Publish(MailChange change)
        {
            if (batchDepth > 0) { batch.Add(change); return; }
            Changed?.Invoke(change);
            NotifyLegacy();
        }
        private static void NotifyLegacy()
        {
            EventManager.Dispatch(GameEvents.MailListChanged);
            EventManager.Dispatch(GameEvents.MailUnreadCountChanged, unread);
        }
        public static void ClearAll()
        {
            mails.Clear(); byId.Clear(); unread = 0; IsInitialized = false;
            Publish(new MailChange(MailChangeKind.Reset));
        }
        public static void Shutdown()
        {
            mails.Clear(); byId.Clear(); batch.Clear(); Changed = null;
            unread = batchDepth = 0; IsInitialized = false;
        }
        public static void DebugPrint() => Debug.Log($"[Mail] Account={Account} Count={Count} Unread={unread} Listeners={ListenerCount}");
    }
}
