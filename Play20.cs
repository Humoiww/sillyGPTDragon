using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using F=System.Windows.Forms;
partial class Dragon {
 // Only recent motion near the pet, in display-independent coordinates.
 sealed class Trace20 {
  struct Sample{public double t;public Point p;}
  List<Sample> trail=new List<Sample>(72);
  public void Reset(){trail.Clear();}
  public string Feed(double t,Point p,double scale){
   while(trail.Count>0&&t-trail[0].t>1.65)trail.RemoveAt(0);
   if(trail.Count>0){
    var last=trail[trail.Count-1];
    if(t-last.t>.32||(p-last.p).Length>scale*1.45)Reset();
    else if((p-last.p).Length<4)return null;
   }
   if(trail.Count==72)trail.RemoveAt(0);
   trail.Add(new Sample{t=t,p=p});
   if(trail.Count<9)return null;
   for(int start=0;start<=trail.Count-9;start+=2){
    double age=t-trail[start].t;if(age<.31)break;
    Rect r=new Rect(p,p);
    for(int i=start;i<trail.Count;i++)r.Union(trail[i].p);
    if(r.Width<scale*.36)continue;
    if(r.Height<r.Width*.27&&age<1.3){
     int turns=0,dir=0;double tip=trail[start].p.X;
     for(int i=start+1;i<trail.Count;i++){
      double x=trail[i].p.X;
      if((x-tip)*dir>0)tip=x;
      if(Math.Abs(x-tip)>r.Width*.58){dir=Math.Sign(x-tip);tip=x;turns++;}
     }
     if(turns>=4){Reset();return "pounce";}
    }
    double minor=Math.Min(r.Width,r.Height),major=Math.Max(r.Width,r.Height);
    if(minor<.55*major||(p-trail[start].p).Length>minor*.50)continue;
    var c=new Point(r.Left+r.Width/2,r.Top+r.Height/2);
    double turn=0,absolute=0;
    for(int i=start+1;i<trail.Count;i++){
     Vector u=trail[i-1].p-c,v=trail[i].p-c;
     if(v.Length<minor*.18){absolute=100;break;}
     double angle=Vector.AngleBetween(u,v);turn+=angle;absolute+=Math.Abs(angle);
    }
    if(Math.Abs(turn)>309&&absolute<Math.Abs(turn)+52){Reset();return "dizzy";}
   }
   return null;
  }
 }
 Trace20 trace20=new Trace20();
 double cooldown20;
 void Gesture20(double cx,double cy){
  double now=time16.Elapsed.TotalSeconds;
  if(!directorReady||!wild||!prefs.Gestures||now<cooldown20||Acting||busy||ball!=null||panel!=null||hub!=null||
    phase>=8||deskRunning&&ds.Cycle==0||F.Control.MouseButtons!=F.MouseButtons.None||
    !area.Contains(cx,cy)||Math.Abs(cx-x-size*.5)>size*1.9||Math.Abs(cy-y-size*.5)>size*1.9){
    trace20.Reset();return;
  }
  string key=trace20.Feed(now,new Point(cx,cy),size);
  if(key==null)return;
  cooldown20=now+7;InterruptPlay();
  DispatchAction(key,IntPtr.Zero,key=="dizzy"?"别转了，桌面都在晃！":"我扑！","鼠标手势");
 }
 readonly List<TextBlock> sparks20=new List<TextBlock>();
 double breath20;
 void Clear20(){
  foreach(var e in sparks20)stage.Children.Remove(e);
  sparks20.Clear();route20.Clear();breath20=0;
 }
 void Setup20(AcrobatRun a){
  if(a.action=="parkour"){Route20(a);return;}
  if(a.action!="dizzy"&&a.action!="stardust")return;
  bool breath=a.action=="stardust";
  a.side=a.launch.X<area.Left+area.Width*.5?1:-1;
  breath20=breath?1:0;
  for(int i=0;i<(breath?21:5);i++){
   var e=new TextBlock{Text=i%3==0?"✧":"✦",FontFamily=new FontFamily("Segoe UI Symbol"),
    Foreground=Paint(i%3==0?"#885BD9":i%3==1?"#F39C28":"#ED6B9E"),Opacity=0,
    FontSize=Clamp(size*(.065+.013*(i%4)),13,31),IsHitTestVisible=false};
   stage.Children.Add(e);sparks20.Add(e);
  }
 }
 void Glow20(double f,double env,double side){
  for(int i=0;i<sparks20.Count;i++){
   var e=sparks20[i];double x0,y0;
   if(breath20>0){
    double t=(f-.16-i*.023)/.34;
    if(t<=0||t>=1){e.Opacity=0;continue;}
    x0=side*(size*.074+(size*.40+85)*t);
    // Start tangentially at the muzzle before arcing up past the cheek.
    y0=.516*size-size*(.33+.11*Math.Sin(7*i))*EaseAct((t-.10)/.72)+size*(.12*Math.Cos(i*4)+.035)*t;
    e.Opacity=EaseAct(t*24)*(1-EaseAct((t-.67)/.33));
   }else{
    double t=f*17+Math.PI*2*i/5;
    x0=size*.36*Math.Cos(t);y0=.08*size+size*.09*Math.Sin(t);
    e.Opacity=env*(.74+.25*Math.Sin(t));
   }
   Canvas.SetLeft(e,Width/2+x0-e.FontSize*.5);Canvas.SetTop(e,52+y0-e.FontSize*.65);
  }
 }
 bool Play20(AcrobatRun a,double mx,double my,bool pressed){
  if(a.action=="parkour"){Jump20(a);return true;}
  bool dizzy=a.action=="dizzy",pounce=a.action=="pounce";
  if(!pounce&&!dizzy&&a.action!="stardust")return false;
  int j=++a.tick;
  double f=j/(pounce?31.0+Math.Max(32,a.index):dizzy?113.0:102.0);
  if(f>=1||pounce&&(pressed||!area.Contains(mx,my))){Field("finished "+a.action);StartGlide(a);return true;}
  double env=EaseAct(f*6)*EaseAct((1-f)*5);
  Point p=a.launch;int anim=4;
  if(pounce){
   if(j<=14){
    double side=mx<area.Left+size?1:mx>area.Right-size?-1:mx<a.launch.X?1:-1;
    a.to=new Point(Clamp(mx+side*size*.70,area.Left+size*.5,area.Right-size*.5),Clamp(my,area.Top+size*.5,Ground+size*.5));
    a.index=(int)Clamp(Math.Ceiling((a.to-a.launch).Length/19),32,120);
    look19=-side*.42*env;
   }
   double t=Clamp((j-14)/(double)Math.Max(32,a.index),0,1);
   p=a.launch+(a.to-a.launch)*EaseAct(t);
   p.Y-=Math.Sin(t*Math.PI)*size*.64;
   reach19=env;look19*=.96;anim=j<14?0:2;
   if(j==14+a.index){Pop();Quip19("扑到了……一团空气。");}
  }else{
   Glow20(f,env,a.side);
   if(dizzy){
    roll19=env*(.32*Math.Sin(21*f)+.13*Math.Sin(36*f));
    look19=-env*.56*Math.Cos(21*f);p.X+=size*.115*env*Math.Sin(21*f);
    if(j==75)Quip19("等地板停了我再走。");
   }else{
    look19=a.side*.45*env;reach19=env*.77;
    p.X-=a.side*size*.09*env*(.7+.3*Math.Sin(f*32));
    if(j==19)Quip19("火没点着，先拿星星凑合！");
   }
  }
  AcRender(p,0,anim);return true;
 }
 sealed class Hop20{
  public IntPtr h;public PlayTicket key;public double u;public Point end;
 }
 readonly Queue<Hop20> route20=new Queue<Hop20>();
 bool Ledge20(Hop20 hop){
  if(hop.h==IntPtr.Zero)return true;
  Box b;
  if(!PlayIdentity(hop.h,hop.key)||IsIconic(hop.h)||!IsWindowVisible(hop.h)||IsZoomed(hop.h))return false;
  if(FramePixels(hop.h,9,out b,16)!=0&&!GetWindowRect(hop.h,out b))return false;
  double px=(b.L+hop.u*(b.R-b.L))/ratio,py=b.T/ratio;
  if(px<area.Left+size*.51||px>area.Right-size*.51||py<area.Top+size*.94||py>area.Bottom-24)return false;
  bool clear=false;
  PlayApi.EnumWindows(delegate(IntPtr h,IntPtr unused){
   if(h==hop.h){clear=true;return false;}
   int pid,cloak;Box z;
   if(!IsWindowVisible(h)||IsIconic(h)||GetWindowThreadProcessId(h,out pid)==0||pid==self||
    !GetWindowRect(h,out z)||(PlayApi.Style(h,-20)&0x20)!=0)return true;
   if(z.L/ratio>px+size*.13||z.R/ratio<px-size*.13||z.T/ratio>py+3||z.B/ratio<py-size*.4)return true;
   return PlayApi.DwmGetWindowAttribute(h,14,out cloak,4)==0&&cloak!=0;
  },IntPtr.Zero);
  hop.end=new Point(px,py-size*.423);return clear;
 }
 void Route20(AcrobatRun a){
  route20.Clear();
  var targets=new List<Hop20>();
  PlayApi.EnumWindows(delegate(IntPtr h,IntPtr unused){
   PlayTicket key;
   if(InspectPlay(h,out key)&&key.Expected.T/ratio>area.Top+size*.88)targets.Add(new Hop20{h=h,key=key});
   return targets.Count<14;
  },IntPtr.Zero);
  int sign=a.launch.X>area.Left+area.Width*.5?-1:1;
  targets.Sort((u,v)=>sign*u.key.Expected.L.CompareTo(v.key.Expected.L));
  foreach(var hop in targets){
   foreach(double u in new[]{.5,.28,.72}){
    hop.u=u;if(!Ledge20(hop))continue;
    route20.Enqueue(hop);break;
   }
   if(route20.Count>=4)break;
  }
  Field("parkour ledges "+route20.Count);
  if(route20.Count==0){
   for(int i=1;i<=2;i++)route20.Enqueue(new Hop20{end=new Point(Clamp(a.launch.X+sign*size*1.05*i,area.Left+size*.5,area.Right-size*.5),Ground+size*.5)});
  }
 }
 void Jump20(AcrobatRun a){
  if(route20.Count==0){Field("finished parkour");StartGlide(a);return;}
  var h=route20.Peek();
  if(a.tick%4==0&&!Ledge20(h)){route20.Dequeue();a.tick=0;Field("ledge unavailable");return;}
  if(a.tick==0){
   a.launch=new Point(x+size*.5,y+size*.5);
   a.length=(int)Clamp(21+(a.launch-h.end).Length/19,26,115);
   if(h.h==IntPtr.Zero&&a.caught==0)Quip19("没找到窗台，原地练练腿！");
  }
  double t=Clamp(++a.tick/(double)a.length,0,1);
  var p=a.launch+(h.end-a.launch)*EaseAct(t);
  double height=Math.Min(size*.85,Math.Max(0,Math.Min(a.launch.Y,h.end.Y)-area.Top-size*.50));
  p.Y-=height*4*t*(1-t);
  double land=Clamp((a.tick-a.length)/20.0,0,1);
  roll19=.17*Math.Sign(h.end.X-a.launch.X)*Math.Sin(2*Math.PI*t);
  look19=.25*Math.Sign(h.end.X-a.launch.X)*Math.Sin(Math.PI*t);
  if(a.tick==a.length){
   if(!Ledge20(h)){route20.Dequeue();a.tick=0;Field("lost at landing");return;}
   a.caught++;Field("land "+a.caught+" window="+(h.h!=IntPtr.Zero));Pop();
  }
  p.Y-=size*.054*Math.Sin(land*Math.PI*2)*Math.Sin(land*Math.PI*2)*(1-land);
  AcRender(p,0,t<.94?2:0);
  if(land>=1){route20.Dequeue();a.tick=0;}
 }
}
