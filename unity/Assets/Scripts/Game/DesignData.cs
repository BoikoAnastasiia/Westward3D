using System;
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
        [Serializable] class File { public Water water; public Clock clock; public Errands errands; }
        [Serializable] class Clock { public int start, end; public ClockHours hours; }
        [Serializable] class ClockHours { public int outing, water; }
        [Serializable] class Water { public Sources sources; }
        [Serializable] class Sources { public Source spring, well; }
        [Serializable] class Source { public int per_hour, per_day, days; public Goods cost; }
        [Serializable] class Errands { public Errand water, wood, clay, stone; }
        [Serializable] class Errand { public string name; public int hours; public Goods brings; }

        /// <summary>Sandbox only: hunting has no mini-game yet, so food is a flat number.</summary>
        const int OwnerHuntFood = 4, FighterHuntFood = 2;

        public static RanchNumbers Load() => Parse(Resources.Load<TextAsset>("ranch").text);

        public static RanchNumbers Parse(string json)
        {
            var f = JsonUtility.FromJson<File>(json);
            var n = new RanchNumbers
            {
                HoursInDay = f.clock.end - f.clock.start,
                WaterRoom = 16,
                WellPerDay = f.water.sources.well.per_day,
                WellDays = f.water.sources.well.days,
                WellCost = f.water.sources.well.cost
            };
            int trip = f.clock.hours.water;
            n.Jobs.Add(new Job
            {
                Id = "water", Name = f.errands.water.name, OwnerHours = trip, FighterHours = f.errands.water.hours,
                OwnerBrings = new Goods { water = trip * f.water.sources.spring.per_hour }, FighterBrings = f.errands.water.brings
            });
            n.Jobs.Add(new Job
            {
                Id = "hunt", Name = "Охота", OwnerHours = f.clock.hours.outing, FighterHours = f.clock.hours.outing,
                OwnerBrings = new Goods { food = OwnerHuntFood }, FighterBrings = new Goods { food = FighterHuntFood }
            });
            void Gather(string id, Errand e) => n.Jobs.Add(new Job
                { Id = id, Name = e.name, OwnerHours = f.clock.hours.outing, FighterHours = e.hours, OwnerBrings = e.brings, FighterBrings = e.brings });
            Gather("wood", f.errands.wood);
            Gather("clay", f.errands.clay);
            Gather("stone", f.errands.stone);
            return n;
        }
    }
}
