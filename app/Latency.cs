using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows;
partial class Box{
 static int FreePort(){using var l=new TcpListener(IPAddress.Loopback,0);l.Start();return ((IPEndPoint)l.LocalEndpoint).Port;}
 static async Task<Process> RunCore(string cfg,int local,CancellationToken cancel){
 var start=new ProcessStartInfo(Path.Combine(core,"xray.exe"),"run -format json -c stdin:"){WorkingDirectory=core,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,StandardInputEncoding=new UTF8Encoding(false)};
 var proc=Process.Start(start);
 try{await proc.StandardInput.WriteAsync(cfg);proc.StandardInput.Close();
 for(int i=0;i<80;i++){
 if(proc.HasExited)throw new InvalidDataException("Xray rejected this configuration or port. Check transport, credentials and security.");
 await Task.Delay(60,cancel);
 try{using var client=new TcpClient();await client.ConnectAsync(IPAddress.Loopback,local,cancel);if(!proc.HasExited)return proc;}catch(SocketException){}}
 throw new TimeoutException("Xray startup timed out.");}
 catch{EndCore(proc);throw;}}
 static void EndCore(Process p){if(p==null)return;try{if(!p.HasExited){p.Kill();p.WaitForExit(1500);}}finally{p.Dispose();}}
 static async Task<long> HttpPing(int local,CancellationToken token,string preferred="Auto",Action<string> report=null){
 using var handler=new SocketsHttpHandler{UseProxy=true,Proxy=new WebProxy($"socks5://127.0.0.1:{local}"),AllowAutoRedirect=false,UseCookies=false,AutomaticDecompression=DecompressionMethods.All};
 using var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(8),MaxResponseContentBufferSize=131072};
 Exception last=null;
 foreach(var (label,url) in new[]{("Google","https://www.google.com/generate_204"),("Gstatic","https://www.gstatic.com/generate_204"),("Cloudflare","https://www.cloudflare.com/cdn-cgi/trace"),("Microsoft","http://www.msftconnecttest.com/connecttest.txt"),("HTTP","http://connectivitycheck.gstatic.com/generate_204")}.OrderBy(v=>v.Item1==preferred?0:1)){
 
 long best=long.MaxValue;var samples=new List<string>();
 for(int i=0;i<2;i++){
 using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(6500);
 try{
 var sw=Stopwatch.StartNew();using var response=await client.GetAsync(url,HttpCompletionOption.ResponseContentRead,timeout.Token);
 long ms=Math.Max(1,sw.ElapsedMilliseconds);var content=await response.Content.ReadAsStringAsync(timeout.Token);
 if(label=="Microsoft"?response.StatusCode!=HttpStatusCode.OK||content.Trim()!="Microsoft Connect Test":label=="Cloudflare"?response.StatusCode!=HttpStatusCode.OK||!content.Contains("ip="):response.StatusCode!=HttpStatusCode.NoContent)throw new HttpRequestException("HTTP "+(int)response.StatusCode);
 best=Math.Min(best,ms);samples.Add(ms+" ms");
 }catch(Exception e){last=e;samples.Add(e is OperationCanceledException?"Timeout":e is HttpRequestException he?he.HttpRequestError.ToString():"Failed");if(token.IsCancellationRequested||e is OperationCanceledException&&preferred=="Auto")break;}
 }
 report?.Invoke(label+" • "+string.Join(" / ",samples));
 if(best!=long.MaxValue)return best;
 token.ThrowIfCancellationRequested();}
 throw last??new HttpRequestException();}
 Dictionary<Profile,long> latency=new();
 CancellationTokenSource batch;
 async Task All(List<Profile> items){
 using var gate=new SemaphoreSlim(2);using var cts=new CancellationTokenSource();batch=cts;
 int done=0;status.Text=$"Testing 0 / {items.Count}";
 try{await Task.WhenAll(items.Select(async a=>{await gate.WaitAsync();try{if(!cts.IsCancellationRequested){await Probe(a,cts.Token);status.Text=$"Testing {++done} / {items.Count}";}}finally{gate.Release();}}));}
 finally{batch=null;}
 status.Text=$"{items.Count(v=>latency.ContainsKey(v))} passed • {done} tested"; }
 async void TestList(List<Profile> list){
 if(busy)return;busy=true;ContentPanel(false);
 try{await All(list);}catch{status.Text="Test interrupted.";}finally{busy=false;ContentPanel(true);ShowPage();}}
 async void PingOne(Profile a){
 if(busy)return;if(a==null){Go("Configs");return;}busy=true;ContentPanel(false);
 status.Text=a.Kind=="Xray"?T("Testing Xray…"):"ICMP…";
 try{await Probe(a,CancellationToken.None);status.Text=Short(a.Name,26)+"  ·  "+T(times[a]);}finally{busy=false;ContentPanel(true);ShowPage();}}
 async Task Probe(Profile a,CancellationToken token){
 latency.Remove(a);Process tmp=null;
 using var limit=CancellationTokenSource.CreateLinkedTokenSource(token);limit.CancelAfter(TimeSpan.FromSeconds(47));
 try{long ms;
 if(a.Kind=="Xray"){
 int local=port;
 if(a!=active||x==null||x.HasExited){
 local=FreePort();var config=Json(Engine.X(a,new Options(),local));
 tmp=await RunCore(config,local,limit.Token);}
 ms=await HttpPing(local,limit.Token,o.CheckHost,v=>{Log(Short(a.Name,20)+" · "+v);});
 times[a]=ms+" ms";}
 else{using var ping=new Ping();var r=await ping.SendPingAsync(a.Host,4500).WaitAsync(TimeSpan.FromSeconds(6),limit.Token);
 if(r.Status!=IPStatus.Success){times[a]=r.Status==IPStatus.TimedOut?"Timeout":"Unreachable";return;}ms=r.RoundtripTime;times[a]="ICMP "+ms+" ms";}
 latency[a]=ms;}
 catch(OperationCanceledException){times[a]=token.IsCancellationRequested?"Cancelled":"Timeout";}
 catch(TimeoutException){times[a]="Timeout";}
 catch(HttpRequestException){times[a]="No response";}
 catch(PingException){times[a]="Unreachable";}
 catch(Exception e){times[a]="Config error";Log("Core • "+e.GetType().Name);}
 finally{EndCore(tmp);
 Log(a.Kind+" • "+times.GetValueOrDefault(a,"Failed"));}}
}










