using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>Where everything stands: the same numbers as on the map design/TOWN_MAP.svg, written by source/town_map.py.</summary>
    public partial class Town
    {
        [System.Serializable] class Spot1 { public string id, kind; public float x, z, wide, deep; public int floors, age, seed; public float lift; public bool sale, flat; public Vector3 At => new Vector3(x, flat ? lift : High(x, z), z); }
        [System.Serializable] class Street { public float z, wide; }
        [System.Serializable] class Lane { public float x, wide, a, b; }
        [System.Serializable] class Rise { public float z, y; }
        [System.Serializable] class Map { public Spot1[] houses, near; public Street[] streets; public Lane[] lanes; public Rise[] rise; public float track; }
        static Map map;
        static Map Plan => map ??= JsonUtility.FromJson<Map>(Resources.Load<TextAsset>("town_plan").text);
        static Spot1 Near(string id) => System.Array.Find(Plan.near, s => s.id == id);
        /// <summary>The front of every house looks at the camera, its porch stands this far before the wall.</summary>
        const float Walk = 2.1f;
        /// <summary>For the pictures: where the door of this shop is.</summary>
        public static (string id, Vector3 at, float turn) SiteOf(string id) { var s = System.Array.Find(Plan.houses, h => h.id == id) ?? Near(id); return (id, s.At, 0); }

        /// <summary>The main street is flat, behind it the hill goes up in two steps, far away on all sides are more hills. The lanes between the houses are dug in, so a cart climbs them slowly.</summary>
        public static float High(float x, float z)
        {
            // One net of metres for the ground and for all that stands on it.
            const int W = 261, H = 233; if (heights == null) { heights = new float[W * H]; for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) heights[j * W + i] = Exact(i - 130, j - 96); }
            float u = Mathf.Clamp(x + 130, 0, W - 1.001f), v = Mathf.Clamp(z + 96, 0, H - 1.001f); int a = (int)u, b = (int)v; u -= a; v -= b; int k = b * W + a; return Mathf.Lerp(Mathf.Lerp(heights[k], heights[k + 1], u), Mathf.Lerp(heights[k + W], heights[k + W + 1], u), v);
        }
        static float[] heights;
        /// <summary>Small humps and hollows everywhere but under the houses, the rails and the stalls. On the roads they are worn down.</summary>
        static float Rough(float x, float z)
        {
            float calm = 1; void Box(float cx, float cz, float wide, float deep, float more) { float dx = Mathf.Max(0, Mathf.Abs(x - cx) - wide / 2 - more), dz = Mathf.Max(0, Mathf.Abs(z - cz) - deep / 2 - more); calm = Mathf.Min(calm, Mathf.Sqrt(dx * dx + dz * dz) / 3.2f); }
            foreach (var h in Plan.houses) Box(h.x, h.z + h.deep / 2 - 1.5f, h.wide, h.deep + 3, 0.5f); foreach (var n in Plan.near) if (n.id != "paddock" && n.id != "graves") Box(n.x, n.z, n.wide, n.deep, 1.5f); foreach (var (at, _) in rails) Box(at.x, at.z, 3, 3, 0.3f); Box(17.5f, -12.5f, 13, 9, 0); Box(-22.8f, -13, 4, 8, 0);
            calm = Mathf.Min(calm, (Mathf.Abs(z - Plan.track) - 3) / 3); foreach (var s in Plan.streets) calm = Mathf.Min(calm, 0.3f + Mathf.Max(0, Mathf.Abs(z - s.z) - s.wide / 2) * 0.35f); foreach (var l in Plan.lanes) if (z > l.a - 1 && z < l.b + 1) calm = Mathf.Min(calm, 0.3f + Mathf.Max(0, Mathf.Abs(x - l.x) - l.wide / 2) * 0.35f);
            return Mathf.SmoothStep(0, 1, calm) * (Noise(x, z, 7.3f) * 0.62f + Noise(x, z, 3.1f) * 0.24f);
        }
        static float Exact(float x, float z) => Banks(x, z, Slopes(x, z) + Rough(x, z));
        static float Slopes(float x, float z)
        {
            var r = Plan.rise; float y = z <= r[0].z ? r[0].y : r[r.Length - 1].y; for (int i = 0; i < r.Length - 1; i++) if (z > r[i].z && z <= r[i + 1].z) y = Mathf.Lerp(r[i].y, r[i + 1].y, Mathf.SmoothStep(0, 1, (z - r[i].z) / (r[i + 1].z - r[i].z)));
            if (z > 8 && z < 50) foreach (var l in Plan.lanes)
                {
                    float side = Mathf.Abs(x - l.x); if (side > 2.6f || z < l.a || z > l.b) continue; bool upper = l.b > 40; float from = upper ? 31 : 9, to = upper ? 48.5f : 27, low = upper ? r[1].y : 0, top = upper ? r[3].y : r[1].y;
                    y = Mathf.Lerp(Mathf.Lerp(low, top, Mathf.SmoothStep(0, 1, (z - from) / (to - from))), y, Mathf.SmoothStep(0, 1, (side - 1.5f) / 1.1f));
                }
            // The road and the rails leave the town between the hills.
            float away = Mathf.Max(Mathf.Abs(x) - 74, Mathf.Max(z - 66, -z - 42)); if (away <= 0) return y; float valley = Mathf.Abs(x) < 74 ? 1 : Mathf.Clamp01((Mathf.Abs(z) - 9) / 12) * Mathf.Clamp01((Mathf.Abs(z - Plan.track) - 5) / 9);
            return y + Mathf.Min(7, away * away * 0.006f) * valley * (0.7f + 0.6f * Mathf.PerlinNoise(x / 23 + 7, z / 23 + 3));
        }

        static float Noise(float x, float z, float size) => Mathf.PerlinNoise(x / size + 61, z / size + 37) - 0.5f;
        /// <summary>Metres from the middle of the nearest track of wheels: one on every street.</summary>
        static float ToStreet(float x, float z) { float best = 99; foreach (var s in Plan.streets) { float d = Mathf.Abs(z - s.z - (s.z == 0 ? Bend(x) : 0)); if (s.z != 0) d += Mathf.Max(0, x - 65) * 0.8f; best = Mathf.Min(best, s.z == 0 ? d : d + Mathf.Max(0, d - 1) * 0.6f); } return best; }
        /// <summary>Nobody has drawn the main street with a ruler: it winds a little between the houses.</summary>
        static float Bend(float x) => 0.85f * Mathf.Sin(x / 15) + 0.4f * Mathf.Sin(x / 6.7f + 1);
        /// <summary>Metres from the trodden earth: the streets, the lanes between them, the market, the station. Below zero on it.</summary>
        static float Bare(float x, float z)
        {
            float best = 99; foreach (var s in Plan.streets) best = Mathf.Min(best, Mathf.Abs(z - s.z - (s.z == 0 ? Bend(x) : 0)) - s.wide / 2 + 0.3f + (s.z == 0 ? 0 : Mathf.Max(0, x - 66))); best += Noise(x, z, 4.5f) * 1.6f;
            // A path from the road to every door, and the earth under the tied horses.
            foreach (var h in Plan.houses) { float dx = Mathf.Abs(x - h.x); if (dx < 7 && z < h.z + 1 && z > h.z - 10) best = Mathf.Min(best, Mathf.Min(Mathf.Max(dx - 0.85f, h.z < 20 ? 0 : h.z - 7 - z), Mathf.Max(dx - h.wide / 2 + 0.6f, h.z - 2.9f - z)) + Noise(x, z, 1.9f) * 1.3f); }
            foreach (var (at, _) in rails) { float dx = x - at.x, dz = z - at.z + (at.z > 0 ? 1.2f : -1.2f); if (dx * dx + dz * dz < 30) best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz) - 1.9f + Noise(x, z, 1.9f)); }
            foreach (var l in Plan.lanes) best = Mathf.Min(best, Mathf.Max(Mathf.Abs(x - l.x) - l.wide / 2 + 0.2f, Mathf.Max(l.a - z, z - l.b)) + Noise(x, z, 1.7f) * 0.8f);
            foreach (var n in Plan.near) { float more = n.id == "market" ? 1.6f : n.id == "station" ? 2.5f : n.id == "paddock" ? 0.4f : 1.2f; best = Mathf.Min(best, Mathf.Max(Mathf.Abs(x - n.x) - n.wide / 2, Mathf.Abs(z - n.z) - n.deep / 2) - more + Noise(x, z, 3.1f) * 2); }
            return Mathf.Min(best, Mathf.Abs(z - Plan.track) - 2.2f + Noise(x, z, 2.3f));
        }
        static float Green(float x, float z) => Mathf.Clamp01(0.8f + Noise(x, z, 11) * 0.7f + Noise(x, z, 3.6f) * 0.4f);
        /// <summary>The places of the houses: no grass and no trees grow there.</summary>
        readonly List<Rect> plots = new List<Rect>();
        void Plot1(Vector3 at, float w, float from, float to) => plots.Add(new Rect(at.x - w / 2, at.z + from, w, to - from));
        bool Inside(float x, float z, float more) { foreach (var r in plots) if (x > r.xMin - more && x < r.xMax + more && z > r.yMin - more && z < r.yMax + more) return true; return false; }
        static Vector3 On(float x, float z) => new Vector3(x, High(x, z), z);
    }
}
