using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using static System.Math;
partial class Box {
 int lastTab=2; double dl10,ul10;long ms10;
 void Footer(){
 foot.Children.Clear();foot.FlowDirection=FlowDirection.LeftToRight;
 status.Foreground=B(blue);status.FontSize=12;status.MaxHeight=36;status.Margin=new Thickness(18,0,18,3);foot.Children.Add(status);
 int index=page switch{"Home"=>2,"Speed"=>4,"Usage"=>3,"Configs" or "WG / AWG"=>1,_=>0};
 var layer=new Grid{Width=370};var shift=new TranslateTransform(lastTab*74,0);
 var pill=new Border{Width=74,Height=49,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(29),Background=Shine("#FFFFFF","#D9DCD3"),RenderTransform=shift};
 layer.Children.Add(pill);dock=Row();layer.Children.Add(dock);
 string[] pages={"Settings","Configs","Home","Usage","Speed"};
 for(int i=0;i<5;i++){string n=pages[i];var b=Btn(Symbol(new[]{4,1,0,3,5}[i],i==index?"#080906":"#B1B3AE"),()=>Go(n));b.Width=70;b.Height=47;b.ToolTip=T(n);dock.Children.Add(b);}
 if(calm||rendering||!SystemParameters.ClientAreaAnimation)shift.X=index*74;else Animate(shift,TranslateTransform.XProperty,index*74,320);lastTab=index;
 var shell=Card(layer,panel,38,7);shell.Background=Shine("#DA282926","#EB090A0A");shell.Margin=new Thickness(16,4,16,14);foot.Children.Add(shell);}
 FrameworkElement Ring(double ratio,string center,string note,bool test){
 var g=new Grid{Height=222,Width=234,FlowDirection=FlowDirection.LeftToRight};
 for(int i=0;i<96;i++){
 double theta=(test?140+i*260/95d:i*3.75)*PI/180;
 var line=new System.Windows.Shapes.Line{X1=117+93*Cos(theta),Y1=111+93*Sin(theta),X2=117+104*Cos(theta),Y2=111+104*Sin(theta),Stroke=B(i<ratio*96?blue:test?"#363834":"#B49AFF"),StrokeThickness=4,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
 if(test&&!measuring&&i<ratio*96&&!rendering&&SystemParameters.ClientAreaAnimation)line.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(130)){BeginTime=TimeSpan.FromMilliseconds(i*6)});
 g.Children.Add(line);}
 var labels=Col(L(center,28),L(note,12,blue));labels.VerticalAlignment=VerticalAlignment.Center;foreach(FrameworkElement e in labels.Children)e.HorizontalAlignment=HorizontalAlignment.Center;g.Children.Add(labels);return g;}
 void Speed10(){
 var ui=body.Children;var ip=active==null?origin:exitPoint;
 var single=Btn(Symbol(1),()=>{if(!measuring){var raw=Clipboard.GetText().Trim();var item=Engine.Read(raw);if(item.Kind=="Xray")RunBench(item);}},true);single.ToolTip=o.Fa?"تست لینک Xray از کلیپ‌بورد":"Test Xray link from clipboard";ui.Add(Pair(Row(Symbol(5),L("Speed Test",23)),Row(single,Small("\uE774","IP",RefreshMap))));
 var address=L(benchName!=""?benchName:ip==null?"IP  —":ip.Country+"   "+(o.HideIP?"••••":ip.Ip),16,muted);address.HorizontalAlignment=HorizontalAlignment.Center;ui.Add(address);
 var gauge=Ring(Min(1,Log10(1+dl10)/3),dl10>0?dl10.ToString("F1"):measuring?"…":"—","Mbps   /   ↓",true);
 gauge.Effect=Glow(blue,16,.23);ui.Add(Card(Col(gauge,Pair(L(ms10>0?ms10+" ms":"— ms",16,blue),L("↑ "+(ul10>0?ul10.ToString("F1"):"—")+" Mbps",16,"#C3ADFF")))));
 var bars=new System.Windows.Controls.Primitives.UniformGrid{Columns=6,Height=88,FlowDirection=FlowDirection.LeftToRight};double peak=Max(.001,samples11.DefaultIfEmpty().Max());
 for(int i=0;i<6;i++){double val=samples11.ElementAtOrDefault(i);bars.Children.Add(Col(new Border{Child=new Border{Background=Shine(i<3?blue:"#CCABFF","#333B49"),CornerRadius=new CornerRadius(9),Height=Max(3,56*val/peak),VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(4,0,4,0)},Height=57},L(val>0?val.ToString("0.#"):"·",11)));}
 ui.Add(Card(Col(Pair(Row(Symbol(6),L(ms10>0?$"± {jitter11:F1} ms":"—",14)),Row(Symbol(10),L("×3"),Symbol(11),L("×3"))),bars)));
 var test=Btn(Symbol(phase11==2?11:phase11==1?10:5,"#080909"),MeasureLink,false,blue,32);test.ToolTip="Speed test";test.Height=62;test.IsEnabled=!measuring;ui.Add(test);ui.Add(Btn(Row(Symbol(1),L(o.Fa?"تست لینک Xray از کلیپ‌بورد":"Test clipboard Xray",13)),()=>single.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)),true));
 if(!measuring&&speed!=""&&ul10==0)ui.Add(L(speed));
 ui.Add(L("Cloudflare   •   HTTPS   •   12 MB",13,muted));}
 void OrbitHome(){
 var a=active??selected;bool wg=a!=null&&a.Kind!="Xray",live=active!=null;
 var dest=live?exitPoint:null;if(shown!=dest||epoch==default){shown=dest;epoch=DateTime.UtcNow;}
 var stack=Col();stack.FlowDirection=FlowDirection.LeftToRight;body.Children.Add(stack);var ui=stack.Children;
 var route=Btn(Symbol(8),()=>Go("Routing"),false,"#FF090A09",24);route.ToolTip=T("Routing");
 var locate=Small("\uE774","IP",RefreshMap);locate.Width=locate.Height=44;locate.Background=B("#FF090A09");
 ui.Add(Pair(Row(Brand(36),L("A2Box",24)),Row(route,locate)));
 var sky=new Grid{Height=rendering?244:Clamp(Height-580,170,258)};sky.Children.Add(new Sky(origin,dest,epoch));
 var pulse=Symbol(6);var ping=Btn(Row(pulse,L(a==null?"":times.GetValueOrDefault(a,""),13)),()=>{if(!busy&&a!=null&&SystemParameters.ClientAreaAnimation)pulse.BeginAnimation(OpacityProperty,new DoubleAnimation(.12,1,TimeSpan.FromMilliseconds(250)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever});PingOne(a);},false,"#DF151614",25);
 ping.Background=Shine("#604A5146","#E4131613");ping.Effect=Glow(blue,16,.24);ping.Padding=new Thickness(7,2,5,2);ping.ToolTip=wg?"ICMP":"Xray";ping.HorizontalAlignment=HorizontalAlignment.Right;ping.VerticalAlignment=VerticalAlignment.Top;sky.Children.Add(ping);
 ui.Add(Card(sky,"#FF010201",32,8));
 var title=Row();title.HorizontalAlignment=HorizontalAlignment.Center;
 string country=(dest??origin)?.Country??"A2BOX";
 foreach(char ch in (country.Length>13?(dest??origin).Code:country).ToUpperInvariant()){var tile=Card(L(ch.ToString(),17),"#DD171917",7,0);tile.Margin=new Thickness(1.5);title.Children.Add(tile);}ui.Add(title);
 FrameworkElement Address(Place p){var flag=p?.Code?.Length==2?string.Concat(p.Code.ToUpperInvariant().Select(ch=>char.ConvertFromUtf32(127397+ch))):"";var v=Col(NameLabel(flag+" "+(p?.Code??"—")),L(o.HideIP?"••••":p?.Ip??"—",14));v.MaxWidth=178;return v;}
 ui.Add(Pair(Address(origin),Address(dest)));
 var server=Btn(Row(Symbol(2),L(a==null?"Choose a server":Short(a.Name,19),14)),()=>{if(wg)kind=a.Kind;Go(wg?"WG / AWG":"Configs");});server.Padding=new Thickness(0);
 ui.Add(Pair(server,Row(L("TUN",12,muted),Toggle("TUN",wg||o.Tun,v=>o.Tun=v,wg))));
 duration=L("00:00:00",18,"#111309");up=L("—",12,muted);down=L("—",12,muted);
 var power=Btn(Pair(Symbol(7,"#111309"),duration),Connect,false,blue,36);
 power.Height=65;power.HorizontalContentAlignment=HorizontalAlignment.Stretch;power.Padding=new Thickness(16,0,16,0);power.Background=Shine(blue,"#E7"+blue.Substring(1),28);power.Effect=Glow(blue,23,.23);power.ToolTip=live?"Disconnect":"Connect";if(!calm&&live&&!rendering&&SystemParameters.ClientAreaAnimation)power.Effect.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.OpacityProperty,new DoubleAnimation(.15,.43,TimeSpan.FromSeconds(1.3)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever});ui.Add(power);
 var cards=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
 for(int i=0;i<2;i++){var graph=graphs9[i]=new System.Windows.Shapes.Polyline{Stroke=B(i==0?blue:"#F4F3FF"),Effect=Glow(i==0?blue:"#AB94FF",8,.65),StrokeThickness=2.8,StrokeLineJoin=PenLineJoin.Round,Width=158,Height=28};Plot9(i,-1);
 var rate=rates[i]=L("0 KB/s",21);if(live&&samples9[i].Count>0)rate.Text=Bytes(samples9[i].Last())+"/s";
 var b=Card(Col(Symbol(i==0?10:11,i==0?blue:ink),rate,graph,i==0?down:up),panel,26,9);b.Margin=new Thickness(3,10,3,4);cards.Children.Add(b);}
 ui.Add(cards);Stats();}
 TextBlock[] rates=new TextBlock[2];
}

