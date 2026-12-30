using UnityEngine;

namespace Westward
{
    /// <summary>How the joints are bent, in degrees. Minus lifts a leg or an arm forward, plus bends a knee.</summary>
    public struct Pose
    {
        /// <summary>The hips moved from where they are when he stands.</summary>
        public Vector3 At;
        public Vector3 Hips, Torso, Head, ArmL, ArmR, ForeL, ForeR, LegL, LegR, ShinL, ShinR, Hat;

        static float Wave(float t, float speed = 1) => Mathf.Sin(t * speed);

        /// <summary>Weight on one leg, slow breath, eyes wander. Now and then he stretches or looks far away.</summary>
        public static Pose Stand(float t, float own)
        {
            t += own * 17; float side = Mathf.Clamp(Wave(t, 0.23f) * 3, -1, 1), breath = Wave(t, 1.5f);
            var p = new Pose
            {
                At = new Vector3(side * 0.022f, -0.006f, 0), Hips = new Vector3(0, 0, -side * 2.2f), Torso = new Vector3(1 + breath * 0.8f, 0, side * 2.6f),
                Head = new Vector3(2 + Wave(t, 0.31f) * 4, Wave(t, 0.37f) * 22 * Mathf.Clamp01(Wave(t, 0.17f) + 0.6f), -side), ArmL = new Vector3(4 + breath, 0, -9), ArmR = new Vector3(4 + breath, 0, 9), ForeL = new Vector3(-16, 0, 0), ForeR = new Vector3(-16, 0, 0),
                LegL = new Vector3(side > 0 ? -4 : 1, 0, -3 + side * 2), LegR = new Vector3(side < 0 ? -4 : 1, 0, 3 + side * 2), ShinL = new Vector3(side > 0 ? 9 : 1, 0, 0), ShinR = new Vector3(side < 0 ? 9 : 1, 0, 0),
            };
            if (own > 0.5f) { p.ArmL = new Vector3(14, 0, -30); p.ArmR = new Vector3(14, 0, 30); p.ForeL = new Vector3(-44, 0, 62); p.ForeR = new Vector3(-44, 0, -62); } // hands on the belt
            float turn = t % 26;
            if (turn > 19 && turn < 23) // stretches with both arms up
            {
                float k = Mathf.Sin((turn - 19) / 4 * Mathf.PI);
                p.ArmL = Vector3.Lerp(p.ArmL, new Vector3(-168, 0, -14), k); p.ArmR = Vector3.Lerp(p.ArmR, new Vector3(-168, 0, 14), k); p.ForeL = Vector3.Lerp(p.ForeL, new Vector3(-38, 0, 0), k); p.ForeR = Vector3.Lerp(p.ForeR, new Vector3(-38, 0, 0), k);
                p.Torso.x -= 11 * k; p.Head.x -= 14 * k; p.At.y += 0.012f * k;
            }
            else if (turn > 8 && turn < 13) // looks far away from under his hand
            {
                float k = Mathf.Min(1, Mathf.Min(turn - 8, 13 - turn) * 2.5f);
                p.ArmR = Vector3.Lerp(p.ArmR, new Vector3(-104, 0, 38), k); p.ForeR = Vector3.Lerp(p.ForeR, new Vector3(-112, 0, -58), k); p.Head = Vector3.Lerp(p.Head, new Vector3(-2, Mathf.Sin((turn - 8) * 1.25f) * 34, 0), k); p.Torso.y += Mathf.Sin((turn - 8) * 1.25f) * 12 * k;
            }
            return p;
        }

        /// <summary>fast 0 is a stroll, 1 is a jog.</summary>
        public static Pose Walk(float phase, float fast, bool loaded, float girth)
        {
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase), reach = Mathf.Lerp(24, 37, fast), knee = Mathf.Lerp(46, 88, fast), arms = loaded ? 5 : Mathf.Lerp(24, 40, fast), bend = loaded ? -6 : Mathf.Lerp(-20, -78, fast), wide = 5 + Mathf.Max(0, girth - 1) * 26;
            return new Pose
            {
                At = new Vector3(s * 0.012f, -0.02f - Mathf.Abs(s) * Mathf.Lerp(0.028f, 0.045f, fast) + fast * 0.02f, 0), Hips = new Vector3(0, -s * 7, c * 2.5f),
                Torso = new Vector3(Mathf.Lerp(3, 9, fast), s * 12, -c * 2), Head = new Vector3(Mathf.Lerp(-1, -6, fast), -s * 5, 0),
                LegL = new Vector3(-s * reach - 3, 0, -1), LegR = new Vector3(s * reach - 3, 0, 1), ShinL = new Vector3(6 + knee * Mathf.Max(0, c) + 8 * Mathf.Max(0, -s), 0, 0), ShinR = new Vector3(6 + knee * Mathf.Max(0, -c) + 8 * Mathf.Max(0, s), 0, 0),
                ArmL = new Vector3(s * arms, 0, -wide), ArmR = new Vector3(-s * arms, 0, wide), ForeL = new Vector3(bend + s * 10, 0, 0), ForeR = new Vector3(bend - s * 10, 0, 0),
            };
        }

        /// <summary>One hand holds the tool or the bag on the shoulder.</summary>
        public Pose OnShoulder() { ArmR = new Vector3(-34, 0, 10); ForeR = new Vector3(-118, 0, -8); return this; }

        /// <summary>lift 1 is the axe drawn back, 0 is the axe in the tree.</summary>
        public static Pose Chop(float lift) => new Pose
        {
            At = new Vector3(Mathf.Lerp(-0.03f, 0.05f, lift), -0.06f, 0), Hips = new Vector3(0, Mathf.Lerp(-8, 24, lift), 0), Torso = new Vector3(Mathf.Lerp(17, 4, lift), Mathf.Lerp(-14, 44, lift), 0), Head = new Vector3(4, Mathf.Lerp(14, -62, lift), 0),
            ArmR = new Vector3(Mathf.Lerp(-68, -82, lift), Mathf.Lerp(-16, 4, lift), 0), ArmL = new Vector3(Mathf.Lerp(-66, -78, lift), Mathf.Lerp(26, 48, lift), 0), ForeR = new Vector3(Mathf.Lerp(-8, -58, lift), 0, 0), ForeL = new Vector3(-14, 0, 0),
            LegL = new Vector3(-24, 0, -9), LegR = new Vector3(12, 0, 12), ShinL = new Vector3(26, 0, 0), ShinR = new Vector3(17, 0, 0),
        };

        public static Pose Nail(float lift) => new Pose
        {
            At = new Vector3(0, -0.2f, 0), Torso = new Vector3(24, 6, 0), Head = new Vector3(6, -4, 0),
            ArmR = new Vector3(Mathf.Lerp(-42, -62, lift), 0, 8), ForeR = new Vector3(Mathf.Lerp(-38, -98, lift), 0, 0), ArmL = new Vector3(-58, 14, 0), ForeL = new Vector3(-30, 0, 0),
            LegL = new Vector3(-58, 0, -10), LegR = new Vector3(-12, 0, 12), ShinL = new Vector3(72, 0, 0), ShinR = new Vector3(58, 0, 0),
        };

        /// <summary>On his back in the grass, hands under the head, one leg over the other, the foot keeps time.</summary>
        public static Pose Lie(float t, float girth) => new Pose
        {
            At = new Vector3(0, -Figure.HipHeight + 0.125f * Mathf.Lerp(1, girth, 0.8f), 0), Hips = new Vector3(-90, 0, 0), Torso = new Vector3(9 + Wave(t, 1.2f) * 0.8f, 0, 0), Head = new Vector3(17, Wave(t, 0.21f) * 14, 0),
            ArmL = new Vector3(-187, 0, -50), ArmR = new Vector3(-187, 0, 50), ForeL = new Vector3(-14, 0, 118), ForeR = new Vector3(-14, 0, -118),
            LegL = new Vector3(-52, 0, 0), ShinL = new Vector3(97, 0, 0), LegR = new Vector3(-74, 0, -17), ShinR = new Vector3(62 + Wave(t, 3.1f) * 9 * Mathf.Clamp01(Wave(t, 0.4f) + 0.7f), 0, 0), Hat = new Vector3(16, 0, 0),
        };

        /// <summary>On a log, cuts a stick with a knife.</summary>
        public static Pose Whittle(float t, float seat, float girth)
        {
            float cut = Mathf.Repeat(t * 0.9f, 1), push = Mathf.Repeat(t, 9) > 6.8f ? 0 : cut < 0.45f ? Mathf.SmoothStep(0, 1, cut / 0.45f) : 1 - Mathf.SmoothStep(0, 1, (cut - 0.45f) / 0.55f), look = push == 0 && Mathf.Repeat(t, 9) > 7 ? 1 : 0;
            var p = Sit(seat, girth);
            p.Torso = new Vector3(17 - look * 8, 0, 0); p.Head = new Vector3(20 - look * 30, look * 22, 0);
            p.ArmL = new Vector3(-26, 0, -7); p.ForeL = new Vector3(-76, 0, 30); p.ArmR = new Vector3(-22 - push * 14, 0, 9); p.ForeR = new Vector3(-84 + push * 18, 0, -34);
            return p;
        }

        public static Pose Sit(float seat, float girth)
        {
            float up = seat + 0.1f, fall = Mathf.Asin(Mathf.Clamp((up - 0.04f - 0.555f) / Figure.Knee, -0.9f, 0.9f)) * Mathf.Rad2Deg, apart = 7 + Mathf.Max(0, girth - 1) * 22;
            return new Pose { At = new Vector3(0, up - Figure.HipHeight, 0), LegL = new Vector3(-90 + fall, 0, -apart), LegR = new Vector3(-90 + fall, 0, apart), ShinL = new Vector3(90 - fall + 4, 0, 0), ShinR = new Vector3(90 - fall - 10, 0, 0) };
        }

        /// <summary>On the ground with his back to the wall, arms folded, the hat over his eyes.</summary>
        public static Pose Doze(float t, float girth)
        {
            float breath = Wave(t, 1.05f);
            return new Pose
            {
                At = new Vector3(0, -Figure.HipHeight + 0.12f, 0), Hips = new Vector3(-14, 0, 0), Torso = new Vector3(4 + breath * 1.6f, 0, 0), Head = new Vector3(24 + breath * 2.4f, 0, 5),
                ArmL = new Vector3(-36, 0, -6), ArmR = new Vector3(-40, 0, 6), ForeL = new Vector3(-88, 0, 62), ForeR = new Vector3(-78, 0, -62),
                LegL = new Vector3(-73, 0, -8), ShinL = new Vector3(3, 0, 0), LegR = new Vector3(-118, 0, 9), ShinR = new Vector3(88, 0, 0), Hat = new Vector3(20, 0, 0),
            };
        }
    }
}
