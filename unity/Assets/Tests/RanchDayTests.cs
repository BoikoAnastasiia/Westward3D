using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Westward;
using Westward.Rules;

public class RanchDayTests
{
    static string Design => Path.Combine(Application.dataPath, "../../data/design/ranch.json");
    static RanchDay New()
    {
        var d = new RanchDay(DesignData.Parse(File.ReadAllText(Design)), "Хозяин", "Эли", "Том");
        d.Stock.food = 9; d.Stock.water = 6;
        return d;
    }
    static void Do(RanchDay d, int who, string job) { d.Start(d.People[who], d.JobOf(job)); d.Finish(d.People[who]); }

    [Test] public void CopyOfDataIsFresh() =>
        Assert.AreEqual(File.ReadAllText(Design), Resources.Load<TextAsset>("ranch").text);

    [Test] public void NumbersComeFromDesign()
    {
        var d = New();
        Assert.AreEqual(12, d.People[0].HoursLeft);
        Assert.AreEqual(5, d.JobOf("water").OwnerBrings.water);
        Assert.AreEqual(10, d.JobOf("water").FighterBrings.water);
        Assert.AreEqual((8, 8, 6), (d.Numbers.WellCost.stone, d.Numbers.WellCost.wood, d.Numbers.WellCost.clay));
        Assert.IsTrue(d.Numbers.Jobs.All(j => j.OwnerHours > 0 && j.FighterHours > 0));
    }

    [Test] public void SecondHuntDoesNotFit()
    {
        var d = New();
        Do(d, 0, "hunt");
        Assert.AreEqual(4, d.People[0].HoursLeft);
        Assert.AreEqual(Refusal.NoHours, d.Check(d.People[0], d.JobOf("hunt")));
        Assert.AreEqual(12, d.People[1].HoursLeft);
        Assert.Throws<InvalidOperationException>(() => d.Start(d.People[0], d.JobOf("hunt")));
    }

    [Test] public void WaterCountsOnlyWhenPoured()
    {
        var d = New();
        d.Start(d.People[1], d.JobOf("water"));
        Assert.AreEqual(6, d.Stock.water);
        Assert.AreEqual(Refusal.Busy, d.Check(d.People[1], d.JobOf("wood")));
        Assert.AreEqual(10, d.Finish(d.People[1]).water);
        Assert.AreEqual(16, d.Stock.water);
        Assert.AreEqual(0, d.Finish(d.People[1]).water);
    }

    [Test] public void WaterHasNoLimit()
    {
        var d = New();
        for (int i = 0; i < 6; i++) Do(d, 1, "water");
        Do(d, 2, "water");
        Assert.AreEqual(76, d.Stock.water);
    }

    [Test] public void NightFeedsAllOnceAndReturnsEverybody()
    {
        var d = New();
        d.Start(d.People[2], d.JobOf("wood"));
        d.EndDay();
        Assert.AreEqual((6, 3, 6, 2), (d.Stock.food, d.Stock.water, d.Stock.wood, d.Day));
        Assert.IsTrue(d.People.All(p => p.HoursLeft == 12 && p.Doing == null));
        d.EndDay();
        Assert.IsTrue(d.EndDay().ThirstyNight);
        Assert.AreEqual(0, d.Stock.water);
    }

    [Test] public void WellTakesTwoDaysThenGivesWater()
    {
        var d = New();
        Assert.IsFalse(d.CanDigWell);
        d.Stock.Add(new Goods { stone = 8, wood = 9, clay = 6 });
        d.DigWell();
        Assert.AreEqual((0, 1, 0), (d.Stock.stone, d.Stock.wood, d.Stock.clay));
        Assert.IsTrue(d.EndDay().WellCloser);
        Assert.IsTrue(d.EndDay().WellDone);
        Assert.IsTrue(d.WellBuilt);
        Assert.AreEqual(16, d.Stock.water);
        Assert.Throws<InvalidOperationException>(() => d.DigWell());
    }
}
