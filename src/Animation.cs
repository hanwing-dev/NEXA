using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
namespace NEXA {
public sealed class RingMotion {
 public const double OpenDuration=80,HoverDuration=70;
 double opened,changed;double[] weights=new double[0],from=new double[0];int target=-1;bool enabled;public bool Opening{get;private set;}public bool Neutral{get{for(int i=0;i<weights.Length;i++)if(weights[i]>.0001)return false;return true;}}public bool Initialized{get;private set;}public bool Running{get;private set;}public double Scale{get;private set;}public byte Alpha{get;private set;}
 public RingMotion(){Scale=1;Alpha=255;}
 public static double Now{get{return Stopwatch.GetTimestamp()*1000.0/Stopwatch.Frequency;}}
 public static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return 1-Math.Pow(1-t,3);}
 public static double Pop(double t){t=Math.Max(0,Math.Min(1,t));double x=t-1;return 1+2.4*x*x*x+1.4*x*x;}
 public void Open(int count,double now,bool animate){weights=new double[count];from=new double[count];opened=changed=now;target=-1;enabled=animate;Initialized=true;Sample(now);}
 public void Select(int index,double now){if(!Initialized)return;Sample(now);Array.Copy(weights,from,weights.Length);target=index>=0&&index<weights.Length?index:-1;changed=now;Sample(now);}
 public bool Sample(double now){if(!Initialized){Running=false;return false;}double a=enabled?Pop((now-opened)/OpenDuration):1,b=enabled?Pop((now-changed)/HoverDuration):1;Scale=.84+.16*a;Alpha=(byte)Math.Round(255*(.70+.30*Math.Min(1,a)));for(int i=0;i<weights.Length;i++)weights[i]=Math.Max(0,Math.Min(1.12,from[i]+((i==target?1.0:0)-from[i])*b));Opening=enabled&&now-opened<OpenDuration;Running=Opening||enabled&&now-changed<HoverDuration;return Running;}
 public double Weight(int index){return index>=0&&index<weights.Length?weights[index]:0;}
 public void Clear(){Opening=Initialized=Running=false;Scale=1;Alpha=255;weights=from=new double[0];target=-1;}
}
// Uses the existing UI pulse; retargeting starts from the current value.
public sealed class LayerEmphasis {
 public const double Duration=70;
 double from,target,started;public double Value{get;private set;}public bool Running{get;private set;}
 public void Set(bool secondary,double now,bool animate){double next=secondary?1:0;if(next==target)return;Sample(now);from=Value;target=next;started=now;Running=animate&&from!=target;if(!Running)Value=target;}
 public bool Sample(double now){double previous=Value;if(Running){double t=Math.Max(0,Math.Min(1,(now-started)/Duration));Value=from+(target-from)*t*t*(3-2*t);if(t>=1){Value=target;Running=false;}}return Math.Abs(Value-previous)>.00001;}
 public void Clear(){from=target=Value=0;Running=false;}
}
public sealed class AnimationPulse:IDisposable {
 [DllImport("winmm.dll")]static extern uint timeBeginPeriod(uint period);[DllImport("winmm.dll")]static extern uint timeEndPeriod(uint period);bool highResolution;readonly IntPtr window;readonly System.Threading.Timer timer;volatile bool running,disposed;int queued;public bool Running{get{return running;}}
 public AnimationPulse(IntPtr handle){window=handle;timer=new System.Threading.Timer(_=>{if(running&&Interlocked.Exchange(ref queued,1)==0&&!N.PostMessage(window,0x8060,IntPtr.Zero,IntPtr.Zero))Interlocked.Exchange(ref queued,0);},null,Timeout.Infinite,Timeout.Infinite);}
 public void Start(){if(disposed)return;if(!running&&!highResolution)highResolution=timeBeginPeriod(1)==0;running=true;timer.Change(16,16);}
 public void Acknowledge(){Interlocked.Exchange(ref queued,0);}
 public void Stop(){running=false;if(highResolution){timeEndPeriod(1);highResolution=false;}if(disposed)return;timer.Change(Timeout.Infinite,Timeout.Infinite);Interlocked.Exchange(ref queued,0);}
 public void Dispose(){Stop();disposed=true;timer.Dispose();}
}
public static class SystemMotion {
 [DllImport("user32.dll",EntryPoint="SystemParametersInfoW")]static extern bool SystemParametersInfo(uint action,uint parameter,[MarshalAs(UnmanagedType.Bool)]out bool value,uint flags);
 public static bool Allowed{get{bool enabled;return !SystemParametersInfo(0x1042,0,out enabled,0)||enabled;}}
}
}
