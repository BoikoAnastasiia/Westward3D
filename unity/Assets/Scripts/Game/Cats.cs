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
            public Vector3 At, From, To; public float Yaw, Step, Wait, Arch, Seat, Swat, Hop, Pace, Time, Calm, Look, Seed; public Mood Mood; public Roof Roof; public Roof Goal; public Cat Foe; public bool Loses;
            public readonly Queue<Vector3> Way = new Queue<Vector3>(); public Vector3[] P; public Mesh Mesh; public Transform T;
        }

        const float Size = 1.45f, Root = 0.18f;
        readonly List<Cat> cats = new List<Cat>(); List<Roof> roofs; Paths paths; Wings birds; System.Random rnd; Vector3[] p0, n0;
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        /// <summary>For the checks: how many fights there were and how many cats are on the roofs.</summary>
        public int Fights { get; private set; }
        public int OnRoofs { get { int n = 0; foreach (var c in cats) if (c.Roof != null) n++; return n; } }
        public Vector3 Spot(int i) => cats[i % cats.Count].At;
        public bool Arched(out Vector3 at) { foreach (var c in cats) if (c.Arch > 0.9f) { at = (c.At + c.Foe.At) / 2; return true; } at = default; return false; }
        /// <summary>Brings two cats together, for the checks.</summary>
        public void Meet() { var a = cats[0]; var b = cats[1]; foreach (var c in new[] { a, b }) { c.Roof = null; c.Mood = Mood.Sit; c.Calm = 0; c.Wait = 3; c.Way.Clear(); } a.At = Free(new Vector3(-3, 0, -10), 2); b.At = a.At + new Vector3(0.9f, 0, 0.2f); }

        public static Cats Make(Transform on, List<Roof> roofs, Paths paths, Wings birds, int seed)
        {
            var g = Shapes.Group("Кошки", on, Vector3.zero).gameObject.AddComponent<Cats>(); g.roofs = roofs.FindAll(r => r.Spots.Count > 60); g.paths = paths; g.birds = birds; g.rnd = new System.Random(seed); g.Fill(); return g;
        }

        void Fill()
        {
            var body = new Sculpt(Kind.Leaf, 3);
            body.Round(Sculpt.At(0, 0.235f, -0.19f, 90), "#FFFFFF", 12, 1.1f, false, null, 0, 360, new Vector2(0, 0), new Vector2(0.042f, 0.012f), new Vector2(0.062f, 0.06f), new Vector2(0.058f, 0.12f), new Vector2(0.055f, 0.19f), new Vector2(0.06f, 0.26f), new Vector2(0.05f, 0.32f), new Vector2(0.036f, 0.37f), new Vector2(0, 0.385f));
            body.Round(Sculpt.At(0, 0.255f, 0.13f, 48), "#FFFFFF", 10, new Vector2(0.046f, 0), new Vector2(0.036f, 0.06f), new Vector2(0.034f, 0.09f));
            body.Round(Sculpt.At(0, 0.315f, 0.165f, 90), "#FFFFFF", 12, new Vector2(0, 0), new Vector2(0.036f, 0.012f), new Vector2(0.054f, 0.045f), new Vector2(0.048f, 0.078f), new Vector2(0.028f, 0.1f), new Vector2(0.02f, 0.115f), new Vector2(0, 0.12f));
            foreach (int s in new[] { -1, 1 })
            {
                body.Round(Sculpt.At(s * 0.032f, 0.352f, 0.205f, -8, 0, s * -16), "#FFFFFF", 6, 0.5f, false, null, 0, 360, new Vector2(0.021f, 0), new Vector2(0.012f, 0.026f), new Vector2(0, 0.046f));
                body.Round(Sculpt.At(s * 0.021f, 0.327f, 0.246f, 90), "#9FCB4A", 7, new Vector2(0.0095f, 0), new Vector2(0.006f, 0.007f), new Vector2(0, 0.0085f)); body.Box(Sculpt.At(s * 0.021f, 0.327f, 0.2545f), new Vector3(0.0032f, 0.013f, 0.002f), "#0A0908", 0, 0);
                foreach (float z in new[] { 0.115f, -0.125f }) { body.Round(Sculpt.At(s * 0.034f, 0.008f, z), "#FFFFFF", 7, new Vector2(0.017f, 0), new Vector2(0.0165f, 0.06f), new Vector2(z < 0 ? 0.03f : 0.022f, 0.14f), new Vector2(0.03f, 0.21f)); body.Round(Sculpt.At(s * 0.034f, 0, z + 0.012f), "#FFFFFF", 7, 1.35f, false, null, 0, 360, new Vector2(0.019f, 0), new Vector2(0.018f, 0.014f), new Vector2(0, 0.024f)); }
            }
            body.Box(Sculpt.At(0, 0.312f, 0.284f), new Vector3(0.011f, 0.008f, 0.006f), "#D98A86", 0, 0);
            var tail = new Vector2[13]; for (int i = 0; i < 13; i++) tail[i] = new Vector2(i == 12 ? 0 : Mathf.Lerp(0.017f, 0.012f, i / 12f), i * 0.026f); body.Round(Sculpt.At(0, 0.255f, -Root, -90), "#FFFFFF", 7, tail);
            var model = body.ToMesh("Кошка"); p0 = model.vertices; n0 = model.normals; var c0 = model.colors;
            Color L(string hex) => Shapes.Hex(hex).linear; var coats = new[] { (L("#D98A42"), L("#A8561E"), 1), (L("#34302F"), L("#34302F"), 0), (L("#9A968E"), L("#57534E"), 1), (L("#F2EADB"), L("#C2733A"), 2), (L("#EFE9DF"), L("#3A3533"), 2) };
            for (int i = 0; i < coats.Length; i++)
            {
                var (main, dark, way) = coats[i]; var col = new Color[p0.Length];
                for (int k = 0; k < p0.Length; k++)
                {
                    var v = p0[k]; var c = c0[k]; float mark = way == 1 ? Mathf.SmoothStep(0, 1, Mathf.Sin(v.z * 95 + Mathf.Abs(v.x) * 20) * 1.4f) * (v.y > 0.2f ? 0.9f : 0.5f) : way == 2 ? Mathf.PerlinNoise(v.z * 11 + i * 7, v.y * 9 + v.x * 8 + i * 3) > 0.52f ? 1 : 0 : 0;
                    if (c.r > 0.9f && c.g > 0.9f) { c = Color.Lerp(main, dark, mark); if (way == 1 && (v.y < 0.05f || v.z > 0.25f)) c = Color.Lerp(c, Color.white, 0.55f); }
                    c.a = 0; col[k] = c;
                }
                var mesh = new Mesh { name = "Кошка" }; mesh.MarkDynamic(); mesh.vertices = p0; mesh.normals = n0; mesh.colors = col; mesh.uv = model.uv; mesh.triangles = model.triangles; mesh.bounds = new Bounds(new Vector3(0, 0.3f, 0), Vector3.one * 1.6f);
                var go = Shapes.Put("Кошка " + i, transform, mesh, Kind.Leaf); go.transform.localScale = Vector3.one * Size;
                var cat = new Cat { Mesh = mesh, T = go.transform, P = new Vector3[p0.Length], Wait = R(1, 7), Yaw = R(0, 360), Seed = R(0, 50), Seat = 1, Calm = R(8, 20) }; cats.Add(cat);
                if (i % 2 == 1 && roofs.Count > 0) { cat.Roof = roofs[rnd.Next(roofs.Count)]; cat.At = Gentle(cat.Roof, null); } else cat.At = Free(new Vector3(R(-15, 15), 0, R(-18, 4)), 4);
            }
            Destroy(model);
        }

        Vector3 Free(Vector3 near, float wide) { for (int i = 0; i < 40; i++) { var p = near + new Vector3(R(-wide, wide), 0, R(-wide, wide)) * (i / 20f); p.y = 0; if (paths.Free(p)) return p; } return near; }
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
            if (c.Roof != null)
            {
                if (what < 0.62f) { var to = Gentle(c.Roof, c.At); if (to != c.At) { c.Way.Clear(); c.Way.Enqueue(to); c.Mood = Mood.Walk; c.Wait = R(4, 14); } else c.Wait = R(2, 5); return; }
                var out1 = c.At - c.Roof.Middle; out1.y = 0; out1 = out1.sqrMagnitude < 0.01f ? Vector3.back : out1.normalized;
                for (float far = 0.5f; far < 9; far += 0.5f) { var p = c.At + out1 * far; p.y = 0; if (paths.Free(p) && !c.Roof.High(p.x, p.z, out _)) { if (far > 3.5f) break; Leap(c, p, null); return; } }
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
                    for (float far = 0.5f; far <= 2; far += 0.5f) { var q = p + away * far; q.y = 0; if (!paths.Free(q) || roof.High(q.x, q.z, out _)) continue; float bad = p.y + far; if (bad < least) { least = bad; best = p; foot = q; } break; }
                }
                if (least < 7) { Go(c, foot, false); c.Goal = roof; c.To = best; c.Wait = 0; return; }
            }
            Go(c, Free(new Vector3(R(-17, 17), 0, R(-20, 5)), 4), false); c.Goal = null;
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
                        c.At += to / left * pace * dt; if (c.Roof != null) { if (c.Roof.High(c.At.x, c.At.z, out float y)) c.At.y = Mathf.MoveTowards(c.At.y, y, 1.6f * dt); } else c.At.y = 0;
                        want = Quaternion.LookRotation(to).eulerAngles.y; c.Step += dt * pace * (c.Mood == Mood.Run ? 5 : 9); if (c.Mood == Mood.Run) hop = Mathf.Abs(Mathf.Sin(c.Step)) * 0.05f;
                        if (c.Roof != null) birds.Scare(c.At, 1.7f); break;
                    case Mood.Leap:
                        c.Time += dt / c.Pace; var flat = c.To - c.From; flat.y = 0; if (flat.sqrMagnitude > 0.01f) want = Quaternion.LookRotation(flat).eulerAngles.y; float k = Mathf.Clamp01(c.Time);
                        c.At = Vector3.Lerp(c.From, c.To, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * (c.To.y > c.From.y ? 0.9f : 0.5f)); c.Step = 0.9f; if (k >= 1) { c.At = c.To; c.Roof = c.Goal; c.Goal = null; c.Mood = Mood.Sit; c.Wait = R(1, 5); birds.Scare(c.At, 2); } break;
                    case Mood.Hiss: case Mood.Fight:
                        var foe = c.Foe.At - c.At; foe.y = 0; if (foe.sqrMagnitude > 0.001f) want = Quaternion.LookRotation(foe).eulerAngles.y + (c.Mood == Mood.Hiss ? (c.Loses ? 32 : -32) : 0);
                        arch = c.Mood == Mood.Hiss ? 1 : 0.35f; float gap = c.Mood == Mood.Hiss ? 0.95f : 0.62f; if (foe.magnitude > gap) c.At += foe.normalized * 0.5f * dt; else if (foe.magnitude < gap - 0.08f) c.At -= foe.normalized * 0.4f * dt;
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

        /// <summary>Bends the one mesh: the legs step, the tail curls, the back goes up in an arch or the hind part sits down.</summary>
        void Pose(Cat c, float now)
        {
            bool moves = c.Mood == Mood.Walk || c.Mood == Mood.Run || c.Mood == Mood.Leap; float stride = moves ? c.Mood == Mood.Run || c.Mood == Mood.Leap ? 0.13f : 0.07f : 0, lift = Mathf.Lerp(Mathf.Lerp(1.1f, 0.5f, c.Seat), 1.75f, c.Arch), look = c.Look * Mathf.Deg2Rad, lc = Mathf.Cos(look), ls = Mathf.Sin(look); var p = c.P;
            for (int i = 0; i < p.Length; i++)
            {
                var v = p0[i]; float z0 = v.z, y0 = v.y, x0 = v.x;
                if (z0 < -Root - 0.001f)
                {
                    // The tail is a bow of one bend, the end of it swings.
                    float t = (-Root - z0), a0 = Mathf.Lerp(0.15f, 0.9f, c.Arch) - c.Seat * 0.5f, bend = lift * 4.2f / 1.3f, a = a0 + bend * t, thick = 1 + c.Arch * 1.5f * Mathf.Sin(Mathf.Clamp01(t / 0.3f) * 3); float off = (y0 - 0.255f) * thick;
                    v.z = -Root - (Mathf.Sin(a) - Mathf.Sin(a0)) / bend - off * Mathf.Sin(a) * -1; v.y = 0.255f + (Mathf.Cos(a0) - Mathf.Cos(a)) / bend + off * Mathf.Cos(a); v.x = x0 * thick + Mathf.Sin(now * (c.Arch > 0.5f ? 9 : 2.1f) + c.Seed + t * 9) * t * 0.22f;
                }
                else if (y0 < 0.172f)
                {
                    float free = 1 - y0 / 0.2f, phase = c.Step + (x0 > 0 == z0 > 0 ? 0 : Mathf.PI); v.z += Mathf.Sin(phase) * stride * free; if (moves) v.y += Mathf.Max(0, Mathf.Cos(phase)) * 0.035f * free;
                    if (c.Swat > 0.01f && z0 > 0 && x0 > 0) { v.z += c.Swat * (0.2f - y0) * 1.15f; v.y += c.Swat * (0.2f - y0) * 1.1f; }
                }
                if (z0 > 0.16f && y0 > 0.245f) { float hx = v.x, hz = v.z - 0.165f; v.x = hx * lc + hz * ls; v.z = 0.165f + hz * lc - hx * ls; v.y -= c.Arch * 0.055f; }
                if (c.Arch > 0) { float s = Mathf.Clamp(z0, -Root, 0.2f) / 0.2f, hump = 1 - s * s; v.y = v.y * (1 + 0.14f * c.Arch) + (y0 > 0.172f || z0 < -Root ? c.Arch * 0.1f * hump : 0); v.z *= 1 - 0.16f * c.Arch; v.x *= 1 + 0.2f * c.Arch; }
                if (c.Seat > 0) { float back = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.13f, -0.12f, Mathf.Max(z0, -Root))); v.y = Mathf.Max(0.004f, v.y - c.Seat * 0.135f * back * (z0 < -Root ? 1 : Mathf.Clamp01(y0 / 0.16f))); v.z += c.Seat * back * 0.05f; if (z0 > 0.08f && y0 > 0.172f) v.y += c.Seat * 0.022f; }
                p[i] = v;
            }
            c.Mesh.SetVertices(p);
        }
    }
}
