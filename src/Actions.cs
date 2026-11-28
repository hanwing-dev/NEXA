using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
namespace NEXA {
public sealed class DelegateAction:IAction {readonly Action action;public DelegateAction(Action a){action=a;}public void Execute(){action();}}
public static class ActionFactory {
 static readonly Dictionary<string,Func<AppEntry,WindowProvider,Action<string>,IAction>> handlers=new Dictionary<string,Func<AppEntry,WindowProvider,Action<string>,IAction>>(StringComparer.OrdinalIgnoreCase){
 {"workflow",(entry,windows,functions)=>new WorkflowAction(entry.Path)},
 {"none",(entry,windows,functions)=>null},
 {"launch",(entry,windows,functions)=>new LaunchAction(entry,windows)},
 {"file",(entry,windows,functions)=>new DelegateAction(()=>Process.Start(new ProcessStartInfo(Environment.ExpandEnvironmentVariables(entry.Path)){UseShellExecute=true}))},
 {"folder",(entry,windows,functions)=>new DelegateAction(()=>Process.Start(new ProcessStartInfo(Environment.ExpandEnvironmentVariables(entry.Path)){UseShellExecute=true}))},
 {"url",(entry,windows,functions)=>new DelegateAction(()=>Process.Start(new ProcessStartInfo(entry.Path){UseShellExecute=true}))},
 {"hotkey",(entry,windows,functions)=>new DelegateAction(()=>Hotkeys.Send(entry.Path))},
 {"function",(entry,windows,functions)=>new DelegateAction(()=>{if(functions!=null)functions(entry.Path);})}
 };
 public static readonly string[] FunctionIds=BuiltinFunctions.Items.Select(i=>i.Id).ToArray();
 public static readonly string[] FunctionLabels=BuiltinFunctions.Items.Select(i=>i.Name).ToArray();
 public static bool Supports(string kind){return kind!=null&&handlers.ContainsKey(kind);}
 public static void Register(string kind,Func<AppEntry,WindowProvider,Action<string>,IAction> factory){handlers[kind]=factory;}
 public static IAction Create(AppEntry entry,WindowProvider windows,Action<string> functions){var action=handlers[entry.ActionType](entry,windows,functions);return action==null?null:new DescribedAction(action,WorkflowRecorder.Clone(entry));}
 public static void Validate(AppEntry entry){ExtensionPresets.Validate(entry.Extensions);if(String.IsNullOrEmpty(entry.ActionType))entry.ActionType="launch";if(String.IsNullOrEmpty(entry.IconId))entry.IconId="auto";if(!Supports(entry.ActionType))throw new Exception("不支持的圆盘动作类型："+entry.ActionType);if(entry.ActionType=="none")return;if(String.IsNullOrWhiteSpace(entry.Name)||String.IsNullOrWhiteSpace(entry.Path))throw new Exception("请填写圆盘项的名称和目标。");if(entry.ActionType=="workflow"&&!WorkflowStore.ValidId(entry.Path))throw new Exception("请选择已保存的工作流。");if(entry.ActionType=="hotkey")Hotkeys.Parse(entry.Path);if(entry.ActionType=="launch"&&InstalledApps.IsShellTarget(entry.Path)){InstalledApps.ShellArgument(entry.Path);if(!String.IsNullOrWhiteSpace(entry.Arguments))throw new Exception("此系统应用目标不支持启动参数。");}if(entry.ActionType=="function"&&!FunctionIds.Contains(entry.Path))throw new Exception("请选择有效的内置功能。");if(entry.ActionType=="url"){Uri uri;if(!Uri.TryCreate(entry.Path,UriKind.Absolute,out uri)||(uri.Scheme!="https"&&uri.Scheme!="http"))throw new Exception("网址须以 https:// 或 http:// 开头。");}}
}
public static class SystemCommands {
 [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr window);
 [DllImport("user32.dll",SetLastError=true)]static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
 public static void Window(string action){var state=ForegroundPolicy.Evaluate(new Config());if(state.Blocked||state.Window==IntPtr.Zero||state.Shell)throw new Exception("当前窗口不支持此操作。");if(action=="window-pin"){bool pinned=(N.GetWindowLong(state.Window,-20)&8)!=0;if(!SetWindowPos(state.Window,new IntPtr(pinned?-2:-1),0,0,0,0,0x4013))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());}else if(action=="window-minimize")N.ShowWindow(state.Window,6);else if(action=="window-maximize")N.ShowWindow(state.Window,IsZoomed(state.Window)?9:3);}
 public static void ToggleDesktop(){Type type=Type.GetTypeFromProgID("Shell.Application");object shell=Activator.CreateInstance(type);try{type.InvokeMember("ToggleDesktop",System.Reflection.BindingFlags.InvokeMethod,null,shell,null);}finally{if(Marshal.IsComObject(shell))Marshal.FinalReleaseComObject(shell);}}
}
}
