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
            Shapes.Post(t, new Vector3(1, 0.005f, -1), 31, 0.01f, "#D8B981");
            Path(new Vector3(12, 0, 2), new Vector3(12, 0, 23)); Path(new Vector3(12, 0, 23), new Vector3(14.4f, 0, 28));
            Path(new Vector3(0, 0, -6), new Vector3(0, 0, -24));
            House(); Barrels(); Spring(); WellSite(); Outside(); Fence(); Greenery();
        }

        void Path(Vector3 a, Vector3 b)
        {
            var g = Shapes.Box(transform, (a + b) / 2 + Vector3.up * 0.012f, new Vector3(2.2f, 0.01f, (b - a).magnitude + 1.4f), "#D8B981");
            g.transform.localRotation = Quaternion.LookRotation(b - a);
        }

        Place Register(Place p, float label, bool away, string job, params Vector3[] way)
        {
            p.LabelHeight = label; p.Away = away; p.Way = way;
            if (job != null) p.Jobs = job.Split(' ');
            Places.Add(p);
            return p;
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
            Register(Place.Add(s, "Родник",
                new Vector3(0, 0.6f, 0), new Vector3(5, 1.6f, 5), 5.4f), 2, false, "water",
                new Vector3(12, 0, 2), new Vector3(12, 0, 23), new Vector3(14.1f, 0, 27.4f));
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
            Well = Register(Place.Add(wellSite, "Место для постройки", new Vector3(0, 1.2f, 0), new Vector3(3.6f, 2.6f, 3.6f), 4.6f), 3.4f, false, null);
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
            Transform Sign(string name, Vector3 at, float turn)
            {
                var g = Shapes.Group(name, transform, at);
                var s = Shapes.Group("Указатель", g, Vector3.zero, turn);
                Shapes.Post(s, new Vector3(0, 0.9f, 0), 0.16f, 1.8f, "#8B6A48");
                Shapes.Box(s, new Vector3(0.35f, 1.5f, 0), new Vector3(1.5f, 0.42f, 0.1f), "#B08A5A");
                return g;
            }
            void Trip(Transform on, string title, string jobs, params Vector3[] way) =>
                Register(Place.Add(on, title, new Vector3(0, 1, 0), new Vector3(3, 2.4f, 3), 3.4f), 2.6f, true, jobs, way);

            Trip(Sign("Лес", new Vector3(-17, 0, -1), 180), "Лес", "hunt wood",
                new Vector3(-15.5f, 0, -2.6f), new Vector3(-33, 0, -2.6f));
            Trip(Sign("Ручей", new Vector3(12, 0, -7), 30), "Ручей", "clay",
                new Vector3(11, 0, -8.6f), new Vector3(33, 0, -20));
            Trip(Sign("Холмы", new Vector3(18.5f, 0, 11), -20), "Холмы", "stone",
                new Vector3(18.5f, 0, 9), new Vector3(36, 0, 14));
            for (int i = 0; i < 7; i++)
                Shapes.Box(transform, new Vector3(23 + i * 5, 0.02f, -19 - i * 2.2f), new Vector3(6, 0.03f, 2.6f), "#5BA6C4").transform.localRotation = Quaternion.Euler(0, 24, 0);
            foreach (var h in new[] { new Vector4(44, 24, 24, 9), new Vector4(60, 10, 30, 13), new Vector4(36, 44, 30, 11), new Vector4(-50, 52, 40, 12), new Vector4(4, 66, 46, 14) })
                Shapes.Ball(transform, new Vector3(h.x, -1, h.y), new Vector3(h.z, h.w, h.z * 0.8f), h.x > 0 ? "#B5794F" : "#A9764A");
        }

        void Fence()
        {
            var f = Shapes.Group("Старый забор", transform, Vector3.zero);
            var rnd = new System.Random(8);
            void Line(Vector3 a, Vector3 b)
            {
                int n = Mathf.RoundToInt((b - a).magnitude / 2.4f);
                for (int i = 0; i <= n; i++)
                {
                    var at = Vector3.Lerp(a, b, i / (float)n);
                    var post = Shapes.Box(f, at + Vector3.up * 0.55f, new Vector3(0.17f, 1.2f, 0.17f), "#8D7354");
                    post.transform.localRotation = Quaternion.Euler(rnd.Next(-7, 8), rnd.Next(0, 40), rnd.Next(-7, 8));
                    if (i == n) break;
                    var next = Vector3.Lerp(a, b, (i + 1) / (float)n);
                    foreach (float y in new[] { 0.45f, 0.9f })
                    {
                        if (rnd.NextDouble() < 0.28) continue;
                        var rail = Shapes.Box(f, (at + next) / 2 + Vector3.up * y, new Vector3(0.09f, 0.13f, 2.5f), "#A08561");
                        rail.transform.localRotation = Quaternion.LookRotation(next - at) * Quaternion.Euler(rnd.Next(-5, 6), 0, 0);
                    }
                }
            }
            Line(new Vector3(-19, 0, -14), new Vector3(-3, 0, -14)); Line(new Vector3(3, 0, -14), new Vector3(12, 0, -14));
            Line(new Vector3(-19, 0, 1), new Vector3(-19, 0, 20)); Line(new Vector3(-19, 0, -14), new Vector3(-19, 0, -6));
            Line(new Vector3(22, 0, 15), new Vector3(22, 0, 24)); Line(new Vector3(22, 0, -4), new Vector3(22, 0, 5));
        }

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
            for (int i = 0; i < 46; i++)
            {
                var at = new Vector3(R(-62, -25), 0, R(-34, 44));
                if (Mathf.Abs(at.z + 2.6f) > 2.6f) Pine(at);
            }
            for (int i = 0; i < 9; i++) Pine(new Vector3(R(-18, 30), 0, R(34, 48)));
            for (int i = 0; i < 70; i++)
            {
                var at = new Vector3(R(-24, 40), 0, R(-34, 34));
                if (at.x > -19 && at.x < 21 && at.z > -13 && at.z < 28) continue;
                float k = R(0.5f, 1.2f);
                Shapes.Ball(g, at + Vector3.up * 0.15f, new Vector3(k, k * 0.8f, k), i % 3 == 0 ? "#9AA262" : "#84934F");
            }
            for (int i = 0; i < 26; i++) Shapes.Ball(g, new Vector3(R(-18, 20), 0.02f, R(-13, 4)), new Vector3(R(0.15f, 0.4f), 0.15f, R(0.15f, 0.4f)), "#A98F68");
        }
    }
}
