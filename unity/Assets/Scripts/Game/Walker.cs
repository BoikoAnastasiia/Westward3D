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
        public bool Busy => way.Count > 0 || working > 0;

        readonly Queue<Vector3> way = new Queue<Vector3>();
        Vector3[] back;
        Action done;
        bool away;
        float working, step;
        Transform body, legL, legR, armL, armR;
        GameObject buckets, sack;

        public static Walker Make(Transform parent, Person who, Vector3 home, string shirt, string trousers, string hat, bool beard)
        {
            var g = Shapes.Group(who.Name, parent, home, 180);
            var w = g.gameObject.AddComponent<Walker>();
            w.Who = who; w.Home = home; w.Shirt = shirt; w.Hat = hat;
            w.body = Shapes.Group("Тело", g, Vector3.zero);
            Transform Limb(float x, float y, float len, float wide, string hex)
            {
                var j = Shapes.Group("Сустав", w.body, new Vector3(x, y, 0));
                Shapes.Make(PrimitiveType.Capsule, j, new Vector3(0, -len / 2, 0), new Vector3(wide, len / 2, wide), hex);
                return j;
            }
            w.legL = Limb(-0.15f, 0.85f, 0.8f, 0.26f, trousers); w.legR = Limb(0.15f, 0.85f, 0.8f, 0.26f, trousers);
            foreach (var leg in new[] { w.legL, w.legR }) Shapes.Box(leg, new Vector3(0, -0.78f, 0.06f), new Vector3(0.24f, 0.16f, 0.4f), "#4A2F20");
            Shapes.Make(PrimitiveType.Capsule, w.body, new Vector3(0, 1.2f, 0), new Vector3(0.62f, 0.48f, 0.42f), shirt);
            Shapes.Post(w.body, new Vector3(0, 0.88f, 0), 0.5f, 0.09f, "#4A2F20");
            w.armL = Limb(-0.37f, 1.5f, 0.68f, 0.19f, shirt); w.armR = Limb(0.37f, 1.5f, 0.68f, 0.19f, shirt);
            foreach (var arm in new[] { w.armL, w.armR }) Shapes.Ball(arm, new Vector3(0, -0.7f, 0), Vector3.one * 0.19f, "#D9A27C");
            Shapes.Ball(w.body, new Vector3(0, 1.86f, 0), new Vector3(0.44f, 0.5f, 0.44f), "#D9A27C");
            if (beard) Shapes.Ball(w.body, new Vector3(0, 1.72f, 0.1f), new Vector3(0.38f, 0.34f, 0.32f), "#D8D3C8");
            Shapes.Post(w.body, new Vector3(0, 2.02f, 0), 0.86f, 0.05f, hat);
            Shapes.Post(w.body, new Vector3(0, 2.17f, 0), 0.44f, 0.28f, hat);
            w.buckets = Shapes.Group("Вёдра", w.body, Vector3.zero).gameObject;
            foreach (float x in new[] { -0.45f, 0.45f }) Shapes.Post(w.buckets.transform, new Vector3(x, 0.6f, 0.05f), 0.34f, 0.34f, "#8A8F92");
            w.sack = Shapes.Ball(w.body, new Vector3(0, 1.4f, -0.36f), new Vector3(0.6f, 0.7f, 0.5f), "#B99A6B");
            w.Carry(false, false);
            return w;
        }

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

        /// <summary>Night came: be at home, the goods are counted by the rules.</summary>
        public void GoHomeNow()
        {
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
                transform.localPosition = way.Dequeue();
                if (way.Count == 0 && back != null) { working = WorkSeconds; Pose(0); if (away) body.gameObject.SetActive(false); }
                else if (way.Count == 1 && back == null && done != null) { Carry(false, false); var d = done; done = null; d(); }
                return;
            }
            transform.localPosition += to.normalized * move;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to), 12 * Time.deltaTime);
            step += Time.deltaTime * 11;
            Pose(Mathf.Sin(step) * 34);
            body.localPosition = new Vector3(0, Mathf.Abs(Mathf.Cos(step)) * 0.06f, 0);
        }

        void Pose(float swing)
        {
            legL.localRotation = Quaternion.Euler(swing, 0, 0); legR.localRotation = Quaternion.Euler(-swing, 0, 0);
            float arms = buckets.activeSelf ? 0.15f : 0.8f;
            armL.localRotation = Quaternion.Euler(-swing * arms, 0, -4); armR.localRotation = Quaternion.Euler(swing * arms, 0, 4);
        }
    }
}
