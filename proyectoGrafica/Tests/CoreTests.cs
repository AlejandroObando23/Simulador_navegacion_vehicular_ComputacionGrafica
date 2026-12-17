using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CircuitLab.Core;
using CircuitLab.Rendering;

internal static class CoreTests
{
    private static int assertions;
    private static void Check(bool condition, string message) { assertions++; if (!condition) throw new Exception(message); }
    private static void Close(double actual, double expected, double tolerance, string message) { Check(Math.Abs(actual - expected) <= tolerance, message + ": " + actual + " != " + expected); }
    private static void Point(Vec2 actual, Vec2 expected, double tolerance, string message) { Close(Vec2.Distance(actual, expected), 0, tolerance, message); }
    private static void Lines()
    {
        foreach (LineMethod method in Enum.GetValues(typeof(LineMethod)))
        for (int ax = -4; ax <= 4; ax++) for (int ay = -4; ay <= 4; ay++)
        for (int bx = -4; bx <= 4; bx++) for (int by = -4; by <= 4; by++)
        {
            var a = new Pixel(ax, ay); var b = new Pixel(bx, by); var steps = Raster.Line(a, b, method, false);
            Check(steps[0].Pixel.Equals(a) && steps[steps.Count - 1].Pixel.Equals(b), "Line endpoints " + method);
            Check(steps.Count == Math.Max(Math.Abs(ax - bx), Math.Abs(ay - by)) + 1, "Line length " + method);
            Check(steps.Select(p => p.Pixel).Distinct().Count() == steps.Count, "Duplicate pixels");
            foreach (var p in steps)
            {
                if (a.Equals(b)) continue;
                double distance = Math.Abs((by - ay) * p.Pixel.X - (bx - ax) * p.Pixel.Y + bx * ay - by * ax) / Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
                Check(distance <= .708, "Raster deviation " + method);
            }
            for (int i = 1; i < steps.Count; i++)
                Check(Math.Abs(steps[i].Pixel.X - steps[i - 1].Pixel.X) <= 1 && Math.Abs(steps[i].Pixel.Y - steps[i - 1].Pixel.Y) <= 1, "Disconnected line");
        }
        Console.WriteLine("OK líneas: 19 683 combinaciones, todos los octantes y puntos degenerados.");
    }
    private static void CirclesAndEllipses()
    {
        foreach (CircleMethod method in Enum.GetValues(typeof(CircleMethod)))
        for (int r = 0; r <= 80; r++)
        {
            var result = Raster.Circle(new Pixel(0, 0), r, method); var points = new HashSet<Pixel>(result.Pixels);
            Check(points.Count == result.Pixels.Count, "Circle duplicates"); Check(points.Count > 0, "Empty circle");
            foreach (var p in points)
            {
                Check(Math.Abs(Math.Sqrt(p.X * p.X + p.Y * p.Y) - r) <= .75, "Circle radial error");
                if (method != CircleMethod.Parametric) Check(points.Contains(new Pixel(-p.X, p.Y)) && points.Contains(new Pixel(p.Y, p.X)), "Circle symmetry");
            }
        }
        for (int rx = 0; rx < 20; rx++) for (int ry = 0; ry < 20; ry++)
        {
            var points = new HashSet<Pixel>(Raster.Ellipse(new Pixel(0, 0), rx, ry));
            Check(points.Contains(new Pixel(0, ry)) && points.Contains(new Pixel(rx, 0)), "Ellipse cardinal points rx=" + rx + " ry=" + ry);
            foreach (var p in points) Check(points.Contains(new Pixel(-p.X, -p.Y)) && Math.Abs(p.X) <= rx && Math.Abs(p.Y) <= ry, "Ellipse symmetry / bounds");
        }
        Console.WriteLine("OK circunferencias: 243 casos; elipses: 400 casos y ejes degenerados.");
    }
    private static void FillTests()
    {
        var surface = new Surface(100, 100, 0);
        surface.Polyline(new[] { new Vec2(10, 10), new Vec2(90, 10), new Vec2(90, 50), new Vec2(50, 50), new Vec2(50, 90), new Vec2(10, 90) }, 1, 1, true);
        var original = surface.Buffer; int[] reference = null;
        foreach (FillMethod method in Enum.GetValues(typeof(FillMethod)))
        {
            var b = original.Clone(); var result = Fills.Region(b, new Pixel(20, 20), 2, 1, method);
            Check(result.Pixels == 4641, "Concave fill area " + method + " = " + result.Pixels);
            if (reference != null) Check(reference.SequenceEqual(b.Data), "Fill methods disagree"); reference = b.Data;
            Check(b.Get(0, 0) == 0 && b.Get(70, 70) == 0 && b.Get(10, 10) == 1, "Fill escaped boundary");
            Check(Fills.Region(b, new Pixel(20, 20), 2, 1, method).Pixels == 0, "Repeated fill should stop");
            Check(Fills.Region(b, new Pixel(-1, 0), 2, 1, method).Pixels == 0, "Out of bounds seed");
            var open = new PixelBuffer(120, 80, 0); Check(Fills.Region(open, new Pixel(0, 0), 2, 1, method).Pixels == 9600, "Open region termination");
        }
        var polygon = new PixelBuffer(20, 20, 0); Fills.Polygon(polygon, new[] { new Vec2(2, 3), new Vec2(12, 3), new Vec2(12, 9), new Vec2(2, 9) }, 1);
        Check(polygon.Data.Count(p => p == 1) == 60, "Polygon pixel-center area");
        var ring = new Surface(100, 100, 0); ring.Circle(new Vec2(50, 50), 40, 1); ring.Circle(new Vec2(50, 50), 15, 1);
        reference = null;
        foreach (FillMethod method in Enum.GetValues(typeof(FillMethod)))
        {
            var b = ring.Buffer.Clone(); Fills.Region(b, new Pixel(50, 25), 2, 1, method);
            Check(b.Get(50, 50) == 0 && b.Get(0, 0) == 0, "Ring leaked");
            if (reference != null) Check(reference.SequenceEqual(b.Data), "Ring algorithms disagree"); reference = b.Data;
        }
        Console.WriteLine("OK rellenos: concavidad, agujeros, límites, repetición y equivalencia de los 3 métodos.");
    }
    private static void CurveTests()
    {
        var cubic = new[] { new Vec2(0, 0), new Vec2(1, 2), new Vec2(3, 3), new Vec2(4, 0) };
        Point(Curves.Bernstein(cubic, .5), new Vec2(2, 1.875), 1e-12, "Manual Bernstein");
        Point(Curves.DeCasteljau(cubic, .5), new Vec2(2, 1.875), 1e-12, "Manual Casteljau");
        Point(Curves.BSpline(cubic, .5), new Vec2(2, 1.875), 1e-12, "Cubic clamped spline");
        var random = new Random(90210);
        for (int count = 2; count <= 32; count++)
        {
            var points = new List<Vec2>(); for (int i = 0; i < count; i++) points.Add(new Vec2(random.NextDouble() * 1200, random.NextDouble() * 760));
            for (int i = 0; i <= 100; i++)
            {
                double t = i / 100.0; Point(Curves.Bernstein(points, t), Curves.DeCasteljau(points, t), 1e-9, "Bezier disagreement");
                var spline = Curves.BSpline(points, t);
                Check(spline.X >= points.Min(p => p.X) - 1e-9 && spline.X <= points.Max(p => p.X) + 1e-9 && spline.Y >= points.Min(p => p.Y) - 1e-9 && spline.Y <= points.Max(p => p.Y) + 1e-9, "Spline convex hull bounds");
            }
            Point(Curves.BSpline(points, 0), points[0], 1e-12, "Spline start"); Point(Curves.BSpline(points, 1), points[count - 1], 1e-12, "Spline end");
        }
        Check(Curves.Sample(cubic, 50, Curves.Bernstein).Count == 51, "Sample endpoint inclusion");
        Console.WriteLine("OK curvas: grados 1–31, 3 131 comparaciones numéricas, B-Spline y cálculo manual cúbico.");
    }
    private static void ClipTests()
    {
        var rect = new RectD(new Vec2(0, 0), new Vec2(10, 10)); var a = new Vec2(-5, 5); var b = new Vec2(15, 5);
        Check(Clipping.CohenSutherland(ref a, ref b, rect), "Horizontal clipping rejected"); Point(a, new Vec2(0, 5), 1e-12, "Horizontal left"); Point(b, new Vec2(10, 5), 1e-12, "Horizontal right");
        a = new Vec2(5, -5); b = new Vec2(5, 15); Check(Clipping.CohenSutherland(ref a, ref b, rect), "Vertical rejected"); Point(a, new Vec2(5, 0), 1e-12, "Vertical top");
        a = new Vec2(-5, -5); b = new Vec2(-5, 15); Check(!Clipping.CohenSutherland(ref a, ref b, rect), "Outside accepted");
        a = b = new Vec2(0, 0); Check(Clipping.CohenSutherland(ref a, ref b, rect), "Boundary point rejected");
        var clipped = Clipping.SutherlandHodgman(new[] { new Vec2(-5, -5), new Vec2(15, -5), new Vec2(15, 15), new Vec2(-5, 15) }, rect);
        Check(clipped.Count == 4 && clipped.All(p => rect.Contains(p)), "Enclosing polygon clip");
        double area = 0; for (int i = 0; i < clipped.Count; i++) area += clipped[i].X * clipped[(i + 1) % clipped.Count].Y - clipped[i].Y * clipped[(i + 1) % clipped.Count].X;
        Close(Math.Abs(area) / 2, 100, 1e-12, "Clipped polygon area");
        var random = new Random(42);
        for (int i = 0; i < 5000; i++)
        {
            var start = new Vec2(random.Next(-20, 30), random.Next(-20, 30)); var end = new Vec2(random.Next(-20, 30), random.Next(-20, 30)); a = start; b = end;
            if (!Clipping.CohenSutherland(ref a, ref b, rect)) continue;
            Check(a.X >= -1e-9 && a.X <= 10 + 1e-9 && a.Y >= -1e-9 && a.Y <= 10 + 1e-9 && b.X >= -1e-9 && b.X <= 10 + 1e-9 && b.Y >= -1e-9 && b.Y <= 10 + 1e-9, "Clipping bounds");
            Close((a.X - start.X) * (end.Y - start.Y) - (a.Y - start.Y) * (end.X - start.X), 0, 1e-9, "Clipping collinearity");
        }
        Console.WriteLine("OK recorte: intersecciones, rechazos, vértices, áreas y 5 000 líneas aleatorias.");
    }
    private static void SimulationAndStorage()
    {
        var vehicle = new VehicleSimulation { Speed = 10 };
        vehicle.SetPath(new[] { new Vec2(0, 0), new Vec2(0, 0), new Vec2(10, 0), new Vec2(10, 20) });
        Close(vehicle.Length, 30, 1e-12, "Path length"); vehicle.Running = true; vehicle.Tick(1.5); Point(vehicle.Position, new Vec2(10, 5), 1e-12, "Arc length position"); Close(vehicle.Angle, Math.PI / 2, 1e-12, "Vehicle rotation");
        vehicle.Running = false; vehicle.Tick(4); Close(vehicle.Travel, 15, 1e-12, "Pause"); vehicle.Running = true; vehicle.Tick(10); Check(!vehicle.Running, "Open path did not stop"); Point(vehicle.Position, new Vec2(10, 20), 1e-12, "End pose");
        vehicle.Reset(); vehicle.Loop = true; vehicle.Running = true; vehicle.Tick(3.5); Point(vehicle.Position, new Vec2(5, 0), 1e-12, "Loop");
        Point(Transform2D.Pose(new Vec2(10, 20), Math.PI / 2, 2).Apply(new Vec2(1, 0)), new Vec2(10, 22), 1e-12, "Homogeneous transform");
        var demo = Circuit.Demo(); demo.Validate(); string file = Path.Combine(Path.GetTempPath(), "circuitlab-test-" + Guid.NewGuid() + ".json");
        try { demo.Save(file); var loaded = Circuit.Load(file); Check(loaded.Control.Count == demo.Control.Count && loaded.Shapes.Count == demo.Shapes.Count && loaded.BuildPath().Count == demo.BuildPath().Count, "JSON roundtrip"); }
        finally { if (File.Exists(file)) File.Delete(file); }
        bool rejected = false; demo.Control[0] = new Vec2(double.NaN, 0); try { demo.Validate(); } catch (InvalidDataException) { rejected = true; } Check(rejected, "Invalid JSON coordinates accepted");
        Console.WriteLine("OK simulación y archivos: velocidad por distancia, pausa, reinicio, bucle, matrices y JSON.");
    }
    private static void RenderTests()
    {
        var c = Circuit.Demo(); var path = c.BuildPath(); var v = new VehicleSimulation(); v.SetPath(path);
        var s = SceneRenderer.Static(c, path, true, LineMethod.Bresenham); SceneRenderer.Vehicle(s, v.Position, v.Angle, 1, c.VehicleColor);
        Directory.CreateDirectory("artifacts"); using (var bitmap = s.ToBitmap()) bitmap.Save("artifacts/render-test.png");
        var perspective = PerspectiveRenderer.Render(path, c, v, .35, .87, 950); using (var bitmap = perspective.ToBitmap()) bitmap.Save("artifacts/perspective-test.png");
        Check(s.Buffer.Data.Distinct().Count() > 8 && perspective.Buffer.Data.Distinct().Count() > 4, "Render lacks scene");
        Console.WriteLine("OK renderizado: mapas de píxeles 2D y perspectiva guardados en artifacts/.");
    }
    private static int Main()
    {
        try { Lines(); CirclesAndEllipses(); FillTests(); CurveTests(); ClipTests(); SimulationAndStorage(); RenderTests(); Console.WriteLine("PASS · " + assertions + " comprobaciones."); return 0; }
        catch (Exception e) { Console.Error.WriteLine("FAIL: " + e); return 1; }
    }
}
