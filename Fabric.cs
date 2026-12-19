using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace MCLauncher
{
    // Fabric 加载器自动安装：只生成版本 JSON（依赖库在启动时自动下载）
    internal static class FabricInstaller
    {
        public static Task<string> InstallAsync(string gameDir, string mcVersion, Action<string> log)
        {
            return InstallAsync(gameDir, mcVersion, null, log);
        }

        public static async Task<string> InstallAsync(string gameDir, string mcVersion, string loaderVer, Action<string> log)
        {
            // 1. 基础版本的 json 得在本地
            string vdir = Path.Combine(gameDir, "versions", mcVersion);
            string baseJson = Path.Combine(vdir, mcVersion + ".json");
            if (!File.Exists(baseJson))
            {
                string manifestText = await Engine.GetTextAsync(Engine.ManifestUrl).ConfigureAwait(false);
                var manifest = Engine.D(Engine.ParseJson(manifestText));
                bool found = false;
                foreach (object it in Engine.A(manifest["versions"]))
                {
                    var d = Engine.D(it);
                    if (Engine.S(d, "id") != mcVersion) continue;
                    Directory.CreateDirectory(vdir);
                    await Engine.DownloadToFileAsync(Engine.S(d, "url"), baseJson, Engine.S(d, "sha1"), -1).ConfigureAwait(false);
                    found = true;
                    break;
                }
                if (!found) throw new Exception("版本列表里没有 " + mcVersion + "，Fabric 不能为它安装。");
            }

            // 2. Fabric 支持的 loader 版本（没指定就挑一个稳定版）
            if (string.IsNullOrEmpty(loaderVer))
            {
                string listText = await Engine.GetTextAsync("https://meta.fabricmc.net/v2/versions/loader/" +
                    Uri.EscapeDataString(mcVersion)).ConfigureAwait(false);
                object[] loaders = Engine.A(Engine.ParseJson(listText));
                foreach (object it in loaders)
                {
                    var d = Engine.D(it);
                    var ld = d != null ? Engine.D(d, "loader") : null;
                    if (ld == null) continue;
                    bool stable = ld.ContainsKey("stable") && ld["stable"] is bool && (bool)ld["stable"];
                    if (stable) { loaderVer = Engine.S(ld, "version"); break; }
                }
                if (string.IsNullOrEmpty(loaderVer))
                {
                    foreach (object it in loaders)
                    {
                        var d = Engine.D(it);
                        var ld = d != null ? Engine.D(d, "loader") : null;
                        if (ld != null) { loaderVer = Engine.S(ld, "version"); break; }
                    }
                }
            }
            if (string.IsNullOrEmpty(loaderVer))
                throw new Exception("Fabric 不支持这个游戏版本：" + mcVersion);

            // 3. 拿 Fabric 的版本档案
            string profText = await Engine.GetTextAsync("https://meta.fabricmc.net/v2/versions/loader/" +
                Uri.EscapeDataString(mcVersion) + "/" + Uri.EscapeDataString(loaderVer) + "/profile/json").ConfigureAwait(false);
            var prof = Engine.D(Engine.ParseJson(profText));
            string id = Engine.S(prof, "id");
            if (string.IsNullOrEmpty(id)) throw new Exception("Fabric 返回的档案没有 id");

            string fdir = Path.Combine(gameDir, "versions", id);
            Directory.CreateDirectory(fdir);
            File.WriteAllText(Path.Combine(fdir, id + ".json"), profText);

            if (log != null) log("Fabric " + loaderVer + " 档案已保存：" + id);
            return id;
        }
    }
}
