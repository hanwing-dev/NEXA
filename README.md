# NEXA

**Intention is the interface.** 面向 Windows 11 x64 的本地圆盘启动器。

> 开发预览版。尚未完成全部硬件兼容性与性能验收，未进行代码签名。

按住鼠标后退侧键呼出，滑向目标后松开执行。短按保留原按键功能。支持应用/窗口切换、情境与动作记忆、软件二级菜单、通过 NEXA 执行的动作录制、系统截图和录屏入口，以及自动游戏保护。

## 默认系统图标，可自行导入图标包

本仓库和构建产物**不包含苹果或其他第三方应用图片素材**。默认读取 Windows 应用自身的系统图标，功能使用系统字体符号。

设置 → 圆盘内容 → 选择图标 → 导入图标包，可安装本地 ZIP 图标包。导入后保存设置，圆盘会刷新。找不到对应图标时保留系统图标。

[图标包格式](docs/ICON-PACKS.md) · [独立苹果图标包清单与工具](https://github.com/hanwing-dev/NEXA-icons-apple)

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
