using System;
using System.Collections.Generic;
using UnityEngine;
using Westward.Rules;

namespace Westward
{
    /// <summary>A person with real proportions. The shape comes from people.bytes (source/people.py), the sliders are mixed here, so every face is its own.</summary>
    public class Human
    {
        public const string Shirt = "#C9B48C", Trousers = "#443B2E", Vest = "#6E4B32", Felt = "#7A5A3E", Strap = "#5B3823", Brass = "#A9843F";
        static readonly Color Dust = Shapes.Hex("#A9835F").linear;
        public static readonly Color Green = Shapes.Hex("#5E7440");
        public readonly Skeleton Bones; public readonly Build Build;
        /// <summary>The place of the lips from the joint of the head.</summary>
        public readonly Vector3 Lips;

        [Serializable] class Part { public string name, material, who; public int count, points, triangles, source, uv, tris, position, bone, weight, look, delta; public int[] sliders; }
        [Serializable] class Tone { public string name; public float[] mean; }
        [Serializable] class Header { public string[] joints, roles, sliders; public Part[] parts; public Tone[] skins; public float[] joint, jointDelta, restArm, restFore, restLeg, restShin, lips; }

        static Header head; static byte[] raw; static int start;
        static readonly Dictionary<string, Material> faces = new Dictionary<string, Material>();
        public const float Grip = 0.085f;

        static void Load()
        {
            if (head != null) return;
            using (var packed = new System.IO.Compression.GZipStream(new System.IO.MemoryStream(Resources.Load<TextAsset>("People/people").bytes), System.IO.Compression.CompressionMode.Decompress))
            using (var open = new System.IO.MemoryStream()) { packed.CopyTo(open); raw = open.ToArray(); }
            int n = BitConverter.ToInt32(raw, 0); start = 4 + n;
            head = JsonUtility.FromJson<Header>(System.Text.Encoding.UTF8.GetString(raw, 4, n));
        }

        static T[] Read<T>(int at, int count, int size) { var a = new T[count]; Buffer.BlockCopy(raw, start + at, a, 0, count * size); return a; }
        /// <summary>Blender looks along -y with z up, the game along +z with y up.</summary>
        static Vector3 Turned(float x, float y, float z) => new Vector3(-x, z, -y);
        static Vector3 V(float[] a, int i) => Turned(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]);

        /// <summary>How far every slider is moved for these looks.</summary>
        static float[] Sliders(Looks l)
        {
            var w = new float[head.sliders.Length];
            void Set(string name, float k) { int i = Array.IndexOf(head.sliders, name); if (i < 0) throw new ArgumentException("Нет ползунка " + name); w[i] = k; }
            Set("thin", Mathf.InverseLerp(0.98f, 0.78f, l.Girth) * 1.35f); float full = Mathf.InverseLerp(1.08f, 1.58f, l.Girth); Set("fat", l.Woman ? 0 : full * 1.5f); Set("fat_woman", l.Woman ? full * 1.35f : 0);
            Set("strong", Mathf.Clamp01((l.Shoulders - 1) / 0.18f) * (l.Girth < 1.3f ? 1 : 0.4f));
            Set("old", l.Age == "old" ? 1 : 0); Set("young", l.Age == "young" ? 1 : 0); Set("woman", l.Woman ? 1 : 0);
            Set("african", l.Kin == "african" ? 0.9f : 0); Set("asian", l.Kin == "asian" ? l.Woman ? 0.4f : 0.85f : l.Kin == "mixed" ? 0.25f : 0);
            // The small things of the face, the same dice for the same person.
            var dice = new System.Random(l.Face); float Any(float k) => ((float)dice.NextDouble() * 2 - 1) * k; float Some(float k) => (float)dice.NextDouble() * k;
            float man = l.Woman ? 0.45f : 1;
            Set("nose_long", (l.Nose - 1) * 1.6f * man + Any(0.3f)); Set("nose_wide", Any(0.9f)); Set("nose_deep", (l.Nose - 1) * 1.4f * man + Any(0.3f)); Set("nose_hump", (Some(1.5f) - 0.4f) * man); Set("nostrils", Any(0.8f));
            Set("jaw_wide", (l.Jaw - 1) * 5 * man + Any(0.3f)); Set("chin_long", Any(0.45f)); Set("chin_out", Any(0.7f)); Set("cheekbones", Any(0.9f)); Set("cheeks", Any(0.8f));
            Set("eyes_big", Any(0.8f)); Set("eye_bags", l.Age == "old" ? 0.6f + Some(0.6f) : Some(0.4f)); Set("mouth_wide", Any(0.8f)); Set("lips", Any(0.55f));
            Set("head_square", Some(0.6f) * man); Set("head_round", Some(0.5f)); Set("head_long", Some(0.5f)); Set("head_fat", 0); Set("brow", Any(0.5f)); Set("smile", 0.15f + Some(0.25f)); w[Array.IndexOf(head.sliders, "eyes_big")] += 0.3f;
            if (l.Woman)
            {
                // Every woman has her own breast, and it does not ask how stout she is. Dice of its own, so the faces stay as they were.
                float bust = (float)new System.Random(l.Face * 31 + 7).NextDouble() * 2 - 1; Set("bust_big", Mathf.Max(0, bust) * 1.1f); Set("bust_small", Mathf.Max(0, -bust));
                foreach (var calm in new[] { "cheekbones", "cheeks", "nostrils", "mouth_wide", "chin_out", "eyes_big" }) { int i = Array.IndexOf(head.sliders, calm); w[i] *= 0.5f; }
                // A softer face: a narrow jaw, a short chin, a small nose, no heavy brow. On a stout one the cheeks are full already.
                void Less(string name, float k, float most = 9) { int i = Array.IndexOf(head.sliders, name); w[i] = Mathf.Min(w[i] - k, most); }
                Less("jaw_wide", 0.4f, 0.1f); Set("chin_long", 0.15f + Any(0.25f)); Less("chin_out", 0.1f, 0.3f); Less("nose_long", 0.25f); Less("nose_deep", 0.25f); Less("nose_wide", 0.3f, 0.3f); Less("nose_hump", 0.2f, 0.4f); Less("brow", 0.5f); Less("cheeks", full * 0.9f, 0.4f); Set("smile", l.Age == "old" ? 0.25f : 0.55f); Less("eyes_big", -0.25f); Less("lips", -0.2f);
            }
            return w;
        }

        class Heap
        {
            public readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Vector2> U = new List<Vector2>();
            public readonly List<Color> C = new List<Color>(); public readonly List<BoneWeight> W = new List<BoneWeight>(); public readonly List<int> T = new List<int>();
        }

        static string Race(Looks l) => l.Kin == "african" || l.Kin == "asian" ? l.Kin : "caucasian";

        public Human(Transform root, Looks looks, Outfit outfit, bool owner)
        {
            Load(); int suit = outfit.Suit; bool gentleman = suit is > 0 and < 5; if (gentleman) owner = true; // the same cut as the coat of our owner
            var slide = Sliders(looks); int bones = head.joints.Length;
            var at = new Vector3[bones];
            for (int i = 0; i < bones; i++)
            {
                at[i] = V(head.joint, i);
                for (int s = 0; s < slide.Length; s++) if (slide[s] != 0) at[i] += V(head.jointDelta, s * bones + i) * slide[s];
            }
            Quaternion Rest(float[] d, bool left) => Quaternion.FromToRotation(Vector3.down, Turned(left ? d[0] : -d[0], d[1], d[2]));
            // Bones: with zero angles the arms and the legs hang straight down. A bone "Mid" is turned half way between its neighbours.
            var place = new Vector3[bones]; var turn = new Quaternion[bones]; var joints = new Transform[bones]; var bind = new Matrix4x4[bones];
            int Id(string n) => Array.IndexOf(head.joints, n);
            for (int i = 0; i < bones; i++)
            {
                string n = head.joints[i]; bool left = n.EndsWith("L"); string kind = n.Substring(0, n.Length - 1);
                Quaternion arm = Rest(head.restArm, left), fore = Rest(head.restFore, left), leg = Rest(head.restLeg, left), shin = Rest(head.restShin, left), none = Quaternion.identity;
                turn[i] = kind switch { "Arm" => arm, "Fore" or "Twist" or "Hand" or "Fingers" or "Tips" or "Thumb" => fore, "Leg" => leg, "Shin" => shin, "ArmMid" => Quaternion.Slerp(none, arm, 0.5f), "ForeMid" => Quaternion.Slerp(arm, fore, 0.5f), "LegMid" => Quaternion.Slerp(none, leg, 0.5f), "ShinMid" => Quaternion.Slerp(leg, shin, 0.5f), _ => none };
                place[i] = at[i] + (kind == "Hand" ? turn[i] * Vector3.down * Grip : Vector3.zero);
                bind[i] = Matrix4x4.TRS(place[i], turn[i], Vector3.one).inverse;
                string up = n switch { "Hips" => null, "Torso" => "Hips", "Chest" => "Torso", "Neck" => "Chest", "Head" => "Neck", "Hat" => "Head", _ => kind switch { "Collar" => "Chest", "Arm" or "ArmMid" => "Collar*", "Fore" or "ForeMid" => "Arm*", "Hand" or "Twist" => "Fore*", "Fingers" or "Thumb" => "Hand*", "Tips" => "Fingers*", "Leg" or "LegMid" => "Hips", "Shin" or "ShinMid" => "Leg*", "Foot" => "Shin*", _ => "Foot*" } };
                if (up == null) { joints[i] = Shapes.Group(n, root, place[i]); continue; }
                int u = Id(up.Replace("*", left ? "L" : "R")); if (!joints[u]) throw new InvalidOperationException("Кость раньше родителя: " + n);
                joints[i] = Shapes.Group(n, joints[u], Quaternion.Inverse(turn[u]) * (place[i] - place[u]));
            }
            Lips = Turned(head.lips[0], head.lips[1], head.lips[2]) - V(head.joint, Id("Head"));
            Bones = new Skeleton(root, n => joints[Id(n)], place[Id("Hips")].y);
            Bones.Soles(place[Id("FootL")].y, place[Id("ToesL")].z - place[Id("FootL")].z + 0.01f);

            // Colours.
            string face = (looks.Age == "old" ? "old" : looks.Age == "young" || looks.Woman ? "young" : "middleage") + "_" + Race(looks) + (looks.Woman ? "_female" : "_male");
            var mean = Array.Find(head.skins, s => s.name == face).mean; Color usual = new Color(mean[0], mean[1], mean[2]).linear;
            Color Over(Color c) => new Color(c.r / usual.r, c.g / usual.g, c.b / usual.b);
            Color ownHair = Shapes.Hex(looks.HairColour), silver = Shapes.Hex("#C9C5BD"), hair = Color.Lerp(ownHair, silver, looks.Grey), skin = Over(Color.Lerp(Shapes.Hex(looks.Skin).linear, usual, 0.45f));
            string[] eyes = { "#4A2C18", "#6A4626", "#546873", "#5A5F47", "#2E1C12" };
            string[] vests = { Vest, "#5B3E2B", "#7E5A38", "#4C3C31", "#74482A" }, legs = { Trousers, "#333236", "#4E3F2C", "#383B40" }; // the same clothes, but every man bought his own
            var paint = new Dictionary<string, Color>
            {
                ["white"] = Shapes.Hex("#B5A797"), ["iris"] = Shapes.Hex(Race(looks) == "caucasian" ? eyes[(looks.Face & 0xFFFF) % 4] : eyes[4]), ["pupil"] = Shapes.Hex("#120D0B"), ["hair"] = hair,
                ["shirt"] = Shapes.Hex(owner ? "#9A8768" : Shirt), ["trousers"] = Shapes.Hex(owner ? "#4A4037" : legs[(looks.Face >> 3 & 0xFFFF) % 4]), ["vest"] = Shapes.Hex(vests[(looks.Face & 0xFFFF) % 5]), ["coat"] = Shapes.Hex("#3A4663"), ["lapel"] = Shapes.Hex("#414E6E"),
                ["boots"] = Shapes.Hex(owner ? "#3A2417" : new[] { "#3D2718", "#2E2019", "#4A2D1A" }[(looks.Face >> 5 & 0xFFFF) % 3]), ["soles"] = Shapes.Hex("#1E1510"), ["belt"] = Shapes.Hex(Strap), ["brass"] = Shapes.Hex(Brass), ["scarf"] = Shapes.Hex(looks.Scarf), ["hat"] = Shapes.Hex(owner ? "#E6D9B8" : Felt), ["band"] = Shapes.Hex(owner ? "#7A5A3E" : "#3E2A1C"),
                ["armour"] = Shapes.Hex("#4A2F1E"), ["pouch"] = Shapes.Hex("#7C5431"), ["glass"] = Shapes.Hex("#6F9A7A"), ["holster"] = Shapes.Hex("#6B4023"), ["steel"] = Shapes.Hex("#4A4038"), ["grip"] = Shapes.Hex("#5A2E18"),
            };
            if (suit > 0)
            {
                string[] coats = { "#2A2725", "#4A382B", "#45464A", "#2E3A35" }, slacks = { "#3A3835", "#5A4C3C", "#2C2B2B", "#4A4438" }, hats = { "#211E1C", "#3A2C22", "#33322F", "#4C4034" }; int s1 = (suit - 1) % 4;
                paint["coat"] = Shapes.Hex(coats[s1]); paint["lapel"] = Color.Lerp(paint["coat"], Color.black, 0.25f); paint["vest"] = Shapes.Hex(coats[(s1 + 2) % 4]); paint["trousers"] = Shapes.Hex(slacks[s1]); paint["hat"] = Shapes.Hex(hats[s1]); paint["band"] = Shapes.Hex("#17120F"); paint["boots"] = Shapes.Hex("#231A15");
                paint["shirt"] = Shapes.Hex(gentleman ? "#DDD6C6" : new[] { "#7C8FA0", "#A2604E", "#8C8468", "#6F7F68" }[s1]); paint["scarf"] = Shapes.Hex(gentleman ? new[] { "#2B2320", "#5A2A2A", "#26303E", "#3A3326" }[s1] : looks.Scarf); if (gentleman) paint["brass"] = Shapes.Hex("#5E5140");
            }
            bool clown = outfit.Head == "clown"; if (clown) { paint["shirt"] = Shapes.Hex("#E9E2D0"); paint["vest"] = Shapes.Hex("#D2A040"); paint["trousers"] = Shapes.Hex("#A8392C"); paint["boots"] = Shapes.Hex("#3E5F8C"); paint["scarf"] = Shapes.Hex("#3E5F8C"); paint["belt"] = Shapes.Hex("#2E2A28"); skin = Over(Color.Lerp(usual, Shapes.Hex("#EFE8DC").linear, 0.8f)); }
            // The green solution soaks the clothes of a hired man through.
            bool soaked = outfit.Guard && !owner, tough = outfit.Tough && !owner, pockets = outfit.Pouch && !owner;
            if (soaked) foreach (var role in new[] { "shirt", "trousers", "vest", "hat", "armour", "pouch" }) paint[role] = Color.Lerp(paint[role], Green, 0.5f);
            var colours = new Color[head.roles.Length];
            for (int i = 0; i < colours.Length; i++) colours[i] = head.roles[i] == "skin" ? skin : paint[head.roles[i]].linear;
            Color hairOnSkin = Over(hair.linear * 0.75f); int hairRole = Array.IndexOf(head.roles, "hair");
            bool dress = outfit.Dress > 0, ownHat = !dress || outfit.Head == "straw";
            if (dress)
            {
                string[] gowns = { "#6E4650", "#4F6B7C", "#8A6A3E", "#7C8A62", "#9A5A44", "#5A4E6E" }; var gown = Shapes.Hex(gowns[(outfit.Dress - 1) % gowns.Length]); paint["shirt"] = gown; paint["vest"] = Color.Lerp(gown, Color.black, 0.12f); paint["trousers"] = Shapes.Hex("#D9CDB8"); paint["hat"] = Shapes.Hex("#D2B277"); paint["band"] = gown; paint["belt"] = Shapes.Hex("#E4DAC4"); paint["brass"] = Shapes.Hex("#D8CDB6"); colours = System.Array.ConvertAll(head.roles, r => r == "skin" ? skin : paint[r].linear);
            }
            bool beard = looks.Beard == "full" || looks.Beard == "long", bald = looks.Hair == "bald";

            bool round = clown || outfit.Head == "bowler"; var felt = new Heap(); string gown1 = dress ? new[] { "Flowered", "Striped", "Cloth", "Checked" }[(outfit.Dress - 1) % 4] : null;
            // Clothes and body, one mesh for every material.
            var heaps = new Dictionary<string, Heap>();
            foreach (var part in head.parts)
            {
                bool wear = part.who == "both" || part.who == (owner ? "owner" : "hired") || part.name switch
                {
                    "beard" or "beard_base" => beard, "beard_long" => looks.Beard == "long", "moustache" => looks.Beard == "moustache" || looks.Beard == "goatee" || looks.Beard == "sideburns", "goatee" => looks.Beard == "goatee", "sideburns" => looks.Beard == "sideburns",
                    "hair_short" => looks.Hair == "short", "hair_long" => looks.Hair == "long", "hair_curly" => looks.Hair == "curly", "hair_bun" => looks.Hair == "bun", "hair_braid" => looks.Hair == "braid",
                    "yoke" or "plates" or "yoke_studs" or "plate_studs" => tough, "pouches" or "bottles" or "corks" => pockets, "vest_pockets" or "vest_buttons" => !owner && !tough, "holster" or "holster_brass" or "gun" or "gun_grip" => !owner && !outfit.Unarmed, _ => false
                };
                if (dress && (part.name is "vest_pockets" or "buckle" || !ownHat && part.name is "hat" or "band")) wear = false;
                if (suit > 4 && part.name is "vest_pockets") wear = false;
                if (round && part.name == "hat") { Add(part, felt, slide, part.name, owner, (r1, r2, mix, open, at1) => colours[r1]); wear = false; }
                if (round && part.name == "band") wear = false;
                if (!wear) continue;
                string made = part.name == "scarf" ? gentleman ? "Cloth" : "Printed" : suit > 4 && part.name == "vest" ? "Wool" : suit > 4 && part.name == "shirt" ? new[] { "Checked", "Striped", "Cloth", "Checked" }[suit - 5] : suit > 0 && part.name == "trousers" ? "Wool" : part.name == "boots" ? "Boots" : soaked && (part.material == "Cloth" || part.material == "Leather") && part.name != "scarf" && part.name != "boots" && part.name != "soles" && part.name != "holster" && part.name != "gun_grip" ? "Soaked" : Stuff(part.name, part.material, owner, dress ? gown1 : null);
                if (!heaps.TryGetValue(made, out var heap)) heaps[made] = heap = new Heap();
                Add(part, heap, slide, part.name, owner, (r1, r2, mix, open, at1) =>
                {
                    var c = colours[r1];
                    if (part.name == "body" && mix > 0) // under the hair and the beard the skin is dark
                    {
                        bool top = mix > 0.5f; float k = top ? bald ? 0.12f : (mix - 0.5f) * 2 : mix * 2;
                        c = Color.Lerp(c, hairOnSkin, top ? k : k * (beard ? 0.9f : looks.Woman || looks.Beard == "none" ? 0.03f : looks.Beard == "stubble" ? 0.45f : 0.2f));
                    }
                    if (part.material == "Hair") c = Color.Lerp(ownHair, silver, looks.Grey <= 0 ? 0 : Mathf.Clamp01(looks.Grey + (mix - 0.5f) * 0.8f)).linear * (part.name is "moustache" or "goatee" or "sideburns" ? Mathf.Lerp(0.5f, 0.8f, looks.Grey) : 1);
                    c *= Mathf.Lerp(0.42f, 1.06f, open); c.a = 0;
                    if (part.material == "Cloth" || part.material == "Leather")
                    {
                        // Dust of the road on the boots and on the trousers, more below. The alpha is how much this place is rubbed.
                        float spot = Mathf.PerlinNoise(at1.x * 23 + 7 + at1.z * 9, at1.y * 19 + 3) * 0.6f + Mathf.PerlinNoise(at1.x * 71 + 40, at1.y * 63 + at1.z * 30 + 9) * 0.4f, low = part.name == "boots" ? Mathf.InverseLerp(0.3f, 0.02f, at1.y) : Mathf.InverseLerp(0.62f, 0.3f, at1.y) * 0.5f;
                        if (at1.y < 0.8f && part.name != "holster") c = Color.Lerp(c, Dust, Mathf.Clamp01(low * 0.75f + (spot - 0.5f) * 1.5f * Mathf.Min(1, low * 3)) * (part.name == "trousers" ? 0.5f : part.name == "boots" ? 0.4f : 0.8f));
                        c.a = mix;
                    }
                    return c;
                }, made == "Striped"); // the stripes of a dress go from the shoulder down
            }
            if (dress) Gown(heaps, gown1, place, Id, paint["shirt"].linear, Shapes.Hex("#E4DAC4").linear, outfit.Head == "apron" || outfit.Dress % 3 == 0, looks.Sits);
            Build = Measure(looks, heaps, place[Id("Hips")], place[Id("Chest")]);
            Bones.Body = Cloth(heaps, new[] { place[Id("Hips")], place[Id("Torso")], place[Id("Chest")] }, bind, new[] { Id("LegL"), Id("LegR") }, b => head.joints[b] is "LegL" or "LegMidL" ? 3 : head.joints[b] is "LegR" or "LegMidR" ? 4 : -1);
            bool Left(int bone) => head.joints[bone].EndsWith("L") && !Leg(bone); bool Leg(int bone) => head.joints[bone].StartsWith("Leg") || head.joints[bone].StartsWith("Shin") || head.joints[bone].StartsWith("Foot") || head.joints[bone].StartsWith("Toes");
            var skins = new List<Renderer>(); var all = new List<SkinnedMeshRenderer>();
            foreach (var (material, h) in heaps)
            {
                var mesh = new Mesh { name = material, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(h.P); mesh.SetNormals(h.N); mesh.SetUVs(0, h.U); mesh.SetColors(h.C); mesh.SetUVs(1, h.W.ConvertAll(w => Soft(w, b => Leg(b) ? 0 : b < 3 ? 1 : Left(b) ? 2 : head.joints[b].EndsWith("R") ? 3 : 0))); mesh.boneWeights = h.W.ToArray(); mesh.bindposes = bind; mesh.SetTriangles(h.T, 0);
                var r = new GameObject(material).AddComponent<SkinnedMeshRenderer>(); r.transform.SetParent(root, false);
                r.sharedMesh = mesh; r.bones = joints; r.rootBone = Bones.Hips; r.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f);
                r.sharedMaterial = material == "Face" ? Face(face, looks, clown) : Shapes.Look((Kind)Enum.Parse(typeof(Kind), material));
                all.Add(r); if (material != "Face" && material != "Hair") skins.Add(r);
            }
            if (dress && outfit.Head == "bonnet") Bonnet(Bones.Head, "#EFE6D4", heaps, Id("Head"), place[Id("Head")]);
            if (round && !clown) Bowler(joints[Id("Hat")], felt, place[Id("Hat")], paint["hat"]); if (clown) Jester(joints[Id("Hat")], joints[Id("Head")], felt, place[Id("Hat")], Lips);
            Coarse.Add(root, all, 17, 0.017f, 0.042f, 0.011f);
            var touch = new MaterialPropertyBlock();
            Bones.Moved = () => { touch.SetVectorArray("_Press", Bones.Press); foreach (var r in skins) r.SetPropertyBlock(touch); };
        }

        /// <summary>A long skirt from the waist to the ankles. The left side follows the left leg, the right one the right leg, so it swings with every step.</summary>
        /// <summary>What this piece of clothes is sewn of: shirts of cotton, trousers of denim, coats and hats of wool, dresses of printed calico.</summary>
        static string Stuff(string name, string material, bool owner, string gown) => gown != null && name is "shirt" or "vest" && gown != null ? gown : material != "Cloth" ? material : name switch { "trousers" => owner || gown != null ? "Wool" : "Denim", "coat" or "lapels" or "flap" => "Wool", "hat" => gown != null ? "Cloth" : "Wool", _ => "Cloth" };
        static bool Worn(string material) => material is not ("Face" or "Skin" or "Hair" or "Metal");

        static void Gown(Dictionary<string, Heap> heaps, string made, Vector3[] place, Func<string, int> id, Color cloth, Color white, bool apron, bool sits)
        {
            int hips = id("Hips"), legL = id("LegL"), legR = id("LegR"), shinL = id("ShinL"), shinR = id("ShinR"); float top = place[hips].y + 0.13f, low = 0.1f; var mid = new Vector2(0, place[hips].z); var near = new List<Vector3>();
            foreach (var (material, h) in heaps) if (Worn(material)) for (int i = 0; i < h.P.Count; i++) { int b = h.W[i].boneIndex0; if (b < 3 || head.joints[b].StartsWith("Leg")) near.Add(h.P[i]); }
            // How far the body goes to this side at this height.
            float Reach(float y, float s, float c) { float best = 0.1f; foreach (var p in near) if (Mathf.Abs(p.y - y) < 0.025f) best = Mathf.Max(best, p.x * s + (p.z - mid.y) * c); return best; }
            // A band sits on the waist, under it the cloth is gathered into deep pleats and falls as a bell.
            const int rows = 24, sides = 126, pleats = 18, belt = 3; if (!heaps.TryGetValue(made, out var heap)) heaps[made] = heap = new Heap(); int first = heap.P.Count; var at = new Vector3[rows + 1, sides + 1]; var wide = new float[rows + 1, sides];
            float Down(int r) => r <= belt ? 0.05f * r / belt : Mathf.Lerp(0.05f, top - low, (r - belt) / (float)(rows - belt)); // metres below the upper edge
            for (int r = 0; r <= rows; r++)
            {
                // The body is uneven, so what the cloth lies on is made smooth all around.
                var ring = new float[sides]; if (Down(r) < 0.5f) for (int i = 0; i < sides; i += 3) { float a = i * 2 * Mathf.PI / sides; ring[i] = ring[i + 1] = ring[i + 2] = Reach(top - Down(r), Mathf.Sin(a), Mathf.Cos(a)); }
                for (int n = 0; n < 10; n++) { var was = (float[])ring.Clone(); for (int i = 0; i < sides; i++) ring[i] = Mathf.Max(was[i], (was[(i + 2) % sides] + was[(i + sides - 2) % sides]) / 2); }
                for (int n = 0; n < 6; n++) { var was = (float[])ring.Clone(); for (int i = 0; i < sides; i++) ring[i] = (was[(i + 3) % sides] + was[(i + sides - 3) % sides] + was[i]) / 3; }
                for (int i = 0; i < sides; i++) wide[r, i] = ring[i];
            }
            float Pleat(int i, float k) { float a = i * 2 * Mathf.PI / sides, u = a * pleats + 1.1f * Mathf.Sin(a * 3 + 1) + 0.5f * Mathf.Sin(k * 4 + a * 2); return Mathf.Sin(u + 0.55f * Mathf.Sin(u)) * (0.8f + 0.2f * Mathf.Sin(a * 5)); }
            for (int i = 0; i <= sides; i++)
            {
                int q = i % sides; float a = i * 2 * Mathf.PI / sides, s = Mathf.Sin(a), c = Mathf.Cos(a), waist = wide[belt, q], hem = (sits ? Mathf.Max(0.27f, waist * 0.55f + 0.12f) : Mathf.Max(0.35f, waist * 0.55f + 0.24f)) * (1 + 0.05f * Mathf.Abs(c)), most = 0;
                for (int r = 0; r <= rows; r++)
                {
                    float k = Mathf.Clamp01((Down(r) - 0.05f) / (top - low - 0.05f)), far;
                    if (r <= belt) far = wide[r, q] + (r == 0 ? 0.002f : 0.015f); // the edge is turned to the body: no barrel
                    else { most = Mathf.Max(most, wide[r, q] + 0.018f); far = Mathf.Max(most, Mathf.Lerp(waist + 0.02f, hem, Mathf.Pow(k, 0.62f))) + Pleat(q, k) * Mathf.Lerp(0.006f, 0.026f, Mathf.Pow(k, 0.7f)); }
                    at[r, i] = new Vector3(s * far, top - Down(r) + (r == rows ? 0.008f * Pleat(q, 1) : 0), mid.y + c * far);
                }
            }
            for (int r = 0; r <= rows; r++) for (int i = 0; i <= sides; i++)
                {
                    Vector3 dx = at[r, (i + 1) % sides] - at[r, (i + sides - 1) % sides], dy = at[Mathf.Min(r + 1, rows), i] - at[Mathf.Max(r - 1, 0), i]; var n = Vector3.Cross(dy, dx).normalized; float k = Mathf.Clamp01((Down(r) - 0.05f) / (top - low - 0.05f)), a = i * 2 * Mathf.PI / sides, s = Mathf.Sin(a), fold = Pleat(i % sides, k); bool band = r <= belt;
                    heap.P.Add(at[r, i]); heap.N.Add(n); heap.U.Add(new Vector2(at[r, i].y, a * 0.3f)); bool over = apron && (band || Mathf.Cos(a) > 0.55f && k < 0.78f); var tone = over ? white : band ? cloth * 0.7f : cloth; if (!band) tone *= Mathf.Lerp(0.55f, 1.06f, fold * 0.5f + 0.5f); if (k > 0.9f && k < 0.96f) tone *= 0.72f; tone = Color.Lerp(tone, Dust, Mathf.InverseLerp(0.8f, 1, k) * 0.35f); tone.a = 0; heap.C.Add(tone);
                    float legs = Mathf.SmoothStep(0, 1, k * 1.9f), left = Mathf.SmoothStep(0, 1, 0.5f - s * 0.9f), shin = sits ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.4f, 0.62f, k)) : Mathf.InverseLerp(0.55f, 1, k) * 0.45f; // the left leg is at -x
                    if (place[legL].x > 0) left = 1 - left; float l = legs * left, q = legs * (1 - left);
                    // Only four bones: below the knee the shins take over from the hips.
                    float rest = 1 - legs; var w = shin > 0 ? new[] { (legL, l * (1 - shin) + rest / 2), (legR, q * (1 - shin) + rest / 2), (shinL, l * shin), (shinR, q * shin) } : new[] { (hips, rest), (legL, l), (legR, q), (hips, 0f) }; System.Array.Sort(w, (x, z) => z.Item2.CompareTo(x.Item2));
                    heap.W.Add(new BoneWeight { boneIndex0 = w[0].Item1, weight0 = w[0].Item2, boneIndex1 = w[1].Item1, weight1 = w[1].Item2, boneIndex2 = w[2].Item1, weight2 = w[2].Item2, boneIndex3 = w[3].Item1, weight3 = w[3].Item2 });
                }
            for (int r = 0; r < rows; r++) for (int i = 0; i < sides; i++) { int p = first + r * (sides + 1) + i, d = p + sides + 1; heap.T.Add(p); heap.T.Add(p + 1); heap.T.Add(d); heap.T.Add(p + 1); heap.T.Add(d + 1); heap.T.Add(d); }
        }

        /// <summary>A tall pointed hat with pompons over tufts of red hair, a red nose, a white frill around the neck.</summary>
        static void Jester(Transform on, Transform head, Heap hat, Vector3 joint, Vector3 lips)
        {
            float low = 9, high = -9, left = 9, right = -9, back = 9, front = -9; foreach (var p in hat.P) { low = Mathf.Min(low, p.y); high = Mathf.Max(high, p.y); } foreach (var p in hat.P) if (p.y > Mathf.Lerp(low, high, 0.5f)) { left = Mathf.Min(left, p.x); right = Mathf.Max(right, p.x); back = Mathf.Min(back, p.z); front = Mathf.Max(front, p.z); }
            float a = (right - left) / 2 * 1.04f, b = (front - back) / 2 * 1.04f; var mid = new Vector3((left + right) / 2, Mathf.Lerp(low, high, 0.24f), (back + front) / 2) - joint; var s = new Sculpt(Kind.Wool, 44);
            Vector3 P(float u, float t) => mid + new Vector3(Mathf.Sin(t) * a * (1 - u) * 1.02f, 0.36f * u, Mathf.Cos(t) * b * (1 - u) * 1.02f - 0.05f * u * u); s.Net(Matrix4x4.identity, "#E9E2D0", 10, 28, true, (r, k) => P(r / 10f, k / 28f * 2 * Mathf.PI), (p, c) => { c.a = 0; return c; });
            void Ball(Vector3 at, float r, string hex) => s.Rock(Matrix4x4.Translate(at), Vector3.one * r * 2, hex, 0.12f, 6, 10); foreach (float u in new[] { 0.2f, 0.5f }) Ball(P(u, 0), 0.026f, "#A8392C"); Ball(P(1, 0), 0.036f, "#A8392C"); for (int i = 0; i < 16; i++) { float t = i / 16f * 2 * Mathf.PI; if (Mathf.Cos(t) > 0.55f) continue; Ball(P(-0.1f, t) + new Vector3(0, s.R(-0.05f, 0.01f), 0), s.R(0.035f, 0.05f), s.Pick("#B5482A", "#9E3B22", "#C05A30")); } s.Put("Колпак", on);
            var n = new Sculpt(Kind.Painted, 45); n.Rock(Matrix4x4.Translate(lips + new Vector3(0, 0.042f, 0.022f)), Vector3.one * 0.042f, "#B5301F", 0, 8, 12); n.Put("Нос", head);
        }

        /// <summary>A round hard hat of a townsman, made to the measure of the usual hat of this very head.</summary>
        static void Bowler(Transform on, Heap hat, Vector3 joint, Color felt)
        {
            float low = 9, left = 9, right = -9, back = 9, front = -9; foreach (var p in hat.P) low = Mathf.Min(low, p.y);
            float high = low; foreach (var p in hat.P) high = Mathf.Max(high, p.y);
            foreach (var p in hat.P) if (p.y > Mathf.Lerp(low, high, 0.5f)) { left = Mathf.Min(left, p.x); right = Mathf.Max(right, p.x); back = Mathf.Min(back, p.z); front = Mathf.Max(front, p.z); }
            float a = (right - left) / 2 * 1.06f, b = (front - back) / 2 * 1.06f, foot = Mathf.Lerp(low, high, 0.2f); var mid = new Vector3((left + right) / 2, foot, (back + front) / 2) - joint; string hex = "#" + ColorUtility.ToHtmlStringRGB(felt);
            var s = new Sculpt(Kind.Wool, 43); const int sides = 40;
            // From the middle of the crown over the dome to the rolled edge of the brim, then back under it.
            var line = new List<(float far, float y)>(); for (int i = 0; i <= 9; i++) { float u = i / 9f * Mathf.PI / 2; line.Add((Mathf.Pow(Mathf.Sin(u), 0.8f), 0.022f + 0.108f * Mathf.Pow(Mathf.Max(0, Mathf.Cos(u)), 0.62f))); }
            line.Add((1.005f, 0.004f)); line.Add((1.12f, 0)); line.Add((1.3f, 0.002f)); line.Add((1.4f, 0.01f)); line.Add((1.425f, 0.018f)); line.Add((1.4f, 0.006f)); line.Add((1.28f, -0.004f)); line.Add((0.98f, -0.004f));
            Vector3 At(int r, int i, float more) { float t = i * 2 * Mathf.PI / sides, x = Mathf.Sin(t), z = Mathf.Cos(t); var (far, y) = line[r]; float side = far > 1.1f ? 0.05f * (far - 1.1f) * x * x - 0.03f * (far - 1.1f) * z * z : 0; return mid + new Vector3(x * a * (far + more), y + side, z * b * (far + more)); }
            s.Net(Matrix4x4.identity, hex, line.Count - 1, sides, true, (r, i) => At(r, i, 0));
            s.Net(Matrix4x4.identity, "#15110E", 2, sides, true, (r, i) => { float t = i * 2 * Mathf.PI / sides; return mid + new Vector3(Mathf.Sin(t) * a * 1.02f, 0.032f - r * 0.014f, Mathf.Cos(t) * b * 1.02f); });
            s.Put("Котелок", on);
        }

        /// <summary>A white cap sewn to the head and the hair of this very woman: gathered at the back, a frill around the face, ribbons under the chin.</summary>
        static void Bonnet(Transform on, string hex, Dictionary<string, Heap> heaps, int bone, Vector3 joint)
        {
            var skull = new List<Vector3>(); foreach (var (material, h) in heaps) for (int i = 0; i < h.P.Count; i++) if (h.W[i].boneIndex0 == bone) skull.Add(h.P[i] - joint);
            float top = -1, low = 1, front = -1; foreach (var p in skull) top = Mathf.Max(top, p.y); foreach (var p in skull) { if (Mathf.Abs(p.y - top + 0.1f) < 0.03f) front = Mathf.Max(front, p.z); } foreach (var p in skull) if (p.z > front - 0.06f) low = Mathf.Min(low, p.y);
            var mid = new Vector3(0, top - 0.105f, front - 0.1f); Vector3 pole = new Vector3(0, 0.3f, -1).normalized, up = Vector3.Cross(pole, Vector3.right).normalized; if (up.y < 0) up = -up;
            // How far the head goes in every direction: rows from the back of the head to the face, sides around.
            const int rows = 30, sides = 48; var far = new float[rows + 1, sides];
            Vector3 Way(float row, float side) { float a = row * Mathf.PI / rows, b = side * 2 * Mathf.PI / sides; return pole * Mathf.Cos(a) + (up * Mathf.Cos(b) + Vector3.right * Mathf.Sin(b)) * Mathf.Sin(a); }
            foreach (var p in skull)
            {
                var d = p - mid; float long1 = d.magnitude; if (long1 > 0.2f || long1 < 0.02f) continue; int r = Mathf.RoundToInt(Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, pole) / long1, -1, 1)) / Mathf.PI * rows), k = Mathf.RoundToInt(Mathf.Atan2(d.x, Vector3.Dot(d, up)) / (2 * Mathf.PI) * sides);
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { int q = Mathf.Clamp(r + y, 0, rows), e = ((k + x) % sides + sides) % sides; far[q, e] = Mathf.Max(far[q, e], long1); }
            }
            for (int r = 0; r <= rows; r++) for (int k = 0; k < sides; k++) if (far[r, k] < 0.06f) far[r, k] = 0.095f;
            for (int n = 0; n < 14; n++)
            {
                var was = (float[,])far.Clone(); for (int r = 0; r <= rows; r++) for (int k = 0; k < sides; k++) { float near = (was[Mathf.Max(0, r - 1), k] + was[Mathf.Min(rows, r + 1), k] + was[r, (k + 1) % sides] + was[r, (k + sides - 1) % sides]) / 4; far[r, k] = n < 9 ? Mathf.Max(was[r, k], near) : (was[r, k] + near) / 2; }
                float one = 0; for (int k = 0; k < sides; k++) one += far[0, k] / sides; for (int k = 0; k < sides; k++) far[0, k] = one;
            }
            float Reach(float row, int k) { int r = Mathf.Clamp(Mathf.FloorToInt(row), 0, rows - 1); k = (k % sides + sides) % sides; return Mathf.Lerp(far[r, k], far[r + 1, k], row - r); }
            // The edge runs over the hairline and the ears and goes back to the nape.
            float Edge(int k) { float a = Mathf.Abs(k <= sides / 2 ? k : k - sides) / (sides / 2f); return Mathf.Lerp(16.6f, 9.5f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.58f, 0.95f, a))); }
            const int cap = 16, frill = 4; var s = new Sculpt(Kind.Cloth, 41);
            Vector3 At(int r, int k, float in1)
            {
                k = (k % sides + sides) % sides; float edge = Edge(k), a = Mathf.Abs(k <= sides / 2 ? k : k - sides) / (sides / 2f), open = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 0.8f, a));
                if (r <= cap) { float u = r / (float)cap, row = u * edge, puff = 0.006f + 0.02f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.25f)) * (1 - u * 0.5f) + 0.0032f * Mathf.Sin(k * Mathf.PI * 2 / 3) * Mathf.Sin(Mathf.PI * u); return mid + Way(row, k) * (Reach(row, k) + puff - in1); }
                float f = (r - cap) / (float)frill; var foot = mid + Way(edge, k) * (Reach(edge, k) + 0.006f - in1); var on1 = (Way(edge + 1, k) - Way(edge - 1, k)).normalized; return foot + (on1 * 0.03f * f + Way(edge, k) * (0.02f * f * f + 0.005f * f * Mathf.Sin(k * Mathf.PI * 2 / 3 + 1))) * Mathf.Lerp(0.3f, 1, open);
            }
            s.Net(Matrix4x4.identity, hex, cap + frill, sides, true, (r, k) => At(r, sides - k, 0)); s.Net(Matrix4x4.identity, "#CFC4AE", cap + frill, sides, true, (r, k) => At(r, k, 0.0035f));
            // A ribbon around the seam and two ends under the chin.
            s.Net(Matrix4x4.identity, "#8E7FA8", 2, sides, true, (r, k) => { k = (sides - k % sides) % sides; float row = Edge(k) - 0.9f + r * 0.45f; return mid + Way(row, k) * (Reach(row, k) + 0.012f); });
            var chin = new Vector3(0, low - 0.006f, front - 0.045f); foreach (int e in new[] { -1, 1 })
            {
                int k = e > 0 ? 15 : sides - 15; var from = At(cap, k, 0); var old = from; for (int i = 1; i <= 8; i++) { float u = i / 8f; var p = Vector3.Lerp(from, chin, u) + new Vector3(e * 0.022f * Mathf.Sin(Mathf.PI * u), -0.012f * Mathf.Sin(Mathf.PI * u), 0); s.Box(Matrix4x4.TRS((p + old) / 2, Quaternion.LookRotation(p - old, new Vector3(e, -0.6f, 0)), Vector3.one), new Vector3(0.016f, 0.003f, (p - old).magnitude + 0.004f), "#8E7FA8", 0, 0); old = p; }
                s.Box(Matrix4x4.Translate(chin + new Vector3(e * 0.02f, -0.006f, 0.008f)) * Sculpt.At(0, 0, 0, 0, 0, e * 20), new Vector3(0.034f, 0.02f, 0.007f), "#8E7FA8", 0.002f, 0); s.Box(Matrix4x4.Translate(chin + new Vector3(e * 0.013f, -0.05f, 0.014f)) * Sculpt.At(0, 0, 0, 0, 0, e * 12), new Vector3(0.014f, 0.08f, 0.003f), "#8E7FA8", 0, 0);
            }
            s.Put("Чепец", on);
        }

        /// <summary>How much the cloth here belongs to the body, to the left and to the right arm: an arm does not press its own sleeve.</summary>
        static Vector4 Soft(BoneWeight w, Func<int, int> part)
        {
            var v = Vector4.zero; void One(int bone, float k) { int p = part(bone); if (p > 0) v[p - 1] += k; }
            One(w.boneIndex0, w.weight0); One(w.boneIndex1, w.weight1); One(w.boneIndex2, w.weight2); One(w.boneIndex3, w.weight3); return v;
        }

        static Shell Cloth(Dictionary<string, Heap> heaps, Vector3[] spine, Matrix4x4[] bind, int[] legs, Func<int, int> leg)
        {
            var shell = new Shell();
            foreach (var (material, h) in heaps)
            {
                if (material == "Hair" || material == "Face") continue;
                for (int i = 0; i < h.P.Count; i++) if (h.W[i].boneIndex0 < 3 && h.W[i].weight0 > 0.45f) for (int b = 0; b < 3; b++) shell.Add(b, h.P[i] - spine[b]);
                for (int i = 0; i < h.P.Count; i++) { int b = leg(h.W[i].boneIndex0); if (b > 0) shell.Add(b, bind[legs[b - 3]].MultiplyPoint3x4(h.P[i])); }
            }
            shell.Close(); return shell;
        }

        /// <summary>How wide and thick he is in his clothes: the hands must lie on them, not in them.</summary>
        static Build Measure(Looks l, Dictionary<string, Heap> heaps, Vector3 hips, Vector3 chest)
        {
            var b = new Build { Girth = l.Girth, Old = l.Age == "old", Bearded = l.Beard == "full" || l.Beard == "long" };
            foreach (var (material, h) in heaps)
            {
                if (material == "Hair" || material == "Face") continue;
                for (int i = 0; i < h.P.Count; i++)
                {
                    if (h.W[i].boneIndex0 > 2) continue; // hips, torso and chest only
                    var p = h.P[i]; float y = p.y - hips.y;
                    if (y > 0 && y < 0.1f) b.Waist = Mathf.Max(b.Waist, Mathf.Abs(p.x));
                    if (Mathf.Abs(p.x) > 0.13f) continue;
                    if (y > -0.05f && y < 0.2f) b.Belly = Mathf.Max(b.Belly, p.z - hips.z);
                    if (Mathf.Abs(p.y - chest.y - 0.03f) < 0.08f) b.Breast = Mathf.Max(b.Breast, p.z - chest.z);
                }
            }
            b.Bucket = Mathf.Max(0.36f, b.Waist + 0.19f); return b;
        }

        static Material Face(string name, Looks looks, bool clown)
        {
            // Everybody has his own stubble, blush and sunburn, so the same photo does not look like the same man.
            float One(int k) => Mathf.Repeat(Mathf.Sin(((looks.Face & 0xFFFF) + k * 131) * 12.9898f) * 4375.85f, 1); bool dark = Race(looks) == "african";
            float beard = looks.Woman || clown ? 0 : looks.Beard == "stubble" ? 0.95f : looks.Beard == "none" ? 0.06f + 0.4f * One(1) * One(1) : 0.55f; if (looks.Age == "young") beard *= 0.5f;
            string id = name + looks.Face + looks.Beard + clown + looks.HairColour + looks.Grey + looks.Hair; if (faces.TryGetValue(id, out var m) && m) return m;
            m = new Material(Shapes.Look(Kind.Face)); m.SetTexture("_Detail", Resources.Load<Texture2D>("People/" + name));
            m.SetFloat("_Aged", beard * (dark ? 0.8f : 1));
            // Hairs painted on the skin take the colour of his hair: how dense the brows are, the edge of the hair, how thin a brow is left.
            bool goat = looks.Beard == "goatee"; m.SetVector("_Corner", new Vector4(goat || looks.Beard is "moustache" or "sideburns" ? 1 : 0, goat ? 1 : 0, 0, 1)); m.SetColor("_Mortar", Color.Lerp(Shapes.Hex(looks.HairColour), Shapes.Hex("#C9C5BD"), looks.Grey * 0.8f) * Mathf.Lerp(0.8f, 1.35f, looks.Grey)); m.SetVector("_Mean", new Vector4((looks.Woman ? 0.8f : 0.92f) + 0.08f * One(4), looks.Hair == "bald" || clown ? 0 : 0.85f, 0, looks.Woman ? 0.3f : 0.14f * One(5))); m.SetFloat("_Worn", clown ? 0 : (0.45f + 0.5f * One(2)) * (dark ? 0.55f : 1)); m.SetFloat("_Grime", clown ? 0 : (looks.Woman ? 0.25f : 0.5f) + 0.5f * One(3));
            return faces[id] = m;
        }

        /// <summary>What is worn below lies a little deeper, or it comes through when he bends.</summary>
        static Vector3 Under(string name, bool owner, Vector3 p, Vector3 n, bool body) => name switch
        {
            "belt" when !owner && Mathf.Abs(p.x) > 0.08f => new Vector3(p.x, 0, p.z).normalized * 0.009f,
            "trousers" when owner => n * (0.016f * Mathf.InverseLerp(0.5f, 0.62f, p.y)),
            "shirt" when !owner && body => n * 0.004f,
            _ => Vector3.zero
        };

        static void Add(Part part, Heap to, float[] slide, string name, bool owner, Func<int, int, float, float, Vector3, Color> colour, bool along = false)
        {
            int n = part.points;
            var p = Read<float>(part.position, n * 3, 4); var delta = Read<short>(part.delta, n * 3 * part.sliders.Length, 2);
            for (int s = 0; s < part.sliders.Length; s++)
            {
                float k = slide[part.sliders[s]] * 1e-5f; if (k == 0) continue;
                for (int i = 0, o = s * n * 3; i < n * 3; i++) p[i] += delta[o + i] * k;
            }
            var point = new Vector3[n]; for (int i = 0; i < n; i++) point[i] = V(p, i);
            var source = Read<int>(part.source, part.count, 4); var tris = Read<int>(part.tris, part.triangles, 4); var uv = Read<float>(part.uv, part.count * 2, 4);
            var bone = Read<byte>(part.bone, n * 4, 1); var weight = Read<float>(part.weight, n * 4, 4); var look = Read<byte>(part.look, n * 4, 1);
            var normal = new Vector3[n];
            for (int i = 0; i < tris.Length; i += 3)
            {
                int a = source[tris[i]], b = source[tris[i + 1]], c = source[tris[i + 2]];
                var cross = Vector3.Cross(point[b] - point[a], point[c] - point[a]) * 1e4f; normal[a] += cross; normal[b] += cross; normal[c] += cross;
            }
            int first = to.P.Count;
            for (int i = 0; i < part.count; i++)
            {
                int s = source[i], q = s * 4; float length = normal[s].magnitude;
                to.P.Add(point[s] - Under(name, owner, point[s], length > 1e-9f ? normal[s] / length : Vector3.up, bone[q] < 3));
                to.N.Add(length > 1e-9f ? normal[s] / length : Vector3.up); to.U.Add(along ? new Vector2(uv[i * 2 + 1], uv[i * 2]) : new Vector2(uv[i * 2], uv[i * 2 + 1]));
                to.C.Add(colour(look[q], look[q + 1], look[q + 2] / 255f, look[q + 3] / 255f, point[s]));
                to.W.Add(new BoneWeight { boneIndex0 = bone[q], boneIndex1 = bone[q + 1], boneIndex2 = bone[q + 2], boneIndex3 = bone[q + 3], weight0 = weight[q], weight1 = weight[q + 1], weight2 = weight[q + 2], weight3 = weight[q + 3] });
            }
            foreach (int t in tris) to.T.Add(first + t);
        }
    }
}
