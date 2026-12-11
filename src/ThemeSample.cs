using System;using System.Windows;using System.Windows.Media;
namespace WeMaps {
 public sealed class ThemeSample:FrameworkElement {
  readonly string theme;
  public ThemeSample(string value){theme=value;}
  protected override void OnRender(DrawingContext dc){bool light=theme=="Light"||theme=="Clay";string bg=theme=="Clay"?"#F5F1E9":theme=="Navy"?"#171A24":light?"#F7F7F8":"#1C1C1E";string accent=theme=="Amber"?"#E5B94C":theme=="Pine"?"#87B79C":theme=="Lavender"?"#BB9AE7":theme=="Clay"?"#B76B4B":theme=="Sky"?"#80B9E0":theme=="Navy"?"#8F9AFF":theme=="Graphite"?"#A8BBA4":"#0A84FF";var branch=UiTheme.Brush(UiTheme.Blend(bg,accent,.65));dc.DrawRoundedRectangle(UiTheme.Brush(bg),new Pen(UiTheme.Brush(UiTheme.Blend(bg,light?"#000000":"#FFFFFF",.13)),.8),new Rect(0,0,ActualWidth,ActualHeight),7,7);dc.DrawLine(new Pen(branch,1.3),new Point(30,23),new Point(60,12));dc.DrawLine(new Pen(branch,1.3),new Point(30,23),new Point(60,34));dc.DrawRoundedRectangle(UiTheme.Brush(accent),null,new Rect(10,18,24,10),4,4);var node=UiTheme.Brush(light?"#DEDEE3":"#424247");dc.DrawRoundedRectangle(node,null,new Rect(56,8,22,9),4,4);dc.DrawRoundedRectangle(node,null,new Rect(56,30,22,9),4,4);}
 }
}
