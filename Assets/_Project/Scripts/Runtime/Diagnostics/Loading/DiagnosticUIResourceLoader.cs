using SLG.Framework.UI.Base;
using SLG.Framework.UI.Loading;

namespace SLG.Diagnostics.Loading
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>Explicit development-only fault injection; delegates actual loading to the production provider.</summary>

    public sealed class DiagnosticUIResourceLoader : IUIResourceLoader
    {
        private readonly IUIResourceLoader inner;
        public int DelayMilliseconds;
        public bool FailNext;
        public DiagnosticUIResourceLoader(IUIResourceLoader inner) { this.inner = inner; }
        public T LoadUI<T>(string path) where T : UIBase => inner.LoadUI<T>(path);
        public async Task<T> LoadUIAsync<T>(string path, CancellationToken cancellation) where T : UIBase
        {
            bool fail = FailNext;
            FailNext = false;
            if (DelayMilliseconds > 0) await Task.Delay(DelayMilliseconds, cancellation);
            cancellation.ThrowIfCancellationRequested();
            if (fail) throw new InvalidOperationException("Injected load failure (retry succeeds).");
            return await inner.LoadUIAsync<T>(path, cancellation);
        }
    }
}
