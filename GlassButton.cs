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
        private static Color Primary { get { return Theme.Primary; } }
        private static Color OnPrimary { get { return Theme.OnPrimary; } }
        private static Color SurfaceTint { get { return Theme.ButtonTint; } }
        private static Color SurfaceTintHover { get { return Theme.ButtonTint; } }
        private static Color SelectedBg { get { return Theme.PrimaryContainer; } }
        private static Color OnSelected { get { return Theme.Primary; } }
        private static Color OnSurface { get { return Theme.OnSurface; } }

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
            bool edge = false;
            if (Accent)
            {
                bg = Enabled ? Color.FromArgb(226, Primary) : Color.FromArgb(150, 190, 210, 230);
                fg = Enabled ? OnPrimary : Color.FromArgb(240, 245, 250);
            }
            else if (Selected)
            {
                bg = Color.FromArgb(172, SelectedBg);
                fg = OnSelected;
            }
            else
            {
                bg = Enabled ? Color.FromArgb(120, 255, 255, 255) : Color.FromArgb(70, 255, 255, 255);
                fg = Enabled ? OnSurface : Color.FromArgb(150, 155, 165);
                edge = true;
            }

            using (GraphicsPath path = Rounded(r, radius))
            {
                using (SolidBrush b = new SolidBrush(bg))
                    g.FillPath(b, path);
                if (edge)
                {
                    using (Pen pe = new Pen(Color.FromArgb(52, 27, 27, 31), Math.Max(1f, RadiusScale)))
                        g.DrawPath(pe, path);
                }
            }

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

    // 首页的大启动按钮（类似 HMCL 的开始界面）：左边「启动游戏 + 版本名」，右边箭头切换实例
    internal sealed class HomeLaunchButton : Control
    {
        public string SubText = "";
        public bool MenuOpen = false;
        private int hoverPart = 0;
        private bool pressed;

        public event EventHandler LaunchClicked;
        public event EventHandler MenuClicked;

        public HomeLaunchButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
            Font = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold);
        }

        private int MenuWidth { get { return Math.Max(30, (int)(Height * 0.66f)); } }
        private int PartAt(int x) { return x >= Width - MenuWidth ? 2 : 1; }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int hp = PartAt(e.X);
            if (hp != hoverPart) { hoverPart = hp; Invalidate(); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { hoverPart = 0; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool was = pressed;
            pressed = false;
            if (was && e.Button == MouseButtons.Left)
            {
                int hp = PartAt(e.X);
                Invalidate();
                EventHandler h = hp == 2 ? MenuClicked : LaunchClicked;
                if (h != null) h(this, EventArgs.Empty);
            }
            base.OnMouseUp(e);
        }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float radius = r.Height * 0.24f;
            Color bg = Enabled ? Color.FromArgb(228, Theme.Primary) : Color.FromArgb(150, 190, 210, 230);
            Color fg = Enabled ? Theme.OnPrimary : Color.FromArgb(240, 245, 250);
            int mw = MenuWidth;

            using (GraphicsPath path = Rounded(r, radius))
            {
                using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, path);

                if (Enabled && hoverPart != 0)
                {
                    Region old = g.Clip;
                    g.SetClip(path, CombineMode.Intersect);
                    int a = (hoverPart == 2 ? 28 : 14) + (pressed ? 14 : 0);
                    using (SolidBrush ov = new SolidBrush(Color.FromArgb(a, Color.Black)))
                    {
                        if (hoverPart == 1) g.FillRectangle(ov, 0, 0, Width - mw, Height);
                        else g.FillRectangle(ov, Width - mw, 0, mw, Height);
                    }
                    g.Clip = old;
                }

                using (Pen p = new Pen(Color.FromArgb(60, Color.White), Math.Max(1f, Height * 0.015f)))
                    g.DrawLine(p, Width - mw, Height * 0.24f, Width - mw, Height * 0.76f);
            }

            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (SolidBrush tb = new SolidBrush(fg))
            {
                g.DrawString("启动游戏", Font, tb, new RectangleF(0f, Height * 0.05f, Width - mw, Height * 0.54f), sf);
                if (!string.IsNullOrEmpty(SubText))
                {
                    using (Font sub = new Font("Microsoft YaHei UI", Math.Max(7.5f, Font.Size * 0.56f), FontStyle.Regular))
                        g.DrawString(SubText, sub, tb, new RectangleF(0f, Height * 0.50f, Width - mw, Height * 0.40f), sf);
                }
            }

            // 右箭头：菜单收起时朝上，展开时朝下
            float cx = Width - mw / 2f;
            float cy = Height / 2f;
            float aw = Math.Max(6f, Height * 0.16f);
            float ah = aw * 0.62f;
            PointF[] tri = MenuOpen
                ? new[] { new PointF(cx - aw / 2, cy - ah / 2), new PointF(cx + aw / 2, cy - ah / 2), new PointF(cx, cy + ah / 2) }
                : new[] { new PointF(cx - aw / 2, cy + ah / 2), new PointF(cx + aw / 2, cy + ah / 2), new PointF(cx, cy - ah / 2) };
            using (SolidBrush ab = new SolidBrush(fg))
                g.FillPolygon(ab, tri);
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

    // 圆角输入框外壳：半透明浅底 + 细描边，里面包无边框的 TextBox / ComboBox / ListBox
    internal sealed class FieldBox : Control
    {
        public int Radius = 12;
        public Color Fill = Color.FromArgb(232, 236, 240, 247);
        public Color Edge = Color.FromArgb(52, 27, 27, 31);

        public FieldBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            float rad = Math.Min(Radius, r.Height / 2f);
            using (GraphicsPath path = Rounded(r, rad))
            {
                using (SolidBrush b = new SolidBrush(Fill)) g.FillPath(b, path);
                using (Pen p = new Pen(Edge, 1f)) g.DrawPath(p, path);
            }
        }

        internal static GraphicsPath Rounded(RectangleF r, float radius)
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

    // 圆角高亮的列表框（OwnerDraw，选中项画成胶囊）
    internal sealed class NiceListBox : ListBox
    {
        public NiceListBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            IntegralHeight = false;
            BorderStyle = BorderStyle.None;
        }

        private void SyncItemHeight()
        {
            int ih = Math.Max(18, (int)(Font.Height * 1.4f));
            if (ItemHeight != ih) ItemHeight = ih;
        }

        protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); SyncItemHeight(); }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); SyncItemHeight(); }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (e.Index < 0)
            {
                using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, e.Bounds);
                return;
            }
            bool sel = (e.State & DrawItemState.Selected) != 0;
            Rectangle r = e.Bounds;
            if (sel && r.Width > 8 && r.Height > 6)
            {
                RectangleF pill = new RectangleF(r.X + 2, r.Y + 1, r.Width - 5, r.Height - 3);
                using (GraphicsPath path = FieldBox.Rounded(pill, pill.Height / 2f))
                using (SolidBrush b = new SolidBrush(Theme.PrimaryContainer))
                    g.FillPath(b, path);
            }
            string text = GetItemText(Items[e.Index]);
            Color fg = sel ? Theme.Primary : Theme.OnSurface;
            int pad = (int)(r.Height * 0.3f);
            Rectangle tr = new Rectangle(r.X + pad, r.Y, r.Width - pad * 2, r.Height);
            TextRenderer.DrawText(g, text, Font, tr, fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}
