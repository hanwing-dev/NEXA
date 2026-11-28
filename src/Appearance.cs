using System;
using Microsoft.Win32;
using System.Windows.Forms;
namespace NEXA {
public sealed class AppearanceState {
 public readonly bool Dark,Transparency;
 public AppearanceState(bool dark,bool transparency){Dark=dark;Transparency=transparency;}
}
public static class Appearance {
 public static bool ResolveDark(bool followSystem,string manual,object appsUseLightTheme){if(!followSystem)return manual=="dark";return appsUseLightTheme is int&&(int)appsUseLightTheme==0;}
 public static AppearanceState Read(Config config){object light=1,transparency=1;try{using(var key=Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize")){if(key!=null){light=key.GetValue("AppsUseLightTheme",1);transparency=key.GetValue("EnableTransparency",1);}}}catch{}return new AppearanceState(ResolveDark(config.FollowSystemTheme,config.Theme,light),config.FrostedGlass&&!SystemInformation.HighContrast&&!(transparency is int&&(int)transparency==0));}
}
}
