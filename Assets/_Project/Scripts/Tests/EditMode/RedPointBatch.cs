using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace SLG.Tests.EditMode
{
    public static class RedPointBatch
    {
        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-testResults");
            if (index < 0 || index + 1 >= args.Length || !Path.IsPathRooted(args[index + 1]))
                throw new ArgumentException("Expected -testResults with an absolute XML path.");

            var fixture = typeof(RedPointTreeTests);
            var filter = new Filter {
                testMode = TestMode.EditMode,
                assemblyNames = new[] { fixture.Assembly.GetName().Name },
                testNames = new[] { fixture.FullName }
            };
            var runner = ScriptableObject.CreateInstance<TestRunnerApi>();
            var callbacks = new RunCallbacks();
            runner.RegisterCallbacks(callbacks);
            try
            {
                runner.Execute(new ExecutionSettings(filter) { runSynchronously = true });
                var result = callbacks.Result ?? throw new InvalidOperationException("No synchronous test result.");
                var suite = XElement.Parse(result.ToXml().OuterXml);
                var cases = suite.Descendants("test-case").ToArray();

                // NUnit's discovery tree still includes tests excluded by the synchronous execution filter.
                var discovered = DescendantsAndSelf(result.Test).Single(node => node.FullName == fixture.FullName);
                var expected = DescendantsAndSelf(discovered).Where(node => !node.IsSuite).Select(node => node.Id);
                if (cases.Length == 0 || !expected.OrderBy(id => id).SequenceEqual(
                        cases.Select(node => (string)node.Attribute("id")).OrderBy(id => id)))
                    throw new InvalidOperationException("The complete fixture requires the standard -runTests command.");

                // UTF 1.1.33 exposes the original NUnit suite through ToXml(), but its test-run writer is internal.
                var report = new XElement("test-run", new XAttribute("id", "2"),
                    new XAttribute("testcasecount", cases.Length),
                    new XAttribute("engine-version", typeof(Assert).Assembly.GetName().Version),
                    new XAttribute("clr-version", Environment.Version));
                foreach (var name in new[] { "result", "total", "passed", "failed", "inconclusive", "skipped",
                                              "asserts", "start-time", "end-time", "duration" })
                    report.Add(new XAttribute(suite.Attribute(name)));
                report.Add(suite);
                new XDocument(report).Save(args[index + 1]);
                if (result.ResultState != "Passed" || result.PassCount != cases.Length)
                    throw new InvalidOperationException("RedPointTreeTests did not all pass. See the XML report.");
            }
            finally
            {
                runner.UnregisterCallbacks(callbacks);
                UnityEngine.Object.DestroyImmediate(runner);
            }
        }

        private static IEnumerable<ITestAdaptor> DescendantsAndSelf(ITestAdaptor node)
        {
            yield return node;
            if (node.HasChildren)
                foreach (var child in node.Children.SelectMany(DescendantsAndSelf))
                    yield return child;
        }

        private sealed class RunCallbacks : ICallbacks
        {
            public ITestResultAdaptor Result { get; private set; }
            public void RunFinished(ITestResultAdaptor result) => Result = result;
            public void RunStarted(ITestAdaptor test) { }
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
        }
    }
}
