using System;
using System.Collections.Generic;

namespace Westward.Rules
{
    [Serializable] public class Span { public float from, to; }
    [Serializable] public class Kin { public string id, name; public int weight; public float grey; public Span girth, shoulders; }
    [Serializable] public class OriginLooks { public string id, kin; public int weight; public string[] skins, hairs; }

    /// <summary>What a person can look like. Filled from data/design/looks.json.</summary>
    [Serializable]
    public class LookTables
    {
        public Span height, nose, jaw;
        public Kin[] builds, ages, hair_men, hair_women, beards;
        public string[] scarves;
        public OriginLooks[] origins;

        /// <summary>Where a new man comes from. The shares are the same as for the names.</summary>
        public string Origin(Random dice)
        {
            int all = 0; foreach (var o in origins) all += o.weight;
            int n = dice.Next(all); foreach (var o in origins) if ((n -= o.weight) < 0) return o.id;
            return origins[0].id;
        }
    }

    /// <summary>The body and the face. They never change what a person can do.</summary>
    public class Looks
    {
        public string Build = "usual", Age = "middle", Hair = "short", Beard = "none", Skin, HairColour, Scarf, Kin = "european";
        /// <summary>The number from which the small things of the face are rolled.</summary>
        public int Face = 3;
        public float Height = 1, Girth = 1, Shoulders = 1, Nose = 1, Jaw = 1, Grey;
        /// <summary>Always sits: the skirt is cut to lie on the lap and to fall from the knees.</summary>
        public bool Sits;
        public bool Woman;

        /// <summary>The same dice give the same person. Nobody looks like the people already around.</summary>
        public static Looks Roll(LookTables t, Random dice, string origin, bool woman, IEnumerable<Looks> near = null)
        {
            Looks best = null; int least = int.MaxValue;
            for (int i = 0; i < 12 && least > 0; i++)
            {
                var one = Once(t, dice, origin, woman); int alike = 0;
                if (near != null) foreach (var n in near) alike = Math.Max(alike, Math.Max(0, one.Alike(n) - 1) + (one.Scarf == n.Scarf ? 1 : 0));
                if (alike < least) { best = one; least = alike; }
            }
            return best;
        }

        /// <summary>How many of the things seen from afar are the same.</summary>
        public int Alike(Looks o) => (Build == o.Build ? 1 : 0) + (HairColour == o.HairColour ? 1 : 0) + (Hair == o.Hair ? 1 : 0) + (Beard == o.Beard ? 1 : 0);

        static Looks Once(LookTables t, Random dice, string origin, bool woman)
        {
            float In(Span s) => s.from + (float)dice.NextDouble() * (s.to - s.from);
            string One(string[] from) => from[dice.Next(from.Length)];
            Kin Pick(Kin[] from)
            {
                int all = 0; foreach (var k in from) all += k.weight;
                int n = dice.Next(all);
                foreach (var k in from) if ((n -= k.weight) < 0) return k;
                return from[0];
            }
            var home = Array.Find(t.origins, o => o.id == origin) ?? throw new ArgumentException("Нет внешности для " + origin);
            Kin build = Pick(t.builds), age = Pick(t.ages);
            return new Looks
            {
                Woman = woman, Build = build.id, Girth = In(build.girth), Shoulders = In(build.shoulders), Height = In(t.height) * (woman ? 0.95f : 1),
                Nose = In(t.nose) * (woman ? 0.85f : 1), Jaw = In(t.jaw) * (woman ? 0.92f : 1), Age = age.id, Grey = age.grey,
                Skin = One(home.skins), HairColour = One(home.hairs), Hair = Pick(woman ? t.hair_women : t.hair_men).id,
                Beard = woman ? "none" : Pick(t.beards).id, Scarf = One(t.scarves),
                Kin = string.IsNullOrEmpty(home.kin) ? "european" : home.kin, Face = dice.Next(),
            };
        }

        /// <summary>The owner is always the man from the approved picture.</summary>
        public static Looks Owner() => new Looks
            { Age = "old", Grey = 0.72f, Hair = "long", Beard = "full", Skin = "#D9A27C", HairColour = "#6A4630", Scarf = "#C8602F", Height = 1.03f, Girth = 1.05f, Shoulders = 1.08f, Nose = 1.15f };
    }

    /// <summary>One outfit for all: everybody buys or makes the same. Upgrades are the three from outfit.json.</summary>
    public class Outfit
    {
        public bool Tough, Guard, Pouch, Unarmed;
        /// <summary>A dress instead of trousers and a waistcoat: zero is none, every other number is its own colour. Head is bonnet, straw, apron or bare.</summary>
        public int Dress; public string Head = "";
        /// <summary>What a man of the town wears: zero is the same as our people. 1–4 a long suit, white shirt and a dark necktie, 5–8 a printed shirt and a cloth waistcoat. Head bowler is a round hat.</summary>
        public int Suit;
    }
}
