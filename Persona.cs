using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

partial class Dragon {
 // Only bounded counters and event codes enter this file. No user-authored strings.
 public class DragonDiary {
  public int Opening;
  public int Version=1, Curiosity=80, Mischief=75, Closeness=55;
  public bool Learn=true;
  public int Days,Day,Touches,Returns,Meals,ComesBack,Requests,Starts;
  public long Stamp;
  public int[] Scores=new int[32], Trail=new int[8];
 }
 DragonDiary diary=new DragonDiary();
 readonly JavaScriptSerializer diaryJson=new JavaScriptSerializer{MaxJsonLength=8192,RecursionLimit=4};
 static readonly string[] DiaryEvents={"touch","feed","restore","takeover","quiet","away","back","like","less"};
 static readonly string[] DiaryLabels={"摸头","投喂","复原了窗口","重新摆了窗口","请我安静","暂时离开","回来了","想再看","少来一点"};
 bool diaryReady,diaryLocked;
 string diaryError="";
 int diaryLast,diarySlot=-1;
 DateTime diaryActionAt=DateTime.MinValue;
 string DiaryPath(int slot){return System.IO.Path.Combine(home,"aba-persona-"+slot+".json");}
 static int DiaryBound(int n,int min=0,int max=100){return Math.Max(min,Math.Min(max,n));}
 static int DiaryCount(int n){return DiaryBound(n,0,9999999);}
 static int DiaryDay(){return (int)(DateTime.Now.Date.Ticks/TimeSpan.TicksPerDay);}
 // Signed preference scores soften daily so an old correction doesn't last forever.
 void DiaryAge(){
  int day=DiaryDay();
  if(!diary.Learn||day<=diary.Day)return;
  int delta=Math.Min(16,day-diary.Day);
  for(int i=1;i<diary.Scores.Length;i++){
   int v=diary.Scores[i];diary.Scores[i]=Math.Sign(v)*Math.Max(0,Math.Abs(v)-delta);
  }
  diary.Day=day;diary.Days=DiaryCount(diary.Days+1);
 }
 void PersonaInit(){
  if(diaryReady)return;
  diaryReady=true;
  int bad=0;
  for(int i=0;i<2;i++){
   string path=DiaryPath(i);if(!File.Exists(path))continue;
   try{
    if(new FileInfo(path).Length>8192)throw new FormatException();
    var d=diaryJson.Deserialize<DragonDiary>(File.ReadAllText(path));
    if(d==null||d.Version!=1||d.Stamp<=0||d.Stamp>=long.MaxValue-1||d.Scores==null||d.Scores.Length!=32||d.Trail==null||d.Trail.Length!=8)throw new FormatException();
    if(d.Stamp<=diary.Stamp)continue;
    d.Opening=DiaryBound(d.Opening,0,planNames.Length-1);
    d.Mischief=DiaryBound(d.Mischief);d.Curiosity=DiaryBound(d.Curiosity);d.Closeness=DiaryBound(d.Closeness);
    d.Day=DiaryBound(d.Day,0,DiaryDay());d.Days=DiaryCount(d.Days);d.Touches=DiaryCount(d.Touches);
    d.Returns=DiaryCount(d.Returns);d.Meals=DiaryCount(d.Meals);d.ComesBack=DiaryCount(d.ComesBack);
    d.Requests=DiaryCount(d.Requests);d.Starts=DiaryCount(d.Starts);
    for(int j=0;j<d.Scores.Length;j++)d.Scores[j]=DiaryBound(d.Scores[j],-12,12);
    diary=d;diarySlot=i;
   }catch{bad++;}
  }
  if(bad>0&&diarySlot==-1){diaryLocked=true;diaryError="记忆文件无法读取，保留原件，本次变化只在内存中生效。";}
  DiaryAge();
  if(diary.Learn){diary.Starts=DiaryCount(diary.Starts+1);PersonaSave();}
 }
 void PersonaSave(){
  if(!diaryReady||diaryLocked)return;
  try{
   int slot=diarySlot==0?1:0;
   diary.Stamp++;
   File.WriteAllText(DiaryPath(slot),diaryJson.Serialize(diary));
   diarySlot=slot;diaryError="";
  }catch{diaryError="记忆写入失败，本次变化可能无法保留。";}
 }
 void DiaryPush(int code){
  for(int j=diary.Trail.Length-1;j>0;j--)diary.Trail[j]=diary.Trail[j-1];
  diary.Trail[0]=code;
 }
 void DiaryVote(int act,int amount){
  if(act>0&&act<planNames.Length&&act<diary.Scores.Length)
   diary.Scores[act]=DiaryBound(diary.Scores[act]+amount,-12,12);
 }
 void PersonaAction(string action,string source){
  if(!diaryReady||!diary.Learn)return;
  int i=Array.IndexOf(planNames,action);if(i<=0||i>=diary.Scores.Length)return;
  DiaryAge();diaryLast=i;diaryActionAt=DateTime.UtcNow;
  bool direct=source=="手动";
  if(direct){diary.Requests=DiaryCount(diary.Requests+1);DiaryVote(i,2);}
  DiaryPush((direct?100:0)+i);PersonaSave();
 }
 void PersonaEvent(string kind){
  if(!diaryReady||!diary.Learn)return;
  int i=Array.IndexOf(DiaryEvents,kind);if(i<0)return;
  DiaryAge();int subject=0;
  switch(kind){
   case "touch":
    diary.Touches=DiaryCount(diary.Touches+1);
    if((DateTime.UtcNow-diaryActionAt).TotalSeconds<12){
     DiaryVote(diaryLast,1);diaryActionAt=DateTime.MinValue;
    }
    break;
   case "feed":diary.Meals=DiaryCount(diary.Meals+1);break;
   case "restore":case "takeover":
    diary.Returns=DiaryCount(diary.Returns+1);DiaryVote(Array.IndexOf(planNames,"haul"),-4);
    DiaryVote(Array.IndexOf(planNames,"nudge"),-1);break;
   case "back":diary.ComesBack=DiaryCount(diary.ComesBack+1);break;
   case "like":case "less":
    if(diaryLast<=0)return;
    subject=diaryLast;DiaryVote(subject,kind=="like"?4:-4);break;
  }
  DiaryPush(200+i*32+subject);PersonaSave();
 }
 string DiaryWord(int code){
  if(code<=0)return "";
  if(code<200){
   int a=code%100;return a>0&&a<planLabels.Length?(code>=100?"点播":"")+planLabels[a]:"";
  }
  int e=(code-200)/32,s=(code-200)%32;
  return e<DiaryLabels.Length?DiaryLabels[e]+(s>0&&s<planLabels.Length?"·"+planLabels[s]:""):"";
 }
 string DiaryRecent(int limit){
  return string.Join(" → ",diary.Trail.Select(DiaryWord).Where(s=>s.Length>0).Take(limit).Reverse());
 }
 string DiaryType(){
  if(diary.Mischief>=70)return "窗框小霸王";
  if(diary.Closeness>=70)return "跟脚小年糕";
  if(diary.Curiosity>=65)return "窗台探险家";
  return "安静守夜龙";
 }
 string DiaryPreference(bool positive){
  int sign=positive?1:-1;
  var list=Enumerable.Range(1,Math.Min(planLabels.Length,diary.Scores.Length)-1)
   .Where(i=>sign*diary.Scores[i]>=2).OrderByDescending(i=>sign*diary.Scores[i]).Take(2).Select(i=>planLabels[i]);
  return string.Join("、",list);
 }
 string PersonaPrompt(){
  DiaryAge();
  string s="性格："+DiaryType()+"。好奇"+diary.Curiosity+"，淘气"+diary.Mischief+"，黏人"+diary.Closeness+"（满分100）。"
   +(diary.Mischief<35?"轻声陪伴，别搬或推窗。":diary.Mischief>=70?"嘴硬爱捣蛋，被纠正就装乖。":"先探头试探再行动。")
   +(diary.Closeness>=70?"主人回来时主动撒娇。":"")
   +(diary.Curiosity>=65?"喜欢探索新窗和绕飞。":"");
  if(!diary.Learn)return s;
  string up=DiaryPreference(true),down=DiaryPreference(false),trail=DiaryRecent(5);
  return s+"一起度过"+diary.Days+"天，摸头"+diary.Touches+"次，投喂"+diary.Meals+"次，窗口被改回"+diary.Returns+"次。"
   +(up==""?"":"主人可能喜欢"+up+"。")+(down==""?"":"请避开"+down+"。")
   +(trail==""?"":"最近事件（旧到新）"+trail+"。结合近况自然回应，不要背统计。");
 }
 // Local reflexes never introduce a window-moving action.
 string PersonaPick(string fallback){
  DiaryAge();string best="peek";int high=int.MinValue;
  foreach(string k in new[]{"peek","perch","orbit","climb"}){
   int i=Array.IndexOf(planNames,k);if(i<=0||i>=diary.Scores.Length)continue;
   int score=k==fallback?6:0;
   if(k=="peek")score+=(100-diary.Mischief)/12;
   if(k=="perch")score+=diary.Closeness/10;
   if(k=="orbit")score+=diary.Curiosity/10;
   if(k=="climb")score+=diary.Mischief/10;
   if(diary.Learn)score+=diary.Scores[i]*2;
   if(i==prevAct)score-=16;
   if(score>high){best=k;high=score;}
  }
  return best;
 }
 void PersonaPanel(){
  var header=new StackPanel();
  var name=HText("",17,"#443267",true);
  var note=HText("",13,"#534572");note.Margin=new Thickness(0,5,0,0);
  header.Children.Add(name);header.Children.Add(note);
  page.Children.Add(new Border{Background=Paint("#ECE4FB"),CornerRadius=new CornerRadius(13),Padding=new Thickness(14,11,14,11),Margin=new Thickness(4,10,4,5),Child=header});
  var summary=HText("",13,"#504261");summary.Margin=new Thickness(8,2,8,9);
  var recent=HText("",13,"#4E4768");recent.Margin=new Thickness(8,4,8,8);
  Action refresh=delegate{
   name.Text=DiaryType()+(diary.Learn?"    ·    相伴 "+diary.Days+" 天":"    ·    暂停学习");
   note.Text=diaryError!=""?diaryError:(diary.Mischief>=70?"我就挪一小下。真的，就一小下！":diary.Closeness>=70?"你回来啦，给我留个肩膀嘛。":diary.Curiosity>=65?"窗框另一边，藏着什么呀？":"你忙吧，我帮你守着这片桌面。");
   string up=DiaryPreference(true),down=DiaryPreference(false);
   summary.Text=diary.Learn?"摸头 "+diary.Touches+" 次    投喂 "+diary.Meals+" 次    点播 "+diary.Requests+" 次    调回窗口 "+diary.Returns+" 次\n"
    +"多来点    "+(up==""?"还在观察":up)+"       少来点    "+(down==""?"还在观察":down):"已暂停记录，之前的记忆仍保存在本机，暂不参与决策。";
   string trail=DiaryRecent(6);recent.Text=diary.Learn?(trail==""?"记忆从下一次互动开始。":trail):"只使用你设定的性格。";
  };
  var presets=new UniformGrid{Columns=4,Margin=new Thickness(0,4,4,4)};
  int[,] settings={{80,75,55},{55,40,95},{95,50,45},{25,10,45}};
  string[] titles={"小霸王","小年糕","探险家","守夜龙"};
  for(int j=0;j<titles.Length;j++){
   int pick=j;
   presets.Children.Add(Btn(titles[j],delegate{
    diary.Curiosity=settings[pick,0];diary.Mischief=settings[pick,1];diary.Closeness=settings[pick,2];
    PersonaSave();ChangePlan("换了新性格");HubPage(hubTab);
   }));
  }
  page.Children.Add(presets);
  RangeBar("好奇心",0,100,diary.Curiosity,5,v=>{diary.Curiosity=(int)v;PersonaSave();ChangePlan("性格有变化");refresh();});
  RangeBar("淘气度",0,100,diary.Mischief,5,v=>{diary.Mischief=(int)v;PersonaSave();ChangePlan("性格有变化");refresh();});
  RangeBar("黏人度",0,100,diary.Closeness,5,v=>{diary.Closeness=(int)v;PersonaSave();ChangePlan("性格有变化");refresh();});
  HSection("我记得的事    /    最近六次");
  page.Children.Add(recent);page.Children.Add(summary);
  if(diaryLast>0&&diary.Learn){
   var feedback=new UniformGrid{Columns=2,Margin=new Thickness(0,0,5,0)};
   string act=planLabels[diaryLast];
   feedback.Children.Add(Btn("多来点 · "+act,delegate{PersonaEvent("like");ChangePlan("主人喜欢这一招");refresh();},true));
   feedback.Children.Add(Btn("少来点 · "+act,delegate{PersonaEvent("less");ChangePlan("少来这一招");refresh();}));
   page.Children.Add(feedback);
  }
  Switcher("记住互动习惯，影响之后的动作选择",diary.Learn,v=>{
   diary.Learn=v;ChangePlan("学习设置已改变");DiaryAge();PersonaSave();HubPage(hubTab);
  });
  var hint=HText("点播动作、摸头和调回窗口都会影响偏好。偏好会随时间淡化。习惯记忆只保存动作编号和计数。对话记忆单独设置。",12,"#786B8A");
  hint.Margin=new Thickness(8,2,8,7);page.Children.Add(hint);refresh();
 }
}
