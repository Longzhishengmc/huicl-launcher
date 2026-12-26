using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MCLauncher
{
    // 主页右下角的实例选择弹层：圆角卡片 + 圆角高亮列表
    internal sealed class InstancePickerForm : Form
    {
        public int ResultIndex = -3;
        public event EventHandler Done;

        private readonly NiceListBox list;
        private readonly float sc;
        private readonly int headerH, pad;
        private bool armed;

        public InstancePickerForm(string[] items, int selected)
        {
            float s = 1f;
            try { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) s = Math.Max(1f, g.DpiX / 96f); } catch { }
            sc = s;
            int S(int v) { return (int)Math.Round(v * sc); }
            headerH = S(34);
            pad = S(8);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(250, 251, 254);
            Font = new Font("Microsoft YaHei UI", 9.5f);

            list = new NiceListBox
            {
                BackColor = Color.FromArgb(250, 251, 254),
                ForeColor = Theme.OnSurface,
                Font = new Font("Microsoft YaHei UI", 9.5f),
                IntegralHeight = false
            };
            int ih = Math.Max(S(30), (int)(list.Font.Height * 1.45f));
            list.ItemHeight = ih;
            list.Items.AddRange(items);
            if (selected >= 0 && selected < list.Items.Count) list.SelectedIndex = selected;

            int vis = Math.Min(Math.Max(items.Length, 1), 12);
            int listH = Math.Max(ih, vis * ih);
            Width = S(300);
            Height = headerH + listH + pad;
            list.SetBounds(pad, headerH, Width - pad * 2, listH);

            list.MouseClick += delegate(object s2, MouseEventArgs e2)
            {
                int idx = list.IndexFromPoint(e2.Location);
                if (idx >= 0) Pick(idx);
            };
            list.KeyDown += delegate(object s2, KeyEventArgs e2)
            {
                if (e2.KeyCode == Keys.Enter) Pick(list.SelectedIndex);
            };
            Controls.Add(list);

            KeyDown += delegate(object s2, KeyEventArgs e2)
            {
                if (e2.KeyCode == Keys.Escape) Close();
            };
            Shown += delegate { armed = true; list.Focus(); };
        }

        private void Pick(int idx)
        {
            if (idx < 0) return;
            ResultIndex = idx;
            Close();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (armed) Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            if (Done != null) Done(this, EventArgs.Empty);
            base.OnClosed(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            try
            {
                using (GraphicsPath p = FieldBox.Rounded(new RectangleF(0, 0, Width, Height), 14 * sc))
                    Region = new Region(p);
            }
            catch { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pe = new Pen(Color.FromArgb(40, 27, 27, 31), Math.Max(1f, sc)))
            using (GraphicsPath path = FieldBox.Rounded(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 14 * sc))
                g.DrawPath(pe, path);
            using (SolidBrush tb = new SolidBrush(Theme.OnSurface))
            using (Font hf = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold))
                g.DrawString("切换实例", hf, tb, pad + 4, pad - 1);
        }
    }
}
