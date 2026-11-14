using SLG.Framework.Events;
using SLG.Framework.RedPoints;
using SLG.Framework.UI.Core;
using SLG.Framework.UI.Configuration;
using SLG.Game.Configuration;
using SLG.Game.Configuration.RedPoints;
using SLG.Game.Configuration.UI;
using SLG.Game.Features.Mail.Services;
using SLG.Game.Integration.RedPoints;
using SLG.Game.Main.UI;

namespace SLG.Bootstrap
{
    using UnityEngine;

    /// <summary>Owns the local demo session. A/B are local fixtures, not real authentication.</summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "", sourceAssembly: "SLG.Runtime", sourceClassName: "GameLauncher")]
    public class GameLauncher : MonoBehaviour
    {
        [SerializeField] private UICatalog uiCatalog;
        public UICatalog Catalog => uiCatalog;
        private bool ready;
        [SerializeField, Range(0, 10000)] private int initialMailCount = 100;
        private static GameLauncher owner;
        private void Awake()
        {
            if (owner && owner != this) { Destroy(gameObject); return; }
            owner = this;
            try { UIRegistry.Initialize(uiCatalog); }
            catch (System.Exception error)
            {
                Debug.LogError("[GameLauncher] UI catalog initialization failed: " + error.Message, this);
                enabled = false;
                return;
            }
            ConfigManager.LoadAll();
            ready = true;
        }
        private void Start() { SwitchSession("A", initialMailCount); }
        public void SwitchSession(string account, int count)
        {
            if (!ready) return;
            if (UIManager.Instance) UIManager.Instance.ResetSession();
            MailRedPointBinding.Shutdown();
            MailDataManager.Shutdown();
            EventManager.ClearAll();
            RedPointManager.Shutdown();
            RedPointManager.Initialize();
            GameRedPointRegistration.RegisterAll();
            MailRedPointBinding.Initialize();
            MailDataManager.Reset(account, count);
            if (UIManager.Instance) UIManager.Instance.OpenUI<MainHUD>(UIKeys.MainHUD);
        }
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && UIManager.Instance) UIManager.Instance.Back();
        }
        private void OnDestroy()
        {
            if (owner != this) return;
            owner = null;
            if (UIManager.Instance) UIManager.Instance.ResetSession();
            MailRedPointBinding.Shutdown(); MailDataManager.Shutdown();
            EventManager.ClearAll(); RedPointManager.Shutdown();
        }
    }
}
