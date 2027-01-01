using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>How high one house is over every spot: where a bird can sit, a nest can lie and a cat can walk.</summary>
    public class Roof
    {
        public const float Cell = 0.25f, Lowest = 2.3f;
        readonly Dictionary<Vector2Int, float> top = new Dictionary<Vector2Int, float>();
        public float Peak { get; private set; }
        public Vector3 Middle { get; private set; }
        public readonly List<Vector3> Spots = new List<Vector3>();

        static Vector2Int Key(float x, float z) => new Vector2Int(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell));
        public bool High(float x, float z, out float y) => top.TryGetValue(Key(x, z), out y);

        public Roof(Transform on, Transform house)
        {
            float Lowest = Roof.Lowest + Mathf.Max(0, on.InverseTransformPoint(house.position).y); // a house on the hill starts higher
            foreach (var f in house.GetComponentsInChildren<MeshFilter>())
            {
                if (!f.sharedMesh || !f.sharedMesh.isReadable || f.GetComponent<Renderer>().bounds.max.y < Lowest) continue;
                var m = on.worldToLocalMatrix * f.transform.localToWorldMatrix; var v = System.Array.ConvertAll(f.sharedMesh.vertices, q => m.MultiplyPoint3x4(q)); var t = f.sharedMesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]]; if (a.y < Lowest && b.y < Lowest && c.y < Lowest) continue;
                    float area = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(area) < 1e-6f) continue;
                    int x0 = Mathf.CeilToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) / Cell - 0.5f), x1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) / Cell - 0.5f), z0 = Mathf.CeilToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z)) / Cell - 0.5f), z1 = Mathf.FloorToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z)) / Cell - 0.5f);
                    for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++)
                        {
                            float px = (x + 0.5f) * Cell, pz = (z + 0.5f) * Cell, u = ((b.z - c.z) * (px - c.x) + (c.x - b.x) * (pz - c.z)) / area, w = ((c.z - a.z) * (px - c.x) + (a.x - c.x) * (pz - c.z)) / area; if (u < 0 || w < 0 || u + w > 1) continue;
                            float y = u * a.y + w * b.y + (1 - u - w) * c.y; var key = new Vector2Int(x, z); if (y > Lowest && (!top.TryGetValue(key, out float was) || was < y)) top[key] = y;
                        }
                }
            }
            var sum = Vector3.zero; foreach (var (k, y) in top) { Peak = Mathf.Max(Peak, y); var p = new Vector3((k.x + 0.5f) * Cell, y, (k.y + 0.5f) * Cell); Spots.Add(p); sum += p; }
            if (Spots.Count > 0) Middle = sum / Spots.Count;
        }

        float Or(Vector3 p, int x, int z) => High(p.x + x * Cell, p.z + z * Cell, out float y) ? y : 0;
        /// <summary>The ridge and the upper edges: nothing is higher on two opposite sides.</summary>
        public bool Edge(Vector3 p) => p.y > Peak * 0.55f && (p.y >= Or(p, 2, 0) - 0.02f && p.y >= Or(p, -2, 0) - 0.02f || p.y >= Or(p, 0, 2) - 0.02f && p.y >= Or(p, 0, -2) - 0.02f);
        /// <summary>The biggest step to the spots around.</summary>
        public float Rough(Vector3 p) { float most = 0; for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) most = Mathf.Max(most, Mathf.Abs(Or(p, x, z) - p.y)); return most; }

        /// <summary>Can a cat walk straight from here to there without a jump and without an abyss?</summary>
        public bool Walks(Vector3 a, Vector3 b)
        {
            float last = a.y, far = new Vector2(b.x - a.x, b.z - a.z).magnitude; int n = Mathf.CeilToInt(far / 0.15f);
            for (int i = 1; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); if (!High(p.x, p.z, out float y) || Mathf.Abs(y - last) > 0.34f) return false; last = y; }
            return true;
        }
    }
}
