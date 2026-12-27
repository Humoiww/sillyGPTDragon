using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Linq;
using System.Globalization;

partial class Dragon {
 public sealed class JourneyBook {
  public int Route {get;set;}
  public int Weather {get;set;}
  public int Total {get;set;}
  public int LastRoute {get;set;}
  public int LastWeather {get;set;}
  public int LastItem {get;set;}
  public int RareCount {get;set;}
  public long Returns {get;set;}
  public string Story {get;set;}
  public bool Claimed {get;set;}
  public List<int> Finds {get;set;}
  public List<string> Letters {get;set;}
  public JourneyBook(){
   Route=LastRoute=LastItem=-1;Claimed=true;Story="";
   Finds=new List<int>();Letters=new List<string>();
  }
 }
 sealed class JourneyPlace {
  public string Name,Glow,Deep,Blurb;
  public int Seconds,Pay,Lucky;
  public string[] Items,Tales;
  public JourneyPlace(string name,int seconds,int pay,int lucky,string deep,string glow,string blurb,string pack,string stories){
   Name=name;Seconds=seconds;Pay=pay;Lucky=lucky;Deep=deep;Glow=glow;Blurb=blurb;
   Items=pack.Split('|');Tales=stories.Split('|');
  }
 }
 static readonly JourneyPlace[] places={
  new JourneyPlace("键帽丘陵",15,1,0,"#52467A","#F7BEA9","试飞一圈，帮迷路的回车键找家。",
   "空格羽毛|退格橡皮|微光键帽|回车路牌|失落的 F13",
   "我在空格键底下睡了半秒，醒来嘴里居然有饼干屑。|回车键说自己总在换行，忘了回家的方向。我送它走过两排小山。|这里的每座山都能按下去。我踩到静音键，整片山谷忽然鸦雀无声。"),
  new JourneyPlace("雾灯港",120,5,1,"#214E71","#83D7C9","跟着灯塔，给鲸鱼送一封信。",
   "漂流瓶|磷光贝壳|鲸歌唱片|船长铜扣|潮汐怀表",
   "鲸鱼回了我一声长长的晚安。我把回音折好，塞回了信封里。|灯塔守夜人给我热了碗鱼汤。碗很小，我只好续了十七次。|邮差在找一艘没名字的船。我往船头写了个「阿」，它就自己开走了。"),
  new JourneyPlace("云莓山谷",480,12,2,"#794C84","#FECFA2","穿过落霞，给山猫采一篮云莓。",
   "云莓果酱|琥珀花瓣|猫爪印章|风铃种子|会唱歌的果核",
   "果子比云还轻。我一松手，篮子就带着我飞起来了。|山猫把尾巴卷成问号，问我怎么只剩半篮。这个问题我决定保持沉默。|我捡到一颗害羞的云莓，夸它漂亮，它就从浅粉变成了深红。"),
  new JourneyPlace("极夜观测站",1500,30,3,"#16274C","#5CABC2","守一班星夜，听望远镜讲故事。",
   "彗星糖|星图碎页|雪松徽章|极光灯芯|第一缕晨光",
   "我给最远的星球挥了挥手。科学家说它要过很久才看见，那就明天再挥一次。|雪把天线冻成了糖葫芦。我贴着它打了个喷嚏，收到了一声来自深空的「阿巴」。|望远镜里面有颗星星一直在眨眼。我跟它比了十分钟，输得心服口服。"),
  new JourneyPlace("月背花园",3600,60,4,"#3E2E67","#B984B5","在月亮背面种下一小片银色森林。",
   "月光叶|银砂花盆|桂花奶糖|兔子脚印|永夜玫瑰",
   "月兔借我一把小铲子。我挖了很久，最后挖到一颗睡着的月亮。|花园没有风，花却在轻轻摇头。原来它们听得见地球上隐约的海浪。|我把一朵月光藏进了鳞片，回来路上连影子都亮晶晶的。")
 };
 static readonly string[] skyNames={"晴空","海雾","落霞","流星雨","月虹"};
 static readonly string[] skySecrets={"太阳把整排按键晒成了金色。","浓雾里有艘船只载着一盏灯。","天边偷偷长出了一颗超大云莓。","四颗流星同时划过望远镜。","月亮周围架起了一座七色桥。"};
 readonly DispatcherTimer outingTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
 readonly string outingPath=Path.Combine(home,"OutingData.json");
 JourneyBook journey;
 Window outing;
 StackPanel routeBody;
 ScrollViewer routeScroll;
 TextBlock outingSummary,outingData,outingCounter;
 Border flightRail,flightFill;
 readonly List<Button> outingTabs=new List<Button>();
 bool outingLoaded,outingReadOnly;
 int outingTab,outingChoice,outingDate;
 static int JourneyDay(){return (int)(DateTime.Today.Ticks/TimeSpan.TicksPerDay);}
 static int JourneySky(){return (JourneyDay()*17+3)%5;}
 static string JourneyDuration(int seconds){
  if(seconds<60)return seconds+" 秒";
  if(seconds%3600==0)return seconds/3600+" 小时";
  return seconds/60+" 分钟";
 }
 static string JourneyTime(long ticks){
  long seconds=(long)Math.Ceiling(Math.Max(0,ticks)/(double)TimeSpan.TicksPerSecond);
  return (seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
 }
 void InitOuting(){
  if(outingLoaded)return;
  outingLoaded=true;outingDate=JourneyDay();journey=new JourneyBook();
  try{
   if(File.Exists(outingPath)){
    var book=new JavaScriptSerializer().Deserialize<JourneyBook>(File.ReadAllText(outingPath,Encoding.UTF8));
    if(book==null||book.Finds==null||book.Letters==null||book.Route < -1||book.Route>=places.Length||
     book.Weather<0||book.Weather>=skyNames.Length||book.Returns<0||book.Returns>DateTime.MaxValue.Ticks||
     book.Finds.Any(i=>i<0||i>=25))throw new InvalidDataException();
    journey=book;
   }
  }catch{outingReadOnly=true;}
  outingChoice=Math.Max(0,journey.Route);
  outingTimer.Tick+=OutingPulse;outingTimer.Start();
 }
 void EndOuting(){
  if(!outingLoaded)return;
  outingTimer.Stop();outingTimer.Tick-=OutingPulse;
  outingLoaded=false;
 }
 bool JourneySave(){
  if(outingReadOnly)return false;
  try{
   var temp=outingPath+".new";
   File.WriteAllText(temp,new JavaScriptSerializer().Serialize(journey),new UTF8Encoding(false));
   if(File.Exists(outingPath))File.Replace(temp,outingPath,outingPath+".bak",true);
   else File.Move(temp,outingPath);
   return true;
  }catch{
   if(outingData!=null)outingData.Text="暂时无法保存，请检查项目目录权限。";return false;
  }
 }
 string OutingSummary(){
  if(journey==null)return "阿巴龙旅行";
  if(journey.Route<0)return "旅行图鉴  "+journey.Finds.Count+" / 25";
  return places[journey.Route].Name+(journey.Claimed?"  "+JourneyTime(journey.Returns-DateTime.UtcNow.Ticks):"  可收信");
 }
 void OutingPulse(object sender,EventArgs e){
  if(journey==null)return;
  bool update=outingDate!=JourneyDay();outingDate=JourneyDay();
  if(journey.Route>=0&&journey.Claimed&&DateTime.UtcNow.Ticks>=journey.Returns&&!outingReadOnly){
   journey.Claimed=false;
   JourneySave();update=true;
   if(WindowState!=WindowState.Minimized)Say("旅途结束！来收信啦");
  }
  if(outing!=null){if(update)JourneyRender();else JourneyRefresh();}
 }
 void JourneySend(){
  if(journey.Route>=0||outingReadOnly)return;
  int route=outingChoice;
  journey.Weather=JourneySky();
  journey.Route=route;journey.Returns=DateTime.UtcNow.AddSeconds(places[route].Seconds).Ticks;
  journey.Claimed=true;
  if(!JourneySave()){journey.Route=-1;return;}
  Say("出发去"+places[route].Name+"！");
  JourneyRender();
 }
 void JourneyReceive(){
  int route=journey.Route;
  if(route<0||journey.Claimed||outingReadOnly||journey.Returns>DateTime.UtcNow.Ticks)return;
  JourneyPlace place=places[route];
  var random=new Random((int)(journey.Returns>>13));
  bool extra=journey.Weather==place.Lucky;
  int item=route*5+random.Next(4);
  var unknown=Enumerable.Range(route*5,5).Where(v=>!journey.Finds.Contains(v)).ToList();
  if(unknown.Count>0){
   if(extra&&unknown.Contains(route*5+4))item=route*5+4;
   else item=unknown[random.Next(unknown.Count)];
  } else item=route*5+random.Next(5);
  int pay=place.Pay+(extra?Math.Max(1,place.Pay/2):0);
  string story=place.Tales[random.Next(place.Tales.Length)]+(extra?" "+skySecrets[journey.Weather]:"");
  string result=(journey.Finds.Contains(item)?"又带回了":"新收藏")+"「"+place.Items[item%5]+"」";
  var old=new JavaScriptSerializer().Serialize(journey);
  if(!journey.Finds.Contains(item))journey.Finds.Add(item);
  journey.Story=story;
  string time=new DateTime(journey.Returns,DateTimeKind.Utc).ToLocalTime().ToString("MM/dd HH:mm");
  journey.Letters.Insert(0,time+"    "+place.Name+"  ·  "+skyNames[journey.Weather]+(extra?"  ·  天气彩蛋":"")+"\n"+story+"\n"+result+"    +"+pay+" 金币");
  if(journey.Letters.Count>80)journey.Letters.RemoveAt(journey.Letters.Count-1);
  journey.LastRoute=route;journey.LastWeather=journey.Weather;journey.LastItem=item;journey.Route=-1;journey.Claimed=true;
  journey.Total++;if(extra)journey.RareCount++;
  if(!JourneySave()){journey=new JavaScriptSerializer().Deserialize<JourneyBook>(old);return;}
  Reward("旅行",pay);Say("给你带了"+place.Items[item%5]+"！");
  outingTab=2;JourneyRender();
 }
 // Fixed-size original vector postcards, downscaled with the panel.
 static ImageSource JourneyScene(int spot,int weather){
  var place=places[spot];var group=new DrawingGroup();
  var sky=new LinearGradientBrush(((SolidColorBrush)Paint(place.Deep)).Color,((SolidColorBrush)Paint(place.Glow)).Color,90);
  var rng=new Random(1047+spot*197);
  using(var g=group.Open()){
   g.PushClip(new RectangleGeometry(new Rect(0,0,500,158),16,16));
   g.DrawRectangle(sky,null,new Rect(0,0,500,158));
   for(int i=0;i<49;i++){
    double r=rng.NextDouble()*1.3+.35;
    g.DrawEllipse(Paint("#BCFFFFFF"),null,new Point(rng.Next(500),rng.Next(110)),r,r);
   }
   double sx=388-spot*17;
   g.DrawEllipse(Paint("#32FFF2DB"),null,new Point(sx,58),49,49);
   g.DrawEllipse(Paint("#FFFFE2B8"),null,new Point(sx,58),34,34);
   if(weather==4)for(int i=0;i<4;i++)g.DrawEllipse(null,new Pen(Paint("#4ADFD0FF"),2),new Point(sx,58),57+i*7,57+i*7);
   if(weather==3)for(int i=0;i<4;i++)g.DrawLine(new Pen(Paint("#BDFFFFFF"),1.3),new Point(234+75*i,23+i*6),new Point(208+75*i,41+i*6));
   for(int layer=0;layer<3;layer++){
    var shape=new StreamGeometry();
    using(var path=shape.Open()){
     path.BeginFigure(new Point(0,160),true,true);
     for(int j=0;j<=10;j++){
      double north=92+layer*23+rng.Next(-19,16);
      if(spot==1&&layer>0)north=106+layer*9+rng.Next(0,3);
      path.LineTo(new Point(j*50,north),true,false);
     }
     path.LineTo(new Point(500,160),true,false);
    }
    g.DrawGeometry(Paint(new[]{"#71584683","#AB373263","#FF282445"}[layer]),null,shape);
   }
   if(spot==0){
    for(int i=0;i<8;i++){
     double top=129+rng.Next(-12,7);
     g.DrawRoundedRectangle(Paint("#FF49385F"),null,new Rect(187+i*42,top,39,40),5,5);
     g.DrawRoundedRectangle(Paint("#FF9986B7"),null,new Rect(187+i*42,top,38,12),5,5);
    }
   }else if(spot==1){
    g.DrawRectangle(Paint("#FFEEEAD6"),null,new Rect(407,78,14,55));
    g.DrawRectangle(Paint("#FFD66B66"),null,new Rect(407,95,14,10));
    g.DrawRectangle(Paint("#FFFFDB8E"),new Pen(Paint("#FF3C3553"),3),new Rect(403,66,22,14));
    for(int i=0;i<6;i++)g.DrawLine(new Pen(Paint("#66FFFFFF"),1.6),new Point(300+i*7,122+i*5),new Point(353+i*3,122+i*5));
   }else if(spot==2||spot==4){
    for(int i=0;i<41;i++){
     int px=rng.Next(178,500),py=rng.Next(116,163);
     g.DrawLine(new Pen(Paint("#BCBEE4CA"),1.1),new Point(px,py),new Point(px+3,py+19));
     g.DrawEllipse(Paint(spot==2?"#FFEEA8AD":"#FFECCFFF"),null,new Point(px,py),rng.Next(2,5),rng.Next(2,5));
    }
   }else{
    g.DrawEllipse(Paint("#FFA4AFCE"),null,new Point(389,121),28,28);
    g.DrawRectangle(Paint("#FF485579"),null,new Rect(355,119,68,32));
    g.DrawLine(new Pen(Paint("#FF31364C"),9),new Point(389,112),new Point(430,81));
   }
   if(weather==1)for(int i=0;i<4;i++)g.DrawEllipse(Paint("#2FFFFFFF"),null,new Point(234+i*57,85+i*11),216,8);
   g.DrawRectangle(new LinearGradientBrush(Color.FromArgb(180,26,24,50),Color.FromArgb(0,26,24,50),0),null,new Rect(0,0,344,158));
   g.Pop();
  }
  var image=new DrawingImage(group);image.Freeze();return image;
 }
 static TextBlock JTxt(string text,int size=14,string color="#3C2C51",bool heavy=false){
  return new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Foreground=Paint(color),FontSize=size,FontWeight=heavy?FontWeights.Bold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center};
 }
 static Border JCard(UIElement p,string bg="#FFFFFF",int pad=14){
  return new Border{Background=Paint(bg),Child=p,CornerRadius=new CornerRadius(15),Padding=new Thickness(pad),Margin=new Thickness(0,0,0,10)};
 }
 static DockPanel JRow(UIElement primary,UIElement right){
  var line=new DockPanel();DockPanel.SetDock(right,Dock.Right);line.Children.Add(right);line.Children.Add(primary);return line;
 }
 void OutingPanel(){
  if(!outingLoaded)InitOuting();
  if(outing!=null){outing.WindowState=WindowState.Normal;outing.Activate();return;}
  outing=new Window{Owner=this,Title="阿巴龙  ·  旅行手册",WindowStartupLocation=WindowStartupLocation.CenterScreen,Width=555,Height=Math.Min(SystemParameters.WorkArea.Height-16,750),MinWidth=444,MinHeight=405,Topmost=true,ShowInTaskbar=false,FontFamily=new FontFamily("Microsoft YaHei UI"),Background=Paint("#F6F4FC")};
  var shell=new DockPanel{Margin=new Thickness(18)};
  var head=new StackPanel();
  outingSummary=JTxt("",13,"#70548F");
  head.Children.Add(JRow(JTxt("旅行手册",22,"#382551",true),outingSummary));
  var nav=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Rows=1,Margin=new Thickness(-5,14,0,12)};
  string[] titles={"去旅行","收藏图鉴","龙的来信"};
  for(int i=0;i<3;i++){int j=i;Button b=Btn(titles[i],delegate{outingTab=j;JourneyRender();});outingTabs.Add(b);nav.Children.Add(b);}
  head.Children.Add(nav);DockPanel.SetDock(head,Dock.Top);shell.Children.Add(head);
  outingData=JTxt(outingReadOnly?"存档异常，保留了原文件，暂时不能派遣。":"虚拟天气每天更新。关掉桌宠也会计算旅程时间，重新打开后可收信。",12,"#78688F");
  outingData.Margin=new Thickness(0,9,0,0);DockPanel.SetDock(outingData,Dock.Bottom);shell.Children.Add(outingData);
  routeBody=new StackPanel{Margin=new Thickness(0,0,4,0)};routeScroll=new ScrollViewer{Content=routeBody,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
  shell.Children.Add(routeScroll);outing.Content=shell;
  outing.Closed+=delegate{outing=null;outingCounter=outingData=outingSummary=null;outingTabs.Clear();routeBody=null;routeScroll=null;flightRail=flightFill=null;};
  OutingPulse(null,EventArgs.Empty);JourneyRender();outing.Show();
 }
 void JourneyRefresh(){
  if(outing==null)return;
  outingSummary.Text=OutingSummary();
  if(outingCounter==null||journey.Route<0)return;
  long delta=Math.Max(0,journey.Returns-DateTime.UtcNow.Ticks);
  outingCounter.Text=journey.Claimed?"还有 "+JourneyTime(delta)+" 到站":"有一封新来信";
  var progress=Math.Max(0,1.0-delta/(double)(TimeSpan.TicksPerSecond*places[journey.Route].Seconds));
  flightFill.Width=flightRail.ActualWidth*progress;
 }
 void JourneyRender(){
  outingCounter=null;
  routeBody.Children.Clear();routeScroll.ScrollToTop();
  for(int i=0;i<outingTabs.Count;i++)outingTabs[i].Background=Paint(i==outingTab?"#D7C1FF":"#EBE5F7");
  if(outingTab==0)JourneyRoutes();else if(outingTab==1)JourneyAlbum();else JourneyMail();
  JourneyRefresh();
 }
 UIElement JourneyPostal(int id,int sky){
  var stageMap=new Grid{Margin=new Thickness(0,0,0,10)};
  stageMap.Children.Add(new Image{Source=JourneyScene(id,sky),Stretch=Stretch.Uniform});
  var stack=new StackPanel{Margin=new Thickness(20,10,10,10),VerticalAlignment=VerticalAlignment.Center};
  stack.Children.Add(JTxt("虚拟天气   /   "+skyNames[sky],13,"#FDE2C3",true));
  stack.Children.Add(JTxt(places[id].Name,24,"#FFFFFF",true));
  var copy=JTxt(places[id].Blurb,13,"#FFFFFF");copy.MaxWidth=243;copy.HorizontalAlignment=HorizontalAlignment.Left;stack.Children.Add(copy);
  stageMap.Children.Add(stack);return stageMap;
 }
 void JourneyRoutes(){
  bool active=journey.Route>=0;
  int selected=active?journey.Route:outingChoice;
  int sky=active?journey.Weather:JourneySky();
  routeBody.Children.Add(JourneyPostal(selected,sky));
  var story=new StackPanel();
  if(active){
   outingCounter=JTxt("",16,"#52416D",true);
   var claim=Btn(journey.Claimed?"旅途中":"收取来信",JourneyReceive,true);claim.IsEnabled=!journey.Claimed&&!outingReadOnly;
   story.Children.Add(JRow(outingCounter,claim));
   flightFill=new Border{HorizontalAlignment=HorizontalAlignment.Left,Background=Paint("#8765C1"),CornerRadius=new CornerRadius(4)};
   flightRail=new Border{Child=flightFill,Height=8,Background=Paint("#EFE8FA"),CornerRadius=new CornerRadius(4),Margin=new Thickness(0,10,0,0)};
   flightRail.SizeChanged+=delegate{JourneyRefresh();};story.Children.Add(flightRail);
  }else{
   var place=places[selected];
   int extra=sky==place.Lucky?Math.Max(1,place.Pay/2):0;
   var launch=Btn("派遣阿巴龙",JourneySend,true);launch.IsEnabled=!outingReadOnly;
   story.Children.Add(JRow(JTxt(JourneyDuration(place.Seconds)+"   /   "+(place.Pay+extra)+" 金币"+(extra>0?"  ·  含天气奖励":""),15,"#624188",true),launch));
  }
  routeBody.Children.Add(JCard(story));
  routeBody.Children.Add(JTxt("目的地      今日虚拟天气  ·  "+skyNames[JourneySky()],14,"#694F8A",true));
  for(int i=0;i<places.Length;i++){
   int id=i;var place=places[i];
   int found=journey.Finds.Count(n=>n/5==id);
   var row=new StackPanel();
   row.Children.Add(JTxt(place.Name+(place.Lucky==JourneySky()?"   ·   天气彩蛋":""),15,"#402F59",true));
   row.Children.Add(JTxt(JourneyDuration(place.Seconds)+"   /   "+place.Pay+" 金币   /   收藏 "+found+" / 5",12,"#78688E"));
   var choose=Btn(active?(id==selected?"本次目的地":"下次可选"):id==selected?"已选":"选这里",delegate{outingChoice=id;JourneyRender();});
   choose.IsEnabled=!active&&id!=selected;
   var card=JCard(JRow(row,choose),id==selected?"#E9DEFB":"#FFFFFF",10);card.Margin=new Thickness(0,7,0,0);routeBody.Children.Add(card);
  }
 }
 void JourneyAlbum(){
  routeBody.Children.Add(JCard(JTxt("已收集 "+journey.Finds.Count+" / 25      旅行 "+journey.Total+" 次      天气彩蛋 "+journey.RareCount+" 次",15,"#624188",true),"#EFE6FB"));
  for(int i=0;i<places.Length;i++){
   var place=places[i];
   var col=new StackPanel();
   col.Children.Add(JRow(JTxt(place.Name,16,"#482F66",true),JTxt(skyNames[place.Lucky]+"  ·  特别天气",12,"#8268A0")));
   var wrap=new WrapPanel{Margin=new Thickness(-4,5,0,0)};
   for(int j=0;j<5;j++){
    bool got=journey.Finds.Contains(i*5+j);
    var chip=JCard(JTxt(got?place.Items[j]:(j==4?"特别收藏":"未发现"),12,got?"#45315B":"#826F91"),got?(j==4?"#FFE9BE":"#DFD3FF"):"#F1EEF5",7);
    chip.Margin=new Thickness(4,3,0,0);wrap.Children.Add(chip);
   }
   col.Children.Add(wrap);routeBody.Children.Add(JCard(col));
  }
  routeBody.Children.Add(JTxt("每站优先带回没见过的物件。遇到特别天气会优先解锁金色收藏，金币也会增加。",13,"#786490"));
 }
 void JourneyMail(){
  if(journey.Letters.Count==0){routeBody.Children.Add(JourneyPostal(0,JourneySky()));routeBody.Children.Add(JCard(JTxt("信箱还是空的。试试键帽丘陵吧，十五秒就能收到第一封信。")));return;}
  if(journey.LastRoute>=0&&journey.LastRoute<places.Length)routeBody.Children.Add(JourneyPostal(journey.LastRoute,journey.LastWeather));
  foreach(var item in journey.Letters){
   string[] parts=(item??"").Split('\n');if(parts.Length!=3)continue;
   var col=new StackPanel();col.Children.Add(JTxt(parts[0],13,"#735497",true));
   var tale=JTxt(parts[1],15);tale.Margin=new Thickness(0,8,0,10);tale.LineHeight=24;col.Children.Add(tale);
   col.Children.Add(JTxt(parts[2],13,"#926025",true));routeBody.Children.Add(JCard(col));
  }
  routeBody.Children.Add(JTxt("这里保留最近 80 封来信。",12,"#766383"));
 }
}

