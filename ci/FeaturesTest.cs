using System;
using System.Linq;
using System.IO;
using System.Reflection;

class FeatureTests {
 static readonly Assembly app=Assembly.LoadFrom(Path.GetFullPath("dist/YueVoice.exe"));
 const BindingFlags internals=BindingFlags.Static|BindingFlags.NonPublic;
 static void Require(bool value){if(!value)throw new Exception("Feature test failed");}
 static void Main(){
  var language=app.GetType("L");
  var index=language.GetField("Index",internals);
  var translate=language.GetMethod("T",internals);
  foreach(var values in new[]{new[]{"錄音","录音","Recording"},new[]{"安裝粵聲","安装粤声","Install YueVoice"},new[]{"解除安裝","卸载","Uninstall"}})
   for(int n=0;n<3;n++){
    index.SetValue(null,n);
    Require((string)translate.Invoke(null,new object[]{values[0]})==values[n]);
   }
  var held=typeof(Voice).GetMethod("Held",internals);
  foreach(int n in Enumerable.Range(0,70).Where(v=>v!=25)){
   int key=n<44?112+n%11:65+n-44;
   var down=new System.Collections.Generic.List<int>{key};
   if((n>=11&&n<=21)||n>=33)down.Add(17);
   if((n>=22&&n<=32)||n>=44)down.Add(18);
   if(n>=33&&n<44)down.Add(16);
   foreach(int missing in down.Concat(new[]{-1})){
    Func<int,bool> active=k=>down.Contains(k)&&k!=missing;
    Require((bool)held.Invoke(null,new object[]{n,active})==(missing==-1));
   }
  }
  string file=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
  try{
   var profile=new Voice.Backup{Schema=1,Mode="formal",Terms="GitHub 會議",Key=7,Sleep=5,Language=2,Hold=true,Delivery=2,
    Replacements=new Voice.Rules{Enabled=true,Rows=new[]{new[]{"git hub","GitHub"}}}};
   profile.Check();
   typeof(Voice).GetMethod("WriteJson",internals).MakeGenericMethod(typeof(Voice.Backup)).Invoke(null,new object[]{file,profile});
   var loaded=(Voice.Backup)typeof(Voice).GetMethod("ReadJson",internals).MakeGenericMethod(typeof(Voice.Backup)).Invoke(null,new object[]{file});
   loaded.Check();
   Require(loaded.Terms==profile.Terms&&loaded.Hold&&loaded.Delivery==2&&loaded.Replacements.Rows[0][1]=="GitHub");
   loaded.Key=25;
   try{loaded.Check();throw new Exception("Blocked key accepted");}catch(InvalidDataException){}
   loaded.Replacements.Rows=new[]{new[]{"Git","A"},new[]{"git","B"}};
   try{loaded.Replacements.Check();throw new Exception("Duplicate rule accepted");}catch(InvalidDataException){}
  }finally{if(File.Exists(file))File.Delete(file);}
  Console.WriteLine("PASS: locales, all 69 shortcut combinations and release orders, JSON round trip and invalid data");
 }
}
