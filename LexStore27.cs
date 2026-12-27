using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
partial class Dragon {
 internal sealed class LexGroup27{
  public string Id,Name,Detail;
  public int Count;
  public bool Enabled,Recommended;
 }
 static string LexPath27(string file){return Path.Combine(home,"Lex27",file);}
 static string Profile27(string file){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Rime",file);}
 const string Main27="aba_pinyin.dict.yaml",Short27="aba_shortcuts.txt";
 static string[] Active27(){
  string first=File.ReadLines(Profile27(Main27)).FirstOrDefault()??"";
  if(!first.StartsWith("# aba27 "))return new string[0];
  return first.Substring(8).Split(new[]{','},StringSplitOptions.RemoveEmptyEntries);
 }
 static LexGroup27[] ReadLex27(){
  string[] enabled=Active27();
  return File.ReadAllLines(LexPath27("groups.tsv")).Where(l=>l.Length>0).Select(l=>{
   var f=l.Split('\t');
   if(f.Length!=5||!Regex.IsMatch(f[0],"^[a-z0-9_]+$"))throw new InvalidDataException("词库清单格式错误");
   return new LexGroup27{Id=f[0],Name=f[1],Detail=f[2],Count=int.Parse(f[3]),Recommended=f[4]=="1",Enabled=enabled.Contains(f[0])};
  }).ToArray();
 }
 static string Hash27(string file){
  using(var hash=SHA256.Create())using(var f=File.OpenRead(file))return BitConverter.ToString(hash.ComputeHash(f)).Replace("-","");
 }
 static readonly Encoding Plain27=new UTF8Encoding(false);
 static void Replace27(string path,byte[] bytes){
  string stage=path+".aba27.new";
  File.WriteAllBytes(stage,bytes);
  if(File.Exists(path))File.Replace(stage,path,null);else File.Move(stage,path);
 }
 static void Rebuild27(string tool){
  using(var p=Process.Start(new ProcessStartInfo(tool,"/deploy"){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden})){
   if(!p.WaitForExit(150000))throw new TimeoutException("部署超过 150 秒，已恢复源文件。请等小狼毫空闲后重新部署。");
   if(p.ExitCode!=0)throw new IOException("小狼毫部署返回 "+p.ExitCode);
  }
 }
 static void ApplyLex27(string[] enabledIds){
  using(var gate=new Mutex(false,"Local\\AbaLexApply27")){
   try{if(!gate.WaitOne(0))throw new IOException("另一个词库部署正在进行。");}catch(AbandonedMutexException){}
   try{ApplyLocked27(enabledIds);}finally{gate.ReleaseMutex();}
  }
 }
 static void ApplyLocked27(string[] ids){
  var tool=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Rime","weasel-0.18.0","WeaselDeployer.exe");
  if(!File.Exists(tool))throw new FileNotFoundException("找不到小狼毫 0.18.0 部署程序。");
  var chosen=ReadLex27().Where(g=>ids.Contains(g.Id)).ToArray();
  if(chosen.Length!=ids.Length)throw new InvalidDataException("词库选择已变更，请重新打开。");
  string main=Profile27(Main27),abbr=Profile27(Short27),build=Profile27("build\\aba_pinyin.table.bin");
  string state=Profile27("aba_lex27.hash"),back=Path.Combine(home,"LexBackups27");
  string old=Hash27(main)+" "+Hash27(abbr);
  string expected=File.Exists(state)?File.ReadAllText(state).Trim():Hash27(Path.Combine(home,"Rime25",Main27))+" "+Hash27(Path.Combine(home,"Rime25",Short27));
  if(expected!=old)throw new IOException("发现外部修改的词库，未覆盖。请先核对 Rime 目录中的龙窝主词典和简码表。");
  Directory.CreateDirectory(back);
  string stamp=DateTime.UtcNow.Ticks.ToString();
  var dict=new StringBuilder(12500000);var shortcuts=new StringBuilder("# coding: utf-8\n# Dragon shortcut groups "+stamp+"\n");
  dict.AppendLine("# aba27 "+String.Join(",",chosen.Select(g=>g.Id))).AppendLine("# Sources and licenses: Lex27/SOURCES.md");
  dict.Append("---\nname: aba_pinyin\nversion: '27.").Append(stamp).Append("'\nsort: by_weight\n...\n");
  dict.Append(File.ReadAllText(LexPath27("core.tsv")));
  foreach(var g in chosen){
   string file=g.Id=="titles"?Path.Combine(home,"Lex28","terms.tsv"):LexPath27(g.Id+".tsv");
   var data=File.ReadAllText(file);
   if(data.Count(c=>c=='\n')!=g.Count)throw new InvalidDataException(g.Name+" 数据不完整，已取消。");
   (g.Id.StartsWith("key_")?shortcuts:dict).Append(data);
   if(g.Id=="titles"){
    // Keep distinctive long title abbreviations ahead of previously learned split phrases.
    var seen=new HashSet<string>();
    foreach(string line in data.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries)){
     var fields=line.TrimEnd('\r').Split('\t');var syll=fields[1].Split(' ');
     for(int split=0;split<=syll.Length;split++){
      if(syll.Length<5 && (split!=0||fields[0]!="终末地"))continue;
      foreach(bool reverse in new[]{false,true}){
       if(reverse&&syll.Length<5)continue;
       string code=String.Concat(syll.Select((v,i)=>(reverse?i>=split:i<split)?v.Substring(0,1):v));
       if(seen.Add(code))shortcuts.AppendLine(fields[0]+"\t"+code+"\t"+fields[2]);
      }
     }
    }
   }
  }
  var before=File.ReadAllBytes(main);var beforeKeys=File.ReadAllBytes(abbr);
  string slot=File.Exists(Path.Combine(back,"original.dict.yaml"))?"previous":"original";
  Replace27(Path.Combine(back,slot+".dict.yaml"),before);
  Replace27(Path.Combine(back,slot+".txt"),beforeKeys);
  DateTime oldBuild=File.GetLastWriteTimeUtc(build);
  try{
   // Rime compares source mtimes at second granularity.
   while((DateTime.UtcNow-oldBuild).TotalMilliseconds<1150&&oldBuild<=DateTime.UtcNow)Thread.Sleep(120);
   Replace27(abbr,Plain27.GetBytes(shortcuts.ToString()));
   Replace27(main,Plain27.GetBytes(dict.ToString()));
   Rebuild27(tool);
   if(!File.Exists(build)||File.GetLastWriteTimeUtc(build)<=oldBuild||new FileInfo(build).Length<10000000)
    throw new IOException("小狼毫没有更新龙窝词典。");
   Replace27(state,Plain27.GetBytes(Hash27(main)+" "+Hash27(abbr)));
  }catch(Exception ex){
   Replace27(main,before);Replace27(abbr,beforeKeys);
   if(!(ex is TimeoutException)){
    try{Thread.Sleep(1100);File.SetLastWriteTimeUtc(main,DateTime.UtcNow);Rebuild27(tool);}
    catch{throw new IOException("已恢复原词库源文件，重新部署仍失败。请在小狼毫菜单重新部署。");}
   }
   throw new IOException("未保存改动。"+ex.Message);
  }
 }
}
