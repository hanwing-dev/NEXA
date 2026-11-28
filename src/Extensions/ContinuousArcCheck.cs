using System;using System.IO;using System.Linq;using System.Drawing;using System.Diagnostics;using System.Collections.Generic;
namespace NEXA {
public static class ContinuousArcCheck {
 public static void Run(string directory){Directory.CreateDirectory(directory);int checks=0;var timings=new List<double>();Action<bool,string> check=(ok,label)=>{if(!ok)throw new Exception(label);checks++;};
 foreach(float dpi in new[]{1f,2f}){
 string invoked=null;Func<string,int,RingItem[]> make=(prefix,count)=>Enumerable.Range(0,count).Select(index=>new RingItem{Name=prefix+index,Artwork=IconCatalog.Load(index%2==0?"screenshot":"quicktime-player",64),Action=new DelegateAction(()=>invoked=prefix+index)}).ToArray();
 var first=make("A",3);var second=make("B",6);var third=make("C",5);var center=new Point(700,550);var work=new Rectangle(0,0,1920,1080);
 try{using(var panel=new ExtensionPanel(first,false,dpi,0,true,true))using(var ambient=new Bitmap(508,508)){
 using(var graphics=Graphics.FromImage(ambient))graphics.Clear(Color.FromArgb(140,154,170));panel.Place(center,center,work,0);panel.SetAmbient(ambient,panel.Bounds);double now=RingMotion.Now;panel.Open(center,center,work,0,now-200);panel.TickAnimation(now);var handle=panel.Handle;var bounds=panel.Bounds;
 panel.SwitchTo(second,Math.PI/2,center,1,now);check(panel.Handle==handle&&panel.Bounds==bounds,"switch keeps HWND and geometry");panel.ActionAt(panel.ItemPoint(0)).Execute();check(invoked=="A0","visible outgoing action retained");
 double previous=0;for(int elapsed=0;elapsed<=100;elapsed+=20){long start=Stopwatch.GetTimestamp();panel.TickAnimation(now+elapsed);timings.Add((Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency);check(panel.VisualAngle>=previous-.000001,"arc moves continuously along shortest route");previous=panel.VisualAngle;panel.RenderPreview(Path.Combine(directory,"arc-"+dpi+"x-"+elapsed+"ms.png"));}
 check(!panel.EntranceRunning,"travel and content settle within 100ms");panel.ActionAt(panel.ItemPoint(0)).Execute();check(invoked=="B0","new visible action matches label");
 now+=150;panel.SwitchTo(third,Math.PI,center,2,now);panel.TickAnimation(now+35);double before=panel.VisualAngle;panel.SwitchTo(first,-Math.PI/2,center,0,now+35);check(Math.Abs(before-panel.VisualAngle)<.000001,"mid-flight retarget has no position jump");panel.TickAnimation(now+135);check(!panel.EntranceRunning&&panel.Bounds==bounds,"retarget finishes without relocating window");
 for(int iteration=0;iteration<200;iteration++){double t=now+200+iteration*8;panel.SwitchTo(iteration%2==0?second:third,iteration*.32,center,iteration%2+1,t);panel.TickAnimation(t+4);check(panel.Handle==handle&&!panel.IsDisposed,"rapid switching reuses single live window");}
 panel.TickAnimation(now+200+199*8+150);check(!panel.EntranceRunning,"rapid switching returns to settled");check(panel.RowRasterBuilds==3,"revisiting menus reuses three raster sets");check(N.GetForegroundWindow()!=panel.Handle,"arc never takes focus");panel.Hide();
 }using(var immediate=new ExtensionPanel(first,false,dpi,0,false,false)){double t=RingMotion.Now;immediate.Open(center,center,work,0,t);immediate.SwitchTo(second,Math.PI/2,center,1,t);check(!immediate.EntranceRunning,"reduced motion immediate");immediate.ActionAt(immediate.ItemPoint(0)).Execute();check(invoked=="B0","reduced motion routes new action immediately");}}
 finally{foreach(var item in first.Concat(second).Concat(third))if(item.Artwork!=null)item.Artwork.Dispose();}
 }
 timings.Sort();File.WriteAllText(Path.Combine(directory,"continuous-tests.txt"),"PASS "+checks+" checks: single HWND, shortest travel, mid-flight continuity, label/action binding, 200 rapid retargets per DPI, settled/reduced-motion states, fixed window position and no focus capture.\r\nOwn nonactivating test windows, synthetic background, harmless counter actions; no external input sent.\r\nSoftware render/submit P50 ms: "+timings[timings.Count/2].ToString("F3")+"\r\nSoftware render/submit P95 ms: "+timings[(int)(timings.Count*.95)].ToString("F3")+"\r\nNot physical input latency, actual display FPS or DWM first-present timing.\r\n");
 }
}
}
