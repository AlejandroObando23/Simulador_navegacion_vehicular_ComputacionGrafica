using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using CircuitLab.Core;
using CircuitLab.Rendering;
using CircuitLab.UI;

internal static class UiTests
{
    private static int checks;
    private static T Field<T>(object target, string name) { return (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target); }
    private static void Call(object target, string name, params object[] args) { target.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(target, args); }
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Mouse(RasterCanvas canvas, string action, double x, double y, MouseButtons button = MouseButtons.Left, int worldWidth = 1200, int worldHeight = 760)
    {
        var r = canvas.Viewport;
        var e = new MouseEventArgs(button, 1, r.X + (int)(x * r.Width / worldWidth), r.Y + (int)(y * r.Height / worldHeight), 0);
        typeof(Control).GetMethod("OnMouse" + action, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(canvas, new object[] { e });
    }
    [STAThread]
    private static int Main()
    {
        try
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            using (var f = new MainForm())
            {
                f.Show(); Application.DoEvents();
                var tabs = Field<TabControl>(f, "tabs"); var canvas = Field<RasterCanvas>(f, "canvas"); var tool = Field<ComboBox>(f, "tool");
                Call(f, "Replace", new Circuit());
                for (int i = 2; i <= 4; i++)
                {
                    tool.SelectedIndex = i; Mouse(canvas, "Down", 100, 100); Mouse(canvas, "Move", 200, 200); Mouse(canvas, "Up", 200, 200);
                }
                Check(Field<Circuit>(f, "circuit").Shapes.Count == 3, "Mouse primitive tools");
                tool.SelectedIndex = 5; Mouse(canvas, "Down", 300, 100); Mouse(canvas, "Down", 400, 100); Mouse(canvas, "Down", 350, 200); Call(f, "FinishPolygon");
                Check(Field<Circuit>(f, "circuit").Shapes.Count == 4, "Polygon finish"); Call(f, "Undo"); Check(Field<Circuit>(f, "circuit").Shapes.Count == 3, "Undo"); Call(f, "Redo"); Check(Field<Circuit>(f, "circuit").Shapes.Count == 4, "Redo");
                tool.SelectedIndex = 6; Mouse(canvas, "Down", 150, 130); Mouse(canvas, "Move", 350, 350); Mouse(canvas, "Up", 350, 350); Check(Field<Circuit>(f, "circuit").ClipEnabled, "Clip window");
                tool.SelectedIndex = 1; Mouse(canvas, "Down", 200, 300); Mouse(canvas, "Down", 600, 200); Mouse(canvas, "Down", 900, 500);
                Check(Field<Circuit>(f, "circuit").Control.Count == 3, "Add path nodes");
                tool.SelectedIndex = 0; Mouse(canvas, "Down", 200, 300); Mouse(canvas, "Move", 250, 350); Mouse(canvas, "Up", 250, 350); Check(Field<Circuit>(f, "circuit").Control[0].X > 240, "Drag path node");
                var pathType = Field<ComboBox>(f, "pathType");
                for (int i = 0; i < 3; i++) { pathType.SelectedIndex = i; Check(Field<VehicleSimulation>(f, "simulation").Length > 100, "Path type " + i); }
                Call(f, "StartSimulation"); var vehicle = Field<VehicleSimulation>(f, "simulation"); vehicle.Tick(.5); Check(vehicle.Travel > 0, "Start simulation"); vehicle.Running = false; double travel = vehicle.Travel; vehicle.Tick(.5); Check(vehicle.Travel == travel, "Pause simulation"); vehicle.Reset(); Check(vehicle.Travel == 0, "Reset simulation");
                Mouse(canvas, "Down", 250, 350, MouseButtons.Right); Check(Field<Circuit>(f, "circuit").Control.Count == 2, "Delete path node");
                Call(f, "Replace", Circuit.Demo());
                tabs.SelectedIndex = 1; Application.DoEvents(); var lines = (LineLab)tabs.TabPages[1].Controls[0];
                Call(lines, "Seek", 0); Check(Field<int>(lines, "index") == 0, "Line start"); Call(lines, "Seek", 4); Check(Field<int>(lines, "index") == 4, "Line seek"); Call(lines, "Compare"); Check(Field<DataGridView>(lines, "comparison").Rows.Count == 3, "Line comparison");
                tabs.SelectedIndex = 2; Application.DoEvents(); var regions = (RegionLab)tabs.TabPages[2].Controls[0]; Call(regions, "Compare"); Check(Field<DataGridView>(regions, "comparison").Rows.Count == 3, "Circle comparison");
                Field<ComboBox>(regions, "category").SelectedIndex = 1; Call(regions, "Compare"); Check(Field<DataGridView>(regions, "comparison").Rows.Count == 3, "Fill comparison");
                tabs.SelectedIndex = 3; Application.DoEvents(); var curves = (CurveLab)tabs.TabPages[3].Controls[0]; Field<NumericUpDown>(curves, "x").Value = 120; Check(Field<System.Collections.Generic.List<Vec2>>(curves, "control")[0].X == 120, "Modify control coordinate");
                Call(curves, "Compare"); Check(Field<DataGridView>(curves, "comparison").Rows.Count == 2, "Bezier comparison");
                Call(curves, "DeleteSelected"); Check(Field<System.Collections.Generic.List<Vec2>>(curves, "control").Count == 3, "Delete Bezier control point"); Call(curves, "Example"); Call(curves, "Compare");
                tabs.SelectedIndex = 4; Field<NumericUpDown>(f, "yaw").Value = -25; Call(f, "RenderPerspective");
                f.SaveSmokeImages("artifacts/ui-tested"); f.Close();
            }
            Console.WriteLine("PASS UI · " + checks + " comprobaciones de interacción y cinco pestañas renderizadas."); return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
