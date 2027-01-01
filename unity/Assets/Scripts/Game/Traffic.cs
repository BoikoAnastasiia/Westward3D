using System.Collections.Generic;
using UnityEngine;
using Westward.Rules;

namespace Westward
{
    /// <summary>A horse in one size with a coat of its own. It walks with four legs one after another, nods and waves its tail.</summary>
    public class Horse
    {
        readonly Transform body, neck, head, tail; readonly Transform[] hips = new Transform[4], knees = new Transform[4]; readonly float own;
        public const float Back = 1.5f;
        static readonly (string coat, string mane, string sock)[] coats = { ("#7A4526", "#1E1612", "#1E1612"), ("#B98A54", "#E6D3A8", "#E6D9C0"), ("#4A3226", "#1A1310", "#4A3226"), ("#B9B2A6", "#6E6A64", "#7A746C"), ("#8E5230", "#8E5230", "#E6DCCB") };

        public Horse(Transform parent, Vector3 at, float turn, int look, bool saddle, bool harness)
        {
            var (coat, mane, sock) = coats[look % coats.Length]; own = look * 1.37f; var g = Shapes.Group("Лошадь", parent, at, turn); body = Shapes.Group("Тело", g, Vector3.zero);
            Color Shade(Vector3 p, Color c) { c = Sculpt.Tone(c, Mathf.Lerp(0.78f, 1.08f, Mathf.InverseLerp(0.85f, 1.45f, p.y)) * (0.94f + 0.12f * Mathf.PerlinNoise(p.x * 5 + 9, p.z * 5 + p.y * 4 + 3))); c.a = 0; return c; }
            // Rings from the rump to the chest: place along the body, middle height, half width, half height.
            void Skin(Transform on, string hex, float[][] rings, int sides, System.Func<float[], float, Vector3> point, System.Func<Vector3, Color, Color> paint, string name) { var s = new Sculpt(Kind.Plain, 7); s.Net(Matrix4x4.identity, hex, rings.Length - 1, sides, true, (r, k) => point(rings[r], k * 2 * Mathf.PI / sides), paint); s.Put(name, on); }
            Skin(body, coat, new[] { new[] { -0.86f, 1.2f, 0.01f, 0.01f }, new[] { -0.84f, 1.2f, 0.13f, 0.17f }, new[] { -0.74f, 1.19f, 0.235f, 0.27f }, new[] { -0.55f, 1.18f, 0.285f, 0.325f }, new[] { -0.3f, 1.14f, 0.28f, 0.31f }, new[] { 0, 1.11f, 0.285f, 0.31f }, new[] { 0.25f, 1.11f, 0.275f, 0.335f }, new[] { 0.45f, 1.14f, 0.25f, 0.35f }, new[] { 0.62f, 1.16f, 0.2f, 0.28f }, new[] { 0.73f, 1.16f, 0.1f, 0.16f }, new[] { 0.76f, 1.16f, 0.01f, 0.01f } },
                18, (q, a) => new Vector3(Mathf.Cos(a) * q[2], q[1] + Mathf.Sin(a) * q[3], q[0]), Shade, "Корпус");
            neck = Shapes.Group("Шея", body, new Vector3(0, 1.26f, 0.5f));
            Skin(neck, coat, new[] { new[] { -0.1f, 0.17f, 0.3f }, new[] { 0.08f, 0.155f, 0.26f }, new[] { 0.3f, 0.12f, 0.2f }, new[] { 0.52f, 0.1f, 0.155f }, new[] { 0.72f, 0.085f, 0.13f }, new[] { 0.78f, 0.03f, 0.05f } },
                14, (q, a) => new Vector3(-Mathf.Cos(a) * q[1], q[0] * 0.86f + Mathf.Sin(a) * q[2] * 0.5f, q[0] * 0.56f - Mathf.Sin(a) * q[2] * 0.86f), (p, c) => Shade(p + Vector3.up, c), "Шея");
            head = Shapes.Group("Голова", neck, new Vector3(0, 0.64f, 0.4f));
            Skin(head, coat, new[] { new[] { -0.1f, 0.03f, 0.03f }, new[] { -0.06f, 0.085f, 0.1f }, new[] { 0.06f, 0.1f, 0.135f }, new[] { 0.2f, 0.088f, 0.115f }, new[] { 0.34f, 0.066f, 0.082f }, new[] { 0.46f, 0.066f, 0.075f }, new[] { 0.53f, 0.05f, 0.055f }, new[] { 0.55f, 0.01f, 0.01f } },
                12, (q, a) => new Vector3(Mathf.Cos(a) * q[1], -q[0] * 0.72f + Mathf.Sin(a) * q[2] * 0.7f, q[0] * 0.7f + Mathf.Sin(a) * q[2] * 0.7f), (p, c) => { c = Color.Lerp(Shade(p + Vector3.up * 1.4f, c), Shapes.Hex("#2A1E1A").linear, Mathf.InverseLerp(0.3f, 0.42f, p.z) * 0.8f); c.a = 0; return c; }, "Голова");
            var hair = new Sculpt(Kind.Leaf, 11); var dark = new Sculpt(Kind.Plain, 12); var strap = new Sculpt(Kind.Leather, 13);
            foreach (int s in new[] { -1, 1 })
            {
                dark.Round(Sculpt.At(s * 0.055f, 0.06f, -0.03f, -10, 0, -s * 12), coat, 7, 0.5f, false, null, 0, 360, new Vector2(0.03f, 0), new Vector2(0.036f, 0.06f), new Vector2(0, 0.17f)); dark.Rock(Sculpt.At(s * 0.094f, 0, 0.1f), Vector3.one * 0.022f, "#120D0B", 0);
                strap.Box(Sculpt.At(s * 0.094f, -0.13f, 0.17f, 45), new Vector3(0.012f, 0.02f, 0.42f), "#3A2418", 0, 0);
            }
            strap.Net(Sculpt.At(0, -0.25f, 0.245f, 44), "#3A2418", 1, 12, true, (r, k) => { float a = k * Mathf.PI / 6; return new Vector3(Mathf.Cos(a) * 0.085f, Mathf.Sin(a) * 0.105f, r * 0.025f); });
            for (int i = 0; i < 16; i++) { float k = i / 15f; var root = new Vector3(0, 0.02f + k * 0.64f, -0.17f + k * 0.44f) + new Vector3(0, 0.03f, 0); hair.Leaf(root, root + new Vector3(0.13f, -0.2f - 0.05f * (i % 3), -0.02f), 0.1f, 0.01f, new Vector3(1, 0.4f, 0), mane, mane, 0, 0.12f); hair.Leaf(root, root + new Vector3(-0.07f, -0.1f, -0.03f), 0.1f, 0.01f, new Vector3(-1, 0.6f, 0), mane, mane, 0, 0.06f); }
            hair.Put("Грива", neck); dark.Put("Уши", head); strap.Put("Уздечка", head); var fore = new Sculpt(Kind.Leaf, 14); for (int i = -1; i <= 1; i++) fore.Leaf(new Vector3(i * 0.02f, 0.09f, 0), new Vector3(i * 0.04f, -0.06f, 0.15f), 0.05f, 0.01f, Vector3.forward, mane, mane); fore.Put("Чёлка", head);
            tail = Shapes.Group("Хвост", body, new Vector3(0, 1.36f, -0.82f)); var brush = new Sculpt(Kind.Leaf, 15); for (int i = 0; i < 9; i++) { float a = i * 0.7f; var mid = new Vector3(Mathf.Cos(a) * 0.03f, -0.28f, -0.13f + Mathf.Sin(a) * 0.03f); brush.Leaf(Vector3.zero, mid, 0.08f, 0.02f, new Vector3(Mathf.Cos(a), 0.3f, -1), mane, mane, 0, 0.05f, 0.6f); brush.Leaf(mid + Vector3.up * 0.06f, mid + new Vector3(Mathf.Cos(a) * 0.05f, -0.5f, -0.03f), 0.11f, 0.02f, new Vector3(Mathf.Cos(a), 0.3f, -1), mane, mane, 0.05f, 0.2f); } brush.Put("Хвост", tail);
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2; float x = (i % 2 * 2 - 1) * (front ? 0.14f : 0.16f); hips[i] = Shapes.Group("Нога", body, new Vector3(x, front ? 1.02f : 1.05f, front ? 0.46f : -0.58f)); float knee = front ? -0.47f : -0.5f; knees[i] = Shapes.Group("Колено", hips[i], new Vector3(0, knee, front ? 0 : -0.06f)); float down = -hips[i].localPosition.y - knee;
                float back = front ? 0 : -0.06f; Skin(hips[i], coat, new[] { new[] { knee - 0.02f, 0.05f, 0.058f, back }, new[] { knee + 0.07f, 0.056f, 0.066f, back }, new[] { knee + 0.2f, front ? 0.066f : 0.085f, front ? 0.08f : 0.11f, back * 0.7f }, new[] { -0.08f, front ? 0.095f : 0.12f, front ? 0.13f : 0.21f, 0 }, new[] { 0.1f, front ? 0.1f : 0.12f, front ? 0.16f : 0.24f, 0 }, new[] { 0.22f, 0.02f, 0.05f, 0 } }, 10, Leg, (p, c) => Shade(p + Vector3.up, c), "Бедро");
                Skin(knees[i], coat, new[] { new[] { down + 0.085f, 0.046f, 0.05f, 0.02f }, new[] { down + 0.16f, 0.034f, 0.04f, 0 }, new[] { -0.16f, 0.033f, 0.042f, 0 }, new[] { -0.03f, 0.05f, 0.06f, 0 }, new[] { 0.04f, 0.048f, 0.055f, 0 } }, 9, Leg, (p, c) => { c = Color.Lerp(c, Shapes.Hex(sock).linear, 0.85f * Mathf.InverseLerp(-0.05f, -0.2f, p.y)); c.a = 0; return c; }, "Голень");
                var hoof = new Sculpt(Kind.Plain, 16); hoof.Round(Sculpt.At(0, down, 0.03f), "#3A2E26", 10, new Vector2(0.078f, 0), new Vector2(0.056f, 0.09f), new Vector2(0, 0.09f)); hoof.Put("Копыто", knees[i]);
            }
            var tack = new Sculpt(Kind.Leather, 17); var cloth = new Sculpt(Kind.Cloth, 18);
            void Belt(float z, float half, float wide, float tall, float y, string hex) => tack.Net(Matrix4x4.identity, hex, 2, 20, true, (r, k) => { float a = k * Mathf.PI / 10; return new Vector3(Mathf.Cos(a) * (wide + 0.015f), y + Mathf.Sin(a) * (tall + 0.015f), z + (r - 1) * half); });
            if (saddle)
            {
                cloth.Net(Matrix4x4.identity, new[] { "#9A3B32", "#4E6E8C", "#8C6A3A" }[look % 3], 6, 10, false, (r, k) => { float a = Mathf.Lerp(-0.15f, Mathf.PI + 0.15f, k / 10f); return new Vector3(-Mathf.Cos(a) * 0.305f, 1.11f + Mathf.Sin(a) * 0.335f, -0.32f + r * 0.11f); }); Belt(0.08f, 0.035f, 0.285f, 0.325f, 1.11f, "#4A2F1E");
                tack.Net(Matrix4x4.identity, "#6B4023", 6, 10, false, (r, k) => { float a = Mathf.Lerp(0.5f, Mathf.PI - 0.5f, k / 10f), u = r / 6f; return new Vector3(-Mathf.Cos(a) * 0.32f, 1.12f + Mathf.Sin(a) * 0.37f + 0.13f * Mathf.Pow(Mathf.Abs(u - 0.45f) * 1.9f, 3), -0.24f + u * 0.5f); }); tack.Post(Sculpt.At(0, 1.6f, 0.2f), 0.025f, 0.13f, "#4A2F1E"); foreach (int s in new[] { -1, 1 }) tack.Box(Sculpt.At(s * 0.33f, 0.98f, 0.02f), new Vector3(0.02f, 0.5f, 0.06f), "#4A2F1E");
            }
            if (harness)
            {
                Belt(0.1f, 0.03f, 0.28f, 0.325f, 1.11f, "#3A2418"); Belt(-0.5f, 0.025f, 0.285f, 0.325f, 1.18f, "#3A2418"); foreach (int s in new[] { -1, 1 }) tack.Box(Sculpt.At(s * 0.3f, 1.12f, -0.1f), new Vector3(0.018f, 0.04f, 1.2f), "#3A2418", 0, 0);
                tack.Net(Matrix4x4.Translate(new Vector3(0, 1.2f, 0.58f)) * Matrix4x4.Rotate(Quaternion.Euler(-28, 0, 0)), "#5B3823", 14, 7, true, (r, k) => { float a = r / 14f * 2 * Mathf.PI, q = k / 7f * 2 * Mathf.PI, w = 1 + 0.15f * Mathf.Cos(q); return new Vector3(Mathf.Sin(a) * 0.22f * w, Mathf.Cos(a) * 0.35f * w, 0.055f * Mathf.Sin(q)); });
            }
            if (!tack.Empty) tack.Put("Упряжь", body); if (!cloth.Empty) cloth.Put("Попона", body);
        }
        static Vector3 Leg(float[] q, float a) => new Vector3(-Mathf.Cos(a) * q[1], q[0], Mathf.Sin(a) * q[2] + q[3]);

        /// <summary>gone is the way in metres, going from 0 standing to 1 walking.</summary>
        public void Move(float gone, float going)
        {
            float u = gone / 1.75f + own, t = Time.time + own * 5; float[] late = { 0, 0.5f, 0.75f, 0.25f };
            for (int i = 0; i < 4; i++)
            {
                float p = Mathf.Repeat(u + late[i], 1), swing = p < 0.62f ? Mathf.Lerp(-21, 21, p / 0.62f) : Mathf.Lerp(21, -21, Mathf.SmoothStep(0, 1, (p - 0.62f) / 0.38f)), fold = p < 0.62f ? 0 : Mathf.Sin((p - 0.62f) / 0.38f * Mathf.PI) * 48;
                hips[i].localRotation = Quaternion.Euler((swing - (i < 2 ? fold * 0.25f : -fold * 0.1f)) * going, 0, 0); knees[i].localRotation = Quaternion.Euler(fold * going, 0, 0);
            }
            body.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(u * 2 * Mathf.PI)) * 0.025f - 0.02f) * going;
            float graze = Mathf.SmoothStep(0, 1, Mathf.Sin(t * 0.23f) * 2 - 0.6f) * (1 - going); neck.localRotation = Quaternion.Euler(6 + Mathf.Sin(u * 4 * Mathf.PI) * 3.5f * going + graze * 40 + Mathf.Sin(t * 0.7f) * 2, Mathf.Sin(t * 0.31f) * 9 * (1 - going), 0);
            head.localRotation = Quaternion.Euler(graze * 12 + Mathf.Max(0, Mathf.Sin(t * 1.1f) - 0.94f) * 160 * (1 - going), 0, 0); tail.localRotation = Quaternion.Euler(-6 - going * 6, 0, Mathf.Sin(t * 1.3f) * 7 + Mathf.Max(0, Mathf.Sin(t * 0.5f) - 0.7f) * Mathf.Sin(t * 7) * 60);
        }
    }

    /// <summary>A rider, a small cart with one horse or a big covered wagon with two. It follows the road through the town, waits behind the hills and comes back.</summary>
    public class Cart : MonoBehaviour
    {
        public enum Size { Rider, Small, Big }
        Vector3[] road; float[] far; float gone, speed, wait, side, rolled; Size size; bool back;
        readonly List<Horse> horses = new List<Horse>(); Transform team, box; readonly List<(Transform t, float r)> wheels = new List<(Transform, float)>(); Human man; float seat; System.Func<Vector3, Vector3, bool> blocked;

        public static Cart Make(Transform parent, Size size, Vector3[] road, Looks looks, int look, float start, System.Func<Vector3, Vector3, bool> blocked)
        {
            var g = new GameObject(size == Size.Rider ? "Всадник" : size == Size.Small ? "Тележка" : "Фургон"); g.transform.SetParent(parent, false); var c = g.AddComponent<Cart>(); c.size = size; c.road = road; c.blocked = blocked; c.back = look % 2 == 1; c.side = 1.05f;
            c.far = new float[road.Length]; for (int i = 1; i < road.Length; i++) c.far[i] = c.far[i - 1] + (road[i] - road[i - 1]).magnitude; c.gone = start;
            c.team = Shapes.Group("Упряжка", g.transform, Vector3.zero);
            if (size == Size.Big) foreach (int s in new[] { -1, 1 }) c.horses.Add(new Horse(c.team, new Vector3(s * 0.47f, 0, 0), 0, look + (s + 1) / 2, false, true)); else c.horses.Add(new Horse(c.team, Vector3.zero, 0, look, size == Size.Rider, size == Size.Small));
            Transform rider;
            if (size == Size.Rider) { rider = Shapes.Group("Всадник", c.team, new Vector3(0, 0.62f, -0.02f)); c.seat = 0.86f; }
            else { c.box = Shapes.Group("Кузов", g.transform, Vector3.zero); c.Body(size == Size.Big); rider = Shapes.Group("Возница", c.box, size == Size.Big ? new Vector3(-0.35f, 0.85f, 1.62f) : new Vector3(0, 0.62f, 0.5f)); c.seat = 0.55f; }
            c.man = new Human(rider, looks, new Outfit { Unarmed = true }, false); rider.localScale = Vector3.one * looks.Height * 1.05f; c.Place1(0); return c;
        }

        void Body(bool big)
        {
            var w = new Sculpt(Kind.Wood, big ? 301 : 302); var iron = new Sculpt(Kind.Metal, 303); var sack = new Sculpt(Kind.Cloth, 304); string P() => big ? w.Pick("#6B7F86", "#5E7279", "#738890") : w.Pick("#A37B50", "#8F6B47", "#9A7A55");
            void Wheel(float x, float z, float r)
            {
                var g = Shapes.Group("Колесо", box, new Vector3(x, r, z)); var s = new Sculpt(Kind.Wood, 305); var m = new Sculpt(Kind.Metal, 306); string red = big ? "#9A4632" : "#8B6A48";
                for (int i = 0; i < 12; i++) { s.Box(Sculpt.At(0, 0, 0, i * 30) * Sculpt.At(0, r - 0.06f, 0), new Vector3(0.07f, 0.08f, r * 0.53f), red, 0.003f); s.Box(Sculpt.At(0, 0, 0, i * 30) * Sculpt.At(0, r * 0.52f, 0), new Vector3(0.035f, r * 0.85f, 0.035f), red, 0.002f); }
                s.Round(Sculpt.At(0, 0, 0, 0, 0, 90), "#6E5139", 12, new Vector2(0, -0.15f), new Vector2(0.07f, -0.15f), new Vector2(0.1f, 0), new Vector2(0.07f, 0.15f), new Vector2(0, 0.15f)); m.Round(Sculpt.At(0, 0, 0, 0, 0, 90), "#5A4A40", 28, 1, true, null, 0, 360, new Vector2(r - 0.02f, -0.038f), new Vector2(r, -0.038f), new Vector2(r, 0.038f), new Vector2(r - 0.02f, 0.038f)); s.Put("Спицы", g); m.Put("Шина", g); wheels.Add((g, r));
            }
            if (!big)
            {
                foreach (int s in new[] { -1, 1 }) { Wheel(s * 0.72f, 0, 0.58f); w.Box(Sculpt.At(s * 0.38f, 0.82f, 1.75f, 3), new Vector3(0.06f, 0.07f, 3.4f), "#8B6A48"); for (int i = 0; i < 2; i++) w.Box(Sculpt.At(s * (0.56f + i * 0.02f), 0.95f + i * 0.19f, -0.1f), new Vector3(0.035f, 0.17f, 1.75f), P(), 0.005f); foreach (float z in new[] { -0.9f, -0.1f, 0.7f }) w.Box(Sculpt.At(s * 0.6f, 1, z), new Vector3(0.05f, 0.46f, 0.06f), "#6E5139"); }
                w.Box(Sculpt.At(0, 0.58f, 0), new Vector3(1.4f, 0.09f, 0.09f), "#6E5139"); for (int i = 0; i < 6; i++) w.Box(Sculpt.At(-0.46f + i * 0.185f, 0.82f, -0.1f), new Vector3(0.18f, 0.04f, 1.75f), P(), 0.004f); w.Box(Sculpt.At(0, 1.02f, 0.78f), new Vector3(1.15f, 0.35f, 0.035f), P()); w.Box(Sculpt.At(0, 1.2f, 0.5f), new Vector3(1.24f, 0.05f, 0.36f), "#8B6A48");
                foreach (var (x, z, a) in new[] { (-0.24f, -0.55f, 20f), (0.25f, -0.35f, -30), (0.05f, -0.75f, 70) }) sack.Round(Sculpt.At(x, 0.84f, z, 0, a, 6), sack.Pick("#B99F6E", "#A68C5C"), 12, 0.8f, false, null, 0, 360, new Vector2(0, 0), new Vector2(0.24f, 0.02f), new Vector2(0.28f, 0.2f), new Vector2(0.23f, 0.42f), new Vector2(0.08f, 0.52f), new Vector2(0.13f, 0.6f), new Vector2(0, 0.58f));
            }
            else
            {
                foreach (int s in new[] { -1, 1 }) { Wheel(s * 0.86f, 1.1f, 0.5f); Wheel(s * 0.86f, -1.1f, 0.64f); for (int i = 0; i < 3; i++) w.Box(Sculpt.At(s * (0.64f + i * 0.05f), 1.02f + i * 0.2f, -0.1f, 0, 0, -s * 13), new Vector3(0.045f, 0.19f, 3.5f), P(), 0.005f); foreach (float z in new[] { -1.7f, -0.6f, 0.5f, 1.55f }) w.Box(Sculpt.At(s * 0.74f, 1.22f, z, 0, 0, -s * 13), new Vector3(0.06f, 0.66f, 0.08f), "#4E6068"); }
                foreach (float z in new[] { -1.1f, 1.1f }) w.Box(Sculpt.At(0, 0.6f, z), new Vector3(1.7f, 0.1f, 0.12f), "#6E5139"); w.Box(Sculpt.At(0, 0.72f, 0), new Vector3(0.12f, 0.12f, 2.6f), "#6E5139"); for (int i = 0; i < 7; i++) w.Box(Sculpt.At(-0.54f + i * 0.18f, 0.92f, -0.1f), new Vector3(0.175f, 0.05f, 3.5f), "#8F6B47", 0.004f); foreach (float z in new[] { -1.85f, 1.65f }) w.Box(Sculpt.At(0, 1.2f, z), new Vector3(1.45f, 0.56f, 0.045f), P()); w.Box(Sculpt.At(0, 1.42f, 1.62f), new Vector3(1.5f, 0.06f, 0.42f), "#8B6A48"); w.Box(Sculpt.At(0, 0.9f, 2, -22), new Vector3(1.4f, 0.05f, 0.5f), "#8F6B47"); w.Box(Sculpt.At(0, 0.72f, 3, -2), new Vector3(0.1f, 0.1f, 3.5f), "#7A5A3C");
                sack.Net(Matrix4x4.identity, "#E6DCC4", 18, 16, false, (r, k) => { float a = Mathf.Lerp(Mathf.PI + 0.04f, -0.04f, k / 16f), z = -2 + r / 18f * 3.2f, sag = 1 - 0.045f * Mathf.Abs(Mathf.Sin(r / 18f * Mathf.PI * 4)); return new Vector3(-Mathf.Cos(a) * 0.88f * sag, 1.48f + Mathf.Sin(a) * 1.05f * sag, z); }); sack.Net(Matrix4x4.identity, "#CFC4AA", 18, 16, false, (r, k) => { float a = Mathf.Lerp(-0.04f, Mathf.PI + 0.04f, k / 16f), z = -2 + r / 18f * 3.2f; return new Vector3(-Mathf.Cos(a) * 0.83f, 1.48f + Mathf.Sin(a) * 0.99f, z); });
                sack.Net(Matrix4x4.identity, "#D6CBB0", 4, 16, false, (r, k) => { float a = Mathf.Lerp(0, Mathf.PI, k / 16f), q = 1 - r / 4f * 0.72f; return new Vector3(-Mathf.Cos(a) * 0.85f * q, 1.48f + Mathf.Sin(a) * 1.02f * q, -1.96f); });
            }
            w.Put("Кузов", box); if (!iron.Empty) iron.Put("Железо", box); sack.Put("Груз", box);
        }

        public Transform Team => team;
        float Length => far[far.Length - 1];
        Vector3 On(float s)
        {
            s = Mathf.Clamp(back ? Length - s : s, 0, Length - 0.001f); int i = 0; while (far[i + 1] <= s) i++; return Vector3.Lerp(road[i], road[i + 1], (s - far[i]) / (far[i + 1] - far[i]));
        }
        /// <summary>Everybody keeps to the right, so two carts pass each other.</summary>
        (Vector3 at, Quaternion turn) Spot(float s) { var ahead = On(s + 1) - On(s - 1); ahead.y = 0; var turn = Quaternion.LookRotation(ahead); return (On(s) + turn * Vector3.right * side, turn); }

        void Place1(float dt)
        {
            var (at, turn) = Spot(gone); team.localPosition = at; team.localRotation = turn; foreach (var h in horses) h.Move(rolled, Mathf.Clamp01(speed / 1.2f));
            if (box) { var (b, _) = Spot(gone - (size == Size.Big ? 3.9f : 2.5f)); box.localPosition = b; var look = at - b; box.localRotation = Quaternion.LookRotation(new Vector3(look.x, 0, look.z)) * Quaternion.Euler(Mathf.Sin(rolled * 2.3f) * 0.5f, 0, Mathf.Sin(rolled * 1.7f) * 0.8f); foreach (var (t, r) in wheels) t.localRotation = Quaternion.Euler(rolled / r * Mathf.Rad2Deg, 0, 0); }
            man.Bones.Take(Stance.Drive(Time.time, seat, size == Size.Rider, man.Build), 1, dt);
        }

        void Update()
        {
            if (wait > 0) { wait -= Time.deltaTime; return; }
            var (at, turn) = Spot(gone); bool stop = blocked(at + turn * Vector3.forward * 2.3f, at);
            speed = Mathf.MoveTowards(speed, stop ? 0 : size == Size.Rider ? 1.9f : 1.45f, Time.deltaTime * 1.4f); gone += speed * Time.deltaTime; rolled += speed * Time.deltaTime;
            if (gone > Length) { gone = 5; back = !back; wait = 4 + (int)size * 5; }
            Place1(Time.deltaTime);
        }
    }

    public partial class Town
    {
        readonly List<Horse> tied = new List<Horse>(); readonly List<Cart> carts = new List<Cart>();

        /// <summary>A small cart, a big wagon and a rider on the road, three saddled horses at the rails.</summary>
        void Traffic(LookTables looks)
        {
            // The road drawn smooth, only the part near the town.
            var all = new List<Vector3>(); for (int i = 1; i < road.Length - 2; i++) for (int k = 0; k < 12; k++) { float t = k / 12f; Vector3 a = road[i - 1], b = road[i], c = road[i + 1], d = road[i + 2]; var p = 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); p.y = High(p.x, p.z); all.Add(p); }
            bool Blocked(Vector3 ahead, Vector3 me)
            {
                foreach (var w in folk) { var p = w.transform.localPosition; if (new Vector2(p.x - ahead.x, p.z - ahead.z).magnitude < 1.25f) return true; } return false;
            }
            var line = all.ToArray(); var sizes = new[] { Cart.Size.Small, Cart.Size.Big, Cart.Size.Rider }; string[] from = { "mexican", "english", "african_american" }; for (int i = 0; i < 3; i++) carts.Add(Cart.Make(transform, sizes[i], line, Looks.Roll(looks, rnd, from[i], false, new List<Looks>()), i, new[] { 46f, 30, 62 }[i], Blocked));
            int n = 0; foreach (var (at, turn) in rails) for (int i = 0; i < (n < 2 ? 2 : 1); i++) { tied.Add(new Horse(transform, at + Quaternion.Euler(0, turn, 0) * new Vector3(-0.75f + i * 1.5f, 0, -1.35f), turn, 4 - tied.Count, true, false)); n++; }
        }

        /// <summary>For the pictures.</summary>
        public List<Transform> Women() { var all = new List<Transform>(); foreach (var w in GetComponentsInChildren<Walker>()) if (w.Who.Outfit.Dress > 0) all.Add(w.transform); return all; }
        public List<(Transform, int)> Carts() { var all = new List<(Transform, int)>(); foreach (var c in carts) all.Add((c.Team, all.Count)); return all; }

        void Tied() { foreach (var h in tied) h.Move(0, 0); }
    }
}
