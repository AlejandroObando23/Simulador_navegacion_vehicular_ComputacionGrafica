using System;
using System.Drawing;
using System.Windows.Forms;

namespace CircuitLab.UI
{
    //comentarios
    public static class Theme
    {
        public static readonly Color Ink = Color.FromArgb(32, 61, 66), Teal = Color.FromArgb(7, 134, 117), Muted = Color.FromArgb(99, 119, 122), Paper = Color.FromArgb(247, 249, 247);
        public static Label Label(string text, int width = 240, int height = 28, bool bold = false)
        { return new Label { Text = text, Width = width, Height = height, ForeColor = Ink, Font = new Font("Segoe UI", bold ? 10 : 9, bold ? FontStyle.Bold : FontStyle.Regular), Margin = new Padding(3, 6, 3, 0), TextAlign = ContentAlignment.MiddleLeft }; }
        public static Button Button(string text, Action action, int width = 110, bool primary = false)
        {
            var b = new Button { Text = text, Width = width, Height = 34, FlatStyle = FlatStyle.Flat, BackColor = primary ? Teal : Color.White, ForeColor = primary ? Color.White : Ink, Cursor = Cursors.Hand, Margin = new Padding(3, 4, 3, 4) };
            b.FlatAppearance.BorderColor = Color.FromArgb(207, 219, 216); b.Click += (s, e) => action(); return b;
        }
        public static NumericUpDown Number(decimal value, decimal min, decimal max, int width = 90)
        { return new NumericUpDown { Minimum = min, Maximum = max, Value = value, Width = width, Height = 28, Margin = new Padding(3, 8, 8, 3), ThousandsSeparator = false }; }
        public static ComboBox Combo(string[] values, int width = 230)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width, Margin = new Padding(3, 4, 3, 4) }; c.Items.AddRange(values); c.SelectedIndex = 0; return c;
        }
        public static FlowLayoutPanel Flow(bool vertical = false)
        { return new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = vertical ? FlowDirection.TopDown : FlowDirection.LeftToRight, WrapContents = !vertical, AutoScroll = true, Padding = new Padding(10), BackColor = Paper }; }
        public static DataGridView Table(params string[] columns)
        {
            var grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false, RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AutoGenerateColumns = false };
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9); grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(211, 237, 230); grid.DefaultCellStyle.SelectionForeColor = Ink;
            grid.ColumnHeadersHeight = 34; grid.RowTemplate.Height = 27;
            foreach (string name in columns) grid.Columns.Add(name, name); return grid;
        }
        public static void Error(Control parent, Exception e) { MessageBox.Show(parent, e.Message, "No se pudo completar la acción", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
