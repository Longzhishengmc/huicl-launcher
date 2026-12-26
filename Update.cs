using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MCLauncher
{
    internal sealed class UpdateInfo
    {
        public bool HasUpdate;
        public string LatestTag = "";
        public string Notes = "";
        public string DownloadUrl = "";
        public string AssetName = "";
        public string Message = "";
    }

    // 更新渠道：GitHub 仓库 Longzhishengmc/huicl-launcher
    internal static class Updater
    {
        public const string Repo = "Longzhishengmc/huicl-launcher";
        public const string RepoUrl = "https://github.com/Longzhishengmc/huicl-launcher";
        public const string CurrentVersion = "1.4.0";
        public const string ReleasesApi = "https://api.github.com/repos/Longzhishengmc/huicl-launcher/releases/latest";
        public const string CommitsApi = "https://api.github.com/repos/Longzhishengmc/huicl-launcher/commits/main";
        public const string ReleasesAtom = "https://github.com/Longzhishengmc/huicl-launcher/releases.atom";
        public const string CommitsAtom = "https://github.com/Longzhishengmc/huicl-launcher/commits/main.atom";
        public const string AssetName = "HUICL-Launcher.exe";

        public static async Task<UpdateInfo> CheckAsync()
        {
            var info = new UpdateInfo();

            // 1. 有正式发布：看最新 release
            try
            {
                string json = await Net.GetStringAsync(ReleasesApi).ConfigureAwait(false);
                var d = Engine.D(Engine.ParseJson(json));
                if (d != null && d.ContainsKey("tag_name"))
                {
                    info.LatestTag = Engine.S(d, "tag_name") ?? "";
                    info.Notes = Engine.S(d, "body") ?? "";
                    foreach (object a in Engine.A(d["assets"]))
                    {
                        var ad = Engine.D(a);
                        if (ad == null) continue;
                        string name = Engine.S(ad, "name") ?? "";
                        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                        {
                            info.DownloadUrl = Engine.S(ad, "browser_download_url") ?? "";
                            info.AssetName = name;
                            break;
                        }
                    }
                    info.HasUpdate = CompareVersions(info.LatestTag, CurrentVersion) > 0;
                    info.Message = info.HasUpdate
                        ? "发现新版本 " + info.LatestTag + "（当前 v" + CurrentVersion + "）"
                        : "已是最新版 v" + CurrentVersion + "（仓库最新 " + info.LatestTag + "）";
                    return info;
                }
            }
            catch { }

            // 2. API 用不了（比如被限流）时，用 atom feed 看发布
            try
            {
                string xml = await Net.GetStringAsync(ReleasesAtom).ConfigureAwait(false);
                string entry = FirstEntry(xml);
                if (entry.Length > 0)
                {
                    string tag = TagFromLink(entry);
                    if (tag.Length == 0) tag = Tag(entry, "title");
                    info.LatestTag = tag;
                    string content = Tag(entry, "content");
                    content = content.Replace("<br>", "\n").Replace("<br/>", "\n").Replace("<br />", "\n")
                                     .Replace("</p>", "\n").Replace("</li>", "\n");
                    content = System.Text.RegularExpressions.Regex.Replace(content, "<[^>]+>", "").Trim();
                    info.Notes = content;
                    info.AssetName = AssetName;
                    info.DownloadUrl = "https://github.com/" + Repo + "/releases/download/" +
                                       Uri.EscapeDataString(tag) + "/" + AssetName;
                    info.HasUpdate = CompareVersions(tag, CurrentVersion) > 0;
                    info.Message = info.HasUpdate
                        ? "发现新版本 " + tag + "（当前 v" + CurrentVersion + "）"
                        : "已是最新版 v" + CurrentVersion + "（仓库最新 " + tag + "）";
                    return info;
                }
            }
            catch { }

            // 3. 还没发布版本：退回看最新提交
            try
            {
                string xml = await Net.GetStringAsync(CommitsAtom).ConfigureAwait(false);
                string entry = FirstEntry(xml);
                if (entry.Length > 0)
                {
                    string title = Tag(entry, "title");
                    string updated = Tag(entry, "updated");
                    info.Notes = title;
                    info.Message = "仓库还没有发布版本；最新提交：" + title +
                                   (updated.Length > 0 ? "（" + updated + "）" : "");
                    return info;
                }
            }
            catch (Exception ex)
            {
                info.Message = "检查更新失败：" + ex.Message;
                return info;
            }
            return info;
        }

        private static string FirstEntry(string xml)
        {
            if (string.IsNullOrEmpty(xml)) return "";
            int i = xml.IndexOf("<entry>", StringComparison.Ordinal);
            if (i < 0) return "";
            int j = xml.IndexOf("</entry>", i, StringComparison.Ordinal);
            if (j < 0) return "";
            return xml.Substring(i, j - i + 8);
        }

        private static string TagFromLink(string entry)
        {
            int i = entry.IndexOf("/releases/tag/", StringComparison.Ordinal);
            if (i < 0) return "";
            int start = i + "/releases/tag/".Length;
            int end = entry.IndexOf('"', start);
            if (end < 0) end = entry.IndexOf('<', start);
            if (end < 0) end = entry.Length;
            string tag = entry.Substring(start, end - start).Trim();
            try { tag = Uri.UnescapeDataString(tag); } catch { }
            return tag;
        }

        private static string Tag(string xml, string name)
        {
            int i = xml.IndexOf("<" + name, StringComparison.Ordinal);
            if (i < 0) return "";
            int gt = xml.IndexOf('>', i);
            if (gt < 0) return "";
            int end = xml.IndexOf("</" + name + ">", gt, StringComparison.Ordinal);
            if (end < 0) return "";
            string v = xml.Substring(gt + 1, end - gt - 1).Trim();
            return v.Replace("&lt;", "<").Replace("&gt;", ">").Replace("&amp;", "&").Replace("&#39;", "'").Replace("&quot;", "\"");
        }

        public static int CompareVersions(string a, string b)
        {
            a = (a ?? "").Trim().TrimStart('v', 'V');
            b = (b ?? "").Trim().TrimStart('v', 'V');
            string[] pa = a.Split(new[] { '.', '-', '+' }, StringSplitOptions.RemoveEmptyEntries);
            string[] pb = b.Split(new[] { '.', '-', '+' }, StringSplitOptions.RemoveEmptyEntries);
            int n = Math.Max(pa.Length, pb.Length);
            for (int i = 0; i < n; i++)
            {
                int x = 0, y = 0;
                if (i < pa.Length) int.TryParse(pa[i], out x);
                if (i < pb.Length) int.TryParse(pb[i], out y);
                if (x != y) return x < y ? -1 : 1;
            }
            return 0;
        }
    }
}
