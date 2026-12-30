using System;
using System.Collections.Generic;
using System.Linq;

namespace Westward.Rules
{
    /// <summary>What a job brings or a building costs.</summary>
    [Serializable]
    public class Goods
    {
        public int food, water, wood, clay, stone;

        public void Add(Goods other)
        {
            food += other.food; water += other.water; wood += other.wood;
            clay += other.clay; stone += other.stone;
        }

        public bool Covers(Goods need) =>
            food >= need.food && water >= need.water && wood >= need.wood && clay >= need.clay && stone >= need.stone;

        public void Take(Goods need)
        {
            if (!Covers(need)) throw new InvalidOperationException("Не хватает материалов");
            food -= need.food; water -= need.water; wood -= need.wood; clay -= need.clay; stone -= need.stone;
        }
    }

    /// <summary>The owner and the hired men may need a different time for the same job.</summary>
    public class Job
    {
        public string Id, Name;
        public int OwnerHours, FighterHours;
        public Goods OwnerBrings, FighterBrings;

        public int Hours(Person who) => who.IsOwner ? OwnerHours : FighterHours;
        public Goods Brings(Person who) => who.IsOwner ? OwnerBrings : FighterBrings;
    }

    public class Person
    {
        public string Name;
        public bool IsOwner;
        public int HoursLeft;
        public Job Doing;
    }

    /// <summary>Numbers of the ranch. The game fills them from data/design/ranch.json.</summary>
    public class RanchNumbers
    {
        public int HoursInDay = 12, WaterRoom = 16, WellPerDay = 16, WellDays = 2;
        public Goods WellCost = new Goods();
        public List<Job> Jobs = new List<Job>();
    }

    public enum Refusal { None, Busy, NoHours, BarrelsFull }

    public class NightReport
    {
        public bool HungryNight, ThirstyNight, WellDone, WellCloser;
    }

    /// <summary>
    /// One day at the ranch. There is no running clock: everybody has hours of their own,
    /// a job spends them, and the day ends for all when the player says so.
    /// </summary>
    public class RanchDay
    {
        public readonly RanchNumbers Numbers;
        public readonly List<Person> People = new List<Person>();
        public readonly Goods Stock = new Goods();
        public int Day { get; private set; } = 1;
        public int WellDaysLeft { get; private set; }
        public bool WellBuilt { get; private set; }
        public bool WellGrowing => WellDaysLeft > 0;

        public RanchDay(RanchNumbers numbers, params string[] names)
        {
            Numbers = numbers;
            foreach (var name in names)
                People.Add(new Person { Name = name, IsOwner = People.Count == 0, HoursLeft = numbers.HoursInDay });
        }

        public Job JobOf(string id) => Numbers.Jobs.First(j => j.Id == id);

        public Refusal Check(Person who, Job job)
        {
            if (who.Doing != null) return Refusal.Busy;
            if (job.Hours(who) > who.HoursLeft) return Refusal.NoHours;
            if (job.Brings(who).water > 0 && Stock.water >= Numbers.WaterRoom) return Refusal.BarrelsFull;
            return Refusal.None;
        }

        /// <summary>Hours are spent at once, the goods arrive with <see cref="Finish"/>.</summary>
        public void Start(Person who, Job job)
        {
            var no = Check(who, job);
            if (no != Refusal.None) throw new InvalidOperationException(no.ToString());
            who.HoursLeft -= job.Hours(who);
            who.Doing = job;
        }

        public Goods Finish(Person who)
        {
            if (who.Doing == null) return new Goods();
            var got = who.Doing.Brings(who);
            who.Doing = null;
            int before = Stock.water;
            Stock.Add(got);
            Stock.water = Math.Min(Stock.water, Numbers.WaterRoom);
            return new Goods { food = got.food, wood = got.wood, clay = got.clay, stone = got.stone, water = Stock.water - before };
        }

        public bool CanDigWell => !WellBuilt && !WellGrowing && Stock.Covers(Numbers.WellCost);

        public void DigWell()
        {
            if (!CanDigWell) throw new InvalidOperationException("Колодец пока не построить");
            Stock.Take(Numbers.WellCost);
            WellDaysLeft = Numbers.WellDays;
        }

        /// <summary>Supper, one day less for the building, a new morning.</summary>
        public NightReport EndDay()
        {
            var night = new NightReport();
            foreach (var who in People) Finish(who);
            night.HungryNight = Stock.food < People.Count;
            night.ThirstyNight = Stock.water < People.Count;
            Stock.food = Math.Max(0, Stock.food - People.Count);
            Stock.water = Math.Max(0, Stock.water - People.Count);
            if (WellGrowing)
            {
                WellDaysLeft--;
                WellBuilt = night.WellDone = WellDaysLeft == 0;
                night.WellCloser = !WellBuilt;
            }
            if (WellBuilt) Stock.water = Math.Min(Numbers.WaterRoom, Stock.water + Numbers.WellPerDay);
            foreach (var who in People) who.HoursLeft = Numbers.HoursInDay;
            Day++;
            return night;
        }
    }
}
