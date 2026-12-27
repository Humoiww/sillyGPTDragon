using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Threading;
using IdeaMap=System.Collections.Generic.Dictionary<string,object>;

partial class Dragon {
 // Only the WPF dispatcher touches this queue. Model output never holds window
 // handles. Bind the whole sequence to the original target on the local side.
 sealed class IdeaStep {
  public string Action,Line;
  public int PauseSeconds;
  public string Label {get{return IdeaLabels[Array.IndexOf(IdeaNames,Action)];}}
 }
 readonly DispatcherTimer ideaClock=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(500)};
 readonly Queue<IdeaStep> ideaSteps=new Queue<IdeaStep>();
 DateTime nextIdea=DateTime.MaxValue,ideaBegan=DateTime.MinValue;
 DateTime nextStep,planExpires,backoffUntil;
 IntPtr ideaTarget;
 CodexSession ideaPipe;
 bool ideaOn,ideaQueued;
 int ideaErrors,ideaEpoch,stepCount,pauseAfter;
 string ideaMessage="准备观察",ideaLast="还没有行动";
 bool Thinking {get{return ideaPipe!=null||ideaQueued;}}
 bool HasPlan {get{return ideaSteps.Count>0;}}
 string BrainLast {get{return ideaLast;}}
 string PlanSummary {get{
  return HasPlan?"接下来    "+String.Join(" → ",ideaSteps.Select(x=>x.Label)):Thinking?"正在编排动作":ideaMessage;
 }}
 string BrainStatus {
  get{
   if(!prefs.Brain)return "自主决策已关闭";
   if(Thinking)return "Codex 正在想接下来几招…";
   if(!ideaOn)return "自主决策已停";
   if(HasPlan)return "连续动作 "+(stepCount-ideaSteps.Count)+" / "+stepCount;
   int seconds=(int)Math.Max(0,Math.Ceiling((nextIdea-DateTime.UtcNow).TotalSeconds));
   return seconds>0?ideaMessage+" · "+seconds/60+":"+((seconds%60).ToString("00")):"等待合适的时机";
  }
 }
 static readonly string[] IdeaNames={"climb","haul","nudge","peek","perch","orbit","nap","watch","roll","sneeze","rest","hide","bat","chase","heart","dizzy","pounce","parkour","stardust","faint","den","paper","sneak","bounce","nestnap","nestwatch","nesttidy","nestdash","nestloop"};
 static readonly string[] IdeaLabels={"沿窗爬","搬窗口","推一下","探头","搭便车","绕圈","打盹","观察","翻滚","喷嚏","休息","屏边藏猫猫","倒挂秋千","追捕鼠标","星尘画心","晕头转向","扑向箭头","窗台跑酷","星星龙息","装死偷看","回窝寻宝","叼纸条","夜游装睡","四边弹跳","钻窝补眠","探头放哨","踩软垫","弹射出窝","折返查宝"};
 static readonly string[] SensorKeys={"window","canMove","windowMoved","roomLeft","roomRight","roomUp","roomDown","windowWidth","windowHeight","nearMouse","stillSeconds","touchedRecently","hour","energy","food","mood","affection","restoredCount","lastAct","activity","scene","idleSeconds","switched","hovered","petting"};
 readonly JavaScriptSerializer ideaJson=new JavaScriptSerializer {MaxJsonLength=4096,RecursionLimit=8};
 bool SensorBool(IdeaMap ctx,string key){
  object value;
  return ctx.TryGetValue(key,out value)&&(object.Equals(value,true)||object.Equals(value,1));
 }
 IdeaMap AnonymousSensors(){
  var raw=ideaJson.Deserialize<IdeaMap>(SensoryState());
  var result=new IdeaMap();
  foreach(string key in SensorKeys){
   object v;if(raw.TryGetValue(key,out v)&&(v is int||v is bool))result[key]=v;
  }
  if(result.Count==0)throw new InvalidOperationException("没有可用状态");
  return result;
 }
 string[] Choices(IdeaMap sensors){
  return IdeaNames.Where(a=>{
   if(a=="paper"||IsNest23(a)&&!den21.Shown)return false;
   if(a=="sneak"&&!prefs.Night21)return false;
   if((a=="chase"||a=="pounce"||a=="bounce"||a=="nestdash"||a=="nestloop")&&(activityKind==2||activityKind==3||activityKind==4))return false;
   if(a=="haul"||a=="nudge")return SensorBool(sensors,"window")&&SensorBool(sensors,"canMove");
   if(a=="parkour"||a=="climb"||a=="perch"||a=="peek"||a=="orbit")return SensorBool(sensors,"window");
   return true;
  }).ToArray();
 }
 readonly Queue<string> recent21=new Queue<string>();
 string Prompt(IdeaMap s){
  return "你是桌宠阿巴白龙。"+PersonaPrompt()
   +"不要机械重复上一套，优先选最近没做过、符合现场的动作。"
   +"结合主人的当前活动编排一个有开头、变化、收尾的小故事。3~6步，各不相同，通常4步。"
   +"activity从0起为普通、鼠标忙、键盘忙、离开、拖窗、刚回来。scene从0起为未知、开发、网页、文档、文件夹、影音、聊天。"
   +"忙时轻巧陪伴，离开时休息，刚回来时迎接。hovered表示鼠标靠近，petting表示被摸。"
   +"window时可以爬窗、探头、绕飞或搭车，windowMoved时可搭车。room是周围空间，canMove时可以调皮，整段最多搬窗haul或轻推nudge一次。"
   +"hide钻进屏边偷看，鼠标靠近就缩回。bat从屏顶倒挂荡秋千。chase跟着鼠标玩，忙时别追。heart用星尘画心，适合欢迎、安慰或庆祝。"
   +"parkour找可见窗台连跳，没有落脚点就蹦回地面。dizzy被绕晕，pounce短扑鼠标，stardust喷星星庆祝。"
   +"faint倒地装死偷看，den回窝整理收藏，sneak偷偷巡逻再装睡。haul时主人抢回窗口会弹飞你。"
   +"nestnap回贝壳窝补眠恢复精力，nestwatch躲在窝里探头看鼠标，nesttidy左右踩松垫子，nestdash从窝里蓄力弹射，nestloop出门又折返查宝。每招自带进出窝，一串计划选一种就好。"
   +"bounce在屏幕里像弹力球一样撞墙反弹，主人忙时避免。"
   +"lastAct从1开始依次为"+String.Join(",",IdeaNames)+"，0为无。避免重复上次开场。"
   +"每步line写一句与上一句呼应的简短中文台词，不超过12字，不写指令或网址。pauseSeconds是这一步后留白的秒数，1到4。"
   +"当前状态："+ideaJson.Serialize(s);
 }
 // Parse into a temporary list before committing anything. A bad last step
 // cannot leave half of a rejected response on the execution queue.
 List<IdeaStep> CheckPlan(string output,string[] choices){
  if(String.IsNullOrWhiteSpace(output)||output.Length>3072)return null;
  var root=ideaJson.Deserialize<IdeaMap>(output);
  object raw;
  if(root==null||root.Count!=3||!root.ContainsKey("opener")||!root.ContainsKey("sceneNote")||!root.TryGetValue("steps",out raw))return null;
  var list=raw as IList;
  if(list==null||list.Count<3||list.Count>6)return null;
  var result=new List<IdeaStep>();
  foreach(var item in list){
   var step=item as IdeaMap;
   object a,l,p;
   if(step==null||step.Count!=3||!step.TryGetValue("action",out a)||!step.TryGetValue("line",out l)||!step.TryGetValue("pauseSeconds",out p))return null;
   string action=a as string,line=(l as string??"").Trim();
   if(!choices.Contains(action)||line.Length==0||line.Length>32||line.Any(Char.IsControl)||!(p is int)||(int)p<1||(int)p>4)return null;
   result.Add(new IdeaStep{Action=action,Line=line,PauseSeconds=(int)p});
  }
  if(result.Count(x=>x.Action=="haul"||x.Action=="nudge")>1)return null;
  return result;
 }
 void BrainInit(){
  if(ideaOn)return;
  ideaOn=true;nextIdea=DateTime.UtcNow.AddSeconds(6);
  ideaClock.Tick+=TickIdea;ideaClock.Start();
 }
 void BrainEnd(){
  ideaOn=false;ideaClock.Stop();ideaClock.Tick-=TickIdea;BrainCancel();
 }
 void ClearPlan(){
  // Invalidate continuations before closing a pipe, including reentrant callbacks.
  Sight(false);proposed="";ideaEpoch++;pauseAfter=0;ideaQueued=false;ideaSteps.Clear();ideaTarget=IntPtr.Zero;
  var conn=ideaPipe;ideaPipe=null;if(conn!=null)conn.Dispose();
 }
 void BrainCancel(){
  if(!Thinking&&!HasPlan)return;
  ClearPlan();ideaMessage="已停手";
  nextIdea=LaterIdea(DateTime.UtcNow.AddSeconds(IdeaPeriod()),backoffUntil);
 }
 static DateTime LaterIdea(DateTime a,DateTime b){return a>b?a:b;}
 int IdeaPeriod(){return Math.Max(20,Math.Min(180,prefs.ThinkSeconds));}
 void ChangePlan(string why){
  if(!ideaOn||!prefs.Brain)return;
  Field("replan "+why);ClearPlan();
  ideaMessage=String.IsNullOrWhiteSpace(why)?"情况变了，重新观察":why;
  // Batched input events must not spawn a process per keystroke or focus change.
  var wake=LaterIdea(ideaBegan.AddSeconds(12),DateTime.UtcNow.AddSeconds(2));
  nextIdea=LaterIdea(wake,backoffUntil);
 }
 void TickIdea(object sender,EventArgs e){
  if(!ideaOn)return;
  if(!prefs.Brain){BrainCancel();return;}
  var now=DateTime.UtcNow;
  if(ideaPipe!=null){
   if((now-ideaBegan).TotalSeconds>50){ClearPlan();RetryIdea();}
   return;
  }
  if(ideaQueued)return;
  if(HasPlan){
   if(now>=planExpires){ChangePlan("旧计划过期，重新观察");return;}
   if(pauseAfter>0&&MayThink()){
    nextStep=now.AddSeconds(pauseAfter);pauseAfter=0;
   }
   if(now>=nextStep&&MayThink()){
    try{AdvanceIdea();}catch(Exception){ClearPlan();RetryIdea();}
   }
   return;
  }
  if((!away||FieldRun)&&now>=nextIdea&&now>=backoffUntil&&MayThink())RunIdea();
 }
 void RetryIdea(){
  ideaErrors=Math.Min(5,ideaErrors+1);
  backoffUntil=DateTime.UtcNow.AddSeconds(Math.Max(IdeaPeriod(),30<<(ideaErrors-1)));
  nextIdea=backoffUntil;ideaMessage="决策未完成，稍后重试";
 }
 async void ThinkNow(){
  if(!ideaOn||Thinking||!prefs.Brain)return;
  ClearPlan();
  int epoch=ideaEpoch;ideaQueued=true;
  double wait=Math.Max(800,4000-(DateTime.UtcNow-ideaBegan).TotalMilliseconds);
  await Task.Delay((int)Math.Min(wait,4000));
  if(epoch!=ideaEpoch)return;
  ideaQueued=false;
  if(!ideaOn||!prefs.Brain)return;
  if(!MayThink()){ideaMessage="暂不方便，稍后再想";nextIdea=DateTime.UtcNow.AddSeconds(3);return;}
  RunIdea();
 }
 void AdvanceIdea(){
  if(!HasPlan||!MayThink()||DateTime.UtcNow<invitationUntil&&invitation!="")return;
  var state=AnonymousSensors();
  var step=ideaSteps.Peek();
  if(plannedTarget!=ideaTarget||!Choices(state).Contains(step.Action)){
   ChangePlan("现场变了，重新想想");return;
  }
  if(!PerformPlan(step.Action,step.Line)){ChangePlan("这招不合适，换个计划");return;}
  if(diary.Learn){recent21.Enqueue(step.Action);while(recent21.Count>5)recent21.Dequeue();}else recent21.Clear();
  displayedStep=stepCount-ideaSteps.Count+1;
  Field("started "+displayedStep+" "+step.Action);

  if(displayedStep==1&&proposed!=""){Offer(proposed);proposed="";}
  if(diary.Learn&&stepCount==ideaSteps.Count){diary.Opening=Array.IndexOf(planNames,step.Action);PersonaSave();}
  ideaSteps.Dequeue();
  int n=stepCount-ideaSteps.Count;
  ideaLast=DateTime.Now.ToString("HH:mm")+" · "+n+"/"+stepCount+" "+step.Label+"  "+step.Line;
  nextStep=DateTime.UtcNow.AddSeconds(step.PauseSeconds);
  if(HasPlan)pauseAfter=step.PauseSeconds;
  else{
   nextIdea=LaterIdea(nextIdea,nextStep);
   ideaMessage="已执行 "+stepCount+" 步";
  }
 }
 async void RunIdea(){
  if(Thinking||HasPlan||!ideaOn||!prefs.Brain||!MayThink())return;
  int epoch=++ideaEpoch;
  CodexSession conn=null;
  try{
   conn=new CodexSession(true);ideaPipe=conn;ideaBegan=DateTime.UtcNow;
   await conn.Connect();
   if(epoch!=ideaEpoch)return;
   if(!prefs.Brain||!MayThink()){ClearPlan();nextIdea=DateTime.UtcNow.AddSeconds(4);return;}
   var state=AnonymousSensors();var originalTarget=plannedTarget;var choices=Choices(state);
   if(diary.Learn&&diary.Opening>0&&choices.Length>=5)
    choices=choices.Where(a=>a!=planNames[diary.Opening]).ToArray();
   if(diary.Learn){
    var fresh=choices.Where(key=>key=="rest"||key=="nap"||!recent21.Contains(key)).ToArray();
    if(fresh.Length>=7)choices=fresh;
   }
   string shot=null;
   if(prefs.Vision){
    try{shot=CaptureVision(out viewStatus);}catch{viewStatus="截图失败，本轮仅用状态";}
   }
   bool usingImage=!String.IsNullOrEmpty(shot);
   Sight(usingImage);
   Field("request image="+usingImage+" "+viewStatus);
   string json=await conn.Decide(Prompt(state)+" 本轮动作仅限 "+String.Join(",",choices)+"。"+Propose(usingImage),choices,shot);
   shot=null;
   if(epoch!=ideaEpoch)return;
   var steps=CheckPlan(json,choices);
   if(steps==null)throw new FormatException("无效动作序列");
   if(!prefs.Brain||!ideaOn){BrainCancel();return;}
   ideaErrors=0;backoffUntil=DateTime.MinValue;
   stepCount=steps.Count;ideaTarget=originalTarget;
   foreach(var step in steps)ideaSteps.Enqueue(step);
   TakeNotice(json,usingImage);
   nextStep=DateTime.UtcNow;planExpires=nextStep.AddSeconds(100);
   nextIdea=ideaBegan.AddSeconds(IdeaPeriod());
   AdvanceIdea();
  }catch(Exception ex){
   if(epoch==ideaEpoch){Field("error "+ex.GetType().Name);Field(ex.Message.Substring(0,Math.Min(256,ex.Message.Length)),true);ClearPlan();RetryIdea();}
  }finally{
   if(epoch==ideaEpoch){ideaPipe=null;Sight(false);}
   if(conn!=null)conn.Dispose();
  }
 }
}

