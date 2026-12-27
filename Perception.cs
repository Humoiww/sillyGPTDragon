using System;
using System.Windows;
using System.Runtime.InteropServices;
using F=System.Windows.Forms;
partial class Dragon{
 [StructLayout(LayoutKind.Sequential)]struct RecentInput { public uint cbSize,tick; }
 [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref RecentInput info);
 int taskScene,activityKind,idleSpan,inputBursts,mouseBursts;
 uint previousInput;
 System.Drawing.Point previousPointer;
 IntPtr foregroundScene;
 DateTime switchedAt,returnedAt,calmAfter,draggedAt,autoUntil;
 bool away,automatic,contact;
 DateTime typingAt;
 string sceneNote="刚到桌面";
 static string[] sceneTitles={"其他应用","开发工具","浏览网页","文档","文件管理","影音","聊天"};
 static string[] motionTitles={"观察中","鼠标活跃","可能在输入","暂时离开","在拖动窗口","刚刚回来"};
 int AppKind(int pid){
  try{
   using(var p=System.Diagnostics.Process.GetProcessById(pid)){
    switch(p.ProcessName.ToLowerInvariant()){
     case "code":case "codex":case "chatgpt":case "antigravity":case "windowsterminal":case "devenv":case "powershell":case "cursor":case "pycharm64":return 1;
     case "chrome":case "msedge":case "firefox":case "brave":return 2;
     case "notepad":case "winword":case "powerpnt":case "excel":case "wps":case "obsidian":return 3;
     case "explorer":return 4;
     case "vlc":case "spotify":case "potplayermini64":return 5;
     case "weixin":case "wechat":case "qq":case "discord":case "telegram":return 6;
    }
   }
  }catch{}
  return 0;
 }
 void Rethink(string reason,bool brake){
  sceneNote=reason;
  if(brake&&automatic){
   watching=false;pendingLine=null;StopAct();pic.RenderTransform=flip;Mode(y<Ground-3?5:0,100);
   automatic=false;autoUntil=DateTime.MinValue;
  }
  if(prefs.Brain&&wild&&!pause&&!closing)ChangePlan(reason);
  RememberEvent("改主意 · "+reason);
 }
 void LiveSense(){
  var now=DateTime.UtcNow;
  var info=new RecentInput{cbSize=8};
  if(!GetLastInputInfo(ref info))return;
  var pt=F.Cursor.Position;
  bool pointer=pt!=previousPointer,changed=previousInput!=0&&info.tick!=previousInput;
  previousPointer=pt;previousInput=info.tick;
  idleSpan=(int)Math.Min(3600u,unchecked((uint)Environment.TickCount-info.tick)/1000);
  bool down=F.Control.MouseButtons!=F.MouseButtons.None;
  inputBursts=changed&&!pointer&&!down?Math.Min(6,inputBursts+1):Math.Max(0,inputBursts-1);
  mouseBursts=pointer?Math.Min(6,mouseBursts+1):Math.Max(0,mouseBursts-1);
  var h=GetForegroundWindow();int pid;uint tid=GetWindowThreadProcessId(h,out pid);
  bool external=pid!=self&&pid>4&&h!=IntPtr.Zero;
  bool switched=external&&foregroundScene!=IntPtr.Zero&&foregroundScene!=h;
  if(external&&foregroundScene!=h){
   foregroundScene=h;taskScene=AppKind(pid);if(switched)switchedAt=now;
  }
  if(external&&down&&pointer&&PlayApi.Busy(tid))draggedAt=now;
  bool back=away&&idleSpan<4;
  if(back)returnedAt=now;
  int previous=activityKind;
  activityKind=idleSpan>=75?3:(now-draggedAt).TotalSeconds<2?4:inputBursts>=2?2:(now-returnedAt).TotalSeconds<9?5:mouseBursts>=2?1:0;
  if(activityKind==2||activityKind==4)calmAfter=now.AddSeconds(6);
  bool left=!away&&activityKind==3;
  away=activityKind==3;
  if(left||back)PersonaEvent(left?"away":"back");
  if(CheckTug21())return;
  if(DetectTakeover()){
   PersonaEvent("takeover");avoidMoveUntil=now.AddMinutes(5);restoredCount++;
   Rethink("你自己调了窗位",true);
   if(prefs.Reflex&&prefs.Bubbles)Say("好嘛，不跟你抢窗框了。");
   nextReflex=now.AddSeconds(16);return;
  }
  if(back||left){
   bool home=Acting&&IsNest23(ac.action);
   Rethink(back?"你回来了":"等你回来",!home);
   if(home){
    if(back&&automatic&&ac.tick<ac.entry+ac.length)wake23=true;
    return;
   }
   if(left&&prefs.Reflex&&den21.Shown)due23=Math.Min(due23,time16.Elapsed.TotalSeconds+3);
   if(NightReturn21(back))return;
   if(back&&prefs.Reflex&&prefs.Bubbles)Say("刚刚我有乖乖看家！");
   if(left&&prefs.Reflex)Mode(3,900);
  }else if(switched)Rethink("切换到"+sceneTitles[taskScene],!(Acting&&IsNest23(ac.action)));
  else if(activityKind==4&&previous!=4)Rethink("窗口正在移动",!(Acting&&ac.action=="perch"));
  else if(activityKind==2&&previous!=2&&((now-typingAt).TotalSeconds>18||Acting&&ac.moving)){typingAt=now;Rethink("好像在输入，先不搬了",Acting&&ac.moving);}
  else if(!contact&&pointer&&pic.IsMouseOver&&!down&&HasPlan&&now>protectedUntil)Rethink("你在看我吗",false);
  contact=pic.IsMouseOver;
 }
 string SceneStatus(){
  return sceneTitles[taskScene]+" · "+motionTitles[activityKind]+"    "+sceneNote+"\n"+PlanSummary;
 }
}