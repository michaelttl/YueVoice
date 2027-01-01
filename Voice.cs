using System;
using System.Windows.Forms;
using System.Text;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
[assembly: System.Reflection.AssemblyVersion("1.5.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.5.0")]
[assembly: System.Reflection.AssemblyProduct("粵聲 YueVoice")]
class Voice : Form {
 const string ProjectUrl="https://github.com/michaelttl/YueVoice";
 const string ReleaseDate="2027-01-01";
 static LinkLabel WebLink(string label,string url){
  var link=new LinkLabel{Text=label,AutoSize=true,Margin=new Padding(0,6,0,6),LinkColor=Color.FromArgb(34,72,180)};
  link.LinkClicked+=(s,e)=>{
   try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
   catch{MessageBox.Show("未能開啟瀏覽器，請手動前往 "+url,"粵聲");}
  };
  return link;
 }
 void About(){
  string version="v"+typeof(Voice).Assembly.GetName().Version.ToString(3);
  using(var dialog=new Form{Text="關於粵聲",Icon=normalIcon,Font=new Font("Microsoft JhengHei UI",10),
   AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,StartPosition=FormStartPosition.CenterScreen,
   FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
   var body=new FlowLayoutPanel{AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,
    Padding=new Padding(24),BackColor=Color.White,Dock=DockStyle.Fill};
   body.Controls.Add(new Label{AutoSize=true,Text="粵聲  YueVoice",Font=new Font("Microsoft JhengHei UI",17,FontStyle.Bold),
    ForeColor=Color.FromArgb(36,58,154),Margin=new Padding(0,0,0,5)});
   body.Controls.Add(new Label{AutoSize=true,Text=version+"（"+ReleaseDate+"）",Margin=new Padding(0,0,0,16)});
   body.Controls.Add(new Label{AutoSize=true,Text="錄音、轉錄同 AI 整理都喺本機執行。",Margin=new Padding(0,0,0,10)});
   body.Controls.Add(WebLink("GitHub  ·  michaelttl / YueVoice",ProjectUrl));
   body.Controls.Add(WebLink("下載最新版本",ProjectUrl+"/releases/latest"));
   var close=new Button{Text="關閉",AutoSize=true,Anchor=AnchorStyles.Right,DialogResult=DialogResult.OK,Margin=new Padding(0,16,0,0)};
   body.Controls.Add(close);dialog.Controls.Add(body);dialog.AcceptButton=close;dialog.CancelButton=close;
   dialog.ShowDialog();
  }
 }
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint flags,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint id,ref FocusInfo f);
 [StructLayout(LayoutKind.Sequential)] struct FocusInfo {public int size,flags;public IntPtr active,focus,capture,menu,move,caret;public Rectangle rect;}
 [StructLayout(LayoutKind.Explicit,Size=40)] struct Input {
  [FieldOffset(0)]public uint type;
  [FieldOffset(10)]public ushort scan;
  [FieldOffset(12)]public uint flags;
 }
 [DllImport("user32.dll")] static extern uint SendInput(uint n,Input[] inputs,int size);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 static IntPtr Target(){
  FocusInfo f=new FocusInfo();f.size=Marshal.SizeOf(f);
  return GetGUIThreadInfo(0,ref f)?f.focus:IntPtr.Zero;
 }
 IntPtr win,field;
 bool TypeText(string s){
  if(win==IntPtr.Zero||field==IntPtr.Zero||win!=GetForegroundWindow()||field!=Target())return false;
  foreach(int k in new[]{16,17,18,91,92})if(GetAsyncKeyState(k)<0)return false;
  s=s.Replace("\r"," ").Replace("\n"," ").Replace("\t"," ");
  Input[] a=new Input[s.Length*2];
  for(int i=0;i<s.Length;i++){
   a[i*2]=new Input{type=1,scan=s[i],flags=4};
   a[i*2+1]=new Input{type=1,scan=s[i],flags=6};
  }
  return win==GetForegroundWindow()&&field==Target()&&SendInput((uint)a.Length,a,40)==a.Length;
 }
 readonly Icon normalIcon=new Icon(typeof(Voice).Assembly.GetManifestResourceStream("YueVoice.ico"),32,32);
 readonly Icon recordingIcon=new Icon(typeof(Voice).Assembly.GetManifestResourceStream("Recording.ico"),32,32);
 NotifyIcon tray=new NotifyIcon();
 Process worker;
 string phase="loading",last="",device="";
 bool closing,esc,active;
 int minutes=5;
 readonly Stopwatch idleTime=new Stopwatch();
 string lastLoad="";
 readonly string setting=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"sleep-minutes.txt");
 static readonly int[] choices={-1,1,5,15,0};
 static bool Due(int delay,TimeSpan elapsed,bool inUse,bool loaded){
  return loaded&&!inUse&&delay>=0&&elapsed>=TimeSpan.FromMinutes(delay);
 }
 void Release(){
  if(phase!="idle"||!active)return;
  active=false;device="休眠";Command("sleep");
  tray.Text="粵聲  ·  休眠中  ·  F8 開始錄音";
 }
 void PowerMenu(ContextMenuStrip menu){
  try{
   int n=int.Parse(File.ReadAllText(setting));
   if(Array.IndexOf(choices,n)>=0)minutes=n;
  }catch{}
  var power=new ToolStripMenuItem("智能休眠");
  var info=new ToolStripMenuItem(){Enabled=false};
  power.DropDownItems.Add(info);
  power.DropDownItems.Add(new ToolStripSeparator());
  foreach(int value in choices){
   int n=value;
   var option=new ToolStripMenuItem(n<0?"保持載入":n==0?"每次完成後立即釋放":"閒置 "+n+" 分鐘");
   option.Click+=(s,e)=>{
    try{File.WriteAllText(setting,n.ToString());}
    catch(Exception ex){MessageBox.Show(ex.Message,"無法儲存設定");return;}
    minutes=n;
    if(minutes<0&&phase=="idle"&&!active){active=true;device="載入中";Command("warm");}
    if(Due(minutes,idleTime.Elapsed,phase!="idle",active))Release();
   };
   power.DropDownOpening+=(s,e)=>option.Checked=n==minutes;
   power.DropDownItems.Add(option);
  }
  power.DropDownItems.Add(new ToolStripSeparator());
  var release=new ToolStripMenuItem("立即釋放模型");
  release.Click+=(s,e)=>Release();
  power.DropDownOpening+=(s,e)=>{
   info.Text="模型："+device+lastLoad;
   release.Enabled=phase=="idle"&&active;
  };
  power.DropDownItems.Add(release);
  menu.Items.Add(power);
 }
 DateTime started;
 System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=250};
 DateTime until=DateTime.MaxValue;
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000080;return p;}}
 Label label=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter};
 void Status(string msg,int seconds=0){
  label.Text=msg;tray.Text="粵聲  ·  "+msg;
  until=seconds>0?DateTime.Now.AddSeconds(seconds):DateTime.MaxValue;
  if(!Visible)Show();
 }
 string mode="raw",pendingMode="",original="";
 readonly string modePath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"output-mode.txt");
 readonly string aiPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ai");
 bool EditorReady(){
  return File.Exists(Path.Combine(aiPath,"ready-v1"))&&File.Exists(Path.Combine(aiPath,"model.gguf"))&&File.Exists(Path.Combine(aiPath,"b13893","llama-cli.exe"));
 }
 void SelectMode(string value){
  try{File.WriteAllText(modePath,value);mode=value;}
  catch(Exception ex){MessageBox.Show(ex.Message,"無法儲存輸出模式");}
 }
 void Modes(ContextMenuStrip menu){
  string[] keys={"raw","yue","formal"};
  string[] labels={"原汁原味","智能整理廣東話（口窒模式）","正式書面語"};
  try{
   string saved=File.ReadAllText(modePath).Trim();
   if(Array.IndexOf(keys,saved)>=0&&EditorReady())mode=saved;
  }catch{}
  var group=new ToolStripMenuItem("輸出模式");
  menu.Opening+=(s,e)=>{group.Enabled=phase=="idle";group.Text="輸出模式  ·  "+labels[Array.IndexOf(keys,mode)];};
  for(int i=0;i<keys.Length;i++){
   string key=keys[i];
   var item=new ToolStripMenuItem(labels[i]);
   group.DropDownOpening+=(s,e)=>item.Checked=key==mode;
   item.Click+=(s,e)=>{
    if(phase!="idle")return;
    if(key!="raw"&&!EditorReady()){
     if(MessageBox.Show("首次使用兩種整理模式需下載約 1.14 GB。之後喺本機離線處理，唔會上傳錄音或文字。下載期間暫停錄音。現在下載？","粵聲 · AI 整理",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
     if(phase!="idle")return;
     pendingMode=key;phase="install";Status("下載 AI 整理元件…");Command("install-editor");
    }else SelectMode(key);
   };
   group.DropDownItems.Add(item);
  }
  menu.Items.Add(group);
 }
 void Copy(bool raw=false){
  if(phase!="idle")return;
  string value=raw?original:last;
  if(value.Length==0){Status("暫時未有文字",2);return;}
  try{Clipboard.SetText(value);Status("已複製  ·  Ctrl + V 貼上",3);}
  catch{Status("剪貼簿忙碌，請再試",3);}
 }
 void Idle(string msg){
  if(esc){UnregisterHotKey(Handle,2);esc=false;}
  phase="idle";tray.Icon=normalIcon;idleTime.Restart();
  if(minutes==0)Release();
  Status(msg,3);
 }
 void Reply(string line){
  if(closing)return;
  string[] p=line.Split(new[]{' '},2);
  string text=p.Length<2?"":Encoding.UTF8.GetString(Convert.FromBase64String(p[1]));
  switch(p[0]){
   case "loaded":
    if(active){
     string[] parts=text.Split(' ');
     device=parts[0]=="cuda"?"GPU":"CPU";
     lastLoad="  ·  上次載入 "+parts[1]+" 秒";
     if(phase=="busy")Status("正在轉錄  ·  "+device);
     if(phase=="idle")tray.Text="粵聲  ·  F8 開始錄音  ·  "+device;
    }
    break;
   case "loadfailed":
    if(active&&phase=="idle"){Release();MessageBox.Show(text,"模型載入失敗");}
    break;
   case "asleep":break;
   case "ready":device="休眠";try{File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"engine.status"),"F8 ready "+device+" "+Process.GetCurrentProcess().Id);}catch{}Idle("粵聲就緒  ·  F8 開始錄音");
    if(minutes<0){active=true;device="載入中";Command("warm");}
    break;
   case "record":
    if(phase=="starting"){
     started=DateTime.Now;phase="record";tray.Icon=recordingIcon;
     Status("●  錄音中  ·  F8 完成");
    }break;
   case "idle":Idle("錄音已取消");break;
   case "cpu":device="CPU";Status("顯示卡忙碌  ·  改用 CPU 轉錄");break;
   case "installed":SelectMode(pendingMode);Idle("AI 整理已安裝  ·  F8 開始錄音");break;
   case "installerror":Idle("下載失敗，已保留原有模式");MessageBox.Show("請檢查網絡及磁碟空間，再喺輸出模式重試。","粵聲");break;
   case "editing":original=text;Status("正在本機整理文字…");break;
   case "progress":Status("本機整理中  ·  第 "+text+" 段");break;
   case "mixed":case "edited":case "fallback":case "partial":case "text":
    if(String.IsNullOrWhiteSpace(text)){Idle("聽唔清楚，請再試");break;}
    if(p[0]!="edited"&&p[0]!="mixed")original=text;
    last=text;
    if(p[0]=="partial")Idle("錄音有中斷  ·  雙擊托盤圖示複製");
    else if(TypeText(text))Idle(p[0]=="mixed"?"已輸入  ·  部分段落保留原文":p[0]=="fallback"?"整理未通過檢查  ·  已輸入原文":"已輸入  ·  F8 再錄");
    else Idle("未能確認輸入位置  ·  雙擊圖示複製");
    break;
   case "error":active=false;device="休眠";Idle("錄音或轉錄失敗");MessageBox.Show(text,"粵聲");break;
   case "fatal":MessageBox.Show(text,"粵聲啟動失敗");Close();break;
  }
 }
 void Command(string cmd){
  try{worker.StandardInput.WriteLine(cmd);worker.StandardInput.Flush();}
  catch{Close();}
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x312){
   int id=m.WParam.ToInt32();
   if(id==1&&phase=="idle"){
    if(!active){active=true;device="載入中";}
    win=GetForegroundWindow();field=Target();
    phase="starting";esc=RegisterHotKey(Handle,2,0x4000,27);
    Status("正在開啟咪高峰…");Command("start "+mode);
   }else if(phase=="record"||phase=="starting"){
    if(esc)UnregisterHotKey(Handle,2);
    phase="busy";Status(id==1?(device=="載入中"?"錄音完成  ·  等候模型載入":"正在轉錄  ·  "+device):"正在取消…");
    Command(id==1?"stop":"cancel");
   }
  }
  base.WndProc(ref m);
 }
 public Voice(){
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
  StartPosition=FormStartPosition.Manual;
  Font=new Font("Microsoft JhengHei UI",11,FontStyle.Bold);
  BackColor=Color.FromArgb(19,36,49);ForeColor=Color.FromArgb(142,242,212);
  Controls.Add(label);ClientSize=new Size(385,54);
  var area=Screen.PrimaryScreen.WorkingArea;
  Location=new Point(area.Left+(area.Width-Width)/2,area.Bottom-Height-50);
  tray.Icon=normalIcon;
  var menu=new ContextMenuStrip();
  Modes(menu);
  menu.Items.Add("複製上次原文",null,(s,e)=>Copy(true));
  menu.Items.Add("複製上次文字",null,(s,e)=>Copy());
  menu.Items.Add("清除上次文字",null,(s,e)=>{if(phase=="idle")original=last="";});
  menu.Items.Add("編輯常用詞",null,(s,e)=>Process.Start("notepad.exe","\""+Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"terms.txt")+"\""));
  menu.Items.Add(new ToolStripSeparator());
  var login=new LoginShortcut(Application.ExecutablePath);
  var toggle=new ToolStripMenuItem("登入 Windows 時自動啟動");
  menu.Opening+=(s,e)=>{
   try{toggle.Checked=login.Enabled;toggle.Enabled=true;toggle.Text="登入 Windows 時自動啟動";}
   catch{toggle.Checked=false;toggle.Enabled=false;toggle.Text="無法讀取登入啟動設定";}
  };
  toggle.Click+=(s,e)=>{
   try{login.Set(!toggle.Checked);toggle.Checked=login.Enabled;}
   catch(Exception ex){MessageBox.Show(ex.Message,"未能更改登入啟動設定");}
  };
  menu.Items.Add(toggle);
  PowerMenu(menu);
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("關於粵聲",null,(s,e)=>About());
  menu.Items.Add("退出粵聲",null,(s,e)=>Close());
  tray.ContextMenuStrip=menu;tray.DoubleClick+=(s,e)=>Copy();tray.Visible=true;
  timer.Tick+=(s,e)=>{
   if(Due(minutes,idleTime.Elapsed,phase!="idle",active))Release();
   if(phase=="install"){
    try{
     var part=new FileInfo(Path.Combine(aiPath,"model.gguf.part"));
     if(part.Exists)label.Text="下載 AI 整理模型  ·  "+Math.Min(100,part.Length*100/1107409472L)+"%";
    }catch(IOException){}
   }else if(phase=="record"){
    TimeSpan t=DateTime.Now-started;
    Status("●  "+t.ToString(@"hh\:mm\:ss")+"   F8 完成"+(esc?"   Esc 取消":""));
   }else if(DateTime.Now>until&&Visible){Hide();tray.Text="粵聲  ·  F8 開始錄音  ·  "+device;}
  };
  timer.Start();
 }
 void Begin(){
  if(!RegisterHotKey(Handle,1,0x4000,119)){MessageBox.Show("F8 已被其他程式使用，請釋放後再開。","粵聲");Close();return;}
  Status("粵聲  ·  準備錄音…");
  string dir=AppDomain.CurrentDomain.BaseDirectory;
  worker=new Process{StartInfo=new ProcessStartInfo(Path.Combine(dir,@"runtime\Scripts\python.exe"),"-X utf8 -u listener.py"){
    WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true
  }};
  worker.OutputDataReceived+=(s,e)=>{if(!closing&&e.Data!=null)BeginInvoke((Action)(()=>Reply(e.Data)));};
  worker.EnableRaisingEvents=true;
  worker.Exited+=(s,e)=>{if(!closing)BeginInvoke((Action)(()=>{if(!closing){MessageBox.Show("離線引擎已停止，請重新開啟。","粵聲");Close();}}));};
  try{worker.Start();worker.BeginOutputReadLine();}catch(Exception ex){MessageBox.Show(ex.Message);Close();}
 }
 protected override void OnFormClosing(FormClosingEventArgs e){
  closing=true;timer.Stop();tray.Dispose();normalIcon.Dispose();recordingIcon.Dispose();
  UnregisterHotKey(Handle,1);UnregisterHotKey(Handle,2);
  try{if(worker!=null&&!worker.HasExited){worker.StandardInput.Close();if(!worker.WaitForExit(800))worker.Kill();}}catch{}
  base.OnFormClosing(e);
 }
 [STAThread] static void Main(){
  bool first;
  using(var mutex=new Mutex(true,@"Local\YueVoiceLocalV1",out first)){
   if(!first){MessageBox.Show("粵聲已經運行，撳 F8 就可以錄音。");return;}
   Application.EnableVisualStyles();
   var app=new Voice();app.Shown+=(s,e)=>app.Begin();Application.Run(app);
  }
 }
}
