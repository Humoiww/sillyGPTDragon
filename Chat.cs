using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

partial class Dragon {
 readonly DispatcherTimer notices=new DispatcherTimer();
 bool reminders=true,closing,reading,busy;
 CodexSession meter,session;
 DateTime pinned;
 Window panel; TextBlock status,usage;TextBox draft;ScrollViewer transcript;StackPanel history;Button send,reset;
 void StartNotices(){
  MindInit();
  notices.Interval=TimeSpan.FromSeconds(12);
  notices.Tick+=delegate{
   notices.Interval=TimeSpan.FromMinutes(prefs.Period);
   if(reminders&&!pause&&WindowState!=WindowState.Minimized&&!held&&!busy&&!menuOpen)ReadQuota(true,false);
  };notices.Start();
 }
 async void ReadQuota(bool bubbleToo,bool manual){
  if(reading||closing)return;
  reading=true;
  if(usage!=null)usage.Text="正在读取周额度…";
  string report=null,details="暂时无法获取周额度";
  try{
   meter=new CodexSession();await meter.Connect();var data=await meter.Limits();
   report=CodexSession.Weekly(data,false);details=CodexSession.Weekly(data,true)??"未找到 7 天额度";
  }catch(Exception){details="周额度读取失败，请检查 Codex 登录";}
  finally{if(meter!=null)meter.Dispose();meter=null;reading=false;}
  if(closing)return;
  if(usage!=null)usage.Text=details;
  if(bubbleToo&&(manual||(reminders&&!pause&&report!=null&&WindowState!=WindowState.Minimized))){
   pinned=DateTime.MinValue;Say(report??"周额度暂不可用");words=180;pinned=DateTime.Now.AddSeconds(5);
   Position17();
  }
 }
 static Brush Paint(string value){return (Brush)new BrushConverter().ConvertFromString(value);}
 static Button Btn(string title,Action go,bool accent=false){
  var b=new Button{Content=title,FontSize=13,Cursor=Cursors.Hand,Padding=new Thickness(13,7,13,7),Margin=new Thickness(5,0,0,0),BorderThickness=new Thickness(0),Foreground=Paint("#392957"),Background=Paint(accent?"#C8B1FF":"#EDE8F8")};
  b.Click+=delegate{go();};return b;
 }
 TextBox Line(bool mine,string message,string heading=null){
  var cell=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Text=message,FontSize=15,Foreground=Paint("#2D2340"),Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0)};
  var stack=new StackPanel();stack.Children.Add(new TextBlock{Text=heading??(mine?"你":"阿巴龙"),FontSize=12,Foreground=Paint("#75608E"),Margin=new Thickness(2,0,0,4)});stack.Children.Add(cell);
  history.Children.Add(new Border{Background=Paint(mine?"#EAE2FF":"#FFFFFF"),CornerRadius=new CornerRadius(15),Padding=new Thickness(13,10,13,12),Margin=mine?new Thickness(56,6,2,6):new Thickness(2,6,45,6),Child=stack});
  transcript.ScrollToEnd();return cell;
 }
 void Disconnect(){var s=session;session=null;if(s!=null)s.Dispose();}
 async void Submit(){
  if(busy){
   var s=session;if(s!=null){status.Text="正在停止…";try{await s.Stop();}catch{if(session==s)Disconnect();}}
   return;
  }
  string text=draft.Text.Trim();if(text=="")return;
  if(text.StartsWith("/")){draft.Clear();Line(true,text);Line(false,LocalCommand(text));draft.Focus();return;}
  string original=text;
  busy=true;MindRefresh();reset.IsEnabled=false;send.Content="停止";draft.Clear();Line(true,text);
  var box=Line(false,"让我想想……");status.Text="正在连接 Codex…";var current=panel;
  if(session==null||session.ended)session=new CodexSession();
  var conn=session;
  try{
   bool fresh=conn.Id==0;
   if(fresh)await conn.Connect();
   if(panel!=current)return;
   text=MindChatInput(original,fresh);
   status.Text="正在回复…";
   conn.Changed=delegate(string t){if(panel==current){box.Text=t;transcript.ScrollToEnd();}};
   string answer=await conn.Ask(text);
   if(panel!=current)return;
   MindConversation(original,answer);ChangePlan("聊了新话题");
   box.Text=answer;if(prefs.Speak)Voice(answer);status.Text="Codex  ·  "+conn.Model;
   if(!pause){Pop();Say("回好啦，看看对话框～");}
  }catch(Exception e){
   if(panel==current){
    box.Text="这次没接上  (´･ω･)\n"+e.Message.Substring(0,Math.Min(300,e.Message.Length));
    status.Text="连接已断开，下次发送将新建会话";if(conn==session)Disconnect();
   }
  }finally{
   conn.Changed=null;
   if(panel==current){busy=false;MindRefresh();send.Content="发送";reset.IsEnabled=true;draft.Focus();transcript.ScrollToEnd();}
  }
 }
 void Chat(){
  if(panel!=null){panel.WindowState=WindowState.Normal;panel.Activate();draft.Focus();return;}
  panel=new Window{Title="阿巴龙  ·  Codex 对话",Owner=this,ShowInTaskbar=false,Width=516,Height=Math.Min(650,area.Height-20),MinWidth=380,MinHeight=400,FontFamily=new FontFamily("Microsoft YaHei UI"),Background=Paint("#F6F4FB"),Topmost=true};
  panel.Left=Clamp(x>area.Left+520?x-512:x+size,area.Left,area.Right-panel.Width);
  panel.Top=Clamp(y+size-panel.Height,area.Top,area.Bottom-panel.Height);
  var root=new DockPanel{Margin=new Thickness(17)};
  var header=new DockPanel();DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
  header.Children.Add(new Image{Source=Sprite(0),Width=58,Height=58});
  reset=Btn("新对话",delegate{MindResetSession(true);});reset.ToolTip="这一轮从头聊，不带入之前的摘录。共享开关打开时，新消息仍可记录。";DockPanel.SetDock(reset,Dock.Right);reset.VerticalAlignment=VerticalAlignment.Center;header.Children.Add(reset);
  var meta=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
  meta.Children.Add(new TextBlock{Text=prefs.Name,FontSize=20,FontWeight=FontWeights.Bold,Foreground=Paint("#32234B")});
  status=new TextBlock{Text="Codex  ·  等你开口",FontSize=12,Foreground=Paint("#715B8D"),TextTrimming=TextTrimming.CharacterEllipsis};meta.Children.Add(status);header.Children.Add(meta);
  var bar=new DockPanel{Margin=new Thickness(2,6,0,9)};DockPanel.SetDock(bar,Dock.Top);root.Children.Add(bar);
  var refresh=Btn("刷新额度",delegate{ReadQuota(false,true);});DockPanel.SetDock(refresh,Dock.Right);bar.Children.Add(refresh);
  usage=new TextBlock{Text="正在读取周额度…",VerticalAlignment=VerticalAlignment.Center,Foreground=Paint("#624590"),FontSize=13,TextWrapping=TextWrapping.Wrap};bar.Children.Add(usage);
  var mindRow=MindControls();DockPanel.SetDock(mindRow,Dock.Top);root.Children.Add(mindRow);
  var strip=new WrapPanel{Margin=new Thickness(0,8,0,0)};DockPanel.SetDock(strip,Dock.Bottom);root.Children.Add(strip);
  strip.Children.Add(Btn("指令",delegate{Line(false,hints);draft.Focus();}));
  strip.Children.Add(Btn("翻译",delegate{draft.Text="请翻译以下文字，中英互译，保留段落。\n"+draft.Text;draft.Focus();draft.CaretIndex=draft.Text.Length;}));
  strip.Children.Add(Btn("润色",delegate{draft.Text="请帮我润色，保留原意和语气。\n"+draft.Text;draft.Focus();draft.CaretIndex=draft.Text.Length;}));
  strip.Children.Add(Btn("总结",delegate{draft.Text="请概括重点和行动项。\n"+draft.Text;draft.Focus();draft.CaretIndex=draft.Text.Length;}));
  strip.Children.Add(Btn("贴入文本",delegate{try{if(Clipboard.ContainsText()){draft.AppendText(Clipboard.GetText());draft.Focus();draft.CaretIndex=draft.Text.Length;}}catch{status.Text="剪贴板忙，请稍后再试";}}));
  strip.Children.Add(Btn("停止朗读",delegate{if(voice!=null)voice.SpeakAsyncCancelAll();}));
  var foot=new TextBlock{Text="Enter 发送    Shift+Enter 换行    开启共享时，摘录会用于自主规划",FontSize=12,TextWrapping=TextWrapping.Wrap,Foreground=Paint("#75668B"),Margin=new Thickness(0,8,0,0)};DockPanel.SetDock(foot,Dock.Bottom);root.Children.Add(foot);
  var input=new DockPanel{Margin=new Thickness(0,10,0,0)};DockPanel.SetDock(input,Dock.Bottom);root.Children.Add(input);
  send=Btn("发送",Submit,true);DockPanel.SetDock(send,Dock.Right);input.Children.Add(send);
  draft=new TextBox{FontSize=15,MinHeight=54,MaxHeight=135,Padding=new Thickness(9),AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,BorderBrush=Paint("#CEBDED")};
  draft.PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Enter&&Keyboard.Modifiers==ModifierKeys.None){e.Handled=true;if(!busy)Submit();}};input.Children.Add(draft);
  history=new StackPanel();transcript=new ScrollViewer{Content=history,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};root.Children.Add(transcript);
  panel.Content=root;panel.Closed+=delegate{panel=null;usage=null;if(voice!=null)voice.SpeakAsyncCancelAll();busy=false;MindRefresh();Disconnect();history.Children.Clear();draft.Clear();};
  mindFresh=false;MindHistory();panel.Show();draft.Focus();transcript.ScrollToEnd();ReadQuota(false,false);
 }
 void Finish(){closing=true;notices.Stop();if(meter!=null)meter.Dispose();Disconnect();}
}