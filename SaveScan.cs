using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MCLauncher
{
    // 在电脑里找 Minecraft 存档：文件夹里有 level.dat 就算
    internal static class SaveScanner
    {
        static readonly HashSet<string> SkipNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "AppData", "Windows", "ProgramData", "Program Files", "Program Files (x86)",
            "$Recycle.Bin", "System Volume Information", "node_modules", "libraries", "assets",
            "runtime", "telemetry", "Crashpad", "webcache", "logs"
        };

        public static List<string> CommonRoots()
        {
            var roots = new List<string>();
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (string name in new[] { "Desktop", "Downloads", "Documents" })
            {
                string p = Path.Combine(profile, name);
                if (Directory.Exists(p)) roots.Add(p);
            }
            string mc = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");
            if (Directory.Exists(mc)) roots.Add(mc);
            return roots;
        }

        public static List<string> AllDriveRoots()
        {
            var roots = new List<string>();
            try
            {
                foreach (DriveInfo d in DriveInfo.GetDrives())
                {
                    try { if (d.IsReady && d.DriveType == DriveType.Fixed) roots.Add(d.RootDirectory.FullName); } catch { }
                }
            }
            catch { }
            return roots;
        }

        public static List<string> Scan(IEnumerable<string> roots)
        {
            var found = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
                Walk(root, 0, found, seen);
            }
            found.Sort(StringComparer.OrdinalIgnoreCase);
            return found;
        }

        static void Walk(string dir, int depth, List<string> found, HashSet<string> seen)
        {
            if (depth > 6) return;
            try
            {
                if (File.Exists(Path.Combine(dir, "level.dat")))
                {
                    string full = Path.GetFullPath(dir);
                    if (seen.Add(full)) found.Add(full);
                    return;
                }
                foreach (string d in Directory.EnumerateDirectories(dir))
                {
                    string name = Path.GetFileName(d);
                    if (SkipNames.Contains(name)) continue;
                    if (name.StartsWith(".", StringComparison.Ordinal)) continue;
                    Walk(d, depth + 1, found, seen);
                }
            }
            catch { }
        }
    }

    // 扫描结果对话框：勾选要导入的存档
    internal sealed class SaveScanForm : Form
    {
        private readonly float scale;
        private CheckedListBox clb;
        private Label lblStatus;
        private GlassButton btnScan;
        private GlassButton btnScanAll;
        private GlassButton btnAll;
        private GlassButton btnImport;
        private GlassButton btnCancel;
        private readonly List<string> found = new List<string>();
        private bool scanning = false;

        public List<string> SelectedSaves = new List<string>();

        public SaveScanForm()
        {
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) { scale = g.DpiX / 96f; }
            }
            catch { scale = 1f; }
            if (scale < 1f) scale = 1f;

            Text = "扫描电脑里的存档";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(S(700), S(520));
            BackColor = Color.FromArgb(247, 249, 252);
            ForeColor = Color.FromArgb(27, 27, 31);
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoScaleMode = AutoScaleMode.None;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Label title = new Label
            {
                Text = "扫描电脑里的存档",
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(17, 24, 39),
                Font = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold)
            };
            title.SetBounds(S(16), S(12), S(660), S(30));
            Controls.Add(title);

            Label info = new Label
            {
                Text = "在 桌面 / 下载 / 文档 / .minecraft 里找有 level.dat 的文件夹（导出过、其他启动器的存档都能找到）。",
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(92, 99, 110),
                Font = new Font("Microsoft YaHei UI", 8.5f)
            };
            info.SetBounds(S(16), S(46), S(668), S(20));
            Controls.Add(info);

            btnScan = MakeButton("开始扫描", 16, 74, 110, 32);
            btnScan.Click += delegate { StartScan(); };
            Controls.Add(btnScan);
            btnScanAll = MakeButton("一键扫描整台电脑", 134, 74, 170, 32);
            btnScanAll.Click += BtnScanAll_Click;
            Controls.Add(btnScanAll);
            btnAll = MakeButton("全选 / 全不选", 312, 74, 130, 32);
            btnAll.Click += delegate { ToggleAll(); };
            Controls.Add(btnAll);

            clb = new CheckedListBox
            {
                BackColor = Color.FromArgb(236, 240, 247),
                ForeColor = Color.FromArgb(27, 27, 31),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Microsoft YaHei UI", 9.5f),
                CheckOnClick = true,
                IntegralHeight = false,
                HorizontalScrollbar = true
            };
            clb.SetBounds(S(16), S(114), S(668), S(320));
            Controls.Add(clb);

            lblStatus = new Label
            {
                Text = "点「开始扫描」",
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(92, 99, 110),
                Font = new Font("Microsoft YaHei UI", 9f)
            };
            lblStatus.SetBounds(S(16), S(442), S(668), S(22));
            Controls.Add(lblStatus);

            btnImport = MakeButton("导入所选", 16, 472, 140, 34);
            btnImport.Accent = true;
            btnImport.Click += BtnImport_Click;
            Controls.Add(btnImport);
            btnCancel = MakeButton("取消", 556, 472, 128, 34);
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnCancel);

            Shown += delegate { StartScan(); };
        }

        private int S(int v) { return (int)Math.Round(v * scale); }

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

        private async void StartScan()
        {
            if (scanning) return;
            scanning = true;
            btnScan.Enabled = false; btnScanAll.Enabled = false;
            lblStatus.Text = "正在扫描…（桌面 / 下载 / 文档 / .minecraft）";
            try
            {
                List<string> res = await Task.Run(() => SaveScanner.Scan(SaveScanner.CommonRoots()));
                AddResults(res, "扫描完成");
            }
            catch (Exception ex) { lblStatus.Text = "扫描失败：" + ex.Message; }
            finally { scanning = false; btnScan.Enabled = true; btnScanAll.Enabled = true; }
        }

        private async void BtnScanAll_Click(object sender, EventArgs e)
        {
            if (scanning) return;
            scanning = true;
            btnScan.Enabled = false; btnScanAll.Enabled = false;
            lblStatus.Text = "正在扫描整台电脑…（可能要一两分钟）";
            try
            {
                List<string> res = await Task.Run(() => SaveScanner.Scan(SaveScanner.AllDriveRoots()));
                if (!IsDisposed) AddResults(res, "整机扫描完成");
            }
            catch (Exception ex) { if (!IsDisposed) lblStatus.Text = "扫描失败：" + ex.Message; }
            finally { scanning = false; btnScan.Enabled = true; btnScanAll.Enabled = true; }
        }

        private void AddResults(List<string> res, string note)
        {
            int added = 0;
            foreach (string f in res)
            {
                if (found.Contains(f)) continue;
                found.Add(f);
                clb.Items.Add(Path.GetFileName(f) + "    —    " + f);
                clb.SetItemChecked(clb.Items.Count - 1, true);
                added++;
            }
            lblStatus.Text = note + "：新找到 " + added + " 个存档，列表里共 " + found.Count + " 个（已勾选）";
        }

        private void ToggleAll()
        {
            bool allOn = true;
            for (int i = 0; i < clb.Items.Count; i++)
                if (!clb.GetItemChecked(i)) { allOn = false; break; }
            for (int i = 0; i < clb.Items.Count; i++)
                clb.SetItemChecked(i, !allOn);
        }

        private void BtnImport_Click(object sender, EventArgs e)
        {
            SelectedSaves = new List<string>();
            for (int i = 0; i < clb.Items.Count; i++)
                if (clb.GetItemChecked(i)) SelectedSaves.Add(found[i]);
            if (SelectedSaves.Count == 0) { lblStatus.Text = "先勾选要导入的存档"; return; }
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
