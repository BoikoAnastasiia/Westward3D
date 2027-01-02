using UnityEngine;
using Westward.Rules;

namespace Westward
{
    public enum Front { Square, Stepped, Cornice, Gable, Barn }
    public enum Porch { Boards, Stripes, Balcony, None }

    /// <summary>One house of the town: every trade has its own walls, roof, windows and porch. The front looks to -z of the group.</summary>
    public partial class Town
    {
        class Plot
        {
            public float W, H, Deep = 7, Rise = 1.05f, Eave = 2.95f; public string Colour, Trim; public Front Front; public Porch Porch; public Kind Walls = Kind.Old; public bool Upright, Two, Gates; public Cover Cover; public bool Tiles => Cover == Cover.Tiles; public int Age = 1; /// <summary>How high the neighbour is that stands under the same roof, on the left and on the right. 0: none.</summary>
            public float[] Next = { 0, 0 };
            public float Coarse = 1;
            public string[] Shingles = { "#6E5139", "#7A6650", "#5F4A38", "#857B6D" };
            /// <summary>The top of the front wall.</summary>
            public float Top => Front == Front.Cornice ? H + 1.9f : Front == Front.Square || Front == Front.Stepped ? H + 1.5f : H;
            public float Peak => Front == Front.Gable || Front == Front.Barn ? H + Rise : Top + (Front == Front.Stepped || Front == Front.Cornice ? 1.05f : 0);
        }

        /// <summary>The trade gives the look, the plan gives the size. Houses of one row stand wall to wall.</summary>
        /// <summary>One long house with several doors: the same boards, the same paint. Brick stands apart from wood, so that a fire stops at it.</summary>
        static readonly string[][] blocks = { new[] { "smith", "carpenter" }, new[] { "grocery", "hotel" }, new[] { "chemist", "guns" }, new[] { "tanner", "books", "post" }, new[] { "sweets", "doctor" } };
        static Plot PlotOf(Spot1 h)
        {
            var b = Plot2(h); var block = System.Array.Find(blocks, q => System.Array.IndexOf(q, h.id) >= 0); if (block == null) return b; b.W = h.wide;
            foreach (var o in Plan.houses) if (o != h && o.z == h.z && System.Array.IndexOf(block, o.id) >= 0 && Mathf.Abs(Mathf.Abs(o.x - h.x) - (o.wide + h.wide) / 2) < 0.1f) b.Next[o.x < h.x ? 0 : 1] = Plot2(o).Top;
            return b;
        }
        static Plot Plot2(Spot1 h)
        {
            bool own = h.kind == "home"; var b = own ? Roll(h.seed > 0 ? h.seed : Mathf.RoundToInt(Mathf.Abs(h.x * 13 + h.z * 7)), h.id.StartsWith("hut") ? "hut" : "home", Mathf.Max(1, h.floors), h.age) : Look1(h.id); b.W = h.wide - 0.5f; b.Deep = h.deep; b.Age = h.age;
            return b;
        }
        static Plot Look1(string id) => id switch
        {
            "mason" => new Plot { H = 3.5f, Rise = 2.1f, Colour = "#B4603F", Trim = "#E4DCCB", Front = Front.Gable, Porch = Porch.None, Walls = Kind.OldBrick, Cover = Cover.Tiles },
            "books" => new Plot { H = 6.3f, Rise = 1.2f, Colour = "#5E7D68", Trim = "#E6D9B8", Front = Front.Cornice, Porch = Porch.None, Two = true },
            "smith" => new Plot { H = 3.8f, Colour = "#8A6A4A", Trim = "#4B3A2C", Front = Front.Square, Porch = Porch.None, Upright = true, Gates = true },
            "saloon" => new Plot { H = 6.4f, Colour = "#A8503A", Trim = "#EAD9B4", Front = Front.Cornice, Porch = Porch.Balcony },
            "hotel" => new Plot { H = 6.8f, Rise = 1.3f, Colour = "#CDBB95", Trim = "#6E3B2C", Front = Front.Cornice, Porch = Porch.Balcony, Shingles = new[] { "#55656A", "#4B5A60", "#647478" } },
            "grocery" => new Plot { H = 3.9f, Colour = "#CDBB95", Trim = "#6E3B2C", Front = Front.Stepped, Porch = Porch.Stripes, Eave = 2.8f, Shingles = new[] { "#55656A", "#4B5A60", "#647478" } },
            "guns" => new Plot { H = 4.5f, Colour = "#8E9C90", Trim = "#EDE3CC", Front = Front.Square, Porch = Porch.Boards, Eave = 2.95f },
            "carpenter" => new Plot { H = 3.8f, Colour = "#8A6A4A", Trim = "#4B3A2C", Front = Front.Square, Porch = Porch.None, Upright = true },
            "tanner" => new Plot { H = 3.6f, Colour = "#5E7D68", Trim = "#E6D9B8", Front = Front.Square, Porch = Porch.Boards, Eave = 2.75f },
            "chemist" => new Plot { H = 4.5f, Colour = "#8E9C90", Trim = "#EDE3CC", Front = Front.Square, Porch = Porch.Boards, Eave = 2.95f },
            "post" => new Plot { H = 3.6f, Colour = "#5E7D68", Trim = "#E6D9B8", Front = Front.Square, Porch = Porch.Boards, Eave = 2.75f },
            "sweets" => new Plot { H = 3.7f, Colour = "#E4DCCA", Trim = "#55707C", Front = Front.Stepped, Porch = Porch.Stripes, Eave = 2.75f, Shingles = new[] { "#7A4A3A", "#6B4234", "#855444" } },
            "doctor" => new Plot { H = 6, Rise = 1.9f, Colour = "#E4DCCA", Trim = "#55707C", Front = Front.Gable, Porch = Porch.Balcony, Shingles = new[] { "#7A4A3A", "#6B4234", "#855444" } },
            "sheriff" => new Plot { H = 3.9f, Colour = "#A06A4A", Trim = "#3E4A4E", Front = Front.Square, Porch = Porch.Boards, Eave = 2.85f, Walls = Kind.OldBrick },
            "furniture" => new Plot { H = 6.2f, Rise = 1.2f, Colour = "#3F6A68", Trim = "#EBDDB8", Front = Front.Stepped, Porch = Porch.Balcony, Shingles = new[] { "#8A5F40", "#9A6E4A", "#7C5438", "#A0764E" } },
            "cabaret" => new Plot { H = 6.6f, Rise = 1.2f, Colour = "#7A2F3A", Trim = "#E3B75C", Front = Front.Cornice, Porch = Porch.Balcony, Cover = Cover.Tin, Shingles = new[] { "#55695C", "#4E6155", "#5E7265" } },
            "school" => new Plot { H = 4.7f, Rise = 3.3f, Colour = "#9C3F30", Trim = "#EFE6D2", Front = Front.Gable, Porch = Porch.None },
            _ => new Plot { H = 6.1f, Colour = "#9C4B36", Trim = "#DDD4C2", Front = Front.Cornice, Porch = Porch.None, Walls = Kind.OldBrick }
        };

        /// <summary>By the doors of these houses old people rock in their chairs.</summary>
        static bool Array1(int number) => number is 13 or 14 or 25 or 28 or 31 or 34;

        void House(Spot1 spot, Shop shop, int number)
        {
            string id = spot.id; Vector3 at = spot.At; const float turn = 0; bool home = spot.kind == "home", later = spot.kind == "later" && shop == null;
            var b = PlotOf(spot); Plot1(at, b.W, b.Porch == Porch.None ? -1 : -2.5f, b.Deep + 0.4f); float w = b.W, h = b.H, deep = b.Deep, top = b.Top; string colour = Faded(b.Colour, AgeOf(b.Age).faded * (b.Walls == Kind.OldBrick ? 0.3f : 1)), trim = Faded(b.Trim, AgeOf(b.Age).faded);
            var old1 = AgeOf(b.Age); int age = b.Age; var g = Shapes.Group(shop != null ? shop.name : id, transform, at, turn); roofs.Add(g); int seed = id.Length * 31 + id[0] + (home ? number * 7 : 0); float coarse = b.Coarse, step1 = 0.3f * coarse;
            var timber = age == 0 ? Kind.Fresh : age == 2 ? Kind.Shabby : Kind.Old; var wood = new Sculpt(timber, seed); var wall = new Sculpt(b.Walls == Kind.Old ? timber : age == 0 ? Kind.FreshBrick : b.Walls, seed + 1); var luck = new System.Random(seed * 31 + number); float Luck() => (float)luck.NextDouble(); var dark = new Sculpt(Kind.Plain, seed + 2); var cloth = new Sculpt(Kind.Canvas, seed + 3); var pots1 = new Sculpt(Kind.Clay, seed + 20); var lit = new Sculpt(Kind.Glow, seed + 9);
            bool gable = b.Front == Front.Gable || b.Front == Front.Barn, barn = b.Front == Front.Barn, tall = b.Porch == Porch.Balcony, boards = b.Walls == Kind.Old, gates = barn || b.Gates;
            // Where the neighbour is as high, the edge goes on without an end.
            bool On1(int s) => b.Next[s < 0 ? 0 : 1] >= top - 0.01f; bool joined = b.Next[0] + b.Next[1] > 0; (float mid, float wide) Span(float more) { float l = On1(-1) ? 0 : more / 2, r = On1(1) ? 0 : more / 2; return ((r - l) / 2, w + l + r); }
            // How wide the front is at this height: a gable grows narrow to its top.
            float Wide(float y) => y <= h || !gable ? w : w * Mathf.Clamp01(1 - (y - h) / b.Rise);

            // Walls. Boards lie one over another, so the sun catches every edge.
            if (!boards)
            {
                const float soft = 0.03f; wall.Box(Sculpt.At(0, h / 2, deep / 2), new Vector3(w, h, deep), colour, 0, soft); wall.Box(Sculpt.At(0, (gable ? h : top) / 2, 0.05f), new Vector3(w + 0.2f, gable ? h : top, 0.36f), colour, 0, soft);
            }
            else
            {
                if (id == "school") Classroom(g); else dark.Box(Sculpt.At(0, h / 2, deep / 2), new Vector3(w - 0.1f, h, deep - 0.1f), "#3A2A20");
                for (float y = step1 / 2; y < h; y += step1) wall.Box(Sculpt.At(0, y, deep, -5), new Vector3(w + 0.05f, step1 + 0.03f, 0.06f), wall.R(0, 1) < old1.gray * 2.5f ? "#857B6D" : colour, 0.004f, -1, Vector3.right); // the back is boarded too
                if (b.Upright)
                {
                    for (float x = -w / 2 + 0.13f; x < w / 2; x += 0.27f) { float up = gable ? h + b.Rise * (1 - Mathf.Abs(x) / (w / 2)) - 0.08f : top; string c = wall.R(0, 1) < old1.gray * 1.6f ? "#857B6D" : colour; wall.Box(Sculpt.At(x, up / 2, -0.02f), new Vector3(0.26f, up, 0.07f), c, 0.006f, -1, Vector3.up); wall.Box(Sculpt.At(x + 0.135f, up / 2, -0.055f), new Vector3(0.06f, up, 0.05f), trim, 0.004f, -1, Vector3.up); }
                    for (float z = 0.15f; z < deep; z += 0.3f) foreach (int s in new[] { -1, 1 }) wall.Box(Sculpt.At(s * w / 2, h / 2, z), new Vector3(0.06f, h, 0.29f), wall.R(0, 1) < old1.gray * 1.6f ? "#857B6D" : colour, 0.006f, -1, Vector3.up);
                }
                else for (float y = step1 / 2; y < (gable ? h + b.Rise - 0.15f : top); y += step1)
                    {
                        if (id == "school" && y < 2.5f) { foreach (int s in new[] { -1, 1 }) wall.Box(Sculpt.At(s * (w / 4 + 0.34f), y, 0, 5), new Vector3(w / 2 - 0.58f, step1 + 0.03f, 0.07f), colour, 0.004f, -1, Vector3.right); } // the door stands open
                        else wall.Box(Sculpt.At(0, y, 0, 5, 0, joined ? 0 : wall.R(-0.16f, 0.16f)), new Vector3(Wide(y + 0.1f) + (gable || joined ? 0 : 0.2f), step1 + 0.03f, 0.07f), wall.R(0, 1) < old1.gray ? "#938877" : colour, 0.004f, -1, Vector3.right);
                        if (y < h) foreach (int s in new[] { -1, 1 }) wall.Box(Sculpt.At(s * w / 2, y, deep / 2, 0, 0, s * 5), new Vector3(0.05f, step1 + 0.03f, deep), wall.R(0, 1) < old1.gray * 1.2f ? "#857B6D" : colour, 0.004f);
                    }
            }
            if (gable && !boards) for (float y = h + 0.1f; y < h + b.Rise - 0.1f; y += 0.2f) wall.Box(Sculpt.At(0, y, 0.05f), new Vector3(Wide(y), 0.21f, 0.34f), colour, 0, 0.01f);
            for (float y = h + 0.08f; y < h + b.Rise; y += 0.18f) wood.Box(Sculpt.At(0, y, deep - 0.05f), new Vector3(Mathf.Max(0.1f, w * (1 - (y + 0.1f - h) / b.Rise) - 0.06f), 0.19f, 0.06f), boards ? colour : "#7A6650", 0, -1, Vector3.right);

            // The edge of the front.
            if (!b.Tiles && b.Walls != Kind.OldBrick) foreach (int s in new[] { -1, 1 }) if (b.Next[s < 0 ? 0 : 1] < top + 0.01f && !(s > 0 && On1(1))) wood.Box(Sculpt.At(s * (w / 2 + 0.06f), (gable ? h : top) / 2, -0.05f), new Vector3(0.24f, gable ? h : top, 0.26f), trim);
            if (!gable)
            {
                var (m1, w1) = Span(0.7f); var (m2, w2) = Span(0.4f); wood.Box(Sculpt.At(m1, top + 0.05f, -0.1f), new Vector3(w1, 0.24f, 0.5f), trim); wood.Box(Sculpt.At(m2, top - 0.16f, -0.08f), new Vector3(w2, 0.14f, 0.32f), trim);
                if (b.Front == Front.Stepped) foreach (var (k, y) in new[] { (0.7f, 0.35f), (0.4f, 0.8f) }) { wall.Box(Sculpt.At(0, top + y, -0.02f), new Vector3(w * k, 0.5f, 0.14f), colour, 0, -1, Vector3.right); wood.Box(Sculpt.At(0, top + y + 0.27f, -0.08f), new Vector3(w * k + 0.3f, 0.14f, 0.36f), trim); }
                if (b.Front == Front.Cornice) { wall.Box(Sculpt.At(0, top + 0.5f, -0.02f), new Vector3(w * 0.52f, 0.8f, 0.14f), colour, 0, -1, Vector3.right); wood.Box(Sculpt.At(0, top + 0.95f, -0.08f), new Vector3(w * 0.52f + 0.4f, 0.18f, 0.4f), trim); for (float x = -w / 2 + 0.4f; x < w / 2; x += 0.55f) wood.Box(Sculpt.At(x, top - 0.34f, -0.16f), new Vector3(0.13f, 0.26f, 0.2f), trim); }
            }
            // Boards nailed over the holes, each in its own way.
            if (boards) for (int i = 0; i < old1.patches; i++) { float long2 = wood.R(0.5f, 1.3f), px = wood.R(-w / 2 + 0.9f, w / 2 - 0.9f), py = wood.R(0.5f, h - 0.3f); wood.Box(b.Upright ? Sculpt.At(px, py, -0.1f, 0, 0, wood.R(-5, 5)) : Sculpt.At(px, py, -0.085f, 4, 0, wood.R(-5, 5)), b.Upright ? new Vector3(0.24f, long2, 0.03f) : new Vector3(long2, 0.24f, 0.03f), wood.Pick("#857B6D", "#7A6650", "#938877"), 0.012f); }
            // Boards that rotted away: one looks into the dark.
            if (boards && age == 2) for (int i = 0; i < 4; i++) { float px = (Luck() - 0.5f) * (w - 1.6f), py = 0.3f + Luck() * (h - 0.8f), long2 = 0.35f + Luck() * 0.6f; if (b.Upright) dark.Box(Sculpt.At(px, py, -0.083f), new Vector3(0.12f, long2, 0.012f), "#17110D", 0, 0); else dark.Box(Sculpt.At(px, Mathf.Floor(py / step1) * step1 + step1 * 0.5f, -0.05f, 5), new Vector3(long2, step1 * 0.62f, 0.03f), "#17110D", 0, 0); }
            // The roof: shingles on two slopes. The gables let it hang over the front.
            if (b.Tiles) Tiled(g, b);
            else
            {
                // As on the roof at home: uneven shakes of different width, row over row, the ridge sags with the years.
                float over = gable ? -0.55f : 0.5f, long1 = deep + 0.3f - over, half = w / 2 + 0.35f, high = b.Rise + 0.05f, run = Mathf.Sqrt(half * half + high * high), slope = Mathf.Atan2(high, half) * Mathf.Rad2Deg; int rows = Mathf.RoundToInt(run / (0.36f * coarse));
                float Sag(float z, float k) => -0.13f * old1.sag * k * Mathf.Sin(Mathf.PI * Mathf.Clamp01((z - over) / long1)) + 0.03f * Mathf.Min(1.5f, old1.sag) * Mathf.Sin(z * 1.7f + seed);
                // Holes where the rain comes in: side, place along the ridge, height, size.
                var holes = new System.Collections.Generic.List<(int s, float z, float k, float r)>(); for (int i = 0; i < old1.holes; i++) holes.Add((i == 0 ? (number % 2 == 0 ? 1 : -1) : Luck() < 0.5f ? -1 : 1, over + long1 * (0.16f + 0.5f * Luck()), 0.24f + 0.5f * Luck(), 0.42f + 0.5f * Luck()));
                // How deep this place is in a hole: above zero the roof is gone. The edge is ragged.
                float Gone(int s, float z, float k) { float most = -9; foreach (var q in holes) if (q.s == s) { float dz = (z - q.z) / 1.25f, du = (k - q.k) * run; most = Mathf.Max(most, q.r - Mathf.Sqrt(dz * dz + du * du) + (Mathf.PerlinNoise(z * 2.3f + seed, k * run * 2.3f + 5) - 0.5f) * 0.5f); } return most; }
                foreach (int s in new[] { -1, 1 })
                {
                    if (b.Cover == Cover.Tin) { Sheets(s); if (gable) wood.Box(Sculpt.At(s * (w / 4 + 0.15f), h + b.Rise / 2 - 0.03f, -0.72f, 0, 0, -s * slope), new Vector3(run + 0.1f, 0.24f, 0.09f), trim, 0, -1, Vector3.right); continue; }
                    int fine = holes.Count > 0 ? 5 : 1; dark.Net(Matrix4x4.identity, "#2E221A", 8 * fine, 4 * fine, false, (i, k) => { float z = over + 0.1f + i / (8f * fine) * (long1 - 0.2f), u = k / (4f * fine) * 0.98f; return new Vector3(s * half * (1 - u), h - 0.1f + high * u - 0.01f - Mathf.Clamp01(Gone(s, z, u) * 5) * 0.1f + Sag(z, u), z); }, (p, c) => { float u = 1 - p.x * s / half; var t = Gone(s, p.z, u) > -0.05f ? Shapes.Hex("#0C0907").linear : c; t.a = 0; return t; });
                    // What holds the roof shows in the hole: two rafters and the thin laths across them.
                    foreach (var q in holes) if (q.s == s) { foreach (float dz in new[] { -0.3f, 0.35f }) wood.Box(Sculpt.At(s * half * (1 - q.k), h - 0.1f + high * q.k - 0.01f + Sag(q.z, q.k), q.z + dz, 0, 0, -s * slope), new Vector3(q.r * 2.3f, 0.07f, 0.08f), "#6A5C4C", 0, -1, Vector3.right); for (int i = -1; i <= 1; i++) { float u = q.k + i * 0.4f / run; wood.Box(Sculpt.At(s * half * (1 - u), h - 0.06f + high * u + 0.02f + Sag(q.z, u), q.z, 0, i * 2, -s * slope), new Vector3(0.07f, 0.03f, q.r * 2.5f), i == 0 ? "#7A6A58" : "#5E5042", 0, -1, Vector3.forward); } }
                    if (b.Cover == Cover.Planks)
                    {
                        // Long boards from the ridge down, a narrow lath on every seam.
                        for (float z = over, one; z < over + long1; z += one)
                        {
                            one = wood.R(0.24f, 0.38f); float at1 = z + one / 2, cut = wood.R(-0.06f, 0.14f); if (wood.R(0, 1) < old1.lost * 0.6f) continue; float from = 0, to = 1; foreach (var q in holes) if (q.s == s && Mathf.Abs(at1 - q.z) < q.r * 0.9f) { if (q.k > 0.5f) to = q.k - q.r / run * wood.R(0.5f, 1); else from = q.k + q.r / run * wood.R(0.5f, 1); }
                            float mid1 = (from + to) / 2, part = run * (to - from); if (part < 0.3f) continue; wood.Box(Sculpt.At(s * half * (1 - mid1) + s * cut * (from > 0 ? 0 : 1), h - 0.1f + high * mid1 + 0.05f + Sag(at1, 0.5f) * 1.3f + wood.R(0, 0.03f), at1, 0, wood.R(-0.8f, 0.8f), -s * slope), new Vector3(part, 0.04f, one - 0.012f), Weather(wood, b.Shingles, at1, 0.5f, s, seed, age), 0.01f, -1, Vector3.right);
                        }
                        if (gable) wood.Box(Sculpt.At(s * (w / 4 + 0.15f), h + b.Rise / 2 - 0.03f, -0.72f, 0, 0, -s * slope), new Vector3(run + 0.1f, 0.24f, 0.09f), trim, 0, -1, Vector3.right); wood.Box(Sculpt.At(s * 0.13f, h + high + 0.06f, over + long1 / 2, 0, 0, -s * slope * 0.9f), new Vector3(0.32f, 0.05f, long1), b.Shingles[1], 0, -1, Vector3.forward); continue;
                    }
                    for (int r = 0; r < rows; r++)
                    {
                        float k = (r + 0.35f) / rows;
                        for (float z = over - wood.R(0, 0.25f), one; z < over + long1; z += one)
                        {
                            one = wood.R(0.26f, 0.46f) * coarse; float at1 = z + one / 2, gone1 = Gone(s, at1, k), slip = wood.R(-0.07f, 0.04f) * Mathf.Min(1, old1.sag + 0.2f); if (wood.R(0, 1) < old1.lost || gone1 > 0) continue; bool loose = wood.R(0, 1) < (gone1 > -0.25f ? 0.4f : old1.lost * 0.7f); if (loose) slip -= 0.13f; string c = Weather(wood, b.Shingles, at1, k, s, seed, age); if (age > 0 && Mended(at1, k)) c = wood.Pick("#A58059", "#B08B62", "#977350");
                            wood.Box(Sculpt.At(s * half * (1 - k) - s * slip, h - 0.1f + high * k + 0.05f + slip * 0.3f + Sag(at1, k) + wood.R(0, 0.03f), at1, wood.R(-2.5f, 2.5f), wood.R(-3, 3) * old1.sag + (loose ? wood.R(-22, 22) : 0), -s * (slope - 5) + wood.R(-2, 3)), new Vector3(0.58f * coarse + wood.R(-0.05f, 0.07f), 0.045f, one - 0.015f), c, 0.014f, 0, Vector3.right);
                        }
                    }
                    if (gable) wood.Box(Sculpt.At(s * (w / 4 + 0.15f), h + b.Rise / 2 - 0.03f, -0.72f, 0, 0, -s * slope), new Vector3(run + 0.1f, 0.24f, 0.09f), trim, 0, -1, Vector3.right);
                    for (float z = over; z < over + long1 - 0.1f; z += 0.85f) wood.Box(Sculpt.At(s * 0.13f, h + high + 0.09f + Sag(z + 0.4f, 1), z + 0.42f, 0, 0, -s * slope * 0.9f), new Vector3(0.34f, 0.05f, 0.88f), b.Shingles[1], 0.01f, -1, Vector3.forward);
                }
                // Newer shakes on one place: somebody has mended it.
                bool Mended(float z, float k) { float dz = (z - over - long1 * (0.25f + 0.4f * ((seed * 7 + number * 3) % 10) / 10f)) / 1.1f, du = (k - 0.45f) * run / 0.8f; return dz * dz + du * du < 1; }
                // Sheets of iron, a standing seam on every joint. On an old house one is lost and another lifts its corner.
                void Sheets(int s)
                {
                    var tin = new Sculpt(Kind.Tin, seed + 30 + s); int many = Mathf.RoundToInt(long1 / 0.62f); float one = long1 / many; int lost = age == 2 ? 2 + seed % Mathf.Max(1, many - 4) : -1; dark.Net(Matrix4x4.identity, "#1E1712", 2, 2, false, (i, k) => { float z = over + 0.05f + i / 2f * (long1 - 0.1f), u = k / 2f; return new Vector3(s * half * (1 - u) * 0.995f, h - 0.13f + high * u, z); });
                    for (int i = 0; i < many; i++) for (int part = 0; part < 2; part++)
                        {
                            if (i == lost && part == (s > 0 ? 0 : 1)) continue; float z = over + (i + 0.5f) * one, k = 0.25f + part * 0.5f, lift = age == 2 && (i * 7 + part) % 9 == 3 ? 5 : 0; string c = age == 2 && (i * 5 + part * 3 + seed) % 7 == 0 ? "#7A5238" : tin.Pick(b.Shingles);
                            tin.Box(Sculpt.At(s * half * (1 - k), h - 0.1f + high * k + 0.035f + part * 0.014f + lift * 0.012f + Sag(z, k) * 0.4f, z, lift, 0, -s * slope), new Vector3(run * 0.515f, 0.014f, one + 0.004f), c, 0, 0, Vector3.right); if (i > 0) tin.Box(Sculpt.At(s * half * (1 - k), h - 0.1f + high * k + 0.065f + part * 0.014f + Sag(z, k) * 0.4f, z - one / 2, 0, 0, -s * slope), new Vector3(run * 0.515f, 0.05f, 0.026f), b.Shingles[1], 0, 0, Vector3.right);
                        }
                    tin.Box(Sculpt.At(s * 0.11f, h + high - 0.02f, over + long1 / 2, 0, 0, -s * slope * 0.9f), new Vector3(0.28f, 0.03f, long1 + 0.04f), b.Shingles[1], 0, 0, Vector3.forward); tin.Put("Жесть", g);
                }
                // Somebody always sits on the ridge.
                if (id == "grocery" || id == "saloon" || id == "chemist" || id == "carpenter") for (int i = 0; i < 2 + seed % 3; i++) { float z = deep * 0.3f + i * 0.42f + wall.R(0, 0.15f); Pigeon(dark, Sculpt.At(0, h + high + 0.13f + Sag(z, 1), z, 0, wall.R(-70, 70))); }
            }
            // A chimney only where they burn bricks or cook.
            if (id == "mason" || tall || home)
            {
                float cx = -w * 0.24f, cz = deep * 0.66f, foot = h + b.Rise * 0.45f; var brick = new Sculpt(Kind.OldBrick, seed + 5); var pots = new Sculpt(Kind.Plain, seed + 4); brick.Box(Sculpt.At(cx, foot + 0.8f, cz), new Vector3(0.9f, 1.9f, 0.9f), "#8A4531"); brick.Box(Sculpt.At(cx, foot + 1.72f, cz), new Vector3(1.1f, 0.18f, 1.1f), "#A9583C"); foreach (int s in new[] { -1, 1 }) pots.Post(Sculpt.At(cx + s * 0.2f, foot + 1.98f, cz), 0.12f, 0.4f, "#9A5640"); brick.Put("Кирпичная труба", g); pots.Put("Горшки", g);
                if (id == "mason" || id == "saloon" || id == "hotel" || number % 4 == 0) chimneys.Add(at + Quaternion.Euler(0, turn, 0) * new Vector3(cx, foot + 2.5f, cz));
            }
            if (id == "smith") chimneys.Insert(0, at + Quaternion.Euler(0, turn, 0) * new Vector3(-2.4f, 6.6f, 4));

            // The porch.
            const float out1 = 2.1f; float eave = b.Eave;
            if (b.Porch != Porch.None)
            {
                for (float z = -0.12f; z > -out1; z -= 0.24f) wood.Box(Sculpt.At(0, 0.2f, z), new Vector3(w + 0.1f, 0.1f, 0.225f), wood.Pick("#8B6A48", "#9A7A55", "#7F6448"), 0.006f, -1, Vector3.right);
                wood.Box(Sculpt.At(0, 0.1f, -out1 + 0.05f), new Vector3(w, 0.2f, 0.1f), "#6E5139"); wood.Box(Sculpt.At(0, 0.08f, -out1 - 0.2f), new Vector3(1.9f, 0.14f, 0.4f), "#8B6A48");
                int posts = w > 7.5f ? 4 : 3; for (int i = 0; i < posts; i++)
                {
                    float x = Mathf.Lerp(-w / 2 + 0.15f, w / 2 - 0.15f, i / (posts - 1f)); if (posts == 3 && i == 1) x = 1.35f;
                    if (id == "chemist") wood.Round(Sculpt.At(x, 0.25f, -out1 + 0.15f), trim, 10, new Vector2(0.1f, 0), new Vector2(0.1f, 0.5f), new Vector2(0.06f, 0.6f), new Vector2(0.09f, 1.2f), new Vector2(0.06f, 1.9f), new Vector2(0.1f, 2), new Vector2(0.1f, eave - 0.4f)); else wood.Box(Sculpt.At(x, eave / 2, -out1 + 0.15f), new Vector3(0.15f, eave - 0.35f, 0.15f), trim);
                    if (b.Porch != Porch.Stripes) foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(x + s * 0.22f, eave - 0.37f, -out1 + 0.15f, 0, 0, s * 45), new Vector3(0.07f, 0.55f, 0.07f), trim);
                }
                wood.Box(Sculpt.At(0, eave - 0.17f, -out1 + 0.15f), new Vector3(w + 0.1f, 0.16f, 0.16f), trim);
                if (b.Porch == Porch.Stripes) { int n = Mathf.RoundToInt(w / 0.42f); for (int i = 0; i < n; i++) { float x = -w / 2 + (i + 0.5f) * w / n; string c = i % 2 == 0 ? "#B4493A" : "#EFE2C2"; cloth.Box(Sculpt.At(x, eave + 0.22f, -out1 / 2 - 0.1f, -19), new Vector3(w / n, 0.03f, out1 + 0.5f), c, 0, 0); cloth.Box(Sculpt.At(x, eave - 0.3f, -out1 - 0.3f), new Vector3(w / n, 0.3f, 0.03f), c, 0, 0); } }
                else for (float x = -w / 2; x <= w / 2 + 0.05f; x += 0.4f) wood.Box(Sculpt.At(x, eave + 0.1f + wood.R(-0.012f, 0.014f), -out1 / 2 - 0.05f, tall ? -3 : -11, wood.R(-0.7f, 0.7f), wood.R(-1.5f, 1.5f)), new Vector3(0.38f, 0.06f, out1 + 0.45f + wood.R(-0.12f, 0.1f)), wood.Pick("#7A6650", "#6E5139", "#857B6D"), 0.008f, -1, Vector3.forward);
            }

            // What is left of a pane: the dark room, splinters in the corners of the frame.
            void Smashed(float x, float y, float ww, float hh)
            {
                dark.Box(Sculpt.At(x, y, -0.153f), new Vector3(ww - 0.03f, hh - 0.03f, 0.032f), "#0D0A09", 0, 0);
                for (int i = 0; i < 9; i++) { int side = i % 4; float u = Luck() - 0.5f, wide = 0.1f + 0.16f * Luck(), tall1 = 0.14f + 0.3f * Luck(), lean = (Luck() - 0.5f) * 0.16f; Vector3 a, c, e; if (side < 2) { float q = side * 2 - 1, ey = y + q * hh / 2; u *= ww - wide; a = new Vector3(x + u - wide / 2, ey, 0); c = new Vector3(x + u + wide / 2, ey, 0); e = new Vector3(x + u + lean, ey - q * tall1, 0); } else { float q = side * 2 - 5, ex = x + q * ww / 2; u *= hh - wide; a = new Vector3(ex, y + u - wide / 2, 0); c = new Vector3(ex, y + u + wide / 2, 0); e = new Vector3(ex - q * tall1 * 0.8f, y + u + lean, 0); } a.z = c.z = e.z = -0.171f; if (Vector3.Cross(c - a, e - a).z < 0) (a, c) = (c, a); dark.Net(Matrix4x4.identity, "#5E7178", 1, 1, false, (r, k) => r == 0 ? k == 0 ? a : e : k == 0 ? c : e); }
            }
            // A box with flowers under the window.
            Sculpt bloom = null; Sculpt Bloom() => bloom ??= new Sculpt(Kind.Sprig, seed + 40);
            void Planter(float x, float y, float ww) { wood.Box(Sculpt.At(x, y, -0.34f), new Vector3(ww * 0.92f, 0.18f, 0.22f), trim, 0, -1, Vector3.right); var s = Bloom(); for (int i = 0; i < ww * 9; i++) Plants.Flower(s, (Sprig)(8 + (number + i % 2) % 5), new Vector3(x + s.R(-0.44f, 0.44f) * ww, y + 0.02f, -0.34f + s.R(-0.06f, 0.06f)), s.R(0.24f, 0.36f)); }
            // The door and the windows.
            void Window(float x, float y, float ww, float hh, bool arch = false)
            {
                dark.Box(Sculpt.At(x, y, -0.15f), new Vector3(ww, hh, 0.03f), "#33424A"); foreach (int s in new[] { -1, 1 }) { wood.Box(Sculpt.At(x + s * ww / 2, y, -0.18f), new Vector3(0.1f, hh + 0.2f, 0.12f), trim); wood.Box(Sculpt.At(x, y + s * hh / 2, -0.18f), new Vector3(ww + 0.25f, 0.1f, s < 0 ? 0.2f : 0.12f), trim); }
                float fate = Luck(); bool broken = age == 2 && fate < old1.broken, nailed = age == 2 && fate > 0.78f; if (broken) Smashed(x, y, ww, hh);
                if (nailed) foreach (int q in new[] { -1, 1 }) wood.Box(Sculpt.At(x, y + q * 0.06f, -0.235f - q * 0.016f, 0, 0, q * Mathf.Atan2(hh, ww) * Mathf.Rad2Deg * 0.8f + (Luck() - 0.5f) * 9), new Vector3(ww + 0.45f, 0.19f, 0.03f), wood.Pick("#857B6D", "#938877", "#7A6650"), 0.01f, -1, Vector3.right);
                if (age == 0 || age == 1 && fate < 0.4f) { string lace = home ? new[] { "#E9E0CC", "#DCC6A0", "#C9D2CC", "#D8A898" }[number % 4] : "#E4DAC2"; foreach (int s in new[] { -1, 1 }) cloth.Net(Matrix4x4.identity, lace, 8, 8, false, (i, k) => { float v = i / 8f, u = k / 8f, far = Mathf.Min(0.42f, 0.75f / ww) * (v < 0.7f ? Mathf.Lerp(1, 0.42f, Mathf.SmoothStep(0, 1, v / 0.7f)) : Mathf.Lerp(0.42f, 0.6f, (v - 0.7f) / 0.3f)) * ww; float px = s * (ww / 2 - 0.04f - u * far); return new Vector3(x + (s > 0 ? px : px), y + hh * (0.48f - v * 0.96f), -0.172f - 0.006f * Mathf.Sin(u * 20)); }); }
                if (age == 0 && home && y < 3) Planter(x, y - hh / 2 - 0.16f, ww);
                if (!broken && !nailed && Luck() < old1.light) lit.Box(Sculpt.At(x, y, -0.152f), new Vector3(ww - 0.06f, hh - 0.06f, 0.032f), dark.Pick("#E8A04A", "#F0B45C", "#D98E3E"), 0, 0);
                for (float u = -ww / 2 + 0.6f; u < ww / 2 - 0.3f; u += 0.6f) if (!broken || Luck() < 0.5f) wood.Box(Sculpt.At(x + u, y, -0.17f), new Vector3(0.05f, hh, 0.05f), trim); wood.Box(Sculpt.At(x, y + hh * 0.18f, -0.17f), new Vector3(ww, 0.05f, 0.05f), trim);
                if (arch) for (int i = 0; i < 9; i++) { float a = Mathf.PI * i / 8; wood.Box(Sculpt.At(x + Mathf.Cos(a) * ww * 0.53f, y + hh / 2 + 0.05f + Mathf.Sin(a) * 0.42f, -0.2f, 0, 0, a * Mathf.Rad2Deg), new Vector3(0.2f, ww * 0.24f, 0.16f), trim, 0.01f); dark.Box(Sculpt.At(x, y + hh / 2 + 0.04f + 0.04f * i, -0.15f), new Vector3(ww * Mathf.Sqrt(1 - Mathf.Pow(i / 9f, 2)), 0.05f, 0.03f), "#33424A"); }
            }
            if (gates)
            {
                // Two closed gates of boards with crossed bars, iron hinges and a ring.
                float gate = 3.4f, up = 2.75f; var iron = new Sculpt(Kind.Metal, seed + 8); wood.Box(Sculpt.At(0, up + 0.1f, -0.16f), new Vector3(gate + 0.7f, 0.2f, 0.18f), trim);
                foreach (int s in new[] { -1, 1 })
                {
                    wood.Box(Sculpt.At(s * (gate / 2 + 0.08f), up / 2, -0.16f), new Vector3(0.18f, up, 0.2f), trim);
                    for (int i = 0; i < 6; i++) wood.Box(Sculpt.At(s * (0.15f + i * 0.28f), up / 2, -0.13f), new Vector3(0.272f, up - 0.06f, 0.06f), wood.Pick("#8B6A48", "#7F6448", "#9A7A55"), 0.006f, -1, Vector3.up);
                    foreach (float y in new[] { 0.35f, up / 2, up - 0.3f }) wood.Box(Sculpt.At(s * 0.85f, y, -0.185f), new Vector3(1.6f, 0.17f, 0.05f), "#6E5139", 0, -1, Vector3.right);
                    foreach (float y in new[] { (0.35f + up / 2) / 2, (up + up / 2 - 0.3f) / 2 }) wood.Box(Sculpt.At(s * 0.85f, y, -0.18f, 0, 0, s * 31), new Vector3(1.75f, 0.14f, 0.04f), "#6E5139", 0, -1, Vector3.right);
                    foreach (float y in new[] { 0.35f, up - 0.3f }) iron.Box(Sculpt.At(s * 1.42f, y, -0.216f), new Vector3(0.5f, 0.07f, 0.02f), "#2B2A28"); iron.Box(Sculpt.At(s * 0.16f, 1.22f, -0.22f), new Vector3(0.05f, 0.3f, 0.05f), "#2B2A28");
                }
                iron.Put("Петли ворот", g);
                // The hay door and the beam with a hook under the roof.
                if (gable) { wood.Box(Sculpt.At(0, h + 0.75f, -0.12f), new Vector3(1, 1, 0.06f), "#7F6448"); wood.Box(Sculpt.At(0, h + 0.75f, -0.16f, 0, 0, 45), new Vector3(1.2f, 0.1f, 0.04f), trim); wood.Box(Sculpt.At(0, h + b.Rise - 0.35f, -0.9f), new Vector3(0.16f, 0.16f, 1.6f), trim); }
            }
            else
            {
                float sill = id == "bank" ? 0.36f : 0; // the bank stands on wide steps, its door is above them
                if (id != "school") dark.Box(Sculpt.At(0, sill + 1.32f, -0.14f), new Vector3(1.15f, 2.15f, 0.06f), "#2A1E18"); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * 0.64f, sill + 1.35f, -0.18f), new Vector3(0.14f, 2.3f, 0.14f), trim); wood.Box(Sculpt.At(0, sill + 2.48f, -0.18f), new Vector3(1.5f, 0.16f, 0.16f), trim);
                if (id == "saloon") { for (int i = 0; i < 5; i++) wood.Box(Sculpt.At(-0.43f + i * 0.215f, 1.32f, -0.15f), new Vector3(0.21f, 2.1f, 0.05f), wood.Pick("#6B432A", "#75492D", "#5F3C27"), 0.004f, -1, Vector3.up); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 5; i++) wood.Box(Sculpt.At(s * 0.3f, 0.95f + i * 0.2f, -0.24f, 24), new Vector3(0.5f, 0.17f, 0.03f), "#8B5A34", 0, -1, Vector3.right); }
                else if (id == "school") { wood.Box(Sculpt.At(-0.58f, 1.32f, -0.66f, 0, 78), new Vector3(1.05f, 2.1f, 0.06f), "#5E3A28"); foreach (float y in new[] { 0.75f, 1.8f }) wood.Box(Sculpt.At(-0.54f, y, -0.66f, 0, 78), new Vector3(0.7f, 0.7f, 0.07f), "#6E4630"); }
                else { bool stone = b.Walls == Kind.OldBrick; wood.Box(Sculpt.At(0, sill + 1.32f, -0.17f), new Vector3(1.05f, 2.1f, 0.06f), stone ? "#4E3222" : trim); if (stone) foreach (int s in new[] { -1, 1 }) foreach (float y in new[] { 0.75f, 1.75f }) wood.Box(Sculpt.At(s * 0.25f, sill + y, -0.205f), new Vector3(0.36f, 0.8f, 0.03f), "#6B4630"); else wood.Box(Sculpt.At(0, 1.75f, -0.205f), new Vector3(0.6f, 0.75f, 0.03f), colour); }
                // No door without steps: where there is no porch, they lie before the wall.
                if (b.Porch == Porch.None && id != "bank") { var step = new Sculpt(id == "mason" ? Kind.Marble : Kind.Old, seed + 11); bool hewn = id == "mason"; for (int i = 0; i < 2; i++) step.Box(Sculpt.At(0, 0.06f + i * 0.12f, -0.72f + i * 0.17f, 0, step.R(-1.2f, 1.2f)), new Vector3(1.95f - i * 0.3f, 0.125f, 0.94f - i * 0.34f), hewn ? step.Pick("#CFC6B4", "#C4BAA8") : step.Pick("#8B6A48", "#7F6448"), 0.012f, 0.02f, Vector3.right); step.Put("Ступеньки", g); }
                float side = w / 4 + 0.35f; bool shopWindow = id == "grocery" || id == "guns" || id == "books" || id == "sweets" || id == "post"; if (id == "bank") { side = w / 2 - 0.68f; foreach (int s in new[] { -1, 1 }) Window(s * side, 5.2f, 0.7f, 1.1f, true); }
                if (id == "school") foreach (int s in new[] { -1, 1 }) foreach (float x in new[] { 2.15f, 4.35f }) Window(s * x, 1.95f, 1.15f, 1.9f); else foreach (int s in new[] { -1, 1 }) if (id == "mason" || id == "bank") Window(s * side, id == "bank" ? 1.9f : 1.75f, id == "bank" ? 0.7f : 1, id == "bank" ? 1.1f : 1.3f, true); else Window(s * side, shopWindow ? 1.5f : 1.65f, w / 2 - (shopWindow ? 1.45f : 1.75f), shopWindow ? 1.7f : 1.3f);
                if (id == "chemist" && gable) { foreach (int s in new[] { -1, 1 }) Window(s * 1.5f, 4.1f, 0.85f, 1.2f); for (int i = 0; i < 12; i++) wood.Box(Sculpt.At(Mathf.Sin(i * 0.5236f) * 0.42f, h + 1.15f + Mathf.Cos(i * 0.5236f) * 0.42f, -0.12f, 0, 0, -i * 30), new Vector3(0.24f, 0.1f, 0.12f), trim); dark.Round(Sculpt.At(0, h + 1.15f, -0.07f, -90), "#33424A", 16, new Vector2(0.4f, 0), new Vector2(0, 0.02f)); }
                if (b.Two) foreach (int s in new[] { -1, 0, 1 }) Window(s * w * 0.31f, 4.9f, 1, 1.4f);
                if (id == "sheriff") { var bars = new Sculpt(Kind.Metal, seed + 8); foreach (int s in new[] { -1, 1 }) for (int i = -2; i <= 2; i++) bars.Box(Sculpt.At(s * side + i * 0.27f, 1.65f, -0.27f), new Vector3(0.035f, 1.45f, 0.035f), "#2B2A28", 0, 0); bars.Put("Решётки", g); }
                if (id == "school") School(g, wood, dark, h + b.Rise, trim);
                // It will open later: a small board hangs on the door.
                if (later) { float hang = b.Walls == Kind.OldBrick || b.Porch != Porch.None ? 1.72f : 1.75f; wood.Box(Sculpt.At(0, hang, -0.235f, 0, 0, 3), new Vector3(0.98f, 0.56f, 0.03f), "#4B3A2C"); Painted("closed", g, new Vector3(0, hang, -0.256f), 0.94f).transform.localRotation = Quaternion.Euler(0, 0, 3); foreach (int s in new[] { -1, 1 }) dark.Box(Sculpt.At(s * 0.2f, hang + 0.42f, -0.23f, 0, 0, s * 48), new Vector3(0.55f, 0.012f, 0.012f), "#CDBB94", 0, 0); }
            }
            if (tall)
            {
                int many = w > 10 ? 5 : 3; for (int i = 0; i < many; i++) if (i != many / 2) Window((i / (many - 1f) - 0.5f) * w * (many > 3 ? 0.78f : 0.64f), 4.75f, 1.1f, 1.5f);
                // The door to the balcony: glass above, a panel below. Somebody lives up there.
                dark.Box(Sculpt.At(0, 4.22f, -0.14f), new Vector3(1.05f, 2.15f, 0.06f), "#2A1E18"); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * 0.59f, 4.24f, -0.18f), new Vector3(0.14f, 2.3f, 0.14f), trim); wood.Box(Sculpt.At(0, 5.4f, -0.18f), new Vector3(1.42f, 0.15f, 0.17f), trim); wood.Box(Sculpt.At(0, 4.2f, -0.17f), new Vector3(0.96f, 2.1f, 0.06f), trim);
                dark.Box(Sculpt.At(0, 4.68f, -0.205f), new Vector3(0.64f, 0.9f, 0.02f), "#33424A", 0, 0); lit.Box(Sculpt.At(0, 4.68f, -0.207f), new Vector3(0.6f, 0.86f, 0.02f), "#E8A04A", 0, 0); wood.Box(Sculpt.At(0, 4.68f, -0.215f), new Vector3(0.045f, 0.9f, 0.03f), trim); wood.Box(Sculpt.At(0, 4.68f, -0.215f), new Vector3(0.64f, 0.045f, 0.03f), trim); wood.Box(Sculpt.At(0, 3.62f, -0.205f), new Vector3(0.62f, 0.62f, 0.03f), colour); dark.Box(Sculpt.At(0.4f, 4.15f, -0.23f), new Vector3(0.05f, 0.05f, 0.06f), "#C9A04A", 0, 0.01f);
                float cx1 = (number % 2 == 0 ? 1 : -1) * w * 0.17f; { var c1 = Matrix4x4.TRS(new Vector3(cx1 * 1.15f, 3.12f, -0.95f), Quaternion.Euler(0, cx1 * 14, 0), Vector3.one); wood.Box(c1 * Sculpt.At(0, 0.42f, 0), new Vector3(0.46f, 0.05f, 0.44f), "#7A5A3C"); foreach (int s in new[] { -1, 1 }) { wood.Box(c1 * Sculpt.At(s * 0.2f, 0.21f, -0.18f), new Vector3(0.05f, 0.42f, 0.05f), "#6E5139"); wood.Box(c1 * Sculpt.At(s * 0.2f, 0.5f, 0.2f, 6), new Vector3(0.05f, 1, 0.05f), "#6E5139"); } for (int i = 0; i < 3; i++) wood.Box(c1 * Sculpt.At(0, 0.62f + i * 0.16f, 0.22f, 6), new Vector3(0.4f, 0.08f, 0.03f), "#8B6A48"); }
                { var tub = new Sculpt(Kind.Sprig, seed + 21); foreach (int s in new[] { -1, 1 }) { var q = new Vector3(s * (w / 2 - 0.45f), 3.1f, -out1 + 0.42f); pots1.Round(Matrix4x4.Translate(q), "#9A5640", 12, new Vector2(0, 0), new Vector2(0.14f, 0), new Vector2(0.19f, 0.26f), new Vector2(0.16f, 0.26f), new Vector2(0, 0.22f)); for (int i = 0; i < 5; i++) Plants.Flower(tub, (Sprig)(8 + (number + i) % 5), q + new Vector3(tub.R(-0.1f, 0.1f), 0.2f, tub.R(-0.1f, 0.1f)), tub.R(0.35f, 0.55f)); } tub.Put("Цветы на балконе", g); }
                // A blanket hung out to air, its two ends are not of one length.
                { string[] rugs = { "#8C4A3A", "#4E6E8C", "#B08A4A", "#6F7A4E" }; float rx = -cx1 * 1.4f, rz = -out1 + 0.05f; cloth.Net(Matrix4x4.identity, rugs[number % 4], 14, 10, false, (r, k) => { float u = k / 10f - 0.5f, v = r / 14f * 1.35f - 0.55f, out2 = 0.07f + 0.025f * Mathf.Sin(u * 11 + number) * Mathf.Clamp01(Mathf.Abs(v) * 3); return new Vector3(rx + u * 1.15f, 4.08f - Mathf.Max(0, Mathf.Abs(v) - 0.06f) - 0.02f * Mathf.Cos(u * 6), rz + (v < 0 ? 1 : -1) * Mathf.Min(out2, Mathf.Abs(v))); }, (p, c) => { float band = Mathf.Repeat((p.y < 4 ? 4 - p.y : 0) * 6, 1); var t = band < 0.3f ? Shapes.Hex("#DCCBA2").linear : c; t.a = 0; return t; }); }
                for (float x = -w / 2; x <= w / 2 + 0.05f; x += 0.28f) if (wood.R(0, 1) > old1.lost * (age == 2 ? 5 : 2)) wood.Box(Sculpt.At(x, 3.6f, -out1 + 0.05f, 0, 0, wood.R(-2.5f, 2.5f)), new Vector3(0.06f, 0.75f, 0.06f), trim); wood.Box(Sculpt.At(0, 4, -out1 + 0.05f), new Vector3(w + 0.1f, 0.1f, 0.12f), trim); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * w / 2, 4, -out1 / 2), new Vector3(0.1f, 0.1f, out1), trim);
            }

            // The sign: a painted board with the name of the owner. Where the porch hides the wall, the board stands on its edge.
            bool edge = gable && !barn && b.Porch != Porch.None, bank = id == "bank"; if (!home) { float wide = bank ? 3.5f : tall ? 5.6f : edge ? 4.2f : Mathf.Min(w * 0.66f, 4.9f), up1 = wide * High(id), sign = bank ? 4.93f : edge ? eave + 0.22f + up1 / 2 : tall || b.Two ? h + 0.75f : barn ? 3.1f + up1 / 2 : id == "school" ? 4.5f : gable ? 3.1f : h + 0.5f, front = bank ? -1.8f : edge ? -out1 - 0.1f : gable && !barn ? -0.3f : -0.2f;
            wood.Box(Sculpt.At(0, sign, front), new Vector3(wide + 0.12f, up1 + 0.1f, 0.08f), "#4B3A2C", 0, -1, Vector3.right); Painted(id, g, new Vector3(0, sign, front - 0.048f), wide); if (edge) foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * wide * 0.4f, sign - 0.1f, front + 0.35f, 40), new Vector3(0.07f, 0.07f, 0.95f), "#4B3A2C"); }
            // The thing itself hangs over the street, for those who cannot read.
            if (id == "guns" || id == "tanner" || id == "chemist" || id == "books")
            {
                bool low = b.Porch == Porch.None; float x = id == "chemist" ? w / 2 - 0.35f : -w / 2 + 0.35f, y = low ? 4.1f : eave + 1.5f, reach = low ? 1.5f : 3.5f; wood.Box(Sculpt.At(x, y, -reach / 2), new Vector3(0.1f, 0.1f, reach), trim); wood.Box(Sculpt.At(x, y - 0.35f, -0.45f, 45), new Vector3(0.08f, 1, 0.08f), trim);
                var swing = Shapes.Group("Качается", g, new Vector3(x, y - 0.05f, low ? -0.95f : -2.95f), 90); var s1 = new Sculpt(id == "chemist" ? Kind.Stone : id == "tanner" ? Kind.Leather : Kind.Painted, seed + 7); foreach (int s in new[] { -1, 1 }) s1.Box(Sculpt.At(s * 0.16f, -0.12f, 0), new Vector3(0.025f, 0.26f, 0.025f), "#4B4B4B"); Token(s1, id); s1.Put("Знак", swing); swings.Add(swing);
            }
            if ((home || id == "doctor" || id == "sweets" || id == "school") && Luck() < old1.flowers) Bed(Bloom(), g, w, b.Porch == Porch.None ? -0.5f : -out1 - 0.45f, number, home ? 1 : 0.6f); if (bloom != null) bloom.Put("Цветы у дома", g);
            if (spot.sale) ForSale(g, new Vector3(w / 2 - 1.5f, 0, b.Porch == Porch.None ? -1.7f : -out1 - 0.95f), number);
            wood.Put("Дом", g); wall.Put("Стены", g); dark.Put("Тень", g); if (!cloth.Empty) cloth.Put("Навес", g); if (tall) pots1.Put("Горшки на балконе", g);
            if (shop != null) Wares(id, g, w, h); else Lived(g, w, number, b.Porch != Porch.None, home || id == "school", home && !spot.sale && Array1(number));
            if (!lit.Empty) nights.Add(lit.Put("Свет в окнах", g));
            float peak = b.Peak; if (shop != null) Register(shop, Place.Add(g, shop.name, new Vector3(0, peak / 2, deep / 2 - 0.6f), new Vector3(w + 0.6f, peak, deep + 2.8f)), peak / 2 + 0.5f); else { var box = g.gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(0, peak / 2, deep / 2); box.size = new Vector3(w, peak, deep); }
paths.ShutBox(at + new Vector3(0, 0, deep / 2 - 0.9f), w / 2 + 0.1f, deep / 2 + 1.3f);
        }

        /// <summary>A roof of round clay tiles, wave after wave: this is what the mason sells, and what our house may look like one day.</summary>
        static void Tiled(Transform g, Plot b)
        {
            var clay = new Sculpt(Kind.Clay, 61); var edge = new Sculpt(Kind.Marble, 62); float over = -0.55f, long1 = b.Deep + 0.85f, half = b.W / 2 + 0.45f, high = b.Rise + 0.12f, run = Mathf.Sqrt(half * half + high * high); const float wave = 0.3f; int rows = Mathf.RoundToInt(run / 0.42f), cols = Mathf.RoundToInt(long1 / wave) * 6;
            var up = new Vector3(high, half, 0) / run;
            foreach (int s in new[] { -1, 1 })
                for (int r = 0; r < rows; r++)
                {
                    int row = r; // every row lies over the one below
                    clay.Net(Matrix4x4.identity, "#B85C3A", 2, cols, false, (i, k) => { float u = (row + i * 0.56f) / rows, a = k / 6f * Mathf.PI * 2, t1 = Mathf.Floor(k / 6f + 0.5f), odd = Mathf.PerlinNoise(t1 * 7.3f + 3, row * 9.1f + s * 5 + 30) - 0.5f, lift = 0.075f * Mathf.Cos(a) + (2 - i) * (0.035f + odd * 0.05f) + 0.07f - 0.05f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(k / (float)cols)) * u; u += odd * (i == 0 ? 0.045f : 0.012f) * (row > 0 ? 1 : 0.3f); return new Vector3(s * (half * (1 - u) + up.x * lift), b.H - 0.12f + high * u + up.y * lift, s < 0 ? over + k / 6f * wave : over + long1 - k / 6f * wave); },
                        (q, c) => { int tile = Mathf.FloorToInt((q.z - over) / wave + 0.5f); float n = Mathf.PerlinNoise(tile * 3.7f + 11, row * 5.3f + s * 9 + 40), deep = Mathf.Cos((q.z - over) / wave * Mathf.PI * 2) * 0.5f + 0.5f; c = Color.Lerp(c, Shapes.Hex(n > 0.66f ? "#B06E4C" : n > 0.56f ? "#A65C40" : n < 0.3f ? "#643629" : n < 0.4f ? "#80402D" : "#964C35").linear, 0.85f); float soot = Mathf.PerlinNoise(q.z * 0.55f + s * 20 + 50, row * 0.33f + 9), moss = Mathf.PerlinNoise(q.z * 0.8f + s * 11 + 80, row * 0.5f + 70); c = Sculpt.Tone(c, Mathf.Lerp(0.62f, 1.1f, Mathf.InverseLerp(0.25f, 0.65f, soot))); c = Color.Lerp(c, Shapes.Hex("#6E6E42").linear, Mathf.Clamp01(moss * 3.2f - 2.3f) * (b.Age == 0 ? 0 : 0.5f)); c = Sculpt.Tone(c, Mathf.Lerp(0.5f, 1.12f, deep)); c.a = 0; return c; });
                }
            for (float z = over; z < over + long1 - 0.1f; z += 0.42f) clay.Round(Sculpt.At(0, b.H + high + 0.02f, z, 90), clay.Pick("#A3553A", "#B4694A", "#85402C", "#8E4A34"), 10, 0.9f, false, null, 0, 360, new Vector2(0.15f, 0), new Vector2(0.19f, 0.46f), new Vector2(0, 0.46f));
            clay.Put("Черепица", g);
            // White stone at the corners, under the roof and around the door.
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 6; i++) edge.Box(Sculpt.At(s * (b.W / 2 + 0.03f), 0.3f + i * 0.58f, 0.03f), new Vector3(i % 2 == 0 ? 0.7f : 0.46f, 0.54f, 0.5f), "#DDD5C6", 0, 0.03f);
                edge.Box(Sculpt.At(s * (half / 2), b.H + high / 2 - 0.16f, -0.42f, 0, 0, -s * Mathf.Atan2(high, half) * Mathf.Rad2Deg), new Vector3(run, 0.2f, 0.12f), "#E4DCCB", 0, 0.02f);
            }
            edge.Box(Sculpt.At(0, 0.16f, -0.05f), new Vector3(b.W + 0.3f, 0.32f, 0.5f), "#CFC6B4", 0, 0.03f); edge.Put("Белый камень", g);
        }

        /// <summary>A white church in the middle of the town and, on the hill behind, the tents of the gold miners. Only for the eye.</summary>
        void Behind(Shop parish)
        {
            var g = Shapes.Group("Церковь", transform, church); roofs.Add(g); Plot1(church, 7.5f, -3.5f, 10); Register(parish, Place.Add(g, parish.name, new Vector3(0, 5, 4), new Vector3(7.4f, 10, 11.5f)), 5.5f); paths.ShutBox(church + new Vector3(0, 0, 3.5f), 3.4f, 6); var wood = new Sculpt(Kind.Old, 201); var dark = new Sculpt(Kind.Plain, 202); string[] white = { "#E9E2D2", "#DDD5C4", "#EFE9DB" }, roof = { "#5F4A38", "#6E5139", "#7A6650", "#55493E" }; const string trim = "#F4EEDF";
            var base1 = new Sculpt(Kind.Rubble, 203); base1.Box(Sculpt.At(0, -0.45f, 4.5f), new Vector3(6.3f, 1.3f, 9.3f), "#9A8F82"); base1.Box(Sculpt.At(0, -0.45f, -0.6f), new Vector3(2.6f, 1.3f, 2.6f), "#9A8F82"); base1.Put("Основание", g);
            for (float y = 0.3f; y < 4; y += 0.3f) { wood.Box(Sculpt.At(0, y, 0, 5), new Vector3(6, 0.33f, 0.07f), wood.Pick(white), 0.003f, -1, Vector3.right); wood.Box(Sculpt.At(0, y, 9, -5), new Vector3(6, 0.33f, 0.07f), wood.Pick(white), 0.003f, -1, Vector3.right); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * 3, y, 4.5f, 0, 0, s * 5), new Vector3(0.05f, 0.33f, 9), wood.Pick(white), 0.003f); }
            for (float y = 4; y < 7; y += 0.3f) foreach (float z in new[] { 0f, 9 }) wood.Box(Sculpt.At(0, y, z, z > 0 ? -5 : 5), new Vector3(6 * (1 - (y - 4) / 3.1f), 0.33f, 0.07f), wood.Pick(white), 0.003f, -1, Vector3.right);
            foreach (int s in new[] { -1, 1 })
            {
                for (int r = 0; r < 13; r++) { float k = (r + 0.35f) / 13; for (float z = -0.45f - wood.R(0, 0.2f), one; z < 9.3f; z += one) { one = wood.R(0.28f, 0.46f); wood.Box(Sculpt.At(s * 3.4f * (1 - k), 3.75f + 3.45f * k + 0.05f, z + one / 2, wood.R(-2.5f, 2.5f), wood.R(-3, 3), -s * 40 + wood.R(-2, 3)), new Vector3(0.62f, 0.045f, one - 0.015f), Weather(wood, roof, z, k, s, 7), 0.016f, 0, Vector3.right); } }
                foreach (float z in new[] { -0.55f, 9.4f }) wood.Box(Sculpt.At(s * 1.72f, 5.4f, z, 0, 0, -s * 45), new Vector3(4.95f, 0.24f, 0.09f), trim, 0, -1, Vector3.right); wood.Box(Sculpt.At(s * 3.02f, 2, -0.03f), new Vector3(0.2f, 4, 0.2f), trim); wood.Box(Sculpt.At(s * 0.13f, 7.25f, 4.4f, 0, 0, -s * 42), new Vector3(0.34f, 0.05f, 9.8f), "#55493E", 0, -1, Vector3.forward);
                // Tall windows with pointed tops and coloured glass.
                foreach (float z in new[] { 2f, 4.5f, 7 }) Lancet(Sculpt.At(s * 3.05f, 2.1f, z, 0, s > 0 ? -90 : 90)); Lancet(Sculpt.At(s * 2.05f, 2, -0.06f));
            }
            void Lancet(Matrix4x4 m)
            {
                string[] glass = { "#C7893A", "#9A3B32", "#3F6B73", "#6E8446", "#D2B25C" }; for (int i = 0; i < 9; i++) { float y = -0.85f + i * 0.2f, k = i < 6 ? 1 : Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((i - 5.2f) / 4, 2))); foreach (int q in new[] { -1, 1 }) dark.Box(m * Sculpt.At(q * 0.155f * k, y, 0), new Vector3(0.3f * k, 0.19f, 0.05f), glass[(i * 2 + (q > 0 ? 3 : 0)) % 5], 0, 0); }
                foreach (int q in new[] { -1, 1 }) { wood.Box(m * Sculpt.At(q * 0.36f, -0.35f, -0.03f), new Vector3(0.1f, 1.25f, 0.12f), trim); wood.Box(m * Sculpt.At(q * 0.19f, 0.62f, -0.03f, 0, 0, q * 27), new Vector3(0.1f, 0.85f, 0.12f), trim); } wood.Box(m * Sculpt.At(0, -0.98f, -0.06f), new Vector3(0.95f, 0.1f, 0.2f), trim); wood.Box(m * Sculpt.At(0, -0.1f, -0.03f), new Vector3(0.04f, 1.7f, 0.05f), trim);
            }
            // The tower: closed below, open above, and the bell is seen from all sides.
            const float floor1 = 7.4f, top1 = 9.9f, tz = -0.6f;
            for (float y = 0.3f; y < floor1; y += 0.3f) foreach (int s in new[] { -1, 1 }) { wood.Box(Sculpt.At(0, y, tz + s * 1.1f, s * -5), new Vector3(2.2f, 0.33f, 0.06f), wood.Pick(white), 0.003f, -1, Vector3.right); wood.Box(Sculpt.At(s * 1.1f, y, tz, 0, 0, s * 5), new Vector3(0.06f, 0.33f, 2.2f), wood.Pick(white), 0.003f, -1, Vector3.forward); }
            wood.Box(Sculpt.At(0, floor1 + 0.05f, tz), new Vector3(2.7f, 0.16f, 2.7f), trim); wood.Box(Sculpt.At(0, floor1 - 0.12f, tz), new Vector3(2.5f, 0.18f, 2.5f), trim);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { wood.Box(Sculpt.At(a * 1.08f, floor1 / 2, tz + b * 1.08f), new Vector3(0.2f, floor1, 0.2f), trim); wood.Box(Sculpt.At(a, (floor1 + top1) / 2, tz + b), new Vector3(0.26f, top1 - floor1, 0.26f), trim); }
            for (int q = 0; q < 4; q++)
            {
                var side = Matrix4x4.Translate(new Vector3(0, 0, tz)) * Matrix4x4.Rotate(Quaternion.Euler(0, q * 90, 0)); wood.Box(side * Sculpt.At(0, floor1 + 0.62f, -1.02f), new Vector3(1.9f, 0.08f, 0.1f), trim); for (int i = -3; i <= 3; i++) wood.Box(side * Sculpt.At(i * 0.25f, floor1 + 0.36f, -1.02f), new Vector3(0.07f, 0.5f, 0.07f), trim);
                foreach (int s in new[] { -1, 1 }) wood.Box(side * Sculpt.At(s * 0.6f, top1 - 0.32f, -1.02f, 0, 0, s * 42), new Vector3(0.12f, 0.95f, 0.1f), trim); wood.Box(side * Sculpt.At(0, top1 - 0.06f, -1.02f), new Vector3(2.3f, 0.2f, 0.18f), trim);
                // The spire is covered with small shakes too.
                for (int r = 0; r < 15; r++) { float k = (r + 0.3f) / 15, wide = 2.9f * (1 - k); int n = Mathf.Max(1, Mathf.RoundToInt(wide / 0.34f)); for (int i = 0; i < n; i++) wood.Box(side * Sculpt.At((i + 0.5f) / n * wide - wide / 2, top1 + 0.1f + 4.4f * k, -1.45f * (1 - k) + wood.R(-0.015f, 0.015f), 19, 0, wood.R(-3, 3)), new Vector3(wide / n - 0.015f, 0.46f, 0.045f), Weather(wood, new[] { "#55656A", "#4B5A60", "#647478", "#5C6C6E" }, i * 0.5f + q * 9, k, 1, 3), 0.014f, 0, Vector3.up); }
            }
            wood.Box(Sculpt.At(0, top1 + 0.06f, tz), new Vector3(2.95f, 0.14f, 2.95f), trim); wood.Box(Sculpt.At(0, top1 + 5, tz), new Vector3(0.1f, 1.3f, 0.1f), trim); wood.Box(Sculpt.At(0, top1 + 5.25f, tz), new Vector3(0.66f, 0.1f, 0.1f), trim);
            wood.Post(Sculpt.At(0, top1 - 0.35f, tz, 0, 0, 90), 0.07f, 2, "#6E5139"); bell = Shapes.Group("Колокол", g, new Vector3(0, top1 - 0.3f, tz)); var brass = new Sculpt(Kind.Metal, 205);
            // A big polished bell on a wooden yoke: a wide lip, three raised belts, a crown with loops. The clapper swings late.
            Vector2[] shape = { new Vector2(0.56f, 0.02f), new Vector2(0.66f, 0), new Vector2(0.675f, 0.05f), new Vector2(0.6f, 0.15f), new Vector2(0.52f, 0.28f), new Vector2(0.455f, 0.46f), new Vector2(0.42f, 0.66f), new Vector2(0.395f, 0.84f), new Vector2(0.34f, 0.96f), new Vector2(0.22f, 1.03f), new Vector2(0.1f, 1.05f), new Vector2(0, 1.05f) };
            brass.Round(Sculpt.At(0, -1.3f, 0), "#F2BC52", 32, shape); brass.Round(Sculpt.At(0, -1.3f, 0), "#7A5A26", 24, new Vector2(0, 0.95f), new Vector2(0.3f, 0.9f), new Vector2(0.38f, 0.6f), new Vector2(0.48f, 0.25f), new Vector2(0.58f, 0.03f)); foreach (var (y, r, t1) in new[] { (0.1f, 0.635f, 0.018f), (0.33f, 0.5f, 0.014f), (0.37f, 0.488f, 0.011f), (0.8f, 0.402f, 0.014f), (0.84f, 0.397f, 0.011f) }) brass.Net(Sculpt.At(0, -1.3f + y, 0), "#FFD982", 32, 6, true, (i, k) => { float a = i / 32f * 2 * Mathf.PI, q = -k / 6f * 2 * Mathf.PI, w = r + t1 * Mathf.Cos(q); return new Vector3(Mathf.Sin(a) * w, t1 * Mathf.Sin(q), Mathf.Cos(a) * w); });
            for (int i = 0; i < 4; i++) brass.Box(Sculpt.At(0, -0.2f, 0, 0, i * 45) * Sculpt.At(0.07f, 0, 0), new Vector3(0.04f, 0.18f, 0.04f), "#D9A040", 0, 0.01f); brass.Put("Колокол", bell); var yoke = new Sculpt(Kind.Old, 209); yoke.Box(Sculpt.At(0, -0.07f, 0), new Vector3(1.05f, 0.17f, 0.17f), "#5B4634", 0, 0.03f); foreach (int s in new[] { -1, 1 }) yoke.Box(Sculpt.At(s * 0.36f, 0.05f, 0), new Vector3(0.24f, 0.12f, 0.13f), "#66503C", 0, 0.03f); yoke.Put("Ярмо", bell);
            clapper = Shapes.Group("Язык", bell, new Vector3(0, -0.4f, 0)); var tongue = new Sculpt(Kind.Metal, 210); tongue.Round(Sculpt.At(0, -1.06f, 0), "#3A332C", 10, new Vector2(0, 0), new Vector2(0.06f, 0.03f), new Vector2(0.095f, 0.12f), new Vector2(0.07f, 0.21f), new Vector2(0.025f, 0.28f), new Vector2(0.02f, 1.06f)); tongue.Put("Язык", clapper);
            // The door under a small roof, three steps and lamps.
            foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) wood.Box(Sculpt.At(s * (0.11f + i * 0.2f), 1.5f, tz - 1.16f), new Vector3(0.19f, 2.3f - i * 0.06f, 0.06f), wood.Pick("#7A3B2A", "#84432F", "#713425"), 0.004f, -1, Vector3.up); wood.Box(Sculpt.At(s * 0.68f, 1.5f, tz - 1.17f), new Vector3(0.14f, 2.45f, 0.14f), trim); wood.Box(Sculpt.At(s * 0.5f, 3.02f, tz - 1.55f, 0, 0, -s * 32), new Vector3(1.25f, 0.06f, 0.95f), "#55656A"); wood.Box(Sculpt.At(s * 0.8f, 2.65f, tz - 1.45f, 45), new Vector3(0.08f, 0.9f, 0.08f), trim); dark.Box(Sculpt.At(s * 0.06f, 1.5f, tz - 1.21f), new Vector3(0.03f, 0.2f, 0.04f), "#D9B45C"); }
            for (int i = 0; i < 3; i++) wood.Box(Sculpt.At(0, 0.22f - i * 0.16f, tz - 1.4f - i * 0.34f), new Vector3(2 + i * 0.2f, 0.16f, 0.42f), wood.Pick("#9A7A55", "#8B6A48"), 0.005f, -1, Vector3.right); wood.Round(Sculpt.At(0, 5.6f, tz - 1.13f, -90), trim, 20, new Vector2(0.52f, 0), new Vector2(0.52f, 0.06f), new Vector2(0.4f, 0.06f)); for (int i = 0; i < 6; i++) dark.Box(Sculpt.At(Mathf.Sin(i * 1.047f) * 0.2f, 5.6f + Mathf.Cos(i * 1.047f) * 0.2f, tz - 1.17f, 0, 0, -i * 60), new Vector3(0.22f, 0.36f, 0.03f), i % 2 == 0 ? "#3F6B73" : "#C7893A", 0, 0);
            for (int i = 0; i < 3; i++) Pigeon(dark, Sculpt.At(0, 7.32f, 3.2f + i * 0.5f, 0, i * 60 - 50)); wood.Put("Церковь", g); dark.Put("Окна", g);
            // A low white fence with a gate where the footpath comes.
            var pale = new Sculpt(Kind.Old, 206); void Pales(Vector3 a, Vector3 b) { int n = Mathf.RoundToInt((b - a).magnitude / 0.24f); var turn = Quaternion.LookRotation(Vector3.Cross(b - a, Vector3.up)); for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, (float)i / n); p.y = High(p.x, p.z); pale.Box(Matrix4x4.TRS(p + Vector3.up * 0.42f, turn * Quaternion.Euler(0, 0, pale.R(-3, 3)), Vector3.one), new Vector3(0.11f, 0.84f + pale.R(-0.04f, 0.04f), 0.03f), pale.Pick(white), 0.006f, -1, Vector3.up); if (i < n) { var q = Vector3.Lerp(a, b, (i + 1f) / n); q.y = High(q.x, q.z); foreach (float y in new[] { 0.25f, 0.62f }) pale.Box(Matrix4x4.TRS((p + q) / 2 + Vector3.up * y, Quaternion.LookRotation(q - p), Vector3.one), new Vector3(0.05f, 0.08f, (q - p).magnitude + 0.01f), "#DDD5C4", 0, 0); } } }
            foreach (int s in new[] { -1, 1 }) { Pales(On(s * 1.5f, 32.6f), On(s * 4.4f, 32.6f)); Pales(On(s * 4.4f, 32.6f), On(s * 4.4f, 42)); } pale.Put("Ограда", transform);
            // Flat stones lead to its steps, flowers on both sides.
            var step = new Sculpt(Kind.Stone, 207); for (int i = 0; i < 4; i++) for (int k = 0; k < 2 + i % 2; k++) { float x = (k - (1 + i % 2) / 2f) * 0.68f, z = 32.1f + i * 0.5f; step.Rock(Sculpt.At(x + step.R(-0.05f, 0.05f), High(x, z) - 0.06f, z + step.R(-0.04f, 0.04f), 0, step.R(-14, 14)), new Vector3(0.35f, 0.11f, 0.27f), step.Pick("#9A8F82", "#8F857A", "#A79C8E"), 0.1f); } step.Put("Плиты", transform);
            var beds = new Sculpt(Kind.Sprig, 208); for (int i = 0; i < 26; i++) { int s = i % 2 * 2 - 1; var spot = On(s * beds.R(1.6f, 4.1f), beds.R(33, 34)); Plants.Flower(beds, (Sprig)(8 + i % 5), spot, beds.R(0.3f, 0.5f)); blooms.Add(spot); } beds.Put("Цветы у церкви", transform);
            var canvas = new Sculpt(Kind.Canvas, 203); var poles = new Sculpt(Kind.Old, 204);
            foreach (var (x, z, turn, c) in new[] { (-30f, 69f, -12f, "#DCD0B6"), (-25.5f, 72, 20, "#CFC2A4"), (-18, 70.5f, 5, "#E2D8C0"), (-13.5f, 68.5f, -24, "#C9BC9C"), (-21, 75, 14, "#D6C9AC") })
            {
                Tent(canvas, poles, On(x, z), turn, c, (int)(x * -3));
            }
            canvas.Put("Палатки", transform); poles.Put("Колья", transform);
        }
    }

    public partial class Town
    {
        /// <summary>A tent that has stood here for years: the ridge hangs through, the walls are pulled by ropes, the low edge is brown with mud, patches and smoke stains above. One flap of the door is thrown back.</summary>
        void Tent(Sculpt canvas, Sculpt poles, Vector3 at, float turn, string hex, int own)
        {
            var m = Matrix4x4.TRS(at, Quaternion.Euler(0, turn, 0), Vector3.one); Plot1(at, 4.4f, -2.4f, 2.4f); const float half = 1.5f, tall = 2.15f, wall = 0.5f, long1 = 1.7f; const int rows = 14, cols = 18;
            Color mud = Shapes.Hex("#6E5238").linear, soot = Shapes.Hex("#4A3E32").linear, patch = Shapes.Hex("#A58B62").linear, pale = Shapes.Hex("#EFE6CF").linear;
            Color Worn(Vector3 p, Color c)
            {
                float big = Mathf.PerlinNoise(p.x * 0.9f + own, p.z * 0.9f + p.y * 0.7f + 9), fine = Mathf.PerlinNoise(p.x * 5 + own, p.y * 5 + p.z * 4), low = Mathf.Clamp01(1 - (p.y - at.y) / (0.35f + 0.5f * big)), top = Mathf.Clamp01((p.y - at.y - 1.5f) / 0.7f);
                var t = Color.Lerp(Sculpt.Tone(c, 0.72f + 0.45f * big), pale, Mathf.Clamp01(big * 2.2f - 1.3f) * 0.5f); t = Color.Lerp(t, soot, top * Mathf.Clamp01(fine * 1.8f - 0.4f) * 0.55f); t = Color.Lerp(t, mud, low * (0.6f + 0.4f * fine)); t.a = 0; return t;
            }
            // u goes from the low edge over the ridge to the other low edge, v along the tent.
            Vector3 Roof(float u, float v)
            {
                float s = Mathf.Sign(u), a = Mathf.Abs(u), z = v * long1, mid = 1 - v * v, hang = 0.17f * mid; if (a > 0.8f) { float k = (a - 0.8f) / 0.2f; return new Vector3(s * (half + 0.06f * k + 0.05f * Mathf.Sin(v * 11 + own) * k), wall * (1 - k) + 0.02f - 0.06f * mid * (1 - k), z); }
                float q = a / 0.8f; return new Vector3(s * half * q, Mathf.Lerp(tall - hang, wall - 0.06f * mid, q) - 0.13f * Mathf.Sin(q * Mathf.PI) * (0.55f + 0.45f * mid) - 0.018f * Mathf.Sin(v * 17 + q * 5 + own) * q, z);
            }
            canvas.Net(m, hex, rows * 2, cols, false, (r, k) => Roof(r / (float)rows - 1, k / (float)cols * 2 - 1), Worn);
            for (int i = 0; i < 2; i++) { float u0 = (i == 0 ? -1 : 1) * canvas.R(0.25f, 0.55f), v0 = canvas.R(-0.6f, 0.4f); canvas.Net(m, i == 0 ? "#A58B62" : "#8E8468", 4, 4, false, (r, k) => Roof(u0 + (r / 4f - 0.5f) * 0.2f, v0 + (k / 4f - 0.5f) * 0.26f) + new Vector3(Mathf.Sign(u0) * 0.02f, 0.02f, 0), Worn); }
            float Edge(float y) => y < wall ? half : half * (1 - (y - wall) / (tall - wall)); // the back wall is whole, the front one is two flaps
            canvas.Net(m, hex, 8, 10, false, (r, k) => { float y = r / 8f * tall; return new Vector3((k / 5f - 1) * Edge(y), y, long1 - 0.04f + 0.05f * Mathf.Sin(k * 1.9f + own) * (1 - r / 8f)); }, Worn);
            canvas.Net(m, hex, 8, 6, false, (r, k) => { float y = r / 8f * tall; return new Vector3(Mathf.Lerp(1, 0.04f, k / 6f) * Edge(y), y, -long1 + 0.04f + 0.04f * Mathf.Sin(k * 2.1f) * (1 - r / 8f)); }, Worn);
            canvas.Net(m, "#B5A683", 8, 6, false, (r, k) => { float y = r / 8f * tall, e = Edge(y), low = 1 - r / 8f, q = 1 - k / 6f; return new Vector3(-e + q * e * (1 - 0.62f * low), y, -long1 - 0.4f * Mathf.Sin(q * 2.4f) * low); }, Worn);
            foreach (int s in new[] { -1, 1 }) { poles.Post(m * Sculpt.At(0, 1.2f, s * (long1 - 0.05f), 0, 0, s * 2), 0.045f, 2.5f, "#8B6A48"); foreach (float v in new[] { -0.95f, 0, 0.95f }) { Vector3 a = m.MultiplyPoint3x4(new Vector3(s * half, wall, v * long1)), b = m.MultiplyPoint3x4(new Vector3(s * (half + 0.95f), 0.06f, v * long1 * 1.1f)); poles.Box(Matrix4x4.TRS((a + b) / 2, Quaternion.LookRotation(b - a), Vector3.one), new Vector3(0.018f, 0.018f, (b - a).magnitude), "#CDBB94", 0, 0); poles.Box(Matrix4x4.Translate(b) * Sculpt.At(0, 0.05f, 0, 0, 0, s * -18), new Vector3(0.05f, 0.3f, 0.05f), "#6E5139"); } }
            Shapes.Thing(own % 2 == 0 ? "Crate" : "Barrel2", transform, m.MultiplyPoint3x4(new Vector3(-1.1f, 0, -long1 - 0.7f)), own * 30, 1);
        }

        static void Pigeon(Sculpt s, Matrix4x4 m)
        {
            string coat = s.Pick("#8A8F96", "#6E747C", "#B7B2A8"); s.Round(m * Sculpt.At(0, 0.02f, -0.12f, 68), coat, 8, 0.85f, false, null, 0, 360, new Vector2(0, -0.1f), new Vector2(0.03f, -0.02f), new Vector2(0.075f, 0.1f), new Vector2(0.07f, 0.18f), new Vector2(0, 0.26f)); s.Round(m * Sculpt.At(0, 0.1f, 0.1f), "#4F6B66", 7, new Vector2(0.045f, 0), new Vector2(0.032f, 0.06f), new Vector2(0.036f, 0.1f), new Vector2(0, 0.14f)); s.Box(m * Sculpt.At(0, 0.19f, 0.145f), new Vector3(0.012f, 0.012f, 0.04f), "#3A3430", 0, 0);
        }

        /// <summary>A big carved thing instead of a word: a revolver, a boot, a mortar with a pestle. It hangs from the zero point.</summary>
        /// <summary>The colour of one shake: years of sun and rain go in patches over the roof, moss sits low, here and there is a new pale board.</summary>
        /// <summary>Paint that the sun has eaten: paler and greyer.</summary>
        static string Faded(string hex, float much) { var c = Shapes.Hex(hex); float g = c.grayscale; return "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(c, new Color(Mathf.Lerp(g, 0.62f, 0.4f) * 1.04f, Mathf.Lerp(g, 0.58f, 0.4f), Mathf.Lerp(g, 0.52f, 0.4f) * 0.94f), much)); }

        static string Weather(Sculpt s, string[] tones, float z, float up, int side, int seed, int age = 1)
        {
            float old = Mathf.PerlinNoise(z * 0.42f + seed * 3.1f + side * 17 + 40, up * 2.6f + seed), moss = Mathf.PerlinNoise(z * 0.9f + seed * 5.3f + side * 29 + 90, up * 4 + 11) - up * 0.16f;
            if (age == 0) return "#" + ColorUtility.ToHtmlStringRGB(Sculpt.Tone(Shapes.Hex(s.Pick(tones)), s.R(0.9f, 1.08f)));
            var c = Shapes.Hex(s.R(0, 1) < 0.025f ? "#A08A66" : s.R(0, 1) < 0.05f ? "#4A3E32" : s.Pick(tones)); c = Sculpt.Tone(c, Mathf.Lerp(0.7f, 1.1f, Mathf.InverseLerp(0.25f, 0.72f, old)) * s.R(0.9f, 1.08f)); if (age == 2 && seed % 2 == 0) c = Color.Lerp(c, Shapes.Hex("#66693F"), Mathf.Clamp01(moss * 4 - 2.3f) * s.R(0.3f, 0.7f)); return "#" + ColorUtility.ToHtmlStringRGB(c);
        }

        static void Token(Sculpt s, string id)
        {
            switch (id)
            {
                case "guns":
                    var m = Sculpt.At(-0.1f, -0.52f, 0); s.Box(m * Sculpt.At(-0.5f, 0.06f, 0), new Vector3(0.95f, 0.12f, 0.1f), "#3D444A", 0, 0.03f); s.Box(m * Sculpt.At(-0.92f, 0.15f, 0), new Vector3(0.05f, 0.07f, 0.03f), "#D9B45C"); s.Round(m * Sculpt.At(0.24f, 0, 0, 0, 0, 90), "#5A646B", 10, new Vector2(0, 0), new Vector2(0.15f, 0), new Vector2(0.15f, 0.32f), new Vector2(0, 0.32f)); s.Box(m * Sculpt.At(0.2f, 0.02f, 0), new Vector3(0.42f, 0.28f, 0.1f), "#3D444A", 0, 0.03f); s.Box(m * Sculpt.At(0.47f, -0.24f, 0, 0, 0, 24), new Vector3(0.2f, 0.52f, 0.14f), "#8A4A2A", 0, 0.05f); s.Box(m * Sculpt.At(0.44f, 0.2f, 0, 0, 0, -30), new Vector3(0.07f, 0.18f, 0.05f), "#3D444A");
                    for (int i = 0; i < 9; i++) { float a = Mathf.PI * (1 + i / 8f); s.Box(m * Sculpt.At(0.16f + Mathf.Cos(a) * 0.14f, -0.12f + Mathf.Sin(a) * 0.14f, 0, 0, 0, a * Mathf.Rad2Deg), new Vector3(0.025f, 0.07f, 0.04f), "#D9B45C", 0, 0); } break;
                case "tanner":
                    s.Round(Sculpt.At(0.06f, -1.02f, 0), "#9C5A2E", 14, 0.72f, false, null, 0, 360, new Vector2(0.17f, 0), new Vector2(0.15f, 0.14f), new Vector2(0.14f, 0.28f), new Vector2(0.19f, 0.55f), new Vector2(0.21f, 0.8f), new Vector2(0.22f, 0.82f), new Vector2(0.17f, 0.82f)); s.Round(Sculpt.At(0.12f, -0.98f, 0, 0, 0, 90), "#8A4A26", 12, 0.85f, false, null, 0, 360, new Vector2(0, -0.06f), new Vector2(0.13f, 0.02f), new Vector2(0.14f, 0.2f), new Vector2(0.115f, 0.38f), new Vector2(0.06f, 0.52f), new Vector2(0, 0.55f));
                    s.Box(Sculpt.At(-0.14f, -1.12f, 0), new Vector3(0.56f, 0.04f, 0.2f), "#2E1C17", 0, 0.01f); s.Box(Sculpt.At(0.12f, -1.15f, 0), new Vector3(0.16f, 0.1f, 0.19f), "#2E1C17", 0, 0.01f); s.Round(Sculpt.At(0.06f, -0.34f, 0), "#D9B45C", 14, 0.72f, false, null, 0, 360, new Vector2(0.225f, 0), new Vector2(0.235f, 0.06f), new Vector2(0.225f, 0.12f)); break;
                case "books":
                    // An open book and a white quill.
                    foreach (int q in new[] { -1, 1 }) { var leaf1 = Sculpt.At(q * 0.19f, -0.52f, 0, 0, 0, q * 14); s.Box(leaf1, new Vector3(0.4f, 0.52f, 0.05f), "#7E2F28", 0, 0.01f); foreach (int z in new[] { -1, 1 }) { s.Box(leaf1 * Sculpt.At(0, 0.012f, z * 0.03f), new Vector3(0.35f, 0.47f, 0.03f), "#EFE4C6", 0, 0.01f); for (int i = 0; i < 6; i++) s.Box(leaf1 * Sculpt.At(0, 0.17f - i * 0.065f, z * 0.0465f), new Vector3(i == 5 ? 0.14f : 0.26f, 0.014f, 0.002f), "#5A4A3A", 0, 0); } }
                    s.Round(Sculpt.At(0.06f, -1.12f, 0, 0, 0, -24), "#D9CFB8", 6, new Vector2(0.004f, 0), new Vector2(0.012f, 0.1f), new Vector2(0.008f, 1.02f), new Vector2(0, 1.04f)); s.Net(Sculpt.At(0.06f, -1.12f, 0, 0, 0, -24), "#F6F1E4", 12, 8, true, (r, k) => { float u = r / 12f, a = k / 8f * 2 * Mathf.PI, w = 0.1f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.7f)), 0.7f); return new Vector3(Mathf.Sin(a) * w * (Mathf.Sin(a) > 0 ? 1.15f : 0.7f) + 0.05f * u * u, 0.24f + u * 0.84f, Mathf.Cos(a) * 0.014f); }); break;
                default:
                    // A mortar hewn of grey stone: low, wide, thick, with two ears, and a heavy pestle in it.
                    s.Round(Sculpt.At(0, -1.06f, 0), "#8C8B88", 24, 1, false, v => v * (1 + 0.012f * Mathf.Sin(v.x * 31) * Mathf.Cos(v.y * 27 + v.z * 19)), 0, 360, new Vector2(0, 0), new Vector2(0.24f, 0), new Vector2(0.265f, 0.03f), new Vector2(0.27f, 0.07f), new Vector2(0.3f, 0.12f), new Vector2(0.345f, 0.24f), new Vector2(0.365f, 0.36f), new Vector2(0.37f, 0.43f), new Vector2(0.355f, 0.455f), new Vector2(0.3f, 0.455f), new Vector2(0.28f, 0.42f), new Vector2(0.25f, 0.28f), new Vector2(0.15f, 0.17f), new Vector2(0, 0.15f));
                    foreach (int q in new[] { -1, 1 }) { s.Box(Sculpt.At(q * 0.385f, -0.68f, 0), new Vector3(0.11f, 0.13f, 0.17f), "#858481", 0.008f, 0.03f); s.Box(Sculpt.At(q * 0.27f, -0.36f, 0, 0, 0, q * 30), new Vector3(0.018f, 0.52f, 0.018f), "#4B4B4B", 0, 0); }
                    s.Round(Sculpt.At(-0.06f, -0.84f, 0, 0, 0, -27), "#A3A19C", 14, new Vector2(0, -0.02f), new Vector2(0.07f, 0), new Vector2(0.088f, 0.06f), new Vector2(0.075f, 0.15f), new Vector2(0.05f, 0.27f), new Vector2(0.048f, 0.46f), new Vector2(0.066f, 0.56f), new Vector2(0.06f, 0.62f), new Vector2(0, 0.645f)); break;
            }
        }

        /// <summary>What is behind and between the houses: little sheds, firewood, vegetable beds, fences.</summary>
        void Backyards()
        {
            var wood = new Sculpt(Kind.Old, 221); var soil = new Sculpt(Kind.Plain, 222); var leaf = new Sculpt(Kind.Leaf, 223); string[] old = { "#8B7B66", "#7A6650", "#938877", "#6E5139" }; var fire = new Sculpt(Kind.Bark, 224); var cuts = new Sculpt(Kind.Plain, 225);
            foreach (var (x, z, turn) in new[] { (-48.6f, 22.4f, 10f), (-19, 22.8f, -8), (8.4f, 22.6f, 12), (34, 22.6f, -6), (-55.5f, 46.6f, 6), (-24, 45.6f, -10), (24, 45.6f, 8), (-62.5f, 62, 5), (-6.5f, 62.4f, -9), (53.5f, 62.2f, 7), (-58.6f, 22.2f, -7), (-37.6f, 22.6f, 9), (-10.4f, 22.7f, 5), (26.6f, 22.9f, -11), (58.8f, 22.3f, 8), (-64.5f, 45.2f, -6), (-36.8f, 44.8f, 11), (43.6f, 45.4f, -8), (56.8f, 45, 6), (68.6f, 45.3f, -5), (-47.8f, 62.3f, 8), (-30.5f, 62.2f, -6), (22.4f, 62.6f, 10), (28.4f, 62.4f, -8), (64.4f, 62, 6) })
            {
                var m = Matrix4x4.TRS(On(x, z), Quaternion.Euler(0, turn, 0), Vector3.one); Plot1(On(x, z), 1.5f, -0.8f, 0.8f); for (int q = 0; q < 4; q++) for (int i = 0; i < 5; i++) wood.Box(m * Matrix4x4.Rotate(Quaternion.Euler(0, q * 90, 0)) * Sculpt.At(-0.52f + i * 0.26f, 1.05f, -0.64f), new Vector3(0.25f, 2.1f + (i % 2) * 0.03f, 0.04f), wood.Pick(old), 0.006f, -1, Vector3.up);
                for (int i = 0; i < 4; i++) wood.Box(m * Sculpt.At(-0.63f + i * 0.42f, 2.25f, 0, 12), new Vector3(0.43f, 0.05f, 1.75f), wood.Pick(old), 0.01f, -1, Vector3.forward); soil.Round(m * Sculpt.At(0, 1.6f, -0.67f, -90), "#1E1612", 12, new Vector2(0.11f, 0), new Vector2(0, 0.01f)); wood.Box(m * Sculpt.At(0, 1.15f, -0.68f, 0, 0, 52), new Vector3(1.5f, 0.1f, 0.03f), "#6E5139");
            }
            foreach (var (x, z, turn, n) in new[] { (-29f, 20.2f, 3f, 11), (1.6f, 20.2f, -4, 12), (22, 20, 4, 10), (-44.2f, 20.4f, 2, 8), (45, 20.2f, -3, 9), (14, 43.6f, 3, 9), (37, 43.4f, -5, 9), (-52.6f, 56, 88, 8), (6, 58, 84, 8), (33, 57.6f, 92, 8) })
            {
                var m = Matrix4x4.TRS(On(x, z), Quaternion.Euler(0, turn, 0), Vector3.one); Plot1(On(x, z), Mathf.Abs(turn) > 45 ? 1.1f : n * 0.24f, Mathf.Abs(turn) > 45 ? -n * 0.12f : -0.6f, Mathf.Abs(turn) > 45 ? n * 0.12f : 0.6f); for (int r = 0; r < 4; r++) for (int i = 0; i < n - r % 2; i++) fire.Log(m * Sculpt.At((i - n / 2f + 0.5f + r % 2 * 0.5f) * 0.22f, 0.12f + r * 0.19f, wood.R(-0.07f, 0.07f), 90, wood.R(-3, 3)), wood.R(0.085f, 0.115f), wood.R(0.84f, 1.02f), wood.Pick("#6E5139", "#7A5A3C", "#857B6D"), cuts, wood.Pick("#D8B67E", "#C79E68", "#B08A5A"), 3, 9);
            }
            // Beds with cabbage and corn behind the grocery and the smithy.
            foreach (var (x, z, turn, corn) in new[] { (54f, 20.6f, 2f, false), (-34, 21, 4, true), (-17.5f, 57.8f, 0, true), (44, 60.5f, 4, false), (-41.2f, 57.4f, -3, false), (-57.6f, 44.4f, 2, false), (49.8f, 44.6f, -3, true), (63, 44.4f, 3, false), (-63.4f, 56.6f, -2, true), (-28.6f, 64.4f, 3, false), (36.8f, 64.6f, -3, true), (61.6f, 58.4f, 2, false), (-50.6f, 64.8f, 4, false) })
            {
                var m = Matrix4x4.TRS(On(x, z), Quaternion.Euler(0, turn, 0), Vector3.one); Plot1(On(x, z), 4.4f, -1.6f, 1.6f);
                for (int r = 0; r < 3; r++) { soil.Net(m * Sculpt.At(0, 0, (r - 1) * 1.05f), "#5A3A26", 20, 6, false, (i, k) => { float q = k / 6f * Mathf.PI, u = (i / 20f - 0.5f) * 4; return new Vector3(u, Mathf.Sin(q) * (0.17f + 0.04f * Mathf.Sin(u * 7 + r)) - 0.04f, -Mathf.Cos(q) * 0.36f); }); for (int i = 0; i < (corn ? 9 : 7); i++) { var at = new Vector3((i + 0.5f) / (corn ? 9 : 7) * 3.7f - 1.85f, 0.12f, (r - 1) * 1.05f); if (corn) for (int k = 0; k < 7; k++) { float a = k * 2.4f, y = 0.1f + k * 0.17f; leaf.Leaf(m.MultiplyPoint3x4(at + Vector3.up * y), m.MultiplyPoint3x4(at + new Vector3(Mathf.Cos(a) * 0.34f, y + 0.24f, Mathf.Sin(a) * 0.34f)), 0.07f, 0.02f, Vector3.up, "#4F6B2E", "#8FA64C", 0.1f, 0.4f); } else for (int k = 0; k < 11; k++) { float a = k * 2.4f, far = 0.1f + k * 0.014f; leaf.Leaf(m.MultiplyPoint3x4(at), m.MultiplyPoint3x4(at + new Vector3(Mathf.Cos(a) * far, 0.24f - k * 0.014f, Mathf.Sin(a) * far)), 0.17f, 0.03f, Vector3.up, "#5E7F4A", "#A9BE78", 0, 0.05f); } } }
            }
            // Old rail fences at the back.
            foreach (var (a, b) in new[] { (On(-62, 25), On(-43.6f, 25)), (On(-39.6f, 25), On(-17.4f, 25)), (On(-13.4f, 25), On(14.3f, 25)), (On(18.3f, 25), On(38.5f, 25)), (On(42.5f, 25), On(62, 25)), (On(-66, 46.4f), On(-37, 46.4f)), (On(10, 46.4f), On(29.6f, 46.4f)), (On(34, 46.4f), On(66, 46.4f)), (On(-66, 63.4f), On(-20, 63.4f)), (On(20, 63.4f), On(66, 63.4f)) })
            {
                var m = (a + b) / 2; Rails(wood, new[] { new Vector2(a.x, a.z), new Vector2((a.x + m.x) / 2, m.z + wood.R(-0.3f, 0.3f)), new Vector2(m.x, m.z + wood.R(-0.3f, 0.3f)), new Vector2((b.x + m.x) / 2, m.z + wood.R(-0.3f, 0.3f)), new Vector2(b.x, b.z) }, false, 0.98f, 2, 221, old);
            }
            fire.Put("Дрова", transform); cuts.Put("Спилы", transform); wood.Put("Задворки", transform); soil.Put("Грядки", transform); leaf.Put("Овощи на грядках", transform);
        }
    }

    /// <summary>A hen that walks about and pecks. It only makes the street alive.</summary>
    public class Hen : MonoBehaviour
    {
        Vector3 home, goal; float wait, step, own; Transform neck, head, body; readonly Transform[] hips = new Transform[2], feet = new Transform[2]; System.Func<Vector3, bool> free;

        public static void Make(Transform parent, Vector3 at, int coat, int seed, System.Func<Vector3, bool> free)
        {
            var g = Shapes.Group("Курица", parent, at, seed * 71); g.localScale = Vector3.one * (0.95f + seed % 3 * 0.06f); var h = g.gameObject.AddComponent<Hen>(); h.home = h.goal = at; h.free = free; h.wait = seed * 0.7f; h.own = seed * 1.9f;
            var b = new Beast(g, "hen", Kind.Feather, coat, ("Neck", "Body"), ("Head", "Neck"), ("FootL", "HipL"), ("FootR", "HipR")); h.body = b.Bone("Body"); h.neck = b.Bone("Neck"); h.head = b.Bone("Head"); for (int i = 0; i < 2; i++) { h.hips[i] = b.Bone("Hip" + "LR"[i]); h.feet[i] = b.Bone("Foot" + "LR"[i]); } h.rest = h.neck.localPosition;
        }
        Vector3 rest;

        void Update()
        {
            var to = goal - transform.localPosition; to.y = 0; bool walks = to.magnitude > 0.05f;
            if (walks) { step += Time.deltaTime * 9; transform.localPosition += to.normalized * (0.55f * Time.deltaTime); transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to), 6 * Time.deltaTime); }
            else if ((wait -= Time.deltaTime) < 0) { wait = Random.Range(1.5f, 6); var a = Random.insideUnitCircle * 2.4f; var next = home + new Vector3(a.x, 0, a.y); if (free(next)) goal = next; }
            // Pecks a few times, then looks around in short jerks. A walking hen keeps the head still and the body catches up.
            float t = Time.time + own, peck = walks ? 0 : Mathf.Sin(t * 1.3f) > 0.35f ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 6)) : 0, look = walks || peck > 0 ? 0 : (Mathf.PerlinNoise(Mathf.Floor(t * 1.1f) * 3.7f, own) - 0.5f) * 150, soft = 12 * Time.deltaTime, nod = walks ? Mathf.Repeat(step / Mathf.PI, 1) : 0.5f;
            body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(peck * 34, 0, walks ? Mathf.Sin(step) * 4 : 0), soft); neck.localRotation = Quaternion.Slerp(neck.localRotation, Quaternion.Euler(peck * 62, 0, 0), soft); head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(-peck * 30, look, look * 0.1f), soft * 1.6f);
            neck.localPosition = rest + new Vector3(0, 0, (nod < 0.3f ? nod / 0.3f : 1 - (nod - 0.3f) / 0.7f) * 0.026f - 0.013f);
            for (int i = 0; i < 2; i++) { float p = step + i * Mathf.PI, up = walks ? Mathf.Max(0, Mathf.Cos(p)) : 0; hips[i].localRotation = Quaternion.Slerp(hips[i].localRotation, Quaternion.Euler(walks ? -Mathf.Sin(p) * 28 - up * 14 : 0, 0, 0), soft * 1.5f); feet[i].localRotation = Quaternion.Slerp(feet[i].localRotation, Quaternion.Euler(walks ? Mathf.Sin(p) * 28 + up * 40 : 0, 0, 0), soft * 1.5f); }
        }
    }
}
