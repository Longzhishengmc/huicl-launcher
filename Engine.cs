using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace MCLauncher
{
    internal sealed class VersionEntry
    {
        public string Id;
        public string Type;
        public string Url;
        public string Sha1;
    }

    internal sealed class LaunchOptions
    {
        public string GameDir;
        public string VersionId;
        public string Username = "Player";
        public int MemoryMb = 2048;
        public string JavaPath;
        public string AccessToken;   // 微软登录后的 Minecraft 令牌；为空 = 离线
        public string Uuid;
        public string Xuid;
        public string ExtraJvmArgs;
        public int Width;
        public int Height;
        public string IsolatedGameDir;   // 版本隔离：这个版本自己的游戏目录（空 = 用 GameDir）
    }

    internal sealed class ProgressInfo
    {
        public volatile string Status = "";
        public int Done;
        public int Total;
        public volatile bool Indeterminate = true;
    }

    internal sealed class Job
    {
        public string Url;
        public string Path;
        public string Sha1;
        public long Size;
    }

    internal static class Engine
    {
        public const string ManifestUrl = "https://launchermeta.mojang.com/mc/game/version_manifest_v2.json";
        public const string ResourcesBase = "https://resources.download.minecraft.net/";
        public const string JavaRuntimeListUrl = "https://launchermeta.mojang.com/v1/products/java-runtime/2ec0cc96c44e5a76b9c8b7c39df7210883d12871/all.json";

        public static readonly JavaScriptSerializer Js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 300 };

        // ---------- JSON 小工具 ----------

        public static object ParseJson(string text)
        {
            return Js.DeserializeObject(text);
        }

        public static Dictionary<string, object> D(object o)
        {
            return o as Dictionary<string, object>;
        }

        public static Dictionary<string, object> D(Dictionary<string, object> o, string key)
        {
            object v;
            return o != null && o.TryGetValue(key, out v) ? v as Dictionary<string, object> : null;
        }

        public static object[] A(object o)
        {
            return o as object[] ?? new object[0];
        }

        public static string S(Dictionary<string, object> d, string key)
        {
            object v;
            if (d == null || !d.TryGetValue(key, out v) || v == null) return null;
            return v as string ?? Convert.ToString(v);
        }

        public static long L(Dictionary<string, object> d, string key)
        {
            object v;
            if (d == null || !d.TryGetValue(key, out v) || v == null) return 0;
            try { return Convert.ToInt64(v); } catch { return 0; }
        }

        // ---------- 下载 ----------

        public static volatile bool UseMirror = false;

        public static string MapUrl(string url)
        {
            if (!UseMirror || string.IsNullOrEmpty(url)) return url;
            const string mc = "https://bmclapi2.bangbang93.com/";
            if (url.StartsWith("https://libraries.minecraft.net/")) return mc + "maven/" + url.Substring("https://libraries.minecraft.net/".Length);
            if (url.StartsWith("https://resources.download.minecraft.net/")) return mc + "assets/" + url.Substring("https://resources.download.minecraft.net/".Length);
            if (url.StartsWith("https://piston-data.mojang.com/")) return mc + url.Substring("https://piston-data.mojang.com/".Length);
            return url;
        }

        public static async Task<string> GetTextAsync(string url)
        {
            string mapped = MapUrl(url);
            if (!string.Equals(mapped, url, StringComparison.Ordinal))
            {
                try { return await Net.GetStringAsync(mapped).ConfigureAwait(false); }
                catch { }
            }
            return await Net.GetStringAsync(url).ConfigureAwait(false);
        }

        public static async Task DownloadToFileAsync(string url, string dest, string sha1, long size)
        {
            if (string.IsNullOrEmpty(url)) throw new Exception("下载地址为空: " + dest);
            if (File.Exists(dest) && (size < 0 || new FileInfo(dest).Length == size)) return;

            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            string tmp = dest + ".part";
            Exception last = null;

            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    string u = attempt == 0 ? MapUrl(url) : url;
                    await Net.DownloadAsync(u, tmp).ConfigureAwait(false);

                    if (!string.IsNullOrEmpty(sha1))
                    {
                        string got = Sha1OfFile(tmp);
                        if (!string.Equals(got, sha1, StringComparison.OrdinalIgnoreCase))
                            throw new Exception("校验失败 " + url);
                    }

                    if (File.Exists(dest)) File.Delete(dest);
                    File.Move(tmp, dest);
                    return;
                }
                catch (Exception ex)
                {
                    last = ex;
                    try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                    if (attempt < 2) await Task.Delay(300 * (attempt + 1)).ConfigureAwait(false);
                }
            }
            throw new Exception("下载失败 " + url + " — " + (last != null ? last.Message : "未知错误"), last);
        }

        private static async Task DownloadJobAsync(Job j, SemaphoreSlim gate, ProgressInfo p)
        {
            try
            {
                if (File.Exists(j.Path) && (j.Size <= 0 || new FileInfo(j.Path).Length == j.Size)) return;
                await gate.WaitAsync().ConfigureAwait(false);
                try
                {
                    if (!File.Exists(j.Path) || (j.Size > 0 && new FileInfo(j.Path).Length != j.Size))
                        await DownloadToFileAsync(j.Url, j.Path, j.Sha1, j.Size).ConfigureAwait(false);
                }
                finally { gate.Release(); }
            }
            finally { Interlocked.Increment(ref p.Done); }
        }

        public static async Task RunJobsAsync(IList<Job> jobs, ProgressInfo p, int parallel)
        {
            if (jobs.Count == 0) return;
            Interlocked.Exchange(ref p.Done, 0);
            p.Total = jobs.Count;
            p.Indeterminate = false;

            using (SemaphoreSlim gate = new SemaphoreSlim(parallel, parallel))
            {
                Task[] tasks = new Task[jobs.Count];
                for (int i = 0; i < jobs.Count; i++) tasks[i] = DownloadJobAsync(jobs[i], gate, p);
                await Task.WhenAll(tasks).ConfigureAwait(false);
            }
        }

        public static string Sha1OfFile(string path)
        {
            using (SHA1 sha = SHA1.Create())
            using (FileStream fs = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        // ---------- 版本列表 ----------

        public static async Task<List<VersionEntry>> GetVersionListAsync()
        {
            string text = await GetTextAsync(ManifestUrl).ConfigureAwait(false);
            var root = D(ParseJson(text));
            var list = new List<VersionEntry>();
            foreach (object item in A(root["versions"]))
            {
                var d = D(item);
                list.Add(new VersionEntry { Id = S(d, "id"), Type = S(d, "type"), Url = S(d, "url"), Sha1 = S(d, "sha1") });
            }
            return list;
        }

        // ---------- 规则 ----------

        private static string OsVersionString()
        {
            return Environment.OSVersion.Version.ToString();
        }

        public static bool RulesAllow(Dictionary<string, object> node)
        {
            if (node == null) return false;
            if (!node.ContainsKey("rules")) return true;
            var rules = node["rules"] as object[];
            if (rules == null) return true;

            bool allowed = false;
            foreach (object r in rules)
            {
                var rule = r as Dictionary<string, object>;
                if (rule != null && RuleMatches(rule))
                    allowed = S(rule, "action") == "allow";
            }
            return allowed;
        }

        private static bool RuleMatches(Dictionary<string, object> rule)
        {
            var os = D(rule, "os");
            if (os != null)
            {
                string name = S(os, "name");
                if (name != null && name != "windows") return false;

                string arch = S(os, "arch");
                if (arch != null)
                {
                    string myArch = Environment.Is64BitProcess ? "x86_64" : "x86";
                    if (!string.Equals(arch, myArch, StringComparison.OrdinalIgnoreCase)) return false;
                }

                string ver = S(os, "version");
                if (ver != null)
                {
                    try
                    {
                        if (!Regex.IsMatch(OsVersionString(), ver)) return false;
                    }
                    catch { return false; }
                }
            }

            var feats = D(rule, "features");
            if (feats != null)
            {
                foreach (KeyValuePair<string, object> kv in feats)
                {
                    bool want = kv.Value is bool && (bool)kv.Value;
                    if (want) return false; // 我们不开任何可选功能
                }
            }
            return true;
        }

        // ---------- 启动参数 ----------

        public static string Subst(string s, Dictionary<string, string> map)
        {
            if (s == null) return "";
            if (s.IndexOf("${", StringComparison.Ordinal) < 0) return s;
            return Regex.Replace(s, @"\$\{([^}]+)\}", delegate(Match m)
            {
                string v;
                return map.TryGetValue(m.Groups[1].Value, out v) ? v : "";
            });
        }

        public static void AddArg(List<string> target, object node, Dictionary<string, string> map)
        {
            var d = node as Dictionary<string, object>;
            if (d == null)
            {
                string s = node as string;
                if (s != null) target.Add(Subst(s, map));
                return;
            }
            if (!RulesAllow(d)) return;

            object value;
            if (!d.TryGetValue("value", out value) || value == null) return;

            string sv = value as string;
            if (sv != null) { target.Add(Subst(sv, map)); return; }

            foreach (object x in A(value))
            {
                string xs = x as string;
                if (xs != null) target.Add(Subst(xs, map));
            }
        }

        public static string OfflineUuid(string name)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes("OfflinePlayer:" + name));
                hash[6] = (byte)((hash[6] & 0x0F) | 0x30);
                hash[8] = (byte)((hash[8] & 0x3F) | 0x80);
                StringBuilder sb = new StringBuilder(36);
                for (int i = 0; i < 16; i++)
                {
                    sb.Append(hash[i].ToString("x2"));
                    if (i == 3 || i == 5 || i == 7 || i == 9) sb.Append('-');
                }
                return sb.ToString();
            }
        }

        public static string QuoteArg(string s)
        {
            if (s == null) s = "";
            if (s.Length == 0) return "\"\"";
            if (s.IndexOfAny(new[] { ' ', '\t', '"' }) < 0) return s;

            StringBuilder sb = new StringBuilder();
            sb.Append('"');
            int bs = 0;
            foreach (char c in s)
            {
                if (c == '\\') { bs++; continue; }
                if (c == '"')
                {
                    sb.Append('\\', bs * 2 + 1);
                    sb.Append('"');
                    bs = 0;
                    continue;
                }
                sb.Append('\\', bs);
                bs = 0;
                sb.Append(c);
            }
            sb.Append('\\', bs * 2);
            sb.Append('"');
            return sb.ToString();
        }

        // ---------- 本机库解压 ----------

        public static void ExtractNatives(string jarPath, string nativesDir)
        {
            Directory.CreateDirectory(nativesDir);
            using (FileStream fs = File.OpenRead(jarPath))
            using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    if (string.IsNullOrEmpty(e.Name)) continue;
                    if (e.FullName.StartsWith("META-INF/", StringComparison.OrdinalIgnoreCase)) continue;
                    string rel = e.FullName.Replace('/', '\\');
                    if (rel.Contains("..")) continue;
                    string dest = Path.Combine(nativesDir, rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    e.ExtractToFile(dest, true);
                }
            }
        }

        // ---------- Java ----------

        public static int? GetJavaMajor(string javaPath)
        {
            try
            {
                string exe = ResolveJavaExe(javaPath);
                var psi = new ProcessStartInfo(exe, "-version")
                {
                    UseShellExecute = false,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };
                using (Process pr = Process.Start(psi))
                {
                    string text = pr.StandardError.ReadToEnd();
                    pr.WaitForExit(10000);
                    Match m = Regex.Match(text, "version \"(\\d+)(?:\\.(\\d+))?");
                    if (m.Success)
                    {
                        int first = int.Parse(m.Groups[1].Value);
                        if (first == 1 && m.Groups[2].Success) return int.Parse(m.Groups[2].Value);
                        return first;
                    }
                }
            }
            catch { }
            return null;
        }

        private static string ResolveJavaExe(string path)
        {
            if (path != null && Path.GetFileName(path).Equals("javaw.exe", StringComparison.OrdinalIgnoreCase))
            {
                string sibling = Path.Combine(Path.GetDirectoryName(path), "java.exe");
                if (File.Exists(sibling)) return sibling;
            }
            return path;
        }

        private static IEnumerable<string> FindSystemJavas()
        {
            var list = new List<string>();
            string jh = Environment.GetEnvironmentVariable("JAVA_HOME");
            if (!string.IsNullOrEmpty(jh))
            {
                string p = Path.Combine(jh, "bin", "javaw.exe"); if (File.Exists(p)) list.Add(p);
                p = Path.Combine(jh, "bin", "java.exe"); if (File.Exists(p)) list.Add(p);
            }

            string pathVar = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string part in pathVar.Split(';'))
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(part)) continue;
                    string dir = part.Trim().Trim('"');
                    string p = Path.Combine(dir, "javaw.exe"); if (File.Exists(p)) list.Add(p);
                    p = Path.Combine(dir, "java.exe"); if (File.Exists(p)) list.Add(p);
                }
                catch { }
            }

            string[] roots =
            {
                @"C:\Program Files\Java", @"C:\Program Files (x86)\Java",
                @"C:\Program Files\Eclipse Adoptium", @"C:\Program Files\Microsoft",
                @"C:\Program Files\Zulu", @"C:\Program Files\BellSoft",
                @"C:\Program Files\Amazon Corretto", @"C:\Program Files\Temurin"
            };
            foreach (string root in roots)
            {
                try
                {
                    if (!Directory.Exists(root)) continue;
                    foreach (string d in Directory.GetDirectories(root))
                    {
                        string p = Path.Combine(d, "bin", "javaw.exe"); if (File.Exists(p)) list.Add(p);
                        p = Path.Combine(d, "bin", "java.exe"); if (File.Exists(p)) list.Add(p);
                    }
                }
                catch { }
            }
            return list.Distinct(StringComparer.OrdinalIgnoreCase);
        }

        public static async Task<string> EnsureJavaAsync(LaunchOptions o, Dictionary<string, object> version, ProgressInfo p, Action<string> log)
        {
            string component = null;
            int requiredMajor = 8;
            var jv = D(version, "javaVersion");
            if (jv != null)
            {
                component = S(jv, "component");
                long mv = L(jv, "majorVersion");
                if (mv > 0) requiredMajor = (int)mv;
            }

            string runtimeDir = Path.Combine(o.GameDir, "runtime");

            // 用户手动指定的
            if (!string.IsNullOrEmpty(o.JavaPath) && File.Exists(o.JavaPath))
            {
                int? m = GetJavaMajor(o.JavaPath);
                if (m.HasValue && m.Value < requiredMajor)
                    log("警告：指定的 Java " + m.Value + " 低于该版本要求的 " + requiredMajor + "。");
                log("使用 Java：" + o.JavaPath + (m.HasValue ? "（Java " + m.Value + "）" : ""));
                return o.JavaPath;
            }

            // 版本要求的运行时组件
            if (!string.IsNullOrEmpty(component))
            {
                string exact = Path.Combine(runtimeDir, component, "bin", "javaw.exe");
                if (File.Exists(exact))
                {
                    log("使用运行时：" + component);
                    return exact;
                }
            }

            // 已安装的其它运行时
            try
            {
                if (Directory.Exists(runtimeDir))
                {
                    foreach (string dir in Directory.GetDirectories(runtimeDir))
                    {
                        string pj = Path.Combine(dir, "bin", "javaw.exe");
                        if (!File.Exists(pj)) continue;
                        int? m = GetJavaMajor(pj);
                        if (m.HasValue && m.Value >= requiredMajor)
                        {
                            log("使用已安装运行时：" + Path.GetFileName(dir) + "（Java " + m.Value + "）");
                            return pj;
                        }
                    }
                }
            }
            catch { }

            // 系统 Java
            foreach (string cand in FindSystemJavas())
            {
                int? m = GetJavaMajor(cand);
                if (m.HasValue && m.Value >= requiredMajor)
                {
                    log("使用系统 Java：" + cand + "（Java " + m.Value + "）");
                    return cand;
                }
            }

            if (string.IsNullOrEmpty(component))
                throw new Exception("找不到 Java " + requiredMajor + "，也没有可下载的运行时组件。请在 Java 路径里手动指定。");

            log("没有找到 Java " + requiredMajor + "，下载官方运行时 " + component + " …");
            await DownloadJavaRuntimeAsync(component, runtimeDir, p).ConfigureAwait(false);

            string result = Path.Combine(runtimeDir, component, "bin", "javaw.exe");
            if (!File.Exists(result))
            {
                string alt = Path.Combine(runtimeDir, component, "bin", "java.exe");
                if (File.Exists(alt)) return alt;
                throw new Exception("运行时下载完成，但找不到 " + result);
            }
            log("运行时就绪：" + component);
            return result;
        }

        public static async Task DownloadJavaRuntimeAsync(string component, string runtimeDir, ProgressInfo p)
        {
            string allText = await GetTextAsync(JavaRuntimeListUrl).ConfigureAwait(false);
            var root = D(ParseJson(allText));
            var win = D(root, "windows-x64");
            object[] arr = win != null && win.ContainsKey(component) ? A(win[component]) : new object[0];
            if (arr.Length == 0) throw new Exception("官方没有提供 Windows x64 的 " + component);

            var first = D(arr[0]);
            var manifestInfo = D(first, "manifest");
            string manifestUrl = S(manifestInfo, "url");
            string manifestText = await GetTextAsync(manifestUrl).ConfigureAwait(false);
            var manifest = D(ParseJson(manifestText));
            var files = D(manifest, "files");

            string compDir = Path.Combine(runtimeDir, component);
            var jobs = new List<Job>();
            foreach (KeyValuePair<string, object> kv in files)
            {
                var f = D(kv.Value);
                string type = S(f, "type");
                string rel = kv.Key.Replace('/', '\\');
                string dest = Path.Combine(compDir, rel);
                if (type == "directory") { Directory.CreateDirectory(dest); continue; }
                if (type != "file") continue;
                var dl = D(f, "downloads");
                var raw = dl != null ? D(dl, "raw") : null;
                if (raw == null) continue;
                jobs.Add(new Job { Url = S(raw, "url"), Path = dest, Sha1 = S(raw, "sha1"), Size = L(raw, "size") });
            }

            p.Status = "下载 Java 运行时（" + component + "）…";
            await RunJobsAsync(jobs, p, 16).ConfigureAwait(false);
        }
    }

    // ---------------------------------------------------------------------
    // 安装 + 启动
    // ---------------------------------------------------------------------

    internal sealed class Installer
    {
        private readonly LaunchOptions o;
        private readonly ProgressInfo p;
        private readonly Action<string> log;

        public Installer(LaunchOptions options, ProgressInfo progress, Action<string> log)
        {
            o = options;
            p = progress;
            this.log = log;
        }

        public async Task<Process> RunAsync()
        {
            string gameDir = o.GameDir;
            string versionId = o.VersionId;
            Directory.CreateDirectory(gameDir);

            // 版本隔离：游戏运行目录换成该版本自己的目录（存档/mod/配置都放这里）
            string runDir = string.IsNullOrEmpty(o.IsolatedGameDir) ? gameDir : o.IsolatedGameDir;
            Directory.CreateDirectory(runDir);

            // 1. 版本列表
            p.Status = "获取版本列表…";
            p.Indeterminate = true;
            log("游戏目录：" + gameDir);

            string manifestText = await Engine.GetTextAsync(Engine.ManifestUrl).ConfigureAwait(false);
            var manifest = Engine.D(Engine.ParseJson(manifestText));
            VersionEntry entry = null;
            foreach (object item in Engine.A(manifest["versions"]))
            {
                var d = Engine.D(item);
                if (Engine.S(d, "id") == versionId)
                {
                    entry = new VersionEntry { Id = versionId, Type = Engine.S(d, "type"), Url = Engine.S(d, "url"), Sha1 = Engine.S(d, "sha1") };
                    break;
                }
            }
            try { if (manifest != null) File.WriteAllText(Path.Combine(gameDir, "version_manifest_v2.json"), manifestText); } catch { }

            // 2. 版本 JSON（可能是列表里的官方版本，也可能是本地装好的加载器版本）
            p.Status = "下载版本信息…";
            string vDir = Path.Combine(gameDir, "versions", versionId);
            Directory.CreateDirectory(vDir);
            string vJsonPath = Path.Combine(vDir, versionId + ".json");
            if (entry != null)
            {
                await Engine.DownloadToFileAsync(entry.Url, vJsonPath, entry.Sha1, -1).ConfigureAwait(false);
            }
            else if (!File.Exists(vJsonPath))
            {
                throw new Exception("版本列表里没有 " + versionId);
            }

            var version = Engine.D(Engine.ParseJson(File.ReadAllText(vJsonPath)));
            if (version == null) throw new Exception("版本 JSON 解析失败");
            version = await ResolveInheritedAsync(version, gameDir).ConfigureAwait(false);

            // 3. 客户端 jar
            p.Status = "下载客户端…";
            var dl = Engine.D(version, "downloads");
            var client = Engine.D(dl, "client");
            string clientJar = Path.Combine(vDir, versionId + ".jar");
            await Engine.DownloadToFileAsync(Engine.S(client, "url"), clientJar, Engine.S(client, "sha1"), Engine.L(client, "size")).ConfigureAwait(false);

            // 4. 依赖库
            p.Status = "整理依赖库…";
            p.Indeterminate = true;
            string librariesDir = Path.Combine(gameDir, "libraries");
            var classpath = new List<string>();
            classpath.Add(clientJar);
            var jobs = new List<Job>();
            var oldNatives = new List<string>();

            foreach (object item in Engine.A(version["libraries"]))
            {
                var lib = Engine.D(item);
                if (lib == null || !Engine.RulesAllow(lib)) continue;
                var ldl = Engine.D(lib, "downloads");

                if (ldl != null)
                {
                    var art = Engine.D(ldl, "artifact");
                    if (art != null)
                    {
                        string rel = Engine.S(art, "path");
                        if (!string.IsNullOrEmpty(rel))
                        {
                            string full = Path.Combine(librariesDir, rel.Replace('/', '\\'));
                            classpath.Add(full);
                            jobs.Add(new Job { Url = Engine.S(art, "url"), Path = full, Sha1 = Engine.S(art, "sha1"), Size = Engine.L(art, "size") });
                        }
                    }

                    if (lib.ContainsKey("natives"))
                    {
                        var nm = Engine.D(lib["natives"]);
                        string cls = nm != null ? Engine.S(nm, "windows") : null;
                        if (!string.IsNullOrEmpty(cls))
                        {
                            cls = cls.Replace("${arch}", Environment.Is64BitProcess ? "64" : "32");
                            var classifiers = Engine.D(ldl, "classifiers");
                            var c = classifiers != null ? Engine.D(classifiers, cls) : null;
                            if (c != null)
                            {
                                string rel = Engine.S(c, "path");
                                string full = Path.Combine(librariesDir, rel.Replace('/', '\\'));
                                jobs.Add(new Job { Url = Engine.S(c, "url"), Path = full, Sha1 = Engine.S(c, "sha1"), Size = Engine.L(c, "size") });
                                oldNatives.Add(full);
                            }
                        }
                    }
                }
                else
                {
                    // maven 风格（Fabric 等加载器）：name + url
                    string mpath = MavenPath(Engine.S(lib, "name"));
                    string mbase = Engine.S(lib, "url");
                    if (mpath != null && !string.IsNullOrEmpty(mbase))
                    {
                        string full = Path.Combine(librariesDir, mpath.Replace('/', '\\'));
                        classpath.Add(full);
                        jobs.Add(new Job
                        {
                            Url = mbase.TrimEnd('/') + "/" + mpath,
                            Path = full,
                            Sha1 = Engine.S(lib, "sha1"),
                            Size = Engine.L(lib, "size")
                        });
                    }
                }
            }

            p.Status = "下载依赖库…";
            await Engine.RunJobsAsync(jobs, p, 16).ConfigureAwait(false);
            log("依赖库就绪（" + jobs.Count + " 个）");

            // 5. 资源文件
            string assetsDir = Path.Combine(gameDir, "assets");
            var ai = Engine.D(version, "assetIndex");
            if (ai != null)
            {
                string indexId = Engine.S(ai, "id");
                string aiPath = Path.Combine(assetsDir, "indexes", indexId + ".json");
                await Engine.DownloadToFileAsync(Engine.S(ai, "url"), aiPath, Engine.S(ai, "sha1"), Engine.L(ai, "size")).ConfigureAwait(false);

                var index = Engine.D(Engine.ParseJson(File.ReadAllText(aiPath)));
                var objects = Engine.D(index, "objects");
                var assetJobs = new List<Job>(objects != null ? objects.Count : 0);
                if (objects != null)
                {
                    foreach (KeyValuePair<string, object> kv in objects)
                    {
                        var obj = Engine.D(kv.Value);
                        if (obj == null) continue;
                        string hash = Engine.S(obj, "hash");
                        if (string.IsNullOrEmpty(hash) || hash.Length < 2) continue;
                        long size = Engine.L(obj, "size");
                        string prefix = hash.Substring(0, 2);
                        string dest = Path.Combine(assetsDir, "objects", prefix, hash);
                        assetJobs.Add(new Job { Url = Engine.ResourcesBase + prefix + "/" + hash, Path = dest, Sha1 = hash, Size = size });
                    }
                    p.Status = "下载资源文件…";
                    await Engine.RunJobsAsync(assetJobs, p, 24).ConfigureAwait(false);
                }
                log("资源文件就绪（" + assetJobs.Count + " 个）");
            }

            // 6. 日志配置
            string logConfigArg = null;
            var logging = Engine.D(version, "logging");
            if (logging != null)
            {
                var lg = Engine.D(logging, "client");
                var lf = lg != null ? Engine.D(lg, "file") : null;
                if (lf != null)
                {
                    string lfid = Engine.S(lf, "id");
                    string lfPath = Path.Combine(assetsDir, "log_configs", lfid);
                    await Engine.DownloadToFileAsync(Engine.S(lf, "url"), lfPath, Engine.S(lf, "sha1"), Engine.L(lf, "size")).ConfigureAwait(false);
                    string argTpl = Engine.S(lg, "argument");
                    if (!string.IsNullOrEmpty(argTpl)) logConfigArg = argTpl.Replace("${path}", lfPath);
                }
            }

            // 7. 解压老式本机库
            string nativesDir = Path.Combine(vDir, "natives");
            Directory.CreateDirectory(nativesDir);
            foreach (string jar in oldNatives)
            {
                try { Engine.ExtractNatives(jar, nativesDir); }
                catch (Exception ex) { log("解压本机库失败（忽略）：" + ex.Message); }
            }

            // 8. Java
            p.Status = "检查 Java…";
            p.Indeterminate = true;
            string javaPath = await Engine.EnsureJavaAsync(o, version, p, log).ConfigureAwait(false);

            // 9. 组装参数
            p.Status = "组装启动参数…";
            p.Indeterminate = true;
            var map = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "auth_player_name", o.Username },
                { "version_name", versionId },
                { "game_directory", runDir },
                { "assets_root", assetsDir },
                { "assets_index_name", Engine.S(version, "assets") ?? "" },
                { "auth_uuid", string.IsNullOrEmpty(o.Uuid) ? Engine.OfflineUuid(o.Username) : o.Uuid },
                { "auth_access_token", string.IsNullOrEmpty(o.AccessToken) ? "0" : o.AccessToken },
                { "auth_session", string.IsNullOrEmpty(o.AccessToken) ? "0" : o.AccessToken },
                { "clientid", "0" },
                { "auth_xuid", string.IsNullOrEmpty(o.Xuid) ? "0" : o.Xuid },
                { "user_type", string.IsNullOrEmpty(o.AccessToken) ? "legacy" : "msa" },
                { "user_properties", "{}" },
                { "version_type", Engine.S(version, "type") ?? "release" },
                { "natives_directory", nativesDir },
                { "launcher_name", "MCL" },
                { "launcher_version", "1.6.0" },
                { "classpath", string.Join(";", classpath) },
                { "classpath_separator", ";" },
                { "library_directory", librariesDir },
                { "resolution_width", "854" },
                { "resolution_height", "480" },
                { "quickPlayPath", "" },
                { "quickPlaySingleplayer", "" },
                { "quickPlayMultiplayer", "" },
                { "quickPlayRealms", "" }
            };

            var jvmArgs = new List<string> { "-Xms" + o.MemoryMb + "M", "-Xmx" + o.MemoryMb + "M" };
            if (!string.IsNullOrEmpty(logConfigArg)) jvmArgs.Add(logConfigArg);
            var gameArgs = new List<string>();

            var argsNode = Engine.D(version, "arguments");
            if (argsNode != null)
            {
                object jvmNode;
                if (argsNode.TryGetValue("jvm", out jvmNode))
                    foreach (object a in Engine.A(jvmNode)) Engine.AddArg(jvmArgs, a, map);

                object gameNode;
                if (argsNode.TryGetValue("game", out gameNode))
                    foreach (object a in Engine.A(gameNode)) Engine.AddArg(gameArgs, a, map);
            }
            else
            {
                jvmArgs.Add("-Djava.library.path=" + nativesDir);
                jvmArgs.Add("-cp");
                jvmArgs.Add(map["classpath"]);

                string legacy = Engine.S(version, "minecraftArguments") ?? "";
                foreach (string token in legacy.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    gameArgs.Add(Engine.Subst(token, map));
            }

            if (!string.IsNullOrEmpty(o.ExtraJvmArgs))
            {
                foreach (string tok in o.ExtraJvmArgs.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    jvmArgs.Add(tok);
            }
            if (o.Width > 0 && o.Height > 0)
            {
                gameArgs.Add("--width");
                gameArgs.Add(o.Width.ToString());
                gameArgs.Add("--height");
                gameArgs.Add(o.Height.ToString());
            }

            jvmArgs.Add(Engine.S(version, "mainClass"));
            jvmArgs.AddRange(gameArgs);

            // 10. 启动
            string javaExe = javaPath;
            if (javaExe.EndsWith("javaw.exe", StringComparison.OrdinalIgnoreCase))
            {
                string sibling = Path.Combine(Path.GetDirectoryName(javaExe), "java.exe");
                if (File.Exists(sibling)) javaExe = sibling;
            }

            var psi = new ProcessStartInfo
            {
                FileName = javaExe,
                Arguments = string.Join(" ", jvmArgs.Select(Engine.QuoteArg)),
                WorkingDirectory = runDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
            proc.OutputDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) log(e.Data); };
            proc.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e) { if (e.Data != null) log(e.Data); };

            p.Status = "启动游戏…";
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            log("游戏已启动（PID " + proc.Id + "）");
            return proc;
        }

        private static string MavenPath(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string[] parts = name.Split(':');
            if (parts.Length < 3) return null;
            string group = parts[0].Replace('.', '/');
            string artifact = parts[1];
            string version = parts[2];
            string classifier = parts.Length > 3 && parts[3].Length > 0 ? parts[3] : null;
            string file = artifact + "-" + version + (classifier != null ? "-" + classifier : "") + ".jar";
            return group + "/" + artifact + "/" + version + "/" + file;
        }

        private static async Task<Dictionary<string, object>> ResolveInheritedAsync(Dictionary<string, object> child, string gameDir)
        {
            string inherits = Engine.S(child, "inheritsFrom");
            if (string.IsNullOrEmpty(inherits)) return child;

            string parentPath = Path.Combine(gameDir, "versions", inherits, inherits + ".json");
            if (!File.Exists(parentPath))
                throw new Exception("缺少基础版本 " + inherits + " 的版本文件，请先下载/启动一次 " + inherits + "。");

            var parent = Engine.D(Engine.ParseJson(File.ReadAllText(parentPath)));
            if (parent == null) throw new Exception("基础版本 " + inherits + " 的版本文件解析失败");
            parent = await ResolveInheritedAsync(parent, gameDir).ConfigureAwait(false);

            var merged = new Dictionary<string, object>();
            foreach (var kv in parent) merged[kv.Key] = kv.Value;
            foreach (var kv in child)
            {
                if (kv.Key == "libraries" || kv.Key == "arguments" || kv.Key == "inheritsFrom") continue;
                merged[kv.Key] = kv.Value;
            }

            // 库：子在前，父在后
            var libs = new List<object>();
            if (child.ContainsKey("libraries")) libs.AddRange(Engine.A(child["libraries"]));
            if (parent.ContainsKey("libraries")) libs.AddRange(Engine.A(parent["libraries"]));
            merged["libraries"] = libs.ToArray();

            // 参数：game / jvm 各自合并（子在前）
            var args = new Dictionary<string, object>();
            var childArgs = Engine.D(child, "arguments");
            var parentArgs = Engine.D(parent, "arguments");
            foreach (string key in new[] { "game", "jvm" })
            {
                var list = new List<object>();
                if (childArgs != null && childArgs.ContainsKey(key)) list.AddRange(Engine.A(childArgs[key]));
                if (parentArgs != null && parentArgs.ContainsKey(key)) list.AddRange(Engine.A(parentArgs[key]));
                if (list.Count > 0) args[key] = list.ToArray();
            }
            if (args.Count > 0) merged["arguments"] = args;

            return merged;
        }
    }
}
