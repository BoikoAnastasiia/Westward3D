using UnityEngine;
using UnityEngine.UIElements;

namespace Westward
{
    /// <summary>Small pictures drawn by code on a 24 by 24 field. Painted ones will replace them.</summary>
    public class Icon : VisualElement
    {
        readonly string kind;

        public Icon(string kind)
        {
            this.kind = kind;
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
                default:
                    int s = kind == "left" ? 1 : -1;
                    p.strokeColor = Shapes.Hex("#3B2A1C"); p.lineWidth = 2.6f * k; p.lineCap = LineCap.Round;
                    p.BeginPath(); p.Arc(V(12, 13), 7 * k, s > 0 ? -150 : -110, s > 0 ? 110 - 180 + 0 : 150 - 180); p.Stroke();
                    p.BeginPath(); p.Arc(V(12, 13), 7 * k, s > 0 ? -70 : 60, s > 0 ? 120 : 210); p.Stroke();
                    Shape("#3B2A1C", 12 - s * 10.5f, 10.5f, 12 - s * 2.5f, 10.5f, 12 - s * 7, 16);
                    break;
            }
        }
    }
}
