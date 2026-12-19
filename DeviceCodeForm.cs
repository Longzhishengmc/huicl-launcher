using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MCLauncher
{
    internal sealed class DeviceCodeForm : Form
    {
        private static readonly Color BgColor = Color.FromArgb(247, 249, 252);
        private static readonly Color PanelColor = Color.FromArgb(241, 243, 248);
        private static readonly Color TextColor = Color.FromArgb(27, 27, 31);
        private static readonly Color MutedColor = Color.FromArgb(140, 148, 162);
        private static readonly Color AccentColor = Color.FromArgb(74, 222, 128);

        private readonly DeviceCodeInfo dc;
        private readonly float scale;
        private Label lblStatus;
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private CancellationTokenSource cts;
        private Task<AuthResult> poll;

        public AuthResult Result { get; private set; }

        public DeviceCodeForm(DeviceCodeInfo deviceCode)
        {
            dc = deviceCode;
            scale = ComputeScale();

            Text = "微软登录";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(S(520), S(310));
            BackColor = BgColor;
            ForeColor = TextColor;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoScaleMode = AutoScaleMode.None;

            Label tip = new Label
            {
                Text = "在浏览器中打开下面的网址，然后输入显示的代码：",
                AutoSize = false,
                BackColor = BgColor,
                ForeColor = MutedColor,
                Font = new Font("Microsoft YaHei UI", 9.5f)
            };
            tip.SetBounds(S(24), S(20), S(470), S(24));
            Controls.Add(tip);

            LinkLabel link = new LinkLabel
            {
                Text = dc.VerificationUri ?? "https://www.microsoft.com/link",
                AutoSize = false,
                BackColor = BgColor,
                LinkColor = AccentColor,
                ActiveLinkColor = Color.White,
                Font = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold)
            };
            link.SetBounds(S(24), S(48), S(470), S(30));
            link.LinkClicked += delegate
            {
                try { Process.Start(dc.VerificationUri ?? "https://www.microsoft.com/link"); } catch { }
            };
            Controls.Add(link);

            Label code = new Label
            {
                Text = dc.UserCode,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = PanelColor,
                ForeColor = TextColor,
                Font = new Font("Consolas", 28f, FontStyle.Bold)
            };
            code.SetBounds(S(24), S(86), S(470), S(72));
            Controls.Add(code);

            Button copy = new Button
            {
                Text = "复制代码",
                FlatStyle = FlatStyle.Flat,
                BackColor = PanelColor,
                ForeColor = TextColor,
                Font = new Font("Microsoft YaHei UI", 9.5f),
                TabStop = false
            };
            copy.FlatAppearance.BorderColor = Color.FromArgb(42, 46, 58);
            copy.FlatAppearance.BorderSize = 1;
            copy.SetBounds(S(120), S(172), S(130), S(32));
            copy.Click += delegate
            {
                try
                {
                    Clipboard.SetText(dc.UserCode);
                    lblStatus.Text = "已复制代码到剪贴板。";
                }
                catch { }
            };
            Controls.Add(copy);

            Button cancel = new Button
            {
                Text = "取消",
                FlatStyle = FlatStyle.Flat,
                BackColor = PanelColor,
                ForeColor = TextColor,
                Font = new Font("Microsoft YaHei UI", 9.5f),
                TabStop = false
            };
            cancel.FlatAppearance.BorderColor = Color.FromArgb(42, 46, 58);
            cancel.FlatAppearance.BorderSize = 1;
            cancel.SetBounds(S(270), S(172), S(130), S(32));
            cancel.Click += delegate
            {
                try { if (cts != null) cts.Cancel(); } catch { }
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(cancel);

            lblStatus = new Label
            {
                Text = "等待你在网页上完成登录…",
                AutoSize = false,
                BackColor = BgColor,
                ForeColor = MutedColor,
                Font = new Font("Microsoft YaHei UI", 9f)
            };
            lblStatus.SetBounds(S(24), S(216), S(470), S(40));
            Controls.Add(lblStatus);
        }

        private static float ComputeScale()
        {
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    float s = g.DpiX / 96f;
                    return s < 1f ? 1f : s;
                }
            }
            catch { return 1f; }
        }

        private int S(int v)
        {
            return (int)Math.Round(v * scale);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            cts = new CancellationTokenSource();
            poll = Task.Run(() => MsAuth.WaitForLoginAsync(dc, cts.Token));
            timer.Interval = 500;
            timer.Tick += delegate { PollTick(); };
            timer.Start();
        }

        private void PollTick()
        {
            if (poll == null || !poll.IsCompleted) return;
            timer.Stop();

            if (poll.IsFaulted || poll.IsCanceled)
            {
                Exception ex = poll.IsFaulted ? poll.Exception.GetBaseException() : null;
                if (ex != null)
                {
                    lblStatus.Text = ex.Message;
                    MessageBox.Show(this, ex.Message, "登录失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                Result = null;
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }

            Result = poll.Result;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try { if (cts != null) cts.Cancel(); } catch { }
            killTimer();
            base.OnFormClosing(e);
        }

        private void killTimer()
        {
            try { timer.Stop(); timer.Dispose(); } catch { }
        }
    }
}
