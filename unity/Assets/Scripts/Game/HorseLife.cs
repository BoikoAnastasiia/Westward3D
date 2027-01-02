using System;
using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>The life of a horse that is not in harness: it shifts from leg to leg, rests a hind foot, looks around, grazes, drinks, drives the flies away. Every hoof stands where it was put until its turn to step comes.</summary>
    public partial class Horse
    {
        public enum Mood { Stand, Doze, Alert, Graze, Drink, Hay }
        /// <summary>Front left, front right, hind left, hind right: the same order as the bones.</summary>
        static readonly float[] turns = { 0.25f, 0.75f, 0, 0.5f };
        const float Stride = 1.25f, NeckLong = 0.755f, HeadLong = 0.54f;
        class Hoof { public Vector3 At, From; public float T = 1, Lasts = 1, Lift, Tip; }
        readonly Hoof[] hoofs = new Hoof[4]; readonly Vector3[] hipRest = new Vector3[4], kneeRest = new Vector3[4], footRest = new Vector3[4];
        Transform root; Renderer seen; System.Random luck; float R(float a, float b) => a + (float)luck.NextDouble() * (b - a);
        /// <summary>The height of the ground, in the space of the parent. Nothing for a flat floor.</summary>
        Func<float, float, float> ground;
        public Vector3 At; public float Turn, Speed, Spin; public Mood Now = Mood.Stand; float clock;
        /// <summary>How high the food or the water lies under the nose, metres.</summary>
        public float Food = 0.05f;
        /// <summary>A horse at the rail cannot turn its head far and does not reach the ground.</summary>
        public bool Tied = true;
        float down, yaw, yawTo, yawSpeed, low, rest, side = 1, splay, nextLook, nextRest, nextFly, shake = -1, whip = -1, stamp = -1, paw = -1; int foot;
        public float Down => down; public bool Resting => easy > 0.95f; public string Busy => stamp > 0.3f ? "stamp" : paw > 0.4f ? "paw" : shake > 0.4f ? "shake" : null;
        /// <summary>For the checks: how far a standing hoof was from its place on the ground at the worst moment.</summary>
        public float Worst { get; private set; } public string Why { get; private set; } int looks, slips; public float Slips => 100f * slips / Mathf.Max(1, looks);

        void Born(Transform g, Beast skin)
        {
            root = g; seen = skin.Skin; luck = new System.Random((int)(own * 1000) + 7); At = g.localPosition; Turn = g.localEulerAngles.y;
            for (int i = 0; i < 4; i++) { string n = (i < 2 ? "F" : "B") + (i % 2 == 0 ? "L" : "R"); hipRest[i] = skin.Rest("Hip" + n); kneeRest[i] = skin.Rest("Knee" + n); footRest[i] = skin.Rest("Foot" + n); hoofs[i] = new Hoof(); }
            nextLook = R(0, 4); nextRest = R(0, 9); nextFly = R(2, 14); rest = R(0, 1) < 0.5f ? 1 : 0; side = R(0, 1) < 0.5f ? 1 : -1; foot = luck.Next(2);
        }

        /// <summary>From now on it lives by itself on this ground.</summary>
        public Horse Wake(Func<float, float, float> ground = null, bool tied = true) { this.ground = ground; Tied = tied; for (int i = 0; i < 4; i++) hoofs[i].At = Home(i, At, Turn); return this; }
        public Transform Root => root;
        float Level(Vector3 p) => ground == null ? At.y : ground(p.x, p.z);
        Vector3 Home(int i, Vector3 at, float turn) { var p = footRest[i]; p.y = 0; if (i < 2) p.z += splay * (i == foot ? 0.2f : -0.1f); p = at + Quaternion.Euler(0, turn, 0) * p; p.y = Level(p); return p; }

        /// <summary>How far before the middle of the horse its nose comes when it eats from this height.</summary>
        public static float Reach(float food) { float up = Mathf.Clamp((food + 0.528f - 1.18f) / NeckLong, -0.95f, 0.95f); return 0.5f + NeckLong * Mathf.Sqrt(1 - up * up) + 0.12f; }

        SkinnedMeshRenderer mane;
        /// <summary>When the neck goes down, the mane does not stay as it was: it swings round its roots and hangs to the earth again.</summary>
        void Falls(GameObject g, Beast skin, Vector3 from)
        {
            var mesh = g.GetComponent<MeshFilter>().sharedMesh; var old = g.GetComponent<MeshRenderer>(); var look = old.sharedMaterial; var shade = old.shadowCastingMode; var p = mesh.vertices; var n = mesh.normals;
            foreach (int step in new[] { 1, 2 })
            {
                var move = new Vector3[p.Length]; var turn = new Vector3[p.Length]; float a = step * 39 * Mathf.Deg2Rad;
                for (int i = 0; i < p.Length; i++)
                {
                    var q = p[i] + from; float top = skin.Top(q.z), len = Mathf.Max(0, top - q.y), z = q.z + len * Mathf.Sin(a), y = Mathf.Min(top, top - len * Mathf.Cos(a)); float s = q.x < 0 ? -1 : 1, was = skin.Side(q.y, q.z), now = len < 0.02f ? was : skin.Side(y, z);
                    float x = Mathf.Abs(q.x) + Mathf.Clamp01(len * 12) * (now > 0 && was > 0 ? now - was : 0.01f); move[i] = new Vector3(s * x, y, z) - q; turn[i] = Quaternion.AngleAxis(-a * Mathf.Rad2Deg, Vector3.right) * n[i] - n[i];
                }
                mesh.AddBlendShapeFrame("down", step * 50, move, turn, null);
            }
            UnityEngine.Object.DestroyImmediate(old); mane = g.AddComponent<SkinnedMeshRenderer>(); mane.sharedMesh = mesh; mane.sharedMaterial = look; mane.shadowCastingMode = shade; var box = mesh.bounds; box.Expand(0.5f); mane.localBounds = box;
        }

        void Steps(float dt)
        {
            bool off = false; for (int i = 0; i < 4; i++) { var d = Home(i, At, Turn) - hoofs[i].At; d.y = 0; off |= hoofs[i].T < 1 || d.magnitude > 0.07f; }
            float rate = Mathf.Max(Mathf.Abs(Speed) / Stride, off ? Mathf.Lerp(0.5f, 0.75f, Mathf.Abs(Spin) / 40) : 0), was = clock; if (rate <= 0) return; clock += rate * dt;
            var ahead = Quaternion.Euler(0, Turn, 0) * Vector3.forward * Speed;
            for (int i = 0; i < 4; i++)
            {
                var h = hoofs[i]; float stance = 0.66f / rate;
                var gone = Home(i, At, Turn) - h.At; gone.y = 0; bool left = gone.magnitude > 0.46f; // it was forgotten: step at once
                if (h.T >= 1 && (left || Mathf.Floor(clock - turns[i]) > Mathf.Floor(was - turns[i])))
                {
                    if (Speed > 0.05f || Mathf.Abs(Spin) > 4 || gone.magnitude > 0.05f) { h.T = 0; h.From = h.At; h.Lasts = 0.34f / rate; h.Lift = Mathf.Lerp(0.06f, 0.11f, Speed); }
                }
                if (h.T >= 1) continue; h.Lasts = Mathf.Min(h.Lasts, 0.34f / rate);
                h.T = Mathf.Min(1, h.T + dt / h.Lasts); float later = (1 - h.T) * h.Lasts + stance * 0.5f; if (Speed < 0.05f) later = (1 - h.T) * h.Lasts;
                var to = Home(i, At + ahead * later, Turn + Spin * later); float u = h.T, s = u * u * (3 - 2 * u); h.At = Vector3.Lerp(h.From, to, s); h.At.y = Mathf.Lerp(h.From.y, to.y, s) + h.Lift * Mathf.Sin(Mathf.PI * u);
            }
        }

        /// <summary>The leg bends so that its foot comes to this place on the body. The knee of a front leg goes forward, the hock of a hind one back.</summary>
        void Leg(int i, Vector3 to, float tip)
        {
            Vector3 d = to - hipRest[i], a = kneeRest[i] - hipRest[i], b = footRest[i] - kneeRest[i]; float drop = -Mathf.Sqrt(d.x * d.x + d.y * d.y), l1 = a.magnitude, l2 = b.magnitude, far = Mathf.Clamp(Mathf.Sqrt(drop * drop + d.z * d.z), 0.35f, l1 + l2 - 0.0005f);
            float line = Mathf.Atan2(-d.z, -drop), b1 = Mathf.Acos(Mathf.Clamp((l1 * l1 + far * far - l2 * l2) / (2 * l1 * far), -1, 1)), b2 = Mathf.Acos(Mathf.Clamp((l2 * l2 + far * far - l1 * l1) / (2 * l2 * far), -1, 1)), way = i < 2 ? -1 : 1;
            float upper = (line + way * b1 - Mathf.Atan2(-a.z, -a.y)) * Mathf.Rad2Deg, lower = (line - way * b2 - Mathf.Atan2(-b.z, -b.y)) * Mathf.Rad2Deg;
            hips[i].localRotation = Quaternion.AngleAxis(Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg, Vector3.forward) * Quaternion.Euler(upper, 0, 0); knees[i].localRotation = Quaternion.Euler(lower - upper, 0, 0); feet[i].localRotation = Quaternion.Euler(tip - lower, 0, 0);
        }

        static float Ease(float u) { u = Mathf.Clamp01(u); return u * u * (3 - 2 * u); }

        /// <summary>One moment of its life. The one who leads it sets the place, the speed and the mood before.</summary>
        public void Live(float dt)
        {
            dt = Mathf.Min(dt, 0.1f); if (dt <= 0) return; bool moves = Speed > 0.02f || Mathf.Abs(Spin) > 2, eats = Now is Mood.Graze or Mood.Drink or Mood.Hay; Steps(dt);

            // What comes to its mind.
            if ((nextLook -= dt) < 0) { nextLook = R(2, 7); float most = Tied ? 32 : 58; yawTo = eats ? R(-9, 9) : moves ? R(-8, 8) : R(0, 1) < 0.35f ? 0 : R(-most, most); if (Tied) { float q = R(0, 1); Now = q < 0.3f ? Mood.Doze : q < 0.55f ? Mood.Alert : Mood.Stand; if (Now == Mood.Doze) { nextLook = R(8, 18); yawTo *= 0.3f; } } }
            if ((nextRest -= dt) < 0) { if (rest > 0.5f && R(0, 1) < 0.75f) side = -side; else rest = rest > 0.5f ? 0 : 1; nextRest = R(9, 22); nextSwap = 0.9f; }
            if ((nextFly -= dt) < 0)
            {
                nextFly = R(5, 13); float q = R(0, 1); if (q < 0.5f || moves) whip = 0; else if (q < 0.72f && down < 0.1f) { shake = 0; whip = 0; } else if (q < 0.9f || Tied) { stamp = 0; foot = luck.Next(2); } else if (down < 0.1f) { paw = 0; foot = luck.Next(2); }
            }
            nextSwap = Mathf.Max(0, nextSwap - dt); float Run(ref float t, float lasts) { if (t < 0) return 0; t += dt / lasts; if (t >= 1) { t = -1; return 0; } return t; }
            float sh = Run(ref shake, 1.15f), wh = Run(ref whip, 2.2f), st = Run(ref stamp, 0.75f), pw = Run(ref paw, 2.7f);

            down = Mathf.MoveTowards(down, eats && !moves ? 1 : Now == Mood.Graze && Speed < 0.35f && Mathf.Abs(Spin) < 15 ? 1 : 0, dt / 1.9f); splay = Mathf.MoveTowards(splay, down > 0.5f && Food < 0.3f ? 1 : 0, dt / 0.8f);
            low = Mathf.Lerp(low, Now == Mood.Doze ? 34 : Now == Mood.Alert ? 2 : moves ? 17 : 14, 1 - Mathf.Exp(-1.6f * dt)); yaw = Mathf.SmoothDamp(yaw, yawTo, ref yawSpeed, eats ? 0.9f : 0.45f, 200, dt);
            easy = Mathf.MoveTowards(easy, !moves && nextSwap <= 0 && stamp < 0 && paw < 0 ? rest : 0, dt / 0.8f); lean1 = Mathf.MoveTowards(lean1, side, dt * 2.2f);
            root.localPosition = new Vector3(At.x, At.y, At.z); root.localRotation = Quaternion.Euler(0, Turn, 0); if (!seen.isVisible) return;

            // The body hangs between the four feet.
            float front = (hoofs[0].At.y + hoofs[1].At.y) / 2, back = (hoofs[2].At.y + hoofs[3].At.y) / 2; if (moves || hoofs[0].T < 1 || hoofs[1].T < 1 || hoofs[2].T < 1 || hoofs[3].T < 1) { front = Mathf.Min(hoofs[0].At.y, hoofs[1].At.y); back = Mathf.Min(hoofs[2].At.y, hoofs[3].At.y); }
            float d1 = Ease(down), time = Time.time + own * 5, relaxed = Ease(easy), sway = Mathf.Sin(clock * 4 * Mathf.PI) * Mathf.Clamp01(Speed / 0.7f);
            level = level < -90 ? (front + back) / 2 : Mathf.Lerp(level, (front + back) / 2, 1 - Mathf.Exp(-9 * dt)); tilt = Mathf.Lerp(tilt, Mathf.Atan2(back - front, 1.05f) * Mathf.Rad2Deg, 1 - Mathf.Exp(-7 * dt));
            float pitch = tilt + splay * d1 * 3.5f, roll = -lean1 * relaxed * 2.6f + Mathf.Sin(clock * 2 * Mathf.PI) * 1.3f * Mathf.Clamp01(Speed) + Mathf.Sin(time * 0.43f) * 0.3f, high = level - At.y - 0.022f - Mathf.Clamp01(Speed) * 0.025f - splay * d1 * 0.02f + sway * 0.011f + Mathf.Sin(time * 1.5f) * 0.0025f;
            var hold = new Vector3(0, 1.05f, -0.1f); var bend = Quaternion.Euler(pitch, 0, roll); body.localRotation = bend; body.localPosition = hold - bend * hold + new Vector3(-lean1 * relaxed * 0.025f + Mathf.Sin(time * 0.31f) * 0.006f, high, 0);

            for (int i = 0; i < 4; i++)
            {
                var h = hoofs[i]; float tip = h.T < 1 ? 42 * Mathf.Sin(Mathf.PI * Mathf.Min(1, h.T * 1.25f)) * Mathf.Clamp01(h.Lift * 11) : 0; var p = root.InverseTransformPoint(root.parent.TransformPoint(h.At)); p.y += footRest[i].y;
                float behind = footRest[i].z - p.z; if (h.T >= 1 && behind > 0.16f) { float up = Mathf.Clamp01((behind - 0.16f) / 0.3f); tip += up * 26; p.y += up * 0.035f; p.z += up * 0.02f; }
                if (i >= 2 && (i == 3 ? 1 : -1) * lean1 > 0) { float k = relaxed * Mathf.Abs(lean1); p += new Vector3(0, 0.03f, 0.1f) * k; tip += 33 * k; }
                if (i == foot && st > 0) { float k = st < 0.55f ? Ease(st / 0.4f) : 1 - Mathf.Clamp01((st - 0.55f) / 0.14f); p += new Vector3(0, 0.24f, 0.05f) * k; tip += 55 * k; }
                if (i == foot && pw > 0) { float u = Mathf.Repeat(pw * 3, 1), k = Mathf.Min(1, Mathf.Min(pw, 1 - pw) * 9), z = u < 0.45f ? Mathf.Lerp(-0.12f, 0.27f, Ease(u / 0.45f)) : Mathf.Lerp(0.27f, -0.12f, (u - 0.45f) / 0.55f), y = u < 0.45f ? 0.2f * Mathf.Sin(Mathf.PI * u / 0.45f) + 0.03f : 0.03f; p += new Vector3(0, y, z) * k; tip += (u < 0.45f ? 50 : 24) * k; }
                Leg(i, Quaternion.Inverse(bend) * (p - body.localPosition), tip - pitch); if (h.T >= 1) { var miss = root.InverseTransformPoint(feet[i].position) - p; looks++; if (miss.magnitude > 0.03f) slips++; if (miss.magnitude > Worst) { Worst = miss.magnitude; Why = $"leg {i} miss {miss:F2} at {p:F2} speed {Speed:0.00} spin {Spin:0} down {down:0.0} splay {splay:0.0} level {level - At.y:0.00} tilt {tilt:0} {Now}"; } }
            }

            // The neck carries the head to the food, the head hangs almost straight down.
            float tug = d1 * (Mathf.Max(0, Mathf.Sin(time * 2.1f) - 0.75f) * 4), chew = Mathf.Sin(time * 8.5f), noseZ = Reach(Food); var under = At + Quaternion.Euler(0, Turn, 0) * Vector3.forward * noseZ; float food = Food + Level(under) - At.y + tug * 0.035f;
            var joint = body.localPosition + bend * new Vector3(0, 1.26f, 0.5f); float upTo = Mathf.Asin(Mathf.Clamp((food + 0.528f - joint.y) / NeckLong, -0.97f, 0.97f)) * Mathf.Rad2Deg, idle = low + Mathf.Sin(time * 0.7f) * 1.6f + sway * 3.2f, neck1 = Mathf.Lerp(idle, 58 - upTo, d1), head1 = Mathf.Lerp(idle * 0.55f + (Now == Mood.Alert ? -5 : 0) + chew * 0.35f, 37.5f + chew * 1.3f + tug * -7, d1);
            float env = Mathf.Sin(Mathf.PI * sh), fast = Mathf.Sin(sh * 1.15f * 34) * env; neck.localRotation = Quaternion.Euler(neck1 - pitch + env * 9, yaw * 0.55f, fast * 9 - roll); head.localRotation = Quaternion.Euler(head1 - neck1 + env * 6, 0, fast * 19 + yaw * 0.12f) * Quaternion.Euler(0, yaw * 0.4f, 0);
            mane.SetBlendShapeWeight(0, Mathf.Clamp01((neck1 - 22) / 78) * 100); float beat = Mathf.Sin(Mathf.PI * wh); tail.localRotation = Quaternion.Euler(-5 - Speed * 7 - beat * 13 - pitch * 0.5f, 0, Mathf.Sin(time * 1.1f) * 5 + Mathf.Sin(wh * 2.2f * 8.2f) * 52 * beat - roll);
        }
        float nextSwap, easy, lean1 = 1, level = -99, tilt;
    }

    /// <summary>The horses in the paddock. They walk from the hay to the water, to the tufts of grass under the fence, or only to another place. One walks at a time, the others wait.</summary>
    public class Herd
    {
        class One { public Horse Horse; public float Wait, Creep; public Vector3 Goal; public float Face; public bool Walks, Arrived; public Horse.Mood Then; public float Food, Stay; }
        readonly List<One> all = new List<One>(); readonly Vector3 mid, hay, trough; readonly float wide, deep; readonly List<Vector3> tufts; readonly System.Random rnd = new System.Random(77); One walks;
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        /// <summary>For the checks.</summary>
        public int Trips { get; private set; }
        public readonly Dictionary<string, int> Did = new Dictionary<string, int>();
        public float Nearest { get; private set; } = 99;
        public List<Horse> Horses => all.ConvertAll(a => a.Horse);

        public Herd(Vector3 mid, float wide, float deep, Vector3 hay, Vector3 trough, List<Vector3> tufts) { this.mid = mid; this.wide = wide; this.deep = deep; this.hay = hay; this.trough = trough; this.tufts = tufts; }
        public void Add(Horse h) => all.Add(new One { Horse = h, Wait = all.Count * 5 + 1 });

        static float Gap(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            float To(Vector3 p, Vector3 q, Vector3 r) { var l = r - q; return (p - q - l * Mathf.Clamp01(Vector3.Dot(p - q, l) / Mathf.Max(1e-5f, l.sqrMagnitude))).magnitude; }
            float Side(Vector3 p, Vector3 q, Vector3 r) => (q.x - p.x) * (r.z - p.z) - (q.z - p.z) * (r.x - p.x); if (Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0) return 0;
            return Mathf.Min(Mathf.Min(To(a, c, d), To(b, c, d)), Mathf.Min(To(c, a, b), To(d, a, b)));
        }
        static (Vector3, Vector3) Body(Vector3 at, float turn) { var f = Quaternion.Euler(0, turn, 0) * Vector3.forward; at.y = 0; return (at - f * 0.8f, at + f * 1.1f); }
        float Between(One a, Vector3 at, float turn) { var (p, q) = Body(at, turn); float best = 99; foreach (var o in all) if (o != a) { var (r, s) = Body(o.Horse.At, o.Horse.Turn); best = Mathf.Min(best, Gap(p, q, r, s)); } return best; }
        bool Clear(One a, Vector3 at, float turn)
        {
            var f = Quaternion.Euler(0, turn, 0) * Vector3.forward; foreach (float z in new[] { 1.3f, -1 }) { var p = at + f * z - mid; if (Mathf.Abs(p.x) > wide / 2 - 0.5f || Mathf.Abs(p.z) > deep / 2 - 0.3f) return false; }
            Vector3 b = at - f * 0.75f, c = at + f * 0.6f, h = hay, t = trough; b.y = c.y = h.y = t.y = 0; if (Gap(b, c, h, h + Vector3.right * 0.01f) < 0.6f || Gap(b, c, t - Vector3.right * 0.95f, t + Vector3.right * 0.95f) < 0.62f) return false;
            return Between(a, at, turn) > 0.84f;
        }

        /// <summary>One step of the way: it turns to the goal, goes there and then turns as it wants to stand. True when it stands.</summary>
        static bool Way(ref Vector3 at, ref float turn, ref float speed, ref float spin, ref bool arrived, Vector3 goal, float face, float dt)
        {
            var d = goal - at; d.y = 0; float far = d.magnitude; if (far < 0.1f) arrived = true; float err = Mathf.DeltaAngle(turn, arrived ? face : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            float want = arrived ? 0 : Mathf.Abs(err) > 40 ? 0.12f : 0.85f * Mathf.Clamp(far / 0.7f, 0.25f, 1) * Mathf.Lerp(1, 0.4f, Mathf.Abs(err) / 40), round = Mathf.Clamp(err * 2, -38, 38); speed = Mathf.MoveTowards(speed, want, dt * 0.8f); spin = Mathf.MoveTowards(spin, round, dt * 90);
            turn += spin * dt; at += Quaternion.Euler(0, turn, 0) * Vector3.forward * (speed * dt); return arrived && Mathf.Abs(err) < 2 && speed < 0.03f;
        }
        bool Reaches(One a, Vector3 goal, float face)
        {
            if (!Clear(a, goal, face)) return false; var at = a.Horse.At; float turn = a.Horse.Turn, speed = 0, spin = 0; bool arrived = false;
            for (int i = 0; i < 400; i++) { if (Way(ref at, ref turn, ref speed, ref spin, ref arrived, goal, face, 0.06f)) return true; if (!Clear(a, at, turn)) return false; } return false;
        }

        void Choose(One a)
        {
            for (int i = 0; i < 5; i++)
            {
                float q = R(0, 1); Vector3 goal; float face; a.Food = 0.05f;
                if (q < 0.25f) { face = R(0, 360); a.Food = 0.3f; goal = hay - Quaternion.Euler(0, face, 0) * Vector3.forward * (Horse.Reach(a.Food) + 0.12f); a.Then = Horse.Mood.Hay; a.Stay = R(18, 34); }
                else if (q < 0.42f) { face = trough.z > mid.z ? R(-10, 10) : 180 + R(-10, 10); a.Food = 0.5f; goal = trough + Vector3.right * R(-0.6f, 0.6f) - Quaternion.Euler(0, face, 0) * Vector3.forward * Horse.Reach(a.Food); a.Then = Horse.Mood.Drink; a.Stay = R(8, 15); }
                else if (q < 0.75f) { face = R(0, 360); var t = tufts[rnd.Next(tufts.Count)]; goal = t - Quaternion.Euler(0, face, 0) * Vector3.forward * Horse.Reach(0.05f); a.Then = Horse.Mood.Graze; a.Stay = R(14, 30); }
                else { face = R(0, 360); goal = mid + new Vector3(R(-0.5f, 0.5f) * (wide - 2), 0, R(-0.5f, 0.5f) * (deep - 2)); a.Then = R(0, 1) < 0.4f ? Horse.Mood.Alert : Horse.Mood.Stand; a.Stay = R(8, 20); }
                var go = goal - a.Horse.At; go.y = 0; if (go.magnitude < 0.6f || !Reaches(a, goal, face)) continue;
                a.Goal = goal; a.Face = face; a.Walks = true; a.Arrived = false; a.Horse.Now = Horse.Mood.Stand; walks = a; Trips++; return;
            }
            a.Wait = R(0.5f, 1.5f); // no free way now
        }

        public void Live(float dt, Func<float, float, float> ground)
        {
            dt = Mathf.Min(dt, 0.1f); if (dt <= 0) return;
            foreach (var a in all)
            {
                var h = a.Horse;
                if (a.Walks) { if (h.Down > 0.25f) { h.Live(dt); continue; } if (Way(ref h.At, ref h.Turn, ref h.Speed, ref h.Spin, ref a.Arrived, a.Goal, a.Face, dt)) { a.Walks = false; walks = null; h.Speed = h.Spin = 0; h.Now = a.Then; h.Food = a.Food; a.Wait = a.Stay; a.Creep = R(5, 9); Did[a.Then.ToString()] = (Did.TryGetValue(a.Then.ToString(), out int n) ? n : 0) + 1; } }
                else
                {
                    // With the nose in the grass it goes on a little now and then.
                    if (h.Now == Horse.Mood.Graze && (a.Creep -= dt) < 0) { var to = h.At + Quaternion.Euler(0, h.Turn, 0) * Vector3.forward * (0.2f * dt); if (a.Creep > -1.6f && walks == null && Clear(a, to, h.Turn)) { h.At = to; h.Speed = 0.2f; } else { h.Speed = 0; a.Creep = R(4, 9); } } else h.Speed = 0;
                    if ((a.Wait -= dt) < 0 && walks == null) { h.Speed = 0; Choose(a); }
                }
                h.At.y = ground(h.At.x, h.At.z); h.Live(dt); Nearest = Mathf.Min(Nearest, Between(a, h.At, h.Turn));
            }
        }
    }
}
