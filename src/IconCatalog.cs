using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Generic;
using System.Web.Script.Serialization;
namespace NEXA {
public sealed class MacIconInfo {public string Id,Name,NameZh,Category,SourcePage,Url;public string[] Aliases;public string DisplayName{get{return NameZh==Name?Name:NameZh+" · "+Name;}}}
public static class IconCatalog {
 static readonly MacIconInfo[] Builtin=Read();public static MacIconInfo[] Items{get{return IconPacks.Catalog().Concat(Builtin).GroupBy(i=>i.Id,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).ToArray();}}
 static readonly Dictionary<string,MacIconInfo> byId=Builtin.ToDictionary(i=>i.Id,StringComparer.OrdinalIgnoreCase);
 static readonly Dictionary<string,MacIconInfo> aliases=BuildAliases();
 static MacIconInfo[] Read(){using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("NEXA.IconCatalog.json"))using(var reader=new StreamReader(stream))return new JavaScriptSerializer{MaxJsonLength=4000000}.Deserialize<MacIconInfo[]>(reader.ReadToEnd());}
 static Dictionary<string,MacIconInfo> BuildAliases(){var map=new Dictionary<string,MacIconInfo>(StringComparer.OrdinalIgnoreCase);foreach(var icon in Builtin)foreach(string alias in icon.Aliases??new string[0]){string key=Normalize(alias);if(!map.ContainsKey(key))map.Add(key,icon);}return map;}
 public static string Normalize(string name){return new string((name??"").ToLowerInvariant().Where(Char.IsLetterOrDigit).ToArray());}
 public static MacIconInfo Find(string id){var custom=IconPacks.Catalog().FirstOrDefault(i=>i.Id==id);if(custom!=null)return custom;MacIconInfo value;return id!=null&&byId.TryGetValue(id,out value)?value:null;}
 static MacIconInfo MatchAlias(string value){var custom=IconPacks.Match(value);if(custom!=null)return custom;MacIconInfo result;return aliases.TryGetValue(Normalize(value),out result)?result:null;}
 public static MacIconInfo Resolve(AppEntry entry){if(entry.ActionType=="none")return null;if(entry.IconId=="native")return null;if(!String.IsNullOrEmpty(entry.IconId)&&entry.IconId!="auto")return Find(entry.IconId);if(entry.ActionType=="folder")return Find("finder");if(entry.ActionType=="url")return Find("safari");if(entry.ActionType=="function"){var function=BuiltinFunctions.Find(entry.Path);return function==null?null:Find(function.IconId);}if(entry.ActionType=="workflow")return Find("shortcuts");if(entry.ActionType=="hotkey")return Find("shortcuts");

 string path=Environment.ExpandEnvironmentVariables(String.IsNullOrEmpty(entry.ExecutablePath)?entry.Path??"":entry.ExecutablePath).Trim('"');MacIconInfo match=MatchAlias(path);if(match!=null)return match;try{match=MatchAlias(Path.GetFileNameWithoutExtension(path));}catch{}if(match!=null)return match;
 if(File.Exists(path))try{var version=FileVersionInfo.GetVersionInfo(path);match=MatchAlias(version.ProductName)??MatchAlias(version.FileDescription);}catch{}return match??MatchAlias(entry.Name);
 }
 public static Bitmap Load(string id,int side=256){return IconPacks.Load(id,side);}
 public static Icon NativeIcon(string target){try{string path=Environment.ExpandEnvironmentVariables(target??"");if(!Path.IsPathRooted(path))path=(Environment.GetEnvironmentVariable("PATH")??"").Split(';').Select(d=>{try{return Path.Combine(d,path);}catch{return "";}}).FirstOrDefault(File.Exists)??path;return File.Exists(path)?Icon.ExtractAssociatedIcon(path):null;}catch{return null;}}
}
}
