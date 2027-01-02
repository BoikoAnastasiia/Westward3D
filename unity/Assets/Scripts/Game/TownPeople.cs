using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Westward
{
    /// <summary>Old people in rocking chairs by their doors, and how the walkers of the town go round one another.</summary>
    public partial class Town
    {
        /// <summary>Chairs by the doors: the place is the floor under the seat.</summary>
        readonly List<(Transform chair, float turn, bool rocks, float own)> chairs = new List<(Transform, float, bool, float)>();
        /// <summary>A chair by the door. The one that looks at the street best has old people in it.</summary>
        void Chair(Vector3 at, float turn, bool rocks, int seed)
        {
            var g = Shapes.Group(rocks ? "Кресло-качалка" : "Стул", transform, at, turn); var s = new Sculpt(Kind.Old, 840 + seed); string tone = s.Pick("#6E4A30", "#8A6238", "#5E4232", "#7A5A3C"), seat1 = s.Pick("#B08A5A", "#A98F68"); float back = rocks ? 0.84f : 0.62f;
            foreach (int q in new[] { -1, 1 })
            {
                s.Post(Sculpt.At(q * 0.25f, 0.24f, 0.2f, -3), 0.022f, 0.46f, tone); s.Post(Sculpt.At(q * 0.24f, 0.24f, -0.2f, 6), 0.022f, 0.46f, tone); s.Post(Sculpt.At(q * 0.24f, 0.44f + back / 2, -0.27f, -11), 0.021f, back, tone); if (!rocks) continue;
                s.Post(Sculpt.At(q * 0.28f, 0.56f, 0.2f), 0.018f, 0.24f, tone); s.Box(Sculpt.At(q * 0.29f, 0.685f, -0.02f, 2), new Vector3(0.075f, 0.026f, 0.52f), tone, 0, -1, Vector3.forward);
                for (int i = 0; i < 8; i++) { float R(float z) => 1.25f - Mathf.Sqrt(1.5625f - z * z); float a = -0.52f + i * 0.125f, b = a + 0.125f; var p = new Vector3(q * 0.25f, R(a) + 0.016f, a); var e = new Vector3(q * 0.25f, R(b) + 0.016f, b); s.Box(Matrix4x4.TRS((p + e) / 2, Quaternion.LookRotation(e - p), Vector3.one), new Vector3(0.034f, 0.036f, (e - p).magnitude + 0.01f), tone, 0, 0, Vector3.forward); }
            }
            s.Box(Sculpt.At(0, 0.455f, 0, -2), new Vector3(0.52f, 0.035f, 0.47f), seat1); foreach (float z in new[] { -0.2f, 0.2f }) s.Post(Sculpt.At(0, 0.2f, z, 0, 0, 90), 0.014f, 0.48f, tone); int slats = rocks ? 5 : 3; for (int i = 0; i < slats; i++) { float y = 0.2f + i * (back - 0.26f) / (slats - 1); s.Box(Sculpt.At(0, 0.44f + y, -0.2f - y * 0.19f, -11), new Vector3(0.47f, rocks ? 0.07f : 0.08f, 0.018f), tone, 0.004f, -1, Vector3.right); } s.Put("Дерево", g); chairs.Add((g, turn, rocks, seed * 1.9f));
        }
        static float Sway(float own) => 5.2f * Mathf.Sin(Time.time * 1.75f + own) + 1.1f * Mathf.Sin(Time.time * 0.6f + own * 2) - 1;
        void Rocking() { foreach (var (g, turn, rocks, own) in chairs) if (rocks) g.localRotation = Quaternion.Euler(0, turn, 0) * Quaternion.Euler(Sway(own), 0, 0); }

        Walker[] crowd = new Walker[0]; readonly Dictionary<Walker, float> patience = new Dictionary<Walker, float>();
        /// <summary>For the checks: how many pairs stand inside one another now.</summary>
        public int Pressed { get { int n = 0; for (int i = 0; i < crowd.Length; i++) for (int k = 0; k < i; k++) { var d = crowd[i].transform.localPosition - crowd[k].transform.localPosition; d.y = 0; if (d.sqrMagnitude < 0.2f) n++; } return n; } }

        /// <summary>Everybody gives way: who meets a man goes to his own right, who comes up from behind or to somebody who stands goes round him. Where there is no room, he waits, and after two seconds goes somewhere else.</summary>
        Vector3 Apart(Walker me, Vector3 now, Vector3 next)
        {
            var cart = Around(now, next); if (cart != next) return cart; var step = next - now; step.y = 0; float far = step.magnitude; if (far < 1e-5f) return next; var dir = step / far; var right = new Vector3(dir.z, 0, -dir.x); float push = 0;
            foreach (var o in crowd)
            {
                if (o == me) continue; var d = o.transform.localPosition - now; d.y = 0; float gap = d.magnitude; if (gap > 2.4f || gap < 1e-3f) continue; float ahead = Vector3.Dot(d, dir), side = Vector3.Dot(d, right); if (ahead < -0.15f || Mathf.Abs(side) > 0.85f) continue;
                bool meets = o.Walks && Vector3.Dot(o.transform.forward, dir) < -0.3f; push += (meets || Mathf.Abs(side) < 0.04f ? 1 : side > 0 ? -1 : 1) * (1 - gap / 2.4f) * 2.6f;
            }
            bool Close(Vector3 p) { foreach (var o in crowd) { if (o == me) continue; var c = o.transform.localPosition; float to = new Vector2(c.x - p.x, c.z - p.z).sqrMagnitude; if (to < 0.5f && to < new Vector2(c.x - now.x, c.z - now.z).sqrMagnitude) return true; } return false; }
            if (push != 0) foreach (int s in new[] { 1, -1 }) { var way = (dir * 0.8f + right * Mathf.Clamp(push * s, -1.3f, 1.3f)).normalized; var p = now + way * far; if (paths.Free(now + way * 0.35f) && !Close(p)) { patience[me] = 0; return p; } }
            if (!Close(next)) { patience[me] = 0; return next; }
            patience.TryGetValue(me, out float stood); patience[me] = stood += Time.deltaTime; if (stood > 2 && folk.Contains(me)) { patience[me] = 0; me.Come(Spot()); } return now;
        }
    }
}
