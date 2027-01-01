using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>One piece of the fence around the whole yard: a wreck, or a bare place where boards are long gone, until the player mends it. A gate is a piece too, it opens by itself when somebody comes near.</summary>
    public class Fence : MonoBehaviour
    {
        /// <summary>Who is already going to mend it.</summary>
        public string By;
        /// <summary>Nobody walks through the new boards.</summary>
        public System.Action Ready;
        public bool IsGate => leaves.Count > 0;
        Transform wreck, neat, weeds;
        readonly List<(Transform leaf, float side)> leaves = new List<(Transform, float)>();
        float born = -1, open;

        static readonly string[] fresh = { "#B9854F", "#AE7B47", "#C4935C" };

        /// <summary>The new piece as one shape: posts, three rails, a little uneven, as a man builds it by hand.</summary>
        static void New(Sculpt s, float half, int seed)
        {
            foreach (float z in new[] { -half, 0, half })
            {
                float tall = 1.24f + s.R(-0.03f, 0.05f); s.Box(Sculpt.At(0, tall / 2 - 0.1f, z, s.R(-1.5f, 1.5f), s.R(-6, 6), s.R(-1.5f, 1.5f)), new Vector3(0.19f, tall + 0.2f, 0.19f), s.Pick("#9A6B40", "#8F623A"), 0.012f);
            }
            foreach (float y in new[] { 0.35f, 0.7f, 1.02f }) for (int i = 0; i < 2; i++) s.Box(Sculpt.At(0.12f, y + s.R(-0.02f, 0.02f), (i - 0.5f) * half, s.R(-1.1f, 1.1f), 0, 0), new Vector3(0.07f, s.R(0.15f, 0.18f), half + 0.12f), s.Pick(fresh), 0.012f);
        }

        /// <summary>A gate: two strong posts and one or two leaves with a slanting board. The leaves hang on the posts and can turn.</summary>
        void NewGate(float half, bool two)
        {
            var posts = new Sculpt(Kind.Wood, 31); float tall = two ? 1.9f : 1.5f;
            foreach (int e in new[] { -1, 1 }) posts.Box(Sculpt.At(0, tall / 2 - 0.1f, e * half), new Vector3(0.26f, tall + 0.2f, 0.26f), "#8F623A", 0.012f).Box(Sculpt.At(0, tall + 0.03f, e * half), new Vector3(0.34f, 0.07f, 0.34f), "#AE7B47", 0.01f);
            posts.Put("Столбы ворот", neat);
            foreach (int e in two ? new[] { -1, 1 } : new[] { -1 })
            {
                float wide = two ? half - 0.2f : 2 * half - 0.36f; var leaf = Shapes.Group("Створка", neat, new Vector3(0, 0, e * (half - 0.16f))); var s = new Sculpt(Kind.Wood, 32); var iron = new Sculpt(Kind.Metal, 33);
                foreach (float y in new[] { 0.28f, 0.66f, 1.04f }) s.Box(Sculpt.At(0, y, -e * wide / 2), new Vector3(0.06f, 0.15f, wide), s.Pick(fresh), 0.008f);
                foreach (float z in new[] { 0.06f, wide - 0.06f }) s.Box(Sculpt.At(0.05f, 0.67f, -e * z), new Vector3(0.06f, 1.08f, 0.13f), "#9A6B40", 0.008f);
                s.Box(Sculpt.At(0.05f, 0.66f, -e * wide / 2, e * Mathf.Atan2(0.72f, wide) * Mathf.Rad2Deg), new Vector3(0.05f, 0.12f, Mathf.Sqrt(wide * wide + 0.5f)), "#AE7B47", 0.008f);
                foreach (float y in new[] { 0.3f, 1.02f }) iron.Box(Sculpt.At(0.09f, y, -e * 0.14f), new Vector3(0.014f, 0.05f, 0.42f), "#4B4B4B", 0.002f);
                s.Put("Доски", leaf); iron.Put("Петли", leaf); leaves.Add((leaf, e));
            }
        }

        public enum Sort { Wreck, Bare, Wicket, Gate }

        public static Place Make(Transform parent, Vector3 a, Vector3 b, int seed, Sort sort = Sort.Wreck)
        {
            var g = Shapes.Group("Кусок забора", parent, (a + b) / 2);
            g.localRotation = Quaternion.LookRotation(b - a);
            var f = g.gameObject.AddComponent<Fence>();
            float len = (b - a).magnitude, half = len / 2;
            var rnd = new System.Random(seed);
            float R(float from, float to) => from + (float)rnd.NextDouble() * (to - from);
            string Grey() => new[] { "#857B6D", "#76695A", "#938877" }[rnd.Next(3)];

            f.wreck = Shapes.Group("Развалина", g, Vector3.zero); bool gate = sort == Sort.Gate || sort == Sort.Wicket, bare = sort == Sort.Bare;
            if (gate)
            {
                // The gate has not been closed for years.
                foreach (int s in new[] { -1, 1 }) Shapes.Box(f.wreck, new Vector3(0, 0.75f, s * half), new Vector3(0.24f, sort == Sort.Gate ? 1.9f : 1.5f, 0.24f), "#76695A", 0.03f).transform.localRotation = Quaternion.Euler(s * 7, 0, 4);
                var old = Shapes.Group("Створка", f.wreck, new Vector3(0.1f, 0.6f, -half + 0.1f)); old.localRotation = Quaternion.Euler(10, 68, 0); float wide = sort == Sort.Gate ? 2 : 1.6f;
                foreach (float y in new[] { -0.35f, 0, 0.35f }) Shapes.Box(old, new Vector3(0, y, wide / 2), new Vector3(0.08f, 0.15f, wide), "#857B6D", 0.015f);
                Shapes.Box(old, new Vector3(0.06f, 0, wide / 2), new Vector3(0.08f, 0.13f, wide * 1.05f), "#938877", 0.015f).transform.localRotation = Quaternion.Euler(22, 0, 0);
            }
            // Where nothing is left, one rotten stump still shows the line of the old fence.
            foreach (float z in gate ? new float[0] : bare ? new[] { -half } : new[] { -half, 0, half })
            {
                float fate = bare ? 0 : R(0, 1), tall = fate < 0.3f ? R(0.3f, 0.6f) : R(1, 1.35f);
                var post = Shapes.Group("Столб", f.wreck, new Vector3(R(-0.1f, 0.1f), 0, z));
                post.localRotation = Quaternion.Euler(R(-20, 20), R(0, 60), R(-22, 22));
                Shapes.Box(post, new Vector3(0, tall / 2, 0), new Vector3(0.2f, tall, 0.2f), Grey(), 0.03f);
                if (fate < 0.3f) Shapes.Cone(post, new Vector3(0, tall - 0.02f, 0), 0.13f, 0.22f, "#A89A84", 4); // snapped off
            }
            for (int side = 0; side < (gate || bare ? 0 : 2); side++)
                foreach (float y in new[] { 0.5f, 1 })
                {
                    float fate = R(0, 1), z = (side - 0.5f) * half, span = half * R(0.82f, 1.05f);
                    if (fate < 0.18f) continue;
                    var rail = Shapes.Group("Жердь", f.wreck, new Vector3(R(-0.05f, 0.05f), y, z));
                    if (fate < 0.55f) // one end fell to the ground
                    {
                        float drop = Mathf.Atan2(y, span) * Mathf.Rad2Deg * (rnd.Next(2) * 2 - 1);
                        rail.localPosition = new Vector3(R(-0.25f, 0.25f), y / 2 + 0.05f, z);
                        rail.localRotation = Quaternion.Euler(drop, R(-10, 10), R(-20, 20));
                    }
                    else if (fate < 0.85f) // lies in the grass
                    {
                        rail.localPosition = new Vector3(R(-1.1f, 1.1f), 0.08f, z);
                        rail.localRotation = Quaternion.Euler(0, R(-50, 50), 0);
                    }
                    Shapes.Box(rail, Vector3.zero, new Vector3(0.1f, 0.15f, span), Grey(), 0.025f);
                }
            f.weeds = Shapes.Group("Бурьян", g, Vector3.zero);
            for (int i = 0; i < (gate ? 0 : bare ? 7 : 11); i++) Yard.Tuft(f.weeds, new Vector3(R(-0.8f, 0.8f), 0, R(-half, half)), R(0.7f, 1.5f), rnd.Next());

            f.neat = Shapes.Group("Новый", g, Vector3.zero); var will = new Sculpt(Kind.Wood, seed);
            if (gate) { f.NewGate(half, sort == Sort.Gate); New(will, half, seed); } else { New(will, half, seed); will.Put("Доски", f.neat); }
            f.neat.gameObject.SetActive(false);

            var p = Place.Add(g, sort == Sort.Gate ? "Сломанные ворота" : sort == Sort.Wicket ? "Сломанная калитка" : bare ? "Место для забора" : "Сломанный забор", new Vector3(0, 0.6f, 0), new Vector3(bare ? 1.3f : 1.7f, 1.4f, len));
            p.Named = false; p.LabelHeight = 2.6f;
            // Under the mouse an empty place shows the line of the fence that will stand here.
            if (bare) { var ghost = Shapes.Group("Контур", g, Vector3.zero); Ghost.Put(will, ghost); p.Parts = new[] { ghost }; } else p.Parts = new[] { f.wreck };
            return p;
        }

        public void Mend()
        {
            wreck.gameObject.SetActive(false); weeds.gameObject.SetActive(false); neat.gameObject.SetActive(true);
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
            born = Time.time; Ready?.Invoke();
        }

        void Update()
        {
            if (leaves.Count > 0 && neat.gameObject.activeSelf)
            {
                // Opens for anybody who comes near and shuts behind them.
                bool near = false; var at = transform.position; foreach (var w in Walker.All) near |= w.Walks && (w.transform.position - at).sqrMagnitude < 2.7f * 2.7f;
                open = Mathf.MoveTowards(open, near ? 1 : 0, Time.deltaTime * (near ? 2.4f : 1.1f)); float turn = Mathf.SmoothStep(0, 96, open);
                foreach (var (leaf, side) in leaves) leaf.localRotation = Quaternion.Euler(0, side * turn, 0);
            }
            if (born < 0) return;
            float t = Mathf.Clamp01((Time.time - born) / 0.45f), u = t - 1;
            neat.localScale = new Vector3(1, 1 + 2.7f * u * u * u + 1.7f * u * u, 1); // springs up a little too far and settles
            if (t >= 1) born = -1;
        }
    }
}
