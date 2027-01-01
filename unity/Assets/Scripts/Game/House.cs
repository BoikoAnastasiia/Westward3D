using UnityEngine;

namespace Westward
{
    /// <summary>The old brick house. Walls and roof are separate groups, later the roof will melt away.</summary>
    public static class House
    {
        const float W = 18, D = 13, High = 3.5f, Ridge = 3.7f;

        public static void Build(Transform yard)
        {
            var h = Shapes.Group("Дом", yard, new Vector3(0, 0, 12.5f));
            Walls(Shapes.Group("Стены", h, Vector3.zero));
            Roof(Shapes.Group("Крыша", h, Vector3.zero));
            Porch(Shapes.Group("Крыльцо", h, Vector3.zero));
        }

        static void Walls(Transform h)
        {
            var stone = new Sculpt(Kind.Rubble, 2);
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
            }
            stone.Put("Фундамент", h);

            var brick = new Sculpt(Kind.Brick, 3);
            brick.Box(Sculpt.At(0, High / 2, 0), new Vector3(W, High, D), "#A9583C", 0, 0);
            brick.Box(Sculpt.At(5.4f, 6.2f, 1.8f), new Vector3(1.15f, 3.6f, 1.15f), "#8E4A36", 0, 0);
            brick.Put("Кирпич", h);
            foreach (int s in new[] { -1, 1 }) Shapes.Gable(h, new Vector3(s * (W / 2 - 0.15f), High, 0), 0.3f, D, Ridge, "#A9583C", Kind.Brick);

            // Bricks that moved, faded or fell out.
            var loose = new Sculpt(Kind.Rubble, 4);
            for (int i = 0; i < 260; i++)
            {
                bool front = i % 3 != 0; float x = front ? loose.R(-8.7f, 8.7f) : loose.R(-6.2f, 6.2f), y = 0.5f + Mathf.Floor(loose.R(0, 14)) * 0.2f;
                var m = front ? Sculpt.At(x, y, -D / 2) : Sculpt.At((i % 2 * 2 - 1) * W / 2, y, x, 0, 90, 0);
                bool Near(params float[] mids) => System.Array.Exists(mids, c => Mathf.Abs(x - c) < 1.75f && y > 0.9f && y < 2.9f);
                if (front ? Near(-7.2f, -4, 4, 7.2f) || Mathf.Abs(x) < 1.4f : Near(-3.2f, 3)) continue;
                bool hole = i % 7 == 0;
                loose.Box(m, new Vector3(0.46f, 0.17f, hole ? 0.03f : loose.R(0.05f, 0.12f)), hole ? "#4A2A20" : loose.Pick("#B8674A", "#94492F", "#C47C5C", "#8A4531"), 0.012f, 0.012f);
            }
            for (int i = 0; i < 26; i++) loose.Box(Sculpt.At(loose.R(-8.5f, 8.8f), 0.05f, -D / 2 - loose.R(0.6f, 1.4f), loose.R(-15, 15), loose.R(0, 180), 0), new Vector3(0.4f, 0.16f, 0.2f), loose.Pick("#A9583C", "#8A4531", "#B8674A"), 0.03f);
            loose.Box(Sculpt.At(5.4f, 8.05f, 1.8f), new Vector3(1.5f, 0.22f, 1.5f), "#8F857A", 0.04f, 0.05f);
            loose.Put("Битый кирпич", h);

            var wood = new Sculpt(Kind.Planks, 5); var glass = new Sculpt(Kind.Metal, 6);
            for (int i = 0; i < 4; i++)
            {
                float x = new[] { -7.2f, -4, 4, 7.2f }[i];
                Window(wood, glass, Sculpt.At(x, 1.85f, -D / 2), i);
            }
            foreach (int s in new[] { -1, 1 }) { Window(wood, glass, Sculpt.At(s * W / 2, 1.85f, -3.2f, 0, s * -90, 0), 4 + s); Window(wood, glass, Sculpt.At(s * W / 2, 1.85f, 3, 0, s * -90, 0), 8 + s); }
            foreach (float x in new[] { -5, 0, 5f }) Window(wood, glass, Sculpt.At(x, 1.85f, D / 2, 0, 180, 0), 3);
            // The door of thick boards.
            for (int i = 0; i < 5; i++) wood.Box(Sculpt.At(-0.52f + i * 0.26f, 1.4f, -D / 2 - 0.06f), new Vector3(0.25f, 2.3f, 0.1f), wood.Pick("#6B4630", "#5B3B26", "#74503A"), 0.01f);
            foreach (float y in new[] { 0.8f, 2 }) wood.Box(Sculpt.At(0, y, -D / 2 - 0.12f), new Vector3(1.25f, 0.18f, 0.06f), "#4F3322", 0.01f);
            foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * 0.78f, 1.45f, -D / 2 - 0.05f), new Vector3(0.22f, 2.5f, 0.2f), "#8B6A48", 0.015f);
            wood.Box(Sculpt.At(0, 2.72f, -D / 2 - 0.05f), new Vector3(2, 0.24f, 0.22f), "#8B6A48", 0.015f);
            wood.Put("Рамы и дверь", h); glass.Put("Стёкла", h);
            Shapes.Ball(h, new Vector3(0.45f, 1.35f, -D / 2 - 0.17f), Vector3.one * 0.12f, "#D9B24A");
        }

        /// <summary>The window looks to -z of its matrix. Each has its own trouble.</summary>
        static void Window(Sculpt wood, Sculpt glass, Matrix4x4 m, int trouble)
        {
            const string frame = "#9A7650"; trouble = Mathf.Abs(trouble);
            glass.Box(m * Sculpt.At(0, 0, -0.02f), new Vector3(1.5f, 1.2f, 0.06f), "#22343C", 0, 0);
            foreach (int s in new[] { -1, 1 })
            {
                wood.Box(m * Sculpt.At(s * 0.8f, 0, -0.07f), new Vector3(0.16f, 1.45f, 0.18f), frame, 0.012f);
                wood.Box(m * Sculpt.At(0, s * 0.66f, -0.07f), new Vector3(1.76f, 0.15f, 0.18f), frame, 0.012f);
            }
            wood.Box(m * Sculpt.At(0, -0.78f, -0.14f), new Vector3(2, 0.1f, 0.34f), "#A8845A", 0.012f);
            wood.Box(m * Sculpt.At(0, 0, -0.06f), new Vector3(0.07f, 1.2f, 0.08f), frame); wood.Box(m * Sculpt.At(0, 0.05f, -0.06f), new Vector3(1.5f, 0.06f, 0.08f), frame);
            // Shutters: green paint is almost gone, one hangs on a single hinge.
            foreach (int s in new[] { -1, 1 })
            {
                if (trouble % 4 == 1 && s > 0) continue;
                bool hangs = trouble % 4 == 2 && s < 0;
                var at = m * Sculpt.At(s * 1.22f, hangs ? -0.12f : 0, -0.1f, 0, 0, hangs ? 13 : 0);
                for (int i = 0; i < 3; i++) wood.Box(at * Sculpt.At(-0.21f + i * 0.21f, 0, 0), new Vector3(0.2f, 1.4f, 0.06f), wood.Pick("#6F8069", "#7D8A70", "#66755F"), 0.015f);
                foreach (float y in new[] { -0.48f, 0.48f }) wood.Box(at * Sculpt.At(0, y, -0.05f), new Vector3(0.62f, 0.11f, 0.05f), "#5E6D58", 0.01f);
            }
            if (trouble % 4 == 0) foreach (float a in new[] { 17f, -14f }) wood.Box(m * Sculpt.At(0, a / 60, -0.2f, 0, 0, a), new Vector3(1.95f, 0.22f, 0.06f), "#A48B6A", 0.02f);
        }

        /// <summary>Rows of split shingles. Some slipped, some are gone, and there is a hole.</summary>
        static void Shingles(Sculpt s, Matrix4x4 m, float wide, float len, System.Func<float, float, bool> gone)
        {
            string[] tone = { "#7C6650", "#6E5A48", "#8A735A", "#65564A", "#917B62", "#75604A" };
            const float row = 0.52f;
            for (float z = -len / 2; z < len / 2 - 0.1f; z += row)
                for (float x = -wide / 2; x < wide / 2;)
                {
                    float w = Mathf.Min(s.R(0.28f, 0.6f), wide / 2 - x + 0.05f); bool slip = s.R(0, 1) < 0.05f;
                    if (!gone(x, z) && s.R(0, 1) > 0.025f)
                        s.Box(m * Sculpt.At(x + w / 2, 0.07f, z + 0.26f - (slip ? 0.16f : 0) + s.R(-0.03f, 0.03f), -5, slip ? s.R(-14, 14) : s.R(-1.5f, 1.5f), s.R(-1.5f, 1.5f)),
                            new Vector3(w - 0.025f, 0.07f, 0.68f), s.Pick(tone), 0.012f, 0.014f, Vector3.forward);
                    x += w;
                }
        }

        static void Roof(Transform h)
        {
            float slope = Mathf.Atan2(Ridge, D / 2) * Mathf.Rad2Deg, len = Mathf.Sqrt(Ridge * Ridge + D * D / 4) + 0.7f;
            var wood = new Sculpt(Kind.Planks, 11); var under = new Sculpt(Kind.Plain, 12);
            foreach (int s in new[] { -1, 1 })
            {
                // z of the matrix goes up the slope
                var m = Matrix4x4.Rotate(Quaternion.Euler(0, s < 0 ? 0 : 180, 0)) * Sculpt.At(0, High + Ridge / 2 - 0.1f, -(D / 4 + 0.15f), -slope);
                under.Box(m * Sculpt.At(0, -0.03f, 0), new Vector3(W + 0.9f, 0.08f, len), "#2A1F19", 0, 0);
                bool Gone(float x, float z)
                {
                    if (s > 0) return false;
                    float a = (x - 3.4f) / 1.15f, b = (z - 0.4f) / 0.85f;
                    return a * a + b * b < 1;
                }
                Shingles(wood, m, W + 1, len, Gone);
                if (s < 0)
                {
                    for (int i = 0; i < 5; i++) wood.Box(m * Sculpt.At(3.7f, 0.03f, -0.4f + i * 0.42f, 0, wood.R(-3, 3), 0), new Vector3(2.6f, 0.05f, 0.13f), "#A07A4C", 0.02f);
                    // An old patch.
                    for (int i = 0; i < 4; i++) wood.Box(m * Sculpt.At(-4.5f, 0.17f, -0.5f + i * 0.33f, 0, 8 + wood.R(-3, 3), 0), new Vector3(2.1f, 0.06f, 0.31f), "#B99263", 0.02f);
                }
                foreach (int e in new[] { -1, 1 }) wood.Box(m * Sculpt.At(e * (W / 2 + 0.52f), 0, 0), new Vector3(0.14f, 0.34f, len + 0.05f), "#8B6A48", 0.015f);
                wood.Box(m * Sculpt.At(0, -0.05f, -len / 2 - 0.03f), new Vector3(W + 1.1f, 0.24f, 0.1f), "#8B6A48", 0.015f);
            }
            for (float x = -W / 2 - 0.4f; x < W / 2 + 0.3f; x += 1.55f)
                foreach (int s in new[] { -1, 1 })
                    wood.Box(Sculpt.At(x + 0.75f, High + Ridge + 0.2f, s * 0.13f, s * 32, 0, wood.R(-1.2f, 1.2f)), new Vector3(1.6f, 0.07f, 0.34f), wood.Pick("#7C6650", "#8A735A"), 0.015f);
            wood.Put("Дранка", h); under.Put("Обрешётка", h);
        }

        static void Porch(Transform h)
        {
            var wood = new Sculpt(Kind.Planks, 21);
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
                wood.Box(Sculpt.At(s * 2.35f, s < 0 ? 1.14f : 0.8f, -D / 2 - 1, s < 0 ? 0 : -20), new Vector3(0.12f, 0.09f, 2), "#A48660", 0.012f);
            }
            wood.Box(Sculpt.At(0, 2.72f, -D / 2 - 2), new Vector3(5.2f, 0.18f, 0.18f), "#8B6A48", 0.015f);
            wood.Box(Sculpt.At(0, 2.88f, -D / 2 - 1.1f, -9), new Vector3(5.5f, 0.06f, 2.7f), "#59412E", 0, 0);
            Shingles(wood, Sculpt.At(0, 2.9f, -D / 2 - 1.1f, -9), 5.7f, 2.7f, (x, z) => false);
            wood.Put("Доски крыльца", h);
        }
    }
}
