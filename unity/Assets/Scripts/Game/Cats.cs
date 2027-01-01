using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>Cats of the town: they stroll on the ground and on the roofs, sit and wash, and when two of them meet they arch their backs, hiss and fight, then one runs away.</summary>
    public class Cats : MonoBehaviour
    {
        enum Mood { Sit, Walk, Run, Leap, Hiss, Fight }

        class Cat
        {
            public Vector3 At, From, To; public float Yaw, Step, Wait, Arch, Seat, Swat, Hop, Pace, Time, Calm, Look, Seed; public Mood Mood; public Roof Roof; public Roof Goal; public Cat Foe; public List<Vector3> Ledge; public bool Loses;
            public readonly Queue<Vector3> Way = new Queue<Vector3>(); public Transform T; public Transform[] Bones;
        }

        const float Size = 1.45f;
        readonly List<Cat> cats = new List<Cat>(); List<Roof> roofs; Paths paths; Wings birds; System.Random rnd;
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        /// <summary>For the checks: how many fights there were and how many cats are on the roofs.</summary>
        public int Fights { get; private set; }
        public int OnRoofs { get { int n = 0; foreach (var c in cats) if (c.Roof != null) n++; return n; } }
        /// <summary>For the checks: a cat on the ground stands inside a stone, a box or a wall.</summary>
        public bool Inside(out Vector3 at) { foreach (var c in cats) if (c.Roof == null && c.Mood != Mood.Leap && !paths.Free(c.At)) { at = c.At; return true; } at = default; return false; }
        public Vector3 Spot(int i) => cats[i % cats.Count].At;
        public bool Arched(out Vector3 at) { foreach (var c in cats) if (c.Arch > 0.9f) { at = (c.At + c.Foe.At) / 2; return true; } at = default; return false; }
        /// <summary>Brings two cats together, for the checks.</summary>
        public void Meet() { var a = cats[0]; var b = cats[1]; foreach (var c in new[] { a, b }) { c.Roof = null; c.Mood = Mood.Sit; c.Calm = 0; c.Wait = 3; c.Way.Clear(); } a.At = Free(new Vector3(14, 0, -7), 2); b.At = a.At + new Vector3(0.9f, 0, 0.2f); }

        public static Cats Make(Transform on, List<Roof> roofs, Paths paths, Wings birds, int seed)
        {
            var g = Shapes.Group("Кошки", on, Vector3.zero).gameObject.AddComponent<Cats>(); g.roofs = roofs.FindAll(r => r.Spots.Count > 60); g.paths = paths; g.birds = birds; g.rnd = new System.Random(seed); g.Fill(); return g;
        }

        void Fill()
        {
            for (int i = 0; i < 8; i++)
            {
                var g = Shapes.Group("Кошка " + i, transform, Vector3.zero); g.localScale = Vector3.one * Size; var beast = new Beast(g, "cat", Kind.Fur, i); beast.Fluffy(0.0105f, 8, 11, b => b == "Head" ? 0.5f : b.StartsWith("Paw") || b.StartsWith("Foot") ? 0.3f : b.StartsWith("Fore") || b.StartsWith("Shin") ? 0.55f : b.StartsWith("Tail") ? 1.35f : b == "Neck" || b == "Chest" ? 1.25f : 1);
                // Whiskers.
                var hair = new Sculpt(Kind.Plain, 400 + i); var nose = beast.Nose - beast.Rest("Head"); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 4; k++) { var a = nose + new Vector3(s * 0.011f, -0.004f - k % 2 * 0.004f, -0.006f - k * 0.0015f); var b = a + new Vector3(s * 0.05f, 0.012f - k * 0.009f, 0.004f - k * 0.008f); hair.Box(Matrix4x4.TRS((a + b) / 2, Quaternion.LookRotation(b - a), Vector3.one), new Vector3(0.0007f, 0.0007f, (b - a).magnitude), "#EFEAE0", 0, 0); } hair.Put("Усы", beast.Bone("Head"));
               
                if (rest == null) { rest = new Vector3[Names.Length]; for (int k = 0; k < rest.Length; k++) rest[k] = beast.Rest(Names[k]); }
                var cat = new Cat { T = g, Bones = System.Array.ConvertAll(Names, beast.Bone), Wait = R(1, 7), Yaw = R(0, 360), Seed = R(0, 50), Seat = 1, Calm = R(8, 20) }; cats.Add(cat);
                if (i >= 5 && Porch(i - 5, cat)) continue;
                if (i % 2 == 1 && roofs.Count > 0) { cat.Roof = roofs[rnd.Next(roofs.Count)]; cat.At = Gentle(cat.Roof, null); } else cat.At = Free(new Vector3(R(-28, 30), 0, R(-18, 6)), 4);
            }
        }

        /// <summary>Three cats live on the porches of the main street and by the market, where everybody sees them, and never come down. Only low porches: a false front would hide a cat on the roof.</summary>
        bool Porch(int which, Cat c)
        {
            var near = roofs.FindAll(r => r.Middle.z > 5 && r.Middle.z < 19 && Mathf.Abs(r.Middle.x) < 42); near.Sort((a, b) => a.Middle.x.CompareTo(b.Middle.x)); var good = new List<(Roof, List<Vector3>)>();
            foreach (var r in near) { float front = 99; foreach (var p in r.Spots) front = Mathf.Min(front, p.z); var ledge = r.Spots.FindAll(p => p.z < front + 1.7f && p.z > front + 0.25f && p.y < 3.45f && r.Rough(p) < 0.25f); if (ledge.Count > 25) good.Add((r, ledge)); }
            if (good.Count == 0) return false; var (roof, where) = good[Mathf.Min(good.Count - 1, which * good.Count / 3 + good.Count / 6)]; c.Roof = roof; c.Ledge = where; c.At = where[rnd.Next(where.Count)]; c.Yaw = 180 + R(-40, 40); return true;
        }

        static readonly string[] Names = { "Hips", "Mid", "Chest", "Neck", "Head", "Tail0", "Tail1", "Tail2", "Tail3", "Tail4", "Tail5", "ArmL", "ForeL", "PawL", "ArmR", "ForeR", "PawR", "LegL", "ShinL", "FootL", "LegR", "ShinR", "FootR" };
        static Vector3[] rest;

        Vector3 Free(Vector3 near, float wide) { for (int i = 0; i < 40; i++) { var p = near + new Vector3(R(-wide, wide), 0, R(-wide, wide)) * (i / 20f); p.y = paths.Ground(p.x, p.z); if (paths.Free(p)) return p; } return near; }
        /// <summary>A spot on the roof where one can sit; with a start, one that can be reached on foot.</summary>
        Vector3 Gentle(Roof r, Vector3? from)
        {
            for (int i = 0; i < 50; i++) { var p = r.Spots[rnd.Next(r.Spots.Count)]; if (r.Rough(p) < 0.33f && (from == null || (p - from.Value).sqrMagnitude > 1 && r.Walks(from.Value, p))) return p; }
            return from ?? r.Spots[rnd.Next(r.Spots.Count)];
        }

        void Go(Cat c, Vector3 to, bool runs) { c.Way.Clear(); foreach (var p in paths.Find(c.At, to, 0, 0.3f)) c.Way.Enqueue(p); c.Mood = runs ? Mood.Run : Mood.Walk; c.Wait = R(3, 11); }
        void Leap(Cat c, Vector3 to, Roof on) { c.From = c.At; c.To = to; c.Goal = on; c.Time = 0; c.Mood = Mood.Leap; c.Pace = Mathf.Clamp((to - c.At).magnitude / 6, 0.45f, 0.95f); }

        /// <summary>What to do next: wander here, climb a roof, come down, or go to see another cat.</summary>
        void Next(Cat c)
        {
            float what = R(0, 1);
            if (c.Ledge != null) { var to = c.Ledge[rnd.Next(c.Ledge.Count)]; if (c.Roof.Walks(c.At, to)) { c.Way.Clear(); c.Way.Enqueue(to); c.Mood = Mood.Walk; } c.Wait = R(5, 16); return; }
            if (c.Roof != null)
            {
                if (what < 0.62f) { var to = Gentle(c.Roof, c.At); if (to != c.At) { c.Way.Clear(); c.Way.Enqueue(to); c.Mood = Mood.Walk; c.Wait = R(4, 14); } else c.Wait = R(2, 5); return; }
                var out1 = c.At - c.Roof.Middle; out1.y = 0; out1 = out1.sqrMagnitude < 0.01f ? Vector3.back : out1.normalized;
                for (float far = 0.5f; far < 9; far += 0.5f) { var p = c.At + out1 * far; p.y = paths.Ground(p.x, p.z); if (paths.Free(p) && !c.Roof.High(p.x, p.z, out _)) { if (far > 3.5f) break; Leap(c, p, null); return; } }
                c.Wait = R(1, 3); return;
            }
            if (what < 0.35f) { var other = cats[rnd.Next(cats.Count)]; if (other != c && other.Roof == null && other.Mood != Mood.Leap) { Go(c, other.At, false); return; } }
            if (what < 0.75f && roofs.Count > 0)
            {
                // To the nearest edge of a roof, then up in one leap.
                var roof = roofs[rnd.Next(roofs.Count)]; Vector3 best = default, foot = default; float least = 1e9f;
                for (int i = 0; i < 60; i++)
                {
                    var p = roof.Spots[rnd.Next(roof.Spots.Count)]; if (p.y > roof.Peak * 0.8f || roof.Rough(p) > 2.9f && p.y > 4.5f) continue; var away = p - roof.Middle; away.y = 0; away.Normalize();
                    for (float far = 0.5f; far <= 2; far += 0.5f) { var q = p + away * far; q.y = paths.Ground(q.x, q.z); if (!paths.Free(q) || roof.High(q.x, q.z, out _)) continue; float bad = p.y + far; if (bad < least) { least = bad; best = p; foot = q; } break; }
                }
                if (least < 7) { Go(c, foot, false); c.Goal = roof; c.To = best; c.Wait = 0; return; }
            }
            Go(c, Free(c.At + new Vector3(R(-15, 15), 0, R(-9, 9)), 4), false); c.Goal = null;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f), now = Time.time;
            for (int i = 0; i < cats.Count; i++)
            {
                var c = cats[i]; c.Calm -= dt; float arch = 0, seat = 0, swat = 0, hop = 0, want = c.Yaw;
                switch (c.Mood)
                {
                    case Mood.Sit: seat = 1; if ((c.Wait -= dt) < 0) Next(c); break;
                    case Mood.Walk: case Mood.Run:
                        if (c.Way.Count == 0) { if (c.Roof == null && c.Goal != null && c.Mood == Mood.Walk) Leap(c, c.To, c.Goal); else { c.Mood = Mood.Sit; c.Goal = null; c.Wait = Mathf.Max(c.Wait, 2); } break; }
                        var to = c.Way.Peek() - c.At; to.y = 0; float pace = c.Mood == Mood.Run ? 4.6f : c.Roof != null ? 0.75f : 0.95f, left = to.magnitude; if (left < pace * dt + 0.03f) { c.Way.Dequeue(); break; }
                        var step1 = to / left * pace * dt; if (c.Roof == null && paths.Free(c.At) && !paths.Free(c.At + step1)) { var ax = new Vector3(step1.x, 0, 0); var az = new Vector3(0, 0, step1.z); if (Mathf.Abs(step1.x) > 0.002f && paths.Free(c.At + ax)) step1 = ax; else if (Mathf.Abs(step1.z) > 0.002f && paths.Free(c.At + az)) step1 = az; else { c.Way.Clear(); break; } } // along a stone, not through it
                        c.At += step1; if (c.Roof != null) { if (c.Roof.High(c.At.x, c.At.z, out float y)) c.At.y = Mathf.MoveTowards(c.At.y, y, 1.6f * dt); } else c.At.y = paths.Ground(c.At.x, c.At.z);
                        want = Quaternion.LookRotation(to).eulerAngles.y; c.Step += dt * pace * (c.Mood == Mood.Run ? 5 : 9); if (c.Mood == Mood.Run) hop = Mathf.Abs(Mathf.Sin(c.Step)) * 0.05f;
                        if (c.Roof != null) birds.Scare(c.At, 1.7f); break;
                    case Mood.Leap:
                        c.Time += dt / c.Pace; var flat = c.To - c.From; flat.y = 0; if (flat.sqrMagnitude > 0.01f) want = Quaternion.LookRotation(flat).eulerAngles.y; float k = Mathf.Clamp01(c.Time);
                        c.At = Vector3.Lerp(c.From, c.To, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * (c.To.y > c.From.y ? 0.9f : 0.5f)); c.Step = 0.9f; if (k >= 1) { c.At = c.To; c.Roof = c.Goal; c.Goal = null; c.Mood = Mood.Sit; c.Wait = R(1, 5); birds.Scare(c.At, 2); } break;
                    case Mood.Hiss: case Mood.Fight:
                        var foe = c.Foe.At - c.At; foe.y = 0; if (foe.sqrMagnitude > 0.001f) want = Quaternion.LookRotation(foe).eulerAngles.y + (c.Mood == Mood.Hiss ? (c.Loses ? 32 : -32) : 0);
                        arch = c.Mood == Mood.Hiss ? 1 : 0.35f; float gap = c.Mood == Mood.Hiss ? 0.95f : 0.62f; var hop1 = foe.normalized * (foe.magnitude > gap ? 0.5f * dt : foe.magnitude < gap - 0.08f ? -0.4f * dt : 0); if (paths.Free(c.At + hop1)) c.At += hop1;
                        if (c.Mood == Mood.Fight) { swat = Mathf.Max(0, Mathf.Sin(now * 15 + (c.Loses ? 2.2f : 0))); hop = Mathf.Max(0, Mathf.Sin(now * 9 + (c.Loses ? 1.5f : 0))) * 0.11f; want += Mathf.Sin(now * 11 + c.Seed) * 16; }
                        if (c.Loses && (c.Time -= dt) < 0) Turn(c); break;
                }
                // Two cats came near: a quarrel.
                if (c.Calm < 0 && c.Mood <= Mood.Run) foreach (var o in cats) if (o != c && o.Calm < 0 && o.Mood <= Mood.Run && (o.At - c.At).sqrMagnitude < 2.2f) { Quarrel(c, o); break; }
                c.Arch = Mathf.MoveTowards(c.Arch, arch, 4 * dt); c.Seat = Mathf.MoveTowards(c.Seat, seat, 2.6f * dt); c.Swat = Mathf.Lerp(c.Swat, swat, 20 * dt); c.Hop = hop; c.Yaw = Mathf.LerpAngle(c.Yaw, want, 9 * dt);
                if (c.Mood == Mood.Sit) c.Look = Mathf.LerpAngle(c.Look, (Mathf.PerlinNoise(Mathf.Floor(now * 0.5f + c.Seed) * 3.3f, c.Seed) - 0.5f) * 130, 4 * dt); else c.Look = Mathf.LerpAngle(c.Look, 0, 6 * dt);
                c.T.localPosition = c.At + Vector3.up * c.Hop; c.T.localRotation = Quaternion.Euler(0, c.Yaw, 0); Pose(c, now);
            }
        }

        void Quarrel(Cat a, Cat b) { Fights++; a.Foe = b; b.Foe = a; a.Loses = R(0, 1) < 0.5f; b.Loses = !a.Loses; foreach (var c in new[] { a, b }) { c.Mood = Mood.Hiss; c.Time = R(2.2f, 3.2f); c.Way.Clear(); c.Goal = null; } }

        /// <summary>The one who loses counts the time for both: hissing, then paws, then he runs and the other one sits down proudly.</summary>
        void Turn(Cat c)
        {
            var won = c.Foe; if (c.Mood == Mood.Hiss) { c.Mood = won.Mood = Mood.Fight; c.Time = R(1.4f, 2.2f); return; }
            c.Calm = R(18, 32); won.Calm = R(18, 32); won.Mood = Mood.Sit; won.Wait = R(4, 8);
            if (c.Roof != null) { c.Mood = Mood.Sit; c.Wait = 0; var to = Gentle(c.Roof, c.At); if (to != c.At) { c.Way.Enqueue(to); c.Mood = Mood.Run; c.Wait = 3; } return; }
            var away = c.At - won.At; away.y = 0; Go(c, Free(c.At + away.normalized * 11, 4), true);
        }

        /// <summary>Sets the bones: the legs step, the tail curls, the back goes up in an arch or the hind part sits down.</summary>
        void Pose(Cat c, float now)
        {
            bool runs = c.Mood == Mood.Run || c.Mood == Mood.Leap, moves = runs || c.Mood == Mood.Walk; float seat = Mathf.SmoothStep(0, 1, c.Seat), arch = Mathf.SmoothStep(0, 1, c.Arch), tall = 1 + 0.14f * arch;
            // The line of the back: every bone of it goes to its place, then turns along the line.
            Vector3 Back(Vector3 v)
            {
                float u = Mathf.Clamp(v.z, -0.18f, 0.2f) / 0.2f, hind = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.13f, -0.12f, v.z)); v.y = v.y * tall + arch * 0.1f * (1 - u * u); v.z *= 1 - 0.16f * arch;
                v.y += seat * (0.022f - 0.187f * hind); v.z += seat * 0.055f * hind; if (runs) v.y += Mathf.Sin(c.Step + v.z * 6) * 0.012f; return v;
            }
            float Slope(Vector3 v) { Vector3 a = Back(new Vector3(0, 0.24f, v.z - 0.05f)), b = Back(new Vector3(0, 0.24f, v.z + 0.05f)); return -Mathf.Atan2(b.y - a.y, b.z - a.z) * Mathf.Rad2Deg; }
            void Set(int i, Vector3 at, Quaternion turn, float wide = 1, float high = 1) { var t = c.Bones[i]; t.localPosition = at; t.localRotation = turn; t.localScale = new Vector3(wide, high, 1); }
            float fat = 1 + 0.22f * arch; for (int i = 0; i < 3; i++) Set(i, Back(rest[i]), Quaternion.Euler(Slope(rest[i]), 0, 0), fat, 1 + 0.08f * arch);
            var chest = c.Bones[2].localRotation; var neck = c.Bones[2].localPosition + chest * (rest[3] - rest[2]); var bow = Quaternion.Euler(arch * 24 - seat * 12, c.Look * 0.45f, 0); Set(3, neck, bow, fat); Set(4, neck + bow * (rest[4] - rest[3]), Quaternion.Euler(arch * 12 + (moves ? Mathf.Sin(c.Step * 2) * 2 : 0), c.Look, 0));
            // The tail is a bow of one bend, the end of it swings.
            var end = c.Bones[0].localPosition + c.Bones[0].localRotation * (rest[5] - rest[0]); float lift = Mathf.Lerp(Mathf.Lerp(1.1f, 0.35f, seat), 1.75f, arch), rise = Mathf.Lerp(0.15f, 0.9f, arch) - seat * 0.5f;
            for (int k = 0; k < 6; k++)
            {
                float t = (k + 0.5f) * 0.052f, up = rise + lift * 3.2f * t, aside = Mathf.Sin(now * (arch > 0.5f ? 9 : 2.1f) + c.Seed + t * 9) * (0.1f + t * 1.5f) * (1 - 0.3f * seat); var turn = Quaternion.Euler(up * Mathf.Rad2Deg, aside * Mathf.Rad2Deg, 0); float thick = 1 + arch * 1.5f * Mathf.Sin(Mathf.Clamp01((t + 0.05f) / 0.36f) * 3);
                end.y = Mathf.Max(end.y, 0.016f); Set(5 + k, end, turn, thick, thick); end += turn * new Vector3(0, 0, -0.052f);
            }
            float wide1 = runs ? 38 : moves ? 20 : 0, fold1 = moves ? 1 : 0;
            for (int q = 0; q < 4; q++)
            {
                bool hind = q > 1, right = q % 2 == 1; int a = 11 + q * 3; float phase = c.Step + (right == !hind ? 0 : Mathf.PI), swing = -Mathf.Sin(phase) * wide1, raise = Mathf.Max(0, Mathf.Cos(phase)) * fold1; if (c.Mood == Mood.Run) { phase = c.Step + (hind ? 2.2f : 0) + (right ? 0.5f : 0); swing = -Mathf.Sin(phase) * wide1; raise = Mathf.Max(0, Mathf.Cos(phase)); }
                int spine = hind ? 0 : 2; var hip = c.Bones[spine].localPosition + c.Bones[spine].localRotation * (rest[a] - rest[spine]); float up = swing, low = swing, foot = swing;
                if (hind) { up -= raise * 14; low += raise * 26; foot += raise * 34; up = Mathf.Lerp(up, -64, seat); low = Mathf.Lerp(low, 17, seat); foot = Mathf.Lerp(foot, -60, seat); }
                else { up -= raise * 12; low += raise * 38; foot += raise * 62; if (right && c.Swat > 0.01f) { up -= c.Swat * 78; low -= c.Swat * 96; foot -= c.Swat * 70; } }
                // Standing legs grow with the back, so the paws stay on the ground.
                float reach = Mathf.Lerp(hip.y / rest[a].y, 1, hind ? seat : 0); var t1 = Quaternion.Euler(up, 0, 0); var t2 = Quaternion.Euler(low, 0, 0); var knee = hip + t1 * Vector3.Scale(rest[a + 1] - rest[a], new Vector3(1, reach, 1)); var heel = knee + t2 * Vector3.Scale(rest[a + 2] - rest[a + 1], new Vector3(1, reach, 1));
                if (hind && seat > 0) heel.y = Mathf.Max(heel.y, 0.014f); Set(a, hip, t1, 1, reach); Set(a + 1, knee, t2, 1, reach); Set(a + 2, heel, Quaternion.Euler(foot, 0, 0));
            }
        }
    }
}
