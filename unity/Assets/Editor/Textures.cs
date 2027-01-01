using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Westward
{
    /// <summary>Paints the detail textures stroke by stroke. Grey 128 keeps the colour, the green channel is mortar.</summary>
    public static class Textures
    {
        const int N = 512;
        public const string Folder = "Assets/Textures/";

        class Canvas
        {
            public readonly float[] V = new float[N * N], G = new float[N * N];
            readonly System.Random rnd;
            public Canvas(int seed, float fill = 0.5f) { rnd = new System.Random(seed); for (int i = 0; i < V.Length; i++) V[i] = fill; }
            public float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            static int Wrap(int a) => ((a % N) + N) % N;

            /// <summary>One brush stroke with a dry edge, wraps around the sides.</summary>
            public void Stroke(float x, float y, float len, float wide, float angle, float value, float cover)
            {
                float c = Mathf.Cos(angle), s = Mathf.Sin(angle); int r = Mathf.CeilToInt(Mathf.Max(len, wide)) + 1;
                float hair = R(0, 99);
                for (int j = -r; j <= r; j++)
                    for (int i = -r; i <= r; i++)
                    {
                        float a = (i * c + j * s) / len, b = (j * c - i * s) / wide, d = a * a + b * b;
                        if (d >= 1) continue;
                        float bristle = 0.75f + 0.25f * Mathf.Sin(b * 9 + hair);
                        int k = Wrap((int)y + j) * N + Wrap((int)x + i);
                        V[k] = Mathf.Lerp(V[k], value, cover * bristle * Mathf.Min(1, (1 - d) * 2.5f));
                    }
            }

            public void Dabs(int count, float len, float wide, float angle, float turn, float dark, float light, float cover)
            {
                for (int i = 0; i < count; i++)
                    Stroke(R(0, N), R(0, N), len * R(0.5f, 1.3f), wide * R(0.5f, 1.3f), angle + R(-turn, turn), R(dark, light), cover);
            }

            /// <summary>A thin wandering crack with a light lip.</summary>
            public void Crack(float x, float y, float angle, int steps, float bend, float wide)
            {
                for (int i = 0; i < steps; i++)
                {
                    Stroke(x + 1.5f, y + 2, 5, wide, angle, 0.66f, 0.35f);
                    Stroke(x, y, 6, wide * R(0.6f, 1.2f), angle, 0.2f, 0.75f);
                    x += Mathf.Cos(angle) * 5; y += Mathf.Sin(angle) * 5; angle += R(-bend, bend);
                }
            }

            /// <summary>A round drop in the second colour.</summary>
            public void Drop(float x, float y, float r, float amount)
            {
                int q = Mathf.CeilToInt(r);
                for (int j = -q; j <= q; j++)
                    for (int i = -q; i <= q; i++)
                    {
                        float d = (i * i + j * j) / (r * r); if (d >= 1) continue;
                        int k = Wrap((int)y + j) * N + Wrap((int)x + i);
                        G[k] = Mathf.Max(G[k], amount * Mathf.Min(1, (1 - d) * 2.2f));
                    }
            }

            /// <summary>Creases of worn cloth and the threads.</summary>
            public void Weave()
            {
                // Creases go every way: when they all lay along the picture, a skirt looked striped across.
                Dabs(120, 60, 26, 0, 3, 0.42f, 0.58f, 0.5f); Dabs(160, 34, 5, 0, 3, 0.38f, 0.62f, 0.35f); Dabs(1400, 9, 3, 0, 3, 0.38f, 0.62f, 0.3f); Threads(4, 0.07f);
            }

            /// <summary>Threads over and under each other, every one a little thicker or thinner than the next.</summary>
            public void Threads(int step, float deep)
            {
                var wide = new float[N]; var high = new float[N]; for (int i = 0; i < N / step; i++) { wide[i] = R(0.55f, 1.3f); high[i] = R(0.55f, 1.3f); }
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        int a = x / step, b = y / step; bool over = (a + b) % 2 == 0; float u = (x % step + 0.5f) / step * 2 - 1, v = (y % step + 0.5f) / step * 2 - 1, across = over ? u : v, along = over ? v : u;
                        V[y * N + x] += deep * ((1 - across * across) * (over ? wide[a] : high[b]) - 0.35f * along * along - 0.55f);
                    }
            }

            public void Save(string name, float mean = 0.5f)
            {
                float sum = 0; foreach (float v in V) sum += v;
                float shift = mean - sum / V.Length;
                var px = new Color32[N * N];
                for (int i = 0; i < px.Length; i++)
                {
                    byte v = (byte)(Mathf.Clamp01(V[i] + shift) * 255);
                    px[i] = new Color32(v, (byte)(Mathf.Clamp01(G[i]) * 255), v, 255);
                }
                var t = new Texture2D(N, N, TextureFormat.RGBA32, false, true);
                t.SetPixels32(px);
                string path = Folder + name + ".png"; var bytes = t.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(t);
                if (File.Exists(path) && bytes.AsSpan().SequenceEqual(File.ReadAllBytes(path))) return;
                File.WriteAllBytes(path, bytes);
                AssetDatabase.ImportAsset(path);
                var im = (TextureImporter)AssetImporter.GetAtPath(path);
                im.sRGBTexture = false; im.wrapMode = TextureWrapMode.Repeat; im.anisoLevel = 8; im.mipmapEnabled = true;
                im.textureCompression = TextureImporterCompression.CompressedHQ;
                im.SaveAndReimport();
            }
        }

        public static void PaintAll()
        {
            Directory.CreateDirectory(Folder);
            // Ground, leaves, cloth: soft dabs of a wide brush.
            var c = new Canvas(1); c.Dabs(260, 60, 34, 0, 3, 0.36f, 0.64f, 0.6f); c.Dabs(2200, 15, 6, 0, 3, 0.3f, 0.7f, 0.5f); c.Dabs(1500, 4, 2.4f, 0, 3, 0.2f, 0.8f, 0.6f); c.Save("Brush");
            // Wood: long strokes along the board, dark splits, knots.
            c = new Canvas(2); c.Dabs(700, 150, 7, 0, 0.02f, 0.34f, 0.66f, 0.6f); c.Dabs(1500, 60, 2.2f, 0, 0.03f, 0.25f, 0.74f, 0.5f);
            for (int i = 0; i < 22; i++) c.Crack(c.R(0, N), c.R(0, N), 0, (int)c.R(8, 40), 0.035f, 1.7f);
            for (int i = 0; i < 7; i++) { float x = c.R(0, N), y = c.R(0, N); for (int k = 5; k > 0; k--) c.Stroke(x, y, k * 5, k * 2.6f, 0, k % 2 == 0 ? 0.58f : 0.28f, 0.8f); }
            c.Save("Wood");
            // Bark: broken ridges along the trunk.
            c = new Canvas(3, 0.4f); c.Dabs(1300, 46, 7, 0, 0.12f, 0.25f, 0.72f, 0.75f); c.Dabs(900, 20, 3, 0, 0.3f, 0.15f, 0.8f, 0.7f);
            for (int i = 0; i < 34; i++) c.Crack(c.R(0, N), c.R(0, N), 0, (int)c.R(8, 26), 0.25f, 3);
            c.Save("Bark");
            // Stone: flat chips and a few cracks.
            c = new Canvas(4); c.Dabs(420, 52, 26, 0.5f, 0.5f, 0.38f, 0.62f, 0.7f); c.Dabs(900, 22, 7, 0.3f, 0.6f, 0.33f, 0.68f, 0.55f); c.Dabs(700, 3, 2, 0, 3, 0.25f, 0.8f, 0.6f);
            for (int i = 0; i < 12; i++) c.Crack(c.R(0, N), c.R(0, N), c.R(0, 6), (int)c.R(12, 40), 0.35f, 2.2f);
            c.Save("Stone");
            // Cloth, leather with scuffs, and cloth with the drips of the green solution. Down is towards bigger y.
            c = new Canvas(7); c.Weave(); c.Save("Cloth");
            c = new Canvas(8); c.Dabs(220, 90, 55, 0, 3, 0.36f, 0.62f, 0.55f); c.Dabs(420, 34, 15, 0, 3, 0.34f, 0.66f, 0.45f); c.Dabs(9000, 3.4f, 2.4f, 0, 3, 0.34f, 0.66f, 0.5f);
            for (int i = 0; i < 60; i++) c.Crack(c.R(0, N), c.R(0, N), c.R(-0.5f, 0.5f), (int)c.R(4, 14), 0.3f, 0.9f); c.Dabs(150, 15, 1, 1.2f, 0.8f, 0.64f, 0.78f, 0.45f);
            c.Save("Leather");
            c = new Canvas(9); c.Weave();
            for (int i = 0; i < 34; i++)
            {
                float x = c.R(0, N), y = c.R(0, N), r = c.R(3, 6.5f), len = c.R(60, 240), wave = c.R(0, 6);
                for (int k = 0; k < 4; k++) c.Drop(x + c.R(-12, 12), y + c.R(-14, 6), c.R(5, 12), c.R(0.25f, 0.45f));
                for (float s = 0; s < len; s += 2) c.Drop(x + Mathf.Sin(s * 0.03f + wave) * 3, y + s, r * Mathf.Lerp(1, 0.55f, s / len), 0.55f);
                c.Drop(x + Mathf.Sin(len * 0.03f + wave) * 3, y + len, r * 1.1f, 0.7f);
            }
            c.Save("Drips");
            // Hair: thin strands along y. The second colour says where a hair is thick: the thin ones end first at the tip of a lock.
            c = new Canvas(10); float half1 = Mathf.PI / 2; c.Dabs(260, 300, 16, half1, 0.01f, 0.34f, 0.66f, 0.5f); c.Dabs(1500, 210, 3.2f, half1, 0.012f, 0.16f, 0.86f, 0.6f); c.Dabs(1700, 150, 1.5f, half1, 0.016f, 0.1f, 0.95f, 0.65f);
            for (int i = 0; i < c.V.Length; i++) c.G[i] = Mathf.Clamp01(0.5f + (c.V[i] - 0.5f) * 1.3f);
            c.Save("Hair");
            // Short hair of animals, it lies along x.
            c = new Canvas(11); c.Dabs(260, 46, 20, 0, 0.5f, 0.4f, 0.6f, 0.5f); c.Dabs(5200, 24, 2.1f, 0, 0.2f, 0.2f, 0.78f, 0.6f); c.Dabs(5200, 14, 1.3f, 0, 0.28f, 0.14f, 0.88f, 0.6f); c.Save("Fur");
            // Feathers: rows of round tips, one row lies over the next, the tips look to smaller x.
            c = new Canvas(12); int fw = N / 8, fh = N / 8;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    // The nearest row whose feather covers this point is the one on top.
                    for (int step = 0; step < 3; step++)
                    {
                        int row = Mathf.FloorToInt(x / (float)fw) - step + 16; float along = (x - (row - 16) * fw) / (float)fw, sy = y + (row % 2) * fh / 2f, across = Mathf.Repeat(sy, fh) / fh * 2 - 1, tip = 0.05f + 0.75f * across * across; if (along < tip) continue;
                        float own = new System.Random((row % 8) * 53 + Mathf.FloorToInt(Mathf.Repeat(sy, N) / fh) * 11).Next(-100, 101) / 100f, edge = along - tip, barb = Mathf.Sin((along * 1.3f + Mathf.Abs(across) * 1.5f) * 46) * 0.05f; c.V[y * N + x] = 0.58f + own * 0.07f + barb - 0.3f * Mathf.Clamp01(edge / 1.6f) + (edge < 0.12f ? -0.2f : 0) + (Mathf.Abs(across) < 0.07f ? 0.09f : 0); break;
                    }
                }
            c.Dabs(900, 9, 1.3f, 0, 0.3f, 0.35f, 0.65f, 0.25f); c.Save("Feathers");
            // The skin of vegetables: small spots, thin scars, soft stripes.
            c = new Canvas(13); c.Dabs(420, 70, 14, 0, 0.25f, 0.38f, 0.62f, 0.5f); c.Dabs(1300, 20, 3, 0, 0.4f, 0.34f, 0.68f, 0.4f); c.Dabs(1500, 2.6f, 2.2f, 0, 3, 0.16f, 0.9f, 0.65f); for (int i = 0; i < 26; i++) c.Crack(c.R(0, N), c.R(0, N), c.R(-0.4f, 0.4f), (int)c.R(3, 9), 0.3f, 1.1f); c.Save("Peel");
            // Burlap: thick uneven threads, dust and stains in the second colour.
            c = new Canvas(17); c.Dabs(90, 90, 50, 0, 3, 0.36f, 0.62f, 0.5f); c.Threads(16, 0.34f); c.Dabs(1500, 16, 1.6f, 0, 0.1f, 0.3f, 0.75f, 0.4f); c.Dabs(1500, 16, 1.6f, Mathf.PI / 2, 0.1f, 0.3f, 0.75f, 0.4f); for (int i = 0; i < 7; i++) c.Drop(c.R(0, N), c.R(0, N), c.R(20, 60), c.R(0.05f, 0.16f)); c.Save("Burlap");
            // Baked clay: pores, scratches, dark runs of rain, lichen in the second colour.
            c = new Canvas(18); c.Dabs(300, 80, 40, 0, 3, 0.3f, 0.66f, 0.55f); c.Dabs(260, 120, 9, 0, 0.12f, 0.24f, 0.5f, 0.4f); c.Dabs(6000, 3, 2.2f, 0, 3, 0.2f, 0.82f, 0.5f); for (int i = 0; i < 20; i++) c.Crack(c.R(0, N), c.R(0, N), c.R(0, 6), (int)c.R(4, 16), 0.4f, 1.2f); for (int i = 0; i < 60; i++) { float x = c.R(0, N), y = c.R(0, N); for (int k = 0; k < 9; k++) c.Drop(x + c.R(-22, 22), y + c.R(-22, 22), c.R(3, 11), c.R(0.3f, 0.75f)); } c.Save("Clay");
            // Cobbles: uneven stones, earth between them in the second colour.
            c = new Canvas(14); const int cells = 11; var dots = new Vector2[cells * cells]; var tones = new float[cells * cells]; for (int i = 0; i < dots.Length; i++) { dots[i] = new Vector2(c.R(0.2f, 0.8f) + (i / cells % 2) * 0.5f, c.R(0.25f, 0.75f)); tones[i] = c.R(-1, 1); }
            var grit = new Canvas(15); grit.Dabs(2600, 9, 5, 0, 3, 0.2f, 0.8f, 0.5f); grit.Dabs(5000, 3, 2, 0, 3, 0.2f, 0.85f, 0.5f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float px = x * cells / (float)N, py = y * cells / (float)N, d1 = 9, d2 = 9, tone = 0; int cx = Mathf.FloorToInt(px), cy = Mathf.FloorToInt(py);
                    for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) { int id = ((cy + j + cells) % cells) * cells + (cx + i + cells) % cells; float dx = cx + i + dots[id].x - px, dy = cy + j + dots[id].y - py, d = Mathf.Sqrt(dx * dx + dy * dy); if (d < d1) { d2 = d1; d1 = d; tone = tones[id]; } else if (d < d2) d2 = d; }
                    float g = grit.V[y * N + x] - 0.5f, gap = d2 - d1 + g * 0.14f, dome = Mathf.Clamp01(gap / 0.42f); c.G[y * N + x] = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.05f, 0.17f, gap)); c.V[y * N + x] = 0.26f + 0.3f * Mathf.Sqrt(dome) + tone * 0.11f + g * 0.24f;
                }
            c.Save("Cobbles");
            // Brick: 4 by 8, every brick its own tone, crumbled corners.
            c = new Canvas(5); int bw = N / 4, bh = N / 8;
            c.Dabs(900, 18, 8, 0, 3, 0.36f, 0.62f, 0.5f);
            var soft = new Canvas(6); soft.Dabs(1500, 9, 5, 0, 3, 0, 1, 0.7f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int row = y / bh, sx = (x + (row % 2) * bw / 2) % N, col = sx / bw, k = y * N + x;
                    float dx = Mathf.Min(sx % bw, bw - 1 - sx % bw), dy = Mathf.Min(y % bh, bh - 1 - y % bh), rough = (soft.V[k] - 0.5f) * 9;
                    float tone = new System.Random(row * 31 + col * 7 + 5).Next(-100, 101) / 100f, near = Mathf.Min(dx, dy) + rough;
                    c.G[k] = Mathf.Clamp01((6 - near) / 3);
                    c.V[k] = c.V[k] + tone * 0.13f + (y % bh > bh - 12 && dx > 6 ? 0.08f : 0) - (y % bh < 11 ? 0.12f : 0);
                    c.V[k] = Mathf.Lerp(c.V[k], 0.42f + (soft.V[k] - 0.5f) * 0.3f, c.G[k]);
                }
            c.Save("Brick");
        }
    }
}
