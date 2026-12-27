using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

// CPU skinning, orthographic projection, per-fragment face ink and a supersampled
// depth buffer. The sprite surface is only the destination of this renderer.
sealed class Render16 {
 public string[] Names { get; private set; }
 public double Blink=1,Peek21,Floor21;
 // Occupied height in texture coordinates, including antialiased wing tips.
 public double Top22 {get;private set;}
 public double Bottom17 {get;private set;}
 public int TriangleCount { get { return indices.Length/3; } }
 public int VertexCount { get { return bind.Length; } }
 struct Vertex {
  public float x,y,z,nx,ny,nz,w; public int a,b,ramp;
 }
 struct Screen {
  public float x,y,z,light;
 }
 struct Joint {
  public float xx,xy,xz,yx,yy,yz,zx,zy,zz,x,y,z;
  public float nxx,nxy,nxz,nyx,nyy,nyz,nzx,nzy,nzz;
  public void Set(Matrix3D m){
   xx=(float)m.M11;xy=(float)m.M21;xz=(float)m.M31;x=(float)m.OffsetX;
   yx=(float)m.M12;yy=(float)m.M22;yz=(float)m.M32;y=(float)m.OffsetY;
   zx=(float)m.M13;zy=(float)m.M23;zz=(float)m.M33;z=(float)m.OffsetZ;
   // Inverse transpose, including non-uniform joint stretches in the IK chain.
   nxx=yy*zz-yz*zy;nxy=yz*zx-yx*zz;nxz=yx*zy-yy*zx;
   nyx=xz*zy-xy*zz;nyy=xx*zz-xz*zx;nyz=xy*zx-xx*zy;
   nzx=xy*yz-xz*yy;nzy=xz*yx-xx*yz;nzz=xx*yy-xy*yx;
   float det=xx*nxx+xy*nxy+xz*nxz;
   float inv=Math.Abs(det)>1e-8f?1f/det:0;
   nxx*=inv;nxy*=inv;nxz*=inv;nyx*=inv;nyy*=inv;nyz*=inv;nzx*=inv;nzy*=inv;nzz*=inv;
  }
 }
 const int Face=0x01FFC3A1;
 const float C=.995328f,S=.096546f;
 readonly Vertex[] bind;
 readonly Joint[] joint;
 readonly Screen[] screen;
 readonly int[] indices,rgb,color,output;
 readonly float[] depth;
 readonly int width,n;
 readonly float scale;
 readonly int faceRamp,inkRamp,eyeRamp;
 readonly WriteableBitmap surface;
 readonly Int32Rect bounds;
 struct Eye{
  public float open,outer,inner;
  public void Set(double value){
   open=(float)Math.Max(0,Math.Min(1,value));
   outer=1/(.016f+.116f*open);inner=1/Math.Max(.00001f,.096f*open);
  }
 }
 Eye left21,right21;
 static int Byte(double c){return c>=255?255:c<0?0:(int)c;}
 static int Ramp(Dictionary<int,int> materials,List<int> values,int code){
  int id;
  if(materials.TryGetValue(code,out id))return id;
  id=values.Count;materials.Add(code,id);
  double r=(code>>16)&255,g=(code>>8)&255,b=code&255;
  for(int i=0;i<256;i++){
   double f=.59+.41*(i/255.0);
   double cool=Math.Max(0,.91-f)*25;
   double shine=Math.Max(0,f-.93)*100;
   double sat=code==Face?.14:(r>100?.21:.015),neutral=(r*.30+g*.60+b*.1)*sat;
   int rd=Byte(f*(r*(1-sat)+neutral)+cool*.67+shine),gn=Byte(f*(g*(1-sat)+neutral)+cool*.94+shine),bl=Byte(f*(b*(1-sat)+neutral)+cool*2.8+shine);
   values.Add(unchecked((int)0xff000000)|(rd<<16)|(gn<<8)|bl);
  }
  return id;
 }
 public Render16(string folder,int width){
  if(width<64||width>1024)throw new ArgumentOutOfRangeException("width");
  this.width=width;n=width*2;scale=n/4.53f;
  depth=new float[n*n];color=new int[n*n];output=new int[width*width];
  var palette=new Dictionary<int,int>();var ramps=new List<int>();
  faceRamp=Ramp(palette,ramps,Face);
  inkRamp=Ramp(palette,ramps,0x502635);
  eyeRamp=Ramp(palette,ramps,0xfff3f4);
  using(var f=new BinaryReader(File.OpenRead(Path.Combine(folder,"dragon.bin")))){
   int bone=f.ReadInt32(),count=f.ReadInt32(),tri=f.ReadInt32();
   if(bone<=0||bone>2048||count<=0||count>500000||tri<=0||tri>1000000)throw new InvalidDataException("Rig16 header");
   Names=new string[bone];joint=new Joint[bone];
   bind=new Vertex[count];screen=new Screen[count];indices=new int[tri*3];
   for(int i=0;i<bone;i++){
    int len=f.ReadInt32();if(len<1||len>512)throw new InvalidDataException("Rig16 joint");
    Names[i]=Encoding.UTF8.GetString(f.ReadBytes(len));
   }
   for(int i=0;i<count;i++){
    Vertex v;
    v.x=f.ReadSingle();v.y=f.ReadSingle();v.z=f.ReadSingle();
    v.nx=f.ReadSingle();v.ny=f.ReadSingle();v.nz=f.ReadSingle();
    v.ramp=Ramp(palette,ramps,f.ReadInt32());v.a=f.ReadInt32();v.b=f.ReadInt32();v.w=f.ReadSingle();
    if((uint)v.a>=bone||(uint)v.b>=bone||!(v.w>=0&&v.w<=1))throw new InvalidDataException("Rig16 weights");
    bind[i]=v;
   }
   for(int i=0;i<indices.Length;i++){
    int k=f.ReadInt32();if((uint)k>=count)throw new InvalidDataException("Rig16 index");
    indices[i]=k;
   }
  }
  rgb=ramps.ToArray();
  surface=new WriteableBitmap(width,width,96,96,PixelFormats.Pbgra32,null);
  bounds=new Int32Rect(0,0,width,width);
 }
 void Project(){
  float centre=(n-1)*.5f;
  for(int i=0;i<bind.Length;i++){
   Vertex v=bind[i];Joint a=joint[v.a];
   float x=a.xx*v.x+a.xy*v.y+a.xz*v.z+a.x,y=a.yx*v.x+a.yy*v.y+a.yz*v.z+a.y,z=a.zx*v.x+a.zy*v.y+a.zz*v.z+a.z;
   float nx=a.nxx*v.nx+a.nxy*v.ny+a.nxz*v.nz,ny=a.nyx*v.nx+a.nyy*v.ny+a.nyz*v.nz,nz=a.nzx*v.nx+a.nzy*v.ny+a.nzz*v.nz;
   if(v.a!=v.b&&v.w!=1){
    Joint b=joint[v.b];float t=1-v.w;
    x+=(b.xx*v.x+b.xy*v.y+b.xz*v.z+b.x-x)*t;
    y+=(b.yx*v.x+b.yy*v.y+b.yz*v.z+b.y-y)*t;
    z+=(b.zx*v.x+b.zy*v.y+b.zz*v.z+b.z-z)*t;
    nx+=(b.nxx*v.nx+b.nxy*v.ny+b.nxz*v.nz-nx)*t;
    ny+=(b.nyx*v.nx+b.nyy*v.ny+b.nyz*v.nz-ny)*t;
    nz+=(b.nzx*v.nx+b.nzy*v.ny+b.nzz*v.nz-nz)*t;
   }
   z-=1.919f;
   float norm=1f/(float)Math.Sqrt(nx*nx+ny*ny+nz*nz+1e-12f);
   nx*=norm;ny*=norm;nz*=norm;
   float key=-.504f*nx-.639f*ny+.581f*nz;
   float fill=.616f*nx-.717f*ny+.325f*nz;
   float rim=1-Math.Abs(ny*C-nz*S);
   float light=87+36*nz+104*Math.Max(0,key)+51*Math.Max(0,fill)+44*rim*rim;
   screen[i].x=centre+scale*x;screen[i].y=centre-scale*(C*z+S*y);
   screen[i].z=10-C*y+S*z;screen[i].light=Math.Min(255,light);
  }
 }
 // Evaluate the V08 Blink node directly on undeformed face coordinates.
 int FaceMaterial(float x,float y,float z){
  if(y>-.35f)return faceRamp;
  float u=Math.Abs(x)-.382f,v=z-2.065f+.126f*u;
  if(u<-.218f||u>.265f||v<-.136f||v>.136f)return faceRamp;
  Eye eye=x<0?left21:right21;
  float openness=eye.open,outerScale=eye.outer,insideScale=eye.inner;
  if(Math.Abs(u-.208f)<.055f&&Math.Abs(v-.07f*openness-.37f*(u-.191f))<.014f)return inkRamp;
  double au=Math.Abs(u);
  if(Math.Pow(au/.217,2.36)+Math.Pow(Math.Abs(v-.002f)*outerScale,2.34)>=1)return faceRamp;
  if(openness>.2f&&Math.Pow(au/.186,2.36)+Math.Pow(Math.Abs(v+.009f)*insideScale,2.34)<1)return eyeRamp;
  return inkRamp;
 }
 void Raster(){
  Array.Clear(depth,0,depth.Length);
  for(int k=0;k<indices.Length;k+=3){
   int ia=indices[k],ib=indices[k+1],ic=indices[k+2];
   Screen a=screen[ia],b=screen[ib],c=screen[ic];
   float ux=b.x-a.x,uy=b.y-a.y,vx=c.x-a.x,vy=c.y-a.y;
   float det=ux*vy-uy*vx;
   if(Math.Abs(det)<.00001f)continue;
   int l=(int)Math.Ceiling(Math.Min(a.x,Math.Min(b.x,c.x)));
   int r=(int)Math.Floor(Math.Max(a.x,Math.Max(b.x,c.x)));
   int top=(int)Math.Ceiling(Math.Min(a.y,Math.Min(b.y,c.y)));
   int bottom=(int)Math.Floor(Math.Max(a.y,Math.Max(b.y,c.y)));
   if(l<0)l=0;if(top<0)top=0;if(r>=n)r=n-1;if(bottom>=n)bottom=n-1;
   if(r<l||bottom<top)continue;
   float inv=1/det,ub=vy*inv,uc=-uy*inv,vb=-vx*inv,vc=ux*inv;
   float b0=(l-a.x)*ub+(top-a.y)*vb,c0=(l-a.x)*uc+(top-a.y)*vc;
   int material=bind[ia].ramp;
   for(int row=top;row<=bottom;row++,b0+=vb,c0+=vc){
    float u=b0,v=c0;
    for(int i=row*n+l,last=row*n+r;i<=last;i++,u+=ub,v+=uc){
     if(u<-.00005f||v<-.00005f||u+v>1.00005f)continue;
     float z=a.z+u*(b.z-a.z)+v*(c.z-a.z);
     if(depth[i]>=z)continue;
     depth[i]=z;
     int slot=material;
     if(slot==faceRamp){
      float w=1-u-v;
      slot=FaceMaterial(bind[ia].x*w+bind[ib].x*u+bind[ic].x*v,bind[ia].y*w+bind[ib].y*u+bind[ic].y*v,bind[ia].z*w+bind[ib].z*u+bind[ic].z*v);
     }
     int lit=(int)(a.light+u*(b.light-a.light)+v*(c.light-a.light));
     color[i]=rgb[slot+(lit>255?255:lit)];
    }
   }
  }
 }
 // Screen-space contact shadows. Opposing depth samples reject simple slopes
 // and only darken creases, especially bangs, bangs-to-face and the dress layers.
 float Contact(int at, int offset,float centre){
  float a=depth[at+offset]-centre,b=depth[at-offset]-centre;
  if(a<-.65f||b<-.65f||a>1.2f||b>1.2f)return 0;
  float sum=a+b-.012f;
  return sum<=0?0:sum>.16f?.16f:sum;
 }
 void Resolve(){
  int r=Math.Max(2,(int)(scale*.083f)),q=Math.Max(1,(int)(scale*.045f)),pad=r*n;
  int bottom=0,top=width;
  for(int y=0,p=0;y<width;y++){
   for(int x=0,i=2*y*n;x<width;x++,i+=2,p++){
    int a=depth[i]==0?0:color[i],b=depth[i+1]==0?0:color[i+1];
    int c=depth[i+n]==0?0:color[i+n],d=depth[i+n+1]==0?0:color[i+n+1];
    if((a|b|c|d)==0){output[p]=0;continue;}
    if(bottom==0)top=y;
    bottom=y+1;
    int rb=(((a&0xff00ff)+(b&0xff00ff)+(c&0xff00ff)+(d&0xff00ff)+0x20002)>>2)&0xff00ff;
    int green=(((a&0xff00)+(b&0xff00)+(c&0xff00)+(d&0xff00)+0x200)>>2)&0xff00;
    int alpha=(int)(((uint)a>>24)+((uint)b>>24)+((uint)c>>24)+((uint)d>>24)+2)>>2;
    if(alpha==255&&x>r&&x<width-r&&y>r&&y<width-r){
     float z=depth[i];
     float occlusion=Contact(i,r,z)+Contact(i,pad,z)+Contact(i,q*(n+1),z)+Contact(i,q*(n-1),z);
     int shade=256-(int)(occlusion*75);
     rb=((rb*shade)>>8)&0xff00ff;green=((green*shade)>>8)&0xff00;
    }
    output[p]=(alpha<<24)|rb|green;
   }
  }
  Top22=(double)top/width;
  Bottom17=(double)bottom/width;
 }
 public BitmapSource Draw(Matrix3D[] skin){
  if(skin==null||skin.Length!=joint.Length)throw new ArgumentException("Rig16 joint count");
  for(int i=0;i<joint.Length;i++)joint[i].Set(skin[i]);
  left21.Set(Blink+Math.Max(0,Peek21));right21.Set(Blink+Math.Max(0,-Peek21));
  Project();
  if(Floor21>0){
   // Rest on the actual lowest projected point even when lying sideways.
   float lowest=0;
   for(int i=0;i<screen.Length;i++)lowest=Math.Max(lowest,screen[i].y);
   float shift=(float)((.923*n-lowest)*Floor21);
   for(int i=0;i<screen.Length;i++)screen[i].y+=shift;
  }
  Raster();Resolve();
  surface.WritePixels(bounds,output,width*4,0);return surface;
 }
}

