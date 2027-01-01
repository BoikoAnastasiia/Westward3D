using System.Collections.Generic;
using UnityEngine;
using Westward.Rules;

namespace Westward
{
    /// <summary>A horse in one size with a coat of its own. It walks with four legs one after another, nods and waves its tail.</summary>
    public class Horse
    {
        readonly Transform body, neck, head, tail; readonly Transform[] hips = new Transform[4], knees = new Transform[4], feet = new Transform[4]; readonly float own;
        public const float Back = 1.5f;
        /// <summary>The skin is measured once for every strap, all horses are of one shape.</summary>
        static readonly Dictionary<string, float[]> rings = new Dictionary<string, float[]>();

        public Horse(Transform parent, Vector3 at, float turn, int look, bool saddle, bool harness)
        {
            own = look * 1.37f; var g = Shapes.Group("Лошадь", parent, at, turn);
            var skin = new Beast(g, "horse", Kind.Coat, look, ("Neck", "Body"), ("Head", "Neck"), ("Tail", "Body"), ("HipFL", "Body"), ("KneeFL", "HipFL"), ("FootFL", "KneeFL"), ("HipFR", "Body"), ("KneeFR", "HipFR"), ("FootFR", "KneeFR"), ("HipBL", "Body"), ("KneeBL", "HipBL"), ("FootBL", "KneeBL"), ("HipBR", "Body"), ("KneeBR", "HipBR"), ("FootBR", "KneeBR"));
            body = skin.Bone("Body"); neck = skin.Bone("Neck"); head = skin.Bone("Head"); tail = skin.Bone("Tail"); for (int i = 0; i < 4; i++) { string n = (i < 2 ? "F" : "B") + (i % 2 == 0 ? "L" : "R"); hips[i] = skin.Bone("Hip" + n); knees[i] = skin.Bone("Knee" + n); feet[i] = skin.Bone("Foot" + n); }
            float[] Ring(string name, Vector3 mid, Vector3 axis, int sides, float half, float most = 0.5f) { if (!rings.TryGetValue(name, out var q)) rings[name] = q = skin.Ring(mid, axis, Vector3.right, sides, half, most); return q; }
            // A strap around the skin. The place is given on the standing horse, off is the bone that carries it.
            void Around(Sculpt s, string name, Vector3 mid, Vector3 axis, float half, string hex, Vector3 off, float most = 0.5f) { axis.Normalize(); const int n = 28; var far = Ring(name, mid, axis, n, 0.03f, most); var up = Vector3.Cross(axis, Vector3.right); s.Net(Matrix4x4.Translate(mid - off), hex, 2, n, true, (r1, k) => { float a = k * 2 * Mathf.PI / n; return (Vector3.right * Mathf.Cos(a) + up * Mathf.Sin(a)) * (far[k % n] + (r1 == 1 ? 0.011f : 0.006f)) + axis * ((r1 - 1) * half); }); }
            var bridle = new Sculpt(Kind.Leather, 13); var long1 = new Vector3(0, -0.754f, 0.656f); var from = skin.Rest("Head"); Vector3 nose = new Vector3(0, 1.665f, 1.125f), poll = new Vector3(0, 1.845f, 0.955f);
            Around(bridle, "nose", nose, long1, 0.013f, "#3A2418", from, 0.15f); Around(bridle, "poll", poll, new Vector3(0, -0.5f, 0.86f), 0.012f, "#3A2418", from, 0.19f);
            foreach (int s in new[] { -1, 1 })
            {
                var old = Vector3.zero; for (int i = 0; i <= 6; i++) { var mid = Vector3.Lerp(nose, poll, i / 6f); var far = Ring("cheek" + i, mid, long1, 28, 0.03f, 0.19f); var p = mid + Vector3.right * s * ((s > 0 ? far[0] : far[14]) + 0.006f) - from; if (i > 0) bridle.Box(Matrix4x4.TRS((p + old) / 2, Quaternion.LookRotation(p - old), Vector3.one), new Vector3(0.008f, 0.02f, (p - old).magnitude + 0.006f), "#3A2418", 0, 0); old = p; }
            }
            bridle.Put("Уздечка", head);
            var tack = new Sculpt(Kind.Leather, 17); var cloth = new Sculpt(Kind.Cloth, 18);
            void Belt(float z, float half, string hex) => Around(tack, "belt" + z, new Vector3(0, 1.11f, z), Vector3.forward, half, hex, Vector3.zero);
            // The blanket and the saddle lie on the back as it is, from side to side.
            Vector3 Over(string name, float z, float a, float above) { const int n = 36; var far = Ring(name + z.ToString("0.00"), new Vector3(0, 1.11f, z), Vector3.forward, n, 0.04f); float k = a / (2 * Mathf.PI) * n; int i = Mathf.FloorToInt(k); float reach = Mathf.Lerp(far[((i % n) + n) % n], far[(((i + 1) % n) + n) % n], k - i) + above; return new Vector3(Mathf.Cos(a) * reach, 1.11f + Mathf.Sin(a) * reach, z); }
            if (saddle)
            {
                // A woven blanket with stripes, over it the skirts, the seat with a high back and a horn, wide leathers and wooden stirrups.
                string wool = new[] { "#8E3A30", "#3F5E78", "#7C6138" }[look % 3]; var pale = Shapes.Hex("#D9C79C").linear; var night = Shapes.Hex("#2E2622").linear;
                cloth.Net(Matrix4x4.identity, wool, 34, 20, false, (r, k) => Over("back", -0.37f + r * 0.02f, Mathf.Lerp(-0.12f, Mathf.PI + 0.12f, k / 20f), 0.013f + 0.003f * Mathf.Sin(k * 1.9f + r * 0.4f)), (p, c) => { float q = Mathf.Abs(p.z + 0.03f); var t = q > 0.31f ? night : q > 0.27f ? pale : q > 0.25f ? c : q > 0.235f ? pale : q > 0.215f ? night : c; t.a = 0; return t; });
                Belt(0.1f, 0.04f, "#4A2F1E");
                tack.Net(Matrix4x4.identity, "#54331F", 16, 18, false, (r, k) => { float u = r / 16f * 2 - 1, low = 0.3f + 0.34f * Mathf.Pow(Mathf.Abs(u), 5); return Over("back", -0.03f + u * 0.29f, Mathf.Lerp(low, Mathf.PI - low, k / 18f), 0.024f); });
                tack.Net(Matrix4x4.identity, "#74472A", 20, 18, false, (r, k) =>
                {
                    float u = Mathf.Clamp01((r - 1) / 18f), a = Mathf.Lerp(0.62f, Mathf.PI - 0.62f, k / 18f), high = Mathf.Pow(Mathf.Sin(a), 7); bool rim = r == 0 || r == 20 || k == 0 || k == 18;
                    return Over("back", -0.25f + u * 0.45f, a, rim ? 0.02f : 0.042f + high * (0.13f * Mathf.Exp(-Mathf.Pow((u - 0.05f) / 0.1f, 2)) + 0.095f * Mathf.Exp(-Mathf.Pow((u - 0.93f) / 0.09f, 2)) + 0.012f));
                });
                float top = Over("back", 0.17f, Mathf.PI / 2, 0).y; tack.Round(Sculpt.At(0, top + 0.1f, 0.18f, 14), "#4A2F1E", 12, new Vector2(0.03f, 0), new Vector2(0.021f, 0.05f), new Vector2(0.022f, 0.075f), new Vector2(0.042f, 0.088f), new Vector2(0.042f, 0.1f), new Vector2(0, 0.108f));
                var bow = new Sculpt(Kind.Wood, 19); foreach (int s in new[] { -1, 1 })
                {
                    var hang = new float[13]; for (int r = 0; r <= 12; r++) hang[r] = Mathf.Max(r == 0 ? 0 : hang[r - 1], skin.Side(1.31f - r * 0.038f, 0.02f) + 0.036f); float low = hang[12] + 0.012f;
                    tack.Net(Matrix4x4.identity, "#63391F", 12, 4, false, (r, k) => { float u = r / 12f, half = u < 0.82f ? Mathf.Lerp(0.05f, 0.085f, u) : Mathf.Lerp(0.085f, 0.018f, (u - 0.82f) / 0.18f); return new Vector3(s * (hang[r] + 0.008f * Mathf.Sin(u * 7)), 1.31f - u * 0.456f, 0.02f + s * (k / 2f - 1) * half); });
                    tack.Box(Sculpt.At(s * low, 0.83f, 0.02f), new Vector3(0.008f, 0.1f, 0.032f), "#4A2F1E", 0, 0);
                    bow.Net(Sculpt.At(s * low, 0.715f, 0.02f), "#7A5230", 24, 6, true, (r, k) => { float a = r / 24f * 2 * Mathf.PI, q = k / 6f * 2 * Mathf.PI, w = 1 + 0.1f * Mathf.Cos(q); return new Vector3(Mathf.Sin(a) * 0.07f * w, Mathf.Max(-0.07f, Mathf.Cos(a) * 0.085f) * w, 0.026f * Mathf.Sin(q) * (Mathf.Cos(a) < -0.5f ? 1.5f : 1)); });
                }
                bow.Put("Стремена", body);
            }
            if (harness)
            {
                Belt(0.1f, 0.03f, "#3A2418"); Belt(-0.5f, 0.025f, "#3A2418"); foreach (int s in new[] { -1, 1 }) tack.Box(Sculpt.At(s * 0.3f, 1.12f, -0.1f), new Vector3(0.018f, 0.04f, 1.2f), "#3A2418", 0, 0);
                tack.Net(Matrix4x4.Translate(new Vector3(0, 1.2f, 0.58f)) * Matrix4x4.Rotate(Quaternion.Euler(-28, 0, 0)), "#5B3823", 14, 7, true, (r, k) => { float a = r / 14f * 2 * Mathf.PI, q = k / 7f * 2 * Mathf.PI, w = 1 + 0.15f * Mathf.Cos(q); return new Vector3(Mathf.Sin(a) * 0.22f * w, Mathf.Cos(a) * 0.35f * w, 0.055f * Mathf.Sin(q)); });
            }
            Hair(skin, look);
            if (!tack.Empty) tack.Put("Упряжь", body); if (!cloth.Empty) cloth.Put("Попона", body);
        }

        /// <summary>The mane falls to the right side of the neck, a tuft lies on the forehead, the tail hangs from its bone: all of single locks.</summary>
        void Hair(Beast skin, int look)
        {
            string hex = new[] { "#2A1F19", "#DCC79A", "#2A1F19", "#6A655E", "#7A4A2E" }[look % 5]; var r = new System.Random(look * 17 + 3); float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
            // Sheets of fine hair one over another, the upper ones shorter. All of it lies in the same slow waves, single hairs are seen only at the ends.
            var mane = new Sculpt(Kind.Hair, 21); var from = skin.Rest("Neck"); const int cols = 64, rows = 10;
            float Long(float t) => 0.33f * (0.7f + 0.5f * Mathf.Sin(Mathf.Clamp01(t) * 2.6f)); float Sway(float t) => 0.03f * Mathf.Sin(t * 9 + look * 2) + 0.014f * Mathf.Sin(t * 23 + look);
            for (int layer = 0; layer < 5; layer++)
            {
                float much = new[] { 1.02f, 1.08f, 1, 0.94f, 0.42f }[layer], own1 = R(0, 9); int s = layer == 4 ? -1 : 1; var p = new Vector3[rows + 1, cols + 1];
                for (int i = 0; i <= cols; i++)
                {
                    float t = i / (float)cols, z0 = Mathf.Lerp(0.355f, 0.885f, t), y0 = skin.Top(z0) + 0.006f + layer * 0.002f, len = Long(t) * much * (1 + 0.07f * Mathf.Sin(t * 21 + own1) + 0.07f * Mathf.Sin(t * 47 + own1 * 2)), old = 0;
                    for (int k = 0; k <= rows; k++)
                    {
                        float u = k / (float)rows, y = y0 - len * Mathf.Pow(u, 1.25f) + (k == 1 ? 0.006f : 0), z = z0 + Sway(t) * u + 0.006f * Mathf.Sin(u * 6 + t * 12 + look), x = k == 0 ? -0.008f : Mathf.Max(old - 0.004f, skin.Side(y, z) + (s > 0 ? 0.005f + layer * 0.005f : 0.005f) + 0.0055f * u * Mathf.Sin(t * 46 + look + u * 1.5f)); old = x;
                        p[k, i] = new Vector3(s * x, y, z) - from;
                    }
                }
                mane.Veil(hex, rows, cols, (r1, i) => p[r1, i], (r1, i) => new Vector3(s * Mathf.Min(1, r1 / 3f), 1 - r1 / (float)rows, 0.4f * Mathf.Cos(i / (float)cols * 46 + look + r1 * 0.15f)), 0.82f + layer * 0.07f);
            }
            mane.Put("Грива", neck);
            var fore = new Sculpt(Kind.Hair, 22); from = skin.Rest("Head");
            for (int layer = 0; layer < 3; layer++) { float much = 1 - layer * 0.17f, own1 = R(0, 9); fore.Veil(hex, 8, 14, (r1, i) => { float q = i / 7f - 1, u = r1 / 8f * much * (1 - 0.25f * q * q + 0.08f * Mathf.Sin(i * 2.3f + own1)); return new Vector3(q * 0.036f * (1 + u * 0.5f) + 0.006f * Mathf.Sin(u * 5 + own1), Mathf.Lerp(1.972f, 1.735f, u) + 0.02f * Mathf.Sin(u * 3), Mathf.Lerp(0.915f, 1.148f, Mathf.Pow(u, 0.72f)) + 0.012f + layer * 0.004f + 0.003f * Mathf.Sin(i * 1.7f + own1)) - from; }, (r1, i) => new Vector3((i / 7f - 1) * 0.5f, 0.6f, 0.8f), 0.85f + layer * 0.08f); }
            fore.Put("Чёлка", head);
            var brush = new Sculpt(Kind.Hair, 23); from = skin.Rest("Tail");
            for (int layer = 0; layer < 6; layer++)
            {
                // The lower sheets start further down the tail and are longer.
                float d = new[] { 1, 0.75f, 0.55f, 0.35f, 0.15f, 0 }[layer], own1 = R(0, 9), swell = new[] { 0.5f, 0.68f, 0.82f, 0.92f, 1, 1.05f }[layer], end = new[] { 0.3f, 0.34f, 0.37f, 0.42f, 0.5f, 0.6f }[layer]; var root = d < 0.35f ? Vector3.Lerp(new Vector3(0, 1.395f, -0.79f), new Vector3(0, 1.285f, -0.915f), d / 0.35f) : Vector3.Lerp(new Vector3(0, 1.285f, -0.915f), new Vector3(0, 0.95f, -0.965f), (d - 0.35f) / 0.65f);
                // The tail is narrow at the bone, full in the middle and thin at the end, parted into twisted locks of different length.
                brush.Veil(hex, 20, 72, (r1, i) =>
                {
                    float a = (i / 36f - 1) * 2.9f, u = r1 / 20f, twist = a * 7 + own1 + u * 2.6f * Mathf.Sin(own1 * 3), lock1 = Mathf.Abs(Mathf.Sin(twist)), low = end + 0.1f * (1 - lock1) + 0.05f * Mathf.Sin(a * 2.3f + own1), y = Mathf.Lerp(root.y + 0.02f, low, u);
                    float full = 0.026f + 0.062f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f))), 1.2f), wide = swell * full * (0.74f + 0.34f * lock1), z = Mathf.Lerp(root.z, -0.985f, Mathf.SmoothStep(0, 1, u * 3.2f)) - 0.03f * Mathf.Sin(u * 3 + 0.4f);
                    return new Vector3(Mathf.Sin(a) * wide + 0.022f * Mathf.Sin(u * 4 + own1 * 0.3f) * u, y, z - Mathf.Cos(a) * wide * 0.8f) - from;
                }, (r1, i) => { float a = (i / 36f - 1) * 2.9f, u = r1 / 20f, side = Mathf.Cos(2 * (a * 7 + own1 + u * 2.6f * Mathf.Sin(own1 * 3))) * 0.5f; return new Vector3(Mathf.Sin(a + side), 0.1f, -Mathf.Cos(a + side)); }, 0.72f + layer * 0.08f);
            }
            brush.Put("Хвост", tail);
        }

        /// <summary>gone is the way in metres, going from 0 standing to 1 walking.</summary>
        public void Move(float gone, float going)
        {
            float u = gone / 1.75f + own, t = Time.time + own * 5; float[] late = { 0, 0.5f, 0.75f, 0.25f };
            for (int i = 0; i < 4; i++)
            {
                float p = Mathf.Repeat(u + late[i], 1), swing = p < 0.62f ? Mathf.Lerp(-21, 21, p / 0.62f) : Mathf.Lerp(21, -21, Mathf.SmoothStep(0, 1, (p - 0.62f) / 0.38f)), fold = p < 0.62f ? 0 : Mathf.Sin((p - 0.62f) / 0.38f * Mathf.PI) * 48;
                hips[i].localRotation = Quaternion.Euler((swing - (i < 2 ? fold * 0.25f : -fold * 0.1f)) * going, 0, 0); knees[i].localRotation = Quaternion.Euler(fold * going, 0, 0); feet[i].localRotation = Quaternion.Euler((fold * 0.7f - Mathf.Max(0, -swing) * 0.5f) * going, 0, 0);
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
            var w = new Sculpt(Kind.Painted, big ? 301 : 302); var iron = new Sculpt(Kind.Metal, 303); var sack = new Sculpt(big ? Kind.Canvas : Kind.Burlap, 304); string P() => big ? w.Pick("#6B7F86", "#5E7279", "#738890") : w.Pick("#A37B50", "#8F6B47", "#9A7A55");
            void Wheel(float x, float z, float r)
            {
                var g = Shapes.Group("Колесо", box, new Vector3(x, r, z)); var s = new Sculpt(Kind.Painted, 305); var m = new Sculpt(Kind.Metal, 306); string red = big ? "#9A4632" : "#8B6A48";
                for (int i = 0; i < 12; i++) { s.Box(Sculpt.At(0, 0, 0, i * 30) * Sculpt.At(0, r - 0.06f, 0), new Vector3(0.07f, 0.08f, r * 0.53f), red, 0.003f); s.Box(Sculpt.At(0, 0, 0, i * 30) * Sculpt.At(0, r * 0.52f, 0), new Vector3(0.035f, r * 0.85f, 0.035f), red, 0.002f); }
                s.Round(Sculpt.At(0, 0, 0, 0, 0, 90), "#6E5139", 12, new Vector2(0, -0.15f), new Vector2(0.07f, -0.15f), new Vector2(0.1f, 0), new Vector2(0.07f, 0.15f), new Vector2(0, 0.15f)); m.Round(Sculpt.At(0, 0, 0, 0, 0, 90), "#5A4A40", 28, 1, true, null, 0, 360, new Vector2(r - 0.02f, -0.038f), new Vector2(r, -0.038f), new Vector2(r, 0.038f), new Vector2(r - 0.02f, 0.038f)); s.Put("Спицы", g); m.Put("Шина", g); wheels.Add((g, r));
            }
            if (!big)
            {
                foreach (int s in new[] { -1, 1 }) { Wheel(s * 0.72f, 0, 0.58f); w.Box(Sculpt.At(s * 0.38f, 0.82f, 1.75f, 3), new Vector3(0.06f, 0.07f, 3.4f), "#8B6A48"); for (int i = 0; i < 2; i++) w.Box(Sculpt.At(s * (0.56f + i * 0.02f), 0.95f + i * 0.19f, -0.1f), new Vector3(0.035f, 0.17f, 1.75f), P(), 0.005f); foreach (float z in new[] { -0.9f, -0.1f, 0.7f }) w.Box(Sculpt.At(s * 0.6f, 1, z), new Vector3(0.05f, 0.46f, 0.06f), "#6E5139"); }
                w.Box(Sculpt.At(0, 0.58f, 0), new Vector3(1.4f, 0.09f, 0.09f), "#6E5139"); for (int i = 0; i < 6; i++) w.Box(Sculpt.At(-0.46f + i * 0.185f, 0.82f, -0.1f), new Vector3(0.18f, 0.04f, 1.75f), P(), 0.004f); w.Box(Sculpt.At(0, 1.02f, 0.78f), new Vector3(1.15f, 0.35f, 0.035f), P()); w.Box(Sculpt.At(0, 1.2f, 0.5f), new Vector3(1.24f, 0.05f, 0.36f), "#8B6A48");
                foreach (var (x, z, a) in new[] { (-0.26f, -0.56f, 20f), (0.25f, -0.33f, -30), (0.07f, -0.8f, 70) }) Town.Bag(sack, Sculpt.At(x, 0.84f, z, sack.R(-7, 7), a, sack.R(-7, 7)), 0.78f, sack.Pick("#B59A6A", "#A68C5C", "#BFA67A"));
            }
            else
            {
                foreach (int s in new[] { -1, 1 }) { Wheel(s * 0.86f, 1.1f, 0.5f); Wheel(s * 0.86f, -1.1f, 0.64f); for (int i = 0; i < 3; i++) w.Box(Sculpt.At(s * (0.64f + i * 0.05f), 1.02f + i * 0.2f, -0.1f, 0, 0, -s * 13), new Vector3(0.045f, 0.19f, 3.5f), P(), 0.005f); foreach (float z in new[] { -1.7f, -0.6f, 0.5f, 1.55f }) w.Box(Sculpt.At(s * 0.74f, 1.22f, z, 0, 0, -s * 13), new Vector3(0.06f, 0.66f, 0.08f), "#4E6068"); }
                foreach (float z in new[] { -1.1f, 1.1f }) w.Box(Sculpt.At(0, 0.6f, z), new Vector3(1.7f, 0.1f, 0.12f), "#6E5139"); w.Box(Sculpt.At(0, 0.72f, 0), new Vector3(0.12f, 0.12f, 2.6f), "#6E5139"); for (int i = 0; i < 7; i++) w.Box(Sculpt.At(-0.54f + i * 0.18f, 0.92f, -0.1f), new Vector3(0.175f, 0.05f, 3.5f), "#8F6B47", 0.004f); foreach (float z in new[] { -1.85f, 1.65f }) w.Box(Sculpt.At(0, 1.2f, z), new Vector3(1.45f, 0.56f, 0.045f), P()); w.Box(Sculpt.At(0, 1.42f, 1.62f), new Vector3(1.5f, 0.06f, 0.42f), "#8B6A48"); w.Box(Sculpt.At(0, 0.9f, 2, -22), new Vector3(1.4f, 0.05f, 0.5f), "#8F6B47"); w.Box(Sculpt.At(0, 0.72f, 3, -2), new Vector3(0.1f, 0.1f, 3.5f), "#7A5A3C");
                // The canvas hangs between five hoops, its lower edge is tied with a rope and pulled up here and there. Somebody has sewn patches on it.
                const int along = 48, over = 26; float Z(float u) => -2 + u * 3.2f; Vector3 Tilt(float u, float k, float out1) { float a = Mathf.Lerp(Mathf.PI + 0.05f, -0.05f, k), between = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 4)), side = Mathf.Abs(Mathf.Cos(a)), sag = 1 - (0.05f + 0.035f * side) * between + 0.012f * Mathf.Sin(u * 23 + a * 5) * between + out1; float low = k < 0.06f || k > 0.94f ? 0.05f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 8)) : 0; return new Vector3(-Mathf.Cos(a) * 0.88f * sag, 1.46f + Mathf.Sin(a) * 1.07f * sag + low, Z(u) + 0.02f * Mathf.Sin(a * 7)); }
                sack.Net(Matrix4x4.identity, "#DDD0B2", along, over, false, (r, k) => Tilt(r / (float)along, k / (float)over, 0), (p, c) => { float low = Mathf.Clamp01((1.95f - p.y) / 0.5f), n = Mathf.PerlinNoise(p.z * 2.3f + 5, p.y * 3 + p.x), drip = Mathf.PerlinNoise(p.z * 9, p.x * 1.2f + 40); var t = Color.Lerp(c, Shapes.Hex("#8E7756").linear, Mathf.Clamp01(low * (0.35f + n * 0.7f)) * 0.75f + Mathf.Clamp01(drip * 3 - 1.9f) * 0.35f); t.a = Mathf.Clamp01(0.45f + 0.25f * (1 - Mathf.Abs(Mathf.Sin((p.z + 2) / 3.2f * Mathf.PI * 4)))); return t; });
                sack.Net(Matrix4x4.identity, "#A8997C", 18, 16, false, (r, k) => { float a = Mathf.Lerp(-0.04f, Mathf.PI + 0.04f, k / 16f), z = -2 + r / 18f * 3.2f; return new Vector3(-Mathf.Cos(a) * 0.79f, 1.48f + Mathf.Sin(a) * 0.95f, z); });
                foreach (var (u, k, half, wide, tone) in new[] { (0.36f, 0.2f, 0.055f, 0.055f, "#B9A27A"), (0.68f, 0.66f, 0.045f, 0.07f, "#CDBB94"), (0.15f, 0.82f, 0.05f, 0.05f, "#A98F68") }) { sack.Net(Matrix4x4.identity, tone, 5, 5, false, (r, i1) => Tilt(u + (r / 2.5f - 1) * half, k + (i1 / 2.5f - 1) * wide, 0.009f)); for (int i = 0; i < 10; i++) foreach (int e in new[] { -1, 1 }) { var at = Tilt(u + e * half, k + (i / 4.5f - 1) * wide, 0.014f); sack.Box(Matrix4x4.Translate(at), new Vector3(0.012f, 0.012f, 0.045f), "#5E4836", 0, 0); } }
                foreach (float e in new[] { 0.015f, 0.985f }) for (int i = 0; i < 32; i++) { Vector3 a = Tilt(i / 32f, e, 0.012f), b = Tilt((i + 1) / 32f, e, 0.012f); sack.Box(Matrix4x4.TRS((a + b) / 2, Quaternion.LookRotation(b - a), Vector3.one), new Vector3(0.022f, 0.022f, (b - a).magnitude + 0.01f), "#8A7550", 0, 0); if (i % 4 == 2) sack.Box(Matrix4x4.TRS(new Vector3(a.x * 0.96f, a.y - 0.16f, a.z), Quaternion.Euler(0, 0, a.x > 0 ? -8 : 8), Vector3.one), new Vector3(0.016f, 0.34f, 0.016f), "#8A7550", 0, 0); }
                sack.Net(Matrix4x4.identity, "#CBBD9C", 8, 26, false, (r, k) => { float a = Mathf.Lerp(0, Mathf.PI, k / 26f), q = 1 - r / 8f * 0.72f, fold = 0.03f * Mathf.Sin(a * 17) * r / 8f; return new Vector3(-Mathf.Cos(a) * 0.87f * q, 1.46f + Mathf.Sin(a) * 1.05f * q, -1.97f + fold); });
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
