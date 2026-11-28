using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
namespace NEXA {
public sealed class ForegroundSnapshot {
 public readonly IntPtr Window;public readonly bool Blocked,Shell,ContextAllowed;public readonly string Reason,ProcessName,ExecutablePath,ApplicationId;
 public ForegroundSnapshot(IntPtr window,bool blocked,string reason,string process,bool shell,bool contextAllowed=true,string executablePath=null,string applicationId=null){ApplicationId=applicationId;ExecutablePath=executablePath;ContextAllowed=contextAllowed&&!blocked;Window=window;Blocked=blocked;Reason=reason;ProcessName=process;Shell=shell;}
}
public static class ForegroundPolicy {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr w,StringBuilder name,int count);
 [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr w);
 [DllImport("kernel32.dll",SetLastError=true)]static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
 [DllImport("kernel32.dll")]static extern IntPtr GetCurrentProcess();
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool QueryFullProcessImageName(IntPtr process,uint flags,StringBuilder name,ref uint size);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
 [DllImport("advapi32.dll",SetLastError=true)]static extern bool GetTokenInformation(IntPtr token,int type,IntPtr data,int size,out int required);
 [DllImport("advapi32.dll")]static extern IntPtr GetSidSubAuthorityCount(IntPtr sid);
 [DllImport("advapi32.dll")]static extern IntPtr GetSidSubAuthority(IntPtr sid,uint index);
 [DllImport("shell32.dll")]static extern int SHQueryUserNotificationState(out int state);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern int GetApplicationUserModelId(IntPtr process,ref uint length,StringBuilder value);
 static string ApplicationIdFor(IntPtr process){try{uint length=0;int status=GetApplicationUserModelId(process,ref length,null);if(status!=122||length<2||length>2048)return null;var value=new StringBuilder((int)length);return GetApplicationUserModelId(process,ref length,value)==0?value.ToString():null;}catch{return null;}}
 public static bool IsShellClass(string name){return new[]{"Progman","WorkerW","Shell_TrayWnd","Shell_SecondaryTrayWnd","NotifyIconOverflowWindow","TopLevelWindowForOverflowXamlIsland"}.Contains(name);}
 public static bool BlockFullscreen(bool shell,bool maximized,bool coversMonitor,bool hasWindowFrame,int notificationState){return !shell&&coversMonitor&&(!hasWindowFrame||notificationState==3);}
 public static bool IsGame(string process,string windowClass,string title){string name=(process??"").ToLowerInvariant();if(new[]{"minecraft.windows.exe","minecraft.exe","cs2.exe","dota2.exe","valorant-win64-shipping.exe","league of legends.exe","overwatch.exe","rainbowsix.exe","fortniteclient-win64-shipping.exe","genshinimpact.exe","yuanshen.exe","starrail.exe"}.Contains(name))return true;if(windowClass=="UnityWndClass"||windowClass=="UnrealWindow")return true;bool java=name=="java.exe"||name=="javaw.exe";return java&&(windowClass=="GLFW30"||windowClass=="GLFW"||windowClass=="LWJGL")&&((title??"").IndexOf("Minecraft",StringComparison.OrdinalIgnoreCase)>=0||(title??"").Contains("我的世界"));}
 public static bool ContextIntegrityAllowed(int level){return level<0x3000;}
 public static bool HigherIntegrity(int foreground,int own){return foreground>own;}
 static bool Integrity(IntPtr process,out int level){level=0;IntPtr token;if(!OpenProcessToken(process,8,out token))return false;try{int required;GetTokenInformation(token,25,IntPtr.Zero,0,out required);if(required<=0)return false;IntPtr data=Marshal.AllocHGlobal(required);try{if(!GetTokenInformation(token,25,data,required,out required))return false;IntPtr sid=Marshal.ReadIntPtr(data);byte count=Marshal.ReadByte(GetSidSubAuthorityCount(sid));if(count==0)return false;level=Marshal.ReadInt32(GetSidSubAuthority(sid,(uint)(count-1)));return true;}finally{Marshal.FreeHGlobal(data);}}finally{CloseHandle(token);}}
 public static bool CurrentProcessIntegrity(out int level){return Integrity(GetCurrentProcess(),out level);}
 public static ForegroundSnapshot Evaluate(Config config){IntPtr window=N.GetForegroundWindow();if(window==IntPtr.Zero)return new ForegroundSnapshot(window,true,"No foreground window",null,false);var cls=new StringBuilder(256);GetClassName(window,cls,cls.Capacity);bool shell=IsShellClass(cls.ToString());uint pid;N.GetWindowThreadProcessId(window,out pid);IntPtr process=OpenProcess(0x1000,false,pid);string name=null,fullPath=null;try{
 if(process!=IntPtr.Zero){var path=new StringBuilder(2048);uint length=(uint)path.Capacity;if(QueryFullProcessImageName(process,0,path,ref length)){fullPath=path.ToString();name=Path.GetFileName(fullPath);}}
 if(name!=null&&config.Disabled.Any(n=>String.Equals(n,name,StringComparison.OrdinalIgnoreCase)||String.Equals(n,Path.GetFileNameWithoutExtension(name),StringComparison.OrdinalIgnoreCase)))return new ForegroundSnapshot(window,true,"Excluded application",name,shell);
 // Desktop and taskbar windows cover the monitor by design; they are not games.
 if(shell)return new ForegroundSnapshot(window,false,"Ready (desktop/taskbar)",name,true,true,fullPath);
 if(config.AutoGameMode){var gameTitle=new StringBuilder(512);N.GetWindowText(window,gameTitle,gameTitle.Capacity);if(IsGame(name,cls.ToString(),gameTitle.ToString()))return new ForegroundSnapshot(window,true,"Game detected: automatic input passthrough",name,false,false,fullPath);}
 if(process==IntPtr.Zero)return new ForegroundSnapshot(window,true,"Process query unavailable ("+Marshal.GetLastWin32Error()+")",name,false);
 int target,own;if(!Integrity(process,out target)||!CurrentProcessIntegrity(out own))return new ForegroundSnapshot(window,true,"Integrity query unavailable",name,false);
 if(HigherIntegrity(target,own))return new ForegroundSnapshot(window,true,"Foreground has higher privileges than NEXA",name,false);
 {N.RECT rect;if(N.GetWindowRect(window,out rect)){Rectangle b=System.Windows.Forms.Screen.FromHandle(window).Bounds;bool covers=rect.l<=b.Left&&rect.t<=b.Top&&rect.r>=b.Right&&rect.b>=b.Bottom;bool frame=(N.GetWindowLong(window,-16)&0x00C40000)!=0;int notification=0;if(covers)try{SHQueryUserNotificationState(out notification);}catch{}if(BlockFullscreen(false,IsZoomed(window),covers,frame,notification))return new ForegroundSnapshot(window,config.BlockFullscreen,"Fullscreen application: context disabled",name,false,false);}}
 return new ForegroundSnapshot(window,false,"Ready",name,false,ContextIntegrityAllowed(target),fullPath,ApplicationIdFor(process));
 }catch(Exception ex){return new ForegroundSnapshot(window,true,"Foreground check failed: "+ex.GetType().Name,name,shell);}finally{if(process!=IntPtr.Zero)CloseHandle(process);}}
}
}
