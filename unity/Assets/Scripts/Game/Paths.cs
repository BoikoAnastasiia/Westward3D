using System;
using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>Finds the way over the yard around the house, the fences and the trees. One cell is half a metre.</summary>
    public class Paths
    {
        const float Step = 0.5f;
        readonly float West, South; readonly int W, H;
        readonly bool[] shut;
        /// <summary>Cells next to something: one may pass, but better a little further away.</summary>
        readonly bool[] tight;
        /// <summary>How high the earth is here: people, cats and carts stand on it.</summary>
        public readonly Func<float, float, float> Ground;

        /// <summary>The yard of the ranch by default, a town brings its own size and its own hills.</summary>
        public Paths(float west = -66, float south = -72, float east = 50, float north = 36, Func<float, float, float> ground = null)
        {
            West = west; South = south; W = Mathf.RoundToInt((east - west) / Step) + 1; H = Mathf.RoundToInt((north - south) / Step) + 1; Ground = ground ?? Land.Height; shut = new bool[W * H]; tight = new bool[W * H];
            if (cost.Length < W * H) { cost = new int[W * H]; prev = new int[W * H]; done = new bool[W * H]; }
        }

        Vector3 At(int k) => new Vector3(West + k % W * Step, 0, South + k / W * Step);
        int Cell(Vector3 p) => Mathf.Clamp(Mathf.RoundToInt((p.z - South) / Step), 0, H - 1) * W + Mathf.Clamp(Mathf.RoundToInt((p.x - West) / Step), 0, W - 1);
        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        static int[] cost = new int[0], prev = new int[0]; static bool[] done = new bool[0]; static readonly List<List<int>> waves = new List<List<int>>();

        public bool Free(Vector3 p) => !shut[Cell(p)];
        public bool Knows(Vector3 p) => p.x >= West && p.x <= West + (W - 1) * Step && p.z >= South && p.z <= South + (H - 1) * Step;

        public void Shut(Func<Vector3, float> distance, float near)
        {
            for (int k = 0; k < shut.Length; k++) { float d = distance(At(k)); if (d < near) shut[k] = true; if (d < near + 0.45f) tight[k] = true; }
        }
        public void ShutLine(Vector3 a, Vector3 b) => Shut(p => Flat(p, a + (b - a) * Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude)), 0.4f);
        public void ShutRound(Vector3 at, float radius) => Shut(p => Flat(p, at), radius);
        public void ShutBox(Vector3 at, float x, float z) => Shut(p => new Vector2(Mathf.Max(0, Mathf.Abs(p.x - at.x) - x), Mathf.Max(0, Mathf.Abs(p.z - at.z) - z)).magnitude, 0.35f);

        /// <summary>Everything that stands on the ground closes its cells by itself: stones, boxes, logs, posts. Nobody has to list them, so it will work in any village. Call it when all is built and nobody walks yet.</summary>
        public int Solid(Transform root, Func<float, float, float> ground)
        {
            const float low = 0.16f, high = 1.15f; int many = 0; var points = new List<Vector3>(); var tris = new List<int>();
            void Mark(Vector3 p)
            {
                if (!Knows(p)) return; int k = Cell(p); if (shut[k]) return; float y = p.y - ground(p.x, p.z); if (y < low || y > high) return; shut[k] = true; many++;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++) { int x = k % W + dx, z = k / W + dz; if (x >= 0 && x < W && z >= 0 && z < H) tight[z * W + x] = true; }
            }
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var r = f.GetComponent<Renderer>(); var mesh = f.sharedMesh; if (!r || !mesh || !r.sharedMaterial || f.GetComponentInParent<Hen>(true)) continue; string look = r.sharedMaterial.name;
                if (look.StartsWith("Ground") || look.StartsWith("Leaf") || look.StartsWith("Sprig") || look.StartsWith("Water") || look.StartsWith("Mud") || look.StartsWith("Smoke")) continue;
                var m = root.worldToLocalMatrix * f.transform.localToWorldMatrix;
                if (!mesh.isReadable) { var b = mesh.bounds; for (float x = 0; x <= 1; x += 0.25f) for (float z = 0; z <= 1; z += 0.25f) Mark(m.MultiplyPoint3x4(new Vector3(Mathf.Lerp(b.min.x, b.max.x, x), b.center.y, Mathf.Lerp(b.min.z, b.max.z, z)))); continue; }
                mesh.GetVertices(points); for (int i = 0; i < points.Count; i++) points[i] = m.MultiplyPoint3x4(points[i]);
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    mesh.GetTriangles(tris, s);
                    for (int i = 0; i < tris.Count; i += 3)
                    {
                        Vector3 a = points[tris[i]], b = points[tris[i + 1]], c = points[tris[i + 2]]; float long1 = Mathf.Max((a - b).sqrMagnitude, Mathf.Max((b - c).sqrMagnitude, (c - a).sqrMagnitude)); if (long1 < 0.06f) { Mark(a); continue; }
                        if (Mathf.Min(a.y, Mathf.Min(b.y, c.y)) > ground(a.x, a.z) + high + 1) continue; int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((a - b).magnitude, Mathf.Max((b - c).magnitude, (c - a).magnitude)) / 0.3f), 1, 40); for (int u = 0; u <= n; u++) for (int v = 0; v <= n - u; v++) Mark(a + (b - a) * (u / (float)n) + (c - a) * (v / (float)n));
                    }
                }
            }
            return many;
        }

        /// <summary>The shortest way to any point whose distance to the goal is between the two numbers. It looks towards the goal first, so a long way costs no more than a short one.</summary>
        public List<Vector3> Find(Vector3 from, Vector3 to, float atLeast, float atMost, Func<Vector3, bool> busy = null)
        {
            foreach (var old in waves) old?.Clear(); int used = 0; // the same lists every time: new ones made the picture stumble
            for (int k = 0; k < shut.Length; k++) cost[k] = int.MaxValue;
            int Left(int k) => (int)(Mathf.Max(0, Flat(At(k), to) - atMost) * (9.8f / Step));
            void Reach(int k, int c, int by)
            {
                if (c >= cost[k]) return;
                cost[k] = c; prev[k] = by; int f = c + Left(k); done[k] = false;
                while (waves.Count <= f) waves.Add(null);
                (waves[f] ??= new List<int>()).Add(k); used = Mathf.Max(used, f + 1);
            }
            // A man may stand in a closed cell, for example on the log: step out first.
            int start = Cell(from), end = -1, nearest = start; float gap = float.MaxValue;
            Reach(start, 0, -1);
            for (int f = Left(start); f < used && end < 0; f++)
                for (int i = 0; waves[f] != null && i < waves[f].Count; i++)
                {
                    int k = waves[f][i], c = cost[k]; if (done[k]) continue; done[k] = true;
                    float d = Flat(At(k), to);
                    if (!shut[k] && d >= atLeast && (d <= atMost || d < gap - 0.01f) && (busy == null || !busy(At(k)))) { if (d <= atMost) { end = k; break; } gap = d; nearest = k; }
                    int x = k % W, z = k / W;
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if ((dx == 0 && dz == 0) || x + dx < 0 || x + dx >= W || z + dz < 0 || z + dz >= H) continue;
                            int n = k + dz * W + dx;
                            if (shut[n] && !(shut[k] && c < 80)) continue;
                            if (dx != 0 && dz != 0 && !shut[k] && (shut[k + dx] || shut[k + dz * W])) continue; // no corners
                            int next = c + (dx != 0 && dz != 0 ? 14 : 10) + (tight[n] ? 6 : 0); if (next < cost[n]) { Reach(n, next, k); if (next + Left(n) < f) waves[f].Add(n); }
                        }
                }
            if (end < 0) end = nearest;
            var cells = new List<Vector3>();
            for (int k = end; k >= 0; k = prev[k]) cells.Add(At(k));
            cells.Reverse();
            if (atMost < Step && !shut[Cell(to)] && Cell(to) == end) cells[cells.Count - 1] = new Vector3(to.x, 0, to.z);
            cells[0] = new Vector3(from.x, 0, from.z);
            // Pull the string tight: as far as one can see, and a little further behind a corner.
            var way = new List<Vector3>();
            for (int i = 0; i < cells.Count - 1;)
            {
                int far = i + 1;
                for (int j = i + 2; j < cells.Count && j <= far + 12; j++) if (Clear(cells[i], cells[j])) far = j;
                way.Add(cells[far]); i = far;
            }
            return way;
        }

        bool Clear(Vector3 a, Vector3 b)
        {
            int n = Mathf.CeilToInt(Flat(a, b) / 0.2f);
            for (int i = 1; i <= n; i++) if (shut[Cell(Vector3.Lerp(a, b, i / (float)n))]) return false;
            return true;
        }
    }
}
