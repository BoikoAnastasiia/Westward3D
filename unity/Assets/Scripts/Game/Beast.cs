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
        class Model { public Vector3[] P, N; public int[] T; public string[] Names; public Vector3[] Rest; public Color32[][] Coats; public readonly Dictionary<int, Mesh> Skins = new Dictionary<int, Mesh>(); public Vector4[] Place; public Vector2[] Way; public float[] Flow; public BoneWeight[] W; public float[,] Half; public readonly Dictionary<int, Mesh> Tips = new Dictionary<int, Mesh>(); }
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

        /// <summary>Soft fur for near eyes: thin layers over the skin, every next one keeps only the longer hairs. Seen closer than so many metres.</summary>
        public void Fluffy(float length, int layers, float metres, Func<string, float> longer)
        {
            int key = 0; foreach (var q in model.Skins) if (q.Value == Skin.sharedMesh) key = q.Key; if (!model.Tips.TryGetValue(key, out var mesh) || !mesh)
            {
                var from = Skin.sharedMesh; int n = model.P.Length; var p = new Vector3[n * layers]; var nn = new Vector3[n * layers]; var c = new Color[n * layers]; var u = new Vector2[n * layers]; var at = new Vector4[n * layers]; var w = new BoneWeight[n * layers]; var t = new int[model.T.Length * layers]; var col = from.colors; var own = Array.ConvertAll(model.Names, b => longer(b));
                for (int l = 0; l < layers; l++)
                {
                    float k = (l + 1f) / layers; int o = l * n;
                    for (int i = 0; i < n; i++)
                    {
                        // The hairs stand at the root and lie back to the tail at the tip.
                        var b = model.W[i]; float len = length * (own[b.boneIndex0] * b.weight0 + own[b.boneIndex1] * b.weight1 + own[b.boneIndex2] * b.weight2 + own[b.boneIndex3] * b.weight3) * (1 - model.Place[i].w); var d = model.N[i]; var way = Vector3.Lerp(Vector3.back, Vector3.down, model.Flow[i]) + Vector3.down * 0.25f; way -= d * Vector3.Dot(way, d);
                        p[o + i] = model.P[i] + (d * k + way * (0.9f * k * k)) * len; nn[o + i] = d; c[o + i] = col[i]; u[o + i] = model.Way[i] + Vector2.right * (10 * Mathf.RoundToInt((l + 1) * 8f / layers)); at[o + i] = model.Place[i]; w[o + i] = b;
                    }
                    for (int i = 0; i < model.T.Length; i++) t[l * model.T.Length + i] = o + model.T[i];
                }
                mesh = new Mesh { name = from.name + " мех", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.vertices = p; mesh.normals = nn; mesh.colors = c; mesh.uv = u; mesh.SetUVs(1, at); mesh.boneWeights = w; mesh.bindposes = from.bindposes; mesh.triangles = t; mesh.RecalculateBounds(); model.Tips[key] = mesh;
            }
            var r = new GameObject("Мех").AddComponent<SkinnedMeshRenderer>(); r.transform.SetParent(root, false); r.sharedMesh = mesh; r.bones = bones; r.localBounds = Skin.localBounds; r.sharedMaterial = Shapes.Look(Kind.Tips); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; root.GetComponent<Coarse>().Close(r, metres);
        }

        const float Cell = 0.015f;
        /// <summary>How far the neck and the body reach to the side at this height and length, 0 where there is nothing.</summary>
        public float Side(float y, float z)
        {
            if (model.Half == null)
            {
                model.Half = new float[160, 190]; int a = Id("Body"), b = Id("Neck"); for (int i = 0; i < model.P.Length; i++) { var p = model.P[i]; if (model.W[i].boneIndex0 != a && model.W[i].boneIndex0 != b) continue; int r = Mathf.FloorToInt(p.y / Cell), k = Mathf.FloorToInt((p.z + 1.3f) / Cell); if (r >= 0 && r < 160 && k >= 0 && k < 190) model.Half[r, k] = Mathf.Max(model.Half[r, k], p.x + 0.001f); }
            }
            int r0 = Mathf.FloorToInt(y / Cell), k0 = Mathf.FloorToInt((z + 1.3f) / Cell); float sum = 0; int many = 0; for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) { int r = r0 + i, q = k0 + k; if (r < 0 || r > 159 || q < 0 || q > 189 || model.Half[r, q] <= 0) continue; sum += model.Half[r, q]; many++; }
            return many == 0 ? 0 : sum / many;
        }
        /// <summary>The height of the back or of the crest of the neck.</summary>
        public float Top(float z) { for (float y = 159 * Cell; y > 0; y -= Cell) if (Side(y, z) > 0) return y - Cell * 0.5f; return 0; }
        /// <summary>The most forward point: the tip of the nose.</summary>
        public Vector3 Nose { get { var best = model.P[0]; foreach (var p in model.P) if (p.z > best.z) best = p; return best; } }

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

        static readonly Dictionary<string, Mesh> still = new Dictionary<string, Mesh>();
        /// <summary>A dead one that hangs or lies in a shop: one mesh without bones, its sheet is wound around it.</summary>
        public static Mesh Still(string name, int coat)
        {
            string key = name + coat; if (still.TryGetValue(key, out var mesh) && mesh) return mesh; var m = Read(name); coat %= m.Coats.Length;
            var p = new List<Vector3>(m.P); var n = new List<Vector3>(m.N); var c = new List<Color>(); var u = new List<Vector2>(); var t = new List<int>(m.T); const float round = 0.09f;
            for (int i = 0; i < p.Count; i++) { var q = ((Color)m.Coats[coat][i]).linear; q.a = 0; c.Add(q); u.Add(new Vector2(Mathf.Atan2(p[i].x, p[i].z) * round, p[i].y)); }
            // Where the sheet meets itself the points are doubled.
            var twin = new Dictionary<int, int>(); for (int i = 0; i < t.Count; i += 3) { float most = Mathf.Max(u[t[i]].x, Mathf.Max(u[t[i + 1]].x, u[t[i + 2]].x)); for (int k = 0; k < 3; k++) { int a = t[i + k]; if (most - u[a].x < round * Mathf.PI) continue; if (!twin.TryGetValue(a, out int b)) { b = p.Count; twin[a] = b; p.Add(p[a]); n.Add(n[a]); c.Add(c[a]); u.Add(u[a] + new Vector2(round * 2 * Mathf.PI, 0)); } t[i + k] = b; } }
            mesh = new Mesh { name = key }; mesh.SetVertices(p); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); return still[key] = mesh;
        }
        static Model Read(string name)
        {
            if (models.TryGetValue(name, out var m)) return m;
            using var f = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Animals/" + name).bytes)); int points = f.ReadInt32(), corners = f.ReadInt32(), bones = f.ReadInt32(), coats = f.ReadInt32();
            Vector3 V() => new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle()); T[] All<T>(int n, Func<T> one) { var a = new T[n]; for (int i = 0; i < n; i++) a[i] = one(); return a; }
            m = new Model { Names = new string[bones], Rest = new Vector3[bones] }; for (int i = 0; i < bones; i++) { m.Names[i] = System.Text.Encoding.UTF8.GetString(f.ReadBytes(f.ReadByte())); m.Rest[i] = V(); }
            m.P = All(points, V); m.N = All(points, V); var flow = All(points, () => new Vector2(f.ReadSingle(), f.ReadSingle())); var id = All(points * 4, f.ReadInt32); var w = All(points * 4, f.ReadSingle); m.T = All(corners, f.ReadInt32); m.Coats = All(coats, () => All(points, () => new Color32(f.ReadByte(), f.ReadByte(), f.ReadByte(), 255)));
            float fine = name == "cat" ? 1.9f : 1; // a cat has finer hair than a horse
            m.Flow = new float[points]; m.Place = new Vector4[points]; m.Way = new Vector2[points]; m.W = new BoneWeight[points];
            for (int i = 0; i < points; i++) { int k = i * 4; m.Flow[i] = flow[i].x; m.Place[i] = new Vector4(m.P[i].x * fine, m.P[i].y * fine, m.P[i].z * fine, flow[i].y); m.Way[i] = new Vector2(m.N[i].x, m.N[i].y); m.W[i] = new BoneWeight { boneIndex0 = id[k], boneIndex1 = id[k + 1], boneIndex2 = id[k + 2], boneIndex3 = id[k + 3], weight0 = w[k], weight1 = w[k + 1], weight2 = w[k + 2], weight3 = w[k + 3] }; }
            return models[name] = m;
        }
    }
}
