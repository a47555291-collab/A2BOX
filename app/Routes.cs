using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using System.IO;
using System.Diagnostics;
partial class Box{
 int section;
 static IEnumerable<string> Detect(){
 var found=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 foreach(var exe in new[]{"chrome","Telegram","msedge","firefox","Antigravity","Discord","brave","opera","WhatsApp","Spotify","steam","Code"}){
 foreach(var proc in Process.GetProcessesByName(exe)){using(proc){try{var path=proc.MainModule?.FileName;if(File.Exists(path))found.Add(path);}catch{}}}
 foreach(var key in new[]{Registry.CurrentUser,Registry.LocalMachine}){
 try{using var k=key.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\"+exe+".exe");
 var p=k?.GetValue("")?.ToString()?.Trim('"');if(File.Exists(p))found.Add(p);}catch(System.Security.SecurityException){}catch(UnauthorizedAccessException){}}}
 foreach(var p in new[]{@"%APPDATA%\Telegram Desktop\Telegram.exe",@"%LOCALAPPDATA%\Programs\Antigravity\Antigravity.exe",@"%ProgramFiles%\Google\Chrome\Application\chrome.exe",@"%LocalAppData%\Google\Chrome\Application\chrome.exe",@"%ProgramFiles(x86)%\Microsoft\Edge\Application\msedge.exe",@"%ProgramFiles%\Mozilla Firefox\firefox.exe"}){
 var path=Environment.ExpandEnvironmentVariables(p);if(File.Exists(path))found.Add(path);}
 return found;}
 void Routing(){
 var ui=body.Children;
 ui.Add(Row(Small("\uE76B","Settings",()=>Go("Settings")),L("Route Settings",24)));
 var tabs=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
 foreach(var (i,name,glyph) in new[]{(0,"Rules","\uE8AB"),(1,"Apps","\uE71D"),(2,"Domains","\uE774")}){
 var b=Btn(Row(Glyph(glyph,15,blue),L(name,14)),()=>{section=i;ShowPage();},section==i);b.Padding=new Thickness(1);tabs.Children.Add(b);}
 ui.Add(Card(tabs,panel,22,4));
 if(active!=null)ui.Add(L("Disconnect to edit",14,blue));
 var c=new StackPanel();var box=Card(c);ui.Add(box);
 void Rule(string glyph,string name,bool v,Action<bool> f)=>Line(c,Pair(Row(Glyph(glyph,16,blue),L(name)),Toggle(name,v,f)));
 void FieldRow(string label,string value,Action<string> fn){var tb=Field(value,64);tb.FlowDirection=FlowDirection.LeftToRight;tb.TextChanged+=(_,_)=>fn(tb.Text);c.Children.Add(Col(L(label),tb));}
 if(section==0){
 Rule("\uE774","Google services",o.Google,v=>o.Google=v);
 c.Children.Add(L("Gemini · Flow · Antigravity · Google APIs",13,muted));
 c.Children.Add(L("Uses your selected Xray server. Account and region limits still apply.",13,muted));
 Rule("\uE7BA","Block advertising",o.Ads,v=>o.Ads=v);
 if(o.Ads)c.Children.Add(L(o.Fa?"فیلتر دامنه + AdGuard DNS در تونل. تبلیغ درون ویدیو ممکن است باقی بماند.":"Domain filtering + AdGuard DNS in TUN. In-stream ads may remain.",13,muted));Rule("\uE72E","Block adult content",o.Adult,v=>o.Adult=v);
 Rule("\uE8AB","Bypass .ir domains",o.Iran,v=>o.Iran=v);
 Rule("\uE968","Bypass private LAN",o.Lan,v=>o.Lan=v);
 Rule("\uE711","Block UDP 443 (QUIC)",o.Quic,v=>o.Quic=v);
 c.Children.Add(L("Encrypted DNS · TUN",14,muted));var dns=new WrapPanel();
 foreach(var host in new[]{"1.1.1.1","8.8.8.8","9.9.9.9"})dns.Children.Add(Btn(host,()=>{o.Resolver=host;Save();ShowPage();},o.Resolver==host));
 dns.IsEnabled=!o.Ads;c.Children.Add(dns);}
 if(section==1){
 Rule("\uE71D","Tunnel only listed apps",o.Only,v=>o.Only=v);
 c.Children.Add(L(o.Only?"All other apps go direct. Add at least one app.":"Listed apps bypass TUN and filters. All others use Xray.",14,muted));
 void Add(string p){if(!o.Paths.Contains(p,StringComparer.OrdinalIgnoreCase))o.Paths.Add(p);Save();ShowPage();}
 c.Children.Add(Btn("+  Select EXE",()=>{var d=new OpenFileDialog{Filter="Applications|*.exe"};if(d.ShowDialog()==true)Add(d.FileName);},true));
 foreach(var p in o.Paths){var label=L(Path.GetFileName(p),15,blue);label.ToolTip=p;Line(c,Pair(label,Small("\uE74D","Remove",()=>{o.Paths.Remove(p);Save();ShowPage();})));}
 c.Children.Add(L("Detected apps",17));
 foreach(var p in Detect().Except(o.Paths,StringComparer.OrdinalIgnoreCase)){var b=Link("\uE710",Path.GetFileName(p),()=>Add(p));b.ToolTip=p;Line(c,b);}
 FieldRow("Also match by name · chrome.exe, Telegram.exe",o.Apps,v=>o.Apps=v);}
 if(section==2){
 c.Children.Add(L("Comma separated · example.com, example.org",13,muted));
 FieldRow("Block domains",o.Denied,v=>o.Denied=v);FieldRow("Always proxy",o.Via,v=>o.Via=v);FieldRow("Direct domains",o.Domains,v=>o.Domains=v);FieldRow("Direct IP / CIDR",o.Ips,v=>o.Ips=v);}
 c.IsEnabled=active==null;if(section==0){var checks=Col(Btn("Test Google services",GoogleCheck,true));foreach(var result in results){var label=L(result,14,blue);label.FlowDirection=FlowDirection.LeftToRight;checks.Children.Add(label);}ui.Insert(2,checks);}
 ui.Add(Btn("Save rules",()=>{Save();Go("Settings");},true));ui.Add(L("Xray only • App rules require TUN.",13,muted));}
}




