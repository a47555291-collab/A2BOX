using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
partial class Box{
 static bool calm;static bool rendering=false;
 static BitmapImage Asset(string n)=>new(new Uri("pack://application:,,,/"+n+".png"));
 static LinearGradientBrush Shine(string a,string b,double angle=65)=>new(((SolidColorBrush)B(a)).Color,((SolidColorBrush)B(b)).Color,angle);
 static DropShadowEffect Glow(string c,double blur,double opacity)=>new(){Color=((SolidColorBrush)B(c)).Color,BlurRadius=blur,ShadowDepth=0,Opacity=opacity};
 static Image Brand(int size)=>new(){Source=Asset("Mark"),Width=size,Height=size,Margin=new Thickness(5),Effect=Glow("#BAFF43",16,.45)};
 static void Animate(Animatable a,DependencyProperty p,double v,int ms=170){
 if(calm||!SystemParameters.ClientAreaAnimation||rendering)return;
 a.BeginAnimation(p,new DoubleAnimation(v,TimeSpan.FromMilliseconds(ms)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});}
 static void Motion(Button b){
 b.RenderTransformOrigin=new Point(.5,.5);var z=new ScaleTransform();b.RenderTransform=z;
 b.PreviewMouseLeftButtonDown+=(_,_)=>{if(b.Effect!=null&&b.Tag==null||rendering||calm||!SystemParameters.ClientAreaAnimation)return;b.Tag=true;var g=Glow(blue,21,.5);b.SetCurrentValue(UIElement.EffectProperty,g);g.BeginAnimation(DropShadowEffect.OpacityProperty,new DoubleAnimation(.62,0,TimeSpan.FromMilliseconds(480)));};void Scale(double v){Animate(z,ScaleTransform.ScaleXProperty,v);Animate(z,ScaleTransform.ScaleYProperty,v);}
 b.MouseEnter+=(_,_)=>Scale(1.035);b.MouseLeave+=(_,_)=>Scale(1);
 b.PreviewMouseLeftButtonDown+=(_,_)=>Scale(.90);b.PreviewMouseLeftButtonUp+=(_,_)=>Scale(1.02);
 b.LostMouseCapture+=(_,_)=>Scale(1);}
 void Reveal(){
 if(rendering||calm||!SystemParameters.ClientAreaAnimation)return;
 var t=new TranslateTransform(0,19);body.RenderTransform=t;Animate(t,TranslateTransform.YProperty,0,325);
 body.BeginAnimation(OpacityProperty,new DoubleAnimation(.55,1,TimeSpan.FromMilliseconds(165)));}
 Border Card(UIElement c,string bg=panel,int r=23,int pad=11)=>new(){Child=c,CornerRadius=new CornerRadius(r),Padding=new Thickness(pad),Margin=new Thickness(0,7,0,7),Background=bg==panel?Shine("#DA242628","#ED08090B"):B(bg),BorderBrush=Shine("#43FFFFFF","#14FFFFFF"),BorderThickness=new Thickness(1)};
 bool wide;void Dashboard(){wide=false;
 OrbitHome();}}