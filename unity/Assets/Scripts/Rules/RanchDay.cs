using System;
using System.Collections.Generic;
using System.Linq;

namespace Westward.Rules
{
    /// <summary>What a trip brings or a building costs.</summary>
    [Serializable]
    public class Goods
    {
        public int food, water, wood, board, nails, clay, stone, hide, yarrow, herbs, jimsonweed, dust, nugget;

        public void Add(Goods other)
        {
            food += other.food; water += other.water; wood += other.wood; board += other.board; nails += other.nails;
            clay += other.clay; stone += other.stone; hide += other.hide;
            yarrow += other.yarrow; herbs += other.herbs; jimsonweed += other.jimsonweed; dust += other.dust; nugget += other.nugget;
        }

        public void Add(string item, int n)
        {
            switch (item)
            {
                case "meat": case "food": food += n; break; // one portion of meat feeds one man
                case "water": water += n; break;
                case "wood": wood += n; break;
                case "board": board += n; break;
                case "nails": nails += n; break;
                case "clay": clay += n; break;
                case "stone": stone += n; break;
                case "hide": hide += n; break;
                case "yarrow": yarrow += n; break;
                case "herbs": herbs += n; break;
                case "jimsonweed": jimsonweed += n; break;
                case "dust": dust += n; break;
                case "nugget": nugget += n; break;
                default: throw new ArgumentException(item);
            }
        }

        public int Count(string item) => item switch { "food" => food, "water" => water, "wood" => wood, "board" => board, "nails" => nails, "clay" => clay, "stone" => stone, "hide" => hide, "yarrow" => yarrow, "herbs" => herbs, "jimsonweed" => jimsonweed, "dust" => dust, "nugget" => nugget, _ => -1 };

        public bool Covers(Goods need) => food >= need.food && water >= need.water && wood >= need.wood && board >= need.board && nails >= need.nails
            && clay >= need.clay && stone >= need.stone && hide >= need.hide
            && yarrow >= need.yarrow && herbs >= need.herbs && jimsonweed >= need.jimsonweed;

        public void Take(Goods need)
        {
            if (!Covers(need)) throw new InvalidOperationException("Not enough materials");
            food -= need.food; water -= need.water; wood -= need.wood; board -= need.board; nails -= need.nails;
            clay -= need.clay; stone -= need.stone; hide -= need.hide;
            yarrow -= need.yarrow; herbs -= need.herbs; jimsonweed -= need.jimsonweed;
        }
    }

    [Serializable] public class Drop { public string item; public int count, percent; }
    /// <summary>A small thing for the house.</summary>
    [Serializable] public class Find { public string id, name, en; }

    /// <summary>Water from the spring or a trip outside. Every drop is rolled on its own.</summary>
    public class Job
    {
        public string Id, Name;
        public int Hours;
        public List<Drop> Loot = new List<Drop>();
        public List<Find> Finds = new List<Find>();
    }

    public class Person
    {
        public string Name;
        public bool IsOwner;
        public Looks Looks = new Looks();
        public Outfit Outfit = new Outfit();
        public int HoursLeft;
        public Job Doing;
        /// <summary>The weapon in the hands, an id from <see cref="RanchDay.Arms"/>. The owner does not go on trips and has none.</summary>
        public string Arm = "";
        /// <summary>Shown when he is hired: the rank from zero, what he was, six numbers and his pay for a day on the trail.</summary>
        public string Surname = ""; public int Rank, Wage; public Past Past; public int[] Stats = new int[6];
        /// <summary>He worked for us once.</summary>
        public bool Former;
    }

    /// <summary>Numbers of the ranch. The game fills them from data/design/ranch.json.</summary>
    public class RanchNumbers
    {
        public int HoursInDay = 12, WellPerDay = 16, WellDays = 2, FenceWood = 2, Trees, TreeWood, TreeHours, TreeDays;
        public Goods WellCost = new Goods();
        public List<Repair> Repairs = new List<Repair>();
        public List<Job> Jobs = new List<Job>();
        /// <summary>Everything that grows by the yard, one entry for each plant. The trees come first.</summary>
        public List<Wild> Plants = new List<Wild>();
    }

    /// <summary>A sort of plant by the yard: what it gives, how long it takes and when it grows back.</summary>
    [Serializable] public class Wild { public string id, name, en, item; public int give, count, hours, grow_days; }

    /// <summary>One broken part of the house. No days means that it is done at once.</summary>
    [Serializable] public class Repair { public string id, name, en; public int days; public Goods cost = new Goods(); }

    /// <summary>A thing on a shelf. The price is the base one, the same as in design/CATALOG.md.</summary>
    /// <summary>What a weapon can do. Made by source/arms.py from data/design/combat.json: the chance to hit and the damage for every cell of distance, nothing for a knife.</summary>
    [Serializable] public class Weapon { public string id, kind, name; public int level, damage, shots, strength; public int[] aim, hurt; public int Reach => aim.Length == 0 ? 1 : aim.Length; }
    [Serializable] public class Ware { public string item, name, en; public int cents; /* portions of food cooked from one, 0 is not for cooking */ public int portions; }
    [Serializable] public class Shop { public string id, name, en, note; /* the bank only takes, it sells nothing */ public bool buys_only; /* stands in the town, opens later */ public bool closed; public List<Ware> wares = new List<Ware>(); }
    /// <summary>The town: every ware is traded only in its own shop.</summary>
    [Serializable] public class Market { public int sell_percent = 90, buy_percent = 110; public List<Shop> shops = new List<Shop>(); }

    public enum Refusal { None, Busy, NoHours }

    public class Haul
    {
        public Person Who;
        public Goods Goods = new Goods();
        public Find Find;
    }

    public class NightReport
    {
        public int Food, Water;
        public bool HungryNight, ThirstyNight, WellDone;
        /// <summary>What was taken from the stores for supper, because there was not enough food.</summary>
        public List<(Ware ware, int n)> Cooked = new List<(Ware, int)>();
        public List<Haul> Late = new List<Haul>();
        /// <summary>Parts of the house that are ready this morning.</summary>
        public List<string> Mended = new List<string>();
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
        public readonly List<Find> Found = new List<Find>();
        /// <summary>Trees, bushes and herbs by the yard: days until each is grown, 0 is ready.</summary>
        public readonly int[] Growing;
        /// <summary>Money in cents.</summary>
        public int Cents;
        public Market Market = new Market();
        public Hiring Hiring;
        public List<Weapon> Arms = new List<Weapon>();
        public Weapon ArmOf(string id) => Arms.Find(a => a.id == id);
        /// <summary>What was bought and has no use in the yard yet: weapons, medicine, vegetables.</summary>
        public readonly Dictionary<string, int> Chest = new Dictionary<string, int>();
        readonly HashSet<int> beingCut = new HashSet<int>();
        public Person Owner => People[0];
        public int Day { get; private set; } = 1;
        public int WellDaysLeft { get; private set; }
        public bool WellBuilt { get; private set; }
        public bool WellGrowing => WellDaysLeft > 0;
        readonly Random dice;

        public RanchDay(RanchNumbers numbers, Random random, params string[] names)
        {
            Numbers = numbers; dice = random; Growing = new int[numbers.Plants.Count];
            foreach (var name in names)
                People.Add(new Person { Name = name, IsOwner = People.Count == 0, HoursLeft = numbers.HoursInDay });
        }

        public Job JobOf(string id) => Numbers.Jobs.First(j => j.Id == id);

        public Refusal Check(Person who, Job job) =>
            who.Doing != null ? Refusal.Busy : job.Hours > who.HoursLeft ? Refusal.NoHours : Refusal.None;

        List<Find> LeftToFind(Job job) => job.Finds.Where(f => Found.All(have => have.id != f.id)).ToList();

        /// <summary>What the sign shows. Things for the house disappear from the list when all are found.</summary>
        public IEnumerable<Drop> Chances(Job job) => job.Loot.Where(d => d.item != "find" || LeftToFind(job).Count > 0);

        /// <summary>Hours are spent at once, the goods arrive with <see cref="Finish"/>.</summary>
        public void Start(Person who, Job job)
        {
            var no = Check(who, job);
            if (no != Refusal.None) throw new InvalidOperationException(no.ToString());
            who.HoursLeft -= job.Hours;
            who.Doing = job;
        }

        public Haul Finish(Person who)
        {
            var haul = new Haul { Who = who };
            if (who.Doing == null) return haul;
            foreach (var drop in Chances(who.Doing).ToList())
            {
                if (dice.Next(100) >= drop.percent) continue;
                if (drop.item != "find") { haul.Goods.Add(drop.item, drop.count); continue; }
                var left = LeftToFind(who.Doing);
                Found.Add(haul.Find = left[dice.Next(left.Count)]);
            }
            who.Doing = null;
            Stock.Add(haul.Goods);
            return haul;
        }

        public Refusal CheckTree(Person who, int tree) => who.Doing != null || Growing[tree] > 0 || beingCut.Contains(tree) ? Refusal.Busy
            : Numbers.Plants[tree].hours > who.HoursLeft ? Refusal.NoHours : Refusal.None;

        /// <summary>Anybody at home can do it. The hours go at once, the wood or the herb comes with <see cref="Fell"/>.</summary>
        public void StartTree(Person who, int tree)
        {
            var no = CheckTree(who, tree);
            if (no != Refusal.None) throw new InvalidOperationException(no.ToString());
            who.HoursLeft -= Numbers.Plants[tree].hours;
            beingCut.Add(tree);
        }

        public void Fell(int tree)
        {
            if (!beingCut.Remove(tree)) return;
            var plant = Numbers.Plants[tree]; Growing[tree] = plant.grow_days;
            Stock.Add(plant.item, plant.give);
        }

        public int Owned(string item) { int n = Stock.Count(item); return n >= 0 ? n : Chest.TryGetValue(item, out int have) ? have : 0; }
        void Put(string item, int n) { if (Stock.Count(item) >= 0) Stock.Add(item, n); else Chest[item] = Owned(item) + n; }
        /// <summary>We always pay a little more than we get: no money from buying and selling the same thing.</summary>
        public int PriceToBuy(Ware w) => (w.cents * Market.buy_percent + 99) / 100;
        public int PriceToSell(Ware w) => w.cents * Market.sell_percent / 100;
        public bool CanBuy(Ware w) => !Market.shops.Exists(s => s.buys_only && s.wares.Contains(w)) && Cents >= PriceToBuy(w);
        public void Buy(Ware w) { if (!CanBuy(w)) throw new InvalidOperationException("Not enough money"); Cents -= PriceToBuy(w); Put(w.item, 1); }
        public void Sell(Ware w, int n = 1) { if (n < 1 || Owned(w.item) < n) throw new InvalidOperationException("We have none of it"); Put(w.item, -n); Cents += PriceToSell(w) * n; }

        /// <summary>What lies on the ranch and can be cooked.</summary>
        public List<Ware> ToCook => Market.shops.SelectMany(s => s.wares).Where(w => w.portions > 0 && Owned(w.item) > 0).ToList();
        public void Cook(Ware w, int n = 1) { if (w.portions < 1 || n < 1 || Owned(w.item) < n) throw new InvalidOperationException("Nothing to cook"); Put(w.item, -n); Stock.food += w.portions * n; }
        /// <summary>All the meals we have: the cooked ones and everything that can still be cooked.</summary>
        public int Meals => Stock.food + ToCook.Sum(w => w.portions * Owned(w.item));
        /// <summary>Nobody is hungry on the ranch while there is something to eat. What costs least for a meal goes into the pot first.</summary>
        List<(Ware ware, int n)> CookForTonight()
        {
            var pot = new List<(Ware, int)>(); if (Market == null) return pot;
            foreach (var w in ToCook.OrderBy(w => w.cents / (float)w.portions).ThenBy(w => w.item, StringComparer.Ordinal))
            {
                int lack = People.Count - Stock.food; if (lack <= 0) break;
                int n = Math.Min(Owned(w.item), (lack + w.portions - 1) / w.portions); Cook(w, n); pot.Add((w, n));
            }
            return pot;
        }

        public bool CanMendFence => Stock.wood >= Numbers.FenceWood;
        public void MendFence() => Stock.Take(new Goods { wood = Numbers.FenceWood });

        /// <summary>Parts of the house: days left, 0 is ready.</summary>
        readonly Dictionary<string, int> mending = new Dictionary<string, int>();
        public Repair RepairOf(string id) => Numbers.Repairs.First(r => r.id == id);
        /// <summary>Minus one when nobody has started.</summary>
        public int RepairDaysLeft(string id) => mending.TryGetValue(id, out int days) ? days : -1;
        public bool CanRepair(string id) => !mending.ContainsKey(id) && Stock.Covers(RepairOf(id).cost);

        /// <summary>The materials go at once. A big part is ready after its days, a small one right away.</summary>
        public void StartRepair(string id)
        {
            if (!CanRepair(id)) throw new InvalidOperationException("Cannot be mended yet");
            Stock.Take(RepairOf(id).cost);
            mending[id] = RepairOf(id).days;
        }

        public bool CanDigWell => !WellBuilt && !WellGrowing && Stock.Covers(Numbers.WellCost);

        public void DigWell()
        {
            if (!CanDigWell) throw new InvalidOperationException("The well cannot be built yet");
            Stock.Take(Numbers.WellCost);
            WellDaysLeft = Numbers.WellDays;
        }

        /// <summary>Everybody is home, food and water are spent, one day less for the building, a new morning.</summary>
        public NightReport EndDay()
        {
            var night = new NightReport();
            foreach (var who in People) if (who.Doing != null) night.Late.Add(Finish(who));
            foreach (int tree in beingCut.ToList()) Fell(tree);
            for (int i = 0; i < Growing.Length; i++) if (Growing[i] > 0) Growing[i]--;
            night.Cooked = CookForTonight();
            night.HungryNight = Stock.food < People.Count;
            night.ThirstyNight = Stock.water < People.Count;
            night.Food = Math.Min(Stock.food, People.Count);
            night.Water = Math.Min(Stock.water, People.Count);
            Stock.food -= night.Food;
            Stock.water -= night.Water;
            if (WellGrowing) { WellDaysLeft--; WellBuilt = night.WellDone = WellDaysLeft == 0; }
            foreach (string id in mending.Keys.ToList()) if (mending[id] > 0 && --mending[id] == 0) night.Mended.Add(id);
            if (WellBuilt) Stock.water += Numbers.WellPerDay;
            foreach (var who in People) who.HoursLeft = Numbers.HoursInDay;
            Day++;
            return night;
        }
    }
}
