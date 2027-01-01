using System;
using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>A place on a wall of rock where white stone shows: the middle, the way out of the wall and the ground under it.</summary>
    public struct Vein { public Vector3 At, Out, Foot; }

    /// <summary>
    /// White stone inside the rocks. Works on any rocks with a collider on the layer Yard.Rocks, so the same code will serve random maps:
    /// the same seed always gives the same places. See design/MAPGEN.md.
    /// </summary>
    public static class Veins
    {
        static bool Wall(Vector3 from, Vector3 to, float far, out RaycastHit hit) => Physics.Raycast(from, to, out hit, far, 1 << Yard.Rocks);

        /// <param name="see">The side from which the player usually looks: such walls are taken first.</param>
        /// <param name="stand">May a man stand here?</param>
        public static List<Vein> Find(int seed, int count, Rect area, float gap, Vector3 see, Func<Vector3, bool> stand)
        {
            Physics.SyncTransforms(); // the rocks were put down in this very frame
            var rnd = new System.Random(seed); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var all = new List<(float good, Vein vein)>();
            for (int i = 0; i < 2500; i++)
            {
                // A man stands somewhere by the rocks and looks around at the height of his chest.
                float x = R(area.xMin, area.xMax), z = R(area.yMin, area.yMax), turn = R(0, 360), high = R(1, 1.55f); var eye = new Vector3(x, Land.Height(x, z) + high, z);
                if (Physics.CheckSphere(eye, 0.4f, 1 << Yard.Rocks) || !Wall(eye, Quaternion.Euler(0, turn, 0) * Vector3.forward, 4, out var hit)) continue;
                var n = hit.normal; if (n.y < -0.35f || n.y > 0.6f) continue;
                var flat = new Vector3(n.x, 0, n.z).normalized; var feet = hit.point + flat * 1.35f; feet.y = Land.Height(feet.x, feet.z);
                if (hit.point.y - feet.y < 0.75f || hit.point.y - feet.y > 1.7f || Physics.CheckSphere(feet + Vector3.up * 1.1f, 0.4f, 1 << Yard.Rocks) || !stand(feet)) continue;
                // The wall around must be there and more or less even, otherwise half of the vein hangs in the air.
                float uneven = 0; var side = Vector3.Cross(Vector3.up, flat); bool whole = true;
                foreach (var (a, b) in new[] { (-0.75f, 0f), (0.75f, 0f), (0f, 0.6f), (0f, -0.5f) })
                    if (Wall(hit.point + side * a + Vector3.up * b + flat * 1.2f, -flat, 2.2f, out var near)) uneven += Mathf.Abs(near.distance - 1.2f); else { whole = false; break; }
                if (!whole || uneven > 1.3f) continue;
                all.Add((Vector3.Dot(flat, see.normalized) - uneven * 0.5f + R(0, 0.5f), new Vein { At = hit.point, Out = n, Foot = new Vector3(hit.point.x, feet.y, hit.point.z) }));
            }
            all.Sort((a, b) => b.good.CompareTo(a.good));
            // The best first, each next one not too near. If the rocks are small, they may come closer.
            var chosen = new List<Vein>();
            for (; gap > 0.9f && chosen.Count < count; gap *= 0.8f)
                foreach (var (_, v) in all) { if (chosen.Count == count) break; if (!chosen.Exists(c => (c.At - v.At).magnitude < gap)) chosen.Add(v); }
            return chosen;
        }

        /// <summary>Five ways the stone shows: a nest, a layer, a slanting vein, a scatter and sharp teeth. Every piece lies on the real wall and half of it is inside.</summary>
        public static void Carve(Vein v, int look, int seed, Transform on, Transform left)
        {
            var white = new Sculpt(Kind.Marble, 400 + seed); var rest = new Sculpt(Kind.Marble, 440 + seed);
            var flat = new Vector3(v.Out.x, 0, v.Out.z).normalized; var side = Vector3.Cross(Vector3.up, flat); var origin = on.position; string[] tones = { "#E6DFD0", "#D8D0C1", "#EFE9DC", "#CFC6B6" };
            void Piece(Sculpt s, string hex, float a, float b, float wide, float tall, float thick, float turn, float lean = 0, float sink = 0.3f)
            {
                if (!Wall(v.At + side * a + Vector3.up * b + flat * 1.5f, -flat, 3, out var hit)) return;
                var up = Vector3.Slerp(hit.normal, flat, 0.35f); var q = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up, up).normalized, up) * Quaternion.Euler(0, turn, 0) * Quaternion.Euler(lean, 0, 0);
                s.Rock(Matrix4x4.TRS(hit.point - up * thick * sink - origin, q, Vector3.one), new Vector3(wide / 2, thick, tall / 2), hex, 0.28f, 6, 11);
            }
            void Chunk(float a, float b, float wide, float tall, float thick, float turn, float lean = 0)
            {
                a *= 1.1f; b *= 1.1f; wide *= 1.45f; tall *= 1.45f; thick *= 1.4f; // big blocks: walls will be built of them
                Piece(white, white.Pick(tones), a, b, wide, tall, thick, turn, lean);
                if (rest.R(0, 1) < 0.3f) Piece(rest, rest.Pick(tones), a + rest.R(-0.1f, 0.1f), b + rest.R(-0.1f, 0.1f), wide * 0.3f, tall * 0.3f, 0.05f, rest.R(0, 360));
            }
            float R(float a, float b) => white.R(a, b);
            switch (look % 5)
            {
                case 0: // a nest: one big piece and smaller ones pressed to it
                    Chunk(0, 0, 0.9f, 0.78f, 0.34f, 20); for (int i = 0; i < 4; i++) { float a = i * 1.57f + 0.5f + R(-0.2f, 0.2f), far = R(0.62f, 0.74f), s = R(0.42f, 0.56f); Chunk(Mathf.Cos(a) * far, Mathf.Sin(a) * far * 0.8f, s, s * R(0.7f, 1), s * 0.45f, R(0, 360)); }
                    break;
                case 1: // a layer: long flat blocks one after another, two rows
                    for (int row = 0; row < 2; row++) { float a = -0.95f + row * 0.25f; while (a < 0.85f) { float w = R(0.42f, 0.95f); Chunk(a + w / 2, row * 0.4f - 0.15f + R(-0.09f, 0.09f) + a * 0.14f, w, R(0.3f, 0.48f), R(0.2f, 0.4f), R(-16, 16), R(-8, 8)); a += w * 1.02f; } }
                    break;
                case 2: // a slanting vein that grows thin at both ends
                    for (int i = 0; i < 6; i++) { float k = i / 5f, s = Mathf.Lerp(0.36f, 0.68f, Mathf.Sin(k * Mathf.PI)); Chunk(Mathf.Lerp(-0.8f, 0.8f, k) + R(-0.05f, 0.05f), Mathf.Lerp(-0.6f, 0.75f, k) + R(-0.05f, 0.05f), s * 1.15f, s * 0.8f, s * 0.42f, 42 + R(-14, 14)); }
                    break;
                case 3: // a scatter of fists in the wall
                    for (int i = 0; i < 9; i++) { float a = i * 2.4f, far = 0.33f * Mathf.Sqrt(i), s = R(0.34f, 0.52f); Chunk(Mathf.Cos(a) * far, Mathf.Sin(a) * far * 0.8f, s, s * R(0.75f, 1.1f), s * 0.5f, R(0, 360)); }
                    break;
                default: // sharp teeth that stick out of a crack
                    for (int i = 0; i < 5; i++) { float a = Mathf.Lerp(-0.68f, 0.68f, i / 4f); Chunk(a, 0.18f * Mathf.Sin(i * 1.9f), R(0.36f, 0.48f), R(0.65f, 0.9f), R(0.32f, 0.46f), R(-22, 22) + a * 26, R(-12, 12)); }
                    break;
            }
            var own = Resources.Load<Material>("Look/ThingVein"); white.Put("Белый камень", on).GetComponent<Renderer>().sharedMaterial = own;
            // Crumbs on the ground stay even after the work.
            for (int i = 0; i < 12; i++) { float s = rest.R(0.07f, 0.24f); var at = v.Foot + flat * rest.R(0.15f, 1) + side * rest.R(-0.9f, 0.9f); at.y = Land.Height(at.x, at.z); rest.Rock(Matrix4x4.Translate(at - origin), new Vector3(s, s * 0.6f, s * 0.8f), rest.Pick(tones), 0.2f, 3, 6); }
            rest.Put("Осколки", left).GetComponent<Renderer>().sharedMaterial = own;
        }
    }
}
