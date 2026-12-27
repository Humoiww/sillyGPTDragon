using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Linq;
using System.Collections.Generic;
partial class Dragon {
 const string hints="本地指令，不发送给 Codex\n/状态    /额度    /天气    /爬窗    /拖走    /复原\n/提醒 10 看锅    /待办 交周报\n/专注 25    /喂饭    /打工    /旅行\n/捣乱    /拍照    /星雨    /安静\n/弹跳    /装死    /回窝    /窝睡    /放哨    /踩窝    /出窝    /折返\n/藏品    /纸条    /夜游    /日报    /拔河\n/跑酷    /绕晕    /飞扑    /喷星\n/表演 躲猫猫 倒挂 画心    /追鼠标    /谢幕\n/抽签 火锅 烤肉 拉面";
 string LocalCommand(string text){
  string[] args=text.Trim().Split(new[]{' ','　','\n','\t'},StringSplitOptions.RemoveEmptyEntries);
  if(args.Length==0)return hints;
  string rest=text.Substring(args[0].Length).Trim();
  int n;
  switch(args[0]){
   case "/表演":return Playlist19(args.Skip(1).ToArray());
   case "/藏品":return DenStats21();
   case "/日报":return Summary21();
   case "/拔河":Manual("haul");return Acting?"趁我拖窗时抓住标题栏拖回来！":PlayReason;
   case "/窝睡":case "/放哨":case "/踩窝":case "/出窝":case "/折返":
   case "/弹跳":case "/装死":case "/回窝":case "/纸条":case "/夜游":
   case "/跑酷":case "/绕晕":case "/飞扑":case "/喷星":
   case "/躲猫猫":case "/倒挂":case "/追鼠标":case "/画心":return Playlist19(new[]{args[0].Substring(1)});
   case "/谢幕":
    if(!Acting||!ac.antic)return "现在没有小把戏在演。";
    InterruptPlay();Mode(5,140);return "收工，翅膀也歇会儿。";
   case "/状态":return CareSummary()+"\n"+ToolsSummary()+"\n"+OutingSummary()+"\n"+WeatherSummary()+"\nCPU "+cpu+"%    RAM "+ram+"%";
   case "/额度":ReadQuota(false,true);return "正在刷新对话框顶部的额度。";
   case "/天气":WeatherPanel();return "请在气象台选择城市查天气。";
   case "/捣乱":Hub(1);return "挑一扇没最大化的窗口。";
   case "/复原":ReturnAll(true);return "已尝试复原，仍有 "+RestoreCount+" 扇待处理。";
   case "/爬窗":case "/拖走":Manual(args[0]=="/爬窗"?"climb":"haul");return Acting?ActLabel:"没有合适的窗口，或尚未允许搬动。";
   case "/喂饭":CareAction(1);return "谢谢投喂！饱腹 "+nest.Food+" / 100";

   case "/拍照":StudioPanel();return "把我拍好看点嘛！";
   case "/旅行":OutingPanel();return OutingSummary();
   case "/星雨":Rain();return "抬头看，有流星。";
   case "/打工":ClockIn();return "还有 "+brew+" 秒下班。";
   case "/安静":Quiet();return "好，待在角落陪你。";
   case "/抽签":return args.Length<3?"用空格隔开两个以上选项。":"本龙抽中了「"+args[rnd.Next(1,args.Length)]+"」";
   case "/专注":
    if(deskRunning||ds.Left>0)return "已有计时，请先到工作台暂停或重置。";
    if(rest=="")n=ds.Focus;else if(!int.TryParse(rest,out n)||n<1||n>120)return "专注时间请填 1 至 120 分钟。";
    ds.Cycle=0;ds.Left=ds.Length=n*60;DeskBegin();DeskSave();return "已开始 "+n+" 分钟专注。";
   case "/待办":
    if(rest==""){var pending=ds.Tasks.Where(t=>!t.Done).Take(15).Select(t=>"• "+t.Text);return pending.Any()?String.Join("\n",pending):"暂无待办。";}
    if(rest.Length>120)return "待办请缩短到 120 字以内。";
    ds.Tasks.Insert(0,new DeskEntry{Text=rest});break;
   case "/提醒":
    if(args.Length<2||!int.TryParse(args[1],out n)||n<1||n>1439)return "示例 /提醒 10 喝水　（1 到 1439 分钟）";
    string msg=args.Length<3?"时间到了！":string.Join(" ",args.Skip(2));
    if(msg.Length>90)return "提醒内容请控制在 90 字内。";
    ds.Alarms.Insert(0,new DeskEntry{Text=msg,Due=DeskNow.AddMinutes(n).Ticks});break;
   default:return hints;
  }
  deskDirty=true;DeskSave();if(desk!=null)DeskRender();
  return (args[0]=="/提醒"?"已设提醒，应用退出后不会响。":"已记到待办里。")+(deskBad?" 本次存档不可用。":"");
 }
 Window meteor;
 DispatcherTimer shower=new DispatcherTimer();
 [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int ReadOwnStyle(IntPtr h,int index);
 [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int SetOwnStyle(IntPtr h,int index,int value);
 void EndRain(){shower.Stop();if(meteor!=null)meteor.Close();meteor=null;}
 void Rain(){
  EndRain();if(!prefs.Confetti){Say("先在个性页开启星星特效吧");return;}
  var canvas=new Canvas{IsHitTestVisible=false};
  var w=new Window{Owner=this,ShowActivated=false,Topmost=true,ShowInTaskbar=false,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=null,ResizeMode=ResizeMode.NoResize,Left=area.Left,Top=area.Top,Width=area.Width,Height=area.Height,Content=canvas,Title="阿巴龙 · 流星雨",IsHitTestVisible=false,Focusable=false};
  meteor=w;
  w.SourceInitialized+=delegate{IntPtr h=new WindowInteropHelper(w).Handle;SetOwnStyle(h,-20,ReadOwnStyle(h,-20)|0x20|0x08000000);};
  var watch=StopwatchStart();int count=48;
  var pos=new Point[count];var speeds=new double[count];var shapes=new TextBlock[count];
  for(int j=0;j<count;j++){
   pos[j]=new Point(rnd.NextDouble()*area.Width*1.22,-rnd.NextDouble()*area.Height*1.6);speeds[j]=area.Height*(.4+rnd.NextDouble()*.67);
   var a=new TextBlock{Text=j%3==0?"✦":"✧",FontSize=rnd.Next(17,47),Foreground=Paint(new[]{"#FFCB56","#B798FF","#64DFD8","#F998B5"}[j%4]),RenderTransformOrigin=new Point(.5,.5)};
   shapes[j]=a;canvas.Children.Add(a);
  }
  shower=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(34)};
  shower.Tick+=delegate{
   double t=watch.Elapsed.TotalSeconds;if(t>=4.8){EndRain();return;}
   for(int j=0;j<count;j++){var a=shapes[j];double v=speeds[j]*t;Canvas.SetLeft(a,pos[j].X-.31*v+18*Math.Sin(j+t*3));Canvas.SetTop(a,pos[j].Y+v);a.Opacity=Math.Min(1,(4.8-t)*1.25)*(.67+.3*Math.Sin(j+t*4));a.RenderTransform=new RotateTransform(120*t+j*46);}
  };
  w.Closed+=delegate{shower.Stop();meteor=null;};w.Show();shower.Start();
 }
 static System.Diagnostics.Stopwatch StopwatchStart(){return System.Diagnostics.Stopwatch.StartNew();}
}