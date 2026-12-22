using System.Net.Http;
using System.Text;
using System.Text.Json;
record Feed(string Id,string Url,string Title,DateTime Updated,long? Used=null,long? Total=null,long? Expire=null);
static class Feeds {
 public static List<Profile> Parse(string s,string id,out int skipped){
 s=s.Trim().TrimStart('\ufeff');skipped=0;
 if(!s.Contains("://")){s=string.Concat(s.Where(c=>!char.IsWhiteSpace(c))).Replace('-','+').Replace('_','/');
 s=Encoding.UTF8.GetString(Convert.FromBase64String(s.PadRight((s.Length+3)/4*4,'=')));}
 var result=new List<Profile>();
 foreach(var line in s.Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Distinct()){
 if(line.StartsWith('#'))continue;
 try{var p=Engine.Read(line) with {Source=id};
 if(p.Port<=0||p.Port>65535||p.Host.Length==0)throw new FormatException();
 Engine.X(p,new Options(),10808);result.Add(p);}
 catch{skipped++;}
 if(result.Count>2000)throw new FormatException();}
 if(result.Count==0)throw new FormatException();return result;}
 public static async Task<(string body,string meta)> Fetch(Uri uri){
 if(uri.Scheme!="https"||!string.IsNullOrEmpty(uri.UserInfo))throw new FormatException();
 using var client=new HttpClient(new HttpClientHandler{UseCookies=false,AutomaticDecompression=System.Net.DecompressionMethods.All}){Timeout=TimeSpan.FromSeconds(24),MaxResponseContentBufferSize=4194304};
 client.DefaultRequestHeaders.UserAgent.ParseAdd("A2Box/3.0");
 using var response=await client.GetAsync(uri);response.EnsureSuccessStatusCode();return(await response.Content.ReadAsStringAsync(),response.Headers.TryGetValues("subscription-userinfo",out var values)?string.Join(";",values):"");}
}
partial class Box {
 static Feed Quota(Feed feed,string meta){
 long? Get(string s){var m=System.Text.RegularExpressions.Regex.Match(meta,@"(?i)\b"+s+@"\s*=\s*(\d+)");return long.TryParse(m.Groups[1].Value,out long v)&&v>=0?v:null;}
 var u=Get("upload");var d=Get("download");var exp=Get("expire");var total=Get("total");
 return feed with{Used=u==null&&d==null?null:(u??0)+(d??0),Total=total>0?total:null,Expire=exp is >0 and <253402300800?exp:null};}
 static string Size(long? n)=>n==null?"—":n>=1073741824?$"{n/1073741824d:F2} GB":Bytes(n.Value);
 System.Windows.Controls.Border Subscription(Feed f){
 var left=f.Total-f.Used;var days=f.Expire==null?"—":Math.Max(0,Math.Ceiling((DateTimeOffset.FromUnixTimeSeconds(f.Expire.Value)-DateTimeOffset.UtcNow).TotalDays)).ToString();
 var bar=Meter(f.Total>0&&f.Used!=null?f.Used.Value/(double)f.Total.Value:0,blue,15);
 return Card(Col(Pair(Col(L(Short(f.Title,19),17),L(f.Updated.ToString("MMM d  ·  HH:mm")+"   /   "+o.Items.Count(v=>v.Source==f.Id)+" "+T("servers"),13,muted)),Row(Share(f.Url),Btn(Symbol(8),()=>Sync(f.Url),true),Small("\uE74D","Remove subscription",()=>RemoveFeed(f)))),Pair(L(T("Total")+" "+Size(f.Total),13,muted),L(f.Total>0&&f.Used!=null?(f.Used.Value*100d/f.Total.Value).ToString("0.#")+"%":"—",15,blue)),bar,Pair(L(T("Used")+" "+Size(f.Used)+"  ·  "+T("Left")+" "+Size(left==null?null:Math.Max(0,left.Value)),13),Card(Row(Symbol(9),L(days,15,blue)),"#25"+blue.Substring(1),16,2))));}
 bool sub;
 string group="";
 async void Sync(string url){
 if(busy)return;
 if(!Uri.TryCreate(url.Trim(),UriKind.Absolute,out var uri)||uri.Scheme!="https"){status.Text="Enter an HTTPS subscription URL.";return;}
 var feed=o.Feeds.Find(f=>f.Url==uri.AbsoluteUri)??new Feed(Guid.NewGuid().ToString(),uri.AbsoluteUri,uri.IdnHost,DateTime.Now);
 if(active?.Source==feed.Id){status.Text="Disconnect this subscription first.";return;}
 busy=true;ContentPanel(false);status.Text="Updating "+feed.Title+"…";
 try{
 var (text,meta)=await Feeds.Fetch(uri);feed=Quota(feed,meta);int skipped=0;
 var fresh=await Task.Run(()=>Feeds.Parse(text,feed.Id,out skipped));
 var old=o;var prev=selected;
 try{o=JsonSerializer.Deserialize<Options>(Json(o));
 o.Items.RemoveAll(v=>v.Source==feed.Id);o.Items.AddRange(fresh);
 o.Feeds.RemoveAll(v=>v.Id==feed.Id);o.Feeds.Add(feed with{Updated=DateTime.Now});
 if(selected==null||selected.Source==feed.Id||!old.Feeds.Any(v=>v.Id==feed.Id))selected=fresh.Find(v=>v.Raw==prev?.Raw)??fresh[0];
 Save();}catch{o=old;selected=prev;throw;}
 importing=null;editing=null;group=feed.Id;sub=false;
 Log($"Feed updated • {fresh.Count} profiles • {skipped} skipped");status.Text=o.Fa?$"{fresh.Count} کانفیگ و {skipped} مورد رد شده":$"{fresh.Count} profiles • {skipped} skipped";
 }catch{Log("Feed update failed");status.Text=o.Fa?"به‌روزرسانی ناموفق بود. فهرست قبلی حفظ شد.":"Update failed. Check HTTPS access and feed format. Previous profiles kept.";}
 finally{busy=false;ContentPanel(true);ShowPage();}}
 void RemoveFeed(Feed f){
 if(active?.Source==f.Id){status.Text="Disconnect first.";return;}
 if(System.Windows.MessageBox.Show("Remove "+f.Title+" and its profiles?","A2Box",System.Windows.MessageBoxButton.YesNo)!=System.Windows.MessageBoxResult.Yes)return;
 o.Items.RemoveAll(p=>p.Source==f.Id);o.Feeds.Remove(f);if(selected?.Source==f.Id)selected=o.Items.FirstOrDefault();Save();group="";ShowPage();}
}






