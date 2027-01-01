using UnityEngine;
using UnityEngine.UIElements;

namespace Westward
{
    /// <summary>Things are pictures from Resources/Icons, see source/icons.py. The faces of people are taken from their figures, see Portrait.cs. Signs of the buttons are drawn by code on a 24 by 24 field.</summary>
    public class Icon : VisualElement
    {
        readonly string kind;
        readonly Westward.Rules.Person who;

        public Icon(string kind, Westward.Rules.Person who = null)
        {
            this.kind = kind; this.who = who;
            pickingMode = PickingMode.Ignore;
            AddToClassList("icon");
            var picture = Resources.Load<Texture2D>("Icons/" + kind);
            if (who != null) Fresh(); else if (picture) style.backgroundImage = picture; else generateVisualContent += Draw;
        }

        /// <summary>The person may have a new face or new clothes.</summary>
        public void Fresh() => style.backgroundImage = Portrait.Of(who);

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
            switch (kind)
            {
                case "eye":
                    Shape("#F3E4C6", 1.5f, 12, 6, 7.2f, 12, 5.4f, 18, 7.2f, 22.5f, 12, 18, 16.8f, 12, 18.6f, 6, 16.8f); Dot("#5B3B26", 12, 12, 4.4f); Dot("#F4C95D", 12, 12, 2);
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
