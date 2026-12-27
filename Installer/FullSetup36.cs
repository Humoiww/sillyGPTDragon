using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
[assembly:AssemblyTitle("阿巴龙 Full")]
[assembly:AssemblyVersion("36.0.0.0")]
static class FullSetup {
 const string title="阿巴龙 V36 Full";
 static string Hash(Stream s){using(var h=SHA256.Create())return Convert.ToBase64String(h.ComputeHash(s));}
 static bool Same(ZipArchiveEntry e,string path){
  if(!File.Exists(path))return false;
  using(var a=e.Open())using(var b=File.OpenRead(path))return Hash(a)==Hash(b);
 }
 static int Config(string folder,string mode){
  string host=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
  var start=new ProcessStartInfo(host,"-NoProfile -ExecutionPolicy RemoteSigned -File \""+Path.Combine(folder,"Setup.ps1")+"\" -Mode "+mode){
   UseShellExecute=false,WorkingDirectory=folder,CreateNoWindow=mode!="Install",RedirectStandardOutput=mode!="Install",RedirectStandardError=mode!="Install"};
  // Resolve Windows PowerShell's built-in modules even when launched from pwsh 7.
  start.EnvironmentVariables["PSModulePath"]=Path.Combine(Path.GetDirectoryName(host),"Modules");
  using(var p=Process.Start(start)){
   if(mode!="Install"){
    string result=p.StandardOutput.ReadToEnd()+p.StandardError.ReadToEnd();
    File.WriteAllText(Path.Combine(folder,mode+".log"),result);
   }
   p.WaitForExit();return p.ExitCode;
  }
 }
 static void Shortcut(string folder){
  string link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"阿巴龙 Full.lnk");
  if(File.Exists(link))return;
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
  dynamic item=shell.CreateShortcut(link);
  item.TargetPath=Path.Combine(folder,@"Pet\Dragon.exe");item.WorkingDirectory=Path.Combine(folder,"Pet");
  item.Description=title;item.Save();Marshal.FinalReleaseComObject((object)item);Marshal.FinalReleaseComObject((object)shell);
 }
 [STAThread] static int Main(string[] args){
  bool trial=args.Length==1&&args[0]=="--trial";
  string folder=trial?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Full验证-"+Guid.NewGuid().ToString("N").Substring(0,8)):
   Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\AbaDragonFull");
  try{
   if(!trial&&MessageBox.Show("安装桌宠、龙窝拼音及全部本地模型到\n"+folder+
    "\n\n将在开始菜单添加阿巴龙 Full。小狼毫安装和配置替换会单独确认。\n开机自启动默认关闭，可在托盘菜单勾选。",title,MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return 0;
   bool existing=Directory.Exists(folder);
   string stage=existing?folder:folder+".stage-"+Guid.NewGuid().ToString("N");
   Directory.CreateDirectory(stage);
   using(var data=Assembly.GetExecutingAssembly().GetManifestResourceStream("FullPayload"))
   using(var zip=new ZipArchive(data,ZipArchiveMode.Read)){
    foreach(var e in zip.Entries){
     string path=Path.GetFullPath(Path.Combine(stage,e.FullName));
     if(!path.StartsWith(stage+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new IOException("非法路径");
     if(existing){
      if(e.FullName=="Pet/aba-settings.json"||e.FullName=="Pet/Lex24.off")continue;
      if(!Same(e,path))throw new IOException("安装目录已有其他版本或文件被更改，已停止以保留原文件。\n"+path);
     }else{
      Directory.CreateDirectory(Path.GetDirectoryName(path));
      if(e.Name!="")e.ExtractToFile(path);
     }
    }
   }
   if(Config(stage,"Check")!=0)throw new IOException("文件校验或 PowerShell 运行失败，请检查系统策略和文件完整性。");
   if(!existing)Directory.Move(stage,folder);
   if(trial)return Config(folder,"Trial");
   string note="桌宠可从开始菜单的「阿巴龙 Full」打开。";
   try{Shortcut(folder);}catch{note="未能创建开始菜单快捷方式，请使用安装目录里的 2-Dragon.cmd。";}
   int code=Config(folder,"Install");
   string status=code==0?"如已完成拼音部署，请按 Win + 空格选择小狼毫。":"拼音部署未完成，请检查小狼毫版本和目录。";
   if(MessageBox.Show(note+"\n"+status+"\n可在安装目录运行 1-Install.cmd 重试。\n"+folder+"\n\n现在启动阿巴龙吗？",title,MessageBoxButtons.YesNo,MessageBoxIcon.Information)==DialogResult.Yes)
    Process.Start(new ProcessStartInfo(Path.Combine(folder,@"Pet\Dragon.exe")){WorkingDirectory=Path.Combine(folder,"Pet")});
   return code;
  }catch(Exception ex){
   if(trial)File.WriteAllText(folder+"-error.txt",ex.ToString());
   else MessageBox.Show(ex.Message,title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
   return 1;
  }
 }
}