using System;
using System.Collections.Generic;

namespace CircuitLab.Core
{
    public static class Clipping
    {
        private static int Code(Vec2 p, RectD r)
        { return (p.X < r.Left ? 1 : p.X > r.Right ? 2 : 0) | (p.Y < r.Top ? 4 : p.Y > r.Bottom ? 8 : 0); }
        public static bool CohenSutherland(ref Vec2 a, ref Vec2 b, RectD r)
        {
            int c1 = Code(a, r), c2 = Code(b, r);
            while (true)
            {
                if ((c1 | c2) == 0) return true;
                if ((c1 & c2) != 0) return false;
                int outside = c1 != 0 ? c1 : c2; Vec2 p;
                if ((outside & 8) != 0) p = new Vec2(a.X + (b.X - a.X) * (r.Bottom - a.Y) / (b.Y - a.Y), r.Bottom);
                else if ((outside & 4) != 0) p = new Vec2(a.X + (b.X - a.X) * (r.Top - a.Y) / (b.Y - a.Y), r.Top);
                else if ((outside & 2) != 0) p = new Vec2(r.Right, a.Y + (b.Y - a.Y) * (r.Right - a.X) / (b.X - a.X));
                else p = new Vec2(r.Left, a.Y + (b.Y - a.Y) * (r.Left - a.X) / (b.X - a.X));
                if (outside == c1) { a = p; c1 = Code(a, r); } else { b = p; c2 = Code(b, r); }
            }
        }
        public static List<Vec2> SutherlandHodgman(IList<Vec2> polygon, RectD r)
        {
            var output = new List<Vec2>(polygon);
            for (int edge = 0; edge < 4; edge++)
            {
                var input = output; output = new List<Vec2>();
                if (input.Count == 0) break;
                Vec2 previous = input[input.Count - 1]; bool previousInside = Inside(previous, r, edge);
                foreach (Vec2 current in input)
                {
                    bool currentInside = Inside(current, r, edge);
                    if (currentInside != previousInside) output.Add(Intersect(previous, current, r, edge));
                    if (currentInside) output.Add(current);
                    previous = current; previousInside = currentInside;
                }
            }
            return output;
        }
        private static bool Inside(Vec2 p, RectD r, int edge)
        { return edge == 0 ? p.X >= r.Left : edge == 1 ? p.X <= r.Right : edge == 2 ? p.Y >= r.Top : p.Y <= r.Bottom; }
        private static Vec2 Intersect(Vec2 a, Vec2 b, RectD r, int edge)
        {
            if (edge < 2) { double x = edge == 0 ? r.Left : r.Right; return new Vec2(x, a.Y + (b.Y - a.Y) * (x - a.X) / (b.X - a.X)); }
            double y = edge == 2 ? r.Top : r.Bottom; return new Vec2(a.X + (b.X - a.X) * (y - a.Y) / (b.Y - a.Y), y);
        }
    }
}
