using System.Collections.Generic;
using UnityEngine;
using Westward.Rules;

namespace Westward
{
    /// <summary>
    /// The town behind the signpost: a small living picture far from the yard. Nobody is sent there, a press on a house opens its shop.
    /// The houses look at the street, the list of shops and wares is in data/design/town.json.
    /// </summary>
    public partial class Town : MonoBehaviour
    {
        public static readonly Vector3 At = new Vector3(0, 0, 600);
        public readonly List<Place> Places = new List<Place>();
        readonly Paths paths = new Paths();
        readonly List<Walker> folk = new List<Walker>();
        readonly List<float> waits = new List<float>();
        readonly List<Light> lamps = new List<Light>();
        System.Random rnd;
        readonly List<Transform> swings = new List<Transform>();
        Transform bell; float puff; int smoke;

        static readonly Vector3[][] streets =
        {
            new[] { new Vector3(-90, 0, 2), new Vector3(-40, 0, 3.4f), new Vector3(-14, 0, 2.4f), new Vector3(12, 0, 3.2f), new Vector3(40, 0, 2.2f), new Vector3(90, 0, 4) },
            new[] { new Vector3(-1, 0, 3), new Vector3(-7.5f, 0, -8), new Vector3(-5, 0, -22), new Vector3(-8, 0, -50), new Vector3(-4, 0, -90) }
        };
        static float ToStreet(float x, float z)
        {
            float best = 99; foreach (var s in streets) for (int i = 0; i < s.Length - 1; i++)
                {
                    Vector3 a = s[i], d = s[i + 1] - a, p = new Vector3(x, 0, z) - a; float k = Mathf.Clamp01(Vector3.Dot(p, d) / d.sqrMagnitude); var off = p - d * k; best = Mathf.Min(best, off.magnitude);
                }
            return best;
        }
        /// <summary>Flat where the houses stand, hills around.</summary>
        static float High(float x, float z) { float away = Mathf.Max(Mathf.Abs(x) - 34, Mathf.Max(z - 22, -z - 30)); return away <= 0 ? 0 : Mathf.Min(7, away * away * 0.006f) * (0.7f + 0.6f * Mathf.PerlinNoise(x / 23 + 7, z / 23 + 3)); }

        static readonly Vector3[] toChurch = { new Vector3(-16.2f, 0, 3), new Vector3(-16.3f, 0, 9), new Vector3(-15.9f, 0, 16), new Vector3(-13.4f, 0, 21), new Vector3(-12.2f, 0, 26) };
        static float Noise(float x, float z, float size) => Mathf.PerlinNoise(x / size + 61, z / size + 37) - 0.5f;
        /// <summary>Metres from the trodden earth: the street, the market, the doors of the side houses and the footpath to the church. Below zero on it.</summary>
        static float Bare(float x, float z)
        {
            float Spot(float a, float b, float r) => Mathf.Sqrt((x - a) * (x - a) + (z - b) * (z - b) * 1.5f) - r; float walk = 99;
            for (int i = 0; i < toChurch.Length - 1; i++) { Vector3 a = toChurch[i], d = toChurch[i + 1] - a, p = new Vector3(x, 0, z) - a; walk = Mathf.Min(walk, (p - d * Mathf.Clamp01(Vector3.Dot(p, d) / d.sqrMagnitude)).magnitude); }
            float wide = Mathf.Min(ToStreet(x, z) - 4.4f, Mathf.Min(Spot(7.4f, -7.5f, 9), Mathf.Min(Spot(-16, -9, 6), Spot(16.5f, -9, 6)))); return Mathf.Min(wide + Noise(x, z, 4.5f) * 4, walk - 0.9f + Noise(x, z, 1.7f) * 0.7f);
        }
        static float Green(float x, float z) => Mathf.Clamp01(0.8f + Noise(x, z, 11) * 0.7f + Noise(x, z, 3.6f) * 0.4f);
        /// <summary>The places of the houses: no grass and no trees grow there.</summary>
        readonly List<(Matrix4x4 back, float w, float from, float to)> plots = new List<(Matrix4x4, float, float, float)>();
        void Plot1(Vector3 at, float turn, float w, float from, float to) => plots.Add((Matrix4x4.TRS(at, Quaternion.Euler(0, turn, 0), Vector3.one).inverse, w, from, to));
        bool Inside(float x, float z, float more) { foreach (var (back, w, from, to) in plots) { var p = back.MultiplyPoint3x4(new Vector3(x, 0, z)); if (Mathf.Abs(p.x) < w / 2 + more && p.z > from - more && p.z < to + more) return true; } return false; }

        public static Town Build(Market market, LookTables looks, Person owner, System.Random rnd)
        {
            var g = new GameObject("Кампо"); g.transform.position = At; var t = g.AddComponent<Town>(); t.rnd = rnd;
            Land.Ground("Земля города", g.transform, -120, 120, -90, 130, 1, (x, z) => (High(x, z), new Vector4(ToStreet(x, z), 60, Bare(x, z), Green(x, z))));
            t.Houses(market); t.Behind(); t.Backyards(); t.Around(); t.Alive(); t.Folk(looks, owner);
            g.SetActive(false);
            return t;
        }

        void Houses(Market market)
        {
            foreach (var shop in market.shops)
                if (shop.id == "market") Stalls(shop, new Vector3(7.4f, 0, -7));
                else
                {
                    // Not a ruler line: some houses stand nearer to the street, some are turned a little.
                    var (x, z, turn) = shop.id switch { "mason" => (-20.8f, 8.8f, -4f), "smith" => (-11.2f, 8.4f, 2), "saloon" => (-0.4f, 8.3f, 0), "grocery" => (10.2f, 8, 0), "guns" => (19, 8.6f, 3), "carpenter" => (-22.4f, -6.2f, -66), "tanner" => (-22.2f, -16.4f, -72), "chemist" => (22.6f, -5.8f, 62), _ => (22.6f, -15.4f, 66) };
                    House(shop, new Vector3(x, 0, z), turn);
                }
        }

        /// <summary>A painted board, see source/signs.swift.</summary>
        public static GameObject Painted(string id, Transform on, Vector3 at, float wide, float turn = 0)
        {
            var paint = Resources.Load<Texture2D>("Signs/" + id); paint.anisoLevel = 8; var q = new GameObject("Вывеска", typeof(MeshFilter), typeof(MeshRenderer)); q.transform.SetParent(on, false); q.transform.localPosition = at; q.transform.localRotation = Quaternion.Euler(0, turn, 0); q.transform.localScale = new Vector3(wide, wide * High(id), 1);
            var m = new Material(Resources.Load<Material>("Look/Sign")); m.SetTexture("_BaseMap", paint); q.GetComponent<MeshFilter>().sharedMesh = Square; q.GetComponent<Renderer>().sharedMaterial = m; return q;
        }
        /// <summary>How high the board is if it is one metre wide.</summary>
        public static float High(string id) { var t = Resources.Load<Texture2D>("Signs/" + id); return (float)t.height / t.width; }

        void Register(Shop shop, Place p, float label) { p.Shop = shop; p.LabelHeight = label; Places.Add(p); }

        static Mesh square;
        static Mesh Square
        {
            get
            {
                if (square) return square;
                square = new Mesh { vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(0.5f, -0.5f, 0) }, uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, triangles = new[] { 0, 1, 2, 0, 2, 3 } };
                square.RecalculateNormals(); square.RecalculateBounds(); return square;
            }
        }

        /// <summary>What stands by the door tells the trade from afar.</summary>
        void Wares(string id, Transform g, float w, float h)
        {
            var wood = new Sculpt(Kind.Wood, 77); var metal = new Sculpt(Kind.Metal, 78); var stone = new Sculpt(Kind.Rubble, 79); var cloth = new Sculpt(Kind.Cloth, 80); var leaf = new Sculpt(Kind.Sprig, 81); var white = new Sculpt(Kind.Marble, 82); var brick = new Sculpt(Kind.Brick, 83); var glow = new Sculpt(Kind.Glow, 84);
            float e = w / 2, f = -2.9f;
            void Sack(float x, float y, float z, float s, string c) => cloth.Round(Sculpt.At(x, y, z, wood.R(-5, 5), wood.R(0, 90)), c, 12, 0.8f, false, null, 0, 360, new Vector2(0, 0), new Vector2(0.3f, 0.02f) * s, new Vector2(0.36f, 0.25f) * s, new Vector2(0.3f, 0.55f) * s, new Vector2(0.1f, 0.68f) * s, new Vector2(0.16f, 0.8f) * s, new Vector2(0, 0.78f) * s);
            void Barrel(float x, float z, float y = 0) => Shapes.Thing(x > 0 ? "Barrel1" : "Barrel2", g, new Vector3(x, y, z), x * 70, 1.1f);
            switch (id)
            {
                case "mason":
                    for (int y = 0; y < 3; y++) for (int i = 0; i < 4 - y; i++) white.Box(Sculpt.At(-e - 1 + i * 0.62f + y * 0.3f - 0.6f, 0.2f + y * 0.38f, f + 0.4f, 0, white.R(-5, 5)), new Vector3(0.58f, 0.36f, 0.5f), "#D9D2C4", 0.03f);
                    for (int y = 0; y < 6; y++) for (int i = 0; i < 6; i++) for (int z = 0; z < 2; z++) brick.Box(Sculpt.At(e - 1.6f + i * 0.24f, 0.07f + y * 0.11f, f + z * 0.45f, 0, brick.R(-3, 3)), new Vector3(0.2f, 0.1f, 0.42f), "#A9583C", 0.006f);
                    for (int i = 0; i < 9; i++) { float s = stone.R(0.18f, 0.38f); stone.Rock(Sculpt.At(-1.6f + stone.R(-0.9f, 0.9f), s * 0.3f, f - 0.3f + stone.R(-0.4f, 0.4f)), new Vector3(s, s * 0.8f, s), "#9A8F82"); }
                    break;
                case "smith":
                    brick.Box(Sculpt.At(-2.4f, 3.1f, 4), new Vector3(0.9f, 6.2f, 0.9f), "#8A4531"); brick.Box(Sculpt.At(-2.4f, 6.2f, 4), new Vector3(1.1f, 0.25f, 1.1f), "#A9583C");
                    wood.Post(Sculpt.At(e - 1.3f, 0.35f, f), 0.34f, 0.7f, "#6E5139"); metal.Box(Sculpt.At(e - 1.3f, 0.78f, f), new Vector3(0.42f, 0.16f, 0.26f), "#4B4B4B"); metal.Box(Sculpt.At(e - 1.3f, 0.93f, f), new Vector3(0.24f, 0.16f, 0.18f), "#4B4B4B"); metal.Box(Sculpt.At(e - 1.25f, 1.08f, f), new Vector3(0.8f, 0.17f, 0.28f), "#55504C", 0.01f); metal.Round(Sculpt.At(e - 1.66f, 1.07f, f, 0, 0, 90), "#55504C", 8, new Vector2(0.12f, 0), new Vector2(0, 0.42f));
                    for (int y = 0; y < 4; y++) for (int i = 0; i < 4; i++) stone.Box(Sculpt.At(-e + 0.3f + i * 0.42f, 0.13f + y * 0.26f, f - 0.1f, 0, 0), new Vector3(0.4f, 0.25f, 0.95f), stone.Pick("#9A8F82", "#8F857A"), 0.03f); glow.Box(Sculpt.At(-e + 0.95f, 1.08f, f - 0.1f), new Vector3(1.1f, 0.1f, 0.6f), "#FF8A3C"); for (int i = 0; i < 14; i++) stone.Rock(Sculpt.At(-e + 0.95f + stone.R(-0.5f, 0.5f), 1.12f, f - 0.1f + stone.R(-0.3f, 0.3f)), Vector3.one * stone.R(0.05f, 0.1f), "#3D3A38");
                    for (int i = 0; i < 4; i++) { float a0 = 30; metal.Net(Sculpt.At(e * 0.62f + (i % 2) * 0.36f, 2.1f - i / 2 * 0.4f, -0.2f), "#6F7478", 12, 5, true, (r, k) => { float a = Mathf.Lerp(a0, 330, r / 12f) * Mathf.Deg2Rad, q = k * 1.2566f; float R1 = 0.13f + 0.025f * Mathf.Cos(q); return new Vector3(Mathf.Sin(a) * R1, Mathf.Cos(a) * -R1, 0.025f * Mathf.Sin(q)); }); }
                    break;
                case "saloon":
                    Barrel(-e + 0.9f, -1.3f, 0.25f); Barrel(e - 1, -1.4f, 0.25f); wood.Box(Sculpt.At(e - 2.6f, 0.7f, -0.7f), new Vector3(1.6f, 0.08f, 0.45f), "#8B6A48"); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(e - 2.6f + s * 0.65f, 0.45f, -0.7f), new Vector3(0.08f, 0.45f, 0.4f), "#6E5139");
                    break;
                case "grocery":
                    for (int i = 0; i < 4; i++) Sack(-e + 0.6f + i * 0.72f, 0.25f, -1.2f - (i % 2) * 0.3f, 1, i % 2 == 0 ? "#B99F6E" : "#A68C5C"); Sack(-e + 1.3f, 0.78f, -1.3f, 0.9f, "#AF9562"); Barrel(e - 0.8f, -1.4f, 0.25f); Barrel(e - 1.8f, -1.5f, 0.25f); Shapes.Thing("Crate", g, new Vector3(1.5f, 0.25f, -0.9f), 12, 1.1f);
                    break;
                case "guns":
                    for (int i = 0; i < 4; i++) { var m = Sculpt.At(e - 1.9f + i * 0.34f, 0.3f, -0.35f, 12, 0, 0); wood.Box(m * Sculpt.At(0, 0.25f, 0), new Vector3(0.06f, 0.45f, 0.13f), "#7A4A26", 0.01f); metal.Box(m * Sculpt.At(0, 0.9f, 0), new Vector3(0.04f, 0.9f, 0.04f), "#4B4B4B"); }
                    Shapes.Thing("Crate", g, new Vector3(-e + 1, 0.25f, -1.3f), -14, 1.2f); Shapes.Thing("Crate", g, new Vector3(-e + 1.1f, 0.85f, -1.3f), 20, 0.9f);
                    break;
                case "carpenter":
                    for (int y = 0; y < 6; y++) for (int i = 0; i < 4; i++) wood.Box(Sculpt.At(-e + 0.9f + i * 0.34f, 0.12f + y * 0.11f, f - 0.2f, 0, wood.R(-2, 2)), new Vector3(0.32f, 0.07f, 2.6f), wood.Pick("#C79E68", "#B98C54", "#D4B07C"), 0.01f);
                    for (int i = 0; i < 6; i++) { int row = i < 3 ? 0 : i < 5 ? 1 : 2; float x = e - 1.9f + (i - new[] { 0, 3, 5 }[row]) * 0.52f + row * 0.26f; wood.Post(Sculpt.At(x, 0.25f + row * 0.45f, f - 0.3f, 90), 0.25f, 2.4f, "#6E5139", 1, "#D8B67E"); }
                    break;
                case "tanner":
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -e + 1.1f + i * 2.2f; foreach (int s in new[] { -1, 1 }) { wood.Post(Sculpt.At(x + s * 0.75f, 0.95f, f - 0.3f), 0.05f, 1.9f, "#7A5A3C"); wood.Post(Sculpt.At(x, 1 + s * 0.8f, f - 0.3f, 0, 0, 90), 0.045f, 1.7f, "#8A6238"); }
                        string c = new[] { "#9C6B40", "#C79A66", "#6E4A30" }[i]; cloth.Net(Sculpt.At(x, 1, f - 0.3f), c, 8, 8, false, (r, k) => { float y = r / 4f - 1, q = k / 4f - 1, wide = 0.42f + 0.2f * Mathf.Abs(Mathf.Sin(y * 3.1f)); return new Vector3(q * wide, y * 0.68f + q * q * y * 0.12f, 0.03f * Mathf.Sin(q * 5 + y * 3)); });
                    }
                    break;
                case "chemist":
                    for (int i = 0; i < 5; i++) for (int k = 0; k < 2; k++) leaf.Card(i % 2 == 0 ? Sprig.Yarrow : Sprig.Monardella, new Vector3(-e + 0.8f + i * 0.45f, 2.75f, -1.9f), Vector3.down, Quaternion.Euler(0, k * 90, 0) * Vector3.right, 0.62f, 0.5f, Vector3.up, 0.7f, 1.1f, 0, 0.2f);
                    wood.Box(Sculpt.At(e - 1.5f, 0.72f, -1), new Vector3(1.5f, 0.9f, 0.6f), "#8B6A48"); foreach (var (x, c) in new[] { (-0.5f, "#5B8A6A"), (-0.2f, "#A85A3A"), (0.1f, "#D9CDB2"), (0.4f, "#4A6E8C") }) white.Round(Sculpt.At(e - 1.5f + x, 1.17f, -1), c, 10, new Vector2(0, 0), new Vector2(0.09f, 0), new Vector2(0.09f, 0.2f), new Vector2(0.035f, 0.27f), new Vector2(0.035f, 0.34f), new Vector2(0, 0.34f));
                    break;
                case "bank":
                    foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) metal.Box(Sculpt.At(s * (w / 4 + 0.35f) - 0.55f + i * 0.22f, 1.65f, -0.17f), new Vector3(0.035f, 1.4f, 0.035f), "#3D3A38");
                    break;
            }
            foreach (var (s, name) in new[] { (wood, "Товар"), (metal, "Железо"), (stone, "Камни"), (cloth, "Ткань"), (leaf, "Травы"), (white, "Мрамор"), (brick, "Кирпичи"), (glow, "Огонь") }) if (!s.Empty) s.Put(name, g);
        }

        /// <summary>The market: three stalls under striped awnings, every box with its own vegetables.</summary>
        void Stalls(Shop shop, Vector3 at)
        {
            var g = Shapes.Group(shop.name, transform, at); var wood = new Sculpt(Kind.Wood, 91); var cloth = new Sculpt(Kind.Cloth, 92); var food = new Sculpt(Kind.Plain, 93); var leaf = new Sculpt(Kind.Leaf, 94);
            string[] stripe = { "#B4493A", "#4F7A58", "#C78A2E" };
            (string, float)[] heaps = { ("#E2A63A", 0.085f), ("#C23B2A", 0.095f), ("#DB6E22", 0.08f), ("#B08A5A", 0.09f), ("#8B3F5A", 0.06f), ("#6F8F3E", 0.1f), ("#E8DCC4", 0.07f), ("#D0752A", 0.19f), ("#9A3B52", 0.055f) };
            for (int n = 0; n < 3; n++)
            {
                float x = (n - 1) * 4; var m = Matrix4x4.Translate(new Vector3(x, 0, n == 1 ? 0.5f : 0)) * Matrix4x4.Rotate(Quaternion.Euler(0, (n - 1) * 9, 0));
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) wood.Box(m * Sculpt.At(a * 1.55f, b < 0 ? 1.15f : 1.35f, b * 0.9f), new Vector3(0.1f, b < 0 ? 2.3f : 2.7f, 0.1f), "#7A5A3C");
                for (int i = 0; i < 10; i++) { float u = -1.8f + i * 0.4f; cloth.Box(m * Sculpt.At(u, 2.52f, 0, -12), new Vector3(0.4f, 0.03f, 2.3f), i % 2 == 0 ? stripe[n] : "#EFE2C2", 0, 0); cloth.Box(m * Sculpt.At(u, 2.17f, -1.13f), new Vector3(0.4f, 0.26f, 0.03f), i % 2 == 0 ? stripe[n] : "#EFE2C2", 0, 0); }
                wood.Box(m * Sculpt.At(0, 0.78f, -0.2f, -14), new Vector3(3.2f, 0.08f, 1.5f), "#9A7A55"); wood.Box(m * Sculpt.At(0, 0.35f, -0.75f), new Vector3(3.1f, 0.6f, 0.06f), "#8B6A48");
                for (int k = 0; k < 3; k++)
                {
                    var box = m * Sculpt.At((k - 1) * 1.04f, 0.9f, -0.2f, -14); foreach (int s in new[] { -1, 1 }) { wood.Box(box * Sculpt.At(s * 0.48f, 0, 0), new Vector3(0.04f, 0.22f, 1.2f), "#B58A56"); wood.Box(box * Sculpt.At(0, 0, s * 0.6f), new Vector3(0.98f, 0.22f, 0.04f), "#B58A56"); }
                    var (c, r) = heaps[n * 3 + k]; int many = r > 0.15f ? 9 : r > 0.09f ? 34 : 52;
                    for (int i = 0; i < many; i++)
                    {
                        float px = food.R(-0.4f, 0.4f), pz = food.R(-0.5f, 0.5f), py = 0.04f + r * 0.6f + food.R(0, 0.12f) * (1 - Mathf.Abs(px)); var b = box * Sculpt.At(px, py, pz, food.R(0, 360), food.R(0, 360)); bool longer = c == "#DB6E22" || c == "#E2A63A";
                        food.Round(b, c, 7, 1, false, null, 0, 360, new Vector2(0, -r * (longer ? 1.9f : 0.85f)), new Vector2(r * (longer ? 0.55f : 0.8f), -r * 0.5f), new Vector2(r * (longer ? 0.75f : 1), 0), new Vector2(r * 0.75f, r * 0.55f), new Vector2(0, r * (longer ? 1.4f : 0.85f)));
                        if (c == "#DB6E22" || c == "#C23B2A" && i % 2 == 0) leaf.Leaf(b.MultiplyPoint3x4(new Vector3(0, r, 0)), b.MultiplyPoint3x4(new Vector3(0.05f, r + 0.12f, 0.03f)), 0.04f, 0.01f, Vector3.up, "#4F7A3A", "#7FA24E");
                    }
                }
            }
            wood.Box(Sculpt.At(0, 3.3f, 0.62f), new Vector3(3.5f, 0.98f, 0.07f), "#8B6A48"); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * 1.55f, 1.9f, 0.7f), new Vector3(0.1f, 3.9f, 0.1f), "#7A5A3C"); Painted("market", g, new Vector3(0, 3.3f, 0.575f), 3.4f);
            wood.Put("Прилавки", g); cloth.Put("Навесы", g); food.Put("Овощи", g); leaf.Put("Ботва", g);
            Shapes.Thing("Crate", g, new Vector3(-6.2f, 0, 0.3f), 24, 1.2f); Shapes.Thing("Barrel2", g, new Vector3(6.1f, 0, 0.5f), 24, 1.1f);
            Register(shop, Place.Add(g, shop.name, new Vector3(0, 1.3f, 0), new Vector3(12, 2.7f, 3)), 4.3f); paths.ShutBox(at, 6.3f, 1.5f);
        }

        void Around()
        {
            var t = transform; float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a); Vector3 On(float x, float z) => new Vector3(x, High(x, z), z);
            foreach (var (x, z, big, turn) in new[] { (-52f, 52f, 2.4f, 190f), (2, 66, 2.8f, 4), (54, 54, 2.5f, 25), (-84, 18, 2.2f, 80), (86, 16, 2.3f, 250), (-78, -34, 1.5f, 120), (80, -36, 1.6f, 60) }) Shapes.Thing("Cliff", t, new Vector3(x, High(x, z) - 2.9f * big, z), turn, big);
            for (int i = 0, n = 0; i < 900 && n < 125; i++)
            {
                // Thick around the town and behind the houses, never in front of a sign.
                float x = R(-66, 66), z = R(-46, 54); if (Mathf.Abs(x) < 27 && z < 15 && z > -25 || ToStreet(x, z) < 4 || Bare(x, z) < 1 || Inside(x, z, 2.2f)) continue;
                n++; int k = rnd.Next(10); var at = On(x, z); if (k < 4) Plants.Cottonwood(t, at, R(0.85f, 1.2f), n); else if (k < 6) Plants.Juniper(t, at, R(0.9f, 1.3f), n); else if (k < 8) Plants.Pine(t, at, R(0.8f, 1.05f), n); else Plants.Aspen(t, at, R(0.9f, 1.1f), n);
            }
            Plants.Cottonwood(t, On(-13, -18.5f), 1, 3); Plants.Cottonwood(t, On(14.6f, -19.5f), 0.9f, 5); Plants.Juniper(t, On(-9.5f, -14.5f), 1, 2); Plants.Aspen(t, On(5.3f, 13.5f), 0.9f, 7); Plants.Cottonwood(t, On(-27.2f, 9), 0.95f, 8); Plants.Juniper(t, On(25.6f, 8.5f), 1.1f, 9); Plants.Aspen(t, On(-15.6f, -24), 1, 11);
            for (int i = 0, n = 0; i < 700 && n < 150; i++) { float x = R(-46, 46), z = R(-34, 36); if (Bare(x, z) < 0.6f || ToStreet(x, z) < 3 || Inside(x, z, 0.5f)) continue; n++; Plants.Bush(t, On(x, z), R(0.5f, 1.1f), i); }
            // The same grass as at home.
            Plants.Lawn(t, (x, z) => ToStreet(x, z) > 2.5f && !Inside(x, z, 0.1f), (x, z) => Green(x, z) * Mathf.Clamp01(0.35f + Bare(x, z) * 0.4f) + 0.1f, High, -60, -48, 10, 9, new Rect(-37, -37, 62, 62), 2800, 1500);
            var tuft = new Sculpt(Kind.Leaf, 95); for (int i = 0; i < 5200; i++) { float x = R(-48, 48), z = R(-38, 42); if (Bare(x, z) < R(0, 1.6f) || ToStreet(x, z) < 2.6f || Inside(x, z, 0.1f)) continue; Plants.Grass(tuft, On(x, z), R(0.6f, 1.15f), 5, i % 3 == 0); } tuft.Put("Трава", t);
            var bloom = new Sculpt(Kind.Sprig, 98); for (int i = 0; i < 46; i++) { float x = R(-36, 36), z = R(-26, 30); if (Bare(x, z) < 0.5f || Inside(x, z, 0.8f)) continue; var what = (Sprig)(8 + rnd.Next(5)); for (int k = 0; k < 5; k++) { float a = x + R(-0.7f, 0.7f), b = z + R(-0.7f, 0.7f); Plants.Flower(bloom, what, On(a, b), R(0.35f, 0.55f)); } } bloom.Put("Цветы", t);
            // The well in the middle and rails for the horses.
            var stone = new Sculpt(Kind.Rubble, 96); var wood = new Sculpt(Kind.Wood, 97); var well = new Vector3(-4.6f, 0, -3.2f);
            for (int y = 0; y < 3; y++) for (int i = 0; i < 12; i++) stone.Box(Matrix4x4.Translate(well) * Matrix4x4.Rotate(Quaternion.Euler(0, i * 30 + y * 15, 0)) * Sculpt.At(0, 0.16f + y * 0.3f, 0.95f), new Vector3(0.52f, 0.29f, 0.34f), stone.Pick("#9A8F82", "#8F857A", "#A79C8E"), 0.03f);
            foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(well.x + s * 1.05f, 1.25f, well.z), new Vector3(0.14f, 2.5f, 0.14f), "#7A5A3C"); wood.Post(Sculpt.At(well.x, 1.9f, well.z, 0, 0, 90), 0.09f, 2.1f, "#8A6238");
            for (int i = 0; i < 7; i++) foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(well.x - 1.32f + i * 0.44f, 2.62f, well.z + s * 0.4f, s * 36), new Vector3(0.42f, 0.05f, 1), wood.Pick("#7A6650", "#6E5139", "#857B6D"), 0.01f);
            foreach (float x in new[] { -11f, 10.5f }) { foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(x + s * 1.5f, 0.55f, 5.2f), new Vector3(0.13f, 1.1f, 0.13f), "#6E5139"); wood.Post(Sculpt.At(x, 1, 5.2f, 0, 0, 90), 0.06f, 3.2f, "#8A6238"); paths.ShutBox(new Vector3(x, 0, 5.2f), 1.6f, 0.1f); }
            stone.Put("Колодец", t); wood.Put("Дерево", t); paths.ShutRound(well, 1.4f); Shapes.Thing("Bucket", t, well + new Vector3(0.5f, 0.95f, -0.8f), 20, 0.7f);
        }

        /// <summary>A few people who stroll from door to door.</summary>
        void Folk(LookTables looks, Person owner)
        {
            // Our man came to trade: he stands by the well until we go home. A cart will take this place later.
            var us = Walker.Make(transform, new Person { Name = owner.Name, IsOwner = true, Looks = owner.Looks, Outfit = owner.Outfit }, new Vector3(-1.6f, 0, -1.4f), paths); us.Chosen = true; us.Mark(true); us.transform.localRotation = Quaternion.Euler(0, 172, 0); us.GetComponentInChildren<BoxCollider>().enabled = false; paths.ShutRound(us.Home, 0.9f);
            string[] from = { "english", "mexican", "african_american", "irish", "chinese", "german", "scandinavian" }; var seen = new List<Looks>();
            for (int i = 0; i < 7; i++)
            {
                var l = Looks.Roll(looks, rnd, from[i], i == 2 || i == 5, seen); seen.Add(l);
                var w = Walker.Make(transform, new Person { Name = "Прохожий " + i, Looks = l, Outfit = new Outfit { Unarmed = true, Tough = i == 3 } }, Spot(), paths); w.Chosen = true; folk.Add(w); waits.Add(1 + i * 1.7f); w.transform.localRotation = Quaternion.Euler(0, i * 67, 0); w.GetComponentInChildren<BoxCollider>().enabled = false;
            }
            Walker One(string from1, Vector3 at, bool tough) { var l = Looks.Roll(looks, rnd, from1, false, seen); seen.Add(l); var w = Walker.Make(transform, new Person { Name = "Горожанин " + from1, Looks = l, Outfit = new Outfit { Unarmed = true, Tough = tough } }, at, paths); w.Chosen = true; w.GetComponentInChildren<BoxCollider>().enabled = false; return w; }
            smith = One("irish", new Vector3(-9, 0, 4.4f), true);
            One("english", new Vector3(-8.7f, 0, -2.7f), false).StartResting(new Rest { Kind = Rest.Way.Whittle, At = new Vector3(-8.7f, 0, -2.7f), Turn = 166, Seat = 0.51f });
        }

        /// <summary>Small things that move by themselves: hens, flags on a string, washing, a smith at his anvil.</summary>
        void Alive()
        {
            string[] coats = { "#B5673A", "#E4D8C2", "#4A3A32", "#C78A4E", "#8A4A2E", "#D9CDB2" };
            for (int i = 0; i < 6; i++) Hen.Make(transform, i < 4 ? new Vector3(-12.5f + i * 1.1f, 0, -7 + i % 2 * 1.3f) : new Vector3(13.5f + i * 0.5f, 0, -2.4f), coats[i], i + 1, paths.Free);
            var flags = new Sculpt(Kind.Leaf, 211); var rope = new Sculpt(Kind.Wood, 212); string[] paints = { "#B4493A", "#EFE2C2", "#4E6E8C" };
            void Line(Vector3 a, Vector3 b, float sag, int n, System.Action<Vector3, Vector3, int> hang)
            {
                var along = (b - a).normalized; Vector3 P(float k) => Vector3.Lerp(a, b, k) + Vector3.down * (sag * 4 * k * (1 - k));
                for (int i = 0; i < 16; i++) { Vector3 p = P(i / 16f), q = P((i + 1) / 16f); rope.Box(Matrix4x4.TRS((p + q) / 2, Quaternion.LookRotation(q - p), Vector3.one), new Vector3(0.025f, 0.025f, (q - p).magnitude), "#A08A62", 0, 0); }
                for (int i = 0; i < n; i++) hang(P((i + 0.5f) / n), along, i);
            }
            // Cloth hangs from its upper edge, the wind takes the lower one.
            void Cloth(Vector3 at, Vector3 along, float wide, float tall, string hex, float point) => flags.Net(Matrix4x4.identity, hex, 5, 4, false, (r, k) => at + along * ((k / 4f - 0.5f) * wide * Mathf.Lerp(1, 1 - point, r / 5f)) + Vector3.down * (tall * r / 5f), (p, c) => { c.a = Mathf.Clamp01((at.y - p.y) / tall) * 0.55f; return c; });
            Line(new Vector3(5.1f, 7.6f, 8), new Vector3(8.9f, 3.9f, -6.3f), 1, 22, (p, along, i) => Cloth(p, along, 0.34f, 0.42f, paints[i % 3], 1));
            foreach (float x in new[] { -18.2f, -12.4f }) rope.Box(Sculpt.At(x, 1.1f, -20.4f), new Vector3(0.1f, 2.2f, 0.1f), "#7A5A3C");
            Line(new Vector3(-18.2f, 2.1f, -20.4f), new Vector3(-12.4f, 2.1f, -20.4f), 0.16f, 6, (p, along, i) => Cloth(p, along, i % 2 == 0 ? 0.8f : 0.55f, i % 3 == 0 ? 1.1f : 0.75f, new[] { "#E9E2D2", "#8C4A3A", "#DCD3C0", "#5E7486", "#E4DCC8", "#B99F6E" }[i], 0.05f));
            flags.Put("Флажки и бельё", transform).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; rope.Put("Верёвки", transform);
            // A bench by the well.
            var seat = new Sculpt(Kind.Wood, 213); var bench = new Vector3(-8.3f, 0, -2.6f); var turned = Matrix4x4.TRS(bench, Quaternion.Euler(0, -14, 0), Vector3.one); seat.Box(turned * Sculpt.At(0, 0.47f, 0), new Vector3(1.9f, 0.07f, 0.4f), "#8B6A48"); foreach (int s in new[] { -1, 1 }) seat.Box(turned * Sculpt.At(s * 0.7f, 0.22f, 0), new Vector3(0.09f, 0.44f, 0.34f), "#6E5139"); seat.Put("Лавочка", transform); paths.ShutBox(bench, 1, 0.3f);
        }

        void Smith(Walker w)
        {
            var anvil = new Vector3(-8.2f, 0, 5.2f);
            w.Do(anvil, 0.75f, 1.15f, "hammer", 9, () => { for (int i = 0; i < 2; i++) Bits.Throw(transform, At + anvil + Vector3.up * 1.15f, 3, i == 0 ? "#FFC25A" : "#FF8A3C", 0.022f); }, () => rest = 3);
        }
        Walker smith; float rest = 1;

        Vector3 Spot()
        {
            for (int i = 0; i < 60; i++) { var p = new Vector3(-21 + (float)rnd.NextDouble() * 42, 0, -13 + (float)rnd.NextDouble() * 18); if (paths.Free(p) && !folk.Exists(w => (w.Goal - p).magnitude < 2.2f)) return p; }
            return new Vector3(0, 0, 0);
        }

        void Update()
        {
            for (int i = 0; i < folk.Count; i++)
                if (!folk[i].Walks && (waits[i] -= Time.deltaTime) < 0) { waits[i] = 4 + (float)rnd.NextDouble() * 11; folk[i].Come(Spot()); }
            if (smith && !smith.AtChores && (rest -= Time.deltaTime) < 0) Smith(smith);
            for (int i = 0; i < swings.Count; i++) swings[i].localRotation = Quaternion.Euler(0, 90, 0) * Quaternion.Euler(Mathf.Sin(Time.time * (1.5f + i * 0.2f) + i) * 5 + Mathf.Sin(Time.time * 0.6f + i * 2) * 4, 0, 0);
            // The bell of the church rings now and then.
            if (bell) { float ring = Mathf.Repeat(Time.time + 24, 30), loud = Mathf.Clamp01(ring / 1.5f) * Mathf.Clamp01((9 - ring) / 3); bell.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(ring * 3.6f) * 34 * loud); }
            if ((puff -= Time.deltaTime) < 0) { puff = 0.5f; smoke++; Bits.Smoke(transform, new Vector3(-13.6f, 6.6f, 12.4f)); if (smoke % 3 == 0) Bits.Smoke(transform, new Vector3(2.4f, 9.2f, 13.1f)); if (smoke % 3 == 1) Bits.Smoke(transform, new Vector3(12.5f, 6.7f, 12.2f)); if (smoke % 4 == 0) Bits.Smoke(transform, new Vector3(17, High(17, 23) + 0.3f, 23)); }
        }

        public void Dark(float dark) { foreach (var l in lamps) l.intensity = dark * 16; }
    }
}
