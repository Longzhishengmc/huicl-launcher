using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MCLauncher
{
    // 液态玻璃风格的按钮：圆角、半透明、白色描边，悬停/按下会渐变，重点按钮有呼吸光
    internal sealed class GlassButton : Control
    {
        public bool Accent = false;
        public bool Selected = false;
        public bool Pulse = false;
        public float RadiusScale = 1f;

        private bool hover;
        private bool pressed;
        private float hoverAnim;
        private float pressAnim;

        private static Timer animTimer;
        private static readonly List<GlassButton> animList = new List<GlassButton>();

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
            if (Pulse)
            {
                Invalidate();
                return true;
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
            float hv = hoverAnim;

            using (GraphicsPath path = Rounded(r, radius))
            {
                Color top, bottom;
                if (Accent)
                {
                    top = Color.FromArgb(Enabled ? (int)(200 + 30 * hv) : 110, 120, 240, 180);
                    bottom = Color.FromArgb(Enabled ? (int)(155 + 35 * hv) : 80, 40, 175, 115);
                }
                else
                {
                    int a1 = !Enabled ? 26 : (Selected ? 100 : (int)(64 + 28 * hv));
                    int a2 = !Enabled ? 14 : (Selected ? 66 : (int)(32 + 26 * hv));
                    top = Color.FromArgb(a1, 255, 255, 255);
                    bottom = Color.FromArgb(a2, 255, 255, 255);
                }

                using (LinearGradientBrush b = new LinearGradientBrush(r, top, bottom, 90f))
                    g.FillPath(b, path);

                // 顶部高光
                float hh = Math.Max(1f, r.Height * 0.5f);
                using (LinearGradientBrush hl = new LinearGradientBrush(
                    new RectangleF(r.X, r.Y, r.Width, hh),
                    Color.FromArgb(Enabled ? 110 : 30, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                {
                    GraphicsState st = g.Save();
                    g.SetClip(path);
                    g.FillRectangle(hl, r.X, r.Y, r.Width, hh);
                    g.Restore(st);
                }

                // 亮边
                int borderA = !Enabled ? 34 : (Selected ? 175 : (int)(104 + 46 * hv));
                using (Pen p = new Pen(Color.FromArgb(borderA, 255, 255, 255), Math.Max(1f, RadiusScale * (Selected ? 1.3f : 1f))))
                    g.DrawPath(p, path);

                // 呼吸光（启动按钮）
                if (Pulse && Enabled)
                {
                    float k = (float)((Math.Sin(Environment.TickCount / 420.0) + 1.0) / 2.0);
                    using (Pen gp = new Pen(Color.FromArgb((int)(30 + 60 * k), 130, 245, 180), Math.Max(1.5f, RadiusScale * 1.6f)))
                        g.DrawPath(gp, path);
                }
            }

            Color textColor;
            if (Accent) textColor = Enabled ? Color.FromArgb(6, 40, 22) : Color.FromArgb(230, 240, 235);
            else textColor = Enabled ? Color.FromArgb(244, 247, 252) : Color.FromArgb(120, 126, 138);

            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (SolidBrush tb = new SolidBrush(textColor))
            {
                g.DrawString(Text, Font, tb, new RectangleF(0f, pressAnim * RadiusScale, Width, Height), sf);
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
