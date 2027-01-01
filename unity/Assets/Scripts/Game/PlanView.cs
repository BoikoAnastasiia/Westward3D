using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>A draft of the whole site over the real yard: frames of the agreed buildings from plot in ranch.json. Green fits now, orange meets the forest, the stream or the rocks.</summary>
    public class PlanView
    {
        readonly Transform all;
        public readonly List<(Vector3 at, string name, bool free)> Names = new List<(Vector3, string, bool)>();

        public PlanView(Transform parent, Yard yard)
        {
            all = Shapes.Group("План построек", parent, Vector3.zero); var a = DesignData.SitePlan();
            void One(string name, int[] r, float tall)
            {
                // The house of the plan starts at 24, 16 and the real one at -9, 19.
                float x0 = r[0] - 33, x1 = x0 + r[2], z1 = 35 - r[1], z0 = z1 - r[3]; int bad = 0, n = 0;
                for (float x = x0 + 0.5f; x < x1; x++) for (float z = z0 + 0.5f; z < z1; z++) { n++; if (Busy(yard, x, z)) bad++; }
                bool free = bad <= n * 0.02f; string hex = free ? "#8FD45A" : "#FF9A3C"; var s = new Sculpt(Kind.Glow, 5); const float w = 0.22f;
                void Line(Vector3 from, Vector3 to, float thick)
                {
                    int parts = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / 2));
                    for (int i = 0; i < parts; i++) { Vector3 p = Vector3.Lerp(from, to, i / (float)parts), q = Vector3.Lerp(from, to, (i + 1f) / parts); p.y += Mathf.Max(0, Land.Height(p.x, p.z)); q.y += Mathf.Max(0, Land.Height(q.x, q.z)); s.Box(Matrix4x4.TRS((p + q) / 2, Quaternion.LookRotation(q - p), Vector3.one), new Vector3(thick, thick, (q - p).magnitude + thick), hex); }
                }
                foreach (float y in tall > 0 ? new[] { 0.15f, tall } : new[] { 0.15f })
                {
                    Vector3 A = new Vector3(x0, y, z0), B = new Vector3(x1, y, z0), C = new Vector3(x1, y, z1), D = new Vector3(x0, y, z1); Line(A, B, w); Line(B, C, w); Line(C, D, w); Line(D, A, w);
                }
                if (tall > 0) foreach (var (x, z) in new[] { (x0, z0), (x1, z0), (x1, z1), (x0, z1) }) { float h = Mathf.Max(0, Land.Height(x, z)); s.Box(Sculpt.At(x, h + tall / 2, z), new Vector3(w, tall, w), hex); }
                if (name.StartsWith("Огород")) for (int i = 1; i < 4; i++) { float x = Mathf.Lerp(x0, x1, i / 4f), z = Mathf.Lerp(z0, z1, i / 4f); Line(new Vector3(x, 0.15f, z0), new Vector3(x, 0.15f, z1), 0.1f); Line(new Vector3(x0, 0.15f, z), new Vector3(x1, 0.15f, z), 0.1f); }
                s.Put(name, all).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Names.Add((new Vector3((x0 + x1) / 2, tall, (z0 + z1) / 2), name, free)); Debug.Log($"PLAN {name.Replace('\n', ' ')}: {r[2]} x {r[3]}, busy {100 * bad / n}%");
            }
            One("Второй этаж", a.house, 7.5f); One("Жилое\nкрыло", a.west, 4.5f); One("Мастерская", a.east, 4.5f); One("Лазарет", a.clinic, 4); One("Учебный\nдвор", a.yard, 0); One("Племенной\nзагон", a.breeding, 0);
            One("Конюшня", a.stable, 5); One("Загон", a.paddock, 0); One("Курятник", a.coop, 3); One("Склад", a.store, 3.5f); One("Ворота", a.gate, 0); One("Огород и поле\n16 участков", a.garden, 0);
        }

        static bool Busy(Yard yard, float x, float z) => Land.ToStream(x, z) < 3 || x < -23.5f && z > -42 && z < 50 && Land.ToPath(x, z) > 2.6f || Physics.CheckSphere(new Vector3(x, 1.2f, z), 0.6f, 1 << Yard.Rocks) || Land.Height(x, z) > 1.2f;

        public void Remove() => Object.Destroy(all.gameObject);
    }
}
