using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace MCLauncher
{
    internal sealed class MrProject
    {
        public string Id;
        public string Slug;
        public string Title;
        public string Description;
        public string ProjectType;
        public long Downloads;
    }

    internal sealed class MrFile
    {
        public string Url;
        public string FileName;
        public readonly List<string> Required = new List<string>();
    }

    internal sealed class MrDetail
    {
        public string Title;
        public string Description;
        public string Body;
        public string ProjectType;
        public string Updated;
        public string CategoriesJoined;
        public long Downloads;
    }

    // Modrinth 在线列表 / 下载安装
    internal static class Modrinth
    {
        private const string Base = "https://api.modrinth.com/v2";

        public static async Task<List<MrProject>> SearchAsync(string query, string type, string[] cats, string mcVersion, int limit)
        {
            var parts = new List<string>();
            parts.Add("[\"project_type:" + type + "\"]");
            if (cats != null && cats.Length > 0)
            {
                var arr = new List<string>();
                foreach (string c in cats) arr.Add("\"categories:" + c + "\"");
                parts.Add("[" + string.Join(",", arr) + "]");
            }
            if (type == "mod" || type == "modpack") parts.Add("[\"categories:fabric\"]");
            if (!string.IsNullOrEmpty(mcVersion)) parts.Add("[\"versions:" + mcVersion + "\"]");
            string facets = "[" + string.Join(",", parts) + "]";

            string url = Base + "/search?limit=" + limit + "&index=downloads" +
                         "&query=" + Uri.EscapeDataString(query ?? "") +
                         "&facets=" + Uri.EscapeDataString(facets);
            string text = await Net.GetStringAsync(url).ConfigureAwait(false);
            var j = Engine.D(Engine.ParseJson(text));
            var list = new List<MrProject>();
            if (j == null) return list;
            foreach (object h in Engine.A(j["hits"]))
            {
                var d = Engine.D(h);
                if (d == null) continue;
                list.Add(new MrProject
                {
                    Id = Engine.S(d, "project_id"),
                    Slug = Engine.S(d, "slug") ?? "",
                    Title = Engine.S(d, "title") ?? "",
                    Description = Engine.S(d, "description") ?? "",
                    ProjectType = Engine.S(d, "project_type") ?? type,
                    Downloads = Engine.L(d, "downloads")
                });
            }
            return list;
        }

        // 按存档里发现的命名空间猜对应的 Modrinth 项目
        public static async Task<MrProject> FindModByNamespaceAsync(string ns, string mcVersion)
        {
            if (string.IsNullOrEmpty(ns)) return null;
            string k = ns.ToLowerInvariant();
            string nk = Norm(k);
            for (int pass = 0; pass < 2; pass++)
            {
                string ver = pass == 0 ? mcVersion : null;
                try
                {
                    List<MrProject> hits = await SearchAsync(ns, "mod", null, ver, 20).ConfigureAwait(false);
                    foreach (MrProject h in hits)
                    {
                        string slug = (h.Slug ?? "").ToLowerInvariant();
                        string title = (h.Title ?? "").ToLowerInvariant();
                        if (slug == k || Norm(slug) == nk || Norm(title) == nk) return h;
                    }
                }
                catch { }
            }

            // 搜索里没找到同名的：直接按 slug 试（原样、以及各种加连字符的拆法）
            MrProject bySlug = await GetModBySlugAsync(k).ConfigureAwait(false);
            if (bySlug != null) return bySlug;
            for (int i = 1; i < k.Length; i++)
            {
                string cand = k.Substring(0, i) + "-" + k.Substring(i);
                bySlug = await GetModBySlugAsync(cand).ConfigureAwait(false);
                if (bySlug != null) return bySlug;
            }
            return null;
        }

        static async Task<MrProject> GetModBySlugAsync(string slug)
        {
            try
            {
                string text = await Net.GetStringAsync("https://api.modrinth.com/v2/project/" + Uri.EscapeDataString(slug)).ConfigureAwait(false);
                var d = Engine.D(Engine.ParseJson(text));
                if (d == null) return null;
                string pt = Engine.S(d, "project_type") ?? "";
                if (!string.Equals(pt, "mod", StringComparison.OrdinalIgnoreCase)) return null;
                return new MrProject
                {
                    Id = Engine.S(d, "id"),
                    Slug = Engine.S(d, "slug") ?? slug,
                    Title = Engine.S(d, "title") ?? "",
                    Description = Engine.S(d, "description") ?? "",
                    ProjectType = "mod",
                    Downloads = Engine.L(d, "downloads")
                };
            }
            catch { return null; }
        }

        static string Norm(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in s) if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }

        public static async Task<MrFile> PickFileAsync(string projectId, string projectType, string mcVersion)
        {
            string url = Base + "/project/" + projectId + "/version?game_versions=" +
                         Uri.EscapeDataString("[\"" + mcVersion + "\"]");
            if (projectType == "mod")
                url += "&loaders=" + Uri.EscapeDataString("[\"fabric\"]");

            string text = await Net.GetStringAsync(url).ConfigureAwait(false);
            object[] vers = Engine.A(Engine.ParseJson(text));
            foreach (object vo in vers)
            {
                var v = Engine.D(vo);
                if (v == null) continue;
                object[] files = Engine.A(v["files"]);
                if (files.Length == 0) continue;
                var f = Engine.D(files[0]);
                if (f == null) continue;

                var result = new MrFile
                {
                    Url = Engine.S(f, "url"),
                    FileName = Engine.S(f, "filename")
                };
                foreach (object depO in Engine.A(v["dependencies"]))
                {
                    var dep = Engine.D(depO);
                    if (dep == null) continue;
                    string dt = Engine.S(dep, "dependency_type");
                    string pid = Engine.S(dep, "project_id");
                    if (dt == "required" && !string.IsNullOrEmpty(pid)) result.Required.Add(pid);
                }
                if (!string.IsNullOrEmpty(result.Url) && !string.IsNullOrEmpty(result.FileName))
                    return result;
            }
            return null;
        }

        public static async Task<MrDetail> GetDetailAsync(string projectId)
        {
            string text = await Net.GetStringAsync(Base + "/project/" + projectId).ConfigureAwait(false);
            var d = Engine.D(Engine.ParseJson(text));
            if (d == null) throw new Exception("项目详情解析失败");

            var cats = new List<string>();
            foreach (object c in Engine.A(d["categories"]))
            {
                string s = c as string;
                if (s != null) cats.Add(s);
            }

            return new MrDetail
            {
                Title = Engine.S(d, "title") ?? "",
                Description = Engine.S(d, "description") ?? "",
                Body = Engine.S(d, "body") ?? "",
                ProjectType = Engine.S(d, "project_type") ?? "",
                Updated = Engine.S(d, "updated") ?? "",
                CategoriesJoined = string.Join(" / ", cats.ToArray()),
                Downloads = Engine.L(d, "downloads")
            };
        }

        // 找一个该模组的中文汉化资源包（Modrinth locale 分区）
        public static async Task<MrProject> FindChinesePackAsync(string modTitle, string mcVersion)
        {
            if (string.IsNullOrEmpty(modTitle)) return null;
            string facets = "[[\"project_type:resourcepack\"],[\"categories:locale\"]]";
            string url = Base + "/search?limit=10&index=relevance&query=" + Uri.EscapeDataString(modTitle) +
                         "&facets=" + Uri.EscapeDataString(facets);
            try
            {
                string text = await Net.GetStringAsync(url).ConfigureAwait(false);
                var j = Engine.D(Engine.ParseJson(text));
                if (j == null) return null;
                foreach (object h in Engine.A(j["hits"]))
                {
                    var d = Engine.D(h);
                    if (d == null) continue;
                    string title = Engine.S(d, "title") ?? "";
                    string desc = Engine.S(d, "description") ?? "";
                    string combined = title + " " + desc;
                    bool cn = combined.IndexOf("中文", StringComparison.OrdinalIgnoreCase) >= 0
                           || combined.IndexOf("汉化", StringComparison.OrdinalIgnoreCase) >= 0
                           || combined.IndexOf("简体", StringComparison.OrdinalIgnoreCase) >= 0
                           || combined.IndexOf("Chinese", StringComparison.OrdinalIgnoreCase) >= 0
                           || combined.IndexOf("zh_cn", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!cn) continue;
                    return new MrProject
                    {
                        Id = Engine.S(d, "project_id"),
                        Slug = Engine.S(d, "slug") ?? "",
                        Title = title,
                        Description = desc,
                        ProjectType = "resourcepack",
                        Downloads = Engine.L(d, "downloads")
                    };
                }
            }
            catch { }
            return null;
        }

        public static async Task InstallAsync(string projectId, string projectType, string mcVersion, string gameDir, Action<string> log)
        {
            var done = new HashSet<string>(StringComparer.Ordinal);
            await InstallRecursiveAsync(projectId, projectType, mcVersion, gameDir, done, log, 0).ConfigureAwait(false);
        }

        private static async Task InstallRecursiveAsync(string projectId, string projectType, string mcVersion, string gameDir,
            HashSet<string> done, Action<string> log, int depth)
        {
            if (depth > 6 || !done.Add(projectId)) return;

            MrFile file = await PickFileAsync(projectId, projectType, mcVersion).ConfigureAwait(false);
            if (file == null) throw new Exception("找不到适配 " + mcVersion + " 的版本文件（项目 " + projectId + "）");

            string folder = projectType == "shader" ? "shaderpacks" : (projectType == "resourcepack" ? "resourcepacks" : "mods");
            string dir = Path.Combine(gameDir, folder);
            Directory.CreateDirectory(dir);
            string dest = Path.Combine(dir, file.FileName);

            byte[] data = await Net.GetBytesAsync(file.Url).ConfigureAwait(false);
            File.WriteAllBytes(dest, data);
            if (log != null) log("已下载：" + file.FileName + " → " + folder);

            foreach (string dep in file.Required)
            {
                if (done.Contains(dep)) continue;
                await InstallRecursiveAsync(dep, "mod", mcVersion, gameDir, done, log, depth + 1).ConfigureAwait(false);
            }
        }
    }
}
