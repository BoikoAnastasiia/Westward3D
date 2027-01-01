using System;
using System.Collections.Generic;
using System.Linq;

namespace Westward.Rules
{
    [Serializable] public class Rank { public string name; public int cents, wage_from, wage_to; }
    [Serializable] public class RatingRow { public int from; public int[] weights; }
    /// <summary>What he was before: it gives the first numbers and one skill.</summary>
    [Serializable] public class Past { public string id, name, skill; public int[] stats; }
    [Serializable] public class NameList { public string id; public string[] m, f, surnames; }

    /// <summary>The rules of hiring, made by source/hire.py from data/design. The stats go in this order: strength, endurance, initiative, aim, melee, mobility.</summary>
    [Serializable]
    public class HireRules
    {
        public int beds, newcomers, every_days, women_percent, base_chapter, chapter_percent, return_percent, return_from, return_to, return_stays, wage_step, stat_low, stat_high, stat_shifts;
        public Rank[] ranks; public RatingRow[] by_rating; public Past[] pasts; public NameList[] names;
        public static readonly string[] Stats = { "Strength", "Endurance", "Initiative", "Aim", "Melee", "Mobility" };
    }

    /// <summary>
    /// The saloon: two new people every week and sometimes one who worked for us before.
    /// All are guards. The same people wait there the whole week, so coming again changes nothing.
    /// </summary>
    public class Hiring
    {
        readonly RanchDay ranch; readonly HireRules rules; readonly LookTables looks; readonly Random dice;
        /// <summary>Who sits in the saloon today.</summary>
        public readonly List<Person> Waiting = new List<Person>();
        readonly List<(Person who, int from, int to)> back = new List<(Person, int, int)>();
        readonly HashSet<string> taken = new HashSet<string>();
        /// <summary>The rating of the ranch and the chapter decide who comes and what he costs. Both stay at the start until there are buildings and trips.</summary>
        public int Rating, Chapter = 2;
        int week = -1;

        public Hiring(RanchDay ranch, HireRules rules, LookTables looks, Random dice)
        {
            this.ranch = ranch; this.rules = rules; this.looks = looks; this.dice = dice;
            foreach (var p in ranch.People) { taken.Add(p.Name); if (!p.IsOwner) Numbers(p, 0); }
            Morning();
        }

        public int Beds => rules.beds;
        public int Crew => ranch.People.Count(p => !p.IsOwner);
        public bool Full => Crew >= Beds;
        public Rank RankOf(Person p) => rules.ranks[p.Rank];

        /// <summary>A rookie always costs the same, the others cost more with every chapter. Whole dollars.</summary>
        public int Price(Person p) => p.Rank == 0 ? rules.ranks[0].cents : rules.ranks[p.Rank].cents * (100 + (Chapter - rules.base_chapter) * rules.chapter_percent) / 10000 * 100;

        /// <summary>New people come every week. A former man sits there only in his own days.</summary>
        public void Morning()
        {
            int now = (ranch.Day - 1) / rules.every_days;
            if (now != week) { week = now; Waiting.RemoveAll(p => !p.Former); while (Waiting.Count(p => !p.Former) < rules.newcomers) Waiting.Add(Newcomer()); }
            foreach (var (who, from, to) in back) { bool here = ranch.Day >= from && ranch.Day < to; if (here && !Waiting.Contains(who)) Waiting.Add(who); if (!here) Waiting.Remove(who); }
            back.RemoveAll(b => ranch.Day >= b.to);
        }

        Person Newcomer()
        {
            string from = looks.Origin(dice); var list = Array.Find(rules.names, n => n.id == from); bool woman = dice.Next(100) < rules.women_percent;
            var free = (woman ? list.f : list.m).Where(n => !taken.Contains(n)).ToArray(); if (free.Length == 0) { taken.ExceptWith(woman ? list.f : list.m); foreach (var p1 in ranch.People.Concat(Waiting)) taken.Add(p1.Name); free = (woman ? list.f : list.m).Where(n => !taken.Contains(n)).ToArray(); }
            var p = new Person { Name = free[dice.Next(free.Length)], Surname = list.surnames[dice.Next(list.surnames.Length)], Arm = "revolver", HoursLeft = ranch.Numbers.HoursInDay };
            taken.Add(p.Name); p.Looks = Looks.Roll(looks, dice, from, woman, ranch.People.Concat(Waiting).Select(o => o.Looks));
            var row = rules.by_rating.Last(r => Rating >= r.from).weights; int roll = dice.Next(row.Sum()), rank = 0; while ((roll -= row[rank]) >= 0) rank++;
            Numbers(p, rank); return p;
        }

        /// <summary>The past gives the numbers, two points move between them, the sum stays. Every rank adds two points.</summary>
        void Numbers(Person p, int rank)
        {
            p.Rank = rank; p.Past = rules.pasts[dice.Next(rules.pasts.Length)]; p.Stats = (int[])p.Past.stats.Clone(); int n = p.Stats.Length;
            for (int i = 0; i < rules.stat_shifts; i++)
            {
                int a = dice.Next(n), b = dice.Next(n);
                if (a != b && p.Stats[a] > rules.stat_low && p.Stats[b] < rules.stat_high) { p.Stats[a]--; p.Stats[b]++; }
            }
            for (int i = 0; i < rank * 2; i++) { int a; do a = dice.Next(n); while (p.Stats[a] >= 10); p.Stats[a]++; }
            var r = rules.ranks[rank]; p.Wage = r.wage_from + dice.Next((r.wage_to - r.wage_from) / rules.wage_step + 1) * rules.wage_step;
        }

        /// <summary>A full house takes a new man only in the place of another one, and only when that one is at home.</summary>
        public bool Can(Person who, Person instead = null) => Waiting.Contains(who) && ranch.Cents >= Price(who) && (!Full || instead != null && !instead.IsOwner && instead.Doing == null && ranch.People.Contains(instead));

        /// <summary>The man who leaves takes his own things with him. Once, at the parting, it is decided whether we meet him in the saloon again.</summary>
        public void Hire(Person who, Person instead = null)
        {
            if (!Can(who, instead)) throw new InvalidOperationException("Cannot hire");
            ranch.Cents -= Price(who); Waiting.Remove(who); back.RemoveAll(b => b.who == who); who.Former = false; who.HoursLeft = ranch.Numbers.HoursInDay;
            if (!Full) { ranch.People.Add(who); return; }
            ranch.People[ranch.People.IndexOf(instead)] = who; instead.Former = true;
            if (dice.Next(100) < rules.return_percent) { int from = ranch.Day + rules.return_from + dice.Next(rules.return_to - rules.return_from + 1); back.Add((instead, from, from + rules.return_stays)); }
        }
    }
}
