using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>The old brick house. Walls and roof are separate groups, later the roof will melt away.</summary>
    public static class House
    {
        const float W = 18, D = 13, High = 3.5f, Ridge = 3.7f, Row = 0.175f;
        /// <summary>Half of the roof along the slope, with the eave.</summary>
        static readonly float Long = Mathf.Sqrt(Ridge * Ridge + D * D / 4) + 0.7f;

        /// <summary>A broken part: what will go away, where the new one will stand, and how it looks when it is done.</summary>
        public class Part { public Place Place; public GameObject Old, New; public void Mend() { if (Old) Old.SetActive(false); if (New) New.SetActive(true); else foreach (var g in Place.GetComponentsInChildren<Ghost>()) Shapes.Put("Новое", Place.transform, g.Shape, Kind.Planks); Place.Glow(false); foreach (var c in Place.GetComponentsInChildren<Collider>()) c.enabled = false; } }
        static Dictionary<string, Part> parts;

        /// <summary>Every broken part is pressed by itself. The names and the prices are in ranch.json.</summary>
        static Part Broken(string id, Transform on, Vector3 middle)
        {
            var g = Shapes.Group(id, on, Vector3.zero); var p = g.gameObject.AddComponent<Place>(); p.Repair = id; p.Named = false; p.Middle = middle; p.LabelHeight = id == "corner" ? 4.4f : id.StartsWith("roof") ? 1.9f : 1.1f;
            return parts[id] = new Part { Place = p };
        }

        /// <summary>Stops the mouse: what is behind the house cannot be pressed through it.</summary>
        static void Solid(Transform on, Matrix4x4 m, Vector3 size) { var g = Shapes.Group("Стена", on, m.GetPosition()); g.localRotation = m.rotation; g.gameObject.AddComponent<BoxCollider>().size = size; }

        public static Dictionary<string, Part> Build(Transform yard)
        {
            parts = new Dictionary<string, Part>();
            var h = Shapes.Group("Дом", yard, new Vector3(0, 0, 12.5f));
            Solid(h, Sculpt.At(0, High / 2, 0), new Vector3(W - 0.3f, High, D - 0.3f));
            Walls(Shapes.Group("Стены", h, Vector3.zero));
            Inside(Shapes.Group("Внутри", h, Vector3.zero));
            Roof(Shapes.Group("Крыша", h, Vector3.zero));
            Porch(Shapes.Group("Крыльцо", h, Vector3.zero));
            return parts;
        }

        static float Noise(float a, float b) => Mathf.PerlinNoise(a + 50, b + 50) - 0.5f;

        // Windows of each side: front, west, back, east. x goes along the wall as seen from its own middle.
        static readonly float[][] windows = { new[] { -7.2f, -4, 4, 7.2f }, new[] { 3.2f, -3 }, new[] { 5, 0, -5f }, new[] { -3.2f, 3 } };

        /// <summary>Is there a brick? The corner to the right of the porch fell down, there is a breach by the left window and bites along the top.</summary>
        static bool Brick(int side, float x, float y)
        {
            if (Opening(side, x, y)) return false;
            float rough = Noise(x * 1.9f + side * 9, y * 2.3f) * 0.9f + Noise(x * 6, y * 7 + side) * 0.35f;
            if (side == 0)
            {
                if (x > 5.3f && y > Mathf.Lerp(3.9f, 0.45f, Mathf.InverseLerp(5.5f, 7.3f, x + rough))) return false;
                float a = (x + 5.55f) / 0.62f, b = (y - 2.75f) / 0.85f; if (a * a + b * b < 1 + rough * 1.6f) return false;
            }
            else if (side == 3)
            {
                if (x < -4.05f && y > Mathf.Lerp(0.45f, 3.9f, Mathf.InverseLerp(-6.3f, -4.35f, x + rough))) return false;
                if (y > High && x < -3.4f + rough) return false;
            }
            else if (side == 1 && y > High + 1.7f + rough * 2) return false; // the top of the west gable
            return true;
        }

        static bool Opening(int side, float x, float y) => side == 0 && Mathf.Abs(x) < 0.7f && y < 2.62f || System.Array.Exists(windows[side], w => Mathf.Abs(x - w) < 0.77f && y > 1.24f && y < 2.46f);

        static Matrix4x4 Facing(int side) => Matrix4x4.Rotate(Quaternion.Euler(0, side * 90, 0));

        /// <summary>Rows of bricks. A run goes on while there are bricks, so every hole has toothed edges.</summary>
        static void Rows(Sculpt brick, int side, string hex, System.Func<float, float, bool> has, float thick = 0.34f)
        {
            float len = side % 2 == 0 ? W : D, off = side % 2 == 0 ? D / 2 : W / 2, top = side % 2 == 0 ? High - 0.4f : High + Ridge; // long walls end under the roof
            for (int row = 0; row * Row < top; row++)
            {
                float y = (row + 0.5f) * Row, half = side % 2 == 0 ? len / 2 : Mathf.Min(len / 2 - 0.34f, len / 2 * (1 - (y - High) / Ridge) - 0.42f), step = 0.2f;
                if (half < 0.15f) break;
                float from = float.NaN;
                for (float x = -half; ; x += step)
                {
                    bool end = x >= half - 0.01f, here = !end && has(Mathf.Floor((x + step / 2) / 0.4f + row % 2 * 0.5f) * 0.4f + 0.2f - row % 2 * 0.2f, y);
                    if (here && float.IsNaN(from)) from = x;
                    if (here || float.IsNaN(from)) { if (end) break; continue; }
                    float to = Mathf.Min(x, half), mid = (from + to) / 2;
                    brick.Origin = new Vector3(mid, y, 0);
                    brick.Box(Facing(side) * Sculpt.At(mid, y, -off + 0.17f), new Vector3(to - from, Row, thick), hex, 0, 0);
                    from = float.NaN; if (end) break;
                }
            }
        }

        /// <summary>The bricks that are gone: a shape for the glowing line and a real wall for later.</summary>
        static Part Gone(string id, Transform h, Vector3 middle, System.Func<int, float, float, bool> where)
        {
            var part = Broken(id, h, middle); var shape = new Sculpt(Kind.Brick, 3); var wall = new Sculpt(Kind.Brick, 3);
            for (int side = 0; side < 4; side++)
            {
                int s = side; bool Lost(float x, float y) => where(s, x, y) && !Opening(s, x, y) && !Brick(s, x, y);
                Rows(shape, s, "#B08A5A", Lost); Rows(wall, s, "#B8674A", Lost);
            }
            Ghost.Put(shape, part.Place.transform); part.New = wall.Put("Новая кладка", h); part.New.SetActive(false); return part;
        }

        static void Walls(Transform h)
        {
            var stone = new Sculpt(Kind.Rubble, 2);
            var brick = new Sculpt(Kind.Brick, 3); var loose = new Sculpt(Kind.Rubble, 4); var wood = new Sculpt(Kind.Planks, 5);
            for (int side = 0; side < 4; side++)
            {
                float len = side % 2 == 0 ? W : D, off = side % 2 == 0 ? D / 2 : W / 2;
                var turn = Matrix4x4.Rotate(Quaternion.Euler(0, side * 90, 0));
                for (float x = -len / 2 - 0.2f; x < len / 2 + 0.1f;)
                {
                    float wide = stone.R(0.5f, 1.1f);
                    stone.Box(turn * Sculpt.At(x + wide / 2, 0.16f, -off - 0.06f), new Vector3(wide - 0.04f, stone.R(0.36f, 0.5f), 0.5f), stone.Pick("#9A8F82", "#8F857A", "#A79C8E"), 0.05f, 0.05f);
                    x += wide;
                }
                int wall = side; Rows(brick, side, "#A9583C", (x, y) => Brick(wall, x, y));
                // Bricks that moved, faded or fell out.
                for (int i = 0; i < len * 7; i++)
                {
                    float x = loose.R(-len / 2 + 0.3f, len / 2 - 0.3f), y = 0.5f + Mathf.Floor(loose.R(0, 16)) * Row; bool all = true;
                    foreach (float dx in new[] { -0.3f, 0.3f }) foreach (float dy in new[] { -0.15f, 0.15f }) all &= Brick(side, x + dx, y + dy);
                    if (!all || System.Array.Exists(windows[side], w => Mathf.Abs(x - w) < 1.25f && y > 0.9f && y < 2.8f) || side == 0 && Mathf.Abs(x) < 1.2f) continue;
                    bool hole = i % 5 == 0;
                    loose.Box(turn * Sculpt.At(x, y, -off), new Vector3(0.4f, 0.16f, hole ? 0.03f : loose.R(0.05f, 0.12f)), hole ? "#4A2A20" : loose.Pick("#B8674A", "#94492F", "#C47C5C", "#8A4531"), 0.012f, 0.012f);
                }
                for (int i = 0; i < windows[side].Length; i++)
                {
                    if (side == 0 && i == 3) continue; // fell together with the corner
                    var m = turn * Sculpt.At(windows[side][i], 1.85f, -off); var part = Broken("window_" + (side * 3 + i), h, m.GetPosition()); var on = part.Place.transform;
                    var frame = new Sculpt(Kind.Planks, 50 + side * 3 + i); Window(frame, m, side * 3 + i); frame.Put("Рама", on);
                    Ghost.Put(new Sculpt(Kind.Planks).Box(m * Sculpt.At(0, 0, -0.05f), new Vector3(1.6f, 1.32f, 0.05f), "#B08A5A", 0, 0), on);
                    var size = side % 2 == 0 ? new Vector3(1.9f, 1.7f, 0.5f) : new Vector3(0.5f, 1.7f, 1.9f); part.Place.Also(m.MultiplyPoint3x4(Vector3.back * 0.1f), size);
                }
            }
            stone.Put("Фундамент", h);
            // The chimney lost its top.
            for (float y = 0.1f; y < 8.1f; y += Row)
                foreach (int s in new[] { -1, 1 })
                {
                    if (y > 7.1f + (s > 0 ? 0.75f : 0) + Noise(y * 5, s) * 0.5f) continue;
                    brick.Origin = new Vector3(5.4f + s * 0.29f, y, 0); brick.Box(Sculpt.At(5.4f + s * 0.29f, y, 1.8f), new Vector3(0.58f, Row, 1.15f), "#8E4A36", 0, 0);
                }
            brick.Put("Кирпич", h);

            // What fell from the corner: a slope of bricks, and single ones further away. It goes back into the wall.
            var corner = Gone("corner", h, new Vector3(8, 2.6f, -D / 2), (side, x, y) => side == 0 && x > 4.4f || side == 3 && x < -2.3f); var heap = new Sculpt(Kind.Rubble, 44);
            corner.Place.Also(new Vector3(7.7f, 0.5f, -6.1f), new Vector3(5, 1.2f, 3.6f)); corner.Place.Also(new Vector3(7.4f, 1.8f, -D / 2 + 0.1f), new Vector3(3.4f, 2.8f, 0.5f)); corner.Place.Also(new Vector3(W / 2 - 0.1f, 1.9f, -5.3f), new Vector3(0.5f, 3.4f, 2.4f));
            var breach = Gone("breach", h, new Vector3(-5.55f, 2.35f, -D / 2), (side, x, y) => side == 0 && x < -2); var few = new Sculpt(Kind.Rubble, 45);
            breach.Place.Also(new Vector3(-5.6f, 2.75f, -D / 2), new Vector3(1.25f, 1.2f, 0.5f)); breach.Place.Also(new Vector3(-6.2f, 0.15f, -D / 2 - 2.6f), new Vector3(4.6f, 0.3f, 1.6f));
            var gable = Gone("gable", h, new Vector3(-W / 2, High + 2.6f, 0), (side, x, y) => side == 1 && y > High); gable.Place.Also(new Vector3(-W / 2, High + 2.6f, 0), new Vector3(0.5f, 1.9f, 3.2f));
            for (int i = 0; i < 330; i++)
            {
                float a = heap.R(0, 360) * Mathf.Deg2Rad, r = Mathf.Pow(heap.R(0, 1), 0.7f) * 2.5f, x = 7.7f + Mathf.Cos(a) * r * 1.05f, z = -5.9f + Mathf.Sin(a) * r * 0.75f;
                float pile = Mathf.Max(0, 0.95f * (1 - r / 2.1f)), y = pile * heap.R(0.35f, 1) + 0.06f, big = i % 9 == 0 ? 1.7f : 1;
                heap.Box(Sculpt.At(x, y, z, heap.R(-50, 50), heap.R(0, 360), heap.R(-50, 50)), new Vector3(0.38f * big, 0.17f * big, 0.2f * big), heap.Pick("#A9583C", "#8A4531", "#B8674A", "#7C3E2C", "#C08A70"), 0.03f);
            }
            for (int i = 0; i < 44; i++) (i % 2 == 0 ? few : heap).Box(Sculpt.At(i % 2 == 0 ? loose.R(-8.6f, -3.6f) : loose.R(5, 10.4f), 0.06f, -D / 2 - (i % 2 == 0 ? 1.9f + loose.R(0, 1) * loose.R(0, 1.6f) : loose.R(0.35f, 2.2f)), loose.R(-15, 15), loose.R(0, 180), loose.R(-10, 10)), new Vector3(0.36f, 0.15f, 0.19f), loose.Pick("#A9583C", "#8A4531", "#B8674A"), 0.03f);
            loose.Put("Битый кирпич", h); corner.Old = heap.Put("Упавшие кирпичи", corner.Place.transform); breach.Old = few.Put("Упавшие кирпичи", breach.Place.transform);

            // The door of thick boards hangs a little open.
            var door = Sculpt.At(-0.66f, 0, -D / 2 + 0.06f, 0, 14, -1.5f);
            var way = Broken("door", h, new Vector3(0, 2.1f, -D / 2)); var on1 = way.Place.transform; wood = new Sculpt(Kind.Planks, 46); way.Place.Also(new Vector3(0, 1.4f, -D / 2 - 0.1f), new Vector3(1.8f, 2.6f, 0.5f));
            Ghost.Put(new Sculpt(Kind.Planks).Box(door * Sculpt.At(0.91f, 1.42f, 0), new Vector3(0.25f, 2.3f, 0.07f), "#B08A5A", 0, 0), on1);
            for (int i = 0; i < 5; i++) if (i != 3) wood.Box(door * Sculpt.At(0.13f + i * 0.26f, 1.42f - (i == 1 ? 0.07f : 0), 0), new Vector3(0.25f, i == 4 ? 2.05f : 2.3f, 0.07f), wood.Pick("#6B4630", "#5B3B26", "#74503A"), 0.014f);
            foreach (float y in new[] { 0.8f, 2 }) wood.Box(door * Sculpt.At(0.65f, y, -0.06f), new Vector3(1.25f, 0.18f, 0.05f), "#4F3322", 0.012f);
            foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * 0.78f, 1.45f, -D / 2 - 0.05f), new Vector3(0.22f, 2.5f, 0.2f), "#7A6048", 0.02f);
            wood.Box(Sculpt.At(0, 2.72f, -D / 2 - 0.05f, 0, 0, 1.2f), new Vector3(2, 0.24f, 0.22f), "#7A6048", 0.02f);
            wood.Put("Дверь", on1);
        }

        /// <summary>The window looks to -z of its matrix. No glass is left: here and there a piece of the frame, or boards nailed over.</summary>
        static void Window(Sculpt wood, Matrix4x4 m, int trouble)
        {
            const string frame = "#84694C";
            foreach (int s in new[] { -1, 1 })
            {
                wood.Box(m * Sculpt.At(s * 0.8f, 0, -0.05f, 0, 0, wood.R(-1, 1)), new Vector3(0.15f, 1.42f, 0.16f), frame, 0.018f);
                if (s < 0 || trouble % 4 != 2) wood.Box(m * Sculpt.At(0, s * 0.66f, -0.05f, 0, 0, wood.R(-1, 1)), new Vector3(1.72f, 0.14f, 0.16f), frame, 0.018f);
                wood.Box(m * Sculpt.At(s * 0.74f, 0, 0.18f), new Vector3(0.05f, 1.24f, 0.32f), "#5E4A38", 0.01f);
            }
            wood.Box(m * Sculpt.At(0, -0.77f, -0.1f, 0, 0, trouble % 4 == 1 ? 4 : 0), new Vector3(1.9f, 0.09f, 0.32f), "#8E7253", 0.02f);
            if (trouble % 4 == 0) { wood.Box(m * Sculpt.At(0, 0.3f, -0.17f, 0, 0, 9), new Vector3(1.95f, 0.22f, 0.05f), "#A48B6A", 0.02f); wood.Box(m * Sculpt.At(0.03f, -0.18f, -0.17f, 0, 0, -12), new Vector3(1.9f, 0.2f, 0.05f), "#93795A", 0.02f); }
            else if (trouble % 4 == 1) wood.Box(m * Sculpt.At(0.08f, 0.28f, -0.04f, 0, 0, 11), new Vector3(0.06f, 0.66f, 0.06f), frame, 0.008f);
            else if (trouble % 4 == 2) { wood.Box(m * Sculpt.At(0, 0, -0.04f), new Vector3(0.06f, 1.2f, 0.06f), frame, 0.008f); wood.Box(m * Sculpt.At(-0.38f, 0.05f, -0.04f), new Vector3(0.74f, 0.05f, 0.06f), frame, 0.008f); }
        }

        /// <summary>What is seen through the holes: the floor, inner walls, fallen beams and dirt.</summary>
        static void Inside(Transform h)
        {
            var wood = new Sculpt(Kind.Planks, 41); var dirt = new Sculpt(Kind.Rubble, 42); var brick = new Sculpt(Kind.Brick, 43);
            for (float x = -W / 2 + 0.55f; x < W / 2 - 0.4f; x += 0.36f)
                for (float z = -D / 2 + 0.4f; z < D / 2 - 1; z += 3.05f)
                    if (wood.R(0, 1) > 0.05f) wood.Box(Sculpt.At(x, 0.16f + wood.R(-0.015f, 0.015f), z + 1.5f), new Vector3(0.34f, 0.07f, 2.97f), wood.Pick("#5E4A38", "#54422F", "#6A543E"), 0.012f);
            for (int row = 0; row * Row < High; row++)
                foreach (var (wall, from, to) in new[] { (2.6f, -6.1f, -1.2f), (2.6f, 0.1f, 6.1f), (-2.9f, -6.1f, 0.5f), (-2.9f, 1.8f, 6.1f) })
                {
                    float y = (row + 0.5f) * Row, cut = y > 2.3f ? Mathf.Max(0, Noise(row * 0.7f, wall) + 0.45f) * (y - 2.1f) * 1.3f : 0;
                    brick.Origin = new Vector3((from + to) / 2, y, 0);
                    brick.Box(Sculpt.At(wall, y, (from + to + cut) / 2, 0, 90, 0), new Vector3(to - from - cut, Row, 0.24f), "#8E5A44", 0, 0);
                }
            brick.Put("Внутренние стены", h);
            void Fallen(float x, float y, float z, float turn, float lean, float len) => wood.Box(Sculpt.At(x, y, z, 0, turn, lean), new Vector3(len, 0.17f, 0.15f), wood.Pick("#6E5842", "#7C6650"), 0.02f);
            Fallen(6.4f, 1.15f, -4.6f, 35, 27, 4.4f); Fallen(7.5f, 0.9f, -4, -50, 20, 3.8f); Fallen(8.3f, 0.75f, -6.5f, 20, -24, 3.2f); Fallen(-5.6f, 0.9f, -2, 60, 24, 4); Fallen(-4.6f, 0.5f, -0.6f, 15, 9, 3); Fallen(-6, 0.35f, 0.4f, -25, 3, 2.6f);
            for (int i = 0; i < 260; i++)
            {
                bool corner = i % 2 == 0; float a = dirt.R(0, 6.28f), r = Mathf.Sqrt(dirt.R(0, 1)) * (corner ? 2.6f : 2.2f), x = (corner ? 6.3f : -5.2f) + Mathf.Cos(a) * r, z = (corner ? -3.6f : -1) + Mathf.Sin(a) * r;
                var at = Sculpt.At(x, 0.22f + Mathf.Max(0, 1 - r / 2) * 0.3f * dirt.R(0, 1), z, dirt.R(-25, 25), dirt.R(0, 360), dirt.R(-25, 25));
                if (i % 3 == 0) wood.Box(at, new Vector3(0.36f, 0.05f, 0.62f), wood.Pick("#7C6650", "#65564A", "#8A735A"), 0.02f, -1, Vector3.forward); else dirt.Box(at, new Vector3(0.34f, 0.15f, 0.19f), dirt.Pick("#8A4531", "#A9583C", "#8F857A"), 0.03f);
            }
            wood.Put("Пол и балки", h); dirt.Put("Мусор", h);
        }

        /// <summary>The old roof gives way in the middle and even more above the fallen corner. k is 0 at the eave and 1 at the ridge.</summary>
        static float Sag(float x, float k) => -0.5f * Mathf.Exp(-(x - 2.2f) * (x - 2.2f) / 22) * Mathf.SmoothStep(0, 1, k * 1.2f);

        /// <summary>Where the roof is gone. z goes up the slope, front is the side with the porch. Big 1 is the edge of a hole, less is deeper inside.</summary>
        static float Hole(bool front, float x, float z) => Mathf.Min(Hole(front, 0, x, z), Hole(front, 1, x, z));
        static float Hole(bool front, int which, float x, float z)
        {
            float rough = Noise(x * 0.9f, z * 0.9f + (front ? 0 : 30)) * 0.75f + Noise(x * 3.1f, z * 3.1f) * 0.35f;
            float E(float cx, float cz, float rx, float rz) { float a = (x - cx) / rx, b = (z - cz) / rz; return Mathf.Sqrt(a * a + b * b) + rough; }
            return front ? which == 0 ? E(9.3f, -4, 4.5f, 4.6f) : E(-4.9f, 0.7f, 2.6f, 2) : which == 0 ? E(-2, 1.4f, 1.7f, 1.3f) : E(6.5f, -1.5f, 1.3f, 1);
        }

        /// <summary>Rows of split shingles. Some slipped, some are gone.</summary>
        static void Shingles(Sculpt s, Matrix4x4 m, float wide, float len, System.Func<float, float, bool> gone, System.Func<float, float, float> low, float worn)
        {
            string[] tone = { "#7C6650", "#6E5A48", "#8A735A", "#65564A", "#917B62", "#75604A" };
            const float row = 0.52f;
            for (float z = -len / 2; z < len / 2 - 0.1f; z += row)
                for (float x = -wide / 2; x < wide / 2;)
                {
                    float w = Mathf.Min(s.R(0.28f, 0.6f), wide / 2 - x + 0.05f); bool slip = s.R(0, 1) < worn;
                    if (!gone(x + w / 2, z + 0.26f) && s.R(0, 1) > worn)
                        s.Box(m * Sculpt.At(x + w / 2, 0.07f + low(x + w / 2, z + 0.26f) + (slip ? 0.05f : 0), z + 0.26f - (slip ? 0.16f : 0) + s.R(-0.05f, 0.05f), -5 - (slip ? 6 : 0), slip ? s.R(-20, 20) : s.R(-2.5f, 2.5f), s.R(-2, 2)),
                            new Vector3(w - 0.025f, 0.06f, 0.68f), s.Pick(tone), 0.016f, 0.014f, Vector3.forward);
                    x += w;
                }
        }

        static void Roof(Transform h)
        {
            float slope = Mathf.Atan2(Ridge, D / 2) * Mathf.Rad2Deg;
            var wood = new Sculpt(Kind.Planks, 11); var bones = new Sculpt(Kind.Planks, 12);
            foreach (int s in new[] { -1, 1 })
            {
                bool front = s < 0;
                // z of the matrix goes up the slope
                var m = Matrix4x4.Rotate(Quaternion.Euler(0, front ? 0 : 180, 0)) * Sculpt.At(0, High + Ridge / 2 - 0.1f, -(D / 4 + 0.15f), -slope);
                float Low(float x, float z) => Sag(front ? x : -x, z / Long + 0.5f);
                float Edge(float x, float z) => Hole(front, x, z);
                void Beam(Vector3 a, Vector3 b, float wide, float tall, string hex) { var d = b - a; bones.Box(m * Matrix4x4.TRS((a + b) / 2, Quaternion.LookRotation(d, Vector3.up), Vector3.one), new Vector3(wide, tall, d.magnitude), hex, 0.015f, 0.014f, Vector3.forward); }
                Solid(h, m * Sculpt.At(0, -0.4f, 0), new Vector3(W + 0.6f, 0.5f, Long - 0.2f));
                // What will be closed: small pieces of a new roof over every hole.
                for (int k = 0; k < 2; k++)
                {
                    var (x0, x1, z0, z1) = front ? k == 0 ? (4.6f, 9.5f, -Long / 2, 1f) : (-7.8f, -2f, -1.6f, 3f) : k == 0 ? (-3.9f, 0f, -0.1f, 2.9f) : (5f, 8f, -2.7f, -0.3f);
                    var middle = new Vector3((x0 + x1) / 2, 0, (z0 + z1) / 2); var part = Broken(front ? k == 0 ? "roof_corner" : "roof_left" : k == 0 ? "roof_back" : "roof_back_small", h, m.MultiplyPoint3x4(middle)); var lid = new Sculpt(Kind.Planks);
                    for (float x = x0; x < x1; x += 0.25f) for (float z = z0; z < z1; z += 0.25f) if (Hole(front, k, x + 0.125f, z + 0.125f) < 1.08f) lid.Box(m * Sculpt.At(x + 0.125f, Low(x, z) + 0.07f, z + 0.125f), new Vector3(0.27f, 0.05f, 0.27f), "#B08A5A", 0, 0);
                    Ghost.Put(lid, part.Place.transform);
                    var press = Shapes.Group("Нажать", part.Place.transform, m.MultiplyPoint3x4(middle + Vector3.up * 0.05f)); press.localRotation = m.rotation; press.gameObject.AddComponent<BoxCollider>().size = new Vector3(x1 - x0 - 0.5f, 0.4f, z1 - z0 - 0.4f);
                }
                // Rafters: bare in the holes, snapped over the fallen corner.
                for (float x = -W / 2 + 0.1f; x < W / 2 + 0.2f; x += 1.08f)
                {
                    float from = -Long / 2 + 0.1f, to = Long / 2 - 0.05f;
                    if (front && x > 5.6f) from = Mathf.Lerp(-2.6f, 0.9f, Mathf.InverseLerp(5.6f, 9, x)) + bones.R(-0.7f, 0.7f);
                    Beam(new Vector3(x, Low(x, from) - 0.2f, from), new Vector3(x, Low(x, to) - 0.2f, to), 0.13f, 0.2f, bones.Pick("#7C6650", "#6E5842", "#866C4E"));
                }
                // Thin battens across the rafters; around a hole they stick out at different lengths.
                for (float z = -Long / 2 + 0.2f; z < Long / 2; z += 0.52f)
                    for (float x = -W / 2 - 0.45f; x < W / 2 + 0.4f; x += 0.54f)
                    {
                        float e = Edge(x + 0.27f, z); if (e < 0.72f || e < 1 && bones.R(0, 1) < 0.3f) continue;
                        float drop = e < 1 ? bones.R(-0.12f, 0.02f) : 0;
                        Beam(new Vector3(x - 0.02f, Low(x, z) - 0.06f, z), new Vector3(x + 0.56f, Low(x + 0.54f, z) - 0.06f + drop, z + (e < 1 ? bones.R(-0.08f, 0.08f) : 0)), 0.12f, 0.05f, bones.Pick("#A07A4C", "#8C7353", "#96784F"));
                        // No light comes through where the roof is whole.
                        if (e > 1.16f) bones.Box(m * Sculpt.At(x + 0.27f, Low(x + 0.27f, z + 0.26f) - 0.03f, z + 0.26f), new Vector3(0.56f, 0.02f, 0.54f), "#2E241C", 0, 0);
                    }
                Shingles(wood, m, W + 1, Long, (x, z) => Edge(x, z) < 1.06f, Low, 0.07f);
                // An old patch: somebody has tried already.
                if (front) for (int i = 0; i < 4; i++) wood.Box(m * Sculpt.At(1.9f, 0.19f + Low(1.9f, 1 + i * 0.33f), 1 + i * 0.33f, 0, 8 + wood.R(-4, 4), 0), new Vector3(i == 2 ? 1.5f : 2.1f, 0.06f, 0.31f), "#A98A62", 0.02f);
                // Boards along the edges; the right front one broke together with the corner.
                foreach (int e in new[] { -1, 1 })
                {
                    bool broken = front && e > 0; float from = broken ? 0.9f : -Long / 2;
                    Beam(new Vector3(e * (W / 2 + 0.52f), Low(e * 9.5f, from), from), new Vector3(e * (W / 2 + 0.52f), Low(e * 9.5f, Long / 2), Long / 2), 0.14f, 0.32f, "#7A6048");
                }
                if (front)
                {
                    Beam(new Vector3(-W / 2 - 0.55f, -0.05f, -Long / 2 - 0.03f), new Vector3(3.9f, -0.05f, -Long / 2 - 0.03f), 0.1f, 0.24f, "#7A6048");
                    Beam(new Vector3(3.9f, -0.06f, -Long / 2 - 0.02f), new Vector3(6.3f, -0.95f, -Long / 2 + 0.5f), 0.1f, 0.22f, "#7A6048"); // still hangs on a nail
                }
                else Beam(new Vector3(-W / 2 - 0.55f, -0.05f, -Long / 2 - 0.03f), new Vector3(W / 2 + 0.55f, -0.05f, -Long / 2 - 0.03f), 0.1f, 0.24f, "#7A6048");
            }
            for (float x = -W / 2 - 0.4f; x < W / 2 + 0.3f; x += 0.8f)
                foreach (int s in new[] { -1, 1 })
                    if (wood.R(0, 1) > 0.12f) wood.Box(Sculpt.At(x + 0.4f, High + Ridge + 0.2f + Sag(x + 0.4f, 1), s * 0.13f, s * 32, 0, wood.R(-3, 3)), new Vector3(0.84f, 0.06f, 0.34f), wood.Pick("#7C6650", "#8A735A"), 0.02f);
            wood.Put("Дранка", h); bones.Put("Стропила", h);
        }

        static bool PorchHole(float x, float z) => (x - 1.7f) * (x - 1.7f) + (z + 0.7f) * (z + 0.7f) < 0.5f + Noise(x * 2, z * 2);

        static void Porch(Transform h)
        {
            var wood = new Sculpt(Kind.Planks, 21); var part = Broken("porch", h, new Vector3(1.7f, 2.9f, -D / 2 - 1.6f)); var lid = new Sculpt(Kind.Planks); var rail = new Sculpt(Kind.Planks, 22);
            lid.Box(Sculpt.At(-2.45f + 11 * 0.35f, 0.3f, -D / 2 - 1.1f), new Vector3(0.33f, 0.09f, 2.2f), "#B08A5A", 0, 0);
            for (int i = 0; i < 6; i++) lid.Box(Sculpt.At(2.35f, 0.72f, -D / 2 - 0.35f - i * 0.27f), new Vector3(0.07f, 0.8f, 0.07f), "#B08A5A", 0, 0);
            lid.Box(Sculpt.At(2.35f, 1.14f, -D / 2 - 1), new Vector3(0.12f, 0.09f, 2), "#B08A5A", 0, 0);
            part.Place.Also(new Vector3(1.75f, 2.95f, -D / 2 - 1.7f), new Vector3(1.8f, 0.4f, 1.5f)); part.Place.Also(new Vector3(2.35f, 0.75f, -D / 2 - 1), new Vector3(0.4f, 1, 2)); part.Place.Also(new Vector3(1.4f, 0.3f, -D / 2 - 1.1f), new Vector3(0.5f, 0.2f, 2.2f));
            for (int i = 0; i < 15; i++)
            {
                if (i == 11) continue; // a missing board
                wood.Box(Sculpt.At(-2.45f + i * 0.35f, 0.3f + wood.R(-0.012f, 0.012f), -D / 2 - 1.1f, wood.R(-0.7f, 0.7f)), new Vector3(0.33f, 0.09f, 2.2f + wood.R(-0.08f, 0.1f)), wood.Pick("#A48660", "#96784F", "#B09068", "#8C7353"), 0.012f);
            }
            foreach (float z in new[] { -0.3f, -2 }) wood.Box(Sculpt.At(0, 0.17f, -D / 2 + z), new Vector3(5.1f, 0.2f, 0.18f), "#6E5139", 0.02f);
            wood.Box(Sculpt.At(0, 0.13f, -D / 2 - 2.45f, 0, 1.5f), new Vector3(2, 0.2f, 0.42f), "#96784F", 0.02f);
            foreach (int s in new[] { -1, 1 })
            {
                wood.Box(Sculpt.At(s * 2.3f, 1.5f, -D / 2 - 2, 0, 0, s * 1.2f), new Vector3(0.2f, 2.5f, 0.2f), "#8B6A48", 0.02f);
                wood.Box(Sculpt.At(s * 2, 2.45f, -D / 2 - 2, 0, 0, s * 45), new Vector3(0.12f, 0.8f, 0.12f), "#8B6A48", 0.012f);
                // The left railing still stands, the right one gave up.
                if (s < 0) for (int i = 0; i < 6; i++) wood.Box(Sculpt.At(s * 2.35f, 0.72f, -D / 2 - 0.35f - i * 0.27f, wood.R(-3, 3)), new Vector3(0.07f, 0.8f, 0.07f), "#96784F", 0.01f);
                (s < 0 ? wood : rail).Box(Sculpt.At(s * 2.35f, s < 0 ? 1.14f : 0.8f, -D / 2 - 1, s < 0 ? 0 : -20), new Vector3(0.12f, 0.09f, 2), "#A48660", 0.012f);
            }
            wood.Box(Sculpt.At(0, 2.72f, -D / 2 - 2), new Vector3(5.2f, 0.18f, 0.18f), "#8B6A48", 0.015f);
            for (int i = 0; i < 7; i++) wood.Box(Sculpt.At(-2.5f + i * 0.83f, 2.84f, -D / 2 - 1.1f, -9), new Vector3(0.1f, 0.1f, 2.6f), "#6E5842", 0.012f);
            for (int i = 0; i < 6; i++) wood.Box(Sculpt.At(0, 2.72f + i * 0.072f, -D / 2 - 2.3f + i * 0.46f, -9), new Vector3(5.5f, 0.04f, 0.14f), "#96784F", 0.012f);
            Shingles(wood, Sculpt.At(0, 2.9f, -D / 2 - 1.1f, -9), 5.7f, 2.7f, PorchHole, (x, z) => 0, 0.08f);
            var over = Sculpt.At(0, 2.9f, -D / 2 - 1.1f, -9);
            for (float x = 0.6f; x < 2.8f; x += 0.2f) for (float z = -1.35f; z < 0.5f; z += 0.2f) if (PorchHole(x + 0.1f, z + 0.1f)) lid.Box(over * Sculpt.At(x + 0.1f, 0.07f, z + 0.1f), new Vector3(0.21f, 0.05f, 0.21f), "#B08A5A", 0, 0);
            Ghost.Put(lid, part.Place.transform); part.Old = rail.Put("Упавшие перила", part.Place.transform); wood.Put("Доски крыльца", h);
        }
    }
}
