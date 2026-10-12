using SLG.Framework.UI.Configuration;

namespace SLG.Game.Configuration.UI
{
    /// <summary>The project's UI keys and resource locations are registered at the composition root.</summary>
    public static class GameUIRegistration
    {
        public static void RegisterAll()
        {
            UIRegistry.Clear();
            UIRegistry.Register(new UIDefinition(UIKeys.MailPanel, "UI/Features/Mail/Views/MailPanel"));
            UIRegistry.Register(new UIDefinition(UIKeys.MailDetailPopup, "UI/Features/Mail/Views/MailDetailPopup"));
        }
    }
}
