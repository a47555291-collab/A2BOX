using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.IO;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Win32;
using System.Text;
partial class Box:Window {
 static string root=AppContext.BaseDirectory,core=Path.Combine(root,"cores"),home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"A2Box"),save=Path.Combine(home,"profiles.bin");
 static string Json(object o)=>JsonSerializer.Serialize(o);
 static string qr(string path){
 var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.UriSource=new Uri(path);b.EndInit();
 var f=new FormatConvertedBitmap(b,PixelFormats.Bgra32,null,0);var bytes=new byte[f.PixelWidth*f.PixelHeight*4];f.CopyPixels(bytes,f.PixelWidth*4,0);
 return new ZXing.BarcodeReaderGeneric{AutoRotate=true,Options={TryHarder=true}}.Decode(bytes,f.PixelWidth,f.PixelHeight,ZXing.RGBLuminanceSource.BitmapFormat.BGRA32)?.Text??throw new Exception("No readable QR code.");}
 [STAThread] static void Main(string[] args){
 if(args.Length==2&&args[0]=="--watch"&&int.TryParse(args[1],out var pid)){Watch(pid);return;} using var mutex=new System.Threading.Mutex(true,"Local\\A2BoxDesktop",out bool first);if(!first){if(!args.Contains("--resume"))return;try{if(!mutex.WaitOne(12000))return;}catch(System.Threading.AbandonedMutexException){}}
 Directory.CreateDirectory(home);try{Restore();}catch{MessageBox.Show("Check Windows proxy settings.");}
 try{var app=new Application();var box=new Box();if(args.Contains("--resume"))box.Loaded+=(_,_)=>box.Connect();app.Run(box);}catch(Exception e){MessageBox.Show(e.Message,"A2Box");}
 }
 Options o=new();Profile selected,active;
 StackPanel body=new(),dock=new(){Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
 TextBlock status=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(24,8,24,8)};
 string page="Home",kind="WireGuard",native;
 Process x,t;bool busy;int port;
 Dictionary<Profile,string> times=new();
 static Brush B(string c)=>(Brush)new BrushConverter().ConvertFrom(c);
 static readonly string[] colors={"#C1FA39","#70E5FF","#C3A0FF","#FF9769"};static string blue=colors[0];const string ink="#FFFFFF",muted="#B9BFC6",panel="#E01C1D20";
 void Save(){o.Last=o.Items.IndexOf(selected);File.WriteAllBytes(save+".tmp",ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(o),null,DataProtectionScope.CurrentUser));File.Move(save+".tmp",save,true);}
 StackPanel foot=new();TextBlock duration,up,down;DateTime since;bool sorted;
 Profile editing;string importing;
 ScrollViewer scroll;
 Box(){
 var scrollStyle=new Style(typeof(System.Windows.Controls.Primitives.ScrollBar));
 scrollStyle.Setters.Add(new Setter(WidthProperty,9d));
 scrollStyle.Setters.Add(new Setter(TemplateProperty,XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'><Grid Background='Transparent'><Track Name='PART_Track' Orientation='Vertical' IsDirectionReversed='True'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#68C4E1FF' CornerRadius='4' Margin='2,3'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate>")));
 Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar),scrollStyle);
 if(!rendering&&File.Exists(save))o=JsonSerializer.Deserialize<Options>(ProtectedData.Unprotect(File.ReadAllBytes(save),null,DataProtectionScope.CurrentUser));
 if(!File.Exists(save))o.Fa=true;if(!o.GeoV7){o.Geo=false;o.GeoV7=true;}if(!o.ModeSet){o.Tun=true;o.ModeSet=true;}selected=o.Items.ElementAtOrDefault(o.Last)??o.Items.FirstOrDefault();
 Title="A2Box";Width=446;Height=Math.Min(858,SystemParameters.WorkArea.Height*.96);ResizeMode=ResizeMode.CanMinimize;WindowStyle=WindowStyle.None;WindowStartupLocation=WindowStartupLocation.CenterScreen;FontFamily=new FontFamily(new Uri("pack://application:,,,/"),"./Fonts/#Vazirmatn");FontSize=15;FontWeight=FontWeights.Bold;Foreground=B(ink);Background=Brushes.Black;
 SourceInitialized+=(_,_)=>{int value=1;DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(this).Handle,20,ref value,4);};
 var main=new DockPanel{Background=B("#D9030405")};var surface=new Grid{Background=B("#090A0B")};var mist=new System.Windows.Shapes.Ellipse{Width=390,Height=238,Fill=B("#839DAB73"),Effect=new System.Windows.Media.Effects.BlurEffect{Radius=110},VerticalAlignment=VerticalAlignment.Top};surface.Children.Add(mist);surface.Children.Add(main);Content=surface;surface.SizeChanged+=(_,_)=>surface.Clip=new RectangleGeometry(new Rect(0,0,surface.ActualWidth,surface.ActualHeight),22,22);SourceInitialized+=(_,_)=>{int curve=2;DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(this).Handle,33,ref curve,4);};
 if(OperatingSystem.IsWindowsVersionAtLeast(10,0,22621)&&!rendering)SourceInitialized+=(_,_)=>{
 var h=new System.Windows.Interop.WindowInteropHelper(this).Handle;int backdrop=3;
 if(DwmSetWindowAttribute(h,38,ref backdrop,4)==0){var margin=new[]{-1,-1,-1,-1};if(DwmExtendFrameIntoClientArea(h,margin)==0){Background=Brushes.Transparent;surface.Background=Brushes.Transparent;main.Background=B("#CB040505");System.Windows.Interop.HwndSource.FromHwnd(h).CompositionTarget.BackgroundColor=Colors.Transparent;}}};
 System.Windows.Shell.WindowChrome.SetWindowChrome(this,new System.Windows.Shell.WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(0),GlassFrameThickness=new Thickness(0),UseAeroCaptionButtons=false,CornerRadius=new CornerRadius(18)});
 var caption=new Grid{Height=34,Background=Brushes.Transparent};caption.MouseLeftButtonDown+=(_,e)=>{if(e.Source==caption)DragMove();};Button Light(string color,string tip,Action fn){var b=Btn(new System.Windows.Shapes.Ellipse{Width=14,Height=14,Fill=Shine("#FF"+color.Substring(1),color),Effect=Glow(color,8,.35)},fn);b.ToolTip=tip;b.Padding=new Thickness(4);return b;}var lights=Row(Light("#FF534E","Close",Close),Light("#FFB72D","Minimize",()=>WindowState=WindowState.Minimized));lights.HorizontalAlignment=HorizontalAlignment.Left;lights.Margin=new Thickness(12,2,0,0);caption.Children.Add(lights);DockPanel.SetDock(caption,Dock.Top);main.Children.Add(caption);
 DockPanel.SetDock(foot,Dock.Bottom);main.Children.Add(foot);
 main.Children.Add(scroll=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(18,4,18,5)});
 if(!rendering){Menu();Log("A2Box 12 started");Application.Current.SessionEnding+=(_,_)=>quitting=true;}
 Closing+=(_,e)=>{if(!quitting){e.Cancel=true;Hide();tray?.ShowBalloonTip(2200,"A2Box",T("Running in tray"),System.Windows.Forms.ToolTipIcon.Info);return;}if(busy){batch?.Cancel();e.Cancel=true;return;}try{Stop();Save();}catch(Exception ex){e.Cancel=true;MessageBox.Show(ex.Message);}};
 var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
 timer.Tick+=(_,_)=>{try{if(!busy&&active!=null&&(x?.HasExited==true||t?.HasExited==true||native!=null&&!HasAdapter())){Stop();ShowPage();Log("Engine stopped unexpectedly");status.Text=o.Fa?"هسته متوقف شد. کانفیگ و شبکه را بررسی کنید.":"Engine stopped. Check profile and network.";}Sample();Stats();}catch(Exception e){status.Text=e.Message;}};timer.Start();
 SizeChanged+=(_,_)=>{if(page=="Home"&&wide!=(ActualWidth>=850))ShowPage();};ShowPage();}
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int size);
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmExtendFrameIntoClientArea(IntPtr window,int[] margins);
 static bool HasAdapter()=>NetworkInterface.GetAllNetworkInterfaces().Any(n=>n.Name=="A2BoxNative"&&n.OperationalStatus==OperationalStatus.Up);
 static string Bytes(long n)=>n<1024?n+" B":n<1048576?$"{n/1024d:F1} KB":$"{n/1048576d:F2} MB";
 void Stats(){if(page!="Home"||active==null||duration==null)return;duration.Text=(DateTime.UtcNow-since).ToString(@"hh\:mm\:ss");up.Text=Size(lastU);down.Text=Size(lastD);}
 TextBlock L(string s,int size=15,string color=ink)=>new(){Text=T(s),FontSize=size,Foreground=B(color),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(6,4,6,4),VerticalAlignment=VerticalAlignment.Center,FontWeight=FontWeights.Bold};
 TextBlock Glyph(string s,int size=18,string color=ink){var l=L(s,size,color);l.FontFamily=new FontFamily("Segoe MDL2 Assets");l.FontWeight=FontWeights.Normal;return l;}
 static Dictionary<int,ControlTemplate> templates=new();
 Button Btn(object label,Action a,bool on=false,string bg="Transparent",int radius=19){
 var b=new Button{Content=label is string caption?T(caption):label,Margin=new Thickness(2),Padding=new Thickness(8,7,8,7),Background=B(on?"#32"+blue.Substring(1):bg),Foreground=B(on?blue:ink),Cursor=System.Windows.Input.Cursors.Hand,FontWeight=FontWeights.Bold,Template=templates.TryGetValue(radius,out var template)?template:templates[radius]=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Grid><Border Background='{TemplateBinding Background}' CornerRadius='"+radius+@"'/><Border Name='hover' CornerRadius='"+radius+@"' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/></Border></Grid><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='hover' Property='Background' Value='#24FFFFFF'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='hover' Property='Background' Value='#38FFFFFF'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.5'/></Trigger></ControlTemplate.Triggers></ControlTemplate>")};
 Motion(b);b.Click+=(_,_)=>{try{a();}catch(Exception ex){status.Text=ex.Message;}};return b;}
 Button Small(string glyph,string hint,Action fn){var b=Btn(Glyph(glyph,20,blue),fn);b.ToolTip=T(hint);b.Padding=new Thickness(3);return b;}
 StackPanel Row(params UIElement[] es){var r=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};foreach(var e in es)r.Children.Add(e);return r;}
 StackPanel Col(params UIElement[] es){var r=new StackPanel();foreach(var e in es)r.Children.Add(e);return r;}
 DockPanel Pair(UIElement left,UIElement right){var r=new DockPanel{LastChildFill=true};DockPanel.SetDock(right,Dock.Right);r.Children.Add(right);r.Children.Add(left);return r;}
 FrameworkElement Toggle(string s,bool value,Action<bool> fn,bool locked=false){
 var track=new Border{CornerRadius=new CornerRadius(14),Width=40,Height=24,Background=B(value?blue:"#505055"),Child=new System.Windows.Shapes.Ellipse{Width=20,Height=20,Fill=Brushes.White,Margin=new Thickness(2),HorizontalAlignment=value?HorizontalAlignment.Right:HorizontalAlignment.Left}};
 var b=Btn(track,()=>{fn(!value);Save();ShowPage();});b.IsEnabled=active==null&&!locked;b.Padding=new Thickness(3);b.ToolTip=s;return b;}
 TextBox Field(string text,int h=56)=>new(){Template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='TextBox'><Border Name='edge' CornerRadius='15' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' Padding='7'><ScrollViewer Name='PART_ContentHost'/></Border><ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='edge' Property='BorderBrush' Value='#91EEFF'/></Trigger></ControlTemplate.Triggers></ControlTemplate>"),Text=text,Height=h,Padding=new Thickness(9),Margin=new Thickness(5),TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,BorderThickness=new Thickness(1),BorderBrush=B("#70C9DCFF"),Background=B("#D3060709"),Foreground=B(blue),CaretBrush=Brushes.White};
 void Go(string n){scroll?.ScrollToHome();sub=false;group="";Reveal();page=n;editing=null;importing=null;status.Text="";ShowPage();}
 void Line(StackPanel c,UIElement e){if(c.Children.Count>0)c.Children.Add(new Border{Height=1,Background=B("#30C4DEFF"),Margin=new Thickness(8,0,8,0)});c.Children.Add(new Border{Child=e,MinHeight=44,Padding=new Thickness(3,1,3,1)});}
 Button Link(string glyph,string text,Action action){var b=Btn(Pair(Row(Glyph(glyph),NameLabel(T(text))),Glyph("\uE76C",14,muted)),action);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=new Thickness(0);return b;}
 void ShowPage(){Topmost=o.Pin;calm=o.Calm;if(scroll!=null)scroll.VerticalScrollBarVisibility=page=="Home"?ScrollBarVisibility.Hidden:ScrollBarVisibility.Auto;blue=colors[Math.Clamp(o.Hue,0,3)];
 body.MaxWidth=page=="Home"?1160:700;body.FlowDirection=foot.FlowDirection=o.Fa?FlowDirection.RightToLeft:FlowDirection.LeftToRight;body.Children.Clear();Footer();Menu();var ui=body.Children;
 var c=new StackPanel();
 if(page=="Home"){Dashboard();return;}
 if(page=="Speed"){Speed10();return;}if(page=="Usage"){UsagePage();return;}if(page=="Settings"){var hues=Row();foreach(var hex in colors){var b=Btn(new System.Windows.Shapes.Ellipse{Width=26,Height=26,Fill=B(hex)},()=>{o.Hue=Array.IndexOf(colors,hex);Save();ShowPage();},hex==blue);hues.Children.Add(b);}ui.Add(Card(Pair(Row(Symbol(4),Brand(29)),hues)));
var author=Btn(Row(Symbol(12,ink),L("Alireza",18),Glyph("\uE8A7",14,blue)),()=>Process.Start(new ProcessStartInfo("https://github.com/a47555291-collab"){UseShellExecute=true}),true);
author.ToolTip="GitHub · Alireza";ui.Add(Pair(L(o.Fa?"سازنده":"Developer"),author));
var prefs=Col();Line(prefs,Pair(L(o.Fa?"پنهان کردن IP":"Mask IP"),Toggle("IP",o.HideIP,v=>o.HideIP=v)));Line(prefs,Pair(L(o.Fa?"کاهش حرکت":"Reduce motion"),Toggle("Motion",o.Calm,v=>o.Calm=v)));Line(prefs,Pair(L(o.Fa?"همیشه بالا":"Always on top"),Toggle("Pin",o.Pin,v=>o.Pin=v)));ui.Add(Card(prefs));
 ui.Add(Pair(L("Settings",27),Btn(o.Fa?"English":"فارسی",()=>{o.Fa=!o.Fa;Save();ShowPage();},true)));ui.Add(L(o.Fa?"مقصد تست تأخیر • بهترین زمان دو درخواست":"Latency destination • Best of two",14,muted));var urls=new WrapPanel();foreach(var target in new[]{"Auto","Google","Gstatic","Cloudflare","Microsoft"})urls.Children.Add(Btn(target,()=>{o.CheckHost=target;times.Clear();latency.Clear();Save();ShowPage();},o.CheckHost==target));ui.Add(Card(Col(urls,L(o.Fa?"در صورت خطا مقصدهای دیگر HTTP و HTTPS هم بررسی می‌شوند.":"Attempts HTTP and HTTPS alternatives if needed.",13,muted))));
 Line(c,Pair(L("Smart Connect"),Toggle("Smart Connect",o.Smart,v=>o.Smart=v)));Line(c,Pair(Row(Glyph("\uEA18"),L("Xray TUN")),Toggle("Xray TUN",o.Tun,v=>o.Tun=v)));
 Line(c,Link("\uE8AB","Route Settings",()=>Go("Routing")));
 Line(c,Link("\uE83D","Native tunnels",()=>Go("WG / AWG")));
 Line(c,Link("\uE9D5","Logs",()=>Go("Logs")));
 Line(c,Pair(L("IP lookup · ipwho.is / ipapi.co"),Toggle("IP",o.Geo,v=>{if(!v){o.Geo=false;origin=exitPoint=null;generation++;}else RefreshMap();})));
 Line(c,Link("\uE7E8","Exit completely",ExitApp));
 ui.Add(Card(c));var engines=new StackPanel();
 foreach(var (name,file) in new[]{("Xray  26.11.9","xray.exe"),("sing-box  1.14.10","sing-box.exe"),("WireGuard","WireGuard.msi"),("AmneziaWG","AmneziaWG.msi")}){
 var installed=File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),name,name+".exe"));
 Line(engines,Pair(L(name),L(!File.Exists(Path.Combine(core,file))?"Missing":file.EndsWith("exe")?"Bundled":installed?"Installed":"Installer included",13,blue)));}
 ui.Add(Card(engines));return;}
 if(page=="Routing"){Routing();return;}if(page=="Logs"){LogPage();return;} Profiles();}
 static string Short(string s,int n){var v=new System.Globalization.StringInfo(s);return v.LengthInTextElements<=n?s:v.SubstringByTextElements(0,n)+"…";}

 void Profiles(){
 var ui=body.Children;bool normal=page=="Configs";var k=normal?"Xray":kind;
 void Import(string s){if(normal&&editing==null&&s.Trim().StartsWith("https://",StringComparison.OrdinalIgnoreCase)){Sync(s);return;}
 var list=(normal?s.Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries):new[]{s}).Select(v=>Engine.Read(v,k)).ToList();
 if(list.Count==0)throw new Exception("Enter a profile.");
 if(editing!=null){if(active==editing)throw new Exception("Disconnect first.");o.Items.Remove(editing);}
 foreach(var a in list){if(!o.Items.Contains(a))o.Items.Add(a);selected=a;}Save();editing=null;importing=null;ShowPage();status.Text=(o.Fa?"انتخاب شد  ":"Selected ")+Short(selected.Name,24);}
 void Pick(bool image){var dlg=new OpenFileDialog{Filter=image?"QR image|*.png;*.jpg;*.jpeg;*.bmp":"Profiles|*.conf;*.txt;*.awg;*.wg|All files|*.*"};if(dlg.ShowDialog()==true)Import(image?qr(dlg.FileName):File.ReadAllText(dlg.FileName));}
 var plus=Plus(normal,Import,Pick);ui.Add(Pair(L(normal?"Configs":"Tunnels",26),plus));
 var tabs=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};foreach(var item in new[]{"Xray","WireGuard","AmneziaWG"})tabs.Children.Add(Btn(item,()=>{if(item!="Xray")kind=item;Go(item=="Xray"?"Configs":"WG / AWG");},item==k));ui.Add(Card(tabs,panel,24,4));
 var list=o.Items.Where(v=>v.Kind==k&&(!normal||group==""||v.Source==group)).ToList();
 if(importing!=null){
 var input=Field(importing,sub?76:126);input.TextChanged+=(_,_)=>importing=input.Text;
 var content=new StackPanel();
 if(normal&&editing==null)content.Children.Add(Row(Btn("Server links",()=>{sub=false;importing="";ShowPage();},!sub),Btn("Subscription",()=>{sub=true;importing="";ShowPage();},sub)));
 content.Children.Add(L(editing!=null?"Edit profile":sub?"Subscription URL":normal?"Add configuration":"Add "+k,20));
 content.Children.Add(L(sub?"HTTPS • Plain text or Base64 server lists":normal?"VLESS, VMess, Trojan, Shadowsocks or HTTPS subscription":"Paste your [Interface] and [Peer] configuration",13,muted));
 content.Children.Add(input);
 content.Children.Add(Row(Btn("Paste",()=>input.Text=Clipboard.GetText()),Btn("File",()=>Pick(false)),Btn("QR image",()=>Pick(true))));
 content.Children.Add(Btn(sub?"Add subscription":"Save profile",()=>{if(sub)Sync(input.Text);else Import(input.Text);},true));
 content.Children.Add(Btn("Cancel",()=>Go(page)));ui.Add(Card(content));return;}
 if(normal&&o.Feeds.Count>0){
 var groups=new WrapPanel();groups.Children.Add(Btn("All",()=>{group="";ShowPage();},group==""));
 foreach(var feed in o.Feeds){var b=Btn(Short(feed.Title,18),()=>{group=feed.Id;ShowPage();},group==feed.Id,panel);groups.Children.Add(b);}
 ui.Add(groups);
 foreach(var feed in o.Feeds.Where(f=>group==""||f.Id==group))ui.Add(Subscription(feed));}
 if(list.Count==0){var empty=Col(Brand(80),L(normal?"Your servers":"Your "+k+" tunnels",23),L(normal?"Add a server link or a subscription.":"Import a configuration file or QR image.",14,muted),Btn(normal?"+   Add server or subscription":"+   Add "+k,()=>plus.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)),true));empty.Margin=new Thickness(8,58,8,58);foreach(FrameworkElement el in empty.Children)el.HorizontalAlignment=HorizontalAlignment.Center;ui.Add(Card(empty));return;}
 ui.Add(Pair(Btn(Symbol(sorted?6:1),()=>{sorted=!sorted;ShowPage();}),Btn(Row(Symbol(6),Symbol(1)),()=>TestList(list),true)));
 ui.Add(L(T("Servers")+"  ("+list.Count+")",14,muted));
 if(sorted)list=list.OrderBy(a=>latency.GetValueOrDefault(a,long.MaxValue)).ToList();
 foreach(var a in list){
 var sel=selected==a;var type=normal?a.Raw.Split(':')[0].ToUpperInvariant():kind=="WireGuard"?"WG":"AWG";
 var badge=L(type,11,sel?"#10272A":ink);badge.LayoutTransform=new RotateTransform(-90);
 var actions=Row(Share(a.Raw),Small("\uE70F","Edit",()=>{sub=false;editing=a;importing=a.Raw;scroll?.ScrollToHome();ShowPage();}),Small("\uE8C8","Copy config including keys",()=>{Clipboard.SetText(a.Raw);status.Text="Copied including credentials.";}),Small("\uE74D","Remove",()=>{if(active==a)throw new Exception("Disconnect first.");if(MessageBox.Show("Remove profile?","A2Box",MessageBoxButton.YesNo)==MessageBoxResult.Yes){o.Items.Remove(a);if(selected==a)selected=o.Items.ElementAtOrDefault(o.Last)??o.Items.FirstOrDefault();Save();ShowPage();}}));
 var info=Btn(Col(NameLabel(Short(a.Name,20)),L(Short(a.Host,22),12,muted)),()=>{selected=a;Save();Go("Home");},false);info.Padding=new Thickness(0);info.HorizontalContentAlignment=HorizontalAlignment.Left;
 var r=new DockPanel();r.Children.Add(Card(badge,sel?blue:"#333336",7,1));var ping=Btn(Row(Symbol(6),L(times.GetValueOrDefault(a,""),12)),()=>PingOne(a),true);ping.FontSize=12;ping.Padding=new Thickness(6,2,6,2);
 r.Children.Add(Pair(info,Col(actions,ping)));ui.Add(Card(r,sel?"#38"+blue.Substring(1):panel,26,8));}
 }
 Process Start(string exe,params string[] args){
 var info=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=core};
 foreach(var a in args)info.ArgumentList.Add(a);
 return Process.Start(info);}
 string conf=Path.Combine(home,"A2BoxNative.conf");
 async void Connect(){if(measuring)return;speed="";samples11.Clear();jitter11=0;dl10=ul10=0;ms10=0;
 if(busy)return;results=Array.Empty<string>();busy=true;ContentPanel(false);
 try{
 if(active!=null){Stop();status.Text=T("Stopped.");return;}
 if(o.Smart && (selected==null||selected.Kind=="Xray")){status.Text="Testing HTTPS via Xray…";var candidates=o.Items.Where(v=>v.Kind=="Xray").ToList();await All(candidates);selected=candidates.Where(latency.ContainsKey).OrderBy(v=>latency[v]).FirstOrDefault()??throw new Exception(o.Fa?"هیچ سروری پاسخ معتبر نداد":"No reachable Xray server.");}if(selected==null){Go("Configs");status.Text=T("Choose a profile first.");return;}var a=selected;
 if((a.Kind!="Xray"||o.Tun)&&!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)){Save();Process.Start(new ProcessStartInfo(Path.Combine(root,"A2Box.exe"),"--resume"){UseShellExecute=true,Verb="runas"});busy=false;quitting=true;Close();return;}
 status.Text=T("Starting…");Log("Starting "+a.Kind);generation++;origin=exitPoint=null;await Lookup(false);
 if(a.Kind=="Xray"){
 port=o.Tun?FreePort():10808;
 if(!o.Tun){using var check=new TcpListener(System.Net.IPAddress.Loopback,port);check.Start();check.Stop();}
 int http=o.Tun?0:FreePort();var config=WithMetrics(Json(Engine.X(a,o,port,http)));
 if(o.Tun&&!System.Net.IPAddress.TryParse(a.Host,out _)){
 var ip=(await System.Net.Dns.GetHostAddressesAsync(a.Host)).OrderBy(v=>v.AddressFamily==AddressFamily.InterNetwork?0:1).First();
 config=config.Replace("\"address\":"+Json(a.Host),"\"address\":"+Json(ip.ToString()));}
 x=await RunCore(config,port,System.Threading.CancellationToken.None);
 status.Text=T("Checking Xray…");
 active=a;await Probe(a,System.Threading.CancellationToken.None);active=null;
 if(!latency.ContainsKey(a)&&MessageBox.Show(o.Fa?"تست مسیر ناموفق بود. ممکن است اینترنت قطع شود. ادامه می‌دهید؟":"The route check failed ("+times.GetValueOrDefault(a,"unavailable")+"). This server may interrupt internet access. Continue anyway?","A2Box",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes){Stop();status.Text="Tunnel cancelled • "+times.GetValueOrDefault(a,"Check failed");return;}
 if(!o.Tun){using var checkHttp=new TcpClient();await checkHttp.ConnectAsync("127.0.0.1",http).WaitAsync(TimeSpan.FromSeconds(2));ProxyOn(http);}if(o.Tun){var g=Path.Combine(home,"tun.json");File.WriteAllText(g,Json(Engine.T(o,port)));t=Start(Path.Combine(core,"sing-box.exe"),"run","-c",g);await Task.Delay(1800);if(t.HasExited||x.HasExited)throw new Exception(o.Fa?"تونل شروع نشد. تنظیمات مسیریابی را بررسی کنید.":"Tunnel startup failed.");}}
 else{
 var exe=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),a.Kind,a.Kind+".exe");
 if(!File.Exists(exe)){Process.Start(new ProcessStartInfo(Path.Combine(core,a.Kind+".msi")){UseShellExecute=true});throw new Exception("Finish the official installation, then connect again.");}
 if(HasAdapter()||File.Exists(conf))throw new Exception("Previous tunnel found. Remove A2BoxNative in the native client before retrying. Check "+home);
 File.WriteAllText(conf,a.Raw+"\n",new UTF8Encoding(false));
 var job=Start(exe,"/installtunnelservice",conf);await job.WaitForExitAsync();
 if(job.ExitCode!=0){File.Delete(conf);throw new Exception("Native client rejected this profile.");}
 native=exe;
 for(int i=0;i<30&&!HasAdapter();i++)await Task.Delay(300);
 if(!HasAdapter())throw new Exception("Adapter failed to start.");}
 since=DateTime.UtcNow;StartUsage(a);active=a;Log("Started "+a.Kind);await Lookup(true);status.Text=o.Fa?(native!=null?"رابط فعال است، تبادل کلید تأیید نشده":latency.ContainsKey(a)?"مسیر ایکس‌ری تأیید شد  ·  "+times[a]:"هسته فعال است اما آزمایش ناموفق بود"):native!=null?"Adapter up • Handshake not verified":latency.ContainsKey(a)?$"Proxy verified  ·  {times[a]}"+(t==null?"  ·  System proxy":""):"Xray running • "+times.GetValueOrDefault(a,"Check failed")+" • Check profile or retry.";
 }catch(Exception e){Log("Start failed: "+e.GetType().Name);try{Stop();status.Text=e.Message;}catch(Exception ex){status.Text=ex.Message;}}
 finally{busy=false;ContentPanel(true);ShowPage();}}
 void ContentPanel(bool enabled){body.IsEnabled=foot.IsEnabled=enabled;body.Opacity=enabled?1:.66;}
 void Stop(){samples11.Clear();jitter11=0;dl10=ul10=0;ms10=0;foreach(var queue in samples9)queue.Clear();speed="";generation++;exitPoint=null;if(File.Exists(backup)){Restore();Log("Windows proxy restored");}if(active!=null){Log("Disconnected");Save();}ident=null;
 if(native!=null){var job=Start(native,"/uninstalltunnelservice","A2BoxNative");if(!job.WaitForExit(15000)||job.ExitCode!=0)throw new Exception("Check A2BoxNative in native client. Service removal failed.");
 native=null;File.Delete(conf);}
 foreach(var proc in new[]{t,x})if(proc!=null&&!proc.HasExited){proc.Kill();proc.WaitForExit(3000);}
 t=x=null;active=null;
 foreach(var f in new[]{"x.json","tun.json"})File.Delete(Path.Combine(home,f));}
}



























