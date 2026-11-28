using System;using System.IO;using System.Diagnostics;using System.Collections.Concurrent;using System.Threading;
namespace NEXA {
public static class DiagnosticJournal {
 static readonly object sync=new object();static BlockingCollection<string> queue;static Thread worker;static string directory;static long dropped;public static volatile string Status="starting";
 public static void Start(string folder){lock(sync){if(queue!=null)return;directory=folder;queue=new BlockingCollection<string>(8192);worker=new Thread(Write){IsBackground=true,Name="NEXA diagnostic writer",Priority=ThreadPriority.BelowNormal};worker.Start();}}
 public static void Mark(string kind,long generation=0,long ticks=0){var q=queue;if(q==null)return;string row=DateTime.UtcNow.ToString("o")+","+(ticks==0?Stopwatch.GetTimestamp():ticks)+","+generation+","+kind;try{if(!q.TryAdd(row))Interlocked.Increment(ref dropped);}catch(InvalidOperationException){}}
 static void Write(){try{Directory.CreateDirectory(directory);Status="writing local event metadata";string file=Path.Combine(directory,"events-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Process.GetCurrentProcess().Id+".csv");File.WriteAllText(file,"# qpcFrequency="+Stopwatch.Frequency+"; version="+Brand.Version+Environment.NewLine+"utc,qpc,generation,event"+Environment.NewLine);foreach(string row in queue.GetConsumingEnumerable()){if(File.Exists(file)&&new FileInfo(file).Length>2*1024*1024){string old=file+".1";if(File.Exists(old))File.Delete(old);File.Move(file,old);}File.AppendAllText(file,row+Environment.NewLine);long lost=Interlocked.Exchange(ref dropped,0);if(lost>0)File.AppendAllText(file,"LOG_DROPPED,"+lost+Environment.NewLine);}}catch(Exception ex){Status="log write failed: "+ex.GetType().Name;}}
 public static void Flush(int milliseconds){var q=queue;if(q==null)return;q.CompleteAdding();if(worker!=null)worker.Join(milliseconds);}
}
}
