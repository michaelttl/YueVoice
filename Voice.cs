using System;
using System.Windows.Forms;
using System.Text;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
[assembly: System.Reflection.AssemblyTitle("YueVoice")]
public partial class Voice : Form {
 const string ProjectUrl="https://github.com/michaelttl/YueVoice";
 const string ReleaseDate="2027-01-02";
 static LinkLabel WebLink(string label,string url){
  var link=new LinkLabel{Text=label,AutoSize=true,Margin=new Padding(0,6,0,6),LinkColor=Color.FromArgb(34,72,180)};
  link.LinkClicked+=(s,e)=>{
   try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
   catch{MessageBox.Show(L.T("未能開啟瀏覽器，請手動前往 ")+url,L.T("粵聲"));}
  };
  return link;
 }
 void About(){
  string version="v"+typeof(Voice).Assembly.GetName().Version.ToString(3);
  using(var dialog=new Form{Text=L.T("關於粵聲"),Icon=normalIcon,Font=new Font("Microsoft JhengHei UI",10),
   AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,StartPosition=FormStartPosition.CenterScreen,
   FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
   var body=new FlowLayoutPanel{AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,
    Padding=new Padding(24),BackColor=Color.White,Dock=DockStyle.Fill};
   body.Controls.Add(new Label{AutoSize=true,Text=L.T("粵聲  YueVoice"),Font=new Font("Microsoft JhengHei UI",17,FontStyle.Bold),
    ForeColor=Color.FromArgb(36,58,154),Margin=new Padding(0,0,0,5)});
   body.Controls.Add(new Label{AutoSize=true,Text=version+"（"+ReleaseDate+"）",Margin=new Padding(0,0,0,16)});
   body.Controls.Add(new Label{AutoSize=true,Text=L.T("錄音、轉錄同 AI 整理都喺本機執行。"),Margin=new Padding(0,0,0,10)});
   body.Controls.Add(WebLink("GitHub  ·  michaelttl / YueVoice",ProjectUrl));
   body.Controls.Add(WebLink(L.T("下載最新版本"),ProjectUrl+"/releases/latest"));
   body.Controls.Add(new Label{Text=L.T("michaelttl  ·  開發協助  OpenAI Codex"),AutoSize=true});
   body.Controls.Add(WebLink(L.T("私隱說明"),Assets.PathOf("PRIVACY.md")));
   body.Controls.Add(WebLink(L.T("使用風險及免責聲明"),Assets.PathOf("DISCLAIMER.md")));
   var close=new Button{Text=L.T("關閉"),AutoSize=true,Anchor=AnchorStyles.Right,DialogResult=DialogResult.OK,Margin=new Padding(0,16,0,0)};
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
 bool gotSource;
 bool closing,esc,active;
 int minutes=5;
 readonly Stopwatch idleTime=new Stopwatch();
 string lastLoad="";
 readonly string setting=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"sleep-minutes.txt");
 static readonly int[] choices={-1,1,5,15,0};
 static bool Due(int delay,TimeSpan elapsed,bool inUse,bool loaded){
  return loaded&&!inUse&&delay>=0&&elapsed>=TimeSpan.FromMinutes(delay);
 }
 string StartHint{get{return hold?L.T(" 按住錄音"):L.T(" 開始錄音");}}
 void Release(){
  if(phase!="idle"||!active)return;
  releasing=true;active=false;device=L.T("休眠");Command("sleep");
  tray.Text=L.T("粵聲  ·  休眠中  ·  ")+Hot+StartHint;
 }
 DateTime started;
 System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=250};
 DateTime until=DateTime.MaxValue;
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000080;return p;}}
 Label label=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter};
 void Status(string msg,int seconds=0){
  label.Text=msg;string tip=L.T("粵聲  ·  ")+msg;tray.Text=tip.Length>62?tip.Substring(0,62):tip;
  until=seconds>0?DateTime.Now.AddSeconds(seconds):DateTime.MaxValue;
  if(display==2){Hide();return;}
  Place(msg,display,anchor,follow);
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
  catch(Exception ex){MessageBox.Show(ex.Message,L.T("無法儲存輸出模式"));}
 }
 void Modes(ContextMenuStrip menu){
  string[] keys={"raw","yue","formal"};
  string[] labels={L.T("原汁原味"),L.T("智能整理廣東話（口窒模式）"),L.T("正式書面語")};
  try{
   string saved=File.ReadAllText(modePath).Trim();
   if(Array.IndexOf(keys,saved)>=0&&EditorReady())mode=saved;
  }catch{}
  var group=new ToolStripMenuItem(L.T("輸出模式"));
  menu.Opening+=(s,e)=>{group.Enabled=phase=="idle";group.Text=L.T("輸出模式  ·  ")+labels[Array.IndexOf(keys,mode)];};
  for(int i=0;i<keys.Length;i++){
   string key=keys[i];
   var item=new ToolStripMenuItem(labels[i]);
   group.DropDownOpening+=(s,e)=>item.Checked=key==mode;
   item.Click+=(s,e)=>{
    if(phase!="idle")return;
    if(key!="raw"&&!EditorReady()){
     if(MessageBox.Show(L.T("首次使用兩種整理模式需下載約 1.14 GB。之後喺本機離線處理，唔會上傳錄音或文字。下載期間暫停錄音。現在下載？"),L.T("粵聲 · AI 整理"),MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
     if(phase!="idle")return;
     pendingMode=key;phase="install";Status(L.T("下載 AI 整理元件…"));Command("install-editor");
    }else SelectMode(key);
   };
   group.DropDownItems.Add(item);
  }
  menu.Items.Add(group);
 }
 void Copy(bool raw=false){
  if(phase!="idle")return;
  string value=raw?original:last;
  if(value.Length==0){Status(L.T("暫時未有文字"),2);return;}
  try{Clipboard.SetText(value);Status(L.T("已複製  ·  Ctrl + V 貼上"),3);}
  catch{Status(L.T("剪貼簿忙碌，請再試"),3);}
 }
 void Idle(string msg){
  if(esc){UnregisterHotKey(Handle,2);esc=false;}
  keyWatch.Stop();phase="idle";tray.Icon=normalIcon;idleTime.Restart();
  if(minutes==0)Release();
  Status(msg,3);
 }
 void ReleaseAfterMicError(){phase="idle";Release();}
 void Reply(string line){
  if(closing)return;
  string[] p=line.Split(new[]{' '},2);
  string text=p.Length<2?"":Encoding.UTF8.GetString(Convert.FromBase64String(p[1]));
  switch(p[0]){
   case "loaded":
    if(active){
     string[] parts=text.Split(' ');
     device=parts[0]=="cuda"?"GPU":"CPU";
     loadSeconds=parts[1];if(parts.Length>2)int.TryParse(parts[2],out enginePid);
     lastLoad=L.T("  ·  上次載入 ")+parts[1]+L.T(" 秒");
     if(phase=="busy")Status(L.T("正在轉錄  ·  ")+device);
     if(phase=="idle")tray.Text=L.T("粵聲  ·  ")+Hot+StartHint+"  ·  "+device;
    }
    break;
   case "loadfailed":
    if(active&&phase=="idle"){Release();MessageBox.Show(text,L.T("模型載入失敗"));}
    break;
   case "duration":lastTime=text;break;
   case "micerror":ReleaseAfterMicError();Idle(L.T("咪高峰未就緒"));MessageBox.Show(L.T("無法使用咪高峰。請檢查裝置及權限。"),L.T("粵聲"));break;
   case "asleep":enginePid=0;releasing=false;break;
   case "ready":device=L.T("休眠");try{File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"engine.status"),""+Hot+" ready "+device+" "+Process.GetCurrentProcess().Id);}catch{}Idle(L.T("粵聲就緒  ·  ")+Hot+StartHint);
    if(minutes<0&&SpeechReady()){active=true;device=L.T("載入中");Command("warm");}
    break;
   case "record":
    if(phase=="starting"){
     started=DateTime.Now;phase="record";tray.Icon=recordingIcon;
     Status(hold?L.T("●  錄音中  ·  放手完成"):L.T("●  錄音中  ·  ")+Hot+L.T(" 完成"));
    }break;
   case "idle":Idle(L.T("錄音已取消"));break;
   case "cpu":device="CPU";Status(L.T("顯示卡忙碌  ·  改用 CPU 轉錄"));break;
   case "installed":SelectMode(pendingMode);Idle(L.T("AI 整理已安裝  ·  ")+Hot+StartHint);break;
   case "installerror":Idle(L.T("下載失敗，已保留原有模式"));MessageBox.Show(L.T("請檢查網絡及磁碟空間，再喺輸出模式重試。"),L.T("粵聲"));break;
   case "source":gotSource=true;original=text;break;
   case "editing":gotSource=true;original=text;Status(L.T("正在本機整理文字…"));break;
   case "progress":Status(L.T("本機整理中  ·  第 ")+text+L.T(" 段"));break;
   case "mixed":case "edited":case "fallback":case "partial":case "text":
    if(String.IsNullOrWhiteSpace(text)){Idle(L.T("聽唔清楚，請再試"));break;}
    if(!gotSource)original=text;
    last=text;
    Deliver(text,p[0]);
    break;
   case "error":releasing=false;enginePid=0;active=false;device=L.T("休眠");Idle(L.T("錄音或轉錄失敗"));MessageBox.Show(L.T("錄音或轉錄失敗"),L.T("粵聲"));break;
   case "fatal":MessageBox.Show(text,L.T("粵聲啟動失敗"));Close();break;
  }
 }
 void Command(string cmd){
  try{worker.StandardInput.WriteLine(cmd);worker.StandardInput.Flush();}
  catch{Close();}
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x312){
   int id=m.WParam.ToInt32();
   if(configuring||binding==0||!(id==binding||id==2))return;
   if(id==binding&&phase=="idle"){
    if(!SpeechReady()){configuring=true;MessageBox.Show(L.T("請到更多選項 → 儲存空間，下載或修復語音模型。"),L.T("粵聲"));configuring=false;return;}
    if(!active){active=true;device=L.T("載入中");}
    win=GetForegroundWindow();field=Target();
    gotSource=false;phase="starting";if(hold)keyWatch.Start();esc=RegisterHotKey(Handle,2,0x4000,27);
    Status(L.T("正在開啟咪高峰…"));Command("start "+mode+(simplified?" simplified":""));
   }else if(phase=="record"||phase=="starting"){
    if(id==2||!hold)FinishRecording(id==2);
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
  try{LoadOptions();}catch(IOException){}
  RebuildMenu();
  keyWatch.Tick+=(s,e)=>{
   if(!Held(hot,k=>GetAsyncKeyState(k)<0))FinishRecording(phase=="starting"||(DateTime.Now-started).TotalMilliseconds<170);
  };
  tray.DoubleClick+=(s,e)=>{if(!configuring)Copy();};tray.Visible=true;
  timer.Tick+=(s,e)=>{
   if(Due(minutes,idleTime.Elapsed,phase!="idle",active))Release();
   if(phase=="install"&&display==0){
    try{
     var part=new FileInfo(Path.Combine(aiPath,"model.gguf.part"));
     if(part.Exists)label.Text=L.T("下載 AI 整理模型  ·  ")+Math.Min(100,part.Length*100/1107409472L)+"%";
    }catch(IOException){}
   }else if(phase=="record"){
    TimeSpan t=DateTime.Now-started;
    Status("●  "+t.ToString(@"hh\:mm\:ss")+"   "+(hold?L.T("放手完成"):Hot+L.T(" 完成"))+(esc?L.T("   Esc 取消"):""));
   }else if(DateTime.Now>until){until=DateTime.MaxValue;Hide();tray.Text=L.T("粵聲  ·  ")+Hot+StartHint+"  ·  "+device;}
  };
  timer.Start();
 }
 void RebuildMenu(){
  var menu=new ContextMenuStrip();
  Modes(menu);Scripts(menu);
  menu.Items.Add(L.T("複製上次原文"),null,(s,e)=>Copy(true));
  menu.Items.Add(L.T("複製上次文字"),null,(s,e)=>Copy());
  menu.Items.Add(L.T("清除上次文字"),null,(s,e)=>{if(phase=="idle")original=last="";});
  menu.Items.Add(new ToolStripSeparator());
  var options=menu.Items.Add(L.T("更多選項…"),null,(s,e)=>Options());
  menu.Opening+=(s,e)=>{e.Cancel=configuring;options.Enabled=phase=="idle";};
  menu.Items.Add(L.T("關於粵聲"),null,(s,e)=>About());
  menu.Items.Add(L.T("退出粵聲"),null,(s,e)=>Close());
  var old=tray.ContextMenuStrip;tray.ContextMenuStrip=menu;
  if(old!=null)old.Dispose();
 }
 void Begin(){
  if(!Bind(hot))MessageBox.Show(L.T("快捷鍵已被佔用，請右擊粵聲 → 更多選項，改用其他快捷鍵。"),L.T("粵聲"));
  Status(L.T("粵聲  ·  準備錄音…"));
  string dir=AppDomain.CurrentDomain.BaseDirectory;
  worker=new Process{StartInfo=new ProcessStartInfo(Path.Combine(dir,@"runtime\Scripts\python.exe"),"-B -X utf8 -u listener.py"){
    WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true
  }};
  worker.OutputDataReceived+=(s,e)=>{if(!closing&&e.Data!=null)BeginInvoke((Action)(()=>Reply(e.Data)));};
  worker.EnableRaisingEvents=true;
  worker.Exited+=(s,e)=>{if(!closing)BeginInvoke((Action)(()=>{if(!closing){MessageBox.Show(L.T("離線引擎已停止，請重新開啟。"),L.T("粵聲"));Close();}}));};
  try{worker.Start();worker.BeginOutputReadLine();}catch(Exception ex){MessageBox.Show(ex.Message);Close();}
 }
 protected override void OnFormClosing(FormClosingEventArgs e){
  closing=true;keyWatch.Dispose();timer.Stop();tray.Dispose();normalIcon.Dispose();recordingIcon.Dispose();
  UnregisterHotKey(Handle,binding);UnregisterHotKey(Handle,2);
  try{if(worker!=null&&!worker.HasExited){worker.StandardInput.Close();if(!worker.WaitForExit(800))worker.Kill();}}catch{}
  base.OnFormClosing(e);
 }
 [STAThread] static void Main(){
  L.Load(Assets.Root);
  bool first;
  using(var mutex=new Mutex(true,@"Local\YueVoiceLocalV1",out first)){
   if(!first){MessageBox.Show(L.T("粵聲已經運行，請使用已設定嘅快捷鍵錄音。"));return;}
   try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch(EntryPointNotFoundException){}
   Application.EnableVisualStyles();
   var app=new Voice();app.Shown+=(s,e)=>app.Begin();Application.Run(app);
  }
 }
}
