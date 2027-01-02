using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>What a thing is made of. Every kind has its own painted material in Resources/Look.</summary>
    public enum Kind { Plain, Wood, Bark, Stone, Brick, Leaf, Cloth, Metal, Glow, Ground, Water, Mud, Smoke, Skin, Hair, Leather, Soaked, Face, Planks, Rubble, Sprig, Marble, Fur, Feather, Peel, Tips, Burlap, Clay, Printed, Canvas, Hide, Painted, Rotten, Coat, Wool, Denim, Flowered, Checked, Striped, Boots, Old, OldBrick, Flesh, Soot, Iron, Meat, Fresh, FreshBrick, Shabby, Tin, Gravel }

    /// <summary>Single parts of the yard. Bigger things are put together by Sculpt.</summary>
    public static class Shapes
    {
        static readonly Dictionary<Kind, Material> looks = new Dictionary<Kind, Material>();
        static readonly HashSet<string> wood = new HashSet<string> { "#7A5A3C", "#B58A56", "#8A6238", "#8B6A48", "#6E5139", "#59412E", "#B08A5A", "#A07A4C", "#C79E68",
            "#857B6D", "#76695A", "#938877", "#A89A84", "#9A6B40", "#B9854F", "#5B3B26" };
        static readonly HashSet<string> stone = new HashSet<string> { "#9A8F82", "#8F857A", "#A79C8E", "#93897C", "#A98F68", "#B26B4A", "#9D8F80", "#A85F43", "#BE7550", "#A5583D", "#CB8A5E" };
        static readonly HashSet<string> metal = new HashSet<string> { "#4B4B4B", "#8A8F92", "#6F7478", "#3D3A38", "#55504C", "#C9CDCF", "#A9AEB1" };

        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        static Kind KindOf(string hex) => wood.Contains(hex) ? Kind.Wood : stone.Contains(hex) ? Kind.Stone : metal.Contains(hex) ? Kind.Metal
            : hex == "#FFD66B" || hex == "#FFD98A" ? Kind.Glow : Kind.Plain;

        public static Material Look(Kind kind)
        {
            if (looks.TryGetValue(kind, out var m) && m) return m;
            return looks[kind] = Resources.Load<Material>("Look/" + kind);
        }

        public static GameObject Put(string name, Transform parent, Mesh mesh, Kind kind)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<Renderer>().sharedMaterial = Look(kind);
            return go;
        }

        /// <summary>A scanned thing from Resources/Things with its own photo material.</summary>
        public static GameObject Thing(string name, Transform parent, Vector3 at, float turn = 0, float size = 1, float leanX = 0, float leanZ = 0)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); var t = go.transform;
            t.SetParent(parent, false); t.localPosition = at; t.localRotation = Quaternion.Euler(leanX, turn, leanZ); t.localScale = Vector3.one * size;
            go.GetComponent<MeshFilter>().sharedMesh = Resources.LoadAll<Mesh>("Things/" + name)[0];
            go.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Look/Thing" + name);
            return go;
        }

        static int seed = 100;

        public static GameObject Box(Transform p, Vector3 at, Vector3 size, string hex, float skew = 0) =>
            new Sculpt(KindOf(hex), seed++).Box(Matrix4x4.identity, size, hex, skew).Put("Box", p, at);

        public static GameObject Post(Transform p, Vector3 at, float width, float height, string hex, float taper = 1, string cut = null, Kind? kind = null) =>
            new Sculpt(kind ?? KindOf(hex), seed++).Post(Matrix4x4.identity, width / 2, height, hex, taper, cut).Put("Post", p, at);

        public static GameObject Ball(Transform p, Vector3 at, Vector3 size, string hex)
        {
            if (KindOf(hex) == Kind.Stone) return new Sculpt(Kind.Stone, seed++).Rock(Matrix4x4.identity, size / 2, hex).Put("Rock", p, at);
            var line = new Vector2[8];
            for (int i = 0; i < 8; i++) { float a = Mathf.Lerp(-Mathf.PI / 2, Mathf.PI / 2, i / 7f); line[i] = new Vector2(i % 7 == 0 ? 0 : Mathf.Cos(a) / 2, Mathf.Sin(a) / 2); }
            return new Sculpt(KindOf(hex), seed++).Round(Matrix4x4.Scale(size), hex, 14, line).Put("Ball", p, at);
        }

        public static Transform Group(string name, Transform parent, Vector3 at, float turn = 0)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0, turn, 0);
            return t;
        }

        static GameObject FromFaces(string name, Transform parent, Vector3 at, List<Vector3> v, string hex, Kind? kind = null)
        {
            var mesh = new Mesh { name = name };
            var tris = new int[v.Count]; var uv = new Vector2[v.Count]; var c = new Color[v.Count];
            var paint = Hex(hex).linear; paint.a = 0;
            for (int i = 0; i < tris.Length; i++) { tris[i] = i; c[i] = paint; }
            mesh.SetVertices(v);
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var n = mesh.normals;
            for (int i = 0; i < uv.Length; i++)
                uv[i] = Mathf.Abs(n[i].y) > 0.75f ? new Vector2(v[i].x, v[i].z) : Mathf.Abs(n[i].x) > Mathf.Abs(n[i].z) ? new Vector2(v[i].z, v[i].y) : new Vector2(v[i].x, v[i].y);
            mesh.uv = uv; mesh.colors = c;
            var go = Put(name, parent, mesh, kind ?? KindOf(hex));
            go.transform.localPosition = at;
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

        public static List<Vector3> Smooth(params Vector3[] points)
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
            return line;
        }

        /// <summary>A flat band through the points, smoothed: paths, the stream, the ring under a place.</summary>
        public static GameObject Band(Transform parent, float y, float width, string hex, params Vector3[] points)
        {
            var line = Smooth(points);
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
        public static GameObject Gable(Transform parent, Vector3 at, float thick, float depth, float height, string hex, Kind? kind = null)
        {
            float t = thick / 2, d = depth / 2;
            Vector3 a = new Vector3(-t, 0, -d), b = new Vector3(-t, 0, d), c = new Vector3(-t, height, 0);
            Vector3 e = new Vector3(t, 0, -d), f = new Vector3(t, 0, d), g = new Vector3(t, height, 0);
            return FromFaces("Gable", parent, at, new List<Vector3> { a, b, c, e, g, f, a, c, g, a, g, e, b, f, g, b, g, c }, hex, kind);
        }
    }
}
