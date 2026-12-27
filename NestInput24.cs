using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;

partial class Dragon {
 Input24 ime24;
 void InitInput24(){
  ime24=new Input24(this);
  ime24.Start();
 }
 void InputItems24(ItemsControl menu){
  if(ime24==null)return;
  var a=new MenuItem{Header=ime24.on?"简体拼音 → 英文直通    Ctrl + Shift":"英文直通 → 简体拼音    Ctrl + Shift"};
  a.Click+=delegate{ime24.Switch();};menu.Items.Add(a);
  var b=new MenuItem{Header="2 号位联网猜词 · Google 搜索建议",IsChecked=ime24.cloud,ToolTip="停顿后仅查询首个完整中文候选（2～8 字），不发送按键和上下文。"};
  b.Click+=delegate{ime24.FlipCloud();};menu.Items.Add(b);
  menu.Items.Add(new Separator());
 }
 sealed class Input24 {
  readonly Dragon d;
  internal volatile bool on,cloud=true;
  volatile bool closed;
  volatile Pinyin24 dict;
  internal volatile bool failed;
  Dispatcher queue;
  IntPtr hook;
  delegate IntPtr KeyProc(int code,IntPtr msg,IntPtr ptr);
  KeyProc callback;
  [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SetWindowsHookExW(int id,KeyProc callback,IntPtr module,uint thread);
  [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr handle);
  [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr msg,IntPtr ptr);
  [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandleW(IntPtr s);
  [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
  [DllImport("user32.dll")] static extern short GetKeyState(int vk);
  [StructLayout(LayoutKind.Sequential)] struct Packet {
   public uint type;public KeyboardData data;
   public Packet(char ch,uint flags){type=1;data=new KeyboardData{scan=ch,flags=flags};}
  }
  [StructLayout(LayoutKind.Sequential)] struct KeyboardData {
   public ushort key,scan;public uint flags,time;public UIntPtr extra;public uint pad1,pad2;
  }
  [DllImport("user32.dll")]static extern uint SendInput(uint n,Packet[] keys,int size);
  // Keep password checks and cross-process UI Automation off the input thread.
  sealed class Target {
   public IntPtr window,focus;public string id;public long expires;
  }
  volatile Target target;
  Target active;
  static long Clock(){return System.Diagnostics.Stopwatch.GetTimestamp()*1000/System.Diagnostics.Stopwatch.Frequency;}
  static IntPtr Focus(IntPtr h){
   int pid;uint t=GetWindowThreadProcessId(h,out pid);
   var g=new PlayApi.GuiState{cbSize=Marshal.SizeOf(typeof(PlayApi.GuiState))};
   if(t==0||!PlayApi.GetGUIThreadInfo(t,ref g)||g.menuOwner!=IntPtr.Zero||g.moving!=IntPtr.Zero)return IntPtr.Zero;
   return g.focus;
  }
  static Target Inspect(){
   IntPtr h=GetForegroundWindow();int pid;uint tid=GetWindowThreadProcessId(h,out pid);
   if(h==IntPtr.Zero||!VisionUnlocked()||VisionUnsafe(h,tid))return null;
   IntPtr f=Focus(h);if(f==IntPtr.Zero)return null;
   AutomationElement e=AutomationElement.FocusedElement;
   if(e==null||e.Current.IsPassword||e.Current.ProcessId!=pid||!e.Current.IsEnabled)return null;
   var c=e.Current.ControlType;
   if(c!=ControlType.Edit&&c!=ControlType.Document&&c!=ControlType.ComboBox)return null;
   object v;
   if(e.TryGetCurrentPattern(ValuePattern.Pattern,out v)&&((ValuePattern)v).Current.IsReadOnly)return null;
   return new Target{window=h,focus=f,id=String.Join(".",e.GetRuntimeId()),expires=Clock()+520};
  }
  static bool Same(Target a,Target b){return a!=null&&b!=null&&a.focus==b.focus&&a.window==b.window&&a.id==b.id;}
  bool Valid(Target t){return on&&!closed&&t!=null&&t.expires>Clock()&&t.window==GetForegroundWindow()&&t.focus==Focus(t.window);}
  void Observe(){
   while(!closed){
    if(on){
     Target t=null;try{t=Inspect();}catch{}
     target=on?t:null;
     Post(delegate{
      if(!on)return;
      if(active!=null&&!Same(active,target))Clear();
      else if(editable!=(target!=null))Show();
     });
    }
    Thread.Sleep(on?90:55);
   }
  }
  public Input24(Dragon owner){d=owner;}
  internal void Start(){
   try{cloud=System.IO.File.ReadAllText(System.IO.Path.Combine(home,"Lex24.off"))!="off";}catch{}
   Task.Run(delegate{
    try{dict=new Pinyin24(System.IO.Path.Combine(home,"Lex24","pinyin.dat"));}
    catch{failed=true;}
    Post(delegate{if(on)Show();});
   });
   var thread=new Thread(new ThreadStart(delegate{
    queue=Dispatcher.CurrentDispatcher;
    SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(queue));
    callback=Keyboard;
    hook=SetWindowsHookExW(13,callback,GetModuleHandleW(IntPtr.Zero),0);
    if(hook==IntPtr.Zero)failed=true;
    try{if(!closed)Dispatcher.Run();}finally{if(hook!=IntPtr.Zero)UnhookWindowsHookEx(hook);}
   })){IsBackground=true,Name="Aba input switch"};
   thread.Start();
   new Thread(Observe){IsBackground=true,Name="Aba editable focus"}.Start();
  }
  void Post(Action a){var q=queue;if(!closed&&q!=null&&!q.HasShutdownStarted)q.BeginInvoke(a);}
  internal void Stop(){
   closed=true;on=false;target=null;
   if(queue!=null)queue.BeginInvokeShutdown(DispatcherPriority.Send);
   if(bar!=null)bar.Close();
  }
  internal void Switch(){Post(Toggle);}
  void Toggle(){on=!on;target=null;Clear();}
  internal void Off(){Post(delegate{if(on)Toggle();});}
  internal void FlipCloud(){
   Post(delegate{
    cloud=!cloud;
    try{System.IO.File.WriteAllText(System.IO.Path.Combine(home,"Lex24.off"),cloud?"on":"off");}catch{}
    Update();
   });
  }
  string raw="",hint="";int page,version;
  bool editable,combo,ctrl,shift;
  List<Pinyin24.Pick> list=new List<Pinyin24.Pick>();
  Pinyin24.Pick online;
  readonly HashSet<int> swallowed=new HashSet<int>();
  static bool Down(int vk){return GetAsyncKeyState(vk)<0;}
  IntPtr Keyboard(int code,IntPtr msg,IntPtr ptr){
   try{
    if(code>=0&&!closed){
     int key=Marshal.ReadInt32(ptr),flags=Marshal.ReadInt32(ptr,8);
     bool up=(flags&128)!=0;
     if((flags&16)==0&&Handle(key,up))return new IntPtr(1);
    }
   }catch{on=false;Clear();}
   return CallNextHookEx(hook,code,msg,ptr);
  }
  bool Handle(int key,bool up){
   bool c=key==162||key==163||key==17,s=key==160||key==161||key==16;
   if(c||s){
    if(c)ctrl=!up;else shift=!up;
    if(up&&combo){combo=false;Toggle();}
    else if(!up&&ctrl&&shift&&!Down(18)&&!Down(91)&&!Down(92))combo=true;
    return false;
   }
   if(up)return swallowed.Remove(key);
   combo=false;
   if(!on||dict==null||failed)return false;
   if(ctrl||shift||Down(18)||Down(91)||Down(92)||(GetKeyState(20)&1)!=0){
    if(raw.Length>0)Clear();return false;
   }
   var t=target;
   if(!Valid(t)||active!=null&&!Same(active,t)){if(raw.Length>0)Clear();return false;}
   if(!Compose(key,t))return false;
   swallowed.Add(key);return true;
  }
  void Clear(){active=null;raw="";Update();}
  void Update(){
   version++;page=0;online=null;hint="";
   list=raw.Length==0||dict==null?new List<Pinyin24.Pick>():dict.Find(raw);
   if(cloud&&list.Count>0&&list[0].Complete&&list[0].Take==raw.Length&&list[0].Word.Length>=2&&list[0].Word.Length<=8){
    hint="云联想中";Suggest(version,list[0].Word,active);
   }
   Show();
  }
  async void Suggest(int stamp,string word,Target origin){
   await Task.Delay(320);
   if(stamp!=version||!cloud||!Valid(target)||!Same(origin,target)||page!=0)return;
   try{
    Target verified=await Task.Run(()=>Inspect());
    if(stamp!=version||!cloud||!Valid(verified)||!Same(origin,verified)||page!=0)return;
    var results=await Pinyin24.Online(word);
    if(stamp!=version||!cloud||!Valid(target)||!Same(origin,target)||page!=0)return;
    if(results.Length>0){
     string extra=results[0];
     list.RemoveAll(x=>x.Word==extra);
     online=new Pinyin24.Pick(extra,raw.Length);list.Insert(1,online);hint="2 云联想";
    }else hint="本地候选";
   }catch{if(stamp!=version)return;hint="网络不可用 · 本地候选";}
   Show();
  }
  bool Send(string text){
   var t=target;if(!Valid(t)||!Same(t,active))return false;
   var keys=new Packet[text.Length*2];
   for(int i=0;i<text.Length;i++){
    keys[2*i]=new Packet(text[i],4);
    keys[2*i+1]=new Packet(text[i],6);
   }
   return SendInput((uint)keys.Length,keys,Marshal.SizeOf(typeof(Packet)))==keys.Length;
  }
  void Choose(int index,string suffix){
   if(index>=list.Count)return;
   var pick=list[index];
   if(!Send(pick.Word+suffix)){hint="未上屏 · 请检查焦点和窗口权限";Show();return;}
   raw=raw.Substring(pick.Take).TrimStart('\'');
   if(raw.Length==0)active=null;
   Update();
  }
  bool Compose(int key,Target t){
   if(key>=65&&key<=90||key==222&&raw.Length>0){
    if(raw.Length<48&&!(key==222&&raw.EndsWith("'"))){
     active=t;raw+=key==222?'\'':(char)(key+32);Update();
    }
    return true;
   }
   string mark=key==188?"，":key==190?"。":key==186?"；":null;
   if(mark!=null&&raw.Length==0){active=t;bool ok=Send(mark);active=null;return ok;}
   if(raw.Length==0)return false;
   if(key==27){Clear();return true;}
   if(key==8){raw=raw.Substring(0,raw.Length-1);if(raw=="")active=null;Update();return true;}
   if(key==13||key==32&&list.Count==0){if(Send(raw))Clear();return true;}
   if(key==189||key==187||key==33||key==34){
    if(hint=="云联想中"){version++;hint="本地候选";}page=Math.Max(0,Math.Min((list.Count-1)/5,page+(key==189||key==33?-1:1)));Show();return true;
   }
   if(mark!=null&&list.Count==0){if(Send(raw+mark))Clear();return true;}
   if(key>=49&&key<=53||key==32||mark!=null){
    Choose(page*5+(key>=49&&key<=53?key-49:0),mark??"");return true;
   }
   Clear();return false;
  }
  Window bar;
  internal bool IdleBar(Window window){return bar==window&&results!=null&&results.Visibility!=Visibility.Visible;}
  TextBlock title,results;
  DispatcherTimer fade;
  static Brush Ink(string color){return new BrushConverter().ConvertFromString(color) as Brush;}
  void Show(){
   editable=target!=null;
   string header=!on?"英    英文直通  ·  龙窝输入已关闭":failed?"龙窝输入加载失败":dict==null?"加载简体词库…":
    !editable?"简    请先点入普通文本框":raw==""?"简    全拼 / 简拼    "+(cloud?"2 云联想 · Google":"仅本地"):
     "简     "+raw+"     "+hint;
   string[] row=list.Skip(page*5).Take(5).Select((p,i)=>(i+1)+(p==online?" 云 ":" ")+p.Word).ToArray();
   if(raw!=""&&row.Length==0)row=new[]{"回车输入原文"};
   string foot=list.Count>5?"      "+(page+1)+"/"+((list.Count+4)/5)+"  − / +":"";
   bool visible=on;
   if(closed)return;
   d.Dispatcher.BeginInvoke(new Action(delegate{
    if(closed)return;
    if(bar==null){
     title=new TextBlock{FontSize=13,Foreground=Ink("#E3D9FF")};
     results=new TextBlock{FontSize=17,FontWeight=FontWeights.Medium,TextWrapping=TextWrapping.Wrap,Foreground=Brushes.White,Margin=new Thickness(0,5,0,1)};
     var box=new StackPanel();box.Children.Add(title);box.Children.Add(results);
     bar=new Window{Owner=d,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=null,ShowInTaskbar=false,ShowActivated=false,Topmost=true,Focusable=false,ResizeMode=ResizeMode.NoResize,SizeToContent=SizeToContent.WidthAndHeight,Title="龙窝拼音 · Ctrl + Shift",
      Content=new Border{Background=Ink("#F52B213F"),BorderBrush=Ink("#AE91D7"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(14),Padding=new Thickness(14,9,14,9),Child=box}};
     bar.SourceInitialized+=delegate{var h=new WindowInteropHelper(bar).Handle;SetOwnStyle(h,-20,ReadOwnStyle(h,-20)|0x08000000|0x20);};
     fade=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1.3)};
     fade.Tick+=delegate{fade.Stop();if(!on)bar.Hide();};
    }
    fade.Stop();title.Text=header;
    results.Inlines.Clear();
    foreach(var item in row)results.Inlines.Add(new System.Windows.Documents.Run(item+"    "){Foreground=item.StartsWith("2 云 ")?Ink("#87F6DC"):item.StartsWith("1 ")?Ink("#FFDA8C"):Brushes.White});
    results.Inlines.Add(new System.Windows.Documents.Run(foot){FontSize=12,Foreground=Ink("#C8B9EA")});
    results.Visibility=row.Length==0?Visibility.Collapsed:Visibility.Visible;
    var bounds=d.area;bar.MaxWidth=Math.Max(150,Math.Min(bounds.Width-16,760));
    var content=(Border)bar.Content;
    content.Measure(new Size(bar.MaxWidth,double.PositiveInfinity));
    var sz=content.DesiredSize;
    bar.Left=d.den21.Right?bounds.Right-sz.Width-8:bounds.Left+8;
    double bottom=d.denWindow21!=null&&d.denWindow21.IsVisible?d.denWindow21.Top:bounds.Bottom;
    bar.Top=Math.Max(bounds.Top,bottom-sz.Height-4);
    if(!bar.IsVisible)bar.Show();
    if(!visible)fade.Start();
   }));
  }
 }
}
