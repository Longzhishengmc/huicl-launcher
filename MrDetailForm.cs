using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace MCLauncher
{
    // 双击列表里的模组后弹出的详细介绍窗口
    internal sealed class MrDetailForm : Form
    {
        private readonly MrProject p;
        private readonly float scale;
        private Label lblTitle;
        private Label lblMeta;
        private TextBox txtBody;
        private GlassButton btnOpen;
        private GlassButton btnInstall;
        private GlassButton btnClose;

        public MrDetailForm(MrProject project)
        {
            p = project;
            scale = ComputeScale();

            Text = "MOD 详情";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(S(640), S(500));
            BackColor = Color.FromArgb(18, 20, 26);
            ForeColor = Color.FromArgb(232, 235, 242);
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoScaleMode = AutoScaleMode.None;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            string cnName, cnDesc;
            bool hasDict = CnDict.TryGet(p.Slug, out cnName, out cnDesc);

            lblTitle = new Label
            {
                Text = hasDict ? (p.Title + " · " + cnName) : p.Title,
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(240, 243, 248),
                Font = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold)
            };
            lblTitle.AutoEllipsis = true;
            lblTitle.SetBounds(S(20), S(14), S(600), S(34));
            Controls.Add(lblTitle);

            lblMeta = new Label
            {
                Text = TypeName(p.ProjectType) + "  ·  " + FmtCount(p.Downloads) + " 下载  ·  正在读取详细资料…",
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(170, 178, 192),
                Font = new Font("Microsoft YaHei UI", 9f)
            };
            lblMeta.SetBounds(S(20), S(50), S(600), S(20));
            Controls.Add(lblMeta);

            txtBody = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                WordWrap = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(232, 237, 245),
                ForeColor = Color.FromArgb(28, 34, 46),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Microsoft YaHei UI", 9.5f)
            };
            txtBody.SetBounds(S(20), S(78), S(600), S(352));
            txtBody.Text = "正在读取详细资料…";
            Controls.Add(txtBody);

            btnOpen = MakeButton("打开 Modrinth 页面", 20, 444, 190, 36);
            btnOpen.Click += delegate
            {
                try
                {
                    string url = "https://modrinth.com/" + p.ProjectType + "/" + p.Slug;
                    Process.Start(url);
                }
                catch { }
            };
            Controls.Add(btnOpen);

            btnInstall = MakeButton("安装", 222, 444, 130, 36);
            btnInstall.Accent = true;
            btnInstall.Click += delegate
            {
                DialogResult = DialogResult.Yes;
                Close();
            };
            Controls.Add(btnInstall);

            btnClose = MakeButton("关闭", 486, 444, 134, 36);
            btnClose.Click += delegate
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            Controls.Add(btnClose);
        }

        private static string TypeName(string t)
        {
            if (t == "shader") return "光影";
            if (t == "resourcepack") return "资源包";
            return "MOD";
        }

        private static string FmtCount(long n)
        {
            if (n >= 100000000L) return (n / 100000000.0).ToString("0.##") + " 亿";
            if (n >= 10000L) return (n / 10000.0).ToString("0.#") + " 万";
            return n.ToString();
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

        private GlassButton MakeButton(string text, int x, int y, int w, int h)
        {
            var b = new GlassButton
            {
                Text = text,
                Font = new Font("Microsoft YaHei UI", 9.5f),
                RadiusScale = scale
            };
            b.SetBounds(S(x), S(y), S(w), S(h));
            return b;
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);

            string cnName, cnDesc;
            bool hasDict = CnDict.TryGet(p.Slug, out cnName, out cnDesc);

            string intro;
            if (hasDict) intro = cnDesc;
            else
            {
                intro = p.Description;
                try { intro = await Translator.TranslateAsync(p.Description); }
                catch { }
            }

            try
            {
                MrDetail d = await Modrinth.GetDetailAsync(p.Id);
                string meta = TypeName(d.ProjectType) + "  ·  " + FmtCount(d.Downloads) + " 下载";
                if (!string.IsNullOrEmpty(d.CategoriesJoined)) meta += "  ·  " + d.CategoriesJoined;
                if (!string.IsNullOrEmpty(d.Updated) && d.Updated.Length >= 10) meta += "  ·  更新于 " + d.Updated.Substring(0, 10);
                lblMeta.Text = meta;

                string body = CleanBody(d.Body);
                if (body.Length > 2400) body = body.Substring(0, 2400) + "\n…";

                txtBody.Text = intro + "\r\n\r\n正在翻译详细资料…";
                string cnBody = body;
                try { if (body.Length > 0) cnBody = await Translator.TranslateLongAsync(body); }
                catch { cnBody = body; }
                if (string.IsNullOrEmpty(cnBody)) cnBody = body;
                txtBody.Text = intro + "\r\n\r\n" + cnBody;
            }
            catch (Exception ex)
            {
                txtBody.Text = intro + "\r\n\r\n（详细资料读取失败：" + ex.Message + "）";
            }
        }

        private static string CleanBody(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder();
            foreach (string line in s.Replace("\r\n", "\n").Split('\n'))
            {
                string tr = line.TrimStart();
                if (tr.StartsWith("![")) continue;
                if (tr.StartsWith("<")) continue;
                if (tr.StartsWith("[![")) continue;
                sb.AppendLine(line);
            }
            return sb.ToString().Trim();
        }
    }
}
