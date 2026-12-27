using System;
using System.Text;
using System.Runtime.InteropServices;
using System.IO;
using D=System.Drawing;
using F=System.Windows.Forms;

partial class Dragon {
 [DllImport("user32.dll")] static extern IntPtr OpenInputDesktop(uint flags,bool inherit,uint access);
 [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetUserObjectInformation(IntPtr h,int item,StringBuilder value,uint length,out uint needed);
 static bool VisionUnlocked(){
  var desktop=OpenInputDesktop(0,false,1);
  if(desktop==IntPtr.Zero)return false;
  try{
   var name=new StringBuilder(256);uint used;
   return GetUserObjectInformation(desktop,2,name,512,out used)&&String.Equals("Default",name.ToString(),StringComparison.OrdinalIgnoreCase);
  }finally{CloseDesktop(desktop);}
 }
 static bool VisionUnsafe(IntPtr h,uint thread){
  var gui=new PlayApi.GuiState{cbSize=Marshal.SizeOf(typeof(PlayApi.GuiState))};
  if(!PlayApi.GetGUIThreadInfo(thread,ref gui))return true;
  if(gui.focus!=IntPtr.Zero){
   var name=new StringBuilder(128);PlayApi.GetClassName(gui.focus,name,128);
   if(name.ToString().IndexOf("edit",StringComparison.OrdinalIgnoreCase)>=0&&(PlayApi.Style(gui.focus,-16)&32)!=0)return true;
  }
  return gui.menuOwner!=IntPtr.Zero||gui.moving!=IntPtr.Zero;
 }
 // Only the visible part of one ordinary front window is eligible. Other
 // windows above that frame, including the dragon and notifications, are masked.
 static bool VisionMask(D.Graphics g,IntPtr h,D.Rectangle crop){
  bool reached=false;
  PlayApi.EnumWindows(delegate(IntPtr w,IntPtr unused){
   if(w==h){reached=true;return false;}
   if(!IsWindowVisible(w)||IsIconic(w))return true;
   int hidden;Box box;
   if(PlayApi.DwmGetWindowAttribute(w,14,out hidden,4)==0&&hidden!=0)return true;
   if(!GetWindowRect(w,out box))return false;
   var mask=D.Rectangle.Intersect(crop,D.Rectangle.FromLTRB(box.L,box.T,box.R,box.B));
   if(mask.Width>0&&mask.Height>0){
    mask.Offset(-crop.Left,-crop.Top);
    g.FillRectangle(D.Brushes.DimGray,mask);
   }
   return true;
  },IntPtr.Zero);
  return reached;
 }
 string CaptureVision(out string status){
  status="本轮未取图";
  try{
   if(closing||pause||!wild||!IsVisible||WindowState!=System.Windows.WindowState.Normal||AnyDeskPanel()||!VisionUnlocked()){
    status="休息或锁屏，未取图";return null;
   }
   var fg=GetForegroundWindow();int pid;
   if(fg==IntPtr.Zero||GetWindowThreadProcessId(fg,out pid)==0)return null;
   var h=pid==self?FindPlayWindow():fg;
   PlayTicket t;
   if(!InspectPlay(h,out t,true)||VisionUnsafe(h,t.Thread)||!PlayExposed(h)){
    status="前台受保护或不可见";return null;
   }
   var b=t.Expected;
   var crop=D.Rectangle.Intersect(F.Screen.PrimaryScreen.WorkingArea,D.Rectangle.FromLTRB(b.L,b.T,b.R,b.B));
   crop.Inflate(-3,-3);
   if(crop.Width<180||crop.Height<90||(long)crop.Width*crop.Height>36000000)return null;
   var scale=Math.Min(1.0,Math.Min(1280.0/crop.Width,960.0/crop.Height));
   int width=(int)(crop.Width*scale),height=(int)(crop.Height*scale);
   using(var raw=new D.Bitmap(crop.Width,crop.Height,D.Imaging.PixelFormat.Format24bppRgb))
   using(var thumb=new D.Bitmap(width,height,D.Imaging.PixelFormat.Format24bppRgb))
   using(var bytes=new MemoryStream()){
    using(var g=D.Graphics.FromImage(raw)){
     g.CopyFromScreen(crop.Location,D.Point.Empty,crop.Size,D.CopyPixelOperation.SourceCopy);
     if(!VisionMask(g,h,crop))return null;
    }
    using(var g=D.Graphics.FromImage(thumb)){
     g.InterpolationMode=D.Drawing2D.InterpolationMode.HighQualityBicubic;
     g.DrawImage(raw,0,0,width,height);
    }
    thumb.Save(bytes,D.Imaging.ImageFormat.Jpeg);
    if(bytes.Length>2100000||GetForegroundWindow()!=fg||!VisionUnlocked()||!PlayIdentity(h,t)||VisionUnsafe(h,t.Thread)
       ||!GetWindowRect(h,out b)||!SamePlayBox(b,t.Expected)||IsIconic(h)||!IsWindowVisible(h))return null;
    status="前台截图 "+width+" × "+height;
    return "data:image/jpeg;base64,"+Convert.ToBase64String(bytes.GetBuffer(),0,(int)bytes.Length);
   }
  }catch{status="截图不可用，转为状态感知";return null;}
 }
}