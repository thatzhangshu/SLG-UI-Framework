using SLG.Framework.RedPoints;
using SLG.Game.Shared.RedPoints;

namespace SLG.Game.Configuration.RedPoints
{
    /// <summary>Game-specific hierarchy; the red-point engine only operates on arbitrary string keys.</summary>
    public static class GameRedPointRegistration
    {
        public static void RegisterAll()
        {
            RedPointManager.RegisterNode(RedPointKeys.Root, null);
            RedPointManager.RegisterNode(RedPointKeys.MainHUD, RedPointKeys.Root);
            RedPointManager.RegisterNode(RedPointKeys.Mail, RedPointKeys.MainHUD);
            RedPointManager.RegisterNode(RedPointKeys.MailUnread, RedPointKeys.Mail);
            RedPointManager.RegisterNode(RedPointKeys.MailReward, RedPointKeys.Mail);
            RedPointManager.RegisterNode(RedPointKeys.Hero, RedPointKeys.MainHUD);
            RedPointManager.RegisterNode(RedPointKeys.HeroNewHero, RedPointKeys.Hero);
            RedPointManager.RegisterNode(RedPointKeys.HeroUpgradeable, RedPointKeys.Hero);
            RedPointManager.RegisterNode(RedPointKeys.Chat, RedPointKeys.MainHUD);
            RedPointManager.RegisterNode(RedPointKeys.ChatUnread, RedPointKeys.Chat);
            RedPointManager.RegisterNode(RedPointKeys.Activity, RedPointKeys.MainHUD);
            RedPointManager.RegisterNode(RedPointKeys.ActivityLoginReward, RedPointKeys.Activity);
            RedPointManager.RegisterNode(RedPointKeys.ActivityDailyTask, RedPointKeys.Activity);
            RedPointManager.RegisterNode(RedPointKeys.ActivityLimitedEvent, RedPointKeys.Activity);
        }
    }
}
