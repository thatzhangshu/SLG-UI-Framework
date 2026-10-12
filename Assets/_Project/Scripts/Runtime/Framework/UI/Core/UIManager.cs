using SLG.Framework.UI.Base;
using SLG.Framework.UI.Configuration;
using SLG.Framework.UI.Layers;
using SLG.Framework.UI.Loading;

namespace SLG.Framework.UI.Core
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Threading;
    using System.Threading.Tasks;
    using UnityEngine;
    using Debug = UnityEngine.Debug;

    /// <summary>Scene-scoped owner: prefab identity, instance identity and requests are separate.</summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "", sourceAssembly: "SLG.Runtime", sourceClassName: "UIManager")]
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }
        [SerializeField] private UIRoot uiRoot;
        [SerializeField, Min(0)] private int maxCachedInstances = 12;
        private IUIResourceLoader loader;
        private readonly Dictionary<int, UIBase> instances = new();
        private readonly Dictionary<int, int> prefabIds = new();
        private readonly List<UIBase> panels = new(), popups = new(), cache = new();
        private readonly Dictionary<string, Pending> pending = new();
        private int session;
        private bool resetting;
        public int InstanceCount => instances.Count;
        public int CacheCount => cache.Count;
        public int PendingCount => pending.Count;
        public int OpenCount => InstanceCount - CacheCount;
        public double LastOpenMilliseconds { get; private set; }
        public UIBase TopPopup => popups.Count == 0 ? null : popups[popups.Count - 1];
        private sealed class Pending
        {
            public object Data;
            public CancellationTokenSource Cancellation = new();
            public Task<UIBase> Task;
            public string Error;
        }
        private void Awake()
        {
            if (Instance && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            loader = new ResourcesUIResourceLoader();
        }
        public void Configure(UIRoot root, IUIResourceLoader resourceLoader)
        {
            if (instances.Count != 0 || pending.Count != 0) throw new InvalidOperationException("Configure only an idle manager.");
            uiRoot = root;
            loader = resourceLoader ?? new ResourcesUIResourceLoader();
        }
        public void SetResourceLoader(IUIResourceLoader resourceLoader)
        {
            if (pending.Count != 0) throw new InvalidOperationException("Cancel pending requests before replacing the loader.");
            loader = resourceLoader ?? throw new ArgumentNullException(nameof(resourceLoader));
        }
        public T OpenUI<T>(T prefab, object data = null) where T : UIBase
        {
            if (!prefab || resetting) return null;
            Transform parent = uiRoot ? uiRoot.GetLayerRoot(prefab.uiLayer) : null;
            if (!parent) { Debug.LogError("[UI] Missing layer/root: " + prefab.uiLayer); return null; }
            if (prefab.uiType == UIType.Popup && !uiRoot.PopupMask)
            { Debug.LogError("[UI] PopupMask is required."); return null; }
            var watch = Stopwatch.StartNew();
            int key = prefab.GetInstanceID();
            T ui = null;
            foreach (var pair in instances)
            {
                if (prefabIds[pair.Key] == key && pair.Value && !pair.Value.IsDisposed &&
                    (prefab.IsSingleton || pair.Value.State == UIState.Closed))
                { ui = pair.Value as T; break; }
            }
            if (!ui)
            {
                ui = Instantiate(prefab, parent, false);
                int id = ui.GetInstanceID();
                instances.Add(id, ui);
                prefabIds.Add(id, key);
                ui.Disposed += Forget;
            }
            cache.Remove(ui);
            if (ui.uiType == UIType.Panel) { panels.Remove(ui); panels.Add(ui); }
            if (ui.uiType == UIType.Popup) { popups.Remove(ui); popups.Add(ui); }
            ui.transform.SetAsLastSibling();
            ui.Open(data, RefreshPresentation);
            RefreshPresentation();
            LastOpenMilliseconds = watch.Elapsed.TotalMilliseconds;
            return ui;
        }
        public T OpenUI<T>(string key, object data = null) where T : UIBase
        {
            var config = UIRegistry.GetConfig(key);
            return config == null ? null : OpenUI(loader.LoadUI<T>(config.PrefabPath), data);
        }
        /// <summary>Same key/type shares one intent; latest data wins. Cancellation cancels the shared intent.</summary>
        public async Task<UIOpenResult<T>> OpenUIAsync<T>(string key, object data = null,
            CancellationToken cancellation = default) where T : UIBase
        {
            if (cancellation.IsCancellationRequested || resetting) return UIOpenResult<T>.Cancelled();
            var config = UIRegistry.GetConfig(key);
            if (config == null) return UIOpenResult<T>.Failed("Unknown UI key: " + key);
            string requestKey = typeof(T).FullName + ":" + key;
            if (!pending.TryGetValue(requestKey, out Pending request) || request.Cancellation.IsCancellationRequested)
            {
                request = new Pending { Data = data };
                pending[requestKey] = request;
                request.Task = CompleteOpen<T>(requestKey, config.PrefabPath, request, session);
            }
            else request.Data = data;
            using (cancellation.Register(() => request.Cancellation.Cancel()))
            {
                UIBase result = await request.Task;
                if (request.Error != null) return UIOpenResult<T>.Failed(request.Error);
                return result ? UIOpenResult<T>.Success((T)result) : UIOpenResult<T>.Cancelled();
            }
        }
        private async Task<UIBase> CompleteOpen<T>(string key, string path, Pending request, int generation) where T : UIBase
        {
            await Task.Yield();
            try
            {
                T prefab = await loader.LoadUIAsync<T>(path, request.Cancellation.Token);
                if (!this || resetting || generation != session || request.Cancellation.IsCancellationRequested) return null;
                if (!prefab) throw new InvalidOperationException("Prefab/component missing: " + path);
                T ui = OpenUI(prefab, request.Data);
                if (!ui) throw new InvalidOperationException("UI could not open: " + path);
                return ui;
            }
            catch (OperationCanceledException) { return null; }
            catch (Exception e)
            {
                // A stale failed request must not surface errors in the next session.
                if (this && generation == session && !request.Cancellation.IsCancellationRequested)
                    request.Error = e.Message;
                return null;
            }
            finally
            {
                if (pending.TryGetValue(key, out var current) && ReferenceEquals(current, request)) pending.Remove(key);
            }
        }
        public void CancelOpen<T>(string key) where T : UIBase
        {
            string id = typeof(T).FullName + ":" + key;
            if (pending.TryGetValue(id, out var request))
            { pending.Remove(id); request.Cancellation.Cancel(); }
        }
        public void CloseUI(UIBase ui)
        {
            if (!ui || !instances.ContainsKey(ui.GetInstanceID())) return;
            ui.Close(() =>
            {
                panels.Remove(ui); popups.Remove(ui);
                if (ui.ShouldCache) { cache.Remove(ui); cache.Add(ui); TrimCache(); }
                else ReleaseUI(ui);
                RefreshPresentation();
            });
        }
        public void ReleaseUI(UIBase ui)
        {
            if (!ui) return;
            ui.Dispose();
            if (ui) Destroy(ui.gameObject);
        }
        private void Forget(UIBase ui)
        {
            int id = ui.GetInstanceID();
            instances.Remove(id); prefabIds.Remove(id);
            panels.Remove(ui); popups.Remove(ui); cache.Remove(ui);
            ui.Disposed -= Forget;
            if (!resetting) RefreshPresentation();
        }
        public void TrimCache() { while (cache.Count > maxCachedInstances) ReleaseUI(cache[0]); }
        public void Back()
        {
            if (pending.Count > 0)
            {
                foreach (var request in pending.Values) request.Cancellation.Cancel();
                pending.Clear();
                return;
            }
            if (TopPopup) CloseUI(TopPopup);
            else if (panels.Count > 0) CloseUI(panels[panels.Count - 1]);
        }
        private void RefreshPresentation()
        {
            if (!uiRoot) return;
            UIBase top = TopPopup;
            UIBase topPanel = panels.Count == 0 ? null : panels[panels.Count - 1];
            foreach (UIBase ui in instances.Values)
            {
                if (!ui || !ui.IsOpen) continue;
                bool hiddenPanel = ui.uiType == UIType.Panel && ui != topPanel;
                ui.SetPresentation(top ? ui == top : !hiddenPanel, hiddenPanel);
            }
            if (uiRoot.PopupMask)
            {
                if (top)
                {
                    top.transform.SetAsLastSibling();
                    uiRoot.PopupMask.transform.SetSiblingIndex(top.transform.GetSiblingIndex());
                    top.transform.SetAsLastSibling();
                    uiRoot.PopupMask.Show(top);
                }
                else uiRoot.PopupMask.Hide();
            }
        }
        public void ResetSession()
        {
            resetting = true; session++;
            foreach (Pending p in pending.Values) p.Cancellation.Cancel();
            pending.Clear();
            foreach (UIBase ui in new List<UIBase>(instances.Values)) ReleaseUI(ui);
            instances.Clear(); prefabIds.Clear(); panels.Clear(); popups.Clear(); cache.Clear();
            resetting = false;
            RefreshPresentation();
        }
        public void DebugPrint()
        {
            Debug.Log($"[UI] Open={OpenCount} Cached={CacheCount} Pending={PendingCount} OpenCPU={LastOpenMilliseconds:F2}ms");
            foreach (var pair in instances) Debug.Log($"[UI] {pair.Key} {pair.Value.name} {pair.Value.State}");
        }
        private void OnDestroy()
        {
            if (Instance != this) return;
            ResetSession();
            Instance = null;
        }
    }
}
