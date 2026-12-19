using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

class IconGen
{
    static void Main(string[] args)
    {
        string outPath = args.Length > 0 ? args[0] : "app.ico";
        int[] sizes = new int[] { 256, 48, 32, 16 };
        byte[][] pngs = new byte[sizes.Length][];

        for (int i = 0; i < sizes.Length; i++)
        {
            using (Bitmap bmp = DrawIcon(sizes[i]))
            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                pngs[i] = ms.ToArray();
            }
        }

        using (FileStream fs = new FileStream(outPath, FileMode.Create))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((short)0);
            bw.Write((short)1);
            bw.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                byte w = sizes[i] >= 256 ? (byte)0 : (byte)sizes[i];
                bw.Write(w); bw.Write(w);
                bw.Write((byte)0); bw.Write((byte)0);
                bw.Write((short)1); bw.Write((short)32);
                bw.Write(pngs[i].Length);
                bw.Write(offset);
                offset += pngs[i].Length;
            }
            for (int i = 0; i < sizes.Length; i++) bw.Write(pngs[i]);
        }
        Console.WriteLine("icon written: " + outPath);
    }

    // 苦力怕脸 8x8 像素图案
    static readonly string[] Face = new string[]
    {
        "........",
        ".##..##.",
        ".##..##.",
        "...##...",
        "..####..",
        "..####..",
        "..####..",
        "........"
    };

    static Bitmap DrawIcon(int size)
    {
        float k = size / 256f;
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            // 圆角方形底（iOS 风）
            RectangleF full = new RectangleF(10 * k, 10 * k, 236 * k, 236 * k);
            using (GraphicsPath bg = RoundedRect(full, 60 * k))
            using (LinearGradientBrush grad = new LinearGradientBrush(full,
                Color.FromArgb(120, 210, 255), Color.FromArgb(58, 188, 128), 110f))
                g.FillPath(grad, bg);

            // 毛玻璃层
            RectangleF glassRect = new RectangleF(26 * k, 26 * k, 204 * k, 204 * k);
            using (GraphicsPath glass = RoundedRect(glassRect, 46 * k))
            {
                using (LinearGradientBrush gl = new LinearGradientBrush(glassRect,
                    Color.FromArgb(112, 255, 255, 255), Color.FromArgb(42, 255, 255, 255), 90f))
                    g.FillPath(gl, glass);
                using (Pen p = new Pen(Color.FromArgb(150, 255, 255, 255), Math.Max(1f, 3 * k)))
                    g.DrawPath(p, glass);

                // 高光
                using (SolidBrush hl = new SolidBrush(Color.FromArgb(70, 255, 255, 255)))
                    g.FillEllipse(hl, 40 * k, 32 * k, 108 * k, 46 * k);
            }

            // 苦力怕脸
            float cell = 18f * k;
            float ox = size / 2f - 4 * cell;
            float oy = size / 2f - 4 * cell;
            using (SolidBrush ink = new SolidBrush(Color.FromArgb(18, 52, 36)))
            {
                for (int y = 0; y < 8; y++)
                    for (int x = 0; x < 8; x++)
                        if (Face[y][x] == '#')
                            g.FillRectangle(ink, ox + x * cell, oy + y * cell, cell + 0.6f, cell + 0.6f);
            }
        }
        return bmp;
    }

    static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        GraphicsPath path = new GraphicsPath();
        float d = radius * 2;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
