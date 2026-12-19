using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace MCLauncher
{
    // 常见模组/光影的中文名和中文简介（内置，查不到的再走在线翻译）
    internal static class CnDict
    {
        private sealed class Entry
        {
            public string Name;
            public string Desc;
            public Entry(string name, string desc) { Name = name; Desc = desc; }
        }

        private static readonly Dictionary<string, Entry> Map = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase)
        {
            // ---- 光影 ----
            { "complementary-reimagined", new Entry("Complementary 光影·重制", "保留原版风格的顶级光影：柔和光照、体积云、水面反射，画质和性能兼顾。") },
            { "complementary-unbound", new Entry("Complementary 光影·无界", "同一作者的大胆改版：色彩和气氛更强，特效和可调项更多。") },
            { "bsl-shaders", new Entry("BSL 光影", "经典写实光影：温暖的阳光、云层和水面反光，风格柔和。") },
            { "photon-shader", new Entry("Photon 光影", "现代写实风：细腻阴影、体积光、逼真水面效果。") },
            { "solas-shader", new Entry("Solas 光影", "暖色调写实光影，色彩浓郁。") },
            { "spooklementary", new Entry("万圣节 Complementary 改版", "阴森诡异的氛围向 Complementary 光影改版。") },
            { "renderpearl", new Entry("珍珠渲染光影", "干净、性能优先的现代光影，适合中低配。") },
            { "aurora-fantasy", new Entry("极光幻想光影", "魔法幻想风：夜间发光萤火虫、闪亮极光、电影感光照和动态天气。") },
            { "emissive-trims", new Entry("发光盔甲纹饰", "让盔甲纹饰在黑暗中发光，不需要装模组。") },
            { "pixelcraft-shaders", new Entry("像素风光影", "Complementary 的像素画风改版，画面像手绘像素艺术。") },
            { "sundial-lite", new Entry("日晷轻量光影", "在画质、性能和兼容性之间取得平衡的轻量光影。") },
            { "subete-kowasu-no-nara-kuro-ni-nare-old", new Entry("Bad Apple 黑白光影", "把游戏画面渲染成黑白“Bad Apple”风格的趣味光影。") },
            { "snowstorm", new Entry("风雪光影", "冬季雪景主题的光影包。") },
            { "emissive-office-cape", new Entry("发光 Mojang 斗篷", "让 Mojang 办公室斗篷上的眼珠像游戏里那样发光。") },
            { "aurora-astral", new Entry("星界极光光影", "宇宙幻想风：会动的星界裂隙、巨大行星和银河天空。") },
            { "euphoria-patches", new Entry("Euphoria 补丁", "Complementary 光影的扩展包，增加更多可选项和特效。") },

            // ---- 性能 ----
            { "sodium", new Entry("钠 Sodium", "高性能渲染引擎，大幅提升帧率、减少微卡顿。") },
            { "iris", new Entry("Iris 光影加载器", "现代光影加载器，兼容 OptiFine 光影包。") },
            { "entityculling", new Entry("实体剔除", "异步路径追踪，隐藏看不到的方块和实体，提升帧率。") },
            { "lithium", new Entry("锂 Lithium", "游戏逻辑优化，单人和服务器都适用。") },
            { "immediatelyfast", new Entry("立即渲染加速", "加速立即模式渲染，提高帧率。") },
            { "sodium-extra", new Entry("钠：附加", "给钠补上一些不在主模组里的画面选项。") },
            { "dynamic-fps", new Entry("动态帧率", "游戏在后台、空闲或电池供电时自动降低资源占用。") },
            { "c2me-fabric", new Entry("C2ME 并发区块引擎", "提升区块加载和生成的性能。") },
            { "packet-fixer", new Entry("数据包修复", "修复数据包、NBT 和超时相关的各种问题。") },
            { "cubes-without-borders", new Entry("无边框全屏", "用无边框全屏窗口玩 Minecraft。") },
            { "rrls", new Entry("无加载界面", "资源包在后台加载，等待时还能做别的事。") },
            { "lmd", new Entry("让我消失", "调整生物消失规则来提升性能。") },
            { "ferrite-core", new Entry("FerriteCore 内存优化", "降低内存占用的优化模组。") },

            // ---- 功能 ----
            { "fabric-api", new Entry("Fabric API", "大多数 Fabric 模组的基础前置库，几乎必装。") },
            { "modmenu", new Entry("模组菜单", "在游戏里查看已安装模组列表和配置入口。") },
            { "entitytexturefeatures", new Entry("实体纹理特性 ETF", "让实体支持发光、随机、自定义贴图，类似 OptiFine。") },
            { "entity-model-features", new Entry("实体模型特性 EMF", "OptiFine 风格的自定义实体模型，支持 Fabric/Forge。") },
            { "appleskin", new Entry("苹果皮", "在界面上显示饥饿值、饱和度和食物回复量。") },
            { "reeses-sodium-options", new Entry("Reese 的钠选项界面", "钠模组的另一种设置菜单布局。") },
            { "simple-voice-chat", new Entry("简单语音聊天", "游戏内语音聊天，开箱即用。") },
            { "jade", new Entry("玉 Jade", "显示准星对着的方块、生物的信息。") },
            { "mouse-tweaks", new Entry("鼠标微调", "用鼠标按键和滚轮增强背包物品管理。") },
            { "lambdynamiclights", new Entry("Lamb 动态光源", "手持光源实时照亮周围，功能完整且性能优化。") },
            { "sound-physics-remastered", new Entry("声音物理重制", "真实的音效衰减、混响和方块隔音效果。") },
            { "yacl", new Entry("YACL 配置库", "YetAnotherConfigLib，模组配置界面的前置库。") },
            { "cloth-config", new Entry("Cloth Config API", "常用的模组配置库（前置）。") },

            // ---- 特色生存 / 冒险 ----
            { "not-enough-animations", new Entry("更多动画", "把第一人称的动作带到第三人称，动作更自然。") },
            { "3dskinlayers", new Entry("3D 皮肤外层", "把玩家皮肤外层用 3D 渲染出来。") },
            { "waystones", new Entry("传送石碑", "在石碑之间传送，也能制作传送卷轴。") },
            { "travelersbackpack", new Entry("旅行者背包", "可升级、可定制的背包。") },
            { "journeymap", new Entry("旅程地图", "实时小地图与世界地图，还支持在浏览器里看。") },
            { "make_bubbles_pop", new Entry("气泡破裂", "让气泡粒子真实地破裂并上浮到水面。") },
            { "villager-names-serilum", new Entry("村民名字", "给村民起名字或随机名字，让世界更生动。") },
            { "xaeros-minimap", new Entry("Xaero 的小地图", "显示周围地形、生物和路径点的小地图。") },
            { "xaeros-world-map", new Entry("Xaero 的世界地图", "全屏世界地图，记录走过的地形。") },
            { "xaeroplus", new Entry("Xaero 增强", "给 Xaero 世界地图/小地图加额外功能。") },
            { "biomes-o-plenty", new Entry("超多生物群系", "新增大量生物群系、树木和植物。") },
            { "terrablender", new Entry("TerraBlender 群系前置", "让多个生物群系模组共存的底层库。") },

            // ---- 科技魔法 ----
            { "forgiving-void", new Entry("仁慈虚空", "掉进虚空后还能从上方回来。") },
            { "trash-cans", new Entry("垃圾桶", "可以销毁物品、液体和能量的垃圾桶。") },
            { "moving-elevators", new Entry("移动电梯", "真正的电梯，能上下运送玩家和生物。") },
            { "chunk-loaders", new Entry("区块加载器", "让区块保持加载，可分级。") },
            { "simple-datapacks", new Entry("简单数据包", "简化数据包的安装和使用。") },
            { "create-alloyed", new Entry("合金 Alloyed", "添加青铜和钢，用熔炉制作，可用于兼容和装饰。") },
            { "grimac", new Entry("Grim 反作弊", "开源异步反作弊模组（服务器用）。") },
            { "anti-xray", new Entry("反 X 射线", "服务端反透视模组。") },
            { "simple-magnets", new Entry("简单磁铁", "吸起玩家周围的物品。") },
            { "item-collectors", new Entry("物品收集器", "自动收集指定范围内的物品。") },
        };

        public static bool TryGet(string slug, out string name, out string desc)
        {
            name = null; desc = null;
            if (string.IsNullOrEmpty(slug)) return false;
            Entry e;
            if (!Map.TryGetValue(slug, out e)) return false;
            name = e.Name;
            desc = e.Desc;
            return true;
        }
    }

    // 在线翻译（MyMemory，免费无 key）+ 本地缓存
    internal static class Translator
    {
        private static Dictionary<string, string> cache = new Dictionary<string, string>();
        private static string cachePath;
        private static bool loaded = false;

        public static void Init(string gameDir)
        {
            try
            {
                cachePath = Path.Combine(gameDir, "mcl_translate_cache.json");
                if (File.Exists(cachePath))
                {
                    var j = Engine.D(Engine.ParseJson(File.ReadAllText(cachePath)));
                    if (j != null)
                    {
                        cache = new Dictionary<string, string>();
                        foreach (var kv in j)
                            if (kv.Value != null) cache[kv.Key] = kv.Value.ToString();
                    }
                }
                loaded = true;
            }
            catch { loaded = true; }
        }

        public static async Task<string> TranslateAsync(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (!loaded) loaded = true;
            string hit;
            if (cache.TryGetValue(text, out hit)) return hit;

            string url = "https://api.mymemory.translated.net/get?q=" + Uri.EscapeDataString(text) + "&langpair=en|zh-CN";
            string raw = await Net.GetStringAsync(url).ConfigureAwait(false);
            var j = Engine.D(Engine.ParseJson(raw));
            var rd = j != null ? Engine.D(j, "responseData") : null;
            string tr = rd != null ? Engine.S(rd, "translatedText") : null;
            if (string.IsNullOrEmpty(tr) || tr.IndexOf("MYMEMORY WARNING", StringComparison.OrdinalIgnoreCase) >= 0 ||
                tr.IndexOf("QUERY LENGTH LIMIT", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new Exception("翻译服务暂不可用");

            try { tr = System.Net.WebUtility.HtmlDecode(tr); } catch { }
            cache[text] = tr;
            Save();
            return tr;
        }

        private static void Save()
        {
            try
            {
                if (!string.IsNullOrEmpty(cachePath))
                    File.WriteAllText(cachePath, Engine.Js.Serialize(cache));
            }
            catch { }
        }

        // 长文本：按行/句子切成小段逐段翻译（接口单次有长度限制）
        public static async Task<string> TranslateLongAsync(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var chunks = SplitChunks(text, 380);
            var sb = new System.Text.StringBuilder();
            foreach (string c in chunks)
            {
                if (c.Length == 0) { sb.Append("\r\n"); continue; }
                string cn;
                try { cn = await TranslateAsync(c).ConfigureAwait(false); }
                catch { cn = c; }
                sb.Append(cn).Append("\r\n");
            }
            return sb.ToString().Trim();
        }

        private static List<string> SplitChunks(string text, int max)
        {
            var list = new List<string>();
            foreach (string raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                string s = raw.Trim();
                if (s.Length == 0) { list.Add(""); continue; }
                while (s.Length > max)
                {
                    int cut = s.LastIndexOfAny(new[] { '.', '!', '?', ';', '。', '；' }, Math.Min(max - 1, s.Length - 1));
                    if (cut < max / 2) cut = max - 1;
                    list.Add(s.Substring(0, cut + 1).Trim());
                    s = s.Substring(cut + 1).Trim();
                }
                if (s.Length > 0) list.Add(s);
            }
            return list;
        }
    }
}
