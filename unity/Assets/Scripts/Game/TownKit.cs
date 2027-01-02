using System;
using System.Linq;
using UnityEngine;

namespace Westward
{
    /// <summary>The set of parts for houses, data/design/houses.json: roofs, fronts, walls, paints, porches, ages. The same number always gives the same house, so a village is only a list of places.</summary>
    public partial class Town
    {
        public enum Cover { Shakes, Tin, Planks, Tiles }
        [Serializable] class Part1 { public string id, name; public float share = 1; public string[] kinds, ages; public bool Fits(string kind, string age) => share > 0 && (kinds == null || kinds.Length == 0 || Array.IndexOf(kinds, kind) >= 0) && (ages == null || ages.Length == 0 || Array.IndexOf(ages, age) >= 0); }
        [Serializable] class Age1 : Part1 { public float sag, lost, gray, faded, broken, light, flowers, sign; public int holes, patches; }
        [Serializable] class Roof1 : Part1 { public string cover; public string[] tones; }
        [Serializable] class Front1 : Part1 { public string front; public float[] rise; }
        [Serializable] class Wall1 : Part1 { public bool upright, brick; public float coarse; }
        [Serializable] class Paint1 : Part1 { public string wall, trim; }
        [Serializable] class Porch1 : Part1 { public string porch; public int floors; }
        [Serializable] class Kit1 { public Age1[] ages; public Roof1[] roofs; public Front1[] fronts; public Wall1[] walls; public Paint1[] paints; public Porch1[] porches; }
        /// <summary>The camera shows the ground only to this line, a little behind the rails.</summary>
        public static float Edge1 => Plan.track - 3.9f;
        static Kit1 kit; static Kit1 Kit => kit ??= JsonUtility.FromJson<Kit1>(Resources.Load<TextAsset>("houses").text);
        static Age1 AgeOf(int age) => Kit.ages[Mathf.Clamp(age, 0, Kit.ages.Length - 1)];

        static T Draw<T>(System.Random r, T[] from, string kind, string age) where T : Part1
        {
            var fit = from.Where(p => p.Fits(kind, age)).ToArray(); double at = r.NextDouble() * fit.Sum(p => p.share); foreach (var p in fit) if ((at -= p.share) <= 0) return p; return fit[fit.Length - 1];
        }

        /// <summary>A house nobody has drawn: every part is taken by chance. Kind is home or hut, floors one or two.</summary>
        static Plot Roll(int seed, string kind, int floors, int age)
        {
            var r = new System.Random(seed * 7919 + 17); for (int i = 0; i < 3; i++) r.Next(); string old = Kit.ages[age].id; float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            var roof = Draw(r, Kit.roofs, kind, old); var front = Draw(r, Kit.fronts, kind, old); var wall = Draw(r, Kit.walls, kind, old); var paint = Draw(r, Kit.paints, kind, old); var porch = Draw(r, Kit.porches.Where(p => p.floors == floors).ToArray(), kind, old);
            var b = new Plot { Age = age, Front = Enum.Parse<Front>(front.front), Porch = Enum.Parse<Porch>(porch.porch), Cover = Enum.Parse<Cover>(roof.cover), Shingles = roof.tones, Colour = paint.wall, Trim = paint.trim, Coarse = wall.coarse, Upright = wall.upright, Walls = wall.brick ? Kind.OldBrick : Kind.Old };
            if (wall.brick) { b.Colour = r.Next(2) == 0 ? "#A4583E" : "#96503C"; b.Trim = "#E4DCCB"; }
            b.H = floors > 1 ? R(5.95f, 6.3f) : kind == "hut" ? R(2.75f, 3) : R(3.4f, 3.75f); b.Rise = R(front.rise[0], front.rise[1]); b.Eave = kind == "hut" ? 2.4f : floors > 1 ? 2.95f : Mathf.Min(2.8f, b.H - 0.75f); return b;
        }

        /// <summary>For the pictures: every house and its place.</summary>
        public static System.Collections.Generic.List<(string id, float x, float z, int floors, bool sale)> Spots => Plan.houses.Select(h => (h.id, h.x, h.z, h.floors, h.sale)).ToList();

        /// <summary>For the pictures: a row of houses out of the set, no town around.</summary>
        public void Samples(Vector3 at, int seed, int many)
        {
            float x = 0; for (int i = 0; i < many; i++) { bool hut = i % 3 == 2; int floors = !hut && i % 4 == 1 ? 2 : 1; float wide = hut ? 6.2f : 7.3f; var s = new Spot1 { id = hut ? "hut" : "home", kind = "home", x = at.x + x + wide / 2, z = at.z, wide = wide, deep = 7, floors = floors, age = i % 3 == 0 ? 0 : i % 2 == 0 ? 1 : 2, flat = true, lift = at.y, seed = seed * 100 + i, sale = i % 5 == 2 }; House(s, null, i + 1); x += wide + 2; }
        }
    }
}
