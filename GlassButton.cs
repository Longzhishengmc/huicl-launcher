using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MCLauncher
{
    // Material 3 风格的按钮：胶囊形状、实心/色块、状态层（悬停/按下渐变）
    internal sealed class GlassButton : Control
    {
        public bool Accent = false;      // 主按钮（实心）
        public bool Selected = false;    // 选中（导航）
        public bool Pulse = false;       // 保留字段（安卓风格不用呼吸光）
        public float RadiusScale = 1f;

        private bool hover;
        private bool pressed;
        private float hoverAnim;
        private float pressAnim;

        private static Timer animTimer;
        private static readonly List<GlassButton> animList = new List<GlassButton>();

        // 配色
        private static readonly Color Primary = Color.FromArgb(11, 87, 208);
        private static readonly Color OnPrimary = Color.White;
        private static readonly Color SurfaceTint = Color.FromArgb(236, 240, 248);
        private static readonly Color SurfaceTintHover = Color.FromArgb(236, 240, 248);
        private static readonly Color SelectedBg = Color.FromArgb(203, 222, 252);
        private static readonly Color OnSelected = Color.FromArgb(11, 87, 208);
        private static readonly Color OnSurface = Color.FromArgb(32, 36, 44);

        public GlassButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        private static void Kick(GlassButton b)
        {
            if (!animList.Contains(b)) animList.Add(b);
            if (animTimer == null)
            {
                animTimer = new Timer { Interval = 16 };
                animTimer.Tick += delegate
                {
                    for (int i = animList.Count - 1; i >= 0; i--)
                    {
                        GlassButton gb = animList[i];
                        if (gb.IsDisposed) { animList.RemoveAt(i); continue; }
                        if (!gb.Step()) animList.RemoveAt(i);
                    }
                    if (animList.Count == 0) animTimer.Stop();
                };
            }
            if (!animTimer.Enabled) animTimer.Start();
        }

        private bool Step()
        {
            bool changed = false;
            float th = hover ? 1f : 0f;
            float tp = pressed ? 1f : 0f;
            if (Math.Abs(hoverAnim - th) > 0.001f)
            {
                hoverAnim += (th - hoverAnim) * 0.28f;
                if (Math.Abs(hoverAnim - th) <= 0.01f) hoverAnim = th;
                changed = true;
            }
            if (Math.Abs(pressAnim - tp) > 0.001f)
            {
                pressAnim += (tp - pressAnim) * 0.4f;
                if (Math.Abs(pressAnim - tp) <= 0.01f) pressAnim = tp;
                changed = true;
            }
            if (changed) Invalidate();
            return changed;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Kick(this); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Kick(this); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Kick(this); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Kick(this); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float radius = r.Height / 2f;   // 胶囊形状

            Color bg, fg;
            if (Accent)
            {
                bg = Enabled ? Primary : Color.FromArgb(190, 205, 228);
                fg = Enabled ? OnPrimary : Color.FromArgb(245, 248, 252);
            }
            else if (Selected)
            {
                bg = SelectedBg;
                fg = OnSelected;
            }
            else
            {
                bg = Enabled ? SurfaceTintHover : Color.FromArgb(238, 241, 247);
                fg = Enabled ? OnSurface : Color.FromArgb(150, 155, 165);
            }

            using (GraphicsPath path = Rounded(r, radius))
            using (SolidBrush b = new SolidBrush(bg))
                g.FillPath(b, path);

            // 状态层（悬停 / 按下 的淡淡遮罩）
            if (Enabled && (hoverAnim > 0.01f || pressAnim > 0.01f))
            {
                int a = (int)(hoverAnim * 18 + pressAnim * 22);
                if (a > 0)
                {
                    using (GraphicsPath path = Rounded(r, radius))
                    using (SolidBrush ov = new SolidBrush(Color.FromArgb(a, Color.Black)))
                        g.FillPath(ov, path);
                }
            }

            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (SolidBrush tb = new SolidBrush(fg))
            {
                float dy = pressAnim * RadiusScale * 0.8f;
                g.DrawString(Text, Font, tb, new RectangleF(0f, dy, Width, Height), sf);
            }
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
