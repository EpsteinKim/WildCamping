using System.Collections.Generic;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

/// Tools/unity.sh RunTests.Fishing "TESTS PASSED"
public static class RunTests
{
    class Report : ICallbacks
    {
        public void RunStarted(ITestAdaptor tests) { }
        public void TestStarted(ITestAdaptor test) { }
        public void TestFinished(ITestResultAdaptor r)
        {
            if (r.HasChildren) return;
            if (r.TestStatus == TestStatus.Failed) Debug.Log($"TEST FAILED {r.FullName} {r.Message?.Trim()}");
            else if (!string.IsNullOrEmpty(r.Output)) Debug.Log($"TEST NOTE {r.Name}: {r.Output.Trim()}");
        }
        public void RunFinished(ITestResultAdaptor r) => Debug.Log(r.FailCount == 0 && r.PassCount > 0 ? $"TESTS PASSED {r.PassCount}" : $"TESTS FAILED {r.FailCount} of {r.FailCount + r.PassCount}");
    }

    public static void Fishing()
    {
        var api = ScriptableObject.CreateInstance<TestRunnerApi>();
        api.RegisterCallbacks(new Report());
        api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode, groupNames = new[] { "^FishingTests", "^TackleTests" } }) { runSynchronously = true });
    }
}
