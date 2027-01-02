using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Windows.Forms;

internal static class Assets {
 internal const string Version="1.7.0", Repo="https://github.com/michaelttl/YueVoice";
#if TEST
 internal const string Key=@"Software\YueVoice-Installer-Test-170";
#else
 internal const string Key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\YueVoice";
#endif
 internal static readonly string[] Files=("YueVoice.exe Uninstall.exe engine.py listener.py editor.py inventory.py README.md LICENSE THIRD_PARTY_NOTICES.md PRIVACY.md DISCLAIMER.md CHANGELOG.md model.sha256 ai.sha256 requirements.txt cuda.txt").Split(' ');
 internal static readonly string[] Settings="output-mode.txt sleep-minutes.txt device.txt preferences.ini".Split(' ');
 internal static readonly string[] Temp="uv.zip uv.zip.part vc.exe vc.exe.part ai/llama.zip ai/llama.zip.part ai/model.gguf.part".Split(' ');
 internal static string Root=AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
 internal static string PathOf(string rel,HashSet<string> checkedDirs=null){
  if(String.IsNullOrWhiteSpace(rel)||rel.Contains(":")||Path.IsPathRooted(rel))throw new IOException(L.T("無效路徑"));
  string p=Root;
  var split=rel.Split('/','\\');
  int index=0;
  foreach(string part in split){
   if(part.Length==0||part=="."||part==".."||part.EndsWith(".")||part.Trim()!=part)throw new IOException(L.T("無效路徑"));
   p=Path.Combine(p,part);
   bool parent=++index<split.Length;
   if(parent&&checkedDirs!=null&&checkedDirs.Contains(p))continue;
   try{
    if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new IOException(L.T("略過連結 ")+rel);
    if(parent&&checkedDirs!=null)checkedDirs.Add(p);
   }catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
  }
  return p;
 }
 internal static string[] Names(string group){
  if(group=="cache")return Temp.Concat(Names("model").Select(n=>n+".part")).ToArray();
  if(group=="ai")return Checks("ai").Keys.Concat(new[]{"ai/ready-v1","ai/llama.zip","ai/llama.zip.part","ai/model.gguf.part"}).ToArray();
  if(group=="model")return Checks(group).Keys.ToArray();
  if(group=="core")return Files.Concat(new[]{"engine.status","owned.txt","tools/uv.exe","tools/uvw.exe","tools/uvx.exe"}).ToArray();
  var items=new List<string>();
  if(File.Exists(PathOf("owned.txt")))foreach(string rel in File.ReadLines(PathOf("owned.txt"))){
   bool cuda=rel.StartsWith("runtime/Lib/site-packages/nvidia",StringComparison.OrdinalIgnoreCase);
   if((group=="cuda")==cuda&&(rel.StartsWith("runtime/")||rel.StartsWith("python/")||rel.StartsWith("__pycache__/")))items.Add(rel);
  }
  return items.ToArray();
 }
 internal static Dictionary<string,string> Checks(string group){
  var d=new Dictionary<string,string>();
  foreach(string line in File.ReadLines(PathOf(group+".sha256"))){
   if(String.IsNullOrWhiteSpace(line))continue;
   var name=line.Substring(64).Trim();
   d.Add(group+"/"+name,line.Substring(0,64).ToUpperInvariant());
  }
  return d;
 }
 internal static string Hash(string path){
  using(var h=SHA256.Create())using(var f=File.OpenRead(path))return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");
 }
 internal static bool Verify(string group){
  var c=Checks(group);return c.Count>0&&c.All(k=>File.Exists(PathOf(k.Key))&&Hash(PathOf(k.Key))==k.Value);
 }
 internal static long Size(IEnumerable<string> files){
  long total=0;
  var visited=new HashSet<string>();
  foreach(string name in files.Distinct(StringComparer.OrdinalIgnoreCase))try{
   var info=new FileInfo(PathOf(name,visited));if(info.Exists)total+=info.Length;
  }catch(IOException){}
  return total;
 }
 internal static string Format(long bytes){
  return bytes>=1073741824 ? (bytes/1073741824.0).ToString("0.00")+" GiB":(bytes/1048576.0).ToString("0.0")+" MiB";
 }
 internal static void RemovePythonAlias(){
  const string alias="python/cpython-3.10-windows-x86_64-none";
  var python=PathOf("python");
  var link=Path.Combine(python,Path.GetFileName(alias));
  if(Directory.Exists(link)&&(File.GetAttributes(link)&FileAttributes.ReparsePoint)!=0&&
     Names("runtime").Any(n=>n.StartsWith("python/cpython-3.10.")&&n.EndsWith("/python.exe")))
    Directory.Delete(link,false);
  var temp=PathOf("python/.temp");
  if(Directory.Exists(temp)&&!Directory.EnumerateFileSystemEntries(temp).Any())Directory.Delete(temp);
 }
 internal static void Remove(IEnumerable<string> names){
  var dirs=new HashSet<string>();
  foreach(string name in names.Distinct(StringComparer.OrdinalIgnoreCase)){
   string p=PathOf(name);
   if(File.Exists(p))File.Delete(p);
   for(string dir=Path.GetDirectoryName(p);dir!=Root;dir=Path.GetDirectoryName(dir))dirs.Add(dir);
  }
  foreach(string dir in dirs.OrderByDescending(x=>x.Length))try{
   if(Directory.Exists(dir)&&!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir);
  }catch(IOException){}
 }
 internal static IEnumerable<string> All(){
  return new[]{"runtime","cuda","cache","model","ai","core"}.SelectMany(Names).Concat(Settings).Concat(new[]{"terms.txt","rules.json"});
 }
 internal static string Registered(){
  using(var key=Registry.CurrentUser.OpenSubKey(Key))return key==null?null:key.GetValue("InstallLocation") as string;
 }
 internal static void Register(){
  string exe=PathOf("YueVoice.exe");
  long size=Size(All());
  using(var k=Registry.CurrentUser.CreateSubKey(Key)){
   k.SetValue("DisplayName","粵聲 YueVoice");k.SetValue("DisplayVersion",Version);
   k.SetValue("Publisher","michaelttl");k.SetValue("InstallDate",DateTime.Now.ToString("yyyyMMdd"));
   k.SetValue("InstallLocation",Root);k.SetValue("DisplayIcon","\""+exe+"\",0");
   k.SetValue("UninstallString","\""+PathOf("Uninstall.exe")+"\"");
   k.SetValue("URLInfoAbout",Repo);k.SetValue("EstimatedSize",(int)(size/1024));
   k.SetValue("NoModify",1);k.SetValue("NoRepair",1);
  }
 }
 internal static void UpdateSize(long size){
  if(Registered()!=Root)return;
  using(var key=Registry.CurrentUser.OpenSubKey(Key,true))if(key!=null)key.SetValue("EstimatedSize",(int)(size/1024));
 }
 internal static void Unregister(){
  if(String.Equals(Registered(),Root,StringComparison.OrdinalIgnoreCase))Registry.CurrentUser.DeleteSubKey(Key,false);
 }
 internal static bool Running(string id){
  System.Threading.Mutex m;
  if(!System.Threading.Mutex.TryOpenExisting(id,out m))return false;
  m.Dispose();return true;
 }
}
