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
        /// <summary>Flames and lit windows, seen only when it gets dark, and the places the light comes from.</summary>
        readonly List<GameObject> nights = new List<GameObject>(); readonly List<Vector4> lights = new List<Vector4>();
        System.Random rnd;
        readonly List<Vector3> blooms = new List<Vector3>();
        public Wings Wings { get; private set; }
        public Cats Cats { get; private set; }
        readonly List<Transform> swings = new List<Transform>();
        Transform bell, clapper; float puff; int smoke; const float BellEvery = 300;
        /// <summary>Only those who cook, forge or burn bricks have a smoking chimney.</summary>
        readonly List<Vector3> chimneys = new List<Vector3>();

        /// <summary>One road comes from the west, goes around the market past every door and leaves to the east.</summary>
        static readonly Vector3[] road =
        {
            new Vector3(-90, 0, -50), new Vector3(-44, 0, -34), new Vector3(-21, 0, -24), new Vector3(-13, 0, -16), new Vector3(-11.2f, 0, -6), new Vector3(-9.6f, 0, 0), new Vector3(-5, 0, 2.2f), new Vector3(0, 0, 2.6f),
            new Vector3(5, 0, 2.2f), new Vector3(9.6f, 0, 0), new Vector3(11.2f, 0, -6), new Vector3(12, 0, -15), new Vector3(15, 0, -24), new Vector3(23, 0, -30), new Vector3(46, 0, -38), new Vector3(90, 0, -50)
        };
        static readonly Vector3 church = new Vector3(0, 0, 12.6f), market = new Vector3(0, 0, -6);
        /// <summary>The church in the middle, the houses around the square, all of them look at the market. Not a ruler line: some are turned a little more.</summary>
        /// <summary>For the pictures: where the door of this shop is.</summary>
        public static (string id, Vector3 at, float turn) SiteOf(string id) => System.Array.Find(sites, s => s.id == id);
        static readonly (string id, Vector3 at, float turn)[] sites =
        {
            ("books", new Vector3(-31.9f, 0, 13.6f), -24), ("mason", new Vector3(-20.9f, 0, 7.4f), -14), ("smith", new Vector3(-10.3f, 0, 9.4f), -5), ("bank", new Vector3(10.3f, 0, 9.9f), 4), ("saloon", new Vector3(22.2f, 0, 7.6f), 13),
            ("carpenter", new Vector3(-23.4f, 0, -3), -50), ("tanner", new Vector3(-21, 0, -15.2f), -62), ("grocery", new Vector3(24.8f, 0, -2.6f), 46), ("chemist", new Vector3(23, 0, -12.8f), 50), ("guns", new Vector3(22.6f, 0, -22.6f), 62)
        };
        /// <summary>A trodden path from every door to the road.</summary>
        static readonly (Vector3 a, Vector3 b)[] walks = Walks();
        static (Vector3, Vector3)[] Walks()
        {
            var all = new List<(Vector3, Vector3)>();
            void To(Vector3 door) { Vector3 best = road[0]; for (int i = 0; i < road.Length - 1; i++) { Vector3 d = road[i + 1] - road[i], q = road[i] + d * Mathf.Clamp01(Vector3.Dot(door - road[i], d) / d.sqrMagnitude); if ((q - door).magnitude < (best - door).magnitude) best = q; } all.Add((door, best)); }
            foreach (var (_, at, turn) in sites) To(at + Quaternion.Euler(0, turn, 0) * Vector3.back * 0.6f); To(church + Vector3.back * 2); return all.ToArray();
        }
        static float ToLine(Vector3 p, Vector3 a, Vector3 b) { var d = b - a; return (p - a - d * Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude)).magnitude; }
        static float ToStreet(float x, float z) { float best = 99; for (int i = 0; i < road.Length - 1; i++) best = Mathf.Min(best, ToLine(new Vector3(x, 0, z), road[i], road[i + 1])); return best; }
        /// <summary>Flat where the houses stand, hills around.</summary>
        static float High(float x, float z) { float away = Mathf.Max(Mathf.Abs(x) - 34, Mathf.Max(z - 22, -z - 30)); return away <= 0 ? 0 : Mathf.Min(7, away * away * 0.006f) * (0.7f + 0.6f * Mathf.PerlinNoise(x / 23 + 7, z / 23 + 3)); }

        static float Noise(float x, float z, float size) => Mathf.PerlinNoise(x / size + 61, z / size + 37) - 0.5f;
        /// <summary>Metres from the trodden earth: the road, the market, the well and the path to every door. Below zero on it.</summary>
        static float Bare(float x, float z)
        {
            float Spot(float a, float b, float r) => Mathf.Sqrt((x - a) * (x - a) + (z - b) * (z - b) * 1.5f) - r; float walk = 99; var p = new Vector3(x, 0, z); foreach (var (a, b) in walks) walk = Mathf.Min(walk, ToLine(p, a, b));
            float wide = Mathf.Min(ToStreet(x, z) - 3.1f, Mathf.Min(Spot(market.x, market.z - 1, 8.4f), Spot(-1, -14, 4.6f))); return Mathf.Min(wide + Noise(x, z, 4.5f) * 2.6f, walk - 1.35f + Noise(x, z, 1.7f) * 0.8f);
        }
        static float Green(float x, float z) => Mathf.Clamp01(0.8f + Noise(x, z, 11) * 0.7f + Noise(x, z, 3.6f) * 0.4f);
        /// <summary>The places of the houses: no grass and no trees grow there.</summary>
        readonly List<(Matrix4x4 back, float w, float from, float to)> plots = new List<(Matrix4x4, float, float, float)>();
        void Plot1(Vector3 at, float turn, float w, float from, float to) => plots.Add((Matrix4x4.TRS(at, Quaternion.Euler(0, turn, 0), Vector3.one).inverse, w, from, to));
        bool Inside(float x, float z, float more) { foreach (var (back, w, from, to) in plots) { var p = back.MultiplyPoint3x4(new Vector3(x, 0, z)); if (Mathf.Abs(p.x) < w / 2 + more && p.z > from - more && p.z < to + more) return true; } return false; }

        public static Town Build(Market market, LookTables looks, Person owner, System.Random rnd)
        {
            var g = new GameObject("Campo"); g.transform.position = At; var t = g.AddComponent<Town>(); t.rnd = rnd;
            Land.Ground("Земля города", g.transform, -120, 120, -90, 130, 1, (x, z) => (High(x, z), new Vector4(ToStreet(x, z), 60, Bare(x, z), Green(x, z))));
            t.Houses(market); t.Behind(market.shops.Find(s => s.id == "church")); t.Backyards(); t.Around(); t.Lanterns(); t.Alive(); { var watch = System.Diagnostics.Stopwatch.StartNew(); int cells = t.paths.Solid(g.transform, High); Debug.Log($"SHOTS town: {cells} cells closed by things, {watch.ElapsedMilliseconds} ms"); } t.Folk(looks, owner); t.Traffic(looks);
            t.Wings = Wings.Make(g.transform, t.Places.ConvertAll(p => p.transform), t.blooms, new Vector3(0, 0, -4), High, p => t.paths.Free(p), 47, 4, 0.25f); t.Cats = Cats.Make(g.transform, t.Wings.Roofs, t.paths, t.Wings, 12);
            g.SetActive(false);
            return t;
        }

        void Houses(Market goods)
        {
            foreach (var shop in goods.shops)
                if (shop.id == "market") Stalls(shop, Town.market); else if (shop.id != "church") { var (_, at, turn) = System.Array.Find(sites, s => s.id == shop.id); House(shop, at, turn); }
        }

        /// <summary>A painted board, see source/signs.swift.</summary>
        public static GameObject Painted(string id, Transform on, Vector3 at, float wide, float turn = 0)
        {
            var paint = Resources.Load<Texture2D>("Signs/" + id); paint.anisoLevel = 8; var q = new GameObject("Вывеска", typeof(MeshFilter), typeof(MeshRenderer)); q.transform.SetParent(on, false); q.transform.localPosition = at; q.transform.localRotation = Quaternion.Euler(0, turn, 0); q.transform.localScale = new Vector3(wide, wide * High(id), 1);
            var m = new Material(Resources.Load<Material>("Look/Sign")); m.SetTexture("_Detail", paint); m.SetVector("_Tile", new Vector4(1.9f / wide, 1.5f / (wide * High(id)), 0, 0)); var own = new System.Random(id.Length * 131 + id[0] * 7 + id[id.Length - 1]); float F() => (float)own.NextDouble(); // the same board is always worn at the same places
            m.SetVector("_DeepTile", new Vector4(1.7f / wide, 1.7f / (wide * High(id)), F(), F())); m.SetFloat("_Aged", Mathf.Lerp(0.07f, 0.19f, F())); q.GetComponent<MeshFilter>().sharedMesh = Square; q.GetComponent<Renderer>().sharedMaterial = m; return q;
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

        /// <summary>Where the anvil is, from the door of the smithy.</summary>
        static readonly Vector3 Anvil = new Vector3(-0.75f, 0, -1.9f);

        /// <summary>What stands by the door tells the trade from afar.</summary>
        void Wares(string id, Transform g, float w, float h)
        {
            var wood = new Sculpt(Kind.Wood, 77); var metal = new Sculpt(Kind.Metal, 78); var stone = new Sculpt(Kind.Rubble, 79); var cloth = new Sculpt(Kind.Cloth, 80); var leaf = new Sculpt(Kind.Sprig, 81); var white = new Sculpt(Kind.Marble, 82); var brick = new Sculpt(Kind.Brick, 83); var glow = new Sculpt(Kind.Glow, 84); var sacks = new Sculpt(Kind.Burlap, 85); var bark = new Sculpt(Kind.Bark, 86); var ends = new Sculpt(Kind.Plain, 87); var hide = new Sculpt(Kind.Hide, 88);
            float e = w / 2, f = -2.9f;
            void Sack(float x, float y, float z, float s, string c) => Bag(sacks, Sculpt.At(x, y, z, wood.R(-5, 5), wood.R(0, 360)), s, c);
            void Barrel(float x, float z, float y = 0) => Shapes.Thing(x > 0 ? "Barrel1" : "Barrel2", g, new Vector3(x, y, z), x * 70, 1.1f);
            switch (id)
            {
                case "mason":
                    for (int y = 0; y < 3; y++) for (int i = 0; i < 4 - y; i++) white.Box(Sculpt.At(-e - 1 + i * 0.62f + y * 0.3f - 0.6f, 0.2f + y * 0.38f, f + 0.4f, 0, white.R(-5, 5)), new Vector3(0.58f, 0.36f, 0.5f), "#D9D2C4", 0.03f);
                    for (int y = 0; y < 6; y++) for (int i = 0; i < 6; i++) for (int z = 0; z < 2; z++) brick.Box(Sculpt.At(e - 1.6f + i * 0.24f, 0.07f + y * 0.11f, f + z * 0.45f, 0, brick.R(-3, 3)), new Vector3(0.2f, 0.1f, 0.42f), "#A9583C", 0.006f);
                    for (int i = 0; i < 9; i++) { float s = stone.R(0.18f, 0.38f); stone.Rock(Sculpt.At(-1.6f + stone.R(-0.9f, 0.9f), s * 0.3f, f - 0.3f + stone.R(-0.4f, 0.4f)), new Vector3(s, s * 0.8f, s), "#9A8F82"); }
                    break;
                case "smith":
                    // The gate is free, the anvil stands before it. Around it is what he sells.
                    brick.Box(Sculpt.At(-2.4f, 3.1f, 4), new Vector3(0.9f, 6.2f, 0.9f), "#8A4531"); brick.Box(Sculpt.At(-2.4f, 6.2f, 4), new Vector3(1.1f, 0.25f, 1.1f), "#A9583C");
                    { var (ax, az) = (Anvil.x, Anvil.z); wood.Post(Sculpt.At(ax, 0.35f, az), 0.34f, 0.7f, "#6E5139"); metal.Box(Sculpt.At(ax, 0.78f, az), new Vector3(0.42f, 0.16f, 0.26f), "#4B4B4B"); metal.Box(Sculpt.At(ax, 0.93f, az), new Vector3(0.24f, 0.16f, 0.18f), "#4B4B4B"); metal.Box(Sculpt.At(ax + 0.05f, 1.08f, az), new Vector3(0.8f, 0.17f, 0.28f), "#55504C", 0.01f); metal.Round(Sculpt.At(ax - 0.36f, 1.07f, az, 0, 0, 90), "#55504C", 8, new Vector2(0.12f, 0), new Vector2(0, 0.42f)); }
                    // A rail with shovels, rakes, forks and hoes along the wall on the right, a plough and a new wheel on the left.
                    foreach (float x in new[] { e - 1.75f, e + 0.5f }) wood.Box(Sculpt.At(x, 0.6f, -1.5f), new Vector3(0.09f, 1.2f, 0.09f), "#6E5139"); foreach (float y in new[] { 0.45f, 1.1f }) wood.Box(Sculpt.At(e - 0.62f, y, -1.5f), new Vector3(2.5f, 0.08f, 0.07f), "#8A6238");
                    for (int i = 0; i < 6; i++)
                    {
                        float x = e - 1.55f + i * 0.38f; if (i == 1 || i == 4) { Yard.Tool(g, new Vector3(x, 0, -1.72f), -9, (i - 2) * 1.5f, i == 1); continue; }
                        var m = Sculpt.At(x, 0, -1.72f, 9, 0, (i - 2) * 1.5f); wood.Round(m, "#B9854F", 8, new Vector2(0.021f, 0), new Vector2(0.019f, 0.9f), new Vector2(0.017f, 1.4f), new Vector2(0, 1.41f));
                        if (i % 2 == 0) metal.Net(m * Sculpt.At(0, 1.36f, 0), "#8A9094", 6, 6, false, (r, k) => { float a = r / 6f, q = k / 3f - 1; return new Vector3(q * 0.14f * Mathf.Sqrt(1 - Mathf.Pow(Mathf.Max(0, a - 0.55f) / 0.46f, 2)), a * 0.42f, 0.03f * q * q - 0.03f); }); else { metal.Box(m * Sculpt.At(0, 1.4f, -0.1f, 78), new Vector3(0.2f, 0.26f, 0.018f), "#8A9094", 0.004f); metal.Post(m * Sculpt.At(0, 1.38f, 0), 0.03f, 0.1f, "#4B4B4B"); }
                    }
                    Yard.Wheel(g, new Vector3(-e + 0.35f, 0.6f, -0.45f), 14); metal.Net(Sculpt.At(-e - 0.1f, 0.18f, f + 1.15f, 0, 20), "#7F868A", 6, 6, false, (r, k) => { float a = r / 6f, q = k / 6f; return new Vector3(q * 0.5f - 0.1f * Mathf.Sin(a * 3), a * 0.42f * (1 - q * 0.6f), 0.22f * Mathf.Sin(a * 2 + q)); }); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(-e - 0.45f, 0.5f, f + 1.15f + s * 0.2f, 0, 20, -32), new Vector3(1.3f, 0.07f, 0.07f), "#9A6B40"); wood.Box(Sculpt.At(-e + 0.1f, 0.42f, f + 1.15f, 0, 20, 6), new Vector3(1.5f, 0.1f, 0.1f), "#8A6238");
                    for (int i = 0; i < 2; i++) metal.Round(Sculpt.At(-e + 1 + i * 0.5f, 0, f + 0.9f + i * 0.2f), "#3D3F42", 14, new Vector2(0.1f, 0.06f), new Vector2(0.2f, 0.12f), new Vector2(0.23f, 0.26f), new Vector2(0.19f, 0.36f), new Vector2(0.22f, 0.4f), new Vector2(0.17f, 0.38f), new Vector2(0.14f, 0.2f), new Vector2(0, 0.14f));
                    for (int i = 0; i < 6; i++) { float a0 = 30; metal.Net(Sculpt.At(e * 0.62f + (i % 3) * 0.34f, 2.35f - i / 3 * 0.4f, -0.14f), "#8A9094", 12, 5, true, (r, k) => { float a = Mathf.Lerp(a0, 330, r / 12f) * Mathf.Deg2Rad, q = k * 1.2566f; float R1 = 0.13f + 0.025f * Mathf.Cos(q); return new Vector3(Mathf.Sin(a) * R1, Mathf.Cos(a) * -R1, 0.025f * Mathf.Sin(q)); }); }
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
                    for (int i = 0; i < 6; i++) { int row = i < 3 ? 0 : i < 5 ? 1 : 2; float x = e - 1.9f + (i - new[] { 0, 3, 5 }[row]) * 0.52f + row * 0.26f; bark.Log(Sculpt.At(x + wood.R(-0.02f, 0.02f), 0.25f + row * 0.44f, f - 0.3f + wood.R(-0.16f, 0.16f), 90 + wood.R(-1, 1), wood.R(-2.5f, 2.5f)), wood.R(0.215f, 0.262f), wood.R(2.15f, 2.75f), wood.Pick("#6E5139", "#7A6048", "#5F4A38"), ends, wood.Pick("#D8B67E", "#CFA76C", "#C79E68")); }
                    break;
                case "tanner":
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -e + 1.1f + i * 2.2f; foreach (int s in new[] { -1, 1 }) { wood.Post(Sculpt.At(x + s * 0.75f, 0.95f, f - 0.3f), 0.05f, 1.9f, "#7A5A3C"); wood.Post(Sculpt.At(x, 1 + s * 0.8f, f - 0.3f, 0, 0, 90), 0.045f, 1.7f, "#8A6238"); }
                        Hide(hide, wood, Sculpt.At(x, 1, f - 0.3f, 0, i * 3 - 3), i);
                    }
                    break;
                case "chemist":
                    for (int i = 0; i < 5; i++) for (int k = 0; k < 2; k++) leaf.Card(i % 2 == 0 ? Sprig.Yarrow : Sprig.Monardella, new Vector3(-e + 0.8f + i * 0.45f, 2.75f, -1.9f), Vector3.down, Quaternion.Euler(0, k * 90, 0) * Vector3.right, 0.62f, 0.5f, Vector3.up, 0.7f, 1.1f, 0, 0.2f);
                    wood.Box(Sculpt.At(e - 1.5f, 0.72f, -1), new Vector3(1.5f, 0.9f, 0.6f), "#8B6A48"); foreach (var (x, c) in new[] { (-0.5f, "#5B8A6A"), (-0.2f, "#A85A3A"), (0.1f, "#D9CDB2"), (0.4f, "#4A6E8C") }) white.Round(Sculpt.At(e - 1.5f + x, 1.17f, -1), c, 10, new Vector2(0, 0), new Vector2(0.09f, 0), new Vector2(0.09f, 0.2f), new Vector2(0.035f, 0.27f), new Vector2(0.035f, 0.34f), new Vector2(0, 0.34f));
                    break;
                case "books":
                    // A table with what is read and written here: piles of books, one lies open, ink and quills, rolls of paper. A box of old books by the wall.
                    foreach (int s in new[] { -1, 1 }) { float tx = s * (e - 1.15f); wood.Box(Sculpt.At(tx, 0.72f, -0.95f), new Vector3(1.7f, 0.06f, 0.72f), "#7A5A3C", 0.004f, -1, Vector3.right); foreach (int q in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) wood.Box(Sculpt.At(tx + q * 0.76f, 0.35f, -0.95f + z * 0.28f), new Vector3(0.07f, 0.7f, 0.07f), "#6E5139"); }
                    string[] skins = { "#7E2F28", "#2F4A5E", "#3F5A3A", "#8A5A2A", "#4A3226", "#6B2F44", "#B08A4A" }; float l = -(e - 1.15f), r = e - 1.15f;
                    void Book(Matrix4x4 m, float wide, float long1, float thick, string skin) { cloth.Box(m * Sculpt.At(0, thick * 0.5f, 0), new Vector3(wide - 0.016f, thick - 0.014f, long1 - 0.016f), "#E2D5B4", 0, 0); foreach (float y in new[] { 0.004f, thick - 0.004f }) cloth.Box(m * Sculpt.At(0, y, 0), new Vector3(wide, 0.009f, long1), skin, 0, 0); cloth.Box(m * Sculpt.At(-wide / 2, thick / 2, 0), new Vector3(0.012f, thick, long1), skin, 0, 0); metal.Box(m * Sculpt.At(-wide / 2 - 0.0065f, thick / 2, long1 * 0.2f), new Vector3(0.002f, thick * 0.9f, 0.012f), "#D0A23F", 0, 0); }
                    foreach (var (bx, bz, n) in new[] { (l - 0.55f, -0.85f, 6), (l - 0.15f, -0.8f, 4), (l + 0.55f, -0.9f, 7), (r - 0.6f, -0.82f, 5) }) { float y = 0.75f; for (int i = 0; i < n; i++) { float t1 = wood.R(0.045f, 0.085f); Book(Sculpt.At(bx + wood.R(-0.02f, 0.02f), y, bz + wood.R(-0.02f, 0.02f), 0, wood.R(-16, 16)), wood.R(0.2f, 0.27f), wood.R(0.28f, 0.36f), t1, wood.Pick(skins)); y += t1; } }
                    for (int s = -1; s <= 1; s += 2) cloth.Net(Sculpt.At(l + 0.18f, 0.775f, -1.02f, 0, 8), "#EADFC2", 8, 6, false, (a, b) => { float u = a / 8f; return new Vector3(s * u * 0.2f, 0.035f * Mathf.Sin(u * 2.6f) + 0.006f, s * (b / 6f - 0.5f) * 0.3f); }, (p, c) => Sculpt.Tone(c, Mathf.Abs(Mathf.Sin(p.z * 120)) < 0.35f && Mathf.Abs(p.x) > 0.03f && Mathf.Abs(p.x) < 0.18f ? 0.72f : 1));
                    foreach (var (ix, iz, ink) in new[] { (r - 0.18f, -1.08f, "#2A3440"), (r + 0.02f, -0.98f, "#4A2A2A"), (r + 0.2f, -1.1f, "#26382E") }) { white.Round(Sculpt.At(ix, 0.75f, iz), ink, 12, new Vector2(0, 0), new Vector2(0.055f, 0), new Vector2(0.06f, 0.05f), new Vector2(0.025f, 0.08f), new Vector2(0.03f, 0.1f), new Vector2(0, 0.1f)); cloth.Leaf(new Vector3(ix, 0.82f, iz), new Vector3(ix + 0.13f, 1.14f, iz + 0.05f), 0.055f, 0.012f, Vector3.back, "#CFC6B0", "#F4EEDF"); }
                    for (int i = 0; i < 5; i++) cloth.Round(Sculpt.At(r + 0.42f + (i % 3) * 0.075f, 0.785f + i / 3 * 0.065f, -0.95f, 90, wood.R(-5, 5)), "#E9DDBE", 10, new Vector2(0.01f, -0.2f), new Vector2(0.036f, -0.2f), new Vector2(0.036f, 0.2f), new Vector2(0.01f, 0.2f));
                    foreach (int q in new[] { -1, 1 }) { wood.Box(Sculpt.At(l - 1.25f + q * 0.34f, 0.16f, -1.15f), new Vector3(0.03f, 0.3f, 0.42f), "#9A7A55"); wood.Box(Sculpt.At(l - 1.25f, 0.16f, -1.15f + q * 0.2f), new Vector3(0.7f, 0.3f, 0.03f), "#9A7A55"); } for (int i = 0; i < 8; i++) { float h1 = wood.R(0.26f, 0.34f); Book(Sculpt.At(l - 1.53f + i * 0.078f, h1 / 2 + 0.06f, -1.15f, wood.R(-4, 4), 90, 90), h1, 0.24f, 0.06f, wood.Pick(skins)); }
                    break;
                case "bank":
                    // Stone columns under a pediment, wide steps, iron bars on small windows.
                    for (int i = 0; i < 3; i++) white.Box(Sculpt.At(0, 0.1f + i * 0.2f, -1.15f + i * 0.17f), new Vector3(5.6f - i * 0.5f, 0.2f, 2.5f - i * 0.34f), "#CFC6B4", 0, 0.02f);
                    foreach (float x in new[] { -2.1f, -1.05f, 1.05f, 2.1f })
                    {
                        white.Box(Sculpt.At(x, 0.7f, -1.5f), new Vector3(0.62f, 0.22f, 0.62f), "#D9D0BE", 0, 0.02f); white.Box(Sculpt.At(x, 4.42f, -1.5f), new Vector3(0.64f, 0.18f, 0.64f), "#D9D0BE", 0, 0.02f);
                        white.Round(Sculpt.At(x, 0.8f, -1.5f), "#E4DCCB", 18, new Vector2(0.27f, 0), new Vector2(0.28f, 0.08f), new Vector2(0.225f, 0.16f), new Vector2(0.235f, 1.3f), new Vector2(0.19f, 3.3f), new Vector2(0.27f, 3.42f), new Vector2(0.28f, 3.55f));
                    }
                    white.Box(Sculpt.At(0, 4.93f, -0.9f), new Vector3(5.5f, 0.86f, 1.75f), "#DDD4C2", 0, 0.02f); white.Box(Sculpt.At(0, 5.42f, -0.95f), new Vector3(5.9f, 0.14f, 2), "#E9E1D0", 0, 0.02f);
                    for (int i = 0; i < 6; i++) white.Box(Sculpt.At(0, 5.58f + i * 0.19f, -0.75f), new Vector3(5.5f * (1 - i / 6.4f), 0.2f, 1.45f), "#D9D0BE", 0, 0.005f); foreach (int s in new[] { -1, 1 }) white.Box(Sculpt.At(s * 1.45f, 6.13f, -0.95f, 0, 0, -s * 23.5f), new Vector3(3.3f, 0.15f, 2), "#E9E1D0", 0, 0.02f);
                    foreach (int s in new[] { -1, 1 }) { foreach (float y in new[] { 1.9f, 5.2f }) for (int i = 0; i < 4; i++) metal.Box(Sculpt.At(s * 3.45f - 0.27f + i * 0.18f, y, -0.3f), new Vector3(0.035f, 1.15f, 0.035f), "#2B2A28"); metal.Box(Sculpt.At(s * 3.45f, 1.9f, -0.3f), new Vector3(0.7f, 0.035f, 0.035f), "#2B2A28"); for (float y = 0.6f; y < h + 1.2f; y += 0.62f) white.Box(Sculpt.At(s * (w / 2 + 0.02f), y, 0.02f), new Vector3(y % 1.24f < 0.62f ? 0.62f : 0.42f, 0.56f, 0.5f), "#D9D0BE", 0, 0.03f); }
                    foreach (int s in new[] { -1, 1 }) { metal.Post(Sculpt.At(s * 3.1f, 1.1f, -2.2f), 0.045f, 2.2f, "#2B2A28"); glow.Round(Sculpt.At(s * 3.1f, 2.2f, -2.2f), "#FFD58A", 10, new Vector2(0.06f, 0), new Vector2(0.16f, 0.1f), new Vector2(0.17f, 0.3f), new Vector2(0.06f, 0.42f), new Vector2(0, 0.42f)); }
                    break;
            }
            foreach (var (s, name) in new[] { (wood, "Товар"), (metal, "Железо"), (stone, "Камни"), (cloth, "Ткань"), (leaf, "Травы"), (white, "Мрамор"), (brick, "Кирпичи"), (glow, "Огонь"), (sacks, "Мешки"), (bark, "Брёвна"), (ends, "Спилы"), (hide, "Шкуры") }) if (!s.Empty) s.Put(name, g);
        }

        /// <summary>A whole hide on its frame: a neck above, four legs at the corners. It is thick, bulges in the middle, its edges are pulled by cords.</summary>
        static void Hide(Sculpt skin, Sculpt cord, Matrix4x4 m, int look)
        {
            var (back, edge) = new[] { ("#7A4A2A", "#C79A6E"), ("#B98A58", "#E6CFA4"), ("#4E3324", "#A67C58") }[look % 3]; Color dark = Shapes.Hex(back).linear, light = Shapes.Hex(edge).linear; float own = look * 2.7f;
            // Half of the width from the tail (-1) to the neck (1).
            (float y, float w)[] line = { (-1, 0.03f), (-0.97f, 0.1f), (-0.9f, 0.2f), (-0.86f, 0.5f), (-0.76f, 0.56f), (-0.66f, 0.47f), (-0.5f, 0.4f), (-0.2f, 0.39f), (0.15f, 0.38f), (0.4f, 0.41f), (0.54f, 0.5f), (0.66f, 0.56f), (0.76f, 0.46f), (0.81f, 0.24f), (0.92f, 0.17f), (1, 0.11f), (1.03f, 0.02f) };
            float Front(float q, float y) => -0.1f * (1 - q * q) * (1 - y * y) - 0.018f * Mathf.Sin(q * 9 + own) * Mathf.Abs(q) + 0.03f * q * q * Mathf.Sin(y * 8 + own);
            // Between the measured places the edge goes smoothly, but it was cut with a knife: notches, small tears, one side longer.
            const int rows = 54, around = 44; (float y, float w) Along(float u) { float k = u * (line.Length - 1); int i = Mathf.Min((int)k, line.Length - 2); k -= i; k = Mathf.Lerp(k, k * k * (3 - 2 * k), 0.5f); return (Mathf.Lerp(line[i].y, line[i + 1].y, k), Mathf.Lerp(line[i].w, line[i + 1].w, k)); }
            Color white = Shapes.Hex("#E6D8BE").linear, spine = Sculpt.Tone(dark, 0.55f);
            skin.Net(m, back, rows, around, true, (r, k) =>
            {
                var (y, w) = Along(r / (float)rows); float a = k / (float)around * Mathf.PI * 2, c = Mathf.Cos(a), q = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.75f); w *= 1 + 0.04f * Mathf.Sin(y * 17 + q * 2 + own) + 0.2f * (Mathf.PerlinNoise(y * 9 + own, Mathf.Sign(c) * 3 + 20) - 0.5f) + 0.13f * (Mathf.PerlinNoise(y * 31 + own, Mathf.Sign(c) * 5 + 50) - 0.5f);
                return new Vector3(q * w, y * 0.69f, Front(q * w / 0.56f, y) - Mathf.Sin(a) * 0.016f);
            }, (p, c) =>
            {
                float q = Mathf.Abs(p.x) / 0.5f, n = Mathf.PerlinNoise(p.x * 9 + own, p.y * 7 + 5), fine = Mathf.PerlinNoise(p.x * 34 + own, p.y * 41 + 9); var t = Color.Lerp(dark, light, Mathf.Clamp01(q * q * 1.1f + n * 0.35f + (fine - 0.5f) * 0.35f - 0.1f));
                t = Color.Lerp(t, spine, Mathf.Clamp01(1 - Mathf.Abs(p.x + 0.02f * Mathf.Sin(p.y * 11)) / 0.1f) * 0.6f); if (look % 3 == 1) { float spot = Mathf.PerlinNoise(p.x * 4.2f + 3.3f, p.y * 3.6f + 7.7f) + (fine - 0.5f) * 0.12f; t = Color.Lerp(t, white, Mathf.Clamp01((spot - 0.5f) * 14)); }
                t.a = Mathf.Clamp01(q * 0.5f + fine * 0.4f); return t;
            });
            // Cords to the frame.
            foreach (var (x, y, tx, ty) in new[] { (0.5f, 0.45f, 0.74f, 0.52f), (0.52f, 0.52f, 0.6f, 0.79f), (0.38f, 0.1f, 0.74f, 0.12f), (0.38f, -0.16f, 0.74f, -0.16f), (0.44f, -0.44f, 0.74f, -0.42f), (0.5f, -0.57f, 0.74f, -0.62f), (0.46f, -0.58f, 0.52f, -0.8f), (0.08f, 0.69f, 0.16f, 0.8f), (0.06f, -0.67f, 0.14f, -0.8f) })
                foreach (int s in new[] { -1, 1 }) { Vector3 a = new Vector3(s * x, y, -0.01f), b = new Vector3(s * tx, ty, 0); cord.Box(m * Matrix4x4.TRS((a + b) / 2, Quaternion.LookRotation(b - a), Vector3.one), new Vector3(0.014f, 0.014f, (b - a).magnitude), "#D8C9A4", 0, 0); }
        }

        const float Stall = 4.9f;
        /// <summary>The market: three stalls under striped awnings, every box with its own vegetables.</summary>
        void Stalls(Shop shop, Vector3 at)
        {
            var g = Shapes.Group(shop.name, transform, at); var wood = new Sculpt(Kind.Wood, 91); var cloth = new Sculpt(Kind.Canvas, 92); var food = new Sculpt(Kind.Peel, 93); var leaf = new Sculpt(Kind.Leaf, 94);
            string[] stripe = { "#B4493A", "#4F7A58", "#C78A2E" };
            (string, float)[] heaps = { ("#E2A63A", 0.085f), ("#C23B2A", 0.095f), ("#DB6E22", 0.08f), ("#B08A5A", 0.09f), ("#8B3F5A", 0.06f), ("#6F8F3E", 0.1f), ("#E8DCC4", 0.07f), ("#D0752A", 0.19f), ("#9A3B52", 0.055f) };
            for (int n = 0; n < 3; n++)
            {
                float x = (n - 1) * Stall; var m = Matrix4x4.Translate(new Vector3(x, 0, n == 1 ? 0.5f : 0)) * Matrix4x4.Rotate(Quaternion.Euler(0, (n - 1) * 9, 0));
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) wood.Box(m * Sculpt.At(a * 1.55f, b < 0 ? 1.15f : 1.35f, b * 0.9f), new Vector3(0.1f, b < 0 ? 2.3f : 2.7f, 0.1f), "#7A5A3C");
                for (int i = 0; i < 10; i++) { float u = -1.8f + i * 0.4f; cloth.Box(m * Sculpt.At(u, 2.52f, 0, -12), new Vector3(0.4f, 0.03f, 2.3f), i % 2 == 0 ? stripe[n] : "#EFE2C2", 0, 0); cloth.Box(m * Sculpt.At(u, 2.17f, -1.13f), new Vector3(0.4f, 0.26f, 0.03f), i % 2 == 0 ? stripe[n] : "#EFE2C2", 0, 0); }
                wood.Box(m * Sculpt.At(0, 0.78f, -0.2f, -14), new Vector3(3.2f, 0.08f, 1.5f), "#9A7A55"); wood.Box(m * Sculpt.At(0, 0.35f, -0.75f), new Vector3(3.1f, 0.6f, 0.06f), "#8B6A48");
                for (int k = 0; k < 3; k++)
                {
                    var box = m * Sculpt.At((k - 1) * 1.04f, 0.9f, -0.2f, -14); foreach (int s in new[] { -1, 1 }) { wood.Box(box * Sculpt.At(s * 0.48f, 0, 0), new Vector3(0.04f, 0.22f, 1.2f), "#B58A56"); wood.Box(box * Sculpt.At(0, 0, s * 0.6f), new Vector3(0.98f, 0.22f, 0.04f), "#B58A56"); }
                    // A full box: a closed heap below and the vegetables lie on it side by side, none hangs in the air.
                    var (c, r) = heaps[n * 3 + k]; bool longer = c == "#DB6E22" || c == "#E2A63A"; const float hw = 0.455f, hl = 0.575f; float Heap(float x1, float z1) => 0.02f + 0.13f * (1 - x1 * x1 / (hw * hw)) * (1 - z1 * z1 / (hl * hl));
                    var under = "#" + ColorUtility.ToHtmlStringRGB(Shapes.Hex(c) * 0.55f); food.Net(box, under, 8, 8, false, (a, b) => { float x1 = (b / 4f - 1) * hw, z1 = (1 - a / 4f) * hl; return new Vector3(x1, Heap(x1, z1) + r * 0.1f, z1); });
                    float stepX = longer ? r * 1.35f : r * 1.85f, stepZ = longer ? r * 2.2f : r * 1.65f; int row = 0;
                    for (float pz = -hl + (longer ? r * 1.5f : r); pz < hl - r * 0.8f; pz += stepZ, row++)
                        for (float px = -hw + r + (row % 2) * stepX / 2; px < hw - r * 0.7f; px += stepX)
                        {
                            float x1 = px + food.R(-0.15f, 0.15f) * r, z1 = pz + food.R(-0.15f, 0.15f) * r, s1 = r * food.R(0.8f, 1.1f); string tone = food.R(0, 1) < 0.3f ? "#" + ColorUtility.ToHtmlStringRGB(Shapes.Hex(c) * 0.86f) : c;
                            var b = box * Sculpt.At(x1, Heap(x1, z1) + r * 0.3f, z1, longer ? 90 : food.R(-50, 50), longer ? 0 : food.R(0, 360), longer ? food.R(-20, 20) : food.R(-50, 50));
                            b *= Matrix4x4.Scale(new Vector3(food.R(0.87f, 1.1f), food.R(0.86f, 1.12f), food.R(0.87f, 1.1f))); food.Shade = Ripe(n * 3 + k, s1, food.R(0, 60)); Vegetable(food, leaf, b, n * 3 + k, s1, tone); food.Shade = null;
                        }
                }
            }
            wood.Box(Sculpt.At(0, 3.3f, 0.62f), new Vector3(3.5f, 0.98f, 0.07f), "#8B6A48"); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * 1.55f, 1.9f, 0.7f), new Vector3(0.1f, 3.9f, 0.1f), "#7A5A3C"); Painted("market", g, new Vector3(0, 3.3f, 0.575f), 3.4f);
            wood.Put("Прилавки", g); cloth.Put("Навесы", g); food.Put("Овощи", g); leaf.Put("Ботва", g);
            Shapes.Thing("Crate", g, new Vector3(-4.9f, 0, 1.5f), 24, 1.2f); Shapes.Thing("Barrel2", g, new Vector3(4.4f, 0, 1.5f), 24, 1.1f);
            Register(shop, Place.Add(g, shop.name, new Vector3(0, 1.3f, 0), new Vector3(14, 2.7f, 3)), 4.3f); paths.ShutBox(at, 7.3f, 1.5f);
        }

        /// <summary>No two grow alike: a pale side that lay on the earth, green shoulders, scars, spots and a little soil.</summary>
        static System.Func<Vector3, Color, Color> Ripe(int sort, float r, float own)
        {
            Color C(string hex) => Shapes.Hex(hex).linear; Color green = C("#7E8A3A"), pale = C("#E6CF9A"), scar = C("#6E5236"), soil = C("#5E4630"); float lies = own * 1.7f;
            return (p, c) =>
            {
                var q = p / r; float a = Mathf.Atan2(q.x, q.z), big = Mathf.PerlinNoise(q.x * 1.1f + own, q.y * 1.1f + q.z * 0.9f + own), small = Mathf.PerlinNoise(q.x * 3.7f + own * 2, q.y * 3.7f - q.z * 3.1f + own * 3 + 40); float alpha = c.a; var t = Sculpt.Tone(c, 0.72f + 0.56f * big);
                float side = Mathf.Clamp01(Mathf.Cos(a - lies) * 1.6f - 0.75f);
                if (sort == 1) { t = Color.Lerp(t, green, Mathf.Clamp01((q.y - 0.35f) * 1.3f + (big - 0.5f) * 1.4f) * 0.75f); t = Color.Lerp(t, C("#D8742E"), side * 0.5f); }
                else if (sort == 0) { t = Color.Lerp(t, pale, Mathf.Clamp01((q.y - 0.7f) * 1.2f) * 0.8f); if (Mathf.PerlinNoise(a * 4 + own, q.y * 5) > 0.72f) t *= 0.7f; }
                else if (sort == 2) { t = Color.Lerp(t, green, Mathf.Clamp01((q.y - 0.85f) * 2.2f) * 0.7f); t = Color.Lerp(t, soil, Mathf.Clamp01(small * 2 - 1.15f) * 0.7f); }
                else if (sort == 7) { t = Color.Lerp(t, green, Mathf.Clamp01(big * 2.4f - 1.35f) * 0.8f); t = Color.Lerp(t, pale, side * 0.45f); }
                else if (sort == 6 || sort == 8) { t = Color.Lerp(t, sort == 6 ? C("#B08AA0") : C("#E0A05A"), Mathf.Clamp01(Mathf.Sin(a * 9 + own) * 0.5f + big - 0.45f) * 0.45f); t = Color.Lerp(t, soil, Mathf.Clamp01(-q.y - 0.5f) * 0.6f); }
                else if (sort == 3 || sort == 4) t = Color.Lerp(t, soil, Mathf.Clamp01(small * 2.2f - 0.95f) * 0.65f);
                t = Color.Lerp(t, scar, Mathf.Clamp01(small * 5 - 3.3f) * 0.8f); t.a = alpha; return t;
            };
        }

        /// <summary>One vegetable, round and smooth: corn with grains, tomato, carrot, potato, beet, cabbage, garlic, pumpkin with ribs, onion.</summary>
        static void Vegetable(Sculpt food, Sculpt leaf, Matrix4x4 m, int sort, float r, string tone)
        {
            float own = food.R(0, 6); Vector2[] Line(int n, System.Func<float, Vector2> at) { var q = new Vector2[n + 1]; for (int i = 0; i <= n; i++) q[i] = at(i / (float)n) * r; q[0].x = q[n].x = 0; return q; }
            Vector2[] Ball(float tall, int n = 10) => Line(n, t => { float a = (t - 0.5f) * Mathf.PI; return new Vector2(Mathf.Cos(a), Mathf.Sin(a) * tall); });
            void Green(Vector3 from, int many, float long1, float wide, string a, string b) { for (int i = 0; i < many; i++) { float q = own + i * 2 * Mathf.PI / many; leaf.Leaf(m.MultiplyPoint3x4(from * r), m.MultiplyPoint3x4((from + new Vector3(Mathf.Cos(q) * wide, long1, Mathf.Sin(q) * wide)) * r), 0.3f * r, 0.006f, Vector3.up, a, b); } }
            switch (sort)
            {
                case 0: // corn: rows of grains, two husks
                    food.Round(m, tone, 24, 1, false, v => { float a = Mathf.Atan2(v.x, v.z), k = 1 + 0.07f * Mathf.Abs(Mathf.Cos(a * 6)) * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(v.y / r * 9))); return new Vector3(v.x * k, v.y, v.z * k); }, 0, 360, Line(18, t => new Vector2(0.62f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(0.12f + t * 0.88f, 0, 1)), 0.5f), -1.7f + 3.2f * t)));
                    foreach (int e in new[] { -1, 1 }) leaf.Leaf(m.MultiplyPoint3x4(new Vector3(e * 0.35f, -1.8f, -0.1f) * r), m.MultiplyPoint3x4(new Vector3(e * 0.75f, 0.2f, -0.35f) * r), 0.7f * r, 0.01f, Vector3.up, "#8FA350", "#CFC583"); break;
                case 1: // tomato: soft lobes and a green star
                    food.Round(m, tone, 22, 1, false, v => { float a = Mathf.Atan2(v.x, v.z), up = Mathf.Clamp01(v.y / r), k = 1 + 0.045f * Mathf.Cos(a * 5 + own) * (0.4f + up); return new Vector3(v.x * k, v.y - 0.16f * r * up * up * up * (1 - Mathf.Clamp01(new Vector2(v.x, v.z).magnitude / r * 1.6f)), v.z * k); }, 0, 360, Ball(0.82f, 11)); Green(new Vector3(0, 0.7f, 0), 5, 0.1f, 0.5f, "#4F7A3A", "#7FA24E"); break;
                case 2: // carrot: a long cone with rings and a tuft
                    food.Round(m, tone, 18, 1, false, v => { float k = 1 + 0.03f * Mathf.Sin(v.y / r * 11 + own) + 0.02f * Mathf.Sin(v.y / r * 23); return new Vector3(v.x * k + 0.06f * r * Mathf.Sin(v.y / r + own), v.y, v.z * k); }, 0, 360, Line(14, t => new Vector2(0.68f * Mathf.Pow(t, 0.55f) * (t > 0.9f ? Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((t - 0.9f) / 0.1f, 2))) : 1), -1.9f + 3.2f * t))); Green(new Vector3(0, 1.25f, 0), 5, 0.95f, 0.35f, "#4F7A3A", "#7FA24E"); break;
                case 3: // potato: every one is crooked in its own way
                    food.Round(m, tone, 20, 0.86f, false, v => { float k = 1 + 0.1f * Mathf.Sin(v.x / r * 2.3f + own) * Mathf.Cos(v.y / r * 1.9f + own * 2) + 0.05f * Mathf.Sin(v.z / r * 4 + own * 3); return v * k; }, 0, 360, Ball(1.12f)); break;
                case 4: // beet with red stems
                    food.Round(m, tone, 20, Line(12, t => new Vector2(Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.72f)), 0.8f), -1.25f + 2.1f * t))); Green(new Vector3(0, 0.75f, 0), 4, 0.8f, 0.4f, "#8B2F4A", "#5F8A42"); break;
                case 5: // cabbage: a ball in its leaves
                    food.Round(m, "#A9BF6E", 22, 1, false, v => { float a = Mathf.Atan2(v.x, v.z), k = 1 + 0.03f * Mathf.Sin(a * 7 + v.y / r * 3 + own); return v * k; }, 0, 360, Ball(0.88f));
                    for (int i = 0; i < 6; i++)
                    {
                        // An outer leaf hugs the ball and its edge bends away in waves.
                        float a0 = own + i * 1.05f; for (int side = 0; side < 2; side++) { int d = side; food.Net(m, i % 2 == 0 ? "#6F8F3E" : "#86A350", 6, 8, false, (q, k) => { float u = (d == 0 ? k : 8 - k) / 4f - 1, up = q / 6f, a = a0 + u * 0.72f * Mathf.Sin(Mathf.PI * (0.18f + up * 0.72f)), h = -1.2f + up * (1.75f - 0.35f * u * u), far = 1.04f + i % 2 * 0.035f + 0.2f * up * up * up + 0.03f * Mathf.Sin(u * 9 + i) * up - d * 0.012f; return new Vector3(Mathf.Sin(a) * Mathf.Cos(h) * far, Mathf.Sin(h) * 0.9f * far, Mathf.Cos(a) * Mathf.Cos(h) * far) * r; }); }
                    }
                    break;
                case 7: // pumpkin: deep ribs and a crooked stalk
                    food.Round(m, tone, 40, 1, false, v => { float a = Mathf.Atan2(v.x, v.z), rib = Mathf.Abs(Mathf.Cos(a * 5 + own)), k = 0.86f + 0.15f * Mathf.Pow(rib, 0.55f), mid = 1 - Mathf.Clamp01(new Vector2(v.x, v.z).magnitude / r * 1.5f); return new Vector3(v.x * k, v.y - Mathf.Sign(v.y) * 0.2f * r * mid * mid, v.z * k); }, 0, 360, Ball(0.76f, 14));
                    food.Round(m * Sculpt.At(0, 0.52f * r, 0, 9, 0, 7), "#7C8040", 10, new Vector2(0.17f * r, 0), new Vector2(0.09f * r, 0.13f * r), new Vector2(0.08f * r, 0.36f * r), new Vector2(0.1f * r, 0.42f * r), new Vector2(0, 0.43f * r)); break;
                default: // garlic and onion: a bulb drawn up into a neck
                    food.Round(m, tone, 20, 1, false, v => { float a = Mathf.Atan2(v.x, v.z), k = 1 + (sort == 6 ? 0.06f : 0.012f) * Mathf.Cos(a * (sort == 6 ? 7 : 12)); return new Vector3(v.x * k, v.y, v.z * k); }, 0, 360, Line(13, t => new Vector2(t < 0.62f ? Mathf.Pow(Mathf.Sin(Mathf.PI * 0.5f * Mathf.Min(1, t / 0.34f)), 0.7f) * (t > 0.34f ? Mathf.Cos((t - 0.34f) * 3.6f) : 1) : 0.52f * Mathf.Exp(-(t - 0.62f) * 8) + 0.05f, -0.8f + 2.1f * t))); break;
            }
        }

        static readonly Vector3 well = new Vector3(-3.4f, 0, -14.6f);
        /// <summary>Rails for the horses: the middle and the turn.</summary>
        static readonly (Vector3 at, float turn)[] rails = { (new Vector3(13.9f, 0, 5), 12), (new Vector3(-13.6f, 0, 5), -10) };

        void Around()
        {
            var t = transform; float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a); Vector3 On(float x, float z) => new Vector3(x, High(x, z), z);
            foreach (var (x, z, big, turn) in new[] { (-52f, 52f, 2.4f, 190f), (2, 66, 2.8f, 4), (54, 54, 2.5f, 25), (-84, 18, 2.2f, 80), (86, 16, 2.3f, 250), (-78, -34, 1.5f, 120), (80, -36, 1.6f, 60) }) Shapes.Thing("Cliff", t, new Vector3(x, High(x, z) - 2.9f * big, z), turn, big);
            for (int i = 0, n = 0; i < 900 && n < 125; i++)
            {
                // Thick around the town and behind the houses, never in front of a sign.
                float x = R(-66, 66), z = R(-46, 54); if (Mathf.Abs(x) < 29 && z < 19 && z > -34 || ToStreet(x, z) < 4 || Bare(x, z) < 1 || Inside(x, z, 2.2f)) continue;
                n++; int k = rnd.Next(10); var at = On(x, z); if (k < 4) Plants.Cottonwood(t, at, R(0.85f, 1.2f), n); else if (k < 6) Plants.Juniper(t, at, R(0.9f, 1.3f), n); else if (k < 8) Plants.Pine(t, at, R(0.8f, 1.05f), n); else Plants.Aspen(t, at, R(0.9f, 1.1f), n);
            }
            Plants.Cottonwood(t, On(-30, -22), 1, 3); Plants.Cottonwood(t, On(31.5f, -28), 0.95f, 5); Plants.Juniper(t, On(-38.5f, 7), 1, 2); Plants.Aspen(t, On(-3.9f, 23.5f), 0.95f, 7); Plants.Cottonwood(t, On(4.4f, 24), 0.95f, 8); Plants.Juniper(t, On(31.5f, 9.5f), 1.1f, 9); Plants.Aspen(t, On(-31.5f, -7.5f), 0.8f, 11);
            for (int i = 0, n = 0; i < 700 && n < 150; i++) { float x = R(-46, 46), z = R(-34, 36); if (Bare(x, z) < 0.6f || ToStreet(x, z) < 3 || Inside(x, z, 0.5f)) continue; n++; Plants.Bush(t, On(x, z), R(0.5f, 1.1f), i); }
            // The same grass as at home.
            Plants.Lawn(t, (x, z) => ToStreet(x, z) > 2.5f && !Inside(x, z, 0.1f), (x, z) => Green(x, z) * Mathf.Clamp01(0.35f + Bare(x, z) * 0.4f) + 0.1f, High, -60, -48, 10, 9, new Rect(-37, -37, 62, 62), 1900, 900);
            var tuft = new Sculpt(Kind.Leaf, 95); for (int i = 0; i < 5200; i++) { float x = R(-48, 48), z = R(-38, 42); if (Bare(x, z) < R(0, 1.6f) || ToStreet(x, z) < 2.6f || Inside(x, z, 0.1f)) continue; Plants.Grass(tuft, On(x, z), R(0.6f, 1.15f), 5, i % 3 == 0); } tuft.Put("Трава", t);
            var bloom = new Sculpt(Kind.Sprig, 98); for (int i = 0; i < 46; i++) { float x = R(-36, 36), z = R(-26, 30); if (Bare(x, z) < 0.5f || Inside(x, z, 0.8f)) continue; var what = (Sprig)(8 + rnd.Next(5)); for (int k = 0; k < 5; k++) { float a = x + R(-0.7f, 0.7f), b = z + R(-0.7f, 0.7f); Plants.Flower(bloom, what, On(a, b), R(0.35f, 0.55f)); blooms.Add(On(a, b)); } } bloom.Put("Цветы", t);
            // The well in the middle and rails for the horses.
            var stone = new Sculpt(Kind.Rubble, 96); var wood = new Sculpt(Kind.Wood, 97);
for (int y = 0; y < 3; y++) for (int i = 0; i < 14; i++) stone.Box(Matrix4x4.Translate(well) * Matrix4x4.Rotate(Quaternion.Euler(0, i * 360f / 14 + y * 13, 0)) * Sculpt.At(0, 0.13f + y * 0.27f, 0.97f), new Vector3(0.45f, 0.265f, 0.34f), stone.Pick("#9A8F82", "#8F857A", "#A79C8E"), 0.03f);
            for (int i = 0; i < 12; i++) stone.Box(Matrix4x4.Translate(well) * Matrix4x4.Rotate(Quaternion.Euler(0, i * 30 + 6, 0)) * Sculpt.At(0, 0.86f, 0.97f), new Vector3(0.53f, 0.09f, 0.44f), stone.Pick("#A79C8E", "#9A8F82"), 0.02f);
            // The shaft goes down between stones into the dark. The ground has a round hole here, see Painted.shader.
            for (int y = 0; y < 13; y++) { float dark = Mathf.Pow(0.72f, y); for (int i = 0; i < 14; i++) { var c = Shapes.Hex(stone.Pick("#8F857A", "#7D746A", "#9A8F82")) * dark; stone.Box(Matrix4x4.Translate(well) * Matrix4x4.Rotate(Quaternion.Euler(0, i * 360f / 14 + y % 2 * 13, 0)) * Sculpt.At(0, -0.14f - y * 0.27f, 0.99f), new Vector3(0.45f, 0.26f, 0.34f), "#" + ColorUtility.ToHtmlStringRGB(c), 0.03f); } }
            var deep = new Sculpt(Kind.Plain, 97); deep.Round(Matrix4x4.Translate(well), "#050404", 20, new Vector2(1, -3.5f), new Vector2(0, -3.51f)); deep.Put("Темнота", t);
            wood.Round(Matrix4x4.Translate(well + Vector3.up * 1.9f) * Sculpt.At(0, 0, 0, 0, 0, 90), "#B99F6E", 12, new Vector2(0.1f, -0.3f), new Vector2(0.135f, -0.28f), new Vector2(0.135f, 0.28f), new Vector2(0.1f, 0.3f)); wood.Post(Matrix4x4.Translate(well + new Vector3(0, 0.1f, -0.13f)), 0.016f, 3.6f, "#B99F6E");
            foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(well.x + s * 1.05f, 1.25f, well.z), new Vector3(0.14f, 2.5f, 0.14f), "#7A5A3C"); wood.Post(Sculpt.At(well.x, 1.9f, well.z, 0, 0, 90), 0.09f, 2.1f, "#8A6238");
            // Its roof was never mended: narrow and wide boards of different age, some slipped, some broke off, one fell out. Moss, rot and the birds did the rest.
            var rot = new Sculpt(Kind.Rotten, 99); string[] grey = { "#7A6650", "#5E4836", "#857B6D", "#938877", "#4E3E30", "#6E5A44" };
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float far in new[] { 0.16f, 0.66f }) wood.Box(Sculpt.At(well.x, 2.78f - far * 0.72f, well.z + s * far, s * 36), new Vector3(2.9f, 0.05f, 0.08f), "#5E4836", 0.006f, -1, Vector3.right);
                int n = 0; for (float x = -1.52f, one; x < 1.48f; x += one, n++)
                {
                    one = rot.R(0.16f, 0.36f); if (s < 0 && n == 4) { one = 0.15f; continue; }
                    float long1 = n % 5 == 2 ? rot.R(0.5f, 0.72f) : rot.R(0.94f, 1.16f), slip = n % 6 == 3 ? 0.13f : rot.R(-0.03f, 0.05f), sag = -0.07f * Mathf.Cos(x * 0.9f), up = 0.5f * long1 + slip - 0.06f;
                    rot.Box(Sculpt.At(well.x + x + one / 2, 2.95f + sag, well.z, s * 36 + rot.R(-2, 2), 0, rot.R(-2.5f, 2.5f)) * Sculpt.At(0, rot.R(0, 0.022f), s * up, 0, rot.R(-3.5f, 3.5f)), new Vector3(one - rot.R(0.006f, 0.03f), rot.R(0.03f, 0.05f), long1), rot.Pick(grey), 0.016f, -1, Vector3.forward);
                    if (n % 4 == 1) rot.Box(Sculpt.At(well.x + x + one / 2, 2.95f + sag, well.z, s * 36, 0, rot.R(-6, 6)) * Sculpt.At(0.03f, 0.05f, s * rot.R(0.3f, 0.75f), 0, rot.R(-9, 9)), new Vector3(0.2f, 0.03f, 0.5f), rot.Pick(grey), 0.018f, -1, Vector3.forward); // a patch on the hole
                }
                rot.Box(Sculpt.At(well.x - s * 0.1f, 2.97f, well.z + s * 0.07f, s * 34, 0, s * 0.8f), new Vector3(2.75f + s * 0.14f, 0.035f, 0.19f), rot.Pick(grey), 0.014f, -1, Vector3.right);
            }
            rot.Put("Крыша колодца", t);
            foreach (var (at, turn) in rails) { var m = Matrix4x4.TRS(at, Quaternion.Euler(0, turn, 0), Vector3.one); foreach (int s in new[] { -1, 1 }) wood.Box(m * Sculpt.At(s * 1.5f, 0.55f, 0), new Vector3(0.13f, 1.1f, 0.13f), "#6E5139"); wood.Post(m * Sculpt.At(0, 1, 0, 0, 0, 90), 0.06f, 3.2f, "#8A6238"); paths.ShutBox(at + Vector3.back * 1.2f, 1.7f, 1.5f); }
            stone.Put("Колодец", t); wood.Put("Дерево", t); paths.ShutRound(well, 1.4f); Shapes.Thing("Bucket", t, well + new Vector3(0.5f, 0.95f, -0.8f), 20, 0.7f);
        }

        /// <summary>People who stroll from door to door, sellers at the stalls, the smith and an old man on the bench. Women wear dresses, every one her own.</summary>
        void Folk(LookTables looks, Person owner)
        {
            var seen = new List<Looks>(); int dressed = 0, dapper = 0; int[] suits = { 1, 5, 2, 8, 3, 6, 4, 7 }; string[] wears = { "bonnet", "straw", "apron", "straw", "bare", "bonnet" };
            Walker One(string name, string from, bool woman, Vector3 at, float turn, bool tough = false)
            {
                var l = Looks.Roll(looks, rnd, from, woman, seen); seen.Add(l); var o = new Outfit { Unarmed = true, Tough = tough }; if (woman) { o.Dress = 1 + dressed; o.Head = wears[dressed++ % wears.Length]; } else if (!tough) { o.Suit = suits[dapper++ % suits.Length]; if (o.Suit is 1 or 3 or 6) o.Head = "bowler"; }
                var w = Walker.Make(transform, new Person { Name = name, Looks = l, Outfit = o }, at, paths); w.Chosen = true; w.transform.localRotation = Quaternion.Euler(0, turn, 0); w.GetComponentInChildren<BoxCollider>().enabled = false; return w;
            }
            // Our man came to trade: he stands by the well until we go home.
            var us = Walker.Make(transform, new Person { Name = owner.Name, IsOwner = true, Looks = owner.Looks, Outfit = owner.Outfit }, new Vector3(0.6f, 0, -13), paths); us.Chosen = true; us.Mark(true); us.transform.localRotation = Quaternion.Euler(0, 172, 0); us.GetComponentInChildren<BoxCollider>().enabled = false; paths.ShutRound(us.Home, 0.9f);
            var walkers = new (string from, bool woman)[] { ("english", true), ("mexican", false), ("african_american", true), ("irish", false), ("chinese", false), ("german", true), ("scandinavian", false), ("mexican", true) };
            for (int i = 0; i < walkers.Length; i++) { folk.Add(One("Прохожий " + i, walkers[i].from, walkers[i].woman, Spot(), i * 67, i == 3)); waits.Add(1 + i * 1.7f); }
            for (int i = 0; i < 3; i++) One("Продавец " + i, new[] { "mexican", "english", "irish" }[i], i != 1, market + new Vector3((i - 1) * Stall + 2.35f, 0, -0.55f), 186 + i * 9);
            smith = One("Кузнец", "irish", false, forge + new Vector3(-0.8f, 0, -0.9f), 0, true);
            One("Старик", "english", false, bench + new Vector3(-0.4f, 0, -0.1f), 166).StartResting(new Rest { Kind = Rest.Way.Whittle, At = bench + new Vector3(-0.4f, 0, -0.1f), Turn = 166, Seat = 0.51f });
        }
        static readonly Vector3 bench = new Vector3(-7, 0, -13.6f);
        static Vector3 forge { get { var (_, at, turn) = System.Array.Find(sites, s => s.id == "smith"); return at + Quaternion.Euler(0, turn, 0) * Anvil; } }

        /// <summary>Small things that move by themselves: hens, flags on a string, washing, a smith at his anvil.</summary>
        void Alive()
        {
            for (int i = 0; i < 6; i++) Hen.Make(transform, i < 4 ? new Vector3(-15.5f + i * 0.9f, 0, -5.6f + i % 2 * 1.3f) : new Vector3(12.5f + i * 0.5f, 0, -20.4f), i, i + 1, paths.Free);
            var flags = new Sculpt(Kind.Leaf, 211); var rope = new Sculpt(Kind.Wood, 212); string[] paints = { "#B4493A", "#EFE2C2", "#4E6E8C" };
            void Line(Vector3 a, Vector3 b, float sag, int n, System.Action<Vector3, Vector3, int> hang)
            {
                var along = (b - a).normalized; Vector3 P(float k) => Vector3.Lerp(a, b, k) + Vector3.down * (sag * 4 * k * (1 - k));
                for (int i = 0; i < 16; i++) { Vector3 p = P(i / 16f), q = P((i + 1) / 16f); rope.Box(Matrix4x4.TRS((p + q) / 2, Quaternion.LookRotation(q - p), Vector3.one), new Vector3(0.025f, 0.025f, (q - p).magnitude), "#A08A62", 0, 0); }
                for (int i = 0; i < n; i++) hang(P((i + 0.5f) / n), along, i);
            }
            // Cloth hangs from its upper edge, the wind takes the lower one.
            void Cloth(Vector3 at, Vector3 along, float wide, float tall, string hex, float point) => flags.Net(Matrix4x4.identity, hex, 5, 4, false, (r, k) => at + along * ((k / 4f - 0.5f) * wide * Mathf.Lerp(1, 1 - point, r / 5f)) + Vector3.down * (tall * r / 5f), (p, c) => { c.a = Mathf.Clamp01((at.y - p.y) / tall) * 0.55f; return c; });
            Line(new Vector3(17.5f, 7.4f, 8.2f), new Vector3(1.6f, 3.9f, -5.3f), 1, 26, (p, along, i) => Cloth(p, along, 0.34f, 0.42f, paints[i % 3], 1));
            foreach (var (x, z) in new[] { (14.7f, 17.2f), (19.2f, 18.6f) }) rope.Box(Sculpt.At(x, 1.1f, z), new Vector3(0.1f, 2.2f, 0.1f), "#7A5A3C");
            Line(new Vector3(14.7f, 2.1f, 17.2f), new Vector3(19.2f, 2.1f, 18.6f), 0.14f, 5, (p, along, i) => Cloth(p, along, i % 2 == 0 ? 0.8f : 0.55f, i % 3 == 0 ? 1.1f : 0.75f, new[] { "#E9E2D2", "#8C4A3A", "#DCD3C0", "#5E7486", "#E4DCC8", "#B99F6E" }[i], 0.05f));
            flags.Put("Флажки и бельё", transform).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; rope.Put("Верёвки", transform);
            // A bench by the well.
            var seat = new Sculpt(Kind.Wood, 213); var turned = Matrix4x4.TRS(bench, Quaternion.Euler(0, -14, 0), Vector3.one); seat.Box(turned * Sculpt.At(0, 0.47f, 0), new Vector3(1.9f, 0.07f, 0.4f), "#8B6A48"); foreach (int s in new[] { -1, 1 }) seat.Box(turned * Sculpt.At(s * 0.7f, 0.22f, 0), new Vector3(0.09f, 0.44f, 0.34f), "#6E5139"); seat.Put("Лавочка", transform); paths.ShutBox(bench, 1, 0.3f);
        }

        void Smith(Walker w)
        {
            var anvil = forge;
            w.Do(anvil, 0.6f, 0.95f, "anvil", 9, () => { for (int i = 0; i < 2; i++) Bits.Throw(transform, At + anvil + Vector3.up * 1.15f, 3, i == 0 ? "#FFC25A" : "#FF8A3C", 0.022f); }, () => rest = 3);
        }
        Walker smith; float rest = 1;

        Vector3 Spot()
        {
            for (int i = 0; i < 60; i++) { var p = new Vector3(-16 + (float)rnd.NextDouble() * 32, 0, -21 + (float)rnd.NextDouble() * 28); if (paths.Free(p) && ToStreet(p.x, p.z) > 2.6f && Bare(p.x, p.z) < 1.5f && !folk.Exists(w => (w.Goal - p).magnitude < 2.2f)) return p; }
            return new Vector3(0, 0, 0);
        }

        void Update()
        {
            for (int i = 0; i < folk.Count; i++)
                if (!folk[i].Walks && (waits[i] -= Time.deltaTime) < 0) { waits[i] = 4 + (float)rnd.NextDouble() * 11; folk[i].Come(Spot()); }
            if (smith && !smith.AtChores && (rest -= Time.deltaTime) < 0) Smith(smith);
            for (int i = 0; i < swings.Count; i++) swings[i].localRotation = Quaternion.Euler(0, 90, 0) * Quaternion.Euler(Mathf.Sin(Time.time * (1.5f + i * 0.2f) + i) * 5 + Mathf.Sin(Time.time * 0.6f + i * 2) * 4, 0, 0);
            Tied();
            // The bell of the church rings once in five minutes, for a quarter of a minute.
            if (bell) { float ring = Mathf.Repeat(Time.time - 25, BellEvery), loud = ring > 16 ? 0 : Mathf.Clamp01(ring / 2) * Mathf.Clamp01((16 - ring) / 6), swing = Mathf.Sin(ring * 2.9f); bell.localRotation = Quaternion.Euler(0, 0, swing * 21 * loud); clapper.localRotation = Quaternion.Euler(0, 0, -Mathf.Sin(ring * 2.9f - 0.5f) * 15 * loud); }
            if ((puff -= Time.deltaTime) < 0) { puff = 0.5f; smoke++; for (int i = 0; i < chimneys.Count; i++) if (smoke % (i + 1) == 0) Bits.Smoke(transform, chimneys[i]); if (smoke % 4 == 0) Bits.Smoke(transform, new Vector3(17, High(17, 24) + 0.3f, 24)); }
        }

        /// <summary>From the dusk on the lamps of the streets and the windows burn.</summary>
        public void Dark(float dark)
        {
            bool on = dark > 0.06f; foreach (var n in nights) if (n.activeSelf != on) n.SetActive(on);
            Shader.SetGlobalFloat("_LanternPower", Mathf.Clamp01((dark - 0.05f) * 5) * 2.3f); Shader.SetGlobalFloat("_LanternCount", lights.Count); Shader.SetGlobalVectorArray("_Lanterns", lights.ToArray());
        }

        /// <summary>A lamp of iron and glass: hangs on a hook of a post or on a wall. The place is the middle of the glass.</summary>
        void Lamp1(Sculpt iron, Sculpt glass, Sculpt fire, Matrix4x4 m, float power)
        {
            iron.Round(m * Sculpt.At(0, -0.2f, 0), "#2E2C2A", 6, new Vector2(0, -0.03f), new Vector2(0.09f, -0.03f), new Vector2(0.11f, 0), new Vector2(0.11f, 0.02f), new Vector2(0, 0.02f)); iron.Round(m * Sculpt.At(0, 0.16f, 0), "#2E2C2A", 6, 1, true, null, 0, 360, new Vector2(0.15f, 0), new Vector2(0.15f, 0.02f), new Vector2(0.05f, 0.12f), new Vector2(0.05f, 0.16f), new Vector2(0, 0.18f));
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; iron.Box(m * Sculpt.At(Mathf.Sin(a) * 0.115f, -0.01f, Mathf.Cos(a) * 0.115f, 0, i * 60), new Vector3(0.014f, 0.37f, 0.014f), "#2E2C2A", 0, 0); }
            glass.Round(m * Sculpt.At(0, -0.18f, 0), "#8E9A90", 6, new Vector2(0.095f, 0), new Vector2(0.108f, 0.33f)); fire.Round(m * Sculpt.At(0, -0.185f, 0), "#FFC468", 6, new Vector2(0.1f, 0), new Vector2(0.113f, 0.335f));
            var at = At + m.MultiplyPoint3x4(Vector3.zero); lights.Add(new Vector4(at.x, at.y, at.z, power));
        }

        void Lanterns()
        {
            var iron = new Sculpt(Kind.Metal, 501); var glass = new Sculpt(Kind.Plain, 502); var fire = new Sculpt(Kind.Glow, 503); var wood = new Sculpt(Kind.Wood, 504);
            // Posts along the road and around the market, every one leans a little.
            foreach (var (x, z) in new[] { (-15.6f, -9.5f), (-14.6f, 2.6f), (-4.6f, 6.4f), (4.6f, 6.4f), (14.9f, 1.4f), (15.7f, -9.2f), (-8.7f, -10.6f), (8.4f, -10.4f), (-18.4f, -19.2f), (18.6f, -21.4f), (-27.2f, 10), (0.4f, -17.6f) })
            {
                var p = new Vector3(x, High(x, z), z); var to = market - p; var m = Matrix4x4.TRS(p, Quaternion.Euler(wood.R(-1.6f, 1.6f), Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, wood.R(-1.6f, 1.6f)), Vector3.one);
                wood.Box(m * Sculpt.At(0, 1.55f, 0), new Vector3(0.13f, 3.1f, 0.13f), wood.Pick("#5B4634", "#66503C", "#6E5139"), 0.008f, -1, Vector3.up); wood.Box(m * Sculpt.At(0, 2.9f, 0.3f), new Vector3(0.08f, 0.08f, 0.85f), "#5B4634", 0.004f); wood.Box(m * Sculpt.At(0, 2.66f, 0.21f, -45), new Vector3(0.06f, 0.06f, 0.56f), "#5B4634", 0.004f); iron.Box(m * Sculpt.At(0, 2.82f, 0.62f), new Vector3(0.014f, 0.1f, 0.014f), "#2E2C2A", 0, 0);
                Lamp1(iron, glass, fire, m * Sculpt.At(0, 2.45f, 0.62f), 1.25f); paths.ShutRound(new Vector3(x, 0, z), 0.4f);
            }
            // A lamp at every door, two by the gate of the church.
            foreach (var (id, at, turn) in sites) { if (id == "bank") continue; var b = PlotOf(id); var m = Matrix4x4.TRS(at, Quaternion.Euler(0, turn, 0), Vector3.one); float y = b.Porch == Porch.None ? 2.45f : b.Eave - 0.72f, side = b.Front == Front.Barn ? -2.25f : b.Porch == Porch.None ? 0.84f : -1; Lamp1(iron, glass, fire, m * Sculpt.At(side, y, b.Porch == Porch.None ? -0.42f : -1.5f), 0.95f); if (b.Porch == Porch.None) iron.Box(m * Sculpt.At(side, y + 0.34f, -0.27f), new Vector3(0.02f, 0.02f, 0.34f), "#2E2C2A", 0, 0); else iron.Box(m * Sculpt.At(side, y + 0.5f, -1.5f), new Vector3(0.012f, 0.4f, 0.012f), "#2E2C2A", 0, 0); }
            foreach (int s in new[] { -1, 1 }) Lamp1(iron, glass, fire, Matrix4x4.Translate(church) * Sculpt.At(s * 1.02f, 2.4f, -2.05f), 0.8f);
            { var (_, at, turn) = System.Array.Find(sites, q => q.id == "bank"); foreach (int s in new[] { -1, 1 }) { var p = At + at + Quaternion.Euler(0, turn, 0) * new Vector3(s * 3.1f, 2.4f, -2.2f); lights.Add(new Vector4(p.x, p.y, p.z, 0.95f)); } }
            iron.Put("Фонари", transform); glass.Put("Стёкла фонарей", transform); wood.Put("Столбы фонарей", transform); nights.Add(fire.Put("Огни фонарей", transform)); Dark(0);
        }

        /// <summary>A full sack of coarse cloth: heavy below, folds run up to the tied neck. None is like another.</summary>
        internal static void Bag(Sculpt cloth, Matrix4x4 m, float size, string hex)
        {
            float own = cloth.R(0, 50), fat = cloth.R(0.94f, 1.08f), lean = cloth.R(-0.05f, 0.05f), lean2 = cloth.R(-0.05f, 0.05f); const int rows = 22, sides = 30;
            (float y, float r)[] line = { (0, 0), (0.005f, 0.2f), (0.03f, 0.3f), (0.1f, 0.345f), (0.2f, 0.36f), (0.32f, 0.345f), (0.44f, 0.31f), (0.55f, 0.24f), (0.62f, 0.165f), (0.665f, 0.1f), (0.69f, 0.075f), (0.71f, 0.078f), (0.75f, 0.125f), (0.8f, 0.165f), (0.815f, 0.15f), (0.77f, 0.08f), (0.74f, 0) };
            (float y, float r) Line(float u) { float k = u * (line.Length - 1); int i = Mathf.Min((int)k, line.Length - 2); return (Mathf.Lerp(line[i].y, line[i + 1].y, k - i), Mathf.Lerp(line[i].r, line[i + 1].r, k - i)); }
            cloth.Net(m, hex, rows, sides, true, (i, k) =>
            {
                float u = i / (float)rows, a = k / (float)sides * 2 * Mathf.PI; var (y, r) = Line(u); float low = Mathf.Clamp01(1 - y / 0.2f), neck = Mathf.Clamp01((y - 0.3f) / 0.33f);
                r *= fat * (1 + 0.07f * Mathf.Sin(a * 2 + own) + 0.05f * Mathf.Sin(a * 3 + own * 1.7f + y * 6) + 0.17f * low * Mathf.Pow(Mathf.Abs(Mathf.Cos(a + own)), 6) + neck * (0.09f * Mathf.Cos(a * 9 + own) + 0.07f * Mathf.Cos(a * 14 + own * 2)) - 0.035f * (1 - neck) * Mathf.Max(0, Mathf.Sin(y * 30 + a * 2 + own)));
                return new Vector3(Mathf.Sin(a) * r + lean * y * y * 2, y * (1 + 0.03f * Mathf.Sin(a + own)), Mathf.Cos(a) * r + lean2 * y * y * 2) * size;
            }, (p, c) => { float y = p.y / size, q = Mathf.PerlinNoise(p.x / size * 5 + own, y * 5 + own); var t = Sculpt.Tone(c, (0.74f + 0.5f * q) * (y < 0.08f ? 0.7f : 1) * (y > 0.6f && y < 0.73f ? 0.72f : 1)); t.a = 0; return t; });
            cloth.Net(m * Matrix4x4.Translate(new Vector3(lean * 0.9f, 0.69f, lean2 * 0.9f) * size), "#8A6A40", 16, 5, true, (i, k) => { float a = i / 16f * 2 * Mathf.PI, q = -k / 5f * 2 * Mathf.PI, r = 0.088f + 0.016f * Mathf.Cos(q); return new Vector3(Mathf.Sin(a) * r, 0.016f * Mathf.Sin(q) + 0.008f * Mathf.Sin(a * 2), Mathf.Cos(a) * r) * size; });
        }
    }
}
