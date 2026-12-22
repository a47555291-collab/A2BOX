using System.Net;
using System.Net.Http;
using System.Diagnostics;
using System.Windows.Controls;
partial class Box{
 string[] results=Array.Empty<string>();
 async void GoogleCheck(){
 if(busy)return;
 var a=active??selected;
 if(a?.Kind!="Xray"){status.Text=T("Choose an Xray server");return;}
 busy=true;ContentPanel(false);Process tmp=null;status.Text=T("Testing Google services…");
 try{
 int local=port;
 if(active==null){local=FreePort();tmp=await RunCore(Json(Engine.X(a,o,local)),local,System.Threading.CancellationToken.None);}
 using var client=new HttpClient(new SocketsHttpHandler{Proxy=new WebProxy($"socks5://127.0.0.1:{local}"),UseProxy=true,AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(8)};
 async Task<string> Check(string name,string url){
 try{var sw=Stopwatch.StartNew();using var response=await client.GetAsync(url,HttpCompletionOption.ResponseHeadersRead);return $"{name}   ·   HTTP {(int)response.StatusCode}   ·   {sw.ElapsedMilliseconds} ms";}
 catch(TaskCanceledException){return name+"   ·   "+T("Timeout");}catch{return name+"   ·   "+T("HTTPS failed");}}
 results=await Task.WhenAll(Check("Gemini","https://gemini.google.com/"),Check("Flow","https://labs.google/fx/tools/flow"),Check("Antigravity","https://antigravity.google/"),Check("Sign-in","https://accounts.google.com/"));
 foreach(var r in results)Log(r);status.Text=T("Network only • Account access not tested");
 }catch{status.Text=T("Config error");}finally{EndCore(tmp);busy=false;ContentPanel(true);ShowPage();}}
}
