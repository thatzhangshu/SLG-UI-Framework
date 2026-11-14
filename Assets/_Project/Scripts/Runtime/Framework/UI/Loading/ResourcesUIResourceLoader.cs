using SLG.Framework.UI.Base;

namespace SLG.Framework.UI.Loading
{
    using UnityEngine;

    /// <summary>
    /// 基于 Resources 的 UI 资源加载器。
    ///
    /// 路径示例：
    /// Assets/_Project/Resources/UI/Features/Mail/Views/MailPanel.prefab
    /// 加载路径：
    /// UI/Features/Mail/Views/MailPanel
    /// </summary>

    public class ResourcesUIResourceLoader : IUIResourceLoader
    {
        public async System.Threading.Tasks.Task<T> LoadUIAsync<T>(string path,
            System.Threading.CancellationToken cancellation) where T : UIBase
        {
            cancellation.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(path)) throw new System.ArgumentException("Empty resource path.");
            ResourceRequest request = Resources.LoadAsync<GameObject>(path);
            var completion = new System.Threading.Tasks.TaskCompletionSource<bool>();
            System.Action<AsyncOperation> done = _ => completion.TrySetResult(true);
            request.completed += done;
            if (request.isDone) completion.TrySetResult(true);
            using (cancellation.Register(() => completion.TrySetCanceled()))
            {
                try
                {
                    await completion.Task;
                    cancellation.ThrowIfCancellationRequested();
                    var prefab = request.asset as GameObject;
                    return prefab ? prefab.GetComponent<T>() : null;
                }
                finally { request.completed -= done; }
            }
        }

        public T LoadUI<T>(string path) where T : UIBase
        {
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError("[ResourcesUIResourceLoader] LoadUI failed. Path is empty.");
                return null;
            }

            GameObject prefabObject = Resources.Load<GameObject>(path);

            if (prefabObject == null)
            {
                Debug.LogError($"[ResourcesUIResourceLoader] LoadUI failed. Prefab not found. Path = Resources/{path}");
                return null;
            }

            T uiPrefab = prefabObject.GetComponent<T>();

            if (uiPrefab == null)
            {
                Debug.LogError(
                    $"[ResourcesUIResourceLoader] LoadUI failed. " +
                    $"Prefab does not have component {typeof(T).Name}. Path = Resources/{path}"
                );
                return null;
            }

            return uiPrefab;
        }
    }
}
