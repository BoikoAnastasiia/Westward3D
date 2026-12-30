using UnityEngine;
using UnityEngine.UIElements;

namespace Westward
{
    /// <summary>Small pictures drawn by code on a 24 by 24 field. Painted ones will replace them.</summary>
    public class Icon : VisualElement
    {
        readonly string kind;
        readonly Westward.Rules.Person who;

        public Icon(string kind, Westward.Rules.Person who = null)
        {
            this.kind = kind; this.who = who;
            pickingMode = PickingMode.Ignore;
            AddToClassList("icon");
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext c)
        {
            var p = c.painter2D;
            float k = contentRect.width / 24;
            Vector2 V(float x, float y) => new Vector2(x, y) * k;
            void Shape(string hex, params float[] xy)
            {
                p.fillColor = Shapes.Hex(hex);
                p.BeginPath();
                p.MoveTo(V(xy[0], xy[1]));
                for (int i = 2; i < xy.Length; i += 2) p.LineTo(V(xy[i], xy[i + 1]));
                p.ClosePath(); p.Fill();
            }
            void Dot(string hex, float x, float y, float r)
            {
                p.fillColor = Shapes.Hex(hex);
                p.BeginPath(); p.Arc(V(x, y), r * k, 0, 360); p.Fill();
            }
            void Stick(string hex, float width, float x, float y, float u, float v)
            {
                p.strokeColor = Shapes.Hex(hex); p.lineWidth = width * k; p.lineCap = LineCap.Round;
                p.BeginPath(); p.MoveTo(V(x, y)); p.LineTo(V(u, v)); p.Stroke();
            }
            switch (kind)
            {
                case "food":
                    Stick("#E9DCC3", 3, 9, 15, 4, 20); Dot("#E9DCC3", 3.4f, 18.6f, 2); Dot("#E9DCC3", 5.4f, 20.6f, 2);
                    Dot("#9C4F2E", 14, 10, 7.5f); Dot("#BC6B42", 15.5f, 8, 3.6f);
                    break;
                case "water":
                    p.fillColor = Shapes.Hex("#4B94B5");
                    p.BeginPath(); p.MoveTo(V(12, 2));
                    p.BezierCurveTo(V(15, 8), V(19, 11), V(19, 15.5f)); p.BezierCurveTo(V(19, 24), V(5, 24), V(5, 15.5f));
                    p.BezierCurveTo(V(5, 11), V(9, 8), V(12, 2)); p.Fill();
                    Dot("#9ACBDD", 9.4f, 15.5f, 1.8f);
                    break;
                case "wood":
                    Stick("#6E4A2E", 7, 6, 17, 17, 8); Stick("#8B6340", 3, 6, 15.5f, 15, 8);
                    Dot("#D9B37C", 17.5f, 7.6f, 3.6f); Dot("#A9793F", 17.5f, 7.6f, 1.5f);
                    break;
                case "clay":
                    Shape("#8E4A32", 2, 20, 4, 13, 9, 8, 15, 7, 20, 12, 22, 20); Shape("#B5694A", 5, 15, 9.5f, 9.5f, 14.5f, 8.8f, 13, 14);
                    break;
                case "stone":
                    Shape("#7D766D", 2, 18, 5, 8, 13, 4, 20, 8, 22, 17, 16, 21, 6, 21); Shape("#A9A196", 5, 8, 13, 4, 20, 8, 12, 12);
                    break;
                case "hide":
                    Shape("#8C5E3A", 5, 3, 9, 6, 15, 6, 19, 3, 21, 7, 17, 11, 18, 16, 21, 20, 16, 21, 12, 18, 8, 21, 3, 20, 6, 16, 7, 11, 3, 7);
                    Shape("#B98555", 9, 9, 15, 9, 15, 15, 12, 16, 9, 15);
                    break;
                case "find":
                    Shape("#B5653C", 4, 11, 20, 11, 20, 21, 4, 21); Shape("#CC7F4F", 3, 7, 21, 7, 21, 11, 3, 11);
                    Shape("#F4C95D", 10.5f, 7, 13.5f, 7, 13.5f, 21, 10.5f, 21);
                    Stick("#F4C95D", 2, 12, 7, 8, 3.5f); Stick("#F4C95D", 2, 12, 7, 16, 3.5f);
                    break;
                case "home":
                    Shape("#E0B36A", 5, 12, 19, 12, 19, 21, 5, 21); Shape("#B5653C", 2, 13, 12, 3, 22, 13);
                    Shape("#5B3B26", 10, 15, 14, 15, 14, 21, 10, 21);
                    break;
                case "man":
                    // The same skin, hair, beard and clothes as the figure in the yard.
                    var l = who.Looks; bool full = l.Beard == "full" || l.Beard == "long";
                    string hair = "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Shapes.Hex(l.HairColour), Shapes.Hex("#C9C3B8"), l.Grey));
                    string Dye(string hex) => who.Outfit.Guard ? "#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Shapes.Hex(hex), Figure.Green, 0.6f)) : hex;
                    string coat = who.IsOwner ? "#3B4763" : Dye(Figure.Vest), hat = who.IsOwner ? "#E6D9B8" : Dye(Figure.Felt), shirt = who.IsOwner ? "#E4D8BE" : Dye(Figure.Shirt);
                    float w = 4.3f * Mathf.Lerp(1, l.Girth, 0.45f), body = 8 * Mathf.Lerp(1, l.Girth, 0.6f);
                    if (l.Hair == "long" || l.Hair == "braid") Shape(hair, 12 - w - 0.9f, 9, 12 + w + 0.9f, 9, 12 + w + 1.4f, 17.5f, 12 - w - 1.4f, 17.5f);
                    Dot(coat, 12, 25.5f, body); Shape(shirt, 10, 17, 14, 17, 12.8f, 24, 11.2f, 24); Shape(l.Scarf, 8, 16.2f, 16, 16.2f, 13, 19.6f, 12, 21.4f, 11, 19.6f);
                    if (l.Hair != "bald") { Dot(hair, 12 - w, 10.6f, l.Hair == "curly" ? 2.1f : 1.5f); Dot(hair, 12 + w, 10.6f, l.Hair == "curly" ? 2.1f : 1.5f); }
                    Dot(l.Skin, 12, 11.4f, w); Dot(l.Skin, 12, 13.2f, w * 0.86f);
                    if (full) { Shape(hair, 12 - w, 11.8f, 12 + w, 11.8f, 12 + w * 0.8f, 16.4f, 12, l.Beard == "long" ? 21.5f : 18.4f, 12 - w * 0.8f, 16.4f); Dot(l.Skin, 12, 12, w * 0.55f); }
                    if (l.Beard == "goatee") Dot(hair, 12, 16.2f, 1.7f);
                    if (l.Beard == "stubble") Dot("#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(Shapes.Hex(l.Skin), Shapes.Hex(hair), 0.35f)), 12, 14.6f, w * 0.62f);
                    if (l.Beard == "sideburns") { Stick(hair, 1.4f, 12 - w + 0.5f, 10.5f, 12 - w * 0.75f, 14.6f); Stick(hair, 1.4f, 12 + w - 0.5f, 10.5f, 12 + w * 0.75f, 14.6f); }
                    if (full || l.Beard == "moustache" || l.Beard == "goatee" || l.Beard == "sideburns") { Stick(hair, 1.3f, 12, 13.4f, 9.8f, 14.3f); Stick(hair, 1.3f, 12, 13.4f, 14.2f, 14.3f); }
                    else Stick("#7A3F35", 0.5f, 11, 14.6f, 13, 14.6f);
                    Dot("#2B211B", 10.4f, 11, 0.55f); Dot("#2B211B", 13.6f, 11, 0.55f);
                    Shape(hat, 7.8f, 8.6f, 8.6f, 3, 10.6f, 2.2f, 12, 2.9f, 13.4f, 2.2f, 15.4f, 3, 16.2f, 8.6f); Stick(Dye("#33241A"), 1, 8.2f, 7.4f, 15.8f, 7.4f); Stick(hat, 1.9f, 3.8f, 8.4f, 20.2f, 8.4f);
                    break;
                default:
                    int s = kind == "left" ? 1 : -1;
                    p.strokeColor = Shapes.Hex("#F3E4C6"); p.lineWidth = 2.6f * k; p.lineCap = LineCap.Round;
                    p.BeginPath(); p.Arc(V(12, 13), 7 * k, s > 0 ? -150 : -110, s > 0 ? 110 - 180 + 0 : 150 - 180); p.Stroke();
                    p.BeginPath(); p.Arc(V(12, 13), 7 * k, s > 0 ? -70 : 60, s > 0 ? 120 : 210); p.Stroke();
                    Shape("#F3E4C6", 12 - s * 10.5f, 10.5f, 12 - s * 2.5f, 10.5f, 12 - s * 7, 16);
                    break;
            }
        }
    }
}
