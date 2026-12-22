using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
using System.Text;
using System.IO;
record Usage(string Day,string Id,string Name,string Kind,long Up,long Down,int Seconds);
partial class Box{
 static readonly HttpClient meter=new(new HttpClientHandler{UseProxy=false}){Timeout=TimeSpan.FromSeconds(2)};
 int metricPort,seconds;long priorUp,priorDown,lastU,lastD;bool sampling;string ident;
 string WithMetrics(string cfg){metricPort=FreePort();var n=JsonNode.Parse(cfg);n["metrics"]=JsonSerializer.SerializeToNode(new{listen="127.0.0.1:"+metricPort,tag="metrics"});n["stats"]=new JsonObject();n["policy"]=JsonSerializer.SerializeToNode(new{system=new{statsOutboundUplink=true,statsOutboundDownlink=true}});return n.ToJsonString();}
 void StartUsage(Profile a){foreach(var queue in samples9)queue.Clear();ident=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(a.Raw)));priorUp=priorDown=lastU=lastD=seconds=0;}
 async void Sample(){
 if(sampling||active==null||busy||ident==null)return;sampling=true;var gen=generation;var a=active;
 try{long u,d;
 if(a.Kind=="Xray"){using var doc=JsonDocument.Parse(await meter.GetStringAsync($"http://127.0.0.1:{metricPort}/debug/vars"));var p=doc.RootElement.GetProperty("stats").GetProperty("outbound").GetProperty("proxy");u=p.GetProperty("uplink").GetInt64();d=p.GetProperty("downlink").GetInt64();}
 else{var s=NetworkInterface.GetAllNetworkInterfaces().First(n=>n.Name=="A2BoxNative").GetIPStatistics();u=s.BytesSent;d=s.BytesReceived;}
 if(gen!=generation||active!=a)return;var day=DateTime.Now.ToString("yyyy-MM-dd");var old=o.History.FirstOrDefault(v=>v.Id==ident&&v.Day==day)??new Usage(day,ident,a.Name,a.Kind,0,0,0);
 var elapsed=(int)(DateTime.UtcNow-since).TotalSeconds;
 var ur=Math.Max(0,u-priorUp);var dr=Math.Max(0,d-priorDown);
 priorUp=u;priorDown=d;lastU+=ur;lastD+=dr;Plot9(0,dr);Plot9(1,ur);
 o.History.Remove(old);o.History.Add(old with{Up=old.Up+ur,Down=old.Down+dr,Seconds=old.Seconds+Math.Max(0,elapsed-seconds)});seconds=elapsed;
 if(seconds%30==0)Save();if(page=="Usage"&&seconds%5==0)ShowPage();
 }catch{if(gen==generation&&active==a&&seconds==0&&!logs.Any(s=>s.Contains("Counters unavailable")))Log("Counters unavailable");}finally{sampling=false;}}
 Border Meter(double ratio,string color="#66EBD2",int h=9){
 var g=new Grid{Height=h,Margin=new Thickness(6,7,6,8),FlowDirection=FlowDirection.LeftToRight};ratio=Math.Clamp(ratio,0,1);
 g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(ratio,GridUnitType.Star)});g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1-ratio,GridUnitType.Star)});
 var line=new Border{Background=B("#394044"),CornerRadius=new CornerRadius(8)};Grid.SetColumnSpan(line,2);g.Children.Add(line);if(ratio>0)g.Children.Add(new Border{Background=Shine("#9663FB",color,0),CornerRadius=new CornerRadius(8)});return new Border{Child=g};}
 int period=7;
 void UsagePage(){
 var ui=body.Children;ui.Add(Pair(L("Usage",26),Row(Btn("7d",()=>{period=7;ShowPage();},period==7),Btn("30d",()=>{period=30;ShowPage();},period==30),Btn("All",()=>{period=0;ShowPage();},period==0))));
 string Key(int offset)=>DateTime.Today.AddDays(offset).ToString("yyyy-MM-dd");
 var data=o.History.Where(r=>period==0||string.CompareOrdinal(r.Day,Key(1-period))>=0).ToArray();
 long u=data.Sum(v=>v.Up),d=data.Sum(v=>v.Down),total=u+d;
 ui.Add(Card(Ring(d/(double)Math.Max(1,total),Size(total),"↓ "+Size(d)+"    ↑ "+Size(u),false)));ui.Add(Card(Col(Pair(L(Size(total),26),L(TimeSpan.FromSeconds(data.Sum(v=>(long)v.Seconds)).TotalHours.ToString("0.0")+" h",19,blue)),Meter(total==0?0:d/(double)total),Pair(L("↓  "+Size(d),16,blue),L("↑  "+Size(u),16,"#B9BAFF")))));
 var activeDays=data.GroupBy(v=>v.Day).Select(g=>g.Sum(v=>v.Down+v.Up)).ToArray();
 ui.Add(Card(Col(Pair(Row(Symbol(9),L(activeDays.Length+" d")),Row(Symbol(1),L(data.Select(v=>v.Id).Distinct().Count().ToString()))),Pair(L("Ø  "+Size(total/Math.Max(1,activeDays.Length))+" / d",14,blue),L("▲  "+Size(activeDays.DefaultIfEmpty().Max())+" / d",14,"#BEADFF")))));
 int count=period==0?30:period;var days=Enumerable.Range(1-count,count).Select(i=>data.Where(v=>v.Day==Key(i)).Sum(v=>v.Up+v.Down)).ToArray();var max=Math.Max(1,days.Max());
 var bars=new UniformGrid{Columns=count,FlowDirection=FlowDirection.LeftToRight,Height=118};for(int i=0;i<count;i++){var h=days[i]*100d/max;var b=new Border{CornerRadius=new CornerRadius(5),Height=Math.Max(3,h),VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(2),Background=h>0?Shine(blue,"#174B5C"):B("#505456"),ToolTip=Key(i-count+1)+"  ·  "+Size(days[i])};bars.Children.Add(b);}
 ui.Add(Card(Col(L("Daily traffic",17),bars,Pair(L(Key(1-count),12,muted),L(Key(0),12,muted)))));
 var c=Col(L("By profile",18));foreach(var g in data.GroupBy(v=>v.Id).OrderByDescending(v=>v.Sum(r=>r.Up+r.Down))){var bytes=g.Sum(v=>v.Up+v.Down);var name=g.Last().Name;c.Children.Add(Pair(NameLabel(Short(name,27)),L(Size(bytes),15,blue)));c.Children.Add(Meter(bytes/(double)Math.Max(1,total)));c.Children.Add(L(g.Last().Kind+"  ·  ↑ "+Size(g.Sum(v=>v.Up))+"   ↓ "+Size(g.Sum(v=>v.Down))+"  ·  "+TimeSpan.FromSeconds(g.Sum(v=>v.Seconds)).TotalMinutes.ToString("0.0")+" min",13,muted));}
 if(data.Length==0)c.Children.Add(L("No recorded usage",14,muted));ui.Add(Card(c));}
 Popup pop;
 void Pop(Button anchor,FrameworkElement content){
 if(pop!=null)pop.IsOpen=false;
 var shell=Card(content,panel,22,12);shell.Background=Shine("#FA303739","#FB0E1518");shell.Width=300;if(SystemParameters.ClientAreaAnimation){shell.RenderTransformOrigin=new Point(.5,0);var z=new ScaleTransform(.85,.75);shell.RenderTransform=z;Animate(z,ScaleTransform.ScaleXProperty,1,235);Animate(z,ScaleTransform.ScaleYProperty,1,270);}
 pop=new Popup{PlacementTarget=anchor,Placement=PlacementMode.Bottom,HorizontalOffset=o.Fa?0:-245,AllowsTransparency=true,StaysOpen=false,PopupAnimation=PopupAnimation.Slide,Child=shell,FlowDirection=body.FlowDirection};pop.IsOpen=true;}
 Button Plus(bool normal,Action<string> import,Action<bool> pick){
 Button b=null;b=Small("\uE710","Add profile",()=>{
 editing=null;sub=false;
 Button Item(string i,string name,Action act)=>Link(i,name,()=>{pop.IsOpen=false;act();});
 var c=Col(Item("\uE8C8","Clipboard",()=>import(Clipboard.GetText())),Item("\uED14","QR image",()=>pick(true)),Item("\uE8E5","File",()=>pick(false)));
 if(normal)c.Children.Add(Item("\uE71B","Subscription",()=>{var url=Clipboard.GetText().Trim();if(url.StartsWith("https://",StringComparison.OrdinalIgnoreCase))Sync(url);else SubscriptionInput(b);}));
 Pop(b,c);});b.Background=B(blue);b.Content=Glyph("\uE710",22,"#080909");b.Width=b.Height=44;return b;}
 void SubscriptionInput(Button b){var f=Field("",65);f.FlowDirection=FlowDirection.LeftToRight;Pop(b,Col(L("Subscription URL"),f,Btn("Add subscription",()=>{pop.IsOpen=false;Sync(f.Text);},true)));f.Focus();}
 Button Share(string raw,bool compact=false){
 Button b=null;b=Small("\uE72D","Share",()=>{
 var data=new ZXing.BarcodeWriterPixelData{Format=ZXing.BarcodeFormat.QR_CODE,Options=new ZXing.QrCode.QrCodeEncodingOptions{CharacterSet="UTF-8",Width=256,Height=256,Margin=3}};
 var c=Col(L("Private access link",16),Btn("Copy",()=>{Clipboard.SetText(raw);pop.IsOpen=false;status.Text=T("Copied");},true));
 try{var pix=data.Write(raw);var bmp=BitmapSource.Create(pix.Width,pix.Height,96,96,PixelFormats.Bgra32,null,pix.Pixels,pix.Width*4);c.Children.Add(new Image{Source=bmp,Width=254,Height=254,FlowDirection=FlowDirection.LeftToRight});c.Children.Add(Btn("Save QR",()=>{var dlg=new Microsoft.Win32.SaveFileDialog{Filter="PNG |*.png",FileName="A2Box-QR.png"};if(dlg.ShowDialog()==true){using var stream=File.Create(dlg.FileName);var e=new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(bmp));e.Save(stream);}}));}catch{c.Children.Add(L("QR too large"));}Pop(b,c);});return b;}
}
