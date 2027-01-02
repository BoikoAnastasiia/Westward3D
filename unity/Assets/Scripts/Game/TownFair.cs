using UnityEngine;

namespace Westward
{
    /// <summary>The graveyard on the left edge of the town, the circus on the right one, flower beds and boards FOR SALE.</summary>
    public partial class Town
    {
        static readonly Sprig[] garden = { Sprig.Poppy, Sprig.Lupine, Sprig.Yarrow, Sprig.Paintbrush, Sprig.Clarkia };

        /// <summary>A bed of flowers before the house on both sides of the steps, with stones along the edge.</summary>
        static void Bed(Sculpt bloom, Transform g, float w, float z, int number, float much)
        {
            var soil = new Sculpt(Kind.Gravel, 700 + number); var stone = new Sculpt(Kind.Rubble, 701 + number); float from = 1.15f, to = w / 2 - 0.15f, wide = to - from, mid = (from + to) / 2;
            foreach (int s in new[] { -1, 1 })
            {
                if (s > 0 && number % 3 == 0) continue; // not everywhere on both sides
                soil.Net(Matrix4x4.Translate(new Vector3(s * mid, 0, z)), "#4E3424", 6, 18, true, (r, k) => { float a = k / 18f * 2 * Mathf.PI, u = 1 - r / 6f; return new Vector3(Mathf.Sin(a) * wide / 2 * u, -0.03f + 0.11f * (1 - u * u), Mathf.Cos(a) * 0.36f * u); });
                for (int i = 0; i < 15; i++) { float a = i / 15f * 2 * Mathf.PI; stone.Rock(Matrix4x4.Translate(new Vector3(s * mid + Mathf.Sin(a) * (wide / 2 + 0.04f), 0.03f, z + Mathf.Cos(a) * 0.42f)) * Matrix4x4.Rotate(Quaternion.Euler(0, stone.R(0, 360), 0)), new Vector3(stone.R(0.14f, 0.24f), 0.13f, 0.16f), stone.Pick("#A79C8E", "#8F857A", "#BBAF9E")); }
                int many = Mathf.RoundToInt(wide * 11 * much); for (int i = 0; i < many; i++) { float a = bloom.R(0, 6.28f), u = Mathf.Sqrt(bloom.R(0, 0.85f)); Plants.Flower(bloom, garden[(number + (i % 5 == 0 ? 2 : i % 2)) % 5], new Vector3(s * mid + Mathf.Sin(a) * wide / 2 * u, 0.05f, z + Mathf.Cos(a) * 0.32f * u), bloom.R(0.3f, 0.52f)); }
            }
            soil.Put("Земля клумбы", g); stone.Put("Камни клумбы", g);
        }

        /// <summary>Nobody lives here: a board on two stakes, ask the lawyer.</summary>
        static void ForSale(Transform g, Vector3 at, int number)
        {
            var wood = new Sculpt(Kind.Fresh, 720 + number); float wide = 1.75f, high = wide * High("forsale"), lean = number % 2 == 0 ? 3 : -4; var b = Shapes.Group("Продаётся", g, at, number % 2 == 0 ? 8 : -7); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * 0.62f, 0.85f, 0.05f, 0, 0, lean * 0.6f), new Vector3(0.09f, 1.9f, 0.08f), "#A07F58", 0, -1, Vector3.up);
            wood.Box(Sculpt.At(0, 1.3f, 0, 0, 0, lean), new Vector3(wide + 0.06f, high + 0.06f, 0.05f), "#A07F58", 0, -1, Vector3.right); wood.Put("Столбики", b); Painted("forsale", b, new Vector3(0, 1.3f, -0.031f), wide).transform.localRotation = Quaternion.Euler(0, 0, lean);
        }

        /// <summary>No two graves are alike: crosses of wood and iron, stones that stand, lean or have sunk, a rich one behind its own fence, and one that is new.</summary>
        void Graves()
        {
            var h = Near("graves"); var g = Shapes.Group("Кладбище", transform, h.At); Plot1(h.At, h.wide, -h.deep / 2, h.deep / 2); var wood = new Sculpt(Kind.Old, 731); var grey = new Sculpt(Kind.Shabby, 732); var stone = new Sculpt(Kind.Marble, 733); var pale = new Sculpt(Kind.Marble, 734); var iron = new Sculpt(Kind.Iron, 735); var soil = new Sculpt(Kind.Gravel, 736); var bloom = new Sculpt(Kind.Sprig, 737); var rubble = new Sculpt(Kind.Rubble, 738); var leaf = new Sculpt(Kind.Leaf, 739);
            float Y(float x, float z) => High(h.x + x, h.z + z) - h.At.y; float R(float a, float b) => wood.R(a, b);
            void Mound(Matrix4x4 m, string hex, float tall) => soil.Net(m, hex, 8, 22, true, (r, k) => { float a = k / 22f * 2 * Mathf.PI, u = 1 - r / 8f; return new Vector3(Mathf.Sin(a) * 0.5f * u, -0.05f + tall * Mathf.Pow(1 - u * u, 0.7f) * (0.85f + 0.3f * Mathf.PerlinNoise(a * 1.3f + tall * 40, u * 4)), -1.15f + Mathf.Cos(a) * 1.02f * u); });
            void Slab(Sculpt s, Matrix4x4 m, float wide, float tall, float thick, string hex, int top)
            {
                // top: 0 round, 1 flat, 2 pointed, 3 broken
                s.Box(m * Sculpt.At(0, tall / 2 - 0.1f, 0), new Vector3(wide, tall + 0.2f, thick), hex, 0, 0.025f); if (top == 0) s.Round(m * Sculpt.At(0, tall - 0.02f, -thick / 2, 90), hex, 22, new Vector2(0, 0), new Vector2(wide / 2 - 0.02f, 0), new Vector2(wide / 2, 0.02f), new Vector2(wide / 2, thick - 0.02f), new Vector2(wide / 2 - 0.02f, thick), new Vector2(0, thick)); if (top == 2) s.Box(m * Sculpt.At(0, tall, 0, 0, 0, 45), new Vector3(wide * 0.69f, wide * 0.69f, thick * 0.96f), hex, 0, 0.02f); if (top == 3) s.Rock(m * Sculpt.At(0.07f, tall, 0), new Vector3(wide * 0.7f, 0.2f, thick), hex);
                for (int i = 0; i < 4; i++) s.Box(m * Sculpt.At(s.R(-0.02f, 0.02f), tall * (0.82f - i * 0.14f), -thick / 2 - 0.001f), new Vector3(wide * (i == 0 ? 0.62f : s.R(0.34f, 0.56f)), 0.032f, 0.006f), "#5E574E", 0, 0);
            }
            void Cross(Sculpt s, Matrix4x4 m, float tall, float thick, string hex) { s.Box(m * Sculpt.At(0, tall / 2 - 0.1f, 0), new Vector3(thick, tall + 0.2f, thick * 0.7f), hex, 0.004f, -1, Vector3.up); s.Box(m * Sculpt.At(0, tall * 0.7f, -thick * 0.1f), new Vector3(tall * 0.58f, thick, thick * 0.66f), hex, 0.004f, -1, Vector3.right); }
            void Bunch(Vector3 at, int kind, int many) { for (int i = 0; i < many; i++) Plants.Flower(bloom, garden[kind % 5], at + new Vector3(bloom.R(-0.16f, 0.16f), 0, bloom.R(-0.13f, 0.13f)), bloom.R(0.2f, 0.32f)); }
            // x, z, turn, lean forward, lean aside, what it is. The rows are not straight.
            var all = new (float x, float z, float turn, float fore, float side, int what)[] {
                (-5, -3.9f, 4, 2, 1, 0), (-3.2f, -3.6f, -6, -9, 7, 1), (-1.5f, -4.1f, 3, 1, -2, 2), (1.9f, -3.8f, -3, 0, 0, 9), (3.9f, -4, 5, 4, -11, 3), (5.3f, -3.6f, -8, 1, 3, 4),
                (-5.1f, -0.4f, -5, 3, 4, 5), (-3.1f, -0.1f, 7, 0, -4, 6), (2.1f, -0.2f, 2, -14, -6, 7), (4.5f, 0.2f, -2, 0, 0, 8), (-1.6f, 0.2f, -2, 2, 9, 0),
                (-5.3f, 3.4f, 6, 6, -5, 2), (-3.5f, 3.7f, -4, 0, 1, 1), (-1.7f, 3.3f, 2, -3, -16, 10), (1.6f, 3.6f, 8, 1, 2, 5), (3.3f, 3.3f, -6, 11, 4, 0), (5.2f, 3.8f, 3, 0, -3, 11) };
            foreach (var (x, z, turn, fore, side, what) in all)
            {
                var ground = Matrix4x4.TRS(new Vector3(x, Y(x, z), z), Quaternion.Euler(0, turn, 0), Vector3.one); var m = ground * Matrix4x4.Rotate(Quaternion.Euler(fore, 0, side)); string tone = stone.Pick("#A79C8E", "#8F887C", "#BDB3A1", "#857F74"); if (what != 9 && what != 7) Mound(ground, soil.Pick("#7A6248", "#6E583F", "#806A4C"), R(0.1f, 0.2f));
                switch (what)
                {
                    case 0: Slab(stone, m, 0.62f, R(0.62f, 0.85f), 0.13f, tone, 0); break;
                    case 1: Cross(grey, m, R(0.95f, 1.2f), 0.1f, "#857B6D"); break;
                    case 2: Slab(stone, m, 0.55f, R(0.75f, 0.95f), 0.12f, tone, 2); break;
                    case 3: Slab(stone, m, 0.7f, 0.5f, 0.14f, tone, 3); stone.Box(ground * Sculpt.At(0.28f, 0.16f, -0.55f, 78, 20, 4), new Vector3(0.5f, 0.36f, 0.12f), tone, 0, 0.03f); break; // the upper half fell on the grass
                    case 4: wood.Box(m * Sculpt.At(0, 0.42f, 0), new Vector3(0.42f, 0.95f, 0.05f), "#8B7B66", 0.01f, -1, Vector3.up); wood.Round(m * Sculpt.At(0, 0.89f, -0.025f, 90), "#8B7B66", 16, new Vector2(0, 0), new Vector2(0.21f, 0), new Vector2(0.21f, 0.05f), new Vector2(0, 0.05f)); break;
                    case 5: Cross(wood, m, R(1, 1.3f), 0.11f, "#9A8A72"); for (int i = 0; i < 9; i++) rubble.Rock(ground * Sculpt.At(rubble.R(-0.4f, 0.4f), 0.1f, rubble.R(-1.9f, -0.3f), 0, rubble.R(0, 360)), new Vector3(0.24f, 0.17f, 0.2f), rubble.Pick("#A79C8E", "#8F857A", "#9A8F82")); break;
                    case 6: { Slab(stone, m, 0.6f, 0.3f, 0.3f, tone, 1); Cross(stone, m * Sculpt.At(0, 0.3f, 0), 0.95f, 0.15f, tone); stone.Round(m * Sculpt.At(0, 0.3f + 0.665f, -0.05f, 90), tone, 24, 1, true, null, 0, 360, new Vector2(0.17f, 0), new Vector2(0.25f, 0), new Vector2(0.25f, 0.08f), new Vector2(0.17f, 0.08f), new Vector2(0.17f, 0)); break; }
                    case 7: Slab(stone, ground * Sculpt.At(0, 0.06f, -0.4f, -84, 5, 0), 0.62f, 0.8f, 0.13f, tone, 0); break; // fell on its back long ago
                    case 8:
                        // The rich one: an obelisk inside a low iron fence.
                        pale.Box(ground * Sculpt.At(0, 0.14f, 0), new Vector3(0.95f, 0.3f, 0.95f), "#CFC6B4", 0, 0.02f); pale.Box(ground * Sculpt.At(0, 0.42f, 0), new Vector3(0.66f, 0.3f, 0.66f), "#D8CFBD", 0, 0.02f); pale.Round(ground * Sculpt.At(0, 0.56f, 0, 0, 45), "#DDD4C2", 4, 1, true, null, 0, 360, new Vector2(0.33f, 0), new Vector2(0.21f, 1.5f), new Vector2(0, 1.72f));
                        for (int i = 0; i < 4; i++) { var side1 = ground * Sculpt.At(0, 0, -0.75f) * Matrix4x4.Rotate(Quaternion.Euler(0, i * 90, 0)); float half = i % 2 == 0 ? 0.95f : 1.45f, off = i % 2 == 0 ? 1.45f : 0.95f; foreach (float y in new[] { 0.16f, 0.52f }) iron.Box(side1 * Sculpt.At(0, y, -off), new Vector3(half * 2, 0.025f, 0.02f), "#2F2B29", 0, 0); int n = Mathf.RoundToInt(half * 2 / 0.16f); for (int k = 0; k <= n; k++) { iron.Box(side1 * Sculpt.At(-half + k * half * 2 / n, 0.33f, -off), new Vector3(0.018f, 0.66f, 0.018f), "#2F2B29", 0, 0); iron.Box(side1 * Sculpt.At(-half + k * half * 2 / n, 0.69f, -off, 0, 0, 45), new Vector3(0.035f, 0.035f, 0.016f), "#2F2B29", 0, 0); } }
                        Bunch(ground.MultiplyPoint3x4(new Vector3(0.1f, 0.12f, -0.9f)), 0, 5); break;
                    case 9:
                        // Dug this week: dark earth, a new cross, flowers, the spade still stands there.
                        Mound(ground, "#4A3020", 0.42f); for (int i = 0; i < 22; i++) soil.Rock(ground * Sculpt.At(soil.R(-0.75f, 0.75f), 0.05f, soil.R(-2.3f, -0.1f), 0, soil.R(0, 360)), Vector3.one * soil.R(0.07f, 0.17f), soil.Pick("#4A3020", "#5A3C28", "#3E281A")); { var fresh = new Sculpt(Kind.Fresh, 741); Cross(fresh, m, 1.25f, 0.11f, "#C79E68"); fresh.Post(ground * Sculpt.At(0.72f, 0.75f, -1.5f, 9, 0, -12), 0.02f, 1.1f, "#B58A56"); fresh.Put("Новый крест", g); } iron.Box(ground * Sculpt.At(0.61f, 0.17f, -1.42f, 9, 0, -12), new Vector3(0.24f, 0.32f, 0.02f), "#5A5550", 0, 0.01f); Bunch(ground.MultiplyPoint3x4(new Vector3(0, 0.33f, -0.75f)), 1, 8); Bunch(ground.MultiplyPoint3x4(new Vector3(0.1f, 0.3f, -1.5f)), 4, 6); break;
                    case 10: Cross(grey, m, 1.05f, 0.09f, "#7A6E60"); break;
                    case 11: Cross(iron, m, 1.15f, 0.06f, "#3A3430"); foreach (int s in new[] { -1, 1 }) iron.Round(m * Sculpt.At(s * 0.33f, 0.805f, -0.02f, 90), "#3A3430", 12, new Vector2(0, 0), new Vector2(0.055f, 0), new Vector2(0.055f, 0.04f), new Vector2(0, 0.04f)); Bunch(ground.MultiplyPoint3x4(new Vector3(-0.1f, 0.1f, -0.4f)), 3, 4); break;
                }
                if (what is 0 or 3 or 7 or 10) for (int i = 0; i < 5; i++) Plants.Grass(leaf, ground.MultiplyPoint3x4(new Vector3(leaf.R(-0.5f, 0.5f), 0, leaf.R(-1.6f, 0.2f))), leaf.R(0.7f, 1.2f), 5, i % 2 == 0);
                var spot = h.At + new Vector3(x, 0, z); paths.ShutBox(spot + Vector3.back * 0.9f, 0.5f, 1.1f);
            }
            // A low picket fence, here and there a picket is gone. The gate under an arch looks to the road.
            float e = h.wide / 2, d = h.deep / 2; var corner = new[] { new Vector3(-0.95f, 0, -d), new Vector3(-e, 0, -d), new Vector3(-e, 0, d), new Vector3(e, 0, d), new Vector3(e, 0, -d), new Vector3(0.95f, 0, -d) };
            for (int c = 0; c < 5; c++)
            {
                Vector3 a = corner[c], b = corner[c + 1]; float long1 = (b - a).magnitude; int posts = Mathf.Max(1, Mathf.RoundToInt(long1 / 2.1f)), many = Mathf.RoundToInt(long1 / 0.19f); var turn = Quaternion.LookRotation(b - a); Vector3 P(float u) { var p = Vector3.Lerp(a, b, u); p.y = Y(p.x, p.z); return p; }
                for (int i = 0; i < posts; i++) { Vector3 p = P(i / (float)posts), q = P((i + 1f) / posts); wood.Box(Matrix4x4.TRS(p + Vector3.up * 0.5f, turn * Quaternion.Euler(R(-4, 4), 0, R(-3, 3)), Vector3.one), new Vector3(0.11f, 1.1f, 0.11f), "#B5AA98", 0.005f, -1, Vector3.up); foreach (float y in new[] { 0.3f, 0.72f }) wood.Box(Matrix4x4.TRS((p + q) / 2 + Vector3.up * y, Quaternion.LookRotation(q - p), Vector3.one), new Vector3(0.04f, 0.07f, (q - p).magnitude), "#A79C8A", 0.004f, -1, Vector3.forward); }
                for (int i = 0; i <= many; i++) { if (R(0, 1) < 0.08f) continue; wood.Box(Matrix4x4.TRS(P(i / (float)many) + Vector3.up * (0.5f + R(-0.02f, 0.02f)), turn * Quaternion.Euler(R(-3, 3), 0, 0), Vector3.one) * Matrix4x4.Translate(new Vector3(c == 2 ? 0.045f : 0.045f, 0, 0)), new Vector3(0.022f, 0.92f, 0.085f), wood.Pick("#CFC6B4", "#BDB3A1", "#D8CFBD", "#A79C8A"), 0.004f, -1, Vector3.up); }
                paths.Shut(p => { var q = p - h.At; q.y = 0; var near1 = a + Vector3.Project(Vector3.ClampMagnitude(q - a, 99), b - a); float t = Vector3.Dot(q - a, b - a) / (long1 * long1); return t < 0 || t > 1 ? 9 : (q - near1).magnitude; }, 0.35f);
            }
            foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * 0.95f, 1.25f, -d), new Vector3(0.17f, 2.6f, 0.17f), "#8B7B66", 0.005f, -1, Vector3.up); wood.Box(Sculpt.At(0, 2.5f, -d), new Vector3(2.5f, 0.17f, 0.15f), "#8B7B66", 0.005f, -1, Vector3.right); Cross(wood, Sculpt.At(0, 2.62f, -d), 0.62f, 0.08f, "#8B7B66"); wood.Box(Sculpt.At(-0.62f, 0.5f, -d - 0.45f, 0, 62), new Vector3(1.05f, 0.9f, 0.04f), "#BDB3A1", 0.004f);
            wood.Put("Ограда кладбища", g); grey.Put("Старые кресты", g); stone.Put("Надгробия", g); pale.Put("Обелиск", g); iron.Put("Железо", g); soil.Put("Могилы", g); bloom.Put("Цветы на могилах", g); rubble.Put("Камни", g); leaf.Put("Трава", g);
            Plants.Juniper(transform, On(h.x - 0.2f, h.z + 5), 0.8f, 77);
        }

        /// <summary>A small show came by rail and has put up its tent on the empty ground. A clown calls the people in.</summary>
        void Circus()
        {
            var h = Near("circus"); var g = Shapes.Group("Цирк", transform, h.At + new Vector3(0.6f, 0, 0.8f)); Plot1(h.At, h.wide, -h.deep / 2, h.deep / 2); var sail = new Sculpt(Kind.Canvas, 751); var wood = new Sculpt(Kind.Wood, 752); var paint = new Sculpt(Kind.Painted, 753); var rope = new Sculpt(Kind.Wood, 754); var iron = new Sculpt(Kind.Iron, 755); var flag = new Sculpt(Kind.Leaf, 756); const string red = "#A33A2E", cream = "#E9DCBC", blue = "#3E5F7C", gold = "#D0A046";
            const int panels = 20; const float radius = 4.7f, wall = 2.3f, top = 6.3f; const int door = 0; // panel 0 looks to the camera
            // Every strip of cloth is its own, so the edge between two colours is sharp. The roof sags between the pole and the wall.
            Color Used(Vector3 p, Color c) { float big = Mathf.PerlinNoise(p.x * 0.5f + 20, p.z * 0.5f + p.y * 0.4f + 9), low = Mathf.Clamp01(1 - p.y / 0.7f); var t = Sculpt.Tone(c, 0.8f + 0.32f * big); t = Color.Lerp(t, Shapes.Hex("#8A6A4A").linear, low * 0.55f); t.a = 0; return t; }
            for (int i = 0; i < panels; i++)
            {
                string hex = i % 2 == 0 ? red : cream; float a0 = (i - 0.5f) / panels * 2 * Mathf.PI, a1 = (i + 0.5f) / panels * 2 * Mathf.PI; Vector3 Dir(float u) { float a = Mathf.Lerp(a1, a0, u); return new Vector3(Mathf.Sin(a), 0, -Mathf.Cos(a)); }
                sail.Net(Matrix4x4.identity, hex, 12, 4, false, (r, k) => { float u = r / 12f, q = k / 4f, away = Mathf.Lerp(radius + 0.35f, 0.16f, u), sag = 0.42f * Mathf.Sin(u * Mathf.PI) + 0.07f * Mathf.Sin(q * Mathf.PI) * (1 - u); var p = Dir(q) * away; p.y = Mathf.Lerp(wall, top, Mathf.Pow(u, 1.12f)) - sag; return p; }, Used);
                // The scalloped edge.
                sail.Net(Matrix4x4.identity, i % 2 == 0 ? cream : red, 3, 8, false, (r, k) => { float q = k / 8f; var p = Dir(q) * (radius + 0.37f); p.y = wall + 0.02f - (1 - r / 3f) * (0.2f + 0.2f * Mathf.Sin(q * Mathf.PI)); return p; }, Used);
                if (i == door) continue; sail.Net(Matrix4x4.identity, hex, 8, 5, false, (r, k) => { float u = r / 8f, q = k / 5f; var p = Dir(q) * (radius + 0.12f * (1 - u) + 0.05f * Mathf.Sin(q * Mathf.PI * 2 + i)); p.y = Mathf.Lerp(0.02f, wall, u); return p; }, Used);
            }
            // The way in: the strips are tied aside, behind them it is dark.
            var dark = new Sculpt(Kind.Plain, 757); dark.Box(Sculpt.At(0, 1.15f, -radius + 0.55f), new Vector3(1.9f, 2.3f, 0.04f), "#1E1412", 0, 0); foreach (int s in new[] { -1, 1 }) sail.Net(Matrix4x4.identity, s < 0 ? red : cream, 10, 6, false, (r, k) => { float u = r / 10f, q = (s > 0 ? k : 6 - k) / 6f, pinch = Mathf.Lerp(0.16f, 0.62f, Mathf.Abs(u - 0.42f) * 1.5f); return new Vector3(s * (0.78f - q * pinch), Mathf.Lerp(0.05f, wall, u), -radius - 0.06f - 0.05f * Mathf.Sin(q * 9)); }, Used);
            wood.Post(Sculpt.At(0, top / 2 + 0.3f, 0), 0.09f, top + 0.9f, "#8A6A48"); flag.Net(Matrix4x4.identity, red, 4, 10, false, (r, k) => new Vector3(k * 0.11f, top + 0.72f - r * 0.09f * (1 - k / 11f) - k * 0.016f, 0), (p, c) => { c.a = Mathf.Clamp01(p.x / 1.1f) * 0.5f; return c; });
            for (int i = 0; i < panels; i += 2) { float a = i / (float)panels * 2 * Mathf.PI + 0.157f; var d = new Vector3(Mathf.Sin(a), 0, -Mathf.Cos(a)); Vector3 from = d * (radius + 0.3f) + Vector3.up * wall, to = d * (radius + 1.75f) + Vector3.up * 0.06f; rope.Box(Matrix4x4.TRS((from + to) / 2, Quaternion.LookRotation(to - from), Vector3.one), new Vector3(0.022f, 0.022f, (to - from).magnitude), "#BBA67C", 0, 0); wood.Post(Matrix4x4.TRS(to + Vector3.up * 0.06f, Quaternion.LookRotation(d) * Quaternion.Euler(-24, 0, 0), Vector3.one), 0.035f, 0.4f, "#7A5A3C"); }
            // The name over the door and small flags from the top to the ground.
            float wide = 3.7f, high = wide * High("circus"); foreach (int s in new[] { -1, 1 }) wood.Post(Sculpt.At(s * 1.95f, 1.75f, -radius - 0.55f), 0.07f, 3.5f, "#8A6A48"); wood.Box(Sculpt.At(0, 2.95f, -radius - 0.6f), new Vector3(wide + 0.14f, high + 0.12f, 0.07f), "#4B2A20"); Painted("circus", g, new Vector3(0, 2.95f, -radius - 0.645f), wide);
            foreach (int s in new[] { -1, 1 }) { Vector3 a = new Vector3(0, top + 0.1f, 0), b = new Vector3(s * 5.9f, 2.5f, -radius - 0.9f); wood.Post(Sculpt.At(b.x, 1.25f, b.z), 0.05f, 2.5f, "#8A6A48"); paths.ShutRound(g.localPosition + b, 0.25f); string[] c = { red, cream, blue, gold }; Vector3 P(float u) => Vector3.Lerp(a, b, u) + Vector3.down * (2.2f * u * (1 - u)); for (int i = 0; i < 14; i++) { Vector3 p = P(i / 14f), q = P((i + 1) / 14f), mid = (p + q) / 2, along = (q - p).normalized; rope.Box(Matrix4x4.TRS(mid, Quaternion.LookRotation(q - p), Vector3.one), new Vector3(0.018f, 0.018f, (q - p).magnitude), "#BBA67C", 0, 0); flag.Net(Matrix4x4.identity, c[i % 4], 3, 2, false, (r, k) => mid + along * ((k / 2f - 0.5f) * 0.3f * (1 - r / 3f)) + Vector3.down * (r / 3f * 0.36f), (p1, c1) => { c1.a = 0.35f; return c1; }); } }
            // Drums to stand on, a big ball, clubs, a hoop, a weight for the strong man.
            void Drum(float x, float z, float r, float tall, string a, string b) { var m = Sculpt.At(x, 0, z); paint.Round(m, a, 20, new Vector2(0, 0), new Vector2(r, 0), new Vector2(r * 0.86f, tall), new Vector2(0, tall)); for (int i = 0; i < 10; i++) paint.Box(m * Matrix4x4.Rotate(Quaternion.Euler(0, i * 36, 0)) * Sculpt.At(0, tall / 2, -r * 0.935f, -Mathf.Atan2(r * 0.14f, tall) * Mathf.Rad2Deg * -1), new Vector3(r * 0.3f, tall * 0.86f, 0.02f), b, 0, 0); foreach (float y in new[] { 0f, tall - 0.06f }) paint.Round(m * Sculpt.At(0, y, 0), gold, 20, new Vector2(0, 0), new Vector2(r * (y > 0 ? 0.92f : 1.04f), 0), new Vector2(r * (y > 0 ? 0.92f : 1.04f), 0.07f), new Vector2(0, 0.07f)); paths.ShutRound(g.localPosition + new Vector3(x, 0, z), r); }
            Drum(-3.3f, -radius - 1.15f, 0.55f, 0.55f, red, cream); Drum(-4.25f, -radius - 0.4f, 0.42f, 0.8f, blue, cream);
            { var m = Sculpt.At(3.15f, 0.55f, -radius - 1.3f, 20, 30, 15); string[] c = { red, cream, blue, cream }; for (int i = 0; i < 12; i++) { int n = i; paint.Net(m, c[i % 4], 10, 3, false, (r, k) => { float a = (n + k / 3f) / 12 * 2 * Mathf.PI, q = r / 10f * Mathf.PI; return new Vector3(Mathf.Sin(q) * Mathf.Sin(a), -Mathf.Cos(q), -Mathf.Sin(q) * Mathf.Cos(a)) * 0.55f; }); } paths.ShutRound(g.localPosition + new Vector3(3.15f, 0, -radius - 1.3f), 0.6f); }
            foreach (var (x, z, lean, turn) in new[] { (-2.35f, -radius - 1.5f, 0f, 0f), (-2.15f, -radius - 1.25f, 0, 0), (-2.5f, -radius - 1.95f, 88, 40) }) paint.Round(Sculpt.At(x, lean > 0 ? 0.08f : 0, z, lean, turn), x < -2.4f ? blue : red, 12, new Vector2(0, 0), new Vector2(0.05f, 0), new Vector2(0.085f, 0.2f), new Vector2(0.03f, 0.38f), new Vector2(0.025f, 0.52f), new Vector2(0.04f, 0.55f), new Vector2(0, 0.57f));
            foreach (int s in new[] { -1, 1 }) iron.Round(Sculpt.At(4.45f + s * 0.38f, 0.2f, -radius - 0.9f), "#2E2C2A", 14, new Vector2(0, -0.2f), new Vector2(0.14f, -0.14f), new Vector2(0.2f, 0), new Vector2(0.14f, 0.14f), new Vector2(0, 0.2f)); iron.Post(Sculpt.At(4.45f, 0.2f, -radius - 0.9f, 0, 0, 90), 0.025f, 0.7f, "#2E2C2A");
            // A painted wagon with a cage, the beast sleeps inside on straw.
            {
                var m = Sculpt.At(-6.3f, 0, -1.7f, 0, 58); paint.Box(m * Sculpt.At(0, 0.85f, 0), new Vector3(3.4f, 0.28f, 1.6f), red, 0, 0.02f); paint.Box(m * Sculpt.At(0, 2.62f, 0), new Vector3(3.6f, 0.2f, 1.8f), red, 0, 0.02f); paint.Box(m * Sculpt.At(0, 2.84f, 0), new Vector3(3, 0.24f, 1.3f), gold, 0, 0.03f); dark.Box(m * Sculpt.At(0, 1.75f, 0.7f), new Vector3(3.3f, 1.6f, 0.05f), "#2A1F18", 0, 0);
                foreach (int a in new[] { -1, 1 }) { foreach (int b in new[] { -1, 1 }) paint.Box(m * Sculpt.At(a * 1.62f, 1.75f, b * 0.72f), new Vector3(0.14f, 1.6f, 0.14f), gold, 0, 0.02f); paint.Box(m * Sculpt.At(a * 1.1f, 0.85f, -0.82f), new Vector3(0.7f, 0.14f, 0.03f), gold, 0, 0); } for (int i = 0; i < 13; i++) iron.Box(m * Sculpt.At(-1.5f + i * 0.25f, 1.75f, -0.72f), new Vector3(0.03f, 1.6f, 0.03f), "#35302C", 0, 0);
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { var q = m * Sculpt.At(a * 1.15f, 0.5f, b * 0.88f, 90); paint.Round(q, gold, 20, 1, true, null, 0, 360, new Vector2(0.4f, -0.05f), new Vector2(0.5f, -0.05f), new Vector2(0.5f, 0.05f), new Vector2(0.4f, 0.05f), new Vector2(0.4f, -0.05f)); for (int i = 0; i < 5; i++) paint.Box(q * Matrix4x4.Rotate(Quaternion.Euler(0, i * 36, 0)), new Vector3(0.84f, 0.05f, 0.07f), cream, 0, 0); paint.Round(q, red, 10, new Vector2(0, -0.1f), new Vector2(0.1f, -0.1f), new Vector2(0.1f, 0.1f), new Vector2(0, 0.1f)); }
                for (int i = 0; i < 90; i++) { var p = m.MultiplyPoint3x4(new Vector3(flag.R(-1.5f, 1.5f), 1.01f, flag.R(-0.6f, 0.6f))); flag.Leaf(p, p + new Vector3(flag.R(-0.25f, 0.25f), flag.R(0.01f, 0.07f), flag.R(-0.25f, 0.25f)), 0.02f, 0.002f, Vector3.up, "#C9AE62", "#E4D29A"); } paths.ShutBox(g.localPosition + new Vector3(-6.3f, 0, -1.7f), 1.5f, 1.7f);
            }
            sail.Put("Шатёр", g); wood.Put("Столбы", g); paint.Put("Реквизит", g); rope.Bare("Верёвки", g); iron.Put("Железо", g); dark.Put("Тень", g); flag.Put("Флажки", g); paths.ShutRound(g.localPosition, radius + 0.3f); lights.Add(new Vector4(At.x + g.localPosition.x, At.y + 2.1f, At.z + g.localPosition.z - radius - 1, 0.95f));
            clown = g.localPosition + new Vector3(-1.45f, 0, -radius - 1.55f);
        }
        Vector3 clown;
    }
}
