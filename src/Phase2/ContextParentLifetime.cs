using System;
using System.Diagnostics;
using System.Threading;
using System.IO;
namespace NEXA {
public static class ContextParentLifetime {
 public static void Watch(string[] args){int index=Array.IndexOf(args,"--parent");if(index<0||index+1>=args.Length)return;Process owner;try{owner=Process.GetProcessById(Int32.Parse(args[index+1]));}catch{Environment.Exit(0);return;}var watcher=new Thread(()=>{try{owner.WaitForExit();}catch{}finally{owner.Dispose();}Environment.Exit(0);}){IsBackground=true,Name="NEXA context parent lifetime"};watcher.Start();}
 public static void FixtureHost(){using(var worker=Process.Start(new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath,"--context-worker-fixture --parent "+Process.GetCurrentProcess().Id){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true})){if(worker.StandardOutput.ReadLine()!="READY")throw new IOException("Lifetime fixture not ready");Console.WriteLine(worker.Id);Console.Out.Flush();Thread.Sleep(Timeout.Infinite);}}
 public static void Check(string file){using(var owner=Process.Start(new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath,"--context-lifetime-host"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true})){var line=owner.StandardOutput.ReadLineAsync();if(!line.Wait(5000)){owner.Kill();throw new Exception("Lifetime fixture startup timed out");}int pid=Int32.Parse(line.Result);using(var worker=Process.GetProcessById(pid)){owner.Kill();owner.WaitForExit();if(!worker.WaitForExit(5000)){worker.Kill();throw new Exception("Orphan context worker remained alive");}}}File.WriteAllText(file,"PASS: killed only a diagnostic owner process; its isolated worker exited within 5 seconds.\r\nNo user core process or application was terminated.\r\n");}
}
}
