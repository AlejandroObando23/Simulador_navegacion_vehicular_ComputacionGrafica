using System;
using System.Drawing;
using System.Windows.Forms;
using CircuitLab.Core;
using CircuitLab.Rendering;

namespace CircuitLab.UI
{
    public sealed class RegionLab : UserControl
    {
        private readonly RasterCanvas canvas = new RasterCanvas();
        private readonly ComboBox category = Theme.Combo(new[] { "Rasterizar circunferencia", "Rellenar región" });
        private readonly ComboBox circle = Theme.Combo(new[] { "Punto medio", "Bresenham", "Paramétrico trigonométrico" });
        private readonly ComboBox fill = Theme.Combo(new[] { "FloodFill · 4 vecinos", "BoundaryFill · 4 vecinos", "Scanline Seed Fill" });
        private readonly ComboBox preset = Theme.Combo(new[] { "Rectángulo", "Polígono cóncavo", "Anillo" });
        private readonly NumericUpDown cx = Theme.Number(380, 0, 759), cy = Theme.Number(300, 0, 599), radius = Theme.Number(150, 0, 290), sx = Theme.Number(380, 0, 759), sy = Theme.Number(300, 0, 599);
        private readonly DataGridView comparison = Theme.Table("Algoritmo", "Píxeles", "Iteraciones", "Media ms", "Mín. ms", "Máx. ms");
        private readonly Label info = Theme.Label("", 240, 110);
        private int boundary = Palette.Ink, fillColor = Palette.Teal;
        private bool ready;
        public RegionLab()
        {
            AutoScaleMode = AutoScaleMode.None;
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 292)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var controls = Theme.Flow(true); controls.Controls.Add(Theme.Label("ALGORITMOS DE REGIONES", 240, 28, true)); controls.Controls.Add(category);
            controls.Controls.Add(Theme.Label("Circunferencias", 240, 24, true)); controls.Controls.Add(circle);
            controls.Controls.Add(Row("Centro X / Y", cx, cy)); controls.Controls.Add(Row("Radio", radius));
            controls.Controls.Add(Theme.Label("Rellenos", 240, 24, true)); controls.Controls.Add(fill); controls.Controls.Add(preset); controls.Controls.Add(Row("Semilla X / Y", sx, sy));
            controls.Controls.Add(Theme.Button("Color del contorno", () => ChooseColor(false), 232)); controls.Controls.Add(Theme.Button("Color del relleno", () => ChooseColor(true), 232));
            controls.Controls.Add(Theme.Button("Ejecutar algoritmo", Execute, 232, true)); controls.Controls.Add(Theme.Button("Comparar categoría · 10 veces", Compare, 232)); controls.Controls.Add(Theme.Button("Limpiar / preparar lienzo", Prepare, 232)); controls.Controls.Add(info);
            controls.Controls.Add(Theme.Label("Haz clic en el lienzo para ubicar la semilla. Las comparaciones usan entradas y lienzos idénticos, con copia y dibujo fuera del cronómetro.", 240, 95));
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 }; body.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); body.RowStyles.Add(new RowStyle(SizeType.Absolute, 28)); body.RowStyles.Add(new RowStyle(SizeType.Absolute, 160));
            body.Controls.Add(canvas, 0, 0); body.Controls.Add(Theme.Label("Comparación · misma entrada · 10 ejecuciones + calentamiento · Stopwatch", 800, 25), 0, 1); body.Controls.Add(comparison, 0, 2);
            root.Controls.Add(controls, 0, 0); root.Controls.Add(body, 1, 0); Controls.Add(root);
            category.SelectedIndexChanged += (s, e) => Prepare(); preset.SelectedIndexChanged += (s, e) => { if (preset.SelectedIndex == 2) { sx.Value = 380; sy.Value = 170; } Prepare(); };
            foreach (var n in new[] { cx, cy, radius, sx, sy }) n.ValueChanged += (s, e) => { if (ready) Prepare(); };
            canvas.MouseDown += (s, e) => { Vec2 p; if (category.SelectedIndex == 1 && canvas.ToWorld(e.Location, out p)) { sx.Value = Math.Min(759, (int)p.X); sy.Value = Math.Min(599, (int)p.Y); } };
            ready = true; Prepare();
        }
        private static Control Row(string label, params Control[] controls)
        {
            var row = new FlowLayoutPanel { Width = 240, Height = 64, Margin = new Padding(0) }; row.Controls.Add(Theme.Label(label, 230, 20)); foreach (var c in controls) row.Controls.Add(c); return row;
        }
        private Surface Baseline()
        {
            var s = new Surface(760, 600, Palette.Background);
            if (preset.SelectedIndex == 0) s.Polyline(new[] { new Vec2(110, 100), new Vec2(650, 100), new Vec2(650, 500), new Vec2(110, 500) }, boundary, 1, true);
            else if (preset.SelectedIndex == 1) s.Polyline(new[] { new Vec2(130, 110), new Vec2(640, 110), new Vec2(640, 250), new Vec2(440, 250), new Vec2(440, 490), new Vec2(130, 490) }, boundary, 1, true);
            else { s.Circle(new Vec2(380, 300), 220, boundary); s.Circle(new Vec2(380, 300), 90, boundary); }
            return s;
        }
        private void Prepare()
        {
            bool region = category.SelectedIndex == 1;
            fill.Enabled = preset.Enabled = sx.Enabled = sy.Enabled = region; circle.Enabled = cx.Enabled = cy.Enabled = radius.Enabled = !region;
            var s = region ? Baseline() : new Surface(760, 600, Palette.Background);
            if (region) { s.Line(new Vec2((int)sx.Value - 6, (int)sy.Value), new Vec2((int)sx.Value + 6, (int)sy.Value), Palette.Orange); s.Line(new Vec2((int)sx.Value, (int)sy.Value - 6), new Vec2((int)sx.Value, (int)sy.Value + 6), Palette.Orange); }
            canvas.Present(s); comparison.Rows.Clear(); info.Text = region ? "Semilla naranja: solo un indicador visual; no modifica el lienzo que se rellena. Conectividad: 4 vecinos." : "Configura centro y radio. Se cuentan píxeles únicos, incluidas las simetrías. El lienzo recorta lo que queda fuera.";
        }
        private void ChooseColor(bool filling)
        {
            using (var dialog = new ColorDialog { Color = Color.FromArgb(filling ? fillColor : boundary) })
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    int color = dialog.Color.ToArgb();
                    if (color == Palette.Background || color == (filling ? boundary : fillColor)) { info.Text = "El fondo, contorno y relleno deben tener colores distintos para comparar los tres métodos."; return; }
                    if (filling) fillColor = color; else boundary = color; Prepare();
                }
        }
        private void Execute()
        {
            if (category.SelectedIndex == 0)
            {
                var result = Raster.Circle(new Pixel((int)cx.Value, (int)cy.Value), (int)radius.Value, (CircleMethod)circle.SelectedIndex);
                var s = new Surface(760, 600, Palette.Background); int visible = 0;
                foreach (var p in result.Pixels) { if (s.Buffer.Inside(p.X, p.Y)) visible++; s.Buffer.Put(p.X, p.Y, boundary); }
                canvas.Present(s); info.Text = string.Format("{0}\n{1} píxeles únicos · {2} visibles\n{3} iteraciones", circle.Text, result.Pixels.Count, visible, result.Iterations);
            }
            else
            {
                var s = Baseline(); var result = Fills.Region(s.Buffer, new Pixel((int)sx.Value, (int)sy.Value), fillColor, boundary, (FillMethod)fill.SelectedIndex);
                canvas.Present(s); info.Text = string.Format("{0}\n{1} píxeles recoloreados\n{2} iteraciones / segmentos", fill.Text, result.Pixels, result.Iterations);
            }
        }
        private void Compare()
        {
            comparison.Rows.Clear();
            if (category.SelectedIndex == 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    var method = (CircleMethod)i; RasterResult result = null;
                    var time = Timing.Measure(() => result = Raster.Circle(new Pixel((int)cx.Value, (int)cy.Value), (int)radius.Value, method));
                    comparison.Rows.Add(circle.Items[i], result.Pixels.Count, result.Iterations, time.MeanMs.ToString("F5"), time.MinMs.ToString("F5"), time.MaxMs.ToString("F5"));
                }
            }
            else
            {
                var baseline = Baseline().Buffer;
                for (int i = 0; i < 3; i++)
                {
                    var copies = new PixelBuffer[11]; for (int j = 0; j < 11; j++) copies[j] = baseline.Clone();
                    int next = 0; var method = (FillMethod)i; FillResult result = null; Pixel seed = new Pixel((int)sx.Value, (int)sy.Value);
                    var time = Timing.Measure(() => result = Fills.Region(copies[next++], seed, fillColor, boundary, method));
                    comparison.Rows.Add(fill.Items[i], result.Pixels, result.Iterations, time.MeanMs.ToString("F5"), time.MinMs.ToString("F5"), time.MaxMs.ToString("F5"));
                }
            }
            Execute();
            info.Text += "\nComparación completada. Scanline cuenta segmentos; Flood/Boundary cuentan píxeles extraídos de la pila.";
        }
    }
}
