using System;
using System.Drawing;
namespace NEXA {
// Action symbols come from the Windows system font. App artwork stays original.
public static class ExtensionIcons {
 public static string Glyph(AppEntry entry){
 if(!String.IsNullOrEmpty(entry.IconId)&&entry.IconId!="auto")return null;
 string path=entry.Path??"";
 if(entry.ActionType=="function")switch(path){
 case "screenshot":case "snipping-tool":return "\uE722";case "screen-recording":return "\uE714";case "task-manager":case "show-desktop":return "\uE770";case "apps-ring":case "task-view":return "\uE71D";case "windows-ring":return "\uE78B";case "clipboard-history":return "\uE77F";case "emoji":return "\uE76E";case "volume-mute":return "\uE74F";case "volume-up":case "volume-down":return "\uE767";case "media-play-pause":return "\uE768";case "lock-screen":return "\uE7B5";case "system-settings":return "\uE713";case "record-workflow":return "\uE756";case "stop-recording":return "\uE71A";case "window-pin":return "\uE718";case "window-minimize":return "\uE921";case "window-maximize":return "\uE922";case "settings":return "\uE713";
 }
 if(entry.ActionType=="hotkey")switch(path.ToUpperInvariant()){
 case "CTRL+T":return "\uE710";case "CTRL+N":return "\uE78B";case "CTRL+F":case "CTRL+SHIFT+F":return "\uE721";case "CTRL+SHIFT+P":return "\uE756";case "CTRL+SHIFT+O":return "\uE90A";case "CTRL+B":return "\uE90C";default:return "\uE765";
 }
 if(path.StartsWith("ms-settings:",StringComparison.OrdinalIgnoreCase))switch(path.ToLowerInvariant()){
 case "ms-settings:display":return "\uE770";case "ms-settings:sound":return "\uE767";case "ms-settings:bluetooth":return "\uE702";case "ms-settings:windowsupdate":return "\uE777";
 }
 if(path=="claude://claude.ai/new")return "\uE90A";if(path=="claude://code/new")return "\uE756";if(path=="claude://cowork/new")return "\uE716";
 if(path=="https://store.steampowered.com/")return "\uE719";if(path=="https://steamcommunity.com/")return "\uE716";
 return null;
 }
 public static string ShortLabel(AppEntry entry){switch(entry.Name){case "置顶 / 取消置顶":return "置顶开关";case "最大化 / 还原":return "最大化/还原";case "系统区域截图":return "区域截图";case "在文件中搜索":return "文件搜索";default:return entry.Name;}}
 public static void Draw(Graphics graphics,string glyph,RectangleF bounds,bool dark){using(var font=new Font("Segoe MDL2 Assets",23,FontStyle.Regular,GraphicsUnit.Pixel))using(var brush=new SolidBrush(dark?Color.FromArgb(242,244,248):Color.FromArgb(38,42,49)))using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})graphics.DrawString(glyph,font,brush,bounds,format);}
}
}
