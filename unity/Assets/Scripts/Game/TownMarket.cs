using System.Collections.Generic;
using UnityEngine;
using Westward.Rules;

namespace Westward
{
    /// <summary>The big market by the main street: stalls joined by three under one old sail at the back, low tables and farm carts in front. Everybody has his own food and stands behind it. It is where the ranch buys what it eats.</summary>
    public partial class Town
    {
        const float StallZ = 3.25f;
        enum Goods1 { Greens, Meat, Poultry, Spices, Cans, Eggs, Roots, Pumpkins, Smoked, Mushrooms, Jars, Hens }
        /// <summary>Where the sellers stand.</summary>
        readonly List<Vector3> sellers = new List<Vector3>();

        class Shelf { public Sculpt Wood, Cloth, Food, Leaf, Plain, Metal, Sack, Feather, Meat; public Transform On; }

        void Stalls(Shop shop)
        {
            var at = market; var g = Shapes.Group(shop.name, transform, at); Plot1(at, 30, -5.5f, 5.5f);
            var s = new Shelf { Wood = new Sculpt(Kind.Wood, 91), Cloth = new Sculpt(Kind.Canvas, 92), Food = new Sculpt(Kind.Peel, 93), Leaf = new Sculpt(Kind.Leaf, 94), Plain = new Sculpt(Kind.Plain, 95), Metal = new Sculpt(Kind.Metal, 96), Sack = new Sculpt(Kind.Burlap, 97), Feather = new Sculpt(Kind.Feather, 98), Meat = new Sculpt(Kind.Meat, 99), On = g };
            var place = default(Place); Goods1[] order = { Goods1.Greens, Goods1.Roots, Goods1.Eggs, Goods1.Mushrooms, Goods1.Pumpkins, Goods1.Hens, Goods1.Meat, Goods1.Poultry, Goods1.Smoked, Goods1.Spices, Goods1.Cans, Goods1.Jars };
            for (int n = 0; n < 12; n++)
            {
                bool back = n >= 6; int side = n % 6 / 3, k = n % 3; float x = (side * 2 - 1) * (back ? 7.9f : 7.5f) + (k - 1) * (back ? 4.55f : 3.9f) - (back ? 0.5f : 0) + s.Wood.R(-0.12f, 0.12f), z = (back ? StallZ : -StallZ) + (back ? 0 : s.Wood.R(-0.3f, 0.3f));
                var m = Matrix4x4.Translate(new Vector3(x, back ? 0 : s.Wood.R(-0.12f, 0.02f), z)) * Matrix4x4.Rotate(Quaternion.Euler(0, back ? s.Wood.R(-2, 2) : s.Wood.R(-7, 7), 0)); var what = order[n];
                Table(s, m, what, n); Fill(s, g, m, what); paths.ShutBox(at + new Vector3(x, 0, z), 1.75f, 1.1f);
                // In front the seller stands behind the goods with the face to us. At the back she stands beside them, a step before the posts of the sail: between the tables there is a post.
                sellers.Add(at + (back ? new Vector3(x + 2.25f, 0, z - 1.8f) : new Vector3(x + s.Wood.R(-0.5f, 0.5f), 0, z + 1.5f)));
                if (!place) place = Place.Add(g, shop.name, new Vector3(x, 1.35f, z), new Vector3(3.6f, 2.8f, 2.6f)); else place.Also(new Vector3(x, 1.35f, z), new Vector3(3.6f, 2.8f, 2.6f));
            }
            Sail(s, new Vector3(-8.1f, 0, StallZ), "#CDB892", "#9C5B46", 3); Sail(s, new Vector3(7.7f, 0, StallZ), "#C9BC9E", "#5E7766", 11); Litter(s);
            // The name stands behind the back row, it hides no goods.
            foreach (int q in new[] { -1, 1 }) s.Wood.Box(Sculpt.At(q * 2.05f, 2.1f, 5), new Vector3(0.13f, 4.2f, 0.13f), "#7A5A3C"); s.Wood.Box(Sculpt.At(0, 3.75f, 4.98f), new Vector3(4.3f, 1.2f, 0.07f), "#8B6A48"); Painted("market", g, new Vector3(0, 3.75f, 4.93f), 4.1f); foreach (int q in new[] { -1, 1 }) paths.ShutRound(at + new Vector3(q * 2.05f, 0, 5), 0.3f);
            foreach (var (x, z, what) in new[] { (-14.6f, 0.2f, 0), (-13.7f, 0.7f, 1), (14.5f, -0.5f, 0), (14.3f, 0.6f, 2), (5.2f, 5.2f, 1), (-7.4f, 5.3f, 0), (-12.4f, -5, 2) }) { if (what == 2) for (int i = 0; i < 3; i++) Bag(s.Sack, Sculpt.At(x + i * 0.55f, 0, z + i % 2 * 0.3f, 0, i * 70), 0.9f, s.Sack.Pick("#B99F6E", "#A68C5C", "#AF9562")); else Shapes.Thing(what == 0 ? "Crate" : "Barrel2", g, new Vector3(x, 0, z), x * 30, 1.15f); }
            s.Wood.Put("Прилавки", g); s.Cloth.Put("Навесы", g); // A million points of fruit and tins: the boxes and the tables throw the shadow for them.
            s.Food.Bare("Овощи", g); s.Leaf.Bare("Ботва", g); s.Plain.Bare("Банки", g);
             s.Meat.Put("Мясо", g); s.Metal.Put("Железо", g); s.Sack.Put("Мешки", g); if (!s.Feather.Empty) s.Feather.Put("Перья", g);
            Register(shop, place, 5);
        }

        /// <summary>An old sail over three stalls: it sags between crooked posts, the sun has eaten its stripes, there are patches and the edge is torn. It is higher in front, so one sees everything under it.</summary>
        void Sail(Shelf s, Vector3 at, string pale, string stripe, int own)
        {
            const float half = 7.25f, front = -1.1f, back = 1.55f; const int rows = 12; var m = Matrix4x4.Translate(at); Color dirt = Shapes.Hex("#6B5842").linear;
            float[] lean = new float[8]; for (int i = 0; i < 8; i++) lean[i] = s.Wood.R(-0.12f, 0.12f);
            // The sail is tied to the posts and hangs down between them.
            float Top(float x, float z) { float u = (x + half) / (2 * half) * 3, f = u - Mathf.Floor(Mathf.Min(u, 2.999f)), k = (z - front) / (back - front); int i = (int)Mathf.Min(u, 2.999f); float tie = Mathf.Lerp(lean[i], lean[i + 1], f); return Mathf.Lerp(2.82f, 2.42f, k) + tie - 0.24f * 4 * f * (1 - f) * (0.55f + 0.45f * Mathf.Abs(k * 2 - 1)) - 0.16f * 4 * k * (1 - k) + 0.03f * Mathf.Sin(x * 5 + z * 3 + own); }
            // Every strip is its own cloth, so the edge of a colour stays sharp however near one looks. The sun has eaten the colour by patches.
            Color Worn(Vector3 p, Color c)
            {
                float big = Mathf.PerlinNoise(p.x * 0.45f + own, p.z * 0.8f + 3), fine = Mathf.PerlinNoise(p.x * 3.1f + own, p.z * 3.7f); var t = Color.Lerp(c, dirt, Mathf.Clamp01(big * 1.9f - 0.85f) * 0.45f + Mathf.Clamp01(fine * 2 - 1.25f) * 0.4f); t *= 0.9f + 0.2f * fine; t.a = 0; return t;
            }
            const int strips = 34, fineCols = 4; string faded = "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Shapes.Hex(stripe), Shapes.Hex(pale), 0.16f));
            float X(int strip, int k, float z) { float u = (strip + k / (float)fineCols) / strips; return (1 - u * 2) * (half + 0.15f) + (k % fineCols == 0 && strip + k > 0 && strip + k / fineCols < strips ? 0.02f * Mathf.Sin(z * 3.7f + (strip + k / fineCols) * 2.1f) : 0); }
            for (int i = 0; i < strips; i++)
            {
                int n = i; string hex = i % 2 == 0 ? pale : faded; s.Cloth.Net(m, hex, rows, fineCols, false, (r, k) => { float z = Mathf.Lerp(front - 0.12f, back + 0.15f, r / (float)rows), x = X(n, k, z); return new Vector3(x, Top(Mathf.Clamp(x, -half, half), z), z); }, Worn);
                s.Cloth.Net(m, hex, 3, fineCols, false, (r, k) => { float x = X(n, k, front - 0.12f), torn = 0.1f + 0.13f * Mathf.PerlinNoise(x * 1.7f + own, 2) + (Mathf.PerlinNoise(x * 6 + own, 7) > 0.66f ? -0.07f : 0); return new Vector3(x, Top(Mathf.Clamp(x, -half, half), front - 0.12f) - (1 - r / 3f) * torn, front - 0.13f - 0.03f * Mathf.Sin(x * 9) * (1 - r / 3f)); }, Worn);
            }
            // Patches, sewn on with a coarse thread.
            for (int i = 0; i < 5; i++)
            {
                float px = Mathf.Sin(i * 2.7f + own) * 6, pz = 0.2f + 0.8f * Mathf.Sin(i * 1.9f + own * 2), turn = i * 0.4f - 0.7f; Vector3 On1(float a, float b) { float x = px + a * Mathf.Cos(turn) - b * Mathf.Sin(turn), z = pz + a * Mathf.Sin(turn) + b * Mathf.Cos(turn); return new Vector3(x, Top(x, z) + 0.008f, z); }
                s.Cloth.Net(m, i % 2 == 0 ? "#A3895F" : "#8E7A62", 5, 6, false, (r, k) => On1(0.3f - k * 0.1f, r * 0.1f - 0.25f), Worn); for (int q = 0; q < 24; q++) { bool along = q < 12; float e = q % 2 == 0 ? -1 : 1, v = (q % 12 / 2 - 2.5f) / 2.5f * 0.92f; s.Wood.Box(m * Matrix4x4.TRS(along ? On1(v * 0.3f, e * 0.25f) : On1(e * 0.3f, v * 0.25f), Quaternion.Euler(0, -turn * Mathf.Rad2Deg + (along ? 0 : 90), 0), Vector3.one), new Vector3(0.012f, 0.008f, 0.06f), "#4E3E2C", 0, 0); }
            }
            for (int i = 0; i < 4; i++) foreach (float z in new[] { front, back })
                {
                    float x = (i / 1.5f - 1) * half; float high = Top(x, z) + 0.12f; s.Wood.Post(m * Sculpt.At(x, high / 2, z, s.Wood.R(-1.6f, 1.6f), 0, s.Wood.R(-1.8f, 1.8f)), 0.055f, high, s.Wood.Pick("#7A6650", "#857B6D", "#6E5139"), 0.85f); paths.ShutRound(market + at + new Vector3(x, 0, z), 0.2f);
                    if (i % 3 == 0 || z > 0) { Vector3 a = new Vector3(x, high - 0.15f, z), b = new Vector3(x + (i == 0 ? -0.8f : i == 3 ? 0.8f : 0), 0.05f, z + (z > 0 ? 0.9f : -0.25f)); s.Wood.Box(m * Matrix4x4.TRS((a + b) / 2, Quaternion.LookRotation(b - a), Vector3.one), new Vector3(0.022f, 0.022f, (b - a).magnitude), "#BBA67C", 0, 0); }
                }
            s.Wood.Post(m * Sculpt.At(0, 2.62f, front + 0.05f, 0, 0, 90), 0.035f, half * 2, "#7A6650"); // the beam in front
        }

        /// <summary>What the goods stand on: boards on trestles, boards on crates or the bed of a farm cart.</summary>
        static void Table(Shelf s, Matrix4x4 m, Goods1 what, int n)
        {
            var w = s.Wood; string[] grey = { "#9A7A55", "#857B6D", "#8B6A48", "#A08762" }; bool cart = what == Goods1.Pumpkins || what == Goods1.Roots;
            for (int i = 0; i < 6; i++) w.Box(m * Sculpt.At(w.R(-0.05f, 0.05f), 0.78f, -0.2f, -14) * Sculpt.At(0, w.R(-0.006f, 0.006f), -0.63f + i * 0.25f, 0, w.R(-0.5f, 0.5f)), new Vector3(3.2f + w.R(-0.1f, 0.14f), 0.06f, 0.24f), w.Pick(grey), 0.006f, -1, Vector3.right);
            if (cart)
            {
                // Two wheels to us, two behind, low sides and a shaft on the ground.
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { var p = m.MultiplyPoint3x4(new Vector3(a * 1.02f, 0.5f, -0.2f + b * 0.82f)); Yard.Wheel(s.On, p, b * 4); } foreach (int a in new[] { -1, 1 }) { w.Box(m * Sculpt.At(a * 1.02f, 0.5f, -0.2f), new Vector3(0.09f, 0.09f, 1.5f), "#6E5139"); w.Box(m * Sculpt.At(a * 1.02f, 0.66f, -0.2f), new Vector3(0.14f, 0.26f, 1.1f), "#6E5139"); }
                w.Post(m * Sculpt.At(2.5f, 0.36f, -0.2f, 0, 0, 72), 0.045f, 1.9f, "#7A6650"); return;
            }
            if (n % 2 == 0) foreach (int a in new[] { -1, 1 }) { foreach (int b in new[] { -1, 1 }) w.Box(m * Sculpt.At(a * 1.25f, 0.36f, -0.2f + b * 0.34f, b * -17), new Vector3(0.07f, 0.86f, 0.07f), "#7A6650"); w.Box(m * Sculpt.At(a * 1.25f, 0.3f, -0.2f), new Vector3(0.05f, 0.06f, 0.75f), "#6E5139"); }
            else foreach (float x in new[] { -1.05f, 0.1f, 1.1f }) Shapes.Thing("Crate", s.On, m.MultiplyPoint3x4(new Vector3(x, 0, -0.25f)), x * 9, 1.05f);
            // A rag over the edge of some tables.
            if (n % 3 == 1) { float x0 = n % 2 == 0 ? -0.5f : 0.55f; string c = s.Cloth.Pick("#8E9A8A", "#B58A6A", "#C9B792"); s.Cloth.Net(m, c, 8, 14, false, (r, k) => { float x = x0 - (k / 14f - 0.5f) * 1.7f, v = r / 8f; return new Vector3(x, 0.66f - (1 - v) * (0.42f + 0.06f * Mathf.Sin(x * 5)), -0.99f - 0.03f * Mathf.Sin(x * 14) * (1 - v)); }, (p, q) => { var t = Sculpt.Tone(q, 0.7f + 0.5f * Mathf.PerlinNoise(p.x * 3, p.y * 4)); t.a = 0; return t; }); }
        }

        /// <summary>A market day leaves straw, leaves, empty baskets and boxes on the ground.</summary>
        void Litter(Shelf s)
        {
            var straw = new Sculpt(Kind.Leaf, 100);
            for (int i = 0; i < 900; i++) { int spot = i % 9; float cx = Mathf.Sin(spot * 2.4f) * 13, cz = new[] { -4.9f, 1.2f, -1.6f }[spot % 3], a = straw.R(0, 6.28f), r = Mathf.Sqrt(straw.R(0, 1)) * (spot % 3 == 0 ? 1.7f : 2.3f); var p = new Vector3(cx + Mathf.Sin(a) * r, 0.015f, cz + Mathf.Cos(a) * r * 0.55f); float w = straw.R(0, 6.28f); bool green = i % 11 == 0; straw.Leaf(p, p + new Vector3(Mathf.Sin(w), 0.06f, Mathf.Cos(w)) * straw.R(0.1f, 0.24f), green ? 0.05f : 0.014f, 0.003f, Vector3.up, green ? "#6F7F3E" : straw.Pick("#C9AE62", "#B89A50"), green ? "#93A05A" : "#DCC88A"); } straw.Bare("Солома на земле", transform, market);
            foreach (var (x, z, tilt) in new[] { (-5.4f, -4.9f, 0f), (-2.1f, -1.9f, 80), (3.6f, -4.7f, 0), (12.6f, -4.9f, 74), (0.1f, 1.7f, 0), (-12.7f, 1.3f, 0) }) s.Wood.Round(Matrix4x4.Translate(new Vector3(x, tilt > 0 ? 0.26f : 0, z)) * Matrix4x4.Rotate(Quaternion.Euler(tilt, x * 40, 0)), s.Wood.Pick("#A9824E", "#9A7646"), 16, 1, true, v => v * (1 + 0.03f * Mathf.Sin(Mathf.Atan2(v.x, v.z) * 16 + v.y * 60)), 0, 360, new Vector2(0, 0), new Vector2(0.22f, 0), new Vector2(0.27f, 0.2f), new Vector2(0.3f, 0.36f), new Vector2(0.27f, 0.36f), new Vector2(0.23f, 0.18f), new Vector2(0, 0.05f));
        }

        void Fill(Shelf s, Transform g, Matrix4x4 m, Goods1 what)
        {
            var table = m * Sculpt.At(0, 0.83f, -0.2f, -14); Sculpt w = s.Wood, p = s.Plain;
            // A rail under the awning to hang things on, a shelf with steps for jars.
            void Rail() { w.Post(m * Sculpt.At(0, 2.12f, -0.55f, 0, 0, 90), 0.03f, 3.1f, "#6E5139"); }
            void Step() { for (int i = 0; i < 3; i++) w.Box(m * Sculpt.At(0, 0.92f + i * 0.24f, -0.62f + i * 0.34f), new Vector3(3, 0.05f, 0.34f), "#9A7A55"); foreach (int q in new[] { -1, 1 }) w.Box(m * Sculpt.At(q * 1.48f, 1.1f, -0.3f), new Vector3(0.05f, 0.6f, 1), "#8B6A48"); }
            void Basket(Matrix4x4 at, float r, float h) => w.Round(at, "#A9824E", 16, 1, true, v => v * (1 + 0.03f * Mathf.Sin(Mathf.Atan2(v.x, v.z) * 16 + v.y * 60)), 0, 360, new Vector2(0, 0), new Vector2(r * 0.78f, 0), new Vector2(r * 0.9f, h * 0.5f), new Vector2(r, h), new Vector2(r * 0.9f, h), new Vector2(r * 0.78f, h * 0.55f), new Vector2(0, h * 0.5f));
            void Hook(float x, float y) => s.Metal.Box(m * Sculpt.At(x, y, -0.55f), new Vector3(0.012f, 0.16f, 0.012f), "#3A3632", 0, 0);
            switch (what)
            {
                case Goods1.Greens: for (int k = 0; k < 3; k++) Box1(s, m, k, k); break;
                case Goods1.Roots: for (int k = 0; k < 3; k++) Box1(s, m, k, 3 + k); break;
                case Goods1.Pumpkins: for (int k = 0; k < 3; k++) Box1(s, m, k, 6 + k); for (int i = 0; i < 4; i++) { float r = s.Food.R(0.2f, 0.27f); s.Food.Shade = Ripe(7, r, i * 7); Vegetable(s.Food, s.Leaf, m * Sculpt.At(-1.3f + i * 0.62f, r * 0.7f, -1.25f + i % 2 * 0.2f), 7, r, "#D0752A"); s.Food.Shade = null; } break;
                case Goods1.Meat:
                    Rail(); w.Box(table, new Vector3(3, 0.05f, 1.3f), "#C9A878"); // a ham, ribs, a leg and two big cuts on the hooks, steaks on the board
                    for (int i = 0; i < 5; i++)
                    {
                        float x = -1.25f + i * 0.62f; Hook(x, 2.04f); string red = i % 2 == 0 ? "#7C3A32" : "#6E302A", fat = "#CDB08C"; float own = i * 2.3f;
                        if (i == 2) { s.Meat.Net(m * Matrix4x4.Translate(new Vector3(x, 1.65f, -0.55f)), red, 10, 16, true, (r, k) => { float a = k / 16f * 2 * Mathf.PI, u = r / 10f; return new Vector3(Mathf.Sin(a) * 0.23f, u * 0.66f - 0.3f, Mathf.Cos(a) * 0.055f + 0.05f * Mathf.Sin(u * 3)); }); for (int b = 0; b < 6; b++) s.Meat.Box(m * Sculpt.At(x, 1.93f - b * 0.1f, -0.615f), new Vector3(0.4f, 0.032f, 0.02f), fat, 0, 0.008f); continue; }
                        float fat1 = i == 1 || i == 4 ? 0.17f : 0.13f; s.Meat.Round(m * Sculpt.At(x, 1.3f, -0.55f, 0, i * 50), red, 16, 0.8f, false, v => v * (1 + 0.06f * Mathf.Sin(v.y * 9 + own)), 0, 360, new Vector2(0, 0), new Vector2(fat1, 0.06f), new Vector2(fat1 * 1.15f, 0.22f), new Vector2(fat1 * 0.75f, 0.42f), new Vector2(0.045f, 0.58f), new Vector2(0.04f, 0.68f), new Vector2(0, 0.7f)); s.Meat.Round(m * Sculpt.At(x - 0.02f, 1.32f, -0.53f, 0, i * 50), fat, 14, 0.8f, false, v => v * (1 + 0.06f * Mathf.Sin(v.y * 9 + own)), 150, 235, new Vector2(fat1 * 1.03f, 0.06f), new Vector2(fat1 * 1.19f, 0.22f), new Vector2(fat1 * 0.8f, 0.42f), new Vector2(0.05f, 0.56f));
                    }
                    for (int i = 0; i < 12; i++) { var t = table * Sculpt.At(-1.25f + i % 6 * 0.5f + p.R(-0.04f, 0.04f), 0.05f, -0.32f + i / 6 * 0.55f, 0, p.R(-25, 25)); s.Meat.Round(t, p.Pick("#82403A", "#8E4A40", "#743630"), 14, 0.72f, false, null, 0, 360, new Vector2(0, 0), new Vector2(0.19f, 0), new Vector2(0.2f, 0.03f), new Vector2(0.18f, 0.055f), new Vector2(0, 0.06f)); s.Meat.Round(t, "#D2B894", 14, 0.72f, false, null, 30, 130, new Vector2(0.185f, 0), new Vector2(0.212f, 0.015f), new Vector2(0.205f, 0.045f), new Vector2(0.18f, 0.06f)); s.Meat.Box(t * Sculpt.At(0.04f, 0.058f, 0), new Vector3(0.05f, 0.012f, 0.05f), "#D8C4A4", 0, 0.004f); }
                    s.Metal.Box(table * Sculpt.At(1.3f, 0.07f, -0.45f, 0, 30), new Vector3(0.2f, 0.012f, 0.11f), "#A8ACAE", 0, 0); w.Box(table * Sculpt.At(1.17f, 0.075f, -0.37f, 0, 30), new Vector3(0.13f, 0.03f, 0.035f), "#5B3823"); break;
                case Goods1.Poultry:
                    Rail(); w.Box(table, new Vector3(3, 0.05f, 1.3f), "#A98A60"); for (int i = 0; i < 6; i++) { float x = -1.3f + i * 0.52f; Hook(x, 2.06f); Carcass(s, m * Sculpt.At(x, 1.62f + p.R(-0.03f, 0.03f), -0.56f, p.R(-3, 3), i * 47 - 60, 180), i, p.R(0.92f, 1.06f)); }
                    for (int i = 0; i < 7; i++) Carcass(s, table * Sculpt.At(-1.2f + i % 4 * 0.78f + i / 4 * 0.3f, 0.13f, -0.3f + i / 4 * 0.6f, 84 + p.R(-5, 5), 0, 0) * Sculpt.At(0, 0, 0, 0, p.R(-16, 16), p.R(-20, 20)), i + 1, p.R(0.95f, 1.1f));
                    s.Metal.Box(table * Sculpt.At(1.3f, 0.07f, 0.3f, 0, 30), new Vector3(0.2f, 0.012f, 0.11f), "#A8ACAE", 0, 0); w.Box(table * Sculpt.At(1.17f, 0.075f, 0.38f, 0, 30), new Vector3(0.13f, 0.03f, 0.035f), "#5B3823"); break;
                case Goods1.Spices:
                    // Open sacks with coloured powder, each with a little scoop. Above hang garlic, red pepper and bunches of herbs.
                    string[] tones = { "#B8482A", "#D9A23A", "#7A4A2A", "#E8DFC8", "#3A322C", "#A87A3A", "#8C9A52", "#C9642E" };
                    for (int i = 0; i < 8; i++) { var t = table * Sculpt.At(-1.2f + i % 4 * 0.8f, 0.03f, -0.36f + i / 4 * 0.6f); float a0 = i; s.Sack.Round(t, "#BFA676", 16, 1, false, v => v * (1 + 0.035f * Mathf.Sin(Mathf.Atan2(v.x, v.z) * 5 + a0)), 0, 360, new Vector2(0, 0), new Vector2(0.23f, 0.01f), new Vector2(0.27f, 0.1f), new Vector2(0.255f, 0.2f), new Vector2(0.285f, 0.23f), new Vector2(0.27f, 0.26f), new Vector2(0.23f, 0.22f)); p.Round(t, tones[i], 18, 1, false, v => v * (1 + 0.02f * Mathf.Sin(v.x * 40) * Mathf.Cos(v.z * 37)), 0, 360, new Vector2(0.24f, 0.19f), new Vector2(0.15f, 0.27f), new Vector2(0.05f, 0.35f), new Vector2(0, 0.37f)); if (i % 2 == 0) w.Box(t * Sculpt.At(0.08f, 0.33f, -0.05f, 30, 40), new Vector3(0.05f, 0.03f, 0.2f), "#8B5A34", 0, 0.01f); }
                    Rail(); for (int i = 0; i < 7; i++) { float x = -1.3f + i * 0.43f; if (i % 3 == 0) for (int k = 0; k < 8; k++) s.Food.Round(m * Sculpt.At(x + (k % 2 - 0.5f) * 0.07f, 2.03f - k * 0.06f, -0.57f, 160, k * 70), "#B0281E", 7, new Vector2(0, 0), new Vector2(0.02f, 0.01f), new Vector2(0.016f, 0.09f), new Vector2(0, 0.14f)); else if (i % 3 == 1) for (int k = 0; k < 6; k++) Vegetable(s.Food, s.Leaf, m * Sculpt.At(x + (k % 2 - 0.5f) * 0.09f, 2 - k * 0.08f, -0.56f, 170, k * 50), 6, 0.05f, "#E8DCC4"); else for (int k = 0; k < 5; k++) s.Leaf.Leaf(m.MultiplyPoint3x4(new Vector3(x, 2.1f, -0.55f)), m.MultiplyPoint3x4(new Vector3(x + Mathf.Sin(k * 1.3f) * 0.12f, 1.66f, -0.55f + Mathf.Cos(k * 1.3f) * 0.1f)), 0.09f, 0.02f, Vector3.back, "#5E6F3A", "#93A05A"); } break;
                case Goods1.Cans:
                    Step(); string[] label = { "#B4392C", "#2F5A48", "#C98A2A", "#33506E", "#8C3A50" }; for (int i = 0; i < 3; i++) for (int k = 0; k < 11; k++) { string c = label[(k / 2 + i * 2) % 5]; Can(s, m * Sculpt.At(-1.34f + k * 0.268f, 0.945f + i * 0.24f, -0.64f + i * 0.34f, 0, p.R(-20, 20)), c); if (i == 2 && k % 3 != 1) Can(s, m * Sculpt.At(-1.34f + k * 0.268f, 1.145f + i * 0.24f, -0.64f + i * 0.34f, 0, p.R(-20, 20)), c); }
                    break;
                case Goods1.Jars:
                    Step(); string[] inside = { "#8E2038", "#D9822E", "#5F7A3A", "#C9A23A", "#5E2A4A", "#B8402A" }; for (int i = 0; i < 3; i++) for (int k = 0; k < 10; k++) Jar(s, m * Sculpt.At(-1.3f + k * 0.29f, 0.945f + i * 0.24f, -0.64f + i * 0.34f), inside[(k / 2 + i) % 6], (k + i) % 3); break;
                case Goods1.Eggs:
                    for (int k = 0; k < 4; k++)
                    {
                        var t = table * Sculpt.At(-1.15f + k * 0.77f, 0.03f, k % 2 * 0.35f - 0.2f, 14); Basket(t, 0.34f, 0.26f); bool eggs = k % 2 == 0; for (int i = 0; i < (eggs ? 15 : 60); i++) { float a = i * 2.4f, r = Mathf.Sqrt(i / (eggs ? 15f : 60)) * 0.26f, y = 0.24f + 0.08f * (1 - r * r * 14); if (eggs) p.Round(t * Sculpt.At(Mathf.Sin(a) * r, y - 0.04f, Mathf.Cos(a) * r, p.R(-70, 70), p.R(0, 360)), p.Pick("#E9D8BC", "#D9B98E", "#F0E6D4", "#C99E72"), 9, new Vector2(0, 0), new Vector2(0.038f, 0.018f), new Vector2(0.048f, 0.05f), new Vector2(0.034f, 0.095f), new Vector2(0, 0.118f)); else p.Round(t * Sculpt.At(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r), k == 1 ? p.Pick("#3A1030", "#511A44", "#2A0A24") : p.Pick("#B01E38", "#C93848", "#8E1630"), 7, new Vector2(0, 0), new Vector2(0.028f, 0.012f), new Vector2(0.03f, 0.03f), new Vector2(0, 0.056f)); }
                    }
                    Basket(m * Sculpt.At(-0.9f, 0, -1.2f), 0.33f, 0.34f); for (int i = 0; i < 16; i++) { float a = i * 2.4f, r = Mathf.Sqrt(i / 16f) * 0.26f; p.Round(m * Sculpt.At(-0.9f + Mathf.Sin(a) * r, 0.27f, -1.2f + Mathf.Cos(a) * r, p.R(-70, 70), i * 50), p.Pick("#E9D8BC", "#D9B98E"), 9, new Vector2(0, 0), new Vector2(0.038f, 0.018f), new Vector2(0.048f, 0.05f), new Vector2(0.034f, 0.095f), new Vector2(0, 0.118f)); } break;
                case Goods1.Smoked:
                    Rail(); w.Box(table, new Vector3(3, 0.05f, 1.3f), "#C9A878"); for (int i = 0; i < 6; i++)
                    {
                        float x = -1.28f + i * 0.51f; Hook(x, 2.05f); if (i % 2 == 0) { for (int k = 0; k < 5; k++) s.Meat.Round(m * Sculpt.At(x + (k % 2 - 0.5f) * 0.05f, 1.9f - k * 0.155f, -0.55f, 0, 0, (k % 2 * 2 - 1) * 14), "#7E2F22", 10, new Vector2(0, 0), new Vector2(0.035f, 0.012f), new Vector2(0.04f, 0.08f), new Vector2(0.035f, 0.145f), new Vector2(0, 0.155f)); }
                        else for (int k = 0; k < 7; k++) s.Meat.Box(m * Sculpt.At(x + (k - 3) * 0.036f, 1.66f, -0.55f), new Vector3(0.037f, 0.66f, 0.05f), k % 2 == 0 ? "#6E3226" : "#C79E76", 0.003f, 0);
                    }
                    for (int i = 0; i < 9; i++) for (int k = 0; k < 5; k++) s.Meat.Box(table * Sculpt.At(-1.2f + i * 0.3f + k * 0.004f, 0.05f + (i % 3) * 0.03f, -0.35f + k * 0.045f + i % 2 * 0.4f, 0, 4 - i), new Vector3(0.26f, 0.06f, 0.046f), k % 2 == 0 ? "#7A382C" : "#CDA880", 0.003f, 0); break;
                case Goods1.Mushrooms:
                    for (int k = 0; k < 4; k++) { var t = table * Sculpt.At(-1.15f + k * 0.77f, 0.03f, k % 2 * 0.35f - 0.2f, 14); Basket(t, 0.35f, 0.2f); for (int i = 0; i < 15; i++) { float a = i * 2.4f, r = Mathf.Sqrt(i / 15f) * 0.27f, size = p.R(0.8f, 1.25f); var c = t * Sculpt.At(Mathf.Sin(a) * r, 0.18f + 0.06f * (1 - r * 3), Mathf.Cos(a) * r, p.R(-30, 30), i * 40, p.R(-30, 30)) * Matrix4x4.Scale(Vector3.one * size); string cap = k % 2 == 0 ? p.Pick("#8A5A30", "#A06C3A", "#6E4424") : p.Pick("#D9B26A", "#E2A84A", "#C99442"); p.Round(c, "#EADBC0", 8, new Vector2(0.018f, 0), new Vector2(0.016f, 0.07f)); p.Round(c * Sculpt.At(0, 0.05f, 0), cap, 12, new Vector2(0.02f, 0), new Vector2(0.062f, 0.005f), new Vector2(0.055f, 0.03f), new Vector2(0.03f, 0.05f), new Vector2(0, 0.056f)); } }
                    break;
                case Goods1.Hens:
                    // Three crates of sticks with live hens in them.
                    for (int k = 0; k < 3; k++)
                    {
                        var c = m * Sculpt.At((k - 1) * 1.03f, 0.95f, -0.2f); foreach (float y in new[] { 0f, 0.62f }) foreach (int q in new[] { -1, 1 }) { w.Box(c * Sculpt.At(0, y, q * 0.45f), new Vector3(0.96f, 0.05f, 0.05f), "#8B6A48"); w.Box(c * Sculpt.At(q * 0.46f, y, 0), new Vector3(0.05f, 0.05f, 0.9f), "#8B6A48"); } for (int i = 0; i < 9; i++) foreach (int q in new[] { -1, 1 }) { w.Box(c * Sculpt.At(-0.46f + i * 0.115f, 0.31f, q * 0.45f), new Vector3(0.022f, 0.62f, 0.022f), "#B58A56", 0, 0); w.Box(c * Sculpt.At(q * 0.46f, 0.31f, -0.44f + i * 0.11f), new Vector3(0.022f, 0.62f, 0.022f), "#B58A56", 0, 0); w.Box(c * Sculpt.At(-0.46f + i * 0.115f, 0.63f, 0), new Vector3(0.03f, 0.022f, 0.92f), "#B58A56", 0, 0); } w.Box(c * Sculpt.At(0, 0.01f, 0), new Vector3(0.92f, 0.03f, 0.88f), "#C9AE62");
                        for (int i = 0; i < 2; i++) { var q = c.MultiplyPoint3x4(new Vector3(i * 0.42f - 0.21f, 0.03f, i * 0.16f - 0.08f)); Hen.Make(g, q, k * 2 + i, k * 3 + i + 2, _ => false); }
                    }
                    for (int i = 0; i < 2; i++) Bag(s.Sack, m * Sculpt.At(1.1f - i * 0.6f, 0, -1.25f, 0, i * 90), 0.8f, "#B99F6E"); break;
            }
        }

        /// <summary>A closed heap in a box, on it the vegetables lie side by side, none hangs in the air.</summary>
        static void Box1(Shelf s, Matrix4x4 m, int k, int sort)
        {
            (string, float)[] heaps = { ("#E2A63A", 0.085f), ("#C23B2A", 0.095f), ("#DB6E22", 0.08f), ("#B08A5A", 0.09f), ("#8B3F5A", 0.06f), ("#6F8F3E", 0.1f), ("#E8DCC4", 0.07f), ("#D0752A", 0.19f), ("#9A3B52", 0.055f) }; Sculpt wood = s.Wood, food = s.Food;
            var box = m * Sculpt.At((k - 1) * 1.04f, 0.9f, -0.2f, -14); foreach (int q in new[] { -1, 1 }) { wood.Box(box * Sculpt.At(q * 0.48f, 0, 0), new Vector3(0.04f, 0.22f, 1.2f), "#B58A56"); wood.Box(box * Sculpt.At(0, 0, q * 0.6f), new Vector3(0.98f, 0.22f, 0.04f), "#B58A56"); }
            var (c, r) = heaps[sort]; bool longer = sort == 0 || sort == 2; const float hw = 0.455f, hl = 0.575f; float Heap(float x1, float z1) => 0.02f + 0.13f * (1 - x1 * x1 / (hw * hw)) * (1 - z1 * z1 / (hl * hl));
            var under = "#" + ColorUtility.ToHtmlStringRGB(Shapes.Hex(c) * 0.55f); food.Net(box, under, 8, 8, false, (a, b) => { float x1 = (b / 4f - 1) * hw, z1 = (1 - a / 4f) * hl; return new Vector3(x1, Heap(x1, z1) + r * 0.1f, z1); });
            float stepX = longer ? r * 1.35f : r * 1.85f, stepZ = longer ? r * 2.2f : r * 1.65f; int row = 0;
            for (float pz = -hl + (longer ? r * 1.5f : r); pz < hl - r * 0.8f; pz += stepZ, row++)
                for (float px = -hw + r + (row % 2) * stepX / 2; px < hw - r * 0.7f; px += stepX)
                {
                    float x1 = px + food.R(-0.15f, 0.15f) * r, z1 = pz + food.R(-0.15f, 0.15f) * r, s1 = r * food.R(0.8f, 1.1f); string tone = food.R(0, 1) < 0.3f ? "#" + ColorUtility.ToHtmlStringRGB(Shapes.Hex(c) * 0.86f) : c;
                    var b = box * Sculpt.At(x1, Heap(x1, z1) + r * 0.3f, z1, longer ? 90 : food.R(-50, 50), longer ? 0 : food.R(0, 360), longer ? food.R(-20, 20) : food.R(-50, 50));
                    b *= Matrix4x4.Scale(new Vector3(food.R(0.87f, 1.1f), food.R(0.86f, 1.12f), food.R(0.87f, 1.1f))); food.Shade = Ripe(sort, s1, food.R(0, 60)); Vegetable(food, s.Leaf, b, sort, s1, tone); food.Shade = null;
                }
        }

        /// <summary>A plucked chicken from source/animals.py: skin with bumps, yellow fat, yellow legs.</summary>
        static void Carcass(Shelf s, Matrix4x4 m, int coat, float size)
        {
            var go = Shapes.Put("Тушка", s.On, Beast.Still("carcass", coat), Kind.Flesh); go.transform.localPosition = m.GetColumn(3); go.transform.localRotation = m.rotation; go.transform.localScale = Vector3.one * size;
        }

        /// <summary>A tin can with a paper label.</summary>
        static void Can(Shelf s, Matrix4x4 m, string label)
        {
            s.Metal.Round(m, "#B9B7AE", 14, 1, true, null, 0, 360, new Vector2(0, 0), new Vector2(0.094f, 0), new Vector2(0.094f, 0.19f), new Vector2(0.084f, 0.19f), new Vector2(0.082f, 0.183f), new Vector2(0, 0.183f)); s.Cloth.Round(m, label, 14, 1, true, null, 0, 360, new Vector2(0.0955f, 0.02f), new Vector2(0.0955f, 0.17f)); s.Cloth.Round(m, "#EFE2C2", 6, 1, true, null, 145, 215, new Vector2(0.0975f, 0.055f), new Vector2(0.0975f, 0.135f));
        }

        /// <summary>A jar with something in it: round berries, slices or a smooth jam, tied with a cloth on the top.</summary>
        static void Jar(Shelf s, Matrix4x4 m, string inside, int sort)
        {
            s.Plain.Round(m, inside, 14, 1, false, sort == 0 ? null : (System.Func<Vector3, Vector3>)(v => new Vector3(v.x * (1 + 0.05f * Mathf.Sin(Mathf.Atan2(v.x, v.z) * 6 + v.y * 60)), v.y, v.z * (1 + 0.05f * Mathf.Sin(Mathf.Atan2(v.x, v.z) * 6 + v.y * 60)))), 0, 360, new Vector2(0, 0), new Vector2(0.085f, 0), new Vector2(0.092f, 0.02f), new Vector2(0.092f, 0.13f), new Vector2(0.07f, 0.16f)); s.Plain.Round(m, "#C9D2CC", 14, new Vector2(0.071f, 0.158f), new Vector2(0.066f, 0.185f));
            if (sort == 2) s.Metal.Round(m, "#C7A860", 14, 1, true, null, 0, 360, new Vector2(0.074f, 0.178f), new Vector2(0.074f, 0.205f), new Vector2(0, 0.207f)); else s.Cloth.Round(m, sort == 0 ? "#C9574A" : "#E6DCC4", 16, 1, false, v => v.y < 0.185f ? v * (1 + 0.07f * Mathf.Sin(Mathf.Atan2(v.x, v.z) * 8)) : v, 0, 360, new Vector2(0.105f, 0.162f), new Vector2(0.075f, 0.185f), new Vector2(0.072f, 0.207f), new Vector2(0, 0.213f)); s.Cloth.Box(m * Sculpt.At(0, 0.075f, -0.094f), new Vector3(0.075f, 0.055f, 0.004f), "#F0E6CE", 0, 0);
        }
    }
}
