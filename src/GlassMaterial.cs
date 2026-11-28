using System.Drawing;using System.Drawing.Drawing2D;
namespace NEXA {
public static class GlassMaterial {
 public static GraphicsPath Sector(int index,int count){
 var path=new GraphicsPath();if(index<0||index>=count||count<1)return path;
 if(count==1){path.FillMode=FillMode.Alternate;path.AddEllipse(12,12,316,316);path.AddEllipse(99,99,142,142);return path;}
 float start=-90+index*360f/count,sweep=360f/count;
 path.AddArc(12,12,316,316,start,sweep);path.AddArc(99,99,142,142,start+sweep,-sweep);path.CloseFigure();return path;
 }
 static PointF Polar(float radius,float angle){double a=angle*System.Math.PI/180;return new PointF(170+(float)System.Math.Cos(a)*radius,170+(float)System.Math.Sin(a)*radius);}
 public static GraphicsPath SelectionSurface(int index,int count){
 var p=new GraphicsPath();if(index<0||index>=count||count<1)return p;
 const float inner=80,outer=152,corner=10;
 if(count==1){p.FillMode=FillMode.Alternate;p.AddEllipse(18,18,304,304);p.AddEllipse(90,90,160,160);return p;}
 float start=-90+index*360f/count+3,end=-90+(index+1)*360f/count-3;
 float od=corner/outer*180/(float)System.Math.PI,id=corner/inner*180/(float)System.Math.PI;
 p.AddArc(170-outer,170-outer,outer*2,outer*2,start+od,end-start-2*od);
 PointF a=Polar(outer,end-od),c=Polar(outer,end),b=Polar(outer-corner,end);p.AddBezier(a,c,c,b);
 a=Polar(inner+corner,end);p.AddLine(b,a);c=Polar(inner,end);b=Polar(inner,end-id);p.AddBezier(a,c,c,b);
 p.AddArc(170-inner,170-inner,inner*2,inner*2,end-id,-(end-start-2*id));
 a=Polar(inner,start+id);c=Polar(inner,start);b=Polar(inner+corner,start);p.AddBezier(a,c,c,b);
 a=Polar(outer-corner,start);p.AddLine(b,a);c=Polar(outer,start);b=Polar(outer,start+od);p.AddBezier(a,c,c,b);p.CloseFigure();return p;
 }
 public static void DrawSelection(Graphics g,int index,int count,bool dark){
 if(index<0||index>=count)return;using(var shape=SelectionSurface(index,count))
 using(var fill=new LinearGradientBrush(new RectangleF(18,18,304,304),dark?Color.FromArgb(36,255,255,255):Color.FromArgb(25,0,0,0),dark?Color.FromArgb(22,255,255,255):Color.FromArgb(15,0,0,0),LinearGradientMode.Vertical))g.FillPath(fill,shape);
 }
 public static void DrawSurface(Graphics g,GraphicsPath shape,bool dark,bool frosted,Bitmap texture,RectangleF textureBounds,RectangleF tintBounds){
 if(frosted&&texture!=null){using(var image=new TextureBrush(texture,WrapMode.Clamp))using(var matrix=new Matrix(textureBounds.Width/texture.Width,0,0,textureBounds.Height/texture.Height,textureBounds.X,textureBounds.Y)){image.Transform=matrix;g.FillPath(image,shape);}using(var veil=new LinearGradientBrush(tintBounds,dark?Color.FromArgb(82,46,48,53):Color.FromArgb(80,255,255,255),dark?Color.FromArgb(118,23,25,29):Color.FromArgb(110,231,235,241),LinearGradientMode.Vertical))g.FillPath(veil,shape);using(var rim=new LinearGradientBrush(tintBounds,Color.FromArgb(dark?70:150,255,255,255),Color.FromArgb(dark?25:90,112,121,133),LinearGradientMode.ForwardDiagonal))using(var pen=new Pen(rim,.85f))g.DrawPath(pen,shape);
 }else{using(var fill=new SolidBrush(dark?Color.FromArgb(34,35,39):Color.FromArgb(245,247,250)))g.FillPath(fill,shape);using(var edge=new Pen(dark?Color.FromArgb(75,77,82):Color.White,1))g.DrawPath(edge,shape);}}
 public static void Draw(Graphics g,bool dark,bool frosted,Bitmap texture){using(var disk=new GraphicsPath()){disk.AddEllipse(10,10,320,320);DrawSurface(g,disk,dark,frosted,texture,new RectangleF(0,0,340,340),new RectangleF(-76,-76,492,492));}var center=new RectangleF(100,100,140,140);if(frosted&&texture!=null){using(var inset=new LinearGradientBrush(center,dark?Color.FromArgb(42,13,15,19):Color.FromArgb(36,255,255,255),dark?Color.FromArgb(64,20,22,27):Color.FromArgb(52,255,255,255),LinearGradientMode.Vertical))g.FillEllipse(inset,center);using(var hairline=new Pen(dark?Color.FromArgb(18,255,255,255):Color.FromArgb(60,255,255,255),.7f))g.DrawEllipse(hairline,center);}else using(var inner=new SolidBrush(dark?Color.FromArgb(18,19,22):Color.White))g.FillEllipse(inner,center);}
}
}
