using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MCLauncher
{
    // Material 3 风格的开关（安卓开关）
    internal sealed class MaterialSwitch : Control
    {
        private bool isChecked;
        private float anim;
        private static Timer timer;
        private static MaterialSwitch animating;

        public event EventHandler CheckedChanged;

        public MaterialSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked == value) return;
                isChecked = value;
                StartAnim();
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        private void StartAnim()
        {
            if (timer == null)
            {
                timer = new Timer { Interval = 16 };
                timer.Tick += delegate
                {
                    MaterialSwitch sw = animating;
                    if (sw == null || sw.IsDisposed) { timer.Stop(); return; }
                    float target = sw.isChecked ? 1f : 0f;
                    sw.anim += (target - sw.anim) * 0.3f;
                    if (Math.Abs(sw.anim - target) < 0.01f) { sw.anim = target; timer.Stop(); animating = null; }
                    sw.Invalidate();
                };
            }
            animating = this;
            if (!timer.Enabled) timer.Start();
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float h = Height;
            float trackH = Math.Min(h, Height) - 2f;
            float trackW = trackH * 1.75f;
            float top = (Height - trackH) / 2f;
            RectangleF track = new RectangleF(0.5f, top, trackW, trackH);

            Color off = Color.FromArgb(210, 213, 222);
            Color on = Theme.Primary;
            if (!Enabled) { off = Color.FromArgb(232, 234, 240); on = Theme.Mix(Theme.Primary, Color.White, 0.55f); }
            Color trackColor = Mix(off, on, anim);

            using (GraphicsPath path = Round(track, trackH / 2f))
            using (SolidBrush b = new SolidBrush(trackColor))
                g.FillPath(b, path);

            float d = trackH - 4f;
            float x = 2f + (trackW - d - 4f) * anim;
            RectangleF knob = new RectangleF(x, top + 2f, d, d);
            using (SolidBrush kb = new SolidBrush(Enabled ? Color.White : Color.FromArgb(245, 246, 250)))
                g.FillEllipse(kb, knob);

            if (anim < 0.05f && Enabled)
            {
                using (Pen p = new Pen(Color.FromArgb(120, 130, 145), 1.2f))
                    g.DrawEllipse(p, knob);
            }

            if (!string.IsNullOrEmpty(Text))
            {
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
                using (SolidBrush tb = new SolidBrush(Enabled ? ForeColor : Color.FromArgb(160, 164, 172)))
                    g.DrawString(Text, Font, tb, new RectangleF(trackW + 8f, 0f, Width - trackW - 8f, Height), sf);
            }
        }

        private static Color Mix(Color a, Color b, float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        private static GraphicsPath Round(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
