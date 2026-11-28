using System;using System.Drawing;using System.Drawing.Drawing2D;
namespace NEXA {
public static class AppleIcons {
 public static Bitmap Create(AppEntry app){var match=IconCatalog.Resolve(app);var packed=match==null?null:IconCatalog.Load(match.Id);if(packed!=null)return packed;string glyph=ExtensionIcons.Glyph(app);if(glyph==null&&app.ActionType=="url")glyph="\uE774";if(glyph==null&&app.ActionType=="workflow")glyph="\uE756";if(glyph==null)return null;var bitmap=new Bitmap(256,256);using(var g=Graphics.FromImage(bitmap)){g.SmoothingMode=SmoothingMode.AntiAlias;using(var shape=NexaShapes.Rounded(new RectangleF(8,8,240,240),54))using(var brush=new SolidBrush(Color.White))g.FillPath(brush,shape);using(var font=new Font("Segoe MDL2 Assets",142,FontStyle.Regular,GraphicsUnit.Pixel))using(var brush=new SolidBrush(Color.FromArgb(40,44,53)))using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})g.DrawString(glyph,font,brush,new RectangleF(8,8,240,240),format);}return bitmap;}
}
}
