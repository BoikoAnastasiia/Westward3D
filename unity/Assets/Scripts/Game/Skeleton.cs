using System;
using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>Puts the bones where a stance wants them: feet stay on the ground, hands reach their work, the shoulder blade goes up with the arm.</summary>
    public partial class Skeleton
    {
        class Side
        {
            public float S; public Transform Collar, ArmMid, Arm, ForeMid, Fore, Twist, Hand, Fingers, Tips, Thumb, LegMid, Leg, ShinMid, Shin, Foot, Toes;
            public float Upper, Lower, Thigh, Calf, Ankle, Heel, Ball;
        }

        public readonly Transform Root, Hips, Torso, Chest, Neck, Head, Hat, Tool;
        public Transform HandL => sides[0].Hand; public Transform HandR => sides[1].Hand;
        readonly Side[] sides; readonly float rise, big;
        /// <summary>The clothes the hands must not go into.</summary>
        public Shell Body;
        /// <summary>Forearm and hand of the left and of the right arm, two points and a thickness each: the cloth gives way under them.</summary>
        public readonly Vector4[] Press = new Vector4[10]; public Action Moved;
        const float Grip = Human.Grip;

        public Skeleton(Transform root, Func<string, Transform> bone, float rise)
        {
            Root = root; this.rise = rise; big = rise / Stance.Hip;
            Hips = bone("Hips"); Torso = bone("Torso"); Chest = bone("Chest"); Neck = bone("Neck"); Head = bone("Head"); Hat = bone("Hat"); Tool = Shapes.Group("Инструмент", root, Vector3.zero);
            sides = new Side[2];
            for (int i = 0; i < 2; i++)
            {
                string n = i == 0 ? "L" : "R"; var s = sides[i] = new Side { S = i == 0 ? -1 : 1 };
                s.Collar = bone("Collar" + n); s.ArmMid = bone("ArmMid" + n); s.Arm = bone("Arm" + n); s.ForeMid = bone("ForeMid" + n); s.Fore = bone("Fore" + n); s.Twist = bone("Twist" + n); s.Hand = bone("Hand" + n); s.Fingers = bone("Fingers" + n); s.Tips = bone("Tips" + n); s.Thumb = bone("Thumb" + n);
                s.LegMid = bone("LegMid" + n); s.Leg = bone("Leg" + n); s.ShinMid = bone("ShinMid" + n); s.Shin = bone("Shin" + n); s.Foot = bone("Foot" + n); s.Toes = bone("Toes" + n);
                s.Upper = s.Fore.localPosition.magnitude; s.Lower = s.Hand.localPosition.magnitude - Grip; s.Thigh = s.Shin.localPosition.magnitude; s.Calf = s.Foot.localPosition.magnitude;
            }
        }

        /// <summary>The height of the ankle and the length of the foot, taken before the first movement.</summary>
        public void Soles(float ankle, float ball) { foreach (var s in sides) { s.Ankle = ankle; s.Ball = ball; s.Heel = 0.055f; } }

        // Everything soft goes through two filters: it starts and stops without a jerk.
        float[] first, second; int at; float soft;
        float Ease(float v)
        {
            first[at] = Mathf.Lerp(first[at], v, soft); second[at] = Mathf.Lerp(second[at], first[at], soft); return second[at++];
        }
        Vector3 Ease(Vector3 v) => new Vector3(Ease(v.x), Ease(v.y), Ease(v.z));

        Transform On(Bone b) => b == Bone.Hips ? Hips : b == Bone.Chest ? Chest : b == Bone.Head ? Head : Root;
        Vector3 Point(Bone b, Vector3 p) => b == Bone.Root ? p * big : Root.InverseTransformPoint(On(b).TransformPoint(p));
        Quaternion Turned(Transform t) => Quaternion.Inverse(Root.rotation) * t.rotation;
        Vector3 Place(Transform t) => Root.InverseTransformPoint(t.position);
        void Turn(Transform t, Quaternion q) => t.rotation = Root.rotation * q;
        /// <summary>A bone hangs along minus y, the joint below bends towards z.</summary>
        static Quaternion Hang(Vector3 along, Vector3 bend) => Quaternion.LookRotation(Vector3.ProjectOnPlane(bend, along), -along);

        /// <summary>speed is how fast he takes the new stance, zero seconds of dt or no history puts him there at once.</summary>
        public void Take(Stance p, float speed, float dt)
        {
            bool now = first == null || dt <= 0;
            if (first == null) { first = new float[128]; second = new float[128]; }
            soft = now ? 1 : 1 - Mathf.Exp(-speed * dt); at = 0;
            Hips.localPosition = Vector3.up * rise + Ease(p.At) * big; Hips.localRotation = Quaternion.Euler(Ease(p.Hips));
            Torso.localRotation = Quaternion.Euler(Ease(p.Torso)); Chest.localRotation = Quaternion.Euler(Ease(p.Chest)); Neck.localRotation = Quaternion.Euler(Ease(p.Neck)); Head.localRotation = Quaternion.Euler(Ease(p.Head)); Hat.localRotation = Quaternion.Euler(Ease(p.Hat));
            Legs(Easy(p.FootL), Easy(p.FootR), now, dt);
            Hold(p); Reach(sides[0], p.ArmL); Reach(sides[1], p.ArmR); Faded(dt); Touch();
        }

        Foot Easy(Foot f) => new Foot { At = Ease(f.At), Knee = Ease(f.Knee), Roll = Ease(f.Roll), Yaw = Ease(f.Yaw) };

        float sag;
        void Legs(Foot l, Foot r, bool now, float dt)
        {
            var feet = new[] { l, r }; var ankles = new Vector3[2]; var turns = new Quaternion[2];
            for (int i = 0; i < 2; i++)
            {
                var s = sides[i]; var f = feet[i]; var yaw = Quaternion.Euler(0, f.Yaw, 0); turns[i] = yaw * Quaternion.Euler(f.Roll, 0, 0);
                float pivot = f.Roll > 0 ? s.Ball : -s.Heel; ankles[i] = f.At * big + yaw * Vector3.forward * pivot + turns[i] * new Vector3(0, s.Ankle, -pivot);
            }
            // Hips come down when a foot is too far, but softly: at every step they must not fall and jump up again.
            float need = 0;
            for (int i = 0; i < 2; i++)
            {
                var s = sides[i]; var hip = Place(s.Leg); var way = ankles[i] - hip; float most = (s.Thigh + s.Calf) * 0.997f, flat = way.x * way.x + way.z * way.z;
                if (way.sqrMagnitude > most * most && flat < most * most && way.y < 0) need = Mathf.Max(need, -way.y - Mathf.Sqrt(most * most - flat));
            }
            sag = now ? need : Mathf.Lerp(sag, need, 1 - Mathf.Exp(-(need > sag ? 16 : 5) * dt)); Hips.localPosition += Vector3.down * sag;
            for (int i = 0; i < 2; i++)
            {
                var s = sides[i]; var hip = Place(s.Leg); var (upper, lower) = Bend(hip, ankles[i], s.Thigh, s.Calf, Quaternion.Euler(0, feet[i].Yaw * 0.6f, 0) * feet[i].Knee, false);
                Turn(s.Leg, upper); Turn(s.Shin, lower); Turn(s.Foot, turns[i]); s.Toes.localRotation = Quaternion.Euler(-Mathf.Clamp(feet[i].Roll, 0, 50), 0, 0);
                s.LegMid.localRotation = Half(s.Leg); s.ShinMid.localRotation = Half(s.Shin);
            }
        }

        static Quaternion Half(Transform t) => Quaternion.Slerp(Quaternion.identity, t.localRotation, 0.5f);

        /// <summary>Two bones from a to b with the joint towards the pole. An elbow bends forward, a knee back.</summary>
        static (Quaternion, Quaternion) Bend(Vector3 a, Vector3 b, float one, float two, Vector3 pole, bool elbow)
        {
            var way = b - a; float far = Mathf.Clamp(way.magnitude, Mathf.Abs(one - two) + 0.01f, (one + two) * 0.999f); var dir = way.normalized;
            var side = Vector3.ProjectOnPlane(pole, dir).normalized; if (side == Vector3.zero) side = Vector3.ProjectOnPlane(Vector3.forward + Vector3.up * 0.1f, dir).normalized;
            float cos = Mathf.Clamp((one * one + far * far - two * two) / (2 * one * far), -1, 1); var joint = a + dir * (one * cos) + side * (one * Mathf.Sqrt(1 - cos * cos));
            var upper = joint - a; var lower = a + dir * far - joint; var bend = elbow ? -side : side;
            return (Hang(upper, bend), Hang(lower, bend));
        }

        void Hold(Stance p)
        {
            if (p.ToolAlong == Vector3.zero) return;
            var on = Turned(On(p.ToolOn)); Tool.localPosition = Point(p.ToolOn, p.Tool); Tool.localRotation = on * Quaternion.LookRotation(p.ToolAlong, -p.ToolBlade);
        }

        /// <summary>For the checks: how deep a hand that holds nothing is in the clothes, in metres.</summary>
        public float Sunk() { float most = 0; foreach (var s in sides) { var end = Place(s.Hand); var down = Turned(s.Hand) * Vector3.down; most = Mathf.Max(most, Mathf.Max(Out(end, 0.02f, 5).magnitude, Out(end + down * Grip, 0.02f, 5).magnitude)); } return most; }


        /// <summary>The way out of the clothes for a ball with this centre, zero when it is outside.</summary>
        Vector3 Out(Vector3 at, float ball, int parts = 3)
        {
            if (Body == null) return Vector3.zero;
            var world = Root.TransformPoint(at); var best = Vector3.zero; float most = 0;
            for (int i = 0; i < parts; i++)
            {
                var bone = i == 0 ? Hips : i == 1 ? Torso : i == 2 ? Chest : sides[i - 3].Leg; var p = bone.InverseTransformPoint(world); float deep = Body.Depth(i, p) + ball;
                if (deep > most && deep < 0.3f) { most = deep; best = Turned(bone) * (parts > 3 ? new Vector3(p.x + (at.x > 0 ? 1 : -1) * 0.12f, 0, p.z * 0.5f) : new Vector3(p.x, 0, p.z)).normalized * deep; }
            }
            return best;
        }

        /// <summary>The way in front of the other forearm, when two arms are crossed on the chest.</summary>
        Vector3 Over(Side other, Vector3 elbow, Vector3 wrist)
        {
            Vector3 a = Place(other.Fore), b = Place(other.Hand), front = Turned(Chest) * Vector3.forward, best = Vector3.zero; float most = 0;
            for (int i = 0; i <= 6; i++)
                for (int k = 0; k <= 6; k++)
                {
                    var gap = Vector3.Lerp(elbow, wrist, i / 6f) - Vector3.Lerp(a, b, k / 6f); float need = Mathf.Lerp(0.046f, 0.032f, i / 6f) + Mathf.Lerp(0.046f, 0.032f, k / 6f), ahead = Vector3.Dot(gap, front), aside = (gap - front * ahead).magnitude;
                    if (aside < need && Mathf.Sqrt(need * need - aside * aside) - ahead is float deep && deep > most) { most = deep; best = front * deep; }
                }
            return best;
        }

        /// <summary>Where a stick lies in the fist, from the middle of the hand towards the palm.</summary>
        public static Vector3 Held(float side) => new Vector3(-side * 0.03f, 0, 0);

        void Touch()
        {
            float size = Root.lossyScale.x;
            for (int i = 0; i < 2; i++)
            {
                var s = sides[i]; Vector3 elbow = s.Fore.position, palm = s.Hand.position, wrist = s.Hand.TransformPoint(Vector3.up * Grip), tip = s.Hand.TransformPoint(Vector3.down * 0.05f);
                void Set(int n, Vector3 a, Vector3 b, float ball) { Press[n] = new Vector4(a.x, a.y, a.z, ball * size); Press[n + 1] = b; }
                Set(i * 4, Vector3.Lerp(elbow, wrist, 0.15f), wrist, 0.046f); Set(i * 4 + 2, wrist, tip, 0.036f);
            }
            Press[8] = Hips.position; Press[9] = Neck.position; Moved?.Invoke();
        }

        void Reach(Side s, Arm a)
        {
            bool fresh = a.Reach > 0 && second[at] < 0.02f; float usual = soft;
            float w = Mathf.Clamp01(Ease(a.Reach)); var frame = Turned(On(a.On)); if (fresh) soft = 1; // the point does not travel while the arm is still free
            var hold = a.Reach > 0 ? Ease(Point(a.On, a.Hold)) : Same(3); var pole = a.Reach > 0 ? Ease(frame * a.Elbow) : Same(3); bool fist = a.Grip != Vector3.zero;
            var hand = Ease(a.Reach > 0 ? fist ? frame * a.Grip : frame * a.Fingers : new Vector3(second[at], second[at + 1], second[at + 2])); var palm = a.Reach > 0 && !fist ? Ease(frame * a.Palm) : Same(3); float grip = a.Reach > 0 ? Ease(fist ? 1 : 0) : Same(1).x;
            soft = usual;
            var up = Quaternion.Euler(Ease(a.Upper)); var low = Quaternion.Euler(Ease(a.Fore)); float curl = Ease(a.Curl), shrug = Ease(a.Shrug);
            var chest = Turned(Chest); s.Collar.localRotation = Quaternion.identity;
            Quaternion upper = chest * up, fore = upper * low, wrist = fore;
            // First with the shoulder at rest, then again after the shoulder blade has moved.
            for (int pass = 0; pass < 2; pass++)
            {
                upper = chest * up; fore = upper * low; wrist = fore * Quaternion.Euler(4, 0, 0);
                if (w > 0.001f)
                {
                    var shoulder = Place(s.Arm); Vector3 target = hold, side = pole; Quaternion u, f, h = Quaternion.identity;
                    for (int turn = 0; ; turn++)
                    {
                    (u, f) = Bend(shoulder, target, s.Upper, s.Lower + Grip, side, true);
                    if (hand.sqrMagnitude > 0.01f)
                        for (int k = 0; k < 2; k++)
                        {
                            var away = f * Vector3.down; Quaternion flat = fore, round = fore;
                            if (grip > 0.001f) round = Quaternion.LookRotation(hand, -away);
                            if (grip < 0.999f && palm.sqrMagnitude > 0.01f) { var x = -s.S * Vector3.ProjectOnPlane(palm, hand).normalized; flat = Quaternion.LookRotation(Vector3.Cross(x, -hand.normalized), -hand); }
                            h = Quaternion.Slerp(flat, round, grip); (u, f) = Bend(shoulder, target - h * (Vector3.down * Grip + Held(s.S) * grip), s.Upper, s.Lower, side, true);
                        }
                    else h = f;
                    if (turn == 4 || a.Reach <= 0) break;
                    // The hand lies on the clothes, a centimetre of the cloth gives way. The elbow goes round the body.
                    Vector3 joint = shoulder + u * Vector3.down * s.Upper, end = joint + f * Vector3.down * s.Lower, tip = target + h * Vector3.down * 0.05f, push = Vector3.zero;
                    foreach (var way in new[] { Out(target, 0.016f), Out(tip, 0.01f), Out(end, 0.026f), a.On == Bone.Chest && s.S > 0 ? Over(sides[0], joint, end) : Vector3.zero }) if (way.sqrMagnitude > push.sqrMagnitude) push = way;
                    var bent = Out(Vector3.Lerp(joint, end, 0.5f), 0.034f); target += push + bent * 0.5f; side = side.normalized + (bent + Out(joint, 0.04f)) * 8;
                    if (push == Vector3.zero && bent == Vector3.zero) break;
                    }
                    upper = Quaternion.Slerp(upper, u, w); fore = Quaternion.Slerp(fore, f, w); wrist = Quaternion.Slerp(wrist, h, w);
                }
                if (pass == 1) break;
                var go = Quaternion.Inverse(chest) * (upper * Vector3.down); float lift = Mathf.Max(0, Vector3.Angle(Vector3.down, go) - 22) * 0.27f + shrug;
                s.Collar.localRotation = Quaternion.Euler(0, -s.S * go.z * 15, s.S * lift);
            }
            // An arm that hangs or swings goes round the hips and the thighs: the whole arm moves a little outwards from the shoulder.
            for (int turn = 0; turn < 7 && w < 0.99f; turn++)
            {
                Vector3 shoulder = Place(s.Arm), joint = shoulder + upper * Vector3.down * s.Upper, end = joint + fore * Vector3.down * s.Lower, down = wrist * Vector3.down, push = Vector3.zero;
                foreach (var way in new[] { Out(Vector3.Lerp(joint, end, 0.6f), 0.04f, 5), Out(end, 0.032f, 5), Out(end + down * Grip, 0.036f, 5), Out(end + down * (Grip + 0.08f), 0.02f, 5) }) if (way.sqrMagnitude > push.sqrMagnitude) push = way;
                if (push.sqrMagnitude < 1e-6f) break; var q1 = Quaternion.FromToRotation(end - shoulder, end + push * Mathf.Min(1, (1 - w) * 8) - shoulder); upper = q1 * upper; fore = q1 * fore; wrist = q1 * wrist;
            }
            Turn(s.Arm, upper); Turn(s.Fore, fore); Turn(s.Hand, wrist);
            s.ArmMid.localRotation = Half(s.Arm); s.ForeMid.localRotation = Half(s.Fore);
            var q = s.Hand.localRotation; float n = Mathf.Sqrt(q.y * q.y + q.w * q.w); s.Twist.localRotation = n > 1e-4f ? new Quaternion(0, q.y / n, 0, q.w / n) : Quaternion.identity;
            s.Fingers.localRotation = Quaternion.Euler(0, 0, -s.S * curl); s.Tips.localRotation = Quaternion.Euler(0, 0, -s.S * curl * 1.1f);
            s.Thumb.localRotation = Quaternion.Euler(-curl * 0.3f, -s.S * curl * 1.6f, 0); // over the fingers
        }

        /// <summary>Keeps the last values: an arm that comes down remembers where it was.</summary>
        Vector3 Same(int n) { var v = new Vector3(second[at], n > 1 ? second[at + 1] : 0, n > 2 ? second[at + 2] : 0); for (int i = 0; i < n; i++) first[at + i] = second[at + i]; at += n; return v; }
    }
}
