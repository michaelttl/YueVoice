using System;
using System.IO;
using System.Collections.Generic;

internal sealed class LoginShortcut {
 readonly string folder, exe;
 internal LoginShortcut(string target) : this(target,Environment.GetFolderPath(Environment.SpecialFolder.Startup)) {}
 internal LoginShortcut(string target,string directory){
  exe=Path.GetFullPath(target);
  folder=directory;
 }
 List<string> Owned(){
  if(String.IsNullOrWhiteSpace(folder))throw new IOException(L.T("找不到 Windows 啟動資料夾。"));
  var result=new List<string>();
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  foreach(string name in new[]{"YueVoice.lnk","粵聲 YueVoice.lnk"}){
   string path=Path.Combine(folder,name);
   if(File.Exists(path)&&String.Equals((string)shell.CreateShortcut(path).TargetPath,exe,StringComparison.OrdinalIgnoreCase))result.Add(path);
  }
  return result;
 }
 internal bool Enabled {get{return Owned().Count>0;}}
 internal void Set(bool enable){
  var existing=Owned();
  if(!enable){
   foreach(string path in existing)File.Delete(path);
  }else if(existing.Count==0){
   Directory.CreateDirectory(folder);
   string path=Path.Combine(folder,"YueVoice.lnk");
   if(File.Exists(path))throw new IOException(L.T("已有同名捷徑指向另一個程式。"));
   dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   dynamic link=shell.CreateShortcut(path);
   link.TargetPath=exe;link.WorkingDirectory=Path.GetDirectoryName(exe);link.Save();
  }
  if(Enabled!=enable)throw new IOException(L.T("未能儲存登入啟動設定。"));
 }
}
