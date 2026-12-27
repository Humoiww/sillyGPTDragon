using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Web.Script.Serialization;

partial class Dragon {
 public sealed class DenState21 {
  public bool Shown=true,Right=false;
  public int Visits,Selected;
  public double? Landing;
  public int Count {get{return Math.Min(6,1+(Visits+1)/2);}}
 }
 static readonly string[] cache21={"月光石","莓果糖晶","薄荷琉璃","琥珀星","海盐蓝钻","玫瑰辉石"};
 static readonly string[] jewel21={"#AC88FF","#F986AE","#59D9B1","#FFBE58","#58B6FA","#DE73EC"};
 DenState21 den21=new DenState21();
 Window denWindow21;
 DenArt21 denArt21;
 bool denInit21,temporaryDen21;
 string denFile21 {get{return System.IO.Path.Combine(home,"aba-den.json");}}
 string DenStats21(){
  return "龙窝藏品 "+den21.Count+" / "+cache21.Length+"    回窝 "+den21.Visits+" 次\n"
    +String.Join("、",cache21,0,den21.Count)+"\n正在展示「"+cache21[den21.Selected]+"」"
    +(den21.Count==cache21.Length?"。已经集齐！":"。再翻 "+(den21.Visits%2+1)+" 次就有新藏品。");
 }
 void SaveDen21(){
  try{File.WriteAllText(denFile21,new JavaScriptSerializer().Serialize(den21));}
  catch{Quip19("藏品先存在我脑袋里了。");}
 }
 void InitDen21(){
  if(denInit21)return;denInit21=true;
  try{if(File.Exists(denFile21))den21=new JavaScriptSerializer().Deserialize<DenState21>(File.ReadAllText(denFile21))??den21;}catch{}
  den21.Visits=Math.Max(0,Math.Min(999999,den21.Visits));
  den21.Selected=Math.Max(0,Math.Min(den21.Count-1,den21.Selected));
  RefreshDen21();
 }
 void RefreshDen21(){
  if(!denInit21||closing||!IsLoaded||WindowState!=WindowState.Normal)return;
  if(!den21.Shown&&!temporaryDen21){if(denWindow21!=null&&denWindow21.IsVisible)denWindow21.Hide();return;}
  if(denWindow21==null){
   denArt21=new DenArt21{State=den21};
   var w=new Window{Owner=this,Topmost=Topmost,ShowActivated=false,ShowInTaskbar=false,
    ResizeMode=ResizeMode.NoResize,WindowStyle=WindowStyle.None,AllowsTransparency=true,
    Title="阿巴龙 · 藏星窝",Background=null,Content=denArt21,Focusable=false};
   denWindow21=w;
   denArt21.Seat(false);stage.Children.Insert(0,denArt21.Behind);
   denArt21.Cursor=Cursors.Hand;
   BedWire29();
   denArt21.MouseRightButtonUp+=delegate(object sender,MouseButtonEventArgs e){
    e.Handled=true;var m=new ContextMenu{PlacementTarget=denArt21};
    DenItems21(m);menuOpen=true;m.Closed+=delegate{menuOpen=false;};m.IsOpen=true;
   };
   w.Closed+=delegate{stage.Children.Remove(denArt21.Behind);denWindow21=null;denArt21=null;};
   DenUpdate21();
  }
  double width=BedWidth30();
  denWindow21.Topmost=Topmost;
  denWindow21.Width=width;denWindow21.Height=BedPixels30(denArt21.Ink.Height);
  if(BedBusy29)return;
  denWindow21.Left=BedLeft29(width);
  denWindow21.Top=BedFloor29();
  if(!denWindow21.IsVisible)denWindow21.Show();
 }
 void DenUpdate21(){
  if(denArt21==null)return;
  denArt21.ToolTip=DenStats21()+"\n单击回窝或叫醒，拖动搬家，甩手弹飞，右键布置";
  denArt21.Pose(0,0);
 }
 void DenMenu21(ContextMenu menu){
  var group=new MenuItem{Header="藏星窝 · "+den21.Count+" / 6",Padding=new Thickness(8,5,12,5)};
  DenItems21(group);menu.Items.Add(group);
 }
 void DenItems21(ItemsControl menu){
  if(den21.Shown){
   var toss=new MenuItem{Header="弹飞小窝！"};
   toss.Click+=delegate{BedLaunch29();};menu.Items.Add(toss);
  }
  InputItems24(menu);
  var title=new MenuItem{Header="回窝翻东西   ·   已翻 "+den21.Visits+" 次"};
  title.Click+=delegate{Manual("den");};menu.Items.Add(title);
  foreach(string key in homes23){
   if(key=="den")continue;
   string action=key;var item=new MenuItem{Header=planLabels[Array.IndexOf(planNames,key)]};
   item.Click+=delegate{Manual(action);};menu.Items.Add(item);
  }
  var move=new MenuItem{Header=den21.Right?"搬到左下角":"搬到右下角"};
  move.Click+=delegate{if(ac!=null&&IsNest23(ac.action))InterruptPlay();Dismount31(false);BedStop29();den21.Landing=null;den21.Right=!den21.Right;den21.Shown=true;SaveDen21();RefreshDen21();};menu.Items.Add(move);
  var show=new MenuItem{Header=den21.Shown?"收起小窝":"摆出小窝"};
  show.Click+=delegate{if(ac!=null&&IsNest23(ac.action))InterruptPlay();Dismount31(false);BedStop29();den21.Shown=!den21.Shown;SaveDen21();RefreshDen21();};menu.Items.Add(show);
  menu.Items.Add(new Separator());
  for(int i=0;i<cache21.Length;i++){
   int index=i;
   var item=new MenuItem{Header=(i<den21.Count?cache21[i]:"再翻 "+(2*i-1-den21.Visits)+" 次解锁"),
    IsEnabled=i<den21.Count,IsChecked=i==den21.Selected};
   item.Click+=delegate{den21.Selected=index;SaveDen21();DenUpdate21();};menu.Items.Add(item);
  }
 }
 static readonly string[] homes23={"den","nestwatch","nesttidy","nestdash","nestloop","nestnap"};
 static bool IsNest23(string id){return Array.IndexOf(homes23,id)>=0;}
 double due23=9,near23,duck23;
 bool wake23,door23;
 string last23="";
 bool HomeCall23(){
  if(BedBusy29||!denInit21||!den21.Shown||!prefs.Reflex||Acting||watching||Thinking||ball!=null||
     phase==8||phase>=10||DateTime.UtcNow<protectedUntil||DateTime.UtcNow<autoUntil||
     System.Windows.Forms.Control.MouseButtons!=System.Windows.Forms.MouseButtons.None)return false;
  double now=time16.Elapsed.TotalSeconds;
  var m=System.Windows.Forms.Cursor.Position;
  bool near=(new Point(m.X/ratio,m.Y/ratio)-DenTarget21()).Length<size*.54;
  if(!near)near23=now;
  bool knock=near&&now-near23>1.4&&now-near23<4;
  if(now<due23&&!(knock&&now>due23-26))return false;
  bool tired=nest!=null&&nest.Energy<32;
  string key=knock?"nestwatch":tired||away?"nestnap":((DateTime.UtcNow-returnedAt).TotalSeconds<12?"nestdash":"");
  if(key==""){
   int start=rnd.Next(5);
   for(int i=0;i<5;i++){
    string option=homes23[(i+start)%5];
    if(option==last23||((activityKind>=2&&activityKind<=4)&&(option=="nestdash"||option=="nestloop")))continue;
    key=option;break;
   }
  }
  if(key=="")return false;
  return DispatchAction(key,IntPtr.Zero,"","归巢");
 }
 Point DenTarget21(){
  double width=BedWidth30();
  return new Point(Clamp(BedLeft29(width)+width*.5,area.Left+.5*size,area.Right-.5*size),Ground+size*.33+SeatDrop30());
 }
 void SetupDen21(AcrobatRun a){
  if(!denInit21&&IsLoaded)InitDen21();
  temporaryDen21=!den21.Shown;RefreshDen21();
  a.to=DenTarget21();last23=a.action;wake23=door23=false;duck23=0;
  a.entry=(int)Clamp(17+(a.to-a.launch).Length/16,21,180);
  a.length=a.action=="nestnap"?245:a.action=="nestwatch"?159:a.action=="nestdash"?41:a.action=="nesttidy"?106:a.action=="nestloop"?50:119;
 }
 void Treasure23(){
  int old=den21.Count;
  den21.Visits=Math.Min(999999,den21.Visits+1);
  bool unlocked=den21.Count>old;
  if(unlocked)den21.Selected=den21.Count-1;
  SaveDen21();DenUpdate21();Pop();
  Quip19(unlocked?"捡到"+cache21[den21.Selected]+"！":den21.Count==6?"六颗都在，一颗没少！":"再翻一次，肯定还有宝贝。");
  Field("den visit "+den21.Visits+" items "+den21.Count);
 }
 void DenPose23(Point p,int anim,double squash,double tilt){
  AcRender(p,tilt,anim);
  double scale=1-squash;
  pic.RenderTransform=new ScaleTransform(scale,scale,0,size*.38);
  // The seat hides the soles even when the sleeping pose lowers the knees.
  pic.Clip=seated23?new RectangleGeometry(new Rect(0,0,size,Clamp((area.Bottom-ClockSpace17+SeatDrop30()-.19*size-Top-headroom17-52-.88*size*squash)/scale,0,size))):null;
 }
 bool DenStep21(AcrobatRun a,double mx,double my,bool pressed){
  int j=++a.tick-a.entry;
  a.to=DenTarget21();
  double side=den21.Right?-1:1;
  bool nap=a.action=="nestnap",peek=a.action=="nestwatch",dash=a.action=="nestdash",loop=a.action=="nestloop",tidy=a.action=="nesttidy";
  Point p=a.to;
  if(j<0){
   double u=(double)a.tick/a.entry,b=Math.Sin(Math.PI*u);
   p=a.launch+(a.to-a.launch)*EaseAct(u);
   double arc=nap?.21:dash?.79:tidy?.34:.51;
   p.Y-=Math.Min(p.Y-area.Top-size*.5,size*arc*b*(tidy?Math.Abs(Math.Cos(u*3*Math.PI)):1));
   if(peek)p.X+=side*b*size*.29;
   Seat23(Math.Abs(p.X-a.to.X)<size*.23&&Math.Abs(p.Y-a.to.Y)<Math.Min(size*.21,104-size*.17));
   DenPose23(p,2,0,-side*b*11);return true;
  }
  bool near=Math.Abs(mx-p.X)<size*.57&&Math.Abs(my-p.Y)<size*.55;
  if(!near)door23=true;
  if(j<a.length&&j>11&&(wake23||nap&&j>52&&door23&&near||peek&&j>63&&near&&!pressed)){
   a.length=j;Quip19(nap?"醒了醒了……":"来了！");
  }
  if(j<a.length){
   Seat23(true);
   if(j==0)Field("seated "+a.action);
   double nod=Math.Sin(j*.25),env=EaseAct(j/14.0)*(1-EaseAct((j-a.length+17)/17.0));
   double shrink=.095*env+.065*Math.Sin(Math.PI*Clamp(j/17.0,0,1));
   int anim=0;double lift=0;
   if(nap){
    shrink+=env*(.139+.022*Math.Sin(j*.077));roll19=-side*.29*env;anim=j>17&&j<a.length-15?3:0;
    if(j==129&&nest!=null){int before=nest.Energy;nest.Energy=Math.Min(100,before+7);SaveCare();Field("nest energy +"+(nest.Energy-before));}
   }else if(peek){
    duck23+=((near?.03:.19+.15*Math.Cos(j*.119))-duck23)*.15;
    shrink+=env*duck23;look19=Clamp((mx-p.X)/size,-.62,.62)*env;
    roll19=side*.25*env*Math.Sin(j*.101);p.X+=side*size*env*(.10+.1*Math.Sin(j*.101));
    if(j==44)Quip19("从这里能看见你。");
   }else if(tidy){
    p.X+=side*.12*size*env*(1+nod);p.Y-=size*.104*env*Math.Abs(Math.Cos(j*.25));
    roll19=.24*nod*env;reach19=.9*env;shrink+=.08*env*nod*nod;
   }else if(dash||loop){
    shrink+=.23*EaseAct(j/(double)a.length);roll19=-side*.23*env;reach19=env;look19=side*env*.54;
   }else{
    roll19=side*env*(.12+.18*nod);look19=side*env*.37;reach19=.92*env;
    lift=EaseAct((j-40)/21.0)*(1-EaseAct((j-88)/26.0));
    if(j==62)Treasure23();if(j>=63)anim=4;
    denArt21.Pose(lift,lift*1.5);
   }
   DenPose23(p,anim,shrink,0);return true;
  }
  int k=j-a.length;
  if(k==0){Field("leaving "+a.action);denArt21.Pose(0,0);}
  bool turn=loop&&k<72&&!wake23;
  if(loop&&!wake23&&!turn)k-=72;
  if(turn&&k==32)Quip19("等等，宝石！");
  double distance=turn?1.42:dash?3.1:nap?1.03:peek?1.36:tidy?1.68:2.02;
  double u2=turn?1-Math.Abs(k-36)/36.0:Clamp(k/(dash?51.0:46.0),0,1);
  double h=turn?Math.Sin(Math.PI*k/72):Math.Sin(Math.PI*u2);
  double path=EaseAct(u2);
  p.X=Clamp(p.X+side*size*distance*path,area.Left+size*.5,area.Right-size*.5);
  if(!turn)p.Y+=size*.17*path;
  p.Y-=Math.Min(Math.Max(0,p.Y-area.Top-size*.5),size*(turn?.46:dash?1.32:nap?.18:peek?.43:.68))*h;
  if(tidy)p.Y=a.to.Y+.17*size*path-.4*size*h*Math.Abs(Math.Cos(Math.PI*u2*2));
  Seat23(Math.Abs(p.X-a.to.X)<size*.25&&Math.Abs(p.Y-a.to.Y)<Math.Min(size*.21,104-size*.17));
  roll19=side*h*(turn&&k>=36?-.32:.24);reach19=.55*h;look19=roll19;
  DenPose23(p,h>.1?2:0,(dash||loop?.23:.09)*(1-EaseAct(u2*6)),side*h*7);
  if(!turn&&u2>=1){
   Field("finished "+a.action);StopAct();Mode(0,85);
   if(a.encore!=null&&a.encore.Count>0)Next19(a.encore);
  }
  return true;
 }
 void ClearDen21(){
  if(ac==null||!IsNest23(ac.action))return;
  Seat23(false);due23=time16.Elapsed.TotalSeconds+rnd.Next(48,87);
  if(denArt21!=null)denArt21.Pose(0,0);
  if(temporaryDen21){temporaryDen21=false;if(denWindow21!=null&&!den21.Shown)denWindow21.Hide();}
 }
 double BedPixels30(int pixels){return Math.Round(Math.Round(size*1.09)*pixels*ratio/696.0)/ratio;}
 double BedWidth30(){return BedPixels30(denArt21==null?696:denArt21.Ink.Width);}
 double SeatDrop30(){
  if(denArt21==null)return 0;
  var crop=denArt21.Ink;
  return BedPixels30(564-crop.Y-crop.Height)+3;
 }
 double BedLeft29(double width){
  double room=Math.Max(0,area.Width-width);
  return Math.Round((area.Left+room*Clamp(den21.Landing??(den21.Right?1.0:0.0),0,1))*ratio)/ratio;
 }
 bool bedDown29,bedMoved29,bedAir29,bedOccupied29;
 bool BedBusy29{get{return bedDown29||bedAir29;}}
 double bx29,by29,bvx29,bvy29,bedV29,bedH29,stamp29,bedLast29;
 int bedContact29,hitMask29;
 Point press29,offset29,prev29;
 readonly System.Collections.Generic.Queue<Toss22> trail29=new System.Collections.Generic.Queue<Toss22>();
 Point Pointer29(){
  var p=System.Windows.Forms.Cursor.Position;return new Point(p.X/ratio,p.Y/ratio);
 }
 void BedWire29(){
  denArt21.RenderTransformOrigin=new Point(.5,.7);
  denArt21.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
   e.Handled=true;
   BeginBedDrag31();
  };
  denArt21.MouseMove+=delegate{if(bedDown29)BedDrag29();};
  denArt21.MouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e){
   if(!bedDown29)return;e.Handled=true;BedDrag29();bedDown29=false;denArt21.ReleaseMouseCapture();
   if(!bedMoved29){
    if(ac!=null&&IsNest23(ac.action)&&!ac.returning){if(ac.tick<ac.entry+ac.length)wake23=true;return;}
    Manual("den");return;
   }
   var first=trail29.Peek();
   double k=(1-EaseAct((time16.Elapsed.TotalSeconds-bedLast29-.045)/.075))/(30*Clamp(bedLast29-first.t,.021,.105));
   BedFly29(Clamp((prev29.X-first.x)*k,-72,72),Clamp((prev29.Y-first.y)*k,-80,80));
  };
  denArt21.LostMouseCapture+=delegate{if(bedDown29){bedDown29=false;if(bedMoved29&&!closing)BedFly29(0,0);}};
 }
 void BeginBedDrag31(){
   if(!denArt21.CaptureMouse())return;
   bedDown29=true;bedMoved29=bedAir29;bedAir29=false;
   bx29=denWindow21.Left;by29=denWindow21.Top;
   press29=prev29=Pointer29();offset29=new Point(press29.X-bx29,press29.Y-by29);
   trail29.Clear();bedLast29=time16.Elapsed.TotalSeconds;
   trail29.Enqueue(new Toss22{x=press29.X,y=press29.Y,t=bedLast29});
   bedOccupied29=seated23;
 }
 void BedTake29(){
  bedOccupied29=seated23;
  if(temporaryDen21){temporaryDen21=false;den21.Shown=true;}
  if(ac!=null&&IsNest23(ac.action))InterruptPlay();
  if(bedOccupied29)StartRide31();
 }
 void BedDrag29(){
  var p=Pointer29();if(p==prev29)return;
  double t=time16.Elapsed.TotalSeconds;
  if(t-bedLast29>.12){trail29.Clear();trail29.Enqueue(new Toss22{x=prev29.X,y=prev29.Y,t=t-.033});}
  while(trail29.Count>1&&t-trail29.Peek().t>.085)trail29.Dequeue();
  trail29.Enqueue(new Toss22{x=p.X,y=p.Y,t=t});prev29=p;bedLast29=t;
  if(!bedMoved29){if((p-press29).Length<5)return;bedMoved29=true;BedTake29();}
  bx29=Clamp(p.X-offset29.X,area.Left,area.Right-denWindow21.Width);
  by29=Clamp(p.Y-offset29.Y,area.Top+(riding31?Math.Max(0,.50*size-denWindow21.Height*.42):0),BedFloor29());
  denArt21.RenderTransform=Transform.Identity;
  denWindow21.Left=bx29;denWindow21.Top=by29;
 }
 double BedFloor29(){return Math.Max(area.Top,area.Bottom-denWindow21.Height);}
 void BedLaunch29(){
  if(denWindow21==null||bedDown29)return;
  BedTake29();bx29=denWindow21.Left;by29=denWindow21.Top;
  BedFly29((bx29+denWindow21.Width*.5<area.Left+area.Width*.5?1:-1)*Clamp(area.Width*.033,32,70),
    -Math.Sqrt(2*Gravity22*(by29-area.Top)+25*25));
 }
 void BedFly29(double ax,double ay){
  bvx29=ax;bvy29=ay;bedAir29=true;stamp29=time16.Elapsed.TotalSeconds;
  bedV29=bedH29=0;hitMask29=0;
  bool fast=Math.Abs(ax)+Math.Abs(ay)>10;
  if(riding31){Quip19(fast?"我要下床！不是上天！":"我还没睡醒呢……");}
  else if(stamp29>cool31)Quip19(fast?"谁给床装的翅膀？！":"搬家啦？我记住这儿了。");
  due23=stamp29+18;protectedUntil=DateTime.UtcNow.AddSeconds(4);
 }
 void BedStop29(){
  bedAir29=bedDown29=false;
  if(denArt21!=null){if(denArt21.IsMouseCaptured)denArt21.ReleaseMouseCapture();denArt21.RenderTransform=Transform.Identity;}
 }
 void BedTick29(){
  if(!bedAir29||denWindow21==null||closing)return;
  double now=time16.Elapsed.TotalSeconds,dt=Clamp((now-stamp29)*30,.01,2.4);stamp29=now;
  double right=Math.Max(area.Left,area.Right-denWindow21.Width);
  double ceiling=riding31?Math.Min(BedFloor29(),area.Top+Math.Max(0,.50*size-denWindow21.Height*.42)):area.Top;
  bool rest=Body29(dt,area.Left,right,ceiling,BedFloor29(),ref bx29,ref by29,ref bvx29,ref bvy29,ref bedV29,ref bedH29,out bedContact29);
  if(riding31&&(bedContact29&8)!=0){
   bvy29*=.59;bvx29*=.66;
   if(Math.Abs(bvy29)<5)bvy29=0;
  }
  hitMask29|=bedContact29;
  denWindow21.Left=bx29;denWindow21.Top=by29;
  if(bedContact29!=0)denArt21.RenderTransformOrigin=new Point((bedContact29&1)!=0?0:(bedContact29&2)!=0?1:.5,(bedContact29&4)!=0?0:(bedContact29&8)!=0?1:.5);
  denArt21.RenderTransform=new ScaleTransform(1+.052*bedV29-.105*bedH29,1-.11*bedV29+.045*bedH29);
  if(!rest)return;
  BedStop29();
  den21.Landing=Clamp((bx29-area.Left)/Math.Max(1,right-area.Left),0,1);
  den21.Right=den21.Landing.Value>.5;SaveDen21();RefreshDen21();
 }
}
