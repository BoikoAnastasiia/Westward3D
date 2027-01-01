using UnityEngine;

namespace Westward
{
    /// <summary>One piece of the fence: a wreck until the player mends it.</summary>
    public class Fence : MonoBehaviour
    {
        /// <summary>Who is already going to mend it.</summary>
        public string By;
        Transform wreck, neat, weeds;
        float born = -1;

        public static Place Make(Transform parent, Vector3 a, Vector3 b, int seed)
        {
            var g = Shapes.Group("Кусок забора", parent, (a + b) / 2);
            g.localRotation = Quaternion.LookRotation(b - a);
            var f = g.gameObject.AddComponent<Fence>();
            float len = (b - a).magnitude, half = len / 2;
            var rnd = new System.Random(seed);
            float R(float from, float to) => from + (float)rnd.NextDouble() * (to - from);
            string Grey() => new[] { "#857B6D", "#76695A", "#938877" }[rnd.Next(3)];

            f.wreck = Shapes.Group("Развалина", g, Vector3.zero);
            foreach (float z in new[] { -half, 0, half })
            {
                float fate = R(0, 1), tall = fate < 0.3f ? R(0.3f, 0.6f) : R(1, 1.35f);
                var post = Shapes.Group("Столб", f.wreck, new Vector3(R(-0.1f, 0.1f), 0, z));
                post.localRotation = Quaternion.Euler(R(-20, 20), R(0, 60), R(-22, 22));
                Shapes.Box(post, new Vector3(0, tall / 2, 0), new Vector3(0.2f, tall, 0.2f), Grey(), 0.03f);
                if (fate < 0.3f) Shapes.Cone(post, new Vector3(0, tall - 0.02f, 0), 0.13f, 0.22f, "#A89A84", 4); // snapped off
            }
            for (int side = 0; side < 2; side++)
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
            for (int i = 0; i < 11; i++) Yard.Tuft(f.weeds, new Vector3(R(-0.8f, 0.8f), 0, R(-half, half)), R(0.7f, 1.5f), rnd.Next());

            f.neat = Shapes.Group("Новый", g, Vector3.zero);
            foreach (float z in new[] { -half, 0, half })
            {
                Shapes.Box(f.neat, new Vector3(0, 0.62f, z), new Vector3(0.2f, 1.24f, 0.2f), "#9A6B40", 0.012f);
                Shapes.Cone(f.neat, new Vector3(0, 1.24f, z), 0.15f, 0.16f, "#B9854F", 4);
            }
            foreach (float y in new[] { 0.35f, 0.7f, 1.02f }) Shapes.Box(f.neat, new Vector3(0.1f, y, 0), new Vector3(0.08f, 0.17f, len), "#B9854F", 0.012f);
            f.neat.gameObject.SetActive(false);

            var p = Place.Add(g, "Сломанный забор", new Vector3(0, 0.6f, 0), new Vector3(1.7f, 1.4f, len));
            p.Named = false; p.LabelHeight = 2.6f; p.Parts = new[] { f.wreck };
            return p;
        }

        public void Mend()
        {
            wreck.gameObject.SetActive(false); weeds.gameObject.SetActive(false); neat.gameObject.SetActive(true);
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
            born = Time.time;
        }

        void Update()
        {
            if (born < 0) return;
            float t = Mathf.Clamp01((Time.time - born) / 0.45f), u = t - 1;
            neat.localScale = new Vector3(1, 1 + 2.7f * u * u * u + 1.7f * u * u, 1); // springs up a little too far and settles
            if (t >= 1) born = -1;
        }
    }
}
