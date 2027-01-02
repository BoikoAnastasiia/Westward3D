using System;
using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>A ready movement of the whole body, 30 frames a second, made by source/motions.py. The numbers of a frame are described there.</summary>
    public class Motion
    {
        public const float Fps = 30;
        public readonly int Frames, Shot; readonly int wide; readonly float[] all;
        static readonly Dictionary<string, Motion> known = new Dictionary<string, Motion>();
        public static Motion Get(string name) => known.TryGetValue(name, out var m) && m != null ? m : known[name] = new Motion(Resources.Load<TextAsset>("Motions/" + name).bytes);
        Motion(byte[] b) { Frames = BitConverter.ToInt32(b, 0); wide = BitConverter.ToInt32(b, 4); Shot = BitConverter.ToInt32(b, 8); all = new float[Frames * wide]; Buffer.BlockCopy(b, 12, all, 0, all.Length * 4); }
        public float Seconds => (Frames - 1) / Fps;

        int a, b; float k;
        /// <summary>Looks at this moment: everything below is read there.</summary>
        public Motion At(float seconds) { float f = Mathf.Clamp(seconds * Fps, 0, Frames - 1); a = Mathf.Min((int)f, Frames - 1); b = Mathf.Min(a + 1, Frames - 1); k = f - a; a *= wide; b *= wide; return this; }
        public float One(int i) => Mathf.Lerp(all[a + i], all[b + i], k);
        public Vector3 Place(int i) => new Vector3(One(i), One(i + 1), One(i + 2));
        public Quaternion Turn(int i) => Quaternion.Slerp(new Quaternion(all[a + i], all[a + i + 1], all[a + i + 2], all[a + i + 3]), new Quaternion(all[b + i], all[b + i + 1], all[b + i + 2], all[b + i + 3]), k);
        public const int Hips = 0, FootL = 3, FootR = 6, Body = 9, Side = 29, OneSide = 28, Ends = 85, Along = 89, Top = 92, Both = 95;
    }

    public partial class Skeleton
    {
        /// <summary>How a movement is changed for this moment: lift turns the chest and the weapon up in degrees, kick is the push of a shot from 0 to 1, belly lifts a fat man who lies.</summary>
        public struct Fit { public float Lift, Kick, Belly; }

        // Between two movements nothing jumps: the difference from the last picture fades away.
        Transform[] bones; Quaternion[] was; Vector3 hipsWas; Quaternion toolWas; Armed held; float fade, left;
        Transform[] Moving()
        {
            if (bones != null) return bones; var l = new List<Transform> { Hips, Torso, Chest, Neck, Head };
            foreach (var s in sides) l.AddRange(new[] { s.Collar, s.ArmMid, s.Arm, s.ForeMid, s.Fore, s.Twist, s.Hand, s.Fingers, s.Tips, s.Thumb, s.LegMid, s.Leg, s.ShinMid, s.Shin, s.Foot, s.Toes }); was = new Quaternion[l.Count]; return bones = l.ToArray();
        }
        /// <summary>Call it before the first frame of a new movement.</summary>
        public void Fade(float seconds) { var all = Moving(); for (int i = 0; i < all.Length; i++) was[i] = all[i].localRotation; hipsWas = Hips.localPosition; toolWas = Tool.localRotation; fade = left = seconds; }
        void Faded(float dt)
        {
            if (left <= 0) return; left -= dt; float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(left / fade)); var all = Moving();
            for (int i = 0; i < all.Length; i++) all[i].localRotation = Quaternion.Slerp(all[i].localRotation, was[i], k); Hips.localPosition = Vector3.Lerp(Hips.localPosition, hipsWas, k); Tool.localRotation = Quaternion.Slerp(Tool.localRotation, toolWas, k);
        }

        /// <summary>Shows one moment of a movement. The turns of all bones come from it, the feet stand where its feet stood, the left hand holds our weapon.</summary>
        public void Play(Motion m, float seconds, Armed what, Fit fit, float dt)
        {
            m.At(seconds); var lift = Quaternion.Euler(-fit.Lift - fit.Kick * 5, fit.Kick * 2, 0); var half = Quaternion.Slerp(Quaternion.identity, lift, 0.5f);
            Hips.localPosition = m.Place(Motion.Hips) * rise + new Vector3(0, fit.Belly, -0.025f * fit.Kick);
            Turn(Hips, m.Turn(Motion.Body)); Turn(Torso, half * m.Turn(Motion.Body + 4)); Turn(Chest, lift * m.Turn(Motion.Body + 8)); Turn(Neck, half * m.Turn(Motion.Body + 12)); Turn(Head, Quaternion.Slerp(Quaternion.identity, lift, 0.3f) * m.Turn(Motion.Body + 16));
            for (int i = 0; i < 2; i++)
            {
                var s = sides[i]; int at = Motion.Side + i * Motion.OneSide; var ankle = m.Place(i == 0 ? Motion.FootL : Motion.FootR) * rise; ankle.y += s.Ankle - 0.083f * rise;
                var thigh = m.Turn(at + 16); var (upper, lower) = Bend(Place(s.Leg), ankle, s.Thigh, s.Calf, thigh * Vector3.forward, false); Turn(s.Leg, upper); Turn(s.Shin, lower); Turn(s.Foot, m.Turn(at + 24)); s.Toes.localRotation = Quaternion.Euler(m.One(Motion.Ends + i * 2 + 1), 0, 0);
                s.LegMid.localRotation = Half(s.Leg); s.ShinMid.localRotation = Half(s.Shin);
                s.Collar.localRotation = m.Turn(at); Turn(s.Arm, lift * m.Turn(at + 4)); Turn(s.Fore, lift * m.Turn(at + 8)); Turn(s.Hand, lift * m.Turn(at + 12)); float curl = m.One(Motion.Ends + i * 2); Fist(s, curl);
            }
            var along = lift * m.Place(Motion.Along).normalized; var top = Vector3.ProjectOnPlane(lift * m.Place(Motion.Top), along).normalized; along = Quaternion.AngleAxis(-fit.Kick * (what == Armed.Revolver ? 24 : 5), Vector3.Cross(top, along)) * along; top = Vector3.ProjectOnPlane(top, along).normalized;
            // The weapon goes after the hands, also while one movement grows into another.
            if (along != Vector3.zero) Tool.localRotation = Quaternion.LookRotation(along, top);
            if (what == Armed.Rifle || what == Armed.Revolver) Fist(sides[1], 62); else if (what == Armed.Bow) Fist(sides[0], 64);
            foreach (var s in sides) Mids(s); if (what != held) { toolWas = Tool.localRotation; held = what; } Faded(dt); along = Tool.localRotation * Vector3.forward; top = Tool.localRotation * Vector3.up;
            if (what == Armed.Rifle)
            {
                // The trigger is at the first finger of the right hand, the stock goes past the wrist to the shoulder.
                Tool.localPosition = Place(sides[1].Hand) + Turned(sides[1].Hand) * Held(1) + along * 0.06f + top * 0.045f;
                float both = m.One(Motion.Both); if (both > 0.01f) { Support(sides[0], Tool.localPosition + along * 0.2f - top * 0.028f, along, top, both); Mids(sides[0]); }
            }
            else if (what == Armed.Bow) Tool.localPosition = Place(sides[0].Hand) + Turned(sides[0].Hand) * Held(-1);
            else if (what == Armed.Revolver) Pistol = Root.rotation * Quaternion.LookRotation(top, -along);
            Touch();
        }
        /// <summary>How the revolver is turned in this moment.</summary>
        public Quaternion Pistol;

        void Fist(Side s, float curl) { s.Fingers.localRotation = Quaternion.Euler(0, 0, -s.S * curl); s.Tips.localRotation = Quaternion.Euler(0, 0, -s.S * curl * 1.1f); s.Thumb.localRotation = Quaternion.Euler(-curl * 0.3f, -s.S * curl * 1.6f, 0); }

        void Mids(Side s)
        {
            s.ArmMid.localRotation = Half(s.Arm); s.ForeMid.localRotation = Half(s.Fore); var q = s.Hand.localRotation; float n = Mathf.Sqrt(q.y * q.y + q.w * q.w); s.Twist.localRotation = n > 1e-4f ? new Quaternion(0, q.y / n, 0, q.w / n) : Quaternion.identity;
        }

        /// <summary>The left palm under the fore-end, the elbow stays where the movement had it.</summary>
        void Support(Side s, Vector3 hold, Vector3 along, Vector3 top, float k)
        {
            var aside = Vector3.Cross(top, along); var fingers = (aside + along * 0.55f).normalized; var x = -s.S * Vector3.ProjectOnPlane(top, fingers).normalized; var hand = Quaternion.LookRotation(Vector3.Cross(x, -fingers), -fingers);
            var shoulder = Place(s.Arm); var elbow = Place(s.Fore) - shoulder; var wrist = hold - top * 0.02f - hand * (Vector3.down * Grip);
            var (u, f) = Bend(shoulder, wrist, s.Upper, s.Lower, elbow - Vector3.Project(elbow, wrist - shoulder), true); Quaternion a = Turned(s.Arm), b = Turned(s.Fore), c = Turned(s.Hand);
            Turn(s.Arm, Quaternion.Slerp(a, u, k)); Turn(s.Fore, Quaternion.Slerp(b, f, k)); Turn(s.Hand, Quaternion.Slerp(c, hand, k)); Fist(s, Mathf.Lerp(30, 46, k));
        }
    }
}
