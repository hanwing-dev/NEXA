using System.Drawing;
using System.Reflection;
[assembly:AssemblyTitle("NEXA")]
[assembly:AssemblyProduct("NEXA")]
[assembly:AssemblyDescription("NEXA 全局圆环启动器")]
[assembly:AssemblyVersion("0.11.1.0")]
[assembly:AssemblyFileVersion("0.11.1.0")]
namespace NEXA {
public static class Brand {
 public const string Name="NEXA";public static string Version{get{return Assembly.GetExecutingAssembly().GetName().Version.ToString(3);}}
 public static readonly Icon AppIcon=Load();
 static Icon Load(){using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("NEXA.Brand.ico"))using(var icon=new Icon(stream))return (Icon)icon.Clone();}
}
}
