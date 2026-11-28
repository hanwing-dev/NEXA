using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;
[assembly:AssemblyTitle("NEXA Setup")]
[assembly:AssemblyProduct("NEXA")]
[assembly:AssemblyVersion("0.11.1.0")]
[assembly:AssemblyFileVersion("0.11.1.0")]
public static class Setup {
 const string Product="NEXA";static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","NEXA");
 [STAThread]public static void Main(string[] args){Application.EnableVisualStyles();try{if(args.Length==2&&args[0]=="--extract"){Extract(args[1]);return;}bool uninstall=args.Contains("--uninstall");if(Process.GetProcesses().Any(p=>p.Id!=Process.GetCurrentProcess().Id&&(p.ProcessName=="NEXA"||(p.ProcessName.StartsWith("NEXA-",StringComparison.OrdinalIgnoreCase)&&!p.ProcessName.Contains("Setup"))||p.ProcessName=="ZERO"||p.ProcessName.StartsWith("ZERO-",StringComparison.OrdinalIgnoreCase)))){MessageBox.Show("安装或卸载前，请先从托盘菜单退出 NEXA。",Product);return;}if(MessageBox.Show(uninstall?"确定卸载 NEXA？你的配置会保留。":"为当前用户安装 NEXA？\n无需管理员权限，无需联网。\n\n"+Root,Product,MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
 string reg="Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\NEXA.Phase1";string shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),"Programs","NEXA.lnk");
 if(uninstall){string exe=Path.Combine(Root,"NEXA.exe");if(File.Exists(exe))File.Delete(exe);if(File.Exists(shortcut))File.Delete(shortcut);Registry.CurrentUser.DeleteSubKeyTree(reg,false);MessageBox.Show("NEXA 已卸载。配置和小型卸载程序已保留，可手动删除。",Product);return;}
 Extract(Root);string uninstaller=Path.Combine(Root,"Uninstall.exe");if(!String.Equals(Application.ExecutablePath,uninstaller,StringComparison.OrdinalIgnoreCase))File.Copy(Application.ExecutablePath,uninstaller,true);
 using(var key=Registry.CurrentUser.CreateSubKey(reg)){key.SetValue("DisplayName",Product);key.SetValue("DisplayVersion","0.11.1");key.SetValue("Publisher","NEXA");key.SetValue("InstallLocation",Root);key.SetValue("DisplayIcon",Path.Combine(Root,"NEXA.exe"));key.SetValue("UninstallString","\""+uninstaller+"\" --uninstall");key.SetValue("NoModify",1);key.SetValue("NoRepair",1);}
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));dynamic link=shell.CreateShortcut(shortcut);link.TargetPath=Path.Combine(Root,"NEXA.exe");link.WorkingDirectory=Root;link.Save();MessageBox.Show("NEXA 已安装。可从开始菜单启动，右键托盘图标打开设置。",Product);
 }catch(Exception ex){MessageBox.Show(ex.Message,Product,MessageBoxButtons.OK,MessageBoxIcon.Error);Environment.ExitCode=1;}}
 static void Extract(string folder){Directory.CreateDirectory(folder);using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("NEXA.exe"))using(var output=File.Create(Path.Combine(folder,"NEXA.exe"))){input.CopyTo(output);}}
}
