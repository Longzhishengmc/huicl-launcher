using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace MCLauncher
{
    // Forge 自动安装：下载官方安装器，用 java -jar ... --installClient 跑
    internal static class ForgeInstaller
    {
        private const string MetaUrl = "https://maven.minecraftforge.net/net/minecraftforge/forge/maven-metadata.xml";

        public static async Task<List<string>> GetVersionsAsync(string mcVersion)
        {
            var list = new List<string>();
            string xml = await Engine.GetTextAsync(MetaUrl).ConfigureAwait(false);
            string prefix = mcVersion + "-";
            foreach (Match m in Regex.Matches(xml, "<version>([^<]+)</version>"))
            {
                string v = m.Groups[1].Value;
                if (v.StartsWith(prefix, StringComparison.Ordinal)) list.Add(v);
            }
            return list;
        }

        // 给某个游戏版本装 Forge（取最新的 build）
        public static async Task<string> InstallLatestAsync(string gameDir, string mcVersion, string javaPath, Action<string> log)
        {
            List<string> vers = await GetVersionsAsync(mcVersion).ConfigureAwait(false);
            if (vers.Count == 0) throw new Exception("Forge 没有这个游戏版本的构建：" + mcVersion);
            // 按版本号排序，取最后一个（最新）
            vers.Sort(delegate(string a, string b) { return CompareVersion(a, b); });
            return await InstallExactAsync(gameDir, vers[vers.Count - 1], javaPath, log).ConfigureAwait(false);
        }

        public static async Task<string> InstallExactAsync(string gameDir, string fullVersion, string javaPath, Action<string> log)
        {
            string url = "https://maven.minecraftforge.net/net/minecraftforge/forge/" + fullVersion +
                         "/forge-" + fullVersion + "-installer.jar";
            string jar = Path.Combine(Path.GetTempPath(), "forge-" + fullVersion + "-installer.jar");
            await Engine.DownloadToFileAsync(url, jar, null, -1).ConfigureAwait(false);

            // 安装器要求目录里有个 launcher_profiles.json
            string lp = Path.Combine(gameDir, "launcher_profiles.json");
            if (!File.Exists(lp))
            {
                try { File.WriteAllText(lp, "{\"profiles\":{}}"); } catch { }
            }

            if (log != null) log("Forge 安装器已下载，开始安装（大约需要几分钟）…");

            var psi = new ProcessStartInfo
            {
                FileName = javaPath,
                Arguments = "-jar " + Engine.QuoteArg(jar) + " --installClient " + Engine.QuoteArg(gameDir),
                WorkingDirectory = gameDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            var proc = new Process { StartInfo = psi };
            proc.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null && log != null) log(e.Data); };
            proc.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null && log != null) log(e.Data); };
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            proc.WaitForExit();

            if (proc.ExitCode != 0) throw new Exception("Forge 安装器退出码 " + proc.ExitCode);

            // 找刚写出来的版本文件夹
            string vroot = Path.Combine(gameDir, "versions");
            string found = null;
            DateTime newest = DateTime.MinValue;
            foreach (string d in Directory.GetDirectories(vroot))
            {
                string id = Path.GetFileName(d);
                if (id.IndexOf("forge", StringComparison.OrdinalIgnoreCase) < 0) continue;
                string jf = Path.Combine(d, id + ".json");
                if (!File.Exists(jf)) continue;
                DateTime t = File.GetLastWriteTime(jf);
                if (t > newest) { newest = t; found = id; }
            }
            if (found == null) throw new Exception("Forge 安装器跑完了，但没找到版本文件");
            return found;
        }

        private static int CompareVersion(string a, string b)
        {
            string[] pa = a.Split(new[] { '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
            string[] pb = b.Split(new[] { '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
            int n = Math.Max(pa.Length, pb.Length);
            for (int i = 0; i < n; i++)
            {
                long x = 0, y = 0;
                if (i < pa.Length) long.TryParse(pa[i], out x);
                if (i < pb.Length) long.TryParse(pb[i], out y);
                if (x != y) return x < y ? -1 : 1;
            }
            return string.Compare(a, b, StringComparison.Ordinal);
        }
    }
}
