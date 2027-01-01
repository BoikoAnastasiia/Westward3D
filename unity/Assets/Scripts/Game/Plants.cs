using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>Trees, bushes, flowers and grass. Branches are painted cards, see source/plants_atlas.py. A few shapes are shared by the whole forest.</summary>
    public static class Plants
    {
        static readonly Dictionary<string, Mesh> made = new Dictionary<string, Mesh>();

        static Mesh Once(string name, System.Func<Mesh> make)
        {
            if (!made.TryGetValue(name, out var m) || !m) made[name] = m = make();
            return m;
        }

        static void Limb(Sculpt s, Vector3 from, Vector3 to, float thick, float thin, string hex, int sides = 7) =>
            s.Round(Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, to - from), Vector3.one), hex, sides, new Vector2(thick, 0), new Vector2((thick + thin) * 0.52f, (to - from).magnitude * 0.5f), new Vector2(thin, (to - from).magnitude));

        /// <summary>One tree made of limbs and painted branches, turned and shared like the others.</summary>
        static Transform Tree(string name, Transform parent, Vector3 at, float size, int look, int kinds, System.Action<Sculpt, Sculpt> make)
        {
            var g = Shapes.Group(name, parent, at, look * 71); g.localScale = Vector3.one * size; string id = name + look % kinds; int seed = 90 + look % kinds;
            if (!made.TryGetValue(id, out var bark) || !bark)
            {
                var wood = new Sculpt(Kind.Bark, seed); var leaves = new Sculpt(Kind.Sprig, seed + 50); make(wood, leaves);
                made[id] = wood.ToMesh("Ствол"); made[id + "+"] = leaves.ToMesh("Крона");
            }
            Shapes.Put("Ствол", g, made[id], Kind.Bark); if (made[id + "+"].vertexCount > 0) Shapes.Put("Крона", g, made[id + "+"], Kind.Sprig);
            return g;
        }

        static Vector3 Way(float a, float up = 0) => new Vector3(Mathf.Cos(a), up, Mathf.Sin(a));

        /// <summary>A cloud of branches around a point: dark inside and below, light on top.</summary>
        static void Cloud(Sculpt s, Sprig what, Vector3 at, float radius, int count, float size, float wide, float sway)
        {
            // Many small twigs at different depth, each turned its own way, so no big fans are seen.
            count = count * 7 / 2; size *= 0.56f;
            for (int i = 0; i < count; i++)
            {
                float z = 1 - 1.6f * (i + 0.5f) / count, a = i * 2.4f + s.R(-0.3f, 0.3f), k = Mathf.Sqrt(1 - z * z); var dir = new Vector3(k * Mathf.Cos(a), z * 0.85f, k * Mathf.Sin(a));
                var along = dir + Vector3.up * s.R(-0.2f, 0.6f) + new Vector3(s.R(-0.6f, 0.6f), 0, s.R(-0.6f, 0.6f)); float far = s.R(0.1f, 0.85f), lit = Mathf.Lerp(0.62f, 1.1f, Mathf.InverseLerp(-0.6f, 0.7f, z)) * Mathf.Lerp(0.6f, 1.12f, far * 1.2f);
                s.Card(what, at + dir * radius * far, along, new Vector3(s.R(-1, 1), s.R(-0.5f, 0.5f), s.R(-1, 1)), radius * size * s.R(0.85f, 1.15f), radius * size * wide, dir + Vector3.up * 0.45f, lit * 0.5f, lit, sway * 0.5f, sway, s.R(0.05f, 0.3f), 1);
            }
        }

        /// <summary>A white fir: tier over tier of feathery paws, the lower ones hang.</summary>
        public static Transform Fir(Transform parent, Vector3 at, float size, int look) => Tree("Ель", parent, at, size, look, 4, (wood, leaf) =>
        {
            wood.Round(Matrix4x4.identity, "#6B4A33", 9, new Vector2(0.42f, -0.3f), new Vector2(0.27f, 0.35f), new Vector2(0.2f, 2.5f), new Vector2(0.03f, 6.7f));
            const int tiers = 19; float thin = leaf.R(0.85f, 1.05f);
            for (int k = 0; k < tiers; k++)
            {
                float q = k / (tiers - 1f), y = Mathf.Lerp(0.85f, 6.35f, Mathf.Pow(q, 0.93f)), reach = Mathf.Lerp(2.2f, 0.42f, Mathf.Pow(q, 0.8f)) * thin; int n = 9 - k / 4; float turn = k * 1.1f + leaf.R(0, 1);
                for (int i = 0; i < n; i++)
                {
                    float a = turn + i * 2 * Mathf.PI / n + leaf.R(-0.2f, 0.2f), len = reach * leaf.R(0.72f, 1.14f); var out1 = Way(a); var side = new Vector3(-out1.z, leaf.R(-0.5f, 0.5f), out1.x);
                    var along = out1 + Vector3.up * Mathf.Lerp(-0.12f, 0.75f, q * q); float lit = leaf.R(0.85f, 1.15f) * Mathf.Lerp(0.85f, 1.1f, q); var root = Vector3.up * (y + leaf.R(-0.08f, 0.08f));
                    leaf.Card(Sprig.Fir, root, along, side, len, len * 0.72f, out1 + Vector3.up * 0.7f, lit * 0.3f, lit, 0.02f, 0.3f, Mathf.Lerp(0.42f, 0.1f, q), 3);
                    // A smaller paw hangs under the big one and hides the gap between the tiers.
                    leaf.Card(Sprig.Fir, root + out1 * len * 0.12f, along + Vector3.down * 0.35f, side + Vector3.up * leaf.R(-0.9f, 0.9f), len * 0.78f, len * 0.5f, out1 + Vector3.up * 0.3f, lit * 0.25f, lit * 0.72f, 0.02f, 0.3f, 0.35f);
                }
            }
            for (int i = 0; i < 3; i++) leaf.Card(Sprig.Fir, Vector3.up * 6.05f, Vector3.up, Way(i * 1.05f), 1.15f, 0.5f, Way(i * 2f) + Vector3.up, 0.7f, 1.15f, 0.1f, 0.3f);
        });

        /// <summary>A golden aspen: a white trunk with dark eyes, thin limbs, leaves that tremble.</summary>
        public static Transform Aspen(Transform parent, Vector3 at, float size, int look) => Tree("Осина", parent, at, size, look, 3, (wood, leaf) =>
        {
            Vector3 Bend(Vector3 p) => p + new Vector3(Mathf.Sin(p.y * 0.7f) * 0.12f, 0, Mathf.Sin(p.y * 0.5f + 1) * 0.1f);
            wood.Round(Matrix4x4.identity, "#D9D2C0", 9, 1, false, Bend, 0, 360, new Vector2(0.3f, -0.3f), new Vector2(0.17f, 0.3f), new Vector2(0.15f, 1.5f), new Vector2(0.12f, 3), new Vector2(0.03f, 5.9f));
            for (int i = 0; i < 20; i++)
            {
                float y = wood.R(0.2f, 3.8f), a = wood.R(0, 360), r = Mathf.Lerp(0.165f, 0.115f, y / 4);
                wood.Box(Matrix4x4.TRS(Bend(new Vector3(0, y, 0)), Quaternion.Euler(0, a, 0), Vector3.one) * Sculpt.At(0, 0, r - 0.02f), new Vector3(wood.R(0.08f, 0.2f), wood.R(0.03f, 0.08f), 0.05f), "#4A4038", 0.01f, 0);
            }
            for (int i = 0; i < 13; i++)
            {
                float y = Mathf.Lerp(2.3f, 5.5f, i / 12f); var way = Way(i * 2.4f + wood.R(-0.3f, 0.3f)); float len = Mathf.Lerp(1.25f, 0.45f, i / 12f) * wood.R(0.8f, 1.15f); var from = Bend(new Vector3(0, y, 0)); var tip = from + way * len + Vector3.up * len * 0.6f;
                Limb(wood, from, tip, 0.045f, 0.012f, "#C9C0AC", 5); Cloud(leaf, Sprig.Aspen, Vector3.Lerp(from, tip, 0.85f), 0.62f, 9, 1.35f, 0.95f, 0.55f);
            }
            Cloud(leaf, Sprig.Aspen, Bend(new Vector3(0, 5.8f, 0)), 0.6f, 9, 1.35f, 0.95f, 0.55f);
        });

        /// <summary>A yellow pine: a tall red trunk, bare below, flat clouds of long needles above.</summary>
        public static Transform Pine(Transform parent, Vector3 at, float size, int look) => Tree("Сосна", parent, at, size, look, 3, (wood, leaf) =>
        {
            float bend = wood.R(-0.35f, 0.35f); Vector3 On(float y) => new Vector3(bend * y * y / 50, y, bend * Mathf.Sin(y * 0.5f) * 0.4f);
            wood.Round(Matrix4x4.identity, "#9A5B3A", 10, 1, false, p => p + new Vector3(bend * p.y * p.y / 50, 0, bend * Mathf.Sin(p.y * 0.5f) * 0.4f), 0, 360, new Vector2(0.48f, -0.3f), new Vector2(0.31f, 0.35f), new Vector2(0.27f, 2.4f), new Vector2(0.18f, 5.2f), new Vector2(0.05f, 8.4f));
            Limb(wood, On(1.9f), On(1.9f) + new Vector3(0.7f, 0.15f, 0.25f), 0.07f, 0.03f, "#7E6450", 5); Limb(wood, On(2.7f), On(2.7f) + new Vector3(-0.55f, 0.05f, 0.5f), 0.06f, 0.02f, "#7E6450", 5);
            for (int i = 0; i < 19; i++)
            {
                float q = i / 18f, y = Mathf.Lerp(3.3f, 8.1f, q), a = i * 2.4f + wood.R(-0.3f, 0.3f), len = Mathf.Lerp(2.2f, 0.55f, q * q) * wood.R(0.75f, 1.1f); var way = Way(a); var tip = On(y) + way * len + Vector3.up * len * 0.22f;
                Limb(wood, On(y), tip, 0.08f * (1.2f - q), 0.025f, "#8A5A40", 5);
                for (int t = 0; t < 7; t++)
                {
                    var root = Vector3.Lerp(On(y), tip, 0.34f + t * 0.1f); float spread = (t % 2 == 0 ? 1 : -1) * leaf.R(0.3f, 1.0f); var go = Way(a + (t == 6 ? 0 : spread)) + Vector3.up * leaf.R(0.25f, 0.7f);
                    for (int c = 0; c < 2; c++) leaf.Card(Sprig.Pine, root, go, new Vector3(-go.z, c == 0 ? 0.3f : 2f, go.x), leaf.R(0.8f, 1.05f), 0.8f, go + Vector3.up * 0.8f, 0.5f, Mathf.Lerp(0.85f, 1.15f, q), 0.05f, 0.3f, 0.08f);
                }
            }
            for (int i = 0; i < 6; i++) leaf.Card(Sprig.Pine, On(7.9f), Way(i * 1.05f, 1.3f), Way(i * 1.05f + 1.57f), 1.2f, 1.1f, Way(i * 1.05f, 1), 0.6f, 1.15f, 0.05f, 0.3f);
        });

        /// <summary>A juniper: low, twisted, with several trunks and a dense grey-green crown.</summary>
        public static Transform Juniper(Transform parent, Vector3 at, float size, int look) => Tree("Можжевельник", parent, at, size, look, 3, (wood, leaf) =>
        {
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.57f + wood.R(-0.5f, 0.5f); var way = Way(a); var knee = way * 0.35f + Vector3.up * wood.R(0.55f, 0.9f); var top = way * wood.R(0.55f, 0.95f) + new Vector3(wood.R(-0.3f, 0.3f), wood.R(1.4f, 2.3f), wood.R(-0.3f, 0.3f));
                Limb(wood, way * 0.08f - Vector3.up * 0.2f, knee, 0.17f, 0.11f, "#8E7B69"); Limb(wood, knee, top, 0.11f, 0.05f, "#8E7B69");
                for (int k = 0; k < 2; k++) Cloud(leaf, Sprig.Juniper, top + new Vector3(leaf.R(-0.35f, 0.35f), leaf.R(-0.4f, 0.35f), leaf.R(-0.35f, 0.35f)), leaf.R(0.7f, 0.95f), 14, 1.2f, 1.05f, 0.2f);
            }
        });

        /// <summary>A cottonwood by the water: thick forked trunk, a wide light crown.</summary>
        public static Transform Cottonwood(Transform parent, Vector3 at, float size, int look) => Tree("Тополь", parent, at, size, look, 2, (wood, leaf) =>
        {
            wood.Round(Matrix4x4.identity, "#8B7B66", 11, new Vector2(0.62f, -0.3f), new Vector2(0.4f, 0.4f), new Vector2(0.34f, 2.1f), new Vector2(0.22f, 2.7f));
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f + wood.R(-0.3f, 0.3f); var way = Way(a); var from = Vector3.up * wood.R(1.9f, 2.5f); var fork = from + way * wood.R(0.8f, 1.2f) + Vector3.up * wood.R(1.2f, 1.9f); var top = fork + way * wood.R(0.3f, 1.1f) + Vector3.up * wood.R(0.9f, 1.8f);
                Limb(wood, from, fork, 0.2f, 0.11f, "#8B7B66"); Limb(wood, fork, top, 0.11f, 0.04f, "#8B7B66"); Limb(wood, fork, fork + new Vector3(way.z, 0.5f, -way.x) * 0.9f, 0.08f, 0.03f, "#8B7B66", 5);
                Cloud(leaf, Sprig.Cottonwood, top, leaf.R(0.95f, 1.2f), 17, 1.15f, 1, 0.45f); Cloud(leaf, Sprig.Cottonwood, fork + way * 0.5f + Vector3.up * 0.3f, leaf.R(0.8f, 1f), 13, 1.15f, 1, 0.45f);
            }
            Cloud(leaf, Sprig.Cottonwood, Vector3.up * 5.4f, 1.1f, 16, 1.15f, 1, 0.45f);
        });

        /// <summary>A dead tree: grey, bare, with broken branches.</summary>
        public static Transform Snag(Transform parent, Vector3 at, float size, int look) => Tree("Сухое дерево", parent, at, size, look, 2, (wood, leaf) =>
        {
            wood.Round(Matrix4x4.identity, "#A59A8B", 9, 1, false, p => p + new Vector3(Mathf.Sin(p.y * 0.8f) * 0.14f, 0, p.y * 0.05f), 0, 360, new Vector2(0.42f, -0.3f), new Vector2(0.26f, 0.35f), new Vector2(0.2f, 2), new Vector2(0.11f, 3.8f), new Vector2(0.05f, 4.7f));
            for (int i = 0; i < 9; i++)
            {
                float y = 1.4f + i * 0.36f, a = i * 2.3f + wood.R(-0.4f, 0.4f), len = wood.R(0.6f, 1.5f) * (1.15f - i * 0.07f); var way = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var from = new Vector3(Mathf.Sin(y * 0.8f) * 0.14f, y, y * 0.05f); var mid = from + way * len * 0.6f + Vector3.up * len * 0.25f;
                Limb(wood, from, mid, 0.075f, 0.045f, "#A59A8B", 6); Limb(wood, mid, mid + way * len * 0.3f + Vector3.up * len * wood.R(0.3f, 0.6f), 0.045f, 0.012f, "#B3A999", 5); Limb(wood, mid, mid + new Vector3(way.z, 0.25f, -way.x) * len * 0.45f, 0.032f, 0.01f, "#B3A999", 5);
            }
        });

        static readonly Sprig[] bushes = { Sprig.Sage, Sprig.Ceanothus, Sprig.Rabbitbrush };

        /// <summary>Sagebrush, blue ceanothus and yellow rabbitbrush: a round heap of twigs growing from one root.</summary>
        public static GameObject Bush(Transform parent, Vector3 at, float size, int look)
        {
            look %= 9; var what = bushes[look % 3];
            var go = Shapes.Put("Куст", parent, Once("bush" + look, () =>
            {
                var s = new Sculpt(Kind.Sprig, 60 + look); float tall = what == Sprig.Ceanothus ? 1.05f : 0.92f;
                for (int ring = 0; ring < 3; ring++)
                    for (int i = 0, n = new[] { 3, 6, 8 }[ring]; i < n; i++)
                    {
                        float a = i * 6.283f / n + ring * 0.5f + s.R(-0.2f, 0.2f), lean = ring * 0.42f + s.R(0, 0.12f); var out1 = Way(a);
                        s.Card(what, out1 * ring * 0.07f + Vector3.down * 0.04f, Vector3.up + out1 * lean, new Vector3(-out1.z, 0, out1.x) + out1 * s.R(-0.5f, 0.5f), tall * s.R(0.85f, 1.1f) * (1 - ring * 0.06f), tall * 0.95f, out1 * (0.3f + ring * 0.3f) + Vector3.up, 0.42f, 1.1f - ring * 0.08f, 0, 0.22f, ring * 0.08f);
                    }
                return s.ToMesh("Куст");
            }), Kind.Sprig);
            go.transform.localPosition = at; go.transform.localScale = Vector3.one * size; go.transform.localRotation = Quaternion.Euler(0, look * 50 + at.x * 40, 0);
            return go;
        }

        /// <summary>A flower or a herb: crossed pictures, seen from all sides.</summary>
        public static void Flower(Sculpt s, Sprig what, Vector3 at, float size, int cards = 3)
        {
            float turn = s.R(0, 3.14f);
            for (int i = 0; i < cards; i++) { var side = Way(turn + i * 3.1416f / cards); s.Card(what, at + Vector3.down * 0.02f, Vector3.up + new Vector3(-side.z, 0, side.x) * s.R(-0.28f, 0.28f), side, size, size, Vector3.up + new Vector3(-side.z, 0, side.x) * 0.3f, 0.55f, 1.15f, 0, 0.5f); }
        }

        /// <summary>Thin short blades all over the green places. They are cut into squares, so only what is seen is drawn.</summary>
        public static void Lawn(Transform parent, System.Func<float, float, bool> clear) => Lawn(parent, clear, Land.Grass, Land.Height, -72, -76, 10, 10, new Rect(-30, -28, 58, 56), 2300, 900);
        public static void Lawn(Transform parent, System.Func<float, float, bool> clear, System.Func<float, float, float> grass, System.Func<float, float, float> height, float west, float south, int wide, int deep, Rect close, int many, int few)
        {
            var meadow = parent.gameObject.AddComponent<Meadow>();
            const float size = 12; var rnd = new System.Random(77); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            Color L(string hex) => Shapes.Hex(hex).linear;
            Color[] foot = { L("#5F6632"), L("#7C6E3C") }, top = { L("#8F9A4A"), L("#A6A552"), L("#7F8F45") }, straw = { L("#CDB36C"), L("#BFA257") };
            for (int q = 0; q < wide * deep; q++)
            {
                float x0 = west + q % wide * size, z0 = south + q / wide * size; bool near = close.Contains(new Vector2(x0, z0));
                var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
                for (int i = 0; i < (near ? many : few); i++)
                {
                    float x = R(x0, x0 + size), z = R(z0, z0 + size), thick = grass(x, z);
                    if (thick < R(0.3f, 0.66f) || !clear(x, z)) continue;
                    bool dry = thick < R(0.4f, 0.75f); float tall = Mathf.Lerp(0.13f, 0.34f, Mathf.InverseLerp(0.35f, 0.9f, thick));
                    for (int b = 0; b < 9; b++)
                    {
                        float a = R(0, 6.283f), h = tall * R(0.6f, 1.35f), lean = h * R(0.15f, 0.75f), bx = x + R(-0.13f, 0.13f), bz = z + R(-0.13f, 0.13f), w = R(0.005f, 0.0095f);
                        var root = new Vector3(bx, height(x, z) - 0.02f, bz); var way = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var side = new Vector3(-way.z, 0, way.x) * w;
                        var mid = root + Vector3.up * h * 0.55f + way * lean * 0.3f; int k = v.Count; var up = (Vector3.up * 1.6f + way).normalized; float tone = R(0.8f, 1.15f);
                        Color low = foot[dry ? 1 : 0] * tone, high = (dry ? straw[rnd.Next(2)] : top[rnd.Next(3)]) * tone; low.a = 0; var half = Color.Lerp(low, high, 0.6f); half.a = 0.2f; high.a = 0.6f;
                        v.Add(root - side); v.Add(root + side); v.Add(mid - side * 0.8f); v.Add(mid + side * 0.8f); v.Add(root + Vector3.up * h + way * lean);
                        c.Add(low); c.Add(low); c.Add(half); c.Add(half); c.Add(high); for (int e = 0; e < 5; e++) { n.Add(up); u.Add(new Vector2(bx, bz)); }
                        t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k + 1); t.Add(k + 2); t.Add(k + 3); t.Add(k + 2); t.Add(k + 4); t.Add(k + 3);
                    }
                }
                if (v.Count == 0) continue;
                Mesh Done(string name, List<Vector3> v1, List<Vector3> n1, List<Color> c1, List<Vector2> u1, List<int> t1) { var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.SetVertices(v1); mesh.SetNormals(n1); mesh.SetColors(c1); mesh.SetUVs(0, u1); mesh.SetTriangles(t1, 0); mesh.RecalculateBounds(); mesh.UploadMeshData(true); return mesh; }
                // The same meadow for a far eye: half of the blades, each a single wider triangle, so it covers the ground as before.
                var v2 = new List<Vector3>(); var n2 = new List<Vector3>(); var c2 = new List<Color>(); var u2 = new List<Vector2>(); var t2 = new List<int>();
                for (int b = 0; b + 4 < v.Count; b += 5) { if (b / 5 % 9 % 2 == 1) continue; var middle = (v[b] + v[b + 1]) / 2; int k = v2.Count; for (int e = 0; e < 2; e++) { v2.Add(middle + (v[b + e] - middle) * 2.7f); n2.Add(n[b]); c2.Add(Color.Lerp(c[b], c[b + 2], 0.35f)); u2.Add(u[b]); } v2.Add(v[b + 4]); n2.Add(n[b]); c2.Add(c[b + 4]); u2.Add(u[b]); t2.Add(k); t2.Add(k + 2); t2.Add(k + 1); }
                // From high above: every second of those blades, twice as wide.
                var v3 = new List<Vector3>(); var n3 = new List<Vector3>(); var c3 = new List<Color>(); var u3 = new List<Vector2>(); var t3 = new List<int>();
                for (int b = 0; b + 2 < v2.Count; b += 6) { var middle = (v2[b] + v2[b + 1]) / 2; int k = v3.Count; for (int e = 0; e < 3; e++) { v3.Add(e < 2 ? middle + (v2[b + e] - middle) * 1.9f : v2[b + 2]); n3.Add(n2[b]); c3.Add(c2[b + e]); u3.Add(u2[b]); } t3.Add(k); t3.Add(k + 2); t3.Add(k + 1); }
                var high1 = Shapes.Put("Трава с высоты", parent, Done("Трава с высоты", v3, n3, c3, u3, t3), Kind.Leaf).GetComponent<Renderer>(); high1.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var close1 = Shapes.Put("Трава", parent, Done("Трава", v, n, c, u, t), Kind.Leaf).GetComponent<Renderer>(); var far1 = Shapes.Put("Трава вдали", parent, Done("Трава вдали", v2, n2, c2, u2, t2), Kind.Leaf).GetComponent<Renderer>(); close1.shadowCastingMode = far1.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                meadow.Add(close1, far1, high1);
            }
        }

        public static void Grass(Sculpt s, Vector3 at, float size, int blades, bool dry)
        {
            for (int i = 0; i < blades * 2; i++)
            {
                float a = s.R(0, 6.283f), lean = s.R(0.08f, 0.38f), h = s.R(0.3f, 0.7f) * size;
                var root = at + new Vector3(s.R(-0.16f, 0.16f), -0.03f, s.R(-0.16f, 0.16f)) * size;
                s.Leaf(root, root + new Vector3(Mathf.Cos(a) * lean * size, h, Mathf.Sin(a) * lean * size), 0.034f * size, 0.008f, Vector3.up + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.3f,
                    dry ? "#8A7A40" : "#6B7336", dry ? s.Pick("#D0B66C", "#C2A75A") : s.Pick("#A3A14E", "#8E9446", "#B5AB58"), 0, 0.9f, 0.3f);
            }
        }
    }

    /// <summary>Near the eye the grass is drawn blade by blade, far away in its simple shape.</summary>
    public class Meadow : MonoBehaviour
    {
        readonly List<(Renderer near, Renderer far, Renderer high)> squares = new List<(Renderer, Renderer, Renderer)>(); Transform eye; const float Near = 21, High = 72;
        public void Add(Renderer near, Renderer far, Renderer high) { far.enabled = high.enabled = false; squares.Add((near, far, high)); }
        void Update()
        {
            if (!eye) { if (!Camera.main) return; eye = Camera.main.transform; }
            foreach (var (near, far, high) in squares) { float away = near.bounds.SqrDistance(eye.position); bool close = away < (near.enabled ? Near * Near * 1.1f : Near * Near); bool top = away > (high.enabled ? High * High * 0.9f : High * High); if (near.enabled != close || high.enabled != top) { near.enabled = close; high.enabled = top; far.enabled = !close && !top; } }
        }
    }
}
