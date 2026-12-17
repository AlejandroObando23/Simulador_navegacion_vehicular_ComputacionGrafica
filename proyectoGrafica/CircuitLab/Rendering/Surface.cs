using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using CircuitLab.Core;

namespace CircuitLab.Rendering
{
    //cpmentarios
    public sealed class Surface
    {
        public PixelBuffer Buffer { get; private set; }
        public Surface(int width, int height, int background) { Buffer = new PixelBuffer(width, height, background); }
        public Surface(PixelBuffer buffer) { Buffer = buffer; }
        public void Dot(Vec2 p, int radius, int color) { Disk(Raster.Round(p.X), Raster.Round(p.Y), radius, color); }
        public void Disk(int cx, int cy, int radius, int color)
        {
            for (int y = Math.Max(-radius, -cy); y <= Math.Min(radius, Buffer.Height - 1 - cy); y++)
            {
                int span = (int)Math.Sqrt((double)radius * radius - y * y);
                int start = Math.Max(0, cx - span), end = Math.Min(Buffer.Width - 1, cx + span);
                for (int x = start; x <= end; x++) Buffer.Put(x, cy + y, color);
            }
        }
        public void Line(Vec2 a, Vec2 b, int color, int width = 1, LineMethod method = LineMethod.Bresenham)
        {
            var bounds = new RectD(new Vec2(-width, -width), new Vec2(Buffer.Width + width, Buffer.Height + width));
            if (!Clipping.CohenSutherland(ref a, ref b, bounds)) return;
            foreach (var step in Raster.Line(new Pixel(Raster.Round(a.X), Raster.Round(a.Y)), new Pixel(Raster.Round(b.X), Raster.Round(b.Y)), method, false))
                if (width <= 1) Buffer.Put(step.Pixel.X, step.Pixel.Y, color); else Disk(step.Pixel.X, step.Pixel.Y, width / 2, color);
        }
        public void Polyline(IList<Vec2> points, int color, int width = 1, bool closed = false, LineMethod method = LineMethod.Bresenham)
        {
            for (int i = 1; i < points.Count; i++) Line(points[i - 1], points[i], color, width, method);
            if (closed && points.Count > 1) Line(points[points.Count - 1], points[0], color, width, method);
        }
        public void Polygon(IList<Vec2> points, int color) { Fills.Polygon(Buffer, points, color); }
        public void Rectangle(int x, int y, int width, int height, int color)
        {
            for (int row = Math.Max(0, y); row < Math.Min(Buffer.Height, y + height); row++)
                for (int col = Math.Max(0, x); col < Math.Min(Buffer.Width, x + width); col++) Buffer.Put(col, row, color);
        }
        public void Circle(Vec2 c, int radius, int color, CircleMethod method = CircleMethod.Midpoint)
        { foreach (Pixel p in Raster.Circle(new Pixel(Raster.Round(c.X), Raster.Round(c.Y)), radius, method).Pixels) Buffer.Put(p.X, p.Y, color); }
        public void Ellipse(Vec2 c, int rx, int ry, int color, bool filled)
        {
            if (filled && ry > 0)
                for (int y = Math.Max(-ry, -Raster.Round(c.Y)); y <= Math.Min(ry, Buffer.Height - 1 - Raster.Round(c.Y)); y++)
                {
                    int span = (int)(rx * Math.Sqrt(Math.Max(0, 1 - (double)y * y / ((double)ry * ry))));
                    for (int x = Math.Max(0, Raster.Round(c.X) - span); x <= Math.Min(Buffer.Width - 1, Raster.Round(c.X) + span); x++) Buffer.Put(x, Raster.Round(c.Y) + y, color);
                }
            foreach (Pixel p in Raster.Ellipse(new Pixel(Raster.Round(c.X), Raster.Round(c.Y)), rx, ry)) Buffer.Put(p.X, p.Y, color);
        }
        public Bitmap ToBitmap()
        {
            var bmp = new Bitmap(Buffer.Width, Buffer.Height, PixelFormat.Format32bppArgb);
            var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < bmp.Height; y++) Marshal.Copy(Buffer.Data, y * bmp.Width, IntPtr.Add(data.Scan0, y * data.Stride), bmp.Width);
            bmp.UnlockBits(data); return bmp;
        }
    }

    // Graphics only presents the already-rasterized bitmap. No framework primitive
    // drawing, filling, geometric transforms or curve-generation APIs are used.
    public sealed class RasterCanvas : Control
    {
        private Bitmap frame;
        public RasterCanvas()
        {
            DoubleBuffered = true; BackColor = Color.FromArgb(225, 232, 236); Dock = DockStyle.Fill;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.Selectable, true); TabStop = true;
        }
        public void Present(Surface surface)
        {
            Bitmap previous = frame; frame = surface.ToBitmap(); if (previous != null) previous.Dispose(); Invalidate();
        }
        public Rectangle Viewport
        {
            get
            {
                if (frame == null) return ClientRectangle;
                double scale = Math.Min((double)Width / frame.Width, (double)Height / frame.Height);
                int w = (int)(frame.Width * scale), h = (int)(frame.Height * scale);
                return new Rectangle((Width - w) / 2, (Height - h) / 2, w, h);
            }
        }
        public bool ToWorld(Point mouse, out Vec2 point)
        {
            Rectangle r = Viewport; point = new Vec2();
            if (frame == null || r.Width == 0 || r.Height == 0 || !r.Contains(mouse)) return false;
            point = new Vec2((mouse.X - r.X) * (double)frame.Width / r.Width, (mouse.Y - r.Y) * (double)frame.Height / r.Height); return true;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (frame == null) return;
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor; e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            e.Graphics.DrawImage(frame, Viewport);
        }
        public void Export(string file) { if (frame != null) frame.Save(file, ImageFormat.Png); }
        protected override void Dispose(bool disposing) { if (disposing && frame != null) frame.Dispose(); base.Dispose(disposing); }
    }
}
