using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Westward;
using Westward.Rules;

public class RanchDayTests
{
    static string Design(string file) => File.ReadAllText(Path.Combine(Application.dataPath, "../../data/design", file));
    static RanchDay New(int seed = 1)
    {
        var d = new RanchDay(DesignData.Parse(Design("ranch.json")), new System.Random(seed), "Otis", "Eli", "Tom");
        d.Stock.food = 9; d.Stock.water = 6;
        return d;
    }
    static Haul Do(RanchDay d, int who, string job) { d.Start(d.People[who], d.JobOf(job)); return d.Finish(d.People[who]); }

    [Test] public void CopyOfDataIsFresh() =>
        Assert.AreEqual((Design("ranch.json"), Design("looks.json"), Design("town.json"), Design("houses.json")), (Resources.Load<TextAsset>("ranch").text, Resources.Load<TextAsset>("looks").text, Resources.Load<TextAsset>("town").text, Resources.Load<TextAsset>("houses").text));

    /// <summary>The numbers of the weapons come from the rules of the battle: if this fails, run python3 source/arms.py.</summary>
    [Test] public void WeaponsAreFromTheRulesOfBattle()
    {
        var arms = DesignData.Arms(); string rules = System.Text.RegularExpressions.Regex.Replace(Design("combat.json"), "\\s", "");
        Assert.AreEqual(20, arms.Count); Assert.AreEqual(20, arms.Select(a => a.id).Distinct().Count());
        foreach (var a in arms)
        {
            StringAssert.Contains($"\"{a.name.Replace(" ", "")}\"", rules, a.id); Assert.AreEqual(a.aim.Length, a.hurt.Length, a.name);
            StringAssert.IsMatch($"\"{a.kind}\":\\{{[^}}]*\"{new[] { "crude", "standard", "fine", "master" }[a.level]}\":{a.damage}[,}}]", rules, a.name);
        }
        foreach (var w in DesignData.Town().shops.Single(s => s.id == "guns").wares.Where(w => w.item != "powder_bomb")) Assert.AreEqual(w.name, arms.Single(a => a.id == w.item).name);
    }

    [Test] public void EveryOriginHasLooks()
    {
        var t = DesignData.Looks(); string names = Design("names.json");
        foreach (var o in t.origins) StringAssert.Contains($"\"{o.id}\"", names);
        Assert.AreEqual(7, t.origins.Length);
        Assert.IsTrue(t.origins.All(o => o.skins.Length > 0 && o.hairs.Length > 0));
    }

    [Test] public void SameDiceGiveSameLooksAndNeighboursDiffer()
    {
        var t = DesignData.Looks();
        for (int seed = 0; seed < 200; seed++)
        {
            Looks a = Looks.Roll(t, new System.Random(seed), "irish", false), b = Looks.Roll(t, new System.Random(seed), "irish", false);
            Assert.AreEqual(JsonUtility.ToJson(a), JsonUtility.ToJson(b));
            Assert.AreEqual((a.Build, a.Hair, a.Beard, a.Skin, a.Scarf, a.Height, a.Girth), (b.Build, b.Hair, b.Beard, b.Skin, b.Scarf, b.Height, b.Girth));
            var c = Looks.Roll(t, new System.Random(seed + 1000), "irish", false, new[] { a });
            Assert.IsTrue(a.Scarf != c.Scarf && a.Alike(c) <= 1, $"seed {seed}");
            Assert.AreEqual("none", Looks.Roll(t, new System.Random(seed), "german", true).Beard);
        }
        var builds = Enumerable.Range(0, 300).Select(i => Looks.Roll(t, new System.Random(i), "mexican", false).Build).Distinct().Count();
        Assert.AreEqual(5, builds);
    }

    [Test] public void WayGoesAroundTheHouse()
    {
        var p = new Paths(); p.ShutBox(new Vector3(0, 0, 10), 9, 6);
        Vector3 at = new Vector3(0, 0, 0), to = new Vector3(0, 0, 21);
        var way = p.Find(at, to, 0, 0.3f);
        foreach (var next in way) { for (int i = 0; i <= 50; i++) Assert.IsTrue(p.Free(Vector3.Lerp(at, next, i / 50f))); at = next; }
        Assert.Less((at - to).magnitude, 0.3f);
        // A click into the wall leads to the nearest free place.
        var near = p.Find(Vector3.zero, new Vector3(0, 0, 5), 0, 0.3f).Last();
        Assert.IsTrue(p.Free(near)); Assert.Less(near.z, 4);
    }

    [Test] public void PartsOfTheHouseAreMendedOneByOne()
    {
        var d = New(); d.Stock.clay = 7;
        d.StartRepair("breach"); Assert.AreEqual((0, 5), (d.RepairDaysLeft("breach"), d.Stock.clay)); Assert.IsFalse(d.CanRepair("breach"));
        d.StartRepair("corner"); Assert.AreEqual((1, 0), (d.RepairDaysLeft("corner"), d.Stock.clay)); Assert.IsFalse(d.CanRepair("gable"));
        CollectionAssert.AreEqual(new[] { "corner" }, d.EndDay().Mended); Assert.IsEmpty(d.EndDay().Mended);
    }

    [Test] public void NumbersComeFromDesign()
    {
        var d = New();
        Assert.AreEqual(12, d.People[0].HoursLeft);
        Assert.AreEqual((8, 8, 6), (d.Numbers.WellCost.stone, d.Numbers.WellCost.wood, d.Numbers.WellCost.clay));
        Assert.AreEqual(19, d.Numbers.Repairs.Count); Assert.IsTrue(d.Numbers.Repairs.All(r => r.name != "" && r.cost.wood + r.cost.board + r.cost.clay + r.cost.nails > 0));
        Assert.AreEqual(4, d.Numbers.Jobs.Count);
        Assert.IsTrue(d.Numbers.Jobs.All(j => j.Loot.Count > 0 && j.Loot.All(l => l.count > 0 && l.percent > 0)));
        Assert.IsTrue(d.Numbers.Jobs.Where(j => j.Id != "water").All(j => j.Hours == 8 && j.Finds.Count == 3 && j.Loot.Any(l => l.item == "meat")));
        StringAssert.Contains($"\"cost\":{{\"wood\":{d.Numbers.FenceWood}}},\"decor\":\"fence\"", string.Concat(Design("resources.json").Where(c => !char.IsWhiteSpace(c))));
    }

    [Test] public void SecondTripDoesNotFit()
    {
        var d = New();
        Assert.AreEqual(6, Do(d, 0, "forest").Goods.wood);
        Assert.AreEqual(4, d.People[0].HoursLeft);
        Assert.AreEqual(Refusal.NoHours, d.Check(d.People[0], d.JobOf("hills")));
        Assert.AreEqual(Refusal.None, d.Check(d.People[0], d.JobOf("water")));
        Assert.AreEqual(12, d.People[1].HoursLeft);
        Assert.Throws<InvalidOperationException>(() => d.Start(d.People[0], d.JobOf("forest")));
    }

    [Test] public void ChancesAreHonest()
    {
        int meat = 0, hide = 0;
        for (int i = 0; i < 3000; i++)
        {
            var got = Do(New(i), 1, "forest").Goods;
            if (got.food > 0) meat++;
            if (got.hide > 0) hide++;
        }
        Assert.AreEqual(60, meat / 30f, 4);
        Assert.AreEqual(15, hide / 30f, 4);
    }

    [Test] public void ThingsForTheHouseNeverRepeat()
    {
        var d = New();
        for (int day = 0; day < 200; day++) { Do(d, 1, "hills"); d.EndDay(); }
        Assert.AreEqual(3, d.Found.Count);
        Assert.AreEqual(3, d.Found.Select(f => f.id).Distinct().Count());
        Assert.IsFalse(d.Chances(d.JobOf("hills")).Any(c => c.item == "find"));
        Assert.IsTrue(d.Chances(d.JobOf("forest")).Any(c => c.item == "find"));
    }

    [Test] public void WaterCountsWhenPouredAndHasNoLimit()
    {
        var d = New();
        d.Start(d.People[1], d.JobOf("water"));
        Assert.AreEqual(6, d.Stock.water);
        Assert.AreEqual(Refusal.Busy, d.Check(d.People[1], d.JobOf("forest")));
        Assert.AreEqual(10, d.Finish(d.People[1]).Goods.water);
        Assert.AreEqual(0, d.Finish(d.People[1]).Goods.water);
        for (int i = 0; i < 6; i++) Do(d, 2, "water");
        Assert.AreEqual(76, d.Stock.water);
    }

    [Test] public void NightFeedsAllOnceAndReturnsEverybody()
    {
        var d = New();
        d.Start(d.People[2], d.JobOf("creek"));
        var night = d.EndDay();
        Assert.AreEqual((3, 3, 1), (night.Food, night.Water, night.Late.Count));
        Assert.AreEqual((6, 3, 2), (d.Stock.clay, d.Stock.water, d.Day));
        Assert.IsTrue(d.People.All(p => p.HoursLeft == 12 && p.Doing == null));
        Assert.IsFalse(d.EndDay().ThirstyNight);
        night = d.EndDay();
        Assert.AreEqual((true, 0, 0), (night.ThirstyNight, night.Water, d.Stock.water));
    }

    [Test] public void WellTakesTwoDaysThenGivesWater()
    {
        var d = New();
        Assert.IsFalse(d.CanDigWell);
        d.Stock.Add(new Goods { stone = 8, wood = 9, clay = 6 });
        d.DigWell();
        Assert.AreEqual((0, 1, 0), (d.Stock.stone, d.Stock.wood, d.Stock.clay));
        Assert.IsFalse(d.EndDay().WellDone);
        Assert.IsTrue(d.EndDay().WellDone);
        Assert.AreEqual(16, d.Stock.water);
        Assert.Throws<InvalidOperationException>(() => d.DigWell());
    }

    [Test] public void OwnerFellsTreesAndTheyGrowBack()
    {
        var d = New();
        d.StartTree(d.Owner, 3);
        Assert.AreEqual((0, 10, 12), (d.Stock.wood, d.Owner.HoursLeft, d.People[1].HoursLeft));
        Assert.AreEqual(Refusal.Busy, d.CheckTree(d.Owner, 3));
        d.Fell(3); d.Fell(3);
        Assert.AreEqual(5, d.Stock.wood);
        d.StartTree(d.Owner, 4);
        d.EndDay(); // the tree that was being cut is not lost
        Assert.AreEqual(10, d.Stock.wood);
        for (int i = 1; i < d.Numbers.TreeDays; i++) { Assert.AreEqual(Refusal.Busy, d.CheckTree(d.Owner, 3)); d.EndDay(); }
        Assert.AreEqual(Refusal.None, d.CheckTree(d.Owner, 3));
        for (int i = 0; i < 6; i++) d.StartTree(d.Owner, i);
        Assert.AreEqual(Refusal.NoHours, d.CheckTree(d.Owner, 7));
        // The others still have their hours, but a tree is felled only once.
        Assert.AreEqual(Refusal.None, d.CheckTree(d.People[1], 7));
        Assert.AreEqual(Refusal.Busy, d.CheckTree(d.People[1], 5));
        d.StartTree(d.People[1], 7);
        Assert.AreEqual((0, 10, 12), (d.Owner.HoursLeft, d.People[1].HoursLeft, d.People[2].HoursLeft));
    }

    [Test] public void BushesAndHerbsAreTakenWithoutHours()
    {
        var d = New(); int Nth(string id) => d.Numbers.Plants.FindIndex(p => p.id == id);
        Assert.AreEqual((46, 46, 56), (d.Numbers.Trees, Nth("bush"), Nth("yarrow")));
        d.Owner.HoursLeft = 0;
        foreach (var id in new[] { "bush", "yarrow", "herbs", "jimsonweed" }) { d.StartTree(d.Owner, Nth(id)); d.Fell(Nth(id)); Assert.AreEqual(Refusal.Busy, d.CheckTree(d.Owner, Nth(id))); }
        Assert.AreEqual((1, 1, 1, 1, 0), (d.Stock.wood, d.Stock.yarrow, d.Stock.herbs, d.Stock.jimsonweed, d.Owner.HoursLeft));
        for (int i = 0; i < 5; i++) d.EndDay();
        Assert.AreEqual((Refusal.Busy, Refusal.None), (d.CheckTree(d.Owner, Nth("bush")), d.CheckTree(d.Owner, Nth("yarrow"))));
    }

    [Test] public void WhiteStoneGivesTwo()
    {
        var d = New(); int n = d.Numbers.Plants.FindIndex(p => p.id == "marble");
        d.StartTree(d.Owner, n); d.Fell(n);
        Assert.AreEqual((2, 9), (d.Stock.stone, d.Owner.HoursLeft));
    }

    [Test] public void SupperComesFromTheStoresByItself()
    {
        var d = New(); d.Market = DesignData.Town(); int people = d.People.Count; d.Stock.food = 0; d.Chest["corn"] = people; d.Chest["eggs"] = 1; int meals = d.Meals; Assert.AreEqual(people * 3 + 1, meals);
        var night = d.EndDay(); Assert.IsFalse(night.HungryNight); Assert.AreEqual(new[] { "eggs", "corn" }, night.Cooked.Select(c => c.ware.item).ToArray()); // the cheapest meal first, then only what is lacking
        Assert.AreEqual(0, d.Owned("eggs")); Assert.AreEqual(people - (people - 1 + 2) / 3, d.Owned("corn")); Assert.AreEqual(meals - people, d.Meals);
        // Enough cooked food: nothing is taken.
        d.Stock.food = people; int corn = d.Owned("corn"); Assert.AreEqual(0, d.EndDay().Cooked.Count); Assert.AreEqual(corn, d.Owned("corn"));
        // Nothing at all: only then the night is hungry.
        d.Stock.food = 0; d.Chest.Clear(); Assert.IsTrue(d.EndDay().HungryNight);
    }

    [Test] public void TheBankOnlyTakesGold()
    {
        var d = New(); d.Market = DesignData.Town(); d.Cents = 100000; d.Stock.nugget = 1; var gold = d.Market.shops.Single(s => s.id == "bank").wares.Single(w => w.item == "nugget");
        Assert.IsFalse(d.CanBuy(gold)); d.Sell(gold); Assert.AreEqual((0, 101759), (d.Stock.nugget, d.Cents));
    }

    [Test] public void TownBuysCheaperThanItSells()
    {
        var d = New(); d.Market = DesignData.Town(); d.Cents = 200; d.Stock.wood = 3;
        Ware Of(string item) => d.Market.shops.SelectMany(s => s.wares).Single(w => w.item == item);
        foreach (var w in d.Market.shops.SelectMany(s => s.wares)) Assert.Less(d.PriceToSell(w), d.PriceToBuy(w), w.name);
        d.Sell(Of("wood"), 3); Assert.AreEqual((0, 326), (d.Stock.wood, d.Cents));
        Assert.Throws<InvalidOperationException>(() => d.Sell(Of("wood")));
        int food = d.Stock.food; d.Buy(Of("food")); Assert.AreEqual((food + 1, 271), (d.Stock.food, d.Cents));
        d.Buy(Of("knife")); Assert.AreEqual((1, 177), (d.Owned("knife"), d.Cents)); // lies in the chest
        Assert.Throws<InvalidOperationException>(() => d.Buy(Of("revolver")));
        Assert.AreEqual(177, d.Cents);
    }

    [Test] public void OwnerAwayCannotFell()
    {
        var d = New();
        d.Start(d.Owner, d.JobOf("water"));
        Assert.AreEqual(Refusal.Busy, d.CheckTree(d.Owner, 0));
    }

    [Test] public void FenceTakesWood()
    {
        var d = New();
        Assert.IsFalse(d.CanMendFence);
        d.Stock.wood = 3; d.MendFence();
        Assert.AreEqual(1, d.Stock.wood);
        Assert.Throws<InvalidOperationException>(() => d.MendFence());
    }

    static void OnDay(RanchDay d, int day) => typeof(RanchDay).GetProperty("Day").SetValue(d, day);
    static RanchDay WithSaloon(int seed = 1) { var d = New(seed); d.Cents = 100000; d.Hiring = new Hiring(d, DesignData.Hire(), DesignData.Looks(), new System.Random(seed)); return d; }

    [Test] public void RookieHasTheSumFromDesignAndCostsThreeDollars()
    {
        for (int seed = 0; seed < 60; seed++) foreach (var p in WithSaloon(seed).Hiring.Waiting.Where(p => p.Rank == 0))
        {
            Assert.AreEqual(22, p.Stats.Sum()); Assert.That(p.Stats, Is.All.InRange(2, 6)); Assert.AreEqual(300, WithSaloon(seed).Hiring.Price(p));
        }
    }

    [Test] public void SaloonKeepsItsPeopleForAWeek()
    {
        var d = WithSaloon(); var first = d.Hiring.Waiting.ToArray(); Assert.AreEqual(2, first.Length);
        OnDay(d, 7); d.Hiring.Morning(); CollectionAssert.AreEqual(first, d.Hiring.Waiting);
        OnDay(d, 8); d.Hiring.Morning(); Assert.AreEqual(2, d.Hiring.Waiting.Count); Assert.IsFalse(d.Hiring.Waiting.Intersect(first).Any());
    }

    [Test] public void FullHouseTakesANewManOnlyInsteadOfAnother()
    {
        var d = WithSaloon(); var h = d.Hiring; var who = h.Waiting[0]; var eli = d.People[1]; int price = h.Price(who);
        Assert.IsTrue(h.Full); Assert.IsFalse(h.Can(who)); Assert.IsFalse(h.Can(who, d.Owner)); Assert.Throws<InvalidOperationException>(() => h.Hire(who));
        h.Hire(who, eli); Assert.AreEqual(3, d.People.Count); CollectionAssert.Contains(d.People, who); CollectionAssert.DoesNotContain(d.People, eli); Assert.AreEqual(100000 - price, d.Cents);
        d.Cents = 0; Assert.IsFalse(h.Can(h.Waiting[0], who));
    }

    [Test] public void EveryFifthFormerManComesBackForAWeek()
    {
        int met = 0; const int all = 400;
        for (int seed = 0; seed < all; seed++)
        {
            var d = WithSaloon(seed); var eli = d.People[1]; d.Hiring.Hire(d.Hiring.Waiting[0], eli); int days = 0, first = 0;
            for (int day = 2; day < 40; day++) { OnDay(d, day); d.Hiring.Morning(); if (d.Hiring.Waiting.Contains(eli)) { days++; if (first == 0) first = day; } }
            if (days > 0) { met++; Assert.AreEqual(7, days); Assert.That(first, Is.InRange(8, 22)); }
        }
        Assert.That(met * 100f / all, Is.InRange(14, 26));
    }

    [Test] public void EverythingOnTheScreenIsEnglish()
    {
        var russian = new System.Text.RegularExpressions.Regex("[а-яА-ЯёЁ]"); var town = DesignData.Town(); var hire = DesignData.Hire();
        var names = town.shops.Select(s => s.name).Concat(town.shops.SelectMany(s => s.wares).Select(w => w.name)).Concat(DesignData.Arms().Select(a => a.name)).Concat(hire.ranks.Select(r => r.name)).Concat(hire.pasts.SelectMany(p => new[] { p.name, p.skill })).Concat(hire.names.SelectMany(n => n.m.Concat(n.f).Concat(n.surnames))).ToList();
        foreach (var n in names) { Assert.IsNotEmpty(n); Assert.IsFalse(russian.IsMatch(n), n); }
    }
}
