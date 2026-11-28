using System;using System.Drawing;using System.Linq;using System.Windows.Forms;
namespace NEXA {
public sealed partial class Settings {
 TabControl designedPages;Panel[] designViews;Label pageTitle,pageDescription;Panel designShell;FlowLayoutPanel navigation;
 readonly string[] pageNames={"圆盘内容","触发方式","情境与记忆","录制动作","外观","二级菜单与长按","游戏与兼容","关于 NEXA"};
 readonly string[] pageNotes={"选择一个位置，设置要打开的应用或功能。","选择呼出圆盘的按键，调整滑动选择范围。","按光标下的内容显示功能，记住常用操作。","只记录通过 NEXA 执行的动作，保存后可以一键运行。","调整颜色、毛玻璃和动画。","设置软件二级菜单和可选的长按圆盘。","游戏中自动让出按键，也可以手动排除应用。","版本与本地隐私说明。"};
 bool SettingsDark{get{var choice=theme.SelectedItem as Choice;return choice==null?Appearance.Read(config).Dark:choice.Key=="system"?Appearance.ResolveDark(true,config.Theme,ReadSystemLight()):choice.Key=="dark";}}
 static int? ReadSystemLight(){try{object value=Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",null);return value==null?(int?)null:Convert.ToInt32(value);}catch{return null;}}
 void BuildDesign(TabControl tabs){
 designedPages=tabs;var oldGeneral=tabs.TabPages[1].Controls[0];
 TabPage appearancePage=new TabPage(),advancedPage=new TabPage(),gamesPage=new TabPage(),aboutPage=new TabPage();tabs.TabPages.AddRange(new[]{appearancePage,advancedPage,gamesPage,aboutPage});
 // Reparent existing controls so their values and validation stay unchanged.
 Preferences(tabs.TabPages[1],"按住呼出，松开选择","短按仍保留原按键功能。",new[]{"触发按键","中心空白区大小","滑动最远距离"},new Control[]{trigger,dead,outer});
 Preferences(appearancePage,"外观与显示","默认使用系统图标；在圆盘内容 → 选择图标中导入图标包。",new[]{"颜色模式","透明磨砂","动画","圆心文字"},new Control[]{theme,glass,animations,centerText});
 Preferences(advancedPage,"软件二级菜单与长按","停留在应用图标上可展开二级菜单；具体功能在圆盘内容中编辑。",new[]{"二级菜单","停留时间（毫秒）","长按第二圆盘","长按时间（毫秒）","保留空位和方向"},new Control[]{extensionMenu,extensionDwell,longHold,holdTime,fixedDirections});
 Preferences(gamesPage,"游戏与按键保护","识别到游戏后暂停圆盘，切回普通应用自动恢复。",new[]{"自动游戏模式","全屏时不触发","手动排除应用"},new Control[]{gameMode,fullscreen,disabled});
 Preferences(aboutPage,"NEXA  "+Brand.Version,"开发预览版 · Windows 11 x64",new[]{"运行方式","隐私","配置位置"},new Control[]{new Label{Text="本地运行，无需登录。",AutoSize=true},new Label{Text="不上传使用数据。背景取样仅在内存中使用。",AutoSize=true},new Label{Text=System.IO.Path.GetDirectoryName(Config.FilePath),AutoSize=true,MaximumSize=new Size(520,0)}});
 oldGeneral.Dispose();
 gameMode.Text="自动识别游戏并暂停圆盘";fullscreen.Text="全屏应用中保留原按键";glass.Text="开启毛玻璃效果";animations.Text="开启界面动画";centerText.Text="显示提示与选中功能名称";extensionMenu.Text="停留在图标上展开二级菜单";longHold.Text="长按不移动时，切换到第二圆盘";fixedDirections.Text="保留八个固定方向";
 tabs.Appearance=TabAppearance.FlatButtons;tabs.SizeMode=TabSizeMode.Fixed;tabs.ItemSize=new Size(1,1);tabs.Multiline=true;tabs.Padding=new Point(0,0);
 Controls.Remove(tabs);designShell=new Panel{Dock=DockStyle.Fill};Controls.Add(designShell);designShell.BringToFront();
 var frame=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};frame.RowStyles.Add(new RowStyle(SizeType.Percent,100));frame.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,196));frame.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));designShell.Controls.Add(frame);
 navigation=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(14,20,12,12),Tag="sidebar"};frame.Controls.Add(navigation,0,0);
 navigation.Controls.Add(new Label{Text="NEXA",Font=new Font("Segoe UI",22,FontStyle.Bold),AutoSize=true,Margin=new Padding(4,0,0,0)});navigation.Controls.Add(new Label{Text="设置",AutoSize=true,Margin=new Padding(6,2,0,26)});
 foreach(int index in new[]{0,1,4,5,6,2,3,7}){int page=index;var button=new NexaNavigation{Glyph=new[]{"\uE71D","\uE765","\uE721","\uE756","\uE790","\uE712","\uE770","\uE713"}[index],Text=pageNames[index],Width=164,Height=44,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(12,0,0,0),Margin=new Padding(0,0,0,6),Tag=index};button.Click+=(s,e)=>{tabs.SelectedIndex=page;UpdateSettingsPage();};navigation.Controls.Add(button);}
 var content=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Padding=new Padding(18,14,18,6),Margin=Padding.Empty};content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));content.RowStyles.Add(new RowStyle(SizeType.Absolute,82));content.RowStyles.Add(new RowStyle(SizeType.Percent,100));frame.Controls.Add(content,1,0);
 var header=new Panel{Dock=DockStyle.Fill};pageTitle=new Label{AutoSize=true,Font=new Font("Microsoft YaHei UI",18,FontStyle.Bold),Location=new Point(8,3)};pageDescription=new Label{AutoSize=true,Location=new Point(10,45)};header.Controls.Add(pageTitle);header.Controls.Add(pageDescription);content.Controls.Add(header,0,0);var viewport=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};content.Controls.Add(viewport,0,1);designViews=new Panel[tabs.TabPages.Count];for(int index=0;index<designViews.Length;index++){var view=new Panel{Dock=DockStyle.Fill,AutoScroll=true,Visible=false,Padding=new Padding(4)};foreach(Control control in tabs.TabPages[index].Controls.Cast<Control>().ToArray())view.Controls.Add(control);viewport.Controls.Add(view);designViews[index]=view;}tabs.Dock=DockStyle.None;tabs.Size=new Size(1,1);tabs.Visible=false;Controls.Add(tabs);
 foreach(var footer in Controls.OfType<FlowLayoutPanel>()){footer.Height=62;foreach(Button button in footer.Controls.OfType<Button>()){button.Height=34;if(button.Text=="保存"){button.Text="保存设置";button.Width=112;button.Tag="primary";}}}
 tabs.SelectedIndexChanged+=(s,e)=>UpdateSettingsPage();theme.SelectedIndexChanged+=(s,e)=>UpdateSettingsPage();InstallChrome();UpdateSettingsPage();
 }
 void Preferences(TabPage page,string heading,string detail,string[] labels,Control[] fields){
 page.Controls.Clear();page.AutoScroll=true;page.Padding=new Padding(8);
 var card=new NexaCard{Dock=DockStyle.Top,AutoSize=true,ColumnCount=2,Padding=new Padding(22),Tag="card"};card.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,170));card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));page.Controls.Add(card);
 var title=new Label{Text=heading,AutoSize=true,Font=new Font("Microsoft YaHei UI",12,FontStyle.Bold),Margin=new Padding(0,0,0,10)};card.Controls.Add(title,0,0);card.SetColumnSpan(title,2);
 var note=new Label{Text=detail,AutoSize=true,MaximumSize=new Size(630,0),Margin=new Padding(0,0,0,22)};card.Controls.Add(note,0,1);card.SetColumnSpan(note,2);
 for(int i=0;i<fields.Length;i++){int row=i+2;card.RowStyles.Add(new RowStyle(SizeType.AutoSize));var label=new Label{Text=labels[i],AutoSize=true,Anchor=AnchorStyles.Left,Margin=new Padding(0,14,8,14)};fields[i].Margin=new Padding(4,12,0,12);fields[i].Anchor=AnchorStyles.Left|AnchorStyles.Right;card.Controls.Add(label,0,row);card.Controls.Add(fields[i],1,row);}
 if(page==designedPages.TabPages[6]){var tip=new Label{Text="手动排除示例：game.exe, Photoshop.exe\n自动识别未覆盖的游戏，可在这里补充进程名。",AutoSize=true,Margin=new Padding(0,20,0,0)};card.Controls.Add(tip,0,fields.Length+2);card.SetColumnSpan(tip,2);}
 }
 public void CheckDesign(string directory){System.IO.Directory.CreateDirectory(directory);int count=0;for(int i=0;i<8;i++){designedPages.SelectedIndex=i;UpdateSettingsPage();if(pageTitle.Text!=pageNames[i])throw new Exception("Navigation heading mismatch");count++;RenderSettingsPage(System.IO.Path.Combine(directory,"page-"+i+".png"),i);}if(trigger.IsDisposed||theme.IsDisposed||gameMode.IsDisposed||dead.IsDisposed||contextEditor.IsDisposed)throw new Exception("Preference control disposed during regrouping");count++;theme.SelectedItem=theme.Items.Cast<Choice>().First(c=>c.Key=="dark");RenderSettingsPage(System.IO.Path.Combine(directory,"dark.png"),4);if(!SettingsDark)throw new Exception("Dark palette not applied");count++;theme.SelectedItem=theme.Items.Cast<Choice>().First(c=>c.Key=="light");RenderSettingsPage(System.IO.Path.Combine(directory,"light.png"),4);if(SettingsDark)throw new Exception("Light palette not applied");count++;System.IO.File.WriteAllText(System.IO.Path.Combine(directory,"settings-tests.txt"),"PASS "+count+" checks: eight sections, correct heading per navigation, preference controls retained, light/dark palette, nonactivating renders. No user configuration saved.\r\n");}
 void UpdateSettingsPage(){if(designedPages==null||pageTitle==null)return;int index=designedPages.SelectedIndex;pageTitle.Text=pageNames[index];pageDescription.Text=pageNotes[index];if(designViews!=null)for(int i=0;i<designViews.Length;i++)designViews[i].Visible=i==index;ApplyPalette(this,SettingsDark);slots.Invalidate();}
 void ApplyPalette(Control parent,bool dark){Color background=dark?Color.FromArgb(25,27,31):Color.FromArgb(246,247,249),paper=dark?Color.FromArgb(37,40,46):Color.White,ink=dark?Color.FromArgb(239,241,245):Color.FromArgb(35,39,46);parent.ForeColor=ink;
 if(parent is TextBoxBase||parent is ComboBox||parent is NumericUpDown||parent is ListBox||parent is ListView)parent.BackColor=paper;
 else if(parent is Button){var button=(Button)parent;button.FlatStyle=FlatStyle.Flat;button.MinimumSize=new Size(0,30);button.FlatAppearance.BorderSize=1;button.FlatAppearance.BorderColor=dark?Color.FromArgb(65,69,78):Color.FromArgb(218,223,231);button.BackColor=paper;if((string)(button.Tag as string)=="primary"){button.BackColor=dark?Color.FromArgb(232,235,240):Color.FromArgb(38,42,49);button.ForeColor=dark?Color.FromArgb(30,33,39):Color.White;}else if(button.Tag is int){button.FlatAppearance.BorderSize=0;bool selected=(int)button.Tag==designedPages.SelectedIndex;button.BackColor=selected?paper:(dark?Color.FromArgb(30,32,37):Color.FromArgb(237,239,243));}}
 else parent.BackColor=parent.Tag as string=="card"?paper:parent is Form?background:parent.Parent!=null?parent.Parent.BackColor:background;
 foreach(Control child in parent.Controls)ApplyPalette(child,dark);
 }
}
}

