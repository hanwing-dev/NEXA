# NEXA

[⬇ 下载 NEXA](https://github.com/hanwing-dev/NEXA/releases/latest)　|　[🍎 下载苹果图标工具](https://github.com/hanwing-dev/NEXA-icons-apple/releases/latest/download/NEXA-Apple-Icon-Downloader.zip)

**Intention is the interface.** 面向 Windows 11 x64 的本地圆盘启动器。

> 开发预览版。尚未完成全部硬件兼容性与性能验收，未进行代码签名。

按住鼠标后退侧键呼出，滑向目标后松开执行。短按保留原按键功能。支持应用/窗口切换、情境与动作记忆、软件二级菜单、通过 NEXA 执行的动作录制、系统截图和录屏入口，以及自动游戏保护。

## 想用苹果图标？从这里开始

NEXA 默认使用 Windows 系统图标。想换成苹果风格，请先下载独立的图标下载工具：

### [🍎 点击下载苹果图标工具（Windows）](https://github.com/hanwing-dev/NEXA-icons-apple/releases/latest/download/NEXA-Apple-Icon-Downloader.zip)

1. 下载并解压工具 ZIP，双击 **`Start-Download.cmd`**，不需要安装 Python。
2. 等待下载完成，在自动打开的文件夹中找到 **`NEXA-Apple-Icons.zip`**，这个文件**不用解压**。
3. 打开 NEXA：**设置 → 圆盘内容 → 选择图标 → 导入图标包**，选择上面的 ZIP。
4. 点击 **保存设置**。已匹配的应用会使用图标包里的图标，未匹配的保留系统图标；也可手动选图标。

> 上面的链接下载的是**下载工具**。苹果图片会在运行工具后从原始来源下载；主程序和此仓库不包含这些图片。部分来源不可用时会生成可用部分并报告失败项。工具代码的 MIT 许可证不适用于图标素材。

[图标包工具仓库与说明](https://github.com/hanwing-dev/NEXA-icons-apple) · [自定义图标包格式](docs/ICON-PACKS.md)

## 构建

需要 Windows 11 x64、.NET Framework 4.x、Visual Studio C++ Build Tools（含 Windows SDK 和 x64 编译工具）。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -Destination "$pwd\portable"
```

输出 `portable/NEXA.exe` 和 `NEXA-Setup-x64.exe`。无需安装 .NET SDK，不需要额外在线依赖。

```powershell
$env:NEXA_DATA_HOME = "$pwd\test-data"
New-Item -ItemType Directory -Force "$pwd\verification" | Out-Null
$p = Start-Process .\portable\NEXA.exe -ArgumentList '--test', "$pwd\verification\tests.txt" -PassThru -Wait
if ($p.ExitCode -ne 0) { throw 'Tests failed' }
```

## 升级与隐私

先从托盘退出旧版。首次运行会复制旧用户目录里的配置、动作记忆与工作流，不删除原文件，也不覆盖已有新配置。数据位于 `%LOCALAPPDATA%\NEXA`。

无需账号，无后台遥测或强制联网，不上传用户数据。用户主动打开的网址和外部软件由配置动作决定。翻译未接入。[隐私说明](docs/PRIVACY.txt)

## 支持范围与限制

Windows 11 x64；Windows 10/ARM64 暂不支持。管理员窗口受系统权限限制；游戏识别为本地规则，未知游戏可补充排除名单。完整混合 DPI、多显示器、远程桌面和游戏兼容性仍待实测。

[架构](docs/ARCHITECTURE.txt) · [验证限制](docs/VALIDATION.txt) · [问题反馈](https://github.com/hanwing-dev/NEXA/issues)

## 许可证

源码采用 [MIT](LICENSE)。用户导入的图标、商标和字体属于其各自权利人，MIT 不授予这些素材的权利。仓库中的图标元数据仅用于本地匹配，不包含对应图片。
