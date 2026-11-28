using System;
using System.Linq;
using System.Diagnostics;
namespace NEXA {
public sealed class BuiltinFunction {
 public string Id,Name,IconId,Shortcut,Target;
 public BuiltinFunction(string id,string name,string icon,string shortcut=null,string target=null){Id=id;Name=name;IconId=icon;Shortcut=shortcut;Target=target;}
}
public static class BuiltinFunctions {
 // IDs of the first five entries remain stable for existing configuration files.
 public static readonly BuiltinFunction[] Items={
 new BuiltinFunction("settings","打开 NEXA 设置","system-settings"),
 new BuiltinFunction("task-manager","打开任务管理器","activity-monitor",target:"taskmgr.exe"),
 new BuiltinFunction("show-desktop","显示 / 恢复桌面","finder"),
 new BuiltinFunction("apps-ring","下次呼出应用环","mac-apps"),
 new BuiltinFunction("windows-ring","下次呼出窗口环","screen-sharing"),
 new BuiltinFunction("screenshot","区域截图","screenshot","Win+Shift+S"),
 new BuiltinFunction("snipping-tool","打开截图工具","screenshot",target:"snippingtool.exe"),
 new BuiltinFunction("task-view","任务视图 / 虚拟桌面","mac-apps","Win+Tab"),
 new BuiltinFunction("clipboard-history","剪贴板历史","notes","Win+V"),
 new BuiltinFunction("emoji","表情与符号","font-book","Win+Period"),
 new BuiltinFunction("volume-mute","静音 / 取消静音","audio-midi-setup","VolumeMute"),
 new BuiltinFunction("volume-up","增大音量","audio-midi-setup","VolumeUp"),
 new BuiltinFunction("volume-down","减小音量","audio-midi-setup","VolumeDown"),
 new BuiltinFunction("media-play-pause","播放 / 暂停媒体","music","MediaPlayPause"),
 new BuiltinFunction("lock-screen","锁定电脑","keychain-access","Win+L"),
 new BuiltinFunction("system-settings","打开 Windows 设置","system-settings",target:"ms-settings:"),new BuiltinFunction("record-workflow","录制 / 停止并预览","automator"),new BuiltinFunction("stop-recording","停止录制并预览","shortcuts"),new BuiltinFunction("window-pin","窗口置顶 / 取消置顶","screen-sharing"),new BuiltinFunction("window-minimize","最小化窗口","mac-apps"),new BuiltinFunction("window-maximize","最大化 / 还原窗口","mac-apps"),
 new BuiltinFunction("screen-recording","区域录屏","quicktime-player","Win+Shift+R")};
 public static BuiltinFunction Find(string id){return Items.FirstOrDefault(i=>i.Id==id);}
 public static void Execute(string id,Action<string> provider){var item=Find(id);if(item==null)throw new Exception("未找到此功能。");if(id.StartsWith("window-",StringComparison.Ordinal)){SystemCommands.Window(id);return;}if(item.Shortcut!=null){Hotkeys.Send(item.Shortcut);return;}if(item.Target!=null){Process.Start(new ProcessStartInfo(item.Target){UseShellExecute=true});return;}if(id=="settings")Process.Start(System.Windows.Forms.Application.ExecutablePath,"--settings");else if(id=="show-desktop")SystemCommands.ToggleDesktop();else if(id=="apps-ring"||id=="windows-ring")provider(id=="apps-ring"?"apps":"windows");}
}
}
