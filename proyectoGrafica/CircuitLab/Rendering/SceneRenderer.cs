using System;
using System.Collections.Generic;
using CircuitLab.Core;

namespace CircuitLab.Rendering
{
    //comentarios
    public static class Palette
    {
        public const int Background = unchecked((int)0xFFF5F7F4), Grid = unchecked((int)0xFFDCE5DF), Ink = unchecked((int)0xFF203D42), Teal = unchecked((int)0xFF078675), Orange = unchecked((int)0xFFF37B50), Blue = unchecked((int)0xFF397BD0), White = unchecked((int)0xFFFFFFFF);
    }
    public static class SceneRenderer
    {
        public static Surface Static(Circuit circuit, IList<Vec2> path, bool handles, LineMethod lineMethod)
        {
            var s = new Surface(1200, 760, Palette.Background);
            for (int x = 20; x < 1200; x += 20) for (int y = 20; y < 760; y += 20) s.Buffer.Put(x, y, Palette.Grid);
            foreach (var shape in circuit.Shapes) DrawShape(s, shape, circuit.ClipEnabled ? (RectD?)circuit.Clip : null, lineMethod);
            s.Polyline(path, unchecked((int)0xFFCBD7CF), circuit.RoadWidth + 8);
            s.Polyline(path, unchecked((int)0xFF4F6061), circuit.RoadWidth);
            // Dash phase measured in world pixels, independent of curve sampling.
            double traveled = 0;
            for (int i = 1; i < path.Count; i++)
            {
                double length = Vec2.Distance(path[i - 1], path[i]);
                for (double d = 0; d < length; d += 2)
                    if (((int)(traveled + d) / 18) % 2 == 0) s.Dot(Vec2.Lerp(path[i - 1], path[i], d / length), 1, unchecked((int)0xFFE4DCA4));
                traveled += length;
            }
            if (handles)
            {
                s.Polyline(circuit.Control, unchecked((int)0xFFADCFC4));
                foreach (Vec2 p in circuit.Control) { s.Dot(p, 7, Palette.White); s.Circle(p, 7, Palette.Teal); s.Dot(p, 3, Palette.Teal); }
            }
            if (path.Count > 1)
            {
                Vec2 a = path[0], delta = path[1] - a; double angle = Math.Atan2(delta.Y, delta.X);
                var t = Transform2D.Pose(a, angle, 1);
                for (int row = -3; row < 3; row++) for (int col = -1; col < 1; col++)
                {
                    var corners = new[] { new Vec2(col * 6, row * 6), new Vec2((col + 1) * 6, row * 6), new Vec2((col + 1) * 6, (row + 1) * 6), new Vec2(col * 6, (row + 1) * 6) };
                    s.Polygon(Map(corners, t), (row + col) % 2 == 0 ? Palette.White : Palette.Ink);
                }
            }
            if (circuit.ClipEnabled)
            {
                RectD r = circuit.Clip;
                s.Polyline(new[] { new Vec2(r.Left, r.Top), new Vec2(r.Right, r.Top), new Vec2(r.Right, r.Bottom), new Vec2(r.Left, r.Bottom) }, Palette.Orange, 2, true);
            }
            return s;
        }
        public static void DrawShape(Surface s, Shape shape, RectD? clip, LineMethod method)
        {
            if (shape.Points.Count < 2) return;
            Vec2 a = shape.Points[0], b = shape.Points[1];
            switch (shape.Kind)
            {
                case ShapeKind.Line:
                    if (!clip.HasValue || Clipping.CohenSutherland(ref a, ref b, clip.Value)) s.Line(a, b, shape.Color, 1, method);
                    break;
                case ShapeKind.Circle:
                    int radius = Raster.Round(Vec2.Distance(a, b));
                    if (shape.Filled) s.Dot(a, radius, shape.Color); else s.Circle(a, radius, shape.Color);
                    break;
                case ShapeKind.Ellipse:
                    s.Ellipse((a + b) * .5, Raster.Round(Math.Abs(b.X - a.X) / 2), Raster.Round(Math.Abs(b.Y - a.Y) / 2), shape.Color, shape.Filled);
                    break;
                case ShapeKind.Polygon:
                    IList<Vec2> points = clip.HasValue ? Clipping.SutherlandHodgman(shape.Points, clip.Value) : shape.Points;
                    if (shape.Filled) s.Polygon(points, shape.Color);
                    s.Polyline(points, shape.Color, 1, true, method); break;
            }
        }
        public static List<Vec2> Map(IList<Vec2> input, Transform2D transform)
        { var output = new List<Vec2>(); foreach (var p in input) output.Add(transform.Apply(p)); return output; }
        public static void Vehicle(Surface s, Vec2 position, double angle, double scale, int color)
        {
            var t = Transform2D.Pose(position, angle, scale);
            Action<double, double, double, double, int> box = (x, y, w, h, c) => s.Polygon(Map(new[] { new Vec2(x, y), new Vec2(x + w, y), new Vec2(x + w, y + h), new Vec2(x, y + h) }, t), c);
            box(-13, -13, 10, 5, Palette.Ink); box(7, -13, 10, 5, Palette.Ink); box(-13, 8, 10, 5, Palette.Ink); box(7, 8, 10, 5, Palette.Ink);
            s.Polygon(Map(new[] { new Vec2(-21, -9), new Vec2(16, -9), new Vec2(23, -5), new Vec2(23, 5), new Vec2(16, 9), new Vec2(-21, 9) }, t), color);
            box(-7, -7, 17, 14, Palette.Ink); box(2, -6, 7, 12, unchecked((int)0xFFB2EBE8));
            box(19, -7, 3, 4, unchecked((int)0xFFFFECA8)); box(19, 3, 3, 4, unchecked((int)0xFFFFECA8)); box(-21, -7, 2, 3, Palette.Orange); box(-21, 4, 2, 3, Palette.Orange);
        }
    }

    public static class PerspectiveRenderer
    {
        private struct CameraPoint { public double X, Y, Z; public CameraPoint(double x, double y, double z) { X = x; Y = y; Z = z; } }
        private sealed class Face { public List<CameraPoint> Points; public int Color; public double Depth; }
        public static Surface Render(IList<Vec2> path, Circuit circuit, VehicleSimulation vehicle, double yaw, double pitch, double focal)
        {
            var s = new Surface(1200, 760, unchecked((int)0xFFEAF3F5));
            double cy = Math.Cos(yaw), sy = Math.Sin(yaw), cp = Math.Cos(pitch), sp = Math.Sin(pitch);
            Func<Vec2, double, CameraPoint> camera = (p, height) =>
            {
                double x = p.X - 600, z = p.Y - 380, xr = x * cy - z * sy, zr = x * sy + z * cy;
                return new CameraPoint(xr, zr * sp - height * cp - 40, 1150 + zr * cp + height * sp);
            };
            Func<CameraPoint, Vec2> project = p => new Vec2(600 + focal * p.X / p.Z, 360 + focal * p.Y / p.Z);
            var faces = new List<Face>();
            Action<IList<Vec2>, double, int> face = (points, h, color) =>
            {
                var f = new Face { Points = new List<CameraPoint>(), Color = color };
                foreach (var p in points) { var q = camera(p, h); f.Points.Add(q); f.Depth += q.Z / points.Count; }
                faces.Add(f);
            };
            face(new[] { new Vec2(-300, -300), new Vec2(1500, -300), new Vec2(1500, 1060), new Vec2(-300, 1060) }, 0, unchecked((int)0xFFDBE6D7));
            var normals = new List<Vec2>();
            for (int i = 0; i < path.Count; i++)
            {
                int before = Math.Max(0, i - 1), after = Math.Min(path.Count - 1, i + 1);
                if (circuit.Closed && path.Count > 3 && (i == 0 || i == path.Count - 1)) { before = path.Count - 2; after = 1; }
                Vec2 tangent = path[after] - path[before]; double length = tangent.Length;
                normals.Add(length < 1e-8 ? new Vec2() : new Vec2(-tangent.Y / length, tangent.X / length) * (circuit.RoadWidth / 2.0));
            }
            for (int i = 1; i < path.Count; i++)
            {
                Vec2 a = path[i - 1], b = path[i], d = b - a; double length = d.Length;
                if (length < 1e-8) continue;
                face(new[] { a + normals[i - 1], b + normals[i], b - normals[i], a - normals[i - 1] }, 2, unchecked((int)0xFF516363));
            }
            // Render the ground first; sort road faces from far to near (painter's algorithm).
            Face ground = faces[0]; faces.RemoveAt(0); faces.Sort((a, b) => b.Depth.CompareTo(a.Depth)); faces.Insert(0, ground);
            if (vehicle.Length > 0)
            {
                var t = Transform2D.Pose(vehicle.Position, vehicle.Angle, circuit.VehicleScale);
                var corners = SceneRenderer.Map(new[] { new Vec2(-22, -11), new Vec2(22, -11), new Vec2(22, 11), new Vec2(-22, 11) }, t);
                face(corners, 5, Palette.Ink); face(corners, 19, circuit.VehicleColor);
                face(SceneRenderer.Map(new[] { new Vec2(-7, -8), new Vec2(9, -8), new Vec2(9, 8), new Vec2(-7, 8) }, t), 20, unchecked((int)0xFFB2EBE8));
                for (int j = 0; j < 4; j++)
                {
                    Vec2 a = corners[j], b = corners[(j + 1) % 4];
                    var side = new Face { Color = circuit.VehicleColor, Points = new List<CameraPoint> { camera(a, 5), camera(b, 5), camera(b, 19), camera(a, 19) } };
                    // Sides precede the roof; no external 3D renderer is involved.
                    faces.Insert(faces.Count - 2, side);
                }
            }
            foreach (var f in faces)
            {
                var clipped = NearClip(f.Points, 80); var projected = new List<Vec2>();
                foreach (var p in clipped) projected.Add(project(p));
                s.Polygon(projected, f.Color);
            }
            return s;
        }
        private static List<CameraPoint> NearClip(List<CameraPoint> points, double near)
        {
            var output = new List<CameraPoint>(); if (points.Count == 0) return output;
            var a = points[points.Count - 1];
            foreach (var b in points)
            {
                if ((a.Z >= near) != (b.Z >= near))
                {
                    double t = (near - a.Z) / (b.Z - a.Z);
                    output.Add(new CameraPoint(a.X + t * (b.X - a.X), a.Y + t * (b.Y - a.Y), near));
                }
                if (b.Z >= near) output.Add(b); a = b;
            }
            return output;
        }
    }
}
