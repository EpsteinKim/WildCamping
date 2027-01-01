using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

/// All unit tests from the command line: Tools/unity.sh TestRun.All "TESTS PASSED"
public static class TestRun
{
    class Told : ICallbacks
    {
        public void RunStarted(ITestAdaptor tests) { }
        public void TestStarted(ITestAdaptor test) { }
        public void TestFinished(ITestResultAdaptor r) { if (!r.HasChildren && r.TestStatus == TestStatus.Failed) Debug.Log($"Exception: TEST FAILED {r.FullName}: {r.Message.Replace("\n", " ")}"); else if (!r.HasChildren && !string.IsNullOrEmpty(r.Output)) Debug.Log($"{r.Name}: {r.Output}"); }
        public void RunFinished(ITestResultAdaptor r) => Debug.Log($"{(r.FailCount == 0 && r.PassCount > 0 ? "TESTS PASSED" : "Exception: TESTS FAILED")} {r.PassCount} passed, {r.FailCount} failed");
    }

    public static void All() => Run(null);
    public static void Saves() => Run("^SaveTests\\.");
    /// Who lives where: Tools/unity.sh TestRun.Appetite "TESTS PASSED".
    public static void Appetite() => Run("^AppetiteTests\\.");
    /// Only the rod's: Tools/unity.sh TestRun.Rods "TESTS PASSED", while the rest stand as they did.
    public static void Rods() => Run("^(RodBeamTests|ChaseTests|PadTests)\\.");
    /// The float's and lure's throw by the load: Tools/unity.sh TestRun.Throw "TESTS PASSED".
    public static void Throw() => Run("^SpeciesTests\\.(TheThrowGrowsWithTheLoad|AFlickLandsAFewMetresOff)");
    /// The time left once "now" is said, a line for each fish: Tools/unity.sh TestRun.Now "TESTS PASSED".
    public static void Now() => Run("^SpeciesTests\\.NowLeaves");
    /// The fly line's casts: Tools/unity.sh TestRun.Fly "TESTS PASSED".
    public static void Fly() => Run("^TackleTests\\.(GoodTimingCarriesTheFlyFarAndBadTimingShort|TheCastIsTheSameFarFromTheMiddleOfTheMap|ALoopTravelsAlongTheLine|TheDryFlyPath|AnAimedFlyLandsWhereOneLooks)");

    /// What leans on how long the fire burns: Tools/unity.sh TestRun.Fire "TESTS PASSED".
    public static void Fire() => Run("^(StoneTests|StewTests|CookingTests|SaveTests)\\.");
    public static void Cook() => Run("^(CookingTests|SpeciesTests|TrapTests|SmokeTests)\\.");

    /// What the corner and the lines of words say, and with which keys: Tools/unity.sh TestRun.Words "TESTS PASSED".
    public static void Words() => Run("^(GoalTests|CraftsTests|GearTests|RecipesTests|PadTests)\\.");

    static void Run(string only)
    {
        var api = ScriptableObject.CreateInstance<TestRunnerApi>();
        api.RegisterCallbacks(new Told());
        api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode, assemblyNames = new[] { "WildCamping.Tests" }, groupNames = only == null ? null : new[] { only } }) { runSynchronously = true });
    }
}
