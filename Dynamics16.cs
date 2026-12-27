using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Media3D;

partial class Dragon{
 Render16 raster16;
 Matrix3D[] skin16;
 readonly Dictionary<string,int> index16=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
 int Bone16(string name){return index16[name];}
 readonly Stopwatch time16=Stopwatch.StartNew();
 double last16,clock16,oldX16,oldY16,dx16,dy16,lag16,renderCost16;
 int total16;
 Matrix3D previousHead16,previousBody16;
 readonly List<JointSpring> loose16=new List<JointSpring>();
 // Local angular springs about rest-space pivots. Each child inherits its parent's full motion.
 sealed class JointSpring{
  public int bone,parent,level,side;
  public string part;
  public Point3D pivot;
  public double omega,damping,bound;
  public Vector3D angle,velocity;
  public Point3D tip;
  public double radius;
  Matrix3D local;
  void Rotate(){
   local=Matrix3D.Identity;
   if(angle.LengthSquared>1e-10)local.RotateAt(new Quaternion(angle,angle.Length*57.295779513),pivot);
  }
  // Position-based contact on the angular DOF. Project the centre of a strand
  // along the contact normal without stretching the bone. Parent matrices
  // are rigid, so the inverse rotation is just their transpose.
  public void Contact(Matrix3D[] m,Point3D probe,Vector3D normal,double depth){
   if(depth<=.0001)return;
   Matrix3D a=m[parent];
   Vector3D n=new Vector3D(a.M11*normal.X+a.M12*normal.Y+a.M13*normal.Z,
    a.M21*normal.X+a.M22*normal.Y+a.M23*normal.Z,a.M31*normal.X+a.M32*normal.Y+a.M33*normal.Z);
   Vector3D gradient=Vector3D.CrossProduct(local.Transform(probe)-pivot,n);
   double lever=gradient.Length;
   if(lever<.015)return;
   gradient/=lever;
   angle+=gradient*Math.Min(.045,.82*depth/(lever+.012));
   velocity-=Math.Min(0,Vector3D.DotProduct(velocity,gradient))*gradient;
   if(angle.LengthSquared>bound*bound){
    Vector3D axis=angle;axis.Normalize();angle=bound*axis;
    velocity-=Math.Max(0,Vector3D.DotProduct(velocity,axis))*axis;
   }
   Rotate();m[bone]=local*a;
  }
  public void Sphere(Matrix3D[] m,Point3D probe,Point3D center,double clearance){
   Vector3D d=m[bone].Transform(probe)-center;
   if(d.LengthSquared>=clearance*clearance||d.LengthSquared<1e-10)return;
   double len=d.Length;Contact(m,probe,d/len,clearance-len);
  }
  public void Tick(double dt,Vector3D target,Matrix3D[] m){
   int count=(int)Math.Ceiling(dt*150);double h=dt/count;
   if(target.Length>bound)target*=bound/target.Length;
   for(int j=0;j<count;j++){
    velocity+=((target-angle)*(omega*omega)-velocity*(2*damping*omega))*h;
    angle+=velocity*h;
    if(angle.Length>bound){
     Vector3D n=angle;n.Normalize();angle=n*bound;
     velocity-=Math.Max(0,Vector3D.DotProduct(n,velocity))*n;
    }
   }
   Rotate();
   m[bone]=local*m[parent];
  }
 }
 void Spring16(string bone,string parent,string part,int s,int k,double px,double py,double pz,double w,double d,double cap){
  loose16.Add(new JointSpring{bone=Bone16(bone),parent=Bone16(parent),part=part,side=s,level=k,pivot=new Point3D(px,py,pz),omega=w,damping=d,bound=cap});
 }
 void Init16(){
  raster16=new Render16(Path.Combine(home,"Rig16"),288);
  skin16=new Matrix3D[raster16.Names.Length];
  for(int i=0;i<skin16.Length;i++)index16.Add(raster16.Names[i],i);
  RenderOptions.SetBitmapScalingMode(pic,BitmapScalingMode.HighQuality);
  foreach(int s in new[]{-1,1}){
   string suffix=s<0?"L":"R",chain="Hair"+suffix;
   Spring16(chain+"0","Head","hair",s,0,.48*s,.85,2.45,16,.80,.097);
   Spring16(chain+"1",chain+"0","hair",s,1,.55*s,.82,1.84,13,.71,.125);
   Spring16(chain+"2",chain+"1","hair",s,2,.69*s,.73,1.23,10,.61,.19);
   Spring16("Lock"+suffix,"Head","lock",s,0,.90*s,-.30,2.20,16,.68,.159);
  }
  Spring16("Ahoge","Head","tuft",1,0,-.096,0,3.181,19,.44,.3);
  Spring16("Tail0","Root","tail",1,0,0,.21,.692,12,.74,.245);
  Spring16("Tail1","Tail0","tail",1,1,.36,.74,.405,10,.69,.2);
  Spring16("Tail2","Tail1","tail",1,2,.86,.74,.236,9,.62,.22);
  Spring16("Tail3","Tail2","tail",1,3,1.334,.437,.338,8,.55,.26);
  // Measured in the exported mesh, X right, Y towards the back, Z up.
  foreach(var a in loose16){
   int s=a.side,k=a.level;
   if(a.part=="hair"){
    a.tip=k==0?new Point3D(.55*s,.82,1.84):k==1?new Point3D(.69*s,.73,1.23):new Point3D(.52*s,.75,.64);
    a.radius=k==2?.113:.148;
   }else if(a.part=="lock"){
    a.tip=new Point3D(.751*s,-.248,1.31);a.radius=.085;
   }else if(a.part=="tail"){
    a.tip=k==0?new Point3D(.36,.74,.405):k==1?new Point3D(.86,.74,.236):
     k==2?new Point3D(1.334,.437,.338):new Point3D(1.52,.21,.71);
    a.radius=k==0?.17:k==1?.151:k==2?.104:.075;
   }
  }
 }
 void Contact16(JointSpring a,Matrix3D root,Matrix3D head,Matrix3D inverseRoot){
  if(a.part=="tuft")return;
  int s=a.side,k=a.level;
  bool tail=a.part=="tail";
  // Project in pose space, before the next link inherits this transform.
  // The sewn-in tail root is deliberately exempt from the skirt constraint.
  if(!tail){
   a.Sphere(skin16,a.tip,root.Transform(new Point3D(0,0,1.12)),.411+a.radius);
   a.Sphere(skin16,a.tip,head.Transform(new Point3D(0,-.06,2.13)),.755+a.radius);
   if(a.part=="lock"){
    string f=s<0?"ForeL":"ForeR";
    Matrix3D arm=skin16[Bone16(f)];
    a.Sphere(skin16,a.tip,arm.Transform(new Point3D(.586*s,-.209,1.057)),.218);
    a.Sphere(skin16,a.tip,arm.Transform(new Point3D(.651*s,-.319,1.261)),.202);
    a.Sphere(skin16,a.tip,arm.Transform(new Point3D(.717*s,-.428,1.465)),.198);
   }
  }
  if((tail&&k>0)||(a.part=="hair"&&k==2)){
   // The hem is much flatter and wider than the torso.
   Point3D p=inverseRoot.Transform(skin16[a.bone].Transform(a.tip));
   double rx=.85+a.radius,ry=.67+a.radius,rz=.132+a.radius;
   Vector3D q=new Vector3D(p.X/rx,p.Y/ry,(p.Z-.54)/rz);
   if(q.LengthSquared<1){
    Vector3D n=new Vector3D(q.X/rx,q.Y/ry,q.Z/rz);
    double len=n.Length;
    if(len>.0001)a.Contact(skin16,a.tip,root.Transform(n/len),(1-q.LengthSquared)/(2*len));
   }
  }
  if(tail){
   // Hair chains have already been integrated, so the lighter tail yields
   // to their tips without a cyclic dependency on the next frame.
   for(int side=-1;side<=1;side+=2){
    Matrix3D hair=skin16[Bone16(side<0?"HairL2":"HairR2")];
    a.Sphere(skin16,a.tip,hair.Transform(new Point3D(.52*side,.75,.64)),.097+a.radius);
    if(k>=2)a.Sphere(skin16,a.tip,hair.Transform(new Point3D(1.114*side,.426,.738)),.081+a.radius);
   }
   if(k>0){
    a.Sphere(skin16,a.tip,skin16[Bone16("ShinR")].Transform(new Point3D(.212,-.054,.25)),.13+a.radius);
    a.Sphere(skin16,a.tip,skin16[Bone16("WingR")].Transform(new Point3D(1.37,-.193,.75)),.063+a.radius);
   }
   double floor=-(Ground-y)*Span16/size;
   for(int pass=0;pass<3;pass++){
    double depth=floor+a.radius-skin16[a.bone].Transform(a.tip).Z;
    if(depth<.0005)break;
    a.Contact(skin16,a.tip,new Vector3D(0,0,1),depth);
   }
  }
 }
 static double AngularRate16(Matrix3D a,Matrix3D b,double dt){
  return Math.Atan2(a.M11*b.M12-b.M11*a.M12,a.M11*b.M11+a.M12*b.M12)/dt;
 }
 void Dynamics16(double dt,bool reset){
  var head=skin16[Bone16("Head")];var body=skin16[Bone16("Root")];
  if(reset||Math.Abs(x-oldX16)+Math.Abs(y-oldY16)>size*.65){
   oldX16=x;oldY16=y;dx16=dy16=0;previousHead16=head;previousBody16=body;
   foreach(var a in loose16)a.velocity=new Vector3D();
  }
  var inv=body;inv.Invert();
  double vx0=Clamp((x-oldX16)/(size*dt),-5,5),vy0=Clamp((y-oldY16)/(size*dt),-5,5);
  double f=1-Math.Exp(-12*dt);
  double ax=Clamp(f*(vx0-dx16)/dt,-16,16),ay=Clamp(f*(vy0-dy16)/dt,-16,16);
  dx16+=f*(vx0-dx16);dy16+=f*(vy0-dy16);oldX16=x;oldY16=y;
  double turn=Clamp(AngularRate16(previousHead16,head,dt),-4,4);
  double rootTurn=Clamp(AngularRate16(previousBody16,body,dt),-4,4);
  previousHead16=head;previousBody16=body;
  double drift=dx16*.038+ax*.0032;
  foreach(var spring in loose16){
   int s=spring.side,k=spring.level;
   double wave=Math.Sin(clock16*2.45-.78*k+.45*s);
   Vector3D target;
   if(spring.part=="tail"){
    double ground=Clamp((Ground-y)/size,0,1);
    double sway=.114*Math.Sin(clock16*2.85-.73*k)+.035*Math.Sin(clock16*4.1-k);
    target=new Vector3D(.047*wave+dy16*.013,
     -.041-.049*wave+Clamp(.018*dy16+.003*ay,-.09,.038+.055*ground),
     sway-rootTurn*.039+drift*.52);
   }else if(spring.part=="tuft"){
    target=new Vector3D(.025*wave-.025*dy16,-drift*1.5+.033*wave,-turn*.081);
   }else{
    double amp=spring.part=="lock"?1.04:.51+.19*k;
    target=new Vector3D((.014*wave+dy16*.019+ay*.0017)*amp,
       (drift+.016*wave-s*Math.Max(0,-dy16)*.019-head.M13*.24)*amp,
       (-turn*.045+.012*wave)*amp);
   }
   spring.Tick(dt,target,skin16);
   Contact16(spring,body,head,inv);
  }
 }
 void RenderBody16(int animation){
  double now=time16.Elapsed.TotalSeconds;
  bool reset=last16<=0||now-last16>.38;
  double dt=reset?1.0/30:Clamp(now-last16,.004,.085);
  last16=now;clock16+=dt;
  for(int i=0;i<skin16.Length;i++)skin16[i]=Matrix3D.Identity;
  Pose16(animation,dt,skin16);
  Dynamics16(dt,reset);
  Squash22();
  raster16.Blink=Clamp(Lid16,0,1);
  raster16.Peek21=peek21*.83*faintDirection21;
  raster16.Floor21=S16((faint21-.01)/.58);
  pic.RenderTransform=Transform.Identity;
  pic.Source=raster16.Draw(skin16);
  double cost=(time16.Elapsed.TotalSeconds-now)*1000;
  renderCost16+=cost;total16++;
  if(FieldRun&&now-lag16>=4){
   Field("mesh frames="+total16+" avgMs="+(renderCost16/total16).ToString("F1")+" anim="+animation+" boneCount="+skin16.Length+" x="+(int)x+" y="+(int)y);
   lag16=now;
  }
 }
}
