using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>Firs with hanging branches, golden aspens, bushes and grass. A few shapes are shared by the whole forest.</summary>
    public static class Plants
    {
        static readonly Dictionary<string, Mesh> made = new Dictionary<string, Mesh>();

        static Mesh Once(string name, System.Func<Mesh> make)
        {
            if (!made.TryGetValue(name, out var m) || !m) made[name] = m = make();
            return m;
        }

        public static Transform Fir(Transform parent, Vector3 at, float size, int look)
        {
            var g = Shapes.Group("Ель", parent, at, look * 67); g.localScale = Vector3.one * size;
            look %= 4;
            Shapes.Put("Ствол", g, Once("firTrunk", () => new Sculpt(Kind.Bark).Round(Matrix4x4.identity, "#6B4A33", 9, new Vector2(0.42f, -0.3f), new Vector2(0.27f, 0.35f), new Vector2(0.2f, 2.5f), new Vector2(0.04f, 6.6f)).ToMesh("Ствол")), Kind.Bark);
            Shapes.Put("Ветки", g, Once("fir" + look, () =>
            {
                var s = new Sculpt(Kind.Leaf, 10 + look);
                const int tiers = 13;
                for (int k = 0; k < tiers; k++)
                {
                    float q = k / (float)(tiers - 1), y = Mathf.Lerp(1.15f, 6.5f, Mathf.Pow(q, 0.92f)), reach = Mathf.Lerp(2.15f, 0.22f, Mathf.Pow(q, 0.85f)); int n = 12 - k / 2;
                    float turn = s.R(0, 6);
                    for (int i = 0; i < n; i++)
                    {
                        float a = turn + i * 2 * Mathf.PI / n + s.R(-0.15f, 0.15f), len = reach * s.R(0.78f, 1.1f);
                        var outward = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var side = new Vector3(-outward.z, 0, outward.x);
                        var root = Vector3.up * (y + s.R(0, 0.12f)); var tip = root + outward * len + Vector3.down * len * s.R(0.42f, 0.62f);
                        var soft = outward + Vector3.up * 0.75f;
                        string dark = s.Pick("#24402F", "#2B4630"), light = s.Pick("#55744A", "#658049", "#4A6A45");
                        s.Leaf(root, tip, len * 0.1f, len * 0.04f, soft, dark, light, 0.05f, 0.35f);
                        // Many thin side twigs make the feathery paw.
                        for (int f = 0; f < 14; f++)
                            foreach (int d in new[] { -1, 1 })
                            {
                                var from = Vector3.Lerp(root, tip, 0.1f + f * 0.063f); float w = Mathf.Sin((f + 3f) / 16.5f * Mathf.PI);
                                s.Needle(from, from + (outward * s.R(0.75f, 1.05f) + side * (d * s.R(0.85f, 1.1f))) * (len * 0.33f * w) + Vector3.down * (len * s.R(0.1f, 0.24f)), len * 0.045f, soft + side * (d * 0.35f), dark, light, 0.1f, 0.4f);
                            }
                    }
                }
                s.Leaf(Vector3.up * 6.3f, Vector3.up * 7.2f + Vector3.right * 0.01f, 0.22f, 0, Vector3.up, "#4B6B3C", "#7D9A52", 0.2f, 0.4f, 0.2f);
                return s.ToMesh("Ветки");
            }), Kind.Leaf);
            return g;
        }

        static void Crown(Sculpt s, Vector3 at, float radius, int leaves, float size, float sway, string[] dark, string[] light)
        {
            for (int i = 0; i < leaves; i++)
            {
                float z = s.R(-0.75f, 1), a = s.R(0, 6.283f), k = Mathf.Sqrt(1 - z * z);
                var dir = new Vector3(k * Mathf.Cos(a), z * 0.85f, k * Mathf.Sin(a)); var p = at + dir * radius * s.R(0.6f, 1.05f);
                var way = Vector3.Cross(dir, new Vector3(s.R(-1, 1), s.R(-1, 1), s.R(-1, 1))).normalized * size + dir * size * 0.35f + Vector3.down * size * 0.25f;
                bool low = z < s.R(-0.4f, 0.35f);
                s.Leaf(p - way / 2, p + way / 2, size * 0.8f, size * 0.12f, dir + Vector3.up * 0.4f, s.Pick(low ? dark : light), s.Pick(low ? dark : light), sway, sway, 0.5f);
            }
        }

        public static Transform Aspen(Transform parent, Vector3 at, float size, int look)
        {
            var g = Shapes.Group("Осина", parent, at, look * 83); g.localScale = Vector3.one * size;
            look %= 3;
            Shapes.Put("Ствол", g, Once("aspenTrunk", () =>
            {
                var s = new Sculpt(Kind.Bark, 7);
                Vector3 Bend(Vector3 p) => p + new Vector3(Mathf.Sin(p.y * 0.7f) * 0.12f, 0, Mathf.Sin(p.y * 0.5f + 1) * 0.1f);
                s.Round(Matrix4x4.identity, "#D9D2C0", 9, 1, false, Bend, 0, 360, new Vector2(0.3f, -0.3f), new Vector2(0.17f, 0.3f), new Vector2(0.15f, 1.5f), new Vector2(0.13f, 3), new Vector2(0.03f, 5.6f));
                for (int i = 0; i < 16; i++)
                {
                    float y = s.R(0.2f, 3.6f), a = s.R(0, 360); var c = Bend(new Vector3(0, y, 0)); float r = Mathf.Lerp(0.165f, 0.12f, y / 4);
                    s.Box(Matrix4x4.TRS(c, Quaternion.Euler(0, a, 0), Vector3.one) * Sculpt.At(0, 0, r - 0.02f), new Vector3(s.R(0.08f, 0.2f), s.R(0.03f, 0.08f), 0.05f), "#4A4038", 0.01f, 0);
                }
                return s.ToMesh("Ствол осины");
            }), Kind.Bark);
            Shapes.Put("Листья", g, Once("aspen" + look, () =>
            {
                var s = new Sculpt(Kind.Leaf, 40 + look);
                var dark = new[] { "#B07A26", "#A8741F", "#B98A2E" }; var light = new[] { "#E3B23E", "#EDC352", "#D9A233" };
                Crown(s, new Vector3(0.1f, 5.4f, 0), 0.85f, 380, 0.19f, 0.5f, dark, light);
                for (int i = 0; i < 9; i++) { float a = i * 2.4f + s.R(-0.3f, 0.3f); Crown(s, new Vector3(Mathf.Cos(a) * s.R(0.4f, 0.95f), s.R(2.9f, 5.2f), Mathf.Sin(a) * s.R(0.4f, 0.95f)), s.R(0.6f, 0.9f), 230, 0.18f, 0.5f, dark, light); }
                return s.ToMesh("Листья");
            }), Kind.Leaf);
            return g;
        }

        static void Limb(Sculpt s, Vector3 from, Vector3 to, float thick, float thin, string hex, int sides = 7) =>
            s.Round(Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, to - from), Vector3.one), hex, sides, new Vector2(thick, 0), new Vector2((thick + thin) * 0.52f, (to - from).magnitude * 0.5f), new Vector2(thin, (to - from).magnitude));

        /// <summary>One tree made of limbs and a crown, turned and shared like the others.</summary>
        static Transform Tree(string name, Transform parent, Vector3 at, float size, int look, int kinds, System.Action<Sculpt, Sculpt> make)
        {
            var g = Shapes.Group(name, parent, at, look * 71); g.localScale = Vector3.one * size; string id = name + look % kinds; int seed = 90 + look % kinds;
            if (!made.TryGetValue(id, out var bark) || !bark)
            {
                var wood = new Sculpt(Kind.Bark, seed); var leaves = new Sculpt(Kind.Leaf, seed + 50); make(wood, leaves);
                made[id] = wood.ToMesh("Ствол"); made[id + "+"] = leaves.ToMesh("Крона");
            }
            Shapes.Put("Ствол", g, made[id], Kind.Bark); if (made[id + "+"].vertexCount > 0) Shapes.Put("Крона", g, made[id + "+"], Kind.Leaf);
            return g;
        }

        /// <summary>A tuft of long needles looking out to all sides.</summary>
        static void Tuft(Sculpt s, Vector3 at, float size, int needles, string dark, string light)
        {
            for (int i = 0; i < needles; i++)
            {
                float z = s.R(-0.5f, 1), a = s.R(0, 6.283f), k = Mathf.Sqrt(1 - z * z); var dir = new Vector3(k * Mathf.Cos(a), z, k * Mathf.Sin(a));
                s.Needle(at + dir * size * 0.1f, at + dir * size * s.R(0.7f, 1.1f), size * 0.11f, dir + Vector3.up * 0.6f, dark, light, 0.1f, 0.35f);
            }
        }

        /// <summary>A yellow pine: a tall red trunk, bare below, flat clouds of long needles above.</summary>
        public static Transform Pine(Transform parent, Vector3 at, float size, int look) => Tree("Сосна", parent, at, size, look, 3, (wood, leaf) =>
        {
            float bend = wood.R(-0.35f, 0.35f); Vector3 On(float y) => new Vector3(bend * y * y / 50, y, bend * Mathf.Sin(y * 0.5f) * 0.4f);
            wood.Round(Matrix4x4.identity, "#9A5B3A", 10, 1, false, p => p + new Vector3(bend * p.y * p.y / 50, 0, bend * Mathf.Sin(p.y * 0.5f) * 0.4f), 0, 360, new Vector2(0.48f, -0.3f), new Vector2(0.31f, 0.35f), new Vector2(0.27f, 2.4f), new Vector2(0.18f, 5.2f), new Vector2(0.05f, 8.4f));
            Limb(wood, On(1.9f), On(1.9f) + new Vector3(0.7f, 0.15f, 0.25f), 0.07f, 0.03f, "#7E6450", 5); Limb(wood, On(2.7f), On(2.7f) + new Vector3(-0.55f, 0.05f, 0.5f), 0.06f, 0.02f, "#7E6450", 5);
            for (int i = 0; i < 17; i++)
            {
                float q = i / 16f, y = Mathf.Lerp(3.5f, 8.1f, q), a = i * 2.4f + wood.R(-0.3f, 0.3f), len = Mathf.Lerp(2.1f, 0.5f, q * q) * wood.R(0.75f, 1.1f); var way = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var tip = On(y) + way * len + Vector3.up * len * 0.22f;
                Limb(wood, On(y), tip, 0.08f * (1.2f - q), 0.025f, "#8A5A40", 5);
                for (int t = 0; t < 11; t++) Tuft(leaf, Vector3.Lerp(On(y), tip, leaf.R(0.45f, 1.05f)) + new Vector3(leaf.R(-0.42f, 0.42f), leaf.R(-0.08f, 0.25f), leaf.R(-0.42f, 0.42f)), 0.34f, 20, leaf.Pick("#3B5230", "#435A32"), leaf.Pick("#7C8F4C", "#8B9A55", "#6E8548"));
            }
            for (int t = 0; t < 8; t++) Tuft(leaf, On(8.3f) + new Vector3(leaf.R(-0.25f, 0.25f), leaf.R(-0.2f, 0.35f), leaf.R(-0.25f, 0.25f)), 0.34f, 20, "#435A32", "#8B9A55");
        });

        /// <summary>A juniper: low, twisted, with several trunks and a dense grey-green crown.</summary>
        public static Transform Juniper(Transform parent, Vector3 at, float size, int look) => Tree("Можжевельник", parent, at, size, look, 3, (wood, leaf) =>
        {
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.57f + wood.R(-0.5f, 0.5f); var way = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var knee = way * 0.35f + Vector3.up * wood.R(0.55f, 0.9f); var top = way * wood.R(0.55f, 0.95f) + new Vector3(wood.R(-0.3f, 0.3f), wood.R(1.4f, 2.3f), wood.R(-0.3f, 0.3f));
                Limb(wood, way * 0.08f - Vector3.up * 0.2f, knee, 0.17f, 0.11f, "#8E7B69"); Limb(wood, knee, top, 0.11f, 0.05f, "#8E7B69");
                for (int k = 0; k < 2; k++) Crown(leaf, top + new Vector3(leaf.R(-0.35f, 0.35f), leaf.R(-0.3f, 0.45f), leaf.R(-0.35f, 0.35f)), leaf.R(0.6f, 0.85f), 420, 0.13f, 0.2f, new[] { "#3E5138", "#465A3C", "#39492F" }, new[] { "#7C8C60", "#8C9A6E", "#6D8058" });
            }
        });

        /// <summary>A cottonwood by the water: thick forked trunk, a wide light crown.</summary>
        public static Transform Cottonwood(Transform parent, Vector3 at, float size, int look) => Tree("Тополь", parent, at, size, look, 2, (wood, leaf) =>
        {
            wood.Round(Matrix4x4.identity, "#8B7B66", 11, new Vector2(0.62f, -0.3f), new Vector2(0.4f, 0.4f), new Vector2(0.34f, 2.1f), new Vector2(0.22f, 2.7f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.047f + wood.R(-0.3f, 0.3f); var way = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var from = Vector3.up * wood.R(1.9f, 2.5f); var fork = from + way * wood.R(0.8f, 1.2f) + Vector3.up * wood.R(1.2f, 1.9f); var top = fork + way * wood.R(0.3f, 1.1f) + Vector3.up * wood.R(0.9f, 1.8f);
                Limb(wood, from, fork, 0.2f, 0.11f, "#8B7B66"); Limb(wood, fork, top, 0.11f, 0.04f, "#8B7B66"); Limb(wood, fork, fork + new Vector3(way.z, 0.5f, -way.x) * 0.9f, 0.08f, 0.03f, "#8B7B66", 5);
                var dark = new[] { "#5B6E33", "#66763A", "#52632F" }; var light = new[] { "#A3AE52", "#B9B858", "#93A34C" };
                Crown(leaf, top, leaf.R(1, 1.3f), 420, 0.2f, 0.45f, dark, light); Crown(leaf, fork + way * 0.4f + Vector3.up * 0.3f, leaf.R(0.8f, 1.1f), 300, 0.2f, 0.45f, dark, light);
            }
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

        public static void Bush(Transform parent, Vector3 at, float size, int look)
        {
            look %= 9; bool sage = look % 3 == 0, gold = look % 3 == 1;
            var go = Shapes.Put("Куст", parent, Once("bush" + look, () =>
            {
                var s = new Sculpt(Kind.Leaf, 60 + look);
                if (sage) // dry sagebrush: many thin twigs
                    for (int i = 0; i < 90; i++)
                    {
                        float a = s.R(0, 6.283f), lean = s.R(0.1f, 1); var tip = new Vector3(Mathf.Cos(a) * lean * 0.62f, s.R(0.45f, 0.85f) * (1.15f - lean * 0.5f), Mathf.Sin(a) * lean * 0.62f);
                        s.Leaf(tip * s.R(0.05f, 0.5f), tip, 0.09f, 0.01f, tip + Vector3.up * 0.5f, "#6F6448", s.Pick("#A2A07A", "#B0A985", "#8F936B"), 0, 0.2f);
                    }
                else if (gold) // rabbitbrush: green twigs under yellow caps
                    for (int i = 0; i < 70; i++)
                    {
                        float a = s.R(0, 6.283f), lean = Mathf.Sqrt(s.R(0, 1)); var tip = new Vector3(Mathf.Cos(a) * lean * 0.6f, s.R(0.5f, 0.72f) * (1.2f - lean * 0.45f), Mathf.Sin(a) * lean * 0.6f);
                        s.Leaf(tip * 0.12f, tip, 0.06f, 0.01f, tip + Vector3.up * 0.5f, "#5E6B3C", "#93A05E", 0, 0.2f);
                        for (int f = 0; f < 5; f++) { var way = new Vector3(s.R(-1, 1), s.R(0.4f, 1), s.R(-1, 1)).normalized * 0.075f; s.Leaf(tip, tip + way, 0.05f, 0.005f, Vector3.up + way, "#B98522", s.Pick("#E8BE3C", "#F0CC52", "#D9A82E"), 0.2f, 0.25f); }
                    }
                else for (int i = 0; i < 4; i++) Crown(s, new Vector3(s.R(-0.35f, 0.35f), s.R(0.2f, 0.4f), s.R(-0.35f, 0.35f)), 0.42f, 80, 0.2f, 0.15f, new[] { "#566233", "#4C5A30" }, new[] { "#8A9148", "#9BA052", "#7B8440" });
                return s.ToMesh("Куст");
            }), Kind.Leaf);
            go.transform.localPosition = at; go.transform.localScale = Vector3.one * size; go.transform.localRotation = Quaternion.Euler(0, look * 50 + at.x * 40, 0);
        }

        /// <summary>Thin short blades all over the green places. They are cut into squares, so only what is seen is drawn.</summary>
        public static void Lawn(Transform parent, System.Func<float, float, bool> clear)
        {
            const float size = 12, west = -48, south = -40; const int wide = 8, deep = 8;
            var rnd = new System.Random(77); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            Color L(string hex) => Shapes.Hex(hex).linear;
            Color[] foot = { L("#5F6632"), L("#7C6E3C") }, top = { L("#8F9A4A"), L("#A6A552"), L("#7F8F45") }, straw = { L("#CDB36C"), L("#BFA257") };
            for (int q = 0; q < wide * deep; q++)
            {
                float x0 = west + q % wide * size, z0 = south + q / wide * size; bool near = x0 > -30 && x0 < 28 && z0 > -28 && z0 < 28;
                var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>();
                for (int i = 0; i < (near ? 2300 : 900); i++)
                {
                    float x = R(x0, x0 + size), z = R(z0, z0 + size), thick = Land.Grass(x, z);
                    if (thick < R(0.3f, 0.66f) || !clear(x, z)) continue;
                    bool dry = thick < R(0.4f, 0.75f); float tall = Mathf.Lerp(0.13f, 0.34f, Mathf.InverseLerp(0.35f, 0.9f, thick));
                    for (int b = 0; b < 9; b++)
                    {
                        float a = R(0, 6.283f), h = tall * R(0.6f, 1.35f), lean = h * R(0.15f, 0.75f), bx = x + R(-0.13f, 0.13f), bz = z + R(-0.13f, 0.13f), w = R(0.005f, 0.0095f);
                        var root = new Vector3(bx, Land.Height(x, z) - 0.02f, bz); var way = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var side = new Vector3(-way.z, 0, way.x) * w;
                        var mid = root + Vector3.up * h * 0.55f + way * lean * 0.3f; int k = v.Count; var up = (Vector3.up * 1.6f + way).normalized; float tone = R(0.8f, 1.15f);
                        Color low = foot[dry ? 1 : 0] * tone, high = (dry ? straw[rnd.Next(2)] : top[rnd.Next(3)]) * tone; low.a = 0; var half = Color.Lerp(low, high, 0.6f); half.a = 0.2f; high.a = 0.6f;
                        v.Add(root - side); v.Add(root + side); v.Add(mid - side * 0.8f); v.Add(mid + side * 0.8f); v.Add(root + Vector3.up * h + way * lean);
                        c.Add(low); c.Add(low); c.Add(half); c.Add(half); c.Add(high); for (int e = 0; e < 5; e++) { n.Add(up); u.Add(new Vector2(bx, bz)); }
                        t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k + 1); t.Add(k + 2); t.Add(k + 3); t.Add(k + 2); t.Add(k + 4); t.Add(k + 3);
                    }
                }
                if (v.Count == 0) continue;
                var mesh = new Mesh { name = "Трава", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); mesh.UploadMeshData(true);
                Shapes.Put("Трава", parent, mesh, Kind.Leaf).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
}
