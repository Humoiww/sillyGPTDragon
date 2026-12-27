using System;
using System.Windows;
using System.Windows.Media;

partial class Dragon {
 // Positions in this file are sprite centres, in the same DIPs as PlayBounds.
 sealed class AcrobatRun {
  public string action;
  public TugState21 tug;public int pressWait21;
  public IntPtr handle;
  public Rect before;
  public double side,dx,dy,sway,bounce;
  public int tick,entry,length,missAt=-1;
  public double missStart=-1,drop;
  public int caught,duck=-100,saveFace;public double shyness;public bool antic;public System.Collections.Generic.Queue<string> encore;
  public Point launch;
  public double inset;public bool wall;public bool moving,standing,inside,grip,returning;public int index,landingTicks;public double rise;public Point from,to;
 }
 AcrobatRun ac;
 double panic17,slip17,flap17;
 double lastMiss17=-100;
 void ResetSlip17(){panic17=slip17=flap17=0;}
 void Miss17(AcrobatRun a,ref int j,ref Point p){
  if(a.missAt<0||j<a.missAt)return;
  double now=time16.Elapsed.TotalSeconds;
  if(a.missStart<0){
   a.missStart=lastMiss17=now;
   a.drop=Math.Min(size*.27,Math.Max(0,Ground+size*.5-p.Y+Travel16(a,j)-4));
   if(a.drop<size*.06){a.missAt=-1;return;}
   Field("slipped; wing recovery");
  }
  double t=(now-a.missStart)/1.18;
  if(t>=1){ResetSlip17();a.missAt=-1;a.saveFace=49;Field("grip restored");return;}
  // Pause just the ascent. Accelerate into the drop, brake with the wings,
  // then pull back to exactly the same handhold before resuming.
  --a.tick;--j;
  double fall=Clamp(t/.32,0,1);
  slip17=a.drop*fall*fall*(3-2*fall)*(1-EaseAct((t-.38)/.58));
  panic17=EaseAct(t/.13)*(1-EaseAct((t-.66)/.34));
  flap17=2*Math.PI*(5.35*t-1.28*t*t);
  p.Y+=slip17;
  // Open room for the wings while both hands are clear of the frame.
  if(a.inside)p.X-=a.side*size*.245*EaseAct((panic17-.50)*2);
 }
 bool Acting {get{return ac!=null;}}
 string ActLabel {get{
  if(ac==null)return "待机";
  if(ac.tug!=null)return ac.tug.flying?"拔河弹飞":"你在抢窗框！";
  if(ac.antic)return planLabels[Array.IndexOf(planNames,ac.action)];
  switch(ac.action){
   case "climb":return "扒窗爬墙";
   case "haul":return "拖走窗口";
   case "nudge":return "撞一下";
   case "peek":return "探头偷看";
   case "orbit":return "绕窗巡逻";
   default:return "窗口搭车";
  }
 }}
 static double EaseAct(double t){t=Clamp(t,0,1);return t*t*(3-2*t);}
 static double MixAct(double a,double b,double t){return a+(b-a)*t;}
 // Contact is computed in desktop coordinates; side selects the frame edge,
 // facing selects the actual 3D render, independently of which side has room.
 double Facing(AcrobatRun a){return a.inside?-a.side:a.side;}
 Point OrbitPoint(AcrobatRun a,Rect r,double t){
  double l=Math.Max(r.Left-size*.19,area.Left+size*.50),rr=Math.Min(r.Right+size*.19,area.Right-size*.50);
  double top=Math.Max(r.Top-size*.19,area.Top+size*.50),bottom=Math.Min(r.Bottom+size*.19,Ground+size*.5);
  double theta=2*Math.PI*(t-Math.Sin(4*Math.PI*t)*.17/(4*Math.PI))*a.side;
  double c=Math.Cos(theta),s=Math.Sin(theta);
  return new Point((l+rr)*.5+(rr-l)*.5*s*(1+.37*c*c),(top+bottom)*.5-(bottom-top)*.5*c*(1+.37*s*s));
 }
 [System.Runtime.InteropServices.DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")]
 static extern int FramePixels(IntPtr h,int attr,out Box b,int count);
 double EdgeInset(AcrobatRun a,Rect r){
  Box b;if(a.wall||IsZoomed(a.handle)||FramePixels(a.handle,9,out b,16)!=0)return 0;
  return Clamp(a.side>0?r.Right-b.R/ratio:b.L/ratio-r.Left,0,15);
 }
 Point AcLanding(AcrobatRun a,Rect r){
  if(a.standing)return new Point(r.Left+r.Width*(a.side>0?.68:.32),r.Top-.416*size);
  if(a.action=="orbit")return OrbitPoint(a,r,0);
  double edge=a.side<0?r.Left:r.Right;
  double top=Math.Max(area.Top+size*.50,r.Top+.07*size);
  double low=Math.Min(Ground+size*.5,r.Bottom-.16*size);
  double y0=a.action=="climb"?top+a.rise:Clamp(r.Top+r.Height*(a.action=="peek"?.34:.52),top,low);
  return new Point(Clamp(edge-a.side*a.inset,area.Left+3/ratio,area.Right-3/ratio)+Facing(a)*size*.165,Math.Min(low,y0));
 }
 bool StartAct(string action,IntPtr h){
  bool wall=h==IntPtr.Zero&&action=="climb";
  if(held||(!wall&&h==IntPtr.Zero)||WindowState!=WindowState.Normal)return false;
  Rect r=area;
  if(!wall&&(!PlayBounds(h,out r)||!r.IntersectsWith(area)))return false;
  var a=new AcrobatRun{wall=wall,action=action,handle=h,before=r,launch=new Point(x+size*.5,y+size*.5)};
  double left=r.Left-area.Left,right=area.Right-r.Right;
  double up=r.Top-area.Top,down=area.Bottom-r.Bottom;
  a.side=left<.52*size&&right>left?1:right<.52*size&&left>right?-1:a.launch.X<r.Left+r.Width*.5?-1:1;
  switch(action){
   case "climb":
    double gap=Math.Min(Ground+size*.5,r.Bottom-.16*size)-Math.Max(area.Top+size*.50,r.Top+.07*size);
    a.rise=Clamp(gap,0,1.52*size);
    a.length=24+(int)Math.Ceiling(a.rise/(size*.19)*19);
    if(a.rise>.53*size&&time16.Elapsed.TotalSeconds-lastMiss17>45&&rnd.NextDouble()<.29)a.missAt=(int)(a.length*(.45+.19*rnd.NextDouble()));break;
   case "perch":a.standing=up>=.83*size;a.length=172;break;
   case "orbit":a.length=(int)Clamp((r.Width+r.Height)*.176,150,375);break;
   case "peek":a.length=91;break;
   case "haul":
   case "nudge":
    bool haul=action=="haul";
    double max=haul?Math.Min(266,area.Width*.19):34;
    double roomX=Math.Max(0,Math.Max(left,right)-10);
    double roomY=Math.Max(0,Math.Max(up,down)-10);
    if(Math.Max(roomX,roomY)<(haul?49:12)){
     PlayReason="这扇窗太大啦，给我留点拖动的空隙。";return false;
    }
    double sign=right>left?1:-1;
    a.dx=sign*Math.Min(max,roomX*(haul?.71:.89));
    double rise=roomX<38?max:haul?Math.Min(66,Math.Abs(a.dx)*.32):4;
    a.dy=(down>up?1:-1)*Math.Min(rise,roomY*.67);
    if(Math.Abs(a.dx)>32||!haul)a.side=haul?sign:-sign;
    a.length=haul?109:44;
    break;
   default:return false;
  }
  StopAct();
  if(action=="haul"||action=="nudge"){
   if(!StartPlayMove(h))return false;
   a.moving=true;
  }
  double space=a.side<0?left:right;
  a.inside=space-Math.Max(0,a.side*a.dx)<.67*size;
  a.grip=!a.standing&&action!="orbit";
  a.inset=EdgeInset(a,r);

  var reach=AcLanding(a,r)-a.launch;
  a.entry=(int)Clamp(reach.Length/18+14,20,110);
  ac=a;pause=false;frame=0;
  return true;
 }
 void StopAct(){
  var a=ac;if(a==null)return;
  EndAntic19();ResetSlip17();ac=null;
  if(a.moving)FinishPlayMove(a.handle);
  pic.Clip=null;pic.RenderTransform=flip;
  // Let gravity take over even when a window disappears mid-flight.
  age=0;limit=180;phase=5;vx=0;vy=0;ledge=IntPtr.Zero;
 }
 bool AcFall(){
  StopAct();
  Draw(2);
  return true;
 }
 void AcRender(Point p,double angle,int anim){
  double dx=p.X-size*.5-x,dy=p.Y-size*.5-y;
  double amt=Math.Min(1,32/Math.Max(1,Math.Sqrt(dx*dx+dy*dy)));
  x+=dx*amt;y+=dy*amt;
  bank16=angle;
  Draw(anim);
 }
 void StartGlide(AcrobatRun a){
  
  EndAntic19();ResetSlip17();a.returning=true;a.tick=0;pic.Clip=null;
  a.from=new Point(x+size*.5,y+size*.5);
  double drift=Clamp(area.Left+area.Width*.5-a.from.X,-size*.86,size*.86);
  a.to=new Point(Clamp(a.from.X+drift,area.Left+size*.5,area.Right-size*.5),Ground+size*.5);
  a.landingTicks=(int)Clamp((a.to-a.from).Length/12+17,23,78);
 }
 bool ActStep(){
  var a=ac;if(a==null)return false;
  if(a.returning){
   double u=Clamp(++a.tick/(double)a.landingTicks,0,1),e=EaseAct(u);
   Point arrive=a.from+(a.to-a.from)*e;
   arrive.Y-=Math.Sin(Math.PI*u)*Math.Min(size*.13,Math.Max(0,a.from.Y-area.Top-size*.50));
   AcRender(arrive,Math.Sign(a.to.X-a.from.X)*Math.Sin(u*Math.PI*2)*5,u>.94?0:2);
   if(u>=1){
    StopAct();Mode(0,110);
    if(a.encore!=null&&a.encore.Count>0)Next19(a.encore);
   }
   return true;
  }
  Rect r=area;
  if(a.antic)return AnticStep19(a);
  if(CheckTug21())return TugTick21(a);
  if(!a.wall&&(!PlayBounds(a.handle,out r)||!r.IntersectsWith(area)||a.tick%10==0&&!PlayExposed(a.handle))){
   if(a.moving){FinishPlayMove(a.handle);a.moving=false;}
   StartGlide(a);return true;
  }
  int j=++a.tick-a.entry;

  Point p=AcLanding(a,r);
  double face=Facing(a);
  if(j<0){
   double u=(double)a.tick/a.entry,e=EaseAct(u),arc=Math.Sin(Math.PI*u);
   var at=a.launch+(p-a.launch)*e;
   at.Y-=Math.Min(size*.38,Math.Max(0,Math.Min(a.launch.Y,p.Y)-area.Top-size*.45))*arc;
   bool turn=a.grip&&j>=-12;
   a.index=ClampIndex(j+12,11);
   AcRender(at,turn?0:Math.Sign(p.X-a.launch.X)*arc*5,turn?8:2);
   return true;
  }
  if(j>a.length){
   if(a.grip&&j<=a.length+12){
    a.index=12-(j-a.length);
    AcRender(new Point(x+size*.5,y+size*.5),0,8);return true;
   }
   Field("finished "+a.action);StartGlide(a);return true;
  }
  double t=(double)j/a.length,angle=0;
  int anim=7;a.index=(j/2)%24;
  switch(a.action){
   case "climb":{
    // One complete hand-over-hand cycle ascends 0.19 body heights.
    if(a.saveFace>0){
     --j;--a.tick;--a.saveFace;
     if(a.saveFace==23)Quip19("我刚才在测试重力。");
    }else Miss17(a,ref j,ref p);
    double travel=Travel16(a,j);
    p.Y-=travel;
    if(j>=5&&j<=a.length-19){
     anim=5;a.index=((int)Math.Round(travel*24/(.19*size)))%24;
    }
    break;
   }
   case "haul":case "nudge":{
    bool pull=a.action=="haul";
    double ease=pull?EaseAct((j-10)/55.0):EaseAct((j-7)/8.0)*(1-EaseAct((j-16)/18.0));
    int lastStep=pull?65:34;
    if(j>=7&&j<=lastStep){
     // Give system and custom title bars time to start their drag loops.
     if(System.Windows.Forms.Control.MouseButtons!=System.Windows.Forms.MouseButtons.None){
      if(++a.pressWait21>16){FinishPlayMove(a.handle);a.moving=false;StartGlide(a);return true;}
      --a.tick;AcRender(p,0,6);return true;
     }
     a.pressWait21=0;
     if(!MovePlayWindow(a.handle,a.before.Left+a.dx*ease,a.before.Top+a.dy*ease)){if(a.tug!=null||CheckTug21())return TugTick21(a);FinishPlayMove(a.handle);a.moving=false;StartGlide(a);return true;}
     if(!PlayBounds(a.handle,out r))return AcFall();
     p=AcLanding(a,r);
     if(j==lastStep){FinishPlayMove(a.handle);a.moving=false;}
    }
    anim=6;a.index=ClampIndex((int)Math.Round((j-4)*23.0/(lastStep-1)),23);
    if(j==(pull?65:15))Pop();
    break;
   }
   case "peek":{
    double hide=EaseAct(t/.23)*(1-EaseAct((t-.71)/.29));
    double reveal=EaseAct((t-.22)/.22)*(1-EaseAct((t-.55)/.19));
    p.X+=size*face*(a.inside?-.095*hide+.23*reveal:-.245*hide+.375*reveal);
    p.Y+=size*(.05*hide-.112*reveal);
    if(!a.inside){
     double cut=Clamp(.335+.245*hide-.375*reveal,0,1)*EaseAct(hide*4);
     pic.Clip=new RectangleGeometry(new Rect(face>0?size*cut:0,0,size*(1-cut),size));
    }
    break;
   }
   case "orbit":{
    p=OrbitPoint(a,r,t);
    double dx=p.X-x-size*.5;
    a.sway=.8*a.sway+.2*Clamp(dx*.45,-7,7);
    angle=a.sway;anim=2;break;
   }
   case "perch":{
    a.sway=Clamp(.76*a.sway+.24*(r.Left-a.before.Left),-12,12);
    a.bounce=Clamp(.72*a.bounce+.28*(r.Top-a.before.Top),-12,12);
    a.before=r;
    angle=-a.sway*(a.standing?.5:.15);
    p.Y-=a.bounce*.24;anim=a.standing?0:7;break;
   }
  }
  AcRender(p,angle,anim);
  return true;
 }
 static int ClampIndex(int i,int cap){return Math.Max(0,Math.Min(cap,i));}
}
