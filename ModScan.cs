using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MCLauncher
{
    // 在电脑里找 Minecraft 的 mod 文件：看 jar 里有没有 mod 的标记文件
    internal static class ModScanner
    {
        public static bool IsModJar(string path)
        {
            try
            {
                using (FileStream fs = File.OpenRead(path))
                using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Read))
                {
                    foreach (ZipArchiveEntry e in zip.Entries)
                    {
                        string n = e.FullName;
                        if (n.Equals("fabric.mod.json", StringComparison.OrdinalIgnoreCase)
                            || n.Equals("quilt.mod.json", StringComparison.OrdinalIgnoreCase)
                            || n.Equals("META-INF/mods.toml", StringComparison.OrdinalIgnoreCase)
                            || n.Equals("mcmod.info", StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static void Walk(string dir, int depth, List<string> found, HashSet<string> seen)
        {
            if (depth > 6) return;
            try
            {
                foreach (string f in Directory.EnumerateFiles(dir, "*.jar", SearchOption.TopDirectoryOnly))
                {
                    string full = Path.GetFullPath(f);
                    if (!seen.Add(full)) continue;
                    if (IsModJar(full)) found.Add(full);
                }
                foreach (string d in Directory.EnumerateDirectories(dir))
                {
                    string name = Path.GetFileName(d);
                    if (name.Equals("AppData", StringComparison.OrdinalIgnoreCase)) continue;
                    if (name.StartsWith(".", StringComparison.Ordinal)) continue;
                    if (name.Equals("node_modules", StringComparison.OrdinalIgnoreCase)) continue;
                    if (name.Equals("Windows", StringComparison.OrdinalIgnoreCase)) continue;
                    if (name.Equals("ProgramData", StringComparison.OrdinalIgnoreCase)) continue;
                    if (name.Equals("Program Files", StringComparison.OrdinalIgnoreCase)) continue;
                    if (name.Equals("Program Files (x86)", StringComparison.OrdinalIgnoreCase)) continue;
                    if (name.Equals("$Recycle.Bin", StringComparison.OrdinalIgnoreCase)) continue;
                    if (name.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase)) continue;
                    Walk(d, depth + 1, found, seen);
                }
            }
            catch { }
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

        public static List<string> AllDriveRoots()
        {
            var roots = new List<string>();
            try
            {
                foreach (DriveInfo d in DriveInfo.GetDrives())
                {
                    try
                    {
                        if (d.IsReady && d.DriveType == DriveType.Fixed) roots.Add(d.RootDirectory.FullName);
                    }
                    catch { }
                }
            }
            catch { }
            return roots;
        }

        public static List<string> CommonRoots()
        {
            var roots = new List<string>();
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (string name in new[] { "Desktop", "Downloads", "Documents" })
            {
                string p = Path.Combine(profile, name);
                if (Directory.Exists(p)) roots.Add(p);
            }
            if (roots.Count == 0 && Directory.Exists(profile)) roots.Add(profile);
            return roots;
        }
    }

    // 扫描结果对话框：勾选要的 jar → 导入到 mods
    internal sealed class ModScanForm : Form
    {
        private readonly string modsDir;
        private readonly float scale;
        private CheckedListBox clb;
        private Label lblStatus;
        private GlassButton btnScan;
        private GlassButton btnChoose;
        private GlassButton btnAll;
        private GlassButton btnScanAll;
        private GlassButton btnImport;
        private GlassButton btnCancel;
        private readonly List<string> found = new List<string>();
        private bool scanning = false;

        public ModScanForm(string modsDir)
        {
            this.modsDir = modsDir;
            scale = ComputeScale();

            Text = "扫描电脑里的 MOD";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(S(700), S(520));
            BackColor = Color.FromArgb(18, 20, 26);
            ForeColor = Color.FromArgb(232, 235, 242);
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoScaleMode = AutoScaleMode.None;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Label title = new Label
            {
                Text = "扫描电脑里的 MOD",
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(240, 243, 248),
                Font = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold)
            };
            title.SetBounds(S(16), S(12), S(660), S(30));
            Controls.Add(title);

            Label info = new Label
            {
                Text = "在 桌面 / 下载 / 文档 里找 .jar，看里面有没有 mod 的标记（fabric.mod.json、mods.toml 等）。",
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(170, 178, 192),
                Font = new Font("Microsoft YaHei UI", 8.5f)
            };
            info.SetBounds(S(16), S(46), S(668), S(20));
            Controls.Add(info);

            btnScan = MakeButton("开始扫描", 16, 74, 110, 32);
            btnScan.Click += delegate { StartScan(); };
            Controls.Add(btnScan);
            btnChoose = MakeButton("选择文件夹…", 134, 74, 130, 32);
            btnChoose.Click += BtnChoose_Click;
            Controls.Add(btnChoose);
            btnAll = MakeButton("全选 / 全不选", 272, 74, 130, 32);
            btnAll.Click += delegate { ToggleAll(); };
            Controls.Add(btnAll);
            btnScanAll = MakeButton("一键扫描整台电脑", 420, 74, 180, 32);
            btnScanAll.Click += BtnScanAll_Click;
            Controls.Add(btnScanAll);

            clb = new CheckedListBox
            {
                BackColor = Color.FromArgb(232, 237, 245),
                ForeColor = Color.FromArgb(28, 34, 46),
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
                ForeColor = Color.FromArgb(170, 178, 192),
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

        private async void StartScan()
        {
            if (scanning) return;
            scanning = true;
            btnScan.Enabled = false;
            btnChoose.Enabled = false;
            lblStatus.Text = "正在扫描…（桌面 / 下载 / 文档）";
            try
            {
                List<string> res = await Task.Run(() => ModScanner.Scan(ModScanner.CommonRoots()));
                AddResults(res, "扫描完成");
            }
            catch (Exception ex)
            {
                lblStatus.Text = "扫描失败：" + ex.Message;
            }
            finally
            {
                scanning = false;
                btnScan.Enabled = true;
                btnChoose.Enabled = true;
            }
        }

        private async void BtnScanAll_Click(object sender, EventArgs e)
        {
            if (scanning) return;
            scanning = true;
            btnScan.Enabled = false;
            btnChoose.Enabled = false;
            btnScanAll.Enabled = false;
            lblStatus.Text = "正在扫描整台电脑…（可能要一两分钟）";
            try
            {
                List<string> roots = ModScanner.AllDriveRoots();
                List<string> res = await Task.Run(() => ModScanner.Scan(roots));
                if (!IsDisposed) AddResults(res, "整机扫描完成");
            }
            catch (Exception ex)
            {
                if (!IsDisposed) lblStatus.Text = "扫描失败：" + ex.Message;
            }
            finally
            {
                scanning = false;
                btnScan.Enabled = true;
                btnChoose.Enabled = true;
                btnScanAll.Enabled = true;
            }
        }

        private async void BtnChoose_Click(object sender, EventArgs e)
        {
            using (var dlg = new FolderBrowserDialog())
            {
                dlg.Description = "选一个文件夹，在里面找 MOD";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string folder = dlg.SelectedPath;
                if (scanning) return;
                scanning = true;
                btnScan.Enabled = false;
                btnChoose.Enabled = false;
                lblStatus.Text = "正在扫描：" + folder;
                try
                {
                    List<string> res = await Task.Run(() => ModScanner.Scan(new[] { folder }));
                    AddResults(res, "扫描完成（" + folder + "）");
                }
                catch (Exception ex)
                {
                    lblStatus.Text = "扫描失败：" + ex.Message;
                }
                finally
                {
                    scanning = false;
                    btnScan.Enabled = true;
                    btnChoose.Enabled = true;
                }
            }
        }

        private void AddResults(List<string> res, string note)
        {
            int added = 0;
            foreach (string f in res)
            {
                if (found.Contains(f)) continue;
                found.Add(f);
                clb.Items.Add(Path.GetFileName(f) + "    —    " + Path.GetDirectoryName(f));
                clb.SetItemChecked(clb.Items.Count - 1, true);
                added++;
            }
            lblStatus.Text = note + "：新找到 " + added + " 个 MOD，列表里共 " + found.Count + " 个（已勾选）";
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
            int copied = 0, skipped = 0, errors = 0;
            try
            {
                Directory.CreateDirectory(modsDir);
                for (int i = 0; i < clb.Items.Count; i++)
                {
                    if (!clb.GetItemChecked(i)) continue;
                    string src = found[i];
                    string name = Path.GetFileName(src);
                    string dest = Path.Combine(modsDir, name);
                    try
                    {
                        if (File.Exists(dest))
                        {
                            if (new FileInfo(dest).Length == new FileInfo(src).Length)
                            {
                                // 同名同大小：当作已经装过，跳过
                                skipped++;
                                continue;
                            }
                            string stem = Path.GetFileNameWithoutExtension(name);
                            string ext = Path.GetExtension(name);
                            int n = 2;
                            while (File.Exists(Path.Combine(modsDir, stem + " (" + n + ")" + ext))) n++;
                            dest = Path.Combine(modsDir, stem + " (" + n + ")" + ext);
                        }
                        File.Copy(src, dest);
                        copied++;
                    }
                    catch { errors++; }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "导入失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            lblStatus.Text = "已导入 " + copied + " 个，跳过 " + skipped + " 个" + (errors > 0 ? "，失败 " + errors + " 个" : "");
            if (copied > 0)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        }
    }
}
