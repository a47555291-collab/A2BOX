using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Net.Http;
using System.Text.Json;
using static System.Math;
partial class Box{
 static readonly string[] symbols={"M3 10L10 4Q12 2 14 4L21 10V18Q21 21 18 21H6Q3 21 3 18ZM9 16H15","M3 7L12 3 21 7 12 11ZM3 12L12 16 21 12M3 17L12 21 21 17","M12 2L21 6V11Q21 18 12 22Q3 18 3 11V6ZM8 12L11 15 16 9","M3 18V14M9 20V7M15 17V3M21 18V10","M3 7H7M13 7H21M3 17H11M17 17H21M13 7A3 3 0 1 1 7 7A3 3 0 1 1 13 7M17 17A3 3 0 1 1 11 17A3 3 0 1 1 17 17","M3 18A10 10 0 1 1 21 18M10 16L17 9M5 13H6M12 6V7","M2 13H6L10 4 14 20 18 11H22","M12 2V12M6 5A9 9 0 1 0 18 5","M3 7H21L17 3M21 17H3L7 21","M4 6H20V21H4ZM4 11H20M8 3V8M16 3V8M9 16H14","M12 3V19M6 13L12 19L18 13","M12 21V5M6 11L12 5L18 11","M9 22V18Q4 20 3 16L1 15M15 22V18Q15 16 14 15Q21 15 21 9Q21 7 19 5V2L15 4Q12 3 9 4L5 2V5Q3 7 3 9Q3 15 10 15Q9 16 9 18"};
 FrameworkElement Symbol(int i,string color=null)=>new System.Windows.Shapes.Path{Data=Geometry.Parse(symbols[i]),Stroke=B(color??blue),StrokeThickness=2.45,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Margin=new Thickness(3),Width=25,Height=25,FlowDirection=FlowDirection.LeftToRight};
 static T Atlas<T>(string n){using var f=typeof(Box).Assembly.GetManifestResourceStream(n+".json");return JsonSerializer.Deserialize<T>(f);}
 class Sky:FrameworkElement{
 static readonly int[][] dots=Atlas<int[][]>("dots");
 static readonly Dictionary<string,string> flags=Atlas<Dictionary<string,string>>("flags");
 static readonly (string code,Point[] pts)[] lines=land.Value.EnumerateArray().SelectMany(c=>c[1].EnumerateArray().Select(r=>(c[0].GetString(),r.EnumerateArray().Select(v=>new Point(v[0].GetDouble(),v[1].GetDouble())).ToArray()))).ToArray();
 static readonly Geometry jet=Geometry.Parse("M0 -14 Q2 -14 2 -5 L13 3 V5 L2 2 L2 9 L6 12 V14 L0 12 L-6 14 V12 L-2 9 L-2 2 L-13 5 V3 L-2 -5 Q-2 -14 0 -14Z");
 readonly Place from,to;readonly Brush[] pixels;readonly DateTime start;
 readonly Brush sea=B("#111612"),ice=B(blue),dim=B("#80"+blue.Substring(1));
 public Sky(Place a,Place b,DateTime epoch){
 from=a;to=b;start=epoch;ClipToBounds=true;FlowDirection=FlowDirection.LeftToRight;
 if(b?.Code!=null&&flags.TryGetValue(b.Code.ToUpperInvariant(),out var data))pixels=Enumerable.Range(0,375).Select(i=>(Brush)B("#"+data.Substring(i*6,6))).ToArray();
 var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(42)};timer.Tick+=(_,_)=>InvalidateVisual();Loaded+=(_,_)=>{if(!calm&&SystemParameters.ClientAreaAnimation)timer.Start();};Unloaded+=(_,_)=>timer.Stop();}
 protected override void OnRender(DrawingContext d){
 double s=!calm&&!rendering&&SystemParameters.ClientAreaAnimation?(DateTime.UtcNow-start).TotalSeconds:5,w=ActualWidth/2,h=ActualHeight/2,u=Min(w,h),k=PI/180;
 if(pixels!=null&&s>=3.2){
 double gap=Min(w/14,h/9.4);d.PushOpacity(Min(1,(s-3.2)*3));
 for(int j=0;j<375;j++){int i=j%25;double wave=Sin(i*.34-s*2.6+j/25*.07);double reveal=Clamp((s-3.2)*3.4-i*.071-j/25*.04,0,1);d.PushOpacity(reveal*(.86+.14*wave));d.DrawEllipse(pixels[j],null,new(w+(i-12)*gap,h+(j/25-7+.73*wave)*gap),gap*.37*reveal,gap*.37*reveal);d.Pop();}d.Pop();return;}
 double p=to==null?0:Clamp(s/2,0,1);p=p*p*(3-2*p);
 double x0=from?.Lon??to?.Lon??25,y0=from?.Lat??to?.Lat??18,dx=((to?.Lon??x0)-x0+540)%360-180,dy=(to?.Lat??y0)-y0;
 double lon=x0+dx*p+(to==null?8*Sin(s*.3):0),lat=(y0+dy*p)*k,r=u*(.87+(to==null?0:Pow(Clamp(s-2,0,1),2)*(pixels==null?.1:2.2)));
 if(pixels!=null)d.PushOpacity(Clamp((3.2-s)*3,0,1));
 d.DrawEllipse(sea,new Pen(dim,1),new(w,h),r,r);
 Point Project(double x,double y,out double z){double a=(x-lon)*k,b=y*k;z=Sin(b)*Sin(lat)+Cos(b)*Cos(a)*Cos(lat);return new(w+r*Cos(b)*Sin(a),h-r*(Sin(b)*Cos(lat)-Cos(b)*Cos(a)*Sin(lat)));}
 foreach(var q in dots){var pt=Project(q[0],q[1],out double z);if(z>0)d.DrawEllipse(z>.55?ice:dim,null,pt,r*.009,r*.009);}
 foreach(var (code,pts) in lines){var shape=new StreamGeometry();using(var path=shape.Open()){bool visible=false;foreach(var q in pts){var v=Project(q.X,q.Y,out var z);if(z>0){if(!visible)path.BeginFigure(v,false,false);else path.LineTo(v,true,false);}visible=z>0;}}bool hot=code==to?.Code||code==from?.Code;d.DrawGeometry(null,new Pen(hot?Brushes.White:Brushes.LightGray,hot?1.2:.47),shape);}
 if(to!=null&&s<3.2){double scan=u*(s%1);d.DrawEllipse(null,new Pen(dim,1.3),new(w,h),scan,scan);}Point prev=new(w,h);if(from!=null&&to!=null)for(int i=0;i<=80;i++){double f=p*i/80;var pt=Project(x0+dx*f,y0+dy*f,out double z);pt.Y-=Sin(f*PI)*r*.24;if(z>0){d.DrawEllipse(dim,null,pt,4,4);if(i==80)d.DrawEllipse(null,new Pen(ice,2),pt,8+s*13%14,8+s*13%14);if(i==80){d.PushTransform(new TranslateTransform(pt.X,pt.Y));d.PushTransform(new RotateTransform(90+Atan2(pt.Y-prev.Y,pt.X-prev.X)*180/PI));d.DrawGeometry(Brushes.White,new Pen(sea,.9),jet);d.Pop();d.Pop();}else d.DrawEllipse(ice,null,pt,1.6,1.6);prev=pt;}}
 if(pixels!=null)d.Pop();}
 }
 Place shown;DateTime epoch;bool measuring;string speed="";
 double jitter11; int phase11; readonly List<double> samples11=new();
 string benchName="";void MeasureLink()=>RunBench(null);async void RunBench(Profile single){
 if(measuring||busy)return;if(single!=null&&active!=null){status.Text=T("Disconnect first.");return;}benchName=single==null?"":Short(single.Name,24);System.Diagnostics.Process temp=null;measuring=true;int gen=generation;speed="";dl10=ul10=ms10=0;jitter11=0;phase11=0;samples11.Clear();ShowPage();
 void Check(){if(gen!=generation)throw new OperationCanceledException();}
 void Paint(){if(page=="Speed")ShowPage();}
 try{
 int testPort=x!=null?port:0;if(single!=null){testPort=FreePort();temp=await RunCore(Json(Engine.X(single,new Options(),testPort)),testPort,System.Threading.CancellationToken.None);}using var h=new HttpClientHandler{UseProxy=testPort>0,AllowAutoRedirect=false,UseCookies=false};if(testPort>0)h.Proxy=new System.Net.WebProxy($"socks5://127.0.0.1:{testPort}");
 using var c=new HttpClient(h){Timeout=TimeSpan.FromSeconds(60)};
 c.DefaultRequestHeaders.CacheControl=new(){NoCache=true,NoStore=true};
 var payload=new byte[1000000];System.Security.Cryptography.RandomNumberGenerator.Fill(payload);
 async Task<double> Run(int mode){
 Check();int n=mode==0?1:mode==1?3000000:payload.Length;
 var url="https://speed.cloudflare.com/"+(mode==2?"__up?":"__down?bytes="+n+"&")+"r="+Guid.NewGuid().ToString("N");
 using var token=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(60));
 var sw=System.Diagnostics.Stopwatch.StartNew();
 if(mode==2){using var post=new ByteArrayContent(payload);post.Headers.ContentType=new("application/octet-stream");using var res=await c.PostAsync(url,post,token.Token);res.EnsureSuccessStatusCode();}
 else{using var input=await c.GetStreamAsync(url,token.Token);var buffer=new byte[65536];int count=0;long last=0;
 while(true){int got=await input.ReadAsync(buffer,token.Token);Check();if(got==0)break;count+=got;if(count>n)throw new Exception();
 if(mode==1&&sw.ElapsedMilliseconds-last>300){last=sw.ElapsedMilliseconds;dl10=count*8e-6/sw.Elapsed.TotalSeconds;Paint();}}
 if(count!=n)throw new Exception();}
 sw.Stop();Check();return mode==0?sw.Elapsed.TotalMilliseconds:n*8e-6/sw.Elapsed.TotalSeconds;}
 await Run(0);var times11=new double[5];for(int i=0;i<5;i++)times11[i]=await Run(0);
 jitter11=Enumerable.Range(1,4).Average(i=>Abs(times11[i]-times11[i-1]));ms10=(long)Round(times11.Order().ElementAt(2));
 for(int m=1;m<=2;m++){phase11=m;Paint();var values=new List<double>();
 for(int i=0;i<3;i++){double value=await Run(m);values.Add(value);samples11.Add(value);if(m==1)dl10=value;else ul10=value;Paint();}
 if(m==1)dl10=values.Order().ElementAt(1);else ul10=values.Order().ElementAt(1);}
 }catch{speed=o.Fa?"تست کامل نشد":"Test incomplete";dl10=ul10=0;}
 finally{EndCore(temp);if(gen!=generation){dl10=ul10=ms10=0;jitter11=0;samples11.Clear();}measuring=false;phase11=0;Paint();}}

 readonly Queue<long>[] samples9={new(),new()};
 readonly System.Windows.Shapes.Polyline[] graphs9=new System.Windows.Shapes.Polyline[2];
 void Plot9(int i,long n){
 var q=samples9[i];if(n>=0){if(rates[i]!=null)rates[i].Text=Bytes(n)+"/s";q.Enqueue(n);if(q.Count>32)q.Dequeue();}
 if(graphs9[i]==null)return;
 double max=Max(1,q.DefaultIfEmpty().Max());int col=32-q.Count;
 var pts=new PointCollection{new Point(0,26)};foreach(var value in q)pts.Add(new Point(col++*5,26-23*value/max));
 if(q.Count==0)pts.Add(new Point(155,26));graphs9[i].Points=pts;}
}



