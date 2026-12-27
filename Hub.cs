using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Web.Script.Serialization;
using System.IO;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using F=System.Windows.Forms;

partial class Dragon{
 public class Lifestyle{
  public double Elasticity22=.76,Scale=224,Alpha=1,Speed=1; public bool Daily21=true,Night21=true,Paper21=true,Gestures=true,Vision=true,Invite=true,Auto=true,Speak=false,Bubbles=true,Always=true,Brain=true,Moving=true,DropLock=true,Reflex=true,Quota=true,Confetti=true,Clock=false;
  public int HelloSeconds=90,ThinkSeconds=45,Period=45,Display=0;public string Name="阿巴龙",Memo="",Chatter="";
 }
 Lifestyle prefs=new Lifestyle();
 string configFile=System.IO.Path.Combine(home,"aba-settings.json");
 DispatcherTimer rhythm=new DispatcherTimer();
 int nextTalk,brew,hubTab;
 Window hub;StackPanel page;TextBlock wallet,board,sessionText,instrument;
 Image portrait;
 DateTime launch=DateTime.Now;
 SpeechSynthesizer voice;

 string news="今天也要开心摸鱼！";
 List<string> eventsLog=new List<string>();
 TextBlock wrist=new TextBlock{FontSize=12,Foreground=Brushes.White,Background=Paint("#DE392957"),Padding=new Thickness(8,4,8,4),IsHitTestVisible=false};
 void PrefSave(){
  prefs.Scale=size;prefs.Auto=wild;prefs.Quota=reminders;
  try{File.WriteAllText(configFile,new JavaScriptSerializer().Serialize(prefs));}catch{Say("设置保存失败");}
 }
 void Voice(string text){
  try{if(voice==null){voice=new SpeechSynthesizer();voice.SetOutputToDefaultAudioDevice();}voice.SpeakAsyncCancelAll();voice.SpeakAsync(text.Substring(0,Math.Min(420,text.Length)));}
  catch{prefs.Speak=false;Say("未找到系统语音");}
 }
 void RememberEvent(string s){
  news=s;eventsLog.Insert(0,DateTime.Now.ToString("HH:mm")+"    "+s);
  if(eventsLog.Count>60)eventsLog.RemoveAt(eventsLog.Count-1);
 }
 void SetArea(){
  var displays=F.Screen.AllScreens;
  if(prefs.Display<0||prefs.Display>=displays.Length)prefs.Display=0;
  var r=displays[prefs.Display].WorkingArea;
  area=new Rect(r.X/ratio,r.Y/ratio,r.Width/ratio,r.Height/ratio);
 }
 void BeginLife(){
  try{if(File.Exists(configFile))prefs=new JavaScriptSerializer().Deserialize<Lifestyle>(File.ReadAllText(configFile))??prefs;}catch{}
  prefs.HelloSeconds=(int)Clamp(prefs.HelloSeconds,45,600);
  prefs.Period=(int)Clamp(prefs.Period,5,120);prefs.Speed=Clamp(prefs.Speed,.5,3);prefs.ThinkSeconds=(int)Clamp(prefs.ThinkSeconds,20,180);
  wild=prefs.Auto;reminders=prefs.Quota;Topmost=prefs.Always;pic.Opacity=Clamp(prefs.Alpha,.2,1);
  Title=prefs.Name;ResizePet(prefs.Scale);Bounds();x=area.Right-size-40;y=Ground;stage.Children.Add(wrist);wrist.Visibility=Visibility.Collapsed;
  InitCare();InitTools();InitOuting();StartNotices();InitToy();
  SightInit();InitDirector();nextTalk=65;InitLife21();
  rhythm.Interval=TimeSpan.FromSeconds(1);rhythm.Tick+=delegate{Pulse();};rhythm.Start();
  Mode(4,98);Say(prefs.Vision&&prefs.Brain&&wild?"识图已开，右键可关闭":"右键开龙窝，双击找我聊！");Draw(4);InitDen21();
 }
 void FinishLife(){
  SaveDay21();EndRain();EndWeather();
  rhythm.Stop();EndToy();EndStudio();EndOuting();EndTools();SaveCare();PrefSave();
  if(voice!=null){try{voice.SpeakAsyncCancelAll();voice.Dispose();}catch{}}
 }
 [StructLayout(LayoutKind.Sequential)]struct MemInfo{public uint length,load;public ulong total,free,page,unused,virt,a,b;}
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx(ref MemInfo m);
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
 long lastAll,lastIdle;int cpu,ram;
 void Pulse(){
  RefreshDen21();SampleDay21();
  var info=new MemInfo{length=(uint)Marshal.SizeOf(typeof(MemInfo))};if(GlobalMemoryStatusEx(ref info))ram=(int)info.load;
  long i,k,u;if(GetSystemTimes(out i,out k,out u)){long dt=k+u-lastAll;if(dt>0&&lastAll>0)cpu=(int)Clamp(100-100.0*(i-lastIdle)/dt,0,100);lastAll=k+u;lastIdle=i;}
  if(hub!=null){
   if(portrait!=null)portrait.Source=pic.Source;
   if(wallet!=null)wallet.Text=CareSummary();
   if(board!=null)board.Text=ToolsSummary()+"\n"+OutingSummary()+(brew>0?"    ·    打工还剩 "+brew+" 秒":"");
   if(sessionText!=null)sessionText.Text=news;
   if(instrument!=null)instrument.Text="CPU  "+cpu+"%     内存  "+ram+"%     陪伴  "+(int)(DateTime.Now-launch).TotalMinutes+" 分钟";
  }
  wrist.Visibility=prefs.Clock?Visibility.Visible:Visibility.Collapsed;
  if(prefs.Clock){wrist.Text=DateTime.Now.ToString("HH:mm")+"   CPU "+cpu+"%   RAM "+ram+"%";Position17();}
  if(brew>0&&--brew==0){Reward("打工",12);Pop();Say("摸鱼下班，赚了 12 金币！");return;}
  SenseTick();
  if(closing||pause||WindowState!=WindowState.Normal||held||menuOpen||OwnedWindows.Cast<Window>().Any(w=>w.IsVisible&&w!=denWindow21)||busy)return;
  if(deskRunning&&ds.Cycle==0)return;
  if(!Acting&&!Thinking&&!HasPlan&&wild&&prefs.Bubbles&&--nextTalk<=0){
   nextTalk=rnd.Next(85,201);
   string[] lines=(prefs.Chatter??"").Split(new[]{'\n','\r'},StringSplitOptions.RemoveEmptyEntries);
   if(lines.Length>0&&rnd.Next(2)==0){string pick=lines[rnd.Next(lines.Length)];Say(pick.Substring(0,Math.Min(28,pick.Length)));}
   else if(nest.Food<32)Say("饿了……饭团还有吗？");
   else if(cpu>86)Say("CPU 都忙到 "+cpu+"% 啦！");
   else if(DateTime.Now.Hour<6)Say("天都快亮了，休息一会吧");
   else Say(new[]{"第 "+(int)(DateTime.Now-launch).TotalMinutes+" 分钟，龙还在！","听说用尾巴敲代码更快。","这块显卡看起来好酥脆。","我能在窗口上搭便车！","让我去旅行吧，带礼物回来。","我可以陪你专注 25 分钟。","给我戴个星糖光环嘛！","现在是 "+DateTime.Now.ToString("HH:mm")+"，喝水了吗？"}[rnd.Next(8)]);
  }
 }
 void Quiet(){
  
  PersonaEvent("quiet");wild=false;pause=false;ReturnAll(false);Mode(0,100);x=area.Right-size-10;y=Ground;pinned=DateTime.MinValue;Say(RestoreCount>0?"停手了，还有窗口正忙。":"好，我乖乖坐这里。");PrefSave();
 }
 void Roll(){
  int n=rnd.Next(1,7);Say("替你掷出了 "+n+" 点！");Pop();
 }
 void ClockIn(){if(brew>0){Say("还有 "+brew+" 秒下班。");return;}brew=60;Say("出发！去机房搬显卡。");Mode(1,180);}
 TextBlock HText(string s,double font=14,string color="#34294D",bool bold=false){
  return new TextBlock{Text=s,FontSize=font,Foreground=Paint(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
 }
 Button Tile(string title,string subtitle,Action click,int tint){
  var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
  text.Children.Add(HText(title,16,"#302444",true));
  var cap=HText(subtitle,12,"#645B73");cap.Margin=new Thickness(0,4,0,0);text.Children.Add(cap);
  var b=new Button{Content=text,HorizontalContentAlignment=HorizontalAlignment.Stretch,MinHeight=74,Padding=new Thickness(14,9,12,9),Margin=new Thickness(4),Cursor=Cursors.Hand,BorderThickness=new Thickness(0),Background=Paint(new[]{"#E8DEF9","#D8F1EF","#FFE6D9","#F9E0EC","#E1EAFB","#FFFFFF"}[tint%6])};
  b.Click+=delegate{click();};return b;
 }
 void HSection(string s){var h=HText(s,13,"#77678F",true);h.Margin=new Thickness(6,13,0,6);page.Children.Add(h);}
 void Switcher(string caption,bool val,Action<bool> action){
  var c=new CheckBox{Content=caption,IsChecked=val,FontSize=14,Foreground=Paint("#382653"),Margin=new Thickness(7,6,0,6),VerticalContentAlignment=VerticalAlignment.Center};
  c.Click+=delegate{action(c.IsChecked==true);PrefSave();};page.Children.Add(c);
 }
 void RangeBar(string title,double min,double max,double val,double step,Action<double> apply){
  var p=new DockPanel{Margin=new Thickness(7,7,7,7)};var label=HText(title+"  "+val.ToString("0.##"));label.Width=166;p.Children.Add(label);
  var bar=new Slider{Minimum=min,Maximum=max,Value=val,TickFrequency=step,IsSnapToTickEnabled=true};bar.ValueChanged+=delegate{label.Text=title+"  "+bar.Value.ToString("0.##");apply(bar.Value);};bar.PreviewMouseLeftButtonUp+=delegate{PrefSave();};p.Children.Add(bar);page.Children.Add(p);
 }
 void HubPage(int n){
  viewText=brainReadout=null;hubTab=n;page.Children.Clear();sessionText=board=null;
  var tabs=new UniformGrid{Columns=5};string[] titles={"龙窝","爬窗","个性","日志","记忆"};
  for(int j=0;j<5;j++){int idx=j;tabs.Children.Add(Btn(titles[j],delegate{HubPage(idx);},n==j));}page.Children.Add(tabs);
  if(n==0){
   var g=new UniformGrid{Columns=2,Margin=new Thickness(0,11,0,0)};page.Children.Add(g);
   g.Children.Add(Tile("和我聊聊","Codex  ·  对话与周额度",delegate{hub.Close();Chat();},0));
   g.Children.Add(Tile("日常照料","喂食、洗澡、商店和成就",CarePanel,3));
   g.Children.Add(Tile("专注工作台","计时、提醒、待办和便签",ToolsPanel,1));
   g.Children.Add(Tile("窗口互动","爬窗、搭车、咬住窗框搬走",delegate{HubPage(1);},2));
   g.Children.Add(Tile("旅行手帐","派遣白龙，带回当地纪念品",OutingPanel,4));
   g.Children.Add(Tile("拍张照片","动作、贴纸和纪念卡",StudioPanel,5));
   g.Children.Add(Tile("复原窗口","把搬过的窗送回原位",delegate{ReturnAll(true);},5));
   g.Children.Add(Tile("Codex 自主","观察桌面，编排连续动作",ThinkFromMenu,5));
   var quick=new UniformGrid{Columns=4,Margin=new Thickness(0,5,0,0)};
   quick.Children.Add(Btn("词库管理",LexPanel27));quick.Children.Add(Btn("城市天气",WeatherPanel));quick.Children.Add(Btn("流星雨",Rain));quick.Children.Add(Btn("开始打工",ClockIn));page.Children.Add(quick);
   HSection("正在进行");board=HText(ToolsSummary()+"\n"+OutingSummary(),13);board.Margin=new Thickness(8,0,6,5);page.Children.Add(board);
   sessionText=HText(news,13,"#7A529F");sessionText.Margin=new Thickness(8,4,6,5);page.Children.Add(sessionText);
  }else if(n==1){
   StagePanel();
   HSection("导演一下   /   桌面动作");var gg=new UniformGrid{Columns=3};page.Children.Add(gg);
   string[] a={"贴墙攀爬","倒挂天花板","绕桌飞一圈","偷偷探头","打喷嚏","追鼠标","流星翻滚","跳上窗口","抛硬币","掷骰子","睡觉","回到右下角"};
   for(int i=0;i<a.Length;i++){int j=i;var b=Btn(a[i],delegate{hub.Close();pause=false;if(j<5)Trick(j+10);else if(j==5)Mode(7,360);else if(j==6)Mode(8,74);else if(j==7)Manual("perch");else if(j==8)Say(rnd.Next(2)==0?"正面！":"反面！");else if(j==9)Roll();else if(j==10)Mode(3,900);else{x=area.Right-size;y=Ground;Mode(0,90);}});b.Margin=new Thickness(4);gg.Children.Add(b);}
  }else if(n==2){
   CompanionSettings();
   HSection("实时 3D    /    "+skin16.Length+" 根骨骼    ·    "+raster16.TriangleCount+" 个三角面");page.Children.Add(HText("手脚 IK   ·   骨骼混合   ·   发束与龙尾弹簧     "+(renderCost16/Math.Max(total16,1)).ToString("0.0")+" ms / 帧",12));Switcher("放飞自我，允许白龙自主走动",wild,v=>{wild=v;if(!v)Quiet();});
   Switcher("Codex 自主决策（消耗账户额度）",prefs.Brain,v=>{prefs.Brain=v;if(!v)BrainCancel();});
   RangeBar("计划间隔（秒）",20,180,prefs.ThinkSeconds,5,v=>{prefs.ThinkSeconds=(int)v;nextIdea=DateTime.UtcNow.AddSeconds(IdeaPeriod());});
   Switcher("允许拖动普通窗口",prefs.Moving,v=>{prefs.Moving=v;if(!v)ReturnAll(true);});
   Switcher("轻放在窗口上时锁定",prefs.DropLock,v=>{prefs.DropLock=v;if(!v)sticky=IntPtr.Zero;});
   Switcher("对桌面变化做出本地反应",prefs.Reflex,v=>prefs.Reflex=v);
   Switcher("桌面日报 · 本机统计常用应用时长",prefs.Daily21,v=>prefs.Daily21=v);
   Switcher("复制文本时叼走道具纸条（不读内容）",prefs.Paper21,v=>prefs.Paper21=v);
   Switcher("夜间离开后偷偷巡视",prefs.Night21,v=>prefs.Night21=v);
   page.Children.Add(Btn("查看今日桌面日报",delegate{MessageBox.Show(hub,Summary21(),"阿巴龙的桌面考古");}));
   Switcher("鼠标逗龙 · 在身边画圈或左右晃动",prefs.Gestures,v=>prefs.Gestures=v);
   Switcher("主动说悄悄话",prefs.Bubbles,v=>prefs.Bubbles=v);
   Switcher("星星特效",prefs.Confetti,v=>prefs.Confetti=v);
   Switcher("浮动时钟和系统负载",prefs.Clock,v=>prefs.Clock=v);
   Switcher("白龙保持在窗口最上方",Topmost,v=>Topmost=prefs.Always=v);
   RangeBar("体型",134,368,size,2,v=>{ResizePet(v);Draw(0);});
   RangeBar("不透明度",.25,1,pic.Opacity,.05,v=>pic.Opacity=prefs.Alpha=v);
   RangeBar("撞边弹性",.35,.91,Clamp(prefs.Elasticity22,.35,.91),.01,v=>prefs.Elasticity22=v);
   RangeBar("奔跑速度",.5,3,prefs.Speed,.25,v=>prefs.Speed=v);
   var screens=new ComboBox{Margin=new Thickness(7),Padding=new Thickness(6)};
   foreach(var s in F.Screen.AllScreens)screens.Items.Add("活动屏幕 "+(screens.Items.Count+1)+"   "+s.Bounds.Width+" × "+s.Bounds.Height+(s.Primary?"  主屏":""));
   screens.SelectedIndex=prefs.Display;screens.SelectionChanged+=delegate{ReturnAll(false);prefs.Display=screens.SelectedIndex;Bounds();x=area.Right-size;y=Ground;Draw(0);PrefSave();};page.Children.Add(screens);
   HSection("聊天和提醒");Switcher("自动播报 Codex 周额度",reminders,v=>reminders=v);
   RangeBar("额度间隔（分）",5,120,prefs.Period,5,v=>{prefs.Period=(int)v;notices.Interval=TimeSpan.FromMinutes(v);});
   Switcher("用 Windows 系统声音朗读聊天回复",prefs.Speak,v=>{prefs.Speak=v;if(v)Voice("阿巴阿巴，听得见吗？");else if(voice!=null)voice.SpeakAsyncCancelAll();});
   HSection("昵称   /   仅用于本地显示");Field(prefs.Name,1,16,v=>{prefs.Name=v.Trim()==""?"阿巴龙":v.Trim();Title=prefs.Name;});
   HSection("自定义气泡   /   每行一句，保存在本地");Field(prefs.Chatter,3,1000,v=>prefs.Chatter=v);
   HSection("给 Codex 的长期偏好   /   每次新对话随首条消息发送");Field(prefs.Memo,3,1200,v=>prefs.Memo=v);
  }else if(n==4){MindPanel();PersonaPanel();}else{
   HSection("本次出场记录   /   对话共享可在记忆页设置");
   foreach(var s in eventsLog){var l=HText(s,14);l.Margin=new Thickness(7,6,7,6);page.Children.Add(l);}
   HSection("操作说明");page.Children.Add(HText("双击聊天，鼠标中键打开龙窝。滚轮改变体型，按住可以把龙甩出去。右键随时收场。主窗口的 × 会关闭所有附属窗口。",14));
  }
 }
 void Field(string initial,int rows,int max,Action<string> set){
  var input=new TextBox{Text=initial,MaxLength=max,AcceptsReturn=rows>1,MinLines=rows,MaxLines=rows,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(8),Margin=new Thickness(6)};
  input.TextChanged+=delegate{set(input.Text);};input.LostFocus+=delegate{PrefSave();};page.Children.Add(input);
 }
 void Hub(int tab){
  if(hub!=null){hub.WindowState=WindowState.Normal;hub.Activate();HubPage(tab);return;}
  hub=new Window{Owner=this,Title="阿巴龙   /   龙窝",Width=530,Height=Math.Min(area.Height-22,717),MinWidth=430,MinHeight=360,Background=Paint("#F7F5FC"),FontFamily=new FontFamily("Microsoft YaHei UI"),ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterScreen};
  var main=new DockPanel{Margin=new Thickness(18,14,18,16)};hub.Content=main;
  var head=new DockPanel{Margin=new Thickness(0,0,0,13)};DockPanel.SetDock(head,Dock.Top);main.Children.Add(head);
  portrait=new Image{Width=82,Height=82,Source=pic.Source};head.Children.Add(portrait);
  var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};head.Children.Add(labels);
  labels.Children.Add(HText(prefs.Name+" 的龙窝",22,"#322448",true));wallet=HText(CareSummary(),13,"#734BA1");labels.Children.Add(wallet);instrument=HText("正在读数…",12,"#746A83");labels.Children.Add(instrument);
  var bottom=new UniformGrid{Columns=3,Margin=new Thickness(0,12,0,0)};DockPanel.SetDock(bottom,Dock.Bottom);main.Children.Add(bottom);
  bottom.Children.Add(Btn("安静一下",delegate{Quiet();HubPage(hubTab);}));
  bottom.Children.Add(Btn("让她自己想",ThinkFromMenu,true));
  bottom.Children.Add(Btn("退出阿巴龙",Close));
  page=new StackPanel();main.Children.Add(new ScrollViewer{Content=page,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
  HubPage(tab);hub.Closed+=delegate{hub=null;PrefSave();};hub.Show();
 }
}