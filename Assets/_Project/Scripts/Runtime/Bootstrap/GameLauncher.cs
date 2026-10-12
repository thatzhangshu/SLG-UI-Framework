using SLG.Framework.Events;
using SLG.Framework.RedPoints;
using SLG.Framework.UI.Core;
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
        [SerializeField] private MainHUD mainHUDPrefab;
        [SerializeField, Range(0, 10000)] private int initialMailCount = 100;
        private static GameLauncher owner;
        private void Awake()
        {
            if (owner && owner != this) { Destroy(gameObject); return; }
            owner = this;
            GameUIRegistration.RegisterAll();
            ConfigManager.LoadAll();
        }
        private void Start() { SwitchSession("A", initialMailCount); }
        public void SwitchSession(string account, int count)
        {
            if (UIManager.Instance) UIManager.Instance.ResetSession();
            MailRedPointBinding.Shutdown();
            MailDataManager.Shutdown();
            EventManager.ClearAll();
            RedPointManager.Shutdown();
            RedPointManager.Initialize();
            GameRedPointRegistration.RegisterAll();
            MailRedPointBinding.Initialize();
            MailDataManager.Reset(account, count);
            if (UIManager.Instance && mainHUDPrefab) UIManager.Instance.OpenUI(mainHUDPrefab);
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
