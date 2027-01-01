using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Westward
{
    /// <summary>An animal from Resources/Animals, made by source/animals.py: one smooth skin over bones. The hair or the feathers lie on it as a painted sheet.</summary>
    public class Beast
    {
        /// <summary>What is the same for all animals of a kind.</summary>
        class Model { public Vector3[] P, N; public int[] T; public string[] Names; public Vector3[] Rest; public Color32[][] Coats; public readonly Dictionary<int, Mesh> Skins = new Dictionary<int, Mesh>(); public Vector4[] Place; public Vector2[] Way; public float[] Flow; public BoneWeight[] W; }
        static readonly Dictionary<string, Model> models = new Dictionary<string, Model>();

        readonly Model model; readonly Transform[] bones; readonly Transform root;
        public readonly SkinnedMeshRenderer Skin;

        /// <summary>A bone hangs on the one named in the list of parents, all others stand directly under the root.</summary>
        public Beast(Transform root, string name, Kind kind, int coat, params (string bone, string on)[] parents)
        {
            this.root = root; model = Read(name); coat %= model.Coats.Length; bones = new Transform[model.Names.Length]; var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++) { bones[i] = new GameObject(model.Names[i]).transform; bones[i].SetParent(root, false); bones[i].localPosition = model.Rest[i]; bind[i] = Matrix4x4.Translate(-model.Rest[i]); }
            foreach (var (bone, on) in parents) { int b = Id(bone), p = Id(on); bones[b].SetParent(bones[p], false); bones[b].localPosition = model.Rest[b] - model.Rest[p]; }
            if (!model.Skins.TryGetValue(coat, out var mesh) || !mesh)
            {
                var c = new Color[model.P.Length]; for (int i = 0; i < c.Length; i++) { c[i] = (Color)model.Coats[coat][i]; c[i] = new Color(Mathf.Pow(c[i].r, 2.2f), Mathf.Pow(c[i].g, 2.2f), Mathf.Pow(c[i].b, 2.2f), model.Flow[i]); }
                mesh = new Mesh { name = name + coat }; mesh.vertices = model.P; mesh.normals = model.N; mesh.colors = c; mesh.uv = model.Way; mesh.SetUVs(1, model.Place); mesh.boneWeights = model.W; mesh.bindposes = bind; mesh.triangles = model.T; mesh.RecalculateBounds(); model.Skins[coat] = mesh;
            }
            Skin = new GameObject("Шкура").AddComponent<SkinnedMeshRenderer>(); Skin.transform.SetParent(root, false); Skin.sharedMesh = mesh; Skin.bones = bones; Skin.sharedMaterial = Shapes.Look(kind); var box = mesh.bounds; box.Expand(box.size.magnitude * 0.3f); Skin.localBounds = box;
            float size = mesh.bounds.size.magnitude; Coarse.Add(root, new List<SkinnedMeshRenderer> { Skin }, Mathf.Max(5, size * 5.5f), size * 0.012f, size * 0.014f, size * 0.004f);
        }

        int Id(string bone) { int i = Array.IndexOf(model.Names, bone); if (i < 0) throw new ArgumentException("No bone " + bone); return i; }
        public Transform Bone(string name) => bones[Id(name)];
        /// <summary>Where the bone is on the animal at rest.</summary>
        public Vector3 Rest(string name) => model.Rest[Id(name)];

        /// <summary>How far the skin at rest goes from this point in every direction across the axis: for straps, belts and blankets that lie close.</summary>
        public float[] Ring(Vector3 mid, Vector3 axis, Vector3 right, int sides, float half, float most)
        {
            axis.Normalize(); right.Normalize(); var up = Vector3.Cross(axis, right); var far = new float[sides];
            foreach (var p in model.P) { var d = p - mid; if (Mathf.Abs(Vector3.Dot(d, axis)) > half) continue; float x = Vector3.Dot(d, right), y = Vector3.Dot(d, up), r = Mathf.Sqrt(x * x + y * y); if (r > most) continue; int k = Mathf.RoundToInt(Mathf.Atan2(y, x) / (2 * Mathf.PI) * sides); for (int j = -1; j <= 1; j++) { int q = ((k + j) % sides + sides) % sides; far[q] = Mathf.Max(far[q], r * (j == 0 ? 1 : 0.97f)); } }
            return far;
        }

        static Model Read(string name)
        {
            if (models.TryGetValue(name, out var m)) return m;
            using var f = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Animals/" + name).bytes)); int points = f.ReadInt32(), corners = f.ReadInt32(), bones = f.ReadInt32(), coats = f.ReadInt32();
            Vector3 V() => new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle()); T[] All<T>(int n, Func<T> one) { var a = new T[n]; for (int i = 0; i < n; i++) a[i] = one(); return a; }
            m = new Model { Names = new string[bones], Rest = new Vector3[bones] }; for (int i = 0; i < bones; i++) { m.Names[i] = System.Text.Encoding.UTF8.GetString(f.ReadBytes(f.ReadByte())); m.Rest[i] = V(); }
            m.P = All(points, V); m.N = All(points, V); var flow = All(points, () => new Vector2(f.ReadSingle(), f.ReadSingle())); var id = All(points * 4, f.ReadInt32); var w = All(points * 4, f.ReadSingle); m.T = All(corners, f.ReadInt32); m.Coats = All(coats, () => All(points, () => new Color32(f.ReadByte(), f.ReadByte(), f.ReadByte(), 255)));
            m.Flow = new float[points]; m.Place = new Vector4[points]; m.Way = new Vector2[points]; m.W = new BoneWeight[points];
            for (int i = 0; i < points; i++) { int k = i * 4; m.Flow[i] = flow[i].x; m.Place[i] = new Vector4(m.P[i].x, m.P[i].y, m.P[i].z, flow[i].y); m.Way[i] = new Vector2(m.N[i].x, m.N[i].y); m.W[i] = new BoneWeight { boneIndex0 = id[k], boneIndex1 = id[k + 1], boneIndex2 = id[k + 2], boneIndex3 = id[k + 3], weight0 = w[k], weight1 = w[k + 1], weight2 = w[k + 2], weight3 = w[k + 3] }; }
            return models[name] = m;
        }
    }
}
