using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Westward
{
    /// <summary>
    /// A person or an animal far from the eye is drawn with few points, and its shadow is always drawn so.
    /// A whole person has tens of thousands of points, and every one of them was counted again for every part of the shadow.
    /// </summary>
    public class Coarse : MonoBehaviour
    {
        readonly List<Renderer> near = new List<Renderer>(), far = new List<Renderer>(), bits = new List<Renderer>(); Renderer whole, dim; bool tiny; const float Crowd = 52; Transform eye; float away, close; bool coarse, seen; Renderer fluffy;
        /// <summary>This one is drawn only right before the eye. Once it is drawn far away at the very start: then the video card has it ready and the picture does not stop later.</summary>
        public void Close(Renderer r, float metres) { fluffy = r; close = metres; }
        /// <summary>For the checks: always the fine shape.</summary>
        public static bool Off;

        /// <summary>Near is how far the fine shape is seen, in metres.</summary>
        public static void Add(Transform on, List<SkinnedMeshRenderer> fine, float metres, float grain, float shade, float thinner)
        {
            var c = on.gameObject.AddComponent<Coarse>(); c.away = metres; if (fine.Count == 0) return;
            foreach (var r in fine)
            {
                // Hair and faces are cut by a picture, they stay as they are.
                if (r.sharedMaterial == Shapes.Look(Kind.Hair) || r.sharedMaterial.name.Contains("Face")) { r.shadowCastingMode = ShadowCastingMode.Off; c.bits.Add(r); continue; }
                c.near.Add(r); var f = Copy(r, Shrink(new[] { r.sharedMesh }, grain, 0), r.sharedMaterial, r.name + " вдали"); f.enabled = false; f.shadowCastingMode = ShadowCastingMode.Off; c.far.Add(f); r.shadowCastingMode = ShadowCastingMode.Off;
            }
            // From the far end of the street a person is one simple figure: ten parts of each of forty people took a third of the time of the picture.
            if (metres >= 9) { c.whole = Copy(fine[0], Shrink(fine.ConvertAll(r => r.sharedMesh).ToArray(), fine.Count > 1 ? 0.056f : grain * 2, 0), fine.Count > 1 ? Shapes.Look(Kind.Plain) : fine[0].sharedMaterial, "Фигура вдали"); c.whole.enabled = false; c.whole.shadowCastingMode = ShadowCastingMode.On; }
            var s = Copy(fine[0], Shrink(fine.ConvertAll(r => r.sharedMesh).ToArray(), shade, thinner), Shapes.Look(Kind.Plain), "Тень"); s.shadowCastingMode = ShadowCastingMode.ShadowsOnly; c.dim = s; // far away the simple figure throws its own shadow, a cat or a hen throws none
        }

        static SkinnedMeshRenderer Copy(SkinnedMeshRenderer from, Mesh mesh, Material with, string name)
        {
            var r = new GameObject(name).AddComponent<SkinnedMeshRenderer>(); r.transform.SetParent(from.transform.parent, false); r.sharedMesh = mesh; r.bones = from.bones; r.rootBone = from.rootBone; r.localBounds = from.localBounds; r.sharedMaterial = with; return r;
        }

        static readonly Dictionary<(Mesh, float), Mesh> made = new Dictionary<(Mesh, float), Mesh>();

        /// <summary>All points of one small cube become one point. Two sides of a thin thing stay apart, because their normals look different ways.</summary>
        static Mesh Shrink(Mesh[] from, float grain, float thinner)
        {
            if (from.Length == 1 && made.TryGetValue((from[0], grain), out var ready) && ready) return ready;
            var cells = new Dictionary<(int, int, int, int), int>(); var p = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector2>(); var u2 = new List<Vector4>(); var w = new List<BoneWeight>(); var many = new List<int>(); var t = new List<int>();
            foreach (var m in from)
            {
                var mp = m.vertices; var mn = m.normals; var mc = m.colors; var mu = m.uv; var mw = m.boneWeights; var mt = m.triangles; var mu2 = new List<Vector4>(); m.GetUVs(1, mu2); var place = new int[mp.Length];
                for (int i = 0; i < mp.Length; i++)
                {
                    var d = mn[i]; float ax = Mathf.Abs(d.x), ay = Mathf.Abs(d.y), az = Mathf.Abs(d.z); int side = thinner > 0 ? 0 : ax > ay && ax > az ? d.x > 0 ? 1 : 2 : ay > az ? d.y > 0 ? 3 : 4 : d.z > 0 ? 5 : 6;
                    var key = (Mathf.FloorToInt(mp[i].x / grain), Mathf.FloorToInt(mp[i].y / grain), Mathf.FloorToInt(mp[i].z / grain), side);
                    if (!cells.TryGetValue(key, out int k)) { cells[key] = k = p.Count; p.Add(default); n.Add(default); c.Add(default); u.Add(mu.Length > i ? mu[i] : default); u2.Add(mu2.Count > i ? mu2[i] : default); w.Add(mw[i]); many.Add(0); }
                    p[k] += mp[i]; n[k] += d; c[k] += mc[i]; many[k]++; place[i] = k;
                }
                for (int i = 0; i < mt.Length; i += 3) { int a = place[mt[i]], b = place[mt[i + 1]], e = place[mt[i + 2]]; if (a != b && b != e && a != e) { t.Add(a); t.Add(b); t.Add(e); } }
                if (thinner <= 0) cells.Clear();
            }
            for (int i = 0; i < p.Count; i++) { n[i] = n[i].sqrMagnitude > 1e-6f ? n[i].normalized : Vector3.up; p[i] = p[i] / many[i] - n[i] * thinner; c[i] /= many[i]; }
            var small = new Mesh { name = from[0].name + " просто" }; if (p.Count > 65000) small.indexFormat = IndexFormat.UInt32; small.SetVertices(p); small.SetNormals(n); small.SetColors(c); small.SetUVs(0, u); small.SetUVs(1, u2); small.boneWeights = w.ToArray(); small.bindposes = from[0].bindposes; small.SetTriangles(t, 0); small.RecalculateBounds();
            if (from.Length == 1) made[(from[0], grain)] = small; return small;
        }

        void Update()
        {
            if (!eye) { if (!Camera.main) return; eye = Camera.main.transform; }
            float d = (eye.position - transform.position).sqrMagnitude; if (fluffy) { seen |= fluffy.isVisible; bool on = !seen || d < close * close * (fluffy.enabled ? 1.1f : 1); if (on != fluffy.enabled) fluffy.enabled = on; }
            bool want = !Off && d > away * away * (coarse ? 0.9f : 1), small = want && d > Crowd * Crowd * (tiny ? 0.9f : 1); if (want == coarse && small == tiny) return;
            coarse = want; tiny = small; bool one = tiny && whole; if (dim) dim.enabled = !tiny; if (whole) whole.enabled = one; foreach (var r in near) if (r) r.enabled = !coarse; foreach (var r in far) if (r) r.enabled = coarse && !one; foreach (var r in bits) if (r) r.enabled = !one;
        }
    }
}
