using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework.Api;
using NUnit.Framework.Internal;

internal static class RedPointProbe
{
    private static int Main(string[] args)
    {
        var runner = new NUnitTestAssemblyRunner(new DefaultTestAssemblyBuilder());
        runner.Load(Assembly.GetExecutingAssembly(), new Dictionary<string, object>());
        var result = runner.Run(TestListener.NULL, TestFilter.Empty);
        File.WriteAllText(args[0], result.ToXml(true).OuterXml);
        Console.WriteLine("NUnit domain tests: {0} passed, {1} failed", result.PassCount, result.FailCount);
        return result.PassCount > 0 && result.PassCount == result.Test.TestCaseCount ? 0 : 1;
    }
}
