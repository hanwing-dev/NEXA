using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
namespace NEXA {
public static class IconLayout {
 public const float Fill=.94f;
 public static Rectangle VisibleBounds(Bitmap bitmap,byte threshold=32){var data=bitmap.LockBits(new Rectangle(0,0,bitmap.Width,bitmap.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);try{int left=bitmap.Width,top=bitmap.Height,right=-1,bottom=-1;int[] row=new int[bitmap.Width];for(int y=0;y<bitmap.Height;y++){Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);for(int x=0;x<row.Length;x++)if((uint)row[x]>>24>=threshold){left=Math.Min(left,x);right=Math.Max(right,x);top=Math.Min(top,y);bottom=Math.Max(bottom,y);}}return right<left?Rectangle.Empty:Rectangle.FromLTRB(left,top,right+1,bottom+1);}finally{bitmap.UnlockBits(data);}}
 public static Bitmap Normalize(Bitmap original,int side){if(side<=0)throw new ArgumentOutOfRangeException("side");int maximum=Math.Max(original.Width,original.Height);float ratio=Math.Min(1,256f/maximum);int width=Math.Max(1,(int)Math.Round(original.Width*ratio)),height=Math.Max(1,(int)Math.Round(original.Height*ratio));Rectangle bounds;
 using(var probe=new Bitmap(width,height,PixelFormat.Format32bppPArgb)){using(var g=Graphics.FromImage(probe)){g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(original,new Rectangle(0,0,width,height),0,0,original.Width,original.Height,GraphicsUnit.Pixel);}bounds=VisibleBounds(probe);}
 var result=new Bitmap(side,side,PixelFormat.Format32bppPArgb);if(bounds.IsEmpty)return result;
 // Ignore faint outer shadows when sizing, preserve a small sampling halo.
 float sx=(float)original.Width/width,sy=(float)original.Height/height;float left=Math.Max(0,(bounds.Left-.5f)*sx),top=Math.Max(0,(bounds.Top-.5f)*sy),right=Math.Min(original.Width,(bounds.Right+.5f)*sx),bottom=Math.Min(original.Height,(bounds.Bottom+.5f)*sy);var source=new RectangleF(left,top,right-left,bottom-top);float scale=Math.Min(side*Fill/source.Width,side*Fill/source.Height),w=source.Width*scale,h=source.Height*scale;
 using(var g=Graphics.FromImage(result)){g.Clear(Color.Transparent);g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;using(var attributes=new ImageAttributes()){attributes.SetWrapMode(WrapMode.TileFlipXY);g.DrawImage(original,Rectangle.Round(new RectangleF((side-w)/2,(side-h)/2,w,h)),source.X,source.Y,source.Width,source.Height,GraphicsUnit.Pixel,attributes);}}return result;
 }
}
}
