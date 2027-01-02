using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("YueVoice Setup")]
class Setup:Form {
 [DllImport("nvcuda.dll", ExactSpelling=true)]
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern int cuInit(uint flags);
 static bool Cuda(){try{return cuInit(0)==0;}catch{return false;}}
 string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","YueVoice");
 string warnings="",stage="";
 bool done;
 volatile bool cancel;
 volatile Process child;
 System.Windows.Forms.Timer clock=new System.Windows.Forms.Timer{Interval=600};
 Label title=new Label{Left=25,Top=20,Width=480,Height=38,Text=L.T("粵聲   /   YueVoice     1.7"),Font=new Font("Segoe UI",16,FontStyle.Bold)};
 Label status=new Label{Left=26,Top=72,Width=480,Height=54};
 ProgressBar bar=new ProgressBar{Left=28,Top=134,Width=460,Height=10};
 Label detail=new Label{Left=26,Top=162,Width=470,Height=64,Text=L.T("首次安裝需要網絡連線，完成後可以離線使用。")};
 Button close=new Button{Text=L.T("完成"),Left=391,Top=222,Width=95,Height=32,Enabled=false};
 Setup(){
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text=L.T("安裝粵聲");Font=new Font("Microsoft JhengHei UI",10);StartPosition=FormStartPosition.CenterScreen;
  ClientSize=new Size(520,272);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
  Controls.AddRange(new Control[]{title,status,bar,detail,close});
  close.Click+=(s,e)=>Close();
  clock.Tick+=(s,e)=>{
   if(done||bar.Value!=48)return;
   try{
    var f=new FileInfo(At("model/model.bin.part"));
    if(f.Exists){
     double portion=Math.Min(1.0,f.Length/3087284237.0);
     detail.Text=String.Format(L.T("模型下載中  {0:P0}     {1:F2} / 3.09 GB"),portion,f.Length/1e9);
    }
   }catch(IOException){}
  };
  clock.Start();
  FormClosing+=(s,e)=>{
   if(done||e.CloseReason!=CloseReason.UserClosing)return;
   e.Cancel=true;
   if(bar.Value<88 && MessageBox.Show(this,L.T("停止安裝？下次可以再執行安裝程式。"),L.T("粵聲"),MessageBoxButtons.YesNo)==DialogResult.Yes){
    cancel=true;
    try{var p=child;if(p!=null&&!p.HasExited)p.Kill();}catch{}
   }
  };
  Shown+=(s,e)=>new Thread(Install){IsBackground=true}.Start();
 }
 string At(string f){return root==Assets.Root?Assets.PathOf(f):Path.Combine(root,f);}
 void Step(int n,string text){
  if(cancel)throw new OperationCanceledException();
  stage=text;
#if TEST
  Console.WriteLine(text);
#else
  Invoke((Action)(()=>{bar.Value=n;status.Text=text;if(n>48)detail.Text="";}));
#endif
 }
 static string Hash(string file){
  using(var h=SHA256.Create())using(var f=File.OpenRead(file))return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");
 }
 void Extract(string name,string dest){
  using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
  using(var f=File.Create(dest))s.CopyTo(f);
 }
 int Run(string exe,string args){
  if(cancel)throw new OperationCanceledException();
  var info=new ProcessStartInfo(exe,args){WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true};
  info.EnvironmentVariables["UV_PYTHON_INSTALL_DIR"]=At("python");
  info.EnvironmentVariables["UV_NO_CONFIG"]="1";
  info.EnvironmentVariables["UV_NO_PROGRESS"]="1";
  using(var p=Process.Start(info)){
   child=p;
   string err=p.StandardError.ReadToEnd();p.WaitForExit();child=null;
   if(cancel)throw new OperationCanceledException();
   if(p.ExitCode!=0)throw new Exception(Path.GetFileName(exe)+" ("+p.ExitCode+") "+err.Substring(Math.Max(0,err.Length-500)));
   return p.ExitCode;
  }
 }
 void Get(string url,string file,string hash){
  if(File.Exists(file)&&Hash(file)==hash)return;
  string part=file+".part";
  if(!File.Exists(part)||Hash(part)!=hash){
   string curl=Path.Combine(Environment.SystemDirectory,"curl.exe");
   string args="-fsSL --proto =https --connect-timeout 30 --speed-limit 512 --speed-time 90 --retry 3 "+url+" -o \""+part+"\"";
   try{Run(curl,"-C - "+args);}catch{Run(curl,args);}
   if(Hash(part)!=hash){File.Delete(part);throw new Exception(L.T("下載校驗失敗，請重新安裝。"));}
  }
  if(File.Exists(file))File.Replace(part,file,null);else File.Move(part,file);
 }
 void Shortcut(string dir,string label){
  try{
   if(String.IsNullOrWhiteSpace(dir))throw new IOException();
   Directory.CreateDirectory(dir);
   dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   string path=Path.Combine(dir,"YueVoice.lnk");
   string old=Path.Combine(dir,"粵聲 YueVoice.lnk");
   if(File.Exists(old)&&String.Equals((string)shell.CreateShortcut(old).TargetPath,At("YueVoice.exe"),StringComparison.OrdinalIgnoreCase))return;
   dynamic link=shell.CreateShortcut(path);
   if(File.Exists(path)&&!String.Equals((string)link.TargetPath,At("YueVoice.exe"),StringComparison.OrdinalIgnoreCase))throw new IOException();
   link.TargetPath=At("YueVoice.exe");link.WorkingDirectory=root;link.Save();
   if(!File.Exists(path))throw new IOException();
  }catch{warnings+=label+L.T("捷徑未能建立。");}
 }
 void CleanCuda(string uv){
  string libs=At(@"runtime\Lib\site-packages\nvidia");
  if(!Directory.Exists(libs)||!File.Exists(At(@"runtime\pyvenv.cfg")))return;
  try{
   Run(uv,@"pip uninstall --python runtime\Scripts\python.exe nvidia-cublas-cu12 nvidia-cudnn-cu12");
  }catch{warnings+=L.T("舊版 CUDA 元件未能移除。");}
 }
 void Prepare(bool gpu){
  Assets.Root=root;
  Directory.CreateDirectory(root);
  foreach(string name in Assets.Files)Assets.PathOf(name);
  if(!Directory.Exists(At("python"))&&!Directory.Exists(At("runtime")))File.WriteAllText(At("python.new"),"");
  Step(5,L.T("檢查 Windows 執行庫"));
  if(!File.Exists(Path.Combine(Environment.SystemDirectory,"msvcp140.dll"))||!File.Exists(Path.Combine(Environment.SystemDirectory,"vcruntime140_1.dll"))){
   const string sha="CC0FF0EB1DC3F5188AE6300FAEF32BF5BEEBA4BDD6E8E445A9184072096B713B";
   Get("https://download.visualstudio.microsoft.com/download/pr/ced55bd0-7b56-4221-832d-ba87f2f40e8c/"+sha+"/VC_redist.x64.exe",At("vc.exe"),sha);
   using(var p=Process.Start(new ProcessStartInfo(At("vc.exe"),"/install /quiet /norestart"){UseShellExecute=true,Verb="runas"})){
    p.WaitForExit();if(p.ExitCode!=0&&p.ExitCode!=3010)throw new Exception("VC++ "+p.ExitCode);
   }
  }
  Step(12,L.T("準備 Python 環境"));
  Get("https://github.com/astral-sh/uv/releases/download/0.11.21/uv-x86_64-pc-windows-msvc.zip",At("uv.zip"),"ACE861F360C6DE2BABEDC1607D0F454B6B09A820DBC8182DC15AF927E4DF9589");
  Directory.CreateDirectory(At("tools"));
  var uv=At(@"tools\uv.exe");
  using(var zip=ZipFile.OpenRead(At("uv.zip")))zip.GetEntry("uv.exe").ExtractToFile(uv,true);
  if(!File.Exists(At(@"runtime\Scripts\python.exe")))Run(uv,"venv --managed-python --python 3.10 runtime");
  Step(26,gpu?L.T("安裝語音引擎及 NVIDIA 加速元件"):L.T("安裝 CPU 語音引擎"));
  Extract("requirements.txt",At("requirements.txt"));
  Extract("cuda.txt",At("cuda.txt"));
  string pip=@"pip install --only-binary :all: --python runtime\Scripts\python.exe -r ";
  Run(uv,pip+"requirements.txt");
  if(!gpu && !File.Exists(Path.Combine(Environment.SystemDirectory,"nvcuda.dll")))CleanCuda(uv);
  if(gpu)try{Run(uv,pip+"cuda.txt");}catch{gpu=false;warnings+=L.T("加速元件未能安裝，改用 CPU。");}
  Directory.CreateDirectory(At("model"));
  Extract("model.sha256",At("model.sha256"));
  foreach(string row in File.ReadAllLines(At("model.sha256"))){
   if(String.IsNullOrWhiteSpace(row))continue;
   string name=row.Substring(64).Trim();
   Step(48,L.T("下載或核對離線模型  ·  ")+name+L.T("\n模型約 3 GB，需時視乎網速。"));
   Get("https://huggingface.co/Systran/faster-whisper-large-v3/resolve/edaa852ec7e145841d8ffdb056a99866b5f0a478/"+name,At("model/"+name),row.Substring(0,64));
  }
  Step(88,L.T("檢查離線引擎"));
  foreach(string f in Assets.Files)Extract(f,At(f));
  if(!File.Exists(At("terms.txt")))Extract("terms.txt",At("terms.txt"));
  File.WriteAllText(At("device.txt"),gpu?"auto":"cpu");
  Run(At(@"runtime\Scripts\python.exe"),"-X utf8 -c \"import engine,sounddevice; import av\"");
  Run(At(@"runtime\Scripts\python.exe"),"-X utf8 inventory.py collect");
 }
 void Install(){
  try{
   bool fresh=!File.Exists(At("YueVoice.exe"));
   bool force=File.Exists(At("preferences.ini"))&&Array.IndexOf(File.ReadAllLines(At("preferences.ini")),"cpu=1")>=0;
   Prepare(!force&&Cuda());
   Step(94,L.T("登記 Windows 解除安裝資料"));
   Assets.Register();
   Step(96,L.T("建立捷徑"));
   Shortcut(Environment.GetFolderPath(Environment.SpecialFolder.Programs),L.T("開始功能表"));
   Shortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),L.T("桌面"));
   if(fresh)try{new LoginShortcut(At("YueVoice.exe")).Set(true);}catch{warnings+=L.T("登入啟動捷徑未能建立。");}
   Process.Start(new ProcessStartInfo(At("YueVoice.exe")){WorkingDirectory=root});
   Step(100,L.T("安裝完成  ·  錄音快捷鍵預設為 F8"));
   Invoke((Action)(()=>detail.Text=warnings+"\n"+root));
  }catch(OperationCanceledException){Invoke((Action)(()=>{status.Text=L.T("安裝已停止");detail.Text=root;}));}
  catch(Exception ex){
   string msg=stage+"\n"+ex.Message;
   Invoke((Action)(()=>{status.Text=L.T("未完成安裝，修正後可重新執行。");detail.Text=root;MessageBox.Show(this,msg,Text);}));
  }finally{Invoke((Action)(()=>{done=true;close.Enabled=true;}));}
 }
 bool ChooseLocation(){
  string registered=Assets.Registered();
  if(!String.IsNullOrEmpty(registered)&&Directory.Exists(registered)&&File.Exists(Path.Combine(registered,"listener.py")))root=registered;
  else if(!File.Exists(At("YueVoice.exe"))){
   foreach(var dir in new[]{Environment.SpecialFolder.Startup,Environment.SpecialFolder.DesktopDirectory}){
    string folder=Environment.GetFolderPath(dir);
    if(String.IsNullOrEmpty(folder))continue;
    string link=Path.Combine(folder,"粵聲 YueVoice.lnk");
    if(!File.Exists(link))continue;
    dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
    string exe=shell.CreateShortcut(link).TargetPath;
    if(String.IsNullOrEmpty(exe)||!Path.IsPathRooted(exe)||new Uri(exe).IsUnc||!File.Exists(exe)||Path.GetFileName(exe)!="YueVoice.exe")continue;
    string old=Path.GetDirectoryName(exe);
    if(!File.Exists(Path.Combine(old,"listener.py"))||!File.Exists(Path.Combine(old,"engine.py"))||!File.Exists(Path.Combine(old,@"runtime\pyvenv.cfg")))continue;
    if(FileVersionInfo.GetVersionInfo(exe).ProductName!="粵聲 YueVoice")continue;
    if(MessageBox.Show(L.T("偵測到非預設位置嘅舊版。確認信任並原位更新？\n")+old,Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return false;
    root=old;break;
   }
  }
  if(File.Exists(At("YueVoice.exe"))){
   var info=FileVersionInfo.GetVersionInfo(At("YueVoice.exe"));
   var version=new Version(info.FileMajorPart,info.FileMinorPart,info.FileBuildPart,info.FilePrivatePart);
   var target=typeof(Setup).Assembly.GetName().Version;
   if(version>target){MessageBox.Show(L.T("已安裝較新版本，已取消降級。"));return false;}
   if(version==target&&MessageBox.Show(L.T("已安裝相同版本。要核對及修復現有安裝？"),Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return false;
  }
  return true;
 }
 [STAThread] static void Main(string[] args){
#if TEST
  var t=new Setup();t.root=Path.GetFullPath(args[0]);t.Prepare(false);t.CleanCuda(t.At(@"tools\uv.exe"));
  t.Shortcut(t.At("測試 Desktop"),"desktop");
  if(!File.Exists(t.At("測試 Desktop/YueVoice.lnk")))throw new Exception(t.warnings);
  t.Shortcut(t.At("terms.txt"),"blocked");
  if(!t.warnings.Contains("blocked"))throw new Exception("missing warning");
  Assets.Register();
  if(Assets.Registered()!=t.root||!Assets.Verify("model"))throw new Exception("Registration or model");
  Assets.Unregister();
  Console.WriteLine("PASS");
#else
  bool first;
  using(var mutex=new Mutex(true,@"Local\YueVoiceSetup",out first)){
   if(!first)return;
   Mutex app;
   if(Mutex.TryOpenExisting(@"Local\YueVoiceLocalV1",out app)){
    app.Dispose();MessageBox.Show(L.T("請先右擊通知區粵聲圖示，退出後再安裝。"));return;
   }
   Application.EnableVisualStyles();L.Load(Assets.Registered()??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","YueVoice"));var setup=new Setup();if(!setup.ChooseLocation())return;
   if(MessageBox.Show(L.T("將會安裝或更新至：\n")+setup.root+L.T("\n\n安裝會下載 Python、語音模型及所需元件，包括適用嘅 NVIDIA 或 Microsoft 執行庫，建立桌面及開始功能表捷徑，並登記 Windows 解除安裝。全新安裝會開啟登入啟動，可於更多選項關閉。\n\n繼續安裝？"),"粵聲 YueVoice",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)==DialogResult.OK)Application.Run(setup);
  }
#endif
 }
}
