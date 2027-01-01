using UnityEngine;

namespace Westward
{
    public enum Sort { Fir, Pine, Aspen, Cottonwood, Juniper, Snag }

    /// <summary>A tree, a bush, a herb or a white stone: it is cut, gathered or broken, and a new one appears on the spot.</summary>
    public class TreeSpot : MonoBehaviour
    {
        public int Number;
        /// <summary>Who is already going to fell it.</summary>
        public string By;
        public bool IsTree = true, IsHerb, IsStone;
        Transform tree;
        GameObject stump;
        float shake, fall = -1, grown = 1;
        Vector3 axis;

        public static Place Make(Transform parent, int number, Vector3 at, Sort what)
        {
            var g = Shapes.Group("Дерево у двора", parent, at);
            var s = g.gameObject.AddComponent<TreeSpot>();
            s.Number = number;
            float size = 0.95f + number * 37 % 5 * 0.07f;
            s.tree = Shapes.Group("Ствол и крона", g, Vector3.zero);
            bool aspen = what == Sort.Aspen;
            switch (what)
            {
                case Sort.Aspen: Plants.Aspen(s.tree, Vector3.zero, size, number); break;
                case Sort.Pine: Plants.Pine(s.tree, Vector3.zero, size * 0.9f, number); break;
                case Sort.Cottonwood: Plants.Cottonwood(s.tree, Vector3.zero, size * 0.95f, number); break;
                case Sort.Juniper: Plants.Juniper(s.tree, Vector3.zero, size * 1.1f, number); break;
                case Sort.Snag: Plants.Snag(s.tree, Vector3.zero, size, number); break;
                default: Plants.Fir(s.tree, Vector3.zero, size, number); break;
            }
            var wood = new Sculpt(Kind.Bark, 80 + number);
            wood.Round(Matrix4x4.identity, aspen ? "#C9C0AC" : "#6B4A33", 10, new Vector2(0.4f, -0.1f), new Vector2(0.29f, 0.15f), new Vector2(0.26f, 0.42f));
            s.stump = wood.Put("Пень", g);
            Shapes.Post(s.stump.transform, new Vector3(0, 0.42f, 0), 0.52f, 0.04f, "#C79E68");
            Shapes.Post(s.stump.transform, new Vector3(0, 0.445f, 0), 0.26f, 0.01f, "#A07A4C");
            s.stump.SetActive(false);
            // The clickable part follows the crown, so that a fence behind the thin top can still be clicked.
            var p = aspen ? Place.Add(g, "", new Vector3(0, 1.4f, 0), new Vector3(0.6f, 2.8f, 0.6f)) : Place.Add(g, "", new Vector3(0, 1.1f, 0), new Vector3(2.1f, 2.2f, 2.1f));
            if (aspen) p.Also(new Vector3(0, 4.2f, 0), new Vector3(2, 2.8f, 2)); else if (what == Sort.Cottonwood) p.Also(new Vector3(0, 4.4f, 0), new Vector3(4, 2.6f, 4)); else if (what == Sort.Juniper || what == Sort.Snag) p.Also(new Vector3(0, 2.6f, 0), new Vector3(1.6f, 1, 1.6f));
            else { p.Also(new Vector3(0, 3, 0), new Vector3(1.2f, 1.6f, 1.2f)); p.Also(new Vector3(0, 4.7f, 0), new Vector3(0.5f, 1.8f, 0.5f)); }
            p.Named = false; p.LabelHeight = 3.2f; p.Parts = new[] { s.tree };
            return p;
        }

        /// <summary>A bush to cut or a herb to pick. They go at once and leave only a few twigs.</summary>
        public static Place Small(Transform parent, int number, string id, Vector3 at)
        {
            if (id == "marble") return Marble(parent, number, at);
            bool herb = id != "bush"; var g = Shapes.Group(herb ? "Трава на сбор" : "Куст у двора", parent, at, number * 77);
            var s = g.gameObject.AddComponent<TreeSpot>(); s.Number = number; s.IsTree = false; s.IsHerb = herb; s.tree = Shapes.Group("Растение", g, Vector3.zero);
            if (herb)
            {
                var what = id == "yarrow" ? Sprig.Yarrow : id == "herbs" ? Sprig.Monardella : Sprig.Datura; var leaf = new Sculpt(Kind.Sprig, 300 + number); float size = what == Sprig.Datura ? 1.05f : 0.85f;
                for (int i = 0; i < 5; i++) Plants.Flower(leaf, what, i == 0 ? Vector3.zero : Quaternion.Euler(0, i * 90 + 20, 0) * Vector3.forward * 0.34f, size * leaf.R(0.75f, 1.05f), i == 0 ? 4 : 3);
                leaf.Put("Трава", s.tree); s.stump = Shapes.Group("Пусто", g, Vector3.zero).gameObject;
            }
            else
            {
                Plants.Bush(s.tree, Vector3.zero, 1.35f + number % 3 * 0.15f, number * 4 % 9); var twigs = new Sculpt(Kind.Bark, number);
                for (int i = 0; i < 7; i++) twigs.Round(Sculpt.At(0, 0, 0, twigs.R(-28, 28), i * 51, twigs.R(-28, 28)), "#8A735C", 5, new Vector2(0.03f, 0), new Vector2(0.022f, twigs.R(0.1f, 0.22f)), new Vector2(0, 0.23f));
                s.stump = twigs.Put("Прутья", g);
            }
            s.stump.SetActive(false);
            var p = Place.Add(g, "", new Vector3(0, herb ? 0.45f : 0.6f, 0), herb ? new Vector3(1.2f, 0.9f, 1.2f) : new Vector3(1.6f, 1.2f, 1.6f)); p.Named = false; p.LabelHeight = herb ? 1.15f : 1.6f; p.Parts = new[] { s.tree };
            return p;
        }

        /// <summary>White stone that sticks out at the foot of the rocks. Chips stay after it.</summary>
        static Place Marble(Transform parent, int number, Vector3 at)
        {
            var g = Shapes.Group("Белый камень", parent, at, number * 61); var s = g.gameObject.AddComponent<TreeSpot>(); s.Number = number; s.IsTree = false; s.IsStone = true; s.tree = Shapes.Group("Глыба", g, Vector3.zero);
            var white = new Sculpt(Kind.Marble, 400 + number);
            for (int i = 0; i < 6; i++) { float a = i * 1.1f, far = i == 0 ? 0 : white.R(0.45f, 0.85f), big = i == 0 ? 0.95f : white.R(0.32f, 0.62f); white.Rock(Sculpt.At(Mathf.Cos(a) * far, big * 0.2f, Mathf.Sin(a) * far, white.R(-16, 16), white.R(0, 360), white.R(-16, 16)), new Vector3(big * 0.72f, big * white.R(0.9f, 1.25f), big * 0.62f), white.Pick("#D9D2C4", "#CFC7B8", "#E3DCCD"), 0.26f, 6, 9); }
            white.Put("Мрамор", s.tree); var bits = new Sculpt(Kind.Marble, 440 + number);
            for (int i = 0; i < 9; i++) { float k = bits.R(0.06f, 0.17f); bits.Rock(Sculpt.At(bits.R(-0.8f, 0.8f), 0.02f, bits.R(-0.8f, 0.8f)), new Vector3(k, k * 0.6f, k * 0.8f), "#E9E4D8", 0.2f, 3, 6); }
            s.stump = bits.Put("Осколки", g); s.stump.SetActive(false);
            var p = Place.Add(g, "", new Vector3(0, 0.6f, 0), new Vector3(2, 1.5f, 2)); p.Named = false; p.LabelHeight = 2; p.Parts = new[] { s.tree };
            return p;
        }

        public void Hit(Vector3 from)
        {
            shake = 1;
            if (IsStone) { Bits.Throw(transform.parent, transform.position + (from - transform.position).normalized * 0.6f + Vector3.up * 0.6f, 9, "#F4F0E6", 0.08f); return; }
            if (!IsTree) { Bits.Throw(transform.parent, transform.position + Vector3.up * 0.45f, IsHerb ? 2 : 6, IsHerb ? "#8FA06A" : "#A3966E", 0.06f); return; }
            Bits.Throw(transform.parent, transform.position + (from - transform.position).normalized * 0.35f + Vector3.up * 0.9f, 7, "#C79E68", 0.09f);
        }

        /// <summary>Down it goes, away from the man.</summary>
        public void Fell(Vector3 from)
        {
            var away = transform.position - from; away.y = 0;
            axis = Vector3.Cross(Vector3.up, away.normalized); fall = 0; shake = 0; By = null;
            stump.SetActive(true);
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
        }

        /// <summary>0 is a fresh stump, 1 a grown tree.</summary>
        public void Grow(float part)
        {
            grown = part; fall = -1; bool whole = part >= 1;
            stump.SetActive(!whole);
            tree.gameObject.SetActive(whole || part >= 0.3f);
            tree.localScale = Vector3.one * (whole ? 1 : part * 0.45f);
            tree.localPosition = whole || !IsTree ? Vector3.zero : new Vector3(0.7f, 0, 0.3f);
            tree.localRotation = Quaternion.identity;
            foreach (var c in GetComponents<Collider>()) c.enabled = whole;
        }

        void Update()
        {
            if (shake > 0) { shake -= Time.deltaTime * 3; tree.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 45) * Mathf.Max(0, shake) * 1.3f, 0, 0); }
            if (fall < 0) return;
            float was = fall; fall += Time.deltaTime;
            if (!IsTree) { tree.localScale = Vector3.one * Mathf.Clamp01(1 - fall * 4); if (fall > 0.25f) Grow(0); return; }
            float t = Mathf.Clamp01(fall / 1.1f), angle = 88 * t * t * t;
            if (fall > 1.1f) angle = 88 - Mathf.Abs(Mathf.Sin((fall - 1.1f) * 9)) * 5 * Mathf.Max(0, 1 - (fall - 1.1f) * 2.5f);
            tree.localRotation = Quaternion.AngleAxis(angle, axis);
            if (was < 1.1f && fall >= 1.1f)
                for (int i = 1; i < 5; i++) Bits.Throw(transform.parent, transform.position + Vector3.Cross(axis, Vector3.up) * i * 1.2f + Vector3.up * 0.3f, 5, i % 2 == 0 ? "#5E7F43" : "#C9A66B", 0.13f);
            if (fall > 2) tree.localScale = Vector3.one * Mathf.Clamp01(1 - (fall - 2) * 3);
            if (fall > 2.4f) Grow(Mathf.Min(grown, 0));
        }
    }

    /// <summary>Chips and dust that jump up, fall and vanish.</summary>
    public class Bits : MonoBehaviour
    {
        Vector3 speed, spin; float life; bool rises;
        static Mesh puff;

        public static void Throw(Transform parent, Vector3 at, int count, string hex, float size)
        {
            for (int i = 0; i < count; i++)
            {
                var b = Shapes.Box(parent, Vector3.zero, new Vector3(size, size * 0.4f, size * 0.7f) * Random.Range(0.6f, 1.4f), hex).AddComponent<Bits>();
                b.transform.position = at;
                b.speed = new Vector3(Random.Range(-2f, 2f), Random.Range(1.5f, 4), Random.Range(-2f, 2f)); b.spin = Random.insideUnitSphere * 700; b.life = Random.Range(0.5f, 0.9f);
            }
        }

        public static void Smoke(Transform parent, Vector3 at)
        {
            if (!puff) puff = new Mesh { name = "Дым", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) }, triangles = new[] { 0, 1, 2, 0, 2, 3 }, bounds = new Bounds(Vector3.zero, Vector3.one * 2) };
            var go = Shapes.Put("Дым", parent, puff, Kind.Smoke);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var b = go.AddComponent<Bits>(); go.transform.localPosition = at; go.transform.localScale = Vector3.zero;
            b.speed = new Vector3(0.5f + Random.Range(-0.1f, 0.1f), 0.85f, 0.15f); b.life = 5; b.rises = true;
        }

        void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0) { if (!rises) Destroy(GetComponent<MeshFilter>().sharedMesh); Destroy(gameObject); return; }
            transform.position += speed * Time.deltaTime; transform.Rotate(spin * Time.deltaTime);
            if (rises) { transform.localScale = Vector3.one * (0.25f + (1 - life / 5) * 2.4f); return; }
            speed += Vector3.down * 11 * Time.deltaTime;
            if (transform.position.y < 0.04f) { transform.position = new Vector3(transform.position.x, 0.04f, transform.position.z); speed = Vector3.zero; spin = Vector3.zero; }
            if (life < 0.2f) transform.localScale = Vector3.one * life * 5;
        }
    }
}
