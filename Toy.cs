using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using F=System.Windows.Forms;

partial class Dragon {
 Window ball;
 double ballX,ballY,ballDX,ballDY,toyPointerX,toyPointerY;
 int ballAge;
 bool ballHeld,carrying;
 DispatcherTimer physics=new DispatcherTimer();
 void InitToy(){
  physics.Interval=TimeSpan.FromMilliseconds(32);
  physics.Tick+=delegate{
   if(ball==null||pause||WindowState!=WindowState.Normal)return;
   double mx=F.Cursor.Position.X/ratio,my=F.Cursor.Position.Y/ratio;
   ballAge++;
   if(ballHeld){
    ballDX=Clamp(mx-toyPointerX,-36,36);ballDY=Clamp(my-toyPointerY,-34,34);ballX=mx-21;ballY=my-21;toyPointerX=mx;toyPointerY=my;ballAge=0;
   }else if(carrying){
    if(held){EndToy();return;}
    target=Clamp(mx-size*.5,area.Left,area.Right-size);
    ballX=x+size*.5-21;ballY=y+size*.52;
    if(Math.Abs(target-x)<18||ballAge>340){
     Reward("捡球",4);EndToy();Mode(4,95);Say("给！接住了，赚 4 金币。");Pop();return;
    }
   }else{
    ballX+=ballDX;ballY+=ballDY;ballDY+=1.14;
    if(ballX<area.Left||ballX>area.Right-42)ballDX*=-.86;
    if(ballY<area.Top)ballDY=Math.Abs(ballDY);
    if(ballY>area.Bottom-42){ballDY=-Math.Abs(ballDY)*.67;ballDX*=.92;if(Math.Abs(ballDY)<1.6)ballDY=0;}
    if(ballAge>20&&!held&&Math.Abs(ballY-area.Bottom)<72&&Math.Abs(x+size*.5-ballX-21)<size*.27&&Math.Abs(y-Ground)<40){carrying=true;Say("叼到啦！");}
    if(ballAge>495){EndToy();Say("球球先收起来。");return;}
   }
   ball.Left=ballX=Clamp(ballX,area.Left,area.Right-42);ball.Top=ballY=Clamp(ballY,area.Top,area.Bottom-42);
  };
 }
 void EndToy(){physics.Stop();if(ball!=null){var active=ball;ball=null;active.Close();}ballHeld=carrying=false;}
 void ThrowToy(){
  EndToy();pause=false;Mode(0,80);pic.RenderTransform=flip;
  ball=new Window{Width=42,Height=42,Owner=this,Topmost=true,ShowActivated=false,ShowInTaskbar=false,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=null,Cursor=Cursors.Hand,Title="阿巴龙 · 捡球"};
  var surface=new RadialGradientBrush(PaintColor("#FFFBD9"),PaintColor("#EF7C45")){GradientOrigin=new Point(.31,.21)};
  ball.Content=new Border{CornerRadius=new CornerRadius(22),Background=surface,BorderBrush=Brushes.White,BorderThickness=new Thickness(2),Child=new TextBlock{Text="★",Foreground=Paint("#913C61"),FontSize=22,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
  ball.MouseLeftButtonDown+=delegate{ballHeld=true;carrying=false;toyPointerX=F.Cursor.Position.X/ratio;toyPointerY=F.Cursor.Position.Y/ratio;ball.CaptureMouse();};
  ball.MouseLeftButtonUp+=delegate{ballHeld=false;ball.ReleaseMouseCapture();};ball.LostMouseCapture+=delegate{ballHeld=false;};
  ball.MouseRightButtonUp+=delegate{EndToy();};ball.Closed+=delegate{ball=null;physics.Stop();};
  ball.Left=ballX=x+size*.5;ball.Top=ballY=y+.48*size;ballDX=(ballX<area.Left+.5*area.Width?1:-1)*rnd.Next(17,29);ballDY=-24;ballAge=0;
  ball.Show();physics.Start();Say("拖住星球，朝远处扔！");
 }
 static Color PaintColor(string s){return (Color)ColorConverter.ConvertFromString(s);}
 void Trick(int k){pause=false;EndToy();if(k==10&&StartAct("climb",IntPtr.Zero)){Say("看我一步一步爬！");return;}Mode(k,k==14?68:171);Say(new[]{"我有壁虎血统！","世界反过来啦！","绕场一周！","你看不见我。","阿……阿嚏！"}[k-10]);}
 void TrickStep(){
  double t=Clamp((double)age/limit,0,1),d=Math.PI*t,side=launchX<area.Left+area.Width*.5?1:-1;
  double wall=side>0?area.Left-size*.07:area.Right-size*.93,roof=area.Top+4;
  double swing=Math.Sin(d),spin=0;
  switch(phase){
   case 10:
    x=MixAct(launchX,wall,EaseAct(t*4));y=MixAct(launchY,roof,EaseAct((t-.25)/.75));spin=-side*7*swing;break;
   case 11:
    x=launchX+(area.Left+area.Right-size-2*launchX)*t;y=launchY+(roof-launchY)*Math.Min(1,4*t);spin=180*Math.Min(1,4*t);break;
   case 12:
    double a=EaseAct(t)*2*Math.PI;
    double blend=EaseAct(t*5)*EaseAct((1-t)*5);
    x=MixAct(launchX,area.Left+(area.Width-size)*(.5+.44*Math.Sin(a)),blend);y=MixAct(launchY,roof+(Ground-roof)*(.5+.44*Math.Cos(a)),blend);spin=7*Math.Sin(a);break;
   case 13:
    x=launchX+(wall-launchX)*Math.Min(1,t*5);y=Ground-(Ground-roof)*.39*swing;spin=side*42*swing;break;
   case 14:
    x=launchX+Math.Sin(8*d)*3*swing;y=launchY-80*Math.Max(0,Math.Sin((t-.56)*Math.PI*2.4));spin=7*Math.Sin(d*3);
    if(age==42){Pop();Say("咳，掉了几颗星星。");}break;
  }
  bank16=spin;Draw(phase==14?4:2);
 }
}