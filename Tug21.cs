using System;
using System.Windows;
using System.Runtime.InteropServices;
using F=System.Windows.Forms;

partial class Dragon {
 // Ownership transfers before the animation. Once transferred, the window
 // is observation-only: no more writes, even during emergency restoration.
 sealed class TugState21 {
  public PlayTicket owner;
  public Box origin;
  public int frame,bounces;
  public bool flying;
  public double wind,spin,charge;
 }
 static bool TugIntent21(IntPtr target,IntPtr moving,bool pressed,bool foreground,Box expected,Box actual){
  if(target==IntPtr.Zero)return false;
  if(moving==target)return true;
  // Some custom title bars implement dragging without a system move loop.
  return pressed&&foreground&&!SamePlayBox(expected,actual);
 }
 bool CheckTug21(){
  var a=ac;
  if(a==null||a.returning||a.action!="haul"&&a.action!="nudge")return false;
  if(a.tug!=null)return true;
  PlayTicket owner;
  if(!playTickets.TryGetValue(a.handle,out owner)||!PlayIdentity(a.handle,owner))return false;
  Box actual;if(!GetWindowRect(a.handle,out actual))return false;
  var gui=new PlayApi.GuiState{cbSize=Marshal.SizeOf(typeof(PlayApi.GuiState))};
  if(!PlayApi.GetGUIThreadInfo(owner.Thread,ref gui))return false;
  bool down=(F.Control.MouseButtons&F.MouseButtons.Left)!=0;
  if(!TugIntent21(a.handle,gui.moving,down,GetForegroundWindow()==a.handle,owner.Expected,actual))return false;
  BeginTug21(a,owner);
  return true;
 }
 void BeginTug21(AcrobatRun a,PlayTicket owner){
  owner.Active=false;playTickets.Remove(a.handle);
  a.moving=false;
  a.tug=new TugState21{owner=owner,origin=owner.Expected,wind=Facing(a)};
  var now=DateTime.UtcNow;
  automatic=false;watching=false;pendingLine=null;
  avoidMoveUntil=now.AddMinutes(5);nextReflex=now.AddSeconds(16);
  protectedUntil=now.AddSeconds(3);autoUntil=protectedUntil;
  PersonaEvent("takeover");Rethink("窗框被你抢回来啦",false);
  Field("tug: yielded window");
  Quip19("诶，等我松爪……");
 }
 void Kick21(AcrobatRun a,TugState21 t){
  t.flying=true;t.frame=0;
  double push=Clamp(t.charge/(size*.52),0,1);
  double left=x-area.Left,right=area.Right-size-x;
  // Recoil away from the user's pull, then bounce off the work-area edges.
  if(t.wind<0&&left<size*.25||t.wind>0&&right<size*.25)t.wind=-t.wind;
  ResetSpring22();vx=t.wind*(13+10*push);vy=-(12+6*push);
  t.spin=t.wind*(.18+.13*push);
  a.grip=false;
  Field("tug: recoil");Pop();
 }
 bool TugTick21(AcrobatRun a){
  var t=a.tug;
  if(!t.flying){
   Box b;
   if(t.frame<11&&PlayIdentity(a.handle,t.owner)&&!IsIconic(a.handle)&&!IsZoomed(a.handle)
      &&GetWindowRect(a.handle,out b)){
    double dx=(b.L-t.origin.L)/ratio,dy=(b.T-t.origin.T)/ratio;
    double d=Math.Sqrt(dx*dx+dy*dy);
    t.charge=Math.Max(t.charge,d);
    if(Math.Abs(dx)>6)t.wind=-Math.Sign(dx);
    if(d<size*.58&&a.tick>=a.entry-10){
     t.frame++;
     var r=new Rect(b.L/ratio,b.T/ratio,(b.R-b.L)/ratio,(b.B-b.T)/ratio);
     var p=AcLanding(a,r);
     a.tick=a.entry+(a.action=="haul"?35:16);
     double strain=EaseAct(t.frame/11.0);
     p.X+=Facing(a)*size*.047*strain;
     roll19=Facing(a)*strain*.16;
     AcRender(p,0,6);return true;
    }
   }
   Kick21(a,t);
  }
  int j=++t.frame;
  bool landed=Advance22();
  if((contact22&3)!=0)t.spin*=-.72;
  if((contact22&8)!=0&&t.bounces++==0)Quip19("窗归你，地板归我。");
  double settle=1-EaseAct((j-14)/26.0);
  roll19=settle*t.wind*(.82*Math.Sin(j*.20)+.13*Math.Sin(j*.51))+t.spin*settle;
  look19=-t.wind*.36*settle;
  Draw(j<27?2:0);
  if(landed){
   Field("tug: landed");StopAct();Mode(y>=Ground-1?0:5,95);
  }
  return true;
 }
}

#if TUG_TEST
partial class Dragon {
 public static string SelfTestTug21(){
  home=Environment.CurrentDirectory+System.IO.Path.DirectorySeparatorChar;
  var d=new Dragon();
  d.area=new Rect(0,0,1600,852);d.ratio=1;
  var h=new IntPtr(-500);
  var b=new Box{L=280,T=90,R=1120,B=740};
  var other=new Box{L=311,T=90,R=1151,B=740};
  if(!TugIntent21(h,h,false,false,b,b)||TugIntent21(h,IntPtr.Zero,true,true,b,b)
   ||TugIntent21(h,IntPtr.Zero,false,true,b,other)||TugIntent21(h,IntPtr.Zero,true,false,b,other)
   ||!TugIntent21(h,IntPtr.Zero,true,true,b,other))throw new Exception("takeover filter");
  int count=0;
  foreach(bool auto in new[]{true,false})foreach(string act in new[]{"haul","nudge"})foreach(double sign in new[]{-1.0,1.0}){
   d.x=sign>0?1330:20;d.y=267;d.automatic=auto;
   var ticket=new PlayTicket{Active=true,Expected=b,Original=other};
   d.playTickets[h]=ticket;
   var a=d.ac=new AcrobatRun{action=act,handle=h,before=new Rect(280,90,840,650),side=sign,grip=true,moving=true,tick=60,entry=36};
   double start=d.x;
   d.BeginTug21(a,ticket);
   if(d.playTickets.ContainsKey(h)||ticket.Active||a.moving||d.automatic||d.RestoreCount!=0)throw new Exception("stale restore ticket");
   for(int i=0;i<500&&d.Acting;i++){d.stamp22=0;d.ActStep();}
   if(d.Acting||d.roll19!=0||d.look19!=0||Math.Abs(d.x-start)<5||Math.Abs(d.y-d.Ground)>1||d.RestoreCount!=0)throw new Exception("recovery");
   count++;
  }
  return "Tug: 5 takeover filters, "+count+" simulated ownership transfers + recoil/landing; zero restore tickets";
 }
}
#endif
