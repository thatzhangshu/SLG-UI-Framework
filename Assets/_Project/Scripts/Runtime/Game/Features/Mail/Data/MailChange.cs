namespace SLG.Game.Features.Mail.Data
{
    public enum MailChangeKind { Reset, Insert, Remove, Update }
    public readonly struct MailChange
    {
        public readonly MailChangeKind Kind;
        public readonly int Id;
        public MailChange(MailChangeKind kind, int id = 0) { Kind = kind; Id = id; }
    }
}
