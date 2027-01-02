using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>A small passenger train of the seventies. Once in five minutes it comes from behind the hills, stands at the station and goes on, all in smoke.</summary>
    public class Train : MonoBehaviour
    {
        public const float Every = 300, Edge = 122; const float Rail = 0.36f, Fast = 9, Stop = 31, Stand = 14;
        readonly List<(Transform on, float back)> cars = new List<(Transform, float)>(); readonly List<(Transform t, float r)> wheels = new List<(Transform, float)>(); Transform rodL, rodR;
        float head = -Edge, speed, stands, due = 20, puff, line, rolled; bool runs, stopped;
        public bool Runs => runs; public Vector3 Engine => transform.parent.position + new Vector3(head - 3, 2, line);

        public static Train Make(Transform parent, float line)
        {
            var g = Shapes.Group("Поезд", parent, Vector3.zero).gameObject.AddComponent<Train>(); g.line = line; float back = 0;
            void Car(string name, float long1, System.Action<Transform> build) { var c = Shapes.Group(name, g.transform, Vector3.zero, 90); build(c); g.cars.Add((c, back + long1 / 2)); back += long1 + 0.75f; c.gameObject.SetActive(false); }
            Car("Паровоз", 9.4f, g.Loco); Car("Тендер", 4.6f, g.Tender); Car("Багажный вагон", 9, c => g.Wagon(c, 9, "#7E3B2C", false)); Car("Пассажирский вагон", 11, c => g.Wagon(c, 11, "#B98A3E", true)); Car("Пассажирский вагон", 11, c => g.Wagon(c, 11, "#B98A3E", true)); return g;
        }

        void Wheel(Transform on, float x, float z, float r, int spokes, string hex)
        {
            var g = Shapes.Group("Колесо", on, new Vector3(x, r, z)); var s = new Sculpt(Kind.Iron, 451); float e = Mathf.Sign(x); s.Round(Sculpt.At(0, 0, 0, 0, 0, 90), "#6A625C", 24, 1, true, null, 0, 360, new Vector2(r - 0.07f, -0.05f), new Vector2(r, -0.05f), new Vector2(r, 0.05f), new Vector2(r - 0.07f, 0.05f), new Vector2(r - 0.07f, -0.05f));
            for (int i = 0; i < spokes; i++) s.Box(Sculpt.At(0, 0, 0, i * 360f / spokes) * Sculpt.At(0, r / 2, 0), new Vector3(0.05f, r, 0.055f), hex, 0, 0); s.Round(Sculpt.At(0, 0, 0, 0, 0, 90), hex, 12, new Vector2(0, -0.08f), new Vector2(0.11f, -0.08f), new Vector2(0.11f, 0.08f), new Vector2(0, 0.08f)); s.Put("Обод", g); wheels.Add((g, r));
        }
        void Truck(Transform on, float z) { foreach (float q in new[] { -0.62f, 0.62f }) foreach (int s in new[] { -1, 1 }) Wheel(on, s * 0.74f, z + q, 0.36f, 8, "#4A3A32"); }

        /// <summary>The front looks to +z of the group.</summary>
        void Loco(Transform g)
        {
            var iron = new Sculpt(Kind.Iron, 452); var brass = new Sculpt(Kind.Iron, 453); var paint = new Sculpt(Kind.Painted, 454); var dark = new Sculpt(Kind.Plain, 455); const string black = "#2A2B2D", red = "#8E2F22", gold = "#C0913E";
            // The boiler with brass belts, the smoke box, the wide stack.
            iron.Round(Sculpt.At(0, 1.95f, -1.7f, 90), "#36424A", 28, new Vector2(0, 0), new Vector2(0.72f, 0), new Vector2(0.72f, 1.2f), new Vector2(0.64f, 1.7f), new Vector2(0.62f, 4.3f), new Vector2(0, 4.3f)); iron.Round(Sculpt.At(0, 1.95f, 2.55f, 90), black, 28, new Vector2(0, 0), new Vector2(0.67f, 0), new Vector2(0.67f, 0.9f), new Vector2(0.58f, 0.98f), new Vector2(0.2f, 1.04f), new Vector2(0, 1.05f)); foreach (float z in new[] { -1, 0.1f, 1.2f, 2.5f }) brass.Round(Sculpt.At(0, 1.95f, z, 90), gold, 28, 1, true, null, 0, 360, new Vector2(z < 0 ? 0.73f : 0.65f, 0), new Vector2(z < 0 ? 0.735f : 0.66f, 0.02f), new Vector2(z < 0 ? 0.73f : 0.65f, 0.07f));
            iron.Round(Sculpt.At(0, 2.55f, 3), black, 22, new Vector2(0.3f, 0), new Vector2(0.22f, 0.15f), new Vector2(0.21f, 0.55f), new Vector2(0.56f, 1.2f), new Vector2(0.58f, 1.32f), new Vector2(0.4f, 1.55f), new Vector2(0.3f, 1.58f), new Vector2(0.28f, 1.5f), new Vector2(0, 1.3f)); brass.Round(Sculpt.At(0, 3.74f, 3), gold, 22, new Vector2(0.575f, 0), new Vector2(0.6f, 0.05f), new Vector2(0.585f, 0.12f));
            foreach (var (z, r, h) in new[] { (1.7f, 0.27f, 0.62f), (0.1f, 0.33f, 0.72f) }) brass.Round(Sculpt.At(0, 2.5f, z), gold, 18, new Vector2(r + 0.1f, 0), new Vector2(r, 0.1f), new Vector2(r, h * 0.6f), new Vector2(r * 0.75f, h * 0.9f), new Vector2(r * 0.25f, h), new Vector2(0, h + 0.02f));
            // The bell between them and a big lamp in front.
            foreach (int s in new[] { -1, 1 }) iron.Box(Sculpt.At(s * 0.2f, 2.85f, 0.95f), new Vector3(0.05f, 0.6f, 0.05f), red); brass.Round(Sculpt.At(0, 2.75f, 0.95f), gold, 16, new Vector2(0.19f, 0), new Vector2(0.15f, 0.08f), new Vector2(0.11f, 0.26f), new Vector2(0, 0.32f));
            paint.Box(Sculpt.At(0, 2.98f, 3.62f), new Vector3(0.52f, 0.56f, 0.5f), red, 0, 0.02f); brass.Round(Sculpt.At(0, 2.98f, 3.86f, 90), gold, 18, new Vector2(0.24f, 0), new Vector2(0.25f, 0.05f), new Vector2(0.2f, 0.06f)); dark.Round(Sculpt.At(0, 2.98f, 3.88f, 90), "#F2E4B8", 18, new Vector2(0.2f, 0), new Vector2(0, 0.03f));
            // Frame, cylinders, the cab with a wooden roof.
            iron.Box(Sculpt.At(0, 1.02f, 0.4f), new Vector3(1.1f, 0.22f, 7.2f), black); paint.Box(Sculpt.At(0, 1, 4.1f), new Vector3(2, 0.28f, 0.22f), red, 0, 0.02f); foreach (int s in new[] { -1, 1 }) { iron.Round(Sculpt.At(s * 0.9f, 0.95f, 2.5f, 90), "#36424A", 18, new Vector2(0, 0), new Vector2(0.27f, 0), new Vector2(0.27f, 0.95f), new Vector2(0, 0.96f)); brass.Round(Sculpt.At(s * 0.9f, 0.95f, 3.4f, 90), gold, 18, new Vector2(0.275f, 0), new Vector2(0.28f, 0.06f), new Vector2(0, 0.08f)); iron.Box(Sculpt.At(s * 0.98f, 1.52f, 0.2f), new Vector3(0.32f, 0.05f, 5.4f), red); }
            foreach (int s in new[] { -1, 1 }) { paint.Box(Sculpt.At(s * 1.02f, 1.75f, -2.75f), new Vector3(0.06f, 1, 1.9f), red, 0, 0.01f); foreach (float z in new[] { -3.66f, -2.75f, -1.84f }) paint.Box(Sculpt.At(s * 1.02f, 2.7f, z), new Vector3(0.07f, 0.95f, 0.1f), red, 0, 0.01f); paint.Box(Sculpt.At(s * 1.02f, 3.16f, -2.75f), new Vector3(0.07f, 0.14f, 1.95f), red, 0, 0.01f); brass.Box(Sculpt.At(s * 1.055f, 1.78f, -2.75f), new Vector3(0.012f, 0.3f, 1.2f), gold, 0, 0); paint.Box(Sculpt.At(s * 0.72f, 2.3f, -1.82f), new Vector3(0.55f, 1.7f, 0.06f), red, 0, 0.01f); }
            { var tin = new Sculpt(Kind.Tin, 457); var cab = Shapes.Group("Крыша будки", g, new Vector3(0, 0, -2.8f)); Curved(tin, 1.25f, 3.24f, 0.24f, 2.6f, "#4E4A48", 5); tin.Put("Крыша", cab); } paint.Box(Sculpt.At(0, 1.28f, -2.8f), new Vector3(2, 0.1f, 2.1f), "#5B4634");
            // The cowcatcher: bars spread from the middle down to the rails.
            for (int i = -7; i <= 7; i++) { Vector3 a = new Vector3(i * 0.06f, 0.95f, 4.25f), b = new Vector3(i * 0.145f, 0.12f, 5.15f - Mathf.Abs(i) * 0.085f); paint.Box(Matrix4x4.TRS((a + b) / 2, Quaternion.LookRotation(b - a), Vector3.one), new Vector3(0.05f, 0.05f, (b - a).magnitude), red, 0, 0); } for (int s = -1; s <= 1; s += 2) { Vector3 a = new Vector3(0, 0.12f, 5.18f), b = new Vector3(s * 1.05f, 0.12f, 4.5f); paint.Box(Matrix4x4.TRS((a + b) / 2, Quaternion.LookRotation(b - a), Vector3.one), new Vector3(0.07f, 0.07f, (b - a).magnitude), red, 0, 0); }
            Truck(g, 2.9f); foreach (float z in new[] { 0.75f, -1.05f }) foreach (int s in new[] { -1, 1 }) Wheel(g, s * 0.74f, z, 0.78f, 14, red);
            foreach (int s in new[] { -1, 1 }) { var rod = Shapes.Group("Дышло", g, Vector3.zero); var r = new Sculpt(Kind.Iron, 456); r.Box(Sculpt.At(s * 0.9f, 0.78f, -0.15f), new Vector3(0.05f, 0.12f, 2), "#A8A29A", 0, 0.01f); r.Box(Sculpt.At(s * 0.98f, 0.84f, 1.6f, 4), new Vector3(0.05f, 0.1f, 1.9f), "#A8A29A", 0, 0.01f); r.Put("Дышло", rod); if (s < 0) rodL = rod; else rodR = rod; }
            // Rivets along every seam of the boiler and of the smoke box, a belly black with oil, rust that runs from the belts.
            foreach (var (z, r) in new[] { (-1.55f, 0.72f), (-0.62f, 0.72f), (0.02f, 0.655f), (1.05f, 0.64f), (2.4f, 0.625f), (2.66f, 0.675f), (3.38f, 0.675f) }) for (int i = 0; i < 26; i++) { float a = i * 360f / 26; iron.Box(Sculpt.At(0, 1.95f, z, 0, 0, a) * Sculpt.At(0, r + 0.006f, 0), new Vector3(0.032f, 0.022f, 0.032f), "#4A4643", 0, 0.008f); }
            for (int i = 0; i < 14; i++) { float a = i * 360f / 14; iron.Box(Sculpt.At(0, 1.95f, 3.5f, 0, 0, a) * Sculpt.At(0, 0.52f, 0), new Vector3(0.045f, 0.045f, 0.06f), "#55504C", 0, 0.01f); } iron.Round(Sculpt.At(0, 1.95f, 3.52f, 90), "#3A3632", 20, new Vector2(0.3f, 0), new Vector2(0.3f, 0.04f), new Vector2(0, 0.06f)); iron.Box(Sculpt.At(0, 1.95f, 3.6f, 0, 0, 35), new Vector3(0.5f, 0.05f, 0.03f), "#6F6A64", 0, 0.01f);
            foreach (int s in new[] { -1, 1 }) { iron.Post(Sculpt.At(s * 0.78f, 2.35f, 0.6f, 90), 0.02f, 5, "#8A7F72"); foreach (float z in new[] { -1.4f, 0.4f, 2.2f }) iron.Box(Sculpt.At(s * 0.72f, 2.33f, z), new Vector3(0.12f, 0.03f, 0.03f), "#8A7F72", 0, 0); iron.Box(Sculpt.At(s * 0.5f, 1.5f, 3.9f, -40), new Vector3(0.05f, 0.05f, 1), "#3A3632", 0, 0); }
            iron.Put("Котёл", g); brass.Put("Латунь", g); paint.Put("Краска", g); dark.Put("Стекло", g);
        }

        void Tender(Transform g)
        {
            var paint = new Sculpt(Kind.Painted, 457); var logs = new Sculpt(Kind.Bark, 458); var ends = new Sculpt(Kind.Plain, 459); paint.Box(Sculpt.At(0, 1, 0), new Vector3(1.9f, 0.2f, 4.5f), "#2A2B2D"); foreach (int s in new[] { -1, 1 }) { paint.Box(Sculpt.At(s * 0.95f, 1.65f, 0), new Vector3(0.07f, 1.15f, 4.3f), "#36424A", 0, 0.01f); paint.Box(Sculpt.At(s * 0.99f, 1.65f, 0), new Vector3(0.015f, 0.55f, 3.4f), "#D9A94A", 0, 0); paint.Box(Sculpt.At(s * 0.998f, 1.65f, 0), new Vector3(0.015f, 0.49f, 3.34f), "#36424A", 0, 0); } paint.Box(Sculpt.At(0, 1.65f, -2.15f), new Vector3(1.9f, 1.15f, 0.07f), "#36424A", 0, 0.01f);
            for (int y = 0; y < 4; y++) for (int i = 0; i < 12; i++) logs.Log(Sculpt.At(logs.R(-0.05f, 0.05f), 1.75f + y * 0.24f, -1.8f + i * 0.3f + y % 2 * 0.13f, 0, logs.R(-4, 4), 90), logs.R(0.11f, 0.14f), 1.55f, logs.Pick("#6E5139", "#7A6048", "#857B6D"), ends, "#CFA76C", 3, 8); paint.Put("Тендер", g); logs.Put("Дрова", g); ends.Put("Спилы", g); Truck(g, 1.25f); Truck(g, -1.25f);
        }

        /// <summary>A roof of tin plates: every plate of its own tone, a raised seam on every joint, a rolled edge with streaks of rust, soot along the top.</summary>
        static void Curved(Sculpt tin, float half, float low, float high, float long1, string hex, int seed)
        {
            int many = Mathf.RoundToInt(long1 / 0.72f); float one = long1 / many; Color rust = Shapes.Hex("#7A4630").linear, soot = Shapes.Hex("#2E2A28").linear; Vector3 P(float u, float z, float up) => new Vector3(u * (half + up), low + high * (1 - u * u) + up, z);
            for (int i = 0; i < many; i++)
            {
                float a = long1 / 2 - i * one; string own = "#" + ColorUtility.ToHtmlStringRGB(Sculpt.Tone(Shapes.Hex(hex), 0.84f + 0.3f * Mathf.PerlinNoise(i * 1.7f + seed, 3.3f)));
                tin.Net(Matrix4x4.identity, own, 3, 16, false, (r, k) => P(k / 8f - 1, a - r / 3f * one, 0), (p, c) => { float u = Mathf.Abs(p.x) / half, drip = Mathf.PerlinNoise(p.z * 5 + seed, 1.5f), fine = Mathf.PerlinNoise(p.z * 2.1f + seed, p.x * 3 + 8); var t = Color.Lerp(c, rust, Mathf.Clamp01((u - 0.62f) * 2.4f) * Mathf.Clamp01(drip * 2.4f - 0.8f) * 0.75f); t = Color.Lerp(t, soot, Mathf.Clamp01(1 - u * 1.5f) * Mathf.Clamp01(fine * 1.9f - 0.5f) * 0.55f); t.a = 0; return t; });
                if (i > 0) tin.Net(Matrix4x4.identity, own, 3, 16, false, (r, k) => P(k / 8f - 1, a + (r < 2 ? 0.02f : -0.02f) , r is 1 or 2 ? 0.03f : 0));
            }
            foreach (int s in new[] { -1, 1 }) tin.Box(Sculpt.At(s * half, low - 0.02f, 0), new Vector3(0.04f, 0.07f, long1 + 0.04f), hex, 0, 0.01f); foreach (int q in new[] { -1, 1 }) for (int k = 0; k < 16; k++) { Vector3 a = P(k / 8f - 1, q * long1 / 2, 0), b = P((k + 1) / 8f - 1, q * long1 / 2, 0); tin.Box(Matrix4x4.TRS((a + b) / 2 + Vector3.down * 0.03f, Quaternion.FromToRotation(Vector3.right, b - a), Vector3.one), new Vector3((b - a).magnitude + 0.01f, 0.09f, 0.04f), hex, 0, 0); }
        }

        void Wagon(Transform g, float long1, string hex, bool people)
        {
            var wood = new Sculpt(Kind.Painted, 460 + (int)long1); var dark = new Sculpt(Kind.Plain, 461); var iron = new Sculpt(Kind.Iron, 462); var tin = new Sculpt(Kind.Tin, 463 + (people ? 1 : 0)); float e = long1 / 2, body = people ? e - 0.8f : e - 0.15f; const float w = 1.22f; const string trim = "#4A2A1E";
            iron.Box(Sculpt.At(0, 0.86f, 0), new Vector3(1.9f, 0.18f, long1 - 0.1f), "#2A2B2D"); foreach (int s in new[] { -1, 1 }) iron.Box(Sculpt.At(s * 0.8f, 0.62f, 0), new Vector3(0.05f, 0.05f, long1 * 0.45f), "#2A2B2D", 0, 0);
            foreach (int s in new[] { -1, 1 })
            {
                for (float z = -body + 0.11f; z < body; z += 0.22f) { wood.Box(Sculpt.At(s * w, 1.4f, z), new Vector3(0.05f, 0.95f, 0.215f), hex, 0.003f, 0.006f, Vector3.up); if (!people) wood.Box(Sculpt.At(s * w, 2.4f, z), new Vector3(0.05f, 1.1f, 0.215f), hex, 0.003f, 0.006f, Vector3.up); }
                wood.Box(Sculpt.At(s * (w + 0.02f), 1.88f, 0), new Vector3(0.06f, 0.07f, body * 2), trim, 0, 0); wood.Box(Sculpt.At(s * (w + 0.02f), 2.86f, 0), new Vector3(0.07f, 0.22f, body * 2), people ? hex : trim, 0, 0); wood.Box(Sculpt.At(s * (w + 0.02f), 0.97f, 0), new Vector3(0.07f, 0.1f, body * 2), trim, 0, 0);
                if (people) { dark.Box(Sculpt.At(s * (w - 0.02f), 2.32f, 0), new Vector3(0.03f, 0.9f, body * 2), "#2E3A3E", 0, 0); for (float z = -body; z <= body + 0.01f; z += body * 2 / 9) wood.Box(Sculpt.At(s * w, 2.32f, z), new Vector3(0.07f, 0.9f, 0.34f), hex, 0, 0.01f); for (int i = 0; i < 9; i++) wood.Box(Sculpt.At(s * w, 2.35f, -body + body * 2 / 9 * (i + 0.5f)), new Vector3(0.05f, 0.05f, body * 0.2f), trim, 0, 0); foreach (int q in new[] { -1, 1 }) { iron.Box(Sculpt.At(s * 1.05f, 1.45f, q * (e - 0.08f)), new Vector3(0.04f, 0.95f, 0.04f), "#2A2B2D", 0, 0); iron.Box(Sculpt.At(s * 1.1f, 2.1f, q * (e - 0.1f)), new Vector3(0.05f, 1.6f, 0.05f), trim, 0, 0); } }
                else { wood.Box(Sculpt.At(s * (w + 0.04f), 1.9f, 0), new Vector3(0.05f, 1.9f, 1.9f), "#8E4A36", 0, 0.01f); foreach (int q in new[] { -1, 1 }) wood.Box(Sculpt.At(s * (w + 0.07f), 1.9f, 0, q * 42), new Vector3(0.03f, 2.3f, 0.1f), trim, 0, 0); iron.Box(Sculpt.At(s * (w + 0.06f), 2.92f, 0.8f), new Vector3(0.04f, 0.05f, 3.6f), "#2A2B2D", 0, 0); }
            }
            foreach (int q in new[] { -1, 1 }) { wood.Box(Sculpt.At(0, 1.92f, q * body), new Vector3(w * 2, 2, 0.06f), hex, 0, 0.01f); if (people) { dark.Box(Sculpt.At(0, 1.85f, q * (body + 0.04f)), new Vector3(0.75f, 1.75f, 0.02f), trim, 0, 0); iron.Box(Sculpt.At(0, 1.9f, q * (e - 0.08f)), new Vector3(2.1f, 0.05f, 0.04f), "#2A2B2D", 0, 0); } iron.Box(Sculpt.At(0, 0.86f, q * (e + 0.2f)), new Vector3(0.16f, 0.16f, 0.5f), "#2A2B2D", 0, 0.01f); }
            // The roof is round, over the seats it has a raised lantern with small windows.
            Curved(tin, 1.38f, 2.95f, 0.34f, long1, people ? "#77706A" : "#7A5A4A", long1 > 10 ? 7 : 2); foreach (float z in people ? new[] { -e + 1.5f, e - 1.5f } : new[] { 0f }) tin.Round(Sculpt.At(people ? 0.95f : 0, people ? 3.05f : 3.26f, z), "#3A3632", 12, new Vector2(0.07f, 0), new Vector2(0.07f, 0.42f), new Vector2(0.14f, 0.44f), new Vector2(0.02f, 0.58f), new Vector2(0, 0.58f));
            if (people) { foreach (int s in new[] { -1, 1 }) { dark.Box(Sculpt.At(s * 0.52f, 3.36f, 0), new Vector3(0.04f, 0.24f, body * 1.9f), "#C7A04A", 0, 0); for (float z = -body * 0.95f; z <= body * 0.96f; z += 0.6f) wood.Box(Sculpt.At(s * 0.535f, 3.36f, z), new Vector3(0.05f, 0.24f, 0.08f), trim, 0, 0); } Curved(tin, 0.66f, 3.48f, 0.12f, body * 2, "#6E6862", 23); }
            if (!people) foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * 0.24f, 3.37f, 0), new Vector3(0.2f, 0.035f, long1 - 0.5f), "#8B6A48", 0, -1, Vector3.forward); wood.Put("Вагон", g); tin.Put("Крыша", g); dark.Put("Окна", g); iron.Put("Рама", g); Truck(g, e - 1.9f); Truck(g, -e + 1.9f);
        }

        /// <summary>For the pictures: it comes at once.</summary>
        public void Now() { if (!runs) due = 0; }
        void OnEnable() { due = Mathf.Max(due, Time.time + 20); }

        void Update()
        {
            float dt = Time.deltaTime; if (!runs) { if (Time.time < due) return; runs = true; stopped = false; head = -Edge; speed = Fast; due = Time.time + Every; }
            if (stands > 0) { if ((stands -= dt) <= 0) stopped = true; speed = 0; }
            else
            {
                float left = Stop - head, want = stopped ? Fast : left < 0.15f ? 0 : Mathf.Min(Fast, Mathf.Sqrt(2 * 0.9f * Mathf.Max(0.02f, left))); speed = Mathf.MoveTowards(speed, want, (want < speed ? 3 : 0.9f) * dt); if (!stopped && left < 0.15f) stands = Stand;
            }
            head += speed * dt; rolled += speed * dt; bool any = false;
            foreach (var (on, back) in cars) { float x = head - back; bool seen = Mathf.Abs(x) < Edge - 2; any |= seen || x < 0; if (on.gameObject.activeSelf != seen) on.gameObject.SetActive(seen); if (seen) on.localPosition = new Vector3(x, Town.High(x, line) + Rail + 0.006f * Mathf.Sin(rolled * 2.1f + back) * Mathf.Min(1, speed), line); }
            foreach (var (t, r) in wheels) t.localRotation = Quaternion.Euler(rolled / r * Mathf.Rad2Deg, 0, 0); float turn = rolled / 0.78f; var crank = new Vector3(0, Mathf.Cos(turn) * 0.3f, Mathf.Sin(turn) * 0.3f); rodL.localPosition = crank; rodR.localPosition = new Vector3(0, -crank.z, crank.y);
            if (!any) { runs = false; return; }
            // Every stroke throws a cloud, a standing engine only breathes.
            if ((puff -= dt) > 0 || Mathf.Abs(head) > Edge - 4) return; puff = Mathf.Lerp(0.17f, 0.07f, speed / Fast); Bits.Smoke(transform, new Vector3(head - 1.7f, Town.High(head, line) + Rail + 4.15f, line), (speed > 1 ? 2.7f : 1.7f) * Random.Range(0.8f, 1.15f), Kind.Soot, speed > 1 ? 1.25f : 1);
            if (speed < 4 && Random.value < 0.35f) foreach (int s in new[] { -1, 1 }) Bits.Smoke(transform, new Vector3(head - 1.9f, Rail + 0.7f, line + s * 1.2f), 0.5f);
        }
    }
}
