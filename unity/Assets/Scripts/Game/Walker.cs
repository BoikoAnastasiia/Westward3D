using System;
using System.Collections.Generic;
using UnityEngine;
using Westward.Rules;

namespace Westward
{
    /// <summary>The figure of one man: walks to the place, works a moment, comes back.</summary>
    public class Walker : MonoBehaviour
    {
        const float Speed = 6.5f, WorkSeconds = 1.4f;
        public Person Who;
        public Vector3 Home;
        public string Shirt, Hat;
        public bool Busy => way.Count > 0 || working > 0 || chores.Count > 0;

        readonly Queue<Vector3> way = new Queue<Vector3>();
        Vector3[] back;
        Action done;
        bool away;
        float working, step;
        Transform body, legL, legR, armL, armR;
        GameObject buckets, sack, axe, hammer, ring;

        class Chore { public Vector3[] Way; public Vector3 At; public bool Axe; public int Hits; public Action Hit, Done; }
        readonly List<Chore> chores = new List<Chore>();
        Vector3[] last = new Vector3[0];
        float swing, pause;
        int hits;
        /// <summary>Does something in the yard with his own hands, one thing after another.</summary>
        public bool AtChores => chores.Count > 0;
        /// <summary>On an errand from which he must come back first. On the way home he can be stopped.</summary>
        public bool Gone => back != null || done != null || working > 0;

        public static Walker Make(Transform parent, Person who, Vector3 home, string shirt, string trousers, string hat, string coat, string scarf, string hair)
        {
            var g = Shapes.Group(who.Name, parent, home, 180);
            var w = g.gameObject.AddComponent<Walker>();
            w.Who = who; w.Home = home; w.Shirt = who.IsOwner ? coat : shirt; w.Hat = hat;
            w.body = Shapes.Group("Тело", g, Vector3.zero);
            const string skin = "#D9A27C", boot = "#4A2F20";
            Vector2 V(float r, float y) => new Vector2(r, y);
            Transform Limb(float x, float y, Action<Sculpt> shape)
            {
                var j = Shapes.Group("Сустав", w.body, new Vector3(x, y, 0));
                var s = new Sculpt(Kind.Cloth, 5); shape(s); s.Put("Рукав", j);
                return j;
            }
            void Leg(Sculpt s)
            {
                s.Round(Matrix4x4.identity, trousers, 10, V(0.115f, -0.62f), V(0.13f, -0.55f), V(0.13f, -0.35f), V(0.165f, -0.05f), V(0.12f, 0.08f));
                s.Round(Matrix4x4.identity, boot, 10, V(0.1f, -0.85f), V(0.115f, -0.8f), V(0.125f, -0.52f), V(0.105f, -0.52f));
                s.Round(Sculpt.At(0, -0.86f, 0.08f), boot, 10, 1.75f, false, null, 0, 360, V(0.115f, 0), V(0.12f, 0.05f), V(0.09f, 0.14f), V(0, 0.18f));
            }
            void Arm(Sculpt s)
            {
                string sleeve = who.IsOwner ? coat : shirt;
                s.Round(Matrix4x4.identity, sleeve, 10, V(0.075f, -0.62f), V(0.1f, -0.6f), V(0.09f, -0.35f), V(0.12f, -0.08f), V(0.1f, 0.05f), V(0, 0.09f));
                s.Round(Sculpt.At(0, -0.68f, 0.01f), skin, 8, 0.8f, false, null, 0, 360, V(0, -0.1f), V(0.06f, -0.07f), V(0.075f, 0), V(0.05f, 0.08f));
            }
            w.legL = Limb(-0.15f, 0.87f, Leg); w.legR = Limb(0.15f, 0.87f, Leg);
            w.armL = Limb(-0.36f, 1.52f, Arm); w.armR = Limb(0.36f, 1.52f, Arm);
            var b = new Sculpt(Kind.Cloth, 6); const float flat = 0.68f;
            void Turn(string hex, float from, float to, params Vector2[] line) => b.Round(Matrix4x4.identity, hex, 16, flat, false, null, from, to, line);
            Turn(shirt, 0, 360, V(0.27f, 0.84f), V(0.27f, 1), V(0.31f, 1.25f), V(0.34f, 1.46f), V(0.24f, 1.58f), V(0.1f, 1.66f));
            Turn(boot, 0, 360, V(0.285f, 0.9f), V(0.3f, 0.92f), V(0.3f, 0.99f), V(0.285f, 1));
            if (who.IsOwner) // the long coat from the approved picture, open in front
            {
                Turn(coat, 16, 344, V(0.47f, 0.42f), V(0.4f, 0.7f), V(0.33f, 0.98f), V(0.355f, 1.25f), V(0.385f, 1.47f), V(0.27f, 1.6f), V(0.17f, 1.64f));
                Turn(coat, 28, 332, V(0.2f, 1.55f), V(0.26f, 1.6f), V(0.2f, 1.7f), V(0.17f, 1.66f));
                foreach (float y in new[] { 1.05f, 1.2f, 1.35f }) b.Box(Sculpt.At(0.13f, y, 0.25f), new Vector3(0.04f, 0.04f, 0.03f), "#C9A24A");
            }
            else
            {
                Turn(coat, 24, 336, V(0.3f, 0.97f), V(0.335f, 1.25f), V(0.365f, 1.46f), V(0.26f, 1.585f), V(0.17f, 1.61f));
                foreach (int s in new[] { -1, 1 }) b.Box(Sculpt.At(s * 0.17f, 1.08f, 0.21f), new Vector3(0.11f, 0.03f, 0.03f), trousers);
            }
            // Neckerchief.
            b.Round(Matrix4x4.identity, scarf, 12, 0.85f, false, null, 0, 360, V(0.13f, 1.6f), V(0.2f, 1.62f), V(0.19f, 1.69f), V(0.12f, 1.72f));
            b.Leaf(new Vector3(0, 1.66f, 0.17f), new Vector3(0, 1.4f, 0.27f), 0.24f, 0.02f, Vector3.forward + Vector3.up * 0.3f, scarf, scarf, 0, 0, 0.25f);
            // Head.
            b.Round(Matrix4x4.identity, skin, 14, 1.08f, false, null, 0, 360, V(0.09f, 1.6f), V(0.13f, 1.7f), V(0.175f, 1.78f), V(0.19f, 1.9f), V(0.18f, 2), V(0, 2.1f));
            b.Round(Matrix4x4.identity, hair, 12, 1.1f, false, null, 75, 285, V(0.13f, 1.72f), V(0.195f, 1.78f), V(0.21f, 1.92f), V(0.2f, 2.02f));
            b.Round(Sculpt.At(0, 1.87f, 0.2f, 20), skin, 7, V(0.035f, -0.05f), V(0.025f, 0.01f), V(0.008f, 0.06f));
            foreach (int s in new[] { -1, 1 })
            {
                b.Box(Sculpt.At(s * 0.075f, 1.905f, 0.188f), new Vector3(0.032f, 0.04f, 0.02f), "#2B211B", 0, 0);
                b.Box(Sculpt.At(s * 0.078f, 1.945f, 0.195f, 0, 0, s * -6), new Vector3(0.075f, 0.018f, 0.02f), hair, 0, 0);
            }
            if (who.IsOwner)
            {
                b.Round(Matrix4x4.identity, hair, 14, 1.2f, false, null, -100, 100, V(0.02f, 1.58f), V(0.1f, 1.6f), V(0.165f, 1.68f), V(0.178f, 1.75f), V(0.165f, 1.785f));
                foreach (int s in new[] { -1, 1 }) b.Box(Sculpt.At(s * 0.05f, 1.822f, 0.222f, 0, 0, s * -14), new Vector3(0.1f, 0.035f, 0.03f), hair, 0.004f);
            }
            // Hat: the brim curls up at the sides, the crown has a dent.
            Vector3 Curl(Vector3 p) => p + Vector3.up * (p.x * p.x * 0.42f - p.z * p.z * 0.12f);
            b.Round(Sculpt.At(0, 2.03f, -0.02f, -7), hat, 20, 1.05f, false, Curl, 0, 360, V(0.2f, -0.01f), V(0.39f, -0.015f), V(0.41f, 0.01f), V(0.385f, 0.02f), V(0.215f, 0.03f), V(0.2f, 0.17f), V(0.165f, 0.25f), V(0.1f, 0.255f), V(0, 0.2f));
            b.Round(Sculpt.At(0, 2.03f, -0.02f, -7), who.IsOwner ? "#5B3B26" : "#2F241C", 20, 1.05f, false, Curl, 0, 360, V(0.218f, 0.03f), V(0.222f, 0.045f), V(0.217f, 0.075f), V(0.2f, 0.08f));
            b.Put("Одежда", w.body);
            // Tools lie in the right hand.
            Transform Tool(string name, float len) { var t = Shapes.Group(name, w.armR, new Vector3(0, -0.7f, 0.02f)); Shapes.Box(t, new Vector3(0, 0, len * 0.35f), new Vector3(0.05f, 0.05f, len), "#B58A56"); t.gameObject.SetActive(false); return t; }
            var axe = Tool("Топор", 0.95f); Shapes.Box(axe, new Vector3(0, -0.1f, 0.76f), new Vector3(0.05f, 0.3f, 0.17f), "#8A8F92", 0.01f); w.axe = axe.gameObject;
            var hammer = Tool("Молоток", 0.55f); Shapes.Box(hammer, new Vector3(0, -0.03f, 0.44f), new Vector3(0.09f, 0.26f, 0.1f), "#6F7478", 0.01f); w.hammer = hammer.gameObject;
            w.buckets = Shapes.Group("Вёдра", w.body, Vector3.zero).gameObject;
            foreach (float x in new[] { -0.45f, 0.45f }) Shapes.Post(w.buckets.transform, new Vector3(x, 0.6f, 0.05f), 0.34f, 0.34f, "#8A8F92");
            w.sack = Shapes.Ball(w.body, new Vector3(0, 1.4f, -0.36f), new Vector3(0.6f, 0.7f, 0.5f), "#B99A6B");
            w.Carry(false, false);
            var touch = w.body.gameObject.AddComponent<BoxCollider>(); touch.center = new Vector3(0, 1.15f, 0); touch.size = new Vector3(1.1f, 2.4f, 1.1f);
            w.ring = Shapes.Ring(w.body, Vector3.zero, 0.75f, "#FFD66B");
            w.Mark(false);
            return w;
        }

        /// <summary>The ring under the feet of the chosen man.</summary>
        public void Mark(bool on) => ring.SetActive(on);

        void Carry(bool water, bool load) { buckets.SetActive(water); sack.SetActive(load); }

        public void Go(Place place, bool water, Vector3 unload, Action whenBack)
        {
            done = whenBack; away = place.Away;
            Carry(water, false);
            var points = new List<Vector3>();
            foreach (var p in place.Way) { way.Enqueue(p); points.Insert(0, p); }
            points.RemoveAt(0);
            points.Add(unload); points.Add(Home);
            back = points.ToArray();
        }

        public void Do(Vector3[] route, Vector3 at, bool withAxe, int times, Action hit, Action whenDone)
        {
            bool idle = chores.Count == 0;
            chores.Add(new Chore { Way = route, At = at, Axe = withAxe, Hits = times, Hit = hit, Done = whenDone });
            if (idle) Next();
        }

        /// <summary>Back along the old way to the fork, then along the new one.</summary>
        void Next()
        {
            hits = 0; swing = 0;
            var to = chores.Count > 0 ? chores[0].Way : new Vector3[0];
            var rest = new List<Vector3>(way); rest.Remove(Home); way.Clear();
            if (rest.Count > 0) // stopped on the way home
            {
                int fork = rest.FindIndex(p => Array.IndexOf(to, p) >= 0), from = fork < 0 ? 0 : Array.IndexOf(to, rest[fork]);
                for (int i = 0; i < (fork < 0 ? rest.Count : fork); i++) way.Enqueue(rest[i]);
                for (int i = from; i < to.Length; i++) way.Enqueue(to[i]);
                last = to; Hold(chores[0].Axe ? axe : hammer);
                return;
            }
            int same = 0;
            while (same < to.Length - 1 && same < last.Length - 1 && to[same] == last[same]) same++;
            for (int i = last.Length - 2; i >= same; i--) way.Enqueue(last[i]);
            for (int i = same; i < to.Length; i++) way.Enqueue(to[i]);
            if (chores.Count == 0) way.Enqueue(Home);
            last = to;
            Hold(chores.Count > 0 ? chores[0].Axe ? axe : hammer : null);
        }

        void Hold(GameObject tool) { axe.SetActive(tool == axe); hammer.SetActive(tool == hammer); }

        void Work()
        {
            var c = chores[0];
            var to = c.At - transform.localPosition; to.y = 0;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to), 14 * Time.deltaTime);
            float was = swing; swing += Time.deltaTime * (c.Axe ? 1.7f : 2.6f);
            // Slowly up, fast down.
            float k = swing % 1, lift = k < 0.65f ? Mathf.SmoothStep(0, 1, k / 0.65f) : 1 - Mathf.Pow((k - 0.65f) / 0.35f, 2);
            Pose(0);
            armR.localRotation = Quaternion.Euler(Mathf.Lerp(-38, c.Axe ? -165 : -120, lift), 0, 0);
            armL.localRotation = c.Axe ? Quaternion.Euler(Mathf.Lerp(-42, -150, lift), 0, 14) : Quaternion.Euler(-55, 0, 0);
            body.localRotation = Quaternion.Euler(Mathf.Lerp(14, -6, lift), 0, 0);
            if ((int)swing == (int)was) return;
            c.Hit();
            if (++hits < c.Hits) return;
            body.localRotation = Quaternion.identity;
            chores.RemoveAt(0);
            c.Done();
            if (c.Axe) pause = 1.4f;
            Next();
        }

        /// <summary>Night came: be at home, the goods are counted by the rules.</summary>
        public void GoHomeNow()
        {
            foreach (var c in chores) c.Done();
            pause = 0; chores.Clear(); last = new Vector3[0]; Hold(null); body.localRotation = Quaternion.identity;
            way.Clear(); back = null; done = null; working = 0;
            transform.localPosition = Home;
            transform.localRotation = Quaternion.Euler(0, 180, 0);
            body.gameObject.SetActive(true);
            Carry(false, false);
        }

        void Update()
        {
            if (working > 0)
            {
                working -= Time.deltaTime;
                if (working > 0) return;
                body.gameObject.SetActive(true);
                foreach (var p in back) way.Enqueue(p);
                back = null;
                if (!buckets.activeSelf) Carry(false, true);
            }
            if (pause > 0) { pause -= Time.deltaTime; Pose(0); return; } // looks how the tree falls
            if (way.Count == 0 && chores.Count > 0) { Work(); return; }
            if (way.Count == 0)
            {
                step = 0;
                Pose(0);
                body.localPosition = new Vector3(0, Mathf.Sin(Time.time * 1.6f + Home.x) * 0.012f, 0);
                return;
            }
            var to = way.Peek() - transform.localPosition; to.y = 0;
            float move = Speed * Time.deltaTime;
            if (to.magnitude <= move)
            {
                transform.localPosition = Grounded(way.Dequeue());
                if (way.Count == 0 && back != null) { working = WorkSeconds; Pose(0); if (away) body.gameObject.SetActive(false); }
                else if (way.Count == 1 && back == null && done != null) { Carry(false, false); var d = done; done = null; d(); }
                return;
            }
            transform.localPosition = Grounded(transform.localPosition + to.normalized * move);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to), 12 * Time.deltaTime);
            step += Time.deltaTime * 11;
            Pose(Mathf.Sin(step) * 34);
            body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Cos(step)) * 0.06f, 0);
        }

        static Vector3 Grounded(Vector3 p) => new Vector3(p.x, Land.Height(p.x, p.z), p.z);

        void Pose(float swing)
        {
            legL.localRotation = Quaternion.Euler(swing, 0, 0); legR.localRotation = Quaternion.Euler(-swing, 0, 0);
            float arms = buckets.activeSelf ? 0.15f : 0.8f;
            armL.localRotation = Quaternion.Euler(-swing * arms, 0, -4); armR.localRotation = Quaternion.Euler(swing * arms, 0, 4);
        }
    }
}
