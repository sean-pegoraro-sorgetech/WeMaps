using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Windows;using System.Windows.Input;using System.Windows.Media;using System.Windows.Media.Animation;using System.Windows.Media.Imaging;using WeSuite;
namespace WeMaps {
 public sealed class MapCanvas:FrameworkElement {
  public MapDocument Document;
  public string SelectedId,EditingId;
  public bool ReducedMotion,Editing;
  public Action SelectionChanged,Changing,Changed,EditRequested,AddRequested,ViewChanged,ViewCommit;
  public Action<Point> MenuRequested;
  public Func<bool> CanInteract;
  readonly Workspace workspace;
  readonly Dictionary<string,BitmapSource> images=new Dictionary<string,BitmapSource>();
  Dictionary<string,Rect> previous=new Dictionary<string,Rect>();
  Point last,down;bool dragging,panning,moved;string hover,dropTarget;
  double fromPanX,fromPanY,fromZoom;
  static readonly DependencyProperty ProgressProperty=DependencyProperty.Register("Progress",typeof(double),typeof(MapCanvas),new FrameworkPropertyMetadata(1.0,FrameworkPropertyMetadataOptions.AffectsRender,ProgressChanged));
  static void ProgressChanged(DependencyObject o,DependencyPropertyChangedEventArgs e){var c=(MapCanvas)o;if(c.ViewChanged!=null)c.ViewChanged();}
  double Progress{get{return (double)GetValue(ProgressProperty);}set{SetValue(ProgressProperty,value);}}
  public MapCanvas(Workspace ws){workspace=ws;Focusable=true;ClipToBounds=true;Cursor=Cursors.Arrow;
   MouseLeftButtonDown+=Down;MouseLeftButtonUp+=Up;MouseMove+=Move;MouseWheel+=Wheel;
   MouseRightButtonUp+=delegate(object s,MouseButtonEventArgs e){if(CanInteract!=null&&!CanInteract())return;Select(Hit(e.GetPosition(this)));if(MenuRequested!=null)MenuRequested(e.GetPosition(this));e.Handled=true;};
   MouseLeave+=delegate{hover=null;InvalidateVisual();};LostMouseCapture+=delegate{dragging=panning=false;dropTarget=null;InvalidateVisual();};
  }
  FormattedText Text(MapNode n,Brush brush){var text=new FormattedText(n.Text??"",L.Culture,FlowDirection.LeftToRight,new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,n.Id==Document.RootId?FontWeights.SemiBold:FontWeights.Normal,FontStretches.Normal),n.Id==Document.RootId?16:14,brush,VisualTreeHelper.GetDpi(this).PixelsPerDip);text.MaxTextWidth=224;text.MaxTextHeight=120;text.Trimming=TextTrimming.CharacterEllipsis;return text;}
  public Rect Bounds(MapNode n){var text=Text(n,Brushes.Black);double width=Math.Max(n.Id==Document.RootId?180:124,Math.Min(256,text.WidthIncludingTrailingWhitespace+32));if(n.Images!=null&&n.Images.Count>0)width=Math.Max(width,204);text.MaxTextWidth=width-32;return new Rect(n.X,n.Y,width,Math.Max(n.Id==Document.RootId?54:46,text.Height+24)+(n.Images!=null&&n.Images.Count>0?116:0));}
  double Z{get{return Progress>=1?Document.Zoom:fromZoom+(Document.Zoom-fromZoom)*Progress;}}
  double PX{get{return Progress>=1?Document.PanX:fromPanX+(Document.PanX-fromPanX)*Progress;}}
  double PY{get{return Progress>=1?Document.PanY:fromPanY+(Document.PanY-fromPanY)*Progress;}}
  Rect VisualBounds(MapNode n){var r=Bounds(n);Rect old;if(Progress<1&&previous.TryGetValue(n.Id,out old)){double p=Progress;return new Rect(old.X+(r.X-old.X)*p,old.Y+(r.Y-old.Y)*p,old.Width+(r.Width-old.Width)*p,old.Height+(r.Height-old.Height)*p);}return r;}
  public Rect ScreenBounds(MapNode n){var r=VisualBounds(n);return new Rect(PX+r.X*Z,PY+r.Y*Z,r.Width*Z,r.Height*Z);}
  Point World(Point p){return new Point((p.X-PX)/Z,(p.Y-PY)/Z);}
  public MapNode Hit(Point screen){if(Document==null)return null;var p=World(screen);return Document.Visible().Reverse().FirstOrDefault(n=>VisualBounds(n).Contains(p));}
  public void Select(MapNode node){SelectedId=node==null?null:node.Id;if(SelectionChanged!=null)SelectionChanged();InvalidateVisual();}
  public void CaptureLayout(){if(Document==null)return;previous=Document.Visible().ToDictionary(n=>n.Id,n=>VisualBounds(n));fromPanX=PX;fromPanY=PY;fromZoom=Z;BeginAnimation(ProgressProperty,null);Progress=1;}
  public void AnimateLayout(){if(!ReducedMotion){Progress=1;BeginAnimation(ProgressProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(190)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop});}InvalidateVisual();if(ViewChanged!=null)ViewChanged();}
  public void ArrangeBranches(bool force=false){if(force)Document.FreeLayout=false;if(!Document.FreeLayout)Document.Arrange(n=>Bounds(n).Width,n=>Bounds(n).Height);}
  public void PlaceBranch(MapNode node){if(!Document.FreeLayout||node.ParentId==null)return;var parent=Document.Find(node.ParentId);var r=Bounds(parent);int side=Document.BranchSide(node);var bounds=Bounds(node);double x=side>0?r.Right+64:r.Left-bounds.Width-64;double y=r.Y;var ids=Document.Descendants(node.Id);ids.Add(node.Id);while(Document.Visible().Any(n=>!ids.Contains(n.Id)&&Bounds(n).IntersectsWith(new Rect(x-12,y-12,bounds.Width+24,bounds.Height+24))))y+=bounds.Height+28;double dx=x-node.X,dy=y-node.Y;foreach(var n in Document.Nodes.Where(n=>ids.Contains(n.Id))){n.X+=dx;n.Y+=dy;}}
  public Rect AddHandle(MapNode n){var r=ScreenBounds(n);bool right=n.Id==Document.RootId||Document.BranchSide(n)>0;return new Rect(right?r.Right+9:r.Left-35,r.Top+r.Height/2-13,26,26);}
  public Rect FoldHandle(MapNode n){var r=ScreenBounds(n);return new Rect(r.Left+r.Width/2-11,r.Bottom+5,22,18);}
  MapNode HandleAt(Point p,bool fold){if(Editing)return null;return Document.Visible().FirstOrDefault(n=>(n.Id==SelectedId||n.Id==hover||fold&&n.Collapsed)&&(fold?Document.Nodes.Any(c=>c.ParentId==n.Id)&&FoldHandle(n).Contains(p):AddHandle(n).Contains(p)));}
  public void ToggleBranch(MapNode n){if(Changing!=null)Changing();CaptureLayout();n.Collapsed=!n.Collapsed;ArrangeBranches();AnimateLayout();if(Changed!=null)Changed();}
  public bool ActivateHandle(Point point){if(Document==null)return false;var add=HandleAt(point,false);if(add!=null){Select(add);if(AddRequested!=null)AddRequested();return true;}var fold=HandleAt(point,true);if(fold!=null){ToggleBranch(fold);return true;}return false;}
  void Down(object sender,MouseButtonEventArgs e){if(Document==null)return;e.Handled=true;if(CanInteract!=null&&!CanInteract())return;Focus();down=last=e.GetPosition(this);if(ActivateHandle(last))return;var node=Hit(last);
   if(e.ClickCount==2){if(node!=null){Select(node);if(EditRequested!=null)EditRequested();}else {if(SelectedId==null)Select(Document.Find(Document.RootId));if(AddRequested!=null)AddRequested();}return;}
   Select(node);dragging=node!=null;panning=node==null;moved=false;CaptureMouse();
  }
  void Move(object sender,MouseEventArgs e){if(Document==null)return;var p=e.GetPosition(this);if(IsMouseCaptured&&(dragging||panning)){if(!moved&&(p-down).Length<5)return;if(!moved){moved=true;CaptureLayout();if(Changing!=null&&dragging)Changing();}var delta=p-last;if(panning){Document.PanX+=delta.X;Document.PanY+=delta.Y;}else {var ids=Document.Descendants(SelectedId);ids.Add(SelectedId);foreach(var n in Document.Nodes.Where(n=>ids.Contains(n.Id))){n.X+=delta.X/Z;n.Y+=delta.Y/Z;}Point at=World(p);var target=Document.Visible().FirstOrDefault(n=>!ids.Contains(n.Id)&&Bounds(n).Contains(at));dropTarget=target==null?null:target.Id;}last=p;InvalidateVisual();if(ViewChanged!=null)ViewChanged();}
   else{var n=Hit(p)??HandleAt(p,false)??HandleAt(p,true);if(n==null&&hover!=null){var prior=Document.Find(hover);if(prior!=null){var corridor=ScreenBounds(prior);corridor.Union(AddHandle(prior));corridor.Union(FoldHandle(prior));corridor.Inflate(4,4);if(corridor.Contains(p))n=prior;}}ToolTip=HandleAt(p,false)!=null?L.T("Add child · Tab"):HandleAt(p,true)!=null?L.T(n!=null&&n.Collapsed?"Expand branch":"Collapse branch"):null;string id=n==null?null:n.Id;if(hover!=id){hover=id;InvalidateVisual();}Cursor=HandleAt(p,false)!=null||HandleAt(p,true)!=null?Cursors.Hand:Cursors.Arrow;}
  }
  void Up(object sender,MouseButtonEventArgs e){if(!IsMouseCaptured)return;string target=dropTarget;bool nodeMoved=dragging&&moved;ReleaseMouseCapture();if(nodeMoved&&SelectedId!=Document.RootId&&target!=null){CaptureLayout();Document.Reparent(SelectedId,target);Document.Find(SelectedId).Side=Document.BranchSide(Document.Find(target));PlaceBranch(Document.Find(SelectedId));ArrangeBranches();AnimateLayout();}else if(nodeMoved&&SelectedId!=Document.RootId)Document.FreeLayout=true;if(moved&&Changed!=null)Changed();}
  void Wheel(object sender,MouseWheelEventArgs e){if(Document==null||Editing)return;ZoomAt(e.GetPosition(this),e.Delta>0?1.12:1/1.12);if(ViewCommit!=null)ViewCommit();e.Handled=true;}
  public void ZoomAt(Point anchor,double factor){if(Document==null)return;CaptureLayout();var p=World(anchor);Document.Zoom=Math.Max(.25,Math.Min(2.5,Document.Zoom*factor));Document.PanX=anchor.X-p.X*Document.Zoom;Document.PanY=anchor.Y-p.Y*Document.Zoom;AnimateLayout();}
  public void Fit(){if(Document==null||ActualWidth<20||ActualHeight<20)return;CaptureLayout();Rect all=Rect.Empty;foreach(var n in Document.Visible())all.Union(Bounds(n));Document.Zoom=Math.Min(1,Math.Max(.25,Math.Min((ActualWidth-120)/all.Width,(ActualHeight-160)/all.Height)));Document.PanX=(ActualWidth-all.Width*Document.Zoom)/2-all.X*Document.Zoom;Document.PanY=(ActualHeight-all.Height*Document.Zoom)/2-all.Y*Document.Zoom-16;AnimateLayout();}
  public void EnsureVisible(MapNode node){var r=Bounds(node);double left=r.Left*Document.Zoom+Document.PanX,right=r.Right*Document.Zoom+Document.PanX,top=r.Top*Document.Zoom+Document.PanY,bottom=r.Bottom*Document.Zoom+Document.PanY;if(left<66)Document.PanX+=66-left;else if(right>ActualWidth-66)Document.PanX-=right-ActualWidth+66;if(top<90)Document.PanY+=90-top;else if(bottom>ActualHeight-90)Document.PanY-=bottom-ActualHeight+90;}
  public void Reveal(MapNode node){CaptureLayout();EnsureVisible(node);Select(node);AnimateLayout();}
  void DrawSymbol(DrawingContext dc,string icon,Rect r,Brush brush){var geometry=Geometry.Parse(UiTheme.Icons[icon]);dc.PushTransform(new TranslateTransform(r.X,r.Y));dc.PushTransform(new ScaleTransform(r.Width/24,r.Height/24));dc.DrawGeometry(null,new Pen(brush,1.7){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round},geometry);dc.Pop();dc.Pop();}
  protected override void OnRender(DrawingContext dc){base.OnRender(dc);dc.DrawRectangle(UiTheme.Brush(UiTheme.Bg),null,new Rect(RenderSize));if(Document==null)return;
   dc.PushTransform(new TranslateTransform(PX,PY));dc.PushTransform(new ScaleTransform(Z,Z));var visible=Document.Visible().ToList();
   foreach(var n in visible.Where(n=>n.ParentId!=null)){var parent=Document.Find(n.ParentId);var p=VisualBounds(parent);var r=VisualBounds(n);bool right=r.X>=p.X;Point start=new Point(right?p.Right:p.Left,p.Top+p.Height/2),end=new Point(right?r.Left:r.Right,r.Top+r.Height/2);double bend=Math.Max(30,Math.Abs(end.X-start.X)*.48)*(right?1:-1);var geo=new StreamGeometry();using(var ctx=geo.Open()){ctx.BeginFigure(start,false,false);ctx.BezierTo(new Point(start.X+bend,start.Y),new Point(end.X-bend,end.Y),end,true,false);}dc.PushOpacity(.65);dc.DrawGeometry(null,new Pen(UiTheme.Brush(n.Color??UiTheme.Connector),2){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},geo);dc.Pop();}
   foreach(var n in visible){Rect rect=VisualBounds(n);bool central=n.Id==Document.RootId,selected=n.Id==SelectedId;var fill=UiTheme.Brush(central?UiTheme.Root:UiTheme.Node);if(selected){var halo=rect;halo.Inflate(4,4);dc.PushOpacity(.13);dc.DrawRoundedRectangle(UiTheme.Brush(UiTheme.Accent),null,halo,central?19:17,central?19:17);dc.Pop();}
    dc.DrawRoundedRectangle(fill,new Pen(UiTheme.Brush(selected||dropTarget==n.Id?UiTheme.Accent:n.Id==hover?UiTheme.Connector:UiTheme.Line),selected?1.4:.7),rect,central?15:13,central?15:13);double top=rect.Top+12;
    if(n.Images!=null&&n.Images.Count>0){try{BitmapSource bitmap;if(!images.TryGetValue(n.Images[0].Id,out bitmap)){using(var stream=new MemoryStream(workspace.ReadImage(n.Images[0]))){var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=400;b.StreamSource=stream;b.EndInit();b.Freeze();bitmap=b;images[n.Images[0].Id]=bitmap;}}var r=new Rect(rect.X+4,rect.Y+4,rect.Width-8,108);double scale=Math.Max(r.Width/bitmap.PixelWidth,r.Height/bitmap.PixelHeight);dc.PushClip(new RectangleGeometry(r,10,10));dc.DrawImage(bitmap,new Rect(r.X+(r.Width-bitmap.PixelWidth*scale)/2,r.Y+(r.Height-bitmap.PixelHeight*scale)/2,bitmap.PixelWidth*scale,bitmap.PixelHeight*scale));dc.Pop();}catch{}top+=116;}
    if(n.Id!=EditingId){var text=Text(n,UiTheme.Brush(UiTheme.Fg));text.MaxTextWidth=rect.Width-32;if(n.Done)text.SetTextDecorations(TextDecorations.Strikethrough);dc.PushOpacity(n.Done?.5:1);dc.DrawText(text,new Point(rect.X+16,top));dc.Pop();}
    if(n.NoteId!=null)dc.DrawEllipse(UiTheme.Brush(UiTheme.Accent),new Pen(UiTheme.Brush(UiTheme.Bg),2),new Point(rect.Right-3,rect.Bottom-3),4,4);
   }dc.Pop();dc.Pop();
   if(!Editing)foreach(var n in visible.Where(n=>n.Id==SelectedId||n.Id==hover||n.Collapsed)){
    if(n.Id==SelectedId||n.Id==hover){Rect add=AddHandle(n);dc.DrawEllipse(UiTheme.Brush(UiTheme.Side),new Pen(UiTheme.Brush(UiTheme.Line),1),new Point(add.X+13,add.Y+13),12,12);DrawSymbol(dc,"plus",new Rect(add.X+6,add.Y+6,14,14),UiTheme.Brush(UiTheme.Muted));}
    if(Document.Nodes.Any(c=>c.ParentId==n.Id)){var r=FoldHandle(n);dc.DrawRoundedRectangle(UiTheme.Brush(UiTheme.Side),new Pen(UiTheme.Brush(UiTheme.Line),.8),r,7,7);if(n.Collapsed){var t=new FormattedText(Document.Descendants(n.Id).Count.ToString(),L.Culture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),10,UiTheme.Brush(UiTheme.Muted),VisualTreeHelper.GetDpi(this).PixelsPerDip);dc.DrawText(t,new Point(r.X+(r.Width-t.Width)/2,r.Y+2));}else DrawSymbol(dc,"collapse",new Rect(r.X+5,r.Y+3,12,12),UiTheme.Brush(UiTheme.Muted));}
   }
  }
  public static string Contrast(string color){var c=(Color)ColorConverter.ConvertFromString(color);return c.R*.299+c.G*.587+c.B*.114>155?"#202024":"#FFFFFF";}
 }
}
