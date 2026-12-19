using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MCLauncher
{
    internal sealed class HardwareReport
    {
        public string Os;
        public string Cpu;
        public string Gpu;
        public string Memory;
        public string Disk;
        public string Java;
        public string Verdict;
    }

    // 第一次启动时跑的硬件检测
    internal static class HardwareCheck
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll")]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        public static HardwareReport Check(string gameDir, string javaPath)
        {
            var r = new HardwareReport();

            try
            {
                r.Os = (Environment.Is64BitOperatingSystem ? "64 位 " : "32 位 ") + "Windows " +
                       Environment.OSVersion.Version.Major + "." + Environment.OSVersion.Version.Minor;
            }
            catch { r.Os = "Windows"; }

            double totalGb = 0, availGb = 0;
            try
            {
                var ms = new MEMORYSTATUSEX();
                ms.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                if (GlobalMemoryStatusEx(ref ms))
                {
                    totalGb = ms.ullTotalPhys / 1073741824.0;
                    availGb = ms.ullAvailPhys / 1073741824.0;
                }
            }
            catch { }
            r.Memory = string.Format("内存：{0:0.0} GB（可用 {1:0.0} GB）", totalGb, availGb);

            string cpuName = null;
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                {
                    if (k != null) cpuName = k.GetValue("ProcessorNameString") as string;
                }
            }
            catch { }
            r.Cpu = "CPU：" + (string.IsNullOrEmpty(cpuName) ? "未知型号" : cpuName.Trim()) + "，" + Environment.ProcessorCount + " 线程";

            string gpu = "";
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
                {
                    foreach (ManagementObject mo in s.Get())
                    {
                        string n = Convert.ToString(mo["Name"]);
                        if (!string.IsNullOrEmpty(n)) gpu += (gpu.Length > 0 ? " / " : "") + n;
                    }
                }
            }
            catch { }
            r.Gpu = "显卡：" + (string.IsNullOrEmpty(gpu) ? "未知" : gpu);

            double freeGb = -1, totalDiskGb = -1;
            string root = "?";
            try
            {
                root = Path.GetPathRoot(gameDir);
                var di = new DriveInfo(root);
                freeGb = di.AvailableFreeSpace / 1073741824.0;
                totalDiskGb = di.TotalSize / 1073741824.0;
            }
            catch { }
            r.Disk = freeGb >= 0
                ? string.Format("磁盘：{0} 可用 {1:0.0} GB（共 {2:0.0} GB）", root, freeGb, totalDiskGb)
                : "磁盘：未知";

            string javaText = "Java：未找到（启动时会自动下载）";
            try
            {
                if (!string.IsNullOrEmpty(javaPath) && File.Exists(javaPath))
                {
                    int? mj = Engine.GetJavaMajor(javaPath);
                    javaText = "Java：" + (mj.HasValue ? "Java " + mj.Value + "（" + javaPath + "）" : javaPath);
                }
            }
            catch { }
            r.Java = javaText;

            bool ok64 = Environment.Is64BitOperatingSystem;
            bool okRam4 = totalGb >= 4;
            bool okDisk4 = freeGb >= 4;
            bool okCpu = Environment.ProcessorCount >= 2;

            if (ok64 && totalGb >= 8 && okDisk4 && okCpu)
                r.Verdict = "结论：可以流畅运行 Minecraft Java 版";
            else if (ok64 && okRam4 && okDisk4 && okCpu)
                r.Verdict = "结论：可以运行（内存偏少，建议调低画质）";
            else
                r.Verdict = "结论：可能跑不动 —— 建议 64 位系统、至少 4GB 内存和 4GB 可用磁盘";

            return r;
        }
    }

    internal sealed class HardwareCheckForm : Form
    {
        private readonly float scale;

        public HardwareCheckForm(HardwareReport r)
        {
            scale = ComputeScale();

            Text = "电脑能不能跑 Minecraft？";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(S(640), S(420));
            BackColor = Color.FromArgb(18, 20, 26);
            ForeColor = Color.FromArgb(232, 235, 242);
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoScaleMode = AutoScaleMode.None;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Label title = new Label
            {
                Text = "第一次启动：硬件检测",
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(240, 243, 248),
                Font = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold)
            };
            title.SetBounds(S(18), S(14), S(600), S(30));
            Controls.Add(title);

            Label body = new Label
            {
                Text = "系统：" + r.Os + "\r\n" + r.Cpu + "\r\n" + r.Gpu + "\r\n" + r.Memory + "\r\n" + r.Disk + "\r\n" + r.Java,
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(200, 206, 218),
                Font = new Font("Microsoft YaHei UI", 10f)
            };
            body.SetBounds(S(18), S(58), S(604), S(230));
            Controls.Add(body);

            Label verdict = new Label
            {
                Text = r.Verdict,
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(120, 235, 165),
                Font = new Font("Microsoft YaHei UI", 11.5f, FontStyle.Bold)
            };
            verdict.SetBounds(S(18), S(300), S(604), S(30));
            Controls.Add(verdict);

            Label tip = new Label
            {
                Text = "以后想看的话，可以在设置里重新检测。",
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = Color.FromArgb(150, 158, 172),
                Font = new Font("Microsoft YaHei UI", 8.5f)
            };
            tip.SetBounds(S(18), S(338), S(604), S(20));
            Controls.Add(tip);

            var btn = new GlassButton
            {
                Text = "知道了",
                Font = new Font("Microsoft YaHei UI", 9.5f),
                RadiusScale = scale
            };
            btn.SetBounds(S(250), S(370), S(140), S(34));
            btn.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            Controls.Add(btn);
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
    }
}
