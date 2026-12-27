using System.Linq;
using NUnit.Framework;
using Rescuer.Core;

public class CareerTests
{
    readonly CareerSpec spec = new CareerSpec();
    Career career;

    [SetUp] public void SetUp() => career = Career.Create("  Bia  ", 5, spec);

    [Test]
    public void NewOperatorHasANameOneBaseAndAMission()
    {
        Assert.AreEqual("Bia", career.Save.operatorName);
        Assert.IsTrue(career.Owns(City.StartingPlace));
        Assert.IsNotNull(career.MissionAt(City.StartingPlace));
        Assert.AreEqual("", Career.CleanName("   "));
        Assert.AreEqual(Career.MaxNameLength, Career.CleanName(new string('a', 80)).Length);
    }

    [Test]
    public void ShiftPaysSalaryPlusVictimsAndMatchesTheLedger()
    {
        var slip = career.FinishMission(City.StartingPlace, 3, false);
        Assert.AreEqual(spec.salary + 3 * spec.victimBonus, slip.Total);
        Assert.AreEqual(slip.Total, career.Save.balance);
        Assert.AreEqual(career.Save.balance, career.Save.ledger.Sum(e => e.amount));
    }

    [Test]
    public void LosingTheDroneCostsMoneyButNeverMakesDebt()
    {
        var poor = Career.Create("Bia", 5, new CareerSpec { salary = 100, droneRecovery = 5000 });
        poor.FinishMission(City.StartingPlace, 1, true);
        Assert.AreEqual(0, poor.Save.balance);
        Assert.AreEqual(0, poor.Save.ledger.Sum(e => e.amount));
    }

    [Test]
    public void ShiftWithoutAnyVictimIsNotPaid()
    {
        Assert.AreEqual(0, career.FinishMission(City.StartingPlace, 0, false).Total);
        Assert.AreEqual(0, career.Save.balance);
        Assert.Greater(career.Save.missions.Count, 0, "There must be a next shift.");
    }

    [Test]
    public void BuyingNeedsMoneyAndOpensAMissionThere()
    {
        Assert.IsFalse(career.Buy("rodoviaria"));
        career.Save.balance = 1000;
        Assert.IsTrue(career.Buy("rodoviaria"));
        Assert.AreEqual(100, career.Save.balance);
        Assert.IsNotNull(career.MissionAt("rodoviaria"));
        career.Save.balance = 5000;
        Assert.IsFalse(career.Buy("rodoviaria"), "Already owned.");
    }

    [Test]
    public void OwnedNeighboursExtendTheBattery()
    {
        Assert.AreEqual(0f, career.BatteryBonus("cohab"));
        career.Save.balance = 100000;
        career.Buy("rodoviaria");
        career.Buy("industrial");
        Assert.AreEqual(spec.neighbourBattery, career.BatteryBonus("cohab"), 0.0001f);
        var condition = new DroneCondition(new DroneConditionSpec(), 0.5f);
        condition.Tick(0f, 100f);
        Assert.AreEqual(100f - new DroneConditionSpec().hoverDrain * 50f, condition.Battery, 0.001f);
    }

    [Test]
    public void ThereIsAlwaysAMissionAndOnlyInOwnedPlaces()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            var c = Career.Create("Bia", seed, spec);
            c.Save.balance = 5000;
            c.Buy("rodoviaria");
            for (int shift = 0; shift < 20; shift++)
            {
                Assert.Greater(c.Save.missions.Count, 0);
                Assert.IsTrue(c.Save.missions.All(m => c.Owns(m.place)));
                Assert.AreEqual(c.Save.missions.Count, c.Save.missions.Select(m => m.place).Distinct().Count());
                c.FinishMission(c.Save.missions[0].place, 1, false);
            }
        }
    }

    [Test]
    public void EveryPlaceIsOnTheRoadNetwork()
    {
        Assert.IsTrue(City.Places.All(p => City.Neighbours(p.Id).Any()));
        Assert.IsTrue(City.Roads.All(r => City.Find(r.a) != null && City.Find(r.b) != null));
    }
}
