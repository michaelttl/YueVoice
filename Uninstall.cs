using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

[assembly: System.Reflection.AssemblyTitle("YueVoice Uninstaller")]
internal class Uninstall : Form {
 readonly CheckBox models=Option(L.T("語音辨識模型"),true), ai=Option(L.T("AI 整理模型及引擎"),true),
  cache=Option(L.T("下載暫存檔"),true), prefs=Option(L.T("個人設定"),false), terms=Option(L.T("常用詞及替換規則"),false);
 readonly Label space=new Label{AutoSize=true,Margin=new Padding(4,8,4,14)};
 readonly List<Tuple<CheckBox,string[],long>> groups=new List<Tuple<CheckBox,string[],long>>();
 static CheckBox Option(string s,bool check){return new CheckBox{Text=s,Checked=check,AutoSize=true,Margin=new Padding(5)};}
 void Add(FlowLayoutPanel body,CheckBox box,IEnumerable<string> names){
  var list=names.Distinct().ToArray();
  groups.Add(Tuple.Create(box,list,Assets.Size(list)));
  body.Controls.Add(box);
  box.CheckedChanged+=(s,e)=>RefreshSize();
 }
 void RefreshSize(){space.Text=L.T("預計移除約 ")+Assets.Format(groups.Where(g=>g.Item1.Checked).Sum(g=>g.Item3));}
 static void RemoveLinks(){
  foreach(var dir in new[]{Environment.SpecialFolder.Startup,Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.Programs}){
   string folder=Environment.GetFolderPath(dir);
   if(!String.IsNullOrEmpty(folder))new LoginShortcut(Assets.PathOf("YueVoice.exe"),folder).Set(false);
  }
 }
 Uninstall(){
  Text=L.T("解除安裝粵聲");Font=new Font("Microsoft JhengHei UI",10);
  FormBorderStyle=FormBorderStyle.FixedDialog;StartPosition=FormStartPosition.CenterScreen;
  AutoSize=true;AutoSizeMode=AutoSizeMode.GrowAndShrink;MaximizeBox=false;
  var body=new FlowLayoutPanel{AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(22),BackColor=Color.White};
  body.Controls.Add(new Label{Text=L.T("選擇要移除嘅項目"),Font=new Font(Font,FontStyle.Bold),AutoSize=true,Margin=new Padding(4,0,4,10)});
  body.Controls.Add(new Label{Text=Assets.Root,MaximumSize=new Size(475,0),AutoSize=true});
  var required=Option(L.T("粵聲、專用執行環境、捷徑同安裝登記"),true);required.Enabled=false;
  Add(body,required,Assets.Names("core").Concat(Assets.Names("runtime")).Concat(Assets.Names("cuda")));
  Add(body,models,Assets.Names("model"));Add(body,ai,Assets.Names("ai").Except(Assets.Names("cache")));
  Add(body,cache,Assets.Names("cache"));Add(body,prefs,Assets.Settings);Add(body,terms,new[]{"terms.txt","rules.json"});
  body.Controls.Add(space);RefreshSize();
  var row=new FlowLayoutPanel{AutoSize=true};
  var all=new Button{Text=L.T("全部選取"),AutoSize=true};
  all.Click+=(s,e)=>{foreach(var g in groups)g.Item1.Checked=true;};
  var cancel=new Button{Text=L.T("取消"),AutoSize=true,DialogResult=DialogResult.Cancel};
  var remove=new Button{Text=L.T("解除安裝"),AutoSize=true};
  bool removing=false;
  FormClosing+=(s,e)=>{if(removing)e.Cancel=true;};
  remove.Click+=async (s,e)=>{
   if(MessageBox.Show(this,L.T("確認刪除已選項目？此操作無法復原。"),Text,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   try{
    if(Assets.Running(@"Local\YueVoiceLocalV1"))throw new IOException(L.T("請先退出粵聲。"));
    removing=true;Enabled=false;UseWaitCursor=true;Text=L.T("正在移除檔案，請稍候…");
    RemoveLinks();
    var files=groups.Where(g=>g.Item1.Checked).SelectMany(g=>g.Item2).Where(n=>!Assets.Files.Contains(n)&&n!="owned.txt").ToArray();
    await Task.Run(()=>{
    Assets.RemovePythonAlias();
    Assets.Remove(files);
    Assets.Remove(Assets.Files.Where(n=>n!="Uninstall.exe").Concat(new[]{"owned.txt"}));
    Assets.Unregister();
    });
    var self=Application.ExecutablePath;
    string tmp=Path.Combine(Path.GetTempPath(),"YueVoice-"+Guid.NewGuid()+".tmp");
    try{
     File.Move(self,tmp);
     using(var pending=new FileStream(tmp,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,1,FileOptions.DeleteOnClose)){}
    }catch(IOException){}catch(UnauthorizedAccessException){}
    try{Directory.Delete(Assets.Root,false);}catch(IOException){}
    removing=false;MessageBox.Show(L.T("已解除安裝。未選取或其他個人檔案會保留。"),Text);
    Close();
   }catch(Exception ex){removing=false;Text=L.T("解除安裝粵聲");Enabled=true;UseWaitCursor=false;MessageBox.Show(ex.Message,Text);}
  };
  row.Controls.AddRange(new Control[]{all,cancel,remove});body.Controls.Add(row);Controls.Add(body);CancelButton=cancel;
 }
 [STAThread] static void Main(){
  L.Load(Assets.Root);
  bool first;
  using(var guard=new Mutex(true,@"Local\YueVoiceSetup",out first)){
   if(!first){MessageBox.Show(L.T("安裝管理程式正在運行。"));return;}
   if(!String.Equals(Assets.Registered(),Assets.Root,StringComparison.OrdinalIgnoreCase)){
    MessageBox.Show(L.T("此位置未有粵聲安裝登記。請先使用原有安裝程式修復。"));return;
   }
   for(int i=0;i<20&&Assets.Running(@"Local\YueVoiceLocalV1");i++)Thread.Sleep(100);
   if(Assets.Running(@"Local\YueVoiceLocalV1")){
    if(MessageBox.Show(L.T("請先透過通知區退出粵聲，再按確定繼續。"),L.T("粵聲"),MessageBoxButtons.OKCancel)!=DialogResult.OK||Assets.Running(@"Local\YueVoiceLocalV1"))return;
   }
   try{Application.EnableVisualStyles();Application.Run(new Uninstall());}
   catch(Exception ex){MessageBox.Show(ex.Message,L.T("解除安裝失敗"));}
  }
 }
}
