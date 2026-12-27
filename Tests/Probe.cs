using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Windows.Forms;
class Probe {
 [StructLayout(LayoutKind.Sequential)] struct R { public int l,t,r,b; }
 [StructLayout(LayoutKind.Sequential)] struct G { public int cb,flags; public IntPtr active,focus,capture,menu,move,caret; public R rc; }
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int p);
 [DllImport("user32.dll")]static extern bool GetGUIThreadInfo(uint t,ref G g);
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
 [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,int flag);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out R r);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string caption);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SendMessageTimeout(IntPtr h,uint msg,IntPtr wp,StringBuilder lp,int flags,int ms,out IntPtr result);
 [DllImport("user32.dll")]static extern void mouse_event(int f,int x,int y,int d,IntPtr p);
 [DllImport("user32.dll")]static extern void keybd_event(byte k,byte scan,int flags,IntPtr info);
 [DllImport("user32.dll")]static extern uint MapVirtualKey(uint k,uint m);
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr h,IntPtr dc,uint flags);
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 static string dir=AppDomain.CurrentDomain.BaseDirectory,tag="ABA"+Guid.NewGuid().ToString("N").Substring(0,9),app,folder;
 static IntPtr win,field;
 static int pid,panels,small,pics;
 static bool note,failed;
 static string title(IntPtr h){var b=new StringBuilder(4096);GetWindowText(h,b,4096);return b.ToString();}
 static string cls(IntPtr h){var b=new StringBuilder(180);GetClassName(h,b,180);return b.ToString();}
 static IntPtr focus(){
  int p;uint t=GetWindowThreadProcessId(win,out p);
  G g=new G{cb=Marshal.SizeOf(typeof(G))};
  if(!GetGUIThreadInfo(t,ref g)||g.menu!=IntPtr.Zero||g.move!=IntPtr.Zero)return IntPtr.Zero;
  return g.focus;
 }
 static void guard(){
  if(GetForegroundWindow()!=win||focus()!=field||field==IntPtr.Zero||!title(win).Contains(tag+(note?"":":IN:")))throw new Exception("lost test focus");
  foreach(int k in new int[]{16,17,18,91,92})if(GetAsyncKeyState(k)<0)throw new Exception("modifier pressed");
 }
 static string read(){
  guard();
  if(note){var b=new StringBuilder(8192);IntPtr n;if(SendMessageTimeout(field,13,(IntPtr)8192,b,2,300,out n)==IntPtr.Zero)throw new Exception("cannot read test control");return b.ToString().Replace("\r\n","\n").Replace("\r","\n");}
  var m=Regex.Match(title(win),tag+@":IN:([0-9A-F]*):END");if(!m.Success)throw new Exception("local test page title unavailable");
  string s=m.Groups[1].Value;var result=new StringBuilder();for(int j=0;j+4<=s.Length;j+=4)result.Append((char)Convert.ToInt32(s.Substring(j,4),16));return result.ToString();
 }
 static void tap(int code){
  guard();byte scan=(byte)MapVirtualKey((uint)code,0);
  keybd_event((byte)code,scan,0,IntPtr.Zero);keybd_event((byte)code,scan,2,IntPtr.Zero);Thread.Sleep(24);
 }
 static string inspect(bool save){
  IntPtr h=IntPtr.Zero;int p;
  while((h=FindWindowEx(IntPtr.Zero,h,"WeaselPanel",null))!=IntPtr.Zero){
   GetWindowThreadProcessId(h,out p);if(p!=pid||!IsWindowVisible(h))continue;R r;if(!GetWindowRect(h,out r))continue;
   int w=r.r-r.l,ht=r.b-r.t;
   if(save&&pics<32&&w>0&&ht>0&&w<1800&&ht<240){
    using(var b=new Bitmap(w,ht))using(var g=Graphics.FromImage(b)){
     IntPtr dc=g.GetHdc();bool ok=PrintWindow(h,dc,2);g.ReleaseHdc(dc);
     if(ok)b.Save(Path.Combine(folder,"tip-"+(++pics)+".png"),System.Drawing.Imaging.ImageFormat.Png);
    }
   }
   return w+"x"+ht;
  }return "-";
 }
 static void commit(char c,int wait){
  Thread.Sleep(wait);string pre=inspect(true);
  if(pre!="-")panels++;
  tap(c=='_'?32:c=='!'?13:(int)c);
  string after="-";bool tiny=false;
  for(int i=0;i<12;i++){
   string d=inspect(false);
   if(d!="-"){
    after=d;
    if(int.Parse(d.Split('x')[0])<160&&!tiny){tiny=true;inspect(true);small++;}
   }
   Thread.Sleep(18);
  }
  Console.WriteLine("  panel="+pre+" after="+after+" small="+tiny);
 }
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr a,int x,int y,int w,int ht,int flags);
 static void begin(){
  folder=Path.Combine(dir,app+"-"+tag);Directory.CreateDirectory(folder);
  string url=Path.Combine(folder,tag+(note?".txt":".html"));
  if(note){File.WriteAllText(url,"");Process.Start("notepad.exe","\""+url+"\"");}
  else{
   string exe=app=="chrome"?@"C:\Program Files\Google\Chrome\Application\chrome.exe":@"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe";
   string html=@"<!doctype html><meta charset='utf-8'><title>TAG:OUT:</title><style>body{margin:0}textarea{box-sizing:border-box;width:100vw;height:100vh;font:27px sans-serif;padding:26px}</style><textarea autofocus spellcheck='false'></textarea><script>
const t=document.querySelector('textarea'); let v='';function show(){document.title='TAG:'+(document.activeElement===t?'IN':'OUT')+':'+v.split('').map(x=>x.charCodeAt(0).toString(16).toUpperCase().padStart(4,'0')).join('')+':END'}
t.oninput=e=>{if(!e.isComposing){v=t.value;show()}};t.oncompositionend=()=>setTimeout(()=>{v=t.value;show()},0);t.onblur=t.onfocus=show;show()</script>".Replace("TAG",tag);
   File.WriteAllText(url,html);
   Process.Start(exe,"--no-first-run --no-default-browser-check --disable-background-networking --disable-sync --user-data-dir=\""+Path.Combine(dir,app+"-profile")+"\" --app=\""+new Uri(url).AbsoluteUri+"\" --window-size=900,640");
  }
  for(int i=0;i<130&&win==IntPtr.Zero;i++){
   Thread.Sleep(100);
   IntPtr h=IntPtr.Zero;
   while((h=FindWindowEx(IntPtr.Zero,h,null,null))!=IntPtr.Zero){
    if(!IsWindowVisible(h)||!title(h).Contains(tag))continue;
    int p;GetWindowThreadProcessId(h,out p);
    if(!Process.GetProcessById(p).ProcessName.Equals(app=="edge"?"msedge":app,StringComparison.OrdinalIgnoreCase))continue;
    win=h;pid=p;break;
   }
  }
  if(win==IntPtr.Zero)throw new Exception("no matching "+app+" window");
  Thread.Sleep(1000);
  if(!note&&title(win).Contains(tag))SetWindowPos(win,new IntPtr(-1),110,100,810,540,64);
  SetForegroundWindow(win);Thread.Sleep(450);
  if(GetForegroundWindow()!=win||(!note&&!title(win).Contains(tag+":IN:"))){
   R r;GetWindowRect(win,out r);var center=new Point((r.l+r.r)/2,(r.t+r.b)/2);
   if(GetAncestor(WindowFromPoint(center),2)!=win||!title(win).Contains(tag))throw new Exception("test window obscured");
   var old=Cursor.Position;try{Cursor.Position=center;Thread.Sleep(50);if(GetAncestor(WindowFromPoint(center),2)==win&&title(win).Contains(tag))mouse_event(6,0,0,0,IntPtr.Zero);}finally{Cursor.Position=old;}
  }
  if(!note)SetWindowPos(win,new IntPtr(-2),0,0,0,0,3);
  Thread.Sleep(450);field=focus();
  if(note&&!Regex.IsMatch(cls(field),"(?i)^(rich)?edit"))throw new Exception("unknown notepad field "+cls(field));
  guard();if(read()!="")throw new Exception("test field not empty");
  Console.WriteLine("app="+app+" pid="+pid+" field="+cls(field)+" test="+tag+" output="+folder);
 }
 static int Main(string[] args){
  Console.OutputEncoding=Encoding.UTF8;SetProcessDPIAware();
  try{
   if(args.Length<2||!Regex.IsMatch(args[0],"^(chrome|edge|notepad)$"))throw new Exception("Probe.exe chrome|edge|notepad nihao qinkuai_de ...");
   app=args[0];note=app=="notepad";
   for(int i=1;i<args.Length;i++)if(!Regex.IsMatch(args[i],"^[a-z][a-z'_!1-5]{0,70}(:[0-9]{1,4})?$"))throw new Exception("invalid fixed pinyin");
   begin();string full="";
   for(int i=1;i<args.Length;i++){
    string[] parts=args[i].Split(':');string s=parts[0];int wait=parts.Length>1?int.Parse(parts[1]):100;
    if(i>1){tap(13);Thread.Sleep(115);full+="\n";}
    if(char.IsLetter(s[s.Length-1]))s+="_";
    foreach(char ch in s)if(ch=='_'||ch=='!'||char.IsDigit(ch))commit(ch,wait);else tap(ch=='\''?222:char.ToUpperInvariant(ch));
    Thread.Sleep(80);string actual=read();if(!actual.StartsWith(full,StringComparison.Ordinal))throw new Exception("test buffer changed unexpectedly");
    var item=actual.Substring(full.Length);Console.WriteLine(args[i]+" => "+item+" contains_中="+item.Contains("中"));full=actual;
    if(item==""||Regex.IsMatch(item,"^[a-z]+$"))throw new Exception("no Chinese commit, check active IME");
   }
   Console.WriteLine("visible_candidate_panels="+panels+" small_postcommit_panels="+small+" captures="+pics);
   return 0;
  }catch(Exception e){failed=true;Console.Error.WriteLine("STOP "+e.Message);return 2;}
  finally{
   if(failed&&!note&&win!=IntPtr.Zero&&title(win).Contains(tag))SetWindowPos(win,new IntPtr(-2),0,0,0,0,3);
   if(!failed&&win!=IntPtr.Zero&&GetForegroundWindow()==win&&title(win).Contains(tag)&&focus()==field){
    if(note){IntPtr r;SendMessageTimeout(field,12,(IntPtr)0,new StringBuilder(""),2,300,out r);}
    else PostMessage(win,16,IntPtr.Zero,IntPtr.Zero);
   }
  }
 }
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int msg,IntPtr wp,IntPtr lp);
}
