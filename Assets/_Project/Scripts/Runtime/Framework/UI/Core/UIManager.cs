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
        private T OpenResolved<T>(UIDefinition definition, UIBase prefab, object data) where T : UIBase
        {
            if (resetting) return null;
            definition.ValidatePrefab(prefab);
            if (!(prefab is T)) throw new InvalidOperationException($"[UI] Key='{definition.Key}': expected {typeof(T).Name}, got {prefab.GetType().Name}.");
            Transform parent = null;
            if (uiRoot) uiRoot.TryGetLayerRoot(definition.Layer, out parent);
            if (!parent) throw new InvalidOperationException($"[UI] Key='{definition.Key}': missing layer/root {definition.Layer}.");
            if (definition.Type == UIType.Popup && !uiRoot.PopupMask)
                throw new InvalidOperationException($"[UI] Key='{definition.Key}': PopupMask is required.");
            var watch = Stopwatch.StartNew();
            int key = prefab.GetInstanceID();
            T ui = null;
            foreach (var pair in instances)
            {
                if (prefabIds[pair.Key] == key && pair.Value && !ReferenceEquals(pair.Value.Definition, definition))
                    throw new InvalidOperationException($"[UI] Key='{definition.Key}': prefab already belongs to another definition. Reset the session before replacing the catalog.");
                if (prefabIds[pair.Key] == key && pair.Value && !pair.Value.IsDisposed &&
                    (definition.InstancePolicy == UIInstancePolicy.Single || pair.Value.State == UIState.Closed))
                { ui = pair.Value as T; break; }
            }
            if (!ui)
            {
                ui = (T)Instantiate(prefab, parent, false);
                ui.ApplyDefinition(definition);
                int id = ui.GetInstanceID();
                instances.Add(id, ui);
                prefabIds.Add(id, key);
                ui.Disposed += Forget;
            }
            cache.Remove(ui);
            if (ui.Type == UIType.Panel) { panels.Remove(ui); panels.Add(ui); }
            if (ui.Type == UIType.Popup) { popups.Remove(ui); popups.Add(ui); }
            ui.transform.SetAsLastSibling();
            try
            {
                ui.Open(data, RefreshPresentation);
            }
            catch
            {
                // A partially initialized or refreshed view cannot safely return to the cache.
                ReleaseUI(ui);
                throw;
            }
            RefreshPresentation();
            LastOpenMilliseconds = watch.Elapsed.TotalMilliseconds;
            return ui;
        }
        public T OpenUI<T>(string key, object data = null) where T : UIBase
        {
            var definition = UIRegistry.GetRequired(key);
            var prefab = definition.Source == UIResourceSource.DirectPrefab ? definition.Prefab : loader.LoadUI<UIBase>(definition.ResourcePath);
            return OpenResolved<T>(definition, prefab, data);
        }
        /// <summary>Same key/type shares one intent; latest data wins. Cancellation cancels the shared intent.</summary>
        public async Task<UIOpenResult<T>> OpenUIAsync<T>(string key, object data = null,
            CancellationToken cancellation = default) where T : UIBase
        {
            if (cancellation.IsCancellationRequested || resetting) return UIOpenResult<T>.Cancelled();
            UIDefinition definition;
            try { definition = UIRegistry.GetRequired(key); }
            catch (Exception e) { return UIOpenResult<T>.Failed(e.Message); }
            string requestKey = typeof(T).FullName + ":" + key;
            if (!pending.TryGetValue(requestKey, out Pending request) || request.Cancellation.IsCancellationRequested)
            {
                request = new Pending { Data = data };
                pending[requestKey] = request;
                request.Task = CompleteOpen<T>(requestKey, definition, request, session);
            }
            else request.Data = data;
            using (cancellation.Register(() => request.Cancellation.Cancel()))
            {
                UIBase result = await request.Task;
                if (request.Error != null) return UIOpenResult<T>.Failed(request.Error);
                return result ? UIOpenResult<T>.Success((T)result) : UIOpenResult<T>.Cancelled();
            }
        }
        private async Task<UIBase> CompleteOpen<T>(string key, UIDefinition definition, Pending request, int generation) where T : UIBase
        {
            await Task.Yield();
            try
            {
                UIBase prefab = definition.Source == UIResourceSource.DirectPrefab ? definition.Prefab :
                    await loader.LoadUIAsync<UIBase>(definition.ResourcePath, request.Cancellation.Token);
                if (!this || resetting || generation != session || request.Cancellation.IsCancellationRequested) return null;
                T ui = OpenResolved<T>(definition, prefab, request.Data);
                if (!ui) throw new InvalidOperationException("UI could not open: " + definition.Key);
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
            try { ui.Dispose(); }
            finally { if (ui) Destroy(ui.gameObject); }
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
            UIBase top = TopPopup ? TopPopup : panels.Count > 0 ? panels[panels.Count - 1] : null;
            if (top && top.CanCloseByBack) CloseUI(top);
        }
        private void RefreshPresentation()
        {
            if (!uiRoot) return;
            UIBase top = TopPopup;
            UIBase topPanel = panels.Count == 0 ? null : panels[panels.Count - 1];
            foreach (UIBase ui in instances.Values)
            {
                if (!ui || !ui.IsOpen) continue;
                bool hiddenPanel = ui.Type == UIType.Panel && ui != topPanel;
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
