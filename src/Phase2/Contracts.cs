using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Threading;
namespace NEXA {
public sealed class ContextOptions {
 public bool Enabled=true,MemoryEnabled=true;
 public Dictionary<string,string> Pinned=new Dictionary<string,string>();
 public Dictionary<string,string[]> Outer=new Dictionary<string,string[]>();
 public void Validate(){if(Pinned==null)Pinned=new Dictionary<string,string>();if(Outer==null)Outer=new Dictionary<string,string[]>();foreach(var definition in ContextDefinitions.All){string pin;if(Pinned.TryGetValue(definition.Kind,out pin)&&!String.IsNullOrEmpty(pin)&&!definition.Actions.Any(a=>a.Id==pin))throw new Exception("无效的情境固定动作。");string[] order;if(Outer.TryGetValue(definition.Kind,out order)&&(order==null||order.Length!=3||order.Distinct().Count()!=3||order.Any(id=>!definition.Actions.Any(a=>a.Id==id))))throw new Exception("情境外圈需要三个不同的有效动作。");}}
}
public sealed class ContextActionInfo {public string Id,Name,Icon;public bool Available=true;public ContextActionInfo(string id,string name,string icon){Id=id;Name=name;Icon=icon;}}
public sealed class ContextDefinition {
 public string Kind,Name,Default;public ContextActionInfo[] Actions;public string[] Outer;
 public ContextActionInfo Find(string id){return Actions.FirstOrDefault(a=>a.Id==id);}
}
[AttributeUsage(AttributeTargets.Class)]public sealed class ContextModuleAttribute:Attribute{}
public interface IContextModule {ContextDefinition Definition{get;} ContextSnapshot Read(ContextQuery query);ActionResult Execute(ActionRequest request);}
public static class ContextDefinitions {
 static IContextModule[] Load(){var modules=new List<IContextModule>();foreach(var type in typeof(ContextDefinitions).Assembly.GetTypes().Where(t=>t.IsDefined(typeof(ContextModuleAttribute),false)&&typeof(IContextModule).IsAssignableFrom(t)&&!t.IsAbstract&&!t.IsInterface)){try{var module=(IContextModule)Activator.CreateInstance(type);var definition=module.Definition;if(definition!=null&&!String.IsNullOrEmpty(definition.Kind)&&definition.Actions!=null&&definition.Find(definition.Default)!=null)modules.Add(module);}catch{/* A failed module is not registered. */}}return modules.OrderBy(m=>m.Definition.Kind=="text"?0:1).ThenBy(m=>m.Definition.Kind).ToArray();}
 public static readonly IContextModule[] Modules=Load();
 public static readonly ContextDefinition[] All=Modules.Select(m=>m.Definition).ToArray();
 public static ContextDefinition Find(string kind){return All.FirstOrDefault(d=>d.Kind==kind);}
}
public sealed class ContextQuery {public int X,Y;public long Foreground,HoveredRoot,Epoch;public bool Desktop,SelectionHint;public long RequestId;public string[] Skip;[ScriptIgnore]public Action<object,string> Observe;[ScriptIgnore]public string SourceMode;[ScriptIgnore]public double Left,Top,Right,Bottom;[ScriptIgnore]public string ResolvedPath;[ScriptIgnore]public bool PathRead;}
public sealed class ContextSnapshot {public string Kind,Path,Text,SourceMode;public bool Watched;public double Left,Top,Right,Bottom;public int X,Y;public long Foreground,HoveredRoot,Epoch;public double ReadMilliseconds;}
public sealed class ActionRequest {public ContextSnapshot Context;public string Action;}
public sealed class ActionResult {public bool Success;public string Message;}
public sealed class ContextMemory {
 public int SchemaVersion=1;public Dictionary<string,string> Last=new Dictionary<string,string>();
 public static string Resolve(ContextDefinition definition,ContextOptions options,ContextMemory memory){string action;if(options.Pinned.TryGetValue(definition.Kind,out action)&&definition.Find(action)!=null&&definition.Find(action).Available)return action;if(options.MemoryEnabled&&memory!=null&&memory.Last.TryGetValue(definition.Kind,out action)&&definition.Find(action)!=null&&definition.Find(action).Available)return action;return definition.Default;}
 public void Record(string kind,string action,ContextOptions options){var definition=ContextDefinitions.Find(kind);if(options.MemoryEnabled&&definition!=null&&definition.Find(action)!=null)Last[kind]=action;}
 public static string FilePath{get{return System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Config.FilePath),"context-memory.json");}}
 public static ContextMemory Read(){return ReadFile(FilePath);}
 internal static ContextMemory ReadFile(string path){if(!File.Exists(path))return new ContextMemory();var value=new JavaScriptSerializer().Deserialize<ContextMemory>(File.ReadAllText(path));if(value==null||value.SchemaVersion!=1||value.Last==null)throw new Exception("动作记忆版本无效，未覆盖原文件。");return value;}
 public static ContextMemory SafeRead(){try{return Read();}catch{return new ContextMemory();}}
 public static void Update(Action<ContextMemory> update){UpdateFile(FilePath,update,false);}
 public static void Clear(){UpdateFile(FilePath,value=>value.Last.Clear(),true);}
 internal static void UpdateFile(string path,Action<ContextMemory> update,bool clearBackup){using(var mutex=new Mutex(false,"Local\\NEXA.ContextMemory")){bool taken=false;try{try{taken=mutex.WaitOne(500);}catch(AbandonedMutexException){taken=true;}if(!taken)throw new Exception("动作记忆正在使用，请稍后重试。");var value=ReadFile(path);update(value);Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";File.WriteAllText(temporary,new JavaScriptSerializer().Serialize(value));if(File.Exists(path))File.Replace(temporary,path,clearBackup?null:path+".bak");else File.Move(temporary,path);if(clearBackup&&File.Exists(path+".bak"))File.Delete(path+".bak");}finally{if(taken)mutex.ReleaseMutex();}}}

}
public static class TextCleanup {
 public static string Clean(string text){string normalized=(text??"").Replace("\r\n","\n").Replace('\r','\n');var lines=normalized.Split('\n').Select(line=>System.Text.RegularExpressions.Regex.Replace(line.TrimEnd(' ','\t','\u00a0'),"[ \\t\\u00a0]+"," ")).ToArray();var result=new List<string>();bool blank=false;foreach(string line in lines){bool empty=String.IsNullOrWhiteSpace(line);if(empty){if(!blank)result.Add("");}else result.Add(line);blank=empty;}return String.Join(Environment.NewLine,result);}
}
public class ContextRouter:DefaultContext {
 public bool ManualOverride;public override string Choose(ContextInput input){if(ManualOverride){ManualOverride=false;return base.Choose(input);}var snapshot=input.HoveredObject as ContextSnapshot;return snapshot!=null&&ContextDefinitions.Find(snapshot.Kind)!=null?"context:"+snapshot.Kind:"apps";}
}
}
