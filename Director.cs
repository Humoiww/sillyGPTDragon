using System.Windows.Controls.Primitives;
using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Controls;
using System.Linq;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using F=System.Windows.Forms;

partial class Dragon{
 const int rescueId=0x4A42;
 [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterHotKey(IntPtr window,int id,uint mods,uint vk);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr window,int id);
 bool emergencyKey,directorReady,watching;
 IntPtr ourHandle,observed,plannedTarget,sticky;
 Rect seen;
 DateTime timeStill=DateTime.UtcNow,changedAt=DateTime.MinValue,touched=DateTime.MinValue,nextReflex,protectedUntil,lookUntil,avoidMoveUntil;
 int restoredCount,prevAct;
 string lastIntent="等待第一次观察",pendingLine;
 TextBlock brainReadout;
 static readonly string[] planNames={"","climb","haul","nudge","peek","perch","orbit","nap","watch","roll","sneeze","rest","hide","bat","chase","heart","dizzy","pounce","parkour","stardust","faint","den","paper","sneak","bounce","nestnap","nestwatch","nesttidy","nestdash","nestloop"};
 static readonly string[] planLabels={"","爬窗","搬走窗口","顶一下","探头","搭便车","绕窗飞行","睡觉","观察鼠标","翻滚","打喷嚏","休息","屏边藏猫猫","倒挂秋千","追捕鼠标","星尘画心","晕头转向","扑向箭头","窗台跑酷","星星龙息","装死偷看","回窝寻宝","叼纸条","夜游装睡","四边弹跳","钻窝补眠","探头放哨","踩软垫","弹射出窝","折返查宝"};
 readonly string[] banter={"","右边这条缝正好能爬。","借我搬走一小会儿！","这块玻璃有点弹性。","你看不见我的，对吧？","搭个顺风车！","巡逻一圈就回来。","再眯五分钟……","我盯上你的箭头了。","看我转一圈！","阿……阿嚏！","我就在这里歇会儿。","这儿应该看不见我吧……","换个角度看你。","小箭头，站住！","送你一颗刚捡到的星星。","怎么有三个你……","不许跑！","借几个窗台落脚！","深呼吸……噗！","本龙已下线。","我把宝贝藏哪了？","缴获小纸条一张！","嘘，我去巡逻。","接住我，接住我！","先把翅膀收好……","我看看谁在门口。","这边还不够软！","三、二、一……","等等，我是不是忘了什么？"};
 string KeyText(){return emergencyKey?"Ctrl + Alt + F10  立即停手并复原":"右键白龙可停手并复原";}
 void InitDirector(){
  link25=new NestLink25();directorReady=true;ourHandle=new WindowInteropHelper(this).Handle;
  HwndSource.FromHwnd(ourHandle).AddHook(RescueHook);
  emergencyKey=RegisterHotKey(ourHandle,rescueId,0x4003,0x79);
  nextReflex=DateTime.UtcNow.AddSeconds(24);
  Closing+=delegate{ShutdownDirector();};
  Application.Current.SessionEnding+=delegate{ShutdownDirector();};
  Application.Current.DispatcherUnhandledException+=delegate{ShutdownDirector();};
  PersonaInit();MindInit();BrainInit();
 }
 void ShutdownDirector(){
  if(!directorReady)return;directorReady=false;if(link25!=null)link25.Stop();
  if(emergencyKey)UnregisterHotKey(ourHandle,rescueId);
  StopAct();RestorePlayWindows();BrainEnd();PersonaSave();
 }
 IntPtr RescueHook(IntPtr hwnd,int msg,IntPtr w,IntPtr l,ref bool handled){
  if(msg==0x0312&&w.ToInt32()==rescueId){handled=true;Quiet();}
  return IntPtr.Zero;
 }
 void InterruptPlay(){
  Dismount31(false);bonk31=-5;hit31=0;
  if(!directorReady)return;
  ClearInvite();automatic=false;autoUntil=DateTime.MinValue;watching=false;pendingLine=null;StopAct();BrainCancel();
  protectedUntil=DateTime.UtcNow.AddSeconds(4);
  pic.RenderTransform=flip;
 }
 void ReturnAll(bool tell){
  InterruptPlay();EndRain();EndToy();
  int count=RestorePlayWindows();restoredCount+=count;if(tell&&count>0)PersonaEvent("restore");
  avoidMoveUntil=DateTime.UtcNow.AddSeconds(75);
  if(tell){pinned=DateTime.MinValue;Say(RestoreCount>0?"还有窗口正忙，稍后再试":count>0?"归还了 "+count+" 扇窗。":"没有要复原的窗口。");}
 }
 bool AnyDeskPanel(){return OwnedWindows.Cast<Window>().Any(w=>w.IsVisible&&w!=meteor&&w!=denWindow21);}
 bool MayThink(){
  return directorReady&&prefs.Brain&&wild&&!pause&&!closing&&IsVisible&&WindowState==WindowState.Normal
    &&!held&&!menuOpen&&!busy&&!Acting&&!watching&&phase!=5&&phase!=8&&phase<10&&DateTime.UtcNow>=autoUntil&&!AnyDeskPanel()&&!(deskRunning&&ds.Cycle==0)
    &&DateTime.UtcNow>=protectedUntil&&F.Control.MouseButtons==F.MouseButtons.None;
 }
 void ThinkFromMenu(){
  if(hub!=null)hub.Close();
  if(deskRunning&&ds.Cycle==0){Say("专注结束后再捣乱吧。");return;}
  if(Thinking){Say("我还在想呢……");return;}
  EndToy();StopAct();watching=false;autoUntil=DateTime.MinValue;wild=true;pause=false;prefs.Brain=true;protectedUntil=DateTime.MinValue;PrefSave();
  pinned=DateTime.MinValue;Say("让我看看哪里能落脚……");ThinkNow();
 }
 IntPtr Pick(){
  Rect r;
  if(sticky!=IntPtr.Zero&&IsWindowVisible(sticky)){
   if(PlayBounds(sticky,out r)&&PlayExposed(sticky))return sticky;
   PlayReason="锁定的窗被挡住了，右键可解除锁定。";return IntPtr.Zero;
  }
  sticky=IntPtr.Zero;
  return FindPlayWindow();
 }
 void Observe(IntPtr h,Rect r){
  var now=DateTime.UtcNow;
  if(h!=observed){observed=h;timeStill=now;changedAt=DateTime.MinValue;}
  else if(h!=IntPtr.Zero&&(Math.Abs(r.Left-seen.Left)+Math.Abs(r.Top-seen.Top)>3)){
   changedAt=now;timeStill=now;
  }
  seen=r;
 }
 bool DetectTakeover(){
  bool movedByUser=false;
  foreach(var p in playTickets.ToArray()){
   if(p.Value.Active)continue;
   if(!PlayIdentity(p.Key,p.Value)){playTickets.Remove(p.Key);continue;}
   Box b;
   if(!IsIconic(p.Key)&&!IsZoomed(p.Key)&&GetWindowRect(p.Key,out b)&&!SamePlayBox(b,p.Value.Expected)){
    playTickets.Remove(p.Key);movedByUser=true;
   }
  }
  return movedByUser;
 }
 bool FreeToMove(){return prefs.Moving&&diary.Mischief>=35&&!away&&DateTime.UtcNow>=calmAfter&&DateTime.UtcNow>=avoidMoveUntil;}
 string SensoryState(){
  plannedTarget=Pick();Rect r;bool valid=PlayBounds(plannedTarget,out r);
  if(valid&&!PlayExposed(plannedTarget))valid=false;
  if(!valid){plannedTarget=IntPtr.Zero;r=new Rect();}
  Observe(plannedTarget,r);
  var now=DateTime.UtcNow;
  double mx=F.Cursor.Position.X/ratio,my=F.Cursor.Position.Y/ratio;
  return new JavaScriptSerializer().Serialize(new{
   activity=activityKind,scene=taskScene,idleSeconds=idleSpan,switched=(now-switchedAt).TotalSeconds<10,hovered=pic.IsMouseOver,petting=(now-touched).TotalSeconds<12,
   window=valid,canMove=valid&&!IsZoomed(plannedTarget)&&FreeToMove()&&(area.Width-r.Width>45||area.Height-r.Height>45),
   windowMoved=valid&&(now-changedAt).TotalSeconds<8,
   roomLeft=valid?(int)Math.Max(0,r.Left-area.Left):0,roomRight=valid?(int)Math.Max(0,area.Right-r.Right):0,
   roomUp=valid?(int)Math.Max(0,r.Top-area.Top):0,roomDown=valid?(int)Math.Max(0,area.Bottom-r.Bottom):0,
   windowWidth=(int)r.Width,windowHeight=(int)r.Height,nearMouse=(Math.Abs(mx-x-size*.5)+Math.Abs(my-y-size*.5)<size*1.5),
   stillSeconds=(int)Math.Min(900,(now-timeStill).TotalSeconds),touchedRecently=(now-touched).TotalSeconds<45,hour=DateTime.Now.Hour,
   energy=nest.Energy,food=nest.Food,mood=nest.Mood,affection=nest.Love,restoredCount=restoredCount,lastAct=prevAct});
 }
 bool PerformPlan(string action,string line){
  if(!MayThink())return false;
  return DispatchAction(action,plannedTarget,line,"Codex");
 }
 void Manual(string action){
  if(hub!=null)hub.Close();InterruptPlay();EndToy();pause=false;
  PlayReason="先留一扇没最大化的普通窗口吧";
  if(!DispatchAction(action,Pick(),"","手动")){pinned=DateTime.MinValue;Say(!prefs.Moving&&(action=="haul"||action=="nudge")?"先在个性页允许移动窗口":PlayReason);}
 }
 bool DispatchAction(string action,IntPtr targetWindow,string line,string source){
  int n=Array.IndexOf(planNames,action);
  if(n<=0||riding31||IsNest23(action)&&BedBusy29)return false;
  watching=false;
  if(n>=12){StartAntic19(action);}
  else if(n<=6){
   if((n==2||n==3)&&(!prefs.Moving||(source=="Codex"&&!FreeToMove())))return false;
   Rect r;if(targetWindow==IntPtr.Zero||!PlayBounds(targetWindow,out r))return false;
   if((n==2||n==3)&&IsZoomed(targetWindow)){PlayReason="最大化时我只能爬，先还原窗口吧。";return false;}
   if(!PlayExposed(targetWindow)||!StartAct(action,targetWindow))return false;
   if(n==2||n==3)avoidMoveUntil=DateTime.UtcNow.AddSeconds(45);
  }else if(n==7)Mode(3,420);
  else if(n==8){watching=true;lookUntil=DateTime.UtcNow.AddSeconds(11);}
  else if(n==9)Mode(8,74);
  else if(n==10)Trick(14);
  else Mode(y<Ground-3?5:0,186);
  automatic=source!="手动";
  autoUntil=DateTime.UtcNow.AddSeconds(automatic?(n==7?13:n==11?4:1):0);
  PersonaAction(action,source);MindAction(action,line);
  prevAct=n;lastIntent=source+" · "+planLabels[n];
  RememberEvent(lastIntent);
  nextReflex=DateTime.UtcNow.AddSeconds(28);
  if(prefs.Bubbles||source=="手动"){
   string say=String.IsNullOrWhiteSpace(line)?banter[n]:line;
   if(pinned>DateTime.Now)pendingLine=say;else{Say(say);words=123;}
  }
  return true;
 }
 double headLean;
 bool WatchStep(double mx,double my){
  if(!watching)return false;
  if(DateTime.UtcNow>lookUntil){watching=false;pic.RenderTransform=flip;Mode(5,120);return false;}
  double targetLean=Clamp((mx-x-size*.5)/42,-6,6);
  headLean+=(targetLean-headLean)*.13;

  Draw(0);return true;
 }
 void SenseTick(){
  if(!directorReady)return;
  CompanionTick();
  if(brainReadout!=null&&hub!=null)brainReadout.Text=StatusLine();
  if(pendingLine!=null&&pinned<=DateTime.Now){Say(pendingLine);pendingLine=null;words=132;}
  if(!wild||pause||held||menuOpen||AnyDeskPanel()||WindowState!=WindowState.Normal||busy||deskRunning&&ds.Cycle==0)return;
  LiveSense();
  if((phase==5&&!Acting)||DoLife21()||HomeCall23())return;
  var now=DateTime.UtcNow;
  if(Acting||watching||Thinking||HasPlan||now<autoUntil||away)return;
  var h=Pick();Rect r;
  if(!PlayBounds(h,out r)){h=IntPtr.Zero;r=new Rect();}
  Observe(h,r);
  if(now<protectedUntil||F.Control.MouseButtons!=F.MouseButtons.None||phase==3||phase==8||phase>=10)return;
  // Reflexes never move another application's window.
  if(prefs.Reflex&&h!=IntPtr.Zero&&now>=nextReflex.AddSeconds(-15)&&(now-changedAt).TotalSeconds<4&&(now-timeStill).TotalSeconds>=1){
   DispatchAction("perch",h,"车停了，带我一程！","跟随");return;
  }
  if(!prefs.Reflex||now<nextReflex)return;
  nextReflex=now.AddSeconds(34);
  if(nest.Energy<24){Mode(3,400);return;}
  if((now-returnedAt).TotalSeconds<9&&prevAct!=15){DispatchAction("heart",IntPtr.Zero,"回来啦，接住！","迎接");return;}
  if(activityKind==1&&prevAct!=14&&rnd.Next(3)==0){DispatchAction("chase",IntPtr.Zero,"","好奇");return;}
  if(h!=IntPtr.Zero&&prevAct!=18&&rnd.Next(5)==0){DispatchAction("parkour",h,"","好奇");return;}
  if(rnd.Next(4)==0){DispatchAction(prevAct==12?"bat":"hide",IntPtr.Zero,"","好奇");return;}
  if(h!=IntPtr.Zero&&(now-timeStill).TotalSeconds>9){
   bool nearby=Math.Abs(F.Cursor.Position.X/ratio-x-size*.5)+Math.Abs(F.Cursor.Position.Y/ratio-y-size*.5)<size*1.6;
   var kind=nearby?"peek":r.Top-area.Top<size*.6?"climb":r.Width>area.Width*.55?"perch":"orbit";
   if(planNames[prevAct]==kind)kind=kind=="climb"?"peek":"climb";
   DispatchAction(PersonaPick(kind),h,"","好奇");
  }else if((now-touched).TotalSeconds<22)DispatchAction("watch",h,"","回应");
  else if(nest.Food<30&&prefs.Bubbles)Say("饿了……饭团还有吗？");
  else if(cpu>87&&prefs.Bubbles)Say("CPU 好烫，借个角落散热！");
  else if(Math.Abs(F.Cursor.Position.X/ratio-x-size*.5)<size)DispatchAction("watch",h,"","好奇");
  else Mode(1,205);
 }
 string StatusLine(){
  return (Acting?ActLabel:lastIntent)+"   ·   可复原 "+RestoreCount+" 扇\n"+(prefs.Brain&&wild?BrainStatus:"自主决策已停")+"\n"+SceneStatus()+"\n最近一步    "+BrainLast+"\n"+VisionLine();
 }
 void StagePanel(){
  HSection("窗口互动    /    "+KeyText());
  brainReadout=HText(StatusLine(),13,"#583D89");brainReadout.Margin=new Thickness(6,2,6,7);page.Children.Add(brainReadout);
  var g=new UniformGrid{Columns=2};page.Children.Add(g);
  string[] subs={"攀住侧边，翻到顶上","拖动标题栏抢回，白龙会被弹飞","轻撞窗框后归位","从窗框旁探出头","坐在顶边跟着走","沿着四边绕飞"};
  for(int j=1;j<=6;j++){int index=j;g.Children.Add(Tile(planLabels[j],subs[j-1],delegate{Manual(planNames[index]);},j-1));}
  for(int j=12;j<planNames.Length;j++){int k=j;g.Children.Add(Tile(planLabels[k],tips19[k-12],delegate{Manual(planNames[k]);},k));}
  var opt=new UniformGrid{Columns=2};opt.Children.Add(Btn("复原窗口",delegate{ReturnAll(true);}));opt.Children.Add(Btn("取消锁定目标",delegate{sticky=IntPtr.Zero;Say("恢复自动选窗");}));
  page.Children.Add(opt);
  HSection("把龙拖到窗口上松手即可锁定，右键可解除。");
 }
}