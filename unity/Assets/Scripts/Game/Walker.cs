using System;
using System.Collections.Generic;
using UnityEngine;
using Westward.Rules;

namespace Westward
{
    /// <summary>A place where a free man spends his time.</summary>
    public class Rest
    {
        public enum Way { Lie, Whittle, Doze, Rock, Fish }
        public Way Kind; public Vector3 At; public float Turn, Seat;
        /// <summary>On a porch or a landing: the height is given, not taken from the ground. Tilt: a rocking chair leans with him.</summary>
        public bool Fixed; public Func<float> Tilt;
        public Walker By;
    }

    /// <summary>One man in the yard: walks, works with his hands, goes on errands, rests when nobody needs him.</summary>
    public class Walker : MonoBehaviour
    {
        /// <summary>Metres a second: an idle stroll, a usual step, a hurried one for a long way, a run.</summary>
        const float Stroll = 1.15f, Usual = 1.6f, Hurry = 2.1f, Fast = 4.2f, WorkSeconds = 1.4f;
        public Person Who;
        /// <summary>Everybody who walks now: the gates open for them.</summary>
        public static readonly List<Walker> All = new List<Walker>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
        public Vector3 Home;
        public Paths Paths;
        /// <summary>In the town: where the next step leads if a cart is in the way. The same place means to wait.</summary>
        public Func<Vector3, Vector3, Vector3> Around;
        /// <summary>Asks the yard for a free place to rest.</summary>
        public Func<Walker, Rest> FindRest;
        public bool Chosen;
        public Rest Rest { get; private set; }

        readonly Queue<Vector3> way = new Queue<Vector3>();
        class Chore { public Vector3 At; public float Near, Far; public string Tool; public int Hits; public Action Hit, Done; }
        readonly List<Chore> chores = new List<Chore>();
        Vector3[] beyond; // the end of the way outside the yard
        Vector3 unload;
        bool out1, away, stroll, run;
        Action done;
        float working, step, swing, pause, idle, wait = 5, speed, own;
        int hits;
        Transform body;
        Human figure;
        /// <summary>For pictures: he freezes in this stance.</summary>
        /// <summary>In a battle the stances come from outside, the weapon is in his hands.</summary>
        public void Act(Stance p, float speed, Armed w, float dt)
        {
            Hands(w); pistol.transform.localRotation = Quaternion.identity; figure.Bones.Take(p, speed, dt);
        }
        void Hands(Armed w) { enabled = false; if (!rifle) Arm1(); foreach (var t in tools) t.SetActive(false); axe.SetActive(false); pick.SetActive(false); hammer.SetActive(false); rifle.SetActive(w == Armed.Rifle); pistol.SetActive(w == Armed.Revolver); machete.SetActive(w == Armed.Machete); bow.SetActive(w == Armed.Bow); }
        /// <summary>In a battle too: a ready movement of the whole body at this second. The bow bends after the right hand, draw is how far the string follows it, arrow tells if it lies on the string.</summary>
        public void Play(Motion m, float seconds, Armed w, Skeleton.Fit fit, float dt, float draw = 0, bool arrow = false)
        {
            Hands(w); var b = figure.Bones; fit.Belly = Mathf.Max(0, Build.Girth - 1) * 0.1f * Mathf.InverseLerp(0.5f, 0.15f, m.At(seconds).Place(Motion.Hips).y); b.Play(m, seconds, w, fit, dt); if (w == Armed.Revolver) pistol.transform.rotation = b.Pistol; if (w != Armed.Bow) return;
            var rest = new Vector3(0, 0, -0.17f); var nock = Vector3.Lerp(rest, bow.transform.InverseTransformPoint(b.HandR.TransformPoint(Skeleton.Held(1) + Vector3.down * 0.03f)), draw); float bent = Mathf.Clamp01((rest.z - nock.z) / 0.5f);
            for (int i = 0; i < 2; i++) { int s = i * 2 - 1; limbs[i].localRotation = Quaternion.Euler(-s * bent * 13, 0, 0); Vector3 tip = bow.transform.InverseTransformPoint(limbs[i].TransformPoint(new Vector3(0, s * 0.66f, -0.17f))), way = nock - tip; strings[i].localPosition = tip; strings[i].localRotation = Quaternion.LookRotation(way); strings[i].localScale = new Vector3(1, 1, way.magnitude); }
            shaft.gameObject.SetActive(arrow); shaft.localPosition = nock; shaft.localRotation = Quaternion.LookRotation(new Vector3(0.012f, 0.03f, 0) - nock);
        }
        /// <summary>The next movement grows out of this one in so many seconds.</summary>
        public void Blend(float seconds) => figure.Bones.Fade(seconds);
        readonly Transform[] limbs = new Transform[2], strings = new Transform[2]; Transform shaft;
        public Build Build => figure.Build;
        /// <summary>The middle of the face in the world.</summary>
        public Vector3 Eyes => figure.Bones.Head.TransformPoint(figure.Lips + Vector3.up * 0.04f);
        /// <summary>The end of the barrel: smoke and fire come from here.</summary>
        public Transform Muzzle(Armed w) => (w == Armed.Rifle ? rifle : pistol).transform.Find("Дуло");
        GameObject rifle, pistol, machete, bow;
        void Arm1()
        {
            var bones = figure.Bones; Vector2 V(float r, float y) => new Vector2(r, y); Transform Made(string name, Transform hand, Vector3 end, Sculpt wood, Sculpt iron) { var t = Shapes.Group(name, hand, hand == bones.Tool ? Vector3.zero : Skeleton.Held(1)); wood.Put("Дерево", t); iron.Put("Железо", t); Shapes.Group("Дуло", t, end); return t; }
            // A lever rifle: z along the barrel, the trigger in the middle.
            var w = new Sculpt(Kind.Wood, 21); var m = new Sculpt(Kind.Metal, 22); const string nut = "#6E4427", blue = "#3C3F44", brass = "#A98443";
            w.Net(Matrix4x4.identity, nut, 7, 10, true, (r, i) => { float u = r / 7f, a = -i * Mathf.PI * 2 / 10, tall = Mathf.Lerp(0.058f, 0.02f, Mathf.Pow(u, 0.7f)); return new Vector3(Mathf.Cos(a) * Mathf.Lerp(0.02f, 0.016f, u), Mathf.Sin(a) * tall - Mathf.Lerp(0.07f, 0.012f, Mathf.Pow(u, 0.8f)), Mathf.Lerp(-0.37f, -0.03f, u)); });
            m.Box(Sculpt.At(0, -0.07f, -0.372f), new Vector3(0.036f, 0.12f, 0.012f), brass, 0, 0.004f); m.Box(Sculpt.At(0, 0.004f, 0.06f), new Vector3(0.032f, 0.066f, 0.2f), brass, 0, 0.005f);
            w.Box(Sculpt.At(0, -0.006f, 0.29f), new Vector3(0.034f, 0.04f, 0.27f), nut, 0, 0.01f); m.Round(Sculpt.At(0, 0.022f, 0.14f, 90), blue, 8, V(0.0115f, 0), V(0.0095f, 0.56f), V(0.0055f, 0.56f), V(0, 0.55f)); m.Round(Sculpt.At(0, -0.001f, 0.4f, 90), blue, 8, V(0.0085f, 0), V(0.0085f, 0.26f), V(0, 0.262f));
            m.Box(Sculpt.At(0, 0.036f, 0.685f), new Vector3(0.004f, 0.014f, 0.016f), blue); m.Box(Sculpt.At(0, 0.045f, -0.02f, -25), new Vector3(0.01f, 0.03f, 0.014f), blue); foreach (var (y, z, tall, long1) in new[] { (-0.062f, 0.0f, 0.008f, 0.12f), (-0.045f, 0.058f, 0.04f, 0.007f), (-0.045f, -0.058f, 0.04f, 0.007f) }) m.Box(Sculpt.At(0, y, z), new Vector3(0.012f, tall, long1), blue);
            rifle = Made("Винтовка", bones.Tool, new Vector3(0, 0.022f, 0.72f), w, m).gameObject;
            // A revolver: the grip goes along z of the fist, the barrel along minus y, away from the forearm.
            w = new Sculpt(Kind.Wood, 23); m = new Sculpt(Kind.Metal, 24); w.Box(Sculpt.At(0, 0.01f, -0.012f, 12), new Vector3(0.026f, 0.036f, 0.1f), nut, 0, 0.01f); m.Box(Sculpt.At(0, -0.045f, 0.052f), new Vector3(0.02f, 0.11f, 0.046f), blue, 0, 0.004f);
            m.Round(Sculpt.At(0, -0.03f, 0.055f, 180), "#4A4D52", 10, V(0, 0), V(0.021f, 0.002f), V(0.021f, 0.045f), V(0, 0.047f)); m.Round(Sculpt.At(0, -0.09f, 0.066f, 180), blue, 8, V(0.0095f, 0), V(0.0085f, 0.17f), V(0.005f, 0.17f), V(0, 0.165f)); m.Box(Sculpt.At(0, -0.25f, 0.078f), new Vector3(0.004f, 0.012f, 0.01f), blue); m.Box(Sculpt.At(0, 0.014f, 0.078f, 30), new Vector3(0.009f, 0.012f, 0.026f), blue); m.Box(Sculpt.At(0, -0.05f, 0.012f), new Vector3(0.007f, 0.05f, 0.005f), brass);
            pistol = Made("Револьвер", bones.HandR, new Vector3(0, -0.27f, 0.066f), w, m).gameObject;
            w = new Sculpt(Kind.Wood, 25); m = new Sculpt(Kind.Metal, 26); w.Box(Sculpt.At(0, 0, 0), new Vector3(0.026f, 0.034f, 0.13f), nut, 0, 0.008f);
            m.Net(Matrix4x4.identity, "#9A9DA0", 6, 6, true, (r, i) => { float u = r / 6f, a = -i * Mathf.PI / 3; float wide = Mathf.Lerp(0.021f, 0.033f, u) * (r == 6 ? 0.25f : 1); return new Vector3(Mathf.Sin(a) * 0.0022f, Mathf.Cos(a) * wide - u * u * 0.03f, 0.065f + u * 0.46f); }); machete = Made("Мачете", bones.HandR, Vector3.zero, w, m).gameObject;
            // A bow: y along it, z to the target. Two limbs bend from the grip, the string has two halves, the arrow goes after the hand.
            w = new Sculpt(Kind.Wood, 27); m = new Sculpt(Kind.Metal, 28); w.Round(Sculpt.At(0, -0.08f, 0), "#4E3220", 10, V(0, 0), V(0.016f, 0), V(0.019f, 0.08f), V(0.016f, 0.16f), V(0, 0.16f)); bow = Made("Лук", bones.Tool, Vector3.zero, w, m).gameObject;
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; limbs[i] = Shapes.Group("Плечо лука", bow.transform, Vector3.zero); w = new Sculpt(Kind.Wood, 29);
                w.Net(Matrix4x4.identity, "#7A5233", 12, 8, true, (r, k) => { float u = r / 12f, a = -k * Mathf.PI / 4 * s; var c = new Vector3(0, s * Mathf.Lerp(0.07f, 0.67f, u), 0.05f * Mathf.Sin(u * 2.6f) - 0.2f * u * u); return c + new Vector3(Mathf.Cos(a) * Mathf.Lerp(0.017f, 0.007f, u), 0, Mathf.Sin(a) * Mathf.Lerp(0.011f, 0.006f, u)); }); w.Put("Дерево", limbs[i]);
                strings[i] = Shapes.Group("Тетива", bow.transform, Vector3.zero); var c1 = new Sculpt(Kind.Plain, 30); c1.Box(Sculpt.At(0, 0, 0.5f), new Vector3(0.004f, 0.004f, 1), "#D8CDB6", 0, 0); c1.Bare("Нить", strings[i]);
            }
            shaft = Shapes.Group("Стрела", bow.transform, Vector3.zero); w = new Sculpt(Kind.Wood, 31); m = new Sculpt(Kind.Metal, 32); var fletch = new Sculpt(Kind.Plain, 33); w.Round(Sculpt.At(0, 0, 0, 90), "#B08A58", 6, V(0, 0), V(0.0045f, 0), V(0.0045f, 0.78f), V(0, 0.78f)); m.Round(Sculpt.At(0, 0, 0.77f, 90), "#4A4D52", 6, V(0, 0), V(0.011f, 0.012f), V(0, 0.06f));
            for (int i = 0; i < 3; i++) fletch.Box(Matrix4x4.Rotate(Quaternion.Euler(0, 0, i * 120)) * Sculpt.At(0, 0.016f, 0.07f), new Vector3(0.002f, 0.024f, 0.1f), i == 0 ? "#A33B2A" : "#E4DAC4", 0, 0); w.Put("Дерево", shaft); m.Put("Железо", shaft); fletch.Bare("Перья", shaft);
        }
        public void Freeze(Func<Build, Stance> how, bool carves = false) { enabled = false; foreach (var t in tools) t.SetActive(carves); axe.SetActive(false); pick.SetActive(false); var p = how(figure.Build); axe.SetActive(p.ToolAlong != Vector3.zero); figure.Bones.Take(p, 1, 0); }
        GameObject buckets, sack, axe, pick, hammer, straw, ring;
        BoxCollider touch;
        Stance now;

        /// <summary>Does something in the yard with his own hands, one thing after another.</summary>
        public bool AtChores => chores.Count > 0;
        /// <summary>On an errand from which he must come back first.</summary>
        public bool Gone => out1 || done != null || working > 0;
        public bool Walks => way.Count > 0;

        public static Walker Make(Transform parent, Person who, Vector3 home, Paths paths)
        {
            var g = Shapes.Group(who.Name, parent, home, 180);
            var w = g.gameObject.AddComponent<Walker>();
            w.Who = who; w.Home = home; w.Paths = paths; w.own = Mathf.Repeat(who.Name.Length * 0.37f + home.x * 0.31f, 1);
            w.body = Shapes.Group("Тело", g, Vector3.zero);
            w.touch = w.body.gameObject.AddComponent<BoxCollider>();
            w.ring = Shapes.Ring(g, Vector3.zero, 0.62f, "#FFD66B");
            w.Dress();
            w.Mark(false);
            return w;
        }

        /// <summary>He does not work here any more.</summary>
        public void Leave() { if (Rest != null) Come(Home); gameObject.SetActive(false); Destroy(gameObject); }

        /// <summary>Builds the body again: new looks or new upgrades on the clothes.</summary>
        public void Dress()
        {
            bool water = buckets && buckets.activeSelf, load = sack && sack.activeSelf, chops = axe && axe.activeSelf, digs = pick && pick.activeSelf, nails = hammer && hammer.activeSelf;
            for (int i = body.childCount - 1; i >= 0; i--) { var old = body.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
            figure = new Human(body, Who.Looks, Who.Outfit, Who.IsOwner); var bones = figure.Bones;
            body.localScale = Vector3.one * Who.Looks.Height * 1.05f;
            Transform Tool(string name, Transform hand, Quaternion turn, Action<Sculpt, Sculpt> shape)
            {
                var t = Shapes.Group(name, hand, hand == bones.Tool ? Vector3.zero : Skeleton.Held(hand == bones.HandL ? -1 : 1)); t.localRotation = turn;
                var wood = new Sculpt(Kind.Wood, 7); var iron = new Sculpt(Kind.Metal, 8); shape(wood, iron); wood.Put("Дерево", t); iron.Put("Железо", t);
                return t;
            }
            Vector2 V(float r, float y) => new Vector2(r, y);
            axe = Tool("Топор", bones.Tool, Quaternion.identity, (w, m) =>
            {
                w.Round(Sculpt.At(0, 0, -0.12f, 90), "#A97C4C", 8, 0.7f, false, null, 0, 360, V(0.022f, 0), V(0.017f, 0.1f), V(0.016f, 0.55f), V(0.019f, 0.84f), V(0, 0.85f));
                m.Net(Sculpt.At(0, 0, 0.66f), "#8A8F92", 4, 8, true, (r, i) => { float y = r / 4f, a = i * Mathf.PI / 4; float wide = Mathf.Lerp(0.055f, 0.1f, y * y), thick = Mathf.Lerp(0.026f, 0.001f, y); return new Vector3(Mathf.Sign(Mathf.Sin(a) + 1e-4f) * Mathf.Min(1, Mathf.Abs(Mathf.Sin(a)) * 1.5f) * thick, 0.05f - y * 0.2f, Mathf.Cos(a) * wide); }, (p, c) => p.y < -0.12f ? Sculpt.Tone(c, 1.6f) : c);
            }).gameObject;
            pick = Tool("Кирка", bones.Tool, Quaternion.identity, (w, m) =>
            {
                w.Round(Sculpt.At(0, 0, -0.12f, 90), "#A97C4C", 8, 0.7f, false, null, 0, 360, V(0.022f, 0), V(0.017f, 0.1f), V(0.016f, 0.55f), V(0.021f, 0.86f), V(0, 0.87f));
                foreach (int s in new[] { -1, 1 }) m.Round(Sculpt.At(0, 0, 0.69f, s < 0 ? 180 : 0), "#6F7478", 6, 1, false, p => p + new Vector3(0, 0, -s * p.y * p.y * 0.7f), 0, 360, V(0.03f, 0), V(0.026f, 0.1f), V(0.017f, 0.2f), V(0, 0.3f));
            }).gameObject;
            hammer = Tool("Молоток", bones.HandR, Quaternion.Euler(0, 0, -90), (w, m) =>
            {
                w.Round(Sculpt.At(0, 0, -0.08f, 90), "#A97C4C", 8, V(0.017f, 0), V(0.014f, 0.1f), V(0.013f, 0.36f), V(0, 0.37f));
                m.Box(Sculpt.At(0, -0.02f, 0.25f), new Vector3(0.04f, 0.13f, 0.042f), "#6F7478", 0.002f); m.Box(Sculpt.At(0, 0.06f, 0.25f), new Vector3(0.036f, 0.05f, 0.012f), "#6F7478", 0.002f);
            }).gameObject;
            var blade = Tool("Нож", bones.HandR, Quaternion.identity, (w, m) => { w.Box(Sculpt.At(0, 0, -0.01f), new Vector3(0.02f, 0.026f, 0.1f), "#6E4A2E"); m.Box(Sculpt.At(0, 0, 0.1f), new Vector3(0.005f, 0.024f, 0.13f), "#C9CDCF", 0, 0.002f); });
            var stick = Tool("Палочка", bones.HandL, Quaternion.identity, (w, m) => w.Round(Sculpt.At(0, 0, -0.1f, 90), "#D8B67E", 7, V(0, 0), V(0.013f, 0.01f), V(0.015f, 0.2f), V(0.012f, 0.3f), V(0, 0.36f)));
            tools = new[] { blade.gameObject, stick.gameObject };
            var grass = new Sculpt(Kind.Leaf, 5); // the straw between his teeth
            Vector3 lips = figure.Lips, bend = lips + new Vector3(0.05f, 0.035f, 0.13f), tip = bend + new Vector3(0.04f, -0.01f, 0.09f);
            grass.Leaf(lips, bend, 0.016f, 0.006f, Vector3.up, "#A9A050", "#C9BC68", 0, 0); grass.Leaf(bend, tip, 0.036f, 0.006f, Vector3.up, "#C9BC68", "#DCCB84", 0, 0);
            for (int i = 0; i < 6; i++) { var at = Vector3.Lerp(bend, tip, i / 6f); grass.Leaf(at, at + new Vector3(i % 2 == 0 ? 0.034f : -0.034f, 0.018f, 0.036f), 0.015f, 0.002f, Vector3.up, "#C9BC68", "#E4D79A", 0, 0); }
            straw = grass.Put("Травинка", bones.Head);
            buckets = Shapes.Group("Вёдра", body, Vector3.zero).gameObject;
            foreach (var hand in new[] { bones.HandL, bones.HandR })
            {
                var m = new Sculpt(Kind.Metal, 9); float x = hand == bones.HandL ? -figure.Build.Bucket : figure.Build.Bucket;
                m.Round(Sculpt.At(x, 0.5f, 0), "#8A8F92", 16, V(0, 0), V(0.1f, 0), V(0.135f, 0.25f), V(0.142f, 0.255f), V(0.142f, 0.27f), V(0.128f, 0.27f), V(0.11f, 0.2f), V(0, 0.2f));
                m.Net(Sculpt.At(x, 0.765f, 0), "#6F7478", 12, 6, true, (r, i) => { float a = (r / 12f - 0.5f) * Mathf.PI, q = i * Mathf.PI / 3; return new Vector3(0.006f * Mathf.Cos(q), Mathf.Cos(a) * 0.13f + 0.006f * Mathf.Sin(q), Mathf.Sin(a) * 0.135f); });
                m.Put("Ведро", buckets.transform);
            }
            var bag = new Sculpt(Kind.Burlap, 10);
            var form = new Form(4, (y, a) => 0.014f * Mathf.Sin(a * 0.07f + y * 14), new Ring(-0.3f, 0, 0), new Ring(-0.28f, 0.13f, 0.1f), new Ring(-0.12f, 0.2f, 0.16f), new Ring(0.06f, 0.18f, 0.14f), new Ring(0.2f, 0.08f, 0.07f), new Ring(0.25f, 0.045f, 0.04f), new Ring(0.32f, 0.08f, 0.07f), new Ring(0.33f, 0, 0));
            form.Whole(bag, "#B99A6B", 18); form.Patch(bag, "#7A5A3C", 0.235f, 0.262f, 0, 360, 0.008f);
            sack = bag.Put("Мешок", bones.Chest, new Vector3(0.09f, 0.13f, -0.27f)); sack.transform.localRotation = Quaternion.Euler(-16, 0, -14);
            now = Stance.Stand(Time.time, own, figure.Build); Carry(water, load); Hold(chops ? axe : digs ? pick : nails ? hammer : null); Relaxed(false);
            bones.Take(now, 1, 0);
        }
        GameObject[] tools = new GameObject[0];

        /// <summary>The ring under the feet of the chosen man.</summary>
        public void Mark(bool on) => ring.SetActive(on);
        /// <summary>The mouse is over him: a glowing line around the figure.</summary>
        public void Glow(bool on) => Outline.Set(this, on, body);

        void Carry(bool water, bool load) { buckets.SetActive(water); sack.SetActive(load); }
        void Hold(GameObject tool) { axe.SetActive(tool == axe); pick.SetActive(tool == pick); hammer.SetActive(tool == hammer); }
        void Relaxed(bool there)
        {
            straw.SetActive(there && Rest != null && Rest.Kind == Rest.Way.Lie);
            foreach (var t in tools) t.SetActive(there && Rest != null && Rest.Kind == Rest.Way.Whittle);
            bool low = there && Rest != null && Rest.Kind == Rest.Way.Lie;
            touch.center = new Vector3(0, low ? 0.4f : 1.05f, 0); touch.size = low ? new Vector3(1.1f, 0.9f, 2) : new Vector3(0.85f, 2.2f, 0.85f);
        }

        void Walk(Vector3 to, float atLeast = 0, float atMost = 0.3f)
        {
            way.Clear();
            foreach (var p in Paths.Find(transform.localPosition, to, atLeast, atMost, Occupied)) way.Enqueue(p);
        }

        bool Occupied(Vector3 p)
        {
            foreach (var w in transform.parent.GetComponentsInChildren<Walker>())
                if (w != this && !w.Gone && new Vector2(w.Goal.x - p.x, w.Goal.z - p.z).magnitude < 0.75f) return true;
            return false;
        }
        /// <summary>Where he stands or will stop.</summary>
        public Vector3 Goal { get { var g = transform.localPosition; foreach (var p in way) g = p; return g; } }

        void GetUp()
        {
            if (Rest != null) Rest.By = null;
            Rest = null; idle = 0; stroll = run = false; wait = UnityEngine.Random.Range(5f, 9f); Relaxed(false);
        }

        /// <summary>The player clicked on the ground. He goes there and stays.</summary>
        public void Come(Vector3 to, bool fast = false) { GetUp(); run = fast; wait = 25; Walk(to); }

        public void Face(Vector3 to) { if (!Walks && Rest == null && !AtChores) { to -= transform.position; to.y = 0; transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to), 6 * Time.deltaTime); } }

        /// <summary>Rests from the very beginning, without the walk there.</summary>
        public void StartResting(Rest r) { GetUp(); Rest = r; r.By = this; wait = UnityEngine.Random.Range(40f, 70f); Lay(); transform.localPosition = r.Fixed ? r.At : Grounded(r.At); transform.localRotation = Quaternion.Euler(0, r.Turn, 0); figure.Bones.Take(RestPose(), 1, 0); }

        /// <summary>Where his face and his chest are now: he may stand, sit or lie.</summary>
        /// <summary>For the checks: how deep his hands are in his clothes, in metres.</summary>
        public float Sunk => figure.Bones.Sunk();
        public Vector3 Face1 => figure.Bones.Head.position + figure.Bones.Head.up * 0.1f;
        public Vector3 Chest1 => figure.Bones.Chest.position;
        public bool Lies => Rest != null && Rest.Kind == Rest.Way.Lie && !Walks;

        void Lay() { idle = 0; Relaxed(true); }

        Stance RestPose() => Rest.Kind switch
        {
            Rest.Way.Lie => Stance.Lie(Time.time + own * 9, figure.Build), Rest.Way.Doze => Stance.Doze(Time.time + own * 9, figure.Build),
            Rest.Way.Rock => Stance.Rock(Time.time + own * 9, Rest.Seat / (Who.Looks.Height * 1.05f), Rest.Tilt?.Invoke() ?? 0, figure.Build), Rest.Way.Fish => Stance.Fish(Time.time + Rest.At.x * 1.7f, Rest.Seat / (Who.Looks.Height * 1.05f), Rest.Seat > 0, figure.Build),
            _ => Stance.Whittle(Time.time + own * 9, Rest.Seat / (Who.Looks.Height * 1.05f), figure.Build)
        };

        public void Go(Place place, bool water, Vector3 unloadAt, Action whenBack)
        {
            GetUp();
            done = whenBack; away = place.Away; out1 = true; unload = unloadAt;
            Carry(water, false);
            int inside = place.Way.Length - 1; while (inside > 0 && !Paths.Knows(place.Way[inside])) inside--;
            beyond = new Vector3[place.Way.Length - 1 - inside]; Array.Copy(place.Way, inside + 1, beyond, 0, beyond.Length);
            edge = place.Way[inside];
            Walk(edge);
            foreach (var p in beyond) way.Enqueue(p);
        }
        Vector3 edge;

        public void Do(Vector3 at, float near, float far, string tool, int times, Action hit, Action whenDone)
        {
            chores.Add(new Chore { At = at, Near = near, Far = far, Tool = tool, Hits = times, Hit = hit, Done = whenDone });
            if (chores.Count == 1) Next();
        }

        void Next()
        {
            hits = 0; swing = 0; GetUp(); way.Clear();
            if (chores.Count == 0) { Hold(null); return; }
            Hold(chores[0].Tool == "axe" ? axe : chores[0].Tool == "pick" ? pick : chores[0].Tool == "hammer" || chores[0].Tool == "anvil" ? hammer : null);
            Walk(chores[0].At, chores[0].Near, chores[0].Far);
        }

        void Work()
        {
            var c = chores[0];
            var to = c.At - transform.localPosition; to.y = 0;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to), 14 * Time.deltaTime);
            float was = swing; bool big = c.Tool == "axe" || c.Tool == "pick"; swing += Time.deltaTime * (big ? 0.82f : c.Tool == "hammer" ? 1.6f : c.Tool == "anvil" ? 1.15f : 0.9f);
            float k = swing % 1; Set(big ? Stance.Chop(k, figure.Build) : c.Tool == "anvil" ? Stance.Forge(k, figure.Build) : c.Tool == "hammer" ? Stance.Nail(k, figure.Build) : Stance.Pick(k, figure.Build), hits == 0 && swing < 0.5f ? 14 : 45);
            if ((int)swing == (int)was) return;
            c.Hit();
            if (++hits < c.Hits) return;
            chores.RemoveAt(0);
            c.Done();
            if (c.Tool == "axe" && c.Far > 1.5f) pause = 1.4f;
            Next();
        }

        /// <summary>Night came: be at home, the goods are counted by the rules.</summary>
        public void GoHomeNow()
        {
            foreach (var c in chores) c.Done();
            pause = 0; chores.Clear(); way.Clear(); out1 = false; done = null; working = 0;
            GetUp(); Hold(null); Carry(false, false);
            transform.localPosition = Home;
            transform.localRotation = Quaternion.Euler(0, 180, 0);
            body.gameObject.SetActive(true);
        }

        void Update()
        {
            if (working > 0)
            {
                working -= Time.deltaTime; Set(Stance.Stand(Time.time, own, figure.Build), 12);
                if (working > 0) return;
                body.gameObject.SetActive(true); out1 = false;
                for (int i = beyond.Length - 2; i >= 0; i--) way.Enqueue(beyond[i]);
                if (beyond.Length > 0) way.Enqueue(edge);
                foreach (var p in Paths.Find(edge, unload, 0, 0.3f, Occupied)) way.Enqueue(p);
                if (!buckets.activeSelf) Carry(false, true);
            }
            if (pause > 0) { pause -= Time.deltaTime; Set(Stance.Stand(Time.time, own, figure.Build, true), 12); return; } // looks how the tree falls
            if (way.Count > 0) { Step(); return; }
            speed = 0;
            if (chores.Count > 0) { Work(); return; }
            idle += Time.deltaTime;
            if (Rest != null && Rest.Fixed) { Set(RestPose(), 14); transform.localPosition = Rest.At; transform.localRotation = Quaternion.Euler(0, Rest.Turn, 0) * Quaternion.Euler(Rest.Tilt?.Invoke() ?? 0, 0, 0); return; }
            if (Rest != null) { transform.localPosition = Vector3.MoveTowards(transform.localPosition, Grounded(Rest.At), 1.6f * Time.deltaTime); Set(RestPose(), idle < 1.5f ? 6 : 14); transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(0, Rest.Turn, 0), 6 * Time.deltaTime); if (idle > wait && !Chosen) GetUp(); return; }
            Set(Stance.Stand(Time.time, own, figure.Build), 7);
            if (idle < wait || Chosen || FindRest == null) return;
            idle = 0;
            var r = FindRest(this); if (r == null) return;
            GetUp(); Rest = r; r.By = this; stroll = true; wait = UnityEngine.Random.Range(35f, 60f);
            Walk(r.At);
        }

        void Step()
        {
            var to = way.Peek() - transform.localPosition; to.y = 0;
            float left = to.magnitude; if (way.Count > 1) { var from = way.Peek(); foreach (var p1 in way) { left += (p1 - from).magnitude; from = p1; } }
            float top = run ? Fast : stroll ? Stroll : sack.activeSelf || buckets.activeSelf ? Usual : left > 8 ? Hurry : Usual;
            if (left < 1.1f) top = Mathf.Min(top, Mathf.Lerp(0.55f, top, left / 1.1f)); // the last steps are slower
            speed = Mathf.MoveTowards(speed, top, (run ? 6 : 2.6f) * Time.deltaTime);
            float move = speed * Time.deltaTime;
            if (to.magnitude <= move)
            {
                transform.localPosition = Grounded(way.Dequeue());
                if (way.Count > 0) return;
                if (out1) { working = WorkSeconds; if (away) body.gameObject.SetActive(false); }
                else if (done != null) { Carry(false, false); var d = done; done = null; idle = 0; d(); }
                else if (Rest != null) Lay();
                return;
            }
            var next = transform.localPosition + to.normalized * move;
            if (Around != null)
            {
                var free = Around(transform.localPosition, next); if (free == transform.localPosition) { speed = 0; Set(Stance.Stand(Time.time, own, figure.Build), 8); return; }
                next = free;
            }
            transform.localPosition = Grounded(next);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to), 6 * Time.deltaTime);
            float fast = Mathf.InverseLerp(Hurry, Fast, speed), size = Who.Looks.Height * 1.05f, stride = Stance.Stride(speed) * size; step += move / stride;
            var p = Stance.Walk(step, fast, stride / size, buckets.activeSelf, figure.Build);
            if (axe.activeSelf || pick.activeSelf) p = p.ToolOnShoulder(); else if (sack.activeSelf) p = p.SackOnShoulder();
            Set(p, 34);
        }

        Vector3 Grounded(Vector3 p) => new Vector3(p.x, Paths.Ground(p.x, p.z), p.z);

        void Set(Stance p, float speed) { now = p; figure.Bones.Take(p, speed, Time.deltaTime); }
    }
}
