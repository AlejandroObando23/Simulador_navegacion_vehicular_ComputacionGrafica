using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using CircuitLab.Core;
using CircuitLab.Rendering;

internal static class Benchmarks
{
    private static string F(double value) { return value.ToString("F6", CultureInfo.InvariantCulture); }
    private static void Main()
    {
        Directory.CreateDirectory("docs");
        using (var w = new StreamWriter("docs/RESULTADOS.md"))
        {
            w.WriteLine("# Resultados experimentales\n");
            w.WriteLine("Mediciones reales de esta implementación. Entorno: " + Environment.OSVersion + "; CLR " + Environment.Version + "; proceso de " + (IntPtr.Size * 8) + " bits; Mono=" + (Type.GetType("Mono.Runtime") != null) + ".");
            w.WriteLine("\nCada fila usa 10 ejecuciones medidas y un calentamiento previo. Stopwatch.Frequency = " + Stopwatch.Frequency + " Hz. Se excluyen dibujo, copia de lienzos, preparación de parámetros y cálculo de diferencias. Se incluyen las listas y estructuras de trabajo del algoritmo. Los tiempos dependen del equipo, del JIT y del recolector de basura; no son garantías de rendimiento.\n");
            w.WriteLine("## Circunferencias\n\nCentro (380, 300), tres radios. Píxeles únicos antes de recortar al lienzo; error radial = máximo |distancia al centro − radio|.\n");
            w.WriteLine("| Radio | Método | Iteraciones | Píxeles | Error radial px | Media ms | Mín. ms | Máx. ms |\n|---:|---|---:|---:|---:|---:|---:|---:|");
            foreach (int radius in new[] { 20, 80, 200 })
            foreach (CircleMethod method in Enum.GetValues(typeof(CircleMethod)))
            {
                RasterResult result = null; var center = new Pixel(380, 300);
                var time = Timing.Measure(() => result = Raster.Circle(center, radius, method));
                double error = result.Pixels.Max(p => Math.Abs(Math.Sqrt((p.X - center.X) * (p.X - center.X) + (p.Y - center.Y) * (p.Y - center.Y)) - radius));
                w.WriteLine("| " + radius + " | " + method + " | " + result.Iterations + " | " + result.Pixels.Count + " | " + F(error) + " | " + F(time.MeanMs) + " | " + F(time.MinMs) + " | " + F(time.MaxMs) + " |");
            }
            w.WriteLine("\n## Rellenos\n\nLienzo 760 × 600. Fondo 0, borde 1, relleno 2. La columna Igual verifica la igualdad exacta de la imagen con FloodFill en cada escenario. La iteración de Scanline corresponde a una franja; en Flood y Boundary corresponde a un píxel extraído de la pila.\n");
            w.WriteLine("| Escenario / semilla | Método | Píxeles | Iteraciones | Igual | Media ms | Mín. ms | Máx. ms |\n|---|---|---:|---:|---|---:|---:|---:|");
            for (int scenario = 0; scenario < 3; scenario++)
            {
                var baseline = new Surface(760, 600, 0); Pixel seed = new Pixel(380, scenario == 2 ? 170 : 300);
                string name = scenario == 0 ? "Rectángulo / (380,300)" : scenario == 1 ? "Cóncavo / (380,300)" : "Anillo / (380,170)";
                if (scenario == 0) baseline.Polyline(new[] { new Vec2(110, 100), new Vec2(650, 100), new Vec2(650, 500), new Vec2(110, 500) }, 1, 1, true);
                else if (scenario == 1) baseline.Polyline(new[] { new Vec2(130, 110), new Vec2(640, 110), new Vec2(640, 250), new Vec2(440, 250), new Vec2(440, 490), new Vec2(130, 490) }, 1, 1, true);
                else { baseline.Circle(new Vec2(380, 300), 220, 1); baseline.Circle(new Vec2(380, 300), 90, 1); }
                int[] reference = null;
                foreach (FillMethod method in Enum.GetValues(typeof(FillMethod)))
                {
                    var buffers = new PixelBuffer[11]; for (int j = 0; j < 11; j++) buffers[j] = baseline.Buffer.Clone();
                    int index = 0; FillResult result = null;
                    var time = Timing.Measure(() => result = Fills.Region(buffers[index++], seed, 2, 1, method));
                    if (reference == null) reference = buffers[10].Data;
                    bool same = reference.SequenceEqual(buffers[10].Data);
                    w.WriteLine("| " + name + " | " + method + " | " + result.Pixels + " | " + result.Iterations + " | " + (same ? "Sí" : "No") + " | " + F(time.MeanMs) + " | " + F(time.MinMs) + " | " + F(time.MaxMs) + " |");
                }
            }
            w.WriteLine("\n## Bézier\n\nPuntos deterministas: Pᵢ = (50+800·i/n, 300+220·sin(1.7·i)). Se varían grado y muestras. Δ es la máxima distancia euclídea entre ambos resultados.\n");
            w.WriteLine("| Grado n | Muestras M+1 | Bernstein media ms | Casteljau media ms | Δ máxima px |\n|---:|---:|---:|---:|---:|");
            foreach (int degree in new[] { 3, 10, 25 }) foreach (int intervals in new[] { 100, 1000, 3000 })
            {
                var control = new List<Vec2>(); for (int i = 0; i <= degree; i++) control.Add(new Vec2(50 + 800.0 * i / degree, 300 + 220 * Math.Sin(1.7 * i)));
                List<Vec2> a = null, b = null;
                var ta = Timing.Measure(() => a = Curves.Sample(control, intervals, Curves.Bernstein));
                var tb = Timing.Measure(() => b = Curves.Sample(control, intervals, Curves.DeCasteljau));
                double max = 0; for (int i = 0; i < a.Count; i++) max = Math.Max(max, Vec2.Distance(a[i], b[i]));
                w.WriteLine("| " + degree + " | " + (intervals + 1) + " | " + F(ta.MeanMs) + " | " + F(tb.MeanMs) + " | " + max.ToString("E6", CultureInfo.InvariantCulture) + " |");
            }
            w.WriteLine("\n## Interpretación\n");
            w.WriteLine("- Punto medio y Bresenham producen aquí el mismo contorno con diferentes parámetros de decisión. Sus iteraciones aprovechan ocho simetrías. Paramétrico recorre la vuelta completa con senos y cosenos, genera otro conjunto de píxeles y requiere más evaluaciones. El HashSet utilizado para eliminar duplicados también forma parte del coste medido.");
            w.WriteLine("- Los tres rellenos coinciden en estos lienzos de interior uniforme y borde cerrado. Scanline reduce las operaciones de pila al trabajar por franjas. Esto no implica que siempre sea más rápido: la geometría, la conectividad y las asignaciones de memoria influyen. BoundaryFill puede recorrer varios colores interiores; FloodFill y Scanline solo reemplazan el color inicial.");
            w.WriteLine("- En Bézier, la complejidad asintótica no determina por sí sola el ganador para grados pequeños: Bernstein emplea Math.Pow y Casteljau usa interpolaciones. Al aumentar n, el trabajo cuadrático de Casteljau crece más rápidamente. Las discrepancias observadas se deben a la aritmética double; estas pruebas no demuestran estabilidad para grados o escalas arbitrarios.");
            w.WriteLine("- Para explicar la construcción geométrica y para el simulador se usa De Casteljau. Para comparar evaluación directa en grados mayores se incluye Bernstein. Las B-Splines del editor se evalúan por De Boor y no se confunden con las curvas de Bézier de la comparación.");
        }
        Directory.CreateDirectory("examples"); Circuit.Demo().Save("examples/circuito-demo.json");
        Console.WriteLine("Generados docs/RESULTADOS.md y examples/circuito-demo.json");
    }
}
