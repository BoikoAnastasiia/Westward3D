using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>What is not a shop: the low near side with the stable, the station and the rails, a burnt house, things before the doors of those who live here.</summary>
    public partial class Town
    {
        /// <summary>A small tower with a bell over the door of the school.</summary>
        static void School(Transform g, Sculpt wood, Sculpt dark, float ridge, string trim)
        {
            const float z = 0.9f; foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) wood.Box(Sculpt.At(a * 0.5f, ridge + 0.55f, z + b * 0.5f), new Vector3(0.14f, 1.7f, 0.14f), trim);
            wood.Box(Sculpt.At(0, ridge - 0.1f, z), new Vector3(1.3f, 0.8f, 1.3f), trim); wood.Box(Sculpt.At(0, ridge + 1.42f, z), new Vector3(1.5f, 0.1f, 1.5f), trim);
            for (int q = 0; q < 4; q++) for (int r = 0; r < 5; r++) { float k = (r + 0.3f) / 5; wood.Box(Matrix4x4.Translate(new Vector3(0, 0, z)) * Matrix4x4.Rotate(Quaternion.Euler(0, q * 90, 0)) * Sculpt.At(0, ridge + 1.5f + 1.1f * k, -0.78f * (1 - k), 35), new Vector3(1.56f * (1 - k), 0.3f, 0.05f), "#5F4A38", 0.01f); }
            var brass = new Sculpt(Kind.Metal, 411); brass.Round(Sculpt.At(0, ridge + 0.65f, z), "#C99A44", 14, new Vector2(0.26f, 0), new Vector2(0.2f, 0.12f), new Vector2(0.15f, 0.36f), new Vector2(0.08f, 0.44f), new Vector2(0, 0.45f)); brass.Put("Колокол школы", g);
        }

        /// <summary>The door of the school stands open: behind it are rows of desks, the blackboard and the table of the teacher.</summary>
        static void Classroom(Transform g)
        {
            const float e = 3.9f, back = 7.6f, top = 3.5f, floor = 0.2f; var wood = new Sculpt(Kind.Old, 412); var plain = new Sculpt(Kind.Plain, 413); var iron = new Sculpt(Kind.Metal, 414);
            for (float x = -e + 0.1f; x < e; x += 0.2f) wood.Box(Sculpt.At(x, floor - 0.03f, back / 2), new Vector3(0.195f, 0.06f, back), wood.Pick("#8B6A48", "#7F6448", "#96744E"), 0.003f, -1, Vector3.forward);
            plain.Box(Sculpt.At(0, top / 2, back + 0.05f), new Vector3(e * 2, top, 0.1f), "#CDBE9C", 0, 0); plain.Box(Sculpt.At(0, top, back / 2), new Vector3(e * 2, 0.1f, back), "#8A7A62", 0, 0); foreach (int s in new[] { -1, 1 }) plain.Box(Sculpt.At(s * e, top / 2, back / 2), new Vector3(0.1f, top, back), "#C4B492", 0, 0);
            for (float x = -e + 0.15f; x < e; x += 0.3f) wood.Box(Sculpt.At(x, 0.65f, back - 0.02f), new Vector3(0.29f, 0.95f, 0.04f), wood.Pick("#6E5139", "#765840"), 0.003f, -1, Vector3.up); wood.Box(Sculpt.At(0, 1.15f, back - 0.05f), new Vector3(e * 2, 0.07f, 0.08f), "#5E4430", 0, -1, Vector3.right);
            // The blackboard with the letters and a sum, over it the clock.
            plain.Box(Sculpt.At(0, 1.95f, back - 0.05f), new Vector3(2.9f, 1.25f, 0.04f), "#22302A", 0, 0); foreach (int s in new[] { -1, 1 }) { wood.Box(Sculpt.At(s * 1.48f, 1.95f, back - 0.08f), new Vector3(0.09f, 1.4f, 0.06f), "#7A5434"); wood.Box(Sculpt.At(0, 1.95f + s * 0.66f, back - 0.08f), new Vector3(3.04f, 0.09f, s < 0 ? 0.14f : 0.06f), "#7A5434", 0, -1, Vector3.right); }
            void Chalk(float ax, float ay, float bx, float by) { var m = new Vector3((ax + bx) / 2, (ay + by) / 2, back - 0.075f); plain.Box(Sculpt.At(m.x, m.y, m.z, 0, 0, Mathf.Atan2(by - ay, bx - ax) * Mathf.Rad2Deg), new Vector3(new Vector2(bx - ax, by - ay).magnitude + 0.015f, 0.022f, 0.006f), "#E4E0D2", 0, 0); }
            void Word(string what, float x, float y, float tall)
            {
                foreach (char c in what)
                {
                    string lines = c switch { 'A' => "00,12 12,20 05,15", 'B' => "00,02 02,12 12,11 11,01 11,20 20,00", 'C' => "22,02 02,00 00,20", 'D' => "00,02 02,12 12,21 21,10 10,00", 'E' => "00,02 02,22 01,11 00,20", '1' => "10,12 12,01", '2' => "01,02 02,22 22,21 21,00 00,20", '3' => "02,22 22,11 11,21 21,20 20,00", '+' => "01,21 10,12", '=' => "00,20 01,21", _ => "" };
                    foreach (string l in lines.Split(' ')) if (l.Length == 5) Chalk(x + (l[0] - '0') * 0.28f * tall, y + Mathf.Min(l[1] - '0', 2) * 0.5f * tall, x + (l[3] - '0') * 0.28f * tall, y + Mathf.Min(l[4] - '0', 2) * 0.5f * tall); x += tall * 0.9f;
                }
            }
            Word("ABCDE", -1.15f, 2.05f, 0.34f); Word("1+2=3", -1.1f, 1.5f, 0.26f);
            iron.Round(Sculpt.At(0, 3, back - 0.02f, -90), "#D8CDB4", 18, new Vector2(0, 0), new Vector2(0.2f, 0), new Vector2(0.2f, 0.04f), new Vector2(0, 0.045f)); plain.Box(Sculpt.At(0, 3.05f, back - 0.08f), new Vector3(0.015f, 0.12f, 0.01f), "#1E1814", 0, 0); plain.Box(Sculpt.At(0.04f, 3, back - 0.08f), new Vector3(0.09f, 0.015f, 0.01f), "#1E1814", 0, 0);
            // The table of the teacher: books, a globe, an apple.
            wood.Box(Sculpt.At(0.9f, floor + 0.76f, back - 1.4f), new Vector3(1.5f, 0.06f, 0.7f), "#7A5030", 0, -1, Vector3.right); wood.Box(Sculpt.At(0.9f, floor + 0.42f, back - 1.72f), new Vector3(1.36f, 0.6f, 0.04f), "#6B4428", 0, -1, Vector3.right); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(0.9f + s * 0.66f, floor + 0.37f, back - 1.4f), new Vector3(0.06f, 0.74f, 0.6f), "#6B4428");
            foreach (var (y, hex, turn) in new[] { (0.82f, "#7C2F26", 8), (0.87f, "#2F4A5A", -6), (0.92f, "#8A6A2E", 14) }) plain.Box(Sculpt.At(1.35f, floor + y, back - 1.45f, 0, turn), new Vector3(0.28f, 0.05f, 0.2f), hex, 0, 0); plain.Round(Sculpt.At(0.45f, floor + 0.88f, back - 1.4f), "#4F7480", 14, new Vector2(0, 0), new Vector2(0.1f, 0.04f), new Vector2(0.14f, 0.14f), new Vector2(0.1f, 0.24f), new Vector2(0, 0.28f)); plain.Round(Sculpt.At(0.9f, floor + 0.79f, back - 1.55f), "#A8322A", 10, new Vector2(0, 0), new Vector2(0.035f, 0.01f), new Vector2(0.042f, 0.04f), new Vector2(0, 0.065f));
            // Desks for two with a bench, a slate and a book on each.
            for (int row = 0; row < 4; row++) foreach (int s in new[] { -1, 1 }) for (int q = 0; q < 2; q++)
                    {
                        float x = s * (1.05f + q * 1.45f), z = 1.35f + row * 1.15f, turn = wood.R(-2, 2); string tone = wood.Pick("#9A6E44", "#8B6038", "#A57A4E"); var m = Sculpt.At(x, floor, z, 0, turn);
                        wood.Box(m * Sculpt.At(0, 0.68f, 0.28f, -9), new Vector3(1.15f, 0.045f, 0.46f), tone, 0.003f, -1, Vector3.right); wood.Box(m * Sculpt.At(0, 0.4f, -0.22f), new Vector3(1.1f, 0.045f, 0.28f), tone, 0.003f, -1, Vector3.right); wood.Box(m * Sculpt.At(0, 0.66f, -0.38f, -8), new Vector3(1.1f, 0.2f, 0.03f), tone, 0.003f, -1, Vector3.right);
                        foreach (int k in new[] { -1, 1 }) { iron.Box(m * Sculpt.At(k * 0.5f, 0.34f, 0.28f), new Vector3(0.035f, 0.66f, 0.3f), "#2B2A28", 0, 0); iron.Box(m * Sculpt.At(k * 0.5f, 0.2f, -0.22f), new Vector3(0.035f, 0.4f, 0.2f), "#2B2A28", 0, 0); }
                        if ((row + q) % 2 == 0) { plain.Box(m * Sculpt.At(-0.25f, 0.715f, 0.28f, -9, 7), new Vector3(0.26f, 0.014f, 0.2f), "#2A2E30", 0, 0); wood.Box(m * Sculpt.At(-0.25f, 0.708f, 0.28f, -9, 7), new Vector3(0.3f, 0.014f, 0.24f), "#B98C58", 0, 0); } else plain.Box(m * Sculpt.At(0.22f, 0.725f, 0.28f, -9, -12), new Vector3(0.2f, 0.035f, 0.26f), wood.Pick("#7C2F26", "#2F4A5A", "#56613A"), 0, 0);
                    }
            wood.Put("Класс", g); plain.Put("Стены класса", g); iron.Put("Железо класса", g);
        }

        /// <summary>Before the door of a home: a bench, a barrel for rain, flowers in a tub, firewood by the wall. At a shop that is closed only boxes.</summary>
        void Lived(Transform g, float w, int n, bool porch, bool home, bool elder = false)
        {
            var wood = new Sculpt(Kind.Old, 600 + n); float y = porch ? 0.25f : 0, z = porch ? -0.75f : -0.6f, e = w / 2;
            if (home)
            {
                float side = n % 2 == 0 ? 1 : -1, x = side * (e - 1.15f); if (elder) Chair(g.localPosition + new Vector3(x, y, z - (porch ? 0.2f : 0.45f)), 180 - side * 14, true, chairs.Count); else wood.Box(Sculpt.At(x, y + 0.45f, z), new Vector3(1.3f, 0.06f, 0.36f), "#8B6A48"); if (!elder) foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(x + s * 0.5f, y + 0.22f, z), new Vector3(0.07f, 0.44f, 0.32f), "#6E5139");
                Shapes.Thing(n % 3 == 0 ? "Barrel1" : "Barrel2", g, new Vector3(-side * (e - 0.45f), porch ? 0.25f : 0, porch ? -1.4f : -0.6f), n * 40, 1.05f);
                var tub = new Sculpt(Kind.Sprig, 640 + n); for (int i = 0; i < 4; i++) Plants.Flower(tub, (Sprig)(8 + (n + i) % 5), new Vector3(-side * (e - 1.25f) + tub.R(-0.14f, 0.14f), y + 0.25f, z + tub.R(-0.1f, 0.1f)), tub.R(0.3f, 0.45f)); tub.Put("Цветы в кадке", g); wood.Round(Sculpt.At(-side * (e - 1.25f), y, z), "#7A5A3C", 12, new Vector2(0, 0), new Vector2(0.2f, 0), new Vector2(0.25f, 0.3f), new Vector2(0.21f, 0.3f), new Vector2(0, 0.26f));
            }
            else { Shapes.Thing("Crate", g, new Vector3(e - 0.8f, y, z - 0.2f), 14, 1.1f); if (n % 2 == 0) Shapes.Thing("Crate", g, new Vector3(e - 0.8f, y + 0.62f, z - 0.2f), -11, 0.8f); }
            wood.Put("У двери", g);
        }

        /// <summary>It burnt last winter, far from the others: the chimney stands, the walls fell in, nobody has taken the coal away.</summary>
        void Ruin(Spot1 h)
        {
            var g = Shapes.Group("Сгоревший дом", transform, h.At); ForSale(g, new Vector3(-h.wide / 2 + 1, 0, -2.3f), 7); Plot1(h.At, h.wide + 1, -1, h.deep + 1); float e = h.wide / 2 - 0.4f, deep = h.deep; string[] coal = { "#1E1A18", "#2A2422", "#171412", "#35302C" };
            var wood = new Sculpt(Kind.Bark, 421); var brick = new Sculpt(Kind.OldBrick, 422); var ash = new Sculpt(Kind.Plain, 423); var stone = new Sculpt(Kind.Rubble, 424);
            ash.Net(Matrix4x4.Translate(new Vector3(0, 0, deep / 2)), "#2C2724", 22, 84, true, (r, k) => { float a = k / 84f * 2 * Mathf.PI, u = 1 - r / 22f, edge = 1 + 0.32f * (Mathf.PerlinNoise(Mathf.Sin(a) * 1.7f + 9, Mathf.Cos(a) * 1.7f + 4) - 0.4f); return new Vector3(Mathf.Sin(a) * (e + 1) * u * edge, u > 0.98f ? -0.05f : 0.05f + 0.16f * (1 - u) + 0.07f * Mathf.PerlinNoise(a * 2 + 3, u * 5), Mathf.Cos(a) * (deep / 2 + 0.9f) * u * edge); }, (p, c) => { float n = Mathf.PerlinNoise(p.x * 0.9f + 7, p.z * 0.9f + 3) * 0.6f + Mathf.PerlinNoise(p.x * 4.3f + 17, p.z * 4.1f) * 0.4f; var t = Color.Lerp(c, Shapes.Hex("#8E857A").linear, Mathf.Clamp01(n * 2.4f - 1)); t.a = 0; return t; });
            // The stones under the walls and what is left of the walls: every board burnt to its own height.
            for (int i = 0; i < 46; i++) { float u = i / 46f * 4; int side = (int)u; u -= side; var at = side switch { 0 => new Vector3(Mathf.Lerp(-e, e, u), 0, 0), 1 => new Vector3(e, 0, u * deep), 2 => new Vector3(Mathf.Lerp(e, -e, u), 0, deep), _ => new Vector3(-e, 0, (1 - u) * deep) }; stone.Rock(Matrix4x4.Translate(at + Vector3.up * 0.1f) * Matrix4x4.Rotate(Quaternion.Euler(0, stone.R(0, 360), 0)), new Vector3(0.36f, 0.24f, 0.3f), stone.Pick("#6E665E", "#5A534C", "#7D746A")); }
            foreach (var (a, b, high) in new[] { (new Vector3(-e, 0, 0), new Vector3(-0.9f, 0, 0), 1.5f), (new Vector3(-e, 0, 0), new Vector3(-e, 0, deep), 2.3f), (new Vector3(-e, 0, deep), new Vector3(e, 0, deep), 2.7f), (new Vector3(e, 0, deep), new Vector3(e, 0, deep * 0.45f), 1.5f) })
            {
                var way = (b - a).normalized; float long1 = (b - a).magnitude; var turn = Quaternion.LookRotation(Vector3.Cross(way, Vector3.up));
                for (float u = 0.14f; u < long1; u += 0.28f) { float n = Mathf.PerlinNoise(u * 0.7f + a.x + 20, a.z + high), tall = high * Mathf.Clamp(n * 1.7f - 0.2f, 0.08f, 1) * wood.R(0.75f, 1.1f); if (wood.R(0, 1) < 0.14f) continue; wood.Box(Matrix4x4.TRS(a + way * u + Vector3.up * tall / 2, turn * Quaternion.Euler(wood.R(-4, 4), 0, wood.R(-3, 3)), Vector3.one), new Vector3(0.24f, tall, 0.05f), wood.Pick(coal), 0.03f, -1, Vector3.up); }
            }
            foreach (var (x, z, y) in new[] { (-e, 0f, 2.6f), (-e, deep, 3.1f), (e, deep, 2.2f), (e, 0, 1.1f), (-0.9f, 0, 2.3f), (0.4f, 0, 1.7f) }) wood.Post(Sculpt.At(x, y / 2, z, wood.R(-4, 4), 0, wood.R(-4, 4)), 0.1f, y, wood.Pick(coal), 0.6f);
            // Beams of the roof, fallen crosswise.
            foreach (var (x, y, z, rx, ry, long1) in new[] { (-1.6f, 1.25f, 3.6f, -22f, 24f, 5.6f), (0.3f, 0.95f, 3.9f, -17, -8, 5.4f), (1.9f, 0.6f, 2.6f, -12, -47, 4.4f), (-0.6f, 0.45f, 2.2f, 6, 78, 4.8f), (1.4f, 0.4f, 5, 3, 64, 3.6f), (-2.4f, 1.5f, 5, 31, 14, 3.4f) }) wood.Box(Sculpt.At(x, y, z, rx, ry, wood.R(-9, 9)), new Vector3(0.19f, 0.17f, long1), wood.Pick(coal), 0.03f, -1, Vector3.forward);
            for (int i = 0; i < 34; i++) wood.Box(Sculpt.At(wood.R(-e, e), wood.R(0.14f, 0.34f), wood.R(0.4f, deep - 0.4f), wood.R(-14, 14), wood.R(0, 360), wood.R(-14, 14)), new Vector3(wood.R(0.12f, 0.24f), 0.05f, wood.R(0.5f, 1.6f)), wood.Pick(coal), 0.02f, -1, Vector3.forward);
            // The hearth of brick does not burn.
            // It is as black as the rest: soot all over it, only here and there the brick looks out. The top is broken, stones are missing.
            string Sooty(float k) => brick.R(0, 1) < 0.16f + 0.3f * k ? brick.Pick("#6A4436", "#5C3A2F") : brick.Pick("#2A2320", "#352B26", "#41332C", "#231D1B", "#4A382F");
            for (int i = 0; i < 46; i++) { float y = brick.R(0.3f, 5), s = y < 1.9f ? 1 : Mathf.Lerp(1, 0.56f, Mathf.Clamp01((y - 1.9f) / 0.8f)); int face = brick.Pick(0, 1, 2); float a = brick.R(-0.42f, 0.42f); brick.Box(face == 0 ? Sculpt.At(1.7f + a * 1.7f * s, y, deep - 1.3f - 0.525f * s) : Sculpt.At(1.7f + (face * 2 - 3) * 0.85f * s, y, deep - 1.3f + a * 1.05f * s), face == 0 ? new Vector3(0.25f, 0.1f, 0.07f) : new Vector3(0.07f, 0.1f, 0.25f), Sooty(y / 5.3f), 0.01f); }
            for (int i = 0; i < 11; i++) { float a = i % 4 - 1.5f; brick.Box(Sculpt.At(1.5f + a * 0.14f + brick.R(-0.03f, 0.03f), 5.3f + i / 4 * 0.1f, deep - 1.3f + brick.R(-0.2f, 0.2f), brick.R(-6, 6), brick.R(-30, 30), brick.R(-8, 8)), new Vector3(0.24f, 0.1f, 0.13f), Sooty(0.9f), 0.01f); }
            for (float y = 0; y < 5.3f; y += 0.22f) { float s = y < 1.9f ? 1 : Mathf.Lerp(1, 0.56f, Mathf.Clamp01((y - 1.9f) / 0.8f)), lost = y > 4.7f ? 0.5f : 1; brick.Box(Sculpt.At(1.7f + (lost < 1 ? -0.2f : 0), y + 0.11f, deep - 1.3f, 0, brick.R(-1, 1)), new Vector3(1.7f * s * lost, 0.215f, 1.05f * s), Sooty(y / 5.3f), 0.012f, 0.02f); }
            ash.Box(Sculpt.At(1.7f, 0.65f, deep - 1.84f), new Vector3(0.9f, 0.9f, 0.04f), "#0E0C0B", 0, 0); for (int i = 0; i < 26; i++) brick.Box(Sculpt.At(1.2f + brick.R(-1.2f, 1.5f), brick.R(0.16f, 0.32f), deep - 2.4f + brick.R(-0.9f, 0.8f), brick.R(-30, 30), brick.R(0, 360), brick.R(-30, 30)), new Vector3(0.24f, 0.1f, 0.13f), Sooty(0.3f), 0.01f);
            // An iron stove and a bed of iron stayed where they were.
            var iron = new Sculpt(Kind.Metal, 425); iron.Round(Sculpt.At(-2, 0.1f, 4.9f, 4, 0, -7), "#4A3A32", 14, new Vector2(0.3f, 0), new Vector2(0.36f, 0.1f), new Vector2(0.34f, 0.8f), new Vector2(0.38f, 0.86f), new Vector2(0, 0.88f)); foreach (float z in new[] { 1.1f, 2.7f }) { foreach (int s in new[] { -1, 1 }) iron.Post(Sculpt.At(-2 + s * 0.45f, 0.5f, z, 6), 0.025f, 1, "#3A2E28"); for (int i = 0; i < 4; i++) iron.Post(Sculpt.At(-2 + (i - 1.5f) * 0.2f, 0.5f, z, 6), 0.014f, 0.8f, "#3A2E28"); iron.Post(Sculpt.At(-2, 0.95f, z, 0, 0, 90), 0.022f, 0.95f, "#3A2E28"); }
            wood.Put("Обугленные доски", g); brick.Put("Печная труба", g); ash.Put("Зола", g); stone.Put("Камни фундамента", g); iron.Put("Железо", g); var box = g.gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.4f, deep / 2); box.size = new Vector3(h.wide, 2.8f, deep); paths.ShutBox(h.At + new Vector3(0, 0, deep / 2), h.wide / 2, deep / 2 + 0.3f);
        }

        /// <summary>A low house along the street with the ridge from side to side. The front looks to the camera, open bays have no wall there.</summary>
        Transform Shed(string name, Spot1 h, float high, float rise, string colour, string trim, string[] shakes, float over, bool open, Kind walls = Kind.Old)
        {
            var g = Shapes.Group(name, transform, h.At - new Vector3(0, 0, h.deep / 2)); roofs.Add(g); Plot1(g.localPosition, h.wide, -0.3f, h.deep); float w = h.wide - 0.6f, e = w / 2, deep = h.deep, half = deep / 2, step = 0.34f; int seed = name.Length * 13;
            var wood = new Sculpt(Kind.Old, seed); var wall = new Sculpt(walls, seed + 1); var dark = new Sculpt(Kind.Plain, seed + 2); string Board() => wall.R(0, 1) < 0.15f ? "#857B6D" : colour;
            for (float y = step / 2; y < high; y += step) { wall.Box(Sculpt.At(0, y, deep), new Vector3(w, step + 0.02f, 0.06f), Board(), 0.004f, -1, Vector3.right); if (!open) wall.Box(Sculpt.At(0, y, 0, 4), new Vector3(w, step + 0.02f, 0.06f), Board(), 0.004f, -1, Vector3.right); }
            for (float y = step / 2; y < high + rise - 0.1f; y += step) { float long1 = y < high ? deep : deep * (1 - (y - high) / rise); foreach (int s in new[] { -1, 1 }) wall.Box(Sculpt.At(s * e, y, half, 0, 0, s * 4), new Vector3(0.06f, step + 0.02f, long1), Board(), 0.004f, -1, Vector3.forward); }
            foreach (int a in new[] { -1, 1 }) foreach (float z in new[] { 0, deep }) wood.Box(Sculpt.At(a * e, high / 2, z), new Vector3(0.2f, high, 0.2f), trim);
            if (open) dark.Box(Sculpt.At(0, high / 2, deep - 0.06f), new Vector3(w - 0.1f, high, 0.03f), "#2A1F18", 0, 0); wood.Box(Sculpt.At(0, high - 0.08f, 0), new Vector3(w + 0.1f, 0.2f, 0.18f), trim);
            foreach (int s in new[] { -1, 1 })
            {
                // The slope to the camera hangs over by its own length.
                float more = s < 0 ? over : 0.45f, flat = half + more, run = Mathf.Sqrt(half * half + rise * rise) * flat / half, slope = Mathf.Atan2(rise, half) * Mathf.Rad2Deg; int rows = Mathf.RoundToInt(run / 0.42f);
                dark.Net(Matrix4x4.identity, "#2E221A", 2, 2, false, (i, k) => { float x = (i - 1) * (e + 0.35f) * -s, u = k / 2f; return new Vector3(x, high + rise - (1 - u) * flat * rise / half - 0.04f, half + s * flat * (1 - u)); });
                for (int r = 0; r < rows; r++)
                {
                    float k = (r + 0.35f) / rows; for (float x = -e - 0.45f, one; x < e + 0.4f; x += one) { one = wood.R(0.34f, 0.58f); wood.Box(Sculpt.At(x + one / 2, high + rise - (1 - k) * flat * rise / half + 0.05f + wood.R(0, 0.03f), half + s * flat * (1 - k), s * (slope - 4) + wood.R(-2, 2), wood.R(-3, 3), wood.R(-2, 2)), new Vector3(one - 0.015f, 0.045f, 0.66f), Weather(wood, shakes, x, k, s, seed), 0.014f, 0, Vector3.forward); }
                }
            }
            wood.Box(Sculpt.At(0, high + rise + 0.07f, half), new Vector3(w + 0.9f, 0.07f, 0.34f), shakes[0]);
            wood.Put("Дом", g); wall.Put("Стены", g); dark.Put("Тень", g); var box = g.gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(0, (high + rise) / 2, half); box.size = new Vector3(w, high + rise, deep); paths.ShutBox(h.At, h.wide / 2, h.deep / 2 + 0.4f); return g;
        }

        void Gap(Sculpt dark, Sculpt wood, Vector3 at, float wide, float tall, string trim) { dark.Box(Sculpt.At(at.x, at.y, at.z), new Vector3(wide, tall, 0.03f), "#33424A", 0, 0); foreach (int s in new[] { -1, 1 }) { wood.Box(Sculpt.At(at.x + s * wide / 2, at.y, at.z - 0.03f), new Vector3(0.1f, tall + 0.16f, 0.1f), trim); wood.Box(Sculpt.At(at.x, at.y + s * tall / 2, at.z - 0.03f), new Vector3(wide + 0.2f, 0.1f, 0.12f), trim); } wood.Box(Sculpt.At(at.x, at.y, at.z - 0.02f), new Vector3(0.05f, tall, 0.05f), trim); wood.Box(Sculpt.At(at.x, at.y, at.z - 0.02f), new Vector3(wide, 0.05f, 0.05f), trim); }

        void NearSide()
        {
            string[] shakes = { "#6E5139", "#7A6650", "#5F4A38", "#857B6D" }; var straw = new Sculpt(Kind.Leaf, 431); string[] dry = { "#C9AE62", "#B89A50", "#D8C07C" };
            void Heap(Vector3 at, float wide, float tall, float deep) { straw.Net(Matrix4x4.Translate(at), "#B89A50", 10, 26, true, (r, k) => { float a = k / 26f * 2 * Mathf.PI, u = r / 10f, q = Mathf.Cos(u * Mathf.PI / 2) * (1 + 0.16f * (Mathf.PerlinNoise(Mathf.Sin(a) * 2 + at.x, Mathf.Cos(a) * 2 + u * 2) - 0.5f)); return new Vector3(Mathf.Sin(a) * wide * q, tall * Mathf.Sin(u * Mathf.PI / 2), Mathf.Cos(a) * deep * q); }, (p, c) => { var t = Sculpt.Tone(c, 0.7f + 0.6f * Mathf.PerlinNoise(p.x * 9, p.y * 5 + p.z * 9)); t.a = 0; return t; }); int many = (int)(wide * deep * 240); for (int i = 0; i < many; i++) { float a = straw.R(0, 6.28f), u = Mathf.Pow(straw.R(0, 1), 0.8f), q = Mathf.Cos(u * Mathf.PI / 2) * 1.02f; var p = at + new Vector3(Mathf.Sin(a) * wide * q, tall * Mathf.Sin(u * Mathf.PI / 2), Mathf.Cos(a) * deep * q); var d = new Vector3(straw.R(-0.3f, 0.3f), straw.R(-0.22f, 0.1f), straw.R(-0.3f, 0.3f)); straw.Leaf(p - d * 0.3f, p + d, 0.022f, 0.002f, Vector3.up, dry[i % 3], "#E4D29A"); } }

            // The stable: open stalls with low doors, hay behind.
            {
                var h = Near("stable"); const float high = 2.7f; var g = Shed("Конюшня", h, high, 2, "#8E5A42", "#E0D2B2", shakes, 0.9f, true); var wood = new Sculpt(Kind.Old, 432); float e = h.wide / 2 - 0.3f;
                for (int i = 0; i <= 4; i++) { float x = Mathf.Lerp(-e, e, i / 4f); wood.Box(Sculpt.At(x, high / 2, -0.02f), new Vector3(0.18f, high, 0.2f), "#E0D2B2"); wood.Box(Sculpt.At(x, 0.9f, 4), new Vector3(0.07f, 1.8f, 7.6f), "#7A5A3C"); if (i == 4) break; float mid = x + e / 4; for (int k = 0; k < 9; k++) wood.Box(Sculpt.At(mid + (k - 4) * 0.31f, 0.68f, -0.04f), new Vector3(0.3f, 1.2f, 0.05f), wood.Pick("#8B6A48", "#9A7A55", "#7F6448"), 0.006f); foreach (float y in new[] { 0.25f, 1.15f }) wood.Box(Sculpt.At(mid, y, -0.08f), new Vector3(2.75f, 0.14f, 0.04f), "#E0D2B2"); wood.Box(Sculpt.At(mid, 0.7f, -0.085f, 0, 0, i % 2 == 0 ? 18 : -18), new Vector3(2.7f, 0.12f, 0.035f), "#E0D2B2"); }
                wood.Put("Стойла", g); tied.Add(new Horse(g, new Vector3(-e * 0.75f, 0, 1.2f), 176, 3, false, false).Wake()); tied.Add(new Horse(g, new Vector3(e * 0.25f, 0, 1.3f), 184, 1, false, false).Wake());
                Shapes.Thing("Barrel2", g, new Vector3(e - 0.3f, 0, -0.7f), 20, 1.1f); Shapes.Thing("Bucket", g, new Vector3(e - 1.2f, 0, -0.6f), 70, 0.8f); Yard.Wheel(g, new Vector3(-e + 0.1f, 0.6f, -0.35f), 12);
            }
            // The hay barn is only a roof on posts, a big heap under it and a stack beside.
            {
                var h = Near("hay"); var g = Shed("Сеновал", h, 3.2f, 1.8f, "#9A7A55", "#6E5139", new[] { "#857B6D", "#938877", "#7A6650" }, 0.5f, true); g.GetComponent<BoxCollider>().size *= 0.98f; var p = g.localPosition; Heap(p + new Vector3(0.4f, 0, 4.4f), 3, 2.6f, 2.9f); Heap(p + new Vector3(-1.6f, 0, 0.2f), 1.1f, 0.8f, 0.9f);
                var fork = new Sculpt(Kind.Old, 433); fork.Post(Sculpt.At(1.7f, 0.9f, -0.3f, 14, 0, 6), 0.02f, 1.8f, "#B9854F"); fork.Put("Вилы", g);
            }
            // The paddock: rails, three horses, water.
            {
                var h = Near("paddock"); var rail = new Sculpt(Kind.Old, 434); float e = h.wide / 2, d = h.deep / 2; var corner = new[] { new Vector3(h.x - e, 0, h.z - d), new Vector3(h.x + e, 0, h.z - d), new Vector3(h.x + e, 0, h.z + d), new Vector3(h.x - e, 0, h.z + d) };
                var bent = new List<Vector2>(); for (int s = 0; s < 4; s++) { Vector3 a = corner[s], b = corner[(s + 1) % 4], m = (a + b) / 2, off = (m - new Vector3(h.x, 0, h.z)).normalized * (s % 2 == 0 ? 0.38f : -0.3f); bent.Add(new Vector2(a.x + rail.R(-0.3f, 0.3f), a.z + rail.R(-0.25f, 0.25f))); bent.Add(new Vector2(m.x + off.x, m.z + off.z)); } Rails(rail, bent.ToArray(), true, 1.25f, 3, 434, shakes);
                var trough = new Vector3(h.x + 2.6f, 0, h.z + d - 1); trough.y = Soil(trough.x, trough.z); foreach (int s in new[] { -1, 1 }) { rail.Box(Matrix4x4.Translate(trough) * Sculpt.At(0, 0.42f, s * 0.3f, s * 8), new Vector3(2, 0.44f, 0.06f), "#7A5A3C"); rail.Box(Matrix4x4.Translate(trough) * Sculpt.At(s * 0.97f, 0.4f, 0), new Vector3(0.07f, 0.5f, 0.66f), "#6E5139"); foreach (int q in new[] { -1, 1 }) rail.Box(Matrix4x4.Translate(trough) * Sculpt.At(s * 0.8f, 0.12f, q * 0.2f, q * 9), new Vector3(0.09f, 0.4f, 0.09f), "#6E5139"); } rail.Box(Matrix4x4.Translate(trough + Vector3.up * 0.22f), new Vector3(1.95f, 0.06f, 0.5f), "#5E4836"); rail.Put("Загон", transform); Pool(trough + Vector3.up * 0.56f, 1.88f, 0.6f);
                var hay = new Vector3(h.x - 4, 0, h.z + 3); hay.y = Soil(hay.x, hay.z); Heap(hay, 0.9f, 0.6f, 0.8f); herd = new Herd(new Vector3(h.x, 0, h.z), h.wide, h.deep, hay, trough, Trodden(straw, hay, trough));
                foreach (var (x, z, turn, look) in new[] { (-2.2f, -0.6f, 120, 6), (2.2f, -1.9f, 262, 2), (0.6f, 1.9f, 305, 8) }) herd.Add(new Horse(transform, new Vector3(h.x + x, Soil(h.x + x, h.z + z), h.z + z), turn, look, false, false).Wake(Soil, false)); paths.ShutBox(h.At, e + 0.1f, d + 0.1f);
            }
            straw.Put("Сено", transform);
            Station();
            // The water tower for the engines.
            {
                var h = Near("tank"); Plot1(h.At, 4, -2, 2); string[] red = { "#8A4A36", "#7E4331", "#94533D" }, grey = { "#857B6D", "#7A6650", "#938877" }, green = { "#5F6F58", "#56654F", "#6B7A62" }; Tank(h.At, 1, 0, 438, red, true);
                // Three more behind the houses: a town of wood is afraid of fire.
                Tank(On(-33, 21.8f), 0.92f, 12, 470, grey, false); Tank(On(21.6f, 21.9f), 0.92f, -8, 474, green, false); Tank(On(46.4f, 22), 0.88f, 20, 478, red, false);
            }
            // The store house for the goods that came by rail.
            {
                var h = Near("depot"); var g = Shed("Склад грузов", h, 3, 1.7f, "#7E6A54", "#4B3A2C", shakes, 1.1f, false); var wood = new Sculpt(Kind.Old, 440); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) wood.Box(Sculpt.At(s * 2.2f + (i - 2.5f) * 0.36f, 1.25f, -0.08f), new Vector3(0.35f, 2.4f, 0.06f), wood.Pick("#8B6A48", "#9A7A55"), 0.006f); foreach (int s in new[] { -1, 1 }) foreach (float y in new[] { 0.4f, 2.1f }) wood.Box(Sculpt.At(s * 2.2f, y, -0.13f), new Vector3(2.1f, 0.16f, 0.05f), "#4B3A2C"); wood.Put("Ворота", g);
                foreach (var (x, y, z, turn, size) in new[] { (-4f, 0f, -1.1f, 10f, 1.3f), (-3, 0, -1.3f, -14, 1.2f), (-3.5f, 0.75f, -1.2f, 30, 1), (0.1f, 0, -1, 4, 1.2f), (4, 0, -1.2f, 22, 1.3f) }) Shapes.Thing("Crate", g, new Vector3(x, y, z), turn, size); foreach (var (x, z) in new[] { (0.9f, -1.3f), (1.7f, -1.7f), (-1.4f, -1.9f) }) Shapes.Thing("Barrel1", g, new Vector3(x, 0, z), x * 50, 1.1f);
            }
        }

        /// <summary>Still water in a trough: the same clear water as in a stream, the bottom is seen through it.</summary>
        void Pool(Vector3 at, float wide, float deep)
        {
            const int n = 8; var v = new List<Vector3>(); var u = new List<Vector2>(); var flow = new List<Vector4>(); var t = new List<int>(); for (int i = 0; i <= n; i++) for (int k = 0; k < 2; k++) { float x = (i / (float)n - 0.5f) * wide, z = (k - 0.5f) * deep; v.Add(at + new Vector3(x, 0, z)); u.Add(new Vector2(x * 2.4f, z * 2.4f)); flow.Add(new Vector4(1, 0, 0.12f, 0)); if (i > 0 && k > 0) { int a = (i - 1) * 2; t.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 }); } }
            var mesh = new Mesh { name = "Вода" }; mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetUVs(1, flow); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); Shapes.Put("Вода в корыте", transform, mesh, Kind.Water).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>A water tower: for the engines, and in the yards against fire.</summary>
        void Tank(Vector3 at, float size, float turn, int seed, string[] tone, bool spout)
        {
            var g = Shapes.Group("Водокачка", transform, at, turn); g.localScale = Vector3.one * size; var wood = new Sculpt(Kind.Old, seed); var iron = new Sculpt(Kind.Iron, seed + 1); string[] shakes = { "#6E5139", "#7A6650", "#5F4A38", "#857B6D" };
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { wood.Box(Sculpt.At(a * 1.15f, 1.5f, b * 1.15f, b * 3, 0, -a * 3), new Vector3(0.24f, 3.1f, 0.24f), "#6E5139"); } for (int q = 0; q < 4; q++) foreach (int s in new[] { -1, 1 }) wood.Box(Matrix4x4.Rotate(Quaternion.Euler(0, q * 90, 0)) * Sculpt.At(0, 1.5f, -1.2f, 0, 0, s * 44), new Vector3(0.1f, 3.3f, 0.06f), "#5E4836");
                wood.Box(Sculpt.At(0, 3.1f, 0), new Vector3(3.2f, 0.2f, 3.2f), "#6E5139"); for (int i = 0; i < 26; i++) { float a = i * 360 / 26f; wood.Box(Matrix4x4.Rotate(Quaternion.Euler(0, a, 0)) * Sculpt.At(0, 4.25f, -1.5f, -1.5f), new Vector3(0.365f, 2.2f, 0.07f), wood.Pick(tone), 0.004f, -1, Vector3.up); } foreach (float y in new[] { 3.4f, 4.2f, 5 }) iron.Round(Sculpt.At(0, y, 0), "#3A3632", 26, 1, true, null, 0, 360, new Vector2(1.57f, 0), new Vector2(1.58f, 0.03f), new Vector2(1.57f, 0.07f));
                for (int i = 0; i < 26; i++) { float a = i * 360 / 26f; wood.Box(Matrix4x4.Rotate(Quaternion.Euler(0, a, 0)) * Sculpt.At(0, 5.75f, -0.88f, -30), new Vector3(0.24f, 0.05f, 2.05f), wood.Pick(shakes), 0.01f, 0, Vector3.forward); } wood.Post(Sculpt.At(0, 6.4f, 0), 0.07f, 0.5f, "#6E5139"); if (spout) iron.Post(Sculpt.At(0, 3.5f, -2.5f, 62), 0.1f, 2.1f, "#4B4641"); for (int i = 0; i < 9; i++) wood.Box(Sculpt.At(1.62f, 0.3f + i * 0.5f, 0), new Vector3(0.05f, 0.05f, 0.42f), "#7A6650"); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(1.62f, 2.45f, s * 0.22f), new Vector3(0.07f, 4.9f, 0.06f), "#6E5139"); if (!spout) { iron.Post(Sculpt.At(0, 1.9f, -0.9f), 0.05f, 2.4f, "#4B4641"); Shapes.Thing("Barrel1", g, new Vector3(0, 0, -1.9f), 30, 1.05f); Shapes.Thing("Bucket", g, new Vector3(0.75f, 0, -1.9f), 80, 0.75f); }
            wood.Put("Бак", g); iron.Put("Обручи", g); paths.ShutRound(at, 1.8f * size);
        }

        /// <summary>People go up the hill by the lanes only, not through somebody's yard.</summary>
        void Yards() => paths.Shut(p => (p.z > 18 && p.z < 25.4f || p.z > 42 && p.z < 47) && !System.Array.Exists(Plan.lanes, l => p.z > l.a && p.z < l.b && Mathf.Abs(p.x - l.x) < 1.35f) ? 0 : 9, 0.1f);

        /// <summary>Sleepers, rails and broken stone under them. The line goes from hill to hill.</summary>
        void Track()
        {
            float z = Plan.track; var wood = new Sculpt(Kind.Wood, 441); var iron = new Sculpt(Kind.Metal, 442); var stone = new Sculpt(Kind.Stone, 443);
            var bed = new Sculpt(Kind.Gravel, 444); bed.Net(Matrix4x4.Translate(new Vector3(0, 0, z)), "#8F8373", 8, 620, false, (r, k) => { float x = k * 0.4f - 124, u = r / 4f - 1, y = High(x, z); return new Vector3(x, y + 0.17f * (1 - Mathf.Pow(Mathf.Abs(u), 3)) - 0.02f, -u * (1.75f + 0.25f * Mathf.PerlinNoise(x * 0.7f, r))); }, (p, c) => { var t = Sculpt.Tone(c, 0.8f + 0.3f * Mathf.PerlinNoise(p.x * 0.7f, p.z * 1.3f + 9)); t = Color.Lerp(t, Shapes.Hex("#6E4A38").linear, Mathf.Clamp01(Mathf.PerlinNoise(p.x * 1.1f + 7, p.z * 2) * 2 - 1.1f) * 0.45f * Mathf.Clamp01(1.3f - Mathf.Abs(p.z))); t.a = 0; return t; });
            for (int i = 0; i < 2400; i++) { float x = stone.R(-112, 112), u = stone.R(-1, 1); u = Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), 0.7f) * 2; stone.Rock(Sculpt.At(x, High(x, z) + 0.17f * (1 - Mathf.Pow(Mathf.Abs(u) / 1.8f, 3)), z + u, stone.R(0, 90), stone.R(0, 360)), new Vector3(stone.R(0.08f, 0.17f), stone.R(0.06f, 0.11f), stone.R(0.08f, 0.15f)), stone.Pick("#9A8F82", "#7A7268", "#B3A898", "#8C7466"), 0.25f, 3, 5); }
            for (float x = -124; x < 124; x += 0.72f) wood.Box(Sculpt.At(x, High(x, z) + 0.19f, z + wood.R(-0.05f, 0.05f), 0, wood.R(-2, 2)), new Vector3(0.24f, 0.12f, 2.5f), wood.Pick("#5E4836", "#6E5A44", "#4E3E30"), 0.01f, 0, Vector3.forward);
            foreach (int s in new[] { -1, 1 }) for (float x = -124; x < 124; x += 4) { iron.Box(Sculpt.At(x + 2, High(x + 2, z) + 0.3f, z + s * 0.72f), new Vector3(4, 0.11f, 0.05f), "#8A7668", 0, 0.01f); iron.Box(Sculpt.At(x + 2, High(x + 2, z) + 0.255f, z + s * 0.72f), new Vector3(4, 0.02f, 0.13f), "#5A4A40", 0, 0); }
            bed.Put("Насыпь", transform); stone.Put("Камни насыпи", transform); wood.Put("Шпалы", transform); iron.Put("Рельсы", transform); paths.Shut(p => Mathf.Abs(p.z - z) < 2.2f ? 0 : 9, 0.1f); train = Train.Make(transform, z + 0);
        }
        Train train;
    }
}
