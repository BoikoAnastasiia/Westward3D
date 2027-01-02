using System;
using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>The cells of the sheet Sprigs, in the order of source/plants_atlas.py.</summary>
    public enum Sprig { Fir, Pine, Juniper, Aspen, Cottonwood, Sage, Ceanothus, Rabbitbrush, Poppy, Lupine, Yarrow, Paintbrush, Clarkia, DryGrass, Datura, Monardella }

    /// <summary>Collects many small parts into one mesh. The colour is in the vertices, the pattern lies in metres.</summary>
    public class Sculpt
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> t = new List<int>();
        readonly Kind kind;
        readonly System.Random rnd;
        /// <summary>Where the next brick box lies in its wall, so the pattern goes on from box to box.</summary>
        public Vector3 Origin;
        /// <summary>Gives every point of a turned thing its own colour: spots, stripes, a pale side.</summary>
        public Func<Vector3, Color, Color> Shade;
        public bool Empty => ToMesh("").vertexCount == 0;

        public Sculpt(Kind kind, int seed = 1) { this.kind = kind; rnd = new System.Random(seed); }
        public float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        public T Pick<T>(params T[] from) => from[rnd.Next(from.Length)];

        /// <summary>The same colour a little lighter or darker.</summary>
        public static Color Tone(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        static Color Paint(string hex) { var c = Shapes.Hex(hex).linear; c.a = 0; return c; }

        public void Tri(Vector3 a, Vector3 b, Vector3 d, Vector3 na, Vector3 nb, Vector3 nd, Color ca, Color cb, Color cd, Vector2 ua, Vector2 ub, Vector2 ud)
        {
            int k = v.Count;
            v.Add(a); v.Add(b); v.Add(d); n.Add(na); n.Add(nb); n.Add(nd); c.Add(ca); c.Add(cb); c.Add(cd); uv.Add(ua); uv.Add(ub); uv.Add(ud);
            t.Add(k); t.Add(k + 1); t.Add(k + 2);
        }

        /// <summary>A flat convex face, turned away from the centre.</summary>
        void Face(Matrix4x4 m, Vector3 centre, Vector3 grain, Vector2 shift, Color col, params Vector3[] p)
        {
            var mid = Vector3.zero; foreach (var q in p) mid += q / p.Length;
            var normal = Vector3.zero;
            for (int i = 1; i < p.Length - 1; i++) normal += Vector3.Cross(p[i] - p[0], p[i + 1] - p[0]);
            if (normal.sqrMagnitude < 1e-20f) return;
            normal = One(normal);
            if (Vector3.Dot(normal, mid - centre) < 0) { Array.Reverse(p); normal = -normal; }
            Vector3 along = grain, across;
            if (kind == Kind.Brick || kind == Kind.OldBrick || kind == Kind.FreshBrick || kind == Kind.Stone || kind == Kind.Rubble)
            {
                along = Mathf.Abs(normal.y) > 0.75f ? Vector3.right : Vector3.Cross(Vector3.up, normal).normalized;
                across = Vector3.Cross(normal, along);
                if (across.y < 0) across = -across;
            }
            else
            {
                if (Mathf.Abs(Vector3.Dot(normal, grain)) > 0.8f) { along = Mathf.Abs(grain.y) > 0.5f ? Vector3.right : Vector3.up; col = Tone(col, 1.12f); }
                across = Vector3.Cross(normal, along).normalized;
            }
            if (m.determinant < 0) Array.Reverse(p);
            var wn = m.inverse.transpose.MultiplyVector(normal).normalized;
            int k = v.Count;
            foreach (var q in p) { v.Add(m.MultiplyPoint3x4(q)); n.Add(wn); c.Add(col); uv.Add(new Vector2(Vector3.Dot(q + Origin, along), Vector3.Dot(q + Origin, across)) + shift); }
            for (int i = 1; i < p.Length - 1; i++) { t.Add(k); t.Add(k + i); t.Add(k + i + 1); }
        }

        /// <summary>A box with worn lighter edges. Skew moves the corners, so no two boards are the same.</summary>
        public Sculpt Box(Matrix4x4 m, Vector3 size, string hex, float skew = 0, float bevel = -1, Vector3 grain = default)
        {
            var h = size / 2; float small = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            float b = bevel < 0 ? Mathf.Min(0.035f, small * 0.16f) : bevel;
            var col = Tone(Paint(hex), kind == Kind.Plain || kind == Kind.Brick || kind == Kind.OldBrick || kind == Kind.FreshBrick ? 1 : R(0.9f, 1.1f)); var worn = Tone(col, 1.22f);
            if (grain == default) grain = size.y >= size.x && size.y >= size.z ? Vector3.up : size.x >= size.z ? Vector3.right : Vector3.forward;
            var shift = kind == Kind.Brick || kind == Kind.OldBrick || kind == Kind.FreshBrick ? Vector2.zero : new Vector2(R(0, 9), R(0, 9));
            var move = new Vector3[8];
            if (skew > 0) for (int i = 0; i < 8; i++) move[i] = new Vector3(R(-skew, skew), R(-skew, skew), R(-skew, skew));
            Vector3 P(int axis, int sx, int sy, int sz)
            {
                var q = new Vector3(sx * (h.x - (axis == 0 ? 0 : b)), sy * (h.y - (axis == 1 ? 0 : b)), sz * (h.z - (axis == 2 ? 0 : b)));
                return q + move[(sx > 0 ? 1 : 0) + (sy > 0 ? 2 : 0) + (sz > 0 ? 4 : 0)];
            }
            Vector3 A(int face, int axis, int s, int other1, int s1, int s2)
            {
                var k = new int[3]; k[axis] = s; k[other1] = s1; k[3 - axis - other1] = s2;
                return P(face, k[0], k[1], k[2]);
            }
            for (int axis = 0; axis < 3; axis++)
            {
                int o1 = (axis + 1) % 3, o2 = 3 - axis - o1;
                foreach (int s in new[] { -1, 1 })
                {
                    Face(m, Vector3.zero, grain, shift, col, A(axis, axis, s, o1, -1, -1), A(axis, axis, s, o1, 1, -1), A(axis, axis, s, o1, 1, 1), A(axis, axis, s, o1, -1, 1));
                    if (b > 0) // the edge along o2, between axis and o1
                        foreach (int s1 in new[] { -1, 1 })
                            Face(m, Vector3.zero, grain, shift, worn, A(axis, axis, s, o1, s1, -1), A(axis, axis, s, o1, s1, 1), A(o1, axis, s, o1, s1, 1), A(o1, axis, s, o1, s1, -1));
                }
            }
            if (b > 0)
                for (int i = 0; i < 8; i++)
                {
                    int x = (i & 1) * 2 - 1, y = (i & 2) - 1, z = (i & 4) / 2 - 1;
                    Face(m, Vector3.zero, grain, shift, worn, P(0, x, y, z), P(1, x, y, z), P(2, x, y, z));
                }
            return this;
        }

        /// <summary>A shape turned on a lathe: profile is radius and height, from bottom to top.</summary>
        public Sculpt Round(Matrix4x4 m, string hex, int sides, float flat, bool sharp, Func<Vector3, Vector3> warp, float from, float to, params Vector2[] profile)
        {
            var col = Paint(hex); float lap = R(0, 9);
            Vector3 P(int ring, int i)
            {
                float a = Mathf.Lerp(from, to, i / (float)sides) * Mathf.Deg2Rad;
                var q = new Vector3(Mathf.Sin(a) * profile[ring].x, profile[ring].y, Mathf.Cos(a) * profile[ring].x * flat);
                return warp != null ? warp(q) : q;
            }
            Color C(int ring, int i) => Shade != null ? Shade(P(ring, i), col) : col;
            float up = 0;
            for (int r = 0; r < profile.Length - 1; r++)
            {
                float len = (profile[r + 1] - profile[r]).magnitude, wide = Mathf.Max(profile[r].x, profile[r + 1].x);
                Vector3 Normal(int ring, int i)
                {
                    int r0 = sharp ? r : Mathf.Max(0, ring - 1), r1 = sharp ? r + 1 : Mathf.Min(profile.Length - 1, ring + 1);
                    var d = profile[r1] - profile[r0]; float a = Mathf.Lerp(from, to, i / (float)sides) * Mathf.Deg2Rad;
                    return m.MultiplyVector(new Vector3(Mathf.Sin(a) * d.y, -d.x, Mathf.Cos(a) * d.y / Mathf.Max(flat, 0.2f))).normalized;
                }
                Vector2 U(int ring, int i) => new Vector2((ring == r ? up : up + len) + lap, i / (float)sides * (to - from) * Mathf.Deg2Rad * wide);
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = m.MultiplyPoint3x4(P(r, i)), b = m.MultiplyPoint3x4(P(r + 1, i)), d = m.MultiplyPoint3x4(P(r + 1, i + 1)), e = m.MultiplyPoint3x4(P(r, i + 1));
                    if (profile[r + 1].x > 0) Tri(a, d, b, Normal(r, i), Normal(r + 1, i + 1), Normal(r + 1, i), C(r, i), C(r + 1, i + 1), C(r + 1, i), U(r, i), U(r + 1, i + 1), U(r + 1, i));
                    if (profile[r].x > 0) Tri(a, e, d, Normal(r, i), Normal(r, i + 1), Normal(r + 1, i + 1), C(r, i), C(r, i + 1), C(r + 1, i + 1), U(r, i), U(r, i + 1), U(r + 1, i + 1));
                    if (profile[r].x <= 0 && profile[r + 1].x <= 0) break;
                }
                up += len;
            }
            return this;
        }

        public Sculpt Round(Matrix4x4 m, string hex, int sides, params Vector2[] profile) => Round(m, hex, sides, 1, false, null, 0, 360, profile);

        /// <summary>A round post or log with lighter cut ends.</summary>
        public Sculpt Post(Matrix4x4 m, float radius, float height, string hex, float taper = 1, string cut = null)
        {
            float h = height / 2, b = Mathf.Min(0.03f, radius * 0.15f), top = radius * taper;
            Round(m, hex, 12, 1, false, null, 0, 360, new Vector2(radius, -h), new Vector2(top, h - b));
            Round(m, cut ?? hex, 12, 1, true, null, 0, 360, new Vector2(top, h - b), new Vector2(top - b, h), new Vector2(0, h));
            return Round(m, cut ?? hex, 12, 1, true, null, 0, 360, new Vector2(0, -h), new Vector2(radius, -h));
        }

        /// <summary>A log as it grew: a little bent, thicker at one end, with knots and bare places without bark. The cut ends show the rings and a crack.</summary>
        public Sculpt Log(Matrix4x4 m, float radius, float length, string hex, Sculpt ends, string cut, int rows = 12, int sides = 16)
        {
            float h = length / 2, thin = R(0.84f, 0.96f), bend = R(0.01f, 0.035f) * length, way = R(0, 6.3f), own = R(0, 90), slant = R(-0.05f, 0.05f); var knots = new Vector3[rows > 6 ? 4 : 1]; for (int i = 0; i < knots.Length; i++) knots[i] = new Vector3(R(-0.85f, 0.85f) * h, R(0, 6.3f), R(0.1f, 0.26f) * radius);
            // Where the skin is: a goes around, y along.
            Vector3 At1(float y, float a, float k = 1)
            {
                float u = y / h, r = radius * Mathf.Lerp(1, thin, u * 0.5f + 0.5f) * (1 + 0.05f * Mathf.Sin(a * 2 + own + u) + 0.035f * Mathf.Sin(a * 3 - own * 2 + u * 2.3f) + 0.025f * Mathf.Sin(a * 7 + u * 5 + own)); foreach (var q in knots) { float da = Mathf.DeltaAngle(a * Mathf.Rad2Deg, q.y * Mathf.Rad2Deg) * Mathf.Deg2Rad * radius, dy = y - q.x; r += q.z * Mathf.Exp(-(da * da + dy * dy) / (radius * radius * 0.07f)); }
                float off = bend * (1 - u * u); return new Vector3(Mathf.Sin(a) * r * k + Mathf.Sin(way) * off, y + Mathf.Sin(a) * r * k * slant * Mathf.Sign(y), Mathf.Cos(a) * r * k + Mathf.Cos(way) * off);
            }
            Color bare = Paint(cut) * 0.8f, grey = Paint("#857B6D");
            Net(m, hex, rows, sides, true, (r, i) => At1((r / (float)rows * 2 - 1) * h, i % sides * 2 * Mathf.PI / sides), (p, c) => { float a = Mathf.Atan2(p.x, p.z), gone = Mathf.PerlinNoise(p.y * 1.7f + own, Mathf.Sin(a) * 0.9f + 5 + own) * 0.75f + Mathf.PerlinNoise(p.y * 7 + own, a * 1.3f + 30) * 0.25f; var t = Color.Lerp(c, grey, Mathf.PerlinNoise(p.y * 3 + own, a + 60) * 0.5f); t = Color.Lerp(t, bare, Mathf.Clamp01((gone - 0.58f) * 14)); t.a = 0; return t; });
            int rings = rows > 6 ? 14 : 7; float crack = R(0, 6.3f);
            foreach (int s in new[] { -1, 1 })
                ends.Net(m, cut, rings, sides, true, (r, i) => { float k = s < 0 ? r / (float)rings : 1 - r / (float)rings; return At1(s * h, i % sides * 2 * Mathf.PI / sides, k) + Vector3.up * (s * 0.012f * (1 - k)); },
                    (p, c) => { var flat = new Vector2(p.x, p.z); float k = flat.magnitude / radius, a = Mathf.Atan2(p.x, p.z), wave = Mathf.Sin(k * rings * 1.55f + own); var t = Tone(c, 0.86f + 0.16f * wave - 0.2f * Mathf.Clamp01(1 - k * 6) + 0.08f * Mathf.Sin(a * 5 + own)); t = Color.Lerp(t, grey, 0.3f * Mathf.PerlinNoise(p.x * 9 + own, p.z * 9)); if (k > 0.86f) t = Tone(t, 0.5f); float off = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, (crack + s) * Mathf.Rad2Deg)); if (off < 200f / sides && k > 0.1f) t = Tone(t, 0.3f); t.a = 0; return t; });
            return this;
        }

        /// <summary>A whole sheet of long hair: the hairs run from row to row, side by side without gaps, and end one by one at the lower edge. Several sheets lie over one another.</summary>
        public Sculpt Veil(string hex, int rows, int cols, Func<int, int, Vector3> at, Func<int, int, Vector3> normal, float tone = 1)
        {
            var col = Tone(Paint(hex), tone); int first = v.Count; float shift = 500 + R(0, 9), gone = 0;
            for (int i = 0; i <= cols; i++)
            {
                if (i > 0) gone += Mathf.Max((at(rows / 2, i) - at(rows / 2, i - 1)).magnitude, 0.002f);
                for (int r = 0; r <= rows; r++) { v.Add(at(r, i)); n.Add(One(normal(r, i))); c.Add(col); uv.Add(new Vector2(gone + shift, 0.3f * r / rows)); }
            }
            // The sheet must face the way its normals look, otherwise it is lit from inside and turns black.
            float faces = 0; for (int i = 0; i < cols; i++) { int a = first + i * (rows + 1) + rows / 2, b = a + rows + 1; faces += Vector3.Dot(Vector3.Cross(v[b] - v[a], v[b + 1] - v[a]).normalized, n[a]); }
            for (int i = 0; i < cols; i++) for (int r = 0; r < rows; r++) { int a = first + i * (rows + 1) + r, b = a + rows + 1; if (faces < 0) { t.Add(a); t.Add(b + 1); t.Add(b); t.Add(a); t.Add(a + 1); t.Add(b + 1); } else { t.Add(a); t.Add(b); t.Add(b + 1); t.Add(a); t.Add(b + 1); t.Add(a + 1); } }
            return this;
        }

        /// <summary>A boulder with flat chips, lighter on top.</summary>
        public Sculpt Rock(Matrix4x4 m, Vector3 size, string hex, float rough = 0.2f, int rows = 4, int sides = 8)
        {
            var p = new Vector3[rows + 1, sides + 1]; float turn = R(0, 6);
            for (int r = 0; r <= rows; r++)
            {
                float a = Mathf.Lerp(-0.9f, Mathf.PI / 2, r / (float)rows), k0 = R(1 - rough, 1), wide = Mathf.Pow(Mathf.Max(0, Mathf.Cos(a)), 0.55f);
                for (int i = 0; i < sides; i++)
                {
                    float k = r == rows ? k0 : R(1 - rough, 1 + rough * 0.4f), b = turn + (i + (r % 2) * 0.5f) * 2 * Mathf.PI / sides;
                    // Square the ball a little: rocks are blocks, not eggs.
                    p[r, i] = Vector3.Scale(new Vector3(Mathf.Cos(b) * wide, Mathf.Sin(a), Mathf.Sin(b) * wide) * k, size);
                }
                p[r, sides] = p[r, 0];
            }
            var col = Paint(hex); var shift = new Vector2(R(0, 9), R(0, 9));
            for (int r = 0; r < rows; r++)
                for (int i = 0; i < sides; i++)
                {
                    var tone = Tone(col, Mathf.Lerp(0.82f, 1.2f, (r + 0.5f) / rows) * R(0.92f, 1.08f));
                    if (r < rows - 1) { Face(m, Vector3.zero, Vector3.up, shift, tone, p[r, i], p[r + 1, i], p[r + 1, i + 1], p[r, i + 1]); }
                    else Face(m, Vector3.zero, Vector3.up, shift, tone, p[r, i], p[r + 1, 0], p[r, i + 1]);
                }
            return this;
        }

        /// <summary>One leaf or blade: two sides folded along the middle, soft light from the given normal.</summary>
        public Sculpt Leaf(Vector3 root, Vector3 tip, float width, float fold, Vector3 normal, string dark, string light, float swayRoot = 0, float swayTip = 0, float belly = 0.45f)
        {
            var d = tip - root; var side = Vector3.Cross(d, Vector3.up); if (side.sqrMagnitude < 1e-5f) side = Vector3.right; side = side.normalized * width / 2;
            var mid = root + d * belly; var up = Vector3.Cross(side, d).normalized * fold;
            Color a = Paint(dark), b = Paint(light); float k = R(0.88f, 1.12f); a = Tone(a, k); b = Tone(b, k);
            a.a = swayRoot; b.a = swayTip; var m = Color.Lerp(a, b, 0.5f); var u = new Vector2(R(0, 9), R(0, 9));
            normal.Normalize();
            void T(Vector3 x, Vector3 y, Vector3 z, Color cx, Color cy, Color cz) => Tri(x, y, z, normal, normal, normal, cx, cy, cz,
                u + new Vector2(x.x + x.y, x.z), u + new Vector2(y.x + y.y, y.z), u + new Vector2(z.x + z.y, z.z));
            T(root, mid - side - up, mid, a, Tone(m, 0.9f), m); T(root, mid, mid + side - up, a, m, Tone(m, 1.1f));
            T(mid - side - up, tip, mid, Tone(m, 0.9f), b, m); T(mid, tip, mid + side - up, m, b, Tone(m, 1.1f));
            return this;
        }

        /// <summary>A thin flat leaf, half the cost of Leaf.</summary>
        public void Needle(Vector3 root, Vector3 tip, float width, Vector3 normal, string dark, string light, float swayRoot, float swayTip)
        {
            var d = tip - root; var side = Vector3.Cross(d, Vector3.up).normalized * width / 2; var mid = root + d * 0.4f;
            float k = R(0.82f, 1.15f); Color a = Tone(Paint(dark), k), b = Tone(Paint(light), k); a.a = swayRoot; b.a = swayTip; var m = Color.Lerp(a, b, 0.45f); normal.Normalize();
            var u = new Vector2(R(0, 9), R(0, 9)); Vector2 U(Vector3 p) => u + new Vector2(p.x + p.y, p.z);
            Tri(root, mid - side, mid + side, normal, normal, normal, a, m, m, U(root), U(mid - side), U(mid + side)); Tri(mid - side, tip, mid + side, normal, normal, normal, m, b, m, U(mid - side), U(tip), U(mid + side));
        }

        /// <summary>A painted plant or branch from the sheet Sprigs, grows from the root and bends down by droop. Dark at the root, light at the tip.</summary>
        public Sculpt Card(Sprig what, Vector3 root, Vector3 along, Vector3 side, float length, float width, Vector3 normal, float dark = 0.55f, float light = 1, float swayRoot = 0, float swayTip = 0.3f, float droop = 0, int steps = 2)
        {
            along.Normalize(); side = Vector3.ProjectOnPlane(side, along).normalized; normal.Normalize();
            float u0 = (int)what % 4 / 4f, v0 = (3 - (int)what / 4) / 4f, tone = R(0.86f, 1.12f), warm = R(0.94f, 1.06f); bool flip = R(0, 1) > 0.5f; int first = v.Count;
            for (int i = 0; i <= steps; i++)
                for (int s = 0; s < 2; s++)
                {
                    float k = i / (float)steps; var out1 = side * (s - 0.5f);
                    v.Add(root + along * length * k + out1 * width + Vector3.down * droop * length * k * k); n.Add((normal + out1 * 0.9f).normalized);
                    float shade = Mathf.Lerp(dark, light, k) * tone; c.Add(new Color(shade * warm, shade, shade / warm, Mathf.Lerp(swayRoot, swayTip, k)));
                    uv.Add(new Vector2(u0 + (flip ? 1 - s : s) / 4f, v0 + k / 4f));
                }
            for (int i = 0; i < steps; i++) { int a = first + i * 2; t.Add(a); t.Add(a + 2); t.Add(a + 1); t.Add(a + 1); t.Add(a + 2); t.Add(a + 3); }
            return this;
        }

        /// <summary>Unity turns very short vectors into zero, small parts need them.</summary>
        static Vector3 One(Vector3 a) { float len = Mathf.Sqrt(a.x * a.x + a.y * a.y + a.z * a.z); return len > 1e-18f ? a / len : Vector3.up; }

        /// <summary>A smooth skin over a net of points: rows from bottom to top, sides from left to right as seen from outside.</summary>
        public Sculpt Net(Matrix4x4 m, string hex, int rows, int sides, bool closed, Func<int, int, Vector3> at, Func<Vector3, Color, Color> paint = null)
        {
            var col = Tone(Paint(hex), R(0.96f, 1.04f)); float lap = R(0, 9), side = R(0, 9); int first = v.Count;
            var p = new Vector3[rows + 1, sides + 1];
            for (int r = 0; r <= rows; r++) for (int i = 0; i <= sides; i++) p[r, i] = at(r, i);
            float wide = 0; for (int i = 0; i < sides; i++) wide = Mathf.Max(wide, (p[rows / 2, i + 1] - p[rows / 2, i]).magnitude);
            var arc = new float[rows + 1]; for (int r = 1; r <= rows; r++) arc[r] = arc[r - 1] + (p[r, sides / 2] - p[r - 1, sides / 2]).magnitude; // a sail goes over the top, so it is measured along itself
            var turn = m.inverse.transpose;
            // Where a row shrinks into a point, the surface looks along the axis.
            Vector3 Lid(int r) { var sum = Vector3.zero; for (int i = 0; i < sides; i++) sum += Vector3.Cross(p[r, i] - p[r, 0], p[r, i + 1] - p[r, 0]); return sum; }
            for (int r = 0; r <= rows; r++)
                for (int i = 0; i <= sides; i++)
                {
                    Vector3 dx = p[r, i < sides ? i + 1 : closed ? 1 : i] - p[r, i > 0 ? i - 1 : closed ? sides - 1 : i], dy = p[Mathf.Min(r + 1, rows), i] - p[Mathf.Max(r - 1, 0), i];
                    var normal = Vector3.Cross(dx, dy);
                    if (normal.sqrMagnitude < 1e-20f) normal = r == 0 ? -Lid(1) : r == rows ? Lid(rows - 1) : Vector3.up;
                    v.Add(m.MultiplyPoint3x4(p[r, i])); n.Add(One(turn.MultiplyVector(One(normal))));
                    var shade = paint != null ? paint(p[r, i], col) : col; if (paint == null) shade.a = 0; c.Add(shade);
                    uv.Add(kind is Kind.Gravel or Kind.Tin ? new Vector2(p[r, i].z + lap, p[r, i].x + side) : new Vector2(kind == Kind.Canvas ? arc[r] + lap : p[r, i].y + lap, i * wide + side));
                }
            for (int r = 0; r < rows; r++)
                for (int i = 0; i < sides; i++)
                {
                    int a = first + r * (sides + 1) + i, b = a + sides + 1;
                    t.Add(a); t.Add(b + 1); t.Add(b); t.Add(a); t.Add(a + 1); t.Add(b + 1);
                }
            return this;
        }

        /// <summary>A lock of long hair along a path. The picture of the hair cuts it into single hairs at the tip, see Cut in Painted.shader.</summary>
        public Sculpt Lock(Vector3[] path, Vector3[] outward, float width, string hex, int number, float thinner = 0.45f)
        {
            var col = Paint(hex); int last = path.Length - 1, first = v.Count;
            for (int i = 0; i <= last; i++)
            {
                float s = i / (float)last; var along = One(path[Mathf.Min(i + 1, last)] - path[Mathf.Max(i - 1, 0)]); var side = One(Vector3.Cross(along, outward[i])); var normal = One(Vector3.Cross(side, along)); float half = width * 0.5f * (1 - thinner * s) * Mathf.Min(1, 0.5f + s * 4);
                for (int k = -1; k <= 1; k++) { v.Add(path[i] + side * (k * half) + normal * (k == 0 ? half * 0.3f : 0)); n.Add(One(normal + side * (k * 0.3f))); c.Add(col); uv.Add(new Vector2(number * 0.037f + (k + 1) * 0.012f, 0.3f * s)); }
            }
            for (int i = 0; i < last; i++) for (int k = 0; k < 2; k++) { int a = first + i * 3 + k, b = a + 3; t.Add(a); t.Add(b + 1); t.Add(b); t.Add(a); t.Add(a + 1); t.Add(b + 1); }
            return this;
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Thin and small things: the shadow of the big thing they lie on is enough.</summary>
        public void Bare(string name, Transform parent, Vector3 at = default) => Put(name, parent, at).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        public GameObject Put(string name, Transform parent, Vector3 at = default)
        {
            var go = Shapes.Put(name, parent, ToMesh(name), kind);
            go.transform.localPosition = at;
            return go;
        }

        public static Matrix4x4 At(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0) =>
            Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), Vector3.one);
    }
}
