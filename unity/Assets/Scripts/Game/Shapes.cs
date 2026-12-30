using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>Plain shapes for the rough yard. Blender models will replace them.</summary>
    public static class Shapes
    {
        static readonly Dictionary<Color, Material> paints = new Dictionary<Color, Material>();
        static Material paint;

        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        public static Material Paint(string hex)
        {
            var c = Hex(hex);
            if (paints.TryGetValue(c, out var m) && m) return m;
            if (!paint) paint = Resources.Load<Material>("Paint");
            m = new Material(paint) { color = c };
            m.SetColor("_BaseColor", c);
            return paints[c] = m;
        }

        public static GameObject Make(PrimitiveType type, Transform parent, Vector3 at, Vector3 size, string hex, bool solid = false)
        {
            var go = GameObject.CreatePrimitive(type);
            if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = Paint(hex);
            return go;
        }

        public static GameObject Box(Transform p, Vector3 at, Vector3 size, string hex) => Make(PrimitiveType.Cube, p, at, size, hex);
        /// <summary>size.y is the full height.</summary>
        public static GameObject Post(Transform p, Vector3 at, float width, float height, string hex) =>
            Make(PrimitiveType.Cylinder, p, at, new Vector3(width, height / 2, width), hex);
        public static GameObject Ball(Transform p, Vector3 at, Vector3 size, string hex) => Make(PrimitiveType.Sphere, p, at, size, hex);

        public static Transform Group(string name, Transform parent, Vector3 at, float turn = 0)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, turn, 0);
            return t;
        }

        static GameObject FromFaces(string name, Transform parent, Vector3 at, List<Vector3> v, string hex)
        {
            var mesh = new Mesh { name = name };
            var tris = new int[v.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            mesh.SetVertices(v);
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<Renderer>().sharedMaterial = Paint(hex);
            return go;
        }

        public static GameObject Cone(Transform parent, Vector3 at, float radius, float height, string hex, int sides = 9)
        {
            var v = new List<Vector3>();
            for (int i = 0; i < sides; i++)
            {
                Vector3 P(int k) => new Vector3(Mathf.Cos(k * 2 * Mathf.PI / sides) * radius, 0, Mathf.Sin(k * 2 * Mathf.PI / sides) * radius);
                v.AddRange(new[] { P(i), Vector3.up * height, P(i + 1), P(i), P(i + 1), Vector3.zero });
            }
            return FromFaces("Cone", parent, at, v, hex);
        }

        /// <summary>A rough prism: rocks, cliffs and, when almost flat, patches of ground.</summary>
        public static GameObject Lump(Transform parent, Vector3 at, float bottom, float top, float height, string hex, int seed, float rough = 0.18f, int sides = 9)
        {
            var rnd = new System.Random(seed);
            var low = new Vector3[sides]; var high = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i * 2 * Mathf.PI / sides, k = 1 + ((float)rnd.NextDouble() * 2 - 1) * rough;
                var way = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * k;
                low[i] = way * bottom;
                high[i] = way * top + Vector3.up * height * (1 + ((float)rnd.NextDouble() - 0.5f) * rough);
            }
            var v = new List<Vector3>();
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                v.AddRange(new[] { low[i], high[i], low[j], high[i], high[j], low[j], high[j], high[i], Vector3.up * height });
            }
            return FromFaces("Lump", parent, at, v, hex);
        }

        /// <summary>A flat band through the points, smoothed: paths, the stream, the ring under a place.</summary>
        public static GameObject Band(Transform parent, float y, float width, string hex, params Vector3[] points)
        {
            var line = new List<Vector3>();
            Vector3 P(int i) => points[Mathf.Clamp(i, 0, points.Length - 1)];
            for (int i = 0; i < points.Length - 1; i++)
                for (int s = 0; s < 8; s++)
                {
                    float t = s / 8f;
                    line.Add(0.5f * (2 * P(i) + (P(i + 1) - P(i - 1)) * t + (2 * P(i - 1) - 5 * P(i) + 4 * P(i + 1) - P(i + 2)) * t * t
                        + (3 * P(i) - P(i - 1) - 3 * P(i + 1) + P(i + 2)) * t * t * t));
                }
            line.Add(points[points.Length - 1]);
            var left = new Vector3[line.Count]; var right = new Vector3[line.Count];
            for (int i = 0; i < line.Count; i++)
            {
                var f = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
                var side = new Vector3(f.z, 0, -f.x) * width / 2;
                left[i] = line[i] - side; right[i] = line[i] + side;
            }
            var v = new List<Vector3>();
            for (int i = 0; i < line.Count - 1; i++) v.AddRange(new[] { left[i], left[i + 1], right[i + 1], left[i], right[i + 1], right[i] });
            return FromFaces("Band", parent, Vector3.up * y, v, hex);
        }

        public static GameObject Ring(Transform parent, Vector3 at, float radius, string hex)
        {
            var p = new Vector3[17];
            for (int i = 0; i < p.Length; i++) p[i] = at + new Vector3(Mathf.Cos(i * Mathf.PI / 8), 0, Mathf.Sin(i * Mathf.PI / 8)) * radius;
            return Band(parent, 0.05f, 0.16f, hex, p);
        }

        /// <summary>A solid triangle along x, used for gables.</summary>
        public static GameObject Gable(Transform parent, Vector3 at, float thick, float depth, float height, string hex)
        {
            float t = thick / 2, d = depth / 2;
            Vector3 a = new Vector3(-t, 0, -d), b = new Vector3(-t, 0, d), c = new Vector3(-t, height, 0);
            Vector3 e = new Vector3(t, 0, -d), f = new Vector3(t, 0, d), g = new Vector3(t, height, 0);
            return FromFaces("Gable", parent, at, new List<Vector3> { a, b, c, e, g, f, a, c, g, a, g, e, b, f, g, b, g, c }, hex);
        }
    }
}
