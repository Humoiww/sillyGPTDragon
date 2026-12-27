using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Windows.Shapes;
using System.Web.Script.Serialization;

partial class Dragon {
 public class NestState {
  public long Updated, Stamp;
  public int Food=64,Mood=72,Energy=72,Clean=68,Gold=32,Love,Days,Eaten,Touches,Games,Baths,Naps;
  public int Snacks=2,Owned=1,Worn=0,Day,Quests,Claims,Medals;
 }
 NestState nest;
 string careNote="摸摸头，或者先来一份月亮布丁？";
 bool careWritable=true;
 Window careView;
 StackPanel careBody;
 TextBlock careMoney,careLevel,careHint;
 DispatcherTimer careBeat;
 int careTab;
 DateTime lastTouch=DateTime.MinValue;
 readonly string[] amulets={"素颜","星糖光环","月桂王冠","海盐泡泡","极光星轨"};
 readonly int[] prices={0,28,65,90,140};
 readonly string[] careColors={"#FFFFFF","#FFCD5B","#FC8BB8","#72DEFF","#BDC1FF"};
 readonly string[] careQuests={"开一份每日补给","喂一餐或一份甜点","摸摸阿巴的头","洗一次泡泡浴","陪白龙玩一次","安排午睡"};
 readonly string[] careTitles={"初次见面","熟悉气味","窗台玩伴","分你半块布丁","尾巴给你抱","守护显卡的龙"};
 readonly string[] careMedals={"小小美食家","摸头专业户","云朵洗衣店","元气小飞龙","午睡大师","整装待发","常来坐坐","心有灵犀"};
 readonly string[] careGoals={"喂食 5 次","摸头 15 次","洗浴 3 次","玩耍 5 次","午睡 3 次","买下 2 款配饰","领取 3 天补给","好感达到 100"};
 int CareLevel(){return Math.Min(5,nest.Love/40);}
 string CareSummary(){
  if(nest==null)return "阿巴龙";
  CareClock();
  return "Lv."+(1+CareLevel())+" "+careTitles[CareLevel()]+" · 好感 "+nest.Love+" · "+nest.Gold+" 金币";
 }
 string CarePath(int slot){return System.IO.Path.Combine(home,"aba-care-"+slot+".json");}
 void InitCare(){
  if(nest!=null)return;
  var json=new JavaScriptSerializer();int invalid=0;
  for(int i=0;i<2;i++){
   if(!File.Exists(CarePath(i)))continue;
   try{
    var data=json.Deserialize<NestState>(File.ReadAllText(CarePath(i)));
    if(data==null||data.Stamp<=0||data.Worn<0||data.Worn>=amulets.Length)throw new FormatException();
    if(nest==null||nest.Stamp<data.Stamp)nest=data;
   }catch{invalid++;}
  }
  if(nest==null){nest=new NestState();if(invalid>0)careWritable=false;}
  CareClock();UpdateAccessory();
 }
 // Only elapsed time affects needs. Never lose coins, levels or achievements while away.
 void CareClock(){
  long now=DateTime.UtcNow.Ticks;
  int day=int.Parse(DateTime.Now.ToString("yyyyMMdd",System.Globalization.CultureInfo.InvariantCulture));
  if(day>nest.Day){nest.Day=day;nest.Quests=nest.Claims=0;}
  if(nest.Updated<1||nest.Updated>now)nest.Updated=now;
  long block=TimeSpan.TicksPerMinute*20;
  int n=(int)((now-nest.Updated)/block);
  if(n>0){
   nest.Updated+=block*n;n=Math.Min(n,16);
   nest.Food=Math.Max(12,nest.Food-3*n);nest.Energy=Math.Max(12,nest.Energy-2*n);
   nest.Clean=Math.Max(12,nest.Clean-2*n);nest.Mood=Math.Max(12,nest.Mood-n);
  }
 }
 void SaveCare(){
  if(nest==null||!careWritable)return;
  try{
   CareClock();nest.Stamp++;
   File.WriteAllText(CarePath((int)(nest.Stamp%2)),new JavaScriptSerializer().Serialize(nest));
  }catch{careWritable=false;}
 }
 void CareGain(int gold,int love,string note){
  int lv=CareLevel();
  nest.Gold+=gold;nest.Love+=love;
  careNote=note+(gold>0?"  +"+gold+" 金币":"")+(love>0?"  +"+love+" 好感":"");
  if(CareLevel()>lv)careNote+="   升级！"+careTitles[CareLevel()];
  SaveCare();CareRender();
 }
 void Reward(string source,int amount){
  if(nest==null||amount<1)return;
  CareClock();CareGain(Math.Min(100000,amount),Math.Min(10,1+amount/10),source);
 }
 void PetTouch(){
  if(nest==null)return;
  if((DateTime.UtcNow-lastTouch).TotalSeconds<2){careNote="慢一点，呆毛都要摸秃啦。";CareRender();return;}
  lastTouch=DateTime.UtcNow;PersonaEvent("touch");ChangePlan("刚刚被摸了头");CareClock();
  nest.Quests|=4;nest.Touches++;nest.Mood=Math.Min(100,nest.Mood+6);
  CareGain(1,2,"再摸一下嘛。");
 }
 void CareAction(int a){
  CareClock();
  int reward=0,heart=4,quest=a;
  string note;
  switch(a){
   case 0:
    if((nest.Quests&1)!=0)return;
    nest.Days++;nest.Snacks++;reward=18;heart=1;note="今天的月亮布丁，收好啦！";break;
   case 1:
    nest.Food=Math.Min(100,nest.Food+29);nest.Eaten++;PersonaEvent("feed");ChangePlan("刚吃完东西");note="饭团里藏了小鱼干！";break;
   case 2:PetTouch();if(!pause)Pop();return;
   case 3:
    nest.Clean=100;nest.Mood=Math.Min(100,nest.Mood+5);nest.Baths++;note="鳞片亮到能当镜子啦。";break;
   case 4:
    if(nest.Energy<15||nest.Food<12){careNote="先吃点东西，补个觉再飞。";CareRender();return;}
    nest.Energy-=15;nest.Food-=12;nest.Clean=Math.Max(0,nest.Clean-7);nest.Mood=Math.Min(100,nest.Mood+22);
    nest.Games++;reward=6;note="翻个跟头，捡到金币！";break;
   case 5:
    nest.Energy=100;nest.Naps++;note="先眯半分钟……";break;
   default:
    if(nest.Snacks<=0){careTab=1;careNote="甜点吃光啦，商店有卖。";CareRender();return;}
    nest.Snacks--;nest.Eaten++;PersonaEvent("feed");ChangePlan("刚吃完东西");quest=1;heart=9;note="月亮布丁归本龙了！";
    nest.Mood=Math.Min(100,nest.Mood+18);nest.Food=Math.Min(100,nest.Food+14);break;
  }
  if((nest.Quests&(1<<quest))!=0&&a!=6&&a!=4)heart=0;
  nest.Quests|=1<<quest;
  if(!pause){if(a==5)Mode(3,900);else if(a==4)Mode(8,74);else Mode(4,80);Say(note);}
  CareGain(reward,heart,note);
 }
 // A single custom shape surrounds the sprite; fully transparent to mouse input.
 System.Windows.Shapes.Path charm;
 int worn=-1;
 void UpdateAccessory(){
  if(nest==null)return;
  if(nest.Worn!=worn){
   worn=nest.Worn;
   if(charm!=null){stage.Children.Remove(charm);charm=null;}
   if(worn==0)return;
   var group=new GeometryGroup{FillRule=FillRule.Nonzero};
   if(worn==2){
    group.Children.Add(Geometry.Parse("M 37,13 L 34,3 44,8 50,0 56,8 66,3 63,13 Z M 37,15 H63 V17 H37 Z"));
   }else{
    for(int i=0;i<8;i++){
     double angle=i*Math.PI/4,xx=50+Math.Cos(angle)*38,yy=50+Math.Sin(angle)*39;
     if(worn==3){group.Children.Add(new EllipseGeometry(new Point(xx,yy),2+i%3,2+i%3));continue;}
     var geo=Geometry.Parse("M0,-4 L1,-1 3,0 1,1 0,4 -1,1 -3,0 -1,-1 Z").Clone();
     geo.Transform=new TranslateTransform(xx,yy);group.Children.Add(geo);
    }
    if(worn==4)group.Children.Add(new EllipseGeometry(new Point(50,50),38,39));
   }
   group.Freeze();
   var brush=Paint(careColors[worn]);
   charm=new System.Windows.Shapes.Path{Data=group,IsHitTestVisible=false,Stroke=worn==4||worn==3?brush:Brushes.White,StrokeThickness=worn==4 ? .55 : .86,Fill=worn>=3?Brushes.Transparent:brush,Opacity=.92};
   Canvas.SetLeft(charm,44);Canvas.SetTop(charm,52);stage.Children.Add(charm);
  }
  if(charm==null)return;
  double k=size/100.0;
  var trans=new TransformGroup();
  if(worn!=2)trans.Children.Add(new RotateTransform((tick%720)*.5,50,50));
  trans.Children.Add(new ScaleTransform(k,k));charm.RenderTransform=trans;
 }

 TextBlock NestText(string t,double s,string c,bool bold=false){
  return new TextBlock{Text=t,FontSize=s,Foreground=Paint(c),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap};
 }
 Border NestBox(UIElement child,string color,double pad){
  return new Border{Child=child,Background=Paint(color),CornerRadius=new CornerRadius(14),Padding=new Thickness(pad),Margin=new Thickness(3,3,3,4)};
 }
 void NestRow(string title,string caption,string action,Action run,bool enabled){
  var row=new DockPanel();
  var b=Btn(action,run,enabled);b.MinWidth=85;b.IsEnabled=enabled;b.VerticalAlignment=VerticalAlignment.Center;
  DockPanel.SetDock(b,Dock.Right);row.Children.Add(b);
  var h=new StackPanel();
  h.Children.Add(NestText(title,14,"#3B3156",true));h.Children.Add(NestText(caption,12,"#70667D"));
  row.Children.Add(h);careBody.Children.Add(NestBox(row,"#FFFFFF",10));
 }
 void ShopBuy(int i){
  CareClock();
  if(i==0){
   if(nest.Gold<9)return;
   nest.Gold-=9;nest.Snacks++;careNote="买到一份月亮布丁，去照料页喂给阿巴。";
  }else{
   if((nest.Owned&(1<<i))==0){
    if(nest.Gold<prices[i])return;
    nest.Gold-=prices[i];nest.Owned|=1<<i;
   }
   nest.Worn=nest.Worn==i?0:i;
   UpdateAccessory();careNote="当前装扮 · "+amulets[nest.Worn];
  }
  SaveCare();CareRender();
 }
 bool[] NestDone(){
  return new[]{nest.Eaten>=5,nest.Touches>=15,nest.Baths>=3,nest.Games>=5,nest.Naps>=3,
   ((nest.Owned&30)&((nest.Owned&30)-1))!=0,nest.Days>=3,nest.Love>=100};
 }
 void ClaimNest(int index,bool daily){
  CareClock();int bit=1<<index;
  if(daily){
   if((nest.Claims&bit)!=0||(nest.Quests&bit)==0)return;
   nest.Claims|=bit;
  }else{
   if((nest.Medals&bit)!=0||!NestDone()[index])return;
   nest.Medals|=bit;
  }
  CareGain(daily?5:15,daily?1:5,"奖励已收下！");
 }
 void CareRender(){
  if(careView==null)return;
  CareClock();careBody.Children.Clear();
  careLevel.Text="Lv."+(1+CareLevel())+"   "+careTitles[CareLevel()];
  careMoney.Text=nest.Gold+" 金币    ·    好感 "+nest.Love+(CareLevel()<5?" / "+(40*(1+CareLevel())):"");
  careHint.Text=careWritable?careNote:"存档暂不可用，本次进度仅保留到退出。";
  string[] tabs={"照料","商店","每日任务","成就"};
  var nav=new UniformGrid{Rows=1,Margin=new Thickness(0,4,4,9)};
  for(int j=0;j<4;j++){int n=j;var button=Btn(tabs[j],delegate{careTab=n;CareRender();},j==careTab);button.Padding=new Thickness(3,8,3,8);nav.Children.Add(button);}
  careBody.Children.Add(nav);
  if(careTab==0){
   var meters=new UniformGrid{Rows=2,Columns=2};
   var values=new[]{nest.Food,nest.Mood,nest.Energy,nest.Clean};
   string[] labels={"饱腹","心情","精力","清洁"},clrs={"#F0A741","#E279AA","#8971DA","#45B5AD"};
   for(int j=0;j<4;j++){
    var item=new StackPanel();
    item.Children.Add(NestText(labels[j]+"     "+values[j]+" / 100",13,"#493C66",true));
    var bar=new Grid{Height=7,Margin=new Thickness(0,7,0,0)};
    bar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(values[j],GridUnitType.Star)});
    bar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(100-values[j],GridUnitType.Star)});
    var rail=new Border{CornerRadius=new CornerRadius(4),Background=Paint("#F1ECF7")};
    Grid.SetColumnSpan(rail,2);bar.Children.Add(rail);bar.Children.Add(new Border{CornerRadius=new CornerRadius(4),Background=Paint(clrs[j])});
    item.Children.Add(bar);meters.Children.Add(NestBox(item,"#FFFFFF",13));
   }
   careBody.Children.Add(meters);
   NestRow("饭团","饱腹 +29，免费","喂食",delegate{CareAction(1);},true);
   NestRow("月亮布丁   × "+nest.Snacks,"好感 +9，心情 +18，饱腹 +14",nest.Snacks>0?"投喂":"去购买",delegate{CareAction(6);},true);
   var actions=new UniformGrid{Rows=1,Margin=new Thickness(0,8,3,8)};
   string[] buttons={"摸头","泡泡浴","玩翻滚","午睡"};
   for(int j=0;j<4;j++){int n=j+2;actions.Children.Add(Btn(buttons[j],delegate{CareAction(n);}));}
   careBody.Children.Add(actions);
   careBody.Children.Add(NestBox(NestText("玩翻滚消耗 15 精力和 12 饱腹，赚 6 金币。午睡补满精力。离线期间不会掉好感。",12,"#69587D"),"#EDE7FB",12));
   NestRow("每日补给","18 金币和 1 份月亮布丁",(nest.Quests&1)==0?"领取":"已领取",delegate{CareAction(0);},(nest.Quests&1)==0);
  }else if(careTab==1){
   NestRow("月亮布丁","库存 "+nest.Snacks+" 份","9 金币",delegate{ShopBuy(0);},nest.Gold>=9);
   for(int j=1;j<amulets.Length;j++){
    int n=j;bool owned=(nest.Owned&(1<<j))!=0;
    NestRow(amulets[j],owned?(nest.Worn==j?"正在佩戴":"已收藏"):"买下后自动佩戴",owned?(nest.Worn==j?"取下":"戴上"):prices[j]+" 金币",delegate{ShopBuy(n);},owned||nest.Gold>=prices[j]);
   }
  }else{
   bool daily=careTab==2;var done=NestDone();
   for(int j=0;j<(daily?careQuests.Length:careGoals.Length);j++){
    int n=j;bool ready=daily?(nest.Quests&(1<<n))!=0:done[n];
    bool claimed=((daily?nest.Claims:nest.Medals)&(1<<n))!=0;
    NestRow(daily?careQuests[n]:careMedals[n],daily?"每日零点刷新":careGoals[n],claimed?"已领取":ready?(daily?"领 5 金币":"领 15 金币"):"未完成",delegate{ClaimNest(n,daily);},ready&&!claimed);
   }
  }
 }
 void CarePanel(){
  InitCare();
  if(careView!=null){careView.WindowState=WindowState.Normal;careView.Activate();CareRender();return;}
  var work=SystemParameters.WorkArea;
  careView=new Window{Title="阿巴龙 · 龙窝",Owner=this,Width=Math.Min(work.Width,465),Height=Math.Min(work.Height,730),MinWidth=380,MinHeight=390,
    ShowInTaskbar=false,FontFamily=new FontFamily("Microsoft YaHei UI"),Background=Paint("#F7F5FC"),WindowStartupLocation=WindowStartupLocation.CenterScreen};
  var root=new DockPanel{Margin=new Thickness(14)};
  var head=new DockPanel();head.Children.Add(new Image{Source=Sprite(96),Width=88,Height=88,Margin=new Thickness(0,0,10,0)});
  var title=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
  title.Children.Add(NestText("阿巴的龙窝",13,"#D7C8FD"));
  careLevel=NestText("",21,"#FFFFFF",true);careMoney=NestText("",14,"#FFE3A5");
  title.Children.Add(careLevel);title.Children.Add(careMoney);head.Children.Add(title);
  var cap=NestBox(head,"#3A2C58",10);DockPanel.SetDock(cap,Dock.Top);root.Children.Add(cap);
  careHint=NestText("",13,"#614691");careHint.Margin=new Thickness(8,8,8,9);DockPanel.SetDock(careHint,Dock.Top);root.Children.Add(careHint);
  careBody=new StackPanel();root.Children.Add(new ScrollViewer{Content=careBody,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
  careView.Content=root;CareRender();
  careBeat=new DispatcherTimer{Interval=TimeSpan.FromSeconds(30)};careBeat.Tick+=delegate{if(careView!=null&&!careView.IsMouseOver)CareRender();};
  careView.Closed+=delegate{careBeat.Stop();careBeat=null;careView=null;careBody=null;careLevel=careMoney=careHint=null;};
  careBeat.Start();careView.Show();
 }
}

