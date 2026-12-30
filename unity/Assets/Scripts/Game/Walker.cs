using System;
using System.Collections.Generic;
using UnityEngine;
using Westward.Rules;

namespace Westward
{
    /// <summary>A place where a free man spends his time.</summary>
    public class Rest
    {
        public enum Way { Lie, Whittle, Doze }
        public Way Kind; public Vector3 At; public float Turn, Seat;
        public Walker By;
    }

    /// <summary>One man in the yard: walks, works with his hands, goes on errands, rests when nobody needs him.</summary>
    public class Walker : MonoBehaviour
    {
        const float Fast = 5.2f, Slow = 1.9f, WorkSeconds = 1.4f;
        public Person Who;
        public Vector3 Home;
        public Paths Paths;
        /// <summary>Asks the yard for a free place to rest.</summary>
        public Func<Walker, Rest> FindRest;
        public bool Chosen;
        public Rest Rest { get; private set; }

        readonly Queue<Vector3> way = new Queue<Vector3>();
        class Chore { public Vector3 At; public float Near, Far; public bool Axe; public int Hits; public Action Hit, Done; }
        readonly List<Chore> chores = new List<Chore>();
        Vector3[] beyond; // the end of the way outside the yard
        Vector3 unload;
        bool out1, away, stroll;
        Action done;
        float working, step, swing, pause, idle, wait = 5, speed, own;
        int hits;
        Transform body;
        Figure figure;
        GameObject buckets, sack, axe, hammer, straw, ring;
        BoxCollider touch;
        Pose now;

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

        /// <summary>Builds the body again: new looks or new upgrades on the clothes.</summary>
        public void Dress()
        {
            bool water = buckets && buckets.activeSelf, load = sack && sack.activeSelf, chops = axe && axe.activeSelf, nails = hammer && hammer.activeSelf;
            for (int i = body.childCount - 1; i >= 0; i--) { var old = body.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
            figure = new Figure(body, Who.Looks, Who.Outfit, Who.IsOwner);
            body.localScale = Vector3.one * Who.Looks.Height;
            Transform Tool(string name, Transform hand, Quaternion turn, Action<Sculpt, Sculpt> shape)
            {
                var t = Shapes.Group(name, hand, Vector3.zero); t.localRotation = turn;
                var wood = new Sculpt(Kind.Wood, 7); var iron = new Sculpt(Kind.Metal, 8); shape(wood, iron); wood.Put("Дерево", t); iron.Put("Железо", t);
                return t;
            }
            Vector2 V(float r, float y) => new Vector2(r, y);
            axe = Tool("Топор", figure.HandR, Quaternion.Euler(68, 0, 0) * Quaternion.Euler(0, 0, -90), (w, m) =>
            {
                w.Round(Sculpt.At(0, 0, -0.12f, 90), "#A97C4C", 8, 0.7f, false, null, 0, 360, V(0.022f, 0), V(0.017f, 0.1f), V(0.016f, 0.55f), V(0.019f, 0.84f), V(0, 0.85f));
                m.Net(Sculpt.At(0, 0, 0.66f), "#8A8F92", 4, 8, true, (r, i) => { float y = r / 4f, a = i * Mathf.PI / 4; float wide = Mathf.Lerp(0.055f, 0.1f, y * y), thick = Mathf.Lerp(0.026f, 0.001f, y); return new Vector3(Mathf.Sign(Mathf.Sin(a) + 1e-4f) * Mathf.Min(1, Mathf.Abs(Mathf.Sin(a)) * 1.5f) * thick, 0.05f - y * 0.2f, Mathf.Cos(a) * wide); }, (p, c) => p.y < -0.12f ? Sculpt.Tone(c, 1.6f) : c);
            }).gameObject;
            hammer = Tool("Молоток", figure.HandR, Quaternion.Euler(14, 0, 0), (w, m) =>
            {
                w.Round(Sculpt.At(0, 0, -0.08f, 90), "#A97C4C", 8, V(0.017f, 0), V(0.014f, 0.1f), V(0.013f, 0.36f), V(0, 0.37f));
                m.Box(Sculpt.At(0, -0.02f, 0.25f), new Vector3(0.04f, 0.13f, 0.042f), "#6F7478", 0.002f); m.Box(Sculpt.At(0, 0.06f, 0.25f), new Vector3(0.036f, 0.05f, 0.012f), "#6F7478", 0.002f);
            }).gameObject;
            var blade = Tool("Нож", figure.HandR, Quaternion.Euler(10, -30, 0), (w, m) => { w.Box(Sculpt.At(0, 0, -0.01f), new Vector3(0.02f, 0.026f, 0.1f), "#6E4A2E"); m.Box(Sculpt.At(0, 0, 0.1f), new Vector3(0.005f, 0.024f, 0.13f), "#C9CDCF", 0, 0.002f); });
            var stick = Tool("Палочка", figure.HandL, Quaternion.Euler(16, 26, 0), (w, m) => w.Round(Sculpt.At(0, 0, -0.1f, 90), "#D8B67E", 7, V(0, 0), V(0.013f, 0.01f), V(0.015f, 0.2f), V(0.012f, 0.3f), V(0, 0.36f)));
            tools = new[] { blade.gameObject, stick.gameObject };
            var grass = new Sculpt(Kind.Leaf, 5); // the straw between his teeth
            Vector3 lips = new Vector3(0.012f, 0.1f, 0.105f), bend = lips + new Vector3(0.05f, 0.035f, 0.13f), tip = bend + new Vector3(0.04f, -0.01f, 0.09f);
            grass.Leaf(lips, bend, 0.016f, 0.006f, Vector3.up, "#A9A050", "#C9BC68", 0, 0); grass.Leaf(bend, tip, 0.036f, 0.006f, Vector3.up, "#C9BC68", "#DCCB84", 0, 0);
            for (int i = 0; i < 6; i++) { var at = Vector3.Lerp(bend, tip, i / 6f); grass.Leaf(at, at + new Vector3(i % 2 == 0 ? 0.034f : -0.034f, 0.018f, 0.036f), 0.015f, 0.002f, Vector3.up, "#C9BC68", "#E4D79A", 0, 0); }
            straw = grass.Put("Травинка", figure.Head);
            buckets = Shapes.Group("Вёдра", body, Vector3.zero).gameObject;
            foreach (var hand in new[] { figure.HandL, figure.HandR })
            {
                var m = new Sculpt(Kind.Metal, 9); float x = hand == figure.HandL ? -0.31f : 0.31f;
                m.Round(Sculpt.At(x, 0.5f, 0), "#8A8F92", 16, V(0, 0), V(0.1f, 0), V(0.135f, 0.25f), V(0.142f, 0.255f), V(0.142f, 0.27f), V(0.128f, 0.27f), V(0.11f, 0.2f), V(0, 0.2f));
                m.Net(Sculpt.At(x, 0.765f, 0), "#6F7478", 12, 6, true, (r, i) => { float a = (r / 12f - 0.5f) * Mathf.PI, q = i * Mathf.PI / 3; return new Vector3(0.006f * Mathf.Cos(q), Mathf.Cos(a) * 0.13f + 0.006f * Mathf.Sin(q), Mathf.Sin(a) * 0.135f); });
                m.Put("Ведро", buckets.transform);
            }
            var bag = new Sculpt(Kind.Cloth, 10);
            var form = new Form(4, (y, a) => 0.014f * Mathf.Sin(a * 0.07f + y * 14), new Ring(-0.3f, 0, 0), new Ring(-0.28f, 0.13f, 0.1f), new Ring(-0.12f, 0.2f, 0.16f), new Ring(0.06f, 0.18f, 0.14f), new Ring(0.2f, 0.08f, 0.07f), new Ring(0.25f, 0.045f, 0.04f), new Ring(0.32f, 0.08f, 0.07f), new Ring(0.33f, 0, 0));
            form.Whole(bag, "#B99A6B", 18); form.Patch(bag, "#7A5A3C", 0.235f, 0.262f, 0, 360, 0.008f);
            sack = bag.Put("Мешок", figure.Torso, new Vector3(0.1f, 0.34f, -0.25f)); sack.transform.localRotation = Quaternion.Euler(-16, 0, -14);
            Carry(water, load); Hold(chops ? axe : nails ? hammer : null); Relaxed(false);
            Set(now, 1);
        }
        GameObject[] tools = new GameObject[0];

        /// <summary>The ring under the feet of the chosen man.</summary>
        public void Mark(bool on) => ring.SetActive(on);

        void Carry(bool water, bool load) { buckets.SetActive(water); sack.SetActive(load); }
        void Hold(GameObject tool) { axe.SetActive(tool == axe); hammer.SetActive(tool == hammer); }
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
            Rest = null; idle = 0; stroll = false; wait = UnityEngine.Random.Range(5f, 9f); Relaxed(false);
        }

        /// <summary>The player clicked on the ground. He goes there and stays.</summary>
        public void Come(Vector3 to) { GetUp(); wait = 25; Walk(to); }

        public void Face(Vector3 to) { if (!Walks && Rest == null && !AtChores) { to -= transform.position; to.y = 0; transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to), 6 * Time.deltaTime); } }

        /// <summary>Rests from the very beginning, without the walk there.</summary>
        public void StartResting(Rest r) { GetUp(); Rest = r; r.By = this; wait = UnityEngine.Random.Range(40f, 70f); Lay(); transform.localPosition = Grounded(r.At); transform.localRotation = Quaternion.Euler(0, r.Turn, 0); Set(RestPose(), 1); }

        void Lay() { idle = 0; Relaxed(true); }

        Pose RestPose() => Rest.Kind switch
        {
            Rest.Way.Lie => Pose.Lie(Time.time + own * 9, Who.Looks.Girth), Rest.Way.Doze => Pose.Doze(Time.time + own * 9, Who.Looks.Girth),
            _ => Pose.Whittle(Time.time + own * 9, Rest.Seat / Who.Looks.Height, Who.Looks.Girth)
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

        public void Do(Vector3 at, float near, float far, bool withAxe, int times, Action hit, Action whenDone)
        {
            chores.Add(new Chore { At = at, Near = near, Far = far, Axe = withAxe, Hits = times, Hit = hit, Done = whenDone });
            if (chores.Count == 1) Next();
        }

        void Next()
        {
            hits = 0; swing = 0; GetUp(); way.Clear();
            if (chores.Count == 0) { Hold(null); return; }
            Hold(chores[0].Axe ? axe : hammer);
            Walk(chores[0].At, chores[0].Near, chores[0].Far);
        }

        void Work()
        {
            var c = chores[0];
            var to = c.At - transform.localPosition; to.y = 0;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to), 14 * Time.deltaTime);
            float was = swing; swing += Time.deltaTime * (c.Axe ? 1.35f : 2.2f);
            // Slowly back, fast forward.
            float k = swing % 1, lift = k < 0.68f ? Mathf.SmoothStep(0, 1, k / 0.68f) : 1 - Mathf.Pow((k - 0.68f) / 0.32f, 2.2f);
            Set(c.Axe ? Pose.Chop(lift) : Pose.Nail(lift), 30 * Time.deltaTime);
            if ((int)swing == (int)was) return;
            c.Hit();
            if (++hits < c.Hits) return;
            chores.RemoveAt(0);
            c.Done();
            if (c.Axe) pause = 1.4f;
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
                working -= Time.deltaTime; Set(Pose.Stand(Time.time, own), 6 * Time.deltaTime);
                if (working > 0) return;
                body.gameObject.SetActive(true); out1 = false;
                for (int i = beyond.Length - 2; i >= 0; i--) way.Enqueue(beyond[i]);
                if (beyond.Length > 0) way.Enqueue(edge);
                foreach (var p in Paths.Find(edge, unload, 0, 0.3f, Occupied)) way.Enqueue(p);
                if (!buckets.activeSelf) Carry(false, true);
            }
            if (pause > 0) { pause -= Time.deltaTime; Set(Pose.Stand(own * 3, own), 7 * Time.deltaTime); return; } // looks how the tree falls
            if (way.Count > 0) { Step(); return; }
            speed = 0;
            if (chores.Count > 0) { Work(); return; }
            idle += Time.deltaTime;
            if (Rest != null) { transform.localPosition = Vector3.MoveTowards(transform.localPosition, Grounded(Rest.At), 1.6f * Time.deltaTime); Set(RestPose(), 5 * Time.deltaTime); transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(0, Rest.Turn, 0), 6 * Time.deltaTime); if (idle > wait && !Chosen) GetUp(); return; }
            Set(Pose.Stand(Time.time, own), 7 * Time.deltaTime);
            if (idle < wait || Chosen || FindRest == null) return;
            idle = 0;
            var r = FindRest(this); if (r == null) return;
            GetUp(); Rest = r; r.By = this; stroll = true; wait = UnityEngine.Random.Range(35f, 60f);
            Walk(r.At);
        }

        void Step()
        {
            var to = way.Peek() - transform.localPosition; to.y = 0;
            float top = stroll ? Slow : sack.activeSelf || buckets.activeSelf ? Fast * 0.72f : Fast;
            speed = Mathf.MoveTowards(speed, top, 14 * Time.deltaTime);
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
            transform.localPosition = Grounded(transform.localPosition + to.normalized * move);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to), 10 * Time.deltaTime);
            float fast = Mathf.InverseLerp(Slow, Fast, speed);
            step += move * 2 * Mathf.PI / Mathf.Lerp(1.45f, 2.7f, fast);
            bool shoulder = axe.activeSelf || hammer.activeSelf || sack.activeSelf;
            var p = Pose.Walk(step, fast, buckets.activeSelf, Who.Looks.Girth);
            Set(shoulder ? p.OnShoulder() : p, 22 * Time.deltaTime);
        }

        static Vector3 Grounded(Vector3 p) => new Vector3(p.x, Land.Height(p.x, p.z), p.z);

        /// <summary>Bends the joints towards the pose. soft 1 is at once.</summary>
        void Set(Pose p, float soft)
        {
            now = p; var f = figure; soft = Mathf.Clamp01(soft);
            void Turn(Transform t, Vector3 a) => t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(a), soft);
            f.Hips.localPosition = Vector3.Lerp(f.Hips.localPosition, Vector3.up * Figure.HipHeight + p.At, soft);
            Turn(f.Hips, p.Hips); Turn(f.Torso, p.Torso); Turn(f.Head, p.Head); Turn(f.Hat, p.Hat);
            Turn(f.ArmL, p.ArmL); Turn(f.ArmR, p.ArmR); Turn(f.ForeL, p.ForeL); Turn(f.ForeR, p.ForeR);
            Turn(f.LegL, p.LegL); Turn(f.LegR, p.LegR); Turn(f.ShinL, p.ShinL); Turn(f.ShinR, p.ShinR);
            if (!f.SkirtL) return;
            // The coat follows the legs: a little on the walk, all the way when he sits.
            void Skirt(Transform t, float leg, float side) => t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(leg * Mathf.Lerp(0.5f, 0.92f, Mathf.InverseLerp(35, 70, -leg)), 0, side), soft);
            Skirt(f.SkirtL, p.LegL.x, -2); Skirt(f.SkirtR, p.LegR.x, 2);
        }
    }
}
