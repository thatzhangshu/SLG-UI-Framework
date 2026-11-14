namespace SLG.Tests.EditMode
{
    /// <summary>Batch entry points use isolated fixtures instead of editing shipping views.</summary>
    public static class UIBindingCompilationCheck
    {
        public static void Run() => UIBindingStageThreeCheck.Run();
        public static void RunWithRecovery() => UIBindingStageThreeCheck.RunWithRecovery();
    }
}
