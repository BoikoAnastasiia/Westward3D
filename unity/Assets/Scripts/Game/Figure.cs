using System;
using System.Collections.Generic;
using UnityEngine;
using Westward.Rules;

namespace Westward
{
    /// <summary>A person: bones, body, face, hair, clothes. Sizes are for a man two metres tall in his hat, looks change them.</summary>
    public class Figure
    {
        public const float HipHeight = 1.02f, Knee = 0.44f, Elbow = 0.3f;
        public static readonly Color Green = Shapes.Hex("#5E7440");
        public const string Shirt = "#C9B48C", Trousers = "#5A5345", Vest = "#6E4B32", Felt = "#7A5A3E", Boot = "#4A3020", Strap = "#5B3823", Pad = "#8A552F", Brass = "#C9A24A", Steel = "#A9AEB1";
        const string Coat = "#36415A", OwnerShirt = "#E4D8BE", OwnerTrousers = "#3E352E", OwnerHat = "#E6D9B8";

        public Transform Hips, Torso, Head, Hat, ArmL, ArmR, ForeL, ForeR, HandL, HandR, LegL, LegR, ShinL, ShinR, SkirtL, SkirtR;

        readonly Looks looks; readonly Outfit outfit; readonly bool owner;
        readonly List<Bag> bags = new List<Bag>();
        readonly Kind cloth, leather;
        readonly float g, wide, limb;

        /// <summary>Everything on one bone, one mesh for each material.</summary>
        class Bag
        {
            readonly Dictionary<Kind, Sculpt> all = new Dictionary<Kind, Sculpt>(); readonly Transform on;
            public Bag(Transform on) { this.on = on; }
            public Sculpt this[Kind k] => all.TryGetValue(k, out var s) ? s : all[k] = new Sculpt(k, all.Count + 3);
            public void Put() { foreach (var (k, s) in all) s.Put(k.ToString(), on); }
        }

        Bag On(Transform t) { var b = new Bag(t); bags.Add(b); return b; }

        public Figure(Transform root, Looks looks, Outfit outfit, bool owner)
        {
            this.looks = looks; this.outfit = outfit; this.owner = owner;
            cloth = outfit.Guard ? Kind.Soaked : Kind.Cloth; leather = outfit.Guard ? Kind.Soaked : Kind.Leather;
            g = looks.Girth * (looks.Woman ? 0.9f : 1); wide = looks.Shoulders * (looks.Woman ? 0.86f : 1); limb = Mathf.Lerp(1, g, 0.5f);
            float shoulder = 0.212f * wide + Mathf.Max(0, g - 1.1f) * 0.05f;
            Hips = Shapes.Group("Таз", root, Vector3.up * HipHeight);
            Torso = Shapes.Group("Спина", Hips, Vector3.zero);
            Head = Shapes.Group("Голова", Torso, new Vector3(0, 0.655f, -0.005f));
            Hat = Shapes.Group("Шляпа", Head, new Vector3(0, 0.292f, -0.004f));
            ArmL = Shapes.Group("Плечо", Torso, new Vector3(-shoulder, 0.525f, 0)); ArmR = Shapes.Group("Плечо", Torso, new Vector3(shoulder, 0.525f, 0));
            ForeL = Shapes.Group("Локоть", ArmL, Vector3.down * Elbow); ForeR = Shapes.Group("Локоть", ArmR, Vector3.down * Elbow);
            HandL = Shapes.Group("Кисть", ForeL, new Vector3(0, -0.345f, 0.012f)); HandR = Shapes.Group("Кисть", ForeR, new Vector3(0, -0.345f, 0.012f));
            float hip = 0.092f * Mathf.Lerp(1, g, 0.35f);
            LegL = Shapes.Group("Бедро", Hips, new Vector3(-hip, -0.04f, 0)); LegR = Shapes.Group("Бедро", Hips, new Vector3(hip, -0.04f, 0));
            ShinL = Shapes.Group("Колено", LegL, Vector3.down * Knee); ShinR = Shapes.Group("Колено", LegR, Vector3.down * Knee);
            Body(); Face(); Hair(); HatOn();
            foreach (int s in new[] { -1, 1 }) { Leg(s < 0 ? LegL : LegR, s < 0 ? ShinL : ShinR, s); Arm(s < 0 ? ArmL : ArmR, s < 0 ? ForeL : ForeR, s); }
            if (owner) Skirt();
            foreach (var b in bags) b.Put();
        }

        /// <summary>The green solution turns every colour the same way, dark things stay darker.</summary>
        string Dye(string hex)
        {
            if (!outfit.Guard) return hex;
            var c = Shapes.Hex(hex); float light = c.grayscale / Green.grayscale;
            return "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(c, Green * Mathf.Lerp(1, light, 0.8f), 0.58f));
        }

        static Func<Vector3, Color, Color> Shade(Func<Vector3, float> k) => (p, c) => Sculpt.Tone(c, k(p));
        static float Soft(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));

        void Stud(Sculpt s, Matrix4x4 at, float r, string hex) =>
            s.Round(at * Matrix4x4.Rotate(Quaternion.Euler(90, 0, 0)), hex, 8, new Vector2(r, -0.003f), new Vector2(r * 0.85f, r * 0.4f), new Vector2(0, r * 0.65f));

        void Body()
        {
            var b = On(Torso); var h = On(Hips);
            float belly = Mathf.Max(0, g - 1), waist = Mathf.Lerp(1, g, 0.95f), chest = Mathf.Lerp(1, g, 0.45f) * wide; bool w = looks.Woman;
            var trunk = new Form(4, null,
                new Ring(-0.03f, 0.166f * waist, 0.124f * waist, belly * 0.08f), new Ring(0.01f, 0.172f * waist, 0.13f * waist, belly * 0.09f),
                new Ring(0.13f, (w ? 0.142f : 0.165f) * waist, 0.128f * waist, belly * 0.13f), new Ring(0.26f, (w ? 0.158f : 0.18f) * Mathf.Lerp(waist, chest, 0.5f), 0.135f * Mathf.Lerp(waist, chest, 0.4f), belly * 0.1f + (w ? 0.012f : 0)),
                new Ring(0.4f, 0.198f * chest, (w ? 0.152f : 0.142f) * Mathf.Lerp(1, g, 0.4f), belly * 0.04f + (w ? 0.02f : 0.006f), 0, 0.15f), new Ring(0.5f, 0.206f * chest, 0.128f * Mathf.Lerp(1, g, 0.35f), 0, 0, 0.1f),
                new Ring(0.565f, 0.187f * chest, 0.108f), new Ring(0.615f, 0.125f * chest, 0.09f), new Ring(0.66f, 0.072f, 0.074f), new Ring(0.69f, 0.066f, 0.069f));
            var under = Shade(p => (1 - 0.3f * Soft(0.15f, 0.21f, Mathf.Abs(p.x)) * Soft(0.55f, 0.4f, p.y)) * Mathf.Lerp(0.86f, 1.05f, Soft(0, 0.45f, p.y)));
            trunk.Whole(b[cloth], Dye(owner ? OwnerShirt : Shirt), 28, under);
            // Placket, buttons, collar.
            trunk.Patch(b[cloth], Dye(owner ? OwnerShirt : Shirt), 0.02f, 0.61f, -6, 6, 0.007f);
            foreach (float y in new[] { 0.13f, 0.25f, 0.37f, 0.49f }) Stud(b[Kind.Metal], trunk.Spot(y, 0, 0.007f), 0.009f, "#E8DFC8");
            // Trousers and belt.
            float hipWide = (w ? 0.19f : 0.178f) * Mathf.Lerp(1, g, 0.7f);
            var seat = new Form(3, null, new Ring(-0.17f, 0, 0), new Ring(-0.15f, 0.1f * limb, 0.085f * limb), new Ring(-0.09f, hipWide, 0.132f * Mathf.Lerp(1, g, 0.7f), 0, 0, 0.2f),
                new Ring(0, 0.178f * waist, 0.137f * waist, belly * 0.08f), new Ring(0.045f, 0.174f * waist, 0.136f * waist, belly * 0.1f));
            seat.Whole(h[cloth], Dye(owner ? OwnerTrousers : Trousers), 26);
            var belt = new Form(1, null, new Ring(-0.03f, 0.178f * waist, 0.137f * waist, belly * 0.075f), new Ring(0.045f, 0.176f * waist, 0.137f * waist, belly * 0.1f));
            belt.Patch(h[leather], Dye(Strap), -0.018f, 0.034f, 0, 360, 0.014f);
            var buckle = belt.Spot(0.008f, 0, 0.018f);
            h[Kind.Metal].Box(buckle, new Vector3(0.062f, 0.05f, 0.01f), Brass); h[Kind.Metal].Box(buckle * Sculpt.At(0, 0, 0.006f), new Vector3(0.036f, 0.026f, 0.006f), "#5C4A28");
            if (!owner) foreach (float a in new[] { -140f, -55, 55, 140 }) h[cloth].Box(belt.Spot(0.008f, a, 0.017f), new Vector3(0.016f, 0.066f, 0.008f), Dye(owner ? OwnerTrousers : Trousers));
            if (owner) Coats(b, trunk); else VestOn(b, trunk);
            if (outfit.Pouch) Pouches(b, h, trunk, belt);
            if (outfit.Tough) Armour(b, trunk);
            // Neckerchief: a roll around the neck, a knot and two tails.
            var roll = new Form(2, (y, a) => 0.006f * Mathf.Sin(a * 0.11f + y * 90), new Ring(0.598f, 0.088f, 0.085f, 0.004f), new Ring(0.618f, 0.112f, 0.112f, 0.008f), new Ring(0.652f, 0.104f, 0.106f, 0.006f), new Ring(0.678f, 0.078f, 0.08f, 0));
            roll.Whole(b[Kind.Cloth], looks.Scarf, 26, Shade(p => Mathf.Lerp(0.75f, 1.1f, Soft(0.6f, 0.65f, p.y))));
            b[Kind.Cloth].Net(Sculpt.At(0, 0.612f, 0.122f), looks.Scarf, 6, 10, true, (r, i) => { float a = i * 0.628f, k = Mathf.Sin(r * Mathf.PI / 6); return new Vector3(Mathf.Sin(a) * k * 0.026f, (r / 3f - 1) * 0.026f, Mathf.Cos(a) * k * 0.022f); });
            foreach (int s in new[] { -1, 1 })
                b[Kind.Cloth].Net(Sculpt.At(s * 0.012f, 0.6f, 0.13f, 8, 0, s * 13), looks.Scarf, 6, 4, false, (r, i) =>
                {
                    float k = 1 - r / 6f, x = (i / 4f - 0.5f) * Mathf.Lerp(0.02f, 0.085f, Mathf.Min(1, k * 1.5f)) * (k > 0.7f ? Mathf.Lerp(1, 0.25f, (k - 0.7f) / 0.3f) : 1);
                    return new Vector3(x, -k * (0.16f - 0.03f * Mathf.Abs(i - 2)), 0.012f * Mathf.Cos(i * 1.57f) * k + 0.014f);
                }, Shade(p => 1 + p.y * 1.4f));
        }

        /// <summary>The hired men's leather vest: open in front, piping, two pockets, a strap at the back.</summary>
        void VestOn(Bag b, Form trunk)
        {
            string vest = Dye(Vest), edge = Dye("#4A3020");
            float Hem(float y, float a) => y - (y < 0.02f ? 0.05f * Soft(75, 25, Mathf.Abs(a)) : 0);
            var worn = Shade(p => Mathf.Lerp(0.82f, 1.08f, Soft(-0.05f, 0.5f, p.y)) * (1 - 0.2f * Soft(0.17f, 0.22f, Mathf.Abs(p.x))));
            trunk.Patch(b[leather], vest, -0.035f, 0.585f, 24, 336, 0.017f, worn, (y, a) => Hem(y, Mathf.DeltaAngle(0, a)));
            foreach (int s in new[] { -1, 1 })
            {
                trunk.Patch(b[leather], edge, -0.085f, 0.6f, s * 21, s * 29, 0.022f);
                // Lapel: folded leather, wide at the chest.
                b[leather].Net(Matrix4x4.identity, Sculpt_Light(vest, 1.18f), 8, 4, false, (r, i) =>
                {
                    float k = r / 8f, y = Mathf.Lerp(0.3f, 0.6f, k), reach = Mathf.Lerp(2, 26, Mathf.Sin(Mathf.Pow(k, 0.8f) * Mathf.PI * 0.62f)); int q = s > 0 ? i : 4 - i;
                    return trunk.At(y, s * (23 + reach * q / 4f), q == 0 || q == 4 ? 0.02f : 0.032f);
                });
                foreach (float y in new[] { 0.03f, 0.14f, 0.25f }) if (s > 0) Stud(b[Kind.Metal], trunk.Spot(y, s * 26, 0.024f), 0.011f, Brass);
                if (outfit.Pouch) continue;
                trunk.Patch(b[leather], edge, 0.145f, 0.158f, s * 42, s * 70, 0.023f);
            }
            trunk.Patch(b[leather], edge, 0.12f, 0.15f, 130, 230, 0.026f); b[Kind.Metal].Box(trunk.Spot(0.135f, 180, 0.03f), new Vector3(0.04f, 0.045f, 0.008f), Steel);
            CollarOn(b, Dye(Shirt), 1);
        }

        static string Sculpt_Light(string hex, float k) { var c = Shapes.Hex(hex); return "#" + ColorUtility.ToHtmlStringRGB(new Color(Mathf.Min(1, c.r * k), Mathf.Min(1, c.g * k), Mathf.Min(1, c.b * k))); }

        void CollarOn(Bag b, string hex, float big)
        {
            foreach (int s in new[] { -1, 1 })
                b[cloth].Net(Matrix4x4.identity, hex, 3, 12, false, (r, i) =>
                {
                    float k = (s > 0 ? i : 12 - i) / 12f, a = Mathf.Lerp(24, 180, k) * s * Mathf.Deg2Rad, down = r / 3f, fall = Mathf.Lerp(0.08f, 0.05f, Mathf.Min(1, k * 2.5f)) * big;
                    float rad = 0.084f + (1 - down) * 0.034f * big + (r == 1 ? 0.006f : 0);
                    return new Vector3(Mathf.Sin(a) * rad, 0.672f - (1 - down) * fall, Mathf.Cos(a) * rad);
                });
        }

        /// <summary>The owner's long blue coat from the approved picture.</summary>
        void Coats(Bag b, Form trunk)
        {
            var worn = Shade(p => Mathf.Lerp(0.84f, 1.08f, Soft(0, 0.5f, p.y)) * (1 - 0.22f * Soft(0.17f, 0.22f, Mathf.Abs(p.x))));
            trunk.Patch(b[Kind.Cloth], Coat, -0.03f, 0.61f, 17, 343, 0.026f, worn);
            foreach (int s in new[] { -1, 1 })
            {
                b[Kind.Cloth].Net(Matrix4x4.identity, "#46536F", 10, 4, false, (r, i) =>
                {
                    float k = r / 10f, y = Mathf.Lerp(0.2f, 0.61f, k), reach = Mathf.Lerp(2, 36, Mathf.Sin(Mathf.Pow(k, 0.8f) * Mathf.PI * 0.62f)); int q = s > 0 ? i : 4 - i;
                    return trunk.At(y, s * (16 + reach * q / 4f), q == 0 || q == 4 ? 0.03f : 0.045f);
                });
                foreach (float y in new[] { 0.04f, 0.14f, 0.24f }) Stud(b[Kind.Metal], trunk.Spot(y, s * 26, 0.03f), 0.014f, Brass);
            }
            CollarOn(b, "#333E58", 1.5f);
        }

        /// <summary>The coat below the belt: two halves, each follows its leg, with a vent behind.</summary>
        void Skirt()
        {
            SkirtL = Shapes.Group("Пола", Hips, Vector3.zero); SkirtR = Shapes.Group("Пола", Hips, Vector3.zero);
            var form = new Form(4, (y, a) => 0.012f * Mathf.Sin(a * 0.13f) * Soft(0, -0.4f, y), new Ring(-0.56f, 0.285f, 0.25f, -0.01f), new Ring(-0.35f, 0.25f, 0.21f, -0.005f), new Ring(-0.12f, 0.212f * Mathf.Lerp(1, g, 0.6f), 0.168f * Mathf.Lerp(1, g, 0.6f)), new Ring(0.02f, 0.186f * Mathf.Lerp(1, g, 0.9f), 0.15f * Mathf.Lerp(1, g, 0.9f), Mathf.Max(0, g - 1) * 0.08f));
            foreach (int s in new[] { -1, 1 })
            {
                var b = On(s < 0 ? SkirtL : SkirtR); float from = s < 0 ? 178 : 15, to = s < 0 ? 345 : 182;
                form.Patch(b[Kind.Cloth], Coat, -0.56f, 0.02f, from, to, 0.004f, Shade(p => Mathf.Lerp(0.8f, 1.02f, Soft(-0.56f, -0.1f, p.y))), null, 0);
                form.Patch(b[Kind.Cloth], "#333E58", -0.17f, -0.115f, s * 52, s * 92, 0.02f); Stud(b[Kind.Metal], form.Spot(-0.14f, s * 72, 0.022f), 0.012f, Brass);
            }
        }

        /// <summary>The pouch upgrade: pockets with flaps, bags and bottles on the belt.</summary>
        void Pouches(Bag b, Bag h, Form trunk, Form belt)
        {
            string bag = Dye("#94683C"), flap = Dye("#7A5230");
            foreach (int s in new[] { -1, 1 })
            {
                trunk.Patch(b[leather], bag, 0.3f, 0.42f, s * 36, s * 66, 0.036f); trunk.Patch(b[leather], flap, 0.392f, 0.43f, s * 34, s * 68, 0.044f); Stud(b[Kind.Metal], trunk.Spot(0.4f, s * 51, 0.046f), 0.01f, Brass);
                trunk.Patch(b[leather], bag, 0.07f, 0.2f, s * 40, s * 78, 0.038f); trunk.Patch(b[leather], flap, 0.168f, 0.212f, s * 38, s * 80, 0.047f); Stud(b[Kind.Metal], trunk.Spot(0.178f, s * 59, 0.049f), 0.011f, Brass);
                var hang = belt.Spot(0, s * 98, 0.045f);
                h[leather].Box(hang * Sculpt.At(0, -0.055f, 0.006f), new Vector3(0.13f, 0.14f, 0.075f), bag, 0.003f, 0.014f); h[leather].Box(hang * Sculpt.At(0, -0.008f, 0.012f, 6), new Vector3(0.138f, 0.06f, 0.08f), flap, 0.003f, 0.012f);
                Stud(h[Kind.Metal], hang * Sculpt.At(0, -0.034f, 0.052f), 0.011f, Brass);
            }
            // Two small bottles in loops.
            foreach (var (angle, glass) in new[] { (38f, "#7FA0A0"), (52f, "#A9753A") })
            {
                var m = belt.Spot(-0.015f, angle, 0.036f);
                h[Kind.Metal].Round(m, glass, 10, new Vector2(0, -0.05f), new Vector2(0.018f, -0.047f), new Vector2(0.019f, 0.02f), new Vector2(0.008f, 0.034f), new Vector2(0.008f, 0.05f));
                h[Kind.Cloth].Round(m, "#C7A779", 8, new Vector2(0.007f, 0.046f), new Vector2(0.0085f, 0.062f), new Vector2(0, 0.063f));
                h[leather].Round(m, flap, 10, new Vector2(0.02f, -0.02f), new Vector2(0.0235f, -0.016f), new Vector2(0.0235f, 0.004f), new Vector2(0.02f, 0.008f));
            }
        }

        /// <summary>The strength upgrade: thick leather over the chest and shoulders, sewn on and riveted.</summary>
        void Armour(Bag b, Form trunk)
        {
            string pad = Dye(Pad), seam = Dye("#5B3823");
            void Plate(float y0, float y1, float a0, float a1, float lift)
            {
                trunk.Patch(b[leather], seam, y0 - 0.008f, y1 + 0.008f, a0 - 2, a1 + 2, lift - 0.006f);
                trunk.Patch(b[leather], pad, y0, y1, a0, a1, lift, Shade(p => Mathf.Lerp(0.9f, 1.12f, Soft(y0, y1, p.y))));
                int n = Mathf.Max(2, Mathf.RoundToInt((a1 - a0) / 15)), k = Mathf.Max(2, Mathf.RoundToInt((y1 - y0) / 0.06f));
                float da = 4, dy = 0.014f;
                for (int i = 0; i <= n; i++) foreach (float y in new[] { y0 + dy, y1 - dy }) Stud(b[Kind.Metal], trunk.Spot(y, Mathf.Lerp(a0 + da, a1 - da, i / (float)n), lift), 0.0115f, "#D0C8B4");
                for (int i = 1; i < k; i++) foreach (float a in new[] { a0 + da, a1 - da }) Stud(b[Kind.Metal], trunk.Spot(Mathf.Lerp(y0 + dy, y1 - dy, i / (float)k), a, lift), 0.0115f, "#D0C8B4");
            }
            Plate(0.445f, 0.555f, 27, 72, 0.034f); Plate(0.445f, 0.555f, -72, -27, 0.034f);
            if (!outfit.Pouch) { Plate(0.21f, 0.42f, 30, 80, 0.032f); Plate(0.21f, 0.42f, -80, -30, 0.032f); }
            Plate(0.0f, 0.055f, 30, 84, 0.03f); Plate(0.0f, 0.055f, -84, -30, 0.03f);
            Plate(0.3f, 0.55f, 125, 235, 0.032f);
        }

        void Leg(Transform thigh, Transform shin, int s)
        {
            var t = On(thigh); var c = On(shin); float k = limb * (looks.Woman ? 0.97f : 1), belly = Mathf.Max(0, g - 1);
            string cloths = Dye(owner ? OwnerTrousers : Trousers), boot = Dye(owner ? "#3E2A1E" : Boot);
            var upper = new Form(4, (y, a) => 0.004f * Mathf.Sin(y * 70 + a * 0.05f) * Soft(-0.25f, -0.42f, y), new Ring(-0.505f, 0, 0), new Ring(-0.485f, 0.05f * k, 0.052f * k), new Ring(-0.44f, 0.074f * k, 0.078f * k, 0.004f), new Ring(-0.36f, 0.077f * k, 0.081f * k, 0.004f), new Ring(-0.2f, 0.091f * k, 0.1f * k),
                new Ring(-0.05f, 0.099f * k, 0.118f * k + belly * 0.02f), new Ring(0.03f, 0.09f * k, 0.112f * k), new Ring(0.085f, 0.05f, 0.07f), new Ring(0.1f, 0, 0));
            upper.Whole(t[cloth], cloths, 20, Shade(p => (1 - 0.25f * Soft(0.03f, 0.09f, -p.x * s)) * Mathf.Lerp(0.9f, 1.05f, Soft(-0.45f, -0.1f, p.y))));
            // Outer seam.
            upper.Patch(t[cloth], Dye(owner ? "#2E2722" : "#453F35"), -0.42f, 0.02f, s * 90 - 4, s * 90 + 4, 0.004f);
            var lower = new Form(4, (y, a) => 0.005f * Mathf.Sin(y * 80 + a * 0.06f), new Ring(-0.24f, 0.06f * k, 0.064f * k, -0.006f), new Ring(-0.13f, 0.071f * k, 0.078f * k, -0.01f), new Ring(-0.04f, 0.071f * k, 0.075f * k, 0), new Ring(0.02f, 0.062f * k, 0.066f * k, 0.004f), new Ring(0.05f, 0, 0));
            lower.Whole(c[cloth], cloths, 18);
            // Boot: shaft with a rolled top, foot, sole and heel.
            var dust = new Func<Vector3, Color, Color>((p, col) => Color.Lerp(col, Shapes.Hex("#A98560").linear, 0.4f * Soft(-0.36f, -0.52f, p.y)));
            var shaft = new Form(4, (y, a) => 0.0035f * Mathf.Sin(y * 95) * Soft(-0.28f, -0.4f, y), new Ring(-0.475f, 0.045f, 0.055f, 0.004f), new Ring(-0.41f, 0.05f, 0.06f, 0), new Ring(-0.32f, 0.056f * k, 0.064f * k, -0.006f), new Ring(-0.2f, 0.069f * k, 0.079f * k, -0.012f), new Ring(-0.135f, 0.076f * k, 0.084f * k, -0.01f));
            shaft.Whole(c[leather], boot, 18, dust);
            shaft.Patch(c[leather], Dye("#5E3E28"), -0.165f, -0.128f, 0, 360, 0.006f);
            var lay = Sculpt.At(0, -0.5f, 0, 90); // y looks forward, z down
            Ring[] line = { new Ring(-0.075f, 0, 0), new Ring(-0.07f, 0.034f, 0.034f, 0.0f), new Ring(-0.035f, 0.045f, 0.05f, -0.012f), new Ring(0.03f, 0.044f, 0.05f, -0.008f), new Ring(0.1f, 0.051f, 0.036f, 0.004f), new Ring(0.16f, 0.044f, 0.028f, 0.012f), new Ring(0.195f, 0.022f, 0.018f, 0.018f), new Ring(0.205f, 0, 0, 0.02f) };
            var foot = new Form(4, null, line);
            c[leather].Net(lay, boot, 28, 16, true, (r, i) => { var p = foot.At(Mathf.Lerp(-0.075f, 0.205f, r / 28f), i * 22.5f); p.z = Mathf.Min(p.z, 0.036f); return p; }, (p, col) => Color.Lerp(col, Shapes.Hex("#A98560").linear, 0.35f * Soft(-0.02f, 0.03f, p.z)));
            c[leather].Net(Sculpt.At(0, -0.547f, 0), "#2E2019", 5, 20, true, (r, i) =>
            {
                float a = i * 0.31416f, z = Mathf.Cos(a), x = Mathf.Sin(a) * (0.05f - 0.008f * z * z + 0.004f * z); float o = r == 0 || r == 5 ? 0 : r == 1 || r == 4 ? 0.92f : 1;
                return new Vector3(x * o, r < 2 ? 0 : r == 2 ? 0.003f : r == 3 ? 0.018f : 0.021f, 0.068f + z * 0.136f * o);
            });
            c[leather].Box(Sculpt.At(0, -0.554f, -0.034f), new Vector3(0.078f, 0.04f, 0.07f), "#2E2019", 0, 0.008f);
            if (outfit.Tough)
            {
                string pad = Dye(Pad), seam = Dye("#5B3823");
                upper.Patch(t[leather], seam, -0.45f, -0.1f, s * 38 - 62, s * 38 + 62, 0.011f); upper.Patch(t[leather], pad, -0.44f, -0.11f, s * 38 - 58, s * 38 + 58, 0.016f);
                foreach (float y in new[] { -0.4f, -0.32f, -0.24f, -0.16f }) foreach (int e in new[] { -1, 1 }) Stud(t[Kind.Metal], upper.Spot(y, s * 38 + e * 51, 0.017f), 0.01f, "#D0C8B4");
                lower.Patch(c[leather], seam, -0.125f, 0.022f, -62, 62, 0.018f); lower.Patch(c[leather], pad, -0.115f, 0.018f, -56, 56, 0.025f);
                foreach (var (y, a) in new[] { (-0.1f, -44f), (-0.1f, 44f), (0f, -40f), (0f, 40f), (-0.105f, 0f) }) Stud(c[Kind.Metal], lower.Spot(y, a, 0.026f), 0.01f, "#D0C8B4");
            }
            if (outfit.Pouch && s > 0)
            {
                upper.Patch(t[leather], Dye("#94683C"), -0.33f, -0.17f, 62, 122, 0.03f); upper.Patch(t[leather], Dye("#7A5230"), -0.2f, -0.155f, 60, 124, 0.037f); Stud(t[Kind.Metal], upper.Spot(-0.19f, 92, 0.039f), 0.011f, Brass);
            }
        }

        void Arm(Transform arm, Transform fore, int s)
        {
            var u = On(arm); var f = On(fore); float k = limb * (looks.Woman ? 0.86f : Mathf.Lerp(1, wide, 0.6f)); string sleeve = Dye(owner ? Coat : Shirt); float thick = owner ? 1.18f : 1;
            var upper = new Form(4, (y, a) => 0.004f * Mathf.Sin(y * 75 + a * 0.05f) * Soft(-0.14f, -0.3f, y), new Ring(-0.35f, 0, 0), new Ring(-0.335f, 0.036f * k, 0.036f * k), new Ring(-0.3f, 0.053f * k * thick, 0.054f * k * thick), new Ring(-0.2f, 0.057f * k * thick, 0.06f * k * thick), new Ring(-0.09f, 0.065f * k * thick, 0.071f * k * thick),
                new Ring(-0.01f, 0.063f * k * thick, 0.074f * k * thick, 0, -s * 0.004f), new Ring(0.035f, 0.05f * k * thick, 0.062f * k * thick, 0, -s * 0.018f), new Ring(0.062f, 0.026f * k, 0.036f * k, 0, -s * 0.034f), new Ring(0.07f, 0, 0, 0, -s * 0.042f));
            upper.Whole(u[owner ? Kind.Cloth : cloth], sleeve, 18, Shade(p => (1 - 0.25f * Soft(0.01f, 0.06f, -p.x * s)) * Mathf.Lerp(0.9f, 1.05f, Soft(-0.3f, -0.05f, p.y))));
            string skin = looks.Skin;
            var bare = new Form(4, null, new Ring(-0.3f, 0.026f * k, 0.031f * k), new Ring(-0.24f, 0.029f * k, 0.034f * k), new Ring(-0.12f, 0.044f * k, 0.046f * k), new Ring(-0.03f, 0.046f * k, 0.047f * k), new Ring(0.03f, 0, 0));
            if (owner)
            {
                var low = new Form(4, (y, a) => 0.003f * Mathf.Sin(y * 80 + a * 0.05f), new Ring(-0.265f, 0.05f, 0.053f), new Ring(-0.15f, 0.057f * k, 0.06f * k), new Ring(-0.03f, 0.06f * k, 0.062f * k), new Ring(0.03f, 0.045f, 0.045f), new Ring(0.05f, 0, 0));
                low.Whole(f[Kind.Cloth], sleeve, 18); low.Patch(f[Kind.Cloth], "#333E58", -0.27f, -0.19f, 0, 360, 0.012f);
                foreach (float a in new[] { 70f, 110 }) Stud(f[Kind.Metal], low.Spot(-0.21f, s * a, 0.014f), 0.01f, Brass);
                bare.Whole(f[Kind.Skin], skin, 14);
            }
            else
            {
                bare.Whole(f[Kind.Skin], skin, 16);
                // The sleeve is rolled up.
                var low = new Form(4, null, new Ring(-0.1f, 0.05f * k, 0.052f * k), new Ring(-0.04f, 0.054f * k, 0.055f * k), new Ring(0.02f, 0.046f * k, 0.047f * k), new Ring(0.045f, 0, 0));
                low.Whole(f[cloth], sleeve, 16); low.Patch(f[cloth], Dye("#D6C39C"), -0.118f, -0.082f, 0, 360, 0.011f); low.Patch(f[cloth], Dye("#D6C39C"), -0.088f, -0.052f, 0, 360, 0.009f);
                if (outfit.Tough)
                {
                    bare.Patch(f[leather], Dye("#5B3823"), -0.275f, -0.125f, 0, 360, 0.012f); bare.Patch(f[leather], Dye(Pad), -0.262f, -0.138f, s * 90 - 80, s * 90 + 80, 0.02f);
                    foreach (float y in new[] { -0.245f, -0.2f, -0.155f }) foreach (int e in new[] { -1, 0, 1 }) Stud(f[Kind.Metal], bare.Spot(y, s * 90 + e * 58, 0.021f), 0.0095f, "#D0C8B4");
                    // A cap on the shoulder, three plates one over another.
                    for (int i = 0; i < 3; i++) { upper.Patch(u[leather], i % 2 == 0 ? Dye(Pad) : Dye("#7A4A29"), -0.115f + i * 0.045f, -0.045f + i * 0.045f, s * 90 - 88, s * 90 + 88, 0.017f + i * 0.006f); foreach (int e in new[] { -1, 1 }) Stud(u[Kind.Metal], upper.Spot(-0.1f + i * 0.045f, s * 90 + e * 60, 0.019f + i * 0.006f), 0.0105f, "#D0C8B4"); }
                }
            }
            // The hand: palm, four bent fingers and a thumb, turned to the body.
            var h = f[Kind.Skin]; float big = looks.Woman ? 0.86f : 1;
            var palm = new Form(3, null, new Ring(-0.385f, 0.012f, 0.034f), new Ring(-0.36f, 0.017f, 0.043f, 0.003f), new Ring(-0.32f, 0.02f, 0.04f, 0.003f), new Ring(-0.285f, 0.024f, 0.031f), new Ring(-0.27f, 0, 0));
            h.Net(Matrix4x4.identity, skin, 14, 14, true, (r, i) => { var p = palm.At(Mathf.Lerp(-0.385f, -0.27f, r / 14f), i * 360f / 14); return new Vector3(p.x * big, p.y, p.z * big); });
            void Finger(Vector3 root, float len, float r0, float bend, Vector3 to)
            {
                h.Net(Matrix4x4.identity, skin, 8, 8, true, (r, i) =>
                {
                    float q = 1 - r / 8f, a = i * Mathf.PI / 4, rad = r == 0 || r == 8 ? 0 : r0 * (r == 1 ? 0.72f : 1);
                    var mid = root + to * (len * q) + new Vector3(-s * bend * q * q, 0, 0);
                    return mid + new Vector3(Mathf.Sin(a) * rad, 0, Mathf.Cos(a) * rad);
                }, Shade(p => 0.94f));
            }
            for (int i = 0; i < 4; i++) Finger(new Vector3(0, -0.372f, (0.028f - i * 0.0185f) * big), (i == 3 ? 0.055f : 0.072f) * big, 0.0105f * big, 0.035f, Vector3.down * 0.9f);
            Finger(new Vector3(-s * 0.004f, -0.31f, 0.034f * big), 0.066f * big, 0.0125f * big, 0.02f, new Vector3(-s * 0.1f, -0.85f, 0.42f));
        }

        Form head;

        void Face()
        {
            var b = On(Head); float jaw = looks.Jaw, fat = Mathf.Max(0, g - 1), thin = Mathf.Max(0, 1 - g); bool w = looks.Woman;
            float Bell(float x, float at, float half) => Mathf.Exp(-(x - at) * (x - at) / (half * half));
            float Bumps(float y, float a)
            {
                float q = Mathf.Abs(a);
                return -0.012f * Bell(y, 0.212f, 0.02f) * Bell(q, 24, 13)                                   // eye sockets
                    + 0.006f * Bell(y, 0.243f, 0.013f) * Bell(q, 16, 20) * (w ? 0.4f : 1)                    // brow
                    + (0.007f + thin * 0.02f) * Bell(y, 0.17f, 0.02f) * Bell(q, 48, 16)                      // cheekbones
                    - thin * 0.05f * Bell(y, 0.115f, 0.03f) * Bell(q, 58, 20)                                // hollow cheeks
                    + fat * 0.032f * Bell(y, 0.1f, 0.04f) * Bell(q, 55, 28)                                  // full cheeks
                    + 0.006f * Bell(y, 0.055f, 0.014f) * Bell(q, 0, 16);                                     // chin
            }
            head = new Form(4, Bumps, new Ring(0.026f, 0, 0, 0.03f), new Ring(0.034f, 0.034f * jaw, 0.04f, 0.04f), new Ring(0.062f, 0.06f * jaw, 0.072f, 0.026f, 0, 0.1f), new Ring(0.105f, (0.077f + fat * 0.012f) * jaw, 0.094f, 0.008f, 0, 0.08f), new Ring(0.16f, 0.086f, 0.106f, 0.001f),
                new Ring(0.215f, 0.091f, 0.11f, -0.003f), new Ring(0.265f, 0.092f, 0.111f, -0.006f), new Ring(0.31f, 0.082f, 0.1f, -0.01f), new Ring(0.343f, 0.055f, 0.07f, -0.013f), new Ring(0.357f, 0, 0, -0.014f));
            Color skin = Shapes.Hex(looks.Skin).linear, hair = Shapes.Hex(HairHex).linear, blush = Shapes.Hex("#B4533A").linear;
            float stubble = (looks.Beard == "stubble" ? 0.5f : w ? 0 : 0.1f) * Mathf.Lerp(1, 0.3f, Mathf.Clamp01((hair.grayscale - skin.grayscale) * 4)); // grey hair shows less on dark skin
            head.Whole(b[Kind.Skin], looks.Skin, 40, (p, c) =>
            {
                float a = Mathf.Abs(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg);
                c = Color.Lerp(c, blush * Mathf.Lerp(0.5f, 1.2f, skin.grayscale * 2), 0.2f * Bell(p.y, 0.15f, 0.035f) * Bell(a, 38, 22));
                c = Color.Lerp(c, hair, stubble * Soft(0.15f, 0.11f, p.y) * Soft(105, 85, a) * (1 - 0.75f * Bell(p.y, 0.098f, 0.01f) * Bell(a, 0, 14)));
                c = Sculpt.Tone(c, 1 - 0.28f * Bell(p.y, 0.212f, 0.017f) * Bell(a, 24, 13));
                return Sculpt.Tone(c, Mathf.Lerp(0.72f, 1, Soft(0.03f, 0.08f, p.y)));
            });
            var neck = new Form(3, null, new Ring(-0.06f, 0.075f * Mathf.Lerp(1, g, 0.5f), 0.078f), new Ring(0, 0.058f * Mathf.Lerp(1, g, 0.6f) * (w ? 0.86f : 1), 0.063f), new Ring(0.07f, 0.057f * Mathf.Lerp(1, g, 0.6f) * (w ? 0.86f : 1), 0.062f), new Ring(0.13f, 0.055f, 0.06f));
            neck.Whole(b[Kind.Skin], looks.Skin, 18, Shade(p => 0.78f));
            void Blob(Kind k, Matrix4x4 m, string hex, Vector3 half, Func<Vector3, Color, Color> paint = null) =>
                b[k].Net(m, hex, 8, 14, true, (r, i) => { float e = (r / 8f - 0.5f) * Mathf.PI, a = i * 2 * Mathf.PI / 14; return new Vector3(Mathf.Sin(a) * Mathf.Cos(e) * half.x, Mathf.Sin(e) * half.y, Mathf.Cos(a) * Mathf.Cos(e) * half.z); }, paint);
            // Nose: bridge, tip and wings.
            float n = looks.Nose, front = head.At(0.17f, 0).z;
            var nose = new Form(4, null, new Ring(0.138f, 0, 0, front - 0.004f), new Ring(0.144f, 0.013f * n, 0.012f * n, front + 0.002f), new Ring(0.156f, 0.0165f * n, 0.022f * n, front + 0.004f), new Ring(0.172f, 0.0125f * n, 0.019f * n, front + 0.002f), new Ring(0.2f, 0.009f, 0.013f * n, front - 0.004f), new Ring(0.232f, 0.0085f, 0.007f, front + 0.001f), new Ring(0.244f, 0, 0, front));
            nose.Whole(b[Kind.Skin], looks.Skin, 14, (p, c) => Sculpt.Tone(Color.Lerp(c, blush, skin.grayscale > 0.25f ? 0.12f * Soft(0.18f, 0.155f, p.y) : 0), Mathf.Lerp(0.78f, 1.06f, Soft(0.14f, 0.155f, p.y))));
            foreach (int s in new[] { -1, 1 })
            {
                Blob(Kind.Skin, Sculpt.At(s * 0.0135f * n, 0.15f, front + 0.004f), looks.Skin, new Vector3(0.0085f * n, 0.0085f, 0.011f * n), Shade(p => 0.9f));
                // Eye: white, iris, light, lids and a brow.
                var eye = head.Spot(0.21f, s * 21, -0.001f); eye = Matrix4x4.TRS(eye.GetColumn(3), Quaternion.Euler(0, s * 10, 0), Vector3.one);
                Blob(Kind.Plain, eye, "#EFE6D8", new Vector3(0.0165f, 0.0095f, 0.007f));
                Blob(Kind.Metal, eye * Sculpt.At(-s * 0.001f, 0, 0.0035f), skin.grayscale > 0.3f && looks.HairColour[1] > '6' ? "#3F5F6E" : "#33221A", new Vector3(0.0078f, 0.0082f, 0.0055f));
                Blob(Kind.Skin, eye * Sculpt.At(0, 0.0105f, -0.001f, 0, 0, s * 1.5f), looks.Skin, new Vector3(0.0195f, 0.006f, 0.0105f), Shade(p => 0.82f));
                Blob(Kind.Skin, eye * Sculpt.At(0, -0.0085f, -0.002f), looks.Skin, new Vector3(0.018f, 0.0045f, 0.009f), Shade(p => 0.9f));
                Blob(Kind.Hair, eye * Sculpt.At(0, 0.0072f, 0.0025f, 0, 0, s * 1.5f), "#2A1D17", new Vector3(0.018f, 0.0022f, 0.0075f));
                float brow = w ? 0.0032f : 0.0056f;
                for (int q = 0; q < 4; q++) { var at = head.Spot(0.2335f + new[] { 0.0015f, 0.004f, 0.0045f, 0.001f }[q], s * (10 + q * 9), 0.002f); Blob(Kind.Hair, at, BrowHex, new Vector3(0.0115f, brow * (1 - q * 0.13f), 0.005f)); }
                // Ear.
                var ear = Matrix4x4.TRS(head.At(0.175f, s * 97), Quaternion.Euler(8, s * 24, -s * 6), Vector3.one);
                Blob(Kind.Skin, ear, looks.Skin, new Vector3(0.0085f, 0.031f, 0.019f), Shade(p => p.z > 0.004f ? 0.92f : 1.02f)); Blob(Kind.Skin, ear * Sculpt.At(s * 0.006f, 0.002f, 0.002f), looks.Skin, new Vector3(0.004f, 0.019f, 0.011f), Shade(p => 0.62f));
            }
            // Mouth.
            string lip = "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Shapes.Hex(looks.Skin), Shapes.Hex(w ? "#A8443A" : "#8E4A3C"), w ? 0.55f : 0.35f));
            foreach (int s in new[] { -1, 1 }) for (int q = 0; q < 3; q++)
                {
                    Blob(Kind.Skin, head.Spot(0.1055f - q * 0.0004f, s * q * 6.5f, 0.0005f), lip, new Vector3(0.0095f, 0.0042f - q * 0.0008f, 0.0045f), Shade(p => 0.88f));
                    Blob(Kind.Skin, head.Spot(0.0955f + q * 0.0012f, s * q * 6, 0.0005f), lip, new Vector3(0.0095f, 0.005f - q * 0.001f, 0.005f));
                    Blob(Kind.Hair, head.Spot(0.1007f + q * 0.0002f, s * q * 7, 0.002f), "#4A2620", new Vector3(0.009f, 0.0014f, 0.003f));
                }
        }

        string HairHex { get { var c = Color.Lerp(Shapes.Hex(looks.HairColour), Shapes.Hex("#C9C3B8"), looks.Grey); return "#" + ColorUtility.ToHtmlStringRGB(c); } }
        string BrowHex { get { var c = Color.Lerp(Shapes.Hex(looks.HairColour), Shapes.Hex("#8E877C"), looks.Grey * 0.7f); return "#" + ColorUtility.ToHtmlStringRGB(c * 0.85f); } }

        void Hair()
        {
            var b = On(Head); var s = b[Kind.Hair]; string hair = HairHex; var dice = new System.Random(looks.Skin.GetHashCode() ^ 7);
            float R(float x, float y) => x + (float)dice.NextDouble() * (y - x);
            var tone = Shade(p => 0.86f + 0.28f * Mathf.PerlinNoise(p.x * 60 + 9, p.y * 25 + 5));
            // A lock: thick in the middle, thin at the end.
            void Lock(Vector3 from, Vector3 by, Vector3 to, float r0, float flat = 0.6f)
            {
                s.Net(Matrix4x4.identity, hair, 8, 7, true, (r, i) =>
                {
                    float k = 1 - r / 8f, a = i * 2 * Mathf.PI / 7, rad = r0 * Mathf.Sqrt(Mathf.Clamp01(Mathf.Sin(Mathf.Lerp(0.55f, 1, 1 - k) * Mathf.PI * 0.9f + 0.3f) + 0.15f)) * (r == 0 || r == 8 ? 0 : r == 1 ? 0.45f : 1);
                    var mid = Vector3.Lerp(Vector3.Lerp(from, by, k), Vector3.Lerp(by, to, k), k); var outside = new Vector3(mid.x, 0, mid.z).normalized; var side = new Vector3(outside.z, 0, -outside.x);
                    return mid + side * (Mathf.Sin(a) * rad) + outside * (Mathf.Cos(a) * rad * flat);
                }, tone);
            }
            void Cap(float low, float lift, float face)
            {
                // Lower at the back, a clean edge above the forehead, a parting line.
                s.Net(Matrix4x4.identity, hair, 14, 36, true, (r, i) =>
                {
                    float a = i * 10, q = Mathf.Abs(Mathf.DeltaAngle(0, a)), foot = q < face ? 0.285f : Mathf.Lerp(0.285f, low, Soft(face, face + 34, q));
                    foot += 0.006f * Mathf.Sin(a * 0.35f);
                    float y = Mathf.Lerp(foot, 0.357f, Mathf.Sin(r / 14f * Mathf.PI / 2));
                    var p = head.At(y, a, r == 0 ? 0.001f : lift * (0.85f + 0.3f * Mathf.PerlinNoise(i * 0.7f, 3)));
                    return r == 14 ? new Vector3(0, 0.357f + lift, -0.014f) : p;
                }, tone);
            }
            switch (looks.Hair)
            {
                case "bald": break;
                case "short": Cap(0.1f, 0.011f, 62); break;
                case "curly":
                    Cap(0.115f, 0.012f, 60);
                    for (int i = 0; i < 95; i++)
                    {
                        float a = R(58, 302), y = R(0.1f, 0.3f), r0 = R(0.012f, 0.019f); var at = head.At(y, a, 0.014f); int seed = i;
                        s.Net(Matrix4x4.Translate(at), hair, 5, 7, true, (r, k) => { float e = (r / 5f - 0.5f) * Mathf.PI, q = k * 2 * Mathf.PI / 7; return new Vector3(Mathf.Sin(q) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(q) * Mathf.Cos(e)) * r0; }, Shade(p => 0.8f + (seed % 5) * 0.09f));
                    }
                    break;
                case "long":
                    Cap(0.09f, 0.013f, 58);
                    for (int i = 0; i < 17; i++)
                    {
                        float a = Mathf.Lerp(84, 276, i / 16f), down = looks.Woman ? R(-0.2f, -0.12f) : owner ? R(-0.02f, 0.03f) : R(-0.075f, -0.02f); var top = head.At(0.23f, a, 0.008f); var mid = head.At(0.09f, a, 0.03f); var dir = new Vector3(mid.x, 0, mid.z).normalized;
                        Lock(top, mid, new Vector3(mid.x, down, mid.z) + dir * R(-0.005f, 0.035f), R(0.019f, 0.026f));
                    }
                    break;
                case "bun":
                case "braid":
                    Cap(0.085f, 0.012f, 54);
                    foreach (int e in new[] { -1, 1 }) Lock(head.At(0.26f, e * 62, 0.006f), head.At(0.18f, e * 78, 0.012f), head.At(0.09f, e * 84, 0.014f), 0.011f);
                    if (looks.Hair == "bun") for (int i = 0; i < 7; i++) { float a = i * 0.9f; Lock(new Vector3(0.04f * Mathf.Cos(a), 0.135f + 0.038f * Mathf.Sin(a), -0.125f), new Vector3(0.045f * Mathf.Cos(a + 0.8f), 0.135f + 0.045f * Mathf.Sin(a + 0.8f), -0.175f), new Vector3(0.03f * Mathf.Cos(a + 1.8f), 0.135f + 0.03f * Mathf.Sin(a + 1.8f), -0.15f), 0.027f, 0.9f); }
                    else
                        for (int i = 0; i < 11; i++)
                        {
                            float k = i / 10f; var at = Vector3.Lerp(new Vector3(0, 0.09f, -0.122f), new Vector3(0.05f, -0.33f, -0.165f), k); float r0 = Mathf.Lerp(0.034f, 0.018f, k), side = i % 2 == 0 ? 0.3f : -0.3f;
                            s.Net(Matrix4x4.TRS(at, Quaternion.Euler(0, 0, side * 100), Vector3.one), hair, 6, 9, true, (r, q) => { float e = (r / 6f - 0.5f) * Mathf.PI, a = q * 2 * Mathf.PI / 9; return new Vector3(Mathf.Sin(a) * Mathf.Cos(e) * r0, Mathf.Sin(e) * 0.032f, Mathf.Cos(a) * Mathf.Cos(e) * r0 * 0.8f); }, tone);
                            if (i == 10) b[Kind.Cloth].Round(Matrix4x4.Translate(at + Vector3.up * 0.012f), looks.Scarf, 9, new Vector2(0.015f, -0.01f), new Vector2(0.024f, 0), new Vector2(0.015f, 0.01f));
                        }
                    break;
            }
            Beard(b, s, hair, tone, Lock, R);
        }

        void Beard(Bag b, Sculpt s, string hair, Func<Vector3, Color, Color> tone, Action<Vector3, Vector3, Vector3, float, float> strand, Func<float, float, float> R)
        {
            string kind = looks.Beard; bool full = kind == "full" || kind == "long";
            void Moustache(float r0, float droop)
            {
                foreach (int e in new[] { -1, 1 }) for (int q = 0; q < 3; q++)
                        strand(head.At(0.126f - q * 0.004f, e * (2 + q * 2), 0.009f), head.At(0.121f - q * 0.003f, e * (16 + q * 3), 0.016f), head.At(0.103f - droop * (1 + q * 0.2f), e * (27 + q * 3), 0.008f), r0, 0.8f);
            }
            void Lower(float side, float low, float lift)
            {
                // Under the mouth and along the jaw, open around the lips.
                s.Net(Matrix4x4.identity, hair, 12, 30, false, (r, i) =>
                {
                    float a = Mathf.Lerp(-side, side, i / 30f), q = Mathf.Abs(a), top = q < 20 ? 0.084f : Mathf.Lerp(0.084f, side > 60 ? 0.178f : 0.1f, Soft(20, side, q)), k = r / 12f;
                    bool rim = r == 12 || i == 0 || i == 30; float y = Mathf.Lerp(0.03f, top, k), fat = lift * Mathf.Sin(Mathf.Lerp(0.55f, 1, 1 - k) * Mathf.PI * 0.75f + 0.35f) * (0.85f + 0.3f * Mathf.PerlinNoise(i * 0.8f, r * 0.3f));
                    var p = head.At(y, a, rim ? 0 : fat); if (r < 4) p.y -= low * (1 - r / 4f) * (1 - Soft(0, side, q) * 0.6f);
                    return p;
                }, tone);
            }
            switch (kind)
            {
                case "moustache": Moustache(0.0115f, 0.006f); break;
                case "goatee": Moustache(0.0085f, 0.002f); Lower(26, 0.03f, 0.016f); break;
                case "sideburns":
                    foreach (int e in new[] { -1, 1 }) for (int q = 0; q < 5; q++) strand(head.At(0.21f - q * 0.01f, e * (86 - q * 3), 0.004f), head.At(0.14f, e * (80 - q * 7), 0.013f), head.At(0.085f + q * 0.004f, e * (72 - q * 8), 0.007f), 0.013f, 0.7f);
                    Moustache(0.009f, 0); break;
            }
            if (!full) return;
            Lower(88, kind == "long" ? 0.05f : 0.03f, 0.022f); Moustache(0.0115f, 0.008f);
            int n = kind == "long" ? 15 : 11; float len = kind == "long" ? 0.17f : 0.05f;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(-58, 58, i / (n - 1f)), mid = 1 - Mathf.Abs(a) / 90; var top = head.At(0.06f, a, 0.012f);
                strand(top, new Vector3(top.x * 1.02f, 0.03f, top.z + 0.012f), new Vector3(top.x * (kind == "long" ? 0.5f : 0.75f), 0.02f - len * mid * R(0.85f, 1.1f), top.z + 0.008f), 0.0165f, 0.9f);
            }
        }

        void HatOn()
        {
            var b = On(Hat); string felt = owner ? OwnerHat : Dye(Felt), band = owner ? "#5B3B26" : Dye("#33241A"); Kind k = owner ? Kind.Cloth : cloth;
            float bald = looks.Hair == "bald" ? 0.97f : looks.Hair == "curly" ? 1.06f : 1.01f;
            var m = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(-6, 0, 0), new Vector3(bald, 1, bald)); const int sides = 36;
            Vector2[] line = { new Vector2(0.104f, -0.012f), new Vector2(0.17f, -0.014f), new Vector2(0.235f, -0.012f), new Vector2(0.247f, -0.004f), new Vector2(0.236f, 0.004f), new Vector2(0.17f, 0.002f), new Vector2(0.118f, 0.006f), new Vector2(0.11f, 0.02f), new Vector2(0.108f, 0.06f), new Vector2(0.103f, 0.1f), new Vector2(0.09f, 0.128f), new Vector2(0.066f, 0.136f), new Vector2(0.03f, 0.13f), new Vector2(0, 0.124f) };
            Vector3 P(int r, int i, float grow)
            {
                float a = i * 2 * Mathf.PI / sides, x = Mathf.Sin(a), z = Mathf.Cos(a), rad = line[r].x + grow, y = line[r].y, out1 = Mathf.InverseLerp(0.11f, 0.247f, line[r].x) * (r < 7 ? 1 : 0);
                y += out1 * (x * x * 0.066f - z * z * 0.02f + 0.004f * Mathf.Sin(a * 3 + 1));                   // the brim curls up at the sides
                float up = Mathf.InverseLerp(0.05f, 0.13f, line[r].y); if (r > 7) { rad *= 1 - up * 0.13f * Mathf.Max(0, z) * Mathf.Exp(-Mathf.Pow(Mathf.Abs(x) - 0.5f, 2) * 18); y -= up * 0.024f * Mathf.Exp(-x * x * rad * rad * 900); } // pinched crown
                return new Vector3(x * rad, y, z * rad * 1.17f);
            }
            b[k].Net(m, felt, line.Length - 1, sides, true, (r, i) => P(r, i, 0), Shade(p => (p.y < 0 && p.x * p.x + p.z * p.z < 0.05f ? 0.6f : 1) * Mathf.Lerp(0.92f, 1.08f, Soft(0, 0.13f, p.y))));
            b[leather].Net(m, band, 3, sides, true, (r, i) => { var p = P(7, i, r == 0 || r == 3 ? -0.002f : 0.0045f); p.y = 0.009f + r * 0.0095f; return p; });
            Stud(b[Kind.Metal], m * Matrix4x4.TRS(new Vector3(0.112f, 0.024f, 0.0f), Quaternion.Euler(0, 90, 0), Vector3.one), 0.011f, owner ? Brass : Steel);
        }
    }
}
