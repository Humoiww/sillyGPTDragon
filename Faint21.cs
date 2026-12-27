using System;
using System.Windows;
using System.Windows.Threading;

partial class Dragon {
 // Defer the double-click by one short beat. Three quick taps are a single
 // gesture and should not leave a chat window floating over the performance.
 int pokes21;
 double firstTap21=-10,blockTap21=-10;
 readonly DispatcherTimer chatDelay21=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(320)};
 void DoubleTap21(){
  chatDelay21.Stop();
  if(!wild||pause||!directorReady||deskRunning&&ds.Cycle==0){pokes21=0;Chat();return;}
  if(CountTap21()){
   Dispatcher.BeginInvoke(new Action(delegate{if(!closing&&!held&&!pause&&wild)PlayFaint21();}));
   return;
  }
  chatDelay21.Tick-=ChatAfter21;
  chatDelay21.Tick+=ChatAfter21;
  chatDelay21.Start();
 }
 void ChatAfter21(object sender,EventArgs e){
  chatDelay21.Stop();
  if(closing||held||menuOpen||!IsVisible||WindowState!=WindowState.Normal)return;
  pokes21=0;
  Chat();
 }
 bool CountTap21(){
  double now=time16.Elapsed.TotalSeconds;
  if(now-firstTap21>3.8||pokes21==0){firstTap21=now;pokes21=0;}
  if(++pokes21<3||now<blockTap21)return false;
  pokes21=0;return true;
 }
 bool PokeFaint21(){
  chatDelay21.Stop();
  if(!directorReady||!wild||pause||deskRunning&&ds.Cycle==0||busy||panel!=null||hub!=null){
   pokes21=0;return false;
  }
  if(!CountTap21())return false;
  PlayFaint21();return true;
 }
 void PlayFaint21(){
  InterruptPlay();EndToy();
  DispatchAction("faint",IntPtr.Zero,"呃……本龙遭受了致命一戳。","连戳");
 }
 double faint21,peek21,faintDirection21=1,flop21,lift21,squeeze21;
 int floorTicks21,away21,peekAge21,wake21;
 bool spotted21,near21;
 void ClearFaint21(){
  faint21=peek21=flop21=lift21=squeeze21=0;
 }
 void SetupFaint21(AcrobatRun a){
  ClearFaint21();chatDelay21.Stop();pokes21=0;
  blockTap21=time16.Elapsed.TotalSeconds+7;
  near21=spotted21=false;
  away21=peekAge21=wake21=0;
  // Roll towards the open side, keeping enough room for the horns.
  faintDirection21=a.launch.X<area.Left+area.Width*.5?1:-1;
  floorTicks21=(int)Clamp(5+Math.Abs(y-Ground)/18,5,48);
  a.to=new Point(Clamp(a.launch.X+size*.13*faintDirection21,area.Left+.51*size,area.Right-.51*size),Ground+size*.5);
 }
 bool FaintStep21(AcrobatRun a,double mx,double my,bool pressed){
  int j=++a.tick-floorTicks21;
  if(j<0){
   var p=a.launch+(a.to-a.launch)*EaseAct(a.tick/(double)floorTicks21);
   AcRender(p,0,floorTicks21>10?2:0);return true;
  }
  // Crouch, lose balance, fall, then make one damped bounce on contact.
  squeeze21=EaseAct(j/5.0)*(1-EaseAct((j-6)/6.0));
  faint21=EaseAct((j-5)/16.0);
  double impact=Clamp((j-21)/12.0,0,1);
  flop21=.156*Math.Sin(impact*Math.PI*2)*(1-impact);
  double distance=Math.Abs(mx-a.to.X)+Math.Abs(my-a.to.Y);
  bool close=distance<size*(near21?1.10:.78);
  if(j>=34&&wake21==0){
   if(!close){away21++;}else away21=0;
   if(near21&&!close&&peekAge21==0)Field("faint: cursor left");
   // A long stare also earns one cautious glance. A returning cursor makes
   // the lids snap shut; if nobody comes back, she gets up on her own.
   if(peekAge21==0&&(away21>=28||j>=123)){
    peekAge21=1;Field(close?"faint: suspicious peek":"faint: peek after departure");
   }
   if(peekAge21>0){
    if(!spotted21&&((close&&!near21&&peekAge21>4)||pressed&&close)){
     spotted21=true;Field("faint: caught");
    }
    if(spotted21)peek21=Math.Max(0,peek21-.34);
    else peek21=EaseAct(peekAge21/9.0)*(1-EaseAct((peekAge21-33)/9.0));
    if(++peekAge21>=44||spotted21&&peek21<=0){
     wake21=1;peek21=0;
    }
   }
  }
  near21=close;
  if(wake21>0){
   int w=wake21++;
   if(w==9)Quip19(spotted21?"刚才眨的是另一只龙！":close?"……你怎么还在看！":"走了吧？那我复活啦。");
   lift21=EaseAct((w-7)/10.0)*(1-EaseAct((w-23)/12.0));
   faint21=1-EaseAct((w-13)/22.0);
   flop21=-.12*Math.Sin(Math.PI*Clamp((w-35)/9.0,0,1));
   if(w>48){Field("finished faint");StartGlide(a);return true;}
  }
  AcRender(a.to,0,0);return true;
 }
}
