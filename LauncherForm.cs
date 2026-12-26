using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MCLauncher
{
    internal sealed class LauncherForm : Form
    {
        private static readonly Color BgColor = Color.FromArgb(247, 249, 252);
        private static readonly Color PanelColor = Color.FromArgb(255, 255, 255);
        private static readonly Color PanelBorder = Color.FromArgb(200, 205, 215);
        private static readonly Color TextColor = Color.FromArgb(27, 27, 31);
        private static readonly Color MutedColor = Color.FromArgb(92, 99, 110);
        private static readonly Color InputBack = Color.FromArgb(236, 240, 247);
        private static readonly Color InputFore = Color.FromArgb(27, 27, 31);
        private static readonly Color AccentColor = Color.FromArgb(11, 87, 208);

        private static readonly string[] Tips = new string[]
        {
            "提示：版本隔离可以让每个版本有自己的存档、mods 和配置。",
            "提示：卡顿的话，去在线列表「性能」分区装 Sodium。",
            "提示：光影包要装 Iris 才能生效。",
            "提示：MOD 前记得先在 MOD 页装 Fabric 或 Forge 加载器。",
            "提示：设置里可以换壁纸和图标。",
            "提示：日志页可以过滤日志关键字。",
            "提示：存档页可以把存档备份成 zip。",
            "提示：双击在线列表里的项目可以看详情。",
            "提示：整合包会自动建一个隔离版本，省去手动配置。",
            "提示：内存别设太大，按本机内存的推荐值来就好。",
            "提示：设置里可以改 JVM 参数和窗口大小。",
            "提示：下载慢的话，设置里勾上 BMCLAPI 国内镜像。"
        };

        private readonly float scale;
        private readonly ProgressInfo progress = new ProgressInfo();
        private readonly ConcurrentQueue<string> logQueue = new ConcurrentQueue<string>();
        private readonly Timer uiTimer = new Timer();
        private Bitmap wallBmp;
        private Bitmap wallBlur;
        private Bitmap bgCache;
        private readonly Timer animTimer = new Timer();
        private string wallpaperPath = "";

        private TextBox txtName;
        private ListBox lstVersions;
        private TextBox txtVerSearch;
        private TextBox txtResW;
        private TextBox txtResH;
        private TextBox txtJvmArgs;
        private MaterialSwitch chkMirror;
        private bool mirror = false;
        private Label lblTip;
        private GlassButton btnRecheck;
        private int tipIndex = 0;
        private int tipTicks = 0;
        private readonly Dictionary<Control, int> baseTops = new Dictionary<Control, int>();
        private List<Control> slideControls;
        private int slideOffset = 0;
        private bool hwChecked = false;
        private GlassButton btnTabUpdate;
        private readonly List<Control> pageUpdate = new List<Control>();
        private GlassButton btnTabMsg;
        private readonly List<Control> pageMsg = new List<Control>();
        private GlassButton btnNavHome;
        private readonly List<Control> pageHome = new List<Control>();
        private HomeLaunchButton homeLaunch;
        private Label lblHomeHello;
        private Label lblHomeSub;
        private InstancePickerForm homePicker;
        private TextBox txtMsg;
        private ListBox lstMsgs;
        private GlassButton btnMsgSend;
        private GlassButton btnMsgRefresh;
        private GlassButton btnMsgOpen;
        private Label lblMsgInfo;
        private bool msgLoaded = false;
        private bool msgLoading = false;
        private List<BoardMessage> boardMsgs = new List<BoardMessage>();
        private Label lblUpdCur;
        private Label lblUpdInfo;
        private GlassButton btnCheckUpdate;
        private GlassButton btnOpenRepo;
        private GlassButton btnDownloadUpdate;
        private UpdateInfo lastUpdate;
        private readonly List<ThemeChip> themeChips = new List<ThemeChip>();
        private string jvmArgsText = "";
        private string reswText = "";
        private string reshText = "";
        private GlassButton btnForge;
        private GlassButton btnNavSaves;
        private ListBox lstSaves;
        private GlassButton btnSavesOpen;
        private GlassButton btnSavesBackup;
        private GlassButton btnSavesDelete;
        private GlassButton btnSavesRefresh;
        private GlassButton btnSavesImport;
        private GlassButton btnSavesScan;
        private Label lblSavesInfo;
        private readonly List<string> saveDirs = new List<string>();
        private readonly List<Control> pageSaves = new List<Control>();
        private TextBox txtLogFilter;
        private readonly List<string> logLines = new List<string>();
        private TextBox txtJava;
        private ComboBox cboMemory;
        private MaterialSwitch chkSnapshots;
        private MaterialSwitch chkIsolate;
        private bool isolated = false;
        private GlassButton btnLogin;
        private GlassButton btnLaunch;
        private AuthResult account;
        private GlassButton btnRefresh;
        private GlassButton btnBrowse;
        private GlassButton btnFolder;
        private GlassButton btnNavVersion;
        private GlassButton btnNavSettings;
        private GlassButton btnTabGeneral;
        private readonly List<Control> settingsTabs = new List<Control>();
        private GlassButton btnTabLog;
        private GlassButton btnNavSkin;
        private GlassButton btnNavMod;
        private ListBox lstMods;
        private GlassButton btnModOpen;
        private GlassButton btnModAdd;
        private GlassButton btnModToggle;
        private GlassButton btnModDelete;
        private GlassButton btnModScan;
        private GlassButton btnModRefresh;
        private Label lblModInfo;
        private GlassButton btnFabric;
        private Label lblFabricInfo;
        private bool fabricBusy = false;
        private GlassButton btnSubInstalled;
        private GlassButton btnSubOnline;
        private readonly List<Control> subInstalled = new List<Control>();
        private readonly List<Control> subOnline = new List<Control>();
        private int modTab = 0;
        private ListBox lstMr;
        private TextBox txtMrSearch;
        private GlassButton btnMrSearch;
        private GlassButton btnMrInstall;
        private Label lblMrDesc;
        private Label lblMrStatus;
        private readonly GlassButton[] mrCatButtons = new GlassButton[6];
        private readonly List<MrProject> mrItems = new List<MrProject>();
        private string mrCatType = "shader";
        private string[] mrCatCats = null;
        private int mrCatIndex = -1;
        private bool mrBusy = false;
        private bool mrLoaded = false;
        private readonly List<string> modFiles = new List<string>();
        private readonly List<Control> pageMod = new List<Control>();
        private SkinPreview skinPreview;
        private RadioButton rbClassic;
        private RadioButton rbSlim;
        private GlassButton btnSkinPick;
        private GlassButton btnSkinApply;
        private GlassButton btnSkinReset;
        private Label lblSkinStatus;
        private byte[] pendingSkinBytes;
        private bool skinBusy = false;
        private bool skinLoaded = false;
        private readonly List<Control> pageSkin = new List<Control>();
        private ProgressBar bar;
        private Label lblStatus;
        private Label lblDir;
        private Label lblDirFull;
        private Label lblWallInfo;
        private GlassButton btnWallpaper;
        private GlassButton btnWallReset;
        private Label lblIconInfo;
        private GlassButton btnIcon;
        private GlassButton btnIconReset;
        private string iconPath = "";
        private Label lblVerInfo;
        private TextBox txtLog;
        private readonly List<Control> pageVersion = new List<Control>();
        private readonly List<Control> pageSettings = new List<Control>();
        private readonly List<Control> pageLog = new List<Control>();
        private int currentPage = 0;

        private readonly List<VersionEntry> allVersions = new List<VersionEntry>();
        private readonly List<VersionEntry> shownVersions = new List<VersionEntry>();
        private string gameDir;
        private string autoJava = "";
        private string savedJava = "";
        private string savedVersion = "";
        private string savedName = "";
        private int savedMemory = 0;
        private bool savedSnapshots = false;
        private bool versionsLoaded = false;
        private bool busy = false;

        public LauncherForm()
        {
            scale = ComputeScale();
            gameDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");
            BuildUi();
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

        // ---------- 界面 ----------

        private Control AddPage(Control c, List<Control> page)
        {
            Control p = WrapField(c);
            Controls.Add(p);
            page.Add(p);
            return c;
        }

        private T AddSub<T>(T c, List<Control> group) where T : Control
        {
            Control p = WrapField(c);
            Controls.Add(p);
            group.Add(p);
            return c;
        }

        // 把 TextBox / ComboBox / ListBox 包进圆角外壳（只包一次）
        private Control WrapField(Control c)
        {
            if (c.Parent != null) return c;
            bool isList = c is ListBox;
            if (!(c is TextBox) && !(c is ComboBox) && !isList) return c;
            int px = S(isList ? 5 : 4), pt = S(isList ? 5 : 2), pb = S(isList ? 5 : 4);
            var fb = new FieldBox();
            fb.Radius = S(isList ? 10 : 6);
            fb.SetBounds(c.Left - px, c.Top - pt, c.Width + px * 2, c.Height + pt + pb);
            if (c is TextBox) ((TextBox)c).BorderStyle = BorderStyle.None;
            else if (isList) ((ListBox)c).BorderStyle = BorderStyle.None;
            fb.Controls.Add(c);
            c.Location = new Point(px, pt);
            return fb;
        }

        private void BuildUi()
        {
            Text = "HUICL启动器";
            ClientSize = new Size(S(900), S(600));
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgColor;
            ForeColor = TextColor;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // ================= 侧边栏 =================
            Controls.Add(MakeLabel("HUICL", 22, 18, 170, 28, 15f, FontStyle.Bold, TextColor));
            Controls.Add(MakeLabel("启动器", 24, 48, 170, 20, 9f, FontStyle.Regular, MutedColor));

            Controls.Add(MakeLabel("玩家名", 24, 92, 170, 20, 9f, FontStyle.Regular, MutedColor));
            txtName = MakeTextBox(24, 112, 162);
            Controls.Add(WrapField(txtName));

            btnLogin = MakeButton("微软登录", 24, 146, 162, 30);
            btnLogin.Click += BtnLogin_Click;
            Controls.Add(btnLogin);

            btnLaunch = MakeButton("启动游戏", 20, 206, 170, 54);
            btnLaunch.Accent = true;
            btnLaunch.Pulse = true;
            btnLaunch.Font = new Font("Microsoft YaHei UI", 12.5f, FontStyle.Bold);
            btnLaunch.Click += BtnLaunch_Click;
            Controls.Add(btnLaunch);

            btnNavHome = MakeButton("主页", 24, 270, 162, 28);
            btnNavHome.Click += delegate { ShowPage(9); };
            Controls.Add(btnNavHome);

            btnNavVersion = MakeButton("版本", 24, 300, 162, 28);
            btnNavVersion.Click += delegate { ShowPage(0); };
            Controls.Add(btnNavVersion);

            btnNavSkin = MakeButton("皮肤", 24, 330, 162, 28);
            btnNavSkin.Click += delegate { ShowPage(3); };
            Controls.Add(btnNavSkin);

            btnNavMod = MakeButton("MOD", 24, 360, 162, 28);
            btnNavMod.Click += delegate { ShowPage(4); };
            Controls.Add(btnNavMod);

            btnNavSaves = MakeButton("存档", 24, 390, 162, 28);
            btnNavSaves.Click += delegate { ShowPage(6); };
            Controls.Add(btnNavSaves);

            btnNavSettings = MakeButton("设置", 24, 502, 162, 28);
            btnNavSettings.Click += delegate { ShowPage(1); };
            Controls.Add(btnNavSettings);

            // 设置页的子标签：常规 / 日志 / 更新 / 留言
            btnTabGeneral = MakeButton("常规", 564, 20, 76, 28);
            btnTabGeneral.Click += delegate { ShowPage(1); };
            Controls.Add(btnTabGeneral);
            btnTabGeneral.BringToFront();
            settingsTabs.Add(btnTabGeneral);
            btnTabLog = MakeButton("日志", 644, 20, 76, 28);
            btnTabLog.Click += delegate { ShowPage(2); };
            Controls.Add(btnTabLog);
            btnTabLog.BringToFront();
            settingsTabs.Add(btnTabLog);
            btnTabUpdate = MakeButton("更新", 724, 20, 76, 28);
            btnTabUpdate.Click += delegate { ShowPage(7); };
            Controls.Add(btnTabUpdate);
            btnTabUpdate.BringToFront();
            settingsTabs.Add(btnTabUpdate);
            btnTabMsg = MakeButton("留言", 804, 20, 76, 28);
            btnTabMsg.Click += delegate { ShowPage(8); };
            Controls.Add(btnTabMsg);
            btnTabMsg.BringToFront();
            settingsTabs.Add(btnTabMsg);

            lblDir = MakeLabel("", 24, 546, 162, 40, 8.5f, FontStyle.Regular, MutedColor);
            lblDir.AutoEllipsis = true;
            Controls.Add(lblDir);

            // ================= 主页（类似 HMCL 开始界面的右边） =================
            AddPage(MakeLabel("主页", 232, 24, 400, 34, 15f, FontStyle.Bold, TextColor), pageHome);
            lblHomeHello = MakeLabel("欢迎回来", 234, 76, 640, 30, 12f, FontStyle.Bold, TextColor);
            AddPage(lblHomeHello, pageHome);
            lblHomeSub = MakeLabel("", 234, 114, 642, 22, 9.5f, FontStyle.Regular, MutedColor);
            lblHomeSub.AutoEllipsis = true;
            AddPage(lblHomeSub, pageHome);
            AddPage(MakeLabel("在「版本」里选择实例，点右下角的按钮开始游戏。", 234, 148, 642, 22, 9f, FontStyle.Regular, MutedColor), pageHome);

            homeLaunch = new HomeLaunchButton();
            homeLaunch.SetBounds(S(600), S(392), S(280), S(66));
            homeLaunch.LaunchClicked += BtnLaunch_Click;
            homeLaunch.MenuClicked += ShowHomeInstanceMenu;
            AddPage(homeLaunch, pageHome);


            // ================= 版本页 =================
            AddPage(MakeLabel("版本", 232, 24, 400, 34, 15f, FontStyle.Bold, TextColor), pageVersion);
            AddPage(MakeLabel("选一个版本，缺的文件会自动下载。", 234, 62, 640, 20, 9f, FontStyle.Regular, MutedColor), pageVersion);

            chkSnapshots = new MaterialSwitch
            {
                Text = "显示快照版本",
                BackColor = Color.Transparent,
                ForeColor = MutedColor
            };
            chkSnapshots.SetBounds(S(234), S(92), S(160), S(22));
            chkSnapshots.CheckedChanged += OnSnapshotsChanged;
            AddPage(chkSnapshots, pageVersion);

            txtVerSearch = MakeTextBox(412, 90, 300);
            txtVerSearch.TextChanged += delegate { FillVersionCombo(GetSelectedVersion()); };
            AddPage(txtVerSearch, pageVersion);

            btnRefresh = MakeButton("刷新", 760, 88, 120, 30);
            btnRefresh.Click += BtnRefresh_Click;
            AddPage(btnRefresh, pageVersion);

            lstVersions = new NiceListBox
            {
                BackColor = InputBack,
                ForeColor = InputFore,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Microsoft YaHei UI", 10f),
                IntegralHeight = false
            };
            lstVersions.SetBounds(S(232), S(122), S(648), S(356));
            lstVersions.SelectedIndexChanged += delegate { UpdateVersionInfo(); };
            AddPage(lstVersions, pageVersion);

            lblVerInfo = MakeLabel("", 234, 486, 644, 22, 9f, FontStyle.Regular, MutedColor);
            AddPage(lblVerInfo, pageVersion);

            // ================= 设置页 =================
            AddPage(MakeLabel("设置", 232, 24, 300, 34, 15f, FontStyle.Bold, TextColor), pageSettings);

            AddPage(MakeLabel("Java 路径（留空自动检测）", 234, 78, 640, 20, 9f, FontStyle.Regular, MutedColor), pageSettings);
            txtJava = MakeTextBox(234, 100, 486);
            AddPage(txtJava, pageSettings);
            btnBrowse = MakeButton("浏览…", 732, 98, 148, 30);
            btnBrowse.Click += BtnBrowse_Click;
            AddPage(btnBrowse, pageSettings);

            AddPage(MakeLabel("内存", 234, 140, 120, 20, 9f, FontStyle.Regular, MutedColor), pageSettings);
            cboMemory = MakeCombo(234, 160, 120);
            AddPage(cboMemory, pageSettings);
            AddPage(MakeLabel("MB", 364, 164, 48, 22, 9f, FontStyle.Regular, MutedColor), pageSettings);

            AddPage(MakeLabel("窗口大小", 430, 140, 300, 20, 9f, FontStyle.Regular, MutedColor), pageSettings);
            txtResW = MakeTextBox(430, 160, 90);
            AddPage(txtResW, pageSettings);
            AddPage(MakeLabel("×", 524, 164, 20, 22, 10f, FontStyle.Regular, MutedColor), pageSettings);
            txtResH = MakeTextBox(548, 160, 90);
            AddPage(txtResH, pageSettings);

            AddPage(MakeLabel("JVM 参数（空格分隔）", 234, 196, 400, 20, 9f, FontStyle.Regular, MutedColor), pageSettings);
            txtJvmArgs = MakeTextBox(234, 218, 646);
            AddPage(txtJvmArgs, pageSettings);

            AddPage(MakeLabel("游戏目录", 234, 254, 120, 20, 9f, FontStyle.Regular, MutedColor), pageSettings);
            Label dirFull = MakeLabel("", 234, 276, 646, 20, 9f, FontStyle.Regular, MutedColor);
            dirFull.AutoEllipsis = true;
            AddPage(dirFull, pageSettings);
            lblDirFull = dirFull;

            chkIsolate = new MaterialSwitch
            {
                Text = "版本隔离（各版本存档 / mods 独立）",
                BackColor = Color.Transparent,
                ForeColor = MutedColor
            };
            chkIsolate.SetBounds(S(234), S(304), S(480), S(24));
            chkIsolate.CheckedChanged += delegate { isolated = chkIsolate.Checked; try { SaveSettings(); } catch { } };
            AddPage(chkIsolate, pageSettings);

            btnFolder = MakeButton("打开游戏目录", 734, 302, 148, 30);
            btnFolder.Click += BtnFolder_Click;
            AddPage(btnFolder, pageSettings);

            AddPage(MakeLabel("主题色", 430, 252, 84, 20, 9f, FontStyle.Regular, MutedColor), pageSettings);
            for (int i = 0; i < Theme.Names.Length; i++)
            {
                var chip = new ThemeChip { Index = i, Selected = (i == Theme.Index) };
                chip.SetBounds(S(530 + 52 * i), S(248), S(28), S(28));
                int idx = i;
                chip.Click += delegate { SetTheme(idx); };
                AddPage(chip, pageSettings);
                themeChips.Add(chip);
            }

            chkMirror = new MaterialSwitch
            {
                Text = "使用 BMCLAPI 镜像（更快）",
                BackColor = Color.Transparent,
                ForeColor = MutedColor
            };
            chkMirror.SetBounds(S(234), S(334), S(600), S(24));
            chkMirror.CheckedChanged += delegate { mirror = chkMirror.Checked; Engine.UseMirror = mirror; try { SaveSettings(); } catch { } };
            AddPage(chkMirror, pageSettings);

            AddPage(MakeLabel("壁纸", 234, 366, 120, 20, 9f, FontStyle.Regular, MutedColor), pageSettings);
            lblWallInfo = MakeLabel("", 234, 388, 420, 22, 9f, FontStyle.Regular, MutedColor);
            lblWallInfo.AutoEllipsis = true;
            AddPage(lblWallInfo, pageSettings);
            btnWallpaper = MakeButton("选择图片…", 660, 382, 110, 30);
            btnWallpaper.Click += BtnWallpaper_Click;
            AddPage(btnWallpaper, pageSettings);
            btnWallReset = MakeButton("恢复默认", 780, 382, 100, 30);
            btnWallReset.Click += BtnWallReset_Click;
            AddPage(btnWallReset, pageSettings);

            AddPage(MakeLabel("图标", 234, 424, 120, 20, 9f, FontStyle.Regular, MutedColor), pageSettings);
            lblIconInfo = MakeLabel("", 234, 446, 420, 22, 9f, FontStyle.Regular, MutedColor);
            lblIconInfo.AutoEllipsis = true;
            AddPage(lblIconInfo, pageSettings);
            btnIcon = MakeButton("选择图标…", 660, 440, 110, 30);
            btnIcon.Click += BtnIcon_Click;
            AddPage(btnIcon, pageSettings);
            btnIconReset = MakeButton("恢复默认", 780, 440, 100, 30);
            btnIconReset.Click += BtnIconReset_Click;
            AddPage(btnIconReset, pageSettings);

            btnRecheck = MakeButton("重新检测电脑", 700, 478, 180, 30);
            btnRecheck.Click += delegate { ShowHardwareReport(); };
            AddPage(btnRecheck, pageSettings);

            AddPage(MakeLabel("关于", 234, 470, 120, 18, 8.5f, FontStyle.Regular, MutedColor), pageSettings);
            AddPage(MakeLabel("HUICL启动器 v1.7.0  ·  作者：Longzhisheng", 234, 488, 450, 22, 9.5f, FontStyle.Regular, TextColor), pageSettings);
            // ================= 日志页 =================
            AddPage(MakeLabel("日志", 232, 24, 300, 34, 15f, FontStyle.Bold, TextColor), pageLog);
            txtLogFilter = MakeTextBox(234, 64, 420);
            txtLogFilter.TextChanged += delegate { RebuildLogView(); };
            AddPage(txtLogFilter, pageLog);
            AddPage(MakeLabel("过滤日志关键字", 664, 68, 300, 22, 9f, FontStyle.Regular, MutedColor), pageLog);
            txtLog = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                WordWrap = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = InputBack,
                ForeColor = Color.FromArgb(52, 60, 74),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9f)
            };
            txtLog.SetBounds(S(232), S(100), S(648), S(398));
            AddPage(txtLog, pageLog);

            // ================= 皮肤页 =================
            AddPage(MakeLabel("皮肤", 232, 24, 400, 34, 15f, FontStyle.Bold, TextColor), pageSkin);

            skinPreview = new SkinPreview();
            skinPreview.SetBounds(S(234), S(76), S(232), S(386));
            AddPage(skinPreview, pageSkin);

            AddPage(MakeLabel("模型", 494, 86, 200, 20, 9f, FontStyle.Regular, MutedColor), pageSkin);
            rbClassic = new RadioButton
            {
                Text = "经典（Steve，4 像素手臂）",
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = TextColor,
                Font = new Font("Microsoft YaHei UI", 9.5f)
            };
            rbClassic.SetBounds(S(494), S(112), S(384), S(24));
            rbClassic.Checked = true;
            AddPage(rbClassic, pageSkin);

            rbSlim = new RadioButton
            {
                Text = "纤细（Alex，3 像素手臂）",
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = TextColor,
                Font = new Font("Microsoft YaHei UI", 9.5f)
            };
            rbSlim.SetBounds(S(494), S(140), S(384), S(24));
            AddPage(rbSlim, pageSkin);

            btnSkinPick = MakeButton("选择皮肤图片…", 494, 190, 220, 36);
            btnSkinPick.Click += BtnSkinPick_Click;
            AddPage(btnSkinPick, pageSkin);
            btnSkinApply = MakeButton("应用到账号", 494, 236, 220, 36);
            btnSkinApply.Click += BtnSkinApply_Click;
            AddPage(btnSkinApply, pageSkin);
            btnSkinReset = MakeButton("恢复默认皮肤", 494, 282, 220, 36);
            btnSkinReset.Click += BtnSkinReset_Click;
            AddPage(btnSkinReset, pageSkin);

            lblSkinStatus = MakeLabel("", 494, 336, 386, 70, 9f, FontStyle.Regular, MutedColor);
            AddPage(lblSkinStatus, pageSkin);

            AddPage(MakeLabel("皮肤是 64×64 的 PNG。读取当前皮肤、上传皮肤都需要先用微软账号登录。", 234, 474, 640, 20, 8.5f, FontStyle.Regular, MutedColor), pageSkin);

            // ================= MOD 页（已安装 + 在线列表 合并） =================
            AddPage(MakeLabel("MOD", 232, 24, 400, 34, 15f, FontStyle.Bold, TextColor), pageMod);

            btnSubInstalled = MakeButton("已安装", 232, 62, 150, 32);
            btnSubInstalled.Click += delegate { ShowModTab(0); };
            AddPage(btnSubInstalled, pageMod);
            btnSubOnline = MakeButton("在线列表", 392, 62, 150, 32);
            btnSubOnline.Click += delegate { ShowModTab(1); };
            AddPage(btnSubOnline, pageMod);

            // ---- 已安装子页 ----
            AddSub(btnFabric = MakeButton("一键安装 Fabric 加载器", 234, 106, 210, 34), subInstalled);
            btnFabric.Click += BtnFabric_Click;
            AddSub(btnForge = MakeButton("一键安装 Forge", 452, 106, 170, 34), subInstalled);
            btnForge.Click += BtnForge_Click;
            lblFabricInfo = MakeLabel("", 630, 112, 252, 22, 8.5f, FontStyle.Regular, MutedColor);
            lblFabricInfo.AutoEllipsis = true;
            AddSub(lblFabricInfo, subInstalled);

            AddSub(btnModOpen = MakeButton("打开文件夹", 234, 150, 160, 34), subInstalled);
            btnModOpen.Click += BtnModOpen_Click;
            AddSub(btnModAdd = MakeButton("添加 MOD…", 402, 150, 130, 34), subInstalled);
            btnModAdd.Click += BtnModAdd_Click;
            AddSub(btnModScan = MakeButton("扫描电脑", 540, 150, 120, 34), subInstalled);
            btnModScan.Click += BtnModScan_Click;
            AddSub(btnModToggle = MakeButton("启用 / 禁用", 668, 150, 120, 34), subInstalled);
            btnModToggle.Click += BtnModToggle_Click;
            AddSub(btnModDelete = MakeButton("删除所选", 796, 150, 82, 34), subInstalled);
            btnModDelete.Click += BtnModDelete_Click;

            lstMods = new NiceListBox
            {
                BackColor = InputBack,
                ForeColor = InputFore,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Microsoft YaHei UI", 10f),
                IntegralHeight = false
            };
            lstMods.SetBounds(S(234), S(192), S(644), S(244));
            AddSub(lstMods, subInstalled);

            AddSub(lblModInfo = MakeLabel("", 234, 444, 520, 22, 9f, FontStyle.Regular, MutedColor), subInstalled);
            AddSub(btnModRefresh = MakeButton("刷新", 770, 438, 108, 30), subInstalled);
            btnModRefresh.Click += BtnModRefresh_Click;

            // ---- 在线列表子页 ----
            string[] catNames = { "光影", "功能", "特色生存", "性能", "科技魔法", "整合包" };
            for (int i = 0; i < catNames.Length; i++)
            {
                int idx = i;
                var b = MakeButton(catNames[i], 234 + 108 * i, 104, 104, 32);
                b.Click += delegate { MrSelectCategory(idx); };
                mrCatButtons[i] = b;
                AddSub(b, subOnline);
            }

            AddSub(txtMrSearch = MakeTextBox(234, 146, 420), subOnline);
            AddSub(btnMrSearch = MakeButton("搜索", 662, 144, 110, 30), subOnline);
            btnMrSearch.Click += BtnMrSearch_Click;

            lstMr = new NiceListBox
            {
                BackColor = InputBack,
                ForeColor = InputFore,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Microsoft YaHei UI", 10f),
                IntegralHeight = false
            };
            lstMr.SetBounds(S(234), S(182), S(644), S(244));
            lstMr.SelectedIndexChanged += delegate { UpdateMrDesc(); };
            lstMr.DoubleClick += delegate { OpenMrDetail(); };
            AddSub(lstMr, subOnline);

            AddSub(lblMrDesc = MakeLabel("", 234, 434, 520, 40, 9f, FontStyle.Regular, MutedColor), subOnline);
            AddSub(btnMrInstall = MakeButton("安装所选", 770, 434, 108, 34), subOnline);
            btnMrInstall.Click += BtnMrInstall_Click;

            AddSub(lblMrStatus = MakeLabel("", 234, 480, 644, 20, 9f, FontStyle.Regular, MutedColor), subOnline);
            // ================= 存档页 =================
            AddPage(MakeLabel("存档", 232, 24, 400, 34, 15f, FontStyle.Bold, TextColor), pageSaves);
            AddPage(MakeLabel("当前版本的 saves 文件夹（版本隔离开启时是版本自己的）。", 234, 62, 646, 20, 9f, FontStyle.Regular, MutedColor), pageSaves);

            btnSavesOpen = MakeButton("打开文件夹", 234, 96, 110, 34);
            btnSavesOpen.Click += BtnSavesOpen_Click;
            AddPage(btnSavesOpen, pageSaves);
            btnSavesBackup = MakeButton("备份所选", 352, 96, 100, 34);
            btnSavesBackup.Click += BtnSavesBackup_Click;
            AddPage(btnSavesBackup, pageSaves);
            btnSavesDelete = MakeButton("删除所选", 460, 96, 100, 34);
            btnSavesDelete.Click += BtnSavesDelete_Click;
            AddPage(btnSavesDelete, pageSaves);
            btnSavesImport = MakeButton("导入存档…", 568, 96, 110, 34);
            btnSavesImport.Click += BtnSavesImport_Click;
            AddPage(btnSavesImport, pageSaves);
            btnSavesScan = MakeButton("扫描电脑", 686, 96, 110, 34);
            btnSavesScan.Click += BtnSavesScan_Click;
            AddPage(btnSavesScan, pageSaves);
            btnSavesRefresh = MakeButton("刷新", 804, 96, 70, 34);
            btnSavesRefresh.Click += BtnSavesRefresh_Click;
            AddPage(btnSavesRefresh, pageSaves);

            lstSaves = new NiceListBox
            {
                BackColor = InputBack,
                ForeColor = InputFore,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Microsoft YaHei UI", 10f),
                IntegralHeight = false
            };
            lstSaves.SetBounds(S(234), S(140), S(634), S(320));
            AddPage(lstSaves, pageSaves);

            lblSavesInfo = MakeLabel("", 234, 468, 640, 22, 9f, FontStyle.Regular, MutedColor);
            lblSavesInfo.AutoEllipsis = true;
            AddPage(lblSavesInfo, pageSaves);
            // ================= 更新页（更新渠道：GitHub） =================
            AddPage(MakeLabel("更新", 232, 24, 300, 34, 15f, FontStyle.Bold, TextColor), pageUpdate);
            AddPage(MakeLabel("更新渠道：GitHub（Longzhishengmc/huicl-launcher）", 234, 62, 646, 20, 9f, FontStyle.Regular, MutedColor), pageUpdate);
            lblUpdCur = MakeLabel("当前版本：v" + Updater.CurrentVersion, 234, 92, 400, 22, 9.5f, FontStyle.Regular, TextColor);
            AddPage(lblUpdCur, pageUpdate);

            btnCheckUpdate = MakeButton("检查更新", 234, 124, 160, 34);
            btnCheckUpdate.Click += BtnCheckUpdate_Click;
            AddPage(btnCheckUpdate, pageUpdate);
            btnOpenRepo = MakeButton("打开 GitHub 页面", 406, 124, 180, 34);
            btnOpenRepo.Click += BtnOpenRepo_Click;
            AddPage(btnOpenRepo, pageUpdate);

            lblUpdInfo = MakeLabel("点「检查更新」看看 GitHub 上有没有新版本。", 234, 176, 646, 220, 9.5f, FontStyle.Regular, TextColor);
            lblUpdInfo.AutoEllipsis = true;
            AddPage(lblUpdInfo, pageUpdate);

            btnDownloadUpdate = MakeButton("下载并更新", 234, 410, 200, 36);
            btnDownloadUpdate.Accent = true;
            btnDownloadUpdate.Enabled = false;
            btnDownloadUpdate.Click += BtnDownloadUpdate_Click;
            AddPage(btnDownloadUpdate, pageUpdate);

            // ================= 留言板 =================
            AddPage(MakeLabel("留言板", 232, 24, 300, 34, 15f, FontStyle.Bold, TextColor), pageMsg);
            AddPage(MakeLabel("留言写在 GitHub 的 Issues 里，作者能看到；也可以看到别人的留言。", 234, 62, 646, 20, 9f, FontStyle.Regular, MutedColor), pageMsg);
            AddPage(MakeLabel("留言内容", 234, 92, 400, 20, 9f, FontStyle.Regular, MutedColor), pageMsg);
            txtMsg = new TextBox
            {
                BackColor = InputBack,
                ForeColor = InputFore,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Microsoft YaHei UI", 9.5f),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                AcceptsReturn = true
            };
            txtMsg.SetBounds(S(234), S(114), S(644), S(106));
            AddPage(txtMsg, pageMsg);

            btnMsgSend = MakeButton("发布留言", 234, 230, 130, 34);
            btnMsgSend.Accent = true;
            btnMsgSend.Click += BtnMsgSend_Click;
            AddPage(btnMsgSend, pageMsg);
            btnMsgRefresh = MakeButton("刷新留言", 374, 230, 120, 34);
            btnMsgRefresh.Click += BtnMsgRefresh_Click;
            AddPage(btnMsgRefresh, pageMsg);
            btnMsgOpen = MakeButton("在浏览器打开留言板", 504, 230, 190, 34);
            btnMsgOpen.Click += BtnMsgOpen_Click;
            AddPage(btnMsgOpen, pageMsg);

            AddPage(MakeLabel("最近留言（双击一条在浏览器里打开）", 234, 274, 646, 20, 9f, FontStyle.Regular, MutedColor), pageMsg);
            lstMsgs = new NiceListBox
            {
                BackColor = InputBack,
                ForeColor = InputFore,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Microsoft YaHei UI", 10f),
                IntegralHeight = false
            };
            lstMsgs.SetBounds(S(234), S(298), S(644), S(172));
            lstMsgs.DoubleClick += LstMsgs_DoubleClick;
            AddPage(lstMsgs, pageMsg);

            lblMsgInfo = MakeLabel("点「刷新留言」读取留言，双击一条在浏览器里打开。", 234, 476, 646, 24, 9f, FontStyle.Regular, MutedColor);
            lblMsgInfo.AutoEllipsis = true;
            AddPage(lblMsgInfo, pageMsg);

            // ================= 底部进度（所有页共用） =================
            bar = new ProgressBar();
            bar.SetBounds(S(232), S(512), S(648), S(12));
            bar.Style = ProgressBarStyle.Continuous;
            Controls.Add(bar);

            lblStatus = MakeLabel("就绪", 232, 532, 648, 22, 9.5f, FontStyle.Regular, MutedColor);
            Controls.Add(lblStatus);

            lblTip = MakeLabel(Tips[0], 480, 558, 400, 36, 8.5f, FontStyle.Regular, MutedColor);
            lblTip.TextAlign = ContentAlignment.MiddleRight;
            Controls.Add(lblTip);

            ShowPage(9);
        }

        private void ShowPage(int page)
        {
            currentPage = page;
            foreach (Control c in pageHome) c.Visible = (page == 9);
            foreach (Control c in pageVersion) c.Visible = (page == 0);
            foreach (Control c in pageSettings) c.Visible = (page == 1);
            foreach (Control c in pageLog) c.Visible = (page == 2);
            foreach (Control c in pageSkin) c.Visible = (page == 3);
            foreach (Control c in pageMod) c.Visible = (page == 4);
            foreach (Control c in pageSaves) c.Visible = (page == 6);
            foreach (Control c in pageUpdate) c.Visible = (page == 7);
            foreach (Control c in pageMsg) c.Visible = (page == 8);
            bool inSettings = (page == 1 || page == 2 || page == 7 || page == 8);
            foreach (Control c in settingsTabs) c.Visible = inSettings;
            if (page != 4)
            {
                // 离开 MOD 页时，把两个子页面的控件也藏起来（它们不在 pageMod 里）
                foreach (Control c in subInstalled) c.Visible = false;
                foreach (Control c in subOnline) c.Visible = false;
            }

            btnNavHome.Selected = (page == 9);
            btnNavVersion.Selected = (page == 0);
            btnNavSettings.Selected = inSettings;
            btnTabGeneral.Selected = (page == 1);
            btnTabLog.Selected = (page == 2);
            btnTabUpdate.Selected = (page == 7);
            btnTabMsg.Selected = (page == 8);
            btnNavSkin.Selected = (page == 3);
            btnNavMod.Selected = (page == 4);
            btnNavSaves.Selected = (page == 6);
            btnNavHome.Invalidate();
            btnNavVersion.Invalidate();
            btnNavSettings.Invalidate();
            btnTabGeneral.Invalidate();
            btnTabLog.Invalidate();
            btnTabUpdate.Invalidate();
            btnTabMsg.Invalidate();
            btnNavSkin.Invalidate();
            btnNavMod.Invalidate();
            btnNavSaves.Invalidate();

            Invalidate(true);

            if (page == 3 && !skinLoaded && account != null)
            {
                skinLoaded = true;
                RefreshSkinAsync();
            }
            if (page == 4) ShowModTab(modTab);
            if (page == 6) RefreshSavesList();
            if (page == 8 && !msgLoaded) { msgLoaded = true; LoadMsgsAsync(); }
            if (page == 9) { homeGreet = null; UpdateHomeUi(); }
            BeginSlide(page);
        }

        // 换页时内容轻轻滑入
        private void BeginSlide(int page)
        {
            List<Control> list = null;
            switch (page)
            {
                case 0: list = pageVersion; break;
                case 1: list = pageSettings; break;
                case 2: list = pageLog; break;
                case 3: list = pageSkin; break;
                case 4: list = pageMod; break;
                case 6: list = pageSaves; break;
                case 7: list = pageUpdate; break;
                case 8: list = pageMsg; break;
                case 9: list = pageHome; break;
            }
            if (list == null) { slideControls = null; return; }
            var all = new List<Control>(list);
            if (page == 4) all.AddRange(modTab == 0 ? subInstalled : subOnline);
            slideControls = all;
            slideOffset = Math.Max(6, (int)(22 * scale));
            foreach (Control c in slideControls)
            {
                int top;
                if (!baseTops.TryGetValue(c, out top)) { top = c.Top; baseTops[c] = top; }
                c.Top = top + slideOffset;
            }
        }

        private void StepSlide()
        {
            if (slideControls == null) return;
            slideOffset -= Math.Max(1, (int)(2 * scale));
            if (slideOffset <= 0)
            {
                foreach (Control c in slideControls) { int top; if (baseTops.TryGetValue(c, out top)) c.Top = top; }
                slideControls = null;
                slideOffset = 0;
                return;
            }
            foreach (Control c in slideControls)
            {
                int top;
                if (baseTops.TryGetValue(c, out top)) c.Top = top + slideOffset;
            }
        }

        // ---------- 存档 ----------

        private void RefreshSavesList()
        {
            try
            {
                string dir = Path.Combine(EffectiveGameDir(), "saves");
                Directory.CreateDirectory(dir);
                saveDirs.Clear();
                lstSaves.BeginUpdate();
                lstSaves.Items.Clear();
                List<string> dirs = new List<string>(Directory.GetDirectories(dir));
                dirs.Sort(StringComparer.OrdinalIgnoreCase);
                foreach (string d in dirs)
                {
                    string name = Path.GetFileName(d);
                    saveDirs.Add(d);
                    lstSaves.Items.Add(name + "    ·    " + Directory.GetLastWriteTime(d).ToString("yyyy-MM-dd HH:mm"));
                }
                lstSaves.EndUpdate();
                lblSavesInfo.Text = "共 " + dirs.Count + " 个存档  ·  " + dir;
            }
            catch (Exception ex) { lblSavesInfo.Text = "读取存档失败：" + ex.Message; }
        }

        private string GetSelectedSave()
        {
            int i = lstSaves.SelectedIndex;
            if (i < 0 || i >= saveDirs.Count) return null;
            return saveDirs[i];
        }

        private void BtnSavesRefresh_Click(object sender, EventArgs e) { RefreshSavesList(); }

        private void BtnSavesOpen_Click(object sender, EventArgs e)
        {
            try
            {
                string dir = Path.Combine(EffectiveGameDir(), "saves");
                Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch { }
        }

        private async void BtnSavesBackup_Click(object sender, EventArgs e)
        {
            string src = GetSelectedSave();
            if (src == null)
            {
                MessageBox.Show(this, "先在列表里选一个存档。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                string name = Path.GetFileName(src);
                string bdir = Path.Combine(gameDir, "backups");
                Directory.CreateDirectory(bdir);
                string zip = Path.Combine(bdir, name + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".zip");
                string srcCopy = src;
                await Task.Run(() => System.IO.Compression.ZipFile.CreateFromDirectory(srcCopy, zip));
                AddLog("已备份存档：" + zip);
                MessageBox.Show(this, "已备份到：\n" + zip, "备份完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "备份失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void BtnSavesImport_Click(object sender, EventArgs e)
        {
            string src;
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "导入存档（选择 .zip 压缩包，或存档文件夹里的 level.dat）";
                dlg.Filter = "存档压缩包 / level.dat|*.zip;level.dat|所有文件|*.*";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                src = dlg.FileName;
            }

            string savesDir = Path.Combine(EffectiveGameDir(), "saves");
            string newDir;
            try { newDir = await Task.Run(() => SaveImporter.Import(src, savesDir)); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "导入失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            AddLog("已导入存档：" + newDir);
            RefreshSavesList();
            SelectSaveInList(newDir);
            lblSavesInfo.Text = "已导入：" + Path.GetFileName(newDir) + "，正在检查有没有模组…";
            await CheckModsForSavesAsync(new List<string> { newDir });
        }

        private void SelectSaveInList(string dir)
        {
            for (int i = 0; i < saveDirs.Count; i++)
                if (string.Equals(saveDirs[i], dir, StringComparison.OrdinalIgnoreCase)) { lstSaves.SelectedIndex = i; return; }
        }

        private async void BtnSavesScan_Click(object sender, EventArgs e)
        {
            List<string> picks;
            using (var f = new SaveScanForm())
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                picks = f.SelectedSaves;
            }
            if (picks == null || picks.Count == 0) return;

            string savesDir = Path.Combine(EffectiveGameDir(), "saves");
            var imported = new List<string>();
            int failed = 0;
            foreach (string s in picks)
            {
                try
                {
                    string sp = s;
                    imported.Add(await Task.Run(() => SaveImporter.Import(sp, savesDir)));
                }
                catch { failed++; }
            }
            RefreshSavesList();
            if (imported.Count > 0) SelectSaveInList(imported[imported.Count - 1]);
            AddLog("扫描电脑并导入存档：" + imported.Count + " 个" + (failed > 0 ? "，失败 " + failed + " 个" : ""));
            if (imported.Count == 0)
            {
                MessageBox.Show(this, "这些存档都没能导入。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            lblSavesInfo.Text = "已导入 " + imported.Count + " 个存档，正在检查有没有模组…";
            await CheckModsForSavesAsync(imported);
        }

        private async Task CheckModsForSavesAsync(List<string> worldDirs)
        {
            var nsAll = new List<string>();
            foreach (string d in worldDirs)
            {
                List<string> ns;
                try { ns = await Task.Run(() => SaveImporter.DetectModNamespaces(d)); }
                catch { ns = new List<string>(); }
                foreach (string n in ns)
                {
                    bool dup = false;
                    foreach (string x in nsAll) if (string.Equals(x, n, StringComparison.OrdinalIgnoreCase)) dup = true;
                    if (!dup) nsAll.Add(n);
                }
            }
            if (nsAll.Count == 0)
            {
                lblSavesInfo.Text = "存档已导入，没发现模组痕迹。";
                return;
            }

            string baseVer = GetBaseMcVersion();
            var found = new List<MrProject>();
            foreach (string ns in nsAll)
            {
                MrProject hit = null;
                try { hit = await Modrinth.FindModByNamespaceAsync(ns, baseVer ?? ""); } catch { }
                if (hit == null) continue;
                bool dup = false;
                foreach (MrProject x in found) if (x.Id == hit.Id) dup = true;
                if (!dup) found.Add(hit);
            }

            if (found.Count == 0)
            {
                lblSavesInfo.Text = "发现这些模组命名空间，但没在 Modrinth 上认出来：" + string.Join("、", nsAll.ToArray());
                return;
            }

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("这个存档可能用到了下面这些模组：");
            foreach (MrProject pr in found) sb.AppendLine("  · " + pr.Title + "（" + pr.Slug + "）");
            sb.AppendLine();
            sb.AppendLine("要现在自动安装这些模组吗？");
            sb.AppendLine("（装到当前版本的 mods 文件夹，会自动补依赖）");
            if (MessageBox.Show(this, sb.ToString(), "检测到存档里的模组", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            lblSavesInfo.Text = "正在安装 " + found.Count + " 个模组…";
            int ok = 0;
            foreach (MrProject pr in found)
            {
                try
                {
                    string pid = pr.Id;
                    await Task.Run(() => Modrinth.InstallAsync(pid, "mod", baseVer, EffectiveGameDir(), AddLog));
                    ok++;
                }
                catch (Exception ex) { AddLog("安装失败：" + pr.Title + " — " + ex.Message); }
            }
            lblSavesInfo.Text = "已安装 " + ok + " 个模组（检测到 " + found.Count + " 个）";
            MessageBox.Show(this, "已安装 " + ok + " 个模组。", "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnSavesDelete_Click(object sender, EventArgs e)
        {
            string src = GetSelectedSave();
            if (src == null)
            {
                MessageBox.Show(this, "先在列表里选一个存档。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show(this, "确定要删除这个存档吗？删除后找不回来。\n" + Path.GetFileName(src), "删除存档",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                Directory.Delete(src, true);
                RefreshSavesList();
                AddLog("已删除存档：" + Path.GetFileName(src));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "删除失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowModTab(int tab)
        {
            modTab = tab;
            foreach (Control c in subInstalled) c.Visible = (tab == 0);
            foreach (Control c in subOnline) c.Visible = (tab == 1);
            if (btnSubInstalled != null) { btnSubInstalled.Selected = (tab == 0); btnSubInstalled.Invalidate(); }
            if (btnSubOnline != null) { btnSubOnline.Selected = (tab == 1); btnSubOnline.Invalidate(); }

            if (tab == 0) RefreshModList();
            else if (!mrLoaded) { mrLoaded = true; MrSelectCategory(0); }
            Invalidate(true);
        }

        // ---------- MOD 列表（Modrinth） ----------

        private string GetBaseMcVersion()
        {
            string cur = GetSelectedVersion();
            if (string.IsNullOrEmpty(cur)) return null;
            try
            {
                for (int i = 0; i < 5; i++)
                {
                    string p = Path.Combine(gameDir, "versions", cur, cur + ".json");
                    if (!File.Exists(p)) break;
                    var j = Engine.D(Engine.ParseJson(File.ReadAllText(p)));
                    string inh = Engine.S(j, "inheritsFrom");
                    if (string.IsNullOrEmpty(inh)) break;
                    cur = inh;
                }
            }
            catch { }
            // 太老的版本（old_alpha/old_beta）没有 MOD 生态，改按最新正式版筛选
            foreach (VersionEntry v in allVersions)
            {
                if (v.Id != cur) continue;
                if (v.Type != null && v.Type.StartsWith("old_", StringComparison.Ordinal))
                {
                    foreach (VersionEntry r in allVersions)
                        if (r.Type == "release") return r.Id;
                }
                break;
            }
            return cur;
        }

        private static string FmtCount(long n)
        {
            if (n >= 100000000L) return (n / 100000000.0).ToString("0.##") + " 亿";
            if (n >= 10000L) return (n / 10000.0).ToString("0.#") + " 万";
            return n.ToString();
        }

        private void MrSelectCategory(int idx)
        {
            if (idx != mrCatIndex)
            {
                mrCatIndex = idx;
                switch (idx)
                {
                    case 0: mrCatType = "shader"; mrCatCats = null; break;
                    case 1: mrCatType = "mod"; mrCatCats = new[] { "utility" }; break;
                    case 2: mrCatType = "mod"; mrCatCats = new[] { "adventure", "worldgen" }; break;
                    case 3: mrCatType = "mod"; mrCatCats = new[] { "optimization" }; break;
                    case 4: mrCatType = "mod"; mrCatCats = new[] { "technology", "magic" }; break;
                    default: mrCatType = "modpack"; mrCatCats = null; break;
                }
            }
            for (int i = 0; i < mrCatButtons.Length; i++)
            {
                if (mrCatButtons[i] == null) continue;
                mrCatButtons[i].Selected = (i == idx);
                mrCatButtons[i].Invalidate();
            }
            MrSearchAsync();
        }

        private async void MrSearchAsync()
        {
            if (mrBusy) return;
            mrBusy = true;
            try
            {
                string q = txtMrSearch.Text.Trim();
                string baseVer = GetBaseMcVersion();
                lblMrStatus.Text = "正在读取 Modrinth…";
                List<MrProject> list = await Modrinth.SearchAsync(q, mrCatType, mrCatCats, baseVer, 30);
                mrItems.Clear();
                mrItems.AddRange(list);
                lstMr.BeginUpdate();
                lstMr.Items.Clear();
                foreach (MrProject item in mrItems)
                {
                    string cnName, cnDesc;
                    string label = item.Title;
                    if (CnDict.TryGet(item.Slug, out cnName, out cnDesc)) label = item.Title + " · " + cnName;
                    lstMr.Items.Add(label + "    ·    " + FmtCount(item.Downloads) + " 下载");
                }
                lstMr.EndUpdate();
                if (mrItems.Count > 0) lstMr.SelectedIndex = 0;
                UpdateMrDesc();
                lblMrStatus.Text = list.Count == 0
                    ? "没有找到结果（换个分区或关键词试试）"
                    : "共 " + list.Count + " 个，按下载量排序（适配 " + (baseVer ?? "?") + "）";
            }
            catch (Exception ex)
            {
                lblMrStatus.Text = "读取失败：" + ex.Message;
            }
            finally { mrBusy = false; }
        }

        private static int ParseIntOrZero(string s)
        {
            int v;
            return int.TryParse((s ?? "").Trim(), out v) ? v : 0;
        }

        private static string ShortText(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Length > max ? s.Substring(0, max) + "…" : s;
        }

        private void UpdateMrDesc()
        {
            int i = lstMr.SelectedIndex;
            if (i < 0 || i >= mrItems.Count) { lblMrDesc.Text = ""; return; }

            MrProject p = mrItems[i];
            string prefix = p.ProjectType == "shader" ? "[光影] " : (p.ProjectType == "resourcepack" ? "[资源包] " : (p.ProjectType == "modpack" ? "[整合包] " : "[MOD] "));

            string cnName, cnDesc;
            if (CnDict.TryGet(p.Slug, out cnName, out cnDesc))
            {
                lblMrDesc.Text = prefix + cnName + "：" + cnDesc;
                return;
            }

            lblMrDesc.Text = prefix + p.Description;

            // 内置词典里没有：按需在线翻译（英→中），结果缓存
            string original = p.Description;
            string id = p.Id;
            Task.Run(async delegate
            {
                try
                {
                    string cn = await Translator.TranslateAsync(original).ConfigureAwait(false);
                    if (IsDisposed || !IsHandleCreated) return;
                    BeginInvoke(new Action(delegate
                    {
                        int cur = lstMr.SelectedIndex;
                        if (cur >= 0 && cur < mrItems.Count && mrItems[cur].Id == id && !string.IsNullOrEmpty(cn))
                            lblMrDesc.Text = prefix + cn + "（机翻）";
                    }));
                }
                catch { }
            });
        }

        private void BtnMrSearch_Click(object sender, EventArgs e)
        {
            MrSearchAsync();
        }

        private async void BtnMrInstall_Click(object sender, EventArgs e)
        {
            if (mrBusy) return;
            int i = lstMr.SelectedIndex;
            if (i < 0 || i >= mrItems.Count)
            {
                MessageBox.Show(this, "先在列表里选一个项目。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            InstallMrAsync(mrItems[i]);
        }

        private void OpenMrDetail()
        {
            int i = lstMr.SelectedIndex;
            if (i < 0 || i >= mrItems.Count) return;
            MrProject p = mrItems[i];
            using (var f = new MrDetailForm(p))
            {
                if (f.ShowDialog(this) == DialogResult.Yes)
                    InstallMrAsync(p);
            }
        }

        private async void InstallMrAsync(MrProject p)
        {
            if (mrBusy) return;
            string baseVer = GetBaseMcVersion();
            if (string.IsNullOrEmpty(baseVer))
            {
                MessageBox.Show(this, "先在「版本」页选一个游戏版本。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            mrBusy = true;
            btnMrInstall.Enabled = false;
            try
            {
                if (p.ProjectType == "modpack")
                {
                    lblMrStatus.Text = "正在安装整合包：" + p.Title + " …";
                    AddLog("开始安装整合包：" + p.Title);
                    string java = string.IsNullOrEmpty(autoJava) ? "java" : autoJava;
                    string packId = await Task.Run(() => ModpackInstaller.InstallAsync(gameDir, p.Id, java, AddLog));
                    AddLog("整合包安装完成：" + packId);
                    isolated = true;
                    chkIsolate.Checked = true;
                    savedVersion = packId;
                    FillVersionCombo(packId);
                    lblMrStatus.Text = "整合包已安装：" + packId + "（已开启版本隔离）";
                    ShowPage(0);
                    return;
                }

                // 模组：先找中文汉化包，有就推荐一起装
                if (p.ProjectType == "mod")
                {
                    lblMrStatus.Text = "正在查找中文汉化包…";
                    MrProject cnPack = await Modrinth.FindChinesePackAsync(p.Title, baseVer);
                    if (cnPack != null)
                    {
                        string q = "发现这个模组的中文汉化包：\n\n" + cnPack.Title + "\n" +
                                   ShortText(cnPack.Description, 90) + "\n\n要一起安装吗？";
                        if (MessageBox.Show(this, q, "推荐中文版", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                        {
                            try
                            {
                                await Task.Run(() => Modrinth.InstallAsync(cnPack.Id, "resourcepack", baseVer, EffectiveGameDir(), AddLog));
                                AddLog("已安装汉化包：" + cnPack.Title);
                            }
                            catch (Exception ex)
                            {
                                AddLog("汉化包安装失败：" + ex.Message);
                            }
                        }
                    }
                }

                lblMrStatus.Text = "正在安装：" + p.Title + " …";
                AddLog("开始下载：" + p.Title + "（" + baseVer + "）");
                await Task.Run(() => Modrinth.InstallAsync(p.Id, p.ProjectType, baseVer, EffectiveGameDir(), AddLog));
                lblMrStatus.Text = "已安装：" + p.Title;
                AddLog("已安装：" + p.Title);
            }
            catch (Exception ex)
            {
                lblMrStatus.Text = "安装失败：" + ex.Message;
                AddLog("安装失败：" + p.Title + "：" + ex.Message);
            }
            finally
            {
                mrBusy = false;
                btnMrInstall.Enabled = true;
            }
        }

        // ---------- MOD ----------

        private async void BtnFabric_Click(object sender, EventArgs e)
        {
            if (fabricBusy) return;
            string ver = GetSelectedVersion();
            if (string.IsNullOrEmpty(ver))
            {
                MessageBox.Show(this, "先在「版本」页选一个游戏版本。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            fabricBusy = true;
            btnFabric.Enabled = false;
            try
            {
                lblFabricInfo.Text = "正在安装 Fabric（" + ver + "）…";
                AddLog("开始自动安装 Fabric 加载器：" + ver);
                string id = await FabricInstaller.InstallAsync(gameDir, ver, AddLog);
                lblFabricInfo.Text = "已安装：" + id;
                AddLog("Fabric 安装完成：" + id);
                savedVersion = id;
                FillVersionCombo(id);
                ShowPage(0);
            }
            catch (Exception ex)
            {
                lblFabricInfo.Text = "安装失败：" + ex.Message;
                AddLog("Fabric 安装失败：" + ex.Message);
            }
            finally
            {
                fabricBusy = false;
                btnFabric.Enabled = true;
            }
        }

        private async void BtnForge_Click(object sender, EventArgs e)
        {
            if (fabricBusy) return;
            string baseVer = GetBaseMcVersion();
            if (string.IsNullOrEmpty(baseVer))
            {
                MessageBox.Show(this, "先在「版本」页选一个游戏版本。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            fabricBusy = true;
            btnForge.Enabled = false;
            try
            {
                lblFabricInfo.Text = "正在安装 Forge（" + baseVer + "）…";
                AddLog("开始自动安装 Forge 加载器：" + baseVer);
                string java = string.IsNullOrEmpty(autoJava) ? "java" : autoJava;
                string id = await Task.Run(() => ForgeInstaller.InstallLatestAsync(gameDir, baseVer, java, AddLog));
                lblFabricInfo.Text = "已安装：" + id;
                AddLog("Forge 安装完成：" + id);
                savedVersion = id;
                FillVersionCombo(id);
                ShowPage(0);
            }
            catch (Exception ex)
            {
                lblFabricInfo.Text = "安装失败：" + ex.Message;
                AddLog("Forge 安装失败：" + ex.Message);
            }
            finally
            {
                fabricBusy = false;
                btnForge.Enabled = true;
            }
        }

        private string EffectiveGameDir()
        {
            if (!isolated) return gameDir;
            string v = GetSelectedVersion();
            return string.IsNullOrEmpty(v) ? gameDir : Path.Combine(gameDir, "versions", v);
        }

        private string ModsDir
        {
            get { return Path.Combine(EffectiveGameDir(), "mods"); }
        }

        private void RefreshModList()
        {
            try
            {
                string dir = ModsDir;
                Directory.CreateDirectory(dir);
                string selected = null;
                if (lstMods.SelectedIndex >= 0 && lstMods.SelectedIndex < modFiles.Count)
                    selected = modFiles[lstMods.SelectedIndex];

                modFiles.Clear();
                lstMods.BeginUpdate();
                lstMods.Items.Clear();
                List<string> list = new List<string>(Directory.GetFiles(dir));
                list.Sort(StringComparer.OrdinalIgnoreCase);

                int on = 0, off = 0;
                foreach (string f in list)
                {
                    string name = Path.GetFileName(f);
                    bool disabled = name.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase);
                    if (disabled) off++; else on++;
                    modFiles.Add(f);
                    lstMods.Items.Add((disabled ? "○ " : "● ") + name);
                }
                lstMods.EndUpdate();

                if (selected != null)
                {
                    int idx = modFiles.IndexOf(selected);
                    if (idx >= 0) lstMods.SelectedIndex = idx;
                }
                lblModInfo.Text = "共 " + list.Count + " 个文件：启用 " + on + "，禁用 " + off;
            }
            catch (Exception ex)
            {
                lblModInfo.Text = "读取 mods 文件夹失败：" + ex.Message;
            }
        }

        private string GetSelectedMod()
        {
            int i = lstMods.SelectedIndex;
            if (i < 0 || i >= modFiles.Count) return null;
            return modFiles[i];
        }

        private void BtnModOpen_Click(object sender, EventArgs e)
        {
            try
            {
                Directory.CreateDirectory(ModsDir);
                Process.Start("explorer.exe", "\"" + ModsDir + "\"");
            }
            catch { }
        }

        private void BtnModRefresh_Click(object sender, EventArgs e)
        {
            RefreshModList();
        }

        private void BtnModScan_Click(object sender, EventArgs e)
        {
            using (var f = new ModScanForm(ModsDir))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    RefreshModList();
                    AddLog("已从电脑扫描并导入 MOD");
                }
            }
        }

        private void BtnModAdd_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "选择 MOD 文件（.jar）";
                dlg.Filter = "MOD 文件|*.jar|所有文件|*.*";
                dlg.Multiselect = true;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    Directory.CreateDirectory(ModsDir);
                    foreach (string src in dlg.FileNames)
                    {
                        string name = Path.GetFileName(src);
                        string dest = Path.Combine(ModsDir, name);
                        int n = 2;
                        while (File.Exists(dest))
                        {
                            string stem = Path.GetFileNameWithoutExtension(name);
                            string ext = Path.GetExtension(name);
                            dest = Path.Combine(ModsDir, stem + " (" + n + ")" + ext);
                            n++;
                        }
                        File.Copy(src, dest);
                    }
                    RefreshModList();
                    AddLog("已添加 " + dlg.FileNames.Length + " 个 MOD 文件");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "添加失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void BtnModToggle_Click(object sender, EventArgs e)
        {
            string f = GetSelectedMod();
            if (f == null)
            {
                MessageBox.Show(this, "先在列表里选一个 MOD。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                if (f.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase))
                {
                    string dest = f.Substring(0, f.Length - ".disabled".Length);
                    File.Move(f, dest);
                }
                else
                {
                    File.Move(f, f + ".disabled");
                }
                RefreshModList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "操作失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnModDelete_Click(object sender, EventArgs e)
        {
            string f = GetSelectedMod();
            if (f == null)
            {
                MessageBox.Show(this, "先在列表里选一个 MOD。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show(this, "确定要删除吗？\n" + Path.GetFileName(f), "删除 MOD",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            try
            {
                File.Delete(f);
                RefreshModList();
                AddLog("已删除 MOD 文件：" + Path.GetFileName(f));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "删除失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ---------- 皮肤 ----------

        private async void RefreshSkinAsync()
        {
            if (account == null)
            {
                lblSkinStatus.Text = "未登录微软账号：可以选本地皮肤预览，但不能上传。";
                return;
            }
            if (skinBusy) return;
            skinBusy = true;
            try
            {
                lblSkinStatus.Text = "正在读取当前皮肤…";
                SkinInfo info = await SkinService.GetCurrentSkinAsync(account.AccessToken);
                if (info != null && info.Data != null)
                {
                    skinPreview.SetSkin(info.Data);
                    bool slim = string.Equals(info.Variant, "slim", StringComparison.OrdinalIgnoreCase);
                    rbSlim.Checked = slim;
                    rbClassic.Checked = !slim;
                    lblSkinStatus.Text = "已读取当前皮肤（" + (slim ? "纤细" : "经典") + "模型）";
                }
                else
                {
                    skinPreview.SetSkin(null);
                    lblSkinStatus.Text = "这个账号还没有自定义皮肤。";
                }
            }
            catch (Exception ex)
            {
                lblSkinStatus.Text = "读取皮肤失败：" + ex.Message;
            }
            finally { skinBusy = false; }
        }

        private void BtnSkinPick_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "选择皮肤图片（64×64 PNG）";
                dlg.Filter = "PNG 图片|*.png|所有文件|*.*";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    byte[] data = File.ReadAllBytes(dlg.FileName);
                    using (var ms = new MemoryStream(data))
                    using (var img = Image.FromStream(ms))
                    {
                        if (img.Width != 64 || img.Height != 64)
                        {
                            MessageBox.Show(this, "皮肤必须是 64×64 像素的 PNG 图片。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }
                    pendingSkinBytes = data;
                    skinPreview.SetSkin(data);
                    lblSkinStatus.Text = "已选择：" + Path.GetFileName(dlg.FileName) + "（还没上传，点「应用到账号」）";
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "这个文件不能当皮肤：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private async void BtnSkinApply_Click(object sender, EventArgs e)
        {
            if (account == null)
            {
                MessageBox.Show(this, "先点侧边栏的「微软登录」登录账号，才能上传皮肤。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (pendingSkinBytes == null)
            {
                MessageBox.Show(this, "先点「选择皮肤图片…」选一张 64×64 的 PNG。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (skinBusy) return;
            skinBusy = true;
            try
            {
                if (account.NeedsRefresh || string.IsNullOrEmpty(account.AccessToken))
                {
                    account = await MsAuth.RefreshAsync(account);
                    AccountStore.Save(gameDir, account);
                }
                lblSkinStatus.Text = "正在上传皮肤…";
                await SkinService.UploadSkinAsync(account.AccessToken, pendingSkinBytes, rbSlim.Checked);
                lblSkinStatus.Text = "皮肤已上传！";
                AddLog("皮肤已上传（" + (rbSlim.Checked ? "纤细" : "经典") + "模型）");
            }
            catch (Exception ex)
            {
                lblSkinStatus.Text = "上传失败：" + ex.Message;
            }
            finally { skinBusy = false; }
        }

        private async void BtnSkinReset_Click(object sender, EventArgs e)
        {
            if (account == null)
            {
                MessageBox.Show(this, "先点侧边栏的「微软登录」登录账号。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (skinBusy) return;
            skinBusy = true;
            try
            {
                if (account.NeedsRefresh || string.IsNullOrEmpty(account.AccessToken))
                {
                    account = await MsAuth.RefreshAsync(account);
                    AccountStore.Save(gameDir, account);
                }
                lblSkinStatus.Text = "正在恢复默认皮肤…";
                await SkinService.ResetSkinAsync(account.AccessToken);
                pendingSkinBytes = null;
                lblSkinStatus.Text = "已恢复默认皮肤。";
                AddLog("已恢复默认皮肤");
            }
            catch (Exception ex)
            {
                lblSkinStatus.Text = "恢复失败：" + ex.Message;
            }
            finally { skinBusy = false; }
        }

        private Label MakeLabel(string text, int x, int y, int w, int h, float size, FontStyle style, Color color)
        {
            var l = new Label
            {
                Text = text,
                AutoSize = false,
                BackColor = Color.Transparent,
                ForeColor = color,
                Font = new Font("Microsoft YaHei UI", size, style)
            };
            l.SetBounds(S(x), S(y), S(w), S(h));
            return l;
        }

        private TextBox MakeTextBox(int x, int y, int w)
        {
            var t = new TextBox
            {
                BackColor = InputBack,
                ForeColor = InputFore,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Microsoft YaHei UI", 9.5f)
            };
            t.SetBounds(S(x), S(y), S(w), S(26));
            return t;
        }

        private ComboBox MakeCombo(int x, int y, int w)
        {
            var c = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = InputBack,
                ForeColor = InputFore,
                Font = new Font("Microsoft YaHei UI", 9.5f)
            };
            c.SetBounds(S(x), S(y), S(w), S(26));
            return c;
        }

        private GlassButton MakeButton(string text, int x, int y, int w, int h)
        {
            var b = new GlassButton
            {
                Text = text,
                Font = new Font("Microsoft YaHei UI", 9.5f)
            };
            b.RadiusScale = scale;
            b.SetBounds(S(x), S(y), S(w), S(h));
            return b;
        }

        // ---------- 生命周期 ----------

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            StartCleanupOldExe();
            try { Opacity = 0; } catch { }
            LoadSettings();
            FillMemoryCombo();
            ApplySettings();
            if (!hwChecked)
            {
                hwChecked = true;
                try { SaveSettings(); } catch { }
                Shown += delegate { ShowHardwareReport(); };
            }
            LoadAccount();
            DetectJava();
            lblDir.Text = "游戏目录：" + gameDir;
            lblDirFull.Text = gameDir;
            progress.Status = "就绪";
            progress.Indeterminate = false;

            uiTimer.Interval = 50;
            uiTimer.Tick += delegate { UiTick(); };
            uiTimer.Start();

            animTimer.Interval = 16;
            animTimer.Tick += delegate { AnimTick(); };
            animTimer.Start();

            LoadWallpaper();
            UpdateWallInfo();
            ApplyIcon();
            UpdateIconInfo();
            try { Translator.Init(gameDir); } catch { }

            LoadVersionsAsync();
            CheckUpdateSilentlyAsync();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try { SaveSettings(); } catch { }
            base.OnFormClosing(e);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                // 不用 WS_EX_COMPOSITED：整窗合成太慢，动画会卡
                return cp;
            }
        }

        // ---------- 壁纸 + 毛玻璃 ----------

        private const string DefaultWallpaperRes = "MCLauncher.wallpaper.jpg";

        private void LoadWallpaper()
        {
            try
            {
                Image src = null;
                if (!string.IsNullOrEmpty(wallpaperPath) && File.Exists(wallpaperPath))
                {
                    try { src = Image.FromFile(wallpaperPath); }
                    catch { src = null; }
                }
                if (src == null)
                {
                    try
                    {
                        using (Stream s = typeof(LauncherForm).Assembly.GetManifestResourceStream(DefaultWallpaperRes))
                        {
                            if (s != null) using (Image tmp = Image.FromStream(s)) src = new Bitmap(tmp);
                        }
                    }
                    catch { src = null; }
                }
                if (src == null) return;

                int cw = Math.Max(1, ClientSize.Width), ch = Math.Max(1, ClientSize.Height);
                Bitmap fitted = new Bitmap(cw, ch);
                using (Graphics g = Graphics.FromImage(fitted))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    float sc = Math.Max((float)cw / src.Width, (float)ch / src.Height);
                    int dw = (int)Math.Ceiling(src.Width * sc), dh = (int)Math.Ceiling(src.Height * sc);
                    int ox = (cw - dw) / 2, oy = (ch - dh) / 2;
                    g.DrawImage(src, new Rectangle(ox, oy, dw, dh));
                }
                src.Dispose();

                // 做一个模糊版（缩小再放大），给毛玻璃面板用
                int bx = Math.Max(1, cw / 28), by = Math.Max(1, ch / 28);
                Bitmap blur = new Bitmap(cw, ch);
                using (Bitmap small = new Bitmap(bx, by))
                {
                    using (Graphics g = Graphics.FromImage(small))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                        g.DrawImage(fitted, 0, 0, bx, by);
                    }
                    using (Graphics g = Graphics.FromImage(blur))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(small, 0, 0, cw, ch);
                    }
                }

                if (wallBmp != null) wallBmp.Dispose();
                if (wallBlur != null) wallBlur.Dispose();
                wallBmp = fitted;
                wallBlur = blur;
                if (bgCache != null) { bgCache.Dispose(); bgCache = null; }
            }
            catch { }
        }

        private void UpdateWallInfo()
        {
            if (lblWallInfo == null) return;
            string name = (!string.IsNullOrEmpty(wallpaperPath) && File.Exists(wallpaperPath))
                ? Path.GetFileName(wallpaperPath)
                : "默认壁纸（我的世界 · 光影）";
            lblWallInfo.Text = "当前：" + name;
        }

        private void BtnWallpaper_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "选择壁纸图片";
                dlg.Filter = "图片文件|*.jpg;*.jpeg;*.png;*.bmp;*.gif|所有文件|*.*";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    wallpaperPath = dlg.FileName;
                    LoadWallpaper();
                    UpdateWallInfo();
                    SaveSettings();
                    Invalidate(true);
                }
            }
        }

        private void BtnWallReset_Click(object sender, EventArgs e)
        {
            wallpaperPath = "";
            LoadWallpaper();
            UpdateWallInfo();
            SaveSettings();
            Invalidate(true);
        }

        // ---------- 图标 ----------

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);

        private void ApplyIcon()
        {
            try
            {
                Icon ic = null;
                if (!string.IsNullOrEmpty(iconPath) && File.Exists(iconPath))
                {
                    try
                    {
                        string ext = Path.GetExtension(iconPath).ToLowerInvariant();
                        if (ext == ".ico")
                        {
                            ic = new Icon(iconPath);
                        }
                        else
                        {
                            using (Bitmap src = new Bitmap(iconPath))
                            using (Bitmap sq = new Bitmap(64, 64))
                            {
                                using (Graphics g = Graphics.FromImage(sq))
                                {
                                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                    g.DrawImage(src, new Rectangle(0, 0, 64, 64));
                                }
                                IntPtr h = sq.GetHicon();
                                ic = (Icon)Icon.FromHandle(h).Clone();
                                DestroyIcon(h);
                            }
                        }
                    }
                    catch { ic = null; }
                }
                if (ic == null)
                {
                    try { ic = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { ic = null; }
                }
                if (ic != null) Icon = ic;
            }
            catch { }
        }

        private void UpdateIconInfo()
        {
            if (lblIconInfo == null) return;
            string name = (!string.IsNullOrEmpty(iconPath) && File.Exists(iconPath))
                ? Path.GetFileName(iconPath)
                : "默认图标（苦力怕毛玻璃）";
            lblIconInfo.Text = "当前：" + name;
        }

        private void BtnIcon_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "选择图标图片";
                dlg.Filter = "图标/图片|*.ico;*.png;*.jpg;*.jpeg;*.bmp|所有文件|*.*";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    iconPath = dlg.FileName;
                    ApplyIcon();
                    UpdateIconInfo();
                    SaveSettings();
                }
            }
        }

        private void BtnIconReset_Click(object sender, EventArgs e)
        {
            iconPath = "";
            ApplyIcon();
            UpdateIconInfo();
            SaveSettings();
        }

        private void BuildBgCache()
        {
            int cw = ClientSize.Width, ch = ClientSize.Height;
            if (cw <= 0 || ch <= 0) return;
            if (bgCache != null && bgCache.Width == cw && bgCache.Height == ch) return;

            Bitmap nb = new Bitmap(cw, ch);
            using (Graphics g = Graphics.FromImage(nb))
            {
                // Material 3 浅色界面 + 壁纸：壁纸上盖一层浅色蒙层，保留可读性
                Color surface = Theme.Surface;
                Color rail = Theme.Rail;
                if (wallBmp != null)
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(wallBmp, new Rectangle(0, 0, cw, ch));
                    using (SolidBrush veil = new SolidBrush(Color.FromArgb(158, surface)))
                        g.FillRectangle(veil, 0, 0, cw, ch);
                }
                else
                {
                    using (SolidBrush b = new SolidBrush(surface)) g.FillRectangle(b, 0, 0, cw, ch);
                }

                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath path = RoundRect(new RectangleF(S(8), S(6), S(202), ch - S(12)), S(28)))
                using (SolidBrush rb = new SolidBrush(Color.FromArgb(230, rail)))
                    g.FillPath(rb, path);
            }
            Bitmap old = bgCache;
            bgCache = nb;
            if (old != null) old.Dispose();
        }

        private static Color AverageColor(Bitmap bmp)
        {
            try
            {
                long r = 0, g = 0, b = 0; int n = 0;
                int stepX = Math.Max(1, bmp.Width / 24), stepY = Math.Max(1, bmp.Height / 24);
                for (int y = 0; y < bmp.Height; y += stepY)
                    for (int x = 0; x < bmp.Width; x += stepX)
                    {
                        Color c = bmp.GetPixel(x, y);
                        r += c.R; g += c.G; b += c.B; n++;
                    }
                if (n == 0) return Color.FromArgb(247, 249, 252);
                return Color.FromArgb((int)(r / n), (int)(g / n), (int)(b / n));
            }
            catch { return Color.FromArgb(247, 249, 252); }
        }

        private static Color Mix(Color a, Color b, float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            BuildBgCache();
            if (bgCache != null)
            {
                e.Graphics.DrawImageUnscaled(bgCache, 0, 0);
                return;
            }
            using (SolidBrush b = new SolidBrush(BgColor)) e.Graphics.FillRectangle(b, ClientRectangle);
        }

        private void DrawGlassPanel(Graphics g, RectangleF r, float radius)
        {
            using (GraphicsPath path = RoundRect(r, radius))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (wallBlur != null)
                {
                    GraphicsState st = g.Save();
                    g.SetClip(path);
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(wallBlur, new Rectangle(0, 0, ClientSize.Width, ClientSize.Height));
                    g.Restore(st);
                }

                using (SolidBrush fill = new SolidBrush(Color.FromArgb(42, 255, 255, 255)))
                    g.FillPath(fill, path);

                using (LinearGradientBrush lb = new LinearGradientBrush(
                    new RectangleF(r.X, r.Y, r.Width, Math.Max(1f, r.Height)),
                    Color.FromArgb(150, 255, 255, 255), Color.FromArgb(36, 255, 255, 255), 90f))
                using (Pen pen = new Pen(lb, Math.Max(1f, scale)))
                    g.DrawPath(pen, path);
            }
        }

        private static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void ApplySettings()
        {
            txtName.Text = string.IsNullOrEmpty(savedName) ? "Steve" : savedName;
            chkSnapshots.Checked = savedSnapshots;
            chkIsolate.Checked = isolated;
            txtJvmArgs.Text = jvmArgsText;
            txtResW.Text = reswText;
            txtResH.Text = reshText;
            chkMirror.Checked = mirror;
            Engine.UseMirror = mirror;
            for (int i = 0; i < themeChips.Count; i++) { themeChips[i].Selected = (i == Theme.Index); themeChips[i].Invalidate(); }
        }

        // ---------- 更新（GitHub 渠道） ----------

        private async void BtnCheckUpdate_Click(object sender, EventArgs e)
        {
            btnCheckUpdate.Enabled = false;
            lblUpdInfo.Text = "正在检查 GitHub 上的更新…";
            try
            {
                UpdateInfo info = await Updater.CheckAsync();
                lastUpdate = info;
                string text = info.Message;
                if (!string.IsNullOrEmpty(info.Notes)) text += "\r\n\r\n" + info.Notes;
                lblUpdInfo.Text = text;
                btnDownloadUpdate.Enabled = info.HasUpdate && !string.IsNullOrEmpty(info.DownloadUrl);
            }
            catch (Exception ex)
            {
                lblUpdInfo.Text = "检查更新失败：" + ex.Message;
            }
            finally
            {
                btnCheckUpdate.Enabled = true;
            }
        }

        private void BtnOpenRepo_Click(object sender, EventArgs e)
        {
            try { Process.Start(Updater.RepoUrl); } catch { }
        }

        // ---------- 留言板 ----------
        private async void BtnMsgRefresh_Click(object sender, EventArgs e)
        {
            await LoadMsgsAsync();
        }

        private void BtnMsgOpen_Click(object sender, EventArgs e)
        {
            try { Process.Start(MessageBoard.IssuesUrl); } catch { }
        }

        private void BtnMsgSend_Click(object sender, EventArgs e)
        {
            string text = (txtMsg.Text ?? "").Trim();
            if (text.Length == 0)
            {
                MessageBox.Show(this, "先写点留言内容。", "留言板", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string nick = (txtName.Text ?? "").Trim();
            string url = MessageBoard.NewIssueUrl(nick, text);
            try { Process.Start(url); }
            catch (Exception ex)
            {
                MessageBox.Show(this, "打不开浏览器：" + ex.Message, "留言板", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            lblMsgInfo.Text = "已在浏览器打开 GitHub 留言页——在页面上点「提交」后，回来按「刷新留言」。";
        }

        private async Task LoadMsgsAsync()
        {
            if (msgLoading) return;
            msgLoading = true;
            btnMsgRefresh.Enabled = false;
            lblMsgInfo.Text = "正在读取留言…";
            try
            {
                List<BoardMessage> list = await MessageBoard.FetchAsync();
                boardMsgs = list;
                lstMsgs.BeginUpdate();
                lstMsgs.Items.Clear();
                foreach (BoardMessage m in list)
                    lstMsgs.Items.Add((m.State == "closed" ? "○ " : "● ") + m.Title + "  ·  " + (string.IsNullOrEmpty(m.Author) ? "匿名" : m.Author) + "  ·  " + m.Created);
                lstMsgs.EndUpdate();
                lblMsgInfo.Text = list.Count == 0
                    ? "还没有留言，来写第一条吧。"
                    : "共 " + list.Count + " 条留言 · 双击一条在浏览器里打开";
            }
            catch (Exception ex)
            {
                lblMsgInfo.Text = "读取留言失败：" + ex.Message;
            }
            finally
            {
                btnMsgRefresh.Enabled = true;
                msgLoading = false;
            }
        }

        private void LstMsgs_DoubleClick(object sender, EventArgs e)
        {
            int i = lstMsgs.SelectedIndex;
            if (i < 0 || boardMsgs == null || i >= boardMsgs.Count) return;
            string url = boardMsgs[i].Url;
            if (!string.IsNullOrEmpty(url)) { try { Process.Start(url); } catch { } }
        }

        private async void BtnDownloadUpdate_Click(object sender, EventArgs e)
        {
            if (lastUpdate == null || string.IsNullOrEmpty(lastUpdate.DownloadUrl)) return;
            btnDownloadUpdate.Enabled = false;
            lblUpdInfo.Text = "正在下载 " + lastUpdate.LatestTag + " …";
            try
            {
                string dir = Path.GetDirectoryName(Application.ExecutablePath);
                string newFile = Path.Combine(dir, "HUICL启动器.new.exe");
                string url = lastUpdate.DownloadUrl;
                await Task.Run(() => Engine.DownloadToFileAsync(url, newFile, null, -1));
                lblUpdInfo.Text = "下载完成，正在替换并重启…";
                ApplyUpdate(newFile);
            }
            catch (Exception ex)
            {
                lblUpdInfo.Text = "下载失败：" + ex.Message;
                btnDownloadUpdate.Enabled = true;
            }
        }

        private void StartCleanupOldExe()
        {
            // 旧版 exe 被改名成 .old 后还占着句柄，等它退出再删；每秒试一次，最多 15 次。
            string stale = Application.ExecutablePath + ".old";
            if (!File.Exists(stale)) return;
            int tries = 0;
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
            t.Interval = 1000;
            t.Tick += delegate
            {
                tries++;
                try
                {
                    if (File.Exists(stale)) File.Delete(stale);
                }
                catch { }
                if (!File.Exists(stale) || tries >= 15) t.Stop();
            };
            t.Start();
        }

        private void ApplyUpdate(string newFile)
        {
            // 不用 cmd 脚本：360 会把「临时目录里冒出来的 cmd 去替换 exe」当成可疑行为。
            // 改成自己在进程里完成：旧 exe 改名 → 新 exe 就位 → 启动新 exe → 退出。
            string exe = Application.ExecutablePath;
            string old = exe + ".old";
            try
            {
                try { if (File.Exists(old)) File.Delete(old); } catch { }
                File.Move(exe, old);
                try
                {
                    File.Move(newFile, exe);
                }
                catch
                {
                    try { if (!File.Exists(exe)) File.Move(old, exe); } catch { }
                    throw;
                }
                Process.Start(new ProcessStartInfo(exe)
                {
                    UseShellExecute = true,
                    WorkingDirectory = Path.GetDirectoryName(exe)
                });
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "自动更新失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private async void CheckUpdateSilentlyAsync()
        {
            try
            {
                UpdateInfo info = await Updater.CheckAsync();
                if (info.HasUpdate)
                {
                    lastUpdate = info;
                    if (lblTip != null) lblTip.Text = "发现新版本 " + info.LatestTag + "，去「更新」页看看。";
                }
            }
            catch { }
        }

        private void ShowHardwareReport()
        {
            try
            {
                string jp = string.IsNullOrEmpty(autoJava) ? txtJava.Text.Trim() : autoJava;
                HardwareReport r = HardwareCheck.Check(gameDir, jp);
                using (var f = new HardwareCheckForm(r)) f.ShowDialog(this);
            }
            catch { }
        }

        private void SetTheme(int idx)
        {
            Theme.Index = idx;
            for (int i = 0; i < themeChips.Count; i++) { themeChips[i].Selected = (i == idx); themeChips[i].Invalidate(); }
            bgCache = null;
            try { SaveSettings(); } catch { }
            Invalidate(true);
        }

        private void LoadAccount()
        {
            AuthResult acc = AccountStore.Load(gameDir);
            if (acc == null) return;
            account = acc;
            txtName.Text = acc.Name;
            txtName.Enabled = false;
            btnLogin.Text = "退出登录";
            AddLog("已登录微软账号：" + acc.Name);
        }

        private async void BtnLogin_Click(object sender, EventArgs e)
        {
            if (busy) return;

            if (account != null)
            {
                if (MessageBox.Show(this, "要退出微软登录吗？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    account = null;
                    AccountStore.Clear(gameDir);
                    btnLogin.Text = "微软登录";
                    txtName.Enabled = true;
                    txtName.Text = string.IsNullOrEmpty(savedName) ? "Steve" : savedName;
                    skinLoaded = false;
                    pendingSkinBytes = null;
                    skinPreview.SetSkin(null);
                    if (lblSkinStatus != null) lblSkinStatus.Text = "未登录微软账号：可以选本地皮肤预览，但不能上传。";
                    AddLog("已退出微软登录");
                }
                return;
            }

            btnLogin.Enabled = false;
            try
            {
                DeviceCodeInfo dc = await MsAuth.StartDeviceCodeAsync();
                using (DeviceCodeForm f = new DeviceCodeForm(dc))
                {
                    if (f.ShowDialog(this) == DialogResult.OK && f.Result != null)
                    {
                        account = f.Result;
                        AccountStore.Save(gameDir, account);
                        txtName.Text = account.Name;
                        txtName.Enabled = false;
                        btnLogin.Text = "退出登录";
                        AddLog("微软登录成功：" + account.Name);
                        skinLoaded = false;
                        if (currentPage == 3)
                        {
                            skinLoaded = true;
                            RefreshSkinAsync();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AddLog("登录失败：" + ex.Message);
                MessageBox.Show(this, ex.Message, "登录失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                btnLogin.Enabled = true;
            }
        }

        private void FillMemoryCombo()
        {
            if (savedMemory <= 0) savedMemory = RecommendMemoryMb();
            int[] opts = { 1024, 2048, 3072, 4096, 6144, 8192 };
            cboMemory.Items.Clear();
            foreach (int m in opts) cboMemory.Items.Add(m.ToString());
            if (savedMemory > 0 && !cboMemory.Items.Contains(savedMemory.ToString()))
                cboMemory.Items.Add(savedMemory.ToString());
            int idx = cboMemory.Items.IndexOf(savedMemory.ToString());
            cboMemory.SelectedIndex = idx >= 0 ? idx : 1;
        }

        private static int RecommendMemoryMb()
        {
            try
            {
                MEMORYSTATUSEX ms = new MEMORYSTATUSEX();
                ms.dwLength = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(MEMORYSTATUSEX));
                if (GlobalMemoryStatusEx(ref ms))
                {
                    long totalMb = (long)(ms.ullTotalPhys / (1024UL * 1024UL));
                    int rec = (int)(totalMb / 4);
                    if (rec < 1024) rec = 1024;
                    if (rec > 8192) rec = 8192;
                    rec = (rec / 512) * 512;
                    if (rec < 512) rec = 512;
                    return rec;
                }
            }
            catch { }
            return 2048;
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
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

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        private void DetectJava()
        {
            string found = FindAnyJava();
            autoJava = found;

            if (!string.IsNullOrEmpty(savedJava) && File.Exists(savedJava))
            {
                txtJava.Text = savedJava;
            }
            else
            {
                txtJava.Text = found;
            }
        }

        private string FindAnyJava()
        {
            try
            {
                string rt = Path.Combine(gameDir, "runtime");
                if (Directory.Exists(rt))
                {
                    string[] dirs = Directory.GetDirectories(rt);
                    Array.Sort(dirs);
                    foreach (string d in dirs)
                    {
                        string pj = Path.Combine(d, "bin", "javaw.exe");
                        if (File.Exists(pj)) return pj;
                    }
                }
            }
            catch { }

            string jh = Environment.GetEnvironmentVariable("JAVA_HOME");
            if (!string.IsNullOrEmpty(jh))
            {
                string pj = Path.Combine(jh, "bin", "javaw.exe");
                if (File.Exists(pj)) return pj;
            }

            try
            {
                string pathVar = Environment.GetEnvironmentVariable("PATH") ?? "";
                foreach (string part in pathVar.Split(';'))
                {
                    if (string.IsNullOrWhiteSpace(part)) continue;
                    string pj = Path.Combine(part.Trim().Trim('"'), "javaw.exe");
                    if (File.Exists(pj)) return pj;
                }
            }
            catch { }

            return "";
        }

        // ---------- 设置 ----------

        private string SettingsPath
        {
            get { return Path.Combine(gameDir, "mclauncher.ini"); }
        }

        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(SettingsPath)) return;
                foreach (string line in File.ReadAllLines(SettingsPath))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim();
                    string v = line.Substring(i + 1).Trim();
                    if (k == "name") savedName = v;
                    else if (k == "memory") { int m; if (int.TryParse(v, out m)) savedMemory = m; }
                    else if (k == "version") savedVersion = v;
                    else if (k == "snapshots") savedSnapshots = (v == "1");
                    else if (k == "java") savedJava = v;
                    else if (k == "wallpaper") wallpaperPath = v;
                    else if (k == "icon") iconPath = v;
                    else if (k == "isolate") isolated = (v == "1");
                    else if (k == "jvmargs") jvmArgsText = v;
                    else if (k == "resw") reswText = v;
                    else if (k == "resh") reshText = v;
                    else if (k == "mirror") mirror = (v == "1");
                    else if (k == "theme") { int ti; if (int.TryParse(v, out ti) && ti >= 0 && ti < Theme.Names.Length) Theme.Index = ti; }
                    else if (k == "hwchecked") hwChecked = (v == "1");
                }
            }
            catch { }
        }

        private void SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(gameDir);
                string version = GetSelectedVersion();
                int mem = 2048;
                int.TryParse(Convert.ToString(cboMemory.SelectedItem), out mem);
                string javaText = txtJava.Text.Trim();

                var sb = new System.Text.StringBuilder();
                sb.AppendLine("name=" + txtName.Text.Trim());
                sb.AppendLine("memory=" + mem);
                sb.AppendLine("version=" + (version ?? ""));
                sb.AppendLine("snapshots=" + (chkSnapshots.Checked ? "1" : "0"));
                sb.AppendLine("java=" + ((javaText == autoJava) ? "" : javaText));
                sb.AppendLine("wallpaper=" + wallpaperPath);
                sb.AppendLine("icon=" + iconPath);
                sb.AppendLine("isolate=" + (isolated ? "1" : "0"));
                sb.AppendLine("jvmargs=" + txtJvmArgs.Text.Trim());
                sb.AppendLine("resw=" + txtResW.Text.Trim());
                sb.AppendLine("resh=" + txtResH.Text.Trim());
                sb.AppendLine("mirror=" + (mirror ? "1" : "0"));
                sb.AppendLine("theme=" + Theme.Index);
                sb.AppendLine("hwchecked=" + (hwChecked ? "1" : "0"));
                File.WriteAllText(SettingsPath, sb.ToString());
            }
            catch { }
        }

        // ---------- 版本列表 ----------

        private async void LoadVersionsAsync()
        {
            try
            {
                List<VersionEntry> list = await Engine.GetVersionListAsync();
                allVersions.Clear();
                allVersions.AddRange(list);
                versionsLoaded = true;
                FillVersionCombo(savedVersion);
            }
            catch (Exception ex)
            {
                AddLog("获取版本列表失败：" + ex.Message);
                if (lstVersions.Items.Count == 0) lstVersions.Items.Add("（获取失败，点刷新重试）");
            }
        }

        private void FillVersionCombo(string selectId)
        {
            lstVersions.BeginUpdate();
            lstVersions.Items.Clear();
            shownVersions.Clear();
            string vq = txtVerSearch == null ? "" : txtVerSearch.Text.Trim();
            foreach (VersionEntry v in allVersions)
            {
                if (!chkSnapshots.Checked && v.Type != "release") continue;
                if (vq.Length > 0 && v.Id.IndexOf(vq, StringComparison.OrdinalIgnoreCase) < 0) continue;
                shownVersions.Add(v);
                lstVersions.Items.Add(v.Id);
            }

            // 本地版本（Fabric 等加载器装出来的）
            try
            {
                string vdir = Path.Combine(gameDir, "versions");
                if (Directory.Exists(vdir))
                {
                    var locals = new List<string>();
                    foreach (string d in Directory.GetDirectories(vdir))
                    {
                        string id = Path.GetFileName(d);
                        if (!File.Exists(Path.Combine(d, id + ".json"))) continue;
                        if (vq.Length > 0 && id.IndexOf(vq, StringComparison.OrdinalIgnoreCase) < 0) continue;
                        bool inManifest = false;
                        foreach (VersionEntry v in allVersions) { if (v.Id == id) { inManifest = true; break; } }
                        if (!inManifest && !locals.Contains(id)) locals.Add(id);
                    }
                    locals.Sort(StringComparer.OrdinalIgnoreCase);
                    foreach (string id in locals)
                    {
                        shownVersions.Add(new VersionEntry { Id = id, Type = "local" });
                        lstVersions.Items.Add(id);
                    }
                }
            }
            catch { }

            int idx = -1;
            if (!string.IsNullOrEmpty(selectId))
                idx = shownVersions.FindIndex(delegate(VersionEntry v) { return v.Id == selectId; });
            if (idx < 0 && shownVersions.Count > 0)
            {
                // 没有记忆的选择时，优先挑已经装好的版本
                try
                {
                    string versionsDir = Path.Combine(gameDir, "versions");
                    for (int i = 0; i < shownVersions.Count; i++)
                    {
                        string id = shownVersions[i].Id;
                        if (File.Exists(Path.Combine(versionsDir, id, id + ".jar")) &&
                            File.Exists(Path.Combine(versionsDir, id, id + ".json")))
                        {
                            idx = i;
                            break;
                        }
                    }
                }
                catch { }
            }
            if (idx < 0 && shownVersions.Count > 0) idx = 0;
            if (shownVersions.Count > 0) lstVersions.SelectedIndex = idx;
            lstVersions.EndUpdate();
            UpdateVersionInfo();
        }

        private string GetSelectedVersion()
        {
            if (lstVersions.SelectedIndex < 0 || lstVersions.SelectedIndex >= shownVersions.Count) return null;
            return shownVersions[lstVersions.SelectedIndex].Id;
        }

        private void UpdateVersionInfo()
        {
            int i = lstVersions.SelectedIndex;
            if (i < 0 || i >= shownVersions.Count) { lblVerInfo.Text = ""; UpdateHomeUi(); return; }
            VersionEntry v = shownVersions[i];
            string type = v.Type == "release" ? "正式版"
                : (v.Type == "snapshot" ? "快照"
                : (v.Type == "local" ? "本地版本（加载器）" : (v.Type ?? "")));
            lblVerInfo.Text = "已选择：" + v.Id + "（" + type + "）";
            UpdateHomeUi();
        }

        // ---------- 主页 ----------

        private static readonly string[] HomeGreets = {
            "欢迎回来", "又见面了", "回来啦", "今天想玩点什么", "准备好开始了吗",
            "你好呀", "很高兴见到你", "一起来玩吧", "欢迎进入方块世界", "准备好挖矿了吗",
            "今天也要加油", "欢迎冒险者", "想好去哪里冒险了吗", "方块世界在等你"
        };
        private readonly Random homeRnd = new Random();
        private string homeGreet;

        private void UpdateHomeUi()
        {
            if (homeLaunch == null || lblHomeHello == null) return;
            string vid = GetSelectedVersion();
            homeLaunch.SubText = string.IsNullOrEmpty(vid) ? "未选择版本" : vid;
            homeLaunch.Invalidate();

            string nick = account != null ? account.Name : (txtName == null ? "" : txtName.Text.Trim());
            if (string.IsNullOrEmpty(nick)) nick = "Steve";
            if (homeGreet == null) homeGreet = HomeGreets[homeRnd.Next(HomeGreets.Length)];
            lblHomeHello.Text = homeGreet + "，" + nick;

            if (string.IsNullOrEmpty(vid))
            {
                lblHomeSub.Text = "还没有选版本——去「版本」页选一个。";
                return;
            }
            string type = "";
            int i = lstVersions.SelectedIndex;
            if (i >= 0 && i < shownVersions.Count)
            {
                VersionEntry v = shownVersions[i];
                type = v.Type == "release" ? "正式版" : (v.Type == "snapshot" ? "快照版" : (v.Type == "local" ? "本地版本" : ""));
            }
            string baseVer = null;
            try
            {
                string cur = vid;
                for (int k = 0; k < 5; k++)
                {
                    string p = Path.Combine(gameDir, "versions", cur, cur + ".json");
                    if (!File.Exists(p)) break;
                    var j = Engine.D(Engine.ParseJson(File.ReadAllText(p)));
                    string inh = Engine.S(j, "inheritsFrom");
                    if (string.IsNullOrEmpty(inh)) break;
                    cur = inh;
                    baseVer = cur;
                }
            }
            catch { }
            string extra = (!string.IsNullOrEmpty(baseVer) && baseVer != vid) ? " · 基于 " + baseVer : "";
            lblHomeSub.Text = "当前实例：" + vid + (type.Length > 0 ? "（" + type + "）" : "") + extra;
        }

        private void ShowHomeInstanceMenu(object sender, EventArgs e)
        {
            if (homePicker != null && !homePicker.IsDisposed)
            {
                homePicker.Close();
                return;
            }
            int n = shownVersions.Count;
            if (n == 0)
            {
                ShowPage(0);
                return;
            }
            int sel = lstVersions.SelectedIndex;
            int max = 14;
            var labels = new List<string>();
            var indices = new List<int>();
            int start = 0;
            if (n > max)
            {
                if (sel < 0) sel = 0;
                start = Math.Max(0, Math.Min(sel - max / 2, n - max));
            }
            if (start > 0)
            {
                labels.Add("更多旧版本…（去「版本」页）");
                indices.Add(-1);
            }
            for (int i = start; i < Math.Min(n, start + max); i++)
            {
                labels.Add(shownVersions[i].Id);
                indices.Add(i);
            }
            if (start + max < n)
            {
                labels.Add("更多版本…（去「版本」页）");
                indices.Add(-1);
            }
            int cur = -1;
            for (int k = 0; k < indices.Count; k++)
                if (indices[k] == sel) cur = k;

            homePicker = new InstancePickerForm(labels.ToArray(), cur);
            homePicker.Done += delegate
            {
                InstancePickerForm pk = homePicker;
                homePicker = null;
                homeLaunch.MenuOpen = false;
                homeLaunch.Invalidate();
                if (pk == null) return;
                int ri = pk.ResultIndex;
                if (ri == -1) { ShowPage(0); return; }
                if (ri >= 0 && ri < indices.Count)
                    lstVersions.SelectedIndex = indices[ri];
            };
            homeLaunch.MenuOpen = true;
            homeLaunch.Invalidate();
            Point p = homeLaunch.PointToScreen(new Point(0, 0));
            int x = p.X + homeLaunch.Width - homePicker.Width;
            int y = p.Y - homePicker.Height - 6;
            Screen scn = Screen.FromControl(homeLaunch);
            if (y < scn.WorkingArea.Top) y = p.Y + homeLaunch.Height + 6;
            if (x < scn.WorkingArea.Left) x = scn.WorkingArea.Left;
            if (x + homePicker.Width > scn.WorkingArea.Right) x = scn.WorkingArea.Right - homePicker.Width;
            homePicker.Location = new Point(x, y);
            homePicker.Show();
            homePicker.Activate();
        }
        private void OnSnapshotsChanged(object sender, EventArgs e)
        {
            if (!versionsLoaded) return;
            string cur = GetSelectedVersion();
            FillVersionCombo(cur);
        }

        private async void BtnRefresh_Click(object sender, EventArgs e)
        {
            if (busy) return;
            string cur = GetSelectedVersion();
            try
            {
                btnRefresh.Enabled = false;
                List<VersionEntry> list = await Engine.GetVersionListAsync();
                allVersions.Clear();
                allVersions.AddRange(list);
                versionsLoaded = true;
                FillVersionCombo(cur);
                AddLog("版本列表已刷新（" + allVersions.Count + " 个版本）");
            }
            catch (Exception ex)
            {
                AddLog("刷新失败：" + ex.Message);
            }
            finally
            {
                btnRefresh.Enabled = true;
            }
        }

        // ---------- 按钮 ----------

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "选择 java.exe 或 javaw.exe";
                dlg.Filter = "Java 程序 (java.exe; javaw.exe)|java.exe;javaw.exe|所有文件|*.*";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    txtJava.Text = dlg.FileName;
                }
            }
        }

        private void BtnFolder_Click(object sender, EventArgs e)
        {
            try
            {
                Directory.CreateDirectory(gameDir);
                Process.Start("explorer.exe", "\"" + gameDir + "\"");
            }
            catch { }
        }

        private async void BtnLaunch_Click(object sender, EventArgs e)
        {
            if (busy) return;
            string version = GetSelectedVersion();
            if (string.IsNullOrEmpty(version))
            {
                MessageBox.Show(this, "请先选择版本。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string name = account != null ? account.Name : txtName.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show(this, "请填一个玩家名。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (name.Length > 16) name = name.Substring(0, 16);

            int mem = 2048;
            int.TryParse(Convert.ToString(cboMemory.SelectedItem), out mem);
            if (mem < 512) mem = 512;

            string javaText = txtJava.Text.Trim();
            string javaPath = (javaText.Length == 0 || javaText == autoJava) ? null : javaText;
            if (javaPath != null && !File.Exists(javaPath))
            {
                MessageBox.Show(this, "Java 路径不存在：" + javaPath, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (account != null)
            {
                try
                {
                    if (account.NeedsRefresh || string.IsNullOrEmpty(account.AccessToken))
                    {
                        busy = true;
                        SetInputsEnabled(false);
                        AddLog("登录状态过期，正在刷新…");
                        account = await MsAuth.RefreshAsync(account);
                        AccountStore.Save(gameDir, account);
                        AddLog("登录状态已刷新：" + account.Name);
                        busy = false;
                        SetInputsEnabled(true);
                    }
                }
                catch (Exception ex)
                {
                    busy = false;
                    SetInputsEnabled(true);
                    AddLog("登录已失效：" + ex.Message);
                    MessageBox.Show(this, "登录已失效，请点「退出登录」后重新用微软账号登录。\n" + ex.Message,
                        "登录失效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            SaveSettings();

            busy = true;
            SetInputsEnabled(false);
            AddLog("—— 开始：" + version + " / " + name + " ——");

            var opts = new LaunchOptions
            {
                GameDir = gameDir,
                VersionId = version,
                Username = name,
                MemoryMb = mem,
                JavaPath = javaPath,
                AccessToken = account != null ? account.AccessToken : null,
                Uuid = account != null ? account.Uuid : null,
                Xuid = account != null ? account.Xuid : null,
                IsolatedGameDir = isolated ? EffectiveGameDir() : null,
                ExtraJvmArgs = txtJvmArgs.Text.Trim(),
                Width = ParseIntOrZero(txtResW.Text),
                Height = ParseIntOrZero(txtResH.Text)
            };
            var installer = new Installer(opts, progress, AddLog);

            try
            {
                Process proc = await System.Threading.Tasks.Task.Run(() => installer.RunAsync());
                proc.EnableRaisingEvents = true;
                proc.Exited += delegate
                {
                    string code = "?";
                    try { code = proc.ExitCode.ToString(); } catch { }
                    AddLog("游戏已退出（退出码 " + code + "）");
                    BeginInvoke(new Action(delegate
                    {
                        busy = false;
                        SetInputsEnabled(true);
                        SetIdle();
                    }));
                };
                BeginInvoke(new Action(delegate { WindowState = FormWindowState.Minimized; }));
            }
            catch (Exception ex)
            {
                AddLog("启动失败：" + ex.Message);
                MessageBox.Show(this, ex.Message, "启动失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                busy = false;
                SetInputsEnabled(true);
                SetIdle();
            }
        }

        private void SetInputsEnabled(bool enabled)
        {
            btnLaunch.Enabled = enabled;
            if (homeLaunch != null) homeLaunch.Enabled = enabled;
            btnRefresh.Enabled = enabled;
            lstVersions.Enabled = enabled;
            txtName.Enabled = enabled && account == null;
            txtJava.Enabled = enabled;
            cboMemory.Enabled = enabled;
            chkSnapshots.Enabled = enabled;
            chkIsolate.Enabled = enabled;
            btnBrowse.Enabled = enabled;
            btnFolder.Enabled = enabled;
            btnLogin.Enabled = enabled;
        }

        private void SetIdle()
        {
            progress.Indeterminate = false;
            progress.Total = 0;
            progress.Done = 0;
            progress.Status = "就绪";
        }

        // ---------- 日志与进度 ----------

        private void AddLog(string line)
        {
            if (line == null) return;
            logQueue.Enqueue(line);
        }

        private void RebuildLogView()
        {
            if (txtLog == null) return;
            string filter = txtLogFilter == null ? "" : txtLogFilter.Text.Trim();
            var sb = new System.Text.StringBuilder();
            foreach (string ln in logLines)
            {
                if (filter.Length == 0 || ln.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                    sb.AppendLine(ln);
            }
            txtLog.Text = sb.ToString();
            txtLog.SelectionStart = txtLog.TextLength;
            txtLog.ScrollToCaret();
        }

        private void UiTick()
        {
            string line;
            bool changed = false;
            string filter = txtLogFilter == null ? "" : txtLogFilter.Text.Trim();
            while (logQueue.TryDequeue(out line))
            {
                logLines.Add(line);
                if (logLines.Count > 2000) logLines.RemoveRange(0, 500);
                if (filter.Length == 0 || line.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    txtLog.AppendText(line + Environment.NewLine);
                    changed = true;
                }
            }
            if (changed)
            {
                if (txtLog.TextLength > 60000)
                {
                    txtLog.Text = txtLog.Text.Substring(txtLog.TextLength - 40000);
                }
                txtLog.SelectionStart = txtLog.TextLength;
                txtLog.ScrollToCaret();
            }

            string st = progress.Status ?? "";
            if (progress.Indeterminate)
            {
                if (bar.Style != ProgressBarStyle.Marquee) bar.Style = ProgressBarStyle.Marquee;
                if (lblStatus.Text != st) lblStatus.Text = st;
            }
            else
            {
                if (bar.Style != ProgressBarStyle.Continuous) bar.Style = ProgressBarStyle.Continuous;
                int total = progress.Total;
                int done = progress.Done;
                if (total > 0)
                {
                    int val = (int)((long)done * 100 / total);
                    if (val > 100) val = 100;
                    if (bar.Value != val) bar.Value = val;
                    string text = st + "   " + done + " / " + total;
                    if (lblStatus.Text != text) lblStatus.Text = text;
                }
                else
                {
                    if (bar.Value != 0) bar.Value = 0;
                    if (lblStatus.Text != st) lblStatus.Text = st;
                }
            }

            tipTicks++;
            if (tipTicks >= 180 && lblTip != null)
            {
                tipTicks = 0;
                tipIndex = (tipIndex + 1) % Tips.Length;
                lblTip.Text = Tips[tipIndex];
            }

        }

        private void AnimTick()
        {
            StepSlide();
            if (Opacity < 1.0)
            {
                try { Opacity = Math.Min(1.0, Opacity + 0.08); } catch { }
            }
        }
    }
}
