using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using Westward.Rules;

namespace Westward
{
    /// <summary>A horse in one size with a coat of its own. It walks with four legs one after another, nods and waves its tail.</summary>
    public partial class Horse
    {
        readonly Transform body, neck, head, tail; readonly Transform[] hips = new Transform[4], knees = new Transform[4], feet = new Transform[4]; readonly float own; readonly Vector3 crown;
        public const float Back = 1.5f;
        /// <summary>The skin is measured once for every strap, all horses are of one shape.</summary>
        static readonly Dictionary<string, float[]> rings = new Dictionary<string, float[]>();

        public Horse(Transform parent, Vector3 at, float turn, int look, bool saddle, bool harness)
        {
            own = look * 1.37f; look = (look % 5 + 5) % 5; var g = Shapes.Group("Лошадь", parent, at, turn);
            var skin = new Beast(g, "horse", Kind.Coat, look, ("Neck", "Body"), ("Head", "Neck"), ("Tail", "Body"), ("HipFL", "Body"), ("KneeFL", "HipFL"), ("FootFL", "KneeFL"), ("HipFR", "Body"), ("KneeFR", "HipFR"), ("FootFR", "KneeFR"), ("HipBL", "Body"), ("KneeBL", "HipBL"), ("FootBL", "KneeBL"), ("HipBR", "Body"), ("KneeBR", "HipBR"), ("FootBR", "KneeBR"));
            body = skin.Bone("Body"); neck = skin.Bone("Neck"); head = skin.Bone("Head"); tail = skin.Bone("Tail"); for (int i = 0; i < 4; i++) { string n = (i < 2 ? "F" : "B") + (i % 2 == 0 ? "L" : "R"); hips[i] = skin.Bone("Hip" + n); knees[i] = skin.Bone("Knee" + n); feet[i] = skin.Bone("Foot" + n); } Born(g, skin);
            float[] Ring(string name, Vector3 mid, Vector3 axis, int sides, float half, float most = 0.5f) { if (!rings.TryGetValue(name, out var q)) rings[name] = q = skin.Ring(mid, axis, Vector3.right, sides, half, most); return q; }
            // A strap around the skin. The place is given on the standing horse, off is the bone that carries it.
            void Around(Sculpt s, string name, Vector3 mid, Vector3 axis, float half, string hex, Vector3 off, float most = 0.5f) { axis.Normalize(); const int n = 28; var far = Ring(name, mid, axis, n, 0.03f, most); var up = Vector3.Cross(axis, Vector3.right); s.Net(Matrix4x4.Translate(mid - off), hex, 2, n, true, (r1, k) => { float a = k * 2 * Mathf.PI / n; return (Vector3.right * Mathf.Cos(a) + up * Mathf.Sin(a)) * (far[k % n] + (r1 == 1 ? 0.011f : 0.006f)) + axis * ((r1 - 1) * half); }); }
            var bridle = new Sculpt(Kind.Leather, 13); var long1 = new Vector3(0, -0.754f, 0.656f); var from = skin.Rest("Head"); crown = from; Vector3 nose = new Vector3(0, 1.665f, 1.125f), poll = new Vector3(0, 1.845f, 0.955f);
            Around(bridle, "nose", nose, long1, 0.013f, "#3A2418", from, 0.15f); Around(bridle, "poll", poll, new Vector3(0, -0.5f, 0.86f), 0.012f, "#3A2418", from, 0.19f);
            foreach (int s in new[] { -1, 1 })
            {
                var old = Vector3.zero; for (int i = 0; i <= 6; i++) { var mid = Vector3.Lerp(nose, poll, i / 6f); var far = Ring("cheek" + i, mid, long1, 28, 0.03f, 0.19f); var p = mid + Vector3.right * s * ((s > 0 ? far[0] : far[14]) + 0.006f) - from; if (i > 0) bridle.Box(Matrix4x4.TRS((p + old) / 2, Quaternion.LookRotation(p - old), Vector3.one), new Vector3(0.008f, 0.02f, (p - old).magnitude + 0.006f), "#3A2418", 0, 0); old = p; }
            }
            bridle.Bare("Уздечка", head);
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
                bow.Bare("Стремена", body);
            }
            if (harness)
            {
                Belt(0.1f, 0.03f, "#3A2418"); Belt(-0.5f, 0.025f, "#3A2418"); foreach (int s in new[] { -1, 1 }) tack.Box(Sculpt.At(s * 0.3f, 1.12f, -0.1f), new Vector3(0.018f, 0.04f, 1.2f), "#3A2418", 0, 0);
                tack.Net(Matrix4x4.Translate(new Vector3(0, 1.2f, 0.58f)) * Matrix4x4.Rotate(Quaternion.Euler(-28, 0, 0)), "#5B3823", 14, 7, true, (r, k) => { float a = r / 14f * 2 * Mathf.PI, q = k / 7f * 2 * Mathf.PI, w = 1 + 0.15f * Mathf.Cos(q); return new Vector3(Mathf.Sin(a) * 0.22f * w, Mathf.Cos(a) * 0.35f * w, 0.055f * Mathf.Sin(q)); });
            }
            Hair(skin, look);
            // Short real hair, seen only from near.
            skin.Fluffy(0.0048f, 4, 15, b => b == "Head" ? 0.5f : b.StartsWith("Foot") ? 0.25f : b.StartsWith("Knee") ? 0.45f : b == "Tail" ? 0 : 1);
            if (!tack.Empty) tack.Bare("Упряжь", body); if (!cloth.Empty) cloth.Bare("Попона", body);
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
                float much = new[] { 1.02f, 1.08f, 1, 0.94f, 0.3f }[layer], own1 = R(0, 9); int s = layer == 4 ? -1 : 1; var p = new Vector3[rows + 1, cols + 1];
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
            Falls(mane.Put("Грива", neck), skin, from);
            var fore = new Sculpt(Kind.Hair, 22); from = skin.Rest("Head");
            for (int layer = 0; layer < 3; layer++) { float much = 1 - layer * 0.17f, own1 = R(0, 9); fore.Veil(hex, 8, 14, (r1, i) => { float q = i / 7f - 1, u = r1 / 8f * much * (1 - 0.25f * q * q + 0.08f * Mathf.Sin(i * 2.3f + own1)); return new Vector3(q * 0.036f * (1 + u * 0.5f) + 0.006f * Mathf.Sin(u * 5 + own1), Mathf.Lerp(1.972f, 1.735f, u) + 0.02f * Mathf.Sin(u * 3), Mathf.Lerp(0.915f, 1.148f, Mathf.Pow(u, 0.72f)) + 0.012f + layer * 0.004f + 0.003f * Mathf.Sin(i * 1.7f + own1)) - from; }, (r1, i) => new Vector3((i / 7f - 1) * 0.5f, 0.6f, 0.8f), 0.85f + layer * 0.08f); }
            fore.Bare("Чёлка", head);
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

        /// <summary>A small horse with long ears and a load of firewood on both sides is a donkey.</summary>
        public void Donkey(string hex)
        {
            var ears = new Sculpt(Kind.Coat, 24); foreach (int s in new[] { -1, 1 }) { var m = Matrix4x4.Translate(new Vector3(s * 0.055f, 1.93f, 0.9f) - crown) * Matrix4x4.Rotate(Quaternion.Euler(-8, 0, -s * 20)); ears.Round(m, hex, 12, 0.5f, false, null, 0, 360, new Vector2(0.03f, 0), new Vector2(0.052f, 0.12f), new Vector2(0.042f, 0.25f), new Vector2(0.012f, 0.36f), new Vector2(0, 0.37f)); ears.Round(m * Sculpt.At(0, 0.03f, 0.014f), "#C9AE96", 10, 0.3f, false, null, 0, 360, new Vector2(0.01f, 0), new Vector2(0.034f, 0.1f), new Vector2(0.026f, 0.2f), new Vector2(0, 0.29f)); } ears.Bare("Уши", head);
            var logs = new Sculpt(Kind.Bark, 25); var ends = new Sculpt(Kind.Plain, 26); var rope = new Sculpt(Kind.Burlap, 27); foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 9; i++) logs.Log(Sculpt.At(s * (0.47f + i % 3 * 0.12f), 0.98f + i / 3 * 0.16f + i % 3 * 0.02f, -0.1f + logs.R(-0.07f, 0.07f), logs.R(-4, 4) + 90, logs.R(-4, 4)), logs.R(0.05f, 0.075f), logs.R(0.85f, 1.05f), logs.Pick("#6E5139", "#7A6048", "#857B6D"), ends, "#CFA76C", 3, 7); foreach (float z in new[] { -0.38f, 0.18f }) { rope.Box(Sculpt.At(s * 0.8f, 1.15f, z), new Vector3(0.03f, 0.56f, 0.03f), "#C2AC7C", 0, 0); rope.Box(Sculpt.At(s * 0.4f, 1.44f, z, 0, 0, -s * 4), new Vector3(0.84f, 0.03f, 0.03f), "#C2AC7C", 0, 0); } }
            rope.Box(Sculpt.At(0, 1.42f, -0.1f), new Vector3(0.62f, 0.05f, 0.75f), "#9C7B50"); logs.Put("Дрова", body); ends.Bare("Спилы", body); rope.Bare("Верёвки", body);
        }

        /// <summary>gone is the way in metres, going from 0 standing to 1 walking.</summary>
        public void Move(float gone, float going)
        {
            float u = gone / 1.75f + own, t = Time.time + own * 5; float[] late = { 0, 0.5f, 0.25f, 0.75f }; // hind left, front left, hind right, front right: so a horse walks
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

    /// <summary>A rider, a small cart or a black buggy with one horse, a big covered wagon with two, the stage coach with four. It follows the road through the town, waits behind the hills and comes back.</summary>
    public class Cart : MonoBehaviour
    {
        public enum Size { Rider, Small, Big, Buggy, Coach }
        Vector3[] road; float[] far; float gone, speed, wait, side, rolled, pass, passed; bool passing; Size size; bool back;
        readonly List<Horse> horses = new List<Horse>(); Transform team, box; readonly List<(Transform t, float r)> wheels = new List<(Transform, float)>(); Human man, guest; float seat, behind; System.Func<Vector3, Vector3, bool> blocked;

        public static Cart Make(Transform parent, Size size, Vector3[] road, Looks looks, int look, float start, float side, System.Func<Vector3, Vector3, bool> blocked, Looks second = null)
        {
            var g = new GameObject(size == Size.Rider ? "Всадник" : size == Size.Small ? "Тележка" : size == Size.Buggy ? "Коляска" : size == Size.Coach ? "Дилижанс" : "Фургон"); g.transform.SetParent(parent, false); var c = g.AddComponent<Cart>(); c.size = size; c.road = road; c.blocked = blocked; c.back = look % 2 == 1; c.side = side; c.behind = size == Size.Coach ? 6.9f : size == Size.Big ? 3.9f : 2.5f;
            c.far = new float[road.Length]; for (int i = 1; i < road.Length; i++) c.far[i] = c.far[i - 1] + (road[i] - road[i - 1]).magnitude; c.gone = start;
            c.team = Shapes.Group("Упряжка", g.transform, Vector3.zero);
            if (size == Size.Big || size == Size.Coach) { foreach (int s in new[] { -1, 1 }) for (int q = 0; q < (size == Size.Coach ? 2 : 1); q++) c.horses.Add(new Horse(c.team, new Vector3(s * 0.47f, 0, -q * 2.75f), 0, look + (s + 1) / 2 + q, false, true)); } else c.horses.Add(new Horse(c.team, Vector3.zero, 0, look, size == Size.Rider, size != Size.Rider));
            Transform rider;
            if (size == Size.Rider) { rider = Shapes.Group("Всадник", c.team, new Vector3(0, 0.62f, -0.02f)); c.seat = 0.86f; }
            else { c.box = Shapes.Group("Кузов", g.transform, Vector3.zero); if (size == Size.Coach) c.Stage(); else if (size == Size.Buggy) c.Black(); else c.Body(size == Size.Big); rider = Shapes.Group("Возница", c.box, size == Size.Coach ? new Vector3(-0.36f, 1.55f, 1.42f) : size == Size.Buggy ? new Vector3(second != null ? -0.27f : 0, 0.45f, -0.22f) : size == Size.Big ? new Vector3(-0.35f, 0.85f, 1.62f) : new Vector3(0, 0.62f, 0.5f)); c.seat = 0.55f; }
            c.man = new Human(rider, looks, new Outfit { Unarmed = true }, false); rider.localScale = Vector3.one * looks.Height * 1.05f; if (second != null) { var at = Shapes.Group("Попутчик", c.box, rider.localPosition * 1 + Vector3.right * (size == Size.Coach ? 0.72f : 0.54f)); c.guest = new Human(at, second, new Outfit { Unarmed = true }, false); at.localScale = Vector3.one * second.Height * 1.05f; } c.Place1(0); return c;
        }

        void Body(bool big)
        {
            var w = new Sculpt(Kind.Painted, big ? 301 : 302); var iron = new Sculpt(Kind.Metal, 303); var sack = new Sculpt(big ? Kind.Canvas : Kind.Burlap, 304); string P() => big ? w.Pick("#6B7F86", "#5E7279", "#738890") : w.Pick("#A37B50", "#8F6B47", "#9A7A55");
            string red = big ? "#9A4632" : "#8B6A48"; void Wheel(float x, float z, float r) => Wheel1(x, z, r, red);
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

        void Wheel1(float x, float z, float r, string red, float thick = 1)
        {
            var g = Shapes.Group("Колесо", box, new Vector3(x, r, z)); var s = new Sculpt(Kind.Painted, 305); var m = new Sculpt(Kind.Metal, 306);
            for (int i = 0; i < 12; i++) { s.Box(Sculpt.At(0, 0, 0, i * 30) * Sculpt.At(0, r - 0.06f, 0), new Vector3(0.07f * thick, 0.08f * thick, r * 0.53f), red, 0.003f); s.Box(Sculpt.At(0, 0, 0, i * 30) * Sculpt.At(0, r * 0.52f, 0), new Vector3(0.035f * thick, r * 0.85f, 0.035f * thick), red, 0.002f); }
            s.Round(Sculpt.At(0, 0, 0, 0, 0, 90), "#6E5139", 12, new Vector2(0, -0.15f), new Vector2(0.07f, -0.15f), new Vector2(0.1f, 0), new Vector2(0.07f, 0.15f), new Vector2(0, 0.15f)); m.Round(Sculpt.At(0, 0, 0, 0, 0, 90), "#5A4A40", 28, 1, true, null, 0, 360, new Vector2(r - 0.02f, -0.038f * thick), new Vector2(r, -0.038f * thick), new Vector2(r, 0.038f * thick), new Vector2(r - 0.02f, 0.038f * thick)); s.Put("Спицы", g); m.Put("Шина", g); wheels.Add((g, r));
        }

        /// <summary>The stage coach: a round red body on leather straps, yellow wheels, trunks on the roof and mail behind.</summary>
        void Stage()
        {
            var w = new Sculpt(Kind.Painted, 311); var iron = new Sculpt(Kind.Metal, 312); var skin = new Sculpt(Kind.Leather, 313); var dark = new Sculpt(Kind.Plain, 314); const string red = "#8E3226", gold = "#D9A94A", yellow = "#CFA24A";
            foreach (int s in new[] { -1, 1 }) { Wheel1(s * 0.86f, 1.35f, 0.52f, yellow); Wheel1(s * 0.86f, -1.15f, 0.72f, yellow); skin.Box(Sculpt.At(s * 0.56f, 0.78f, 0.1f, 2), new Vector3(0.09f, 0.1f, 2.7f), "#3A2418"); w.Box(Sculpt.At(s * 0.56f, 0.6f, 0.1f), new Vector3(0.09f, 0.1f, 2.9f), yellow); }
            foreach (float z in new[] { -1.15f, 1.35f }) w.Box(Sculpt.At(0, 0.58f, z), new Vector3(1.7f, 0.11f, 0.12f), yellow); w.Box(Sculpt.At(0, 0.72f, 4.1f), new Vector3(0.1f, 0.1f, 5.4f), yellow);
            // The side is drawn as one curve: full in the middle, pulled in below.
            float Out(float y) => 0.68f + 0.12f * Mathf.Sin(Mathf.Clamp01((y - 0.85f) / 1.5f) * Mathf.PI); float Long(float y) => 0.82f + 0.3f * Mathf.Pow(Mathf.Clamp01((y - 0.85f) / 1.4f), 0.6f);
            foreach (int s in new[] { -1, 1 })
            {
                w.Net(Matrix4x4.identity, red, 12, 16, false, (r, k) => { float y = 0.85f + r / 12f * 0.8f, z = (k / 8f - 1) * Long(y) * s; return new Vector3(s * Out(y), y, z); }); w.Net(Matrix4x4.identity, red, 3, 16, false, (r, k) => { float y = 2.2f + r / 3f * 0.2f, z = (k / 8f - 1) * Long(y) * s; return new Vector3(s * Out(y), y, z); }); dark.Box(Sculpt.At(s * 0.6f, 1.92f, 0), new Vector3(0.03f, 0.66f, 2), "#1E1815", 0, 0);
                foreach (float z in new[] { -1.07f, -0.38f, 0.38f, 1.07f }) w.Box(Sculpt.At(s * 0.765f, 1.93f, z), new Vector3(0.05f, 0.62f, 0.09f), red); w.Box(Sculpt.At(s * 0.8f, 1.66f, 0), new Vector3(0.04f, 0.05f, 2.2f), gold, 0, 0.01f); foreach (float z in new[] { -0.38f, 0.38f }) w.Box(Sculpt.At(s * 0.81f, 1.3f, z), new Vector3(0.03f, 0.7f, 0.03f), gold, 0, 0); skin.Box(Sculpt.At(s * 0.78f, 2.08f, -0.72f), new Vector3(0.02f, 0.3f, 0.56f), "#6A4A30", 0, 0); skin.Box(Sculpt.At(s * 0.78f, 2.08f, 0.72f), new Vector3(0.02f, 0.3f, 0.56f), "#6A4A30", 0, 0);
                iron.Box(Sculpt.At(s * 0.7f, 2.68f, -0.15f), new Vector3(0.03f, 0.03f, 1.9f), "#2B2A28", 0, 0); for (int i = 0; i < 4; i++) iron.Box(Sculpt.At(s * 0.7f, 2.56f, -1.05f + i * 0.6f), new Vector3(0.025f, 0.24f, 0.025f), "#2B2A28", 0, 0); iron.Round(Sculpt.At(s * 0.86f, 2, 1.12f), gold, 8, new Vector2(0.05f, 0), new Vector2(0.07f, 0.04f), new Vector2(0.07f, 0.18f), new Vector2(0.03f, 0.25f), new Vector2(0, 0.26f));
            }
            foreach (int q in new[] { -1, 1 }) w.Net(Matrix4x4.identity, red, 14, 6, false, (r, k) => { float y = 0.85f + r / 14f * 1.55f; return new Vector3((1 - k / 3f) * Out(y) * q, y, q * Long(y)); });
            w.Net(Matrix4x4.identity, "#3A2A22", 8, 12, false, (r, k) => { float u = k / 6f - 1; return new Vector3(u * 0.82f, 2.4f + 0.06f * (1 - u * u), (0.5f - r / 8f) * 2.5f); }); dark.Box(Sculpt.At(0, 0.87f, 0), new Vector3(1.3f, 0.03f, 1.6f), "#2A1E18", 0, 0);
            // The box of the driver, the board for his feet, the boot with mail behind.
            w.Box(Sculpt.At(0, 1.72f, 1.42f), new Vector3(1.5f, 0.5f, 0.5f), red); skin.Box(Sculpt.At(0, 2.02f, 1.42f), new Vector3(1.46f, 0.1f, 0.46f), "#4A2F1E", 0, 0.03f); w.Box(Sculpt.At(0, 1.42f, 1.95f, -28), new Vector3(1.4f, 0.06f, 0.75f), red); skin.Box(Sculpt.At(0, 1.35f, -1.4f, 10), new Vector3(1.2f, 0.95f, 0.5f), "#5B3823", 0, 0.06f);
            foreach (var (x, y, z, wide, tall, deep, hex) in new[] { (-0.3f, 2.66f, 0.3f, 0.7f, 0.38f, 0.9f, "#6A4A30"), (0.36f, 2.62f, 0.5f, 0.5f, 0.3f, 0.6f, "#4B5A50"), (0.1f, 2.64f, -0.6f, 1, 0.34f, 0.6f, "#7C5A38") }) { skin.Box(Sculpt.At(x, y, z), new Vector3(wide, tall, deep), hex, 0, 0.03f); foreach (float q in new[] { -0.28f, 0.28f }) skin.Box(Sculpt.At(x + q * wide, y, z), new Vector3(0.05f, tall + 0.015f, deep + 0.015f), "#2E1E14", 0, 0); }
            w.Put("Кузов", box); iron.Put("Железо", box); skin.Put("Кожа", box); dark.Bare("Внутри", box);
        }

        /// <summary>A light black buggy with thin red wheels and a folding top.</summary>
        void Black()
        {
            var w = new Sculpt(Kind.Painted, 321); var skin = new Sculpt(Kind.Leather, 322); const string black = "#201D1B";
            foreach (int s in new[] { -1, 1 }) { Wheel1(s * 0.72f, 0.75f, 0.52f, "#8E3226", 0.6f); Wheel1(s * 0.72f, -0.65f, 0.6f, "#8E3226", 0.6f); w.Box(Sculpt.At(s * 0.38f, 0.8f, 2.1f, 2), new Vector3(0.045f, 0.05f, 2.9f), black); w.Box(Sculpt.At(s * 0.5f, 1.0f, -0.2f), new Vector3(0.04f, 0.3f, 1.25f), black, 0, 0.01f); }
            foreach (float z in new[] { -0.65f, 0.75f }) w.Box(Sculpt.At(0, 0.58f, z), new Vector3(1.4f, 0.06f, 0.07f), black); w.Box(Sculpt.At(0, 0.68f, 0.05f), new Vector3(0.07f, 0.07f, 1.5f), black); w.Box(Sculpt.At(0, 0.84f, 0.1f), new Vector3(1, 0.05f, 1.7f), black); w.Box(Sculpt.At(0, 1.02f, 0.95f, 14), new Vector3(1, 0.4f, 0.04f), black); skin.Box(Sculpt.At(0, 1.0f, -0.25f), new Vector3(1.02f, 0.14f, 0.46f), "#5B3823", 0, 0.04f); skin.Box(Sculpt.At(0, 1.3f, -0.52f, -10), new Vector3(1.02f, 0.5f, 0.1f), "#5B3823", 0, 0.04f);
            skin.Net(Matrix4x4.identity, black, 14, 14, false, (r, k) => Hood(r, k, 1)); skin.Net(Matrix4x4.identity, "#4A4038", 14, 14, false, (r, k) => Hood(r, 14 - k, 0.975f)); Vector3 Hood(int r, int k, float q) { float a = Mathf.Lerp(-0.25f, Mathf.PI * 0.62f, r / 14f), u = k / 7f - 1, fold = 1 - 0.03f * Mathf.Abs(Mathf.Sin(r / 14f * Mathf.PI * 3)); return new Vector3(u * 0.62f * q, 1.55f + Mathf.Sin(a) * 0.95f * q * fold, -0.1f - Mathf.Cos(a) * 0.72f * q * fold); }
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { float a = Mathf.Lerp(-0.1f, Mathf.PI * 0.62f, i / 3f); var end = new Vector3(s * 0.61f, 1.55f + Mathf.Sin(a) * 0.93f, -0.1f - Mathf.Cos(a) * 0.7f); var low = new Vector3(s * 0.56f, 1.1f, -0.3f); w.Box(Matrix4x4.TRS((end + low) / 2, Quaternion.LookRotation(end - low), Vector3.one), new Vector3(0.02f, 0.03f, (end - low).magnitude), black, 0, 0); }
            w.Put("Кузов", box); skin.Put("Верх", box);
        }

        /// <summary>Place of a point beside the cart: metres to the right and metres forward from the middle of the horses. Inside means in the horses or in the cart.</summary>
        public bool Inside(Vector3 p, out Vector3 beside) { beside = Quaternion.Inverse(team.localRotation) * (p - team.localPosition); return Mathf.Abs(beside.x) < 1.15f && beside.z < 1.45f && beside.z > -(box ? (team.localPosition - box.localPosition).magnitude + 1.7f : 1.3f); }
        public Transform Team => team; public Vector3 Tail => box ? box.localPosition : team.localPosition;
        float Length => far[far.Length - 1];
        Vector3 On(float s)
        {
            s = Mathf.Clamp(back ? Length - s : s, 0, Length - 0.001f); int i = 0; while (far[i + 1] <= s) i++; return Vector3.Lerp(road[i], road[i + 1], (s - far[i]) / (far[i + 1] - far[i]));
        }
        /// <summary>Everybody keeps to the right, so two carts pass each other.</summary>
        (Vector3 at, Quaternion turn) Spot(float s, float side) { var ahead = On(s + 1) - On(s - 1); var turn = Quaternion.LookRotation(ahead); var at = On(s); return (at + turn * Vector3.right * Mathf.Lerp(side, 0.35f, Mathf.SmoothStep(0, 1, (at.z - 2.5f) / 6)), turn); } // in a narrow lane it goes in the middle

        void Place1(float dt)
        {
            var (at, turn) = Spot(gone, Lane(pass)); passed = Mathf.MoveTowards(passed, pass, Mathf.Max(0.02f, Mathf.Abs(pass - passed)) * speed / behind * 1.6f * dt); team.localPosition = at; team.localRotation = turn * Quaternion.Euler(0, lean, 0); foreach (var h in horses) h.Move(rolled, Mathf.Clamp01(speed / 1.2f));
            if (box) { var (b, _) = Spot(gone - behind, Lane(passed)); box.localPosition = b; var look = at - b; box.localRotation = Quaternion.LookRotation(look) * Quaternion.Euler(Mathf.Sin(rolled * 2.3f) * 0.5f, 0, Mathf.Sin(rolled * 1.7f) * 0.8f); foreach (var (t, r) in wheels) t.localRotation = Quaternion.Euler(rolled / r * Mathf.Rad2Deg, 0, 0); }
            man.Bones.Take(Stance.Drive(Time.time, seat, size == Size.Rider, man.Build), 1, dt); if (guest != null) guest.Bones.Take(Stance.Drive(Time.time + 3, seat, false, guest.Build), 1, dt);
        }

        float Usual => size == Size.Rider ? 1.9f : size == Size.Coach ? 2.3f : size == Size.Buggy ? 1.8f : 1.45f;
        float Lane(float k) => Mathf.Lerp(side, -side, Mathf.SmoothStep(0, 1, k)); float lean, yields;
        /// <summary>All the carts of the town, and how often one has passed another.</summary>
        [System.NonSerialized] public List<Cart> All; public static int Passes; public static float Held;
        /// <summary>Who comes out of the lane, or turns into it across the road, lets the others by.</summary>
        bool GivesWay(Vector3 at)
        {
            var soon = Spot(gone + 7, side).at; bool joins = at.z > 4 && at.z < 9 && soon.z < at.z - 1, leaves = at.z < 2.2f && soon.z > 3; if (!joins && !leaves) return false; var mine = On(gone + 4) - On(gone - 1);
            foreach (var c in All)
            {
                if (c == this || c.wait > 0 || c.team.localPosition.z > 4 && c.Tail.z > 4) continue; var ahead = c.team.localRotation * Vector3.forward; float dx = at.x - c.team.localPosition.x, tail = at.x - c.Tail.x; if (leaves && ahead.x * mine.x > 0) continue;
                if (Mathf.Abs(dx) < 9 || Mathf.Abs(tail) < 7 || Mathf.Abs(dx) < 22 && dx * ahead.x > 0) return true;
            }
            return false;
        }
        /// <summary>A quick one goes round a slow one over the other half of the road when nobody comes from ahead. The slow one holds his horses meanwhile.</summary>
        void Overtake(Vector3 at, Quaternion turn)
        {
            var away = Quaternion.Inverse(turn); bool slow = false, beside = false, free = at.z < 2.2f && gone > 12; float need = 0, oncoming = 999;
            foreach (var c in All)
            {
                if (c == this || c.wait > 0) continue; Vector3 nose = away * (c.team.localPosition - at), tail = away * (c.Tail - at); if (Mathf.Abs(nose.x) > 6) continue; float same = Vector3.Dot(c.team.localRotation * Vector3.forward, turn * Vector3.forward);
                if (same < 0) { if (nose.z > -4) oncoming = Mathf.Min(oncoming, nose.z); continue; }
                if (nose.z > -behind - 4.5f && tail.z < 11) { beside = true; if (c.Usual < Usual - 0.05f && tail.z > 1) { slow = true; need = Mathf.Max(need, (behind + c.behind + 10) / (1.5f * Usual - 0.7f * c.Usual)); } if (passing) c.yields = 0.5f; }
                if (c.passing && nose.z < 3) free = false; // one after another
            }
            if (!passing && slow && free && oncoming > need * (1.5f * Usual + 2.3f) + 6 && gone < Length - need * 1.5f * Usual - 6 && Spot(gone + need * 1.5f * Usual, side).at.z < 2.4f) { passing = true; Passes++; } else if (passing && !beside) passing = false; if (slow && !passing) Held += 0.05f; // for the checks, their step
        }

        void Update() => Step(Time.deltaTime);
        public void Step(float dt)
        {
            yields -= dt;
            if (wait > 0)
            {
                // Out of the town nobody sees him. He comes back only when the road before him is empty.
                if ((wait -= dt) > 0) return; var start = Spot(gone, side).at; foreach (var c in All) if (c != this && c.wait <= 0 && ((c.team.localPosition - start).sqrMagnitude < 160 || (c.Tail - start).sqrMagnitude < 160)) { wait = 1; return; }
            }
            var (at, turn) = Spot(gone, Lane(pass)); bool stop = blocked(at + turn * Vector3.forward * 2.3f, at) || GivesWay(at); Overtake(at, turn); float was = Lane(pass); pass = Mathf.MoveTowards(pass, passing ? 1 : 0, speed / 8 * dt);
            lean = Mathf.Lerp(lean, speed < 0.2f ? 0 : Mathf.Atan2((Lane(pass) - was) / Mathf.Max(0.001f, dt), speed) * Mathf.Rad2Deg, 1 - Mathf.Exp(-5 * dt));
            speed = Mathf.MoveTowards(speed, stop ? 0 : Usual * (passing ? 1.5f : yields > 0 ? 0.7f : 1), dt * 1.4f); gone += speed * dt; rolled += speed * dt;
            if (gone > Length) { gone = 5; back = !back; passing = false; pass = passed = 0; wait = 6 + (int)size * 5; }
            Place1(dt); if (wait > 0) { team.localPosition += Vector3.down * 60; if (box) box.localPosition += Vector3.down * 60; }
        }
    }

    public partial class Town
    {
        readonly List<Horse> tied = new List<Horse>(); readonly List<Cart> carts = new List<Cart>();

        /// <summary>A small cart, a big wagon and a rider on the road, three saddled horses at the rails.</summary>
        /// <summary>Whoever comes to a cart from the side lets it pass, whoever meets the horses steps aside.</summary>
        Vector3 Around(Vector3 now, Vector3 next)
        {
            foreach (var c in carts)
            {
                if ((c.Team.localPosition - now).sqrMagnitude > 80 || !c.Inside(next, out _)) continue;
                bool already = c.Inside(now, out var b); if (!already && Mathf.Abs(b.x) >= 1.15f) return now;
                // To the nearer side, but not under another cart. He hurries.
                var aside = c.Team.localRotation * Vector3.right * ((b.x < 0 ? -1 : 1) * Mathf.Max(0.004f, (next - now).magnitude * 1.6f));
                return carts.Any(o => o != c && o.Inside(now + aside * 12, out _)) ? now - aside : now + aside;
            }
            return next;
        }
        /// <summary>For the checks: how many people stand in a horse or in a cart now.</summary>
        /// <summary>For the checks: the traffic alone, many minutes at once. Says where two carts were in one another.</summary>
        public (int passes, int bad, string where, float stood) Run(float minutes)
        {
            int was = Cart.Passes, bad = 0; string where = ""; float stood = 0; empty = true; var last = carts.ConvertAll(c => c.Team.localPosition); for (float t = 0; t < minutes * 60; t += 0.05f) { foreach (var c in carts) c.Step(0.05f); int n = Crashed; if (n > 0) { bad++; if (bad % 40 == 1 && where.Length < 900) foreach (var a in carts) foreach (var b in carts) if (a != b && a.Team.localPosition.y > -20 && b.Team.localPosition.y > -20 && (b.Inside(a.Team.localPosition, out _) || b.Inside(a.Tail, out _))) where += $"{a.name} in {b.name} at {a.Team.localPosition:F0}, {t:F0} s; "; } for (int i = 0; i < carts.Count; i++) { if ((carts[i].Team.localPosition - last[i]).sqrMagnitude < 1e-7f && Mathf.Abs(carts[i].Team.localPosition.x) < 110) stood += 0.05f; last[i] = carts[i].Team.localPosition; } }
            empty = false; return (Cart.Passes - was, bad, where, stood);
        }
        bool empty;
        public int Crashed { get { int n = 0; foreach (var a in carts) foreach (var b in carts) if (a != b && a.Team.localPosition.y > -20 && b.Team.localPosition.y > -20 && (b.Inside(a.Team.localPosition, out _) || b.Inside(a.Tail, out _))) n++; return n; } }
        public int Driven => folk.Count(w => carts.Any(c => c.Inside(w.transform.localPosition, out var b) && Mathf.Abs(b.x) < 0.9f));

        void Traffic(LookTables looks)
        {
            // The main street from hill to hill and a round way up the lane, along the upper street and down again.
            Vector3[] Smooth1(params Vector2[] road) { var all = new List<Vector3>(); for (int i = 1; i < road.Length - 2; i++) for (int k = 0; k < 12; k++) { float t = k / 12f; Vector2 a = road[i - 1], b = road[i], c = road[i + 1], d = road[i + 2]; var p = 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); all.Add(On(p.x, p.y)); } return all.ToArray(); }
            bool Blocked(Vector3 ahead, Vector3 me)
            {
                if (!empty) foreach (var w in folk) { var p = w.transform.localPosition; if (new Vector2(p.x - ahead.x, p.z - ahead.z).magnitude < 1.25f) return true; }
                // Nobody drives into the one before.
                foreach (var c in carts) { var p = c.Tail; if ((c.Team.localPosition - me).sqrMagnitude > 0.05f && Vector3.Dot(c.Team.localRotation * Vector3.forward, ahead - me) > 1.2f && new Vector2(p.x - ahead.x, p.z - ahead.z).magnitude < 3) return true; } return false;
            }
            Vector2 M(float x) => new Vector2(x, Bend(x)); var line = new List<Vector2>(); for (float x = -130; x <= 130; x += 6.5f) line.Add(M(x)); var main = Smooth1(line.ToArray());
            var around = new List<Vector2>(); for (float x = -130; x < -45; x += 7) around.Add(M(x)); around.AddRange(new[] { new Vector2(-43.2f, 2.6f), new Vector2(-41.6f, 9), new Vector2(-41.6f, 16), new Vector2(-41.6f, 22), new Vector2(-39.6f, 27.4f), new Vector2(-33, 29), new Vector2(-15, 29), new Vector2(5, 29), new Vector2(22, 29), new Vector2(33, 29), new Vector2(38.8f, 27.2f), new Vector2(40.5f, 22), new Vector2(40.5f, 16), new Vector2(40.5f, 9), new Vector2(42.2f, 2.6f) }); for (float x = 48; x <= 130; x += 7) around.Add(M(x)); var round = Smooth1(around.ToArray());
            Looks One(string people, bool woman = false) => Looks.Roll(looks, rnd, people, woman, new List<Looks>());
            carts.Add(Cart.Make(transform, Cart.Size.Small, round, One("mexican"), 0, 62, Aside, Blocked)); carts.Add(Cart.Make(transform, Cart.Size.Coach, main, One("english"), 1, 84, Aside, Blocked, One("african_american"))); carts.Add(Cart.Make(transform, Cart.Size.Big, main, One("african_american"), 2, 74, Aside, Blocked)); carts.Add(Cart.Make(transform, Cart.Size.Buggy, main, One("english"), 3, 150, Aside, Blocked, One("english", true))); carts.Add(Cart.Make(transform, Cart.Size.Rider, main, One("mexican"), 4, 132, Aside, Blocked));
            // Two donkeys with firewood wait by the market.
            for (int i = 0; i < 2; i++) { var at = market + new Vector3(-15.9f, 0, 4.6f - i * 3.6f); var g = Shapes.Group("Ослик", transform, at, 8 - i * 14); g.localScale = Vector3.one * 0.74f; var d = new Horse(g, Vector3.zero, 0, 3, false, false); d.Donkey("#7E776E"); tied.Add(d.Wake()); paths.ShutRound(at, 0.9f); }
            foreach (var c in carts) c.All = carts;
            int n = 0; foreach (var (at, turn) in rails) for (int i = 0; i < (n < 2 ? 2 : 1); i++) { tied.Add(new Horse(transform, at + Quaternion.Euler(0, turn, 0) * new Vector3(-0.75f + i * 1.5f, 0, -1.35f), turn, 4 - tied.Count, true, false).Wake(High)); n++; }
        }

        /// <summary>For the pictures.</summary>
        public List<Transform> Women() { var all = new List<Transform>(); foreach (var w in GetComponentsInChildren<Walker>()) if (w.Who.Outfit.Dress > 0) all.Add(w.transform); return all; }
        public List<(Transform, int)> Carts() { var all = new List<(Transform, int)>(); foreach (var c in carts) all.Add((c.Team, all.Count)); return all; }

        /// <summary>Everybody keeps to the right, so two carts pass each other.</summary>
        const float Aside = 1.7f;
        void Tied() { foreach (var h in tied) h.Live(Time.deltaTime); herd?.Live(Time.deltaTime, Soil); }
        Herd herd; public Herd Herd => herd;
    }
}
