using UnityEngine;

namespace Westward
{
    /// <summary>Where a foot stands: the point under the ankle, from the middle of the body. Roll: plus is on the toes, minus is on the heel.</summary>
    public struct Foot { public Vector3 At, Knee; public float Roll, Yaw; }

    /// <summary>An arm hangs by its two angles, or its palm goes to a point (Reach 1) seen from the given bone.</summary>
    public struct Arm
    {
        public Vector3 Upper, Fore, Hold, Elbow, Fingers, Palm, Grip;
        public float Reach, Curl, Shrug; public Bone On;
        /// <summary>The palm lies at the point. Fingers and palm say where they look, elbow where it sticks out.</summary>
        public Arm To(Bone on, Vector3 hold, Vector3 elbow, Vector3 fingers, Vector3 palm, float curl) { On = on; Hold = hold; Elbow = elbow; Fingers = fingers; Palm = palm; Grip = Vector3.zero; Reach = 1; Curl = curl; return this; }
        /// <summary>The fist holds a stick that goes along, towards the thumb.</summary>
        public Arm Fist(Bone on, Vector3 hold, Vector3 along, Vector3 elbow) { On = on; Hold = hold; Grip = along; Elbow = elbow; Reach = 1; Curl = 60; return this; }
    }

    public enum Bone { Root, Hips, Chest, Head }

    /// <summary>One moment of a movement: spine in degrees, feet on the ground, hands where they work. Metres are for a man with hips at 1.02.</summary>
    public partial struct Stance
    {
        public const float Hip = 1.02f;
        public Vector3 At, Hips, Torso, Chest, Neck, Head, Hat;
        public Foot FootL, FootR; public Arm ArmL, ArmR;
        /// <summary>The long tool in both hands: its lower end, where the head looks, where the blade looks.</summary>
        public Vector3 Tool, ToolAlong, ToolBlade; public Bone ToolOn;

        static readonly Vector3 up = Vector3.up, down = Vector3.down, front = Vector3.forward, back = Vector3.back, left = Vector3.left, right = Vector3.right;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Wave(float t, float speed) => Mathf.Sin(t * speed);
        static float Soft(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

        static Stance Upright(float girth)
        {
            float wide = 0.115f + Mathf.Max(0, girth - 1) * 0.06f, hang = 3 + Mathf.Max(0, girth - 1) * 26;
            return new Stance
            {
                FootL = new Foot { At = V(-wide, 0, 0.03f), Yaw = -9, Knee = V(-0.12f, 0, 1) }, FootR = new Foot { At = V(wide + 0.015f, 0, -0.02f), Yaw = 15, Knee = V(0.2f, 0, 1) },
                ArmL = new Arm { Upper = V(3, 0, -hang), Fore = V(-14, 0, 0), Curl = 14, Elbow = back }, ArmR = new Arm { Upper = V(3, 0, hang), Fore = V(-14, 0, 0), Curl = 14, Elbow = back },
            };
        }

        // --- Standing --------------------------------------------------------------------------

        /// <summary>Weight goes from leg to leg over planted feet, he breathes and looks around. Every few seconds the hands find something to do.</summary>
        public static Stance Stand(float t, float own, Build b, bool still = false)
        {
            var p = Upright(b.Girth); t += own * 37;
            float side = Mathf.Clamp(Wave(t, 0.41f) * 2.2f, -1, 1), breath = Wave(t, 1.6f);
            p.At = V(side * 0.042f, -0.014f - 0.006f * (1 - Mathf.Abs(side)), 0.004f * Wave(t, 0.7f)); p.Hips = V(0, side * 3, side * 3.2f); p.Torso = V(1, 0, -side * 2.4f); p.Chest = V(breath * 1.1f, -side * 4, -side * 1.6f);
            float look = Mathf.PerlinNoise(t * 0.16f, own * 9) * 2.4f - 1.2f; p.Neck = V(-breath * 0.5f, look * 12, 0); p.Head = V(2 + (Mathf.PerlinNoise(own * 5, t * 0.21f) - 0.5f) * 12, look * 22, side * 2);
            p.ArmL.Shrug = p.ArmR.Shrug = breath * 0.8f; p.ArmL.Upper.x += breath + side * 2; p.ArmR.Upper.x += breath - side * 2;
            if (side > 0) { p.FootL.Knee.x -= 0.15f; p.FootL.Yaw -= 4 * side; } else { p.FootR.Knee.x += 0.15f; p.FootR.Yaw -= 4 * side; }
            if (still) return p;
            float s = Mathf.Repeat(t, Each);
            if (s > Each - 1.2f) return p; // hands come down between two gestures
            switch (Doing(t, own))
            {
                case 0: case 1: p.Belt(b); break;
                case 2: case 3: if (b.Girth < 1.35f) p.Folded(b); else p.Belt(b); break;
                case 4: p.FarLook(s); break;
                case 5: if (b.Bearded) p.Beard(s, b); else p.Belt(b); break;
                case 6: if (s < 4) p.Stretch(s / 4, b); break;
                case 7: if (s < 3) p.TipHat(s); break;
            }
            return p;
        }

        const float Each = 8.5f;
        /// <summary>Which gesture he has chosen for these seconds: every man has his own order.</summary>
        public static int Doing(float t, float own) => Mathf.FloorToInt(Mathf.Repeat(Mathf.Sin(Mathf.Floor(t / Each) * 12.9898f + own * 78.233f) * 4375.855f, 1) * 8);

        /// <summary>Thumbs behind the belt.</summary>
        void Belt(Build b)
        {
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1; ref Arm a = ref i == 0 ? ref ArmL : ref ArmR;
                a = a.To(Bone.Hips, V(s * b.Waist * 0.8f, 0.05f, b.Belly * 0.72f), V(s, -0.05f, -0.75f), V(-s * 0.35f, -0.8f, 0.3f), V(-s * 0.35f, -0.1f, -1), 24);
            }
        }

        void Folded(Build b)
        {
            float z = b.Breast + 0.045f, y = 0.045f - Mathf.Max(0, b.Girth - 1.1f) * 0.06f;
            ArmR = ArmR.To(Bone.Chest, V(-0.16f, y + 0.045f, z + 0.05f), V(0.75f, -1, 0.3f), V(-1, 0.25f, -0.15f), V(0.05f, -0.3f, -1), 30);
            ArmL = ArmL.To(Bone.Chest, V(0.13f, y - 0.02f, z - 0.01f), V(-0.75f, -1, 0.3f), V(1, 0.1f, -0.35f), V(0, -0.25f, -1), 22);
            Chest.x += 2;
        }

        void FarLook(float s)
        {
            float pan = Mathf.Sin(s * 0.9f - 0.8f); Head = V(-4, pan * 26, 0); Neck.y = pan * 12; Chest.y += pan * 10; Chest.x -= 3;
            ArmR = ArmR.To(Bone.Head, V(0.075f, 0.088f, 0.165f), V(1, -0.35f, 0.25f), V(-0.95f, 0.28f, 0.12f), V(0.1f, -1, -0.1f), 6);
        }

        void Beard(float s, Build b)
        {
            float k = Mathf.Repeat(s, 1.7f) / 1.7f, fall = Mathf.SmoothStep(0, 1, k); Head.x += 5; Head.y *= 0.4f;
            ArmR = ArmR.To(Bone.Head, V(0.012f, -0.075f - fall * 0.07f, 0.165f + fall * 0.01f), V(0.55f, -1, 0.15f), V(-0.55f, 0.75f, -0.1f), V(-0.2f, 0.1f, -1), 34 + fall * 14);
            ArmL = ArmL.To(Bone.Chest, V(0.09f, -0.05f, b.Breast + 0.04f), V(-1, -1, 0), V(1, 0.15f, 0), V(0, 0, -1), 26);
        }

        /// <summary>Hands on the small of the back, he leans back, then to one side and to the other.</summary>
        void Stretch(float k, Build b)
        {
            float e = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Min(k, 1 - k) * 5)), side = Mathf.Sin(Mathf.Clamp01((k - 0.35f) / 0.5f) * 2 * Mathf.PI), lean = Soft(0.1f, 0.25f, k) * Soft(0.5f, 0.35f, k);
            Hips.x += 3 * e * lean; Torso.x -= (4 + 7 * lean) * e; Chest.x -= (4 + 8 * lean) * e; Neck.x -= 5 * lean * e; Head.x -= 8 * lean * e; Torso.z += side * 6 * e; Chest.z += side * 7 * e; Neck.z -= side * 4 * e; Head.y *= 1 - e;
            if (e < 0.5f) return;
            for (int i = 0; i < 2; i++) { float s = i == 0 ? -1 : 1; ref Arm a = ref i == 0 ? ref ArmL : ref ArmR; a = a.To(Bone.Hips, V(s * b.Waist * 0.62f, 0.09f, -b.Waist * 0.78f), V(s, 0.1f, -0.55f), V(-s * 0.5f, -0.75f, -0.1f), V(-s * 0.1f, 0, 1), 26); a.Shrug = -4 * e; }
        }

        void TipHat(float s)
        {
            Head.x += 7 * Soft(0.6f, 1.2f, s) * Soft(2.6f, 2, s); Head.y *= 0.3f; Hat = V(9 * Soft(0.8f, 1.2f, s) * Soft(2.4f, 1.9f, s), 0, 0);
            ArmR = ArmR.To(Bone.Head, V(0.085f, 0.1f, 0.2f), V(1, -0.6f, 0.1f), V(-0.55f, 0.7f, -0.1f), V(-0.7f, -0.5f, -0.2f), 36);
        }

        // --- Walking ---------------------------------------------------------------------------

        /// <summary>u is the part of the double step, stride its length. A planted foot moves back exactly as fast as he goes. fast 0 is a stroll, 1 is a run.</summary>
        public static float Stride(float speed) => speed < 1.15f ? 1.22f * Mathf.Lerp(0.6f, 1, speed / 1.15f) : speed < 2.1f ? Mathf.Lerp(1.22f, 1.5f, (speed - 1.15f) / 0.95f) : Mathf.Lerp(1.5f, 2.75f, (speed - 2.1f) / 2.1f);

        public static Stance Walk(float u, float fast, float stride, bool loaded, Build b)
        {
            float duty = Mathf.Lerp(0.62f, 0.37f, fast), wave = 2 * Mathf.PI * u, mid = 2 * Mathf.PI * (u - duty / 2), wide = 0.075f + Mathf.Max(0, b.Girth - 1) * 0.06f - fast * 0.02f, old = b.Old ? 1 : 0;
            Foot Step(float p, float side)
            {
                p = Mathf.Repeat(p, 1); float half = stride * duty / 2, z, y = 0, roll;
                if (p < duty)
                {
                    float k = p / duty; z = half * (1 - 2 * k);
                    roll = Mathf.Lerp(-20, -6, fast) * (1 - Soft(0, 0.2f, k)) + Mathf.Lerp(42, 46, fast) * Mathf.Pow(Soft(0.5f, 1.04f, k), 1.2f);
                }
                else
                {
                    float k = (p - duty) / (1 - duty); z = Mathf.Lerp(-half, half, Mathf.Lerp(k, Mathf.SmoothStep(0, 1, k), 0.75f));
                    y = Mathf.Sin(Mathf.Pow(k, Mathf.Lerp(0.85f, 0.7f, fast)) * Mathf.PI) * Mathf.Lerp(0.045f, 0.3f, fast);
                    roll = Mathf.Lerp(Mathf.Lerp(42, 46, fast) + Mathf.Lerp(12, 34, fast) * Mathf.Sin(Mathf.Min(1, k * 2.2f) * Mathf.PI), Mathf.Lerp(-20, -6, fast), Soft(0.1f, 0.9f, k));
                }
                return new Foot { At = V(side * wide, y, z + Mathf.Lerp(-0.05f, -0.06f, fast)), Roll = roll, Yaw = side * 6, Knee = V(side * 0.08f, 0, 1) };
            }
            float swing = Mathf.Cos(wave), bounce = Mathf.Cos(2 * mid);
            var p = Upright(b.Girth); float hang = p.ArmR.Upper.z;
            p.FootL = Step(u, -1); p.FootR = Step(u + 0.5f, 1);
            p.At = V(-Mathf.Cos(mid) * Mathf.Lerp(0.024f, 0.012f, fast), Mathf.Lerp(-0.038f + bounce * 0.01f, -0.055f - bounce * 0.036f, fast), 0);
            p.Hips = V(Mathf.Lerp(1, 6, fast), swing * Mathf.Lerp(4.5f, 8, fast), -Mathf.Cos(mid) * Mathf.Lerp(3.4f, 4, fast));
            p.Torso = V(Mathf.Lerp(1, 4, fast), -swing * Mathf.Lerp(2.2f, 6, fast), Mathf.Cos(mid) * 3); p.Chest = V(Mathf.Lerp(1, 5, fast) + old * 2, -swing * Mathf.Lerp(4.2f, 9, fast), Mathf.Cos(mid) * 1.5f);
            p.Neck = V(-fast * 5, swing * Mathf.Lerp(1.2f, 4, fast), 0); p.Head = V(-fast * 7 + Mathf.Cos(2 * mid - 0.7f) * Mathf.Lerp(1, 2.4f, fast), swing * Mathf.Lerp(2, 5, fast), 0);
            // Hands follow the opposite legs, a little late.
            // At a walk they only hang and give a little, further back than forward; the elbow bends after the shoulder. The right one is calmer.
            float late = Mathf.Cos(wave - 0.3f), later = Mathf.Cos(wave - 0.75f), reach = Mathf.Lerp((b.Old ? 9 : 11.5f) * Mathf.Clamp(stride / 1.55f, 0.6f, 1.2f), 32, fast), bend = Mathf.Lerp(-19, -78, fast), calm = Mathf.Lerp(0.72f, 1, fast);
            p.ArmR.Upper = V(-late * reach * calm + 5, -fast * 12, hang + fast * 5); p.ArmL.Upper = V(late * reach + 5, fast * 12, -hang - fast * 5);
            p.ArmR.Fore = V(bend - later * Mathf.Lerp(6, 14, fast) * calm, 0, 0); p.ArmL.Fore = V(bend + later * Mathf.Lerp(7, 14, fast), 0, 0);
            p.ArmL.Curl = p.ArmR.Curl = Mathf.Lerp(24, 62, fast);
            if (!loaded) return p;
            for (int i = 0; i < 2; i++) { float s = i == 0 ? -1 : 1; ref Arm a = ref i == 0 ? ref p.ArmL : ref p.ArmR; a = a.Fist(Bone.Root, V(s * b.Bucket, 0.795f + p.At.y, 0.02f - s * swing * 0.025f), front, V(s * 0.4f, 0, -1)); a.Shrug = -3; }
            p.Chest.x += 3; return p;
        }

        /// <summary>The axe or the hammer lies on the shoulder.</summary>
        public Stance ToolOnShoulder()
        {
            ToolOn = Bone.Chest; Tool = V(0.175f, 0.03f, 0.27f); ToolAlong = V(0.1f, 0.68f, -0.66f); ToolBlade = V(0, 0.7f, 0.7f);
            ArmR = ArmR.Fist(Bone.Chest, Tool + ToolAlong.normalized * 0.06f, ToolAlong, V(0.35f, -1, -0.1f)); return this;
        }

        public Stance SackOnShoulder() { ArmR = ArmR.Fist(Bone.Chest, V(0.15f, 0.27f, 0.16f), V(-0.5f, 0.6f, 0.2f), V(0.5f, -1, 0.35f)); Chest.x += 8; Chest.z += 3; Neck.x -= 5; return this; }

        // --- Work ------------------------------------------------------------------------------

        /// <summary>k from 0 to 1 is one blow: pull the axe out, draw it back behind the shoulder, hold, strike.</summary>
        public static Stance Chop(float k, Build b)
        {
            float lift = k < 0.1f ? 0 : k < 0.62f ? Mathf.SmoothStep(0, 1, (k - 0.1f) / 0.52f) : k < 0.7f ? 1 : 1 - Mathf.Pow((k - 0.7f) / 0.3f, 2.4f);
            // The hips lead the shoulders, the shoulders lead the hands.
            float hips = k < 0.7f ? lift : 1 - Mathf.Pow((k - 0.7f) / 0.3f, 1.3f), chest = k < 0.7f ? lift : 1 - Mathf.Pow((k - 0.7f) / 0.3f, 1.8f);
            var p = Upright(b.Girth);
            p.FootL = new Foot { At = V(-0.17f, 0, 0.24f), Yaw = 8, Knee = V(-0.15f, 0, 1) }; p.FootR = new Foot { At = V(0.2f, 0, -0.2f), Yaw = 48, Roll = 18 * (1 - hips), Knee = V(0.6f, 0, 0.8f) };
            p.At = V(Mathf.Lerp(-0.05f, 0.085f, hips), Mathf.Lerp(-0.13f, -0.075f, hips), Mathf.Lerp(0.07f, -0.05f, hips));
            p.Hips = V(6, Mathf.Lerp(-14, 30, hips), 0); p.Torso = V(Mathf.Lerp(10, 2, chest), Mathf.Lerp(-6, 16, chest), 0); p.Chest = V(Mathf.Lerp(12, -2, chest), Mathf.Lerp(-10, 22, chest), Mathf.Lerp(3, -5, chest));
            float turned = p.Hips.y + p.Torso.y + p.Chest.y; p.Neck = V(-3, -turned * 0.4f, 0); p.Head = V(2, -turned * 0.56f, 0); // the eyes stay on the tree
            Vector3 a = V(0.52f, 0.66f, -0.55f).normalized, m = V(0.97f, 0.24f, 0.28f).normalized, z = V(-0.06f, -0.03f, 1).normalized;
            var along = lift > 0.5f ? Vector3.Slerp(m, a, lift * 2 - 1) : Vector3.Slerp(z, m, lift * 2);
            var low = lift > 0.5f ? Vector3.Lerp(V(0.1f, 1.12f, 0.46f), V(0.03f, 1.2f, 0.33f), lift * 2 - 1) : Vector3.Lerp(V(-0.04f, 1.02f, 0.46f), V(0.1f, 1.12f, 0.46f), lift * 2);
            low.z += Mathf.Max(0, b.Breast - 0.14f) * 0.8f;
            p.ToolOn = Bone.Root; p.Tool = low; p.ToolAlong = along; p.ToolBlade = Vector3.Cross(along, Vector3.Cross(a, z)); if (p.ToolBlade.x > 0 && lift < 0.5f) p.ToolBlade = -p.ToolBlade;
            p.ArmL = p.ArmL.Fist(Bone.Root, low, along, V(-0.8f, -0.8f, 0)); p.ArmR = p.ArmR.Fist(Bone.Root, low + along * Mathf.Lerp(0.15f, 0.36f, lift), along, V(1, -0.7f, -0.2f));
            return p;
        }

        /// <summary>On one knee at the fence: the left hand holds the board, the right one drives the nail.</summary>
        public static Stance Nail(float k, Build b)
        {
            float lift = k < 0.62f ? Mathf.SmoothStep(0, 1, k / 0.62f) : 1 - Mathf.Pow((k - 0.62f) / 0.38f, 2.4f);
            var p = Upright(b.Girth);
            p.At = V(0, -0.5f, 0.02f); p.Hips = V(8, 4, 0); p.Torso = V(5, lift * 6, 0); p.Chest = V(8 - lift * 5, lift * 12, 0); p.Neck = V(4, -lift * 8, 0); p.Head = V(7, -lift * 9 - 4, 0);
            p.FootL = new Foot { At = V(-0.14f, 0, 0.36f), Yaw = -6, Knee = V(-0.3f, 0.4f, 1) }; p.FootR = new Foot { At = V(0.13f, 0.02f, -0.36f), Roll = 58, Yaw = 4, Knee = V(0.25f, -0.35f, 1) };
            p.ArmL = p.ArmL.To(Bone.Root, V(-0.15f, 0.86f, 0.55f), V(-1, -0.8f, 0), V(0.35f, 0.85f, 0.25f), front, 16);
            var strike = V(0.1f, 0.88f, 0.34f); var raised = V(0.22f, 1.1f, 0.22f); var hold = Vector3.Lerp(strike, raised, lift);
            p.ArmR = p.ArmR.Fist(Bone.Root, hold, Vector3.Slerp(V(-0.1f, 0.25f, 1), V(0.05f, 1, -0.12f), lift), V(0.8f, -0.8f, -0.4f));
            return p;
        }

        /// <summary>On his feet at the anvil: the left hand holds the iron, the right one brings the hammer down from the shoulder.</summary>
        public static Stance Forge(float k, Build b)
        {
            float lift = k < 0.6f ? Mathf.SmoothStep(0, 1, k / 0.6f) : 1 - Mathf.Pow((k - 0.6f) / 0.4f, 2.4f); var p = Upright(b.Girth);
            p.At = V(0, -0.05f, 0); p.Hips = V(5, 0, 0); p.Torso = V(9 - lift * 5, lift * 7, 0); p.Chest = V(11 - lift * 8, lift * 11, 0); p.Neck = V(8, -lift * 8, 0); p.Head = V(11, -lift * 9, 0);
            p.FootL = new Foot { At = V(-0.16f, 0, 0.17f), Yaw = -10, Knee = V(-0.15f, 0, 1) }; p.FootR = new Foot { At = V(0.17f, 0, -0.14f), Yaw = 18, Knee = V(0.2f, 0, 1) };
            p.ArmL = p.ArmL.Fist(Bone.Root, V(-0.16f, 1.1f, 0.42f), V(0.4f, 0.05f, 1), V(-0.9f, -0.8f, -0.2f));
            p.ArmR = p.ArmR.Fist(Bone.Root, Vector3.Lerp(V(0.1f, 1.14f, 0.4f), V(0.37f, 1.56f, 0.27f), lift), Vector3.Slerp(V(-0.1f, 0.2f, 1), V(0.05f, 1, -0.25f), lift), V(0.9f, -0.7f, -0.4f));
            return p;
        }

        /// <summary>On one knee: both hands go down to the plant and come up with it.</summary>
        public static Stance Pick(float k, Build b)
        {
            float up = k < 0.55f ? 0 : Mathf.SmoothStep(0, 1, (k - 0.55f) / 0.45f); var p = Nail(0.999f, b);
            p.Torso = V(20 - up * 10, 0, 0); p.Chest = V(18 - up * 12, 0, 0); p.Neck = V(10, 0, 0); p.Head = V(12, 0, 0);
            p.ArmL = p.ArmL.To(Bone.Root, V(-0.1f, 0.3f + up * 0.42f, 0.6f - up * 0.14f), V(-1, -0.3f, -0.2f), V(0.3f, -0.6f, 0.6f), V(0.8f, -0.3f, 0), 34);
            p.ArmR = p.ArmR.To(Bone.Root, V(0.1f, 0.28f + up * 0.46f, 0.6f - up * 0.14f), V(1, -0.3f, -0.2f), V(-0.3f, -0.6f, 0.6f), V(-0.8f, -0.3f, 0), 44);
            return p;
        }

        // --- Rest ------------------------------------------------------------------------------

        static Stance Sit(float seat, Build b)
        {
            var p = Upright(b.Girth); float wide = 0.17f + Mathf.Max(0, b.Girth - 1) * 0.12f;
            p.At = V(0, seat + 0.11f + Mathf.Max(0, b.Girth - 1) * 0.03f - Hip, 0);
            p.FootL = new Foot { At = V(-wide, 0, 0.42f), Yaw = -12, Knee = V(-0.25f, 1, 0.3f) }; p.FootR = new Foot { At = V(wide, 0, 0.34f), Yaw = 14, Knee = V(0.25f, 1, 0.3f) };
            return p;
        }

        /// <summary>Sits with the reins in both hands: on the box of a cart or astride, the legs along the sides of the horse.</summary>
        public static Stance Drive(float t, float seat, bool astride, Build b)
        {
            var p = Sit(seat, b); float sway = Mathf.Sin(t * 2.6f); p.Torso = V(3 + sway, 0, sway * 1.2f); p.Chest = V(4, Mathf.Sin(t * 0.3f) * 5, 0); p.Head = V(2, Mathf.Sin(t * 0.37f) * 24, 0); float y = seat + 0.3f, z = Mathf.Max(0.38f, b.Belly + 0.24f);
            p.ArmL = p.ArmL.Fist(Bone.Root, V(-0.1f, y, z), V(0.5f, 0.2f, 1), V(-0.6f, -1, -0.4f)); p.ArmR = p.ArmR.Fist(Bone.Root, V(0.1f, y + 0.02f, z + 0.03f), V(-0.5f, 0.2f, 1), V(0.6f, -1, -0.4f));
            if (astride) { p.FootL = new Foot { At = V(-0.37f, 0, 0.1f), Yaw = -14, Knee = V(-0.6f, 0.4f, 1) }; p.FootR = new Foot { At = V(0.37f, 0, 0.1f), Yaw = 14, Knee = V(0.6f, 0.4f, 1) }; }
            return p;
        }

        /// <summary>On a log, cuts a stick with a knife, now and then looks at the work and at the yard.</summary>
        public static Stance Whittle(float t, float seat, Build b)
        {
            float round = Mathf.Repeat(t, 10.5f), cut = Mathf.Repeat(t * 0.85f, 1), push = round > 7.6f ? 0 : cut < 0.5f ? Mathf.SmoothStep(0, 1, cut / 0.5f) : 1 - Mathf.SmoothStep(0, 1, (cut - 0.5f) / 0.5f), look = Soft(7.4f, 8, round) * Soft(10.4f, 9.8f, round), wave = Mathf.Sin(t * 1.5f);
            var p = Sit(seat, b); float y = seat + 0.3f, z = Mathf.Max(0.36f, b.Belly + 0.22f);
            p.Hips = V(4, 0, 0); p.Torso = V(9 - look * 4, 0, 0); p.Chest = V(11 - look * 6 + push * 1.5f, push * 3, 0); p.Neck = V(7 - look * 5, look * 8, 0); p.Head = V(12 - look * 13, look * (18 + wave * 14), 0);
            p.ArmL = p.ArmL.Fist(Bone.Root, V(-0.075f, y + look * 0.05f, z), V(0.93f, 0.16f, 0.24f), V(-0.55f, -1, -0.35f));
            p.ArmR = p.ArmR.Fist(Bone.Root, V(0.125f + push * 0.1f + look * 0.05f, y - 0.03f + push * 0.016f - look * 0.06f, z + 0.045f + push * 0.03f), V(-0.72f, 0.62f, 0.12f), V(0.9f, -0.8f, -0.3f));
            return p;
        }

        /// <summary>On the ground with his back to the wall, arms folded, the hat over his eyes.</summary>
        public static Stance Doze(float t, Build b)
        {
            float breath = Wave(t, 1.05f); var p = Upright(b.Girth);
            p.At = V(0, 0.13f - Hip, 0); p.Hips = V(-17, 0, 0); p.Torso = V(4, 0, 0); p.Chest = V(6 + breath * 1.7f, 0, 1); p.Neck = V(14 + breath, 0, 3); p.Head = V(17 + breath * 1.4f, 4, 6); p.Hat = V(22, 0, 0);
            p.Folded(b); p.ArmL.Shrug = p.ArmR.Shrug = breath * 1.4f;
            p.FootL = new Foot { At = V(-0.13f, 0.02f, 0.86f), Roll = -62, Yaw = -18, Knee = V(-0.2f, 1, 0) }; p.FootR = new Foot { At = V(0.15f, 0, 0.5f), Yaw = 8, Knee = V(0.25f, 1, 0.2f) };
            return p;
        }

        /// <summary>On his back in the grass, hands under the head, legs stretched, one boot over the other.</summary>
        public static Stance Lie(float t, Build b)
        {
            float breath = Wave(t, 1.2f), beat = Mathf.Max(0, Wave(t, 3.1f)) * Mathf.Clamp01(Wave(t, 0.4f) + 0.7f); var p = Upright(b.Girth); float low = 0.115f + Mathf.Max(0, b.Girth - 1) * 0.05f;
            p.At = V(0, low - Hip, 0); p.Hips = V(-90, 0, 0); p.Torso = V(0, 0, 0); p.Chest = V(1 + breath * 0.8f, 0, 0); p.Neck = V(12, 0, 0); p.Head = V(12, Wave(t, 0.21f) * 16, 0); p.Hat = V(18, 0, 0);
            for (int i = 0; i < 2; i++) { float s = i == 0 ? -1 : 1; ref Arm a = ref i == 0 ? ref p.ArmL : ref p.ArmR; a = a.To(Bone.Head, V(s * 0.055f, 0.03f, -0.115f), V(s, 0.25f, -0.4f), V(-s, 0.35f, 0), V(0, 0.1f, 1), 12); }
            p.FootL = new Foot { At = V(0.02f, 0.03f, 0.9f), Roll = -64, Yaw = -10, Knee = V(-0.25f, 1, 0) }; p.FootR = new Foot { At = V(-0.03f, 0.14f, 0.87f), Roll = -60 - beat * 7, Yaw = 6, Knee = V(0.2f, 1, 0) };
            return p;
        }
    }

    /// <summary>What a movement must know about the body.</summary>
    public struct Build { public float Girth, Waist, Belly, Breast, Bucket; public bool Old, Bearded; }
}
