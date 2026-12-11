using System;using System.Windows;using System.Windows.Media;using System.Windows.Media.Animation;
namespace WeMaps {
 public sealed class ColumnWidthAnimation:AnimationTimeline {
  public GridLength From{get;set;}public GridLength To{get;set;}
  public override Type TargetPropertyType{get{return typeof(GridLength);}}
  protected override Freezable CreateInstanceCore(){return new ColumnWidthAnimation{From=From,To=To};}
  public override object GetCurrentValue(object origin,object destination,AnimationClock clock){double p=clock.CurrentProgress??0;double eased=1-Math.Pow(1-p,3);return new GridLength(From.Value+(To.Value-From.Value)*eased);}
 }
 public static class Motion {
  public static void Enter(UIElement element,bool reduced){if(reduced)return;element.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.25,1,TimeSpan.FromMilliseconds(150)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});}
 }
}
