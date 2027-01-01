using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>The spring comes out in a small cave at the foot of the rocks. The wall is really cut open, behind it there is a dark passage, around the mouth lie big stones, and a clear pool stands at the side.</summary>
    public static class Cave
    {
        const float Wide = 1.75f, Tall = 2.7f, Deep = 7;

        /// <param name="near">A point on the path in front of the rocks, the wall is looked for to the north of it.</param>
        /// <returns>The middle of the mouth on the ground.</returns>
        public static Vector3 Open(Transform parent, GameObject cliff, Vector3 near)
        {
            Physics.SyncTransforms(); float front = 1e9f;
            // The nearest part of the wall in front of a man.
            for (int i = -2; i <= 2; i++) for (float y = 0.5f; y < 2.6f; y += 0.7f)
                { var eye = parent.TransformPoint(new Vector3(near.x + i * 0.7f, Land.Height(near.x, near.z) + y, near.z)); if (Physics.Raycast(eye, parent.forward, out var hit, 20, 1 << Yard.Rocks)) front = Mathf.Min(front, parent.InverseTransformPoint(hit.point).z); }
            if (front > 1e8f) { Debug.LogError("CAVE: no wall"); return near; }
            float floor = Land.Height(near.x, front); var at = new Vector3(near.x, floor, front); var g = Shapes.Group("Пещерка", parent, at);
            bool Inside(Vector3 p, float more) { p -= at; return p.z < Deep - 0.5f && p.z > -3 && new Vector2(p.x / (Wide + more), Mathf.Max(0, p.y) / (Tall + more)).magnitude < 1; }

            // Cut the hole. The collider stays whole: nobody walks inside.
            var filter = cliff.GetComponent<MeshFilter>(); var mesh = Object.Instantiate(filter.sharedMesh); var v = mesh.vertices; var t = mesh.triangles; var left = new List<int>(); var to = parent.worldToLocalMatrix * cliff.transform.localToWorldMatrix;
            for (int i = 0; i < t.Length; i += 3) { var mid = to.MultiplyPoint3x4((v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3); if (!Inside(mid, 0)) { left.Add(t[i]); left.Add(t[i + 1]); left.Add(t[i + 2]); } }
            mesh.triangles = left.ToArray(); filter.sharedMesh = mesh;

            // The passage is seen from inside, so its net goes the other way round. It turns aside and ends in the dark.
            var hole = new Sculpt(Kind.Stone, 510); const int rows = 14, sides = 22;
            // The wall leans, so the passage begins at every side where the wall is.
            float Wall(float x, float y) => Physics.Raycast(parent.TransformPoint(at + new Vector3(x, y, -4)), parent.forward, out var wall, 9, 1 << Yard.Rocks) ? Mathf.Clamp(parent.InverseTransformPoint(wall.point).z - front, 0, 2.6f) : 0.3f;
            var starts = new float[sides]; for (int i = 0; i < sides; i++) { float a = -i * 2 * Mathf.PI / sides; starts[i] = Wall(Mathf.Cos(a) * Wide * 1.1f, Mathf.Max(0.2f, Mathf.Sin(a) * Tall * 1.1f)) + 0.15f; }
            hole.Net(Matrix4x4.identity, "#8E4E34", rows, sides, true, (r, i) =>
            {
                float k = r / (float)rows, a = -i % sides * 2 * Mathf.PI / sides, z = Mathf.Lerp(starts[i % sides], Deep, k), size = r == rows ? 0 : Mathf.Lerp(1.12f, 0.7f, k); float rough = 0.86f + 0.34f * Mathf.PerlinNoise(Mathf.Cos(a) * 1.7f + 9, Mathf.Sin(a) * 1.7f + z * 0.9f + 4);
                float y = Mathf.Sin(a) * Tall * size * rough; return new Vector3(Mathf.Cos(a) * Wide * size * rough + k * k * 1.6f, y < 0 ? 0.02f + y * 0.02f : y, z);
            }, (p, c) => { float dark = Mathf.SmoothStep(1, 0, (p.z - 0.1f) / 2.9f); return new Color(c.r * dark + 0.004f, c.g * dark + 0.003f, c.b * dark + 0.003f, c.a); });
            var inner = new Material(Resources.Load<Material>("Look/ThingVein")); inner.SetFloat("_Glow", 0); hole.Put("Ход", g).GetComponent<Renderer>().sharedMaterial = inner;

            // Stones hide the cut and make the arch.
            var rim = new Sculpt(Kind.Stone, 511);
            for (int i = 0; i <= 15; i++)
            {
                float a = Mathf.Lerp(-0.06f, 1.06f, i / 15f) * Mathf.PI, far = rim.R(1, 1.16f), s = rim.R(0.42f, 0.7f) * (i % 4 == 1 ? 1.35f : 1); var p = new Vector3(Mathf.Cos(a) * Wide * far, Mathf.Max(0.1f, Mathf.Sin(a) * Tall * far), 0);
                p.z = Wall(p.x, p.y);
                rim.Rock(Matrix4x4.TRS(p, Quaternion.Euler(rim.R(-16, 16), rim.R(0, 360), rim.R(-16, 16)), Vector3.one), new Vector3(s * 1.15f, s, s * 1.1f), "#A8553A", 0.24f, 6, 11);
            }
            foreach (var (x, z, s) in new[] { (-2.9f, -0.5f, 0.8f), (-2.3f, -1.3f, 0.42f), (3.1f, -0.2f, 0.95f), (3.7f, -1.2f, 0.5f), (-3.7f, -1.1f, 0.35f) }) rim.Rock(Sculpt.At(x, Land.Height(at.x + x, at.z + z) - floor + s * 0.2f, z, 0, x * 70, 0), new Vector3(s * 1.2f, s, s), "#A8553A", 0.24f, 6, 11);
            rim.Put("Камни у входа", g).GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Look/ThingCliff");

            Pool(g, at);
            Shapes.Thing("Bucket", g, new Vector3(-0.75f, Land.Height(at.x - 0.75f, at.z - 1.5f) - floor, -1.5f), 40, 0.8f);
            return at;
        }

        /// <summary>Clear water in a ring of wet stones, fed by a thin thread from the rock.</summary>
        static void Pool(Transform g, Vector3 at)
        {
            Vector3 mid = new Vector3(1.75f, 0, -1.75f); float high = -9; const float r = 1.05f;
            for (int i = 0; i < 12; i++) { float h = Land.Height(at.x + mid.x + Mathf.Cos(i * 0.5236f) * r, at.z + mid.z + Mathf.Sin(i * 0.5236f) * r) - at.y; high = Mathf.Max(high, h); }
            float top = high + 0.1f; var ring = new Sculpt(Kind.Stone, 512);
            for (int i = 0; i < 15; i++) { float a = i * 0.4189f, s = ring.R(0.24f, 0.36f); float px = mid.x + Mathf.Cos(a) * (r + 0.12f), pz = mid.z + Mathf.Sin(a) * (r + 0.12f), foot = Land.Height(at.x + px, at.z + pz) - at.y - 0.1f, tall = Mathf.Max(0.22f, top + 0.06f - foot); ring.Rock(Sculpt.At(px, foot + tall * 0.4f, pz, 0, a * 57, 0), new Vector3(s, tall * 0.6f, s * 0.9f), ring.Pick("#7E766C", "#8C8378", "#6F675F"), 0.2f, 5, 9); }
            ring.Put("Края", g);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var flow = new List<Vector4>(); var t = new List<int>(); const int n = 10;
            for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++)
                {
                    float x = (i / (float)n * 2 - 1), z = (j / (float)n * 2 - 1); var p = new Vector2(x * Mathf.Sqrt(1 - z * z / 2), z * Mathf.Sqrt(1 - x * x / 2)) * (r + 0.1f);
                    v.Add(new Vector3(mid.x + p.x, top, mid.z + p.y)); uv.Add(p); flow.Add(new Vector4(0, -1, 0.12f, 0)); if (i < n && j < n) { int k = j * (n + 1) + i; t.AddRange(new[] { k, k + n + 1, k + 1, k + 1, k + n + 1, k + n + 2 }); }
                }
            var mesh = new Mesh { name = "Родниковая вода" }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, flow); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var water = Shapes.Put("Родниковая вода", g, mesh, Kind.Water).GetComponent<Renderer>(); water.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
