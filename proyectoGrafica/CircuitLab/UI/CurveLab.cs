using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CircuitLab.Core;
using CircuitLab.Rendering;

namespace CircuitLab.UI
{
    public sealed class CurveLab : UserControl
    {
        private readonly List<Vec2> control = new List<Vec2>();
        private readonly RasterCanvas canvas = new RasterCanvas();
        private readonly ListBox points = new ListBox { Width = 238, Height = 135, IntegralHeight = false };
        private readonly NumericUpDown x = Theme.Number(100, 0, 900), y = Theme.Number(450, 0, 600), samples = Theme.Number(400, 10, 5000);
        private readonly TrackBar parameter = new TrackBar { Minimum = 0, Maximum = 1000, Value = 500, TickFrequency = 100, Width = 238, Height = 42 };
        private readonly CheckBox construction = new CheckBox { Text = "Mostrar interpolaciones", Checked = true, Width = 238, Height = 28 };
        private readonly DataGridView comparison = Theme.Table("Método", "Media ms", "Mín. ms", "Máx. ms", "Complejidad / punto");
        private readonly Label info = Theme.Label("", 238, 98), difference = Theme.Label("Pulsa Comparar para medir los dos métodos.", 950, 38), tLabel = Theme.Label("", 238, 25);
        private List<Vec2> bernstein, casteljau;
        private bool syncing, dragging;
        public CurveLab()
        {
            AutoScaleMode = AutoScaleMode.None;
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 292)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var panel = Theme.Flow(true); panel.Controls.Add(Theme.Label("CURVAS DE BÉZIER", 238, 25, true));
            panel.Controls.Add(Theme.Label("Clic en vacío: añadir punto.\nArrastra un punto para moverlo.\nClic derecho: eliminar punto.", 238, 64)); panel.Controls.Add(points);
            var coordinates = new FlowLayoutPanel { Width = 240, Height = 45 }; coordinates.Controls.Add(x); coordinates.Controls.Add(y); panel.Controls.Add(Theme.Label("Punto seleccionado · X / Y", 238, 22)); panel.Controls.Add(coordinates);
            panel.Controls.Add(Theme.Button("Eliminar seleccionado", DeleteSelected, 232)); panel.Controls.Add(Theme.Button("Ejemplo cúbico", Example, 232)); panel.Controls.Add(Theme.Button("Vaciar puntos", () => { control.Clear(); RefreshPoints(-1); Recompute(); }, 232));
            panel.Controls.Add(Theme.Label("Intervalos de muestreo (M)", 238, 23)); panel.Controls.Add(samples); panel.Controls.Add(construction); panel.Controls.Add(tLabel); panel.Controls.Add(parameter);
            panel.Controls.Add(Theme.Button("Comparar · 10 ejecuciones", Compare, 232, true)); panel.Controls.Add(info);
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1 };
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 36)); body.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); body.RowStyles.Add(new RowStyle(SizeType.Absolute, 145)); body.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            body.Controls.Add(Theme.Label("Verde ancho: Bernstein · Naranja fino: De Casteljau · Azul: construcción en t", 950, 30), 0, 0); body.Controls.Add(canvas, 0, 1); body.Controls.Add(comparison, 0, 2); difference.Dock = DockStyle.Fill; body.Controls.Add(difference, 0, 3);
            root.Controls.Add(panel, 0, 0); root.Controls.Add(body, 1, 0); Controls.Add(root);
            points.SelectedIndexChanged += (s, e) => { SyncCoordinates(); Render(); };
            x.ValueChanged += CoordinatesChanged; y.ValueChanged += CoordinatesChanged;
            samples.ValueChanged += (s, e) => Recompute(); parameter.ValueChanged += (s, e) => Render(); construction.CheckedChanged += (s, e) => Render();
            canvas.MouseDown += Down; canvas.MouseMove += MovePoint; canvas.MouseUp += (s, e) => { dragging = false; canvas.Capture = false; };
            Example();
        }
        private void Example()
        {
            control.Clear(); control.AddRange(new[] { new Vec2(100, 450), new Vec2(250, 80), new Vec2(600, 100), new Vec2(800, 460) }); RefreshPoints(0); Recompute();
        }
        private void RefreshPoints(int selection)
        {
            syncing = true; points.Items.Clear(); for (int i = 0; i < control.Count; i++) points.Items.Add("P" + i + "   " + control[i]); points.SelectedIndex = Math.Min(selection, points.Items.Count - 1); syncing = false; SyncCoordinates();
        }
        private void SyncCoordinates()
        {
            if (syncing) return; syncing = true;
            int i = points.SelectedIndex; x.Enabled = y.Enabled = i >= 0;
            if (i >= 0) { x.Value = (decimal)control[i].X; y.Value = (decimal)control[i].Y; }
            syncing = false;
        }
        private void CoordinatesChanged(object sender, EventArgs e)
        {
            if (syncing || points.SelectedIndex < 0) return; int i = points.SelectedIndex; control[i] = new Vec2((double)x.Value, (double)y.Value); RefreshPoints(i); Recompute();
        }
        private void DeleteSelected()
        { int i = points.SelectedIndex; if (i >= 0) { control.RemoveAt(i); RefreshPoints(Math.Min(i, control.Count - 1)); Recompute(); } }
        private int Hit(Vec2 p) { for (int i = control.Count - 1; i >= 0; i--) if (Vec2.Distance(p, control[i]) < 14) return i; return -1; }
        private void Down(object sender, MouseEventArgs e)
        {
            Vec2 p; if (!canvas.ToWorld(e.Location, out p)) return; int hit = Hit(p);
            if (e.Button == MouseButtons.Right) { if (hit >= 0) { points.SelectedIndex = hit; DeleteSelected(); } return; }
            if (e.Button != MouseButtons.Left) return;
            if (hit < 0)
            {
                if (control.Count >= 32) { info.Text = "Máximo: 32 puntos (grado 31)."; return; }
                control.Add(new Vec2(Raster.Round(p.X), Raster.Round(p.Y))); hit = control.Count - 1; RefreshPoints(hit); Recompute();
            }
            else points.SelectedIndex = hit;
            dragging = true; canvas.Capture = true;
        }
        private void MovePoint(object sender, MouseEventArgs e)
        {
            if (!dragging || points.SelectedIndex < 0) return; Vec2 p; if (!canvas.ToWorld(e.Location, out p)) return;
            int i = points.SelectedIndex; control[i] = new Vec2(Raster.Round(p.X), Raster.Round(p.Y)); RefreshPoints(i); Recompute();
        }
        private void Recompute()
        {
            bernstein = Curves.Sample(control, (int)samples.Value, Curves.Bernstein); casteljau = Curves.Sample(control, (int)samples.Value, Curves.DeCasteljau);
            comparison.Rows.Clear(); difference.Text = "Muestreo inclusivo: M intervalos producen M+1 puntos. Las mediciones excluyen el dibujo y el cálculo de diferencias."; Render();
        }
        private void Compare()
        {
            if (control.Count < 2) { info.Text = "Añade al menos dos puntos de control."; return; }
            int count = (int)samples.Value;
            var tb = Timing.Measure(() => bernstein = Curves.Sample(control, count, Curves.Bernstein));
            var tc = Timing.Measure(() => casteljau = Curves.Sample(control, count, Curves.DeCasteljau));
            comparison.Rows.Clear(); comparison.Rows.Add("Bernstein directo", tb.MeanMs.ToString("F6"), tb.MinMs.ToString("F6"), tb.MaxMs.ToString("F6"), "O(n)"); comparison.Rows.Add("De Casteljau", tc.MeanMs.ToString("F6"), tc.MinMs.ToString("F6"), tc.MaxMs.ToString("F6"), "O(n²)");
            double max = 0, mean = 0; int maxAt = 0;
            for (int i = 0; i < bernstein.Count; i++) { double d = Vec2.Distance(bernstein[i], casteljau[i]); mean += d; if (d > max) { max = d; maxAt = i; } }
            difference.Text = string.Format("Distancia euclídea máxima = {0:E6} px (t={1:0.0000}); media = {2:E6} px.\n10 repeticiones por método + 1 calentamiento. n = {3}; M+1 = {4}.", max, (double)maxAt / count, mean / bernstein.Count, control.Count - 1, bernstein.Count); Render();
        }
        private void Render()
        {
            var s = new Surface(900, 600, Palette.Background);
            for (int gx = 20; gx < 900; gx += 20) for (int gy = 20; gy < 600; gy += 20) s.Buffer.Put(gx, gy, Palette.Grid);
            s.Polyline(control, unchecked((int)0xFFB7C9BF));
            if (bernstein != null) s.Polyline(bernstein, Palette.Teal, 5);
            if (casteljau != null) s.Polyline(casteljau, Palette.Orange);
            double t = parameter.Value / 1000.0; tLabel.Text = "Parámetro t = " + t.ToString("0.000");
            if (construction.Checked && control.Count > 1)
            {
                var levels = Curves.CasteljauLevels(control, t);
                for (int i = 1; i < levels.Count; i++) { s.Polyline(levels[i], Palette.Blue); foreach (var p in levels[i]) s.Dot(p, 3, Palette.Blue); }
                s.Dot(levels[levels.Count - 1][0], 7, Palette.Orange);
            }
            for (int i = 0; i < control.Count; i++) { s.Dot(control[i], 7, Palette.White); s.Circle(control[i], 7, i == points.SelectedIndex ? Palette.Orange : Palette.Teal); s.Dot(control[i], 3, Palette.Teal); }
            info.Text = control.Count == 0 ? "Añade puntos al lienzo para crear una curva." : string.Format("{0} puntos · grado {1}\n{2} muestras\nB({3:0.000}) = {4}", control.Count, control.Count - 1, (int)samples.Value + 1, t, Curves.DeCasteljau(control, t));
            canvas.Present(s);
        }
    }
}
