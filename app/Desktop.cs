using System.Windows;
using System.Windows.Controls;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Security.Cryptography;
using Forms=System.Windows.Forms;
partial class Box{
 record Backup(string Endpoint,string Server,int? Enabled,string Override,string Pac);
 const string netKey=@"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
 static string backup=>Path.Combine(home,"proxy.restore");
 [DllImport("wininet.dll")]static extern bool InternetSetOption(IntPtr h,int option,IntPtr buf,int size);
 static void UpdateInternet(){InternetSetOption(IntPtr.Zero,39,IntPtr.Zero,0);InternetSetOption(IntPtr.Zero,37,IntPtr.Zero,0);}
 static void Restore(){
 if(!File.Exists(backup))return;
 var b=JsonSerializer.Deserialize<Backup>(ProtectedData.Unprotect(File.ReadAllBytes(backup),null,DataProtectionScope.CurrentUser));
 using var k=Registry.CurrentUser.OpenSubKey(netKey,true);
 if((string)k.GetValue("ProxyServer")==b.Endpoint){
 void Set(string key,object value){if(value==null)k.DeleteValue(key,false);else k.SetValue(key,value);}
 if((string)k.GetValue("ProxyOverride")=="<local>;localhost;127.*;[::1]")Set("ProxyOverride",b.Override);
 if(k.GetValue("AutoConfigURL")==null)Set("AutoConfigURL",b.Pac);
 if((int?)k.GetValue("ProxyEnable")==1)Set("ProxyEnable",b.Enabled);
 Set("ProxyServer",b.Server);UpdateInternet();}
 File.Delete(backup);}
 static void Watch(int pid){
 try{using var p=Process.GetProcessById(pid);p.WaitForExit();}catch(ArgumentException){}
 try{using var mutex=new System.Threading.Mutex(false,"Local\\A2BoxDesktop");try{if(!mutex.WaitOne(3000))return;}catch(System.Threading.AbandonedMutexException){}Restore();}catch{}}
 Process watcher;
 void ProxyOn(int http){if(File.Exists(backup))Restore();
 using var k=Registry.CurrentUser.OpenSubKey(netKey,true);
 var b=new Backup("127.0.0.1:"+http,(string)k.GetValue("ProxyServer"),(int?)k.GetValue("ProxyEnable"),(string)k.GetValue("ProxyOverride"),(string)k.GetValue("AutoConfigURL"));
 File.WriteAllBytes(backup,ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(b),null,DataProtectionScope.CurrentUser));
 if(watcher==null||watcher.HasExited)watcher=Process.Start(new ProcessStartInfo(Path.Combine(root,"A2Box.exe"),"--watch "+Environment.ProcessId){UseShellExecute=false,CreateNoWindow=true});
 k.SetValue("ProxyServer",b.Endpoint);k.SetValue("ProxyEnable",1);k.SetValue("ProxyOverride","<local>;localhost;127.*;[::1]");k.DeleteValue("AutoConfigURL",false);UpdateInternet();
 Log("Windows proxy enabled • "+b.Endpoint);}
 Forms.NotifyIcon tray;bool quitting;
 void OpenApp(){Show();WindowState=WindowState.Normal;Activate();}
 void ExitApp(){if(busy){batch?.Cancel();OpenApp();status.Text=T("Wait for the current operation to finish.");return;}quitting=true;Close();}
 string menuState="";void Menu(){
 if(rendering)return;var token=$"{o.Fa}/{active!=null}";if(menuState==token)return;menuState=token;
 if(tray==null){
 tray=new Forms.NotifyIcon{Icon=System.Drawing.Icon.ExtractAssociatedIcon(Path.Combine(root,"A2Box.exe")),Text="A2Box",Visible=true};
 tray.DoubleClick+=(_,_)=>Dispatcher.Invoke(OpenApp);Closed+=(_,_)=>{tray.Visible=false;tray.Dispose();};}
 var m=new Forms.ContextMenuStrip();
 m.Items.Add(T("Open"),null,(_,_)=>Dispatcher.Invoke(OpenApp));
 m.Items.Add(T(active==null?"Connect":"Disconnect"),null,(_,_)=>Dispatcher.BeginInvoke(new Action(()=>{OpenApp();Connect();})));
 m.Items.Add(T("Exit completely"),null,(_,_)=>Dispatcher.BeginInvoke(new Action(ExitApp)));
 var old=tray.ContextMenuStrip;tray.ContextMenuStrip=m;old?.Dispose();}
 readonly List<string> logs=new();
 void Log(string msg){logs.Insert(0,DateTime.Now.ToString("HH:mm:ss")+"   "+msg);if(logs.Count>250)logs.RemoveAt(250);}
 void LogPage(){
 var ui=body.Children;ui.Add(Pair(Row(Small("\uE76B","Settings",()=>Go("Settings")),L("Logs",24)),Row(Small("\uE8C8","Copy",()=>Clipboard.SetText(string.Join("\n",logs))),Small("\uE74D","Clear",()=>{logs.Clear();ShowPage();}))));
 ui.Add(L("Local session only",13,muted));var c=new StackPanel{FlowDirection=FlowDirection.LeftToRight};
 foreach(var entry in logs)c.Children.Add(L(entry,13));if(logs.Count==0)c.Children.Add(L("No events"));ui.Add(Card(c));}
}


