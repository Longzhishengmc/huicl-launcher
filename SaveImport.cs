using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace MCLauncher
{
    // 导入存档 + 检测存档里用到的模组命名空间
    internal static class SaveImporter
    {
        static readonly Regex NamespaceRx = new Regex(@"(?<![a-z0-9_\-])([a-z][a-z0-9_\-]{1,24}):[a-z0-9_/\.\-]+", RegexOptions.Compiled);

        static readonly HashSet<string> Skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "minecraft", "data", "assets", "textures", "texture", "models", "model", "blockstates", "font", "fonts",
            "lang", "sounds", "sound", "shaders", "shader", "particles", "particle", "dimension", "dimension_type",
            "worldgen", "biome", "structure", "advancement", "advancements", "recipe", "recipes", "loot_table",
            "item_modifier", "predicate", "enchantment", "trim_pattern", "trim_material", "damage_type", "tags",
            "tag", "stats", "stat", "level", "player", "world", "datapacks", "datapack", "icon", "text", "true",
            "false", "null", "http", "https", "file", "files", "resource", "resources", "pack", "packs", "json"
        };

        // 把 zip / level.dat（其所在文件夹）/ 存档文件夹 导入 savesDir，返回新存档的文件夹路径
        public static string Import(string sourcePath, string savesDir)
        {
            if (Directory.Exists(sourcePath))
                return ImportFolder(sourcePath, savesDir);
            if (!File.Exists(sourcePath))
                throw new Exception("找不到文件：" + sourcePath);

            string fileName = Path.GetFileName(sourcePath);
            if (string.Equals(fileName, "level.dat", StringComparison.OrdinalIgnoreCase))
            {
                string folder = Path.GetDirectoryName(sourcePath);
                return ImportFolder(folder, savesDir);
            }

            Directory.CreateDirectory(savesDir);
            string zipName = Path.GetFileNameWithoutExtension(sourcePath);

            using (ZipArchive zip = ZipFile.OpenRead(sourcePath))
            {
                // 找 level.dat，取其前缀当根目录
                string root = null;
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    string n = e.FullName.Replace('\\', '/');
                    if (n.EndsWith("/level.dat", StringComparison.OrdinalIgnoreCase) || n.Equals("level.dat", StringComparison.OrdinalIgnoreCase))
                    {
                        root = n.Substring(0, n.Length - "level.dat".Length);
                        break;
                    }
                }
                if (root == null)
                    throw new Exception("这个压缩包里没有找到 level.dat，不像是 Minecraft 存档。");

                string name = Path.GetFileName(root.TrimEnd('/'));
                if (string.IsNullOrEmpty(name)) name = zipName;
                string target = UniqueDir(savesDir, Sanitize(name));

                Directory.CreateDirectory(target);
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    string n = e.FullName.Replace('\\', '/');
                    if (n.EndsWith("/")) continue;
                    if (!n.StartsWith(root, StringComparison.Ordinal)) continue;
                    string rel = n.Substring(root.Length);
                    if (rel.Length == 0) continue;
                    if (rel.StartsWith("__MACOSX/", StringComparison.Ordinal)) continue;
                    string dest = Path.Combine(target, rel.Replace('/', '\\'));
                    string dir = Path.GetDirectoryName(dest);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    e.ExtractToFile(dest, true);
                }
                if (!File.Exists(Path.Combine(target, "level.dat")))
                    throw new Exception("解压后没找到 level.dat。");
                return target;
            }
        }

        static string ImportFolder(string srcDir, string savesDir)
        {
            if (string.IsNullOrEmpty(srcDir) || !Directory.Exists(srcDir))
                throw new Exception("找不到存档文件夹。");
            if (!File.Exists(Path.Combine(srcDir, "level.dat")))
                throw new Exception("这个文件夹里没有 level.dat，不是 Minecraft 存档。");

            Directory.CreateDirectory(savesDir);
            string name = Path.GetFileName(srcDir.TrimEnd('\\', '/'));
            if (string.IsNullOrEmpty(name)) name = "world";
            string target = UniqueDir(savesDir, Sanitize(name));

            CopyDirectory(srcDir, target);
            return target;
        }

        static void CopyDirectory(string src, string dst)
        {
            Directory.CreateDirectory(dst);
            foreach (string f in Directory.GetFiles(src))
            {
                try { File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true); } catch { }
            }
            foreach (string d in Directory.GetDirectories(src))
            {
                string n = Path.GetFileName(d);
                if (n.Equals("session.lock", StringComparison.OrdinalIgnoreCase)) continue;
                CopyDirectory(d, Path.Combine(dst, n));
            }
        }

        static string Sanitize(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            name = name.Trim();
            if (name.Length == 0) name = "world";
            return name;
        }

        static string UniqueDir(string savesDir, string name)
        {
            string target = Path.Combine(savesDir, name);
            int n = 2;
            while (Directory.Exists(target)) target = Path.Combine(savesDir, name + " (" + n++ + ")");
            return target;
        }

        // 在存档里找 "命名空间:xxx" 形式的非原版命名空间（模组的痕迹）
        public static List<string> DetectModNamespaces(string worldDir)
        {
            var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            ScanFile(Path.Combine(worldDir, "level.dat"), found, true);

            foreach (string sub in new[] { "data", "playerdata" })
            {
                string dir = Path.Combine(worldDir, sub);
                if (!Directory.Exists(dir)) continue;
                foreach (string f in Directory.GetFiles(dir, "*.dat", SearchOption.AllDirectories))
                    ScanFile(f, found, true);
            }
            foreach (string sub in new[] { "stats", "advancements" })
            {
                string dir = Path.Combine(worldDir, sub);
                if (!Directory.Exists(dir)) continue;
                foreach (string f in Directory.GetFiles(dir, "*.json", SearchOption.AllDirectories))
                    ScanFile(f, found, false);
            }
            string region = Path.Combine(worldDir, "region");
            if (Directory.Exists(region))
            {
                foreach (string f in Directory.GetFiles(region, "*.mca"))
                    ScanFile(f, found, false);
            }

            var list = new List<string>();
            foreach (string ns in found)
            {
                if (Skip.Contains(ns)) continue;
                if (ns.Length < 2) continue;
                list.Add(ns);
            }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        static void ScanFile(string path, HashSet<string> set, bool gzip)
        {
            try
            {
                byte[] data;
                if (gzip)
                {
                    using (FileStream fs = File.OpenRead(path))
                    using (GZipStream gz = new GZipStream(fs, CompressionMode.Decompress))
                    using (var ms = new MemoryStream())
                    {
                        byte[] buf = new byte[8192];
                        int n;
                        while ((n = gz.Read(buf, 0, buf.Length)) > 0)
                        {
                            ms.Write(buf, 0, n);
                            if (ms.Length > 64 * 1024 * 1024) break;
                        }
                        data = ms.ToArray();
                    }
                }
                else
                {
                    FileInfo fi = new FileInfo(path);
                    if (fi.Length > 200L * 1024 * 1024) return;
                    data = File.ReadAllBytes(path);
                }
                if (data.Length == 0) return;

                string text = Encoding.UTF8.GetString(data);
                foreach (Match m in NamespaceRx.Matches(text))
                    set.Add(m.Groups[1].Value);
            }
            catch { }
        }
    }
}
