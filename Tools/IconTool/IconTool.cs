using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.Collections.Generic;
public static class IconTool {
  // Removes the background connected to the image border (colour within tol of the corner colour),
  // crops to content, pads to a square with margin, resizes to size x size.
  public static void Make(string src, string dst, int size, int tol, double marginFrac) {
    using (var bmp0 = new Bitmap(src)) {
      var bmp = new Bitmap(bmp0.Width, bmp0.Height, PixelFormat.Format32bppArgb);
      using (var g = Graphics.FromImage(bmp)) g.DrawImage(bmp0, 0, 0, bmp0.Width, bmp0.Height);
      int w = bmp.Width, h = bmp.Height; var bg = bmp.GetPixel(2, 2);
      var seen = new bool[w, h]; var q = new Queue<Point>();
      for (int x = 0; x < w; x++) { q.Enqueue(new Point(x, 0)); q.Enqueue(new Point(x, h - 1)); }
      for (int y = 0; y < h; y++) { q.Enqueue(new Point(0, y)); q.Enqueue(new Point(w - 1, y)); }
      while (q.Count > 0) { var p = q.Dequeue(); if (p.X < 0 || p.Y < 0 || p.X >= w || p.Y >= h || seen[p.X, p.Y]) continue;
        var c = bmp.GetPixel(p.X, p.Y);
        if (Math.Abs(c.R - bg.R) + Math.Abs(c.G - bg.G) + Math.Abs(c.B - bg.B) > tol) continue;
        seen[p.X, p.Y] = true; bmp.SetPixel(p.X, p.Y, Color.Transparent);
        q.Enqueue(new Point(p.X + 1, p.Y)); q.Enqueue(new Point(p.X - 1, p.Y)); q.Enqueue(new Point(p.X, p.Y + 1)); q.Enqueue(new Point(p.X, p.Y - 1)); }
      int x0 = w, y0 = h, x1 = 0, y1 = 0;
      for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (!seen[x, y]) { x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y); }
      int cw = x1 - x0 + 1, ch = y1 - y0 + 1, side = (int)(Math.Max(cw, ch) * (1 + 2 * marginFrac));
      using (var outB = new Bitmap(size, size, PixelFormat.Format32bppArgb)) using (var g = Graphics.FromImage(outB)) {
        g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.CompositingMode = CompositingMode.SourceOver;
        float s = (float)size / side; float dw = cw * s, dh = ch * s;
        g.DrawImage(bmp, new RectangleF((size - dw) / 2, (size - dh) / 2, dw, dh), new RectangleF(x0, y0, cw, ch), GraphicsUnit.Pixel);
        outB.Save(dst, ImageFormat.Png); }
      bmp.Dispose(); Console.WriteLine("content box " + cw + "x" + ch + " -> " + dst); } }
  // Preview: icon drawn at several sizes on RimWorld-like dark UI grey.
  public static void Preview(string icon, string dst) {
    using (var ic = new Bitmap(icon)) using (var b = new Bitmap(440, 150)) using (var g = Graphics.FromImage(b)) {
      g.Clear(Color.FromArgb(42, 43, 44)); g.InterpolationMode = InterpolationMode.HighQualityBicubic; int x = 10;
      foreach (var s in new[] { 128, 96, 64, 48, 32 }) { g.FillRectangle(new SolidBrush(Color.FromArgb(28, 29, 30)), x - 2, 8, s + 4, s + 4); g.DrawImage(ic, x, 10, s, s); x += s + 14; }
      b.Save(dst, ImageFormat.Png); } }
}
