using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;

partial class Dragon {
 // A window may be moved only between StartPlayMove and FinishPlayMove.
 // Track observed screen pixels separately from the animation's WPF coordinates.
 sealed class PlayTicket {
  public int Pid; public uint Thread;
  public string Class;
  public Box Original,Expected,Start;
  public bool Active;
 }
 readonly Dictionary<IntPtr,PlayTicket> playTickets=new Dictionary<IntPtr,PlayTicket>();
 string PlayReason="找个普通窗口，我想爬上去！";
 int RestoreCount {
  get {
   int count=0;
   foreach(var kv in playTickets)if(!SamePlayBox(kv.Value.Expected,kv.Value.Original))count++;
   return count;
  }
 }
 static class PlayApi {
  internal delegate bool Visitor(IntPtr h,IntPtr state);
  [DllImport("user32.dll")] internal static extern bool EnumWindows(Visitor visit,IntPtr state);
  [DllImport("user32.dll")] internal static extern bool IsWindowEnabled(IntPtr h);
  [DllImport("user32.dll")] internal static extern bool IsHungAppWindow(IntPtr h);
  [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr h,uint cmd);
  [DllImport("user32.dll")] internal static extern IntPtr GetAncestor(IntPtr h,uint cmd);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetClassName(IntPtr h,StringBuilder name,int cap);
  [DllImport("user32.dll",EntryPoint="GetWindowLongW")] internal static extern uint Style(IntPtr h,int index);
  [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(IntPtr h,int key,out int value,int size);
  [DllImport("user32.dll")] internal static extern bool GetGUIThreadInfo(uint thread,ref GuiState state);
  [StructLayout(LayoutKind.Sequential)] internal struct GuiState {
   public int cbSize, flags;
   public IntPtr active,focus,capture,menuOwner,moving,caret;
   public int l,t,r,b;
  }
  [DllImport("kernel32.dll")] internal static extern IntPtr OpenProcess(int desired,bool inherit,int id);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] internal static extern bool QueryFullProcessImageName(IntPtr process,int flags,StringBuilder name,ref int size);
  [DllImport("kernel32.dll")] internal static extern bool CloseHandle(IntPtr h);
  [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
  // SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_NOOWNERZORDER.
  internal const uint MoveOnly=0x0215;
  static readonly HashSet<string> Excluded=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
   "consent","credentialuibroker","credentialdialogbroker","logonui","lockapp","winlogon","lsass","taskmgr",
   "systemsettings","shellexperiencehost","startmenuexperiencehost","shellhost","searchhost","searchapp","textinputhost",
   "securityhealthsystray","sechealthui","securityhealthhost","mpcmdrun","msmpeng","smartscreen","mmc","dwm",
   "applicationframehost","osk","magnify","narrator","werfault","taskhostw","msiexec","mousocoreworker",
   "mstsc","keepass","keepassxc","1password","bitwarden","dashlane","authy","protonpass","nordpass"
  };
  internal static bool Allowed(int pid,string cls){
   // No title, document, command line or UI textbox is queried.
   IntPtr p=OpenProcess(0x1000,false,pid);
   if(p==IntPtr.Zero)return false;
   try{
    int n=1024;var buf=new StringBuilder(n);
    if(!QueryFullProcessImageName(p,0,buf,ref n))return false;
    string app=System.IO.Path.GetFileNameWithoutExtension(buf.ToString());
    if(String.IsNullOrEmpty(app)||Excluded.Contains(app))return false;
    if(String.Equals(app,"explorer",StringComparison.OrdinalIgnoreCase))return cls=="CabinetWClass"||cls=="ExploreWClass";
    return true;
   }finally{CloseHandle(p);}
  }
  internal static bool Busy(uint thread){
   var gui=new GuiState{cbSize=Marshal.SizeOf(typeof(GuiState))};
   return !GetGUIThreadInfo(thread,ref gui)||gui.moving!=IntPtr.Zero||gui.capture!=IntPtr.Zero||gui.menuOwner!=IntPtr.Zero||(gui.flags&30)!=0;
  }
 }
 static bool SamePlayBox(Box a,Box b){return a.L==b.L&&a.T==b.T&&a.R==b.R&&a.B==b.B;}
 static bool PlayIdentity(IntPtr h,PlayTicket key){
  int pid;
  if(GetWindowThreadProcessId(h,out pid)!=key.Thread||pid!=key.Pid)return false;
  var cls=new StringBuilder(256);
  return PlayApi.GetClassName(h,cls,cls.Capacity)>0&&cls.ToString()==key.Class;
 }
 static bool FrameOK(string cls,uint style,uint ex){
  if((style&0x00C80000)==0x00C80000)return true;
  // Electron's frameless main window still has sizing and min/max controls.
  return cls=="Chrome_WidgetWin_1"&&(style&0x00070000)==0x00070000&&((ex&0x40000)!=0||(style&0x00C00000)==0x00C00000);
 }
 bool InspectPlay(IntPtr h,out PlayTicket info,bool allowPerch=false){
  info=null;
  if(h==IntPtr.Zero||ratio<=0||!IsWindowVisible(h)||!PlayApi.IsWindowEnabled(h)||IsIconic(h)||(!allowPerch&&IsZoomed(h)))return false;
  int pid;uint thread=GetWindowThreadProcessId(h,out pid);
  if(thread==0||pid<=4||pid==self||PlayApi.GetAncestor(h,2)!=h||PlayApi.GetWindow(h,4)!=IntPtr.Zero)return false;
  uint style=PlayApi.Style(h,-16),ex=PlayApi.Style(h,-20);
  // Require a caption and system menu. Reject child windows, fixed pop-ups, modal frames, tool windows, topmost surfaces and overlays.
  if((style&0x40000000)!=0||((style&0x80000000)!=0&&(style&0x00040000)==0)||(ex&0x080000A9)!=0)return false;
  var name=new StringBuilder(256);if(PlayApi.GetClassName(h,name,name.Capacity)==0)return false;
  string cls=name.ToString();if(!FrameOK(cls,style,ex))return false;
  switch(cls){
   case "#32770":case "Progman":case "WorkerW":case "Shell_TrayWnd":case "Shell_SecondaryTrayWnd":
   case "Windows.UI.Core.CoreWindow":case "Credential Dialog Xaml Host":case "TaskManagerWindow":case "MultitaskingViewFrame":return false;
  }
  int cloaked;
  if(PlayApi.DwmGetWindowAttribute(h,14,out cloaked,4)!=0||cloaked!=0||PlayApi.IsHungAppWindow(h))return false;
  Box b;if(!GetWindowRect(h,out b))return false;
  double w=(b.R-b.L)/ratio,ht=(b.B-b.T)/ratio;
  if(w<190||ht<95||(!(allowPerch&&IsZoomed(h))&&(w>area.Width||ht>area.Height||(w>=area.Width-3&&ht>=area.Height-3))))return false;
  // Windows may report an extra invisible frame around a snapped window.
  if(b.L/ratio<area.Left-12||b.R/ratio>area.Right+12||b.T/ratio<area.Top-12||b.B/ratio>area.Bottom+12)return false;
  if(!PlayApi.Allowed(pid,cls))return false;
  info=new PlayTicket{Pid=pid,Thread=thread,Class=cls,Original=b,Expected=b};
  return true;
 }
 // Test a small inset grid in z-order. Ignore the dragon and click-through
 // surfaces. This check intentionally does not constrain restoration.
 bool PlayExposed(IntPtr h){
  Box b;
  if(h==IntPtr.Zero||!IsWindowVisible(h)||IsIconic(h)||!GetWindowRect(h,out b)||b.R<=b.L||b.B<=b.T)return false;
  int pad=Math.Max(12,(int)Math.Round(18*ratio));
  int[] xx={b.L+pad,(3*b.L+b.R)/4,(b.L+b.R)/2,(b.L+3*b.R)/4,b.R-pad};
  int[] yy={b.T+pad,(b.T+b.B)/2,b.B-pad};
  bool found=false;int mask=0x7fff;
  PlayApi.EnumWindows(delegate(IntPtr candidate,IntPtr ignored){
   if(candidate==h){found=true;return false;}
   int pid,cloaked;Box above;
   if(!IsWindowVisible(candidate)||IsIconic(candidate)||!GetWindowRect(candidate,out above))return true;
   if(above.R<=b.L||above.L>=b.R||above.B<=b.T||above.T>=b.B)return true;
   if(GetWindowThreadProcessId(candidate,out pid)==0||pid==self||(PlayApi.Style(candidate,-20)&0x20)!=0)return true;
   if(PlayApi.DwmGetWindowAttribute(candidate,14,out cloaked,4)==0&&cloaked!=0)return true;
   for(int row=0;row<yy.Length;row++){
    if(yy[row]<above.T||yy[row]>=above.B)continue;
    for(int col=0;col<xx.Length;col++){
     if(xx[col]>=above.L&&xx[col]<above.R)mask&=~(1<<(row*5+col));
    }
   }
   return mask!=0;
  },IntPtr.Zero);
  return found&&mask!=0;
 }
 IntPtr FindPlayWindow(){
  PlayTicket ticket;IntPtr fg=GetForegroundWindow();
  if(InspectPlay(fg,out ticket,true)&&PlayExposed(fg))return fg;
  if(last!=fg&&InspectPlay(last,out ticket)&&PlayExposed(last))return last;
  IntPtr result=IntPtr.Zero;
  PlayApi.EnumWindows(delegate(IntPtr h,IntPtr unused){
   PlayTicket candidate;if(!InspectPlay(h,out candidate,true)||!PlayExposed(h))return true;
   result=h;return false;
  },IntPtr.Zero);
  if(result==IntPtr.Zero)PlayReason="先把普通窗口还原，留一点活动空间。";
  return result;
 }
 bool PlayUnderPointer(out IntPtr h){
  var p=System.Windows.Forms.Cursor.Position;
  IntPtr found=IntPtr.Zero;
  // Walk real z-order beneath the pet; a covered window is not a drop target.
  PlayApi.EnumWindows(delegate(IntPtr candidate,IntPtr ignored){
   int pid,cloaked;Box b;
   if(!IsWindowVisible(candidate)||IsIconic(candidate)||!GetWindowRect(candidate,out b))return true;
   if(p.X<b.L||p.X>=b.R||p.Y<b.T||p.Y>=b.B)return true;
   if(GetWindowThreadProcessId(candidate,out pid)==0||pid==self)return true;
   if(PlayApi.DwmGetWindowAttribute(candidate,14,out cloaked,4)==0&&cloaked!=0)return true;
   if((PlayApi.Style(candidate,-20)&0x20)!=0)return true;
   PlayTicket ticket;if(InspectPlay(candidate,out ticket,true))found=candidate;
   return false;
  },IntPtr.Zero);
  h=found;return h!=IntPtr.Zero;
 }
 bool PlayBounds(IntPtr h,out Rect r){
  r=Rect.Empty;PlayTicket t;
  if(!InspectPlay(h,out t,true)){PlayReason="这个窗口暂时不能玩。";return false;}
  var b=t.Expected;r=new Rect(b.L/ratio,b.T/ratio,(b.R-b.L)/ratio,(b.B-b.T)/ratio);if(IsZoomed(h))r.Intersect(area);return !r.IsEmpty;
 }
 bool StartPlayMove(IntPtr h){
  PlayTicket now,prev;
  if(!InspectPlay(h,out now)||!PlayExposed(h)||PlayApi.Busy(now.Thread)){PlayReason="窗口被挡住了，或正在忙。";return false;}
  if(playTickets.TryGetValue(h,out prev)&&PlayIdentity(h,prev)&&SamePlayBox(now.Expected,prev.Expected))now.Original=prev.Original;
  now.Start=now.Expected;now.Active=true;playTickets[h]=now;PlayReason="抓住啦！";return true;
 }
 bool PlayAt(IntPtr h,PlayTicket ticket,int left,int top){
  if(ticket.Active&&CheckTug21())return false;
  Box before;
  if(!PlayIdentity(h,ticket)||!GetWindowRect(h,out before)||!SamePlayBox(before,ticket.Expected)){
   playTickets.Remove(h);PlayReason="你挪过它了，我就松手啦。";return false;
  }
  if(PlayApi.Busy(ticket.Thread)){ticket.Active=false;PlayReason="你在操作窗口，我先松爪。";return false;}
  if(ticket.Active&&System.Windows.Forms.Control.MouseButtons!=System.Windows.Forms.MouseButtons.None)return false;
  if(left==before.L&&top==before.T)return true;
  if(!PlayApi.SetWindowPos(h,IntPtr.Zero,left,top,0,0,PlayApi.MoveOnly)){
   ticket.Active=false;PlayReason="这个窗口抓不动。";return false;
  }
  Box after;
  if(!GetWindowRect(h,out after)||!PlayIdentity(h,ticket)||after.L!=left||after.T!=top||after.R-left!=before.R-before.L||after.B-top!=before.B-before.T){
   if(!SamePlayBox(before,after))playTickets.Remove(h);
   ticket.Active=false;PlayReason="窗口位置变了，停止移动。";return false;
  }
  ticket.Expected=after;return true;
 }
 bool MovePlayWindow(IntPtr h,double left,double top){
  PlayTicket t,now;
  if(!playTickets.TryGetValue(h,out t)||!t.Active){PlayReason="已经松爪啦。";return false;}
  if(!InspectPlay(h,out now)||Double.IsNaN(left)||Double.IsNaN(top)||Double.IsInfinity(left)||Double.IsInfinity(top)){
   t.Active=false;PlayReason="窗口状态变了，我先松手。";return false;
  }
  int w=t.Expected.R-t.Expected.L,ht=t.Expected.B-t.Expected.T;
  // An exact return to this gesture's origin may include an invisible snap frame.
  if(Math.Round(left*ratio)==t.Start.L&&Math.Round(top*ratio)==t.Start.T&&
     t.Start.L/ratio>=area.Left-12&&t.Start.R/ratio<=area.Right+12&&
     t.Start.T/ratio>=area.Top-12&&t.Start.B/ratio<=area.Bottom+12)
    return PlayAt(h,t,t.Start.L,t.Start.T);
  int px=(int)Math.Max(Math.Ceiling(area.Left*ratio),Math.Min(Math.Floor(area.Right*ratio)-w,Math.Round(left*ratio)));
  int py=(int)Math.Max(Math.Ceiling(area.Top*ratio),Math.Min(Math.Floor(area.Bottom*ratio)-ht,Math.Round(top*ratio)));
  return PlayAt(h,t,px,py);
 }
 void FinishPlayMove(IntPtr h){
  PlayTicket t;if(!playTickets.TryGetValue(h,out t))return;
  t.Active=false;
  if(SamePlayBox(t.Expected,t.Original))playTickets.Remove(h);
 }
 int RestorePlayWindows(){
  int done=0;
  foreach(var pair in new List<KeyValuePair<IntPtr,PlayTicket>>(playTickets)){
   var h=pair.Key;var t=pair.Value;t.Active=false;
   if(SamePlayBox(t.Original,t.Expected)||!PlayIdentity(h,t)){playTickets.Remove(h);continue;}
   PlayTicket now;
   if(!InspectPlay(h,out now))continue;
   if(!SamePlayBox(now.Expected,t.Expected)){playTickets.Remove(h);continue;}
   var b=t.Original;
   if(b.L/ratio<area.Left-12||b.T/ratio<area.Top-12||b.R/ratio>area.Right+12||b.B/ratio>area.Bottom+12)continue;
   if(PlayAt(h,t,b.L,b.T)){playTickets.Remove(h);done++;}
  }
  return done;
 }
}
