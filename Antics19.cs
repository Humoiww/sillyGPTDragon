using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using F=System.Windows.Forms;
partial class Dragon {
 static readonly string[] tips19={"藏在屏幕外，鼠标靠近就缩回去","飞到屏顶，倒着看世界","追到箭头旁边，留出点击空间","扇动翅膀，画一颗发光的心","原地晃晃，头顶冒金星","蓄力飞扑，停在鼠标旁边","在可见窗口顶边之间连跳","朝空处吐出一串星星","倒地后睁一只眼偷看","回角落整理小窝","叼上小纸条逃跑","偷偷巡视桌面，回来就装睡","撞上四边会反弹，点我就停","缩进窝里恢复精力","躲在软垫后偷看鼠标","左右踩松枕头","蓄力后蹦出窝","飞一半又回来查宝石"};
 double roll19,look19,reach19;
 Polyline halo19,ink19;
 TextBlock spark19;
 void Menu19(ContextMenu menu){
  var group=new MenuItem{Header="龙的小把戏",Padding=new Thickness(8,5,12,5)};
  for(int i=12;i<planNames.Length;i++){
   int index=i;
   var item=new MenuItem{Header=planLabels[i],ToolTip=tips19[i-12],Padding=new Thickness(8,6,12,6)};
   item.Click+=delegate{Manual(planNames[index]);};group.Items.Add(item);
  }
  group.Items.Add(new Separator());
  var set=new MenuItem{Header="连演三招 · 躲猫猫、倒挂、画心"};
  set.Click+=delegate{Playlist19(new[]{"躲猫猫","倒挂","画心"});};group.Items.Add(set);
  menu.Items.Add(group);
 }
 static readonly string[] nick19={"躲猫猫","倒挂","追鼠标","画心","绕晕","飞扑","跑酷","喷星","装死","回窝","纸条","夜游","弹跳","窝睡","放哨","踩窝","出窝","折返"};
 string Playlist19(string[] names){
  if(names.Length<1||names.Length>6)return "点一到六个动作，像这样写 /表演 躲猫猫 倒挂 画心";
  var todo=new System.Collections.Generic.Queue<string>();
  foreach(var word in names){
   int index=Array.IndexOf(nick19,word);
   if(index<0)index=Array.IndexOf(planLabels,word)-12;
   if(index<0||index>=nick19.Length)return "没学会「"+word+"」。我会"+String.Join("、",nick19)+"。";
   todo.Enqueue(planNames[12+index]);
  }
  if(held)return "先把我放下来嘛。";
  if(hub!=null)hub.Close();
  InterruptPlay();EndToy();pause=false;
  Next19(todo);
  return "开演啦！"+String.Join(" → ",names)+"。输入 /谢幕 可提前结束。";
 }
 void Next19(System.Collections.Generic.Queue<string> todo){
  if(DispatchAction(todo.Dequeue(),IntPtr.Zero,"","手动"))ac.encore=todo;
 }
 void Quip19(string line){
  if(prefs.Bubbles&&pinned<=DateTime.Now&&DateTime.UtcNow>invitationUntil){Say(line);words=64;}
 }
 void StartAntic19(string action){
  StopAct();
  var a=new AcrobatRun{antic=true,action=action,wall=true,launch=new Point(x+size*.5,y+size*.5)};
  a.side=a.launch.X<area.Left+area.Width*.5?-1:1;
  a.length=action=="hide"?229:action=="bat"?182:action=="heart"?148:192;
  a.to=a.launch;
  if(action=="hide"){
   a.to.X=(a.side<0?area.Left:area.Right)-a.side*size*.16;
   a.to.Y=area.Top+area.Height*(.34+.29*rnd.NextDouble());
  }else if(action=="bat"){
   a.to.Y=area.Top+.51*size;
   a.to.X=Clamp(a.launch.X,area.Left+.92*size,area.Right-.92*size);
  }else if(action=="heart"){
   a.to.X=Clamp(a.launch.X,area.Left+.79*size,area.Right-.79*size);
   a.to.Y=Clamp(a.launch.Y,area.Top+.82*size,area.Bottom-.85*size);
  }
  Setup20(a);
  a.entry=action=="chase"?1:(int)Clamp(16+(a.to-a.launch).Length/15,20,92);
  ac=a;pause=false;
  if(action=="bounce")Launch22();
  if(action=="faint")SetupFaint21(a);
  if(IsNest23(action))SetupDen21(a);
  if(action=="paper"||action=="sneak")SetupLife21(a);
  Field("play "+action);
 }
 void EndAntic19(){
  ResetSpring22();ClearFaint21();ClearDen21();ClearLife21();Clear20();
  roll19=look19=reach19=0;
  if(ink19!=null){stage.Children.Remove(halo19);stage.Children.Remove(ink19);stage.Children.Remove(spark19);halo19=ink19=null;spark19=null;}
 }
 Polyline Stroke19(string color,double width){
  var line=new Polyline{Stroke=Paint(color),StrokeThickness=width,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,IsHitTestVisible=false};
  stage.Children.Add(line);return line;
 }
 void Heart19(double u){
  if(ink19==null){
   halo19=Stroke19("#94AD64D3",9);ink19=Stroke19("#FFFFCDDF",3.5);
   spark19=new TextBlock{Text="✦",FontSize=26,Foreground=Brushes.Gold,IsHitTestVisible=false};stage.Children.Add(spark19);
  }
  int count=(int)(EaseAct(u/.67)*132);
  double scale=Math.Min(size*.046,(size*.5+90)/17);
  while(ink19.Points.Count<=count){
   double t=ink19.Points.Count*2*Math.PI/132;
   double px=Width/2+scale*16*Math.Pow(Math.Sin(t),3);
   double py=52+size*.45-scale*(13*Math.Cos(t)-5*Math.Cos(2*t)-2*Math.Cos(3*t)-Math.Cos(4*t));
   var p=new Point(px,py);halo19.Points.Add(p);ink19.Points.Add(p);
   Canvas.SetLeft(spark19,p.X-11);Canvas.SetTop(spark19,p.Y-18);
  }
  halo19.Opacity=ink19.Opacity=spark19.Opacity=1-EaseAct((u-.83)/.17);
  halo19.StrokeThickness=9+2*Math.Sin(u*26);
 }
 bool AnticStep19(AcrobatRun a){
  var cursor=F.Cursor.Position;
  return Animate19(a,cursor.X/ratio,cursor.Y/ratio,F.Control.MouseButtons!=F.MouseButtons.None);
 }
 bool Animate19(AcrobatRun a,double mx,double my,bool pressed){
  if(a.action=="bounce")return BounceStep22(a);
  if(a.action=="faint")return FaintStep21(a,mx,my,pressed);
  if(IsNest23(a.action))return DenStep21(a,mx,my,pressed);
  if(a.action=="paper"||a.action=="sneak")return LifeStep21(a,mx,my,pressed);
  if(Play20(a,mx,my,pressed))return true;
  int j=++a.tick-a.entry;
  if(j<0){
   double u=EaseAct(a.tick/(double)a.entry);
   var p=a.launch+(a.to-a.launch)*u;
   p.Y-=Math.Sin(Math.PI*u)*Math.Min(size*.22,Math.Max(0,Math.Min(a.launch.Y,a.to.Y)-area.Top-size*.5));
   AcRender(p,0,2);return true;
  }
  if(j>=a.length){Field("finished "+a.action);StartGlide(a);return true;}

  double f=(double)j/a.length,envelope=EaseAct(j/17.0)*EaseAct((a.length-j)/19.0);
  Point target19=a.to;int anim=2;
  if(a.action=="hide"){
   double edge=a.side<0?area.Left:area.Right;
   bool caught=Math.Abs(mx-edge)<size*.83&&Math.Abs(my-a.to.Y)<size*.62;
   if(caught&&j-a.duck>57&&j>12&&j<a.length-36){
    a.duck=j;a.caught++;Field("duck "+a.caught);
    Quip19(a.caught==1?"你怎么知道我在这儿！":"尾巴也藏好了呀……");
   }
   double q=j-a.duck;
   double duck=EaseAct(q/6)*(1-EaseAct((q-20)/16));
   double hide=.5+.5*Math.Sin(.105*j-.9);
   a.shyness=envelope*Math.Max(duck,.76*hide);
   target19.X+=a.side*size*.415*a.shyness;
   target19.Y+=size*.065*envelope*Math.Sin(j*.088);
   look19=-a.side*envelope*(.33+.18*hide);
   anim=0;
  }else if(a.action=="bat"){
   double swing=.66*Math.Sin(.118*j)*Math.Exp(-j*.006)*envelope;
   roll19=Math.PI*EaseAct(j/27.0)*EaseAct((a.length-j)/26.0)+swing;
   target19.X+=size*.47*Math.Sin(swing);
   target19.Y+=size*.12*Math.Cos(swing)*envelope;
   look19=Clamp((mx-target19.X)/size,-1,1)*.32*envelope;
   if(j==78)Quip19("原来你一直是倒着的。");
  }else if(a.action=="chase"){
   if(!area.Contains(mx,my)||pressed){Field("release pointer");StartGlide(a);return true;}
   if(mx<area.Left+size*1.15)a.side=1;
   else if(mx>area.Right-size*1.15)a.side=-1;
   double tx=Clamp(mx+a.side*size*.78,area.Left+size*.5,area.Right-size*.5);
   double ty=Clamp(my+size*.26*Math.Sin(.11*j),area.Top+size*.5,Ground+size*.5);
   a.dx=.72*a.dx+.28*Clamp((tx-x-size*.5)*.16,-21,21);
   a.dy=.72*a.dy+.28*Clamp((ty-y-size*.5)*.16,-21,21);
   target19=new Point(x+size*.5+a.dx,y+size*.5+a.dy);
   look19=Clamp((mx-target19.X)/size,-1,1)*.5*envelope;
   if(j>30&&a.caught==0&&Math.Abs(tx-target19.X)+Math.Abs(ty-target19.Y)<size*.18){
    a.caught=1;Pop();Quip19("逮到了！……差一点。");
   }
  }else{
   Heart19(f);
   reach19=envelope;
   if(j==100){Pop();Quip19("这颗给你，别弄丢了。");}
   anim=4;
  }
  AcRender(target19,0,anim);return true;
 }
}