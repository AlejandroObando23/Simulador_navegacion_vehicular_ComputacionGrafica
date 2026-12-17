using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CircuitLab.Core;
using CircuitLab.Rendering;

namespace CircuitLab.UI
{
    public sealed class LineLab : UserControl
    {
        private readonly NumericUpDown x1 = Theme.Number(-8, -100, 100, 65), y1 = Theme.Number(-4, -100, 100, 65), x2 = Theme.Number(14, -100, 100, 65), y2 = Theme.Number(9, -100, 100, 65);
        private readonly ComboBox algorithm = Theme.Combo(new[] { "Método directo", "DDA", "Bresenham" }, 165);
        private readonly RasterCanvas canvas = new RasterCanvas();
        private readonly DataGridView table = Theme.Table("i", "X", "Y"), comparison = Theme.Table("Algoritmo", "Píxeles", "Δ vs. Bres.", "Media (ms)");
        private readonly Label calculation = Theme.Label("", 800, 80), progress = Theme.Label("", 800, 30);
        private readonly Timer timer = new Timer { Interval = 250 };
        private List<LineStep> steps;
        private int index = -1;
        private bool comparing, selecting;
        public LineLab()
        {
            AutoScaleMode = AutoScaleMode.None;
            Dock = DockStyle.Fill;
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 50)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
            var inputs = Theme.Flow(); inputs.Padding = new Padding(8, 1, 8, 1);
            inputs.Controls.Add(algorithm); inputs.Controls.Add(Theme.Label("x₁", 25)); inputs.Controls.Add(x1); inputs.Controls.Add(Theme.Label("y₁", 25)); inputs.Controls.Add(y1); inputs.Controls.Add(Theme.Label("x₂", 25)); inputs.Controls.Add(x2); inputs.Controls.Add(Theme.Label("y₂", 25)); inputs.Controls.Add(y2);
            inputs.Controls.Add(Theme.Label("Coordenadas cartesianas · −100 a 100", 290));
            var buttons = Theme.Flow(); buttons.Padding = new Padding(8, 0, 8, 0);
            buttons.Controls.Add(Theme.Button("Iniciar", () => Seek(0), 80, true)); buttons.Controls.Add(Theme.Button("← Retroceder", () => Seek(Math.Max(-1, index - 1)), 112)); buttons.Controls.Add(Theme.Button("Avanzar →", () => Seek(Math.Min(steps.Count - 1, index + 1)), 104));
            buttons.Controls.Add(Theme.Button("Automático", () => { comparing = false; if (index >= steps.Count - 1) index = -1; timer.Start(); }, 104)); buttons.Controls.Add(Theme.Button("Pausar", () => timer.Stop(), 78)); buttons.Controls.Add(Theme.Button("Reiniciar", () => Seek(-1), 88)); buttons.Controls.Add(Theme.Button("Comparar los tres", Compare, 155));
            var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64)); body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36)); body.Controls.Add(canvas, 0, 0);
            var right = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); right.RowStyles.Add(new RowStyle(SizeType.Absolute, 27)); right.RowStyles.Add(new RowStyle(SizeType.Absolute, 150)); right.Controls.Add(table, 0, 0); right.Controls.Add(Theme.Label("10 ejecuciones · sin dibujo ni textos de traza", 420, 25), 0, 1); right.Controls.Add(comparison, 0, 2); body.Controls.Add(right, 1, 0);
            var footer = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(12, 0, 12, 0) };
            footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 28)); footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); progress.Dock = DockStyle.Fill; calculation.Dock = DockStyle.Fill; footer.Controls.Add(progress, 0, 0); footer.Controls.Add(calculation, 0, 1);
            root.Controls.Add(inputs, 0, 0); root.Controls.Add(buttons, 0, 1); root.Controls.Add(body, 0, 2); root.Controls.Add(footer, 0, 3); Controls.Add(root);
            foreach (var input in new[] { x1, y1, x2, y2 }) input.ValueChanged += (s, e) => Generate();
            algorithm.SelectedIndexChanged += (s, e) => Generate();
            table.SelectionChanged += (s, e) => { if (selecting || table.SelectedRows.Count == 0) return; timer.Stop(); comparing = false; index = table.SelectedRows[0].Index; Render(); };
            timer.Tick += (s, e) => { if (index < steps.Count - 1) { index++; SelectRow(); Render(); } else timer.Stop(); };
            Generate();
        }
        private Pixel A { get { return new Pixel((int)x1.Value, (int)y1.Value); } }
        private Pixel B { get { return new Pixel((int)x2.Value, (int)y2.Value); } }
        private void Generate()
        {
            timer.Stop(); comparing = false; index = -1; steps = Raster.Line(A, B, (LineMethod)algorithm.SelectedIndex);
            selecting = true; table.Rows.Clear(); foreach (var s in steps) table.Rows.Add(s.Index, s.Pixel.X, s.Pixel.Y); table.ClearSelection(); selecting = false; comparison.Rows.Clear(); Render();
        }
        private void Seek(int value) { timer.Stop(); comparing = false; index = value; SelectRow(); Render(); }
        private void SelectRow()
        {
            selecting = true; table.ClearSelection();
            if (index >= 0 && index < table.Rows.Count) { table.Rows[index].Selected = true; table.FirstDisplayedScrollingRowIndex = Math.Max(0, index - 3); }
            selecting = false;
        }
        private void Compare()
        {
            timer.Stop(); comparison.Rows.Clear(); var reference = new HashSet<Pixel>(Raster.Line(A, B, LineMethod.Bresenham, false).Select(s => s.Pixel));
            for (int i = 0; i < 3; i++)
            {
                var method = (LineMethod)i; List<LineStep> result = null;
                var timing = Timing.Measure(() => result = Raster.Line(A, B, method, false));
                var difference = new HashSet<Pixel>(result.Select(s => s.Pixel)); difference.SymmetricExceptWith(reference);
                comparison.Rows.Add(algorithm.Items[i], result.Count, difference.Count, timing.MeanMs.ToString("F6"));
            }
            comparing = true; Render();
        }
        private void Render()
        {
            var s = new Surface(900, 650, Palette.Background);
            int minX = Math.Min(A.X, B.X) - 2, maxX = Math.Max(A.X, B.X) + 2, minY = Math.Min(A.Y, B.Y) - 2, maxY = Math.Max(A.Y, B.Y) + 2;
            int cell = Math.Max(2, Math.Min(30, Math.Min(850 / (maxX - minX + 1), 600 / (maxY - minY + 1))));
            int w = (maxX - minX + 1) * cell, h = (maxY - minY + 1) * cell, left = (900 - w) / 2, top = (650 - h) / 2;
            Func<Pixel, Vec2> location = p => new Vec2(left + (p.X - minX) * cell, top + (maxY - p.Y) * cell);
            for (int x = 0; x <= maxX - minX + 1; x++) s.Line(new Vec2(left + x * cell, top), new Vec2(left + x * cell, top + h), Palette.Grid);
            for (int y = 0; y <= maxY - minY + 1; y++) s.Line(new Vec2(left, top + y * cell), new Vec2(left + w, top + y * cell), Palette.Grid);
            if (minX <= 0 && maxX >= 0) { int x = left + (0 - minX) * cell + cell / 2; s.Line(new Vec2(x, top), new Vec2(x, top + h), unchecked((int)0xFFBACBC3)); }
            if (minY <= 0 && maxY >= 0) { int y = top + maxY * cell + cell / 2; s.Line(new Vec2(left, y), new Vec2(left + w, y), unchecked((int)0xFFBACBC3)); }
            Action<Pixel, int> paint = (p, color) => { var q = location(p); s.Rectangle((int)q.X + 1, (int)q.Y + 1, Math.Max(1, cell - 1), Math.Max(1, cell - 1), color); };
            if (comparing)
            {
                int[] colors = { Palette.Teal, Palette.Orange, Palette.Blue };
                for (int m = 0; m < 3; m++) foreach (var step in Raster.Line(A, B, (LineMethod)m, false))
                {
                    Vec2 q = location(step.Pixel); int offset = m * cell / 3, end = (m + 1) * cell / 3;
                    s.Rectangle((int)q.X + offset, (int)q.Y + 1, Math.Max(1, end - offset), Math.Max(1, cell - 1), colors[m]);
                }
                progress.Text = "Comparación: verde = directo · naranja = DDA · azul = Bresenham. Cada celda se divide en tres franjas.";
                calculation.Text = "Δ vs. Bres. cuenta la diferencia simétrica de conjuntos de píxeles. Los empates de redondeo pueden producir píxeles distintos igualmente válidos. Rango visible: X [" + minX + ", " + maxX + "], Y [" + minY + ", " + maxY + "].";
            }
            else
            {
                paint(A, unchecked((int)0xFFC9E6DC)); paint(B, unchecked((int)0xFFC9E6DC));
                for (int i = 0; i <= index; i++) paint(steps[i].Pixel, i == index ? Palette.Orange : Palette.Teal);
                progress.Text = string.Format("{0} · Píxel {1} de {2} · Inicio {3} → Fin {4} · X aumenta → / Y aumenta ↑", algorithm.Text, index + 1, steps.Count, A, B);
                calculation.Text = index < 0 ? "Pulsa Iniciar o Avanzar. Selecciona una fila para inspeccionar su iteración. La celda naranja indica el píxel actual; las verdes, los anteriores." : "Iteración " + index + ": " + steps[index].Calculation;
            }
            canvas.Present(s);
        }
        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
    }
}
