using SLG.Bootstrap;
using SLG.Diagnostics.Loading;
using SLG.Framework.Events;
using SLG.Framework.UI.Core;
using SLG.Framework.UI.Loading;
using SLG.Game.Configuration.UI;
using SLG.Game.Features.Mail.Services;
using SLG.Game.Features.Mail.UI;
using SLG.Game.Shared.UI;

namespace SLG.Diagnostics.UI
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using TMPro;
    using Unity.Profiling;
    using UnityEngine;
    using UnityEngine.Profiling;
    using UnityEngine.UI;

    /// <summary>Prefab-authored development controls. Never creates UI objects.</summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "", sourceAssembly: "SLG.Runtime", sourceClassName: "DemoDiagnostics")]
    public class DemoDiagnostics : MonoBehaviour
    {
        [SerializeField] private TMP_Text status;
        [SerializeField] private Button toggle;
        [SerializeField] private GameObject controls;
        [SerializeField] private Button openMail, scale, mode, account, mutate, slow, fail, record, stress;
        private DiagnosticUIResourceLoader loader;
        private readonly List<float> frames = new(1200);
        private ProfilerRecorder gcRecorder;
        private bool recording, runningStress;
        private float nextRefresh, remaining;
        private long gcBytes;
        private MailPanel panel;
        private IEnumerator Start()
        {
            yield return null;
            if (!Application.isEditor && !Debug.isDebugBuild) { gameObject.SetActive(false); yield break; }
            loader = new DiagnosticUIResourceLoader(new ResourcesUIResourceLoader());
            if (toggle) toggle.onClick.AddListener(Toggle);
            UIManager.Instance.SetResourceLoader(loader);
            openMail.onClick.AddListener(Open);
            scale.onClick.AddListener(ChangeScale);
            mode.onClick.AddListener(ChangeMode);
            account.onClick.AddListener(SwitchAccount);
            mutate.onClick.AddListener(Mutate);
            slow.onClick.AddListener(Slow);
            fail.onClick.AddListener(Fail);
            record.onClick.AddListener(Record);
            stress.onClick.AddListener(Stress);
            gcRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        }
        private async void Open()
        {
            var result = await UIManager.Instance.OpenUIAsync<MailPanel>(UIKeys.MailPanel);
            if (result.Status == UIOpenStatus.Success) panel = result.UI;
            else if (result.Status == UIOpenStatus.Failed) GameUIService.Instance.ShowToast("加载失败：请再次打开重试");
        }
        private void Toggle() { if(controls) controls.SetActive(!controls.activeSelf); }
        private void ChangeScale()
        {
            int n = MailDataManager.Count < 1000 ? 1000 : MailDataManager.Count < 10000 ? 10000 : 100;
            MailDataManager.Reset(MailDataManager.Account, n);
            Open();
        }
        private void ChangeMode()
        {
            if (panel && panel.IsOpen) panel.SetVirtualized(!panel.Virtualized);
            else Open();
        }
        private void SwitchAccount()
        {
            FindObjectOfType<GameLauncher>().SwitchSession(MailDataManager.Account == "A" ? "B" : "A", 100);
            panel = null;
        }
        private void Mutate()
        {
            using (MailDataManager.BeginBatch())
            {
                for (int i = 0; i < Mathf.Min(20, MailDataManager.Count); i++)
                    MailDataManager.MarkMailRead(MailDataManager.GetAt(i).MailId);
                for (int i = 0; i < 10; i++) MailDataManager.AddMail();
            }
        }
        private void Slow()
        {
            loader.DelayMilliseconds = loader.DelayMilliseconds == 0 ? 1500 : 0;
            GameUIService.Instance.ShowToast(loader.DelayMilliseconds == 0 ? "已关闭延迟" : "已启用 1.5 秒加载延迟");
        }
        private void Fail() { loader.FailNext = true; GameUIService.Instance.ShowToast("下次异步打开将失败，可重试"); }
        private void Record()
        {
            frames.Clear(); gcBytes = 0; remaining = 10; recording = true;
            GameUIService.Instance.ShowToast("开始记录 10 秒，请滚动列表");
        }
        private void Update()
        {
            if (recording)
            {
                frames.Add(Time.unscaledDeltaTime * 1000);
                if (gcRecorder.Valid) gcBytes += gcRecorder.LastValue;
                remaining -= Time.unscaledDeltaTime;
                if (remaining <= 0) SaveReport();
            }
            if (Time.unscaledTime < nextRefresh || !status || !UIManager.Instance) return;
            nextRefresh = Time.unscaledTime + .5f;
            var ui = UIManager.Instance;
            status.text = $"账号 {MailDataManager.Account} | 数据 {MailDataManager.Count} | UI {ui.OpenCount}/{ui.CacheCount} | 请求 {ui.PendingCount}\n" +
                $"Item {panel?.ActiveItemCount ?? 0}/{panel?.PooledItemCount ?? 0} | 绑定 {panel?.BindCount ?? 0} | 监听 {EventManager.TotalListenerCount + MailDataManager.ListenerCount}\n" +
                $"{(panel && !panel.Virtualized ? "全量池化" : "虚拟列表")} | {(recording ? "采样中" : runningStress ? "压力测试中" : "就绪")} | GC帧 {(gcRecorder.Valid ? gcRecorder.LastValue : -1)} B";
        }
        private void SaveReport()
        {
            recording = false;
            if (frames.Count == 0) return;
            frames.Sort();
            string report = $"UTC={DateTime.UtcNow:o}\nDevice={SystemInfo.deviceModel}\nOS={SystemInfo.operatingSystem}\nUnity={Application.unityVersion}\n" +
                $"Resolution={Screen.width}x{Screen.height}\nEditor={Application.isEditor}\nDevelopment={Debug.isDebugBuild}\n" +
                $"Data={MailDataManager.Count}\nVirtualized={(!panel || panel.Virtualized)}\nSamples={frames.Count}\n" +
                $"FrameP50Ms={frames[frames.Count / 2]:F2}\nFrameP95Ms={frames[Mathf.Min(frames.Count - 1, (int)(frames.Count * .95f))]:F2}\n" +
                $"WholeAppGCBytes={gcBytes}\nManagedUsedBytes={Profiler.GetMonoUsedSizeLong()}\n" +
                $"Items={panel?.ActiveItemCount ?? 0}\nBindings={panel?.BindCount ?? 0}\n";
            string path = Path.Combine(Application.persistentDataPath, "ui-performance-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".txt");
            File.WriteAllText(path, report);
            Debug.Log("[Diagnostics] Report: " + path + "\n" + report);
            GameUIService.Instance.ShowToast("性能记录已保存，路径见日志");
        }
        private void Stress() { if (!runningStress) StartCoroutine(StressRoutine()); }
        private IEnumerator StressRoutine()
        {
            runningStress = true;
            int baseline = MailDataManager.ListenerCount;
            for (int i = 0; i < 200; i++)
            {
                var request = UIManager.Instance.OpenUIAsync<MailPanel>(UIKeys.MailPanel);
                yield return new WaitUntil(() => request.IsCompleted);
                if (request.Result.UI) UIManager.Instance.ReleaseUI(request.Result.UI);
                yield return null;
            }
            runningStress = false;
            Debug.Log($"[Stress] 200 cycles. Mail listeners {baseline} -> {MailDataManager.ListenerCount}");
            GameUIService.Instance.ShowToast("200 次开关结束，诊断结果见日志");
        }
        private void OnDestroy()
        {
            gcRecorder.Dispose();
            if(toggle) toggle.onClick.RemoveListener(Toggle);
            if (openMail) openMail.onClick.RemoveListener(Open);
            if (scale) scale.onClick.RemoveListener(ChangeScale);
            if (mode) mode.onClick.RemoveListener(ChangeMode);
            if (account) account.onClick.RemoveListener(SwitchAccount);
            if (mutate) mutate.onClick.RemoveListener(Mutate);
            if (slow) slow.onClick.RemoveListener(Slow);
            if (fail) fail.onClick.RemoveListener(Fail);
            if (record) record.onClick.RemoveListener(Record);
            if (stress) stress.onClick.RemoveListener(Stress);
        }
    }
}
