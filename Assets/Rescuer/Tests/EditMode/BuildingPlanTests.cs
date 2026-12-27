using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Rescuer.Core;

public class BuildingPlanTests
{
    static string Describe(BuildingPlan p) =>
        string.Join(",", p.Rooms) + "|" + string.Join(",", p.Dark)
        + "|" + string.Join(",", p.Passages.Select(x => $"{x.A}-{x.B}{x.Kind}"))
        + "|" + string.Join(",", p.Victims.Select(v => $"{v.Room}/{v.Corner}{v.Severity}"));

    [Test]
    public void SameSeedGivesTheSameBuildingAndSeedsDiffer()
    {
        Assert.AreEqual(Describe(new BuildingPlan(7)), Describe(new BuildingPlan(7)));
        var distinct = new HashSet<string>(Enumerable.Range(0, 100).Select(s => Describe(new BuildingPlan(s))));
        Assert.AreEqual(100, distinct.Count);
    }

    [Test]
    public void EveryRoomIsReachableInAThousandSeeds()
    {
        for (int seed = 0; seed < 1000; seed++)
        {
            var plan = new BuildingPlan(seed);
            for (int room = 0; room < BuildingPlan.RoomCount; room++)
                Assert.IsNotNull(plan.FindPath(BuildingPlan.StairCell, room), $"Seed {seed}, room {room}");
        }
    }

    [Test]
    public void EachFloorHasEveryRoomTypeAndOneVictimOutsideTheStairwell()
    {
        for (int seed = 0; seed < 200; seed++)
        {
            var plan = new BuildingPlan(seed);
            for (int floor = 0; floor < BuildingPlan.Floors; floor++)
            {
                Assert.AreEqual(6, plan.Rooms.Skip(floor * BuildingPlan.RoomsPerFloor).Take(BuildingPlan.RoomsPerFloor).Distinct().Count());
                Assert.AreEqual(1, plan.Victims.Count(v => BuildingPlan.FloorOf(v.Room) == floor));
            }
            Assert.IsTrue(plan.Victims.All(v => plan.Rooms[v.Room] != RoomType.Stairwell));
            Assert.AreEqual(3, plan.Victims.Select(v => v.Severity).Distinct().Count());
        }
    }

    [Test]
    public void AftershocksChangeTheWaysButNeverSealARoom()
    {
        for (int seed = 0; seed < 200; seed++)
        {
            var plan = new BuildingPlan(seed);
            var random = new System.Random(seed);
            for (int strike = 0; strike < 8; strike++)
            {
                var change = plan.Shake(random, 2, 4, p => p.A != 0);
                if (strike == 0) Assert.Greater(change.Closed.Count, 0, $"Seed {seed}");
                foreach (var p in change.Opened) Assert.IsTrue(plan.TryGetPassage(p.A, p.B, out _));
                foreach (var p in change.Closed) Assert.IsFalse(plan.TryGetPassage(p.A, p.B, out _));
                Assert.IsTrue(change.Opened.Concat(change.Closed).All(p => p.A != 0 && p.Kind != PassageKind.Shaft));
                for (int room = 0; room < BuildingPlan.RoomCount; room++)
                    Assert.IsNotNull(plan.FindPath(BuildingPlan.StairCell, room), $"Seed {seed}, strike {strike}, room {room}");
            }
        }
    }

    [Test]
    public void AftershockClockWarnsBeforeEachStrike()
    {
        var spec = new AftershockSpec();
        var clock = new AftershockClock(spec, new System.Random(1));
        float time = 0f, warned = 0f;
        int strikes = 0;
        for (; time < 240f; time += 0.02f)
        {
            bool warning = clock.Warning;
            if (clock.Tick(0.02f))
            {
                strikes++;
                Assert.IsTrue(warning);
                Assert.AreEqual(spec.warning, warned, 0.1f);
                Assert.AreEqual(1f, clock.Intensity, 0.001f);
                if (strikes == 1) Assert.That(time, Is.InRange(spec.firstMin - 0.1f, spec.firstMax + 0.1f));
                warned = 0f;
            }
            else if (warning) warned += 0.02f;
        }
        Assert.That(strikes, Is.InRange(3, 5));
    }
}
