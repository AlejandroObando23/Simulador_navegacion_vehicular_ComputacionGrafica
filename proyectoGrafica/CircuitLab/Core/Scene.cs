using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace CircuitLab.Core
{
    //comentarios 
    public enum ShapeKind { Line, Circle, Ellipse, Polygon }
    public enum PathKind { Polyline, Bezier, BSpline }
    [DataContract]
    public sealed class Shape
    {
        [DataMember] public ShapeKind Kind;
        [DataMember] public List<Vec2> Points = new List<Vec2>();
        [DataMember] public int Color;
        [DataMember] public bool Filled;
    }
    [DataContract]
    public sealed class Circuit
    {
        [DataMember] public int Version = 1;
        [DataMember] public List<Shape> Shapes = new List<Shape>();
        [DataMember] public List<Vec2> Control = new List<Vec2>();
        [DataMember] public PathKind PathKind = PathKind.BSpline;
        [DataMember] public bool Closed;
        [DataMember] public RectD Clip = new RectD(new Vec2(160, 120), new Vec2(1040, 640));
        [DataMember] public bool ClipEnabled;
        [DataMember] public int VehicleColor = unchecked((int)0xFFFF725E);
        [DataMember] public double VehicleScale = 1;
        [DataMember] public int RoadWidth = 48;
        public List<Vec2> BuildPath()
        {
            var path = PathKind == PathKind.Polyline ? new List<Vec2>(Control) : Curves.Sample(Control, 600, PathKind == PathKind.Bezier ? (Func<IList<Vec2>, double, Vec2>)Curves.DeCasteljau : Curves.BSpline);
            if (Closed && path.Count > 1 && Vec2.Distance(path[0], path[path.Count - 1]) > .001) path.Add(path[0]);
            return path;
        }
        public static Circuit Demo()
        {
            var c = new Circuit();
            c.Control.AddRange(new[] { new Vec2(230, 520), new Vec2(170, 280), new Vec2(330, 160), new Vec2(670, 160), new Vec2(990, 230), new Vec2(1020, 480), new Vec2(810, 610), new Vec2(560, 470), new Vec2(360, 640), new Vec2(230, 520) });
            c.Closed = true;
            c.Shapes.Add(new Shape { Kind = ShapeKind.Circle, Points = new List<Vec2> { new Vec2(600, 325), new Vec2(660, 325) }, Color = unchecked((int)0xFFB9DAC9), Filled = true });
            c.Shapes.Add(new Shape { Kind = ShapeKind.Ellipse, Points = new List<Vec2> { new Vec2(750, 340), new Vec2(860, 400) }, Color = unchecked((int)0xFFC4DBF0), Filled = true });
            c.Shapes.Add(new Shape { Kind = ShapeKind.Polygon, Points = new List<Vec2> { new Vec2(420, 320), new Vec2(480, 310), new Vec2(490, 390), new Vec2(410, 390) }, Color = unchecked((int)0xFFD9CDB8), Filled = true });
            return c;
        }
        public void Save(string file)
        {
            using (var stream = File.Create(file)) new DataContractJsonSerializer(typeof(Circuit)).WriteObject(stream, this);
        }
        public static Circuit Load(string file)
        {
            if (new FileInfo(file).Length > 2000000) throw new InvalidDataException("El archivo supera 2 MB.");
            Circuit value;
            using (var stream = File.OpenRead(file)) value = (Circuit)new DataContractJsonSerializer(typeof(Circuit)).ReadObject(stream);
            value.Validate(); return value;
        }
        public void Validate()
        {
            if (Version != 1 || Shapes == null || Control == null || Shapes.Count > 500 || Control.Count > 32 || !Enum.IsDefined(typeof(PathKind), PathKind)) throw new InvalidDataException("Formato de circuito no válido.");
            Action<Vec2> check = p => { if (double.IsNaN(p.X) || double.IsNaN(p.Y) || double.IsInfinity(p.X) || double.IsInfinity(p.Y) || p.X < 0 || p.Y < 0 || p.X > 1200 || p.Y > 760) throw new InvalidDataException("Coordenadas fuera del lienzo (1200 × 760)."); };
            foreach (var p in Control) check(p);
            foreach (var s in Shapes)
            {
                if (s == null || s.Points == null || !Enum.IsDefined(typeof(ShapeKind), s.Kind) || (s.Kind == ShapeKind.Polygon ? s.Points.Count < 3 || s.Points.Count > 100 : s.Points.Count != 2)) throw new InvalidDataException("Primitiva inválida.");
                foreach (var p in s.Points) check(p);
            }
            check(new Vec2(Clip.Left, Clip.Top)); check(new Vec2(Clip.Right, Clip.Bottom));
            if (Clip.Right < Clip.Left || Clip.Bottom < Clip.Top || RoadWidth < 16 || RoadWidth > 100 || double.IsNaN(VehicleScale) || VehicleScale < .5 || VehicleScale > 2) throw new InvalidDataException("Parámetros fuera de rango.");
        }
    }
    // Arc-length parametrization removes speed changes caused by uneven t sampling.
    public sealed class VehicleSimulation
    {
        private readonly List<Vec2> path = new List<Vec2>();
        private readonly List<double> distance = new List<double>();
        public double Length { get; private set; }
        public double Travel { get; private set; }
        public double Speed { get; set; } = 100;
        public bool Running { get; set; }
        public bool Loop { get; set; }
        public Vec2 Position { get; private set; }
        public double Angle { get; private set; }
        public void SetPath(IList<Vec2> points)
        {
            path.Clear(); distance.Clear(); Length = 0;
            foreach (var p in points)
            {
                if (path.Count > 0)
                {
                    double segment = Vec2.Distance(path[path.Count - 1], p);
                    if (segment < 1e-9) continue;
                    Length += segment;
                }
                path.Add(p); distance.Add(Length);
            }
            Reset();
        }
        public void Reset() { Travel = 0; Running = false; UpdatePose(); }
        public void Tick(double seconds)
        {
            if (!Running || Length <= 0) return;
            Travel += Math.Max(0, seconds) * Speed;
            if (Travel >= Length)
            {
                if (Loop) Travel %= Length;
                else { Travel = Length; Running = false; }
            }
            UpdatePose();
        }
        private void UpdatePose()
        {
            if (path.Count == 0) { Position = new Vec2(); Angle = 0; return; }
            if (path.Count == 1) { Position = path[0]; Angle = 0; return; }
            int index = distance.BinarySearch(Travel);
            if (index < 0) index = ~index;
            index = Math.Max(1, Math.Min(path.Count - 1, index));
            Vec2 a = path[index - 1], b = path[index];
            double t = (Travel - distance[index - 1]) / (distance[index] - distance[index - 1]);
            Position = Vec2.Lerp(a, b, t); Angle = Math.Atan2(b.Y - a.Y, b.X - a.X);
        }
    }
}
