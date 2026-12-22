using System;using System.IO;using System.Reflection;using System.Drawing;using System.Diagnostics;using System.IO.Compression;using System.Windows.Forms;using Microsoft.Win32;using System.Threading.Tasks;
class Setup:Form{
 static string target=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","A2Box");
 const string key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\A2BoxDesktop";
 static string shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"A2Box.lnk");
 static string desktop=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"A2Box.lnk");
 static string exe=Path.Combine(target,"A2Box.exe");
 static void Link(string path){dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));dynamic s=shell.CreateShortcut(path);s.TargetPath=exe;s.WorkingDirectory=target;s.IconLocation=exe+",0";s.Save();}
 static Stream Data(string n){return Assembly.GetExecutingAssembly().GetManifestResourceStream(n);}
 static bool Running(){foreach(var p in Process.GetProcessesByName("A2Box")){try{if(p.MainModule==null||String.Equals(p.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase))return true;}catch{return true;}}return false;}
 Label detail;Button go;CheckBox desk;ProgressBar progress;bool busy,done;
 static Color mint=Color.FromArgb(193,255,58);
 Label Txt(string s,int y,int size,Color color){var l=new Label{Text=s,Font=new Font("Segoe UI",size,FontStyle.Bold),ForeColor=color,TextAlign=ContentAlignment.MiddleCenter};l.SetBounds(18,y,450,50);Controls.Add(l);return l;}
 Setup(){Text="A2Box   /   Setup";ClientSize=new Size(486,488);BackColor=Color.FromArgb(8,10,11);ForeColor=Color.White;StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 var logo=new PictureBox{Image=Image.FromStream(Data("mark")),SizeMode=PictureBoxSizeMode.Zoom};logo.SetBounds(185,30,116,116);Controls.Add(logo);
 Txt("A2Box",148,27,Color.White);Txt("WINDOWS    /    12",193,10,mint);
 detail=Txt("Install for this account · Start menu included",241,10,Color.Silver);
 desk=new CheckBox{Text="Create a desktop shortcut",Checked=true,Font=new Font("Segoe UI",10)};desk.SetBounds(138,300,245,30);Controls.Add(desk);
 progress=new ProgressBar();progress.SetBounds(49,351,388,6);Controls.Add(progress);
 go=new Button{Text="Install A2Box",BackColor=mint,ForeColor=BackColor,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",12,FontStyle.Bold)};go.SetBounds(49,383,388,56);go.FlatAppearance.BorderSize=0;var shape=new System.Drawing.Drawing2D.GraphicsPath();shape.AddArc(0,0,56,56,90,180);shape.AddArc(332,0,56,56,270,180);shape.CloseFigure();go.Region=new Region(shape);go.FlatAppearance.MouseOverBackColor=Color.FromArgb(218,255,119);Controls.Add(go);
 if(File.Exists(exe)){go.Text="Update A2Box";detail.Text="Existing installation found • Keep profiles and history";desk.Checked=File.Exists(desktop);}FormClosing+=(s,e)=>e.Cancel=busy;go.Click+=Install;}
 static void Extract(string dest,Action<int> report){
 using(var z=new ZipArchive(Data("payload"),ZipArchiveMode.Read)){int i=0;foreach(var e in z.Entries){var file=Path.GetFullPath(Path.Combine(dest,e.FullName));if(!file.StartsWith(dest+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException();Directory.CreateDirectory(Path.GetDirectoryName(file));if(e.Name!="")e.ExtractToFile(file,true);report(++i*100/z.Entries.Count);}}}
 static void Deploy(Action<int> progress){
 var stage=target+".stage-"+Guid.NewGuid().ToString("N");Extract(stage,progress);
 if(!File.Exists(Path.Combine(stage,"A2Box.exe"))||Running())throw new IOException("Close A2Box from the tray and retry.");
 if(!Directory.Exists(target)){Directory.Move(stage,target);return;}
 var old=target+".previous-"+DateTime.UtcNow.Ticks;
 Directory.Move(target,old);
 try{Directory.Move(stage,target);}catch{Directory.Move(old,target);throw;}}
 async void Install(object sender,EventArgs e){
 if(done){Process.Start(exe);Close();return;}if(Running()){detail.Text="Exit A2Box from the tray. Update will resume automatically.";go.Enabled=false;var timer=new System.Windows.Forms.Timer{Interval=2000};timer.Tick+=(a,b)=>{if(!Running()){timer.Stop();timer.Dispose();go.Enabled=true;Install(sender,e);}};timer.Start();return;}
 busy=true;go.Enabled=false;desk.Enabled=false;detail.Text="Installing the app and network engines…";
 try{await Task.Run(()=>Deploy(i=>BeginInvoke(new Action(()=>progress.Value=i))));Link(shortcut);if(desk.Checked)Link(desktop);
 using(var k=Registry.CurrentUser.CreateSubKey(key)){k.SetValue("DisplayName","A2Box");k.SetValue("DisplayVersion","12.0");k.SetValue("DisplayIcon",exe);k.SetValue("UninstallString","\""+Path.Combine(target,"Uninstall.exe")+"\"");}
 done=true;go.Text="Open A2Box";detail.Text="Ready. Right-click A2Box in Start to pin it to the taskbar.";}catch(Exception ex){detail.Text=ex.Message;}finally{busy=false;go.Enabled=true;}}
 [STAThread]static void Main(string[] args){Application.EnableVisualStyles();
#if REMOVE
 if(Running()){MessageBox.Show("Exit A2Box completely first.");return;}
 if(MessageBox.Show("Uninstall A2Box? Saved profiles and statistics will be kept.","A2Box",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 try{foreach(var rel in File.ReadAllLines(Path.Combine(target,"files.txt"))){var p=Path.GetFullPath(Path.Combine(target,rel));if(p.StartsWith(target+"\\",StringComparison.OrdinalIgnoreCase)&&p!=Application.ExecutablePath)File.Delete(p);}
 File.Delete(shortcut);File.Delete(desktop);Registry.CurrentUser.DeleteSubKey(key,false);MessageBox.Show("A2Box removed. Profile data and the uninstaller remain.");}catch(Exception e){MessageBox.Show(e.Message);}
#else
 if(args.Length==1&&args[0]=="--update-existing"){
 if(Running()){while(Running())System.Threading.Thread.Sleep(3000);System.Threading.Thread.Sleep(2000);}
 if(!File.Exists(exe)||Running()){Environment.ExitCode=4;return;}
 try{Deploy(i=>{});using(var k=Registry.CurrentUser.OpenSubKey(key,true)){if(k!=null)k.SetValue("DisplayVersion","12.0");}}catch{Environment.ExitCode=5;}return;}
 if(args.Length==1&&args[0]=="--verify"){using(var z=new ZipArchive(Data("payload"),ZipArchiveMode.Read)){foreach(var e in z.Entries)using(var s=e.Open())s.CopyTo(Stream.Null);}return;}
 Application.Run(new Setup());
#endif
 }}






