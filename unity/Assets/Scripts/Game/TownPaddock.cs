using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>The earth of the paddock. Horses stand here all day: a path is trodden along the fence, the place at the water is dug up, everything is full of hoof prints.</summary>
    public partial class Town
    {
        static Spot1 pen; static Spot1 Pen => pen ??= Near("paddock");
        /// <summary>Metres from the fence into the paddock.</summary>
        static float Within(float x, float z) => Mathf.Min(Pen.wide / 2 - Mathf.Abs(x - Pen.x), Pen.deep / 2 - Mathf.Abs(z - Pen.z));
        /// <summary>The coarse ground of the town goes down here, the fine one lies over it.</summary>
        static float Sunk(float x, float z) => Mathf.Clamp01(Within(x, z) - 0.2f) * 0.45f;
        static float Mire(float x, float z) { float dx = (x - Pen.x - 2.6f) / 1.9f, dz = (z - Pen.z - 2.6f) / 1.25f; return Mathf.Exp(-dx * dx - dz * dz); }

        /// <summary>The height a hoof finds: humps, hollows and the path along the fence.</summary>
        static float Soil(float x, float z)
        {
            float i = Within(x, z), y = High(x, z); if (i < -0.6f) return y; float k = Mathf.SmoothStep(0, 1, (i + 0.6f) / 1.3f), path = (i - 1.05f + Noise(x, z, 2.1f) * 0.6f) / 0.42f;
            return y + k * (Noise(x, z, 2.7f) * 0.46f + Noise(x, z, 1.15f) * 0.17f - 0.13f * Mathf.Exp(-path * path) - 0.11f * Mire(x, z));
        }

        /// <summary>The fine ground with the prints, tufts of grass that the horses have left, hay, stones and what horses leave behind. Gives the places of the tufts.</summary>
        List<Vector3> Trodden(Sculpt straw, Vector3 hay, Vector3 trough)
        {
            string[] dryer = { "#B89A50", "#C9AE62", "#9C8040", "#D8C07C" }; const float cell = 0.05f; var r = new System.Random(4401); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); float hx = Pen.wide / 2 + 0.75f, hz = Pen.deep / 2 + 0.75f; int nx = Mathf.RoundToInt(hx * 2 / cell) + 1, nz = Mathf.RoundToInt(hz * 2 / cell) + 1;
            // Prints go in trails: a horse has walked here, and here, and here again.
            var dents = new float[nx * nz]; void Print(float x, float z, float turn, float deep)
            {
                float s = Mathf.Sin(turn), c = Mathf.Cos(turn); int ci = Mathf.RoundToInt((x - Pen.x + hx) / cell), cj = Mathf.RoundToInt((z - Pen.z + hz) / cell);
                for (int j = cj - 4; j <= cj + 4; j++) for (int i = ci - 4; i <= ci + 4; i++) { if (i < 0 || j < 0 || i >= nx || j >= nz) continue; float dx = Pen.x - hx + i * cell - x, dz = Pen.z - hz + j * cell - z, u = dx * c - dz * s, v = dx * s + dz * c, q = Mathf.Sqrt(u * u + v * v * 0.8f), d = q < 0.065f ? -deep : q < 0.11f ? Mathf.Lerp(-deep, deep * 0.45f, (q - 0.065f) / 0.045f) : deep * 0.45f * Mathf.Clamp01((0.18f - q) / 0.07f); int k = j * nx + i; if (d < 0) dents[k] = Mathf.Min(dents[k], d); else if (dents[k] >= 0) dents[k] = Mathf.Max(dents[k], d); }
            }
            for (int t = 0; t < 46; t++)
            {
                bool round = t % 3 == 0; float x = Pen.x + R(-0.5f, 0.5f) * (Pen.wide - 1), z = Pen.z + R(-0.5f, 0.5f) * (Pen.deep - 1), a = R(0, 6.283f); if (t % 5 == 1) { x = Pen.x + 2.6f + R(-1.4f, 1.4f); z = Pen.z + 1.4f; a = R(-0.5f, 0.5f); }
                for (int n = 0; n < 15; n++)
                {
                    int side = n % 2 == 0 ? 1 : -1; if (Within(x, z) < 0.45f) { a = Mathf.Atan2(Pen.x - x, Pen.z - z) + R(-0.9f, 0.9f); } float wet = Mire(x, z); foreach (float more in new[] { 0, 0.14f }) Print(x + Mathf.Cos(a) * side * 0.14f + Mathf.Sin(a) * more + R(-0.03f, 0.03f), z - Mathf.Sin(a) * side * 0.14f + Mathf.Cos(a) * more, a + R(-0.2f, 0.2f), (0.038f + 0.028f * wet) * R(0.6f, 1.25f)); a += R(-0.22f, 0.22f) + (round ? 0.07f : 0); x += Mathf.Sin(a) * 0.58f; z += Mathf.Cos(a) * 0.58f;
                }
            }
            for (int i = 0; i < 90; i++) { float a = R(0, 6.283f), q = Mathf.Sqrt(R(0, 1)); Print(trough.x + Mathf.Sin(a) * q * 1.9f, trough.z - 1 + Mathf.Cos(a) * q * 1.1f, R(-0.7f, 0.7f), R(0.035f, 0.065f)); }
            var v = new Vector3[nx * nz]; var land = new Vector4[nx * nz]; var tri = new int[(nx - 1) * (nz - 1) * 6];
            for (int j = 0, k = 0; j < nz; j++) for (int i = 0; i < nx; i++, k++)
                {
                    float x = Pen.x - hx + i * cell, z = Pen.z - hz + j * cell, inside = Within(x, z), trail = (inside - 1.05f + Noise(x, z, 2.1f) * 0.6f) / 0.6f, mud = Mathf.Clamp01(Mathf.Max(Mire(x, z) * 1.35f, Mathf.Max(0, Noise(x, z, 3.3f) + 0.05f) * 2.6f) + 0.3f * Mathf.Exp(-trail * trail) + (dents[k] < -0.01f ? 0.28f : 0)) * Mathf.Clamp01(inside * 1.6f), far = ToStreet(x, z);
                    v[k] = new Vector3(x, Soil(x, z) + dents[k] * Mathf.Clamp01(inside + 0.5f) + Mathf.Lerp(-0.06f, 0.012f, Mathf.SmoothStep(0, 1, (inside + 0.72f) / 0.4f)) + 0.014f * (Mathf.PerlinNoise(x * 6.1f, z * 6.1f) - 0.5f), z); land[k] = new Vector4(Mathf.Lerp(far, 2.45f, mud), Mathf.Lerp(7, 2.45f, mud), Bare(x, z), Green(x, z));
                }
            for (int j = 0, q = 0; j < nz - 1; j++) for (int i = 0; i < nx - 1; i++) { int k = j * nx + i; tri[q++] = k; tri[q++] = k + nx; tri[q++] = k + 1; tri[q++] = k + 1; tri[q++] = k + nx; tri[q++] = k + nx + 1; }
            var mesh = new Mesh { name = "Земля загона", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, triangles = tri }; mesh.SetUVs(1, land); mesh.RecalculateNormals();
            // Outside the fence it is lit as the ground around it: no edge is seen.
            var lit = mesh.normals; for (int k = 0; k < v.Length; k++) { float x = v[k].x, z = v[k].z, own = Mathf.Clamp01((Within(x, z) + 0.45f) / 0.5f); if (own < 1) lit[k] = Vector3.Slerp(new Vector3(High(x - 1, z) - High(x + 1, z), 2, High(x, z - 1) - High(x, z + 1)).normalized, lit[k], own); } mesh.normals = lit;
            mesh.RecalculateBounds(); Shapes.Put("Земля загона", transform, mesh, Kind.Ground);

            Vector3 Lies(float x, float z) => new Vector3(x, Soil(x, z), z); var tufts = new List<Vector3>(); float e = Pen.wide / 2, d = Pen.deep / 2;
            for (int i = 0; i < 70; i++) { float along = R(0, 2 * (Pen.wide + Pen.deep)), off = R(-0.3f, 0.32f); var p = along < Pen.wide ? new Vector2(along - e, -d + off) : (along -= Pen.wide) < Pen.deep ? new Vector2(e - off, along - d) : (along -= Pen.deep) < Pen.wide ? new Vector2(e - along, d - off) : new Vector2(-e + off, d - along + Pen.wide); Plants.Grass(straw, Lies(Pen.x + p.x, Pen.z + p.y), R(0.35f, 0.75f), 5, i % 3 > 0); }
            for (int i = 0; tufts.Count < 9 && i < 200; i++) { var p = Lies(Pen.x + R(-0.5f, 0.5f) * (Pen.wide - 1.6f), Pen.z + R(-0.5f, 0.5f) * (Pen.deep - 1.4f)); if ((p - hay).magnitude < 2 || (p - trough).magnitude < 2.2f || tufts.Exists(t => (t - p).magnitude < 1.7f)) continue; tufts.Add(p); for (int q = 0; q < 4; q++) Plants.Grass(straw, Lies(p.x + R(-0.25f, 0.25f), p.z + R(-0.25f, 0.25f)), R(0.2f, 0.34f), 5, q == 0); }
            for (int i = 0; i < 260; i++) { bool near = i < 130; float a = R(0, 6.283f), q = near ? 0.6f + 1.5f * R(0, 1) * R(0, 1) : 0; var p = near ? Lies(hay.x + Mathf.Sin(a) * q, hay.z + Mathf.Cos(a) * q) : Lies(Pen.x + R(-0.5f, 0.5f) * Pen.wide, Pen.z + R(-0.5f, 0.5f) * Pen.deep); if (Within(p.x, p.z) < 0.1f) continue; var l = new Vector3(Mathf.Cos(a * 7), R(0, 0.12f), Mathf.Sin(a * 7)) * R(0.1f, 0.24f); straw.Leaf(p + Vector3.up * 0.025f, p + l + Vector3.up * 0.03f, 0.012f, 0.002f, Vector3.up, "#B89A50", "#D8C07C"); }
            for (int i = 0; i < 340; i++) { float a = R(0, 6.283f), q = Mathf.Sqrt(R(0, 1)) * 0.98f; var p = hay + new Vector3(Mathf.Sin(a) * 0.88f * q, 0.59f * Mathf.Sqrt(1 - q * q) + 0.01f, Mathf.Cos(a) * 0.78f * q); var l = new Vector3(R(-1, 1), R(-0.35f, 0.5f), R(-1, 1)).normalized * R(0.14f, 0.34f); straw.Leaf(p - l * 0.3f, p + l, 0.014f, 0.003f, Vector3.up, dryer[i % 4], "#E4D29A"); }
            var stone = new Sculpt(Kind.Stone, 4402); for (int i = 0; i < 46; i++) { var p = Lies(Pen.x + R(-0.5f, 0.5f) * (Pen.wide + 0.6f), Pen.z + R(-0.5f, 0.5f) * (Pen.deep + 0.6f)); float big = R(0.03f, 0.1f); stone.Rock(Matrix4x4.TRS(p, Quaternion.Euler(0, R(0, 360), 0), Vector3.one), new Vector3(big * 1.3f, big * 0.6f, big), stone.Pick("#9A8F82", "#A58B6E", "#7A7268"), 0.25f); } stone.Put("Камешки загона", transform);
            var dung = new Sculpt(Kind.Burlap, 4403); for (int i = 0; i < 6; i++) { var p = Lies(Pen.x + R(-0.4f, 0.4f) * Pen.wide, Pen.z + R(-0.4f, 0.4f) * Pen.deep); if ((p - trough).magnitude < 1.5f) continue; for (int q = 0; q < 9; q++) { float a = q * 2.4f, w = 0.035f * Mathf.Sqrt(q); dung.Rock(Matrix4x4.TRS(p + new Vector3(Mathf.Sin(a) * w, 0.03f + (q < 3 ? 0.035f : 0), Mathf.Cos(a) * w), Quaternion.Euler(0, a * 57, 0), Vector3.one), Vector3.one * R(0.04f, 0.055f), dung.Pick("#4A3A22", "#57452A", "#3E301C"), 0.15f); } } dung.Put("Навоз", transform);
            return tufts;
        }
    }
}
