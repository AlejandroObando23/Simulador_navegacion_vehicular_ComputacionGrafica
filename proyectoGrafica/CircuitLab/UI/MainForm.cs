using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Windows.Forms;
using CircuitLab.Core;
using CircuitLab.Rendering;

namespace CircuitLab.UI
{
    public sealed class MainForm : Form
    {
        private Circuit circuit = Circuit.Demo();
        private readonly VehicleSimulation simulation = new VehicleSimulation();
        private List<Vec2> path;
        private Surface background;
        private readonly RasterCanvas canvas = new RasterCanvas(), perspective = new RasterCanvas();
        private readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(18, 10) };
        private readonly ComboBox tool = Theme.Combo(new[] { "Seleccionar / mover puntos", "Añadir puntos de trayectoria", "Línea", "Circunferencia", "Elipse", "Polígono", "Ventana de recorte" });
        private readonly ComboBox pathType = Theme.Combo(new[] { "Tramos rectos", "Bézier · De Casteljau", "B-Spline cúbica · De Boor" });
        private readonly ComboBox lineMethod = Theme.Combo(new[] { "Líneas · Método directo", "Líneas · DDA", "Líneas · Bresenham" });
        private readonly CheckBox filled = new CheckBox { Text = "Rellenar primitivas", Checked = true, Width = 235, Height = 28 };
        private readonly CheckBox handles = new CheckBox { Text = "Mostrar puntos de control", Checked = true, Width = 235, Height = 28 };
        private readonly CheckBox closed = new CheckBox { Text = "Cerrar con un tramo recto", Width = 235, Height = 28 };
        private readonly CheckBox clipping = new CheckBox { Text = "Aplicar recorte", Width = 235, Height = 28 };
        private readonly CheckBox loop = new CheckBox { Text = "Repetir", Checked = true, AutoSize = true, Margin = new Padding(12, 12, 5, 4) };
        private readonly NumericUpDown speed = Theme.Number(100, 5, 500, 74), roadWidth = Theme.Number(48, 16, 100), vehicleScale = Theme.Number(1, .5m, 2);
        private readonly NumericUpDown yaw = Theme.Number(20, -180, 180), pitch = Theme.Number(50, 15, 85), focal = Theme.Number(950, 400, 1600);
        private readonly Label status = Theme.Label("", 1000, 28), hint = Theme.Label("", 238, 85), metrics = Theme.Label("", 238, 70);
        private readonly Timer timer = new Timer { Interval = 33 };
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private double previousTime;
        private readonly Stack<Circuit> undo = new Stack<Circuit>(), redo = new Stack<Circuit>();
        private readonly List<Vec2> polygon = new List<Vec2>();
        private Vec2 start, pointer;
        private bool dragging, syncing;
        private int selectedPoint = -1, primitiveColor = unchecked((int)0xFF76AC91);
        private Button colorButton, carButton;

        public MainForm()
        {
            AutoScaleMode = AutoScaleMode.None;
            Text = "CircuitLab · Simulador vehicular"; Width = 1440; Height = 940; MinimumSize = new Size(1100, 740);
            StartPosition = FormStartPosition.CenterScreen; Font = new Font("Segoe UI", 9); BackColor = Theme.Paper; ForeColor = Theme.Ink; KeyPreview = true;
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 68)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(28, 58, 61) };
            var title = Theme.Label("CIRCUITLAB", 240, 46, true); title.Font = new Font("Segoe UI", 20, FontStyle.Bold); title.ForeColor = Color.White; title.Location = new Point(18, 8);
            var tagline = Theme.Label("Diseña. Traza. Conduce.    /    Computación gráfica · Unidad II", 650, 38); tagline.ForeColor = Color.FromArgb(174, 212, 201); tagline.Location = new Point(270, 12);
            header.Controls.Add(title); header.Controls.Add(tagline);
            var toolbar = Theme.Flow(); toolbar.Padding = new Padding(10, 2, 10, 2);
            toolbar.Controls.Add(Theme.Button("▶ Iniciar", StartSimulation, 100, true)); toolbar.Controls.Add(Theme.Button("Pausar", () => simulation.Running = false, 85));
            toolbar.Controls.Add(Theme.Button("Reiniciar", () => { simulation.Reset(); Render(); }, 90)); toolbar.Controls.Add(Theme.Label("Velocidad (px/s)", 108, 28)); toolbar.Controls.Add(speed); toolbar.Controls.Add(loop);
            toolbar.Controls.Add(Theme.Button("Deshacer", Undo, 90)); toolbar.Controls.Add(Theme.Button("Rehacer", Redo, 85));
            toolbar.Controls.Add(Theme.Button("Guardar", Save, 80)); toolbar.Controls.Add(Theme.Button("Abrir", Open, 65)); toolbar.Controls.Add(Theme.Button("PNG", Export, 60));
            root.Controls.Add(header, 0, 0); root.Controls.Add(toolbar, 0, 1); root.Controls.Add(tabs, 0, 2); root.Controls.Add(status, 0, 3); status.Dock = DockStyle.Fill; status.Padding = new Padding(14, 0, 0, 0); Controls.Add(root);

            var editor = new TabPage("01   Circuito"); var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 292));
            layout.Controls.Add(canvas, 0, 0); var panel = Theme.Flow(true); layout.Controls.Add(panel, 1, 0); editor.Controls.Add(layout); tabs.TabPages.Add(editor);
            panel.Controls.Add(Theme.Label("HERRAMIENTAS", 238, 24, true)); panel.Controls.Add(tool); panel.Controls.Add(hint);
            var fileRow = new FlowLayoutPanel { Width = 240, Height = 42 }; fileRow.Controls.Add(Theme.Button("Nuevo", () => Replace(new Circuit()), 108)); fileRow.Controls.Add(Theme.Button("Ejemplo", () => Replace(Circuit.Demo()), 108)); panel.Controls.Add(fileRow);
            panel.Controls.Add(Theme.Label("TRAYECTORIA", 238, 24, true)); panel.Controls.Add(pathType); panel.Controls.Add(closed); panel.Controls.Add(handles);
            panel.Controls.Add(Theme.Button("Borrar trayectoria", () => { Snapshot(); circuit.Control.Clear(); Rebuild(); }, 232));
            panel.Controls.Add(Theme.Label("PRIMITIVAS Y RECORTE", 238, 24, true)); panel.Controls.Add(lineMethod); panel.Controls.Add(filled);
            colorButton = Theme.Button("Color de primitivas", ChoosePrimitiveColor, 232); panel.Controls.Add(colorButton); panel.Controls.Add(clipping);
            panel.Controls.Add(Theme.Label("El recorte afecta líneas y polígonos.\nArrastra la ventana con la herramienta.", 238, 40));
            panel.Controls.Add(Theme.Button("Eliminar última primitiva", () => { if (circuit.Shapes.Count > 0) { Snapshot(); circuit.Shapes.RemoveAt(circuit.Shapes.Count - 1); Rebuild(); } }, 232));
            panel.Controls.Add(Theme.Label("VEHÍCULO Y PISTA", 238, 24, true));
            panel.Controls.Add(Theme.Label("Ancho de pista (px)", 238, 22)); panel.Controls.Add(roadWidth);
            panel.Controls.Add(Theme.Label("Escala del vehículo", 238, 22)); vehicleScale.DecimalPlaces = 1; vehicleScale.Increment = .1m; panel.Controls.Add(vehicleScale);
            carButton = Theme.Button("Color del vehículo", ChooseVehicleColor, 232); panel.Controls.Add(carButton); panel.Controls.Add(metrics);

            AddTab("02   Líneas", new LineLab()); AddTab("03   Circunferencias y relleno", new RegionLab()); AddTab("04   Bézier", new CurveLab());
            var threeD = new TabPage("05   Perspectiva"); var pl = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
            pl.RowStyles.Add(new RowStyle(SizeType.Absolute, 85)); pl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var cameraBar = Theme.Flow(); cameraBar.Controls.Add(Theme.Label("Cámara: giro (°)", 105)); cameraBar.Controls.Add(yaw); cameraBar.Controls.Add(Theme.Label("Inclinación (°)", 103)); cameraBar.Controls.Add(pitch); cameraBar.Controls.Add(Theme.Label("Distancia focal", 105)); cameraBar.Controls.Add(focal);
            cameraBar.Controls.Add(Theme.Label("Proyección propia: x′ = f·X/Z, y′ = f·Y/Z. Usa los controles superiores para conducir.", 790, 24));
            pl.Controls.Add(cameraBar, 0, 0); pl.Controls.Add(perspective, 0, 1); threeD.Controls.Add(pl); tabs.TabPages.Add(threeD);

            tool.SelectedIndexChanged += (s, e) => { CancelGesture(); UpdateHint(); Render(); };
            pathType.SelectedIndexChanged += (s, e) => { if (syncing) return; Snapshot(); circuit.PathKind = (PathKind)pathType.SelectedIndex; Rebuild(); };
            closed.CheckedChanged += (s, e) => { if (syncing) return; Snapshot(); circuit.Closed = closed.Checked; Rebuild(); };
            handles.CheckedChanged += (s, e) => Rebuild(false);
            clipping.CheckedChanged += (s, e) => { if (syncing) return; Snapshot(); circuit.ClipEnabled = clipping.Checked; Rebuild(false); };
            roadWidth.ValueChanged += (s, e) => { if (syncing) return; Snapshot(); circuit.RoadWidth = (int)roadWidth.Value; Rebuild(false); };
            vehicleScale.ValueChanged += (s, e) => { if (syncing) return; Snapshot(); circuit.VehicleScale = (double)vehicleScale.Value; Render(); };
            lineMethod.SelectedIndex = 2; lineMethod.SelectedIndexChanged += (s, e) => Rebuild(false);
            speed.ValueChanged += (s, e) => simulation.Speed = (double)speed.Value;
            loop.CheckedChanged += (s, e) => simulation.Loop = loop.Checked;
            yaw.ValueChanged += (s, e) => RenderPerspective(); pitch.ValueChanged += (s, e) => RenderPerspective(); focal.ValueChanged += (s, e) => RenderPerspective();
            canvas.MouseDown += CanvasDown; canvas.MouseMove += CanvasMove; canvas.MouseUp += CanvasUp;
            canvas.MouseDoubleClick += (s, e) => { if (tool.SelectedIndex == 5) FinishPolygon(); };
            KeyDown += KeysDown;
            tabs.SelectedIndexChanged += (s, e) => { if (tabs.SelectedIndex == 4) RenderPerspective(); };
            timer.Tick += Tick; timer.Start(); simulation.Loop = true; Sync(); UpdateHint(); Rebuild();
        }
        private void AddTab(string name, Control content) { var page = new TabPage(name); content.Dock = DockStyle.Fill; page.Controls.Add(content); tabs.TabPages.Add(page); }
        private void Sync()
        {
            syncing = true; pathType.SelectedIndex = (int)circuit.PathKind; closed.Checked = circuit.Closed; clipping.Checked = circuit.ClipEnabled; roadWidth.Value = circuit.RoadWidth; vehicleScale.Value = (decimal)circuit.VehicleScale; syncing = false;
            colorButton.BackColor = Color.FromArgb(primitiveColor); carButton.BackColor = Color.FromArgb(circuit.VehicleColor);
        }
        private static Circuit Copy(Circuit value)
        {
            var serializer = new DataContractJsonSerializer(typeof(Circuit));
            using (var stream = new MemoryStream()) { serializer.WriteObject(stream, value); stream.Position = 0; return (Circuit)serializer.ReadObject(stream); }
        }
        private void Snapshot() { undo.Push(Copy(circuit)); redo.Clear(); simulation.Running = false; }
        private void Undo() { if (undo.Count == 0) return; redo.Push(Copy(circuit)); circuit = undo.Pop(); CancelGesture(); Sync(); Rebuild(); }
        private void Redo() { if (redo.Count == 0) return; undo.Push(Copy(circuit)); circuit = redo.Pop(); CancelGesture(); Sync(); Rebuild(); }
        private void Replace(Circuit value) { Snapshot(); circuit = value; CancelGesture(); Sync(); Rebuild(); }
        private void Rebuild(bool resetPath = true)
        {
            if (resetPath) { path = circuit.BuildPath(); simulation.SetPath(path); }
            if (path == null) path = circuit.BuildPath();
            background = SceneRenderer.Static(circuit, path, handles.Checked, (LineMethod)lineMethod.SelectedIndex);
            metrics.Text = string.Format("{0} primitivas · {1} puntos de control\nLongitud: {2:0.0} px\nLienzo: 1200 × 760 · Y hacia abajo", circuit.Shapes.Count, circuit.Control.Count, simulation.Length); Render();
        }
        private void Render()
        {
            if (background == null) return;
            var s = new Surface(background.Buffer.Clone());
            if (path.Count > 1) SceneRenderer.Vehicle(s, simulation.Position, simulation.Angle, circuit.VehicleScale, circuit.VehicleColor);
            if (selectedPoint >= 0 && selectedPoint < circuit.Control.Count) s.Circle(circuit.Control[selectedPoint], 11, Palette.Orange);
            if (polygon.Count > 0) { s.Polyline(polygon, primitiveColor, 2); s.Line(polygon[polygon.Count - 1], pointer, primitiveColor); foreach (var p in polygon) s.Dot(p, 4, Palette.Orange); }
            if (dragging && tool.SelectedIndex >= 2)
            {
                if (tool.SelectedIndex == 6)
                {
                    var r = new RectD(start, pointer); s.Polyline(new[] { new Vec2(r.Left, r.Top), new Vec2(r.Right, r.Top), new Vec2(r.Right, r.Bottom), new Vec2(r.Left, r.Bottom) }, Palette.Orange, 2, true);
                }
                else SceneRenderer.DrawShape(s, new Shape { Kind = (ShapeKind)(tool.SelectedIndex - 2), Points = new List<Vec2> { start, pointer }, Color = primitiveColor }, null, (LineMethod)lineMethod.SelectedIndex);
            }
            canvas.Present(s);
            status.Text = string.Format("{0}   ·   Recorrido {1:0.0} / {2:0.0} px   ·   Orientación {3:0.0}°   ·   {4}", simulation.Running ? "EN MARCHA" : "EN PAUSA", simulation.Travel, simulation.Length, simulation.Angle * 180 / Math.PI, "Ctrl+Z deshacer · Enter cerrar polígono · Supr eliminar punto · Esc cancelar");
            if (tabs.SelectedIndex == 4) RenderPerspective();
        }
        private void RenderPerspective() { if (path != null) perspective.Present(PerspectiveRenderer.Render(path, circuit, simulation, (double)yaw.Value * Math.PI / 180, (double)pitch.Value * Math.PI / 180, (double)focal.Value)); }
        private void StartSimulation()
        {
            if (simulation.Length <= 0) { status.Text = "Añade al menos dos puntos distintos a la trayectoria para iniciar."; return; }
            if (simulation.Travel >= simulation.Length) simulation.Reset();
            simulation.Running = true; previousTime = clock.Elapsed.TotalSeconds;
        }
        private void Tick(object sender, EventArgs args)
        {
            double now = clock.Elapsed.TotalSeconds, elapsed = now - previousTime; previousTime = now;
            if (!simulation.Running) return;
            simulation.Tick(Math.Min(.25, elapsed)); Render();
        }
        private void UpdateHint()
        {
            string[] descriptions = { "Arrastra un punto de control para moverlo. Clic derecho o Supr para eliminarlo.", "Haz clic para añadir puntos. Cambia el tipo de trayectoria para obtener rectas o curvas. Máximo: 32 puntos.", "Arrastra desde el punto inicial hasta el final de la línea.", "Arrastra desde el centro hasta el radio deseado.", "Arrastra entre las esquinas del rectángulo que contiene la elipse.", "Haz clic para añadir vértices. Enter o doble clic para cerrar. Esc cancela. Máximo: 100 vértices.", "Arrastra un rectángulo. Se aplicará Cohen–Sutherland a líneas y Sutherland–Hodgman a polígonos." };
            hint.Text = descriptions[tool.SelectedIndex];
        }
        private int Hit(Vec2 p)
        { for (int i = circuit.Control.Count - 1; i >= 0; i--) if (Vec2.Distance(p, circuit.Control[i]) <= 14) return i; return -1; }
        private void CanvasDown(object sender, MouseEventArgs e)
        {
            Vec2 p; if (!canvas.ToWorld(e.Location, out p)) return; canvas.Focus(); pointer = p;
            if (e.Button == MouseButtons.Right)
            {
                if (tool.SelectedIndex < 2) { selectedPoint = Hit(p); DeletePoint(); } else { CancelGesture(); Render(); } return;
            }
            if (e.Button != MouseButtons.Left) return;
            if (tool.SelectedIndex == 0)
            {
                selectedPoint = Hit(p); if (selectedPoint >= 0) { Snapshot(); dragging = true; canvas.Capture = true; } Render();
            }
            else if (tool.SelectedIndex == 1)
            {
                if (circuit.Control.Count >= 32) { status.Text = "Limite de 32 puntos de control alcanzado."; return; }
                Snapshot(); circuit.Control.Add(p); selectedPoint = circuit.Control.Count - 1; Rebuild();
            }
            else if (tool.SelectedIndex == 5)
            { if (polygon.Count < 100 && (polygon.Count == 0 || Vec2.Distance(polygon[polygon.Count - 1], p) > 2)) polygon.Add(p); Render(); }
            else { start = p; dragging = true; canvas.Capture = true; }
        }
        private void CanvasMove(object sender, MouseEventArgs e)
        {
            Vec2 p; if (!canvas.ToWorld(e.Location, out p)) return; pointer = p;
            if (dragging && tool.SelectedIndex == 0 && selectedPoint >= 0) { circuit.Control[selectedPoint] = p; Rebuild(); }
            else if (dragging || polygon.Count > 0) Render();
        }
        private void CanvasUp(object sender, MouseEventArgs e)
        {
            if (!dragging || e.Button != MouseButtons.Left) return; dragging = false; canvas.Capture = false;
            if (tool.SelectedIndex == 0) return;
            if (Vec2.Distance(start, pointer) < 2) { Render(); return; }
            if (tool.SelectedIndex == 6)
            { Snapshot(); circuit.Clip = new RectD(start, pointer); circuit.ClipEnabled = true; Sync(); }
            else
            {
                if (circuit.Shapes.Count >= 500) { status.Text = "Límite de 500 primitivas alcanzado."; return; }
                Snapshot(); circuit.Shapes.Add(new Shape { Kind = (ShapeKind)(tool.SelectedIndex - 2), Points = new List<Vec2> { start, pointer }, Filled = filled.Checked, Color = primitiveColor });
            }
            Rebuild(false);
        }
        private void FinishPolygon()
        {
            if (polygon.Count < 3) { status.Text = "El polígono necesita al menos tres vértices."; return; }
            if (circuit.Shapes.Count >= 500) return;
            Snapshot(); circuit.Shapes.Add(new Shape { Kind = ShapeKind.Polygon, Points = new List<Vec2>(polygon), Filled = filled.Checked, Color = primitiveColor }); polygon.Clear(); Rebuild(false);
        }
        private void DeletePoint() { if (selectedPoint >= 0 && selectedPoint < circuit.Control.Count) { Snapshot(); circuit.Control.RemoveAt(selectedPoint); selectedPoint = -1; Rebuild(); } }
        private void CancelGesture() { dragging = false; selectedPoint = -1; polygon.Clear(); canvas.Capture = false; }
        private void KeysDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.S) { Save(); e.SuppressKeyPress = true; }
            else if (e.Control && e.KeyCode == Keys.O) { Open(); e.SuppressKeyPress = true; }
            else if (tabs.SelectedIndex == 0 && e.Control && e.KeyCode == Keys.Z) { if (e.Shift) Redo(); else Undo(); e.SuppressKeyPress = true; }
            else if (canvas.Focused && e.KeyCode == Keys.Delete) { DeletePoint(); e.SuppressKeyPress = true; }
            else if (canvas.Focused && e.KeyCode == Keys.Enter && tool.SelectedIndex == 5) { FinishPolygon(); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Escape) { CancelGesture(); Render(); }
        }
        private void ChoosePrimitiveColor()
        { using (var dialog = new ColorDialog { Color = Color.FromArgb(primitiveColor) }) if (dialog.ShowDialog(this) == DialogResult.OK) { primitiveColor = dialog.Color.ToArgb(); Sync(); } }
        private void ChooseVehicleColor()
        { using (var dialog = new ColorDialog { Color = Color.FromArgb(circuit.VehicleColor) }) if (dialog.ShowDialog(this) == DialogResult.OK) { Snapshot(); circuit.VehicleColor = dialog.Color.ToArgb(); Sync(); Render(); } }
        private void Save()
        {
            using (var dialog = new SaveFileDialog { Filter = "Circuito JSON|*.json", FileName = "mi-circuito.json" })
                if (dialog.ShowDialog(this) == DialogResult.OK) try { circuit.Save(dialog.FileName); status.Text = "Circuito guardado: " + dialog.FileName; } catch (Exception ex) { Theme.Error(this, ex); }
        }
        private void Open()
        {
            using (var dialog = new OpenFileDialog { Filter = "Circuito JSON|*.json" })
                if (dialog.ShowDialog(this) == DialogResult.OK) try { Replace(Circuit.Load(dialog.FileName)); } catch (Exception ex) { Theme.Error(this, ex); }
        }
        private void Export()
        {
            using (var dialog = new SaveFileDialog { Filter = "Imagen PNG|*.png", FileName = "circuito.png" })
                if (dialog.ShowDialog(this) == DialogResult.OK) try { if (tabs.SelectedIndex == 4) perspective.Export(dialog.FileName); else canvas.Export(dialog.FileName); } catch (Exception ex) { Theme.Error(this, ex); }
        }
        public void SaveSmokeImages(string folder)
        {
            Directory.CreateDirectory(folder);
            using (var report = new StreamWriter(Path.Combine(folder, "layout.txt"))) DumpLayout(this, report, 0);
            for (int i = 0; i < tabs.TabPages.Count; i++)
            {
                tabs.SelectedIndex = i; Application.DoEvents();
                Refresh(); Application.DoEvents();
                using (var bitmap = new Bitmap(ClientSize.Width, ClientSize.Height))
                {
                    using (var graphics = Graphics.FromImage(bitmap)) graphics.CopyFromScreen(PointToScreen(Point.Empty), Point.Empty, ClientSize);
                    bitmap.Save(Path.Combine(folder, "tab-" + i + ".png"));
                }
            }
            canvas.Export(Path.Combine(folder, "circuit.png")); perspective.Export(Path.Combine(folder, "perspective.png"));
        }
        private static void DumpLayout(Control c, TextWriter writer, int depth)
        {
            writer.WriteLine(new string(' ', depth) + c.GetType().Name + " " + c.Text.Replace("\n", " ") + " " + c.Bounds + " visible=" + c.Visible);
            foreach (Control child in c.Controls) DumpLayout(child, writer, depth + 1);
        }
        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
    }
}
