using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

partial class Voice {
 [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
 int hot=7,binding,display,anchor=7;
 bool simplified,configuring,releasing,cpu;
 bool follow=true;
 static readonly string[] prefixes={"","Ctrl + ","Alt + ","Ctrl + Shift + ","Ctrl + Alt + "};
 static readonly uint[] flags={0,2,1,6,3};
 static bool Valid(int n){return n>=0&&n<70&&n!=25;}
 static string KeyName(int n){return prefixes[Math.Min(4,n/11)]+(n<44?"F"+(n%11+1):((char)('A'+n-44)).ToString());}
 string Hot{get{return binding==0?"未設定快捷鍵":KeyName(hot);}}
 bool Bind(int n){
  if(!Valid(n))return false;
  if(binding!=0&&hot==n)return true;
  int next=binding==1?3:1;
  if(!RegisterHotKey(Handle,next,0x4000|flags[Math.Min(4,n/11)],(uint)(n<44?112+n%11:65+n-44)))return false;
  if(binding!=0)UnregisterHotKey(Handle,binding);
  binding=next;hot=n;return true;
 }
 bool SpeechReady(){return Assets.Checks("model").Keys.All(n=>File.Exists(Assets.PathOf(n)));}
 void LoadOptions(){
  int n;
  if(File.Exists(setting)&&int.TryParse(File.ReadAllText(setting),out n)&&choices.Contains(n))minutes=n;
  var path=Assets.PathOf("preferences.ini");
  if(!File.Exists(path))return;
  foreach(var line in File.ReadLines(path)){
   var kv=line.Split('=');
   if(kv.Length!=2||!int.TryParse(kv[1],out n))continue;
   switch(kv[0]){
    case "key":if(Valid(n))hot=n;break;
    case "position":if(n>=0&&n<=8)anchor=n;break;
    case "display":if(n>=0&&n<=2)display=n;break;
    case "simple":simplified=n==1;break;
    case "follow":follow=n!=0;break;
    case "cpu":cpu=n==1;break;
   }
  }
 }
 void Persist(){
  File.WriteAllLines(Assets.PathOf("preferences.ini"),new[]{"key="+hot,"position="+anchor,"display="+display,"simple="+(simplified?1:0),"follow="+(follow?1:0),"cpu="+(cpu?1:0)});
 }
 void Scripts(ContextMenuStrip menu){
  var group=new ToolStripMenuItem();
  menu.Opening+=(s,e)=>{group.Enabled=phase=="idle";group.Text="輸出字形  ·  "+(simplified?"簡體":"繁體");};
  foreach(bool simple in new[]{false,true}){
   var item=new ToolStripMenuItem(simple?"簡體":"繁體");
   group.DropDownOpening+=(s,e)=>item.Checked=simple==simplified;
   item.Click+=(s,e)=>{
    if(phase!="idle")return;
    bool before=simplified;
    try{simplified=simple;Persist();}catch(Exception ex){simplified=before;MessageBox.Show(ex.Message);}
   };
   group.DropDownItems.Add(item);
  }
  menu.Items.Add(group);
 }
 void Place(string msg,int style,int pos,bool multi){
  var area=(multi&&win!=IntPtr.Zero?Screen.FromHandle(win):Screen.PrimaryScreen).WorkingArea;
  if(style==1)msg=phase=="record"?msg.Split(new[]{"   "},StringSplitOptions.None)[0]:msg.Split(new[]{"  ·  "},StringSplitOptions.None)[0];
  label.Text=msg;
  float scale=Font.Height/20f;
  int width=Math.Min(area.Width,Math.Max((int)((style==1?145:385)*scale),TextRenderer.MeasureText(msg,Font).Width+32));
  int height=(int)((style==1?40:54)*scale);
  int x=area.Width-width,y=area.Height-height;
  Bounds=new Rectangle(area.Left+(pos%3==1?x/2:pos%3==0?Math.Min(x,22):Math.Max(0,x-22)),
   area.Top+(pos/3==1?y/2:pos/3==0?24:y-36),width,height);
 }
 static FlowLayoutPanel Page(TabControl tabs,string name){
  var tab=new TabPage(name){BackColor=Color.White,AutoScroll=true};
  tabs.TabPages.Add(tab);
  var body=new FlowLayoutPanel{AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(16)};
  tab.Controls.Add(body);return body;
 }
 static Label Note(Control panel,string text){
  var l=new Label{Text=text,AutoSize=true,MaximumSize=new Size(495,0),Margin=new Padding(4,6,4,6)};
  panel.Controls.Add(l);return l;
 }
 static Button Btn(Control panel,string text,EventHandler action){
  var b=new Button{Text=text,AutoSize=true,Padding=new Padding(7,2,7,2)};
  b.Click+=action;panel.Controls.Add(b);return b;
 }
 static ComboBox List(Control panel,string title,string[] names,int idx){
  Note(panel,title);
  var b=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=310,MaxDropDownItems=14};
  b.Items.AddRange(names);b.SelectedIndex=idx;panel.Controls.Add(b);return b;
 }
 static CheckBox Check(Control panel,string title,bool on){
  var c=new CheckBox{AutoSize=true,Checked=on,Text=title,Margin=new Padding(5,9,5,5)};
  panel.Controls.Add(c);return c;
 }
 static bool Ask(Form f,string text){
  return MessageBox.Show(f,text,"粵聲",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
 }
 void Options(){
  if(configuring||phase!="idle")return;
  configuring=true;Hide();
  try{SettingsDialog();}
  catch(Exception ex){MessageBox.Show(ex.Message,"粵聲設定");}
  finally{configuring=false;if(!closing)Hide();}
 }
 void SettingsDialog(){
  using(var f=new Form{Text="粵聲  /  更多選項",StartPosition=FormStartPosition.CenterScreen,Icon=normalIcon,
   Font=new Font("Microsoft JhengHei UI",10),ClientSize=new Size(580,490),MinimumSize=new Size(450,420)}){
   var tabs=new TabControl{Dock=DockStyle.Fill};
   var bottom=new FlowLayoutPanel{Dock=DockStyle.Bottom,AutoSize=true,Padding=new Padding(8),FlowDirection=FlowDirection.RightToLeft};
   f.Controls.Add(tabs);f.Controls.Add(bottom);
   var login=new LoginShortcut(Application.ExecutablePath);
   var general=Page(tabs,"一般");
   var allowed=Enumerable.Range(0,70).Where(Valid).ToArray();
   var key=List(general,"錄音快捷鍵　·　按一次開始，再按一次完成",allowed.Select(KeyName).ToArray(),Array.IndexOf(allowed,hot));
   var script=List(general,"輸出字形　·　語音辨識維持粵語",new[]{"繁體中文","簡體中文"},simplified?1:0);
   var sleep=List(general,"智能休眠",new[]{"保持載入","閒置 1 分鐘","閒置 5 分鐘","閒置 15 分鐘","完成後立即釋放"},Array.IndexOf(choices,minutes));
   var start=Check(general,"登入 Windows 時自動啟動",login.Enabled);
   var processor=Check(general,"只使用 CPU 轉錄（保留已裝加速元件）",cpu);
   Note(general,"目前模型："+device+lastLoad);
   Btn(general,"立即釋放模型",(s,e)=>{Release();MessageBox.Show(f,"已要求釋放模型，下次錄音會重新載入。");});
   var overlay=Page(tabs,"錄音提示");
   var style=List(overlay,"顯示方式",new[]{"完整","精簡","隱藏"},display);
   var pos=List(overlay,"提示位置",new[]{"左上","上方中央","右上","左方中央","正中央","右方中央","左下","下方中央","右下"},anchor);
   var multi=Check(overlay,"跟隨開始錄音時嘅輸入視窗所在螢幕",follow);
   Note(overlay,"取消勾選會使用主螢幕。隱藏提示時，錄音期間通知區圖示仍會變紅。");
   Btn(overlay,"預覽 3 秒",(s,e)=>{
    win=f.Handle;Hide();if(style.SelectedIndex==2)return;
    Place(style.SelectedIndex==1?"●  00:00:08":"●  00:00:08   "+key.Text+" 完成   Esc 取消",style.SelectedIndex,pos.SelectedIndex,multi.Checked);
    until=DateTime.Now.AddSeconds(3);Show();
   });
   var words=Page(tabs,"常用詞");
   Note(words,"可以加入人名、英文名詞或產品名。辨識只會參考頭 350 個字元。");
   var terms=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Width=460,Height=220,Text=File.ReadAllText(Assets.PathOf("terms.txt"))};
   words.Controls.Add(terms);
   var storage=Page(tabs,"儲存空間");
   Note(storage,"以下操作即時生效。移除後，重新下載需要連線。");
   var summary=Note(storage,"正在計算…");
   var actions=new FlowLayoutPanel{AutoSize=true,MaximumSize=new Size(490,0)};
   storage.Controls.Add(actions);
   bool busy=false;
   f.FormClosing+=(s,e)=>{if(busy)e.Cancel=true;};
   Func<string,Action,Task> run=async (title,job)=>{
    if(busy)return;
    busy=true;actions.Enabled=bottom.Enabled=false;f.UseWaitCursor=true;summary.Text=title;
    try{
     if(job!=null){
      Release();
      for(int i=0;i<100&&releasing;i++)await Task.Delay(100);
      if(releasing)throw new IOException("模型仍在使用，請稍後重試。");
      await Task.Run(job);
     }
     summary.Text=await Task.Run(()=>Space());
     if(job!=null)MessageBox.Show(f,"已完成。","粵聲");
    }catch(Exception ex){summary.Text="操作未完成，請重試。";MessageBox.Show(f,ex.Message,"粵聲");}
    finally{busy=false;actions.Enabled=bottom.Enabled=true;f.UseWaitCursor=false;}
   };
   bool counted=false;
   tabs.SelectedIndexChanged+=async (s,e)=>{
    if(!counted&&tabs.SelectedIndex==3){counted=true;await run("正在計算…",null);}
   };
   foreach(string group in new[]{"model","ai"}){
    string title=group=="ai"?"AI 整理":"語音";
    Btn(actions,"驗證"+title,async (s,e)=>await run("正在核對 SHA-256…",()=>{
     if(!Assets.Verify(group))throw new IOException("檔案缺失或損壞。請選擇下載／修復。");
    }));
    Btn(actions,"下載／修復"+title,async (s,e)=>{
     if(Ask(f,"連線下載及核對"+title+"模型？約 "+(group=="ai"?"1.14":"3.1")+" GB。"))await run("正在下載及核對，請稍候…",()=>Repair(group));
    });
    Btn(actions,"移除"+title,async (s,e)=>{
     if(!Ask(f,group=="ai"?"移除 AI 模型及整理引擎並切回原汁原味？":"移除語音模型？重新下載前無法錄音轉錄。"))return;
     if(group=="ai")SelectMode("raw");
     await run("正在移除…",()=>Assets.Remove(Assets.Names(group)));
    });
   }
   Btn(actions,"清理下載暫存",async (s,e)=>{if(Ask(f,"清除安裝壓縮檔及未完成下載？"))await run("正在清理…",()=>Assets.Remove(Assets.Names("cache")));});
   Btn(actions,"移除 NVIDIA 加速元件",async (s,e)=>{
    if(!Ask(f,"切換至 CPU 並移除粵聲專用嘅 NVIDIA 元件？要恢復加速，取消只用 CPU 並重新執行安裝程式。"))return;
    await run("正在移除…",()=>{File.WriteAllText(Assets.PathOf("device.txt"),"cpu");Assets.Remove(Assets.Names("cuda"));});
    try{processor.Checked=cpu=true;Persist();}catch(Exception ex){MessageBox.Show(f,ex.Message);}
   });
   var advanced=Page(tabs,"重設與移除");
   Note(advanced,"恢復預設會重設快捷鍵、輸出、提示、登入啟動、休眠及 CPU 偏好。保留模型，唔會自動下載。");
   var wipe=Check(advanced,"重設時一併清空自訂常用詞",false);
   bool uninstall=false;
   Action<bool> save=reset=>{
    try{
     if(!Bind(reset?7:allowed[key.SelectedIndex])){MessageBox.Show(f,"快捷鍵已被佔用，請另選。原有快捷鍵維持不變。");return;}
     if(login.Enabled!=(reset||start.Checked))login.Set(reset||start.Checked);
     simplified=!reset&&script.SelectedIndex==1;display=reset?0:style.SelectedIndex;anchor=reset?7:pos.SelectedIndex;follow=reset||multi.Checked;
     minutes=reset?5:choices[sleep.SelectedIndex];
     bool changed=cpu!=(!reset&&processor.Checked);
     cpu=!reset&&processor.Checked;
     if(changed||reset){
      Release();File.WriteAllText(Assets.PathOf("device.txt"),cpu?"cpu":"auto");
     }
     File.WriteAllText(setting,minutes.ToString());
     if(!reset&&terms.Modified||reset&&wipe.Checked)File.WriteAllText(Assets.PathOf("terms.txt"),reset?"":terms.Text);
     if(reset){SelectMode("raw");last=original="";}
     Persist();
     if(minutes<0&&!active&&SpeechReady()){active=true;device="載入中";Command("warm");}
     if(Due(minutes,idleTime.Elapsed,false,active))Release();
     tray.Text="粵聲  ·  "+Hot+" 開始錄音";
     f.Close();
    }catch(Exception ex){MessageBox.Show(f,ex.Message,"未能完成儲存");}
   };
   Btn(advanced,"恢復預設設定",(s,e)=>{if(!busy&&Ask(f,"立即恢復預設設定？"+(wipe.Checked?"常用詞會一併清空。":"")))save(true);});
   Note(advanced,"解除安裝時可自行選擇保留模型、設定及常用詞。");
   Btn(advanced,"解除安裝粵聲…",(s,e)=>{if(!busy&&Ask(f,"退出粵聲並開啟解除安裝程式？")){uninstall=true;f.Close();}});
   var cancel=Btn(bottom,"取消",(s,e)=>f.Close());f.CancelButton=cancel;
   Btn(bottom,"儲存設定",(s,e)=>save(false));
   f.ShowDialog();
   if(uninstall){Process.Start(Assets.PathOf("Uninstall.exe"));Close();}
  }
 }
 static string Space(){
  long model=Assets.Size(Assets.Names("model")),ai=Assets.Size(Assets.Names("ai").Except(Assets.Names("cache"))),
   cuda=Assets.Size(Assets.Names("cuda")),cache=Assets.Size(Assets.Names("cache"));
  long total=model+ai+cuda+cache+Assets.Size(Assets.Names("runtime").Concat(Assets.Names("core")).Concat(Assets.Settings).Concat(new[]{"terms.txt"}));
  Assets.UpdateSize(total);
  return "語音  "+Assets.Format(model)+"     AI 整理  "+Assets.Format(ai)+"\r\nNVIDIA  "+Assets.Format(cuda)+"     暫存  "+Assets.Format(cache)+"\r\n連執行環境合共約  "+Assets.Format(total);
 }
 static void Repair(string group){
  foreach(string n in Assets.Names(group).Concat(Assets.Names("cache")))Assets.PathOf(n);
  var info=new ProcessStartInfo(Assets.PathOf("runtime/Scripts/python.exe"),"-B -X utf8 inventory.py "+(group=="ai"?"ai":"speech")){WorkingDirectory=Assets.Root,CreateNoWindow=true,UseShellExecute=false};
  using(var p=Process.Start(info)){
   p.WaitForExit();
   if(p.ExitCode!=0||!Assets.Verify(group))throw new IOException("修復未完成。請檢查網絡及磁碟空間。");
  }
 }
}
