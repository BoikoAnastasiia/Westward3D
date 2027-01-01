using UnityEngine;

namespace Westward
{
    /// <summary>The body in its clothes as the hands feel it: how far the cloth is from the spine, at every height and on every side.</summary>
    public class Shell
    {
        const int High = 26, Round = 24; const float Step = 0.03f, Low = -0.24f;
        readonly float[,,] far = new float[5, High, Round];

        static float Side(Vector3 p) => Mathf.Repeat(Mathf.Atan2(p.x, p.z) / (2 * Mathf.PI), 1) * Round;

        /// <summary>A point of the clothes, seen from the bone: 0 hips, 1 torso, 2 chest, 3 and 4 the thighs, which go down.</summary>
        public void Add(int bone, Vector3 p)
        {
            if (bone > 2) p.y = -p.y;
            int y = Mathf.RoundToInt((p.y - Low) / Step), a = Mathf.RoundToInt(Side(p)) % Round; if (y < 0 || y >= High) return;
            far[bone, y, a] = Mathf.Max(far[bone, y, a], new Vector2(p.x, p.z).magnitude);
        }

        /// <summary>Closes the gaps between the points.</summary>
        public void Close()
        {
            for (int b = 0; b < 5; b++)
                for (int y = 0; y < High; y++)
                {
                    var was = new float[Round]; for (int a = 0; a < Round; a++) was[a] = far[b, y, a];
                    for (int a = 0; a < Round; a++) if (was[a] == 0) { float l = was[(a + Round - 1) % Round], r = was[(a + 1) % Round]; far[b, y, a] = l > 0 && r > 0 ? (l + r) / 2 : Mathf.Max(l, r); }
                }
        }

        /// <summary>How deep the point is under the cloth, less than zero is outside.</summary>
        public float Depth(int bone, Vector3 p)
        {
            if (bone > 2) p.y = -p.y;
            float y = (p.y - Low) / Step, a = Side(p); int y0 = Mathf.FloorToInt(y), a0 = (int)a % Round, a1 = (a0 + 1) % Round; if (y0 < 0 || y0 + 1 >= High) return -1;
            float At(int h) => Mathf.Lerp(far[bone, h, a0], far[bone, h, a1], a - (int)a);
            return Mathf.Lerp(At(y0), At(y0 + 1), y - y0) - new Vector2(p.x, p.z).magnitude;
        }
    }
}
