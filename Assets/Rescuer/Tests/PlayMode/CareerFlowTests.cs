using System.Collections;
using System.IO;
using NUnit.Framework;
using Rescuer.Core;
using Rescuer.Game;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Sign in, take a call, get paid, come back, buy a place. Uses its own save file.</summary>
public class CareerFlowTests
{
    string path;

    [SetUp]
    public void SetUp()
    {
        path = Path.Combine(Application.temporaryCachePath, "career-test.json");
        File.Delete(path);
        SaveStore.FilePath = path;
        CareerSession.Career = null;
        CareerSession.Mission = null;
        Application.runInBackground = true;
    }

    [TearDown]
    public void TearDown()
    {
        SaveStore.FilePath = null;
        CareerSession.Career = null;
        CareerSession.Mission = null;
        File.Delete(path);
        File.Delete(path + ".broken");
    }

    [UnityTest]
    public IEnumerator SignInFlyGetPaidAndBuy()
    {
        yield return SceneManager.LoadSceneAsync("Central");
        yield return null;
        var screen = Object.FindFirstObjectByType<CentralScreen>();
        screen.SignIn("   ");
        Assert.IsNull(CareerSession.Career, "A blank name must not open an account.");
        screen.SignIn("Teste");
        yield return null;

        screen.Select(City.StartingPlace);
        int seed = CareerSession.Career.MissionAt(City.StartingPlace).seed;
        screen.StartMission();
        yield return null;
        yield return new WaitForFixedUpdate();

        var controller = Object.FindFirstObjectByType<RescueMissionController>();
        Assert.AreEqual(seed, controller.Building.Plan.Seed);
        Assert.IsNull(SaveStore.Load().ledger.Find(e => e.amount != 0));
        CareerSession.Career.Save.balance = 500;
        controller.Drone.Condition.Tick(1f, 100000f); // Nobody marked and the drone lost.
        yield return new WaitForFixedUpdate();
        yield return null;
        yield return null;

        var career = Object.FindFirstObjectByType<CareerMission>();
        Assert.IsNotNull(career.Payslip);
        Assert.Less(career.Payslip.Total, 0);
        Assert.AreEqual(500 + career.Payslip.Total, SaveStore.Load().balance, "The shift is saved before going back.");
        Assert.AreEqual(1, SaveStore.Load().shifts);
        career.ReturnToMap();
        yield return null;
        yield return null;

        screen = Object.FindFirstObjectByType<CentralScreen>();
        CareerSession.Career.Save.balance = 1000;
        screen.Select("rodoviaria");
        screen.BuySelected();
        Assert.IsTrue(SaveStore.Load().owned.Contains("rodoviaria"));
        Assert.AreEqual(100, SaveStore.Load().balance);
    }

    [Test]
    public void BrokenSaveIsKeptAsideInsteadOfCrashing()
    {
        File.WriteAllText(path, "{ not json");
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Could not read the save"));
        Assert.IsNull(SaveStore.Load());
        Assert.IsTrue(File.Exists(path + ".broken"));
    }
}
