using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;

partial class Voice {
 public class Rules {
  public bool Enabled;
  public string[][] Rows;
  public void Check(){
   if(Rows==null||Rows.Length>250)throw new InvalidDataException(L.T("替換規則最多 250 條"));
   var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(var row in Rows){
    if(row==null||row.Length!=2||String.IsNullOrWhiteSpace(row[0])||row[1]==null||
       row[0].Length>128||row[1].Length>256||row.Any(t=>t.Any(char.IsControl))||!seen.Add(row[0]))
      throw new InvalidDataException(L.T("請檢查重複、空白或過長嘅替換規則"));
   }
  }
 }
 public class Backup {
  public int Schema,Key,Language,Display,Position,Sleep,Delivery;
  public bool Hold,Simple,Follow;
  public string Mode,Terms;
  public Rules Replacements;
  public void Check(){
   if(Schema!=1||!Valid(Key)||Language<0||Language>2||Display<0||Display>2||Position<0||Position>8||
      Delivery<0||Delivery>2||!choices.Contains(Sleep)||!new[]{"raw","formal","yue"}.Contains(Mode)||
      Terms==null||Terms.Length>32767||Terms.Contains('\0')||Replacements==null)
    throw new InvalidDataException(L.T("無效或不相容嘅設定檔"));
   Replacements.Check();
  }
 }
 static T ReadJson<T>(string path) where T:class {
  using(var stream=File.OpenRead(path)){
   if(stream.Length>1048576)throw new InvalidDataException(L.T("設定檔超過 1 MB"));
   var value=new DataContractJsonSerializer(typeof(T)).ReadObject(stream) as T;
   if(value==null)throw new InvalidDataException(L.T("無效或不相容嘅設定檔"));
   return value;
  }
 }
 static void WriteJson<T>(string path,T data){
  string tmp=path+"."+Guid.NewGuid()+".tmp";
  try{
   using(var stream=new FileStream(tmp,FileMode.CreateNew))new DataContractJsonSerializer(typeof(T)).WriteObject(stream,data);
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 static Rules ReadRules(){
  string file=Assets.PathOf("rules.json");
  var r=File.Exists(file)?ReadJson<Rules>(file):new Rules{Rows=new string[0][]};
  r.Check();return r;
 }
 static Rules GridRules(DataGridView grid,bool enabled){
  grid.EndEdit();
  var rows=grid.Rows.Cast<DataGridViewRow>().Where(row=>!row.IsNewRow)
     .Select(row=>new[]{Convert.ToString(row.Cells[0].Value).Trim(),Convert.ToString(row.Cells[1].Value)})
     .Where(pair=>pair.Any(t=>t.Length>0)).ToArray();
  var result=new Rules{Enabled=enabled,Rows=rows};result.Check();return result;
 }
 static void ShowRules(DataGridView grid,CheckBox toggle,Rules rules){
  grid.Rows.Clear();toggle.Checked=rules.Enabled;
  foreach(var row in rules.Rows)grid.Rows.Add(row[0],row[1]);
 }
 string microphone="",lastTime="—",loadSeconds="—";
 int delivery,enginePid;
 bool hold;
 readonly Timer keyWatch=new Timer{Interval=25};
 static int MainKey(int n){return n<44?112+n%11:65+n-44;}
 static bool Held(int n,Func<int,bool> down){
  uint mod=flags[Math.Min(4,n/11)];
  return down(MainKey(n))&&((mod&1)==0||down(18))&&((mod&2)==0||down(17))&&((mod&4)==0||down(16));
 }
 void FinishRecording(bool cancel){
  keyWatch.Stop();
  if(phase!="record"&&phase!="starting")return;
  if(esc){UnregisterHotKey(Handle,2);esc=false;}
  phase="busy";
  Status(cancel?L.T("正在取消…"):device==L.T("載入中")?L.T("錄音完成  ·  等候模型載入"):L.T("正在轉錄  ·  ")+device);
  Command(cancel?"cancel":"stop");
 }
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr window);
 void Deliver(string result,string kind){
  if(kind=="partial"){Idle(L.T("錄音有中斷  ·  雙擊托盤圖示複製"));return;}
  if(delivery==1){Idle(L.T("轉錄完成"));Copy();return;}
  if(delivery==2){
   phase="preview";Hide();tray.Icon=normalIcon;
   using(var d=new Form{Text=L.T("粵聲 · 文字預覽"),Icon=normalIcon,StartPosition=FormStartPosition.CenterScreen,
      ClientSize=new Size(590,335),MinimumSize=new Size(480,260),Font=new Font("Microsoft JhengHei UI",11)}){
    var editor=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,Text=result,Dock=DockStyle.Fill,MaxLength=0};
    var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,AutoSize=true,Padding=new Padding(8),FlowDirection=FlowDirection.RightToLeft};
    d.Controls.Add(editor);d.Controls.Add(bar);
    Btn(bar,L.T("輸入"),(s,e)=>d.DialogResult=DialogResult.OK);
    Btn(bar,L.T("複製"),(s,e)=>d.DialogResult=DialogResult.Yes);
    d.CancelButton=Btn(bar,L.T("取消"),(s,e)=>d.DialogResult=DialogResult.Cancel);
    var originalView=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Top,Height=115,Text=original,Visible=false};
    d.Controls.Add(originalView);
    Btn(bar,L.T("查看原文"),(s,e)=>{originalView.Visible=!originalView.Visible;});
    var choice=d.ShowDialog();
    if(choice!=DialogResult.OK&&choice!=DialogResult.Yes){Idle(L.T("已取消輸入"));return;}
    if(String.IsNullOrWhiteSpace(editor.Text)){Idle(L.T("暫時未有文字"));return;}
    last=editor.Text;
    if(choice==DialogResult.Yes){Idle(L.T("轉錄完成"));Copy();return;}
   }
   if(win!=IntPtr.Zero)SetForegroundWindow(win);
  }
  if(!closing&&TypeText(last))Idle(kind=="mixed"?L.T("已輸入  ·  部分段落保留原文"):kind=="fallback"?L.T("整理未通過檢查  ·  已輸入原文"):L.T("已輸入  ·  ")+Hot+L.T(" 再錄"));
  else Idle(L.T("未能確認輸入位置  ·  雙擊圖示複製"));
 }
 static string Encode(string s){return Convert.ToBase64String(Encoding.UTF8.GetBytes(s));}
 static string Decode(string s){return Encoding.UTF8.GetString(Convert.FromBase64String(s));}
 static Process AudioTool(string args){
  return Process.Start(new ProcessStartInfo(Assets.PathOf("runtime/Scripts/python.exe"),"-B -X utf8 -u listener.py "+args){
   WorkingDirectory=Assets.Root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true});
 }
 class MicChoice {
  public string Id,Label;
  public override string ToString(){return Label;}
 }
 void MicPanel(Form form,FlowLayoutPanel page,out Func<string> read,out Action stop){
  var box=List(page,L.T("咪高峰"),new[]{L.T("跟隨 Windows 預設裝置")},0);
  string selected=microphone;
  if(selected!=""){box.Items.Add(new MicChoice{Id=selected,Label=selected});box.SelectedIndex=1;}
  read=()=>selected;
  box.SelectedIndexChanged+=(s,e)=>{var item=box.SelectedItem as MicChoice;if(item!=null)selected=item.Id;};
  var row=new FlowLayoutPanel{AutoSize=true};
  page.Controls.Add(row);
  var meter=new ProgressBar{Width=400,Height=15,Style=ProgressBarStyle.Continuous};
  var result=Note(page,L.T("測試只顯示音量，唔會儲存錄音。"));
  page.Controls.Add(meter);
  Process probe=null;
  Button refresh=null,test=null;
  Action end=()=>{
   var p=probe;probe=null;
   if(p!=null){try{if(!p.HasExited)p.Kill();}catch{}p.Dispose();}
   meter.Value=0;box.Enabled=refresh.Enabled=true;test.Text=L.T("測試咪高峰");
  };
  stop=end;
  Action<bool> start=async measuring=>{
   if(probe!=null){end();return;}
   Process p=null;
   try{
    box.Enabled=refresh.Enabled=false;
    test.Enabled=measuring;
    result.Text=measuring?L.T("請講嘢，測試約 6 秒"):L.T("正在更新裝置…");
    if(measuring)test.Text=L.T("停止測試");
    p=probe=AudioTool(measuring?"--meter "+(selected==""?"default":Encode(selected)):"--devices");
    var devices=new List<string>();
    string line;
    while((line=await p.StandardOutput.ReadLineAsync())!=null){
     if(p!=probe||form.IsDisposed)return;
     if(line.StartsWith("fatal "))throw new IOException();
     if(measuring)meter.Value=Math.Min(100,int.Parse(line));else devices.Add(Decode(line));
    }
    if(p!=probe||form.IsDisposed)return;
    if(!p.WaitForExit(1000)||p.ExitCode!=0)throw new IOException();
    if(!measuring){
     box.Items.Clear();
     box.Items.Add(new MicChoice{Id="",Label=L.T("跟隨 Windows 預設裝置")});
     foreach(var group in devices.GroupBy(x=>x).Where(g=>g.Count()==1))box.Items.Add(new MicChoice{Id=group.Key,Label=group.Key});
     int index=box.Items.Cast<MicChoice>().ToList().FindIndex(x=>x.Id==selected);
     if(index<0)index=box.Items.Add(new MicChoice{Id=selected,Label=L.T("裝置未連接 · ")+selected});
     box.SelectedIndex=index;
     Command("refresh");
    }
    result.Text=measuring?L.T("測試完成"):L.T("指定裝置失去連線時，請重新選擇。");
   }catch{if(p==probe&&!form.IsDisposed)result.Text=L.T("無法使用咪高峰。請檢查裝置及權限。");}
   finally{if(p==probe&&!form.IsDisposed){end();test.Enabled=true;}}
  };
  refresh=Btn(row,L.T("重新整理"),(s,e)=>start(false));
  test=Btn(row,L.T("測試咪高峰"),(s,e)=>start(true));
  form.FormClosed+=(s,e)=>end();
  var tab=(TabPage)page.Parent;
  bool first=true;
  tab.VisibleChanged+=(s,e)=>{
   if(tab.Visible&&first){first=false;start(false);}
   else if(!tab.Visible&&probe!=null){end();test.Enabled=true;}
  };
 }
 static long Ram(int pid){
  if(pid<=0)return 0;
  try{using(var p=Process.GetProcessById(pid))return p.WorkingSet64;}catch{return 0;}
 }
 void Performance(Form f,FlowLayoutPanel page){
  var toggle=Check(page,L.T("顯示效能資訊"),false);
  var details=Note(page,"");details.Visible=false;
  var poll=new Timer{Interval=1500};
  Action update=()=>{
   long bytes=Ram(Process.GetCurrentProcess().Id)+Ram(worker.Id)+Ram(enginePid);
   details.Text="Whisper Large V3  ·  "+device+(device=="GPU"?" / INT8 + FP16":device=="CPU"?" / INT8":"")+
    "\r\nRAM  ·  "+Assets.Format(bytes)+"\r\n"+L.T("上次模型載入（秒）")+"  "+loadSeconds+"\r\n"+L.T("上次轉錄（秒）")+"  "+lastTime+
    "\r\n"+L.T("智能休眠")+"  "+(minutes<0?L.T("保持載入"):minutes==0?L.T("完成後立即釋放"):minutes+" min");
  };
  poll.Tick+=(s,e)=>update();
  EventHandler change=(s,e)=>{
   poll.Enabled=toggle.Checked&&page.Visible;details.Visible=toggle.Checked;
   if(poll.Enabled)update();
  };
  toggle.CheckedChanged+=change;page.VisibleChanged+=change;
  f.FormClosed+=(s,e)=>poll.Dispose();
 }
}
