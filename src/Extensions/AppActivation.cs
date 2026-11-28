using System;using System.IO;using System.Reflection;using System.Runtime.InteropServices;using System.Threading;using System.Collections.Concurrent;using System.Diagnostics;using System.Windows.Forms;
namespace NEXA {
// Poll on the UI thread without blocking the hook, rendering, or message pump.
public sealed class AppActivation {
 readonly AppEntry root;readonly Func<ForegroundSnapshot> foreground;readonly Action activate,command;readonly double began;
 public const double Timeout=3000;bool requested;public bool Finished{get;private set;}public ActionResult Result{get;private set;}
 public AppActivation(AppEntry target,Func<ForegroundSnapshot> read,Action bringForward,Action execute,double now){root=target;foreground=read;activate=bringForward;command=execute;began=now;}
 void Complete(bool success,string message){Finished=true;Result=new ActionResult{Success=success,Message=message};}
 public void Tick(double now){if(Finished)return;try{var state=foreground();if(ExtensionPresets.IsTarget(root,state)){var verified=foreground();if(verified.Window==state.Window&&ExtensionPresets.IsTarget(root,verified)){command();Complete(true,"拓展功能已执行。");return;}}
 if(now-began>=Timeout){Complete(false,"未能将目标软件切到前台，未执行拓展功能。请检查软件是否已正常启动，以及是否以管理员权限运行。");return;}
 if(!requested){requested=true;activate();}
 }catch(Exception ex){Complete(false,"拓展功能未执行："+ex.Message);}}
}
public static class AppTargetResolver {
 sealed class Work{public AppEntry Entry;public Action<AppEntry> Done;}
 static readonly BlockingCollection<Work> queue=new BlockingCollection<Work>(8);
 static AppTargetResolver(){var worker=new Thread(()=>{foreach(var work in queue.GetConsumingEnumerable()){var resolved=WorkflowRecorder.Clone(work.Entry);try{if(String.IsNullOrWhiteSpace(resolved.ExecutablePath)&&(resolved.Path??"").EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)&&File.Exists(resolved.Path)){object shell=null,link=null;try{shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));link=shell.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{resolved.Path});string target=Convert.ToString(link.GetType().InvokeMember("TargetPath",BindingFlags.GetProperty,null,link,null));target=Environment.ExpandEnvironmentVariables(target??"").Trim('"');if(target.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&File.Exists(target))resolved.ExecutablePath=target;}finally{if(link!=null&&Marshal.IsComObject(link))Marshal.FinalReleaseComObject(link);if(shell!=null&&Marshal.IsComObject(shell))Marshal.FinalReleaseComObject(shell);}}}catch{}try{work.Done(resolved);}catch{}}}){IsBackground=true,Name="NEXA action target resolver"};worker.SetApartmentState(ApartmentState.STA);worker.Start();}
 public static bool Resolve(AppEntry entry,Action<AppEntry> done){return queue.TryAdd(new Work{Entry=WorkflowRecorder.Clone(entry),Done=done});}
}
public sealed class AppShortcutAction:ICompletingAction {
 readonly AppEntry root,entry;readonly IAction activate,command;readonly Func<AppEntry,IAction> resolvedActivator;static int latest;
 public AppShortcutAction(AppEntry owner,AppEntry action,IAction launch,IAction operation=null,Func<AppEntry,IAction> resolved=null){root=owner;entry=action;activate=launch;command=operation;resolvedActivator=resolved;}
 public static void CancelPending(){Interlocked.Increment(ref latest);}
 public void Execute(){Execute(result=>{if(!result.Success&&!result.Message.StartsWith("已取消"))MessageBox.Show(result.Message,"NEXA",MessageBoxButtons.OK,MessageBoxIcon.Warning);});}
 public void Execute(Action<ActionResult> done){int version=Interlocked.Increment(ref latest);var ui=SynchronizationContext.Current??new WindowsFormsSynchronizationContext();var timer=new System.Windows.Forms.Timer{Interval=25};var watch=Stopwatch.StartNew();AppActivation attempt=null;bool finished=false;
 Action<ActionResult> finish=result=>{if(finished)return;finished=true;timer.Stop();timer.Dispose();if(done!=null)done(result);};
 timer.Tick+=(s,e)=>{if(version!=latest){finish(new ActionResult{Message="已取消：新的操作已开始。"});return;}if(attempt!=null){attempt.Tick(RingMotion.Now);if(attempt.Finished)finish(attempt.Result);}else if(watch.ElapsedMilliseconds>=AppActivation.Timeout)finish(new ActionResult{Message="读取目标应用信息超时，未执行拓展功能。"});};timer.Start();
 if(!AppTargetResolver.Resolve(root,target=>ui.Post(_=>{if(finished||version!=latest)return;attempt=new AppActivation(target,()=>ForegroundPolicy.Evaluate(new Config()),()=>{if(resolvedActivator!=null)resolvedActivator(target).Execute();else activate.Execute();},()=>{if(command!=null)command.Execute();else Hotkeys.Send(entry.Path);},RingMotion.Now-(double)watch.ElapsedMilliseconds);attempt.Tick(RingMotion.Now);if(attempt.Finished)finish(attempt.Result);},null)))finish(new ActionResult{Message="待执行操作较多，请稍后重试。"});
 }
}
}
