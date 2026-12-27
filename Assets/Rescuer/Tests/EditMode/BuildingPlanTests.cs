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
}
