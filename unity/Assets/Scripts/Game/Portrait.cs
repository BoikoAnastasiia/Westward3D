using System.Collections.Generic;
using UnityEngine;
using Westward.Rules;

namespace Westward
{
    /// <summary>A small picture of a person for the cards, taken from the same figure that walks in the yard: new clothes or a new face give a new picture. The light, the thin dark line and the colours are as on the pictures of things, see source/icons.py.</summary>
    public static class Portrait
    {
        const int Big = 448, Size = 224;
        static readonly Vector3 Studio = new Vector3(-700, 0, 0);
        static readonly Dictionary<(Looks, string), Texture2D> all = new Dictionary<(Looks, string), Texture2D>();
        public static Light Sun;

        public static Texture2D Of(Person who)
        {
            var key = (who.Looks, $"{who.IsOwner}{who.Outfit.Tough}{who.Outfit.Guard}{who.Outfit.Pouch}"); if (all.TryGetValue(key, out var ready) && ready) return ready;
            return all[key] = Take(who);
        }

        static Texture2D Take(Person who)
        {
            var stand = new GameObject("Портрет").transform; stand.position = Studio; stand.rotation = Quaternion.Euler(0, 180, 0);
            var figure = new Human(stand, who.Looks, who.Outfit, who.IsOwner); figure.Bones.Take(Stance.Stand(0, 0, figure.Build), 1, 0);
            var eye = new GameObject("Глаз").AddComponent<Camera>(); eye.enabled = false; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = Color.clear; eye.allowHDR = false; eye.nearClipPlane = 0.5f; eye.farClipPlane = 12; eye.fieldOfView = 6.9f;
            var head = figure.Bones.Head.position + Vector3.up * 0.035f; eye.transform.rotation = Quaternion.Euler(-2, 16, 0); eye.transform.position = head - eye.transform.forward * 3.9f;
            var film = RenderTexture.GetTemporary(Big, Big, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4); eye.targetTexture = film;
            // The light of the studio does not depend on the hour in the yard.
            var (turn, colour, power) = Sun ? (Sun.transform.rotation, Sun.color, Sun.intensity) : default; Color sky = RenderSettings.ambientSkyColor, around = RenderSettings.ambientEquatorColor, ground = RenderSettings.ambientGroundColor;
            if (Sun) { Sun.transform.rotation = Quaternion.Euler(13, 44, 0); Sun.color = Shapes.Hex("#FFEBD2"); Sun.intensity = 2.3f; }
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.64f, 0.72f); RenderSettings.ambientEquatorColor = new Color(0.6f, 0.57f, 0.56f); RenderSettings.ambientGroundColor = new Color(0.55f, 0.43f, 0.35f);
            eye.Render();
            if (Sun) { Sun.transform.rotation = turn; Sun.color = colour; Sun.intensity = power; }
            RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = around; RenderSettings.ambientGroundColor = ground;
            var was = RenderTexture.active; RenderTexture.active = film; var raw = new Texture2D(Big, Big, TextureFormat.RGBA32, false); raw.ReadPixels(new Rect(0, 0, Big, Big), 0, 0); RenderTexture.active = was;
            eye.targetTexture = null; RenderTexture.ReleaseTemporary(film); stand.gameObject.SetActive(false); Object.Destroy(stand.gameObject); Object.Destroy(eye.gameObject);
            var picture = Finish(raw.GetPixels32()); Object.Destroy(raw); return picture;
        }

        /// <summary>Richer colours, a dark line of the colour of the thing itself, half the size.</summary>
        static Texture2D Finish(Color32[] p)
        {
            const int line = 6; var around = new List<int>(); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; around.Add(Mathf.RoundToInt(Mathf.Sin(a) * line) * Big + Mathf.RoundToInt(Mathf.Cos(a) * line)); }
            var full = new Vector4[p.Length];
            for (int y = 0; y < Big; y++)
                for (int x = 0; x < Big; x++)
                {
                    int k = y * Big + x; float a = p[k].a / 255f, wide = a; Vector3 own = Vector3.zero; float sum = 0;
                    if (a < 0.99f && x > line && y > line && x < Big - line - 1 && y < Big - line - 1)
                        foreach (int o in around) { var q = p[k + o]; if (q.a == 0) continue; float w = q.a / 255f; wide = Mathf.Max(wide, w); own += new Vector3(q.r, q.g, q.b) / 255 * w; sum += w; }
                    if (wide <= 0) continue;
                    Vector3 c = new Vector3(p[k].r, p[k].g, p[k].b) / 255; if (a > 0) c /= Mathf.Max(a, 0.2f);
                    float grey = Vector3.Dot(c, new Vector3(0.3f, 0.59f, 0.11f)); c = Vector3.one * grey + (c - Vector3.one * grey) * 1.18f;
                    for (int i = 0; i < 3; i++) { float v = Mathf.Clamp01(c[i]); c[i] = Mathf.Clamp01((v * 0.65f + v * v * (3 - 2 * v) * 0.35f) * 1.04f); }
                    var edge = new Vector3(0.14f, 0.09f, 0.06f) + (sum > 0 ? own / sum : Vector3.zero) * 0.18f;
                    c = (c * a + edge * (wide - a)) / wide; full[k] = new Vector4(c.x * wide, c.y * wide, c.z * wide, wide);
                }
            var small = new Color[Size * Size];
            for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) { int k = y * 2 * Big + x * 2; var s = (full[k] + full[k + 1] + full[k + Big] + full[k + Big + 1]) / 4; small[y * Size + x] = s.w > 0 ? new Color(s.x / s.w, s.y / s.w, s.z / s.w, s.w) : new Color(0.14f, 0.09f, 0.06f, 0); }
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = "Портрет", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; t.SetPixels(small); t.Apply(true, true); return t;
        }
    }
}
