using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Net;
using System.Net.Http;
using System.Text.Json;
partial class Box{
 record Place(string Ip,string Country,string Code,double Lat,double Lon);
 Place origin,exitPoint;bool globe;bool locating;int generation;
 static readonly Lazy<JsonElement> land=new(()=>{using var f=typeof(Box).Assembly.GetManifestResourceStream("land.json");return JsonDocument.Parse(f).RootElement;});
 static async Task<Place> Locate(int socks){
 using var h=new HttpClientHandler{UseProxy=socks>0,AllowAutoRedirect=false,UseCookies=false};
 if(socks>0)h.Proxy=new WebProxy($"socks5://127.0.0.1:{socks}");
 using var client=new HttpClient(h){Timeout=TimeSpan.FromSeconds(7)};
 foreach(var url in new[]{"https://ipwho.is/","https://ipapi.co/json/"}){
 try{using var j=JsonDocument.Parse(await client.GetStringAsync(url));var v=j.RootElement;
 string country=v.TryGetProperty("country_name",out var name)?name.GetString():v.GetProperty("country").GetString();
 return new(v.GetProperty("ip").GetString(),country,v.GetProperty("country_code").GetString(),v.GetProperty("latitude").GetDouble(),v.GetProperty("longitude").GetDouble());}catch{}}
 throw new HttpRequestException();}
 async Task Lookup(bool outbound){
 if(!o.Geo||locating)return;int gen=generation;locating=true;
 try{var p=await Locate(outbound&&x!=null?port:0);if(gen==generation){if(outbound)exitPoint=p;else origin=p;Log(outbound?"Exit location checked":"Origin location checked");}}
 catch{if(gen==generation){if(outbound)exitPoint=null;else origin=null;Log("IP lookup unavailable");status.Text=T("IP lookup unavailable");}}finally{locating=false;}}
 async void RefreshMap(){
 if(!o.Geo){if(MessageBox.Show(o.Fa?"مکان‌یابی تقریبی آی‌پی قبل و بعد اتصال با ipwho.is و در صورت خطا ipapi.co فعال شود؟":"Allow IP lookups via ipwho.is with ipapi.co as fallback?","A2Box",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;o.Geo=true;Save();}
 if(locating||busy)return;status.Text=T("Locating…");await Lookup(active!=null);if(status.Text==T("Locating…"))status.Text="";ShowPage();}
 FrameworkElement World(){
 var visual=new DrawingGroup();using(var dc=visual.Open()){
 var rect=new Rect(0,0,440,globe?265:165);dc.DrawRectangle(Brushes.Transparent,null,rect);
 double meridian=exitPoint?.Lon??origin?.Lon??28;
 Point Project(double x,double y,out bool front){
 if(!globe){front=true;return new Point(9+(x+180)*422/360,6+(86-y)*151/154);}
 var a=(x-meridian)*Math.PI/180;var b=y*Math.PI/180;front=Math.Cos(b)*Math.Cos(a)>=0;return new Point(220+125*Math.Cos(b)*Math.Sin(a),132-125*Math.Sin(b));}
 var outline=new Pen(B("#677DA19F"),.45);
 if(globe)dc.DrawEllipse(new RadialGradientBrush(Color.FromRgb(20,65,66),Color.FromRgb(5,14,21)),new Pen(B("#737BE8DD"),1),new Point(220,132),125,125);
 else for(int i=1;i<12;i++)dc.DrawLine(new Pen(B("#1964FAD3"),.5),new Point(i*36,0),new Point(i*36,165));
 dc.PushClip(new RectangleGeometry(rect));
 foreach(var country in land.Value.EnumerateArray()){
 string code=country[0].GetString();var fill=B(code==exitPoint?.Code?"#69FCD3":code==origin?.Code?"#F4BC76":"#32474E");
 foreach(var ring in country[1].EnumerateArray()){
 var geo=new StreamGeometry();using(var c=geo.Open()){bool first=true;
 foreach(var v in ring.EnumerateArray()){var pt=Project(v[0].GetDouble(),v[1].GetDouble(),out bool front);if(!front){first=true;continue;}if(first)c.BeginFigure(pt,true,true);else c.LineTo(pt,true,false);first=false;}}
 dc.DrawGeometry(fill,outline,geo);}}
 Point? Pin(Place p,string color){if(p==null)return null;var pt=Project(p.Lon,p.Lat,out bool front);if(!front)return null;dc.DrawEllipse(B("#36"+color),null,pt,9,9);dc.DrawEllipse(B("#"+color),new Pen(Brushes.White,1),pt,3.8,3.8);return pt;}
 var a1=Pin(origin,"FFBA67");var b1=Pin(exitPoint,"57F9D0");
 if(a1 is Point a&&b1 is Point b){var path=new StreamGeometry();using(var c=path.Open()){c.BeginFigure(a,false,false);c.QuadraticBezierTo(new Point((a.X+b.X)/2,Math.Max(2,Math.Min(a.Y,b.Y)-42)),b,true,true);}
 dc.DrawGeometry(null,new Pen(Shine("#FFC180","#6AFFD7"),2),path);}
 dc.Pop();}
 visual.Freeze();return new Image{Source=new DrawingImage(visual),Height=wide?(globe?320:260):(globe?265:157),Stretch=Stretch.Uniform,FlowDirection=FlowDirection.LeftToRight};}
 string PersianCountry(Place p){try{return new System.Globalization.RegionInfo(p.Code).EnglishName switch{"Iran"=>"ایران","Germany"=>"آلمان","United States"=>"آمریکا","Netherlands"=>"هلند","Turkey"=>"ترکیه","United Kingdom"=>"بریتانیا","Canada"=>"کانادا","France"=>"فرانسه","United Arab Emirates"=>"امارات","Sweden"=>"سوئد",_=>p.Country};}catch{return p.Country;}}
 Border MapPanel(){
 var title=Pair(Row(Glyph("\uE774",17,blue),L("IP route",17)),Row(Small("\uE909","Globe",()=>{globe=!globe;ShowPage();}),Small("\uE72C","Refresh",RefreshMap)));
 StackPanel Spot(string name,Place p,string color){var ip=L(p?.Ip??"—",13,muted);ip.FlowDirection=FlowDirection.LeftToRight;
 return Col(L(name,12,color),L(p==null?"—":(o.Fa?PersianCountry(p):p.Country),16),ip);}
 var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};grid.Children.Add(Spot("Before",origin,"#FFC180"));grid.Children.Add(Spot("Exit IP",exitPoint,blue));
 return Card(Col(title,World(),o.Geo?grid:Btn("Show my IP and country",RefreshMap,true),L(o.Fa?"مکان تقریبی • ipwho.is / ipapi.co":"Approximate • ipwho.is / ipapi.co",12,muted)));}
}




