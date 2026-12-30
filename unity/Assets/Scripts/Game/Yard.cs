using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>Builds the rough yard. x grows to the east, z to the north, one unit is a metre as on RANCH_PLAN.</summary>
    public class Yard : MonoBehaviour
    {
        public readonly List<Place> Places = new List<Place>();
        public Place Well { get; private set; }
        public Vector3 BarrelSpot => new Vector3(-5.5f, 0, 3.4f);

        Transform wellSite, wellHole, wellStones, wellTop;

        public void Build()
        {
            var t = transform;
            Shapes.Make(PrimitiveType.Cube, t, new Vector3(0, -0.5f, 5), new Vector3(150, 1, 130), "#C9A66B", true).name = "Земля";
            Shapes.Lump(t, new Vector3(1, 0, -1), 15.6f, 15.4f, 0.012f, "#D8B981", 5, 0.05f, 44);
            Path(new Vector3(11, 0, 1), new Vector3(12, 0, 8), new Vector3(12, 0, 22), new Vector3(14.6f, 0, 28));
            Path(new Vector3(0, 0, -8), new Vector3(0.6f, 0, -16), new Vector3(-1, 0, -30), new Vector3(1, 0, -46));
            Path(new Vector3(-10, 0, -2), new Vector3(-19, 0, -2.6f), new Vector3(-40, 0, -2.6f));
            House(); Porch(); Barrels(); Spring(); WellSite(); Outside(); OldFence(); Greenery();
        }

        void Path(params Vector3[] way) => Shapes.Band(transform, 0.016f, 2.1f, "#D8B981", way);

        Place Register(Place p, float label, string job, bool away, params Vector3[] way)
        {
            p.LabelHeight = label; p.Away = away; p.Way = way; p.Job = job;
            Places.Add(p);
            return p;
        }

        /// <summary>The same post everywhere, the board points at the place.</summary>
        Transform Sign(string name, Vector3 at, Vector3 to)
        {
            var g = Shapes.Group(name, transform, at);
            var way = to - at;
            var s = Shapes.Group("Указатель", g, Vector3.zero, -Mathf.Atan2(way.z, way.x) * Mathf.Rad2Deg);
            Shapes.Post(s, new Vector3(0, 1, 0), 0.2f, 2, "#7A5A3C");
            Shapes.Lump(s, Vector3.zero, 0.45f, 0.25f, 0.22f, "#9A8F82", 3);
            var board = Shapes.Group("Доска", s, new Vector3(0.35f, 1.62f, 0)); board.localRotation = Quaternion.Euler(0, 0, -3);
            Shapes.Box(board, Vector3.zero, new Vector3(1.5f, 0.46f, 0.12f), "#B58A56");
            Shapes.Box(board, new Vector3(0.75f, 0, 0), new Vector3(0.325f, 0.325f, 0.118f), "#B58A56").transform.localRotation = Quaternion.Euler(0, 0, 45);
            foreach (float y in new[] { -0.1f, 0.1f }) Shapes.Box(board, new Vector3(0, y, 0), new Vector3(1.2f, 0.035f, 0.13f), "#8A6238");
            Tuft(g, new Vector3(0.4f, 0, -0.3f), 0.9f, name.Length);
            return g;
        }

        public static void Tuft(Transform on, Vector3 at, float size, int seed)
        {
            var rnd = new System.Random(seed);
            for (int i = 0; i < 4; i++)
            {
                var blade = Shapes.Cone(on, at + new Vector3(((float)rnd.NextDouble() - 0.5f) * 0.3f, 0, ((float)rnd.NextDouble() - 0.5f) * 0.3f) * size,
                    0.07f * size, (0.4f + (float)rnd.NextDouble() * 0.35f) * size, i % 2 == 0 ? "#A79A55" : "#8B8F4C", 3);
                blade.transform.localRotation = Quaternion.Euler(rnd.Next(-22, 23), rnd.Next(0, 180), rnd.Next(-22, 23));
            }
        }

        void House()
        {
            var h = Shapes.Group("Дом", transform, new Vector3(0, 0, 12.5f));
            const string brick = "#A85F43", dark = "#7A4431", plank = "#8B6A48", glass = "#33424A";
            const float w = 18, d = 13, high = 3.5f, ridge = 3.7f;
            Shapes.Box(h, new Vector3(0, 0.15f, 0), new Vector3(w + 0.5f, 0.3f, d + 0.5f), "#8F857A");
            Shapes.Box(h, new Vector3(0, high / 2, 0), new Vector3(w, high, d), brick);
            Shapes.Gable(h, new Vector3(-w / 2 + 0.15f, high, 0), 0.3f, d, ridge, brick);
            Shapes.Gable(h, new Vector3(w / 2 - 0.15f, high, 0), 0.3f, d, ridge, brick);
            float slope = Mathf.Atan2(ridge, d / 2) * Mathf.Rad2Deg, len = Mathf.Sqrt(ridge * ridge + d * d / 4) + 0.7f;
            foreach (int s in new[] { -1, 1 })
            {
                var side = Shapes.Group("Скат", h, new Vector3(0, high + ridge / 2 - 0.1f, s * (d / 4 + 0.15f)));
                side.localRotation = Quaternion.Euler(s * slope, 0, 0);
                Shapes.Box(side, Vector3.zero, new Vector3(w + 1, 0.18f, len), "#6E5139");
                for (int i = 0; i < 11; i++)
                    Shapes.Box(side, new Vector3(-9 + i * 1.8f, 0.11f, 0), new Vector3(0.12f, 0.06f, len), "#59412E");
                if (s < 0)
                {
                    Shapes.Box(side, new Vector3(3.6f, 0.12f, -0.6f), new Vector3(1.6f, 0.08f, 1.3f), "#2D2420");
                    var patch = Shapes.Box(side, new Vector3(-4.5f, 0.17f, 0.4f), new Vector3(1.9f, 0.08f, 1.1f), "#B08A5A");
                    patch.transform.localRotation = Quaternion.Euler(0, 11, 0);
                }
            }
            Shapes.Box(h, new Vector3(5.4f, 6.6f, 1.8f), new Vector3(1.1f, 3, 1.1f), dark);
            Shapes.Box(h, new Vector3(5.4f, 8.2f, 1.8f), new Vector3(1.4f, 0.2f, 1.4f), "#8F857A");
            Shapes.Box(h, new Vector3(0, 1.3f, -d / 2 - 0.05f), new Vector3(1.3f, 2.3f, 0.12f), "#5B3B26");
            Shapes.Ball(h, new Vector3(0.45f, 1.3f, -d / 2 - 0.15f), Vector3.one * 0.12f, "#D9B24A");
            foreach (float x in new[] { -7.2f, -4, 4, 7.2f })
            {
                Shapes.Box(h, new Vector3(x, 1.8f, -d / 2 - 0.03f), new Vector3(1.9f, 1.5f, 0.1f), plank);
                Shapes.Box(h, new Vector3(x, 1.8f, -d / 2 - 0.07f), new Vector3(1.6f, 1.2f, 0.1f), glass);
                Shapes.Box(h, new Vector3(x, 1.8f, -d / 2 - 0.1f), new Vector3(0.08f, 1.2f, 0.1f), plank);
            }
            foreach (int s in new[] { -1, 1 })
                foreach (float z in new[] { -3.2f, 3 })
                {
                    Shapes.Box(h, new Vector3(s * (w / 2 + 0.03f), 1.8f, z), new Vector3(0.1f, 1.5f, 1.9f), plank);
                    Shapes.Box(h, new Vector3(s * (w / 2 + 0.07f), 1.8f, z), new Vector3(0.1f, 1.2f, 1.6f), glass);
                    Shapes.Box(h, new Vector3(s * (w / 2 + 0.1f), 1.8f, z), new Vector3(0.1f, 1.2f, 0.08f), plank);
                }
            Shapes.Box(h, new Vector3(0, 0.2f, -d / 2 - 1.1f), new Vector3(5, 0.25f, 2.1f), plank);
            foreach (float x in new[] { -2.3f, 2.3f }) Shapes.Box(h, new Vector3(x, 1.45f, -d / 2 - 2), new Vector3(0.18f, 2.5f, 0.18f), plank);
            var porch = Shapes.Box(h, new Vector3(0, 2.8f, -d / 2 - 1.1f), new Vector3(5.5f, 0.14f, 2.6f), "#6E5139");
            porch.transform.localRotation = Quaternion.Euler(-9, 0, 0);
        }

        /// <summary>Only for looks, water has no upper limit.</summary>
        void Barrels()
        {
            var b = Shapes.Group("Бочки", transform, new Vector3(-5.5f, 0, 4.9f));
            foreach (float x in new[] { -0.65f, 0.65f })
            {
                Shapes.Post(b, new Vector3(x, 0.6f, 0), 1.05f, 1.2f, "#8B6A48");
                foreach (float y in new[] { 0.25f, 0.95f }) Shapes.Post(b, new Vector3(x, y, 0), 1.1f, 0.09f, "#4B4B4B");
                Shapes.Post(b, new Vector3(x, 1.22f, 0), 1.0f, 0.06f, "#B08A5A");
                Shapes.Box(b, new Vector3(x, 1.28f, 0), new Vector3(0.8f, 0.06f, 0.12f), "#8B6A48");
            }
        }

        void Spring()
        {
            var s = Shapes.Group("Родник", transform, new Vector3(15, 0, 30));
            Shapes.Post(s, new Vector3(0, 0.02f, 0), 4.6f, 0.04f, "#7F9A5A");
            Shapes.Post(s, new Vector3(0, 0.05f, 0), 3.2f, 0.04f, "#5BA6C4");
            var rnd = new System.Random(4);
            for (int i = 0; i < 11; i++)
            {
                float a = i * Mathf.PI * 2 / 11, k = 0.5f + (float)rnd.NextDouble() * 0.5f;
                if (i == 8) continue;
                Shapes.Ball(s, new Vector3(Mathf.Cos(a) * 1.8f, 0.1f, Mathf.Sin(a) * 1.8f), new Vector3(k, k * 0.7f, k), "#9A8F82");
            }
            var sign = Sign("Родник", new Vector3(17.6f, 0, 26.6f), new Vector3(15.6f, 0, 29));
            var p = Register(Place.Add(sign, "Родник", new Vector3(0, 1.1f, 0), new Vector3(2.4f, 2.4f, 2.4f), 1.3f), 2.5f, "water", false,
                new Vector3(12, 0, 2), new Vector3(12, 0, 22), new Vector3(14.1f, 0, 27.2f));
            p.Also(new Vector3(-2.6f, 0.5f, 3.4f), new Vector3(5, 1.4f, 5));
        }

        void WellSite()
        {
            wellSite = Shapes.Group("Колодец", transform, new Vector3(15, 0, 3));
            foreach (var c in new[] { new Vector3(-1.4f, 0, -1.4f), new Vector3(1.4f, 0, -1.4f), new Vector3(-1.4f, 0, 1.4f), new Vector3(1.4f, 0, 1.4f) })
                Shapes.Post(wellSite, c + Vector3.up * 0.35f, 0.1f, 0.7f, "#8B6A48");
            wellHole = Shapes.Group("Яма", wellSite, Vector3.zero);
            Shapes.Post(wellHole, new Vector3(0, 0.03f, 0), 2, 0.05f, "#3A2A1C");
            Shapes.Ball(wellHole, new Vector3(2.3f, 0, 0.6f), new Vector3(2.2f, 1.6f, 2), "#9C7644");
            wellStones = Shapes.Group("Стенки", wellSite, Vector3.zero);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 12; i++)
                {
                    float a = (i + row * 0.5f) * Mathf.PI / 6;
                    var stone = Shapes.Box(wellStones, new Vector3(Mathf.Cos(a), 0.2f + row * 0.32f, Mathf.Sin(a)), new Vector3(0.36f, 0.3f, 0.52f), row == 1 ? "#A79C8E" : "#93897C");
                    stone.transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
                }
            wellTop = Shapes.Group("Ворот и крышка", wellSite, Vector3.zero);
            foreach (float x in new[] { -1.15f, 1.15f }) Shapes.Box(wellTop, new Vector3(x, 1.3f, 0), new Vector3(0.16f, 2.6f, 0.16f), "#8B6A48");
            Shapes.Post(wellTop, new Vector3(0, 2.05f, 0), 0.26f, 2.3f, "#6E5139").transform.localRotation = Quaternion.Euler(0, 0, 90);
            foreach (int s in new[] { -1, 1 })
                Shapes.Box(wellTop, new Vector3(0, 2.85f, s * 0.5f), new Vector3(2.9f, 0.1f, 1.25f), "#6E5139").transform.localRotation = Quaternion.Euler(s * 30, 0, 0);
            Shapes.Post(wellTop, new Vector3(0, 1.12f, 0), 1.9f, 0.1f, "#B08A5A");
            Shapes.Post(wellTop, new Vector3(0.3f, 1.35f, 0.2f), 0.4f, 0.4f, "#8B6A48");
            Well = Register(Place.Add(wellSite, "Место для постройки", new Vector3(0, 1.2f, 0), new Vector3(3.6f, 2.6f, 3.6f), 2.3f), 3.4f, null, false);
            ShowWell(0, false);
        }

        /// <summary>0 nothing yet, 1 the hole, 2 stones on clay; built adds the lid.</summary>
        public void ShowWell(int stage, bool built)
        {
            wellHole.gameObject.SetActive(!built && stage > 0);
            wellStones.gameObject.SetActive(built || stage > 1);
            wellTop.gameObject.SetActive(built);
            Well.Title = built ? "Колодец" : "Место для постройки";
        }

        void Outside()
        {
            var body = new Vector3(0, 1.1f, 0); var size = new Vector3(2.4f, 2.4f, 2.4f);
            // Forest: a clearing with a stump and logs, then the trees.
            var forest = Register(Place.Add(Sign("Лес", new Vector3(-17.4f, 0, -0.6f), new Vector3(-24, 0, -0.6f)), "Лес", body, size, 1.3f), 2.5f, "forest", true,
                new Vector3(-12, 0, -2.4f), new Vector3(-19, 0, -2.6f), new Vector3(-33, 0, -2.6f));
            forest.Also(new Vector3(-8.5f, 2, 0), new Vector3(9, 4, 14));
            Shapes.Post(transform, new Vector3(-21.4f, 0.3f, 1.2f), 0.9f, 0.6f, "#6B4A33"); Shapes.Post(transform, new Vector3(-21.4f, 0.61f, 1.2f), 0.78f, 0.03f, "#C79E68");
            for (int i = 0; i < 3; i++)
                Shapes.Post(transform, new Vector3(-21.8f, i == 2 ? 0.66f : 0.25f, -5.6f + (i == 2 ? 0.27f : i * 0.55f)), 0.52f, 2.6f, "#7A5439").transform.localRotation = Quaternion.Euler(0, 0, 90);

            // Stream: clay banks, water and reeds.
            var bed = new[] { new Vector3(56, 0, 4), new Vector3(38, 0, 1.5f), new Vector3(28.5f, 0, -2), new Vector3(24, 0, -8.5f), new Vector3(18.5f, 0, -14.5f), new Vector3(15, 0, -25), new Vector3(9, 0, -46) };
            Shapes.Band(transform, 0.012f, 7.4f, "#A9674A", bed); Shapes.Band(transform, 0.022f, 5.6f, "#8E5440", bed);
            Shapes.Band(transform, 0.032f, 4.2f, "#4F9DB9", bed); Shapes.Band(transform, 0.04f, 0.9f, "#8CC6D6", bed);
            var rnd = new System.Random(12);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            for (int i = 0; i < 44; i++)
            {
                int k = rnd.Next(1, bed.Length - 1);
                var on = Vector3.Lerp(bed[k], bed[k + 1], R(0, 1)); var f = (bed[k + 1] - bed[k]).normalized;
                var at = on + new Vector3(f.z, 0, -f.x) * (R(2.5f, 3.4f) * (rnd.Next(2) * 2 - 1));
                if (i % 4 == 0) { Shapes.Lump(transform, at, R(0.4f, 0.8f), 0.3f, R(0.3f, 0.6f), "#9A8F82", i); continue; }
                for (int n = 0; n < 4; n++)
                {
                    var reed = Shapes.Post(transform, at + new Vector3(R(-0.4f, 0.4f), 0.6f, R(-0.4f, 0.4f)), 0.06f, R(1, 1.5f), "#7F8B45");
                    reed.transform.localRotation = Quaternion.Euler(R(-9, 9), 0, R(-9, 9));
                    if (n % 2 == 0) Shapes.Post(reed.transform, new Vector3(0, 1, 0), 2.4f, 0.5f, "#6B4327");
                }
            }
            var creek = Register(Place.Add(Sign("Ручей", new Vector3(17.4f, 0, -5.6f), new Vector3(23, 0, -7.6f)), "Ручей", body, size, 1.3f), 2.5f, "creek", false,
                new Vector3(12, 0, -5), new Vector3(20.6f, 0, -7.8f));
            creek.Also(new Vector3(7, 0.3f, -4), new Vector3(7, 0.8f, 8)); creek.Also(new Vector3(12, 0.3f, 3), new Vector3(8, 0.8f, 6));

            // Hills: red layered rocks with rubble at the foot.
            void Cliff(float x, float z, float wide, float high, int seed)
            {
                string[] layer = { "#A85F43", "#BE7550", "#A5583D", "#CB8A5E" };
                float y = 0, w = wide;
                for (int i = 0; y < high; i++)
                {
                    float h = high * (i % 2 == 0 ? 0.3f : 0.16f);
                    Shapes.Lump(transform, new Vector3(x, y, z), w, w * 0.93f, h, layer[(i + seed) % 4], seed + i / 2, 0.14f, 11);
                    y += h * 0.98f; w *= i % 2 == 0 ? 0.86f : 0.95f;
                }
            }
            Cliff(28, 14.5f, 4.2f, 5.5f, 1); Cliff(34, 21, 6.5f, 9, 2); Cliff(35, 10, 4.5f, 7, 3); Cliff(29.5f, 28, 4, 4.5f, 4);
            Cliff(62, 30, 14, 15, 5); Cliff(60, 4, 12, 12, 6); Cliff(44, 54, 16, 13, 7); Cliff(12, 74, 18, 15, 8); Cliff(-42, 66, 20, 14, 9);
            for (int i = 0; i < 16; i++) { float k = R(0.3f, 1); Shapes.Lump(transform, new Vector3(R(22.8f, 25), 0, R(8, 21)), k, k * 0.6f, k, i % 2 == 0 ? "#B26B4A" : "#9D8F80", 40 + i, 0.25f, 7); }
            var hills = Register(Place.Add(Sign("Холмы", new Vector3(18.6f, 0, 10), new Vector3(26, 0, 13)), "Холмы", body, size, 1.3f), 2.5f, "hills", false,
                new Vector3(13, 0, 6), new Vector3(22.4f, 0, 12));
            hills.Also(new Vector3(9.6f, 2.5f, 4.5f), new Vector3(9, 5, 9)); hills.Also(new Vector3(5.6f, 0.6f, 4.5f), new Vector3(3, 1.2f, 13));
        }

        void OldFence()
        {
            var f = Shapes.Group("Забор", transform, Vector3.zero);
            int seed = 60;
            void Line(Vector3 a, Vector3 b)
            {
                int n = Mathf.RoundToInt((b - a).magnitude / 4.4f);
                for (int i = 0; i < n; i++) Places.Add(Fence.Make(f, Vector3.Lerp(a, b, i / (float)n), Vector3.Lerp(a, b, (i + 1f) / n), seed++));
            }
            Line(new Vector3(-19, 0, -14), new Vector3(-3, 0, -14)); Line(new Vector3(3, 0, -14), new Vector3(12, 0, -14));
            Line(new Vector3(-19, 0, 2.4f), new Vector3(-19, 0, 20)); Line(new Vector3(-19, 0, -14), new Vector3(-19, 0, -5.5f));
            Line(new Vector3(21.5f, 0, 14.5f), new Vector3(21.5f, 0, 23.5f)); Line(new Vector3(21.5f, 0, -3), new Vector3(21.5f, 0, 6));
            // The gate has not been closed for years.
            foreach (int s in new[] { -1, 1 })
                Shapes.Box(f, new Vector3(s * 2.3f, 1, -14), new Vector3(0.26f, 2, 0.26f), "#76695A").transform.localRotation = Quaternion.Euler(4, 0, s * -7);
            var gate = Shapes.Group("Створка", f, new Vector3(-2.2f, 0.72f, -13.7f)); gate.localRotation = Quaternion.Euler(0, -52, -13);
            foreach (float y in new[] { -0.4f, 0, 0.4f }) Shapes.Box(gate, new Vector3(1, y, 0), new Vector3(2, 0.15f, 0.08f), "#857B6D");
            Shapes.Box(gate, new Vector3(1, 0, 0.06f), new Vector3(2.1f, 0.13f, 0.08f), "#938877").transform.localRotation = Quaternion.Euler(0, 0, 24);
        }

        readonly Dictionary<string, GameObject> finds = new Dictionary<string, GameObject>();

        /// <summary>Things from the trips wait at the porch until the house has rooms.</summary>
        void Porch()
        {
            Transform Thing(string id, float x, float y, float z)
            {
                var g = Shapes.Group(id, transform, new Vector3(x, y, z));
                finds[id] = g.gameObject;
                return g;
            }
            Shapes.Box(transform, new Vector3(3.4f, 0.4f, 4.9f), new Vector3(1.5f, 0.8f, 0.9f), "#A07A4C");
            Shapes.Box(transform, new Vector3(3.4f, 0.4f, 4.43f), new Vector3(1.52f, 0.12f, 0.03f), "#7A5A3C");
            var t = Thing("kettle", -3.3f, 0, 4.7f);
            Shapes.Ball(t, new Vector3(0, 0.32f, 0), new Vector3(0.62f, 0.55f, 0.62f), "#3D3A38"); Shapes.Ball(t, new Vector3(0, 0.62f, 0), Vector3.one * 0.13f, "#8A6238");
            Shapes.Post(t, new Vector3(0.36f, 0.42f, 0), 0.12f, 0.4f, "#3D3A38").transform.localRotation = Quaternion.Euler(0, 0, -48);
            Shapes.Box(t, new Vector3(0, 0.82f, 0), new Vector3(0.5f, 0.05f, 0.06f), "#55504C");
            t = Thing("antlers", 5.6f, 2.35f, 5.9f);
            Shapes.Box(t, Vector3.zero, new Vector3(0.5f, 0.35f, 0.1f), "#6B4A33");
            foreach (int s in new[] { -1, 1 })
            {
                void Horn(float x, float y, float len, float turn) =>
                    Shapes.Post(t, new Vector3(s * x, y, -0.12f), 0.08f, len, "#E4D3AE").transform.localRotation = Quaternion.Euler(0, 0, s * turn);
                Horn(0.32f, 0.22f, 0.6f, -55); Horn(0.6f, 0.55f, 0.5f, -12); Horn(0.38f, 0.45f, 0.35f, 8);
            }
            t = Thing("lantern", -2.3f, 1.75f, 3.7f);
            Shapes.Box(t, Vector3.zero, new Vector3(0.26f, 0.36f, 0.26f), "#FFD98A"); Shapes.Box(t, new Vector3(0, 0.22f, 0), new Vector3(0.34f, 0.08f, 0.34f), "#3D3A38"); Shapes.Box(t, new Vector3(0, -0.2f, 0), new Vector3(0.34f, 0.06f, 0.34f), "#3D3A38");
            t = Thing("bottle", 3.05f, 0.8f, 4.8f);
            Shapes.Post(t, new Vector3(0, 0.17f, 0), 0.2f, 0.34f, "#4F8A6A"); Shapes.Post(t, new Vector3(0, 0.4f, 0), 0.09f, 0.16f, "#4F8A6A");
            foreach (var (x, hex) in new[] { (-0.12f, "#E8D65C"), (0, "#D9705A"), (0.12f, "#9A86C9") }) { Shapes.Post(t, new Vector3(x / 2, 0.6f, 0), 0.03f, 0.3f, "#7F9A5A"); Shapes.Ball(t, new Vector3(x, 0.77f, 0), Vector3.one * 0.15f, hex); }
            t = Thing("barrel", -8.4f, 0, 4.8f);
            Shapes.Post(t, new Vector3(0, 0.65f, 0), 1.2f, 1.3f, "#7A5A3C"); foreach (float y in new[] { 0.25f, 1.05f }) Shapes.Post(t, new Vector3(0, y, 0), 1.25f, 0.1f, "#4B4B4B");
            Shapes.Post(t, new Vector3(0, 1.31f, 0), 1, 0.02f, "#5BA6C4");
            t = Thing("mat", 0, 0.03f, 2.9f);
            for (int i = 0; i < 6; i++) Shapes.Box(t, new Vector3(-0.8f + i * 0.32f, 0, 0), new Vector3(0.3f, 0.05f, 1.1f), i % 2 == 0 ? "#A8A15A" : "#C2B56C");
            t = Thing("horseshoe", 0, 2.75f, 3.1f);
            for (int i = 0; i < 9; i++)
            {
                float a = (-50 + i * 35) * Mathf.Deg2Rad;
                Shapes.Box(t, new Vector3(Mathf.Cos(a) * 0.26f, -Mathf.Sin(a) * 0.3f + 0.05f, 0), new Vector3(0.13f, 0.17f, 0.08f), "#6F7478").transform.localRotation = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg);
            }
            t = Thing("mug", 3.45f, 0.8f, 4.65f);
            Shapes.Post(t, new Vector3(0, 0.12f, 0), 0.24f, 0.24f, "#C9CDCF"); Shapes.Box(t, new Vector3(0.16f, 0.13f, 0), new Vector3(0.1f, 0.13f, 0.04f), "#A9AEB1");
            t = Thing("jug", 3.85f, 0.8f, 4.9f);
            Shapes.Ball(t, new Vector3(0, 0.22f, 0), new Vector3(0.4f, 0.46f, 0.4f), "#B5694A"); Shapes.Post(t, new Vector3(0, 0.48f, 0), 0.2f, 0.18f, "#B5694A"); Shapes.Post(t, new Vector3(0, 0.25f, 0), 0.41f, 0.05f, "#E4C08A");
            foreach (var g in finds.Values) g.SetActive(false);
        }

        public void ShowFind(string id) => finds[id].SetActive(true);

        void Greenery()
        {
            var g = Shapes.Group("Зелень", transform, Vector3.zero);
            var rnd = new System.Random(21);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            void Pine(Vector3 at)
            {
                var p = Shapes.Group("Сосна", g, at, R(0, 360));
                float k = R(0.8f, 1.35f); p.localScale = Vector3.one * k;
                Shapes.Post(p, new Vector3(0, 0.9f, 0), 0.45f, 1.8f, "#6B4A33");
                for (int i = 0; i < 3; i++) Shapes.Cone(p, new Vector3(0, 1.3f + i * 1.35f, 0), 1.9f - i * 0.45f, 2.3f, i == 1 ? "#5F7F4A" : "#567543");
            }
            for (int i = 0; i < 64; i++)
            {
                var at = new Vector3(R(-60, -22.5f), 0, R(-36, 46));
                if (Mathf.Abs(at.z + 2.6f) > 2.4f && !(at.x > -24 && at.z > -8 && at.z < 3)) Pine(at);
            }
            for (int i = 0; i < 9; i++) Pine(new Vector3(R(-18, 24), 0, R(36, 50)));
            bool Free(Vector3 at) => at.x < -20 || at.z > 33 || (at.z < -15 && at.x < 8) || (at.x > 22.5f && at.z > 1 && at.z < 34);
            for (int i = 0; i < 60; i++)
            {
                var at = new Vector3(R(-24, 40), 0, R(-34, 40));
                if (!Free(at)) continue;
                float k = R(0.5f, 1.1f);
                Shapes.Ball(g, at + Vector3.up * 0.15f, new Vector3(k, k * 0.8f, k), i % 3 == 0 ? "#9AA262" : "#84934F");
            }
            for (int i = 0; i < 190; i++)
            {
                var at = new Vector3(R(-24, 24), 0, R(-34, 32));
                bool yard = (at - new Vector3(1, 0, -1)).magnitude < 15.5f, house = Mathf.Abs(at.x) < 10 && at.z > 3 && at.z < 20, stream = at.x > 10 && at.z < -5;
                if (!yard && !house && !stream) Tuft(g, at, R(0.7f, 1.5f), i);
            }
            for (int i = 0; i < 9; i++) Tuft(g, new Vector3(R(-9, 9), 0, 5.55f), R(0.8f, 1.3f), 300 + i);
            for (int i = 0; i < 26; i++) { float k = R(0.1f, 0.24f); Shapes.Lump(g, new Vector3(R(-14, 15), 0, R(-13, 2)), k, k * 0.6f, k * 0.8f, "#A98F68", i, 0.3f, 6); }
        }
    }
}
