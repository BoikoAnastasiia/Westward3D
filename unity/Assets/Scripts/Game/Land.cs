using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>The ground: where the paths, the grass and the stream are, and how high it lies.</summary>
    public static class Land
    {
        const float West = -75, East = 75, South = -60, North = 70, Step = 0.5f;
        static readonly Vector3 pond = new Vector3(15, 0, 30);

        public static readonly List<Vector3> Stream = Shapes.Smooth(new Vector3(76, 0, 9), new Vector3(56, 0, 4), new Vector3(38, 0, 1.5f), new Vector3(28.5f, 0, -2), new Vector3(24, 0, -8.5f),
            new Vector3(18.5f, 0, -14.5f), new Vector3(15, 0, -25), new Vector3(9, 0, -46), new Vector3(6, 0, -62));
        static readonly List<Vector3>[] paths =
        {
            Shapes.Smooth(new Vector3(-1.4f, 0, -5.2f), new Vector3(4.4f, 0, -2.9f), new Vector3(9.8f, 0, 1), new Vector3(12, 0, 8), new Vector3(12, 0, 22), new Vector3(13.6f, 0, 27)),
            Shapes.Smooth(new Vector3(-9, 0, -1.9f), new Vector3(-4.2f, 0, -2.6f), new Vector3(-0.8f, 0, -6.4f), new Vector3(0.2f, 0, -11), new Vector3(0.6f, 0, -16), new Vector3(-1, 0, -30), new Vector3(2, 0, -62)),
            Shapes.Smooth(new Vector3(-8, 0, -1.6f), new Vector3(-19, 0, -2.2f), new Vector3(-40, 0, -4), new Vector3(-76, 0, -1)),
        };

        static float Far(List<Vector3> line, float x, float z)
        {
            float best = 1e9f;
            for (int i = 0; i < line.Count - 1; i++)
            {
                float ax = line[i].x, az = line[i].z, dx = line[i + 1].x - ax, dz = line[i + 1].z - az;
                float k = Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz)); dx = ax + dx * k - x; dz = az + dz * k - z;
                best = Mathf.Min(best, dx * dx + dz * dz);
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>The bank is uneven: here it comes nearer, there it goes back.</summary>
        public static float ToStream(float x, float z) => (Mathf.PerlinNoise(x * 0.23f + 17, z * 0.23f + 51) - 0.5f) * 1.5f + (Mathf.PerlinNoise(x * 0.9f + 7, z * 0.9f + 3) - 0.5f) * 0.4f + Mathf.Min(Far(Stream, x, z), Mathf.Sqrt((x - pond.x) * (x - pond.x) + (z - pond.z) * (z - pond.z)) + 0.9f);
        public static float ToPath(float x, float z) => Mathf.Min(Far(paths[0], x, z), Mathf.Min(Far(paths[1], x, z), Far(paths[2], x, z)));

        /// <summary>Below zero inside the trodden yard and around the house.</summary>
        public static float ToYard(float x, float z)
        {
            float yard = Mathf.Sqrt((x - 0.5f) * (x - 0.5f) + (z + 1) * (z + 1) * 1.7f) - 7.6f + (Mathf.PerlinNoise(x * 0.23f + 31, z * 0.23f + 11) - 0.5f) * 6;
            float hx = Mathf.Max(0, Mathf.Abs(x) - 9), hz = Mathf.Max(0, Mathf.Abs(z - 12.5f) - 6.5f);
            return Mathf.Min(yard, Mathf.Sqrt(hx * hx + hz * hz) - 0.9f);
        }

        /// <summary>0 bare earth, 1 thick grass, in big soft patches.</summary>
        public static float Grass(float x, float z)
        {
            float p = Mathf.PerlinNoise(x * 0.085f + 40, z * 0.085f + 70) * 0.75f + Mathf.PerlinNoise(x * 0.27f + 9, z * 0.27f + 3) * 0.35f;
            float woods = Mathf.InverseLerp(-14, -30, x) * 0.3f, dry = Mathf.InverseLerp(18, 32, x) * Mathf.InverseLerp(4, 12, z) * 0.45f;
            return Mathf.Clamp01(p + woods - dry + 0.04f);
        }

        public static float Height(float x, float z) => Height(x, z, ToStream(x, z));

        static float Height(float x, float z, float stream)
        {
            float away = Mathf.Max(Mathf.Abs(x) - 27, Mathf.Max(z - 36, -z - 24)), far = Mathf.Clamp01(away / 14) * Mathf.Clamp01((stream - 3) / 8);
            float waves = (Mathf.PerlinNoise(x * 0.06f + 5, z * 0.06f + 8) - 0.35f) * 4;
            return waves * far - 0.8f * Mathf.SmoothStep(0, 1, (3.5f - stream) / 2);
        }

        public static void Build(Transform parent)
        {
            int nx = Mathf.RoundToInt((East - West) / Step) + 1, nz = Mathf.RoundToInt((North - South) / Step) + 1;
            var v = new Vector3[nx * nz]; var land = new Vector4[nx * nz]; var t = new int[(nx - 1) * (nz - 1) * 6];
            for (int j = 0, k = 0; j < nz; j++)
                for (int i = 0; i < nx; i++, k++)
                {
                    float x = West + i * Step, z = South + j * Step, s = ToStream(x, z);
                    v[k] = new Vector3(x, Height(x, z, s), z);
                    land[k] = new Vector4(ToPath(x, z), s, ToYard(x, z), Grass(x, z));
                }
            for (int j = 0, q = 0; j < nz - 1; j++)
                for (int i = 0; i < nx - 1; i++)
                {
                    int k = j * nx + i;
                    t[q++] = k; t[q++] = k + nx; t[q++] = k + 1; t[q++] = k + 1; t[q++] = k + nx; t[q++] = k + nx + 1;
                }
            var mesh = new Mesh { name = "Земля", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = v; mesh.SetUVs(1, land); mesh.triangles = t;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Shapes.Put("Земля", parent, mesh, Kind.Ground);
            var floor = Shapes.Group("Пол", parent, new Vector3(0, -0.5f, 5)).gameObject.AddComponent<BoxCollider>();
            floor.size = new Vector3(150, 1, 130);
            Water(parent);
        }

        /// <summary>A band along the stream and a round of the spring. Where the water ends, the ground itself decides, see Water.shader.</summary>
        static void Water(Transform parent)
        {
            var v = new List<Vector3>(); var flow = new List<Vector4>(); var uv = new List<Vector2>(); var t = new List<int>();
            float along = 0; const float wide = 3.7f;
            for (int i = 0; i < Stream.Count; i++)
            {
                if (i > 0) along += (Stream[i] - Stream[i - 1]).magnitude;
                var f = (Stream[Mathf.Min(i + 1, Stream.Count - 1)] - Stream[Mathf.Max(i - 1, 0)]).normalized;
                for (int s = 0; s < 5; s++)
                {
                    float side = s / 2f - 1;
                    v.Add(Stream[i] + new Vector3(f.z, 0, -f.x) * (side * wide) + Vector3.up * -0.3f); flow.Add(new Vector4(f.x, f.z, 1 - side * side * 0.6f, 0)); uv.Add(new Vector2(along, -side * wide));
                }
                if (i > 0) for (int s = 0; s < 4; s++) { int k = (i - 1) * 5 + s; t.AddRange(new[] { k, k + 5, k + 1, k + 1, k + 5, k + 6 }); }
            }
            int mid = v.Count;
            v.Add(pond + Vector3.up * -0.25f); flow.Add(new Vector4(1, 0, 0.08f, 0)); uv.Add(Vector2.zero);
            for (int i = 0; i <= 20; i++)
            {
                float a = i * Mathf.PI / 10; var at = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2.9f;
                v.Add(pond + at + Vector3.up * -0.25f); flow.Add(new Vector4(1, 0, 0.08f, 0)); uv.Add(new Vector2(at.x, at.z));
                if (i > 0) t.AddRange(new[] { mid, mid + i + 1, mid + i });
            }
            var mesh = new Mesh { name = "Вода" };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, flow); mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Shapes.Put("Вода", parent, mesh, Kind.Water).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
