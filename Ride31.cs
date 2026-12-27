using System;
using System.Windows;
partial class Dragon {
 double grip31,panic31,slip31,hit31,dir31=1,clock31;
 Vector bedOffset31;
 bool riding31,sliding31;
 double escape31=1;
 double fatigue31,limit31,rideStart31,slidingAt31,cool31,last31,bonk31=-5;
 Rect prevPet31=Rect.Empty,prevBed31=Rect.Empty;
 Vector lag31,priorSpeed31;
 int impacts31,drops31,landed31;
 System.Windows.Controls.Image rim31;
 // Composite the rider and both bed layers in one HWND during flight. The real
 // bed still owns mouse capture during a drag and takes over again on landing.
 void Composite31(bool active){
  if(!active){
   if(rim31!=null){stage.Children.Remove(rim31);rim31=null;}
   if(denWindow21!=null&&denWindow21.Opacity!=1)denWindow21.Opacity=1;
   return;
  }
  if(rim31!=null)return;
  var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(denWindow21.Width*ratio),(int)Math.Ceiling(denWindow21.Height*ratio),96*ratio,96*ratio,System.Windows.Media.PixelFormats.Pbgra32);
  denArt21.RenderTransform=System.Windows.Media.Transform.Identity;
  denArt21.UpdateLayout();bmp.Render(denArt21);bmp.Freeze();
  rim31=new System.Windows.Controls.Image{Source=bmp,Stretch=System.Windows.Media.Stretch.Fill,Cursor=System.Windows.Input.Cursors.Hand};
  System.Windows.Controls.Panel.SetZIndex(rim31,2);stage.Children.Add(rim31);
  rim31.MouseLeftButtonDown+=delegate(object sender,System.Windows.Input.MouseButtonEventArgs e){
   e.Handled=true;Composite31(false);BeginBedDrag31();
  };
  denWindow21.Opacity=0;
 }
 void StartRide31(){
  if(riding31||pause||held)return;
  Mode(5,180);riding31=true;sliding31=false;hit31=slip31=panic31=0;
  rideStart31=time16.Elapsed.TotalSeconds;lag31=priorSpeed31=bedOffset31=new Vector();
  fatigue31=0;limit31=rnd.NextDouble()<.40?.5+rnd.NextDouble()*.45:4.6+rnd.NextDouble()*1.7;
  grip31=.28;Seat23(true);Quip19("等一下……床怎么动了？");
 }
 void Dismount31(bool fall){
  if(!riding31)return;
  riding31=sliding31=false;Composite31(false);Seat23(false);pic.Clip=null;
  grip31=slip31=panic31=0;bedOffset31=new Vector();
  cool31=time16.Elapsed.TotalSeconds+.68;
  Mode(5,150);
  if(fall){
   drops31++;hit31=0;panic31=1;
   // Slip over the trailing edge. Keep the tangential speed instead of
   // jumping back through the bed as it reverses at the wall.
   vx=Clamp(bvx29*.35+escape31*17,-39,39);vy=Clamp(bvy29*.18-6,-16,6);
   Quip19("爪子滑啦——！");Pop();Field("bed slip");
  }
 }
 bool RideStep31(double dt){
  if(!riding31)return false;
  if(pause||held||denWindow21==null||!denWindow21.IsVisible){Dismount31(false);return false;}
  if(!BedBusy29){
   Dismount31(false);landed31++;
   StartAntic19("nestwatch");ac.tick=ac.entry-1;
   Quip19("落地了？我还活着！");Field("bed held");return false;
  }
  double w=denWindow21.Width,h=denWindow21.Height;
  var v=bedDown29?new Vector((bx29-prevBed31.X)/dt,(by29-prevBed31.Y)/dt):new Vector(bvx29,bvy29);
  if(prevBed31.IsEmpty)v=new Vector();
  if(v.Length>90)v*=90/v.Length;
  double shock=(v-priorSpeed31).Length;priorSpeed31=v;
  if(bedAir29&&clock31-rideStart31>.16&&!sliding31){
   fatigue31+=Math.Max(0,shock-9)*.009+Math.Max(0,v.Length-17)*dt*.00023;
   if(fatigue31>=limit31){sliding31=true;slidingAt31=clock31;
    escape31=Math.Abs(bvx29)>5?-Math.Sign(bvx29):(bx29+w*.5>area.Left+area.Width*.5?-1:1);
    dir31=-escape31;Quip19("抓、抓不住了！");}
  }
  slip31=sliding31?Clamp((clock31-slidingAt31)/.31,0,1):0;
  grip31=Math.Min(1,grip31+.19*dt);panic31+= (Clamp(v.Length/42+shock/68+.25+slip31,0,1)-panic31)*Math.Min(1,dt*.36);
  if(!sliding31&&Math.Abs(v.X)>3)dir31=Math.Sign(v.X);
  lag31+=(-v*.27-lag31)*Math.Min(1,.38*dt);
  double cx=bx29+w*.5,cy=by29+h*.42;
  x=Clamp(cx-size*.5+lag31.X+escape31*size*(.14*slip31+.39*slip31*slip31*slip31),area.Left,area.Right-size);
  y=Clamp(cy-size*.5+lag31.Y+size*.063*slip31,area.Top,Ground);
  bedOffset31=new Vector(x+size*.5-cx,y+size*.5-cy);
  if(bedAir29&&!bedDown29)Composite31(true);
  Draw(2);
  pic.Clip=new System.Windows.Media.RectangleGeometry(new Rect(0,0,size,Clamp(by29+h*.85-Top-headroom17-52,0,size)));
  if(slip31>=1)Dismount31(true);
  return true;
 }
 bool PairStep31(){
  clock31=time16.Elapsed.TotalSeconds;
  double dt=Clamp((clock31-last31)*30,.06,2.4);last31=clock31;
  if(!riding31)panic31=Math.Max(0,panic31-dt/22);
  hit31=Clamp(1-(clock31-bonk31)/.76,0,1);
  Vector incoming=new Vector(bvx29,bvy29);
  bool flying=bedAir29;
  BedTick29();
  if(denWindow21==null||!denWindow21.IsVisible||closing){prevBed31=Rect.Empty;Dismount31(false);return false;}
  Rect bed=new Rect(denWindow21.Left,denWindow21.Top,denWindow21.Width,denWindow21.Height);
  var pet=new Rect(x,y,size,size);
  Rect oldBed=prevBed31,oldPet=prevPet31;
  bool ride=RideStep31(dt);
  prevPet31=new Rect(x,y,size,size);prevBed31=bed;
  if(ride||pause||held||menuOpen||seated23||oldBed.IsEmpty||oldPet.IsEmpty||clock31<cool31||!den21.Shown||ball!=null)return ride;
  if(!flying&&!bedDown29&&phase!=5)return false;
  if(!flying)incoming=(bed.Location-oldBed.Location)/dt;
  if(bedDown29&&!bedMoved29)return false;
  Vector speed=phase==5?new Vector(vx,vy):(pet.Location-oldPet.Location)/dt;
  Vector bo,po,n;
  if(!Impact31.Solve(oldBed,bed,oldPet,pet,incoming,speed,out bo,out po,out n))return false;
  InterruptPlay();Mode(5,165);
  vx=po.X;vy=po.Y;
  if(y>=Ground-2&&vy>0)vy=-Math.Abs(vy)*.82;
  if(!bedDown29){
   bx29=bed.X;by29=bed.Y;bedAir29=true;stamp29=clock31;
   bvx29=bo.X;bvy29=bo.Y;
   if(bedContact29!=0&&flying){
    if((bedContact29&3)!=0)bvx29=-bvx29*.72;
    if((bedContact29&12)!=0)bvy29=-bvy29*.72;
   }
  }
  dir31=po.X>=0?1:-1;bonk31=clock31;hit31=1;cool31=clock31+.82;
  impacts31++;Pop();Quip19(new[]{"哎哟！床打我！","我的床叛变了！","笨床！刹车啊！"}[rnd.Next(3)]);
  Field("bed impact");return false;
 }
}
