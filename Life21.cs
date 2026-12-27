using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Web.Script.Serialization;
using F=System.Windows.Forms;
partial class Dragon {
 [DllImport("user32.dll")]static extern uint GetClipboardSequenceNumber();
 [DllImport("user32.dll")]static extern bool IsClipboardFormatAvailable(uint format);
 uint clip21;
 double paperReady21,expires21,lastSample21,nextSave21,nightAt21,napUntil21;
 bool prowled21;
 public class Day21 {
  public string Date;
  public Dictionary<string,int> Seconds=new Dictionary<string,int>();
  public int Idle,Switches;
  public bool Given;
 }
 Day21 today21;
 string lastApp21="";
 int lastPid21;
 string DayFile21(){return Path.Combine(home,"Daybook","day-"+today21.Date+".json");}
 void OpenDay21(string date){
  today21=new Day21{Date=date};
  try{
   if(File.Exists(DayFile21())){
    var saved=new JavaScriptSerializer().Deserialize<Day21>(File.ReadAllText(DayFile21()));
    if(saved!=null&&saved.Date==date&&saved.Seconds!=null)today21=saved;
   }
  }catch{}
  lastPid21=0;lastApp21="";
 }
 void InitLife21(){
  clip21=GetClipboardSequenceNumber();OpenDay21(DateTime.Now.ToString("yyyyMMdd"));
  lastSample21=time16.Elapsed.TotalSeconds;nextSave21=lastSample21+30;
 }
 void SaveDay21(){
  if(today21==null||today21.Seconds.Count==0&&today21.Idle==0)return;
  try{
   string path=DayFile21();Directory.CreateDirectory(Path.GetDirectoryName(path));
   File.WriteAllText(path,new JavaScriptSerializer().Serialize(today21));
  }catch{if(FieldRun)Field("daybook save unavailable");}
 }
 string App21(int pid){
  try{
   using(var p=System.Diagnostics.Process.GetProcessById(pid)){
    switch(p.ProcessName.ToLowerInvariant()){
     case "codex":return "Codex";case "chatgpt":return "ChatGPT";
     case "code":return "VS Code";case "devenv":return "Visual Studio";
     case "blender":return "Blender";case "chrome":return "Chrome";case "msedge":return "Edge";
     case "firefox":return "Firefox";case "explorer":return "文件管理";case "notepad":return "记事本";
     case "winword":return "Word";case "excel":return "Excel";case "powerpnt":return "PowerPoint";
     case "qq":case "wechat":case "weixin":case "telegram":case "discord":return "聊天";
     case "vlc":case "potplayermini64":case "spotify":return "影音";
     case "powershell":case "pwsh":case "windowsterminal":return "终端";
    }
   }
  }catch{}
  return "其他应用";
 }
 static string Duration21(int seconds){
  return seconds>=3600?seconds/3600+"时"+seconds%3600/60+"分":seconds>=60?seconds/60+"分"+seconds%60+"秒":seconds+"秒";
 }
 string Summary21(){
  if(today21==null||today21.Seconds.Count==0)return "今天还没有前台活动记录。只在桌宠运行且统计开启时计时。";
  var apps=today21.Seconds;
  int fun=apps.Where(p=>p.Key=="聊天"||p.Key=="影音").Sum(p=>p.Value);
  return "桌面考古  ·  "+today21.Date+"\n前台活动 "+Duration21(apps.Values.Sum())+"    暂离 "+Duration21(today21.Idle)+"    切换 "+today21.Switches+" 次\n\n"
   +String.Join("\n",apps.OrderByDescending(p=>p.Value).Take(6).Select(p=>p.Key+"    "+Duration21(p.Value)))
   +"\n\n影音与聊天合计 "+Duration21(fun)+"。摸鱼嫌疑仅供吐槽，浏览器不计入。\n只统计运行期间的前台应用，连续 75 秒无输入后计作暂离。";
 }
 void SampleDay21(){
  double now=time16.Elapsed.TotalSeconds;
  int delta=(int)Clamp(Math.Round(now-lastSample21),0,2);lastSample21=now;
  var local=DateTime.Now;string date=local.ToString("yyyyMMdd");
  if(today21==null||today21.Date!=date){SaveDay21();OpenDay21(date);}
  uint seq=GetClipboardSequenceNumber();
  if(seq!=clip21){
   clip21=seq;expires21=0;
   if(seq!=0&&prefs.Paper21&&wild&&!pause&&!away&&!AnyDeskPanel()&&now>paperReady21&&
    WindowState==WindowState.Normal&&IsClipboardFormatAvailable(13)&&VisionUnlocked())expires21=now+7;
  }
  if(!prefs.Daily21||pause||delta==0)return;
  var info=new RecentInput{cbSize=8};
  if(!GetLastInputInfo(ref info))return;
  if(unchecked((uint)Environment.TickCount-info.tick)>=75000||!VisionUnlocked())today21.Idle+=delta;
  else{
   int pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
   if(pid>4&&pid!=self){
    if(lastPid21!=pid){if(lastPid21!=0)today21.Switches++;lastPid21=pid;lastApp21=App21(pid);}
    int n;today21.Seconds.TryGetValue(lastApp21,out n);today21.Seconds[lastApp21]=n+delta;
   }
  }
  if(now>nextSave21){SaveDay21();nextSave21=now+30;}
  if(!today21.Given&&local.Hour>=21&&wild&&prefs.Bubbles&&!Acting&&!away&&!busy&&!AnyDeskPanel()&&
    !(deskRunning&&ds.Cycle==0)&&WindowState==WindowState.Normal&&today21.Seconds.Values.Sum()>=300&&pinned<=DateTime.Now&&DateTime.UtcNow>invitationUntil){
   var top=today21.Seconds.OrderByDescending(p=>p.Value).First();
   Quip19("今日常驻 "+top.Key+" "+Duration21(top.Value)+"，发 /日报 查账。");today21.Given=true;SaveDay21();
  }
 }
 bool NightReturn21(bool back){
  if(!back||!prowled21)return false;
  prowled21=false;napUntil21=time16.Elapsed.TotalSeconds+5;
  Mode(3,157);autoUntil=DateTime.UtcNow.AddSeconds(5);
  Quip19("呼……我一直在睡觉呀。");Field("pretend asleep");return true;
 }
 bool DoLife21(){
  double now=time16.Elapsed.TotalSeconds;
  if(now<napUntil21)return true;
  if(away&&prefs.Night21&&(DateTime.Now.Hour>=22||DateTime.Now.Hour<6)&&idleSpan>=85&&
    now>=nightAt21&&!Acting&&!watching&&!HasPlan&&!Thinking&&VisionUnlocked()){
   nightAt21=now+155;prowled21=true;
   return DispatchAction("sneak",IntPtr.Zero,"趁没人，去看看……","夜游");
  }
  if(!away&&now<expires21&&prefs.Paper21&&!Acting&&!watching&&!Thinking&&!HasPlan&&
    DateTime.UtcNow>=protectedUntil&&F.Control.MouseButtons==F.MouseButtons.None){
   paperReady21=now+42;expires21=0;
   return DispatchAction("paper",IntPtr.Zero,"借我折个纸飞机！","纸条");
  }
  return false;
 }
 Border note21;
 RotateTransform flutter21;
 void SetupLife21(AcrobatRun a){
  a.entry=0;a.length=a.action=="paper"?154:314;
  a.dx=Clamp(a.launch.X-a.side*size*2.55,area.Left+size*.53,area.Right-size*.53);
  if(a.action!="paper")return;
  flutter21=new RotateTransform();
  var lines=new StackPanel();
  for(int i=0;i<3;i++)lines.Children.Add(new Border{Background=Paint(i==0?"#B35C74":"#BC9F85"),Height=2,Width=size*(i==2?.107:.158),Margin=new Thickness(0,2,0,1)});
  note21=new Border{Background=Paint("#FFF1BC"),BorderBrush=Paint("#9F7059"),BorderThickness=new Thickness(1.35),
   CornerRadius=new CornerRadius(2,2,7,3),Width=size*.242,Height=Math.Max(22,size*.155),Child=lines,Padding=new Thickness(1,3,1,1),
   RenderTransformOrigin=new Point(.5,0),RenderTransform=flutter21,IsHitTestVisible=false};
  stage.Children.Add(note21);
 }
 void ClearLife21(){
  if(note21!=null){stage.Children.Remove(note21);note21=null;flutter21=null;}
 }
 bool LifeStep21(AcrobatRun a,double mx,double my,bool pressed){
  int j=++a.tick;double f=(double)j/a.length;
  if(f>=1){Field("finished "+a.action);StartGlide(a);return true;}
  var p=a.launch;double env=EaseAct(j/17.0)*EaseAct((a.length-j)/22.0);
  bool paper=a.action=="paper";
  int anim=2;
  if(paper){
   p.X=MixAct(a.launch.X,a.dx,EaseAct(f*1.6))+.38*size*env*Math.Sin(f*11);
   p.Y=MixAct(a.launch.Y,Ground+size*.5,EaseAct(f*3))-size*env*(.47+.34*Math.Sin(f*17));
   if(Math.Abs(mx-p.X)+Math.Abs(my-p.Y)<size*.58&&!pressed&&j>24&&a.caught==0){
    a.caught=1;Quip19("纸条归你，别揪尾巴！");Pop();a.tick=Math.Max(a.tick,a.length-26);
   }
   look19=env*.27*Math.Sin(f*11);
   Canvas.SetLeft(note21,Width*.5-note21.Width*.5+size*look19*.18);
   Canvas.SetTop(note21,52+size*.525);
   flutter21.Angle=env*(a.side*-17+Math.Sin(j*.51)*12);
   note21.Opacity=env;
  }else{
   double u=EaseAct(f*1.47);
   p.X=MixAct(a.launch.X,Clamp(a.launch.X-a.side*.59*area.Width,area.Left+size*.55,area.Right-size*.55),u);
   p.Y=MixAct(a.launch.Y,Ground+size*.5,EaseAct(f*3))-env*size*(.47+.35*Math.Sin(f*13));
   look19=.47*Math.Sin(f*27)*env;
   if(f>.73){p.Y=MixAct(p.Y,Ground+size*.5,EaseAct((f-.73)/.1));anim=f>.82?3:2;}
  }
  AcRender(p,0,anim);return true;
 }
}