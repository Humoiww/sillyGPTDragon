using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using F=System.Windows.Forms;
using D=System.Drawing;

partial class Dragon:Window {
 [StructLayout(LayoutKind.Sequential)]struct Box{public int L,T,R,B;}
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Box b);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr h);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 static readonly int self=System.Diagnostics.Process.GetCurrentProcess().Id;
 static Random rnd=new Random();
 F.NotifyIcon tray35;
 F.ContextMenuStrip trayMenu35;
 F.ToolStripMenuItem display35,quit35;
 D.Icon face35;
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
 static D.Icon DragonFace35(){
  using(var src=new D.Bitmap(Path.Combine(home,"White08","0001.png")))
  using(var image=new D.Bitmap(32,32,D.Imaging.PixelFormat.Format32bppArgb)){
   using(var g=D.Graphics.FromImage(image)){
    g.InterpolationMode=D.Drawing2D.InterpolationMode.HighQualityBicubic;
    g.PixelOffsetMode=D.Drawing2D.PixelOffsetMode.HighQuality;
    g.DrawImage(src,new D.Rectangle(0,0,32,32),new D.Rectangle(79,27,218,218),D.GraphicsUnit.Pixel);
   }
   IntPtr h=image.GetHicon();
   try{return (D.Icon)D.Icon.FromHandle(h).Clone();}finally{DestroyIcon(h);}
  }
 }
 void TogglePause35(){pause=!pause;if(pause)ReturnAll(true);}
 void Restore35(){
  if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
  RefreshDen21();
 }
 F.ToolStripMenuItem login36;
 static string testStartup36;
 const string shortcut36="阿巴龙 · 登录启动";
 string StartupLink36(){
  string dir=testStartup36??Environment.GetFolderPath(Environment.SpecialFolder.Startup,Environment.SpecialFolderOption.Create);
  if(String.IsNullOrEmpty(dir))throw new IOException("找不到当前用户的启动文件夹。");
  return System.IO.Path.Combine(dir,"阿巴龙.lnk");
 }
 // Only change a shortcut we created. Read it again when the menu opens.
 bool Login36(bool? change){
  string link=StartupLink36(),exe=System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
  bool exists=File.Exists(link);
  if(!exists&&change!=true)return false;
  dynamic shell=null,entry=null;
  try{
   shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
   entry=shell.CreateShortcut(link);
   if(exists){
    if((string)entry.Description!=shortcut36)throw new IOException("启动文件夹已有同名快捷方式，未改动。");
    bool current=String.Equals((string)entry.TargetPath,exe,StringComparison.OrdinalIgnoreCase)&&String.IsNullOrEmpty((string)entry.Arguments);
    if(!change.HasValue)return current;
    if(!change.Value){
     if(!current)throw new IOException("快捷方式已改变，请重新打开菜单。");
     File.Delete(link);
     return false;
    }
   }
   entry.TargetPath=exe;
   entry.Arguments="";
   entry.WorkingDirectory=home;
   entry.Description=shortcut36;
   entry.Save();
   if(!File.Exists(link))throw new IOException("未能保存当前用户的启动快捷方式。");
   return true;
  }finally{
   if(entry!=null)Marshal.FinalReleaseComObject((object)entry);
   if(shell!=null)Marshal.FinalReleaseComObject((object)shell);
  }
 }
 void RefreshLogin36(){
  try{login36.Checked=Login36(null);login36.Text="开机自启动";}
  catch{login36.Checked=false;login36.Text="开机自启动（检查设置）";}
 }
 void ToggleLogin36(){
  try{
   bool enable=!login36.Checked;
   Login36(enable);
   if(Login36(null)!=enable)throw new IOException("无法确认启动设置，请检查 Windows 启动文件夹。");
  }catch(Exception ex){
   if(testStartup36!=null)throw;
   MessageBox.Show(ex.Message,"阿巴龙 · 开机自启动",MessageBoxButton.OK,MessageBoxImage.Warning);
  }finally{RefreshLogin36();}
 }
 void InitTray35(){
  face35=DragonFace35();
  trayMenu35=new F.ContextMenuStrip{ShowImageMargin=false,ShowCheckMargin=true};
  trayMenu35.Items.Add("打开龙窝",null,delegate{Restore35();Hub(0);});
  trayMenu35.Items.Add("和阿巴龙聊天",null,delegate{Restore35();Chat();});
  trayMenu35.Items.Add("拼音词库管理",null,delegate{Restore35();LexPanel27();});
  trayMenu35.Items.Add(new F.ToolStripSeparator());
  display35=new F.ToolStripMenuItem("隐藏桌宠和床");
  display35.Click+=delegate{
   if(WindowState==WindowState.Minimized)Restore35();
   else WindowState=WindowState.Minimized;
  };
  trayMenu35.Items.Add(display35);
  var stop=new F.ToolStripMenuItem("暂停动作");
  stop.Click+=delegate{TogglePause35();};
  trayMenu35.Items.Add(stop);
  login36=new F.ToolStripMenuItem("开机自启动"){ToolTipText="登录当前 Windows 账户时启动阿巴龙"};
  login36.Click+=delegate{ToggleLogin36();};
  trayMenu35.Items.Add(login36);
  trayMenu35.Opening+=delegate{
   RefreshLogin36();
   display35.Text=WindowState==WindowState.Minimized?"显示桌宠和床":"隐藏桌宠和床";
   stop.Text=pause?"继续动作":"暂停动作";
  };
  trayMenu35.Items.Add(new F.ToolStripSeparator());
  quit35=new F.ToolStripMenuItem("退出阿巴龙");
  quit35.Click+=delegate{Close();};
  trayMenu35.Items.Add(quit35);
  tray35=new F.NotifyIcon{Icon=face35,Text="阿巴龙 · 左键打开龙窝，右键管理或退出",ContextMenuStrip=trayMenu35};
  tray35.MouseClick+=delegate(object sender,F.MouseEventArgs e){
   if(e.Button==F.MouseButtons.Left&&!closing){Restore35();Hub(0);}
  };
  tray35.Visible=true;
 }
 void DisposeTray35(){
  if(tray35!=null){tray35.Visible=false;tray35.Dispose();tray35=null;}
  if(trayMenu35!=null){trayMenu35.Dispose();trayMenu35=null;}
  if(face35!=null){face35.Dispose();face35=null;}
 }
 static bool pause=false, wild=true;
 static string home=AppDomain.CurrentDomain.BaseDirectory;
 static Dictionary<string,BitmapImage> frames=new Dictionary<string,BitmapImage>();
 static string[] chat={"阿巴阿巴……","显卡可以吃吗？","我刚才要说啥来着？","Tibo 发消息了吗","龙脑未响应。","不要碰我的呆毛！","我在等重置。","算力去哪了？","本龙申请一块显卡。"};
 Image pic=new Image();Canvas stage=new Canvas();TextBlock label=new TextBlock();Border bubble=new Border();
 ScaleTransform flip=new ScaleTransform(1,1);
 double launchX,launchY;double size=224,x,y,vx,vy,grabX,grabY,px,py,target,ratio=1,anchor=.5;
 Rect area;bool menuOpen;int phase,age,limit,frame,words,tick;
 double bank16;
 bool held,moved; IntPtr ledge;
 List<TextBlock> stars=new List<TextBlock>();
 DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Render);
 // Logical points are WPF DIPs in the selected display's working area.
 // Keep transparent canvas margins out of collision and foot placement.
 const double headroom17=68, margin18=128;
 readonly RectangleGeometry workClip17=new RectangleGeometry();
 double footLift17;
 double ClockSpace17{get{return prefs.Clock?30:0;}}
 double Ground{get{return Math.Max(area.Top,area.Bottom-ClockSpace17-size*.923-1/ratio);}}
 static double Clamp(double x,double a,double b){return Math.Max(a,Math.Min(x,b));}
 static BitmapImage Sprite(int i,bool right=false){
  string path=Path.Combine(home,i>=120?(right?"White15R":"White15"):"White08",(1+i).ToString("0000")+".png");
  if(i>=120&&!File.Exists(path))return Sprite(24+i%24);
  BitmapImage img;
  if(!frames.TryGetValue(path,out img)){
   img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.UriSource=new Uri(path);img.EndInit();img.Freeze();frames[path]=img;
  }return img;
 }
 static void Add(ContextMenu m,string title,Action a){
  MenuItem item=new MenuItem{Header=title,Padding=new Thickness(8,5,12,5)};
  item.Click+=delegate{a();};m.Items.Add(item);
 }
 void Say(string msg){if(DateTime.Now<pinned)return;if(nest!=null)RememberEvent(msg);label.Text=msg;words=83;bubble.Visibility=Visibility.Visible;}
 void Pop(){
  if(!prefs.Confetti)return;
  foreach(var o in stars)stage.Children.Remove(o);stars.Clear();
  for(int i=0;i<14;i++){
   var t=new TextBlock{Text=i%3==0?"✧":"✦",FontSize=rnd.Next(12,28),Foreground=i%2==0?Brushes.Gold:Brushes.MediumPurple,IsHitTestVisible=false};
   stage.Children.Add(t);stars.Add(t);
  }
 }
 void Mode(int p,int duration){
  if(Acting)StopAct();
  ResetSpring22();
  phase=p;limit=duration;frame=age=0;vx=vy=0;
  if(p!=6)ledge=IntPtr.Zero;
  if(p>=8){launchX=x;launchY=y;}
  if(p==1)target=area.Left+rnd.NextDouble()*Math.Max(1,area.Width-size);
  if(p==4){Say(chat[rnd.Next(chat.Length)]);Pop();}
  if(p==3)Say("呼噜……");
  if(p==7)Say("鼠标！别跑！");
 }
 void ResizePet(double d){
  double maximum=area.Width>0?Math.Min(368,Math.Min(area.Width,area.Height-ClockSpace17)-4):368;
  size=Clamp(d,134,maximum);Width=size+2*margin18;Height=size+92+2*headroom17;pic.Width=pic.Height=size;
  footLift17=0;
  stage.RenderTransform=new TranslateTransform(0,headroom17);
  stage.Clip=workClip17;
  Canvas.SetLeft(pic,margin18);Canvas.SetTop(pic,52);
  bubble.Width=Math.Min(size+72,248);label.MaxHeight=62;label.TextTrimming=TextTrimming.CharacterEllipsis;
  Canvas.SetLeft(bubble,(Width-bubble.Width)/2);Canvas.SetTop(bubble,20);
 }
 void Menu(){
  var m=new ContextMenu{FontFamily=new FontFamily("Microsoft YaHei UI"),FontSize=14};
  Add(m,"打开龙窝    中键",delegate{Hub(0);});
  Add(m,"龙窝拼音  ·  词库管理",LexPanel27);
  Add(m,"和阿巴龙聊天    双击",Chat);
  Add(m,"查看 Codex 周额度",delegate{ReadQuota(true,true);});
  Add(m,"投喂和换装",CarePanel);
  Add(m,"专注和待办",ToolsPanel);

  Add(m,"旅行手帐",OutingPanel);
  m.Items.Add(new Separator());
  Add(m,"爬上这扇窗",delegate{Manual("climb");});
  Add(m,"把窗口拖走",delegate{Manual("haul");});
  Add(m,"性格与记忆",delegate{Hub(4);});
  Menu19(m);DenMenu21(m);
  Add(m,"更多窗口动作",delegate{Hub(1);});
  Add(m,prefs.Vision?"关闭截图观察":"开启截图观察",delegate{ToggleView(!prefs.Vision);Say(viewStatus);});
  Add(m,"让 Codex 现在决定",ThinkFromMenu);
  if(sticky!=IntPtr.Zero)Add(m,"解除锁定窗口",delegate{sticky=IntPtr.Zero;});
  Add(m,"停手并复原    "+RestoreCount+" 扇",delegate{ReturnAll(true);});
  Add(m,"设置和自定义",delegate{Hub(2);});
  m.Items.Add(new Separator());
  Add(m,wild?"安静并复原":"恢复自主行动",delegate{if(wild)Quiet();else{pause=false;wild=true;nextReflex=DateTime.UtcNow.AddSeconds(20);PrefSave();}});
  Add(m,pause?"继续":"暂停",TogglePause35);
  Add(m,"退出阿巴龙    Alt+F4",Close);
  m.PlacementTarget=pic;menuOpen=true;m.Closed+=delegate{menuOpen=false;};m.IsOpen=true;
 }
 IntPtr last,fixture;
 bool Valid(IntPtr h,out Box b){
  b=new Box();int pid;GetWindowThreadProcessId(h,out pid);
  return h!=IntPtr.Zero&&(pid!=self||h==fixture)&&IsWindowVisible(h)&&!IsIconic(h)&&!IsZoomed(h)&&GetWindowRect(h,out b)&&b.R-b.L>190*ratio&&b.B-b.T>95*ratio&&b.T/ratio>area.Top+size*.8&&b.T/ratio<area.Bottom-45&&b.R/ratio>area.Left+100&&b.L/ratio<area.Right-100;
 }
 void Perch(bool msg){
  Box b;if(!Valid(last,out b)){Mode(4,90);if(msg)Say("把窗口往下挪一点嘛");return;}
  ledge=last;anchor=.18+.64*rnd.NextDouble();Mode(6,360);Say("搭个顺风车～");
 }
 void Bounds(){
  var source=PresentationSource.FromVisual(this);
  if(source!=null&&source.CompositionTarget!=null)
   ratio=Math.Max(.25,source.CompositionTarget.TransformToDevice.M11);
  SetArea();
  if(size>134&&size+4>Math.Min(area.Width,area.Height-ClockSpace17))ResizePet(size);
 }
 void Position17(){
  // A transient downward kick may pass the idle sole line. Lift immediately
  // and ease back down, without feeding this adjustment into IK or velocity.
  double bottom=area.Bottom-ClockSpace17-1/ratio;
  double need=Math.Max(0,y+size*raster16.Bottom17-bottom);
  footLift17=Math.Max(need,footLift17*.83);
  if(footLift17<.2&&need==0)footLift17=0;
  Left=Math.Round(x*ratio)/ratio-margin18;
  double displayY=Math.Max(area.Top,y-footLift17);
  if(Springing22){
   if((contact22&4)!=0)displayY=area.Top-size*raster16.Top22;
   else if((contact22&8)!=0)displayY=bottom-size*raster16.Bottom17;
  }
  Top=Math.Round(displayY*ratio)/ratio-52-headroom17;
  Sync23();double t=Top+headroom17;
  var clip=new Rect(area.Left-Left,area.Top-t,area.Width,area.Height);
  if(clip!=workClip17.Rect)workClip17.Rect=clip;
  double lo=Math.Max(2,clip.Left+2),hi=Math.Min(Width-2,clip.Right-2);
  double high=Math.Max(2-headroom17,clip.Top+2),low=Math.Min(size+90+headroom17,clip.Bottom-2);
  var free=new Size(double.PositiveInfinity,double.PositiveInfinity);
  double below=52+size*.932+2,clockHeight=0;
  if(wrist.Visibility==Visibility.Visible&&wrist.Parent!=null){
   wrist.FontSize=hi-lo<196?11:12;
   wrist.TextTrimming=TextTrimming.CharacterEllipsis;
   wrist.MaxWidth=Math.Max(1,hi-lo);wrist.Measure(free);
   Canvas.SetLeft(wrist,Clamp((Width-wrist.DesiredSize.Width)/2,lo,hi-wrist.DesiredSize.Width));
   Canvas.SetTop(wrist,Clamp(below,high,low-wrist.DesiredSize.Height));
   clockHeight=wrist.DesiredSize.Height+3;below+=clockHeight;
  }
  double tag=0;
  if(sightTag.Visibility==Visibility.Visible){
   sightTag.Measure(free);tag=sightTag.DesiredSize.Height+3;
   Canvas.SetLeft(sightTag,Clamp((Width-sightTag.DesiredSize.Width)/2,lo,hi-sightTag.DesiredSize.Width));
  }
  double h=0;
  if(bubble.Visibility==Visibility.Visible){
   bubble.MaxWidth=Math.Max(1,hi-lo);bubble.Measure(free);h=bubble.DesiredSize.Height;
   Canvas.SetLeft(bubble,Clamp((Width-bubble.DesiredSize.Width)/2,lo,hi-bubble.DesiredSize.Width));
  }
  double above=50-tag-h;
  if(ac!=null&&ac.action=="heart"&&!ac.returning)
   above-=Math.Max(0,Math.Min(size*.046,(size*.5+90)/17)*12-size*.45+12);
  double start=Clamp(above>=high||50-high>=low-below?above:below,high,low-tag-h);
  if(clockHeight>0&&start>50&&start<below)
   Canvas.SetTop(wrist,Math.Max(high,start-clockHeight));
  if(tag>0)Canvas.SetTop(sightTag,start);
  if(h>0)Canvas.SetTop(bubble,start+tag);
 }
 // During edge work allow the transparent HWND and part of the mesh
 // beyond the work area. Controls are laid out in the visible part only.
 void LimitBody18(){
  double bleed=ac!=null&&ac.action=="hide"?size*.80:ac!=null&&ac.grip&&ac.inside?size*.44:0;
  x=Clamp(x,area.Left-bleed,area.Right-size+bleed);
  y=Clamp(y,area.Top,Ground);
 }
 int lastPose16;
 void Draw(int animation){
  lastPose16=animation;
  LimitBody18();
  RenderBody16(animation);
  Position17();
  UpdateAccessory();
  if(--words<=0)bubble.Visibility=Visibility.Hidden;
  for(int j=0;j<stars.Count;j++){
   var t=stars[j];double a=6.283*j/stars.Count,r=size*(.72-.49*t.Opacity);
   Canvas.SetLeft(t,Width/2+r*Math.Cos(a));Canvas.SetTop(t,52+size/2+r*Math.Sin(a));t.Opacity=Math.Max(0,t.Opacity-.03);
  }
  if(stars.Count>0&&stars[0].Opacity==0){foreach(var t in stars)stage.Children.Remove(t);stars.Clear();}
 }
 void Step(){
  if(PairStep31())return;
  if((pause&&!held)||menuOpen){if(tick++%15==0){Bounds();LimitBody18();Position17();}if(pause&&!held)return;}
  if(menuOpen){RenderBody16(lastPose16==1?0:lastPose16);return;}
  if(tick++%10==0){Bounds();Box b;IntPtr h=GetForegroundWindow();if(Valid(h,out b))last=h;}
  double cx=F.Cursor.Position.X/ratio,cy=F.Cursor.Position.Y/ratio;
  age++;frame++;int anim=0;
  if(held){
   pic.RenderTransform=flip;
   SampleThrow22(cx,cy,time16.Elapsed.TotalSeconds);
   if(Math.Abs(cx-grabX-x)+Math.Abs(cy-grabY-y)>2)moved=true;
   x=cx-grabX;y=cy-grabY;Draw(2);return;
  }
  if(phase!=5||Acting)Gesture20(cx,cy);
  if(Acting){
   if(deskRunning&&ds.Cycle==0)StopAct();
   else if(ActStep())return;
  }
  if(WatchStep(cx,cy))return;
  if(ball!=null){double dx=carrying?target-x:ballX+21-size*.5-x;
    if(!ballHeld)x+=Clamp(dx,-15,15);y+=Clamp(Ground-y,-16,16);pic.RenderTransform=flip;Draw(ballHeld?0:1);return;}
  if((panel!=null||hub!=null)&&phase!=8&&phase!=3&&phase!=5){pic.RenderTransform=flip;Draw(busy?4:0);return;}
  if(phase>=10&&age<=limit){TrickStep();return;}
  if(age>limit&&phase!=5){
   if(y<Ground-2)Mode(5,180);
   else Mode(0,150);
  }
  switch(phase){
   case 0: y=Ground;break;
   case 1:anim=1;x+=Clamp(target-x,-5.7*prefs.Speed,5.7*prefs.Speed);y=Ground;if(Math.Abs(x-target)<2)Mode(0,90);break;
   case 3:y+=Clamp((Ground-y)*.21,0,18);if(Ground-y<.6)y=Ground;anim=Ground-y>6?2:3;break;
   case 4:anim=4;break;
   case 5:if(Advance22())Mode(0,85);else anim=2;break;
   case 6:Box rect;if(!Valid(ledge,out rect)){Mode(5,160);Say("地板呢？！");break;}
    double dx=(rect.L+(rect.R-rect.L)*anchor)/ratio-size/2-x,dy=rect.T/ratio-size*.917-y;
    x+=Clamp(dx,-24,24);y+=Clamp(dy,-24,24);anim=Math.Abs(dx)+Math.Abs(dy)>8?2:0;break;
   case 7:
    double angle=age*.039;
    double ex=cx-size*.5+Math.Cos(angle)*size*.67-x,ey=cy-size*.5+Math.Sin(angle)*size*.62-y;
    x+=Clamp(ex*.14,-23,23);y+=Clamp(ey*.14,-23,23);anim=2;break;
   case 8:
    anim=2;double u=EaseAct(age/74.0);
    y=launchY+(Ground-launchY)*u-Math.Min(size*1.15,Math.Max(0,launchY-area.Top))*Math.Sin(Math.PI*u);
    x=launchX+Clamp(area.Left+area.Right-size-2*launchX,-size*1.85,size*1.85)*u;
    if(age%26==1)Pop();break;
  }
  Draw(anim);
 }
 public Dragon(){
  Title="阿巴龙";AllowsTransparency=true;WindowStyle=WindowStyle.None;Background=null;
  ResizeMode=ResizeMode.NoResize;ShowActivated=false;Topmost=true;ShowInTaskbar=false;
  Content=stage;stage.Children.Add(pic);pic.RenderTransformOrigin=new Point(.5,.5);pic.Cursor=Cursors.Arrow;
  label.FontFamily=new FontFamily("Microsoft YaHei UI");label.Foreground=Brushes.White;label.FontSize=14;label.TextAlignment=TextAlignment.Center;
  bubble.Child=label;bubble.Background=new SolidColorBrush(Color.FromArgb(238,48,37,73));bubble.Padding=new Thickness(6,7,6,7);bubble.CornerRadius=new CornerRadius(16);bubble.IsHitTestVisible=false;stage.Children.Add(bubble);
  Init16();ResizePet(222);area=SystemParameters.WorkArea;x=area.Right-size-44;y=Ground;
  Mode(4,108);Say("阿巴阿巴……");Draw(4);
  label.TextWrapping=TextWrapping.Wrap;Panel.SetZIndex(bubble,45);
  Icon=Sprite(0);
  pic.MouseDown+=(sender,e)=>{if(e.ChangedButton==MouseButton.Left){InterruptPlay();touched=DateTime.UtcNow;}};
  pic.MouseDown+=(o,e)=>{if(e.ChangedButton==MouseButton.Middle){Hub(0);e.Handled=true;}};
  bubble.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;InterruptPlay();Chat();};
  pic.MouseRightButtonUp+=delegate{Menu();};
  pic.MouseWheel+=(o,e)=>{InterruptPlay();ResizePet(size+Math.Sign(e.Delta)*18);if(phase==0)y=Ground;Draw(0);};
  pic.MouseLeftButtonDown+=(o,e)=>{
   held=true;moved=false;pic.CaptureMouse();px=F.Cursor.Position.X/ratio;py=F.Cursor.Position.Y/ratio;grabX=px-x;grabY=py-y;BeginThrow22(px,py,time16.Elapsed.TotalSeconds);
   if(e.ClickCount==2){held=false;pic.ReleaseMouseCapture();DoubleTap21();}
  };
  pic.MouseMove+=delegate{if(held)SampleThrow22(F.Cursor.Position.X/ratio,F.Cursor.Position.Y/ratio,time16.Elapsed.TotalSeconds);};
  pic.MouseLeftButtonUp+=delegate{
   if(!held)return;Release22(F.Cursor.Position.X/ratio,F.Cursor.Position.Y/ratio,time16.Elapsed.TotalSeconds);held=false;pic.ReleaseMouseCapture();
   if(moved){IntPtr hit;if(wild&&!pause&&prefs.DropLock&&Math.Abs(vx)+Math.Abs(vy)<9&&PlayUnderPointer(out hit)){sticky=hit;if(DispatchAction("climb",hit,"抓稳了，就爬这扇。","手动"))return;}double a=vx,b=vy;Mode(5,160);vx=a;vy=b;if(Math.Abs(a)+Math.Abs(b)>10)Say("哇啊啊啊！");}
   else {if(!PokeFaint21()){PetTouch();Mode(4,85);}}
  };
  pic.LostMouseCapture+=delegate{if(held){held=false;Mode(5,120);}};
  Loaded+=delegate{Bounds();timer.Interval=TimeSpan.FromMilliseconds(20);timer.Tick+=delegate{double t=time16.Elapsed.TotalMilliseconds;Step();timer.Interval=TimeSpan.FromMilliseconds(Clamp(28.5-(time16.Elapsed.TotalMilliseconds-t),3,28));};timer.Start();};
  InitTray35();
  StateChanged+=delegate{if(WindowState==WindowState.Minimized){timer.Stop();if(directorReady)ReturnAll(false);}else if(IsLoaded)timer.Start();};
  Closed+=delegate{timer.Stop();DisposeTray35();Finish();if(nest!=null)FinishLife();};
 }
 static System.Threading.Mutex mutex;
 [STAThread]static void Main(string[] args){
  bool test=args.Length>0&&args[0]=="--test";
  bool ok;mutex=new System.Threading.Mutex(true,test?"AbaLabTest":"AbaLabDesktop",out ok);if(!ok)return;
  try{
   Application a=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
   if(test){
    testStartup36=System.IO.Path.Combine(home,"启动测试 "+Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(testStartup36);
   }
   var d=new Dragon();a.MainWindow=d;d.Show();
   if(!test){if(Array.IndexOf(args,"--observe")>=0)d.BeginField();d.BeginLife();}
   if(test){{
     d.Dispatcher.BeginInvoke(new Action(delegate{
      if(d.ShowInTaskbar||d.tray35==null||!d.tray35.Visible||d.face35==null)throw new Exception("controls");
      d.RefreshLogin36();
      if(d.login36.Checked)throw new Exception("startup default");
      d.login36.PerformClick();d.RefreshLogin36();
      if(!d.login36.Checked||!File.Exists(d.StartupLink36()))throw new Exception("startup on");
      d.login36.PerformClick();d.RefreshLogin36();
      if(d.login36.Checked||File.Exists(d.StartupLink36()))throw new Exception("startup off");
      for(int j=0;j<204;j++){if(Sprite(j).PixelWidth<300)throw new Exception("size");
       if(j>=120)foreach(bool right in new[]{false,true}){
        if(!File.Exists(Path.Combine(home,right?"White15R":"White15",(j+1).ToString("0000")+".png"))||Sprite(j,right).PixelWidth<300)throw new Exception("pose");
       }
      }
      Window probe=new Window{Title="Aba test ledge",Width=344,Height=143,Left=d.area.Left+40,Top=d.area.Top+287,ShowActivated=false,ShowInTaskbar=false};
      probe.Show();Box bb;IntPtr handle=new System.Windows.Interop.WindowInteropHelper(probe).Handle;
      d.fixture=handle;if(!d.Valid(handle,out bb))throw new Exception("edge test failed");
      d.last=handle;d.Perch(true);for(int j=0;j<150;j++)d.Step();double first=d.y;
      probe.Top+=42;for(int j=0;j<6;j++)d.Step();if(Math.Abs(d.y-first-42)>3)throw new Exception("follow test failed");
      probe.Close();d.fixture=IntPtr.Zero;d.Step();if(d.phase!=5)throw new Exception("fall test failed");
      pause=true;int prev=d.age;d.Step();if(d.age!=prev)throw new Exception("pause");pause=false;
      d.display35.PerformClick();if(d.WindowState!=WindowState.Minimized||d.timer.IsEnabled)throw new Exception("tray hide");
      d.display35.PerformClick();if(d.WindowState!=WindowState.Normal||!d.timer.IsEnabled)throw new Exception("tray restore");
      foreach(int i in new[]{0,1,3,4,5,6,7,8}){d.Mode(i,90);for(int j=0;j<15;j++)d.Step();}
      d.Mode(4,90);d.Say("阿巴阿巴……");d.Step();d.UpdateLayout();RenderTargetBitmap b=new RenderTargetBitmap((int)d.Width,(int)d.Height,96,96,PixelFormats.Pbgra32);b.Render(d);
      var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(b));using(var f=File.Create(Path.Combine(home,"smoke.png")))enc.Save(f);
      File.WriteAllText(Path.Combine(home,"smoke.log"),"V36 startup shortcut off/on/off in sandbox, tray icon, taskbar hidden, tray hide/restore, ledge follow, fall, pause, minimize OK. Decoded "+frames.Count+" | live mesh vertices="+d.raster16.VertexCount+" triangles="+d.raster16.TriangleCount+" bones="+d.skin16.Length+" CPU ms="+(d.renderCost16/d.total16).ToString("F1"));d.quit35.PerformClick();if(d.tray35!=null)throw new Exception("tray cleanup");
     }));
    }
   }
   a.Run();if(test)File.AppendAllText(Path.Combine(home,"smoke.log")," | tray quit and cleanup OK");
  }catch(Exception ex){File.AppendAllText(Path.Combine(home,"failure-"+DateTime.Now.Ticks+".log"),ex.ToString());Environment.ExitCode=1;}
 }
}
