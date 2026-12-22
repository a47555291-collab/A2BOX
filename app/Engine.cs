using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Web;
using System.Net;
record Profile(string Kind,string Name,string Host,int Port,string Raw,string Source="");
class Options {public bool HideIP{get;set;} public bool Calm{get;set;} public bool Pin{get;set;} public int Hue{get;set;}public string CheckHost{get;set;}="Auto";public bool GeoV7{get;set;}public List<Usage> History{get;set;}=new();public bool Google{get;set;}
 public bool Fa{get;set;} public bool Geo{get;set;} public bool Quic{get;set;}
 public string Denied{get;set;}="";public string Via{get;set;}="";public string Ips{get;set;}="";
 public string Resolver{get;set;}="1.1.1.1";public List<string> Paths{get;set;}=new();
 public bool ModeSet {get;set;} public List<Feed> Feeds {get;set;}=new();
 public List<Profile> Items {get;set;}=new();
 public int Last {get;set;} public bool Smart {get;set;} public bool Tun {get;set;}
 public bool Iran {get;set;}
 public bool Ads {get;set;}
 public bool Adult {get;set;}
 public bool Lan {get;set;}
 public string Domains {get;set;}="";
 public string Apps {get;set;}="";
 public bool Only {get;set;}
}
static class Engine {
 static string Decode(string s){s=s.Replace('-','+').Replace('_','/');return Encoding.UTF8.GetString(Convert.FromBase64String(s.PadRight((s.Length+3)/4*4,'=')));}
 public static Profile Read(string raw,string kind="Xray"){
 raw=raw.Trim();
 if(kind!="Xray"){
 if(!raw.StartsWith("[Interface]",StringComparison.OrdinalIgnoreCase)||Regex.IsMatch(raw,@"(?im)^\s*(PreUp|PostUp|PreDown|PostDown)\s*="))throw new Exception("Use a standard .conf without scripts.");
 if(kind=="WireGuard"&&Regex.IsMatch(raw,@"(?im)^\s*(Jc|Jmin|H1|S1)\s*="))throw new Exception("Select AmneziaWG for this profile.");
 var m=Regex.Match(raw,@"(?im)^\s*Endpoint\s*=\s*(\S+):(\d+)");
 if(!m.Success||!Regex.IsMatch(raw,@"(?i)\[Peer\]"))throw new Exception("Missing peer or endpoint.");
 var h=m.Groups[1].Value.Trim('[',']');return new(kind,h,h,int.Parse(m.Groups[2].Value),raw);
 }
 if(raw.StartsWith("vmess://")){
 var j=JsonDocument.Parse(Decode(raw[8..])).RootElement;
 return new(kind,j.TryGetProperty("ps",out var ps)?ps.ToString():"VMess",j.GetProperty("add").ToString(),int.Parse(j.GetProperty("port").ToString()),raw);}
 var u=new Uri(raw);
 if(u.Scheme is not ("vless" or "trojan" or "ss")||u.Port<1||u.UserInfo=="")throw new Exception("Expected VLESS, VMess, Trojan or SIP002 Shadowsocks.");
 return new(kind,u.Fragment.Length>1?Uri.UnescapeDataString(u.Fragment[1..]):u.Host,u.IdnHost,u.Port,raw);
 }
 public static object X(Profile p,Options o,int port,int http=0){
 var vm=p.Raw.StartsWith("vmess://");
 var u=vm?new Uri("vmess://localhost"):new Uri(p.Raw);
 var q=HttpUtility.ParseQueryString(u.Query.Replace("+","%2B"));
 if(vm)foreach(var a in JsonDocument.Parse(Decode(p.Raw[8..])).RootElement.EnumerateObject())q[a.Name]=a.Value.ToString();
 string id=vm?q["id"]:Uri.UnescapeDataString(u.UserInfo);
 string net=vm?q["net"]??"tcp":q["type"]??"tcp",sec=vm?q["tls"]??"none":q["security"]??"none";
 if(sec=="")sec=vm||u.Scheme!="trojan"?"none":"tls";if(!vm&&u.Scheme=="trojan"&&q["security"]==null)sec="tls";if(net=="")net="tcp";net=net.Trim().ToLowerInvariant();sec=sec.Trim().ToLowerInvariant();if(net=="websocket")net="ws";if(net=="splithttp")net="xhttp";
 if(net is not ("tcp" or "raw" or "ws" or "grpc" or "xhttp" or "httpupgrade")||sec is not ("tls" or "none" or "reality")||q["plugin"]!=null)throw new Exception("Unsupported transport or security.");
 var address=p.Host;var serverPort=p.Port;var protocol=u.Scheme=="ss"?"shadowsocks":u.Scheme;
 object settings;
 if(protocol=="trojan")settings=new{servers=new[]{new{address,port=serverPort,password=id}}};
 else if(protocol=="shadowsocks"){var parts=(id.Contains(':')?id:Decode(id)).Split(':',2);settings=new{servers=new[]{new{address,port=serverPort,method=parts[0],password=parts[1]}}};}
 else {object user=vm?new{id,alterId=int.Parse(q["aid"]??"0"),security=q["scy"]??"auto"}:new{id,encryption=q["encryption"]??"none",flow=q["flow"]??""};
 settings=new{vnext=new[]{new{address,port=serverPort,users=new[]{user}}}};}
 var serverName=(q["sni"]??q["serverName"]) is {Length:>0} sn?sn:q["host"] is {Length:>0} hn?hn:address;
 var fingerprint=string.IsNullOrEmpty(q["fp"])?"chrome":q["fp"];
 var stream=new Dictionary<string,object>{{"network",net},{"security",sec}};
 if(sec=="tls")stream["tlsSettings"]=new{serverName,fingerprint,alpn=q["alpn"]?.Split(',',StringSplitOptions.RemoveEmptyEntries)};
 if(sec=="reality")stream["realitySettings"]=new{serverName,fingerprint,publicKey=q["pbk"]??q["publicKey"],shortId=q["sid"]??q["shortId"]??"",spiderX=q["spx"]??""};
 var path=q["path"]??"/";var host=q["host"]??"";
 if(net=="httpupgrade")stream["httpupgradeSettings"]=new{path,host};if(net=="ws")stream["wsSettings"]=new{path,host};
 if(net=="grpc")stream["grpcSettings"]=new{serviceName=vm?path.TrimStart('/'):q["serviceName"]??path.TrimStart('/'),authority=q["authority"]??host,multiMode=q["mode"]=="multi"};
 if((net=="raw"||net=="tcp")&&(vm?q["type"]:q["headerType"])=="http")stream["tcpSettings"]=new{header=new{type="http",request=new{path=path.Split(','),headers=new{Host=host.Split(',')}}}};
 if(net=="xhttp")stream["xhttpSettings"]=new{path,host,mode=q["mode"]??"auto",extra=string.IsNullOrWhiteSpace(q["extra"])?(JsonElement?)null:JsonSerializer.Deserialize<JsonElement>(q["extra"])};
 var rules=new List<object>();var block=new List<string>();
 if(o.Quic)rules.Add(new{type="field",network="udp",port="443",outboundTag="deny"});
 block.AddRange(Split(o.Denied).Select(d=>"domain:"+d.TrimStart('.')));
 if(o.Ads)block.AddRange(new[]{"geosite:category-ads-all","domain:doubleclick.net","domain:googleadservices.com","domain:googlesyndication.com","domain:adservice.google.com","domain:ads.youtube.com","domain:adsafeprotected.com","domain:adnxs.com","domain:app-measurement.com","domain:unityads.unity3d.com","domain:applovin.com","domain:ads.mopub.com","domain:amazon-adsystem.com"});
 if(o.Adult)block.Add("geosite:category-porn");
 if(block.Count>0)rules.Add(new{type="field",domain=block,outboundTag="deny"});
 if(o.Google)rules.Add(new{type="field",network="udp",port="443",domain=new[]{"domain:google.com","domain:google","domain:googleapis.com","domain:gstatic.com","domain:googleusercontent.com"},outboundTag="deny"});if(o.Google)rules.Add(new{type="field",domain=new[]{"domain:google.com","domain:google","domain:googleapis.com","domain:gstatic.com","domain:googleusercontent.com","domain:googlevideo.com","domain:ggpht.com","domain:googlesyndication.com","domain:youtube.com","domain:ytimg.com","domain:firebaseapp.com","domain:google.dev","domain:g.co","domain:googleapis.cn","domain:googleadservices.com","domain:googlezip.net","domain:googleweblight.com","domain:googletagmanager.com","domain:google-analytics.com"},outboundTag="proxy"});
 if(Split(o.Via).Length>0)rules.Add(new{type="field",domain=Split(o.Via).Select(d=>"domain:"+d.TrimStart('.')),outboundTag="proxy"});
 if(Split(o.Ips).Length>0)rules.Add(new{type="field",ip=Split(o.Ips),outboundTag="direct"});
 var direct=Split(o.Domains).Select(d=>"domain:"+d.TrimStart('.')).ToList();
 if(o.Iran)direct.Add("domain:ir");
 if(direct.Count>0)rules.Add(new{type="field",domain=direct,outboundTag="direct"});
 if(o.Lan)rules.Add(new{type="field",ip=new[]{"10.0.0.0/8","172.16.0.0/12","192.168.0.0/16","fc00::/7"},outboundTag="direct"});
 var ins=new List<object>{new{listen="127.0.0.1",port,protocol="socks",settings=new{udp=true},sniffing=new{enabled=true,destOverride=new[]{"http","tls","quic"},routeOnly=true}}};if(http>0)ins.Add(new{listen="127.0.0.1",port=http,protocol="http",settings=new{},sniffing=new{enabled=true,destOverride=new[]{"http","tls"},routeOnly=true}});return new{log=new{loglevel="warning"},inbounds=ins,outbounds=new object[]{new{protocol,settings,streamSettings=stream,tag="proxy"},new{protocol="freedom",tag="direct"},new{protocol="blackhole",tag="deny"}},routing=new{rules}};
 }
 static string[] Split(string s)=>s.Split(new[]{',','\n',';'},StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
 public static object T(Options o,int port){
 var rules=new List<object>{new{process_name=new[]{"xray.exe"},action="route",outbound="direct"},new{port=53,action="hijack-dns"}};
 var apps=Split(o.Apps);if(o.Only&&apps.Length==0&&o.Paths.Count==0)throw new Exception("Select apps before using Only mode.");
 if(o.Paths.Count>0)rules.Add(new{process_path=o.Paths,action="route",outbound=o.Only?"proxy":"direct"});if(apps.Length>0)rules.Add(new{process_name=apps,action="route",outbound=o.Only?"proxy":"direct"});
 return new{dns=new{servers=new[]{new{type="https",tag="cloud",server=o.Ads?"94.140.14.14":o.Resolver,tls=o.Ads?new{enabled=true,server_name="dns.adguard-dns.com"}:null,detour="proxy"}}},inbounds=new[]{new{type="tun",interface_name="A2Box",address=new[]{"172.28.99.1/30","fdfe:1234:9876::1/126"},auto_route=true,strict_route=true,stack="mixed"}},outbounds=new object[]{new{type="socks",tag="proxy",server="127.0.0.1",server_port=port,version="5"},new{type="direct",tag="direct"}},route=new{auto_detect_interface=true,rules,final=o.Only&&(apps.Length>0||o.Paths.Count>0)?"direct":"proxy"}};
 }
}














