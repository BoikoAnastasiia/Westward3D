using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>Builds the yard. x grows to the east, z to the north, one unit is a metre as on RANCH_PLAN.</summary>
    public class Yard : MonoBehaviour
    {
        public readonly List<Place> Places = new List<Place>();
        public Place Well { get; private set; }
        /// <summary>The broken parts of the house by their id.</summary>
        public Dictionary<string, House.Part> Broken { get; private set; }
        public Vector3 BarrelSpot => new Vector3(-5.5f, 0, 3.4f);

        public readonly Paths Paths = new Paths();
        public readonly List<Rest> Rests = new List<Rest>();

        /// <summary>Where flowers grow: butterflies and bees live there.</summary>
        readonly List<Vector3> blooms = new List<Vector3>();
        public Wings Wings { get; private set; }

        Transform wellSite, wellHole, wellStones, wellTop;

        public void Build(int trees)
        {
            var t = transform;
            Land.Build(t);
            Broken = House.Build(t); foreach (var part in Broken.Values) Places.Add(part.Place); Porch();
            Barrels(); Spring(); TownSign(); WellSite(); Outside(); OldFence(); Trees(trees); Dooryard(); Greenery(); Woodpile(); Lamp(); Ways(); RestPlaces();
            Wings = Wings.Make(t, new[] { t.Find("Дом") }, blooms, new Vector3(0, 0, 4), Land.Height, p => Land.ToStream(p.x, p.z) > 3, 31);
        }

        /// <summary>What cannot be walked through.</summary>
        void Ways()
        {
            Paths.ShutRound(new Vector3(8.4f, 0, 6), 2);
            Paths.ShutBox(new Vector3(0, 0, 12.5f), 9, 6.5f); Paths.ShutBox(new Vector3(0, 0, 4.8f), 2.5f, 1.2f);
            Paths.ShutBox(new Vector3(-5.5f, 0, 4.9f), 1.2f, 0.5f); Paths.ShutBox(new Vector3(-7.6f, 0, 5), 1.4f, 0.65f); Paths.ShutRound(new Vector3(-10.2f, 0, 4.8f), 0.7f); Paths.ShutRound(new Vector3(-4.05f, 0, 4.7f), 0.3f); Paths.ShutBox(new Vector3(3.4f, 0, 4.9f), 0.8f, 0.45f); Paths.ShutBox(new Vector3(-11.3f, 0, 8.4f), 0.8f, 1.3f);
            Paths.ShutBox(wellSite.localPosition, 1.4f, 1.4f); Paths.Shut(p => p.x > 27 && Physics.CheckSphere(p + Vector3.up * (1 + Land.Height(p.x, p.z)), 0.45f, 1 << Rocks) ? 0 : 9, 0.1f);
            Paths.ShutRound(new Vector3(-21.4f, 0, 1.4f), 0.8f); Paths.ShutBox(new Vector3(-21.8f, 0, -5.6f), 1.4f, 0.4f); Paths.ShutBox(new Vector3(-2.2f, 0, -13), 0.6f, 0.7f);
            Paths.Shut(p => Land.ToStream(p.x, p.z), 2.9f);
            foreach (var p in Places) if (p.Named && p != Well) Paths.ShutRound(p.transform.localPosition, 0.4f);
            foreach (var p in Firewood) if (!p.GetComponent<TreeSpot>().IsHerb) Paths.ShutRound(p.transform.localPosition, 0.6f);
            foreach (var (at, far) in things) Paths.ShutRound(at, far);
        }

        /// <summary>Where a man spends his free time. Swings and a rocking chair will come here later.</summary>
        void RestPlaces()
        {
            var log = new Vector3(6.6f, 0, 1.6f);
            Log(transform, log + Vector3.up * 0.25f, 2.8f, 0.27f, 5); Paths.ShutBox(log, 1.4f, 0.15f);
            Tuft(transform, log + new Vector3(-1.2f, 0, 0.3f), 0.9f, 4); Tuft(transform, log + new Vector3(1.1f, 0, 0.32f), 1.1f, 7);
            foreach (float x in new[] { -0.65f, 0.6f }) Rests.Add(new Rest { Kind = Rest.Way.Whittle, At = log + new Vector3(x, 0, 0), Turn = 180 + x * 14, Seat = 0.51f });
            Rests.Add(new Rest { Kind = Rest.Way.Doze, At = new Vector3(4.85f, 0, 5.62f), Turn = 180 });
            // Thick grass close to the yard, but not on a path.
            var spots = new List<Vector3>();
            for (int far = 0; far < 60 && spots.Count < 3; far++)
                for (int i = 0; i < 40 && spots.Count < 3; i++)
                {
                    float a = i * 0.157f, r = 7 + far * 0.25f; var at = new Vector3(Mathf.Cos(a) * r, 0, -2 + Mathf.Sin(a) * r * 0.85f);
                    if (at.z > 3 || thickets.Exists(t => (t - at).magnitude < 2.4f) || Land.Grass(at.x, at.z) < 0.74f || Land.ToPath(at.x, at.z) < 2.4f || Land.ToYard(at.x, at.z) < 0.3f || Land.ToStream(at.x, at.z) < 5 || spots.Exists(s => (s - at).magnitude < 5)) continue;
                    bool open = true; for (int k = 0; k < 8; k++) open &= Paths.Free(at + Quaternion.Euler(0, k * 45, 0) * Vector3.forward * 1.3f);
                    if (open) spots.Add(at);
                }
            for (int i = 0; i < spots.Count; i++) Rests.Add(new Rest { Kind = Rest.Way.Lie, At = spots[i], Turn = 150 + i * 50 });
        }

        /// <summary>A free place, other than the last one, and not the same pastime as somebody has now.</summary>
        public Rest FreeRest(Walker who)
        {
            var free = Rests.FindAll(r => r.By == null); if (free.Count == 0) return null;
            var other = free.FindAll(r => !Rests.Exists(x => x.By != null && x.Kind == r.Kind)); if (other.Count == 0) other = free;
            return other[Random.Range(0, other.Count)];
        }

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
            new Sculpt(Kind.Stone, 3).Rock(Sculpt.At(0.12f, 0, 0.1f), new Vector3(0.3f, 0.24f, 0.26f), "#9A8F82").Rock(Sculpt.At(-0.2f, 0, -0.12f), new Vector3(0.24f, 0.17f, 0.2f), "#8F857A").Put("Камни", s);
            var board = Shapes.Group("Доска", s, new Vector3(0.35f, 1.62f, 0)); board.localRotation = Quaternion.Euler(0, 0, -3);
            Shapes.Box(board, Vector3.zero, new Vector3(1.5f, 0.46f, 0.12f), "#B58A56");
            Shapes.Box(board, new Vector3(0.75f, 0, 0), new Vector3(0.325f, 0.325f, 0.118f), "#B58A56").transform.localRotation = Quaternion.Euler(0, 0, 45);
            foreach (float y in new[] { -0.1f, 0.1f }) Shapes.Box(board, new Vector3(0, y, 0), new Vector3(1.2f, 0.035f, 0.13f), "#8A6238");
            Tuft(g, new Vector3(0.4f, 0, -0.3f), 0.9f, name.Length);
            return g;
        }

        public static void Tuft(Transform on, Vector3 at, float size, int seed)
        {
            var s = new Sculpt(Kind.Leaf, seed);
            Plants.Grass(s, Vector3.zero, size, 7, seed % 3 == 0);
            s.Put("Трава", on, at);
        }

        /// <summary>Scanned barrels and small things by the wall. Only for looks, water has no upper limit.</summary>
        void Barrels()
        {
            var b = Shapes.Group("Бочки", transform, new Vector3(-5.5f, 0, 4.9f));
            Shapes.Thing("Barrel1", b, new Vector3(-0.58f, 0, 0), 30, 1.25f); Shapes.Thing("Barrel2", b, new Vector3(0.52f, 0, 0.1f), 200, 1.25f);
            Shapes.Thing("Crate", b, new Vector3(-1.75f, 0, 0.42f), 8, 1.15f); Shapes.Thing("Bucket", b, new Vector3(-1.7f, 0.4f, 0.4f), 60, 0.72f);
            Shapes.Thing("Bucket", b, new Vector3(1.3f, 0.2f, -0.35f), 20, 0.8f, 82); Shapes.Thing("Axe", b, new Vector3(1.75f, 0, 0.72f), 90, 1.35f, 0, 16);
            Shapes.Thing("Boulder", transform, new Vector3(-10.3f, -0.18f, 4.9f), 70, 0.42f); Shapes.Thing("Boulder", transform, new Vector3(-9.6f, -0.1f, 4.1f), 210, 0.2f);
            // Crumbs of brick, pebbles and chips at the foot of the wall.
            var bits = new Sculpt(Kind.Rubble, 61); var chips = new Sculpt(Kind.Planks, 62);
            for (int i = 0; i < 170; i++)
            {
                float x = bits.R(-10, 3.2f), off = bits.R(0, 1); off = off * off * 3.4f; if (Mathf.Abs(x) < 2.7f && off < 2.8f) continue;
                float s1 = bits.R(0.025f, 0.085f); var at = Sculpt.At(x, s1 * 0.25f, 5.6f - off, bits.R(-20, 20), bits.R(0, 360), bits.R(-20, 20));
                if (i % 3 == 0) bits.Box(at, new Vector3(s1 * 2.6f, s1 * 1.2f, s1 * 1.6f), bits.Pick("#A9583C", "#8A4531", "#B8674A"), 0.012f);
                else if (i % 7 == 0) chips.Box(at, new Vector3(s1 * 4, s1 * 0.3f, s1 * 0.7f), chips.Pick("#A48660", "#8C7353"), 0.008f);
                else bits.Rock(at, new Vector3(s1, s1 * 0.6f, s1 * 0.8f), bits.Pick("#9A8F82", "#8F857A", "#A8866C"), 0.25f, 3, 6);
            }
            bits.Put("Крошка", transform); chips.Put("Щепки", transform);
        }

        /// <summary>Staves, hoops and a lid or water.</summary>
        static void Barrel(Transform on, float tall, bool lid)
        {
            var s = new Sculpt(Kind.Wood, 31);
            for (int i = 0; i < 14; i++)
                for (int half = 0; half < 2; half++)
                    s.Box(Matrix4x4.Rotate(Quaternion.Euler(0, i * 360f / 14, 0)) * Sculpt.At(0, tall * (0.25f + half * 0.5f), 0.5f, half == 0 ? 7 : -7), new Vector3(0.225f, tall * 0.51f, 0.06f), s.Pick("#A07A4C", "#8B6A48", "#93703F"), 0, 0.012f);
            if (lid) for (int i = 0; i < 4; i++) s.Box(Sculpt.At(-0.33f + i * 0.22f, tall - 0.06f, 0), new Vector3(0.21f, 0.05f, i == 0 || i == 3 ? 0.62f : 0.88f), "#B08A5A", 0.01f);
            s.Put("Клёпка", on);
            var m = new Sculpt(Kind.Metal, 32);
            foreach (float k in new[] { 0.12f, 0.36f, 0.64f, 0.88f })
            {
                float r = 0.5f + 0.07f * (1 - Mathf.Abs(k - 0.5f) * 2);
                m.Round(Sculpt.At(0, tall * k, 0), "#4B4B4B", 20, 1, true, null, 0, 360, new Vector2(r + 0.01f, -0.04f), new Vector2(r + 0.02f, -0.03f), new Vector2(r + 0.02f, 0.03f), new Vector2(r + 0.01f, 0.04f));
            }
            m.Put("Обручи", on);
            if (!lid) Shapes.Post(on, new Vector3(0, tall - 0.12f, 0), 0.94f, 0.02f, "#4F8FA3");
        }

        /// <summary>The spring itself is far behind the rocks, a man goes out of sight there. There is no water to drink in the valley until the well is dug.</summary>
        Place spring;
        void Spring() => spring = Register(Place.Add(Sign("Spring", new Vector3(16.4f, 0, 27), new Vector3(18, 0, 44)), "Spring", new Vector3(0, 1.1f, 0), new Vector3(2.4f, 2.4f, 2.4f)), 2.5f, "water", true,
            new Vector3(12, 0, 2), new Vector3(12, 0, 22), new Vector3(14.5f, 0, 34), new Vector3(13, 0, 47));

        /// <summary>The road to the town. Nobody walks there: a press opens the town itself, see Town.cs.</summary>
        void TownSign() { ToTown = Place.Add(Sign("Campo", new Vector3(-3.3f, 0, -9.6f), new Vector3(-2.2f, 0, -18)), "Campo", new Vector3(0, 1.1f, 0), new Vector3(2.4f, 2.4f, 2.4f)); ToTown.LabelHeight = 2.5f; Places.Add(ToTown); }
        public Place ToTown { get; private set; }

        void WellSite()
        {
            wellSite = Shapes.Group("Колодец", transform, new Vector3(15, 0, 3));
            foreach (var c in new[] { new Vector3(-1.4f, 0, -1.4f), new Vector3(1.4f, 0, -1.4f), new Vector3(-1.4f, 0, 1.4f), new Vector3(1.4f, 0, 1.4f) })
                Shapes.Post(wellSite, c + Vector3.up * 0.35f, 0.1f, 0.7f, "#8B6A48");
            wellHole = Shapes.Group("Яма", wellSite, Vector3.zero);
            Shapes.Post(wellHole, new Vector3(0, 0.03f, 0), 2, 0.05f, "#3A2A1C");
            Shapes.Ball(wellHole, new Vector3(2.3f, 0, 0.6f), new Vector3(2.2f, 1.6f, 2), "#A98F68");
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
            Well = Register(Place.Add(wellSite, "Place for a building", new Vector3(0, 1.2f, 0), new Vector3(3.6f, 2.6f, 3.6f)), 3.4f, null, false);
            ShowWell(0, false);
        }

        /// <summary>0 nothing yet, 1 the hole, 2 stones on clay; built adds the lid.</summary>
        public void ShowWell(int stage, bool built)
        {
            wellHole.gameObject.SetActive(!built && stage > 0);
            wellStones.gameObject.SetActive(built || stage > 1);
            wellTop.gameObject.SetActive(built);
            Well.Title = built ? "Well" : "Place for a building";
        }

        void Outside()
        {
            var body = new Vector3(0, 1.1f, 0); var size = new Vector3(2.4f, 2.4f, 2.4f);
            // Forest: a clearing with a stump and logs, then the trees.
            var forest = Register(Place.Add(Sign("Forest", new Vector3(-17.4f, 0, -0.6f), new Vector3(-24, 0, -0.6f)), "Forest", body, size), 2.5f, "forest", true,
                new Vector3(-12, 0, -2.4f), new Vector3(-19, 0, -2.6f), new Vector3(-62, 0, -3.2f), new Vector3(-72, 0, -3.4f));
            forest.Also(new Vector3(-53, 2.5f, 6), new Vector3(8, 5, 70));
            Shapes.Post(transform, new Vector3(-21.4f, 0.3f, 1.4f), 0.9f, 0.6f, "#6B4A33", 0.88f, null, Kind.Bark); Shapes.Post(transform, new Vector3(-21.4f, 0.61f, 1.4f), 0.76f, 0.03f, "#C79E68");
            for (int i = 0; i < 3; i++) Log(transform, new Vector3(-21.8f, i == 2 ? 0.72f : 0.26f, -5.9f + (i == 2 ? 0.27f : i * 0.55f)), 2.6f, 0.27f, i);

            // Stream: clay banks, water and reeds.
            var bed = Land.Stream;
            var rnd = new System.Random(12);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var stones = new Sculpt(Kind.Stone, 33); var reeds = new Sculpt(Kind.Leaf, 34);
            for (int i = 0; i < 170; i++)
            {
                int k = rnd.Next(8, bed.Count - 8);
                var f = (bed[k + 1] - bed[k]).normalized;
                var at = Vector3.Lerp(bed[k], bed[k + 1], R(0, 1)) + new Vector3(f.z, 0, -f.x) * (R(2, 3.5f) * (rnd.Next(2) * 2 - 1));
                at.y = Land.Height(at.x, at.z);
                if (i % 2 == 0) { float s = i % 10 == 0 ? R(0.6f, 1) : R(0.18f, 0.45f); stones.Rock(Matrix4x4.Translate(at), new Vector3(s, s * R(0.5f, 0.75f), s * R(0.7f, 1)), stones.Pick("#9A8F82", "#A79C8E", "#8C857E", "#A8866C"), 0.22f, 4, 7); continue; }
                for (int n = 0; n < 6; n++)
                {
                    var foot = at + new Vector3(R(-0.35f, 0.35f), -0.1f, R(-0.35f, 0.35f)); var tip = foot + new Vector3(R(-0.25f, 0.25f), R(0.9f, 1.6f), R(-0.25f, 0.25f));
                    reeds.Leaf(foot, tip, 0.08f, 0.01f, Vector3.up + (tip - foot) * 0.3f, "#5F6E36", reeds.Pick("#9AA052", "#87934A", "#B0A862"), 0, 0.8f, 0.4f);
                    if (n % 3 == 0) reeds.Round(Matrix4x4.TRS(tip, Quaternion.FromToRotation(Vector3.up, tip - foot), Vector3.one), "#6B4327", 9, new Vector2(0, -0.2f), new Vector2(0.03f, -0.17f), new Vector2(0.033f, 0.05f), new Vector2(0, 0.1f));
                }
            }
            // The bed itself: many small pebbles and a few big stones that stick out.
            var pebble = new Sculpt(Kind.Stone, 36);
            for (int i = 0; i < 900; i++)
            {
                int k = rnd.Next(6, bed.Count - 6); var f = (bed[k + 1] - bed[k]).normalized; var at = Vector3.Lerp(bed[k], bed[k + 1], R(0, 1)) + new Vector3(f.z, 0, -f.x) * R(-2.9f, 2.9f); float s = i % 30 == 0 ? R(0.35f, 0.55f) : Mathf.Lerp(0.06f, 0.26f, Mathf.Pow(R(0, 1), 2)); at.y = Land.Height(at.x, at.z);
                pebble.Rock(Matrix4x4.Translate(at), new Vector3(s, s * 0.6f, s * 0.8f), pebble.Pick("#6E665C", "#7D6F5E", "#625D58", "#7C5A46", "#504C49"), 0.18f, 3, 6);
            }
            pebble.Put("Дно", transform); stones.Put("Камни у ручья", transform); reeds.Put("Камыш", transform);
            var creek = Register(Place.Add(Sign("Creek", new Vector3(17.4f, 0, -7.6f), new Vector3(41, 0, -19)), "Coleman Creek", body, size), 2.5f, "creek", false,
                new Vector3(12, 0, -6), new Vector3(24, 0, -11), new Vector3(38.6f, 0, -19.5f));
            creek.Also(new Vector3(24.8f, 0.3f, -19), new Vector3(7, 0.8f, 26)); creek.Also(new Vector3(36, 0.3f, -3), new Vector3(20, 0.8f, 6));

            // Hills: red layered rocks with rubble at the foot.
            var cliffs = new Sculpt(Kind.Stone, 35);
            // Scanned rocks, tinted to our red canyon.
            foreach (var (x, z, big, turn) in new[] { (42.5f, 19, 0.9f, 96f), (53, 29, 1.4f, 70), (54, 12, 1, 250), (68, 32, 2.5f, 80), (70, 14, 1.6f, 250), (48, 56, 2.4f, 25), (12, 66, 2.6f, 4), (-42, 64, 2.6f, 190) })
            {
                var rock = Shapes.Thing("Cliff", transform, new Vector3(x, Land.Height(x, z) - 2.9f * big, z), turn, big); rock.layer = Rocks;
                rock.AddComponent<MeshCollider>().sharedMesh = rock.GetComponent<MeshFilter>().sharedMesh;
                if (x == 12) spring.Way[spring.Way.Length - 1] = Cave.Open(transform, rock, new Vector3(13, 0, 46)) + Vector3.forward * 1.2f;
            }
            for (int i = 0; i < 26; i++)
            {
                float k = R(0.25f, 0.95f); var at = new Vector3(R(32, 36.5f), 0, R(8, 28));
                cliffs.Rock(Matrix4x4.Translate(at), new Vector3(k, k * 0.75f, k * 0.9f), cliffs.Pick("#B0603F", "#BC6C48", "#9D8F80"), 0.24f, 4, 7);
            }
            cliffs.Put("Скалы", transform);
            var hills = Register(Place.Add(Sign("Hills", new Vector3(18.6f, 0, 10), new Vector3(26, 0, 13)), "Hills", body, size), 2.5f, "hills", false,
                new Vector3(13, 0, 6), new Vector3(24, 0, 7.2f), new Vector3(31, 0, 11));
            hills.Also(new Vector3(23, 5, 9), new Vector3(10, 4, 17)); // higher than the white stone in the wall
        }

        const float FenceWest = -19, FenceEast = 21.5f, FenceSouth = -14, FenceNorth = 23.5f;
        static float ToFence(float x, float z)
        {
            float dx = Mathf.Max(FenceWest - x, x - FenceEast), dz = Mathf.Max(FenceSouth - z, z - FenceNorth);
            return dx <= 0 && dz <= 0 ? -Mathf.Max(dx, dz) : new Vector2(Mathf.Max(dx, 0), Mathf.Max(dz, 0)).magnitude;
        }

        /// <summary>The fence goes around the whole yard, with the big gate to the road and a wicket on every path. In some places boards are broken, in others nothing is left. Mended boards close the way, gates never do.</summary>
        void OldFence()
        {
            var f = Shapes.Group("Забор", transform, Vector3.zero);
            int seed = 60; Vector3 V(float x, float z) => new Vector3(x, 0, z);
            void Line(Vector3 a, Vector3 b, string what)
            {
                // w is a wreck, b is a bare place.
                for (int i = 0, n = what.Length; i < n; i++)
                {
                    Vector3 from = Vector3.Lerp(a, b, i / (float)n), to = Vector3.Lerp(a, b, (i + 1f) / n); bool bare = what[i] == 'b';
                    var p = Fence.Make(f, from, to, seed++, bare ? Fence.Sort.Bare : Fence.Sort.Wreck); Places.Add(p);
                    if (bare) p.GetComponent<Fence>().Ready = () => Paths.ShutLine(from, to); else Paths.ShutLine(from, to);
                }
            }
            void Gate(Vector3 a, Vector3 b, bool big) { Places.Add(Fence.Make(f, a, b, seed++, big ? Fence.Sort.Gate : Fence.Sort.Wicket)); Paths.ShutRound(a, 0.3f); Paths.ShutRound(b, 0.3f); }
            Line(V(FenceWest, FenceSouth), V(-2, FenceSouth), "wwwb"); Gate(V(-2, FenceSouth), V(2.6f, FenceSouth), true); Line(V(2.6f, FenceSouth), V(FenceEast, FenceSouth), "wwbb");
            Line(V(FenceWest, FenceSouth), V(FenceWest, -3.4f), "wb"); Gate(V(FenceWest, -3.4f), V(FenceWest, -1), false); Line(V(FenceWest, -1), V(FenceWest, FenceNorth), "bwwbwb");
            Line(V(FenceEast, FenceSouth), V(FenceEast, -11.1f), "b"); Gate(V(FenceEast, -11.1f), V(FenceEast, -8.7f), false); Line(V(FenceEast, -8.7f), V(FenceEast, 5.8f), "bww"); Gate(V(FenceEast, 5.8f), V(FenceEast, 8.2f), false); Line(V(FenceEast, 8.2f), V(FenceEast, FenceNorth), "bwwb");
            Line(V(FenceWest, FenceNorth), V(10.9f, FenceNorth), "wbbwbbw"); Gate(V(10.9f, FenceNorth), V(13.3f, FenceNorth), false); Line(V(13.3f, FenceNorth), V(FenceEast, FenceNorth), "bw");
        }

        GameObject flame;
        public static readonly Vector3 LampAt = new Vector3(-1.3f, 2.1f, 5.35f);

        /// <summary>An oil lamp on the wall by the door. It burns at night.</summary>
        void Lamp()
        {
            var g = Shapes.Group("Лампа", transform, LampAt); Shapes.Box(g, new Vector3(0, 0.26f, 0.3f), new Vector3(0.05f, 0.05f, 0.66f), "#3D3A38");
            foreach (float y in new[] { -0.17f, 0.17f }) Shapes.Box(g, new Vector3(0, y, 0), new Vector3(0.24f, 0.05f, 0.24f), "#3D3A38");
            foreach (var (x, z) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) }) Shapes.Box(g, new Vector3(x * 0.1f, 0, z * 0.1f), new Vector3(0.022f, 0.32f, 0.022f), "#3D3A38");
            flame = Shapes.Box(g, Vector3.zero, new Vector3(0.15f, 0.28f, 0.15f), "#FFD98A"); flame.SetActive(false);
        }

        /// <summary>0 is day, 1 is the middle of the night.</summary>
        public void Dark(float k) { if (flame) flame.SetActive(k > 0.35f); var at = transform.TransformPoint(LampAt + Vector3.back * 0.3f); Shader.SetGlobalVector("_LampAt", new Vector4(at.x, at.y, at.z, Mathf.Clamp01((k - 0.3f) * 2) * 2.2f)); }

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
            Crate(new Vector3(3.4f, 0, 4.9f), new Vector3(1.5f, 0.8f, 0.9f), 0);
            var t = Thing("kettle", -3.3f, 0, 4.7f);
            Shapes.Ball(t, new Vector3(0, 0.32f, 0), new Vector3(0.62f, 0.55f, 0.62f), "#3D3A38"); Shapes.Ball(t, new Vector3(0, 0.62f, 0), Vector3.one * 0.13f, "#8A6238");
            Shapes.Post(t, new Vector3(0.36f, 0.42f, 0), 0.12f, 0.4f, "#3D3A38").transform.localRotation = Quaternion.Euler(0, 0, -48);
            Shapes.Box(t, new Vector3(0, 0.82f, 0), new Vector3(0.5f, 0.05f, 0.06f), "#55504C");
            t = Thing("antlers", 1.75f, 2.05f, 5.9f);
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
            Barrel(t, 1.3f, false);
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

        static void Log(Transform on, Vector3 at, float len, float radius, int seed)
        {
            var s = new Sculpt(Kind.Bark, 90 + seed);
            s.Round(Matrix4x4.identity, "#74523A", 10, new Vector2(radius, -len / 2), new Vector2(radius * 0.96f, 0), new Vector2(radius * 0.9f, len / 2));
            var log = s.Put("Бревно", on, at); log.transform.localRotation = Quaternion.Euler(0, seed * 1.5f, 90);
            foreach (int e in new[] { -1, 1 })
            {
                Shapes.Post(log.transform, new Vector3(0, e * len / 2, 0), radius * 1.8f, 0.03f, "#C79E68");
                Shapes.Post(log.transform, new Vector3(0, e * (len / 2 + 0.012f), 0), radius * 0.9f, 0.015f, "#A07A4C");
            }
        }

        void Crate(Vector3 at, Vector3 size, float turn)
        {
            var s = new Sculpt(Kind.Wood, (int)(at.x * 7) + 50); var h = size / 2;
            for (int side = 0; side < 4; side++)
            {
                float wide = side % 2 == 0 ? size.x : size.z, deep = side % 2 == 0 ? h.z : h.x; var m = Matrix4x4.Rotate(Quaternion.Euler(0, side * 90, 0));
                for (int i = 0; i < 3; i++) s.Box(m * Sculpt.At(0, size.y * (i + 0.5f) / 3, -deep + 0.03f), new Vector3(wide - 0.04f, size.y / 3 - 0.02f, 0.05f), s.Pick("#A07A4C", "#93703F", "#AD8858"), 0.01f);
                foreach (int e in new[] { -1, 1 }) s.Box(m * Sculpt.At(e * (wide / 2 - 0.06f), h.y, -deep), new Vector3(0.12f, size.y, 0.05f), "#7A5A3C", 0.01f);
            }
            for (int i = 0; i < 4; i++) s.Box(Sculpt.At(-h.x + size.x * (i + 0.5f) / 4, size.y - 0.02f, 0), new Vector3(size.x / 4 - 0.02f, 0.05f, size.z), "#B08A5A", 0.01f);
            s.Put("Ящик", transform, at).transform.localRotation = Quaternion.Euler(0, turn, 0);
        }

        /// <summary>The layer of the big rocks: the camera does not go inside them.</summary>
        public const int Rocks = 8;

        /// <summary>The forest that nobody fells begins here, everything to the east of it is our land.</summary>
        public const float Woods = -66;

        /// <summary>The first trees of the yard stand where they always stood, the others fill the land by themselves. Their number is in ranch.json.</summary>
        static readonly (float x, float z, Sort what)[] spots =
        {
            (-15.6f, -10.4f, Sort.Fir), (-15.8f, 10.2f, Sort.Aspen), (-14.4f, 16.2f, Sort.Pine), (-16.4f, 5.8f, Sort.Fir), (22.5f, 28.6f, Sort.Fir), (-22, 8.6f, Sort.Pine),
            (-22.8f, 13, Sort.Aspen), (-21.6f, 17.2f, Sort.Fir), (-22.2f, -9.4f, Sort.Pine), (-23, -13.6f, Sort.Fir), (-8.4f, -17.8f, Sort.Cottonwood), (-25.4f, -17.6f, Sort.Aspen),
            (19.5f, 21.4f, Sort.Juniper), (27.5f, 31, Sort.Juniper), (29, -19, Sort.Juniper), (18.6f, 17.6f, Sort.Snag), (-13, 27, Sort.Juniper), (28, 25, Sort.Snag), (13.5f, -25, Sort.Cottonwood), (30.5f, -9, Sort.Cottonwood)
        };

        /// <summary>Groups of trees between the yard and the forest, more of them to the west and a few on the meadow.</summary>
        static List<(Vector3 at, Sort what)> Grove(int count)
        {
            var all = new List<(Vector3, Sort)>(); foreach (var (x, z, what) in spots) if (all.Count < count) all.Add((new Vector3(x, 0, z), what));
            var rnd = new System.Random(8); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            for (int i = 0; i < 4000 && all.Count < count; i++)
            {
                bool meadow = i % 5 > 2; var at = meadow ? new Vector3(R(-62, 30), 0, R(-66, -20)) : new Vector3(R(-62, -26), 0, R(-12, 30));
                if (ToFence(at.x, at.z) < 1.5f || Land.ToPath(at.x, at.z) < 3.4f || Land.ToStream(at.x, at.z) < 5.5f || all.Exists(t => (t.Item1 - at).magnitude < (meadow ? 8 : 5))) continue;
                int sort = rnd.Next(10); all.Add((at, meadow ? sort < 3 ? Sort.Cottonwood : sort < 6 ? Sort.Juniper : sort < 8 ? Sort.Pine : Sort.Aspen : sort < 3 ? Sort.Aspen : sort < 6 ? Sort.Pine : sort < 9 ? Sort.Fir : Sort.Snag));
            }
            return all;
        }

        /// <summary>Everything that grows and is taken, in the order of RanchNumbers.Plants.</summary>
        public readonly List<Place> Firewood = new List<Place>();

        /// <summary>Bushes to cut, then yarrow, mountain mint and jimsonweed to gather, then white stone in the rocks, see Veins. The same order as in ranch.json.</summary>
        static readonly Dictionary<string, Vector3[]> wild = new Dictionary<string, Vector3[]>
        {
            ["bush"] = new[] { new Vector3(-11.6f, 0, -8.2f), new Vector3(-6.4f, 0, -10.6f), new Vector3(7.4f, 0, -11), new Vector3(11.2f, 0, -8.6f), new Vector3(14.6f, 0, -2.6f), new Vector3(-14.2f, 0, 4.4f), new Vector3(15.8f, 0, 14.6f), new Vector3(-12.6f, 0, 19.4f), new Vector3(7.6f, 0, 21.6f), new Vector3(-3.4f, 0, 25.4f) },
            ["yarrow"] = new[] { new Vector3(4.2f, 0, -9.4f), new Vector3(-13.4f, 0, -5.4f), new Vector3(10.6f, 0, -4.4f) },
            ["herbs"] = new[] { new Vector3(16.8f, 0, 21.4f), new Vector3(9.6f, 0, 27.6f), new Vector3(15.6f, 0, -7.6f) },
            ["jimsonweed"] = new[] { new Vector3(-16.6f, 0, -6.8f), new Vector3(16.4f, 0, 17.8f), new Vector3(-12.2f, 0, 14.6f) }
        };

        /// <summary>Where bushes grow: nobody lies down there.</summary>
        readonly List<Vector3> thickets = new List<Vector3>();

        /// <summary>Everything that stands in the way: the middle and how wide.</summary>
        readonly List<(Vector3 at, float far)> things = new List<(Vector3, float)>();

        /// <summary>The place before the house is lived in: boxes, tools, a broken wheel, bushes and flowers by the cart track.</summary>
        void Dooryard()
        {
            // Two boxes, a rake and a fork lean on them.
            var g = Shapes.Group("Ящики и грабли", transform, new Vector3(6.6f, 0, -6.4f), -18); things.Add((g.localPosition, 1.2f));
            Shapes.Thing("Crate", g, new Vector3(0, 0, 0.1f), 4, 1.25f); Shapes.Thing("Crate", g, new Vector3(0.95f, 0, 0.25f), 97, 1.05f); Shapes.Thing("Crate", g, new Vector3(0.1f, 0.5f, 0.12f), 18, 0.9f); Shapes.Thing("Bucket", g, new Vector3(-0.95f, 0, 0.1f), 130, 0.8f);
            Tool(g, new Vector3(-0.3f, 0, -0.66f), -25, 4, true); Tool(g, new Vector3(0.95f, 0, -0.62f), -30, 6, false);
            // A chopping block with an axe and split logs.
            var b = Shapes.Group("Колода", transform, new Vector3(-9.4f, 0, 0.9f), 30); things.Add((b.localPosition, 0.9f));
            new Sculpt(Kind.Bark, 71).Round(Matrix4x4.identity, "#74523A", 12, new Vector2(0.42f, -0.05f), new Vector2(0.36f, 0.1f), new Vector2(0.34f, 0.55f)).Put("Чурбан", b); Shapes.Post(b, new Vector3(0, 0.55f, 0), 0.67f, 0.03f, "#C79E68");
            Shapes.Thing("Axe", b, new Vector3(0.1f, 0.5f, 0.05f), 60, 1.3f, 0, 28);
            for (int i = 0; i < 6; i++) { var half = new Sculpt(Kind.Wood, 72 + i).Round(Matrix4x4.identity, "#C79E68", 6, 1, true, null, 0, 180, new Vector2(0.14f, -0.28f), new Vector2(0.14f, 0.28f)).Put("Полено", b, new Vector3(0.75f + i % 3 * 0.24f, 0.08f + i / 3 * 0.16f, -0.25f)); half.transform.localRotation = Quaternion.Euler(0, i * 9, 90); }
            // A wheel from somebody's cart lies against a stone.
            var w = Shapes.Group("Старое колесо", transform, new Vector3(12.2f, 0, -1.6f), 62); things.Add((w.localPosition, 0.7f)); Shapes.Thing("Boulder", w, new Vector3(0, -0.1f, 0.42f), 20, 0.3f); Wheel(w, new Vector3(0, 0.56f, 0), 20);
            // A hand barrow with two sacks, and the boards that somebody began to sort.
            var c = Shapes.Group("Тачка", transform, new Vector3(3, 0, -8), 205); things.Add((c.localPosition, 1)); Barrow(c);
            var d = Shapes.Group("Доски", transform, new Vector3(-6.8f, 0, -6.6f), 24); things.Add((d.localPosition, 1)); var old = new Sculpt(Kind.Wood, 88);
            for (int i = 0; i < 9; i++) old.Box(Sculpt.At(old.R(-0.12f, 0.12f), 0.04f + i / 3 * 0.065f, (i % 3 - 1) * 0.25f + old.R(-0.03f, 0.03f), 0, old.R(-5, 5), 0), new Vector3(old.R(1.5f, 2.1f), 0.05f, 0.2f), old.Pick("#938877", "#857B6D", "#9A8364"), 0.01f);
            old.Box(Sculpt.At(1.35f, 0.035f, 0.75f, 0, 52, 0), new Vector3(1.3f, 0.05f, 0.18f), "#857B6D", 0.01f); old.Box(Sculpt.At(-1.1f, 0.035f, -0.85f, 0, -24, 0), new Vector3(0.9f, 0.05f, 0.18f), "#9A8364", 0.01f); old.Put("Старые доски", d);
            // Weeds come through the trodden earth.
            var weeds = new Sculpt(Kind.Leaf, 89);
            for (int i = 0; i < 170; i++) { float x = weeds.R(-10, 10), z = weeds.R(-9, 4.6f); if (Land.ToPath(x, z) < 1 || Mathf.Abs(x) < 1.6f && z > 2) continue; for (int k = 0; k < 1 + i % 3; k++) Plants.Grass(weeds, new Vector3(x + weeds.R(-0.35f, 0.35f), 0, z + weeds.R(-0.35f, 0.35f)), weeds.R(0.3f, 0.7f), 4, i % 2 == 0); }
            weeds.Put("Трава во дворе", transform);
            // Chips and straw around.
            var bits = new Sculpt(Kind.Wood, 75);
            for (int i = 0; i < 120; i++) { float a = bits.R(0, 6.28f), far = bits.R(0.3f, 2); bits.Box(Sculpt.At(-9.4f + Mathf.Cos(a) * far, 0.015f, 0.9f + Mathf.Sin(a) * far, bits.R(-12, 12), bits.R(0, 360), 0), new Vector3(bits.R(0.05f, 0.14f), 0.014f, bits.R(0.02f, 0.05f)), bits.Pick("#C79E68", "#B9854F", "#D8B67E"), 0.006f); }
            bits.Put("Щепки", transform);
            foreach (var (x, z, size, look) in new[] { (-10.9f, -5.2f, 1.1f, 2), (9.3f, -7.6f, 0.95f, 0), (11.6f, 0.9f, 1.2f, 4), (-11.9f, 1.9f, 1.25f, 1), (4.6f, -11.9f, 1, 5), (-3.9f, -12.2f, 1.1f, 3), (8.2f, 3.2f, 0.8f, 3), (-13.2f, 11.5f, 1.2f, 7) }) { var at = new Vector3(x, 0, z); Plants.Bush(transform, at, size, look); thickets.Add(at); things.Add((at, size * 0.5f)); }
        }

        /// <summary>A wooden rake or an iron hay fork, the head up.</summary>
        internal static void Tool(Transform on, Vector3 at, float leanX, float leanZ, bool rake)
        {
            var g = Shapes.Group(rake ? "Грабли" : "Вилы", on, at); g.localRotation = Quaternion.Euler(-leanX, 0, leanZ);
            var w = new Sculpt(Kind.Wood, rake ? 81 : 82); var m = new Sculpt(Kind.Metal, 83);
            w.Round(Matrix4x4.identity, "#B9854F", 8, new Vector2(0.02f, 0), new Vector2(0.018f, 0.8f), new Vector2(0.016f, 1.75f), new Vector2(0, 1.76f));
            if (rake) { w.Box(Sculpt.At(0, 1.76f, 0), new Vector3(0.66f, 0.05f, 0.05f), "#9A6B40", 0.006f); for (int i = 0; i < 9; i++) w.Box(Sculpt.At(-0.3f + i * 0.075f, 1.74f, 0.07f), new Vector3(0.018f, 0.018f, 0.13f), "#A07A4C", 0.003f); }
            else { m.Box(Sculpt.At(0, 1.72f, 0), new Vector3(0.05f, 0.12f, 0.05f), "#4B4B4B"); m.Box(Sculpt.At(0, 1.79f, 0), new Vector3(0.24f, 0.022f, 0.022f), "#6F7478"); foreach (float x in new[] { -0.11f, 0, 0.11f }) m.Round(Sculpt.At(x, 1.79f, 0, 6), "#8A8F92", 6, new Vector2(0.011f, 0), new Vector2(0.009f, 0.22f), new Vector2(0, 0.36f)); m.Put("Зубья", g); }
            w.Put("Черенок", g);
        }

        static void Barrow(Transform on)
        {
            var w = new Sculpt(Kind.Wood, 86); var iron = new Sculpt(Kind.Metal, 87); string P() => w.Pick("#A37B50", "#8F6B47", "#9A8364");
            foreach (int s in new[] { -1, 1 })
            {
                w.Box(Sculpt.At(s * 0.27f, 0.42f, -0.1f, -7, s * 4, 0), new Vector3(0.05f, 0.06f, 2), P(), 0.01f); w.Box(Sculpt.At(s * 0.29f, 0.2f, -0.45f), new Vector3(0.05f, 0.42f, 0.05f), P(), 0.01f);
                w.Box(Sculpt.At(s * 0.38f, 0.64f, 0.02f, -7, 0, s * -18), new Vector3(0.035f, 0.34f, 0.98f), P(), 0.01f); w.Box(Sculpt.At(0, 0.64f, 0.02f + s * 0.5f, -7 + s * 12, 0, 0), new Vector3(0.72f, 0.34f, 0.035f), P(), 0.01f);
            }
            w.Box(Sculpt.At(0, 0.48f, 0.02f, -7, 0, 0), new Vector3(0.66f, 0.04f, 0.98f), P(), 0.01f); w.Put("Короб", on);
            for (int i = 0; i < 3; i++) iron.Box(Sculpt.At(0, 0.23f, 0.84f, i * 60, 0, 0), new Vector3(0.035f, 0.42f, 0.04f), "#6B4A3A", 0.005f);
            iron.Round(Sculpt.At(0, 0.23f, 0.84f, 0, 0, 90), "#4E4039", 24, 1, true, null, 0, 360, new Vector2(0.2f, -0.03f), new Vector2(0.23f, -0.03f), new Vector2(0.23f, 0.03f), new Vector2(0.2f, 0.03f), new Vector2(0.2f, -0.03f)); iron.Put("Колесо тачки", on);
            var sack = new Sculpt(Kind.Cloth, 90); foreach (var (x, z, a) in new[] { (-0.1f, -0.18f, 12), (0.08f, 0.24f, -20) }) sack.Round(Sculpt.At(x - 0.3f, 0.72f + z * 0.1f, z, 0, a, 0) * Sculpt.At(0, 0, 0, 0, 0, -90), sack.Pick("#B7A17A", "#A8926C"), 14, 0.72f, false, null, 0, 360, new Vector2(0, 0), new Vector2(0.15f, 0.04f), new Vector2(0.2f, 0.2f), new Vector2(0.19f, 0.42f), new Vector2(0.06f, 0.54f), new Vector2(0.1f, 0.62f), new Vector2(0, 0.62f)); sack.Put("Мешки", on);
        }

        internal static void Wheel(Transform on, Vector3 at, float lean)
        {
            var g = Shapes.Group("Колесо", on, at); g.localRotation = Quaternion.Euler(lean, 0, 0); var w = new Sculpt(Kind.Wood, 84); var m = new Sculpt(Kind.Metal, 85);
            for (int i = 0; i < 12; i++) { if (i == 4) continue; w.Box(Sculpt.At(0, 0, 0, 0, 0, i * 30) * Sculpt.At(0, 0.54f, 0), new Vector3(0.295f, 0.08f, 0.07f), w.Pick("#8B6A48", "#7A5A3C", "#857B6D"), 0.004f); if (i != 7) w.Box(Sculpt.At(0, 0, 0, 0, 0, i * 30) * Sculpt.At(0, 0.3f, 0), new Vector3(0.035f, 0.44f, 0.035f), "#938877", 0.003f); }
            w.Round(Sculpt.At(0, 0, 0, 90), "#6E5139", 12, new Vector2(0, -0.13f), new Vector2(0.07f, -0.13f), new Vector2(0.1f, 0), new Vector2(0.07f, 0.13f), new Vector2(0, 0.13f)); w.Put("Обод и спицы", g);
            m.Round(Sculpt.At(0, 0, 0, 90), "#6B4A3A", 28, 1, true, null, 30, 290, new Vector2(0.582f, -0.036f), new Vector2(0.592f, -0.036f), new Vector2(0.592f, 0.036f), new Vector2(0.582f, 0.036f)); m.Put("Шина", g);
        }

        void Trees(int count)
        {
            foreach (var (at, what) in Grove(count)) { var p = TreeSpot.Make(transform, Firewood.Count, at, what); Places.Add(p); Firewood.Add(p); }
            foreach (var (id, all) in wild) foreach (var at in all) { thickets.Add(at); var p = TreeSpot.Small(transform, Firewood.Count, id, new Vector3(at.x, Land.Height(at.x, at.z), at.z)); Places.Add(p); Firewood.Add(p); }
            // White stone shows in the walls of the rocks. The seed will belong to the map when maps become random.
            var veins = Veins.Find(7, 5, new Rect(28, 4, 20, 32), 3.4f, new Vector3(-0.45f, 0, -1), at => Paths.Knows(at) && Land.ToStream(at.x, at.z) > 4);
            for (int i = 0; i < veins.Count; i++) { var p = TreeSpot.Marble(transform, Firewood.Count, veins[i], i); Places.Add(p); Firewood.Add(p); }
        }

        readonly List<GameObject> logs = new List<GameObject>();

        /// <summary>The pile by the wall shows how much wood there is.</summary>
        void Woodpile()
        {
            var g = Shapes.Group("Дрова", transform, new Vector3(-11.3f, 0, 8.4f), 90);
            for (int row = 0, k = 0; row < 4; row++)
                for (int i = 0; i < 6 - row; i++, k++) { var one = Shapes.Group("Полено", g, Vector3.zero); Log(one, new Vector3(0, 0.2f + row * 0.35f, (i + row * 0.5f) * 0.41f - 1), 1.5f, 0.2f, 3); logs.Add(one.gameObject); }
            ShowWood(0);
        }

        public void ShowWood(int wood) { for (int i = 0; i < logs.Count; i++) logs[i].SetActive(i < wood); }

        void Greenery()
        {
            var g = Shapes.Group("Зелень", transform, Vector3.zero);
            var rnd = new System.Random(21);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            Vector3 On(float x, float z) => new Vector3(x, Land.Height(x, z), z);
            // The forest: thick firs, a few golden aspens at the edge.
            for (int i = 0, n = 0; i < 900 && n < 165; i++)
            {
                // Beyond our land: thick in the west, in the north behind the stable and a strip in the south.
                int part = i % 10; float x = part < 6 ? R(-93, Woods - 1.5f) : part < 8 ? R(-64, -20) : R(-64, 30), z = part < 6 ? R(-86, 62) : part < 8 ? R(33, 58) : R(-88, -71);
                if (Land.ToPath(x, z) < 2.6f || Land.ToStream(x, z) < 5) continue;
                n++;
                int sort = rnd.Next(12); if (x > Woods - 6 && sort < 3) Plants.Aspen(g, On(x, z), R(0.85f, 1.3f), i); else if (sort < 7) Plants.Pine(g, On(x, z), R(0.8f, 1.25f), i); else if (sort == 7) Plants.Snag(g, On(x, z), R(0.9f, 1.3f), i); else Plants.Fir(g, On(x, z), R(0.85f, 1.55f), i);
            }
            for (int i = 0; i < 17; i++) { float x = R(-20, 30), z = R(36, 48); if (Land.ToPath(x, z) < (z > 39 ? 5.5f : 2.6f)) continue; if (i % 4 == 0) Plants.Aspen(g, On(x, z), R(0.9f, 1.3f), i); else if (i % 4 == 1) Plants.Pine(g, On(x, z), R(0.8f, 1.2f), i); else Plants.Fir(g, On(x, z), R(0.8f, 1.4f), i); }
            foreach (var a in new[] { new Vector3(50, 0, -22), new Vector3(53.5f, 0, -19.5f), new Vector3(48.5f, 0, -30), new Vector3(57, 0, -17) }) Plants.Aspen(g, On(a.x, a.z), R(0.85f, 1.2f), (int)a.x);
            foreach (var (x, z, size) in new[] { (48.5f, -38, 1.05f), (47, -52, 1.15f), (62, -14, 1), (44.5f, -4.5f, 0.9f) }) if (Land.ToStream(x, z) > 2.6f) Plants.Cottonwood(g, On(x, z), size, (int)(x + 50));
            foreach (var (x, z, size) in new[] { (27.5f, 37, 1.2f), (52, -6, 1.1f), (51, -44, 1), (56, -28, 1.2f) }) if (Land.ToPath(x, z) > 2.4f) Plants.Juniper(g, On(x, z), size, (int)(x + 50));
            bool Clear(float x, float z, float yard) => Land.ToYard(x, z) > yard && Land.ToPath(x, z) > 1.5f && Land.ToStream(x, z) > 3.2f;
            for (int i = 0; i < 330; i++)
            {
                float x = R(-64, 48), z = R(-68, 40);
                if (Clear(x, z, 2.2f) && ToFence(x, z) > 1.3f && (x < -21 || x > 17 || z > 23 || z < -13 || i % 5 == 0)) { Plants.Bush(g, On(x, z), R(0.8f, 1.5f), i); thickets.Add(On(x, z)); }
            }
            // Grass grows where the ground is painted green.
            Plants.Lawn(g, (x, z) => Clear(x, z, -0.2f));
            var grass = new Sculpt(Kind.Leaf, 22);
            for (int i = 0; i < 8500; i++)
            {
                float x = R(-64, 40), z = R(-68, 40), thick = Land.Grass(x, z);
                if (thick < R(0.35f, 0.85f) || !Clear(x, z, R(-0.3f, 2))) continue;
                Plants.Grass(grass, On(x, z), R(0.55f, 1.15f), 4, thick < 0.6f);
            }
            // Flowers of southern California grow in drifts, each sort by itself: poppies and lupines on the meadow, paintbrush and dry grass where it is bare.
            var sorts = new[] { Sprig.Poppy, Sprig.Lupine, Sprig.Clarkia, Sprig.Poppy, Sprig.Paintbrush, Sprig.Lupine, Sprig.DryGrass, Sprig.Clarkia }; var drifts = new Dictionary<int, Sculpt>();
            for (int i = 0, n = 0; i < 2000 && n < 170; i++)
            {
                float x = R(-60, 34), z = R(-66, 36); if (!Clear(x, z, 0.4f)) continue;
                var what = sorts[n++ % sorts.Length]; int corner = (x > 0 ? 1 : 0) + (z > 0 ? 2 : 0); if (!drifts.TryGetValue(corner, out var s)) drifts[corner] = s = new Sculpt(Kind.Sprig, 23 + corner);
                float wide = R(0.8f, 2.2f); int many = (int)(wide * (what == Sprig.DryGrass ? 7 : 13));
                for (int k = 0; k < many; k++)
                {
                    float a = R(0, 6.283f), far = Mathf.Sqrt(R(0, 1)) * wide, fx = x + Mathf.Cos(a) * far * 1.5f, fz = z + Mathf.Sin(a) * far; if (!Clear(fx, fz, 0)) continue;
                    float size = what == Sprig.Lupine ? R(0.55f, 0.85f) : what == Sprig.Paintbrush ? R(0.45f, 0.65f) : what == Sprig.DryGrass ? R(0.6f, 1) : R(0.4f, 0.6f); Plants.Flower(s, what, On(fx, fz), size, 2 + k % 2); if (what != Sprig.DryGrass) blooms.Add(On(fx, fz));
                }
            }
            foreach (var s in drifts.Values) s.Put("Цветы", g).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 70; i++) { float x = R(-9.2f, 9.2f); if (Mathf.Abs(x) > 2.9f) Plants.Grass(grass, new Vector3(x, 0, 5.5f + R(-0.25f, 0.2f)), R(0.7f, 1.4f), 5, i % 3 == 0); }
            for (int i = 0; i < 60; i++) Plants.Grass(grass, new Vector3((i % 2 * 2 - 1) * R(9.4f, 9.9f), 0, R(6, 19)), R(0.7f, 1.4f), 5, i % 3 == 0);
            grass.Put("Трава", g).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pebbles = new Sculpt(Kind.Stone, 24);
            for (int i = 0; i < 420; i++) { float k = Mathf.Lerp(0.025f, 0.16f, Mathf.Pow(R(0, 1), 3)), x = R(-22, 22), z = R(-24, 26); if (Mathf.Abs(x) > 9.5f || z < 5 || z > 20) if (Land.ToStream(x, z) > 3) pebbles.Rock(Sculpt.At(x, 0, z), new Vector3(k, k * 0.6f, k * 0.8f), pebbles.Pick("#A98F68", "#9A8F82", "#B08A6A"), 0.2f, 3, 6); }
            pebbles.Put("Камешки", g);
        }
    }
}
