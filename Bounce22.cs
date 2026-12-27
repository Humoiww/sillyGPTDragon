using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media.Media3D;

partial class Dragon {
 // Velocities use DIPs per nominal 1/30 s. Mouse motion is sampled separately
 // from the rendering timer, including the release between render ticks.
 struct Toss22 {public double t,x,y;}
 readonly Queue<Toss22> toss22=new Queue<Toss22>();
 double lastMotion22,stamp22,vertical22,side22,fxTime22=-1;
 int contact22;
 bool Springing22{get{return !held&&(ac==null?phase==5:(ac.action=="bounce"||ac.tug!=null&&ac.tug.flying)&&!ac.returning);}}
 void ResetSpring22(){stamp22=vertical22=side22=0;contact22=0;}
 void BeginThrow22(double cx,double cy,double t){
  toss22.Clear();lastMotion22=t;px=cx;py=cy;vx=vy=0;ResetSpring22();
  toss22.Enqueue(new Toss22{x=cx,y=cy,t=t});
 }
 void SampleThrow22(double cx,double cy,double t){
  if(cx==px&&cy==py)return;
  if(Math.Abs(cx-grabX-x)+Math.Abs(cy-grabY-y)>2)moved=true;
  if(t-lastMotion22>.12){
   toss22.Clear();toss22.Enqueue(new Toss22{x=px,y=py,t=t-.033});
  }
  while(toss22.Count>1&&(t-toss22.Peek().t>.085||toss22.Count>=96))toss22.Dequeue();
  toss22.Enqueue(new Toss22{x=cx,y=cy,t=t});
  lastMotion22=t;px=cx;py=cy;
 }
 void Release22(double cx,double cy,double t){
  SampleThrow22(cx,cy,t);
  vx=vy=0;
  if(!moved||toss22.Count<2)return;
  x=Clamp(cx-grabX,area.Left,area.Right-size);
  y=Clamp(cy-grabY,area.Top,Ground);
  var first=toss22.Peek();
  double release=1-EaseAct((t-lastMotion22-.045)/.075);
  double k=release/(30*Clamp(lastMotion22-first.t,.021,.095));
  vx=Clamp((cx-first.x)*k,-72,72);
  vy=Clamp((cy-first.y)*k,-80,80);
  toss22.Clear();
 }
 const double Gravity22=1.40;
 void Launch22(){
  ResetSpring22();
  vx=(x+size*.5<area.Left+area.Width*.5?1:-1)*Clamp(area.Width*.029,29,70);
  vy=-Math.Sqrt(2*Gravity22*Math.Max(0,y-area.Top)+31*31);
 }
 // Integrate in short substeps. The two axes resolve independently, so a
 // diagonal corner hit reverses both normals without reversing either twice.
 bool Integrate22(double frames){
  return Body29(frames,area.Left,area.Right-size,area.Top,Ground,ref x,ref y,ref vx,ref vy,ref vertical22,ref side22,out contact22);
 }
 bool Body29(double frames,double left,double right,double top,double floor,ref double x,ref double y,ref double vx,ref double vy,ref double vertical22,ref double side22,out int contact22){
  x=Clamp(x,left,right);y=Clamp(y,top,floor);
  double e=Clamp(prefs.Elasticity22,.35,.91);
  int n=Math.Max(1,(int)Math.Ceiling(frames*6));
  double dt=frames/n;
  contact22=0;
  for(int k=0;k<n;k++){
   vertical22*=Math.Exp(-.39*dt);side22*=Math.Exp(-.39*dt);
   if(right-left<1){x=left;vx=0;}
   else{
    x+=vx*dt;vx*=Math.Exp(-.0032*dt);
    if((x<=left&&vx<0)||(x>=right&&vx>0)){
     bool onLeft=vx<0;contact22|=onLeft?1:2;
     side22=Math.Min(1,Math.Abs(vx)/42);
     x=onLeft?left+(left-x)*e:right-(x-right)*e;
     vx=-vx*e;
    }
   }
   if(floor-top<1){y=floor;vy=0;}
   else if(y<floor||vy!=0){
    y+=(vy+.5*Gravity22*dt)*dt;
    vy=Math.Min(vy+Gravity22*dt,96);
    if(y<=top&&vy<0){
     contact22|=4;vertical22=Math.Min(1,-vy/42);
     y=top+(top-y)*e;vy=-vy*e;
    }
    if(y>=floor&&vy>0){
     contact22|=8;vertical22=Math.Min(1,vy/42);
     if(vy*e<4.8){y=floor;vy=0;}
     else{y=floor-(y-floor)*e;vy=-vy*e;vx*=.947;}
    }
    y=Clamp(y,top,floor);
   }
   if(y==floor&&vy==0){
    vx*=Math.Exp(-.19*dt);
    if(Math.Abs(vx)<.52){vx=0;return true;}
   }
  }
  return false;
 }
 bool Advance22(){
  double now=time16.Elapsed.TotalSeconds;
  double frames=stamp22==0?1:Clamp((now-stamp22)*30,.06,2.4);stamp22=now;
  bool done=Integrate22(frames);
  if(contact22!=0&&Math.Max(vertical22,side22)>.51&&now-fxTime22>.26){
   Pop();fxTime22=now;
   if(FieldRun)Field("bounce contact "+contact22+" vx "+Math.Round(vx)+" vy "+Math.Round(vy));
  }
  return done;
 }
 bool BounceStep22(AcrobatRun a){
  if(!Advance22()){Draw(2);return true;}
  Field("finished bounce");StopAct();Mode(0,85);Draw(0);
  if(a.encore!=null&&a.encore.Count>0)Next19(a.encore);
  return true;
 }
 void Squash22(){
  if(!Springing22||Math.Max(vertical22,side22)<.005)return;
  var m=Matrix3D.Identity;
  double sx=1+.042*vertical22-.10*side22,sz=1-.096*vertical22+.036*side22;
  m.ScaleAt(new Vector3D(sx,1,sz),new Point3D(0,0,vy>=0?3.9:.02));
  for(int i=0;i<skin16.Length;i++)skin16[i].Append(m);
 }
}