using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MCLauncher
{
    // 主题色（Material 3 的种子色）——整套界面颜色都由它派生
    internal static class Theme
    {
        public static readonly string[] Names = { "蓝", "紫", "绿", "橙", "玫红", "青" };
        private static readonly Color[] Primaries =
        {
            Color.FromArgb(11, 87, 208),
            Color.FromArgb(103, 80, 164),
            Color.FromArgb(0, 109, 56),
            Color.FromArgb(191, 90, 0),
            Color.FromArgb(176, 46, 91),
            Color.FromArgb(0, 106, 120)
        };

        public static int Index = 0;

        public static Color ColorAt(int i)
        {
            if (i < 0) i = 0;
            if (i >= Primaries.Length) i = Primaries.Length - 1;
            return Primaries[i];
        }

        public static Color Primary { get { return ColorAt(Index); } }
        public static Color OnPrimary { get { return Color.White; } }
        public static Color PrimaryContainer { get { return Mix(Primary, Color.White, 0.78f); } }  // 选中/开关底
        public static Color Surface { get { return Mix(Primary, Color.White, 0.955f); } }
        public static Color Rail { get { return Mix(Primary, Color.White, 0.91f); } }
        public static Color ButtonTint { get { return Mix(Primary, Color.White, 0.90f); } }
        public static Color OnSurface { get { return Color.FromArgb(27, 27, 31); } }

        public static Color Mix(Color a, Color b, float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }
    }

    // 一个小圆色块，点一下切换主题色
    internal sealed class ThemeChip : Control
    {
        public int Index;
        public bool Selected;

        public ThemeChip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color c = Theme.ColorAt(Index);
            float d = Math.Min(Width, Height) - 2f;
            RectangleF circle = new RectangleF((Width - d) / 2f, (Height - d) / 2f, d, d);

            using (SolidBrush b = new SolidBrush(c))
                g.FillEllipse(b, circle);

            if (Selected)
            {
                float inset = d * 0.24f;
                using (Pen p = new Pen(Color.White, Math.Max(2f, d * 0.09f)))
                    g.DrawEllipse(p, circle.X + inset, circle.Y + inset, circle.Width - inset * 2f, circle.Height - inset * 2f);
            }
        }
    }
}
