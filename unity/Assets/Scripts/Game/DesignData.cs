using System;
using System.Collections.Generic;
using UnityEngine;
using Westward.Rules;

namespace Westward
{
    /// <summary>
    /// Reads Resources/ranch.json, a copy of data/design/ranch.json. The copy is made
    /// by the menu "Westward / Обновить", never edit it by hand.
    /// </summary>
    public static class DesignData
    {
        [Serializable] class File { public Water water; public Clock clock; public Errands errands; public Trips trips; public Trees trees; public Home home; public List<Wild> wild; public Plot plot; public Start start; }
        [Serializable] class Start { public int treasury_cents; }
        [Serializable] public class Plot { public int width, height; public Areas areas; }
        /// <summary>Left, top, width and height of every place on the site plan.</summary>
        [Serializable] public class Areas { public int[] house, west, east, clinic, yard, garden, coop, store, stable, court, gate, paddock; }
        [Serializable] class Home { public List<Repair> repairs; public Repair window; public int[] windows; }
        [Serializable] class Clock { public int start, end; }
        [Serializable] class Water { public Sources sources; }
        [Serializable] class Sources { public Source well; }
        [Serializable] class Source { public int per_day, days; public Goods cost; }
        [Serializable] class Errands { public Errand water; }
        [Serializable] class Errand { public string name, en; public int hours; public Goods brings; }
        [Serializable] class Trees { public int count, wood, hours, grow_days; }
        [Serializable] class Trips { public int hours; public Trip forest, creek, hills; }
        [Serializable] class Trip { public string name, en; public List<Drop> loot; public List<Find> finds; }

        public static LookTables Looks() => JsonUtility.FromJson<LookTables>(Resources.Load<TextAsset>("looks").text);

        /// <summary>The game speaks English for now. The Russian names in the data stay for the design notes, another language will be one more field.</summary>
        public static Market Town()
        {
            var m = JsonUtility.FromJson<Market>(Resources.Load<TextAsset>("town").text);
            foreach (var s in m.shops) { s.name = s.en; foreach (var w in s.wares) w.name = w.en; }
            return m;
        }
        public static HireRules Hire() => JsonUtility.FromJson<HireRules>(Resources.Load<TextAsset>("hire").text);
        [Serializable] class Armory { public List<Weapon> arms; }
        public static List<Weapon> Arms() => JsonUtility.FromJson<Armory>(Resources.Load<TextAsset>("arms").text).arms;

        /// <summary>Money on the first morning, in cents.</summary>
        public static int FirstMoney() => JsonUtility.FromJson<File>(Resources.Load<TextAsset>("ranch").text).start.treasury_cents;

        public static Areas SitePlan() => JsonUtility.FromJson<File>(Resources.Load<TextAsset>("ranch").text).plot.areas;

        public static RanchNumbers Load() => Parse(Resources.Load<TextAsset>("ranch").text);

        public static RanchNumbers Parse(string json)
        {
            var f = JsonUtility.FromJson<File>(json);
            var well = f.water.sources.well;
            foreach (var r in f.home.repairs) r.name = r.en; f.home.window.name = f.home.window.en; foreach (var w in f.wild) w.name = w.en;
            foreach (var t in new[] { f.trips.forest, f.trips.creek, f.trips.hills }) { t.name = t.en; foreach (var d in t.finds) d.name = d.en; }
            var n = new RanchNumbers { HoursInDay = f.clock.end - f.clock.start, WellPerDay = well.per_day, WellDays = well.days, WellCost = well.cost,
                Trees = f.trees.count, TreeWood = f.trees.wood, TreeHours = f.trees.hours, TreeDays = f.trees.grow_days, Repairs = f.home.repairs };
            f.wild.Insert(0, new Wild { id = "tree", name = "Tree", en = "Tree", item = "wood", give = n.TreeWood, count = n.Trees, hours = n.TreeHours, grow_days = n.TreeDays });
            foreach (var w in f.wild) for (int i = 0; i < w.count; i++) n.Plants.Add(w);
            foreach (int i in f.home.windows) n.Repairs.Add(new Repair { id = "window_" + i, name = f.home.window.name, days = f.home.window.days, cost = f.home.window.cost });
            // The owner's walk is 5 water an hour, so two walks equal one errand of a hired man.
            var water = new Job { Id = "water", Name = f.errands.water.en, Hours = f.errands.water.hours };
            water.Loot.Add(new Drop { item = "water", count = f.errands.water.brings.water, percent = 100 });
            n.Jobs.Add(water);
            void Add(string id, Trip t) => n.Jobs.Add(new Job { Id = id, Name = t.name, Hours = f.trips.hours, Loot = t.loot, Finds = t.finds });
            Add("forest", f.trips.forest); Add("creek", f.trips.creek); Add("hills", f.trips.hills);
            return n;
        }
    }
}
