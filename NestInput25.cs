using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Controls;
using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;

partial class Dragon {
 NestLink25 link25;
 void InputItems24(ItemsControl menu){
  if(link25==null)return;
  menu.Items.Add(new MenuItem{Header="龙窝拼音    Win + 空格选小狼毫",IsEnabled=false});
  var groups=new MenuItem{Header="词库管理    黑话、热梗和游戏"};groups.Click+=delegate{LexPanel27();};menu.Items.Add(groups);
  var fuzzyMenu=new MenuItem{Header="四川模糊音  ·  正音提示"};
  string path34=Profile27("aba34.cfg"),defaults34="111111110",bits34=defaults34;
  try{if(File.Exists(path34)){string v=File.ReadAllText(path34).Trim();if(v.Length==9 && v.Trim('0','1')=="")bits34=v;}}catch{}
  var labels34=new[]{"z ↔ zh","c ↔ ch","s ↔ sh","an ↔ ang","en ↔ eng","in ↔ ing","ian ↔ iang","uan ↔ uang","n ↔ l"};
  var checks34=new MenuItem[9];
  Action<string> save34=delegate(string value){
   try{File.WriteAllText(path34,value,Encoding.ASCII);bits34=value;}catch{Quip19("模糊音设置没有保存。");}
   for(int j=0;j<9;j++)checks34[j].IsChecked=bits34[j]=='1';
  };
  var preset34=new MenuItem{Header="恢复四川预设"};
  preset34.Click+=delegate{save34(defaults34);};fuzzyMenu.Items.Add(preset34);
  var off34=new MenuItem{Header="全部关闭"};
  off34.Click+=delegate{save34("000000000");};fuzzyMenu.Items.Add(off34);
  fuzzyMenu.Items.Add(new Separator());
  for(int j=0;j<9;j++){
   int k=j;
   var toggle=new MenuItem{Header=labels34[k],IsCheckable=true,StaysOpenOnClick=true,IsChecked=bits34[k]=='1'};
   toggle.Click+=delegate{var v=bits34.ToCharArray();v[k]=toggle.IsChecked?'1':'0';save34(new string(v));};
   checks34[k]=toggle;fuzzyMenu.Items.Add(toggle);
  }
  menu.Items.Add(fuzzyMenu);
  var guidePath=Profile27("aba_context32.off");
  bool guideOn=true;
  try{guideOn=!File.Exists(guidePath)||File.ReadAllText(guidePath).Trim()!="off";}catch{}
  var guide=new MenuItem{Header="语境选词  ·  本地同音词加权",IsCheckable=true,IsChecked=guideOn,
    ToolTip="根据近期选词、搭配和词性调整同音候选，包含的地得。关闭后仍保留小狼毫的八股文整句模型。"};
  guide.Click+=delegate{
   try{File.WriteAllText(guidePath,guide.IsChecked?"on":"off",Encoding.ASCII);
    Quip19(guide.IsChecked?"我会结合上下文排候选。":"已关闭额外加权，保留基础组句。");}
   catch{guide.IsChecked=!guide.IsChecked;Quip19("语境设置没有保存。");}
  };menu.Items.Add(guide);
  var b=new MenuItem{Header="✦  2 号位 · 百度拼音猜词",IsChecked=link25.enabled,
    ToolTip="组句、简混拼等低把握候选停顿后将本次拼音交给百度转换。Ctrl+↓ 手动请求。关闭后仅用本地。"};
  b.Click+=delegate{link25.Toggle();};menu.Items.Add(b);
  menu.Items.Add(new Separator());
 }
 // Rime owns composition, keystrokes, cursor tracking and commits. The companion
 // only handles bounded phonetic compositions from the active local Weasel service.
 sealed class NestLink25 {
  internal volatile bool enabled;
  volatile bool stopped;
  readonly ManualResetEvent serving=new ManualResetEvent(false);
  DateTime nextNetwork;
  internal int network27;
  readonly System.Collections.Generic.Dictionary<string,Tuple<DateTime,string>> cache27=new System.Collections.Generic.Dictionary<string,Tuple<DateTime,string>>();
  internal static bool Searchable27(string s){
   return s!=null&&System.Text.RegularExpressions.Regex.IsMatch(s,"^[a-z]{3,80}$")
    &&!System.Text.RegularExpressions.Regex.IsMatch(s,"mima|yanzhengma|shenfenzheng|yinhangka|shoujihao|simiyao|siy[aA]o|miyao|zhanghao|youxiang|password|token|secret|apikey|passwd");
  }
  volatile NamedPipeServerStream pending;
  readonly string option=Path.Combine(home,"Lex24.off");
  string previous="",answer="";
  volatile int serial;
  readonly AutoResetEvent available=new AutoResetEvent(false);
  DateTime last;
  readonly object gate=new object();
  internal int requests,matched,refreshed,answered,delivered,errors;
  [DllImport("kernel32.dll")]static extern bool GetNamedPipeClientProcessId(Microsoft.Win32.SafeHandles.SafePipeHandle pipe,out uint pid);
  [DllImport("user32.dll")]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
  [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
  [DllImport("user32.dll")]static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
  internal NestLink25(){
   enabled=true;
   try{enabled=File.ReadAllText(option)!="off";}catch{}
   if(enabled)serving.Set();
   new Thread(Serve){Name="Aba Rime suggestions",IsBackground=true}.Start();
  }
  internal void Toggle(){
   lock(gate){enabled=!enabled;serial++;previous=answer="";cache27.Clear();if(enabled)serving.Set();else{serving.Reset();try{if(pending!=null)pending.Dispose();}catch{}}}
   try{File.WriteAllText(option,enabled?"on":"off");}catch{}
  }
  internal void Stop(){stopped=true;try{if(identity32!=null)identity32.Dispose();}catch{}serving.Set();available.Set();try{var p=pending;if(p!=null)p.Dispose();}catch{}}
  static bool Authorized(NamedPipeServerStream pipe){
   uint pid;if(!GetNamedPipeClientProcessId(pipe.SafePipeHandle,out pid))return false;
   using(var proc=Process.GetProcessById((int)pid))return proc.ProcessName.Equals("WeaselServer",StringComparison.OrdinalIgnoreCase);
  }
  // Local-only focus identity. The pipe has no input channel, receives no
  // composition text, and returns an opaque session token, never a HWND.
  volatile NamedPipeServerStream identity32;
  void FocusServer32(PipeSecurity acl){
   IntPtr prior=IntPtr.Zero,field=IntPtr.Zero;string token="";
   while(!stopped){
    try{
     using(var p=new NamedPipeServerStream("AbaNestFocus32",PipeDirection.Out,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,128,128,acl)){
      identity32=p;if(stopped)return;
      p.WaitForConnection();
      if(!Authorized(p))continue;
      var h=GetForegroundWindow();var f=FocusOf(h);
      if(h!=prior||f!=field){prior=h;field=f;token=Guid.NewGuid().ToString("N");}
      byte[] data=Encoding.ASCII.GetBytes((f==IntPtr.Zero?"":token)+"\n");
      p.Write(data,0,data.Length);p.WaitForPipeDrain();
     }
    }catch{if(!stopped)Thread.Sleep(10);}
   }
  }
  void ServeReply(PipeSecurity acl){
   while(!stopped){
    try{
     string reply;lock(gate)reply=answer;
     if(reply==""||!enabled){available.WaitOne();continue;}
     using(var p=new NamedPipeServerStream("AbaNestReply25",PipeDirection.Out,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,256,256,acl)){
      p.WaitForConnection();
      lock(gate)reply=enabled&&answer!=""?previous+"\t"+answer:"";
      if(!Authorized(p))continue;
      byte[] data=Encoding.UTF8.GetBytes(reply+"\n");
      p.Write(data,0,data.Length);p.WaitForPipeDrain();delivered++;
     }
    }catch{if(!stopped)Thread.Sleep(15);}
   }
  }
  void Serve(){
   var sid=WindowsIdentity.GetCurrent().User;
   var acl=new PipeSecurity();acl.SetAccessRuleProtection(true,false);
   acl.AddAccessRule(new PipeAccessRule(sid,PipeAccessRights.FullControl,AccessControlType.Allow));
   acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),PipeAccessRights.ReadWrite,AccessControlType.Deny));
   new Thread(()=>FocusServer32(acl)){IsBackground=true,Name="Aba focus identity"}.Start();
   new Thread(()=>ServeReply(acl)){IsBackground=true,Name="Aba suggestions ready"}.Start();
   while(!stopped){
    try{
     serving.WaitOne();if(stopped)return;
     using(var pipe=new NamedPipeServerStream("AbaNestSuggest25",PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,256,256,acl)){
      pending=pipe;if(stopped)return;if(!enabled)continue;
      pipe.WaitForConnection();requests++;
      if(!enabled||!Authorized(pipe))continue;
      matched++;
      var bytes=new byte[96];int total=0;
      while(total<bytes.Length){
       var rd=pipe.ReadAsync(bytes,total,bytes.Length-total);
       if(!rd.Wait(100)||rd.Result==0)break;
       total+=rd.Result;if(bytes[total-1]==10)break;
      }
      
      if(total>0&&bytes[total-1]==10){
       string word=Encoding.UTF8.GetString(bytes,0,total-1);
       #if NEST_QA
       Console.WriteLine("len="+word.Length);
#endif
       if(word=="-"){lock(gate){serial++;previous=answer="";}}
       else {
        bool manual=word.StartsWith("!");if(manual)word=word.Substring(1);
        if(Searchable27(word))Lookup(word,manual);
       }
      }
      // Requests never wait for the web. A separate one-way pipe holds a ready reply.
     }
    }catch(Exception ex){if(ex is IOException)Thread.Sleep(10);errors++;
#if NEST_QA
    if(errors<=6)Console.WriteLine(ex.GetType().Name+" "+ex.Message);
#endif
    if(!stopped)Thread.Sleep(25);}
   }
  }
  IntPtr fg,focus;
  static IntPtr FocusOf(IntPtr h){
   int pid;uint t=GetWindowThreadProcessId(h,out pid);
   var g=new PlayApi.GuiState{cbSize=Marshal.SizeOf(typeof(PlayApi.GuiState))};
   if(t==0||!PlayApi.GetGUIThreadInfo(t,ref g)||g.menuOwner!=IntPtr.Zero||g.moving!=IntPtr.Zero)return IntPtr.Zero;
   return g.focus;
  }
  string Lookup(string word,bool manual){
   var h=GetForegroundWindow();var f=FocusOf(h);
   if(f==IntPtr.Zero)return "";
   lock(gate){
    if(!manual&&fg==h&&focus==f&&previous==word&&(DateTime.UtcNow-last).TotalSeconds<(answer==""?4:45))return answer;
    last=DateTime.UtcNow;
    fg=h;focus=f;previous=word;answer="";
    int stamp=++serial;
    Task.Run(()=>Fetch(stamp,word,h,f,manual));
    return "";
   }
  }
  static IntPtr Panel(){
   IntPtr p=IntPtr.Zero;
   while((p=FindWindowEx(IntPtr.Zero,p,"WeaselPanel",null))!=IntPtr.Zero)
    if(IsWindowVisible(p))return p;
   return IntPtr.Zero;
  }
  bool Current(int version,IntPtr h,IntPtr f){
   int pid;uint thread=GetWindowThreadProcessId(h,out pid);
   int owner;IntPtr popup=Panel();if(popup==IntPtr.Zero||GetWindowThreadProcessId(popup,out owner)==0||pid!=owner)return false;
   return !stopped&&enabled&&serial==version&&h==GetForegroundWindow()&&f==FocusOf(h)&&!VisionUnsafe(h,thread)&&VisionUnlocked();
  }
  async Task Fetch(int stamp,string word,IntPtr h,IntPtr f,bool manual){
   try{
    await Task.Delay(manual?50:420).ConfigureAwait(false);
    IntPtr panel=Panel();
#if NEST_QA
    Console.WriteLine("current="+Current(stamp,h,f)+" serial="+serial+" stamp="+stamp+" panel="+panel);
#endif
    if(panel==IntPtr.Zero||!Current(stamp,h,f))return;
    string best=null;
    lock(gate){
     if(!enabled||serial!=stamp||!Searchable27(word))return;
     Tuple<DateTime,string> found;
     if(cache27.TryGetValue(word,out found)&&DateTime.UtcNow<found.Item1)best=found.Item2;
     else{
      if(!manual&&DateTime.UtcNow<nextNetwork)best="";
      else{nextNetwork=DateTime.UtcNow.AddMilliseconds(850);network27++;}
     }
    }
    if(best==null){
     try{best=await Pinyin24.Online(word).ConfigureAwait(false);}catch{best="";errors++;}
     lock(gate){
      if(!enabled||stopped)return;
      if(cache27.Count>=64)cache27.Clear();
      cache27[word]=Tuple.Create(DateTime.UtcNow.AddMinutes(best==""?1:5),best);
     }
    }
    if(best=="")best="-";
    if(!Current(stamp,h,f)||panel!=Panel())return;
    lock(gate){if(serial!=stamp)return;answer=best;answered++;available.Set();}
    // Reserved refresh key consumed by aba_keys.lua during live composition.
    foreach(int key in new[]{16,17,18,91,92})if(GetAsyncKeyState(key)<0)return;
    await Task.Delay(60).ConfigureAwait(false);
    if(Current(stamp,h,f)&&panel==Panel()&&IsWindowVisible(panel)){
     foreach(int key in new[]{16,17,18,91,92})if(GetAsyncKeyState(key)<0)return;
     keybd_event(0x87,0,0,UIntPtr.Zero);keybd_event(0x87,0,2,UIntPtr.Zero);refreshed++;
    }
   }catch{errors++;}
  }
 }
}
