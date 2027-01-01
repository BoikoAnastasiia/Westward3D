using UnityEngine;
using Westward.Rules;

namespace Westward
{
    public enum Front { Square, Stepped, Cornice, Gable, Barn, Adobe }
    public enum Porch { Boards, Stripes, Balcony, None }

    /// <summary>One house of the town: every trade has its own walls, roof, windows and porch. The front looks to -z of the group.</summary>
    public partial class Town
    {
        class Plot
        {
            public float W, H, Deep = 7, Rise = 1.05f, Eave = 2.95f; public string Colour, Trim; public Front Front; public Porch Porch; public Kind Walls = Kind.Wood; public bool Upright;
            public string[] Signs; public string[] Shingles = { "#6E5139", "#7A6650", "#5F4A38", "#857B6D" };
            /// <summary>The top of the front wall.</summary>
            public float Top => Front == Front.Cornice ? H + 1.9f : Front == Front.Square || Front == Front.Stepped ? H + 1.5f : Front == Front.Adobe ? H + 0.45f : H;
            public float Peak => Front == Front.Gable || Front == Front.Barn ? H + Rise : Top + (Front == Front.Stepped || Front == Front.Cornice ? 1.05f : 0);
        }

        static Plot PlotOf(string id) => id switch
        {
            "mason" => new Plot { W = 7.4f, H = 3, Rise = 1.9f, Colour = "#A9998A", Trim = "#6E5139", Front = Front.Gable, Porch = Porch.None, Walls = Kind.Rubble, Signs = new[] { "brick", "stone" }, Shingles = new[] { "#8A4A34", "#9A5640", "#7C4230" } },
            "smith" => new Plot { W = 8, H = 3.5f, Rise = 2.1f, Colour = "#6B5440", Trim = "#4B3A2C", Front = Front.Barn, Porch = Porch.None, Upright = true, Signs = new[] { "nails", "metal" } },
            "saloon" => new Plot { W = 10, H = 6.4f, Deep = 8, Colour = "#A8503A", Trim = "#EAD9B4", Front = Front.Cornice, Porch = Porch.Balcony, Signs = new[] { "whiskey", "money", "whiskey" } },
            "grocery" => new Plot { W = 8.4f, H = 3.9f, Colour = "#8FA07C", Trim = "#EFE2C2", Front = Front.Stepped, Porch = Porch.Stripes, Eave = 2.8f, Signs = new[] { "food", "flour" } },
            "guns" => new Plot { W = 6.4f, H = 4.6f, Deep = 8, Colour = "#54697A", Trim = "#E4D8BE", Front = Front.Square, Porch = Porch.Boards, Eave = 3.15f, Signs = new[] { "revolver", "knife" } },
            "carpenter" => new Plot { W = 8.2f, H = 3.6f, Deep = 8.4f, Rise = 2.6f, Colour = "#B98A54", Trim = "#7A5A3C", Front = Front.Barn, Porch = Porch.None, Upright = true, Signs = new[] { "board", "wood" }, Shingles = new[] { "#938877", "#857B6D", "#A09580" } },
            "tanner" => new Plot { W = 7.6f, H = 3.2f, Colour = "#C9A27C", Trim = "#6E4A30", Front = Front.Adobe, Porch = Porch.Boards, Eave = 2.65f, Walls = Kind.Plain, Signs = new[] { "hide", "leather" } },
            "chemist" => new Plot { W = 6, H = 4.9f, Rise = 2.3f, Colour = "#E2D8C2", Trim = "#4F7365", Front = Front.Gable, Porch = Porch.Boards, Eave = 2.8f, Signs = new[] { "antidote", "medkit" }, Shingles = new[] { "#55656A", "#4B5A60", "#647478" } },
            _ => new Plot { W = 7.6f, H = 4.3f, Colour = "#9C4B36", Trim = "#D9CDB8", Front = Front.Cornice, Porch = Porch.None, Walls = Kind.Brick, Signs = new[] { "money", "money" } }
        };

        void House(Shop shop, Vector3 at, float turn)
        {
            var b = PlotOf(shop.id); float w = b.W, h = b.H, deep = b.Deep, top = b.Top; string colour = b.Colour, trim = b.Trim;
            var g = Shapes.Group(shop.name, transform, at, turn); int seed = shop.id.Length * 31 + shop.id[0];
            var wood = new Sculpt(Kind.Wood, seed); var wall = new Sculpt(b.Walls, seed + 1); var dark = new Sculpt(Kind.Plain, seed + 2); var cloth = new Sculpt(Kind.Cloth, seed + 3);
            bool gable = b.Front == Front.Gable || b.Front == Front.Barn, barn = b.Front == Front.Barn, adobe = b.Front == Front.Adobe, tall = b.Porch == Porch.Balcony, boards = b.Walls == Kind.Wood;
            // How wide the front is at this height: a gable grows narrow to its top.
            float Wide(float y) => y <= h || !gable ? w : w * Mathf.Clamp01(1 - (y - h) / b.Rise);

            // Walls. Boards lie one over another, so the sun catches every edge.
            if (!boards)
            {
                float soft = adobe ? 0.14f : 0.03f; wall.Box(Sculpt.At(0, h / 2, deep / 2), new Vector3(w, h, deep), colour, 0, soft); wall.Box(Sculpt.At(0, top / 2, 0.05f), new Vector3(w + 0.2f, top, adobe ? 0.5f : 0.36f), colour, 0, soft);
                if (adobe) { foreach (int s in new[] { -1, 1 }) wall.Box(Sculpt.At(s * (w / 2 - 0.1f), top / 2, deep / 2), new Vector3(0.45f, top, deep), colour, 0, soft); for (int i = 0; i < 9; i++) wood.Post(Sculpt.At(-w / 2 + 0.55f + i * (w - 1.1f) / 8, h - 0.12f, -0.3f, 90), 0.085f, 0.75f, "#6E4A30", 1, "#A07A4C"); }
            }
            else
            {
                dark.Box(Sculpt.At(0, h / 2, deep / 2), new Vector3(w - 0.1f, h, deep - 0.1f), "#3A2A20");
                if (b.Upright)
                {
                    for (float x = -w / 2 + 0.13f; x < w / 2; x += 0.27f) { float up = gable ? h + b.Rise * (1 - Mathf.Abs(x) / (w / 2)) - 0.08f : top; string c = wall.R(0, 1) < 0.2f ? "#857B6D" : colour; wall.Box(Sculpt.At(x, up / 2, -0.02f), new Vector3(0.26f, up, 0.07f), c, 0.006f, -1, Vector3.up); wall.Box(Sculpt.At(x + 0.135f, up / 2, -0.055f), new Vector3(0.06f, up, 0.05f), trim, 0.004f, -1, Vector3.up); }
                    for (float z = 0.15f; z < deep; z += 0.3f) foreach (int s in new[] { -1, 1 }) wall.Box(Sculpt.At(s * w / 2, h / 2, z), new Vector3(0.06f, h, 0.29f), wall.R(0, 1) < 0.2f ? "#857B6D" : colour, 0.006f, -1, Vector3.up);
                }
                else for (float y = 0.15f; y < (gable ? h + b.Rise - 0.15f : top); y += 0.3f)
                    {
                        wall.Box(Sculpt.At(0, y, 0, 5), new Vector3(Wide(y + 0.1f) + (gable ? 0 : 0.2f), 0.33f, 0.07f), wall.R(0, 1) < 0.1f ? "#938877" : colour, 0.004f, -1, Vector3.right);
                        if (y < h) foreach (int s in new[] { -1, 1 }) wall.Box(Sculpt.At(s * w / 2, y, deep / 2, 0, 0, s * 5), new Vector3(0.05f, 0.33f, deep), wall.R(0, 1) < 0.12f ? "#857B6D" : colour, 0.004f);
                    }
            }
            if (gable && !boards) for (float y = h + 0.1f; y < h + b.Rise - 0.1f; y += 0.2f) wall.Box(Sculpt.At(0, y, 0.05f), new Vector3(Wide(y), 0.21f, 0.34f), colour, 0, 0.01f);
            for (float y = h + 0.08f; y < h + b.Rise && !adobe; y += 0.18f) wood.Box(Sculpt.At(0, y, deep - 0.05f), new Vector3(Mathf.Max(0.2f, w * (1 - (y - h) / b.Rise)), 0.19f, 0.06f), boards ? colour : "#7A6650", 0, -1, Vector3.right);

            // The edge of the front.
            if (!adobe) foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * (w / 2 + 0.06f), (gable ? h : top) / 2, -0.05f), new Vector3(0.24f, gable ? h : top, 0.26f), trim);
            if (!gable && !adobe)
            {
                wood.Box(Sculpt.At(0, top + 0.05f, -0.1f), new Vector3(w + 0.7f, 0.24f, 0.5f), trim); wood.Box(Sculpt.At(0, top - 0.16f, -0.08f), new Vector3(w + 0.4f, 0.14f, 0.32f), trim);
                if (b.Front == Front.Stepped) foreach (var (k, y) in new[] { (0.7f, 0.35f), (0.4f, 0.8f) }) { wall.Box(Sculpt.At(0, top + y, -0.02f), new Vector3(w * k, 0.5f, 0.14f), colour, 0, -1, Vector3.right); wood.Box(Sculpt.At(0, top + y + 0.27f, -0.08f), new Vector3(w * k + 0.3f, 0.14f, 0.36f), trim); }
                if (b.Front == Front.Cornice) { wall.Box(Sculpt.At(0, top + 0.5f, -0.02f), new Vector3(w * 0.52f, 0.8f, 0.14f), colour, 0, -1, Vector3.right); wood.Box(Sculpt.At(0, top + 0.95f, -0.08f), new Vector3(w * 0.52f + 0.4f, 0.18f, 0.4f), trim); for (float x = -w / 2 + 0.4f; x < w / 2; x += 0.55f) wood.Box(Sculpt.At(x, top - 0.34f, -0.16f), new Vector3(0.13f, 0.26f, 0.2f), trim); }
            }
            // The roof: shingles on two slopes. The gables let it hang over the front.
            if (adobe) wood.Box(Sculpt.At(0, h + 0.05f, deep / 2), new Vector3(w - 0.5f, 0.1f, deep - 0.4f), "#8A735C");
            else
            {
                float slope = Mathf.Atan2(b.Rise, w / 2 + 0.3f) * Mathf.Rad2Deg, over = gable ? -0.55f : 0.5f, row = Mathf.Sqrt(w * w / 4 + b.Rise * b.Rise) / 9;
                foreach (int s in new[] { -1, 1 })
                {
                    for (float k = 0; k < 1; k += 0.111f) for (float z = over; z < deep + 0.3f; z += 0.42f) { float x = s * Mathf.Lerp(w / 2 + 0.35f, 0.05f, k + 0.055f), y = h + Mathf.Lerp(-0.1f, b.Rise + 0.05f, k + 0.055f); wood.Box(Sculpt.At(x, y, z, 0, 0, -s * slope + wood.R(-1.5f, 1.5f)), new Vector3(row * 1.5f, 0.05f, 0.4f), wood.Pick(b.Shingles), 0.01f, 0, Vector3.right); }
                    if (gable) wood.Box(Sculpt.At(s * (w / 4 + 0.15f), h + b.Rise / 2 - 0.03f, -0.72f, 0, 0, -s * slope), new Vector3(Mathf.Sqrt(w * w / 4 + b.Rise * b.Rise) + 0.4f, 0.24f, 0.09f), trim, 0, -1, Vector3.right);
                }
                wood.Box(Sculpt.At(0, h + b.Rise + 0.1f, (deep + over) / 2), new Vector3(0.3f, 0.07f, deep - over + 0.3f), b.Shingles[0]);
            }
            // A tin pipe or a brick chimney.
            var metal = new Sculpt(Kind.Metal, seed + 4); if (shop.id == "chemist" || shop.id == "grocery" || tall) { metal.Post(Sculpt.At(w * 0.28f, h + b.Rise, deep * 0.6f), 0.13f, 1.9f, "#55504C"); metal.Round(Sculpt.At(w * 0.28f, h + b.Rise + 1.05f, deep * 0.6f), "#4B4B4B", 10, new Vector2(0.26f, 0), new Vector2(0, 0.2f)); }

            // The porch.
            const float out1 = 2.1f; float eave = b.Eave;
            if (b.Porch != Porch.None)
            {
                for (float z = -0.12f; z > -out1; z -= 0.24f) wood.Box(Sculpt.At(0, 0.2f, z), new Vector3(w + 0.1f, 0.1f, 0.225f), wood.Pick("#8B6A48", "#9A7A55", "#7F6448"), 0.006f, -1, Vector3.right);
                wood.Box(Sculpt.At(0, 0.1f, -out1 + 0.05f), new Vector3(w, 0.2f, 0.1f), "#6E5139"); wood.Box(Sculpt.At(0, 0.08f, -out1 - 0.2f), new Vector3(1.9f, 0.14f, 0.4f), "#8B6A48");
                int posts = w > 7.5f ? 4 : 3; for (int i = 0; i < posts; i++)
                {
                    float x = Mathf.Lerp(-w / 2 + 0.15f, w / 2 - 0.15f, i / (posts - 1f)); if (posts == 3 && i == 1) x = 1.35f;
                    if (adobe) wood.Post(Sculpt.At(x, eave / 2, -out1 + 0.15f), 0.11f, eave - 0.3f, "#7A5A3C"); else if (shop.id == "chemist") wood.Round(Sculpt.At(x, 0.25f, -out1 + 0.15f), trim, 10, new Vector2(0.1f, 0), new Vector2(0.1f, 0.5f), new Vector2(0.06f, 0.6f), new Vector2(0.09f, 1.2f), new Vector2(0.06f, 1.9f), new Vector2(0.1f, 2), new Vector2(0.1f, eave - 0.4f)); else wood.Box(Sculpt.At(x, eave / 2, -out1 + 0.15f), new Vector3(0.15f, eave - 0.35f, 0.15f), trim);
                    if (!adobe && b.Porch != Porch.Stripes) foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(x + s * 0.22f, eave - 0.37f, -out1 + 0.15f, 0, 0, s * 45), new Vector3(0.07f, 0.55f, 0.07f), trim);
                }
                wood.Box(Sculpt.At(0, eave - 0.17f, -out1 + 0.15f), new Vector3(w + 0.1f, 0.16f, 0.16f), trim);
                if (b.Porch == Porch.Stripes) { int n = Mathf.RoundToInt(w / 0.42f); for (int i = 0; i < n; i++) { float x = -w / 2 + (i + 0.5f) * w / n; string c = i % 2 == 0 ? "#B4493A" : "#EFE2C2"; cloth.Box(Sculpt.At(x, eave + 0.22f, -out1 / 2 - 0.1f, -19), new Vector3(w / n, 0.03f, out1 + 0.5f), c, 0, 0); cloth.Box(Sculpt.At(x, eave - 0.3f, -out1 - 0.3f), new Vector3(w / n, 0.3f, 0.03f), c, 0, 0); } }
                else for (float x = -w / 2; x <= w / 2 + 0.05f; x += 0.4f) wood.Box(Sculpt.At(x, eave + 0.1f, -out1 / 2 - 0.05f, tall ? -3 : -11), new Vector3(0.38f, 0.06f, out1 + 0.45f), adobe ? wood.Pick("#8A6238", "#7A5A3C", "#9A7A55") : wood.Pick("#7A6650", "#6E5139", "#857B6D"), adobe ? 0.03f : 0.008f, -1, Vector3.forward);
            }

            // The door and the windows.
            void Window(float x, float y, float ww, float hh, bool arch = false)
            {
                dark.Box(Sculpt.At(x, y, -0.15f), new Vector3(ww, hh, 0.03f), "#33424A"); foreach (int s in new[] { -1, 1 }) { wood.Box(Sculpt.At(x + s * ww / 2, y, -0.18f), new Vector3(0.1f, hh + 0.2f, 0.12f), trim); wood.Box(Sculpt.At(x, y + s * hh / 2, -0.18f), new Vector3(ww + 0.25f, 0.1f, s < 0 ? 0.2f : 0.12f), trim); }
                for (float u = -ww / 2 + 0.6f; u < ww / 2 - 0.3f; u += 0.6f) wood.Box(Sculpt.At(x + u, y, -0.17f), new Vector3(0.05f, hh, 0.05f), trim); wood.Box(Sculpt.At(x, y + hh * 0.18f, -0.17f), new Vector3(ww, 0.05f, 0.05f), trim);
                if (arch) for (int i = 0; i < 9; i++) { float a = Mathf.PI * i / 8; wood.Box(Sculpt.At(x + Mathf.Cos(a) * ww * 0.53f, y + hh / 2 + 0.05f + Mathf.Sin(a) * 0.42f, -0.2f, 0, 0, a * Mathf.Rad2Deg), new Vector3(0.2f, ww * 0.24f, 0.16f), trim, 0.01f); dark.Box(Sculpt.At(x, y + hh / 2 + 0.04f + 0.04f * i, -0.15f), new Vector3(ww * Mathf.Sqrt(1 - Mathf.Pow(i / 9f, 2)), 0.05f, 0.03f), "#33424A"); }
            }
            if (barn)
            {
                // Wide gates stand open, it is dark and warm inside.
                float gate = 3.4f, up = 2.75f; dark.Box(Sculpt.At(0, up / 2, -0.1f), new Vector3(gate, up, 0.05f), "#1E1612"); wood.Box(Sculpt.At(0, up + 0.1f, -0.16f), new Vector3(gate + 0.7f, 0.2f, 0.18f), trim);
                foreach (int s in new[] { -1, 1 }) { var leaf = Sculpt.At(s * gate / 2, 0, -0.16f, 0, s * (shop.id == "smith" ? -68 : -14)) * Sculpt.At(s * 0.85f, up / 2, 0); for (int i = 0; i < 6; i++) wood.Box(leaf * Sculpt.At(-0.7f + i * 0.28f, 0, 0), new Vector3(0.27f, up - 0.1f, 0.05f), wood.Pick("#8B6A48", "#7F6448", "#9A7A55"), 0.006f, -1, Vector3.up); foreach (float y in new[] { -0.95f, 0.95f }) wood.Box(leaf * Sculpt.At(0, y, -0.05f), new Vector3(1.66f, 0.16f, 0.05f), trim); wood.Box(leaf * Sculpt.At(0, 0, -0.05f, 0, 0, s * 49), new Vector3(2.4f, 0.14f, 0.045f), trim); }
                // The hay door and the beam with a hook under the roof.
                wood.Box(Sculpt.At(0, h + 0.75f, -0.12f), new Vector3(1, 1, 0.06f), "#7F6448"); wood.Box(Sculpt.At(0, h + 0.75f, -0.16f, 0, 0, 45), new Vector3(1.2f, 0.1f, 0.04f), trim); wood.Box(Sculpt.At(0, h + b.Rise - 0.35f, -0.9f), new Vector3(0.16f, 0.16f, 1.6f), trim);
            }
            else
            {
                dark.Box(Sculpt.At(0, 1.32f, -0.14f), new Vector3(1.15f, 2.15f, 0.06f), "#2A1E18"); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * 0.64f, 1.35f, -0.18f), new Vector3(0.14f, 2.3f, 0.14f), trim); wood.Box(Sculpt.At(0, 2.48f, -0.18f), new Vector3(1.5f, 0.16f, 0.16f), trim);
                if (tall) { foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 5; i++) wood.Box(Sculpt.At(s * 0.3f, 0.95f + i * 0.2f, -0.24f, 24), new Vector3(0.5f, 0.17f, 0.03f), "#8B5A34", 0, -1, Vector3.right); }
                else if (shop.id == "grocery") wood.Box(Sculpt.At(-0.45f, 1.32f, -0.55f, 0, 65), new Vector3(1.05f, 2.1f, 0.07f), trim);
                else { wood.Box(Sculpt.At(0, 1.32f, -0.17f), new Vector3(1.05f, 2.1f, 0.06f), trim); wood.Box(Sculpt.At(0, 1.75f, -0.205f), new Vector3(0.6f, 0.75f, 0.03f), adobe ? "#4F7365" : colour); }
                float side = w / 4 + 0.35f; bool shopWindow = shop.id == "grocery" || shop.id == "guns";
                foreach (int s in new[] { -1, 1 }) if (shop.id == "mason") Window(s * side, 1.6f, 0.9f, 1, false); else Window(s * side, shopWindow ? 1.5f : 1.65f, adobe ? 1 : w / 2 - (shopWindow ? 1.45f : 1.75f), shopWindow ? 1.7f : adobe ? 1.1f : 1.3f, b.Walls == Kind.Brick);
                if (adobe) foreach (int s in new[] { -1, 1 }) foreach (int q in new[] { -1, 1 }) wood.Box(Sculpt.At(s * side + q * 0.82f, 1.65f, -0.2f), new Vector3(0.48f, 1.25f, 0.06f), "#4F7365");
                if (shop.id == "chemist") { foreach (int s in new[] { -1, 1 }) Window(s * 1.5f, 4.1f, 0.85f, 1.2f); for (int i = 0; i < 12; i++) wood.Box(Sculpt.At(Mathf.Sin(i * 0.5236f) * 0.42f, h + 1.15f + Mathf.Cos(i * 0.5236f) * 0.42f, -0.12f, 0, 0, -i * 30), new Vector3(0.24f, 0.1f, 0.12f), trim); dark.Round(Sculpt.At(0, h + 1.15f, -0.07f, -90), "#33424A", 16, new Vector2(0.4f, 0), new Vector2(0, 0.02f)); }
                if (shop.id == "mason") dark.Box(Sculpt.At(0, h + 0.95f, -0.15f), new Vector3(0.5f, 0.6f, 0.05f), "#2A1E18");
            }
            if (tall)
            {
                foreach (float x in new[] { -3.2f, 0, 3.2f }) Window(x, 4.95f, 1.1f, 1.5f);
                for (float x = -w / 2; x <= w / 2 + 0.05f; x += 0.28f) wood.Box(Sculpt.At(x, 3.6f, -out1 + 0.05f), new Vector3(0.06f, 0.75f, 0.06f), trim); wood.Box(Sculpt.At(0, 4, -out1 + 0.05f), new Vector3(w + 0.1f, 0.1f, 0.12f), trim); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * w / 2, 4, -out1 / 2), new Vector3(0.1f, 0.1f, out1), trim);
            }

            // The sign: a light board with a picture of the goods. At some doors it hangs over the street and swings.
            bool hangs = shop.id == "guns" || shop.id == "tanner" || shop.id == "chemist"; float sign = tall ? 7.1f : barn ? 3.35f : gable ? (shop.id == "chemist" ? 3.2f : 3.1f) : b.Front == Front.Square ? h + 0.5f : h + 0.55f, wide = Mathf.Min(w * 0.62f, 4.8f); var boardOn = g; float front = gable && !barn && b.Porch == Porch.None ? -0.3f : -0.16f;
            void Board(Sculpt s1, Vector3 c, float ww, float hh, float size, string[] icons, Transform on)
            {
                s1.Box(Matrix4x4.Translate(c), new Vector3(ww, hh, 0.08f), "#D8C39A", 0, -1, Vector3.right); foreach (int s in new[] { -1, 1 }) s1.Box(Matrix4x4.Translate(c + Vector3.up * (s * (hh / 2 + 0.02f)) + Vector3.forward * -0.02f), new Vector3(ww + 0.14f, 0.09f, 0.12f), trim == "#EAD9B4" ? "#6E3A28" : trim);
                for (int i = 0; i < icons.Length; i++) foreach (int back in on == g ? new[] { 0 } : new[] { 0, 1 })
                    {
                        var q = new GameObject("Вывеска", typeof(MeshFilter), typeof(MeshRenderer)); q.transform.SetParent(on, false); q.transform.localPosition = c + new Vector3((i - (icons.Length - 1) / 2f) * size * 1.27f, 0, back == 0 ? -0.055f : 0.055f); q.transform.localRotation = Quaternion.Euler(0, back * 180, 0); q.transform.localScale = Vector3.one * size;
                        q.GetComponent<MeshFilter>().sharedMesh = Square; q.GetComponent<Renderer>().sharedMaterial = Picture(icons[i]);
                    }
            }
            if (!adobe && shop.id != "chemist") Board(wood, new Vector3(0, sign, front - 0.02f), wide, 1.12f, 0.98f, b.Signs, g);
            if (hangs)
            {
                float x = -w / 2 + 0.7f, y = adobe ? eave + 0.95f : eave + 1.05f; if (shop.id == "chemist") x = w / 2 - 0.5f; wood.Box(Sculpt.At(x, y + 0.62f, -1.2f), new Vector3(0.1f, 0.1f, 2.4f), trim); wood.Box(Sculpt.At(x, y + 0.25f, -0.35f, 45), new Vector3(0.08f, 0.9f, 0.08f), trim);
                var swing = Shapes.Group("Качается", g, new Vector3(x, y + 0.57f, -1.45f), 90); var s1 = new Sculpt(Kind.Wood, seed + 7); Board(s1, new Vector3(0, -0.62f, 0), 1.15f, 0.95f, 0.86f, new[] { b.Signs[0] }, swing); foreach (int s in new[] { -1, 1 }) s1.Box(Sculpt.At(s * 0.42f, -0.08f, 0), new Vector3(0.03f, 0.16f, 0.03f), "#4B4B4B"); s1.Put("Доска", swing); swings.Add(swing);
            }
            wood.Put("Дом", g); wall.Put("Стены", g); dark.Put("Тень", g); if (!cloth.Empty) cloth.Put("Навес", g); if (!metal.Empty) metal.Put("Труба", g);
            Wares(shop.id, g, w, h);
            var lamp = Shapes.Group("Фонарь", g, new Vector3(0, 2.4f, -1.3f)).gameObject.AddComponent<Light>(); lamp.type = LightType.Point; lamp.range = 9; lamp.color = Shapes.Hex("#FFB45E"); lamp.intensity = 0; lamps.Add(lamp);
            float peak = b.Peak; Register(shop, Place.Add(g, shop.name, new Vector3(0, peak / 2, deep / 2 - 0.6f), new Vector3(w + 0.6f, peak, deep + 2.8f)), peak / 2 + 0.5f);
            var middle = Quaternion.Euler(0, turn, 0) * new Vector3(0, 0, deep / 2 - 0.9f) + at; if (Mathf.Abs(turn) > 45) paths.ShutRound(middle, 5.2f); else paths.ShutBox(middle, w / 2, deep / 2 + 1.3f);
        }

        /// <summary>Behind the street: a white church on the hill and the tents of the gold miners. Only for the eye.</summary>
        void Behind()
        {
            Vector3 On(float x, float z) => new Vector3(x, High(x, z), z);
            var g = Shapes.Group("Церковь", transform, On(-12, 28), 8); var wood = new Sculpt(Kind.Wood, 201); var dark = new Sculpt(Kind.Plain, 202); string[] white = { "#E9E2D2", "#DDD5C4", "#EFE9DB" };
            for (float y = -0.6f; y < 4; y += 0.3f) { wood.Box(Sculpt.At(0, y, 0, 5), new Vector3(6, 0.33f, 0.07f), wood.Pick(white), 0.003f, -1, Vector3.right); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * 3, y, 4.5f, 0, 0, s * 5), new Vector3(0.05f, 0.33f, 9), wood.Pick(white), 0.003f); }
            for (float y = 4; y < 7; y += 0.3f) wood.Box(Sculpt.At(0, y, 0, 5), new Vector3(6 * (1 - (y - 4) / 3.1f), 0.33f, 0.07f), wood.Pick(white), 0.003f, -1, Vector3.right);
            foreach (int s in new[] { -1, 1 }) for (float k = 0.04f; k < 1; k += 0.09f) for (float z = -0.3f; z < 9.2f; z += 0.5f) wood.Box(Sculpt.At(s * Mathf.Lerp(3.3f, 0, k), Mathf.Lerp(3.8f, 7.1f, k), z, 0, 0, -s * 45), new Vector3(0.6f, 0.05f, 0.48f), wood.Pick("#5F4A38", "#6E5139", "#55656A"), 0.01f, 0, Vector3.right);
            for (float y = 0; y < 9.3f; y += 0.3f) foreach (int s in new[] { -1, 1 }) { wood.Box(Sculpt.At(0, y, -0.6f + s * 1.1f), new Vector3(2.2f, 0.31f, 0.06f), wood.Pick(white), 0.003f, -1, Vector3.right); wood.Box(Sculpt.At(s * 1.1f, y, -0.6f), new Vector3(0.06f, 0.31f, 2.2f), wood.Pick(white), 0.003f, -1, Vector3.forward); }
            wood.Box(Sculpt.At(0, 9.35f, -0.6f), new Vector3(2.7f, 0.18f, 2.7f), "#DDD5C4"); wood.Round(Sculpt.At(0, 9.4f, -0.6f, 0, 45), "#55656A", 4, 1, true, null, 0, 360, new Vector2(1.75f, 0), new Vector2(0, 4.6f)); wood.Box(Sculpt.At(0, 14.3f, -0.6f), new Vector3(0.09f, 1.1f, 0.09f), "#EFE9DB"); wood.Box(Sculpt.At(0, 14.45f, -0.6f), new Vector3(0.55f, 0.09f, 0.09f), "#EFE9DB");
            dark.Box(Sculpt.At(0, 1.3f, -1.74f), new Vector3(1.2f, 2.5f, 0.05f), "#4A3022"); foreach (int s in new[] { -1, 1 }) dark.Box(Sculpt.At(s * 2.05f, 2.1f, -0.06f), new Vector3(0.7f, 1.8f, 0.05f), "#33424A"); dark.Box(Sculpt.At(0, 7.9f, -1.74f), new Vector3(0.9f, 1.4f, 0.05f), "#2A1E18"); dark.Box(Sculpt.At(0, 5.1f, -1.74f), new Vector3(0.6f, 1, 0.05f), "#33424A");
            wood.Put("Церковь", g); dark.Put("Окна", g);
            var canvas = new Sculpt(Kind.Cloth, 203); var poles = new Sculpt(Kind.Wood, 204);
            foreach (var (x, z, turn, c) in new[] { (9f, 24f, -12f, "#DCD0B6"), (14.5f, 26.5f, 20, "#CFC2A4"), (20, 24.5f, 5, "#E2D8C0"), (26, 27, -24, "#C9BC9C"), (2.5f, 27.5f, 14, "#D6C9AC") })
            {
                var m = Matrix4x4.TRS(On(x, z), Quaternion.Euler(0, turn, 0), Vector3.one); foreach (int s in new[] { -1, 1 }) canvas.Net(m, c, 6, 8, false, (r, k) => { float a = r / 6f, b = k / 8f; return new Vector3(s * (1 - a) * 1.45f, a * 2.1f - 0.12f * Mathf.Sin(a * 3.14f), (b - 0.5f) * 3 + 0.03f * Mathf.Sin(a * 9)); });
                canvas.Net(m, c, 5, 6, false, (r, k) => { float a = r / 5f; return new Vector3((k / 6f * 2 - 1) * (1 - a) * 1.4f, a * 2.05f, 1.45f); }); foreach (int s in new[] { -1, 1 }) poles.Box(m * Sculpt.At(0, 1.15f, s * 1.5f), new Vector3(0.07f, 2.3f, 0.07f), "#8B6A48");
            }
            canvas.Put("Палатки", transform); poles.Put("Колья", transform);
        }
    }

    /// <summary>A hen that walks about and pecks. It only makes the street alive.</summary>
    public class Hen : MonoBehaviour
    {
        Vector3 home, goal; float wait, step; Transform head, body; System.Func<Vector3, bool> free;

        public static void Make(Transform parent, Vector3 at, string coat, int seed, System.Func<Vector3, bool> free)
        {
            var g = Shapes.Group("Курица", parent, at, seed * 71); var h = g.gameObject.AddComponent<Hen>(); h.home = h.goal = at; h.free = free; h.wait = seed * 0.7f; h.body = Shapes.Group("Тело", g, new Vector3(0, 0.2f, 0)); h.head = Shapes.Group("Голова", h.body, new Vector3(0, 0.1f, 0.11f));
            var s = new Sculpt(Kind.Plain, seed); s.Round(Sculpt.At(0, 0, -0.17f, 74), coat, 10, 0.85f, false, null, 0, 360, new Vector2(0, 0), new Vector2(0.07f, 0.03f), new Vector2(0.125f, 0.13f), new Vector2(0.115f, 0.23f), new Vector2(0.05f, 0.33f), new Vector2(0, 0.35f));
            var tail = new Sculpt(Kind.Leaf, seed); for (int i = -2; i <= 2; i++) tail.Leaf(new Vector3(0, 0.03f, -0.14f), new Vector3(i * 0.035f, 0.21f - Mathf.Abs(i) * 0.02f, -0.27f), 0.07f, 0.01f, Vector3.up, "#3A2A20", coat); foreach (int q in new[] { -1, 1 }) tail.Leaf(new Vector3(q * 0.1f, 0.05f, 0.08f), new Vector3(q * 0.1f, 0, -0.17f), 0.13f, 0.02f, new Vector3(q, 0.3f, 0), coat, "#8A6238");
            var legs = new Sculpt(Kind.Plain, seed); foreach (int q in new[] { -1, 1 }) { legs.Box(Sculpt.At(q * 0.045f, -0.13f, 0), new Vector3(0.014f, 0.16f, 0.014f), "#C78A2E", 0, 0); legs.Box(Sculpt.At(q * 0.045f, -0.195f, 0.025f), new Vector3(0.05f, 0.01f, 0.075f), "#C78A2E", 0, 0); }
            var face = new Sculpt(Kind.Plain, seed); face.Round(Sculpt.At(0, -0.05f, -0.03f, 18), coat, 8, new Vector2(0.065f, 0), new Vector2(0.045f, 0.1f), new Vector2(0.045f, 0.15f), new Vector2(0, 0.19f)); face.Round(Sculpt.At(0, 0.09f, 0.045f, 95), "#D08A26", 6, new Vector2(0.018f, 0), new Vector2(0, 0.055f)); face.Box(Sculpt.At(0, 0.15f, 0.01f), new Vector3(0.012f, 0.05f, 0.075f), "#C23B2A", 0.01f, 0); face.Box(Sculpt.At(0, 0.055f, 0.055f), new Vector3(0.014f, 0.04f, 0.02f), "#C23B2A", 0, 0);
            s.Put("Тушка", h.body); tail.Put("Хвост", h.body); legs.Put("Лапы", h.body); face.Put("Голова", h.head);
        }

        void Update()
        {
            var to = goal - transform.localPosition; to.y = 0; bool walks = to.magnitude > 0.05f;
            if (walks) { step += Time.deltaTime * 9; transform.localPosition += to.normalized * (0.55f * Time.deltaTime); transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to), 6 * Time.deltaTime); }
            else if ((wait -= Time.deltaTime) < 0) { wait = Random.Range(1.5f, 6); var a = Random.insideUnitCircle * 2.4f; var next = home + new Vector3(a.x, 0, a.y); if (free(next)) goal = next; }
            float peck = walks ? 0 : Mathf.Max(0, Mathf.Sin(Time.time * 1.3f + home.x * 9)) > 0.45f ? Mathf.Abs(Mathf.Sin(Time.time * 7)) : 0;
            body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(peck * 38, 0, walks ? Mathf.Sin(step) * 5 : 0), 14 * Time.deltaTime); head.localPosition = new Vector3(0, 0.1f, 0.11f + (walks ? Mathf.Sin(step) * 0.02f : 0));
        }
    }
}
