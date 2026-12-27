using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

// Dispatcher-owned clocks. Timers and personal notes never leave this application.
partial class Dragon {
 public sealed class DeskEntry {
  public string Text {get;set;}
  public bool Done {get;set;}
  public bool Paid {get;set;}
  public long Due {get;set;}
  public bool Priority {get;set;}
 }
 public sealed class DeskDay {
  public int Focus {get;set;}
  public int Rounds {get;set;}
  public int Checked {get;set;}
  public int Water {get;set;}
  public int Stretch {get;set;}
 }
 public sealed class DeskState {
  public List<DeskEntry> Tasks {get;set;}
  public List<DeskEntry> Alarms {get;set;}
  public Dictionary<string,DeskDay> Log {get;set;}
  public string Notes {get;set;}
  public string Draft {get;set;}
  public string Latest {get;set;}
  public int Focus {get;set;}
  public int Break {get;set;}
  public int LongBreak {get;set;}
  public int Count {get;set;}
  public int Cycle {get;set;}
  public int Length {get;set;}
  public int Left {get;set;}
  public int DrinkEvery {get;set;}
  public int MoveEvery {get;set;}
  public bool Auto {get;set;}
  public DeskState(){
   Tasks=new List<DeskEntry>();Alarms=new List<DeskEntry>();Log=new Dictionary<string,DeskDay>();
   Focus=25;Break=5;LongBreak=15;Notes=Draft=Latest="";
  }
 }

 readonly DispatcherTimer deskPulse=new DispatcherTimer {Interval=TimeSpan.FromSeconds(1)};
 readonly string deskFile=Path.Combine(home,"DeskData.json");
 DeskState ds;
 Window desk,deskAlert;
 StackPanel deskBody;
 TextBlock deskClock,deskMode,deskBanner,deskStats,deskStatus,deskHint;
 Button deskStart;
 readonly List<Button> deskNav=new List<Button>();
 Border deskProgress,deskTrack;
 bool deskRunning,deskDirty,deskBad,deskLoaded;
 int deskPage;
 string deskDate;
 DateTime deskUntil,deskDrink,deskMove,deskFade;
 static DateTime DeskNow {get{return DateTime.UtcNow;}}
 static string DeskToday {get{return DateTime.Today.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);}}
 DeskDay DeskStats() {
  DeskDay result;
  if(!ds.Log.TryGetValue(DeskToday,out result))ds.Log[DeskToday]=result=new DeskDay();
  return result;
 }
 static int DeskRange(int n,int a,int b) {return Math.Max(a,Math.Min(n,b));}
 void InitTools(){
  if(deskLoaded)return;
  deskLoaded=true;ds=new DeskState();
  try{
   if(File.Exists(deskFile)){
    var saved=new JavaScriptSerializer().Deserialize<DeskState>(File.ReadAllText(deskFile,Encoding.UTF8));
    if(saved==null||saved.Tasks==null||saved.Alarms==null||saved.Log==null||
       saved.Tasks.Any(t=>t==null)||saved.Alarms.Any(t=>t==null||t.Due<0||t.Due>DateTime.MaxValue.Ticks)||
       saved.Log.Values.Any(t=>t==null))throw new InvalidDataException();
    ds=saved;
    ds.Focus=DeskRange(ds.Focus,1,180);ds.Break=DeskRange(ds.Break,1,60);ds.LongBreak=DeskRange(ds.LongBreak,1,90);
    ds.DrinkEvery=DeskRange(ds.DrinkEvery,0,240);ds.MoveEvery=DeskRange(ds.MoveEvery,0,240);
    ds.Left=DeskRange(ds.Left,0,10800);ds.Length=DeskRange(ds.Length,ds.Left,10800);
    ds.Cycle=DeskRange(ds.Cycle,0,2);
   }
  }catch{deskBad=true;}
  deskDate=DeskToday;
  deskDrink=DeskNow.AddMinutes(ds.DrinkEvery);deskMove=DeskNow.AddMinutes(ds.MoveEvery);
  deskPulse.Tick+=DeskTick;deskPulse.Start();
 }
 void EndTools(){
  if(!deskLoaded)return;
  deskPulse.Stop();deskPulse.Tick-=DeskTick;
  if(deskRunning){ds.Left=Math.Max(1,(int)Math.Ceiling((deskUntil-DeskNow).TotalSeconds));deskRunning=false;deskDirty=true;}
  DeskSave();deskLoaded=false;
 }
 void DeskSave(){
  if(!deskDirty||ds==null||deskBad)return;
  try{
   string json=new JavaScriptSerializer().Serialize(ds);
   string tmp=deskFile+".new";
   File.WriteAllText(tmp,json,new UTF8Encoding(false));
   if(File.Exists(deskFile))File.Replace(tmp,deskFile,deskFile+".bak",true);
   else File.Move(tmp,deskFile);
   deskDirty=false;
   if(deskStatus!=null)deskStatus.Text="已存入本机  ·  "+DateTime.Now.ToString("HH:mm");
  }catch{if(deskStatus!=null)deskStatus.Text="未保存，请检查目录权限";}
 }
 string DeskPhase(){return ds.Cycle==0?"专注":ds.Cycle==1?"短休息":"长休息";}
 int DeskMinutes(){return ds.Cycle==0?ds.Focus:ds.Cycle==1?ds.Break:ds.LongBreak;}
 string DeskRemaining(){
  int n=ds.Left>0?ds.Left:DeskMinutes()*60;
  return (n/60).ToString("00")+":"+(n%60).ToString("00");
 }
 string ToolsSummary(){
  if(ds==null)return "效率工作台";
  var s=DeskStats();
  if(ds.Left>0)return DeskPhase()+(deskRunning?"中  ":"暂停  ")+DeskRemaining();
  return "专注 "+s.Focus+" 分钟  ·  待办 "+ds.Tasks.Count(t=>!t.Done)+" 项";
 }
 void DeskNotify(string title,string message){
  ds.Latest=DateTime.Now.ToString("HH:mm")+"  "+title+"  "+message;
  deskDirty=true;
  if(deskBanner!=null)deskBanner.Text=ds.Latest;
  if(!IsVisible||WindowState==WindowState.Minimized)return;
  Say(title);
  if(deskAlert!=null)deskAlert.Close();
  var a=new Window{Title="阿巴龙提醒",Owner=this,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,
   ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,ShowActivated=false,Topmost=true,Width=318,SizeToContent=SizeToContent.Height,
   FontFamily=new FontFamily("Microsoft YaHei UI")};
  var body=new StackPanel();
  var row=new DockPanel();
  var close=Btn("知道啦",delegate{a.Close();});DockPanel.SetDock(close,Dock.Right);row.Children.Add(close);
  row.Children.Add(DeskText(title,16,"#FFE6AC",true));body.Children.Add(row);
  var detail=DeskText(message,14,"#FFFFFF");detail.MaxHeight=90;detail.Margin=new Thickness(0,7,0,0);body.Children.Add(detail);
  a.Content=DeskBox(body,"#3B2C57",15);
  Rect screen=SystemParameters.WorkArea;a.Left=screen.Right-338;a.Top=screen.Top+18;
  deskAlert=a;deskFade=DeskNow.AddSeconds(12);a.Closed+=delegate{if(deskAlert==a)deskAlert=null;};a.Show();
 }
 void DeskBegin(){
  if(ds.Left<=0)ds.Length=ds.Left=DeskMinutes()*60;
  deskRunning=true;deskUntil=DeskNow.AddSeconds(ds.Left);deskDirty=true;DeskRefresh();
 }
 void DeskAdvance(bool finished){
  bool focus=ds.Cycle==0;
  int old=ds.Cycle;
  deskRunning=false;
  if(focus&&finished){
   var stats=DeskStats();stats.Focus+=ds.Length/60;stats.Rounds++;ds.Count++;
   Reward("专注",Math.Max(1,ds.Length/300));
  }
  ds.Cycle=focus?(finished&&ds.Count%4==0?2:1):0;
  ds.Length=ds.Left=0;
  if(finished){
   if(ds.Auto)DeskBegin();
   DeskNotify(old==0?"专注完成啦！":"休息结束啦！", (ds.Auto?"已开始":"下一段是")+DeskMinutes()+" 分钟"+DeskPhase()+"。");
  }
  deskDirty=true;DeskRefresh();
 }
 void DeskTick(object sender,EventArgs args){
  DateTime now=DeskNow;
  if(deskAlert!=null&&now>=deskFade)deskAlert.Close();
  bool rebuild=deskDate!=DeskToday;
  deskDate=DeskToday;
  if(deskRunning){
   ds.Left=Math.Max(0,(int)Math.Ceiling((deskUntil-now).TotalSeconds));
   if(ds.Left==0)DeskAdvance(true);
   else if(ds.Left%60==0)deskDirty=true;
  }
  if(ds.DrinkEvery>0&&now>=deskDrink){
   deskDrink=now.AddMinutes(ds.DrinkEvery);DeskNotify("喝口水吧","龙龙也要补充水分。");
  }
  if(ds.MoveEvery>0&&now>=deskMove){
   deskMove=now.AddMinutes(ds.MoveEvery);DeskNotify("起来走走吧","抬头看看远处，松一松肩膀。");
  }
  var due=ds.Alarms.Where(t=>!t.Done&&t.Due<=now.Ticks).ToList();
  if(due.Count>0){
   foreach(var t in due)t.Done=true;
   DeskNotify("提醒到点啦！",String.Join("、",due.Select(t=>t.Text)));
   if(deskPage==1)rebuild=true;
  }
  if(rebuild&&desk!=null&&deskPage!=2)DeskRender();
  DeskRefresh();DeskSave();
 }
 static TextBlock DeskText(string s,double px=14,string ink="#453554",bool bold=false){
  return new TextBlock{Text=s??"",FontSize=px,Foreground=Paint(ink),TextWrapping=TextWrapping.Wrap,
   FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
 }
 static Border DeskBox(UIElement body,string bg="#FFFFFF",double pad=16){
  return new Border{Child=body,CornerRadius=new CornerRadius(17),Padding=new Thickness(pad),Background=Paint(bg),Margin=new Thickness(0,0,0,11)};
 }
 static TextBox DeskInput(string value,int max){
  return new TextBox{Text=value??"",MaxLength=max,Padding=new Thickness(8,6,8,6),FontSize=14,
   BorderBrush=Paint("#DCD6EC"),Foreground=Paint("#3C2F50"),VerticalContentAlignment=VerticalAlignment.Center};
 }
 static DockPanel DeskRow(UIElement left,params UIElement[] right){
  var p=new DockPanel{Margin=new Thickness(0,3,0,3)};
  for(int i=right.Length-1;i>=0;i--){DockPanel.SetDock(right[i],Dock.Right);p.Children.Add(right[i]);}
  p.Children.Add(left);return p;
 }
 static StackPanel DeskCard(string title){
  var p=new StackPanel();var t=DeskText(title,16,"#362848",true);t.Margin=new Thickness(0,0,0,9);p.Children.Add(t);return p;
 }
 static ComboBox DeskSelect(int current,params int[] choices){
  var c=new ComboBox{MinWidth=88,Padding=new Thickness(7,6,7,6),Margin=new Thickness(5,0,0,0)};
  foreach(int n in choices.Concat(new[]{current}).Distinct().OrderBy(q=>q)){
   var item=new ComboBoxItem{Content=n==0?"关闭":n+" 分钟",Tag=n};c.Items.Add(item);if(n==current)c.SelectedItem=item;
  }
  return c;
 }
 static int DeskNumber(ComboBox c){return (int)((ComboBoxItem)c.SelectedItem).Tag;}
 void ToolsPanel(){
  if(!deskLoaded)InitTools();
  if(desk!=null){desk.WindowState=WindowState.Normal;desk.Activate();return;}
  Rect screen=SystemParameters.WorkArea;
  desk=new Window{Owner=this,Title="阿巴龙  ·  效率工作台",Width=Math.Min(screen.Width,560),Height=Math.Min(screen.Height-15,748),
   MinWidth=480,MinHeight=410,ShowInTaskbar=false,Topmost=true,WindowStartupLocation=WindowStartupLocation.CenterScreen,
   Background=Paint("#F5F3FA"),FontFamily=new FontFamily("Microsoft YaHei UI")};
  var shell=new DockPanel{Margin=new Thickness(18,16,18,12)};
  var top=new StackPanel();
  deskStats=DeskText("",13,"#6E568C");
  top.Children.Add(DeskRow(DeskText("效率工作台",22,"#342544",true),deskStats));
  var nav=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=4,Margin=new Thickness(-5,8,0,10)};
  string[] names={"专注钟","提醒","清单与便签","统计"};
  for(int i=0;i<names.Length;i++){
   int page=i;var b=Btn(names[i],delegate{deskPage=page;DeskRender();});deskNav.Add(b);nav.Children.Add(b);
  }
  top.Children.Add(nav);
  deskBanner=DeskText(ds.Latest==""?"计时期间可以关掉工作台，龙龙会提醒你。":ds.Latest,13,"#685480");deskBanner.MaxHeight=46;
  deskBanner.Margin=new Thickness(3,0,0,10);top.Children.Add(deskBanner);
  DockPanel.SetDock(top,Dock.Top);shell.Children.Add(top);
  deskStatus=DeskText(deskBad?"存档异常，本次只在内存中使用":"数据仅保存在本机",12,"#756687");
  var bottom=DeskRow(DeskText("退出阿巴龙后停止提醒，专注计时暂停。",12,"#756687"),deskStatus);
  DockPanel.SetDock(bottom,Dock.Bottom);shell.Children.Add(bottom);
  deskBody=new StackPanel{Margin=new Thickness(0,0,5,0)};
  shell.Children.Add(new ScrollViewer{Content=deskBody,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
  desk.Content=shell;
  desk.Closed+=delegate{DeskSave();desk=null;deskBody=null;deskNav.Clear();deskStatus=deskStats=deskBanner=deskClock=deskHint=null;};
  DeskRender();desk.Show();
 }
 void DeskRender(){
  deskBody.Children.Clear();deskClock=deskHint=null;
  for(int i=0;i<deskNav.Count;i++)deskNav[i].Background=Paint(i==deskPage?"#D4BDFF":"#E9E5F3");
  if(deskPage==0)DeskFocusPage();else if(deskPage==1)DeskReminderPage();else if(deskPage==2)DeskTaskPage();else DeskReportPage();
  DeskRefresh();
 }
 void DeskRefresh(){
  if(desk==null)return;
  var today=DeskStats();
  deskStats.Text="今天  "+today.Focus+" 分钟  ·  "+today.Rounds+" 轮";
  if(deskClock!=null){
   deskClock.Text=DeskRemaining();
   deskMode.Text=DeskPhase()+"   /   "+(deskRunning?"进行中":ds.Left>0?"已暂停":"准备好啦")+"     ·     "+(ds.Count%4)+" / 4";
   deskStart.Content=deskRunning?"暂停":ds.Left>0?"继续":"开始"+DeskPhase();
   deskProgress.Width=deskTrack.ActualWidth*(ds.Length==0?0:1.0-ds.Left/(double)ds.Length);
  }
  if(deskHint!=null){
   var pending=ds.Alarms.Where(t=>!t.Done).OrderBy(t=>t.Due).FirstOrDefault();
   deskHint.Text=pending==null?"暂无倒计时":("最近提醒还剩 "+TimeSpan.FromTicks(Math.Max(0,pending.Due-DeskNow.Ticks)).ToString(@"hh\:mm\:ss"));
  }
 }
 void DeskFocusPage(){
  var hero=new StackPanel();
  deskMode=DeskText("",14,"#E4D6FA",true);deskMode.TextAlignment=TextAlignment.Center;hero.Children.Add(deskMode);
  deskClock=DeskText("",53,"#FFFFFF",true);deskClock.FontFamily=new FontFamily("Consolas");deskClock.TextAlignment=TextAlignment.Center;
  deskClock.Margin=new Thickness(0,8,0,4);hero.Children.Add(deskClock);
  deskProgress=new Border{Background=Paint("#FFD494"),CornerRadius=new CornerRadius(4),HorizontalAlignment=HorizontalAlignment.Left};
  deskTrack=new Border{Background=Paint("#665381"),Height=7,CornerRadius=new CornerRadius(4),Child=deskProgress,Margin=new Thickness(12,0,12,16)};
  deskTrack.SizeChanged+=delegate{DeskRefresh();};hero.Children.Add(deskTrack);
  var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
  deskStart=Btn("开始专注",delegate{if(deskRunning){deskRunning=false;deskDirty=true;DeskRefresh();}else DeskBegin();},true);
  actions.Children.Add(deskStart);
  actions.Children.Add(Btn("重置",delegate{deskRunning=false;ds.Left=ds.Length=0;deskDirty=true;DeskRefresh();}));
  actions.Children.Add(Btn("切换阶段",delegate{DeskAdvance(false);}));
  hero.Children.Add(actions);deskBody.Children.Add(DeskBox(hero,"#40305F",20));
  var config=DeskCard("专注节奏");
  var f=DeskSelect(ds.Focus,1,5,10,15,20,25,30,40,45,50,60,90,120);
  var b=DeskSelect(ds.Break,1,2,3,5,10,15,20);var l=DeskSelect(ds.LongBreak,5,10,15,20,25,30,45,60);
  config.Children.Add(DeskRow(DeskText("每轮专注"),f));config.Children.Add(DeskRow(DeskText("短休息"),b));config.Children.Add(DeskRow(DeskText("每完成四轮，长休息"),l));
  f.SelectionChanged+=delegate{ds.Focus=DeskNumber(f);deskDirty=true;DeskRefresh();};
  b.SelectionChanged+=delegate{ds.Break=DeskNumber(b);deskDirty=true;DeskRefresh();};
  l.SelectionChanged+=delegate{ds.LongBreak=DeskNumber(l);deskDirty=true;DeskRefresh();};
  var loop=new CheckBox{Content="自动开始下一段",IsChecked=ds.Auto,Margin=new Thickness(0,9,0,8)};
  loop.Click+=delegate{ds.Auto=loop.IsChecked==true;deskDirty=true;};config.Children.Add(loop);
  config.Children.Add(DeskText("修改时长从下段生效。重置或切换会放弃当前进度。",12,"#736583"));
  deskBody.Children.Add(DeskBox(config));
 }
 void DeskReminderPage(){
  var config=DeskCard("喝水与活动");
  var drink=DeskSelect(ds.DrinkEvery,0,15,30,45,60,90,120);
  var move=DeskSelect(ds.MoveEvery,0,15,20,30,45,60,90,120);
  drink.SelectionChanged+=delegate{ds.DrinkEvery=DeskNumber(drink);deskDrink=DeskNow.AddMinutes(ds.DrinkEvery);deskDirty=true;};
  move.SelectionChanged+=delegate{ds.MoveEvery=DeskNumber(move);deskMove=DeskNow.AddMinutes(ds.MoveEvery);deskDirty=true;};
  config.Children.Add(DeskRow(DeskText("每隔多久提醒喝水"),drink,Btn("喝过了",delegate{
   DeskStats().Water++;deskDrink=DeskNow.AddMinutes(ds.DrinkEvery);deskBanner.Text="记好啦！今天喝水 "+DeskStats().Water+" 次。";deskDirty=true;
  })));
  config.Children.Add(DeskRow(DeskText("每隔多久起来活动"),move,Btn("活动过了",delegate{
   DeskStats().Stretch++;deskMove=DeskNow.AddMinutes(ds.MoveEvery);deskBanner.Text="记好啦！今天活动 "+DeskStats().Stretch+" 次。";deskDirty=true;
  })));
  config.Children.Add(DeskText("记录后重新计时，提醒默认关闭。",12,"#736583"));deskBody.Children.Add(DeskBox(config));
  var box=DeskCard("一次性倒计时");
  var name=DeskInput("",80);name.ToolTip="例如：取快递";
  var mins=DeskInput("10",4);mins.Width=58;mins.Margin=new Thickness(6,0,6,0);
  var secs=DeskInput("00",2);secs.Width=48;secs.Margin=new Thickness(6,0,6,0);
  box.Children.Add(DeskRow(name,mins,DeskText("分"),secs,DeskText("秒")));
  Action add=delegate{
   int m,s;
   if(!Int32.TryParse(mins.Text,out m)||!Int32.TryParse(secs.Text,out s)||m<0||m>1439||s<0||s>59||m+s==0){
    deskBanner.Text="请设置 1 秒到 23 小时 59 分 59 秒之间的时间。";return;
   }
   ds.Alarms.Insert(0,new DeskEntry{Text=String.IsNullOrWhiteSpace(name.Text)?"倒计时结束":name.Text.Trim(),Due=DeskNow.AddSeconds(60*m+s).Ticks});
   deskDirty=true;DeskRender();
  };
  name.KeyDown+=(sender,e)=>{if(e.Key==Key.Enter){e.Handled=true;add();}};
  deskHint=DeskText("",13,"#685480");box.Children.Add(DeskRow(deskHint,Btn("添加提醒",add,true)));deskBody.Children.Add(DeskBox(box));
  if(ds.Alarms.Count>0){
   var alarms=DeskCard("提醒列表");
   foreach(var t in ds.Alarms.OrderBy(v=>v.Done).ThenBy(v=>v.Due)){
    var row=new StackPanel();
    row.Children.Add(DeskText(t.Text,14,t.Done?"#82728D":"#382648",true));
    row.Children.Add(DeskText(new DateTime(t.Due,DateTimeKind.Utc).ToLocalTime().ToString("MM月dd日 HH:mm:ss")+(t.Done?"  ·  已到点":""),12,"#786788"));
    alarms.Children.Add(DeskRow(row,Btn("+5 分钟",delegate{t.Due=Math.Max(DeskNow.Ticks,t.Due)+TimeSpan.TicksPerMinute*5;t.Done=false;deskDirty=true;DeskRender();}),
     Btn(t.Done?"收起":"取消",delegate{ds.Alarms.Remove(t);deskDirty=true;DeskRender();})));
   }
   deskBody.Children.Add(DeskBox(alarms));
  }
 }
 void DeskTaskPage(){
  var tab=DeskCard("待办清单");
  var draftTask=DeskInput(ds.Draft,180);draftTask.ToolTip="输入任务后按 Enter 添加";
  draftTask.TextChanged+=delegate{ds.Draft=draftTask.Text;deskDirty=true;};
  var list=new StackPanel();
  Action refresh=delegate{
   list.Children.Clear();
   if(ds.Tasks.Count==0)list.Children.Add(DeskText("今天想先完成哪件事？",13,"#7A6A89"));
   foreach(var t in ds.Tasks.OrderBy(q=>q.Done).ThenByDescending(q=>q.Priority)){
    var title=DeskText(t.Text,14,t.Done?"#8A7C97":"#403253");
    if(t.Done)title.TextDecorations=TextDecorations.Strikethrough;
    var check=new CheckBox{Content=title,IsChecked=t.Done,VerticalContentAlignment=VerticalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
    check.Click+=delegate{
     t.Done=check.IsChecked==true;
     if(t.Done&&!t.Paid){t.Paid=true;DeskStats().Checked++;Reward("待办",1);}
     deskDirty=true;DeskRender();
    };
    list.Children.Add(DeskRow(check,Btn(t.Priority?"取消置顶":"置顶",delegate{t.Priority=!t.Priority;deskDirty=true;DeskRender();}),
     Btn("移除",delegate{ds.Tasks.Remove(t);deskDirty=true;DeskRender();})));
   }
  };
  Action add=delegate{
   string text=draftTask.Text.Trim();if(text=="")return;
   ds.Tasks.Insert(0,new DeskEntry{Text=text});draftTask.Clear();deskDirty=true;refresh();draftTask.Focus();
  };
  draftTask.KeyDown+=(sender,e)=>{if(e.Key==Key.Enter){e.Handled=true;add();}};
  tab.Children.Add(DeskRow(draftTask,Btn("添加",add,true)));list.Margin=new Thickness(0,8,0,0);tab.Children.Add(list);refresh();
  deskBody.Children.Add(DeskBox(tab));
  var page=DeskCard("随手记");
  var notes=DeskInput(ds.Notes,60000);notes.AcceptsReturn=true;notes.TextWrapping=TextWrapping.Wrap;notes.Height=168;
  notes.VerticalContentAlignment=VerticalAlignment.Top;notes.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
  notes.TextChanged+=delegate{ds.Notes=notes.Text;deskDirty=true;if(!deskBad)deskStatus.Text="正在记录…";};
  page.Children.Add(notes);page.Children.Add(DeskRow(DeskText("自动保存在项目目录，不发送给模型。",12,"#776788"),Btn("保存",DeskSave)));
  deskBody.Children.Add(DeskBox(page));
 }
 void DeskReportPage(){
  var s=DeskStats();
  var stats=DeskCard("今天做了些什么");
  stats.Children.Add(DeskText("专注 "+s.Focus+" 分钟    ·    完成 "+s.Checked+" 项待办",16,"#54367D",true));
  stats.Children.Add(DeskText("喝水 "+s.Water+" 次    ·    活动 "+s.Stretch+" 次",14,"#786889"));
  deskBody.Children.Add(DeskBox(stats));
  var chart=DeskCard("近七天专注时长");
  int[] values=new int[7];DateTime start=DateTime.Today.AddDays(-6);
  for(int i=0;i<7;i++){
   DeskDay day;if(ds.Log.TryGetValue(start.AddDays(i).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),out day))values[i]=day.Focus;
  }
  for(int i=0;i<7;i++){
   var row=new DockPanel{Margin=new Thickness(0,6,0,6)};
   var day=DeskText(i==6?"今天":start.AddDays(i).ToString("MM/dd"),13,"#695980",i==6);day.Width=58;
   row.Children.Add(day);
   var number=DeskText(values[i]+" 分",13,"#695980",true);number.Width=78;number.TextAlignment=TextAlignment.Right;DockPanel.SetDock(number,Dock.Right);row.Children.Add(number);
   var front=new Border{HorizontalAlignment=HorizontalAlignment.Left,Background=Paint(i==6?"#7C58B0":"#BCA4E5"),CornerRadius=new CornerRadius(6)};
   var bg=new Border{Height=12,CornerRadius=new CornerRadius(6),Background=Paint("#F0EAF7"),Child=front};
   double fraction=values[i]/(double)Math.Max(1,values.Max());
   bg.SizeChanged+=delegate{front.Width=bg.ActualWidth*fraction;};row.Children.Add(bg);chart.Children.Add(row);
  }
  chart.Children.Add(DeskText("七天累计 "+values.Sum()+" 分钟，完成 "+ds.Count+" 轮历史专注。",13,"#776788"));
  deskBody.Children.Add(DeskBox(chart));
 }
}

