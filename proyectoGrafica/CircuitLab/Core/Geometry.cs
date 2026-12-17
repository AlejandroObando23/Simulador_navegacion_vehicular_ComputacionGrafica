using System;
using System.Runtime.Serialization;

namespace CircuitLab.Core
{
    [DataContract]
    public struct Vec2
    {
        [DataMember] public double X;
        [DataMember] public double Y;
        public Vec2(double x, double y) { X = x; Y = y; }
        public static Vec2 operator +(Vec2 a, Vec2 b) { return new Vec2(a.X + b.X, a.Y + b.Y); }
        public static Vec2 operator -(Vec2 a, Vec2 b) { return new Vec2(a.X - b.X, a.Y - b.Y); }
        public static Vec2 operator *(Vec2 a, double k) { return new Vec2(a.X * k, a.Y * k); }
        public double Length { get { return Math.Sqrt(X * X + Y * Y); } }
        public static double Distance(Vec2 a, Vec2 b) { return (a - b).Length; }
        public static Vec2 Lerp(Vec2 a, Vec2 b, double t) { return a * (1 - t) + b * t; }
        public override string ToString() { return string.Format("({0:0.###}, {1:0.###})", X, Y); }
    }

    public struct Pixel : IEquatable<Pixel>
    {
        public int X, Y;
        public Pixel(int x, int y) { X = x; Y = y; }
        public bool Equals(Pixel p) { return X == p.X && Y == p.Y; }
        public override bool Equals(object obj) { return obj is Pixel && Equals((Pixel)obj); }
        public override int GetHashCode() { unchecked { return X * 397 ^ Y; } }
        public override string ToString() { return "(" + X + ", " + Y + ")"; }
    }

    [DataContract]
    public struct RectD
    {
        [DataMember] public double Left, Top, Right, Bottom;
        public RectD(Vec2 a, Vec2 b)
        { Left = Math.Min(a.X, b.X); Right = Math.Max(a.X, b.X); Top = Math.Min(a.Y, b.Y); Bottom = Math.Max(a.Y, b.Y); }
        public bool Contains(Vec2 p) { return p.X >= Left && p.X <= Right && p.Y >= Top && p.Y <= Bottom; }
    }

    // Homogeneous 3 x 3 transform: T * R * S, applied to column vectors.
    public sealed class Transform2D
    {
        private readonly double[,] m;
        private Transform2D(double[,] matrix) { m = matrix; }
        public static Transform2D Pose(Vec2 position, double radians, double scale)
        {
            double c = Math.Cos(radians) * scale, s = Math.Sin(radians) * scale;
            return new Transform2D(new[,] { { c, -s, position.X }, { s, c, position.Y }, { 0.0, 0.0, 1.0 } });
        }
        public Vec2 Apply(Vec2 p) { return new Vec2(m[0, 0] * p.X + m[0, 1] * p.Y + m[0, 2], m[1, 0] * p.X + m[1, 1] * p.Y + m[1, 2]); }
    }
}
