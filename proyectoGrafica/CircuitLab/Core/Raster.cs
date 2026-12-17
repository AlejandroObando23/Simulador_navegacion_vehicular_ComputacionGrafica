using System;
using System.Collections.Generic;

namespace CircuitLab.Core
{

    //comentarios
    public enum LineMethod { Direct, Dda, Bresenham }
    public enum CircleMethod { Midpoint, Bresenham, Parametric }
    public sealed class LineStep
    {
        public int Index { get; set; }
        public Pixel Pixel { get; set; }
        public string Calculation { get; set; }
        public LineStep(int i, int x, int y, string calculation) { Index = i; Pixel = new Pixel(x, y); Calculation = calculation; }
    }
    public sealed class RasterResult
    {
        public readonly List<Pixel> Pixels = new List<Pixel>();
        public int Iterations;
    }

    public static class Raster
    {
        public static int Round(double x) { return (int)Math.Round(x, MidpointRounding.AwayFromZero); }

        // trace=false excludes the explanatory strings from timing and rendering.
        public static List<LineStep> Line(Pixel a, Pixel b, LineMethod method, bool trace = true)
        {
            var steps = new List<LineStep>();
            int dx = b.X - a.X, dy = b.Y - a.Y;
            int n = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (n == 0) { steps.Add(new LineStep(0, a.X, a.Y, trace ? "Punto único: Δx = Δy = 0." : "")); return steps; }
            if (method == LineMethod.Direct)
            {
                // Exchange the independent axis for steep / vertical lines.
                bool xMajor = Math.Abs(dx) >= Math.Abs(dy);
                double slope = xMajor ? (double)dy / dx : (double)dx / dy;
                double intercept = xMajor ? a.Y - slope * a.X : a.X - slope * a.Y;
                for (int i = 0; i <= n; i++)
                {
                    int axis = xMajor ? a.X + Math.Sign(dx) * i : a.Y + Math.Sign(dy) * i;
                    double value = slope * axis + intercept;
                    int x = xMajor ? axis : Round(value), y = xMajor ? Round(value) : axis;
                    steps.Add(new LineStep(i, x, y, trace ? string.Format("{0} = {1:0.######} × {2} + ({3:0.######}) = {4:0.######}; redondeo → ({5}, {6})", xMajor ? "y" : "x", slope, axis, intercept, value, x, y) : ""));
                }
            }
            else if (method == LineMethod.Dda)
            {
                double ix = (double)dx / n, iy = (double)dy / n, x = a.X, y = a.Y;
                for (int i = 0; i <= n; i++)
                {
                    steps.Add(new LineStep(i, Round(x), Round(y), trace ? string.Format("N={0}; incX={1:0.######}; incY={2:0.######}; acumulado=({3:0.######}, {4:0.######}); redondeo → ({5}, {6})", n, ix, iy, x, y, Round(x), Round(y)) : ""));
                    x += ix; y += iy;
                }
            }
            else
            {
                int x = a.X, y = a.Y, ax = Math.Abs(dx), ay = Math.Abs(dy), sx = Math.Sign(dx), sy = Math.Sign(dy), error = ax - ay;
                for (int i = 0; ; i++)
                {
                    int e2 = 2 * error;
                    string explanation = trace ? string.Format("dx={0}, dy={1}, error={2}; e2=2×error={3}; e2>−dy: {4}; e2<dx: {5}", ax, ay, error, e2, e2 > -ay ? "x+=sx, error−=dy" : "no", e2 < ax ? "y+=sy, error+=dx" : "no") : "";
                    steps.Add(new LineStep(i, x, y, explanation));
                    if (x == b.X && y == b.Y) break;
                    if (e2 > -ay) { error -= ay; x += sx; }
                    if (e2 < ax) { error += ax; y += sy; }
                }
            }
            return steps;
        }

        public static RasterResult Circle(Pixel center, int radius, CircleMethod method)
        {
            if (radius < 0 || radius > 2000) throw new ArgumentOutOfRangeException("radius", "Radio permitido: 0 a 2000.");
            var result = new RasterResult(); var seen = new HashSet<Pixel>();
            Action<int, int> add = (x, y) => { var p = new Pixel(center.X + x, center.Y + y); if (seen.Add(p)) result.Pixels.Add(p); };
            Action<int, int> octants = (x, y) => { add(x, y); add(y, x); add(-x, y); add(-y, x); add(x, -y); add(y, -x); add(-x, -y); add(-y, -x); };
            if (method == CircleMethod.Parametric)
            {
                int count = Math.Max(1, (int)Math.Ceiling(2 * Math.PI * radius));
                for (int i = 0; i < count; i++) { double t = i * 2 * Math.PI / count; add(Round(radius * Math.Cos(t)), Round(radius * Math.Sin(t))); result.Iterations++; }
            }
            else
            {
                int x = 0, y = radius, d = method == CircleMethod.Midpoint ? 1 - radius : 3 - 2 * radius;
                while (x <= y)
                {
                    octants(x, y); result.Iterations++;
                    if (method == CircleMethod.Midpoint)
                    {
                        x++;
                        if (d < 0) d += 2 * x + 1;
                        else { y--; d += 2 * (x - y) + 1; }
                    }
                    else
                    {
                        if (d < 0) d += 4 * x + 6;
                        else { d += 4 * (x - y) + 10; y--; }
                        x++;
                    }
                }
            }
            return result;
        }

        public static List<Pixel> Ellipse(Pixel c, int rx, int ry)
        {
            if (rx < 0 || ry < 0) throw new ArgumentOutOfRangeException("rx");
            var points = new List<Pixel>();
            if (rx == 0 || ry == 0)
            {
                foreach (var s in Line(new Pixel(c.X - rx, c.Y - ry), new Pixel(c.X + rx, c.Y + ry), LineMethod.Bresenham, false)) points.Add(s.Pixel);
                return points;
            }
            Action<int, int> add = (x0, y0) => { points.Add(new Pixel(c.X + x0, c.Y + y0)); points.Add(new Pixel(c.X - x0, c.Y + y0)); points.Add(new Pixel(c.X + x0, c.Y - y0)); points.Add(new Pixel(c.X - x0, c.Y - y0)); };
            double a2 = (double)rx * rx, b2 = (double)ry * ry;
            int x = 0, y = ry; double px = 0, py = 2 * a2 * y, d = b2 - a2 * ry + .25 * a2;
            while (px < py)
            {
                add(x, y); x++; px += 2 * b2;
                if (d < 0) d += b2 + px;
                else { y--; py -= 2 * a2; d += b2 + px - py; }
            }
            d = b2 * (x + .5) * (x + .5) + a2 * (y - 1) * (y - 1) - a2 * b2;
            while (y >= 0)
            {
                add(x, y); y--; py -= 2 * a2;
                if (d > 0) d += a2 - py;
                else { x++; px += 2 * b2; d += a2 - py + px; }
            }
            // For very flat ellipses region 2 can reach y=0 before x=rx.
            // Complete the tips explicitly to preserve the full major axis.
            while (x < rx) { x++; add(x, 0); }
            return points;
        }
    }

    public enum FillMethod { Flood, Boundary, Scanline }
    public sealed class PixelBuffer
    {
        public readonly int Width, Height;
        public readonly int[] Data;
        public PixelBuffer(int w, int h, int color) { Width = w; Height = h; Data = new int[w * h]; Clear(color); }
        public void Clear(int color) { for (int i = 0; i < Data.Length; i++) Data[i] = color; }
        public bool Inside(int x, int y) { return x >= 0 && y >= 0 && x < Width && y < Height; }
        public void Put(int x, int y, int color) { if (Inside(x, y)) Data[y * Width + x] = color; }
        public int Get(int x, int y) { return Data[y * Width + x]; }
        public PixelBuffer Clone() { var b = new PixelBuffer(Width, Height, 0); Array.Copy(Data, b.Data, Data.Length); return b; }
    }
    public sealed class FillResult { public int Pixels; public int Iterations; }
    public static class Fills
    {
        // Iterative implementations avoid call-stack overflow. All use 4-connectivity.
        public static FillResult Region(PixelBuffer b, Pixel seed, int fill, int boundary, FillMethod method)
        {
            var result = new FillResult();
            if (!b.Inside(seed.X, seed.Y)) return result;
            int target = b.Get(seed.X, seed.Y);
            if (target == fill || (method == FillMethod.Boundary && target == boundary)) return result;
            Func<int, int, bool> eligible = (x, y) => b.Inside(x, y) && (method == FillMethod.Boundary ? b.Get(x, y) != boundary && b.Get(x, y) != fill : b.Get(x, y) == target);
            var stack = new Stack<Pixel>(); stack.Push(seed);
            if (method != FillMethod.Scanline)
            {
                b.Put(seed.X, seed.Y, fill); result.Pixels++;
                int[] ox = { 1, -1, 0, 0 }, oy = { 0, 0, 1, -1 };
                while (stack.Count > 0)
                {
                    Pixel p = stack.Pop(); result.Iterations++;
                    for (int k = 0; k < 4; k++)
                    {
                        int x = p.X + ox[k], y = p.Y + oy[k];
                        if (!eligible(x, y)) continue;
                        b.Put(x, y, fill); result.Pixels++; stack.Push(new Pixel(x, y));
                    }
                }
            }
            else
            {
                while (stack.Count > 0)
                {
                    Pixel p = stack.Pop();
                    if (!eligible(p.X, p.Y)) continue;
                    int l = p.X, r = p.X;
                    while (eligible(l - 1, p.Y)) l--;
                    while (eligible(r + 1, p.Y)) r++;
                    for (int x = l; x <= r; x++) { b.Put(x, p.Y, fill); result.Pixels++; }
                    result.Iterations++;
                    for (int direction = -1; direction <= 1; direction += 2)
                    {
                        bool inSpan = false;
                        for (int x = l; x <= r; x++)
                        {
                            bool valid = eligible(x, p.Y + direction);
                            if (valid && !inSpan) stack.Push(new Pixel(x, p.Y + direction));
                            inSpan = valid;
                        }
                    }
                }
            }
            return result;
        }

        // Even-odd scan conversion at pixel centers. Horizontal edges are skipped;
        // a half-open y interval prevents counting shared vertices twice.
        public static void Polygon(PixelBuffer b, IList<Vec2> vertices, int color)
        {
            if (vertices.Count < 3) return;
            double min = vertices[0].Y, max = min;
            foreach (var p in vertices) { min = Math.Min(min, p.Y); max = Math.Max(max, p.Y); }
            for (int y = Math.Max(0, (int)Math.Floor(min)); y <= Math.Min(b.Height - 1, (int)Math.Ceiling(max)); y++)
            {
                double scan = y + .5; var intersections = new List<double>();
                for (int i = 0; i < vertices.Count; i++)
                {
                    Vec2 a = vertices[i], c = vertices[(i + 1) % vertices.Count];
                    if ((a.Y <= scan && c.Y > scan) || (c.Y <= scan && a.Y > scan)) intersections.Add(a.X + (scan - a.Y) * (c.X - a.X) / (c.Y - a.Y));
                }
                intersections.Sort();
                for (int i = 0; i + 1 < intersections.Count; i += 2)
                    for (int x = Math.Max(0, (int)Math.Ceiling(intersections[i] - .5)); x < Math.Min(b.Width, (int)Math.Ceiling(intersections[i + 1] - .5)); x++) b.Put(x, y, color);
            }
        }
    }
}
