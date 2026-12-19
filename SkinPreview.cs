using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace MCLauncher
{
    // 皮肤预览：正面的纸娃娃（头、身体、双臂、双腿，带帽子/外套/袖子/裤腿层）
    internal sealed class SkinPreview : Control
    {
        private Bitmap skin;   // 64×64 的皮肤贴图

        public SkinPreview()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public void SetSkin(byte[] png)
        {
            if (png == null || png.Length == 0)
            {
                if (skin != null) { skin.Dispose(); skin = null; }
                Invalidate();
                return;
            }
            try
            {
                using (MemoryStream ms = new MemoryStream(png))
                using (Image img = Image.FromStream(ms))
                {
                    Bitmap bmp = new Bitmap(64, 64);
                    using (Graphics g = Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = InterpolationMode.NearestNeighbor;
                        g.PixelOffsetMode = PixelOffsetMode.Half;
                        g.DrawImage(img, new Rectangle(0, 0, 64, 64));
                    }
                    if (skin != null) skin.Dispose();
                    skin = bmp;
                }
                Invalidate();
            }
            catch { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // 玻璃底板
            RectangleF box = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            using (GraphicsPath path = Rounded(box, 22f))
            {
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
                    g.FillPath(fill, path);
                using (Pen pen = new Pen(Color.FromArgb(90, 255, 255, 255), 1.5f))
                    g.DrawPath(pen, path);
            }

            if (skin == null)
            {
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(210, 216, 228)))
                    g.DrawString("还没有皮肤\n登录后自动读取", Font, tb, box, sf);
                return;
            }

            // 16×32 的纸娃娃画布，等比放大居中
            int k = Math.Max(2, Math.Min((Width - 24) / 16, (Height - 24) / 32));
            int ox = (Width - 16 * k) / 2;
            int oy = (Height - 32 * k) / 2;

            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            Draw(g, 4, 20, ox + 4 * k, oy + 20 * k, 4, 12);   // 右腿
            Draw(g, 20, 52, ox + 8 * k, oy + 20 * k, 4, 12);  // 左腿
            Draw(g, 4, 36, ox + 4 * k, oy + 20 * k, 4, 12);   // 右裤腿
            Draw(g, 4, 52, ox + 8 * k, oy + 20 * k, 4, 12);   // 左裤腿

            Draw(g, 20, 20, ox + 4 * k, oy + 8 * k, 8, 12);   // 身体
            Draw(g, 20, 36, ox + 4 * k, oy + 8 * k, 8, 12);   // 外套

            Draw(g, 44, 20, ox + 0 * k, oy + 8 * k, 4, 12);   // 右臂
            Draw(g, 44, 36, ox + 0 * k, oy + 8 * k, 4, 12);
            Draw(g, 36, 52, ox + 12 * k, oy + 8 * k, 4, 12);  // 左臂
            Draw(g, 52, 52, ox + 12 * k, oy + 8 * k, 4, 12);

            Draw(g, 8, 8, ox + 4 * k, oy + 0 * k, 8, 8);      // 头
            Draw(g, 40, 8, ox + 4 * k, oy + 0 * k, 8, 8);     // 帽子层
        }

        private void Draw(Graphics g, int sx, int sy, int dx, int dy, int w, int h)
        {
            int k = Math.Max(2, Math.Min((Width - 24) / 16, (Height - 24) / 32));
            g.DrawImage(skin,
                new Rectangle(dx, dy, w * k, h * k),
                new Rectangle(sx, sy, w, h),
                GraphicsUnit.Pixel);
        }

        private static GraphicsPath Rounded(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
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
}
