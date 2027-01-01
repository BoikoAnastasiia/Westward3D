using System.Collections.Generic;
using UnityEngine;
using Westward.Rules;

namespace Westward
{
    /// <summary>
    /// The town behind the signpost: a small living picture far from the yard. Nobody is sent there, a press on a house opens its shop.
    /// The houses look at the street, the list of shops and wares is in data/design/town.json.
    /// </summary>
    public class Town : MonoBehaviour
    {
        public static readonly Vector3 At = new Vector3(0, 0, 600);
        public readonly List<Place> Places = new List<Place>();
        readonly Paths paths = new Paths();
        readonly List<Walker> folk = new List<Walker>();
        readonly List<float> waits = new List<float>();
        readonly List<Light> lamps = new List<Light>();
        System.Random rnd;
        float puff;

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

        public static Town Build(Market market, LookTables looks, System.Random rnd)
        {
            var g = new GameObject("Город"); g.transform.position = At; var t = g.AddComponent<Town>(); t.rnd = rnd;
            Land.Ground("Земля города", g.transform, -120, 120, -90, 130, 1, (x, z) => (High(x, z), new Vector4(ToStreet(x, z), 60, Mathf.Max(Mathf.Abs(x) - 27, Mathf.Max(z - 9, -z - 15)) * 0.5f, 0.75f)));
            t.Houses(market); t.Around(); t.Folk(looks);
            g.SetActive(false);
            return t;
        }

        void Houses(Market market)
        {
            foreach (var shop in market.shops)
                switch (shop.id)
                {
                    case "mason": House(shop, new Vector3(-20.6f, 0, 8), 0, 7.2f, 3.5f, "#A9998A", "#6E5139", 0); break;
                    case "smith": House(shop, new Vector3(-10.9f, 0, 8), 0, 8, 3.6f, "#7A5A3C", "#4B3A2C", 1); break;
                    case "saloon": House(shop, new Vector3(0, 0, 8.3f), 0, 10, 6.4f, "#A8503A", "#EAD9B4", 2); break;
                    case "grocery": House(shop, new Vector3(10.7f, 0, 8), 0, 8.4f, 3.9f, "#8FA07C", "#EFE2C2", 1); break;
                    case "guns": House(shop, new Vector3(20.3f, 0, 8), 0, 7.4f, 3.7f, "#5E7486", "#E4D8BE", 0); break;
                    case "carpenter": House(shop, new Vector3(-22.4f, 0, -6.6f), -66, 7.6f, 3.5f, "#C79E68", "#7A5A3C", 1); break;
                    case "tanner": House(shop, new Vector3(-22.4f, 0, -16.2f), -72, 7, 3.3f, "#8A6238", "#D8C39A", 0); break;
                    case "chemist": House(shop, new Vector3(22.4f, 0, -6.4f), 62, 7, 3.7f, "#D9CDB2", "#5B7A6A", 2); break;
                    case "bank": House(shop, new Vector3(22.4f, 0, -15.8f), 66, 7.6f, 4.3f, "#9C4B36", "#D9CDB8", 3); break;
                    case "market": Stalls(shop, new Vector3(7.4f, 0, -7)); break;
                }
        }

        static Material Picture(string icon)
        {
            var m = new Material(Resources.Load<Material>("Look/Sign")); m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Icons/" + icon)); return m;
        }

        /// <summary>A board house with a false front, a porch and a picture over the door. The front looks to -z of the group.</summary>
        void House(Shop shop, Vector3 at, float turn, float w, float h, string colour, string trim, int front)
        {
            var g = Shapes.Group(shop.name, transform, at, turn); const float deep = 7; bool brick = shop.id == "bank", tall = shop.id == "saloon", stone = shop.id == "mason";
            int seed = shop.id.Length * 31 + (int)w; var wood = new Sculpt(Kind.Wood, seed); var wall = new Sculpt(brick ? Kind.Brick : stone ? Kind.Rubble : Kind.Wood, seed + 1); var dark = new Sculpt(Kind.Plain, seed + 2);
            float top = h + (front == 2 ? 1.9f : 1.5f);
            // Boards of the walls one over another, so the sun catches every edge.
            if (brick || stone) { wall.Box(Sculpt.At(0, h / 2, deep / 2), new Vector3(w, h, deep), colour); wall.Box(Sculpt.At(0, top / 2, 0.05f), new Vector3(w + 0.2f, top, 0.36f), colour); }
            else
            {
                dark.Box(Sculpt.At(0, h / 2, deep / 2), new Vector3(w - 0.1f, h, deep - 0.1f), "#3A2A20");
                for (float y = 0.15f; y < h; y += 0.3f) { string c = wall.R(0, 1) < 0.12f ? "#857B6D" : colour; foreach (int s in new[] { -1, 1 }) wall.Box(Sculpt.At(s * w / 2, y, deep / 2, 0, 0, s * 5), new Vector3(0.05f, 0.33f, deep), c, 0.004f); wall.Box(Sculpt.At(0, y, deep), new Vector3(w, 0.33f, 0.05f), colour); }
                for (float y = 0.15f; y < top; y += 0.3f) wall.Box(Sculpt.At(0, y, 0, 5), new Vector3(w + 0.2f, 0.33f, 0.07f), wall.R(0, 1) < 0.1f ? "#938877" : colour, 0.004f, -1, Vector3.right);
            }
            foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * (w / 2 + 0.06f), top / 2, -0.05f), new Vector3(0.24f, top, 0.26f), trim);
            wood.Box(Sculpt.At(0, top + 0.05f, -0.1f), new Vector3(w + 0.7f, 0.24f, 0.5f), trim); wood.Box(Sculpt.At(0, top - 0.16f, -0.08f), new Vector3(w + 0.4f, 0.14f, 0.32f), trim);
            if (front >= 1) { wall.Box(Sculpt.At(0, top + 0.5f, -0.02f), new Vector3(w * 0.52f, 0.8f, 0.14f), colour, 0, -1, Vector3.right); wood.Box(Sculpt.At(0, top + 0.95f, -0.08f), new Vector3(w * 0.52f + 0.4f, 0.18f, 0.4f), trim); }
            if (front == 2) for (float x = -w / 2 + 0.4f; x < w / 2; x += 0.55f) wood.Box(Sculpt.At(x, top - 0.34f, -0.16f), new Vector3(0.13f, 0.26f, 0.2f), trim);
            // A shingle roof behind the front.
            foreach (int s in new[] { -1, 1 })
                for (float k = 0; k < 1; k += 0.125f)
                    for (float z = 0.5f; z < deep + 0.3f; z += 0.42f) { float x = s * Mathf.Lerp(w / 2 + 0.35f, 0.05f, k + 0.06f), y = h + Mathf.Lerp(-0.1f, 1.05f, k + 0.06f); wood.Box(Sculpt.At(x, y, z, 0, 0, -s * 15.5f + wood.R(-1.5f, 1.5f)), new Vector3(w / 2 / 8 * 1.5f, 0.05f, 0.4f), wood.Pick("#6E5139", "#7A6650", "#5F4A38", "#857B6D"), 0.01f, 0, Vector3.right); }
            for (int k = 0; k < 5; k++) wall.Box(Sculpt.At(0, h + 0.08f + k * 0.18f, deep - 0.05f), new Vector3(w * (0.9f - k * 0.19f), 0.19f, 0.06f), colour, 0, -1, Vector3.right);
            // The porch.
            const float out1 = 2.1f; float eave = 2.95f;
            for (float z = -0.12f; z > -out1; z -= 0.24f) wood.Box(Sculpt.At(0, 0.2f, z), new Vector3(w + 0.1f, 0.1f, 0.225f), wood.Pick("#8B6A48", "#9A7A55", "#7F6448"), 0.006f, -1, Vector3.right);
            wood.Box(Sculpt.At(0, 0.1f, -out1 + 0.05f), new Vector3(w, 0.2f, 0.1f), "#6E5139"); wood.Box(Sculpt.At(0, 0.08f, -out1 - 0.2f), new Vector3(1.9f, 0.14f, 0.4f), "#8B6A48");
            int posts = w > 7.5f ? 4 : 3; for (int i = 0; i < posts; i++) { float x = Mathf.Lerp(-w / 2 + 0.15f, w / 2 - 0.15f, i / (posts - 1f)); if (posts == 3 && i == 1) x = 1.35f; wood.Box(Sculpt.At(x, 1.5f, -out1 + 0.15f), new Vector3(0.15f, 2.6f, 0.15f), trim); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(x + s * 0.22f, 2.58f, -out1 + 0.15f, 0, 0, s * 45), new Vector3(0.07f, 0.55f, 0.07f), trim); }
            for (float x = -w / 2; x <= w / 2 + 0.05f; x += 0.4f) wood.Box(Sculpt.At(x, eave + 0.1f, -out1 / 2 - 0.05f, -11), new Vector3(0.38f, 0.06f, out1 + 0.45f), wood.Pick("#7A6650", "#6E5139", "#857B6D"), 0.008f, -1, Vector3.forward);
            wood.Box(Sculpt.At(0, eave - 0.17f, -out1 + 0.15f), new Vector3(w + 0.1f, 0.16f, 0.16f), trim);
            // The door and the windows.
            void Window(float x, float y, float ww, float hh) { dark.Box(Sculpt.At(x, y, -0.085f), new Vector3(ww, hh, 0.03f), "#33424A"); foreach (int s in new[] { -1, 1 }) { wood.Box(Sculpt.At(x + s * ww / 2, y, -0.12f), new Vector3(0.1f, hh + 0.2f, 0.12f), trim); wood.Box(Sculpt.At(x, y + s * hh / 2, -0.12f), new Vector3(ww + 0.25f, 0.1f, s < 0 ? 0.2f : 0.12f), trim); } wood.Box(Sculpt.At(x, y, -0.11f), new Vector3(0.05f, hh, 0.05f), trim); wood.Box(Sculpt.At(x, y, -0.11f), new Vector3(ww, 0.05f, 0.05f), trim); }
            dark.Box(Sculpt.At(0, 1.32f, -0.08f), new Vector3(1.15f, 2.15f, 0.06f), "#2A1E18"); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(s * 0.64f, 1.35f, -0.12f), new Vector3(0.14f, 2.3f, 0.14f), trim); wood.Box(Sculpt.At(0, 2.48f, -0.12f), new Vector3(1.5f, 0.16f, 0.16f), trim);
            if (tall) { foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 5; i++) wood.Box(Sculpt.At(s * 0.3f, 0.95f + i * 0.2f, -0.2f, 24, 0, 0), new Vector3(0.5f, 0.17f, 0.03f), "#8B5A34", 0, -1, Vector3.right); }
            else if (front == 1) wood.Box(Sculpt.At(-0.45f, 1.32f, -0.5f, 0, 65), new Vector3(1.05f, 2.1f, 0.07f), trim);
            else { wood.Box(Sculpt.At(0, 1.32f, -0.12f), new Vector3(1.05f, 2.1f, 0.06f), trim); wood.Box(Sculpt.At(0, 1.75f, -0.155f), new Vector3(0.6f, 0.75f, 0.03f), colour); }
            float side = w / 4 + 0.35f; foreach (int s in new[] { -1, 1 }) Window(s * side, 1.65f, w / 2 - 1.75f, 1.3f);
            if (tall)
            {
                foreach (float x in new[] { -3.2f, 0, 3.2f }) Window(x, 4.95f, 1.1f, 1.5f);
                for (float x = -w / 2; x <= w / 2 + 0.05f; x += 0.28f) wood.Box(Sculpt.At(x, 3.75f, -out1 + 0.05f), new Vector3(0.06f, 0.75f, 0.06f), trim); wood.Box(Sculpt.At(0, 4.15f, -out1 + 0.05f), new Vector3(w + 0.1f, 0.1f, 0.12f), trim);
            }
            // The sign: a light board with a picture of the goods.
            float sign = tall ? 7.1f : h + 0.55f; wood.Box(Sculpt.At(0, sign, -0.16f), new Vector3(Mathf.Min(w * 0.62f, 4.8f), 1.12f, 0.08f), "#D8C39A", 0, -1, Vector3.right); foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(0, sign + s * 0.58f, -0.18f), new Vector3(Mathf.Min(w * 0.62f, 4.8f) + 0.14f, 0.09f, 0.12f), trim == "#EAD9B4" ? "#6E3A28" : trim);
            string[] icons = shop.id switch { "mason" => new[] { "brick", "stone" }, "smith" => new[] { "nails", "metal" }, "saloon" => new[] { "whiskey", "money", "whiskey" }, "grocery" => new[] { "food", "flour" }, "guns" => new[] { "revolver", "knife" }, "carpenter" => new[] { "board", "wood" }, "tanner" => new[] { "hide", "leather" }, "chemist" => new[] { "antidote", "medkit" }, _ => new[] { "money", "money" } };
            for (int i = 0; i < icons.Length; i++)
            {
                var q = new GameObject("Вывеска", typeof(MeshFilter), typeof(MeshRenderer)); q.transform.SetParent(g, false); q.transform.localPosition = new Vector3((i - (icons.Length - 1) / 2f) * 1.25f, sign, -0.215f); q.transform.localScale = Vector3.one * 0.98f;
                q.GetComponent<MeshFilter>().sharedMesh = Square; q.GetComponent<Renderer>().sharedMaterial = Picture(icons[i]);
            }
            wood.Put("Дом", g); wall.Put("Стены", g); dark.Put("Тень", g);
            Wares(shop.id, g, w, h);
            var lamp = Shapes.Group("Фонарь", g, new Vector3(0, 2.4f, -1.3f)).gameObject.AddComponent<Light>(); lamp.type = LightType.Point; lamp.range = 9; lamp.color = Shapes.Hex("#FFB45E"); lamp.intensity = 0; lamps.Add(lamp);
            Register(shop, Place.Add(g, shop.name, new Vector3(0, top / 2, deep / 2 - 0.6f), new Vector3(w + 0.6f, top, deep + 2.8f)), top + (front >= 1 ? 1.5f : 0.6f));
            var middle = Quaternion.Euler(0, turn, 0) * new Vector3(0, 0, deep / 2 - 0.9f) + at; bool turned = Mathf.Abs(turn) > 45; if (turned) paths.ShutRound(middle, 5.2f); else paths.ShutBox(middle, w / 2, deep / 2 + 1.3f);
        }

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
            wood.Put("Прилавки", g); cloth.Put("Навесы", g); food.Put("Овощи", g); leaf.Put("Ботва", g);
            Shapes.Thing("Crate", g, new Vector3(-6.2f, 0, 0.3f), 24, 1.2f); Shapes.Thing("Barrel2", g, new Vector3(6.1f, 0, 0.5f), 24, 1.1f);
            Register(shop, Place.Add(g, shop.name, new Vector3(0, 1.3f, 0), new Vector3(12, 2.7f, 3)), 3.1f); paths.ShutBox(at, 6.3f, 1.5f);
        }

        void Around()
        {
            var t = transform; float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a); Vector3 On(float x, float z) => new Vector3(x, High(x, z), z);
            foreach (var (x, z, big, turn) in new[] { (-52f, 52f, 2.4f, 190f), (2, 66, 2.8f, 4), (54, 54, 2.5f, 25), (-84, 18, 2.2f, 80), (86, 16, 2.3f, 250), (-78, -34, 1.5f, 120), (80, -36, 1.6f, 60) }) Shapes.Thing("Cliff", t, new Vector3(x, High(x, z) - 2.9f * big, z), turn, big);
            for (int i = 0, n = 0; i < 400 && n < 46; i++)
            {
                float x = R(-74, 74), z = R(-46, 44); if (Mathf.Abs(x) < 36 && z < 18 && z > -27 || Mathf.Abs(ToStreet(x, z)) < 4) continue;
                n++; int k = rnd.Next(10); var at = On(x, z); if (k < 3) Plants.Cottonwood(t, at, R(0.85f, 1.15f), n); else if (k < 6) Plants.Juniper(t, at, R(0.9f, 1.3f), n); else if (k < 8) Plants.Pine(t, at, R(0.8f, 1.05f), n); else Plants.Aspen(t, at, R(0.9f, 1.1f), n);
            }
            Plants.Cottonwood(t, On(-13, -18.5f), 1, 3); Plants.Cottonwood(t, On(14.6f, -19), 0.9f, 5); Plants.Juniper(t, On(-9.5f, -14.5f), 1, 2);
            for (int i = 0; i < 90; i++) { float x = R(-46, 46), z = R(-32, 28); if (Mathf.Abs(ToStreet(x, z)) < 3 || Mathf.Abs(x) < 33 && z > -24 && z < 16) continue; Plants.Bush(t, On(x, z), R(0.6f, 1.1f), i); }
            var grass = new Sculpt(Kind.Leaf, 95); for (int i = 0; i < 1500; i++) { float x = R(-44, 44), z = R(-34, 30); if (Mathf.Abs(ToStreet(x, z)) < 2.6f || Mathf.Abs(x) < 31 && z > -17 && z < 16) continue; Plants.Grass(grass, On(x, z), R(0.7f, 1.2f), 5, i % 3 == 0); } grass.Put("Трава", t);
            // The well in the middle and rails for the horses.
            var stone = new Sculpt(Kind.Rubble, 96); var wood = new Sculpt(Kind.Wood, 97); var well = new Vector3(-4.6f, 0, -3.2f);
            for (int y = 0; y < 3; y++) for (int i = 0; i < 12; i++) stone.Box(Matrix4x4.Translate(well) * Matrix4x4.Rotate(Quaternion.Euler(0, i * 30 + y * 15, 0)) * Sculpt.At(0, 0.16f + y * 0.3f, 0.95f), new Vector3(0.52f, 0.29f, 0.34f), stone.Pick("#9A8F82", "#8F857A", "#A79C8E"), 0.03f);
            foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(well.x + s * 1.05f, 1.25f, well.z), new Vector3(0.14f, 2.5f, 0.14f), "#7A5A3C"); wood.Post(Sculpt.At(well.x, 1.9f, well.z, 0, 0, 90), 0.09f, 2.1f, "#8A6238");
            for (int i = 0; i < 7; i++) foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(well.x - 1.32f + i * 0.44f, 2.62f, well.z + s * 0.4f, s * 36), new Vector3(0.42f, 0.05f, 1), wood.Pick("#7A6650", "#6E5139", "#857B6D"), 0.01f);
            foreach (float x in new[] { -11f, 10.5f }) { foreach (int s in new[] { -1, 1 }) wood.Box(Sculpt.At(x + s * 1.5f, 0.55f, 5.2f), new Vector3(0.13f, 1.1f, 0.13f), "#6E5139"); wood.Post(Sculpt.At(x, 1, 5.2f, 0, 0, 90), 0.06f, 3.2f, "#8A6238"); paths.ShutBox(new Vector3(x, 0, 5.2f), 1.6f, 0.1f); }
            stone.Put("Колодец", t); wood.Put("Дерево", t); paths.ShutRound(well, 1.4f); Shapes.Thing("Bucket", t, well + new Vector3(0.5f, 0.95f, -0.8f), 20, 0.7f);
        }

        /// <summary>A few people who stroll from door to door.</summary>
        void Folk(LookTables looks)
        {
            string[] from = { "english", "mexican", "african_american", "irish", "chinese", "german", "scandinavian" }; var seen = new List<Looks>();
            for (int i = 0; i < 7; i++)
            {
                var l = Looks.Roll(looks, rnd, from[i], i == 2 || i == 5, seen); seen.Add(l);
                var w = Walker.Make(transform, new Person { Name = "Прохожий " + i, Looks = l, Outfit = new Outfit { Tough = i == 3 } }, Spot(), paths); w.Chosen = true; folk.Add(w); waits.Add(1 + i * 1.7f); w.transform.localRotation = Quaternion.Euler(0, i * 67, 0); w.GetComponentInChildren<BoxCollider>().enabled = false;
            }
        }

        Vector3 Spot()
        {
            for (int i = 0; i < 60; i++) { var p = new Vector3(-21 + (float)rnd.NextDouble() * 42, 0, -13 + (float)rnd.NextDouble() * 18); if (paths.Free(p) && !folk.Exists(w => (w.Goal - p).magnitude < 2.2f)) return p; }
            return new Vector3(0, 0, 0);
        }

        void Update()
        {
            for (int i = 0; i < folk.Count; i++)
                if (!folk[i].Walks && (waits[i] -= Time.deltaTime) < 0) { waits[i] = 4 + (float)rnd.NextDouble() * 11; folk[i].Come(Spot()); }
            if ((puff -= Time.deltaTime) < 0) { puff = 0.5f; Bits.Smoke(transform, new Vector3(-13.3f, 6.4f, 12)); }
        }

        public void Dark(float dark) { foreach (var l in lamps) l.intensity = dark * 16; }
    }
}
