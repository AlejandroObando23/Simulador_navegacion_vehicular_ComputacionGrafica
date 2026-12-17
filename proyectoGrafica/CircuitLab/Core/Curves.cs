using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace CircuitLab.Core
{
    public static class Curves
    {
        public static Vec2 Bernstein(IList<Vec2> control, double t)
        {
            if (control.Count == 0) return new Vec2();
            if (t <= 0) return control[0];
            if (t >= 1) return control[control.Count - 1];
            int n = control.Count - 1; double binomial = 1; Vec2 sum = new Vec2();
            for (int i = 0; i <= n; i++)
            {
                if (i > 0) binomial *= (double)(n - i + 1) / i;
                double weight = binomial * Math.Pow(1 - t, n - i) * Math.Pow(t, i);
                sum += control[i] * weight;
            }
            return sum;
        }
        public static Vec2 DeCasteljau(IList<Vec2> control, double t)
        {
            if (control.Count == 0) return new Vec2();
            var work = new Vec2[control.Count]; control.CopyTo(work, 0);
            for (int level = work.Length - 1; level > 0; level--)
                for (int i = 0; i < level; i++) work[i] = Vec2.Lerp(work[i], work[i + 1], t);
            return work[0];
        }
        public static List<List<Vec2>> CasteljauLevels(IList<Vec2> control, double t)
        {
            var levels = new List<List<Vec2>>(); var current = new List<Vec2>(control); levels.Add(current);
            while (current.Count > 1)
            {
                var next = new List<Vec2>();
                for (int i = 0; i + 1 < current.Count; i++) next.Add(Vec2.Lerp(current[i], current[i + 1], t));
                levels.Add(next); current = next;
            }
            return levels;
        }
        // Clamped uniform B-spline, evaluated by De Boor, degree <= 3.
        public static Vec2 BSpline(IList<Vec2> control, double t)
        {
            if (control.Count == 0) return new Vec2();
            if (control.Count == 1 || t <= 0) return control[0];
            if (t >= 1) return control[control.Count - 1];
            int n = control.Count - 1, p = Math.Min(3, n);
            double[] knots = new double[n + p + 2];
            for (int i = 0; i < knots.Length; i++) knots[i] = i <= p ? 0 : i >= n + 1 ? 1 : (double)(i - p) / (n - p + 1);
            int span = p;
            while (span < n && t >= knots[span + 1]) span++;
            var d = new Vec2[p + 1];
            for (int j = 0; j <= p; j++) d[j] = control[span - p + j];
            for (int r = 1; r <= p; r++)
                for (int j = p; j >= r; j--)
                {
                    int i = span - p + j;
                    double denominator = knots[i + p - r + 1] - knots[i];
                    double alpha = denominator == 0 ? 0 : (t - knots[i]) / denominator;
                    d[j] = Vec2.Lerp(d[j - 1], d[j], alpha);
                }
            return d[p];
        }
        public static List<Vec2> Sample(IList<Vec2> control, int samples, Func<IList<Vec2>, double, Vec2> evaluate)
        {
            if (samples < 1 || samples > 20000) throw new ArgumentOutOfRangeException("samples");
            var result = new List<Vec2>();
            if (control.Count == 0) return result;
            for (int i = 0; i <= samples; i++) result.Add(evaluate(control, (double)i / samples));
            return result;
        }
    }
    public sealed class Timing
    {
        public double MeanMs, MinMs, MaxMs;
        public int Repetitions;
        public static Timing Measure(Action action, int repeats = 10)
        {
            if (repeats < 10) throw new ArgumentOutOfRangeException("repeats");
            action(); // JIT / warm-up, not included in the measurements.
            var value = new Timing { Repetitions = repeats, MinMs = double.MaxValue };
            var watch = new Stopwatch();
            for (int i = 0; i < repeats; i++)
            {
                watch.Restart(); action(); watch.Stop(); double ms = watch.ElapsedTicks * 1000.0 / Stopwatch.Frequency;
                value.MeanMs += ms; value.MinMs = Math.Min(value.MinMs, ms); value.MaxMs = Math.Max(value.MaxMs, ms);
            }
            value.MeanMs /= repeats; return value;
        }
    }
}
