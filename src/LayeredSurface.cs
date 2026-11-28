using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
namespace NEXA {
// One premultiplied-alpha surface, with no color key or second backdrop HWND.
public static class LayeredSurface {
 [StructLayout(LayoutKind.Sequential)]struct Point {public int X,Y;public Point(int x,int y){X=x;Y=y;}}
 [StructLayout(LayoutKind.Sequential)]struct Size {public int Width,Height;public Size(int w,int h){Width=w;Height=h;}}
 [StructLayout(LayoutKind.Sequential,Pack=1)]struct Blend {public byte Operation,Flags,Alpha,Format;}
 [DllImport("user32.dll")]static extern IntPtr GetDC(IntPtr hwnd);
 [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr hwnd,IntPtr dc);
 [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr value);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr value);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);
 [DllImport("user32.dll",SetLastError=true)]static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr screen,ref Point location,ref Size size,IntPtr memory,ref Point source,uint key,ref Blend blend,uint flags);
 [StructLayout(LayoutKind.Sequential)]struct BitmapInfo {public int Size,Width,Height;public ushort Planes,Bits;public uint Compression,ImageBytes;public int X,Y;public uint Colors,Important;}
 [DllImport("gdi32.dll")]static extern IntPtr CreateDIBSection(IntPtr dc,ref BitmapInfo info,uint usage,out IntPtr bits,IntPtr section,uint offset);
 public sealed class Frame:IDisposable {
  IntPtr memory,image,previous;int width,height;public Bitmap Writable{get;private set;}public int Width{get{return width;}}public int Height{get{return height;}}
  public Frame(int w,int h){width=w;height=h;IntPtr screen=GetDC(IntPtr.Zero);try{memory=CreateCompatibleDC(screen);if(memory==IntPtr.Zero)throw new Win32Exception();var info=new BitmapInfo{Size=40,Width=w,Height=-h,Planes=1,Bits=32};IntPtr bits;image=CreateDIBSection(screen,ref info,0,out bits,IntPtr.Zero,0);if(image==IntPtr.Zero||bits==IntPtr.Zero)throw new Win32Exception();previous=SelectObject(memory,image);Writable=new Bitmap(w,h,w*4,System.Drawing.Imaging.PixelFormat.Format32bppPArgb,bits);}catch{Dispose();throw;}finally{if(screen!=IntPtr.Zero)ReleaseDC(IntPtr.Zero,screen);}}
  public Frame(Bitmap bitmap){width=bitmap.Width;height=bitmap.Height;IntPtr screen=GetDC(IntPtr.Zero);try{memory=CreateCompatibleDC(screen);if(memory==IntPtr.Zero)throw new Win32Exception();image=bitmap.GetHbitmap(Color.FromArgb(0));previous=SelectObject(memory,image);}catch{Dispose();throw;}finally{if(screen!=IntPtr.Zero)ReleaseDC(IntPtr.Zero,screen);}}
  public void Present(IntPtr hwnd,System.Drawing.Point location,byte opacity=255){IntPtr screen=GetDC(IntPtr.Zero);try{var destination=new Point(location.X,location.Y);var source=new Point(0,0);var size=new Size(width,height);var blend=new Blend{Operation=0,Alpha=opacity,Format=1};if(!UpdateLayeredWindow(hwnd,screen,ref destination,ref size,memory,ref source,0,ref blend,2))throw new Win32Exception(Marshal.GetLastWin32Error());}finally{if(screen!=IntPtr.Zero)ReleaseDC(IntPtr.Zero,screen);}}
  public void Dispose(){if(Writable!=null){Writable.Dispose();Writable=null;}if(memory!=IntPtr.Zero&&previous!=IntPtr.Zero){SelectObject(memory,previous);previous=IntPtr.Zero;}if(image!=IntPtr.Zero){DeleteObject(image);image=IntPtr.Zero;}if(memory!=IntPtr.Zero){DeleteDC(memory);memory=IntPtr.Zero;}}
 }
 public static void Present(IntPtr hwnd,Bitmap bitmap,System.Drawing.Point location){using(var frame=new Frame(bitmap))frame.Present(hwnd,location);}
}
}
