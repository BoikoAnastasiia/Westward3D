using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>
    /// Birds that fly over and sit down on the roofs, a vulture high above, butterflies and bumblebees at the flowers, beetles in the grass.
    /// All of a kind are one mesh, moved point by point: a flock costs the picture as much as one barrel.
    /// </summary>
    public class Wings : MonoBehaviour
    {
        enum Sort { Bird, Vulture, Butterfly, Bee, Beetle }

        class One
        {
            public Vector3 At, A, B, C, D; public Quaternion Turn = Quaternion.identity; public Color Tint = Color.white;
            public float Size = 1, Time, Long, Wait, Beat, Flap, Fold = 1, Lean, Seed; public bool Flies, Home; public int Flock;
        }

        /// <summary>All the animals of one sort in one mesh.</summary>
        class Swarm
        {
            public Sort Sort; public readonly List<One> All = new List<One>();
            Vector3[] p0, n0, p, n; Mesh mesh; int each;

            public void Put(Transform on, Sculpt body)
            {
                var model = body.ToMesh("Образец"); p0 = model.vertices; n0 = model.normals; each = p0.Length; var c0 = model.colors; var u0 = model.uv; var t0 = model.triangles; Destroy(model);
                p = new Vector3[each * All.Count]; n = new Vector3[p.Length]; var c = new Color[p.Length]; var u = new Vector2[p.Length]; var t = new int[t0.Length * All.Count];
                for (int k = 0; k < All.Count; k++)
                {
                    for (int i = 0; i < each; i++) { var q = c0[i] * All[k].Tint; q.a = 0; c[k * each + i] = q; u[k * each + i] = u0[i]; }
                    for (int i = 0; i < t0.Length; i++) t[k * t0.Length + i] = t0[i] + k * each;
                }
                mesh = new Mesh { name = Sort.ToString() }; mesh.MarkDynamic(); Move(); mesh.SetColors(c); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 220);
                var r = Shapes.Put(Sort.ToString(), on, mesh, Kind.Leaf).GetComponent<Renderer>(); if (Sort > Sort.Butterfly) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            /// <summary>A point farther than Root from the middle is a wing: it beats up and down and is laid along the back when the animal sits.</summary>
            public void Move()
            {
                float root = Sort switch { Sort.Bird => 0.075f, Sort.Vulture => 0.14f, Sort.Butterfly => 0.006f, Sort.Bee => 0.03f, _ => 9 };
                for (int k = 0; k < All.Count; k++)
                {
                    var o = All[k]; float cos = Mathf.Cos(o.Flap), sin = Mathf.Sin(o.Flap); var turn = Sort == Sort.Bird ? o.Turn * Quaternion.Euler(-14 * o.Fold, 0, 0) : o.Turn;
                    for (int i = 0; i < each; i++)
                    {
                        var v = p0[i]; var d = n0[i]; float far = Mathf.Abs(v.x) - root;
                        if (far > 0)
                        {
                            float s = Mathf.Sign(v.x); v.x = s * (root + far * cos); v.y += far * sin; d = new Vector3(d.x * cos - s * d.y * sin, d.y * cos + Mathf.Abs(d.x) * sin, d.z);
                            if (Sort <= Sort.Vulture && o.Fold > 0) v = Vector3.Lerp(v, new Vector3(s * (root * 0.95f + far * 0.06f), p0[i].y - far * 0.1f, p0[i].z * 0.6f - far * 0.42f), o.Fold);
                        }
                        p[k * each + i] = o.At + turn * (v * o.Size); n[k * each + i] = turn * d;
                    }
                }
                mesh.SetVertices(p); mesh.SetNormals(n);
            }
        }

        readonly List<Swarm> swarms = new List<Swarm>(); readonly List<Transform> houses = new List<Transform>(); List<Vector3> roofs = new List<Vector3>(), flowers; readonly float[] go = new float[3];
        Vector3 middle; float insects; System.Random rnd; System.Func<float, float, float> ground; System.Func<Vector3, bool> dry;
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        /// <summary>How many birds sit now, for the checks.</summary>
        public int Sitting { get { int n = 0; foreach (var o in swarms[0].All) if (!o.Flies) n++; return n; } }
        /// <summary>Where the birds sit or are going to sit.</summary>
        public List<Vector3> Places() => swarms[0].All.ConvertAll(o => o.D);
        public int Perches => roofs.Count;
        public Vector3 Spot(int sort, bool flying) { foreach (var o in swarms[sort].All) if (o.Flies == flying) { Heading = o.Turn.eulerAngles.y; return o.At; } return swarms[sort].All[0].At; }
        public float Heading { get; private set; }

        public static Wings Make(Transform on, IEnumerable<Transform> houses, List<Vector3> flowers, Vector3 middle, System.Func<float, float, float> ground, System.Func<Vector3, bool> dry, int seed, int nests = 0, float insects = 1)
        {
            var w = Shapes.Group("Птицы и бабочки", on, Vector3.zero).gameObject.AddComponent<Wings>(); w.houses.AddRange(houses); w.flowers = flowers; w.middle = middle; w.ground = ground; w.dry = dry; w.rnd = new System.Random(seed); w.insects = insects; w.Look(); if (nests > 0) w.Nest(nests); w.Fill(); return w;
        }

        /// <summary>Finds where a bird can sit: the ridges and the upper edges that stand now. Is asked again when something was mended.</summary>
        public void Look()
        {
            roofs = new List<Vector3>(); Roofs.Clear();
            foreach (var h in houses)
            {
                var roof = new Roof(transform, h); Roofs.Add(roof); var good = roof.Spots.FindAll(roof.Edge);
                // Every place is a good step away from the others, so two birds never sit in one another.
                for (int n = 0; n < 30 && good.Count > 0;) { int k = rnd.Next(good.Count); var p = good[k]; good.RemoveAt(k); if (roofs.TrueForAll(q => (q - p).sqrMagnitude > Apart * Apart)) { roofs.Add(p); n++; } }
            }
        }
        const float Apart = 0.95f;
        public readonly List<Roof> Roofs = new List<Roof>();

        /// <summary>A cat came: everybody near flies up.</summary>
        public void Scare(Vector3 at, float near) { foreach (var o in swarms[0].All) if (!o.Flies && o.Flock < 9 && (o.At - at).sqrMagnitude < near * near) Fly(o, Perch(o, null), false); }

        /// <summary>Nests of twigs on some roofs, in every one sits a bird that never leaves.</summary>
        public void Nest(int many)
        {
            var twigs = new Sculpt(Kind.Wood, 77); var eggs = new Sculpt(Kind.Plain, 78); var at = new List<Vector3>();
            foreach (var roof in Roofs)
            {
                if (at.Count >= many || roof.Spots.Count < 60) continue; Vector3 best = default; float least = 1e9f;
                // The flattest of the high places, a little aside from the middle.
                foreach (var p in roof.Spots) { if (p.y < roof.Peak * 0.72f) continue; float bad = roof.Rough(p) * 4 + (roof.Peak - p.y) * 0.25f - Mathf.Min(2, new Vector2(p.x - roof.Middle.x, p.z - roof.Middle.z).magnitude) * 0.2f; if (bad < least) { least = bad; best = p; } }
                if (least > 4) continue; at.Add(best); string[] woods = { "#7A5E3E", "#5E4630", "#94784E", "#6B5238" };
                for (int ring = 0; ring < 5; ring++) for (int i = 0; i < 20; i++) { float a = i * 18 + ring * 7 + R(-7, 7), far = 0.27f + ring * 0.028f + R(-0.03f, 0.03f); twigs.Box(Matrix4x4.Translate(best) * Matrix4x4.Rotate(Quaternion.Euler(0, a, 0)) * Sculpt.At(0, 0.02f + ring * 0.042f, far, R(-12, 12), R(-22, 22), R(-14, 14)), new Vector3(R(0.2f, 0.34f), 0.022f, 0.022f), woods[rnd.Next(4)], 0, 0); }
                twigs.Round(Matrix4x4.Translate(best), "#A98E5C", 12, new Vector2(0.3f, 0.02f), new Vector2(0.28f, 0.09f), new Vector2(0, 0.05f));
                for (int i = 0; i < 3; i++) eggs.Round(Matrix4x4.Translate(best + Quaternion.Euler(0, i * 120, 0) * Vector3.forward * 0.15f) * Sculpt.At(0, 0.08f, 0), "#DCE6DF", 8, new Vector2(0, 0), new Vector2(0.04f, 0.025f), new Vector2(0.034f, 0.07f), new Vector2(0, 0.1f));
            }
            twigs.Put("Гнёзда", transform); eggs.Put("Яйца", transform); Nests = at;
        }
        public List<Vector3> Nests { get; private set; } = new List<Vector3>();

        void Fill()
        {
            int start = 0; Vector3 First() => roofs.Count == 0 ? Perch(null, null) : roofs[start++ * Mathf.Max(1, roofs.Count / 11) % roofs.Count];
            Color T(string hex) => Shapes.Hex(hex).linear;
            Swarm Add(Sort sort, int n, System.Action<One, int> set, Sculpt body) { var s = new Swarm { Sort = sort }; for (int i = 0; i < n; i++) { var o = new One { Seed = R(0, 60) }; set(o, i); s.All.Add(o); } s.Put(transform, body); swarms.Add(s); return s; }
            string[] coats = { "#F2EEE6", "#2E2A2C", "#8C8F9A", "#F2EEE6", "#3A3436", "#B08A62" }, petals = { "#E8862E", "#F2D25A", "#F4EFE2", "#7FA6D8", "#E8862E", "#F2D25A" };
            Add(Sort.Bird, 11 + Nests.Count, (o, i) => { o.Flock = i < 5 ? 0 : i < 9 ? 1 : i < 11 ? 2 : 9; o.Size = R(1.5f, 1.75f); o.Tint = T(coats[i % 6]); o.Wait = -1; Sit(o, i < 11 ? First() : Nests[i - 11] + Vector3.up * 0.1f); if (i >= 11) o.Tint = T("#8C7A66"); }, Bird(false));
            for (int i = 0; i < go.Length; i++) go[i] = 4 + i * 9;
            Add(Sort.Vulture, 1, (o, i) => { o.Flies = true; o.Fold = 0; o.Size = 1.5f; o.Tint = Color.white; }, Bird(true));
            bool any = flowers.Count > 0;
            Add(Sort.Butterfly, any ? Mathf.RoundToInt(22 * insects) : 0, (o, i) => { o.Size = R(1.3f, 1.8f); o.Tint = T(petals[i % petals.Length]); o.At = o.D = flowers[rnd.Next(flowers.Count)] + Vector3.up * 0.3f; o.Wait = R(0, 4); o.Turn = Quaternion.Euler(0, R(0, 360), 0); }, Butterfly());
            Add(Sort.Bee, any ? Mathf.RoundToInt(10 * insects) : 0, (o, i) => { o.At = o.D = flowers[rnd.Next(flowers.Count)] + Vector3.up * 0.4f; o.Wait = R(0, 3); }, Bee());
            Add(Sort.Beetle, any ? Mathf.RoundToInt(14 * insects) : 0, (o, i) => { o.Tint = T(i % 3 == 0 ? "#C43A26" : i % 3 == 1 ? "#3E5A3A" : "#4A2E20"); o.At = o.D = Foot(flowers[rnd.Next(flowers.Count)] + new Vector3(R(-0.5f, 0.5f), 0, R(-0.5f, 0.5f))); o.Wait = R(0, 5); o.Turn = Quaternion.Euler(0, R(0, 360), 0); }, Beetle());
        }

        static Sculpt Bird(bool big)
        {
            var s = new Sculpt(Kind.Leaf, 5); float k = big ? 1.9f : 1; string dark = big ? "#1E1814" : "#8E8A88", light = big ? "#4A3C32" : "#FFFFFF";
            s.Round(Sculpt.At(0, 0.1f * k, -0.17f * k, 84), big ? "#2A211B" : "#E8E2DC", 8, new Vector2(0, 0), new Vector2(0.05f * k, 0.05f * k), new Vector2(0.075f * k, 0.15f * k), new Vector2(0.065f * k, 0.25f * k), new Vector2(0.045f * k, 0.31f * k));
            s.Round(Sculpt.At(0, 0.145f * k, 0.13f * k, 70), big ? "#8E3A30" : "#CFC8C2", 7, new Vector2(0.045f * k, 0), new Vector2(0.05f * k, 0.04f * k), new Vector2(0.03f * k, 0.085f * k), new Vector2(0, 0.1f * k));
            s.Round(Sculpt.At(0, 0.17f * k, 0.215f * k, 95), "#C79A4A", 5, new Vector2(0.014f * k, 0), new Vector2(0, 0.05f * k));
            foreach (int q in new[] { -1, 1 }) s.Box(Sculpt.At(q * 0.04f * k, 0.178f * k, 0.18f * k), Vector3.one * 0.014f * k, "#0E0C0A", 0, 0);
            foreach (int q in new[] { -1, 0, 1 }) s.Leaf(new Vector3(q * 0.01f, 0.08f, -0.13f) * k, new Vector3(q * 0.05f, 0.05f, -0.38f) * k, 0.07f * k, 0.004f, Vector3.up, light, dark);
            foreach (int q in new[] { -1, 1 })
            {
                // Three feathers near the body and four long ones at the end.
                for (int i = 0; i < 7; i++) { float a = i / 6f, wide = big ? 0.9f : 0.42f; var root = new Vector3(q * Mathf.Lerp(0.05f * k, wide * 0.62f, Mathf.Min(1, a * 1.3f)), 0.13f * k, Mathf.Lerp(0.08f, 0.05f, a) * k); var tip = new Vector3(q * Mathf.Lerp(0.09f * k, wide, a), 0.13f * k, Mathf.Lerp(-0.14f, -0.03f, a * a) * k); s.Leaf(root, tip, 0.125f * k, 0.004f, Vector3.up, light, dark); }
                s.Leaf(new Vector3(q * 0.04f * k, 0.135f * k, 0.07f * k), new Vector3(q * (big ? 0.72f : 0.33f), 0.135f * k, 0.065f * k), 0.11f * k, 0.01f, Vector3.up, light, big ? "#2A211B" : "#D8D2CC");
                if (!big) s.Box(Sculpt.At(q * 0.025f, 0.015f, 0), new Vector3(0.009f, 0.07f, 0.009f), "#B5763A", 0, 0);
            }
            return s;
        }

        static Sculpt Butterfly()
        {
            var s = new Sculpt(Kind.Leaf, 6); s.Round(Sculpt.At(0, 0, -0.05f, 88), "#2A201A", 5, new Vector2(0, 0), new Vector2(0.006f, 0.03f), new Vector2(0.006f, 0.09f), new Vector2(0, 0.11f));
            foreach (int q in new[] { -1, 1 })
            {
                s.Leaf(new Vector3(q * 0.006f, 0, 0.01f), new Vector3(q * 0.15f, 0, 0.1f), 0.12f, 0, Vector3.up, "#FFFFFF", "#4A3A30", 0, 0, 0.66f); s.Leaf(new Vector3(q * 0.006f, 0, 0), new Vector3(q * 0.11f, 0, -0.1f), 0.11f, 0, Vector3.up, "#FFFFFF", "#8A7460", 0, 0, 0.6f);
            }
            return s;
        }

        static Sculpt Bee()
        {
            var s = new Sculpt(Kind.Leaf, 7); string[] belt = { "#2A201A", "#F0B23A", "#2A201A", "#F0B23A" };
            for (int i = 0; i < 4; i++) { float r = new[] { 0.016f, 0.028f, 0.03f, 0.024f }[i], r2 = new[] { 0.028f, 0.03f, 0.024f, 0.01f }[i]; s.Round(Sculpt.At(0, 0, -0.045f + i * 0.024f, 90), belt[i], 6, new Vector2(r, 0), new Vector2(r2, 0.024f)); }
            foreach (int q in new[] { -1, 1 }) s.Leaf(new Vector3(q * 0.02f, 0.02f, 0), new Vector3(q * 0.085f, 0.03f, -0.03f), 0.04f, 0, Vector3.up, "#DCE4EA", "#F4F8FA"); return s;
        }

        static Sculpt Beetle()
        {
            var s = new Sculpt(Kind.Leaf, 8); s.Round(Sculpt.At(0, 0.012f, -0.05f, 90), "#FFFFFF", 8, new Vector2(0, 0), new Vector2(0.03f, 0.015f), new Vector2(0.038f, 0.045f), new Vector2(0.03f, 0.075f)); s.Round(Sculpt.At(0, 0.012f, 0.024f, 90), "#3A322C", 7, new Vector2(0.027f, 0), new Vector2(0.02f, 0.02f), new Vector2(0, 0.032f));
            foreach (int q in new[] { -1, 1 }) for (int i = -1; i <= 1; i++) s.Box(Sculpt.At(q * 0.042f, 0.008f, i * 0.025f, 0, q * i * -25, 0), new Vector3(0.035f, 0.005f, 0.005f), "#241C18", 0, 0); return s;
        }

        Vector3 Foot(Vector3 p) { p.y = ground(p.x, p.z) + 0.01f; return p; }

        /// <summary>A free place near the others of the flock.</summary>
        Vector3 Perch(One o, Vector3? near)
        {
            if (roofs.Count == 0) return middle + new Vector3(R(-9, 9), 14, R(-9, 9)); // nowhere to sit: circles over the yard
            Vector3 best = roofs[0]; float least = 1e9f;
            foreach (var p in roofs)
            {
                // Not all in one heap: the next one sits down a few steps from the first.
                float bad = near == null ? R(0, 9) : Mathf.Abs((p - near.Value).magnitude - 2.6f) + R(0, 2.5f); if (swarms.Count > 0) foreach (var other in swarms[0].All) if (other != o && (other.D - p).sqrMagnitude < Apart * Apart * 0.9f) bad += 500;
                if (bad < least) { least = bad; best = p; }
            }
            return best;
        }

        void Sit(One o, Vector3 at) { o.At = o.D = at; o.Flies = false; o.Fold = 1; o.Flap = 0; o.Turn = Quaternion.Euler(0, R(0, 360), 0); }

        void Fly(One o, Vector3 to, bool around)
        {
            o.A = o.At; o.D = to; o.Flies = true; o.Time = 0; var far = to - o.A; far.y = 0; var side = new Vector3(-far.z, 0, far.x).normalized * ((o.Flock % 2 * 2 - 1) * (around ? R(20, 30) : R(3, 7))); float up = around ? R(7, 12) : R(2.5f, 5);
            o.B = o.A + far * 0.15f + side + Vector3.up * up; o.C = to - far * 0.2f + side + Vector3.up * up; float length = 0; var last = o.A; for (int i = 1; i <= 10; i++) { var q = Bow(o, i / 10f); length += (q - last).magnitude; last = q; } o.Long = length / R(7, 8.5f);
        }
        static Vector3 Bow(One o, float t) { float s = 1 - t; return s * s * s * o.A + 3 * s * s * t * o.B + 3 * s * t * t * o.C + t * t * t * o.D; }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f), now = Time.time; if (swarms.Count == 0) return;
            // Birds: a flock leaves together, one after another, and comes down on another roof.
            for (int f = 0; f < go.Length; f++)
                if ((go[f] -= dt) < 0)
                {
                    go[f] = R(14, 34); Vector3? near = null; bool around = R(0, 1) < 0.5f;
                    foreach (var o in swarms[0].All) if (o.Flock == f && !o.Flies) { o.D = Perch(o, near); near ??= o.D; o.Wait = R(0.01f, 1.4f); o.Home = around; }
                }
            foreach (var o in swarms[0].All)
            {
                if (o.Flies)
                {
                    o.Time += dt / o.Long; if (o.Time >= 1) { o.At = o.D; o.Flies = false; o.Wait = -1; o.Flap = 0; o.Turn = Quaternion.Euler(0, o.Turn.eulerAngles.y, 0); continue; }
                    var next = Bow(o, o.Time); var way = next - o.At; o.At = next; float end = Mathf.InverseLerp(0.9f, 1, o.Time), start = Mathf.InverseLerp(0.12f, 0, o.Time);
                    if (way.sqrMagnitude > 1e-7f) { var flat = new Vector3(way.x, 0, way.z); var wish = Quaternion.LookRotation(Vector3.Lerp(way.normalized, flat.normalized + Vector3.up * 0.9f, end)); float bank = Mathf.DeltaAngle(o.Turn.eulerAngles.y, wish.eulerAngles.y); o.Turn = Quaternion.Slerp(o.Turn, wish * Quaternion.Euler(0, 0, Mathf.Clamp(-bank * 4, -40, 40)), 8 * dt); }
                    // Beats the wings, glides a little, beats again.
                    bool glides = end == 0 && start == 0 && Mathf.Sin(now * 1.7f + o.Seed) > 0.35f; o.Beat += dt * (end > 0 || start > 0 ? 42 : 30); o.Flap = Mathf.Lerp(o.Flap, glides ? 0.12f : Mathf.Sin(o.Beat) * 0.85f, 18 * dt); o.Fold = Mathf.MoveTowards(o.Fold, 0, dt * 6);
                }
                else
                {
                    o.Fold = Mathf.MoveTowards(o.Fold, 1, dt * 5); if (o.Wait > 0 && (o.Wait -= dt) <= 0) { Fly(o, o.D, o.Home); continue; }
                    // Looks around in short jerks.
                    float jerk = Mathf.Floor(now * 0.7f + o.Seed), what = Mathf.PerlinNoise(jerk * 3.7f, o.Seed); if (what > 0.62f) o.Turn = Quaternion.Slerp(o.Turn, Quaternion.Euler(0, what * 900 + o.Seed * 50, 0), 9 * dt); else if (what < 0.36f) o.Turn = Quaternion.Euler(Mathf.Max(0, Mathf.Sin(now * 9 + o.Seed)) * 24, o.Turn.eulerAngles.y, 0);
                }
            }
            // The vulture draws wide circles and hardly moves the wings.
            foreach (var o in swarms[1].All) { float a = now * 0.16f + o.Seed, wide = 17 + 6 * Mathf.Sin(now * 0.05f); var was = o.At; o.At = middle + new Vector3(Mathf.Cos(a) * wide, 21 + 2 * Mathf.Sin(now * 0.13f), Mathf.Sin(a) * wide); var way = o.At - was; way.y = 0; if (way.sqrMagnitude > 1e-8f) o.Turn = Quaternion.LookRotation(way) * Quaternion.Euler(0, 0, 18); o.Flap = 0.16f + 0.03f * Mathf.Sin(now * 2) + Mathf.Max(0, Mathf.Sin(now * 0.4f) - 0.93f) * 6 * Mathf.Sin(now * 9); }
            foreach (var o in swarms[2].All) Flutter(o, dt, now, 1.1f, 11, 3.5f);
            foreach (var o in swarms[3].All) Flutter(o, dt, now, 2.4f, 90, 1.2f);
            foreach (var o in swarms[4].All)
            {
                var to = o.D - o.At; to.y = 0; if (to.magnitude > 0.02f) { o.At = Foot(o.At + to.normalized * 0.09f * dt); o.Turn = Quaternion.Slerp(o.Turn, Quaternion.LookRotation(to), 4 * dt); }
                else if ((o.Wait -= dt) < 0) { o.Wait = R(1, 7); var next = o.At + new Vector3(R(-0.5f, 0.5f), 0, R(-0.5f, 0.5f)); if (dry(next)) o.D = Foot(next); }
            }
            foreach (var s in swarms) if (s.All.Count > 0) s.Move();
        }

        /// <summary>From flower to flower, never straight: a butterfly tumbles in the air, sits down and opens and closes its wings.</summary>
        void Flutter(One o, float dt, float now, float speed, float beat, float rest)
        {
            var to = o.D - o.At;
            if (o.Flies)
            {
                float left = to.magnitude; if (left < 0.06f) { o.Flies = false; o.Wait = R(rest * 0.4f, rest * 2); return; }
                float wild = Mathf.Clamp01(left / 1.2f); var way = to / left * speed + new Vector3(Mathf.Sin(now * 2.3f + o.Seed), 1.3f * Mathf.Sin(now * 5.1f + o.Seed * 2) + 0.35f, Mathf.Cos(now * 1.9f + o.Seed * 3)) * (0.75f * wild * speed); o.At += way * dt; o.At.y = Mathf.Max(o.At.y, ground(o.At.x, o.At.z) + 0.25f); way.y *= 0.3f;
                o.Turn = Quaternion.Slerp(o.Turn, Quaternion.LookRotation(way), 6 * dt); o.Beat += dt * beat * 1.7f; o.Flap = 0.35f + Mathf.Sin(o.Beat) * 0.95f;
            }
            else
            {
                o.Flap = beat > 50 ? 0.2f + Mathf.Sin(now * beat) * 0.3f : 0.75f + Mathf.Sin(now * 1.6f + o.Seed) * 0.6f; if ((o.Wait -= dt) > 0) return;
                Vector3 best = flowers[rnd.Next(flowers.Count)]; for (int i = 0; i < 6; i++) { var p = flowers[rnd.Next(flowers.Count)]; if ((p - o.At).sqrMagnitude < (best - o.At).sqrMagnitude && (p - o.At).sqrMagnitude > 0.3f) best = p; }
                o.D = best + Vector3.up * 0.34f; o.Flies = true;
            }
        }
    }
}
