using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
namespace NEXA {
// Reordering moves whole entries. No fields or nested extension arrays are edited here.
public static class RingOrder {
 public static int Move(AppEntry[] entries,int from,int to){
  if(from<0||to<0||from>=entries.Length||to>=entries.Length)return from;
  var entry=entries[from];if(from<to)Array.Copy(entries,from+1,entries,from,to-from);
  else if(from>to)Array.Copy(entries,to,entries,to+1,from-to);
  entries[to]=entry;return to;
 }
 public static void Swap(AppEntry[] entries,int from,int to){if(from<0||to<0||from>=entries.Length||to>=entries.Length)return;var entry=entries[from];entries[from]=entries[to];entries[to]=entry;}
 public static int[] Visible(AppEntry[] entries,bool fixedDirections){return Enumerable.Range(0,entries.Length).Where(i=>fixedDirections||(entries[i]!=null&&entries[i].ActionType!="none"&&!String.IsNullOrWhiteSpace(entries[i].Path))).ToArray();}
}
public sealed class RingOrderEditor:Form {
 readonly AppEntry[] entries;readonly AppEntry[] originals;readonly Bitmap[] images;readonly OrderCanvas canvas;
 readonly Label status=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};int selected;bool previewOnly;
 public AppEntry[] Result{get{return (AppEntry[])entries.Clone();}}
 public int SelectedIndex{get{return selected;}}
 public RingOrderEditor(AppEntry[] source,Bitmap[] artwork,bool fixedDirections,int current){
  entries=(AppEntry[])source.Clone();originals=(AppEntry[])source.Clone();images=artwork;selected=Math.Max(0,current);
  Text="NEXA · 快速调整圆盘位置";Icon=Brand.AppIcon;Font=new Font("Microsoft YaHei UI",9.5f);AutoScaleMode=AutoScaleMode.Dpi;
  ClientSize=new Size(560,550);MinimumSize=new Size(520,540);StartPosition=FormStartPosition.CenterParent;
  var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(12)};
  layout.RowStyles.Add(new RowStyle(SizeType.Absolute,52));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,40));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,44));Controls.Add(layout);
  layout.Controls.Add(new Label{Dock=DockStyle.Fill,Text="拖动图标到另一个图标上即可交换位置。\n方向与实际圆盘一致；也可选中图标后用按钮微调。"},0,0);
  canvas=new OrderCanvas(this,fixedDirections){Dock=DockStyle.Fill};layout.Controls.Add(canvas,0,1);layout.Controls.Add(status,0,2);
  var actions=new FlowLayoutPanel{Dock=DockStyle.Fill};layout.Controls.Add(actions,0,3);
  Add(actions,"逆时针",()=>Shift(-1));Add(actions,"顺时针",()=>Shift(1));Add(actions,"重置",()=>{Array.Copy(originals,entries,entries.Length);selected=Math.Max(0,current);RefreshOrder();});
  var ok=new NexaButton{Text="使用此排列",AutoSize=true,DialogResult=DialogResult.OK};var cancel=new NexaButton{Text="取消",AutoSize=true,DialogResult=DialogResult.Cancel};actions.Controls.Add(ok);actions.Controls.Add(cancel);AcceptButton=ok;CancelButton=cancel;RefreshOrder();
 }
 static void Add(Control parent,string label,Action action){var button=new NexaButton{Text=label,AutoSize=true};button.Click+=(s,e)=>action();parent.Controls.Add(button);}
 void Shift(int direction){var visible=canvas.Indices;int position=Array.IndexOf(visible,selected);if(position<0||visible.Length<2)return;int next=visible[(position+direction+visible.Length)%visible.Length];RingOrder.Swap(entries,selected,next);selected=next;RefreshOrder();}
 void RefreshOrder(){status.Text="当前位置 "+(selected+1)+"："+(entries[selected].ActionType=="none"?"空位":entries[selected].Name)+"    调整后仍需在设置中点击“保存”。";canvas.Invalidate();}
 protected override bool ShowWithoutActivation{get{return previewOnly||base.ShowWithoutActivation;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;if(previewOnly)p.ExStyle|=0x08000000;return p;}}
 public void RenderPreview(string path){previewOnly=true;Show();PerformLayout();Application.DoEvents();using(var bitmap=new Bitmap(Width,Height)){DrawToBitmap(bitmap,new Rectangle(Point.Empty,Size));bitmap.Save(path);}Hide();}
 sealed class OrderCanvas:Control {
  readonly RingOrderEditor owner;readonly bool fixedDirections;int pressed=-1,hover=-1;Point start;bool dragging;
  public OrderCanvas(RingOrderEditor editor,bool fixedSlots){owner=editor;fixedDirections=fixedSlots;DoubleBuffered=true;ResizeRedraw=true;Cursor=Cursors.Hand;AccessibleName="圆盘位置预览，拖动图标交换位置";}
  public int[] Indices{get{return RingOrder.Visible(owner.entries,fixedDirections);}}
  float Radius{get{return Math.Min(Width,Height)*.34f;}}
  PointF Center(int index){var indices=Indices;int position=Array.IndexOf(indices,index);double angle=-Math.PI/2+(position+.5)*Math.PI*2/Math.Max(1,indices.Length);return new PointF(Width/2f+(float)Math.Cos(angle)*Radius,Height/2f+(float)Math.Sin(angle)*Radius);}
  int Hit(Point point){foreach(int index in Indices){PointF p=Center(index);if(Math.Abs(point.X-p.X)<=34*UiScale&&Math.Abs(point.Y-p.Y)<=34*UiScale)return index;}return -1;}
  float UiScale{get{return Math.Max(.7f,Math.Min(Width,Height)/360f);}}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float side=Math.Min(Width,Height)*.94f;var disk=new RectangleF((Width-side)/2,(Height-side)/2,side,side);using(var brush=new SolidBrush(Color.FromArgb(235,238,242)))g.FillEllipse(brush,disk);float inner=side*.44f;using(var brush=new SolidBrush(BackColor))g.FillEllipse(brush,(Width-inner)/2,(Height-inner)/2,inner,inner);
   TextRenderer.DrawText(g,Indices.Length==0?"暂无应用":"拖动交换",Font,new Rectangle((int)((Width-inner)/2),(int)((Height-inner)/2),(int)inner,(int)inner),Color.DimGray,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
   foreach(int index in Indices){var p=Center(index);float size=46*UiScale;var box=new RectangleF(p.X-size/2,p.Y-size/2,size,size);if(index==owner.selected||index==hover){using(var pen=new Pen(index==hover&&dragging?Color.DodgerBlue:Color.SlateGray,2))g.DrawEllipse(pen,p.X-31*UiScale,p.Y-31*UiScale,62*UiScale,62*UiScale);}int source=Array.IndexOf(owner.originals,owner.entries[index]);if(source>=0&&owner.images[source]!=null)g.DrawImage(owner.images[source],box);else TextRenderer.DrawText(g,"空",Font,Rectangle.Round(box),Color.Gray,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
    TextRenderer.DrawText(g,(index+1)+" "+owner.entries[index].Name,Font,new Rectangle((int)(p.X-52*UiScale),(int)(p.Y+26*UiScale),(int)(104*UiScale),(int)(23*UiScale)),ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
   }
  }
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;pressed=Hit(e.Location);start=e.Location;dragging=false;if(pressed>=0){owner.selected=pressed;Capture=true;owner.RefreshOrder();}}
  protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);hover=Hit(e.Location);if(pressed>=0&&(Math.Abs(e.X-start.X)>SystemInformation.DragSize.Width/2||Math.Abs(e.Y-start.Y)>SystemInformation.DragSize.Height/2))dragging=true;Invalidate();}
  protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);int from=pressed,to=Hit(e.Location);bool swap=dragging&&from>=0&&to>=0;pressed=-1;dragging=false;Capture=false;if(swap){RingOrder.Swap(owner.entries,from,to);owner.selected=to;}owner.RefreshOrder();}
  protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture){pressed=-1;dragging=false;Invalidate();}}
 }
}
}
