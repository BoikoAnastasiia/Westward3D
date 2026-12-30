using System;
using System.Collections.Generic;
using UnityEngine;

namespace Westward
{
    /// <summary>One cut through a body part: height, half width, half depth, where the middle is and how square it is.</summary>
    public struct Ring
    {
        public float Y, X, Z, Right, Front, Square;
        public Ring(float y, float x, float z, float front = 0, float right = 0, float square = 0) { Y = y; X = x; Z = z; Front = front; Right = right; Square = square; }
        public static Ring Mix(Ring a, Ring b, float k) => new Ring(Mathf.LerpUnclamped(a.Y, b.Y, k), Mathf.LerpUnclamped(a.X, b.X, k), Mathf.LerpUnclamped(a.Z, b.Z, k),
            Mathf.LerpUnclamped(a.Front, b.Front, k), Mathf.LerpUnclamped(a.Right, b.Right, k), Mathf.LerpUnclamped(a.Square, b.Square, k));
    }

    /// <summary>A smooth body part. Clothes, hair and patches are laid over its surface. Angle 0 is the front, 90 is the right hand.</summary>
    public class Form
    {
        readonly Ring[] rings;
        readonly Func<float, float, float> bump;

        /// <summary>bump(height, angle) lifts the surface a little: a brow, a cheek, a muscle.</summary>
        public Form(int fine, Func<float, float, float> bump, params Ring[] r)
        {
            this.bump = bump;
            var all = new List<Ring>();
            Ring P(int i) => r[Mathf.Clamp(i, 0, r.Length - 1)];
            float S(float a, float b, float c, float d, float t) => 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
            for (int i = 0; i < r.Length - 1; i++)
                for (int k = 0; k < fine; k++)
                {
                    float t = k / (float)fine; Ring a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2);
                    all.Add(new Ring(Mathf.Lerp(b.Y, c.Y, t), Mathf.Max(0, S(a.X, b.X, c.X, d.X, t)), Mathf.Max(0, S(a.Z, b.Z, c.Z, d.Z, t)), S(a.Front, b.Front, c.Front, d.Front, t), S(a.Right, b.Right, c.Right, d.Right, t), Mathf.Lerp(b.Square, c.Square, t)));
                }
            all.Add(r[r.Length - 1]);
            rings = all.ToArray();
        }

        public Ring Cut(float y)
        {
            for (int i = 0; i < rings.Length - 1; i++) if (y <= rings[i + 1].Y) return Ring.Mix(rings[i], rings[i + 1], Mathf.Clamp01((y - rings[i].Y) / Mathf.Max(1e-5f, rings[i + 1].Y - rings[i].Y)));
            return rings[rings.Length - 1];
        }

        Vector3 On(Ring r, float angle, float lift)
        {
            float a = angle * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a), p = 2 + 3 * r.Square;
            float k = Mathf.Pow(Mathf.Pow(Mathf.Abs(s), p) + Mathf.Pow(Mathf.Abs(c), p), -1 / p);
            var away = new Vector2(s / Mathf.Max(r.X, 0.01f), c / Mathf.Max(r.Z, 0.01f)).normalized;
            float up = lift + (bump != null ? bump(r.Y, Mathf.DeltaAngle(0, angle)) : 0);
            if (r.X <= 0) up = 0;
            return new Vector3(r.Right + s * k * r.X + away.x * up, r.Y, r.Front + c * k * r.Z + away.y * up);
        }

        public Vector3 At(float y, float angle, float lift = 0) => On(Cut(y), angle, lift);

        /// <summary>A place on the surface for a button or a pocket: forward looks out of the body.</summary>
        public Matrix4x4 Spot(float y, float angle, float lift = 0)
        {
            Vector3 at = At(y, angle, lift), dx = At(y, angle + 4, lift) - At(y, angle - 4, lift), dy = At(y + 0.01f, angle, lift) - At(y - 0.01f, angle, lift);
            return Matrix4x4.TRS(at, Quaternion.LookRotation(Vector3.Cross(dx, dy), dy), Vector3.one);
        }

        public void Whole(Sculpt s, string hex, int sides, Func<Vector3, Color, Color> paint = null, float lift = 0) =>
            s.Net(Matrix4x4.identity, hex, rings.Length - 1, sides, true, (r, i) => On(rings[r], i * 360f / sides, lift), paint);

        /// <summary>A piece laid on top, with rounded edges that go down to the surface.</summary>
        public void Patch(Sculpt s, string hex, float y0, float y1, float from, float to, float lift, Func<Vector3, Color, Color> paint = null, Func<float, float, float> shape = null, float sink = 0.004f)
        {
            if (from > to) (from, to) = (to, from);
            int rows = Mathf.Max(2, Mathf.CeilToInt((y1 - y0) / 0.03f)) + 2, sides = Mathf.Max(3, Mathf.CeilToInt(Mathf.Abs(to - from) / 12)) + 2; bool closed = Mathf.Abs(to - from) >= 359.9f;
            if (closed) sides = 28;
            float K(int i, int n) => i == 0 ? 0 : i == n ? 1 : (i - 1) / (float)(n - 2);
            s.Net(Matrix4x4.identity, hex, rows, sides, closed, (r, i) =>
            {
                float a = closed ? i / (float)sides : K(i, sides), b = K(r, rows); bool edge = r == 0 || r == rows || (!closed && (i == 0 || i == sides));
                float angle = Mathf.Lerp(from, to, a), y = Mathf.Lerp(y0, y1, b);
                if (shape != null) y = shape(y, angle);
                return At(y, angle, edge ? -sink : lift);
            }, paint);
        }
    }
}
