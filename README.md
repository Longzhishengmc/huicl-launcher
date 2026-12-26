# HUICL启动器

一个 Windows 上的 Minecraft Java 版启动器（C# WinForms / .NET Framework 4.8），带毛玻璃界面。

作者：Longzhisheng

## 功能

- **主页**：启动后先看到主页（每次进入随机换一句欢迎语、当前实例），右下角大按钮直接启动当前实例，右侧箭头可切换实例
- **界面**：半透明胶囊按钮、圆角输入框与列表（选中项是圆角胶囊高亮）
- **账号**：微软账号在线登录（设备代码流程），也支持离线登录
- **启动**：自动下载缺失的版本文件、库、资源、Java 运行时；支持 Fabric 加载器一键安装、Forge 自动安装、整合包（Modrinth .mrpack）安装
- **版本隔离**：每个版本可以有自己的存档 / mods / 配置
- **设置**：内存、Java 路径、JVM 参数、窗口大小、壁纸、图标、BMCLAPI 国内镜像（下载加速）、硬件检测
- **皮肤**：2D 皮肤预览、上传、重置为默认
- **MOD**：已安装列表（启用/禁用/添加/删除）、在线列表（光影 / 功能 / 特色生存 / 性能 / 科技魔法 / 整合包），详情页带中文翻译
- **扫描**：在电脑里找 MOD（桌面 / 下载 / 文档，或一键扫描整台电脑）
- **存档**：列出存档，支持备份成 zip、删除
- **其它**：第一次启动时的硬件检测（能不能跑 Minecraft）、日志过滤、版本搜索、右下角轮换提示
- **更新**：更新渠道是 GitHub 仓库 `Longzhishengmc/huicl-launcher`——启动器里的「更新」页可以检查更新，有新版本就下载并自动替换重启

## 构建

需要 Windows、.NET Framework 4.8，以及 Visual Studio 自带的 Roslyn `csc.exe`。

在源码目录（比如 `mc`）下执行（`$CSC` 为你的 csc.exe 路径）：

```powershell
& $CSC /nologo /target:winexe /out:MCLauncher.exe /win32manifest:app.manifest /win32icon:app.ico `
  /resource:wallpaper.jpg,MCLauncher.wallpaper.jpg /optimize+ `
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
  /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
  /r:System.Management.dll `
  Program.cs Engine.cs LauncherForm.cs Net.cs Auth.cs DeviceCodeForm.cs GlassButton.cs Skin.cs `
  SkinPreview.cs Fabric.cs Modrinth.cs CnDict.cs MrDetailForm.cs Forge.cs Modpack.cs ModScan.cs HardwareCheck.cs `
  SaveImport.cs SaveScan.cs Update.cs MaterialSwitch.cs Theme.cs MessageBoard.cs InstancePicker.cs
```

## 文件

| 文件 | 作用 |
| --- | --- |
| `Program.cs` | 入口，`--headless` 无界面启动 |
| `LauncherForm.cs` | 主窗体与各页面 |
| `Engine.cs` | 启动引擎（下载、版本继承、参数拼装） |
| `Net.cs` | 强制 IPv4 的 HTTP 客户端 |
| `Auth.cs` / `DeviceCodeForm.cs` | 微软登录 |
| `Fabric.cs` / `Forge.cs` / `Modpack.cs` | 加载器与整合包安装 |
| `Modrinth.cs` / `CnDict.cs` | Modrinth 搜索安装、中文翻译 |
| `ModScan.cs` | 扫描电脑里的 MOD |
| `HardwareCheck.cs` | 硬件检测 |
| `Skin.cs` / `SkinPreview.cs` | 皮肤与预览 |
| `GlassButton.cs` | 毛玻璃按钮（带渐变动画） |
| `MrDetailForm.cs` | MOD 详情窗口 |
| `MessageBoard.cs` | 留言板（GitHub Issues） |
| `InstancePicker.cs` | 主页的实例切换弹层（圆角列表） |
| `Update.cs` | 检查更新 / 自动替换 |
| `SaveImport.cs` / `SaveScan.cs` | 存档导入与扫描 |
| `Theme.cs` / `MaterialSwitch.cs` | 主题色与开关控件 |

## 版本号规则

版本号是 `主.次.修订` 三段：

- **大更新**：加第一位，后两位归零（如 1.3.0 → 2.0.0）
- **新功能**：加第二位，修订位归零（如 1.3.0 → 1.4.0）
- **修 bug**：只加第三位（如 1.3.0 → 1.3.1）

## 许可证

MIT，见 [LICENSE](LICENSE)。
