using UnityEngine;

namespace Westward
{
    /// <summary>What a fighter holds.</summary>
    public enum Armed { None, Revolver, Rifle, Machete, Bow }

    /// <summary>The movements of a battle. Every blow has three parts: he gathers himself, strikes, comes back. k goes from 0 to 1 through the whole action, t is the time.
    /// The pose must be read from high above, so the spine and the elbows go further than in life.</summary>
    public partial struct Stance
    {
        /// <summary>The moment of the shot, of the throw and of the blow in every action: the battle deals its damage here.</summary>
        public const float Hit = 0.4f;
        /// <summary>Slow before the blow, as if he draws breath.</summary>
        static float Gather(float k, float from = 0) => Soft(from, Hit * 0.8f, k) * (1 - Soft(Hit * 0.92f, Hit * 1.08f, k));
        /// <summary>At once after the shot and softly back.</summary>
        static float Kick(float k, float fade = 9) => k < Hit ? 0 : Mathf.Exp(-(k - Hit) * fade) * Mathf.Min(1, (k - Hit) * 40);

        void Rifle(Vector3 trigger, Vector3 along, Vector3 elbowR, Vector3 elbowL, float girth)
        {
            along = along.normalized; var top = Vector3.ProjectOnPlane(up, along).normalized; if (top == Vector3.zero) top = back;
            ToolOn = Bone.Root; Tool = trigger; ToolAlong = along; ToolBlade = -top; var aside = Vector3.Cross(top, along);
            ArmR = ArmR.Fist(Bone.Root, trigger - along * 0.05f - top * 0.02f, (along * 0.75f + top * 0.65f).normalized, elbowR);
            ArmL = ArmL.To(Bone.Root, trigger + along * 0.31f - top * 0.035f, elbowL, aside + along * 0.35f, top, 46);
        }

        /// <summary>grip: where the fist is, aim: where the barrel looks.</summary>
        void Pistol(Vector3 grip, Vector3 aim, Vector3 elbow)
        {
            var top = Vector3.ProjectOnPlane(up, aim).normalized; if (top == Vector3.zero) top = back; ArmR = ArmR.Fist(Bone.Root, grip, (top - aim.normalized * 0.12f).normalized, elbow);
        }

        /// <summary>Waits for his turn: knees bent, the weapon is ready, the eyes go over the field.</summary>
        public static Stance Ready(Armed w, float t, Build b)
        {
            var p = Upright(b.Girth); float breath = Wave(t, 1.9f), look = Wave(t, 0.5f) * 0.7f + Wave(t, 0.83f) * 0.3f;
            p.At = V(0.01f * Wave(t, 0.9f), -0.075f + breath * 0.004f, 0.02f); p.Hips = V(5, 20, 0); p.Torso = V(7, -3, 0); p.Chest = V(9 + breath, -6, 0); p.Neck = V(-7, -4 + look * 8, 0); p.Head = V(-8, -8 + look * 16, 0);
            p.FootL = new Foot { At = V(-0.16f, 0, 0.2f), Yaw = -2, Knee = V(-0.2f, 0, 1) }; p.FootR = new Foot { At = V(0.18f, 0, -0.17f), Yaw = 38, Roll = 6, Knee = V(0.55f, 0, 0.9f) };
            if (w == Armed.Rifle) p.Rifle(V(0.17f, 1.05f + breath * 0.004f, 0.27f), V(-0.62f, 0.34f, 0.75f), V(1, -0.6f, -0.5f), V(-0.8f, -1, 0), b.Girth);
            else if (w == Armed.Revolver) { p.Pistol(V(0.24f, 1.06f + breath * 0.004f, 0.33f), V(-0.1f, -0.25f, 1), V(0.6f, -1, -0.6f)); p.ArmL.Upper = V(-6, 0, -24); p.ArmL.Fore = V(-48, 0, 0); p.ArmL.Curl = 34; }
            else if (w == Armed.Machete) { p.ArmR = p.ArmR.Fist(Bone.Root, V(0.34f, 1.05f, 0.24f), V(-0.2f, 1, 0.5f), V(1, -0.7f, -0.5f)); p.ArmL.Upper = V(-28, 0, -26); p.ArmL.Fore = V(-62, 0, 0); p.ArmL.Curl = 30; }
            else { p.ArmR = p.ArmR.Fist(Bone.Root, V(0.16f, 1.22f, 0.36f), V(-0.5f, 1, 0.1f), V(0.8f, -1, 0)); p.ArmL = p.ArmL.Fist(Bone.Root, V(-0.12f, 1.26f, 0.44f), V(0.5f, 1, 0.1f), V(-0.8f, -1, 0)); }
            return p;
        }

        /// <summary>Takes aim, holds his breath, shoots: the shoulder goes back, the barrel up.</summary>
        public static Stance Shoot(Armed w, float k, Build b)
        {
            float up1 = Soft(0, Hit * 0.55f, k) * (1 - Soft(0.82f, 1, k)), kick = Kick(k); var low = Ready(w, 0, b); var p = low;
            p.At = Vector3.Lerp(low.At, V(0, -0.05f, 0.05f), up1) + V(0, 0, -0.03f * kick); p.FootL.At.z += 0.05f * up1;
            if (w == Armed.Rifle)
            {
                p.Hips = V(4, Mathf.Lerp(20, 38, up1), 0); p.Torso = V(5 - kick * 4, 4 * up1, 0); p.Chest = V(6 - kick * 7, 6 * up1 + kick * 7, 0); p.Neck = V(2, -22 * up1, 9 * up1); p.Head = V(3 - kick * 5, -26 * up1, 13 * up1);
                var aim = V(0, 0.16f * kick, 1); p.Rifle(Vector3.Lerp(low.Tool, V(0.115f, 1.395f, 0.3f - 0.06f * kick), up1), Vector3.Slerp(low.ToolAlong, aim, up1), Vector3.Lerp(V(1, -0.6f, -0.5f), V(1, -0.25f, -0.1f), up1), V(-0.5f, -1, 0.1f), b.Girth);
                return p;
            }
            p.Hips = V(3, Mathf.Lerp(20, 30, up1), 0); p.Torso = V(4 - kick * 2, -4 * up1, 0); p.Chest = V(5 - kick * 5, -10 * up1, 0); p.Neck = V(0, -8 * up1, 3 * up1); p.Head = V(0, -8 * up1, 4 * up1);
            p.Pistol(Vector3.Lerp(V(0.24f, 1.06f, 0.33f), V(0.1f, 1.43f + 0.09f * kick, 0.66f - 0.07f * kick), up1), Vector3.Slerp(V(-0.1f, -0.25f, 1), V(0, 0.55f * kick, 1), up1), V(0.7f, -1, 0));
            p.ArmL = p.ArmL.Fist(Bone.Hips, V(-b.Waist * 0.9f, 0.08f, 0.02f), V(0.4f, 0.1f, 1), V(-1, 0, -0.6f)); p.ArmL.Curl = 50; return p;
        }

        /// <summary>No time to aim: he drops low, the elbow stays at the ribs, the other hand flies out for the balance.</summary>
        public static Stance HipShot(float k, Build b)
        {
            float d = Soft(0, Hit * 0.7f, k) * (1 - Soft(0.8f, 1, k)), kick = Kick(k, 8); var low = Ready(Armed.Revolver, 0, b); var p = low;
            p.At = Vector3.Lerp(low.At, V(-0.02f, -0.2f, -0.03f), d); p.Hips = V(Mathf.Lerp(5, -4, d), Mathf.Lerp(20, 34, d), 0); p.Torso = V(5 - 9 * d - kick * 4, 0, 4 * d); p.Chest = V(8 - 4 * d - kick * 6, -14 * d, 5 * d); p.Neck = V(-2, -9 * d, -3 * d); p.Head = V(4 * d, -10 * d, -4 * d);
            p.FootL.At = Vector3.Lerp(low.FootL.At, V(-0.27f, 0, 0.27f), d); p.FootR.At = Vector3.Lerp(low.FootR.At, V(0.28f, 0, -0.24f), d);
            p.Pistol(Vector3.Lerp(V(0.24f, 1.06f, 0.33f), V(0.27f, 0.93f + 0.07f * kick, 0.33f - 0.06f * kick), d), V(-0.06f, -0.06f * d + 0.7f * kick, 1), V(0.5f, -0.35f, -1));
            p.ArmL.Upper = Vector3.Lerp(low.ArmL.Upper, V(-18, 0, -62), d); p.ArmL.Fore = Vector3.Lerp(low.ArmL.Fore, V(-52, 0, 0), d); p.ArmL.Curl = Mathf.Lerp(34, 4, d); return p;
        }

        /// <summary>Fires four times without a look: the left palm beats the hammer, the barrel jumps.</summary>
        public static Stance Fan(float k, Build b)
        {
            var p = HipShot(Hit * 0.72f, b); float n = Mathf.Repeat(Mathf.Clamp01((k - 0.15f) / 0.7f) * 4, 1), on = Soft(0, 0.14f, k) * (1 - Soft(0.88f, 1, k)), kick = Mathf.Exp(-n * 5) * (k > 0.15f && k < 0.86f ? 1 : 0);
            p.Torso.x -= kick * 4; p.Chest.x -= kick * 5; p.Chest.y += Wave(k, 24) * 5 * on; p.Pistol(V(0.16f, 0.98f + 0.05f * kick, 0.4f - 0.04f * kick), V(-0.04f, 0.4f * kick, 1), V(0.8f, -0.4f, -1));
            p.ArmL = p.ArmL.To(Bone.Root, V(0.13f, 1.11f + 0.06f * (1 - kick), 0.44f - 0.1f * kick), V(-1, -0.35f, 0.1f), V(1, -0.1f, 0.15f), V(0, -1, -0.3f), 12); return p;
        }

        /// <summary>Behind a low cover: one knee on the ground, the head is down, the weapon at the chest. out goes to 1 when he looks over the edge and aims.</summary>
        public static Stance Cover(Armed w, float t, float out1, float kick, Build b)
        {
            var p = Nail(0, b); float breath = Wave(t, 2.1f), o = out1; p.At = V(0, Mathf.Lerp(-0.6f, -0.47f, o), Mathf.Lerp(-0.04f, 0.03f, o));
            p.FootL = new Foot { At = V(-0.17f, 0, 0.34f), Yaw = -6, Knee = V(-0.3f, 0.5f, 1) }; p.FootR = new Foot { At = V(0.15f, 0.02f, -0.3f), Roll = 62, Yaw = 8, Knee = V(0.35f, -0.35f, 1) };
            p.Hips = V(Mathf.Lerp(9, 5, o), 16, 0); p.Torso = V(Mathf.Lerp(13, 5, o) - kick * 3, 0, 0); p.Chest = V(Mathf.Lerp(15, 6, o) + breath - kick * 6, Mathf.Lerp(-8, 10, o), 0); p.Neck = V(Mathf.Lerp(-10, 1, o), Mathf.Lerp(-4, -10, o), 6 * o); p.Head = V(Mathf.Lerp(-16, 2, o), Mathf.Lerp(-4, -16, o), 10 * o);
            if (w == Armed.Rifle) p.Rifle(Vector3.Lerp(V(0.17f, 0.6f, 0.42f), V(0.115f, 0.985f, 0.33f - kick * 0.05f), o), Vector3.Slerp(V(-0.55f, 0.62f, 0.5f), V(0, 0.16f * kick, 1), o), Vector3.Lerp(V(1, -0.5f, -0.5f), V(1, -0.3f, 0), o), V(-0.6f, -1, 0.1f), b.Girth);
            else
            {
                p.Pistol(Vector3.Lerp(V(0.17f, 0.68f, 0.52f), V(0.1f, 1.02f + 0.08f * kick, 0.66f - 0.06f * kick), o), Vector3.Slerp(V(-0.1f, 0.75f, 0.65f), V(0, 0.5f * kick, 1), o), V(0.8f, -1, 0));
                p.ArmL = p.ArmL.To(Bone.Root, Vector3.Lerp(V(-0.15f, 0.5f, 0.46f), V(-0.06f, 0.96f, 0.56f), o), V(-1, -0.7f, 0), V(0.5f, 0.4f, 0.6f), V(0.6f, 0.2f, 0.3f), 34);
            }
            return p;
        }

        /// <summary>Looks out, shoots, hides again.</summary>
        public static Stance CoverShot(Armed w, float k, Build b) => Cover(w, 0, Soft(0.02f, Hit * 0.7f, k) * (1 - Soft(0.66f, 0.92f, k)), Kick(k), b);

        /// <summary>Flat on the ground, face down, elbows under the chest, heels apart.</summary>
        public static Stance Prone(Armed w, float t, float kick, Build b)
        {
            var p = Upright(b.Girth); float breath = Wave(t, 1.3f), fat = Mathf.Max(0, b.Girth - 1) * 0.1f; p.At = V(0, 0.145f + fat - Hip, -0.28f - kick * 0.02f);
            p.Hips = V(86, 0, 0); p.Torso = V(-9, 0, 0); p.Chest = V(-17 + breath * 0.6f - kick * 2, 0, 0); p.Neck = V(-26, 0, 5); p.Head = V(-27, 0, 9);
            p.FootL = new Foot { At = V(-0.24f, 0.03f, -1.24f), Roll = 84, Yaw = -32, Knee = V(-0.5f, -1, 0.1f) }; p.FootR = new Foot { At = V(0.25f, 0.03f, -1.22f), Roll = 84, Yaw = 32, Knee = V(0.5f, -1, 0.1f) };
            if (w == Armed.Rifle) p.Rifle(V(0.1f, 0.315f + fat, 0.5f - kick * 0.04f), V(0, 0.05f + 0.1f * kick, 1), V(1, -0.9f, 0.1f), V(-0.7f, -1, 0.1f), b.Girth);
            else { p.Pistol(V(0.05f, 0.3f + fat + 0.06f * kick, 0.72f - 0.05f * kick), V(0, 0.4f * kick, 1), V(1, -0.8f, 0)); p.ArmL = p.ArmL.To(Bone.Root, V(-0.01f, 0.25f + fat, 0.7f), V(-1, -0.8f, 0), V(0.6f, 0.2f, 0.7f), V(0.6f, 0.5f, -0.2f), 40); }
            return p;
        }

        /// <summary>Breaks the weapon open at the chest and feeds four rounds one by one.</summary>
        public static Stance Reload(Armed w, float k, bool low, Build b)
        {
            var p = low ? Cover(w, k * 3, 0, 0, b) : Ready(w, 0, b); float y = low ? 0.56f : 1.12f, z = low ? 0.18f : 0.06f, n = Mathf.Repeat(Mathf.Clamp01((k - 0.15f) / 0.7f) * 4, 1), feed = Mathf.Sin(n * Mathf.PI), on = Soft(0, 0.12f, k) * (1 - Soft(0.9f, 1, k));
            p.Neck = V(8, 0, 0); p.Head = V(16, low ? 0 : -14, 0);
            if (w == Armed.Rifle) { p.Rifle(Vector3.Lerp(p.Tool, V(0.13f, y, 0.3f + z), on), Vector3.Slerp(p.ToolAlong, V(-0.5f, 0.42f, 0.75f), on), V(1, -0.6f, -0.4f), V(-0.8f, -1, 0), b.Girth); var gate = p.Tool + p.ToolAlong * 0.04f; p.ArmR = p.ArmR.To(Bone.Root, Vector3.Lerp(V(0.2f, y - 0.16f, 0.16f + z), gate + V(0.05f, -0.01f, 0), feed), V(1, -0.7f, -0.3f), V(-0.6f, 0.3f, 0.6f), V(-0.5f, 0.1f, 0.3f), 40); }
            else { var gun = V(-0.06f, y + 0.03f, 0.36f + z); p.Pistol(Vector3.Lerp(V(0.17f, y, 0.33f + z), gun + V(0.12f, 0, -0.02f), on), V(-0.35f, 0.75f, 0.5f), V(1, -0.7f, -0.3f)); p.ArmL = p.ArmL.To(Bone.Root, Vector3.Lerp(V(-0.16f, y - 0.2f, 0.2f + z), gun + V(-0.02f, 0.02f, 0.04f), feed), V(-1, -0.7f, -0.2f), V(0.7f, 0.35f, 0.4f), V(0.3f, -0.4f, -0.4f), 42); }
            return p;
        }

        /// <summary>A knife or a bottle: the whole body winds up like a spring, the arm comes last.</summary>
        public static Stance Throw(float k, Build b)
        {
            float wind = Gather(k), go = Soft(Hit * 0.84f, Hit * 1.12f, k) * (1 - Soft(0.62f, 1, k)); var p = Ready(Armed.None, 0, b);
            p.At = V(0.03f * wind, -0.07f - 0.05f * go, -0.09f * wind + 0.13f * go); p.Hips = V(5 - 4 * wind + 7 * go, 20 + 24 * wind - 30 * go, 0); p.Torso = V(5 - 8 * wind + 10 * go, 10 * wind - 10 * go, 0); p.Chest = V(6 - 13 * wind + 15 * go, 20 * wind - 20 * go, 0); p.Neck = V(-4, -26 * wind + 24 * go, 0); p.Head = V(-4, -28 * wind + 24 * go, 0);
            p.FootL.At = V(-0.16f, 0.05f * wind * (1 - go), 0.2f + 0.2f * go); p.FootR.Roll = 10 + 34 * go;
            var hold = V(0.25f, 1.2f, 0.3f); hold = Vector3.Lerp(hold, V(0.36f, 1.66f, -0.2f), wind); hold = Vector3.Lerp(hold, V(0.04f, 1.12f, 0.98f), go); p.ArmR = p.ArmR.Fist(Bone.Root, hold, Vector3.Slerp(V(0, 1, 0.1f), V(0.1f, 0.5f, 1), go), V(1, 0.1f - 0.5f * go, -0.3f)); p.ArmR.Curl = go > 0.5f ? 10 : 55;
            p.ArmL = new Arm { Upper = V(-62 * wind - 8, 0, -22 - 14 * go), Fore = V(-24 - 46 * go, 0, 0), Curl = 12 }; return p;
        }

        /// <summary>Cuts from above the shoulder across the body, the weight goes to the front leg.</summary>
        public static Stance Slash(float k, Build b)
        {
            float wind = Gather(k), go = Soft(Hit * 0.84f, Hit * 1.15f, k) * (1 - Soft(0.64f, 1, k)); var p = Ready(Armed.Machete, 0, b);
            p.At = V(0, -0.08f - 0.09f * go, -0.07f * wind + 0.17f * go); p.Hips = V(5 + 6 * go, 20 + 20 * wind - 42 * go, 0); p.Torso = V(6 - 8 * wind + 9 * go, 10 * wind - 12 * go, 0); p.Chest = V(7 - 10 * wind + 13 * go, 18 * wind - 24 * go, 0); p.Neck = V(-6, -22 * wind + 32 * go, 0); p.Head = V(-6, -24 * wind + 32 * go, 0);
            p.FootL.At.z += 0.22f * go; p.FootR.Roll = 8 + 30 * go; var hold = Vector3.Lerp(V(0.34f, 1.05f, 0.24f), V(0.36f, 1.66f, -0.08f), wind); hold = Vector3.Lerp(hold, V(-0.06f, 0.92f, 0.82f), go);
            p.ArmR = p.ArmR.Fist(Bone.Root, hold, Vector3.Slerp(Vector3.Slerp(V(-0.2f, 1, 0.5f), V(0.25f, 0.6f, -0.9f), wind), V(-0.45f, -0.35f, 0.85f), go), V(1, -0.3f, -0.4f)); return p;
        }

        /// <summary>Both palms into the chest of the one who stands too near.</summary>
        public static Stance Shove(float k, Build b)
        {
            float wind = Gather(k), go = Soft(Hit * 0.84f, Hit * 1.1f, k) * (1 - Soft(0.6f, 1, k)); var p = Ready(Armed.None, 0, b);
            p.At = V(0, -0.1f - 0.05f * wind - 0.05f * go, -0.08f * wind + 0.22f * go); p.Hips = V(6 + 10 * go, 8, 0); p.Torso = V(8 - 6 * wind + 2 * go, 0, 0); p.Chest = V(8 - 8 * wind + 2 * go, -4, 0); p.Neck = V(-12 * go - 4, 0, 0); p.Head = V(-14 * go - 4, 0, 0); p.FootL.At.z += 0.26f * go; p.FootR.Roll = 8 + 32 * go;
            for (int i = 0; i < 2; i++) { float s = i == 0 ? -1 : 1; ref Arm a = ref i == 0 ? ref p.ArmL : ref p.ArmR; a = a.To(Bone.Root, Vector3.Lerp(V(s * 0.17f, 1.2f, 0.3f - 0.05f * wind), V(s * 0.13f, 1.2f, 1.04f), go), V(s, -0.7f, -0.4f), V(s * 0.1f, 1, 0.15f + 0.1f * go), V(0, 0.1f, 1), 6); }
            return p;
        }

        /// <summary>A bullet finds him: first the place that was hit goes back, then the rest of the body follows. side: minus one is his left shoulder.</summary>
        public static Stance Struck(Armed w, float k, float side, Build b)
        {
            float jerk = Mathf.Min(1, k * 14) * Mathf.Exp(-Mathf.Max(0, k - 0.07f) * 5), late = Soft(0.04f, 0.2f, k) * (1 - Soft(0.45f, 1, k)); var p = Ready(w, 0, b);
            p.At += V(0.03f * side * late, -0.1f * late, -0.1f * late); p.Torso += V(-9 * jerk + 15 * late, 15 * side * jerk, 0); p.Chest += V(-13 * jerk + 15 * late, 24 * side * jerk, -7 * side * late); p.Neck.x += 13 * jerk; p.Head += V(17 * jerk + 7 * late, -9 * side * jerk, 11 * side * late); p.FootR.At.z -= 0.15f * late;
            if (w == Armed.Revolver) p.Pistol(V(0.27f, 1.06f - 0.12f * late, 0.33f + 0.1f * late), V(0.1f, -0.25f - 0.8f * late, 1), V(0.9f, -0.6f, -0.6f));
            if (side < 0 || w == Armed.Rifle) return p;
            p.ArmL = p.ArmL.To(Bone.Chest, Vector3.Lerp(V(-0.12f, 0, b.Breast + 0.1f), V(0.13f, 0.07f, b.Breast + 0.03f), late), V(-0.8f, -1, 0.2f), V(1, 0.4f, 0), V(0, 0, -1), 20); return p;
        }

        /// <summary>The knees give way first, then he goes over on his back. At the end of k he lies.</summary>
        public static Stance Fall(float k, Build b)
        {
            float knees = Soft(0, 0.38f, k), over = Mathf.Pow(Mathf.Clamp01((k - 0.28f) / 0.42f), 2), land = k > 0.7f ? Mathf.Exp(-(k - 0.7f) * 16) * Mathf.Sin((k - 0.7f) * 40) : 0, fat = Mathf.Max(0, b.Girth - 1) * 0.05f; var p = Upright(b.Girth);
            p.At = V(0, Mathf.Lerp(-0.42f * knees, 0.13f + fat - Hip, over) + 0.03f * land, -0.1f * knees - 0.2f * over); p.Hips = V(Mathf.Lerp(-9 * knees, -87, over), 9 * over, 0); p.Torso = V(13 * knees * (1 - over), 0, 4 * over); p.Chest = V(17 * knees * (1 - over) - 3 * over, 0, 3 * over); p.Neck = V(13 * knees * (1 - over), 6 * over, 0); p.Head = V(17 * knees * (1 - over) - 4 * over - 9 * land, 26 * over, 6 * over); p.Hat = V(-20 * over, 0, 0);
            p.FootL = new Foot { At = Vector3.Lerp(V(-0.15f, 0, 0.1f), V(-0.2f, 0.05f, 0.64f), over), Yaw = -10 - 18 * over, Roll = Mathf.Lerp(0, -62, over), Knee = V(-0.3f, 1, 0.6f) }; p.FootR = new Foot { At = Vector3.Lerp(V(0.17f, 0, 0.02f), V(0.22f, 0, 0.36f), over), Yaw = 16, Roll = -6 * over, Knee = V(0.5f, 1, 0.5f) };
            p.ArmL.Upper = Vector3.Lerp(p.ArmL.Upper, V(-12, 0, -68), over); p.ArmL.Fore = V(-20 - 26 * over, 0, 0); p.ArmR.Upper = Vector3.Lerp(p.ArmR.Upper, V(-4, 0, 38), over); p.ArmR.Fore = V(-22 - 40 * over, 0, 0); return p;
        }
    }
}
