using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Westward.Rules;

namespace Westward
{
    /// <summary>The river on the right of the town: comes down from the hills, bends by the last house of the main street and goes away to the east. Three people fish there. On the left end a field of corn.</summary>
    public partial class Town
    {
        /// <summary>x, height of the water, z. From the hills to the east.</summary>
        static readonly Vector3[] bends = { new Vector3(94, 11, 140), new Vector3(90, 9.5f, 118), new Vector3(86, 7.5f, 94), new Vector3(82, 5.4f, 72), new Vector3(82.5f, 4.2f, 54), new Vector3(80, 2.4f, 40), new Vector3(75.5f, 1.5f, 29), new Vector3(69.8f, 0.3f, 22.5f), new Vector3(67, -0.25f, 16.5f), new Vector3(70.4f, -0.35f, 11), new Vector3(79, -0.45f, 9), new Vector3(92, -0.6f, 10.5f), new Vector3(108, -0.8f, 12.5f), new Vector3(131, -1, 13.5f), new Vector3(150, -1.1f, 14) };
        static List<Vector3> course;
        static List<Vector3> Course
        {
            get
            {
                if (course != null) return course; course = new List<Vector3>();
                for (int i = 1; i < bends.Length - 2; i++) for (int k = 0; k < 8; k++) { float t = k / 8f; Vector3 a = bends[i - 1], b = bends[i], c = bends[i + 1], d = bends[i + 2], p = 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); p.y = Mathf.Lerp(b.y, c.y, t); course.Add(p); }
                return course;
            }
        }
        /// <summary>Metres to the middle of the river, and how high the water stands there.</summary>
        static (float far, float level) ToRiver(float x, float z)
        {
            if (x < 52) return (60, 0); float best = 1e9f, level = 0; var c = Course;
            for (int i = 0; i < c.Count - 1; i++) { float ax = c[i].x, az = c[i].z, dx = c[i + 1].x - ax, dz = c[i + 1].z - az, t = Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz)), ex = x - ax - dx * t, ez = z - az - dz * t, far = ex * ex + ez * ez; if (far < best) { best = far; level = Mathf.Lerp(c[i].y, c[i + 1].y, t); } }
            return (Mathf.Sqrt(best), level);
        }
        static float Banks(float x, float z, float y)
        {
            var (far, level) = ToRiver(x, z); if (far > 13) return y; far += Noise(x, z, 5) * 1.5f;
            float bed = level - 1.3f + 1.7f * Mathf.SmoothStep(0, 1, (far - 1.1f) / 4.2f); return Mathf.Lerp(bed, y, Mathf.SmoothStep(0, 1, (far - 4.2f) / 6));
        }

        readonly List<(Vector3 at, float turn, float seat, string from, bool woman)> anglers = new List<(Vector3, float, float, string, bool)>();
        void River()
        {
            var v = new List<Vector3>(); var flow = new List<Vector4>(); var uv = new List<Vector2>(); var t = new List<int>(); var c = Course; float along = 0; const float wide = 4.8f;
            for (int i = 0; i < c.Count; i++)
            {
                if (i > 0) along += (c[i] - c[i - 1]).magnitude; var f = c[Mathf.Min(i + 1, c.Count - 1)] - c[Mathf.Max(i - 1, 0)]; f.y = 0; f.Normalize();
                for (int s = 0; s < 5; s++) { float side = s / 2f - 1; v.Add(c[i] + new Vector3(f.z, 0, -f.x) * (side * wide)); flow.Add(new Vector4(f.x, f.z, 1 - side * side * 0.6f, 0)); uv.Add(new Vector2(along, -side * wide)); }
                if (i > 0) for (int s = 0; s < 4; s++) { int k = (i - 1) * 5 + s; t.AddRange(new[] { k, k + 5, k + 1, k + 1, k + 5, k + 6 }); }
            }
            var mesh = new Mesh { name = "Река" }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, flow); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); Shapes.Put("Река", transform, mesh, Kind.Water).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            paths.Shut(p => ToRiver(p.x, p.z).far, 4.4f);

            var stone = new Sculpt(Kind.Rubble, 801); var reed = new Sculpt(Kind.Leaf, 802); var wood = new Sculpt(Kind.Old, 803); var iron = new Sculpt(Kind.Iron, 804); string[] grey = { "#857E74", "#9A9184", "#6E675E", "#A08E78" };
            // Stones lie along the water, the biggest ones where it runs down the hill.
            for (int i = 0; i < 330; i++)
            {
                int k = stone.Pick(1, 2, 3) + (int)stone.R(0, c.Count - 6); var p = Vector3.Lerp(c[k], c[k + 1], stone.R(0, 1)); if (p.x > 112 || p.z > 104) continue; var f = (c[k + 1] - c[k]).normalized; bool steep = p.z > 19 && p.z < 31; float side = steep && i % 3 == 0 ? stone.R(-3, 3) : (i % 2 * 2 - 1) * stone.R(2.7f, 5.2f), big = Mathf.Pow(stone.R(0, 1), 3) * (steep ? 1 : 0.6f) + 0.14f;
                float x = p.x + f.z * side, z = p.z - f.x * side; if (Mathf.Abs(z - 17.5f) < 2 && x < 68) continue; stone.Rock(Sculpt.At(x, High(x, z) + big * 0.12f, z, stone.R(-12, 12), stone.R(0, 360)), new Vector3(big * stone.R(0.9f, 1.5f), big * stone.R(0.6f, 0.9f), big), stone.Pick(grey), 0.24f, 5, 9);
            }
            for (int i = 0; i < 150; i++)
            {
                int k = (int)reed.R(4, c.Count - 4); var p = Vector3.Lerp(c[k], c[k + 1], reed.R(0, 1)); if (p.x > 100 || Puffs(p.x, p.z) < 0) continue; var f = (c[k + 1] - c[k]).normalized; float side = (i % 2 * 2 - 1) * reed.R(3.4f, 4.5f), x = p.x + f.z * side, z = p.z - f.x * side; if (Mathf.Abs(z - 17.5f) < 1.6f && x < 68) continue;
                var root = On(x, z); int many = 7 + i % 5; for (int q = 0; q < many; q++) { float a = reed.R(0, 6.28f), lean = reed.R(0.08f, 0.5f), tall = reed.R(0.8f, 1.7f); var at = root + new Vector3(reed.R(-0.3f, 0.3f), -0.05f, reed.R(-0.3f, 0.3f)); reed.Leaf(at, at + new Vector3(Mathf.Cos(a) * lean, tall, Mathf.Sin(a) * lean), 0.05f, 0.015f, Vector3.up, "#56662F", reed.Pick("#9CA356", "#B0A560", "#869A4C"), 0, 0.5f); }
            }
            // A landing of old boards, a boat tied to it.
            {
                const float z = 17.5f; float deck = ToRiver(66, z).level + 0.42f, x = 62.4f; for (; x < 67; x += wood.R(0.2f, 0.27f)) if (wood.R(0, 1) > 0.05f) wood.Box(Sculpt.At(x, deck + wood.R(-0.012f, 0.012f), z + wood.R(-0.06f, 0.06f), 0, wood.R(-2, 2), wood.R(-1, 1)), new Vector3(0.21f, 0.05f, 1.7f), wood.Pick("#857B6D", "#938877", "#7A6650"), 0.01f, -1, Vector3.forward);
                foreach (int s in new[] { -1, 1 }) { wood.Box(Sculpt.At(64.7f, deck - 0.09f, z + s * 0.6f), new Vector3(4.7f, 0.12f, 0.12f), "#6E5139"); for (int i = 0; i < 3; i++) wood.Post(Sculpt.At(63 + i * 1.8f, deck - 0.55f + (i == 2 ? 0.35f : 0), z + s * 0.82f, wood.R(-4, 4), 0, wood.R(-4, 4)), 0.085f, i == 2 ? 2.1f : 1.5f, "#6E5A44"); }
                Plot1(new Vector3(64.5f, 0, z), 5, -1, 1); anglers.Add((new Vector3(66.3f, deck + 0.03f, z + 0.15f), 74, 0.44f, "african_american", false)); Shapes.Thing("Bucket", transform, new Vector3(65.5f, deck + 0.03f, z - 0.5f), 40, 0.8f); wood.Box(Sculpt.At(66.22f, deck + 0.23f, z + 0.13f, 0, 70), new Vector3(0.5f, 0.42f, 0.4f), "#8B6A48", 0.01f);
                var boat = Matrix4x4.TRS(new Vector3(66.1f, deck - 0.5f, z - 2.1f), Quaternion.Euler(1, 76, 3), Vector3.one); Vector3 Hull(int r, int k, float thin) { float u = r / 14f * 2 - 1, a = (k / 10f - 0.5f) * Mathf.PI, beam = (0.62f - thin) * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(u), 2.6f)), 0.7f); return new Vector3(Mathf.Sin(a) * beam, 0.5f + 0.14f * u * u - (0.52f - thin) * Mathf.Pow(Mathf.Max(0, Mathf.Cos(a)), 0.55f) * (1 - 0.35f * u * u * u * u), u * (1.75f - thin)); }
                wood.Net(boat, "#5E7486", 14, 10, false, (r, k) => Hull(r, k, 0)); wood.Net(boat, "#8B7B66", 14, 10, false, (r, k) => Hull(r, 10 - k, 0.035f)); foreach (float at in new[] { -0.75f, 0.35f }) wood.Box(boat * Sculpt.At(0, 0.36f, at), new Vector3(1.06f, 0.04f, 0.26f), "#857B6D"); foreach (int s in new[] { -1, 1 }) { wood.Post(boat * Sculpt.At(s * 0.2f, 0.45f, 0.1f, 84, s * 4), 0.022f, 2.1f, "#B9854F"); wood.Box(boat * Sculpt.At(s * 0.27f, 0.5f, 1.05f, 6, s * 4), new Vector3(0.13f, 0.02f, 0.5f), "#B9854F"); }
            }
            // Two more on the other bank, where it is quiet.
            { var at = On(75.4f, 15.3f); anglers.Add((at, 196, 0, "mexican", false)); var b = On(80.6f, 14); anglers.Add((b, 172, 0.42f, "scandinavian", false)); stone.Rock(Sculpt.At(b.x, b.y + 0.12f, b.z + 0.16f, 0, 8), new Vector3(0.74f, 0.5f, 0.5f), "#8C8478", 0.12f, 6, 11); Shapes.Thing("Bucket", transform, On(76.1f, 15.5f), 10, 0.85f); foreach (var p in new[] { at, b }) Plot1(p, 1.6f, -0.9f, 0.9f); }
            stone.Put("Камни у реки", transform); reed.Put("Камыш", transform); wood.Put("Причал и лодка", transform); if (!iron.Empty) iron.Put("Железо у реки", transform);
            foreach (var (x, z, s, k) in new[] { (62.3f, 11.6f, 0.9f, 0), (76.4f, 20.6f, 1.05f, 1), (84.4f, 17.5f, 1, 2), (64.5f, 27.4f, 0.95f, 1), (88.5f, 4.4f, 0.95f, 0), (91, 21, 1.1f, 2), (75.6f, 48, 0.9f, 1) }) if (k == 0) Plants.Aspen(transform, On(x, z), s, k + 5); else if (k == 1) Plants.Cottonwood(transform, On(x, z), s, k + 2); else Plants.Juniper(transform, On(x, z), s, k);
        }
        static float Puffs(float x, float z) => Mathf.PerlinNoise(x / 6 + 3, z / 6 + 8) - 0.42f;

        /// <summary>Corn on the left end of the town, a scarecrow over it and an old fence.</summary>
        void Corn()
        {
            var soil = new Sculpt(Kind.Plain, 811); var leaf = new Sculpt(Kind.Leaf, 812); var wood = new Sculpt(Kind.Old, 813); var cloth = new Sculpt(Kind.Canvas, 814); var straw = new Sculpt(Kind.Leaf, 815); const float cx = -71.5f, cz = -13.4f;
            Plot1(new Vector3(cx, 0, cz), 15.4f, -6.8f, 6.8f);
            for (int r = 0; r < 9; r++)
            {
                float z = cz - 5.6f + r * 1.4f; soil.Net(Matrix4x4.identity, "#5E3E2A", 44, 6, false, (i, k) => { float q = k / 6f * Mathf.PI, x = cx + (i / 44f - 0.5f) * 14.4f, zz = z + 0.18f * Mathf.Sin(x * 0.5f + r); return new Vector3(x, High(x, zz) + Mathf.Sin(q) * (0.19f + 0.05f * Mathf.Sin(x * 3 + r)) - 0.05f, zz - Mathf.Cos(q) * 0.46f); });
                for (int i = 0; i < 24; i++)
                {
                    if (leaf.R(0, 1) < 0.1f) continue; float x = cx - 7 + i * 0.6f + leaf.R(-0.12f, 0.12f), zz = z + 0.18f * Mathf.Sin(x * 0.5f + r) + leaf.R(-0.1f, 0.1f); if (Mathf.Abs(x - cx - 1.2f) < 0.7f && r == 4) continue; var at = On(x, zz); float tall = leaf.R(1.3f, 2.1f); bool dry = leaf.R(0, 1) < 0.25f; string dark = dry ? "#7A6A34" : "#4A652B", light = dry ? "#B8A35A" : "#8BA548";
                    leaf.Leaf(at, at + new Vector3(leaf.R(-0.1f, 0.1f), tall, leaf.R(-0.1f, 0.1f)), 0.05f, 0.03f, Vector3.forward, dark, light, 0, 0.35f); for (int k = 0; k < 7; k++) { float a = k * 2.5f + i, y = 0.25f + k * tall * 0.115f; leaf.Leaf(at + Vector3.up * y, at + new Vector3(Mathf.Cos(a) * 0.46f, y + 0.2f, Mathf.Sin(a) * 0.46f), 0.085f, 0.02f, Vector3.up, dark, light, 0.1f, 0.5f); }
                    for (int k = 0; k < 3; k++) { float a = k * 2.1f + i; leaf.Leaf(at + Vector3.up * tall, at + new Vector3(Mathf.Cos(a) * 0.12f, tall + 0.24f, Mathf.Sin(a) * 0.12f), 0.02f, 0.005f, Vector3.up, "#A08A4A", "#D8C07A", 0.35f, 0.5f); }
                }
            }
            {
                var m = Matrix4x4.TRS(On(cx + 1.2f, cz), Quaternion.Euler(2, 12, -4), Vector3.one); wood.Post(m * Sculpt.At(0, 1.2f, 0), 0.05f, 2.6f, "#7A6650"); wood.Post(m * Sculpt.At(0, 1.95f, 0, 0, 0, 86), 0.035f, 1.7f, "#857B6D");
                cloth.Net(m, "#7E4331", 8, 14, true, (r, k) => { float a = k / 14f * 2 * Mathf.PI, y = r / 8f, w = Mathf.Lerp(0.2f, 0.32f, y) * (1 + 0.14f * Mathf.Sin(a * 4 + y * 5) * y); return new Vector3(Mathf.Sin(a) * w * 1.25f, 2.06f - y * 0.95f, Mathf.Cos(a) * w * 0.75f); }); foreach (int s in new[] { -1, 1 }) { cloth.Net(m, "#7E4331", 5, 8, true, (r, k) => { float a = k / 8f * 2 * Mathf.PI, u = r / 5f, w = 0.11f + 0.05f * u; return new Vector3(s * (0.14f + u * 0.52f), 1.98f - 0.1f * u + Mathf.Cos(a) * w, Mathf.Sin(a * s) * w); }); for (int i = 0; i < 9; i++) straw.Leaf(m.MultiplyPoint3x4(new Vector3(s * 0.64f, 1.9f, 0)), m.MultiplyPoint3x4(new Vector3(s * 0.86f, 1.86f + straw.R(-0.12f, 0.12f), straw.R(-0.1f, 0.1f))), 0.02f, 0, Vector3.up, "#A8894A", "#DCC07A"); }
                cloth.Round(m * Sculpt.At(0, 2.1f, 0), "#C9B68E", 14, new Vector2(0.04f, 0), new Vector2(0.13f, 0.05f), new Vector2(0.16f, 0.17f), new Vector2(0.12f, 0.3f), new Vector2(0, 0.34f)); cloth.Round(m * Sculpt.At(0, 2.34f, 0, -6, 0, 5), "#8A6A3E", 18, new Vector2(0.34f, -0.01f), new Vector2(0.35f, 0.01f), new Vector2(0.16f, 0.03f), new Vector2(0.14f, 0.2f), new Vector2(0, 0.23f));
            }
            Rails(wood, new[] { new Vector2(-79.4f, -20.4f), new Vector2(-71, -20.9f), new Vector2(-63.6f, -20.3f), new Vector2(-63.3f, -13), new Vector2(-63.7f, -6.4f), new Vector2(-71.5f, -5.9f), new Vector2(-79.6f, -6.3f) }, false, 1.05f, 2, 97);
            soil.Put("Грядки кукурузы", transform); leaf.Put("Кукуруза", transform); wood.Put("Ограда поля", transform); cloth.Put("Пугало", transform); straw.Put("Солома пугала", transform); paths.ShutBox(new Vector3(cx, 0, cz), 8.2f, 7.2f);
        }

        /// <summary>A rail fence made by hand long ago: posts of any height lean where the earth let them, no two spans are as long, the rails hang, some have slipped down, some are gone, a few are mended with a fresh board.</summary>
        static void Rails(Sculpt s, Vector2[] line, bool closed, float high, int bars, int seed, string[] tones = null)
        {
            tones ??= new[] { "#857B6D", "#7A6650", "#938877", "#6E5A44" }; var posts = new List<(Vector3 at, Vector3 up, float tall)>(); int sides = closed ? line.Length : line.Length - 1;
            for (int q = 0; q < sides; q++)
            {
                Vector2 a = line[q], b = line[(q + 1) % line.Length]; float whole = (b - a).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(whole / 2.15f)); var side = new Vector2(-(b - a).y, (b - a).x) / whole;
                for (int i = 0; i < n + (!closed && q == sides - 1 ? 1 : 0); i++) { float u = (i + (i > 0 && i < n ? s.R(-0.2f, 0.2f) : 0)) / n; var p = Vector2.Lerp(a, b, u) + side * (i > 0 && i < n ? s.R(-0.17f, 0.17f) : 0); bool falls = s.R(0, 1) < 0.14f; posts.Add((On(p.x, p.y), Quaternion.Euler(s.R(-5, 5) * (falls ? 2.6f : 1), 0, s.R(-5, 5) * (falls ? 2.6f : 1)) * Vector3.up, high * s.R(0.88f, 1.22f))); }
            }
            foreach (var (at, up, tall) in posts) { float thick = s.R(0.07f, 0.115f); s.Post(Matrix4x4.TRS(at + up * (tall / 2 - 0.12f), Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, s.R(0, 90), 0), Vector3.one), thick, tall + 0.24f, s.Pick(tones), s.R(0.8f, 0.96f)); }
            for (int i = 0; i < posts.Count - (closed ? 0 : 1); i++)
            {
                var (p, up1, _) = posts[i]; var (q, up2, _) = posts[(i + 1) % posts.Count];
                for (int k = 0; k < bars; k++)
                {
                    float y = high * (k + 0.85f) / (bars + 0.15f), luck = s.R(0, 1); if (luck < 0.05f) continue; bool slipped = luck < 0.13f, mended = luck > 0.93f; Vector3 a = p + up1 * (y + s.R(-0.07f, 0.07f)), b = q + up2 * (y + s.R(-0.07f, 0.07f)), dir = (b - a).normalized, out1 = Vector3.Cross(Vector3.up, dir) * (k % 2 * 0.1f - 0.05f); a += out1 - dir * s.R(0.06f, 0.3f); b += out1 + dir * s.R(0.06f, 0.3f);
                    if (slipped) { if (i % 2 == 0) { b = q + Vector3.Cross(Vector3.up, dir) * 0.3f - dir * 0.2f; b.y = High(b.x, b.z) + 0.06f; } else { a = p + Vector3.Cross(Vector3.up, dir) * 0.3f + dir * 0.2f; a.y = High(a.x, a.z) + 0.06f; } }
                    if (mended) { s.Box(Matrix4x4.TRS((a + b) / 2, Quaternion.LookRotation(b - a), Vector3.one), new Vector3(0.04f, 0.15f, (b - a).magnitude), "#B08A5A", 0.008f, -1, Vector3.forward); continue; }
                    // In two pieces: an old rail is never straight.
                    float thick = s.R(0.038f, 0.06f); var mid = (a + b) / 2 + new Vector3(0, -s.R(0, 0.09f), 0) + Vector3.Cross(Vector3.up, dir) * s.R(-0.05f, 0.05f); string tone = s.Pick(tones); foreach (var (c, d) in new[] { (a, mid), (mid, b) }) s.Post(Matrix4x4.TRS((c + d) / 2, Quaternion.LookRotation(d - c) * Quaternion.Euler(90, 0, 0), Vector3.one), thick, (d - c).magnitude + 0.03f, tone, 0.97f);
                }
            }
        }
    }

    /// <summary>A man with a fishing rod: the line goes from its end to a float that dances on the water. Now and then he pulls it out and throws it again.</summary>
    public class Angler : MonoBehaviour
    {
        Transform rod, line, cork; float size, own, water; Vector3 spot; bool sits;
        public static void Make(Walker man, float seat, float water)
        {
            var a = man.gameObject.AddComponent<Angler>(); a.size = man.Who.Looks.Height * 1.05f; a.own = man.transform.localPosition.x * 1.7f; a.water = water; a.sits = seat > 0; var park = man.transform.parent;
            a.rod = Shapes.Group("Удочка", man.transform, Vector3.zero); a.rod.localScale = Vector3.one * a.size; var s = new Sculpt(Kind.Wood, 820); s.Post(Sculpt.At(0, 0, 1.4f, 90), 0.016f, 3.4f, "#B9854F", 0.35f); s.Put("Удилище", a.rod);
            a.line = Shapes.Group("Леска", park, Vector3.zero); var l = new Sculpt(Kind.Plain, 821); l.Box(Sculpt.At(0, 0, 0.5f), new Vector3(0.009f, 0.009f, 1), "#D8D2C0", 0, 0); l.Bare("Нить", a.line);
            a.cork = Shapes.Group("Поплавок", park, Vector3.zero); var c = new Sculpt(Kind.Painted, 822); c.Round(Sculpt.At(0, -0.05f, 0), "#B4493A", 8, new Vector2(0, 0), new Vector2(0.045f, 0.05f), new Vector2(0.02f, 0.11f), new Vector2(0, 0.14f)); c.Bare("Пробка", a.cork);
            a.spot = man.transform.localPosition + man.transform.localRotation * new Vector3(0.1f, 0, 3.9f);
        }
        /// <summary>How far the rod is lifted now, from 0 to 1.</summary>
        public static float Lift(float t) { float round = Mathf.Repeat(t, 23); return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(17, 18, round)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(21.5f, 20.5f, round)); }
        void LateUpdate()
        {
            float t = Time.time + own, up = Lift(t); rod.localPosition = Stance.Rod(sits) * size; rod.localRotation = Quaternion.Euler(-Mathf.Lerp(17, 52, up) + Mathf.Sin(t * 0.9f) * 1.2f, 4, 0);
            var park = transform.parent; Vector3 tip = park.InverseTransformPoint(rod.TransformPoint(new Vector3(0, 0, 3.08f))), low = spot; low.y = water + 0.02f * Mathf.Sin(t * 2.3f) + 0.012f * Mathf.Sin(t * 5.1f); var swing = tip + new Vector3(Mathf.Sin(t * 2.4f) * 0.25f, -1.7f, 0); var at = Vector3.Lerp(low, swing, up);
            cork.localPosition = at; line.localPosition = tip; line.localRotation = Quaternion.LookRotation(at - tip); line.localScale = new Vector3(1, 1, (at - tip).magnitude);
        }
    }

    public partial struct Stance
    {
        /// <summary>Where the right fist holds the rod.</summary>
        public static Vector3 Rod(bool sits) => sits ? V(0.07f, 0.78f, 0.36f) : V(0.1f, 1.06f, 0.33f);
        public static Stance Fish(float t, float seat, bool sits, Build b)
        {
            float up = Angler.Lift(t), breath = Wave(t, 1.3f); var p = sits ? Sit(seat, b) : Upright(b.Girth); var at = Rod(sits); at.z = Mathf.Max(at.z, b.Belly + 0.2f); var way = Quaternion.Euler(-Mathf.Lerp(17, 52, up), 4, 0) * front;
            p.Torso = V(sits ? 8 : 3, 0, 0) - V(up * 5, 0, 0); p.Chest = V((sits ? 8 : 4) + breath, 0, 0); p.Neck = V(6, Wave(t, 0.23f) * 5, 0); p.Head = V(6 - up * 10, Wave(t, 0.31f) * 12 * (1 - up), 0);
            p.ArmR = p.ArmR.Fist(Bone.Root, at, way, V(0.7f, -1, -0.3f)); p.ArmL = p.ArmL.Fist(Bone.Root, at - way * 0.24f + V(-0.02f, 0, 0), way, V(-0.7f, -1, -0.3f)); return p;
        }
        /// <summary>In a rocking chair: leans back, hands on its arms, the feet stay on the floor while the chair goes.</summary>
        public static Stance Rock(float t, float seat, float tilt, Build b)
        {
            float breath = Wave(t, 1.1f), nap = Soft(0.35f, 0.8f, Wave(t, 0.11f)); var p = Sit(seat, b); float sin = Mathf.Sin(tilt * Mathf.Deg2Rad); p.At.z = -0.05f; p.FootL.At = V(-0.14f, 0, 0.5f); p.FootR.At = V(0.14f, 0, 0.44f); p.FootL.At.y += 0.5f * sin; p.FootR.At.y += 0.44f * sin;
            p.Hips = V(-12, 0, 0); p.Torso = V(-3, 0, 0); p.Chest = V(4 + breath * 1.2f, 0, 0); p.Neck = V(7 + nap * 9, 0, 0); p.Head = V(6 - tilt * 0.6f + nap * 12, Wave(t, 0.27f) * 20 * (1 - nap), nap * 5);
            float wide = Mathf.Max(0.285f, b.Belly + 0.1f); p.ArmL = p.ArmL.To(Bone.Root, V(-wide, seat + 0.235f, 0.2f), V(-0.7f, -0.3f, -1), V(0.1f, -0.15f, 1), down, 26); p.ArmR = p.ArmR.To(Bone.Root, V(wide, seat + 0.235f, 0.2f), V(0.7f, -0.3f, -1), V(-0.1f, -0.15f, 1), down, 26); return p;
        }
    }
}
