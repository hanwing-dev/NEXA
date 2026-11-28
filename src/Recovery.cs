using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;
namespace NEXA {
public static class SessionNotifications {
 [System.Runtime.InteropServices.DllImport("wtsapi32.dll",EntryPoint="WTSRegisterSessionNotification")]static extern bool RegisterNative(IntPtr window,uint flags);
 [System.Runtime.InteropServices.DllImport("wtsapi32.dll",EntryPoint="WTSUnRegisterSessionNotification")]static extern bool UnregisterNative(IntPtr window);
 public static void Register(IntPtr window){RegisterNative(window,0);}
 public static void Unregister(IntPtr window){UnregisterNative(window);}
}
public sealed class RecoveryPolicy {
 int failures;
 public bool Restart(int exitCode,double lifetimeSeconds){if(exitCode==0)return false;if(lifetimeSeconds>=60)failures=0;return ++failures<=3;}
}
public static class Recovery {
 public static string IsolatedId,IsolatedReport;public static string LeaseSuffix{get{return IsolatedId==null?"":"."+IsolatedId;}}public static string DiagnosticStopName;static string StopName{get{return DiagnosticStopName??"Local\\NEXA.Stop."+Process.GetCurrentProcess().SessionId+"."+System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;}}
 public static void SignalStop(){try{using(var signal=EventWaitHandle.OpenExisting(StopName))signal.Set();}catch(WaitHandleCannotBeOpenedException){}}

 // The supervisor owns no hooks, UI, configuration, or application inventory.
 static string ChildArguments(){return IsolatedId==null?"--core":"--core --lifecycle-test "+IsolatedId+" \""+IsolatedReport+"\"";}
 public static void Run(){using(var mutex=InstanceLease.Acquire("Local\\NEXA.Supervisor"+LeaseSuffix)){if(mutex==null){try{if(WorkflowControl.Send("settings").StartsWith("OK"))return;}catch{}Application.EnableVisualStyles();Application.Run(new ExistingInstance());return;}using(var stop=new EventWaitHandle(false,EventResetMode.ManualReset,StopName)){stop.Reset();var policy=new RecoveryPolicy();while(true){int code;double seconds;using(var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,ChildArguments()){UseShellExecute=false,CreateNoWindow=true})){var watch=Stopwatch.StartNew();while(!child.WaitForExit(100)){if(stop.WaitOne(0)){if(child.WaitForExit(4000))NativeTrayIcon.DeleteForPid(child.Id);return;}}code=child.ExitCode;NativeTrayIcon.DeleteForPid(child.Id);if(IsolatedReport!=null)File.AppendAllText(IsolatedReport,"child-exited="+code+"; stop="+stop.WaitOne(0)+Environment.NewLine);seconds=watch.Elapsed.TotalSeconds;}if(code==0||stop.WaitOne(0))return;if(!policy.Restart(code,seconds)){MessageBox.Show("NEXA 连续异常退出，已停止自动恢复。请检查配置或重新运行程序。","NEXA",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}if(stop.WaitOne(500))return;}}}}
 public static void LifecycleCheck(string report){string id=Guid.NewGuid().ToString("N");File.WriteAllText(report,"");using(var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--lifecycle-test "+id+" \""+report+"\""){UseShellExecute=false,CreateNoWindow=true})){if(!child.WaitForExit(20000)){child.Kill();throw new Exception("Supervisor did not exit after explicit quit");}if(child.ExitCode!=0||!File.ReadAllText(report).Contains("quit-core"))throw new Exception("Lifecycle test failed");}File.AppendAllText(report,"PASS: actual isolated supervisor/core run exited after tray quit path, without restarting. Does not test a kernel-retained exited process object."+Environment.NewLine);}
 public static void ExitCheck(string report){string name="Local\\NEXA.ExitTest."+Guid.NewGuid().ToString("N");using(var signal=new EventWaitHandle(false,EventResetMode.ManualReset,name))using(var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--quit-fixture "+name){UseShellExecute=false,CreateNoWindow=true})){if(!signal.WaitOne(15000)||!child.WaitForExit(8000)){child.Kill();throw new Exception("Explicit exit failed to signal or terminate core");}if(child.ExitCode!=0)throw new Exception("Explicit exit was not clean");File.WriteAllText(report,"PASS: isolated core with native hooks/replay thread signaled private supervisor stop event and terminated with code 0. No user supervisor was signaled.\r\n");}}
 public static void Check(string output){int launched=0;var policy=new RecoveryPolicy();for(int attempt=0;;attempt++){using(var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--recovery-child "+attempt){UseShellExecute=false,CreateNoWindow=true})){if(!child.WaitForExit(10000)){child.Kill();throw new Exception("Recovery test child timed out");}launched++;if(!policy.Restart(child.ExitCode,0))break;}}if(launched!=3)throw new Exception("Recovery did not stop after clean child exit");policy=new RecoveryPolicy();int retries=0;while(policy.Restart(42,0))retries++;if(retries!=3)throw new Exception("Recovery loop is unbounded");File.WriteAllText(output,"PASS: real subprocesses exited 42, 42, 0; two recoveries, then clean stop.\r\nPASS: repeated failures allow only three immediate restarts.\r\nTest children install no hooks and launch no applications.\r\nThis verifies subprocess exit recovery, not a hung core or hardware input recovery.\r\n");}
}
}
