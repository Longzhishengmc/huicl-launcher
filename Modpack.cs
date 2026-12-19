using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading.Tasks;

namespace MCLauncher
{
    // Modrinth 整合包（.mrpack）安装：建一个隔离版本 + 装加载器 + 下文件 + 解 overrides
    internal static class ModpackInstaller
    {
        public static async Task<string> InstallAsync(string baseGameDir, string projectId, string javaPath, Action<string> log)
        {
            // 1. 找最新一个带 .mrpack 文件的版本
            string text = await Net.GetStringAsync("https://api.modrinth.com/v2/project/" + projectId + "/version").ConfigureAwait(false);
            object[] vers = Engine.A(Engine.ParseJson(text));
            string fileUrl = null;
            Dictionary<string, object> chosen = null;
            foreach (object vo in vers)
            {
                var v = Engine.D(vo);
                if (v == null) continue;
                foreach (object fo in Engine.A(v["files"]))
                {
                    var f = Engine.D(fo);
                    string fn = Engine.S(f, "filename") ?? "";
                    if (fn.EndsWith(".mrpack", StringComparison.OrdinalIgnoreCase))
                    {
                        chosen = v;
                        fileUrl = Engine.S(f, "url");
                        break;
                    }
                }
                if (chosen != null) break;
            }
            if (chosen == null) throw new Exception("这个整合包没有可用的 .mrpack 文件");

            object[] gvs = Engine.A(chosen["game_versions"]);
            string mcVer = gvs.Length > 0 ? gvs[0] as string : null;

            // 2. 下载并读 index
            string tmp = Path.Combine(Path.GetTempPath(), "mcl-" + Guid.NewGuid().ToString("N") + ".mrpack");
            await Engine.DownloadToFileAsync(fileUrl, tmp, null, -1).ConfigureAwait(false);

            string indexText;
            using (FileStream fs = File.OpenRead(tmp))
            using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                ZipArchiveEntry e = zip.GetEntry("modrinth.index.json");
                if (e == null) throw new Exception("整合包里没有 modrinth.index.json");
                using (StreamReader sr = new StreamReader(e.Open(), Encoding.UTF8)) indexText = sr.ReadToEnd();
            }
            var idx = Engine.D(Engine.ParseJson(indexText));
            if (idx == null) throw new Exception("整合包索引解析失败");

            string packName = Engine.S(idx, "name") ?? projectId;
            string packVer = Engine.S(idx, "versionId") ?? "1";
            var deps = Engine.D(idx, "dependencies");
            string depMc = deps != null ? Engine.S(deps, "minecraft") : null;
            if (!string.IsNullOrEmpty(depMc)) mcVer = depMc;

            string depFabric = deps != null && deps.ContainsKey("fabric-loader") ? Engine.S(deps, "fabric-loader") : null;
            string depForge = deps != null && deps.ContainsKey("forge") ? Engine.S(deps, "forge") : null;
            string depNeo = deps != null && deps.ContainsKey("neoforge") ? Engine.S(deps, "neoforge") : null;

            // 3. 装加载器
            string loaderVersionId;
            if (!string.IsNullOrEmpty(depFabric))
                loaderVersionId = await FabricInstaller.InstallAsync(baseGameDir, mcVer, depFabric, log).ConfigureAwait(false);
            else if (!string.IsNullOrEmpty(depForge))
                loaderVersionId = await ForgeInstaller.InstallExactAsync(baseGameDir, depForge, javaPath, log).ConfigureAwait(false);
            else if (!string.IsNullOrEmpty(depNeo))
                throw new Exception("NeoForge 整合包暂不支持（只支持 Fabric / Forge 整合包）");
            else
                throw new Exception("这个整合包没有指定 Fabric / Forge 加载器");

            // 4. 整合包自己的版本 + 游戏目录
            string packId = "pack-" + Sanitize(packName) + "-" + Sanitize(packVer);
            string vdir = Path.Combine(baseGameDir, "versions", packId);
            Directory.CreateDirectory(vdir);

            var packJson = new Dictionary<string, object>();
            packJson["id"] = packId;
            packJson["inheritsFrom"] = loaderVersionId;
            packJson["type"] = "release";
            File.WriteAllText(Path.Combine(vdir, packId + ".json"), Engine.Js.Serialize(packJson), Encoding.UTF8);

            // 5. 下载索引里的文件
            var jobs = new List<Job>();
            foreach (object fo in Engine.A(idx["files"]))
            {
                var f = Engine.D(fo);
                if (f == null) continue;
                string path = Engine.S(f, "path");
                if (string.IsNullOrEmpty(path)) continue;
                string url = null;
                object[] dls = Engine.A(f["downloads"]);
                if (dls.Length > 0) url = dls[0] as string;
                if (string.IsNullOrEmpty(url)) continue;
                string sha1 = null;
                var hashes = Engine.D(f, "hashes");
                if (hashes != null) sha1 = Engine.S(hashes, "sha1");
                string dest = Path.Combine(vdir, path.Replace('/', '\\'));
                jobs.Add(new Job { Url = url, Path = dest, Sha1 = sha1, Size = Engine.L(f, "fileSize") });
            }
            if (log != null) log("整合包文件：" + jobs.Count + " 个，开始下载…");
            await Engine.RunJobsAsync(jobs, new ProgressInfo(), 16).ConfigureAwait(false);

            // 6. 解压 overrides
            using (FileStream fs = File.OpenRead(tmp))
            using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    if (!e.FullName.StartsWith("overrides/", StringComparison.OrdinalIgnoreCase)) continue;
                    string rel = e.FullName.Substring("overrides/".Length);
                    if (rel.Length == 0 || e.Name.Length == 0) continue;
                    if (rel.Contains("..")) continue;
                    string dest = Path.Combine(vdir, rel.Replace('/', '\\'));
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    e.ExtractToFile(dest, true);
                }
            }

            try { File.Delete(tmp); } catch { }
            if (log != null) log("整合包安装完成：" + packId);
            return packId;
        }

        private static string Sanitize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "pack";
            var sb = new StringBuilder();
            foreach (char c in s)
            {
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.') sb.Append(c);
                else if (char.IsWhiteSpace(c)) sb.Append('-');
            }
            string r = sb.ToString().Trim('-', '.');
            return r.Length == 0 ? "pack" : r;
        }
    }
}
