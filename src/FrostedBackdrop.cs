using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
namespace NEXA {
// Sample only on invocation; never persist or transmit pixels. Clear on hide.
public sealed class FrostedBackdrop:IDisposable {
 public Bitmap Texture{get;private set;}public void SetPreview(Bitmap source){Clear();Texture=Blur(source);}
 public void SetFrozenRegion(Bitmap source,RectangleF fraction){Clear();Texture=new Bitmap(68,68,PixelFormat.Format32bppPArgb);using(var g=Graphics.FromImage(Texture)){g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(source,new RectangleF(0,0,68,68),new RectangleF(fraction.X*source.Width,fraction.Y*source.Height,fraction.Width*source.Width,fraction.Height*source.Height),GraphicsUnit.Pixel);}}
 public void Clear(){if(Texture!=null){Texture.Dispose();Texture=null;}}
 [StructLayout(LayoutKind.Sequential)]struct Info {public int Size,Width,Height;public ushort Planes,Bits;public uint Compression,ImageBytes;public int X,Y;public uint Colors,Important;}
 [DllImport("user32.dll")]static extern IntPtr GetDC(IntPtr h);
 [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr h,IntPtr dc);
 [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
 [DllImport("gdi32.dll")]static extern IntPtr CreateDIBSection(IntPtr dc,ref Info info,uint usage,out IntPtr bits,IntPtr section,uint offset);
 [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr value);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr value);
 [DllImport("gdi32.dll")]static extern bool GdiFlush();
 [DllImport("gdi32.dll")]static extern int SetStretchBltMode(IntPtr dc,int mode);
 [DllImport("gdi32.dll")]static extern bool StretchBlt(IntPtr target,int x,int y,int w,int h,IntPtr source,int sx,int sy,int sw,int sh,uint op);
 public bool Capture(Rectangle bounds){return Capture(bounds,1);}public bool Capture(Rectangle bounds,float dpi){int sampleWidth=Math.Max(8,Math.Min(256,(int)Math.Ceiling(bounds.Width/(5*Math.Max(.5f,dpi))))),sampleHeight=Math.Max(8,Math.Min(256,(int)Math.Ceiling(bounds.Height/(5*Math.Max(.5f,dpi)))));Clear();IntPtr screen=IntPtr.Zero,memory=IntPtr.Zero,image=IntPtr.Zero,old=IntPtr.Zero;try{screen=GetDC(IntPtr.Zero);memory=CreateCompatibleDC(screen);var info=new Info{Size=40,Width=sampleWidth,Height=-sampleHeight,Planes=1,Bits=32};IntPtr pixels;image=CreateDIBSection(screen,ref info,0,out pixels,IntPtr.Zero,0);if(screen==IntPtr.Zero||memory==IntPtr.Zero||image==IntPtr.Zero||pixels==IntPtr.Zero)return false;old=SelectObject(memory,image);SetStretchBltMode(memory,4);if(!StretchBlt(memory,0,0,sampleWidth,sampleHeight,screen,bounds.X,bounds.Y,bounds.Width,bounds.Height,0x40CC0020))return false;GdiFlush();int[] a=new int[sampleWidth*sampleHeight];Marshal.Copy(pixels,a,0,a.Length);Texture=FromPixels(a,sampleWidth,sampleHeight);return true;}catch{Clear();return false;}finally{if(old!=IntPtr.Zero&&memory!=IntPtr.Zero)SelectObject(memory,old);if(image!=IntPtr.Zero)DeleteObject(image);if(memory!=IntPtr.Zero)DeleteDC(memory);if(screen!=IntPtr.Zero)ReleaseDC(IntPtr.Zero,screen);}}
 static Bitmap FromPixels(int[] a,int width,int height){int[] b=new int[a.Length];for(int pass=0;pass<3;pass++){Box(a,b,width,height,3,true);Box(b,a,width,height,3,false);}var result=new Bitmap(width,height,PixelFormat.Format32bppPArgb);var data=result.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);try{Marshal.Copy(a,0,data.Scan0,a.Length);}finally{result.UnlockBits(data);}return result;}
 public static Bitmap Blur(Bitmap source){const int side=68;var result=new Bitmap(side,side,PixelFormat.Format32bppPArgb);try{using(var graphics=Graphics.FromImage(result)){graphics.CompositingMode=CompositingMode.SourceCopy;graphics.InterpolationMode=InterpolationMode.HighQualityBilinear;graphics.DrawImage(source,new Rectangle(0,0,side,side),0,0,source.Width,source.Height,GraphicsUnit.Pixel);}
 int[] a=new int[side*side],b=new int[a.Length];var rectangle=new Rectangle(0,0,side,side);var data=result.LockBits(rectangle,ImageLockMode.ReadWrite,PixelFormat.Format32bppPArgb);try{Marshal.Copy(data.Scan0,a,0,a.Length);for(int pass=0;pass<3;pass++){Box(a,b,side,side,3,true);Box(b,a,side,side,3,false);}Marshal.Copy(a,0,data.Scan0,a.Length);}finally{result.UnlockBits(data);}return result;
 }catch{result.Dispose();throw;}}
 static void Box(int[] input,int[] output,int width,int height,int radius,bool horizontal){int lines=horizontal?height:width,length=horizontal?width:height,step=horizontal?1:width,diameter=radius*2+1;for(int line=0;line<lines;line++){int offset=horizontal?line*width:line;int red=0,green=0,blue=0;for(int j=-radius;j<=radius;j++){int pixel=input[offset+Math.Max(0,Math.Min(length-1,j))*step];red+=(pixel>>16)&255;green+=(pixel>>8)&255;blue+=pixel&255;}for(int j=0;j<length;j++){output[offset+j*step]=unchecked((int)0xff000000)|(red/diameter<<16)|(green/diameter<<8)|blue/diameter;int remove=input[offset+Math.Max(0,j-radius)*step],add=input[offset+Math.Min(length-1,j+radius+1)*step];red+=((add>>16)&255)-((remove>>16)&255);green+=((add>>8)&255)-((remove>>8)&255);blue+=(add&255)-(remove&255);}}}
 public void Dispose(){Clear();}
}
}

