using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;
namespace NEXA {
public sealed class AppEntry {public AppEntry[] Extensions;public string Name{get;set;}public string Path{get;set;}public string Arguments{get;set;}public string ExecutablePath{get;set;}public string ActionType{get;set;}public string IconId{get;set;}public AppEntry(){ActionType="launch";IconId="auto";}}
public sealed class Config {
 public ExtensionOptions ExtensionMenu=new ExtensionOptions();public const int CurrentSchema=4;public int SchemaVersion=CurrentSchema;public InteractionOptions Interaction=new InteractionOptions();public AppEntry[] MoreApps=InteractionDefaults.More(); public string Trigger="XButton1"; public string Theme="dark";public bool FollowSystemTheme=true,FrostedGlass=true,Animations=true,ShowCenterText=true;
 public int DeadZone=50,OuterRadius=210,TapMilliseconds=180,TapDistance=6;
 public ContextOptions Contexts=new ContextOptions();public string IconPackRevision="";public bool AutoGameMode=true;public bool BlockFullscreen=true; public string[] Disabled=new string[0];
 public AppEntry[] Apps= new[]{ E("Explorer","explorer.exe"), E("Notepad","notepad.exe"), E("Calculator","calc.exe"), E("Terminal","cmd.exe"), E("Paint","mspaint.exe"), E("Settings","ms-settings:"), E("Task Manager","taskmgr.exe"), E("Control Panel","control.exe") };
 static AppEntry E(string n,string p){return new AppEntry{Name=n,Path=p,Arguments=""};}
 public static string FilePath { get {return System.IO.Path.Combine(BrandMigration.DataRoot,"config.json");} }
 [ScriptIgnore]public string LoadNotice{get;private set;}
 public void Validate(){if(SchemaVersion!=1&&SchemaVersion!=2&&SchemaVersion!=3&&SchemaVersion!=4)throw new Exception("不支持此配置版本，原配置文件已保留。"); if(Apps==null||Apps.Length!=8||Apps.Any(a=>a==null))throw new Exception("圆盘需要 8 个位置，不使用的位置可以留空。");if(!new[]{"XButton1","XButton2","Middle","F8"}.Contains(Trigger))throw new Exception("请选择有效的触发按键。");if(Theme!="dark"&&Theme!="light")throw new Exception("请选择有效的颜色模式。");if(DeadZone<10||OuterRadius<=DeadZone||OuterRadius>600||TapMilliseconds<0||TapMilliseconds>1000||TapDistance<0||TapDistance>30)throw new Exception("取消半径或短按参数无效；外圈半径必须大于中心半径。"); if(Disabled==null)Disabled=new string[0];for(int i=0;i<Apps.Length;i++){var entry=Apps[i];if(String.IsNullOrWhiteSpace(entry.Name)&&String.IsNullOrWhiteSpace(entry.Path))entry.ActionType="none";if(entry.ActionType!="none"&&String.IsNullOrWhiteSpace(entry.Name))entry.Name=GuessName(entry.Path,i);try{ActionFactory.Validate(entry);}catch(Exception ex){throw new Exception("第 "+(i+1)+" 个圆盘项："+ex.Message+" 不需要的位置请选择“留空 / 不执行”。");}}if(ExtensionMenu==null)ExtensionMenu=new ExtensionOptions();ExtensionMenu.Validate();if(Contexts==null)Contexts=new ContextOptions();Contexts.Validate();InteractionDefaults.Validate(this);SchemaVersion=CurrentSchema;}
 static string GuessName(string target,int index){try{string name=System.IO.Path.GetFileNameWithoutExtension(target??"");if(!String.IsNullOrWhiteSpace(name))return name;}catch{}return "圆盘项 "+(index+1);}
 public static Config Parse(string json){var c=new JavaScriptSerializer().Deserialize<Config>(json);if(c==null)throw new Exception("配置文件内容为空。");if(c.SchemaVersion!=1&&c.SchemaVersion!=2&&c.SchemaVersion!=3&&c.SchemaVersion!=4)throw new Exception("不支持此配置版本，原配置文件已保留。");var notes=new List<string>();var original=c.Apps??new AppEntry[0];if(original.Length!=8)notes.Add("圆盘位置已临时补齐为 8 个；原文件未改动");var normalized=new AppEntry[8];for(int i=0;i<8;i++){var entry=i<original.Length?original[i]:null;if(entry==null){normalized[i]=new AppEntry{Name="",Path="",Arguments="",ActionType="none"};continue;}if(String.IsNullOrEmpty(entry.ActionType))entry.ActionType="launch";if(String.IsNullOrEmpty(entry.IconId))entry.IconId="auto";try{ExtensionPresets.Validate(entry.Extensions);}catch{entry.Extensions=new AppEntry[0];notes.Add("第 "+(i+1)+" 项拓展功能无效，已临时停用拓展，原应用保留");}if(entry.ActionType!="none"&&String.IsNullOrWhiteSpace(entry.Path)){entry.ActionType="none";notes.Add("第 "+(i+1)+" 项缺少目标，已临时停用");}if(entry.ActionType!="none"&&String.IsNullOrWhiteSpace(entry.Name))entry.Name=GuessName(entry.Path,i);try{ActionFactory.Validate(entry);}catch{entry.ActionType="none";notes.Add("第 "+(i+1)+" 项配置无效，已临时停用");}normalized[i]=entry;}c.Apps=normalized;InteractionDefaults.Normalize(c,notes);c.Validate();c.LoadNotice=String.Join("；",notes);return c;}
 public static Config Read(){if(!File.Exists(FilePath))return new Config();return Parse(File.ReadAllText(FilePath));}
 public void Save(){Validate();Directory.CreateDirectory(System.IO.Path.GetDirectoryName(FilePath));string t=FilePath+"."+Guid.NewGuid()+".tmp";File.WriteAllText(t,new JavaScriptSerializer().Serialize(this));if(File.Exists(FilePath))File.Replace(t,FilePath,FilePath+".bak");else File.Move(t,FilePath);}
}
public interface IAction {void Execute();}
public interface ICompletingAction:IAction {void Execute(Action<ActionResult> finished);}
public sealed class RingItem {public AppEntry ExtensionRoot;public string Id,Name,ActionLabel,ActionGlyph,ShortLabel;public Icon Icon;public Bitmap Artwork;public IAction Action;public bool Current,CustomIcon,Empty;}
public interface IContentProvider {string Id{get;} RingItem[] Items {get;}}
public sealed class ContextInput {public Point Cursor;public IntPtr HoveredWindow,ForegroundWindow;public object HoveredObject;}
public interface IContextProvider {string Choose(ContextInput input);}
public sealed class ContentRegistry {
 readonly List<IContentProvider> providers=new List<IContentProvider>();
 public void Register(IContentProvider provider){providers.RemoveAll(p=>p.Id==provider.Id);providers.Add(provider);}
 public IContentProvider Resolve(string id){return providers.FirstOrDefault(p=>p.Id==id)??providers.First();}
 public IContentProvider[] Providers{get{return providers.ToArray();}}
}
public class DefaultContext:IContextProvider {public string Preferred="apps";public virtual string Choose(ContextInput input){return Preferred;}}
public enum TriggerKind {Begin=0x8001,Move=0x8002,Wheel=0x8003,Commit=0x8004,Cancel=0x8005,Unavailable=0x8050}
public sealed class TriggerSignal {public TriggerKind Kind;public int X,Y;public long Timestamp;}
public interface ITrigger:IDisposable {event Action<TriggerSignal> Signal;void Start();}
public static class Geometry {
 public static int Select(Point origin,Point cursor,double scale,int dead,int outer,int count){double x=(cursor.X-origin.X)/scale,y=(cursor.Y-origin.Y)/scale,r=Math.Sqrt(x*x+y*y);if(r<dead||r>outer||count==0)return -1;double a=(Math.Atan2(y,x)+Math.PI/2+Math.PI*2)%(Math.PI*2);return (int)Math.Floor(a/(Math.PI*2/count))%count;}
 public static Point Clamp(Point p,Rectangle bounds,int radius){return new Point(Math.Max(bounds.Left+radius,Math.Min(bounds.Right-radius,p.X)),Math.Max(bounds.Top+radius,Math.Min(bounds.Bottom-radius,p.Y)));}
}
public sealed class SwitchAction:IAction {readonly IntPtr hwnd;public SwitchAction(IntPtr h){hwnd=h;}public void Execute(){if(!N.IsWindow(hwnd))return;if(N.IsIconic(hwnd))N.ShowWindow(hwnd,9);if(!N.SetForegroundWindow(hwnd)){N.FLASHWINFO f=new N.FLASHWINFO();f.cbSize=(uint)Marshal.SizeOf(f);f.hwnd=hwnd;f.dwFlags=3;f.uCount=2;N.FlashWindowEx(ref f);}}}
public sealed class LaunchAction:IAction {readonly AppEntry app;readonly WindowProvider windows;public LaunchAction(AppEntry a,WindowProvider w){app=a;windows=w;}public void Execute(){string key=null;try{key=System.IO.Path.GetFileNameWithoutExtension(String.IsNullOrEmpty(app.ExecutablePath)?app.Path:app.ExecutablePath);}catch{}if(String.IsNullOrWhiteSpace(app.Arguments)&&!String.IsNullOrEmpty(key)&&windows!=null)foreach(var item in windows.Items){if(item.Id.StartsWith(key+":",StringComparison.OrdinalIgnoreCase)){item.Action.Execute();return;}}if(InstalledApps.IsShellTarget(app.Path))Process.Start(new ProcessStartInfo("explorer.exe",InstalledApps.ShellArgument(app.Path)){UseShellExecute=true});else Process.Start(new ProcessStartInfo(app.Path,app.Arguments??""){UseShellExecute=true});}}
public sealed class WindowProvider:IContentProvider,IDisposable {
 public string Id{get{return "windows";}} RingItem[] items=new RingItem[0];public RingItem[] Items{get{return items;}}
 public void Refresh(Action<Action> publish){var list=new List<RingItem>();IntPtr fg=N.GetForegroundWindow();N.EnumWindows(delegate(IntPtr h,IntPtr l){if(!N.IsWindowVisible(h)||N.GetWindow(h,4)!=IntPtr.Zero||(N.GetWindowLong(h,-20)&0x80)!=0)return true;int cloaked=0;N.DwmGetWindowAttribute(h,14,out cloaked,4);if(cloaked!=0)return true;var title=new System.Text.StringBuilder(512);N.GetWindowText(h,title,512);if(title.Length==0)return true;uint pid;N.GetWindowThreadProcessId(h,out pid);if(pid==Process.GetCurrentProcess().Id)return true;try{using(var p=Process.GetProcessById((int)pid)){Icon icon=null;string executable=null;try {executable=p.MainModule.FileName;icon=Icon.ExtractAssociatedIcon(executable);}catch{}list.Add(new RingItem{Id=p.ProcessName+":"+h,Name=title.ToString(),Icon=icon,Action=executable==null?(IAction)new SwitchAction(h):new DescribedAction(new SwitchAction(h),new AppEntry{Name=p.ProcessName,Path=executable,ActionType="launch"}),Current=h==fg});}}catch{}return true;},IntPtr.Zero);publish(()=>{var old=items;items=list.ToArray();foreach(var i in old)if(i.Icon!=null)i.Icon.Dispose();});}
 public void Dispose(){foreach(var i in items)if(i.Icon!=null)i.Icon.Dispose();}
}
public sealed class AppProvider:IContentProvider,IDisposable {
 public string Id{get{return "apps";}}public RingItem[] Items{get;private set;}volatile bool disposed;
 public AppProvider(Config c,WindowProvider w,Action<string> functions=null,Func<Action,bool> publish=null){Items=c.Apps.Select((entry,index)=>new {Entry=entry,Index=index}).Where(slot=>c.Interaction.FixedDirections||(slot.Entry!=null&&slot.Entry.ActionType!="none"&&!String.IsNullOrWhiteSpace(slot.Entry.Path))).Select(slot=>{var a=slot.Entry;if(a==null||a.ActionType=="none"||String.IsNullOrWhiteSpace(a.Path))return new RingItem{Id="app:"+slot.Index,Name="空位",Empty=true};var artwork=AppleIcons.Create(a);var item=new RingItem{Id="app:"+slot.Index,Name=String.IsNullOrWhiteSpace(a.Name)?"未配置":a.Name,ExtensionRoot=a.ActionType=="launch"?a:null,Artwork=artwork??NativeArtwork.Cached(a,256)??NativeArtwork.Placeholder(256),CustomIcon=true,Action=ActionFactory.Create(a,w,functions)};if(artwork==null&&publish!=null)NativeArtwork.Request(a,256,bitmap=>{if(disposed){bitmap.Dispose();return;}if(!publish(()=>{if(disposed){bitmap.Dispose();return;}var old=item.Artwork;item.Artwork=bitmap;if(old!=null)old.Dispose();}))bitmap.Dispose();});return item;}).ToArray();}
 public void Dispose(){disposed=true;foreach(var item in Items){if(item.Icon!=null)item.Icon.Dispose();if(item.Artwork!=null)item.Artwork.Dispose();}}
}
public static class N {
 public delegate IntPtr Hook(int n,IntPtr w,IntPtr l);public delegate bool EnumProc(IntPtr h,IntPtr l);
 [StructLayout(LayoutKind.Sequential)] public struct P{public int x,y;}
 [StructLayout(LayoutKind.Sequential)] public struct Mouse{public P pt;public uint data,flags,time;public UIntPtr extra;}
 [StructLayout(LayoutKind.Sequential)] public struct Key{public uint vk,scan,flags,time;public UIntPtr extra;}
 [StructLayout(LayoutKind.Sequential)] public struct MI{public int dx,dy;public uint mouseData,flags,time;public UIntPtr extra;}
 [StructLayout(LayoutKind.Sequential)] public struct Input{public uint type;public MI mi;}
 [StructLayout(LayoutKind.Sequential)] public struct MSG{public IntPtr hwnd;public uint message;public UIntPtr wParam;public IntPtr lParam;public uint time;public P pt;}
 [StructLayout(LayoutKind.Sequential)] public struct RECT{public int l,t,r,b;}
 [StructLayout(LayoutKind.Sequential)] public struct MEMORY{public uint length,load;public ulong total,avail,pageTotal,pageAvail,virtualTotal,virtualAvail,extended;}
 [StructLayout(LayoutKind.Sequential)]public struct FLASHWINFO{public uint cbSize;public IntPtr hwnd;public uint dwFlags,uCount,timeout;}
 [DllImport("user32.dll",SetLastError=true)]public static extern IntPtr SetWindowsHookEx(int id,Hook proc,IntPtr mod,uint thread);
 [DllImport("user32.dll")]public static extern bool UnhookWindowsHookEx(IntPtr h);
 [DllImport("user32.dll")]public static extern IntPtr CallNextHookEx(IntPtr h,int n,IntPtr w,IntPtr l);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]public static extern IntPtr GetModuleHandle(string s);
 [DllImport("kernel32.dll")]public static extern uint GetCurrentThreadId();
 [DllImport("user32.dll")]public static extern bool PeekMessage(out MSG m,IntPtr h,uint a,uint b,uint remove);
 [DllImport("user32.dll")]public static extern int GetMessage(out MSG m,IntPtr h,uint a,uint b);
 [DllImport("user32.dll")]public static extern bool PostThreadMessage(uint t,uint m,IntPtr w,IntPtr l);
 [DllImport("user32.dll")]public static extern bool PostMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 [DllImport("user32.dll")]public static extern bool GetCursorPos(out P p);
 [DllImport("user32.dll")]public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]public static extern IntPtr WindowFromPoint(P p);
 [DllImport("user32.dll")]public static extern bool GetWindowRect(IntPtr h,out RECT r);
 [DllImport("user32.dll")]public static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")]public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]public static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")]public static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")]public static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]public static extern bool ShowWindow(IntPtr h,int mode);
 [DllImport("user32.dll")]public static extern bool FlashWindowEx(ref FLASHWINFO f);
 [DllImport("user32.dll")]public static extern IntPtr GetWindow(IntPtr h,uint cmd);
 [DllImport("user32.dll")]public static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]public static extern int GetWindowText(IntPtr h,System.Text.StringBuilder text,int max);
 [DllImport("user32.dll")]public static extern bool EnumWindows(EnumProc cb,IntPtr l);
 [DllImport("user32.dll")]public static extern uint SendInput(uint n,Input[] inputs,int size);
 [DllImport("user32.dll")]public static extern bool SetProcessDpiAwarenessContext(IntPtr c);
 [DllImport("user32.dll")]public static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("shcore.dll")]public static extern int GetDpiForMonitor(IntPtr h,int type,out uint x,out uint y);
 [DllImport("user32.dll")]public static extern IntPtr MonitorFromPoint(P p,uint flags);
 [DllImport("dwmapi.dll")]public static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int val,int size);
 [DllImport("kernel32.dll")]public static extern bool GlobalMemoryStatusEx(ref MEMORY m);
 [DllImport("kernel32.dll")]public static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
}
public sealed class HookTrigger:ITrigger {
 NativeInputEngine native;public IntPtr NativeWindow;Point cursor,originValue;bool manualCursor;long startedValue,invocationValue,pressesValue;bool hooksValue;int hookErrorValue;ForegroundSnapshot gateValue=new ForegroundSnapshot(IntPtr.Zero,true,"Starting",null,false);public long ActiveGeneration{get{return native!=null?native.Snapshot.Generation:0;}}public bool NativeActive{get{return native!=null;}}public void RefreshHeartbeat(){if(native!=null)native.UpdateGate(gateValue);}public event Action<TriggerSignal> Signal;readonly Config config;readonly Thread thread;N.Hook mouse,key;IntPtr mh,kh;uint tid;int movePending;public void ConsumeMovement(){Interlocked.Exchange(ref movePending,0);}public bool IsHeld{get{return native!=null?native.Snapshot.Held!=0:session.Held||escapeOwned;}}public int MovementDistance{get{return native!=null?native.Snapshot.Distance:session.MaxDistance;}}readonly InputSession session=new InputSession();bool held{get{return session.Held;}} IntPtr pressForeground;volatile bool abortRequested;volatile bool stopping;public void CancelOwned(){abortRequested=true;if(native!=null)native.Cancel();}public ForegroundSnapshot Gate{get{return gateValue;}set{gateValue=value;RefreshHeartbeat();}}public bool HooksReady{get{return native!=null?native.Snapshot.Ready!=0:hooksValue;}set{hooksValue=value;}}public int HookError{get{return native!=null?native.Snapshot.Error:hookErrorValue;}set{hookErrorValue=value;}}public long InvocationEpoch{get{return native!=null?native.Snapshot.Invocation:invocationValue;}set{invocationValue=value;}}long inputEpoch;public long InputEpoch{get{return native!=null?native.Snapshot.Epoch:Interlocked.Read(ref inputEpoch);}}public long TriggerPresses{get{return native!=null?native.Snapshot.Presses:pressesValue;}}public string LastPressReason="No configured trigger received";bool CanBegin(){var state=Gate;return AllowInjected||(!state.Blocked&&N.GetForegroundWindow()==state.Window);}public bool AllowInjected;bool escapeOwned;public volatile bool Bypass;public IntPtr Foreground;public Point Origin{get{return native!=null?new Point(native.Snapshot.OriginX,native.Snapshot.OriginY):originValue;}set{originValue=value;}}public Point Cursor{get{if(native!=null&&!manualCursor){var state=native.Snapshot;return new Point(state.X,state.Y);}return cursor;}set{cursor=value;manualCursor=true;}}public long Started{get{return native!=null?native.Snapshot.Started:startedValue;}set{startedValue=value;}}public List<double> Timings=new List<double>();public bool Diagnostics;
 public HookTrigger(Config c){config=c;thread=new Thread(Loop){IsBackground=true,Name="NEXA input",Priority=ThreadPriority.AboveNormal};}
 void Emit(int kind,IntPtr x,IntPtr y){var handler=Signal;if(handler!=null)handler(new TriggerSignal{Kind=(TriggerKind)kind,X=x.ToInt32(),Y=y.ToInt32(),Timestamp=Stopwatch.GetTimestamp()});}
 public void Start(){if(NativeWindow!=IntPtr.Zero&&!Diagnostics){native=new NativeInputEngine(NativeWindow,config);RefreshHeartbeat();for(int i=0;i<100&&native.Snapshot.Ready==0&&native.Snapshot.Error==0;i++)Thread.Sleep(5);if(native.Snapshot.Ready==0){int error=native.Snapshot.Error;native.Dispose();native=null;throw new System.ComponentModel.Win32Exception(error,"原生输入钩子未能安装。");}}else thread.Start();}void Loop(){tid=N.GetCurrentThreadId();N.MSG initial;N.PeekMessage(out initial,IntPtr.Zero,0,0,0);if(stopping)return;mouse=Mouse;key=Keyboard;mh=N.SetWindowsHookEx(14,mouse,N.GetModuleHandle(null),0);if(mh==IntPtr.Zero)HookError=Marshal.GetLastWin32Error();kh=N.SetWindowsHookEx(13,key,N.GetModuleHandle(null),0);if(kh==IntPtr.Zero)HookError=Marshal.GetLastWin32Error();if(mh==IntPtr.Zero||kh==IntPtr.Zero){if(mh!=IntPtr.Zero)N.UnhookWindowsHookEx(mh);if(kh!=IntPtr.Zero)N.UnhookWindowsHookEx(kh);Emit(0x8050,IntPtr.Zero,IntPtr.Zero);return;}HooksReady=true;N.MSG msg;while(!stopping&&N.GetMessage(out msg,IntPtr.Zero,0,0)>0){}HooksReady=false;N.UnhookWindowsHookEx(mh);N.UnhookWindowsHookEx(kh);}
 IntPtr Mouse(int n,IntPtr w,IntPtr l){long start=Diagnostics?Stopwatch.GetTimestamp():0;if(n<0)return N.CallNextHookEx(mh,n,w,l);int message=w.ToInt32();if(message==0x200&&!held)return N.CallNextHookEx(mh,n,w,l);var m=new N.Mouse{pt=new N.P{x=Marshal.ReadInt32(l,0),y=Marshal.ReadInt32(l,4)},data=(uint)Marshal.ReadInt32(l,8),flags=(uint)Marshal.ReadInt32(l,12)};if((m.flags&1)!=0&&!AllowInjected)return N.CallNextHookEx(mh,n,w,l);int v=w.ToInt32(),button=(int)(m.data>>16);bool match=config.Trigger=="Middle"?(v==0x207||v==0x208):((config.Trigger=="XButton1"&&button==1)||(config.Trigger=="XButton2"&&button==2))&&(v==0x20b||v==0x20c);if(!match&&v!=0x200)Interlocked.Increment(ref inputEpoch);if(!held&&(v==0x202||v==0x205))Emit(0x8006,IntPtr.Zero,IntPtr.Zero);bool consume=false;Point p=new Point(m.pt.x,m.pt.y);if(match){if(v==0x20b||v==0x207){Interlocked.Increment(ref pressesValue);LastPressReason=Gate.Reason;if(CanBegin()&&!held){Begin(p);consume=true;}}else if(held){End(p,true);consume=true;}}else if(held&&v==0x200){Cursor=p;session.Move(p);}else if(held&&v==0x20a){session.Interact();Emit(0x8003,new IntPtr((short)(m.data>>16)),IntPtr.Zero);consume=true;}
 if(Diagnostics){lock(Timings){if(Timings.Count<100000)Timings.Add((Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency);}}return consume?new IntPtr(1):N.CallNextHookEx(mh,n,w,l);}
 IntPtr Keyboard(int n,IntPtr w,IntPtr l){if(n<0)return N.CallNextHookEx(kh,n,w,l);var k=(N.Key)Marshal.PtrToStructure(l,typeof(N.Key));if((k.flags&16)!=0)return N.CallNextHookEx(kh,n,w,l);if(!(config.Trigger=="F8"&&k.vk==119))Interlocked.Increment(ref inputEpoch);if(k.vk==27){bool down=w.ToInt32()==0x100||w.ToInt32()==0x104;if(down&&(held||escapeOwned)){escapeOwned=true;session.Cancel();Emit(0x8005,IntPtr.Zero,IntPtr.Zero);return new IntPtr(1);}if(!down&&escapeOwned){escapeOwned=false;return new IntPtr(1);}}if(config.Trigger=="F8"&&k.vk==119){N.P p;N.GetCursorPos(out p);if(w.ToInt32()==0x100){if(held)return new IntPtr(1);Interlocked.Increment(ref pressesValue);LastPressReason=Gate.Reason;if(CanBegin()){Begin(new Point(p.x,p.y));return new IntPtr(1);}}else if(w.ToInt32()==0x101&&held){End(new Point(p.x,p.y),false);return new IntPtr(1);}}return N.CallNextHookEx(kh,n,w,l);}
 void Begin(Point p){InvocationEpoch=InputEpoch;Interlocked.Exchange(ref movePending,0);abortRequested=false;pressForeground=N.GetForegroundWindow();Origin=Cursor=p;Started=Stopwatch.GetTimestamp();session.Begin(p,Started*1000.0/Stopwatch.Frequency);Emit(0x8001,new IntPtr(p.X),new IntPtr(p.Y));}
 void End(Point p,bool replay){Interlocked.Increment(ref inputEpoch);if(abortRequested||(!AllowInjected&&(N.GetForegroundWindow()!=pressForeground||!CanBegin())))session.Cancel();bool canceled=session.Canceled;bool tap=session.End(p,Stopwatch.GetTimestamp()*1000.0/Stopwatch.Frequency,replay&&!AllowInjected,config.TapDistance,config.TapMilliseconds);Emit((tap||canceled)?0x8005:0x8004,new IntPtr(p.X),new IntPtr(p.Y));if(tap){uint b=config.Trigger=="XButton2"?2u:1u;bool middle=config.Trigger=="Middle";N.Input[] input={new N.Input{mi=new N.MI{mouseData=middle?0:b,flags=middle?0x20u:0x80u}},new N.Input{mi=new N.MI{mouseData=middle?0:b,flags=middle?0x40u:0x100u}}};if(!MouseReplay.Click(input,events=>N.SendInput((uint)events.Length,events,Marshal.SizeOf(typeof(N.Input)))))Emit(0x8051,IntPtr.Zero,IntPtr.Zero);}}

 public void Dispose(){if(native!=null){native.Dispose();native=null;return;}stopping=true;abortRequested=true;if(tid!=0)N.PostThreadMessage(tid,0x12,IntPtr.Zero,IntPtr.Zero);thread.Join(1000);}
}
}

