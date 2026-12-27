using System;
using M16 = System.Windows.Media.Media3D.Matrix3D;
using Q16 = System.Windows.Media.Media3D.Quaternion;
using V16 = System.Windows.Media.Media3D.Vector3D;
using P16 = System.Windows.Media.Media3D.Point3D;

// Bind points use Blender's original world axes. The renderer applies each
// skinning matrix to bind-space vertices, including the parent transform once.
partial class Dragon {
 const double Span16=4.53, Deg16=180.0/Math.PI, Tau16=2*Math.PI;
 static readonly V16 Axis16X=new V16(1,0,0),Axis16Y=new V16(0,1,0),Axis16Z=new V16(0,0,1);
 static readonly string[] Parts16={"Root","Head","Mouth","UpperL","ForeL","HandL","ThighL","ShinL","FootL","WingL","UpperR","ForeR","HandR","ThighR","ShinR","FootR","WingR"};
 readonly int[] joints16=new int[Parts16.Length];
 bool poseReady16;
 double Lid16=1;
 double sec16,priorX16,priorY16,tilt16,lean16,clockStep16,gaze16;
 double walk16,fly16,nap16,speak16,grip16,grabSign16,effort16,cling16,lift16;
 double blinkAt16=2.65;
 int blinkNumber16;
 static V16 Point16(M16 m,V16 p){return (V16)m.Transform((P16)p);}
 static V16 Lerp16(V16 a,V16 b,double w){return a+(b-a)*w;}
 static double S16(double f){f=Clamp(f,0,1);return f*f*(3-2*f);}
 static double Smoother16(double f){f=Clamp(f,0,1);return f*f*f*(10+f*(-15+6*f));}
 static double Wrap16(double t){return t-Math.Floor(t);}
 static double Follow16(double a,double b,double dt,double speed){return b+(a-b)*Math.Exp(-dt*speed);}
 static M16 Joint16(V16 pivot,V16 destination,double x,double y,double z){
  M16 m=M16.Identity;
  m.Translate(-pivot);
  m.Rotate(new Q16(Axis16X,x*Deg16));m.Rotate(new Q16(Axis16Y,y*Deg16));m.Rotate(new Q16(Axis16Z,z*Deg16));
  m.Translate(destination);return m;
 }
 // Two-bone IK with a projected pole target and a soft reach limit. Near
 // full extension lengthen only along the bone axis; the skin keeps its width.
 static V16 Bend16(V16 from,V16 end,V16 pole,double a,double b){
  V16 d=end-from;double len=Math.Max(.00001,d.Length);d/=len;
  V16 bend=pole-d*V16.DotProduct(d,pole);
  if(bend.LengthSquared<.000001)bend=V16.CrossProduct(d,Math.Abs(d.Y)<.8?Axis16Y:Axis16Z);
  if(bend.LengthSquared<.000001)return from+pole*a;
  bend.Normalize();
  double soft=(a+b)*.093;
  double extension=len-(a+b-soft);
  if(extension>0){
   double reach=a+b-soft*Math.Exp(-extension/soft);
   double stretch=len/reach;a*=stretch;b*=stretch;
  }
  double along=Clamp((len*len+a*a-b*b)/(2*len),-a,a);
  return from+d*along+bend*Math.Sqrt(Math.Max(0,a*a-along*along));
 }
 static M16 Segment16(V16 start,V16 end,V16 toStart,V16 toEnd){
  V16 orig=end-start,now=toEnd-toStart;
  double l0=orig.Length,l1=now.Length;
  if(l0<.00001||l1<.00001)return Joint16(start,toStart,0,0,0);
  orig/=l0;now/=l1;
  double x=orig.X,y=orig.Y,z=orig.Z,w=l1/l0-1;
  M16 m=new M16(1+w*x*x,w*x*y,w*x*z,0,w*y*x,1+w*y*y,w*y*z,0,w*z*x,w*z*y,1+w*z*z,0,0,0,0,1);
  V16 axis=V16.CrossProduct(orig,now);
  double cos=Clamp(V16.DotProduct(orig,now),-1,1);
  if(axis.LengthSquared>.0000001)m.Rotate(new Q16(axis,Math.Acos(cos)*Deg16));
  else if(cos<0)m.Rotate(new Q16(V16.CrossProduct(orig,Math.Abs(x)<.8?Axis16X:Axis16Z),180));
  m.Translate(toStart-m.Transform(start));
  return m;
 }
 void Put16(M16[] pose,int index,M16 transform){
  int i=joints16[index];if(i>=0&&i<pose.Length)pose[i]=transform;
 }
 void Chain16(M16[] pose,int index,V16 a,V16 b,V16 c,V16 start,V16 target,V16 pole){
  V16 middle=Bend16(start,target,pole,(a-b).Length,(b-c).Length);
  Put16(pose,index,Segment16(a,b,start,middle));
  Put16(pose,index+1,Segment16(b,c,middle,target));
 }
 // The desktop trajectory eases at entry and exit. Reconstruct continuous
 // travel rather than counting animation frames; window motion cancels out.
 double Travel16(AcrobatRun a,int j){
  double u=Clamp((j-5.0)/Math.Max(1,a.length-24),0,1);
  const double r=.09;
  double f=u<r?u*u/(2*r):u>1-r?1-r-(1-u)*(1-u)/(2*r):u-r*.5;
  // Slow at each hand transfer, then accelerate as the planted arm pulls.
  // Preserve the exact last partial step as well as the start and end ramps.
  double progress=f/(1-r),stride=size*.19;
  double cycles=a.rise/stride;
  double pulse=Math.Sin(2*Tau16*cycles*progress)-progress*Math.Sin(2*Tau16*cycles);
  return a.rise*progress-.039*stride*pulse;
 }
 void Pose16(int animation,double dt,M16[] pose){
  if(!poseReady16){
   for(int i=0;i<Parts16.Length;i++)joints16[i]=Bone16(Parts16[i]);
   poseReady16=true;priorX16=x;priorY16=y;
  }
  dt=Clamp(dt,.001,.09);
  sec16+=dt;
  double dx=(x-priorX16)*Span16/size,dz=(priorY16-y)*Span16/size;
  priorX16=x;priorY16=y;
  double speed=Clamp(dx/dt,-10,10);
  tilt16=Follow16(tilt16,speed,dt,9);
  lean16=Follow16(lean16,Clamp(dz/dt,-12,12),dt,8);
  gaze16=Follow16(gaze16,watching?Clamp(headLean/6,-1,1):0,dt,12);
  // Action weights, rather than discrete pose swaps. A deliberate contact
  // key reaches exactly 1 so that interpolation cannot drag a fixed palm.
  bool grip=ac!=null&&!ac.returning&&ac.grip&&animation>=5;
  int j=ac==null?0:ac.tick-ac.entry;
  if(grip){
   grabSign16=Facing(ac);
   grip16=animation==8?Smoother16(ac.index/11.0):1;
  }else grip16=Follow16(grip16,0,dt,16);
  double free=1-grip16;
  walk16=Follow16(walk16,animation==1?1:0,dt,17);
  fly16=Follow16(fly16,animation==2?1:0,dt,12);
  nap16=Follow16(nap16,animation==3?1:0,dt,6);
  speak16=Follow16(speak16,animation==4?1:0,dt,13);
  if(animation==1)clockStep16=Wrap16(clockStep16+Clamp(dx,-.23,.23)/.94);
  bool climb=grip&&ac.action=="climb";
  if(climb){
   lift16=Travel16(ac,j)/(.19*size);
   cling16=S16((j-1)/4.0)*S16((ac.length-j-3)/15.0);
  }else cling16=Follow16(cling16,0,dt,16);
  double pull=0;
  if(grip&&ac.action=="haul")pull=Math.Sin(Math.PI*Clamp((j-4)/62.0,0,1));
  if(grip&&ac.action=="nudge")pull=-Math.Sin(Math.PI*Clamp((j-5)/30.0,0,1));
  effort16=Follow16(effort16,pull,dt,16);
  double a=sec16*2.85,breathe=Math.Sin(a),step=Tau16*clockStep16;
  double air=fly16*free,run=walk16*free,sleep=nap16*free,talk=speak16*free;
  // A bed rider can slide and bank independently of the two fixed contact points.
  // Keep recovery and impact timing independent of the rate of the desktop timer.
  double rider=S16(grip31),alarm=S16(panic31),sliding=S16(slip31);
  double side31=dir31<0?-1:1,age31=Clamp(1-hit31,0,1);
  double recoil=hit31>0?Math.Sin(Math.PI*age31):0,tumble=S16(age31);
  double flutter31=clock31*28.4+.52*Math.Sin(clock31*8.9);
  double thrash=Math.Sin(clock31*13.1),shake=Math.Sin(clock31*17.7);
  double startled=Math.Max(alarm,recoil);
  sleep*=1-Math.Max(startled,rider);
  double beat=Math.Sin(15.2*sec16),phaseClimb=Tau16*lift16;
  double hold=grip16,side=grabSign16,effort=effort16*hold;
  double approach=Clamp(tilt16*.095,-.52,.52);
  double roll=phase==8&&!Acting?Tau16*EaseAct(age/74.0):0;
  roll+=roll19+faintDirection21*(faint21*1.54+flop21-.092*squeeze21);
  if(phase==11&&!Acting)roll=Math.PI*S16(age/38.0)*S16((limit-age)/38.0);
  if(hit31>0)roll+=side31*Tau16*tumble;
  double sneeze=phase==14&&!Acting?Math.Sin(Math.PI*Clamp((age-34)/18.0,0,1)):0;
  double panic=Clamp(panic17,0,1);
  double flutter=Math.Sin(flap17),scramble=Math.Sin(flap17*.52);
  // The far hand releases first. Contact weight, unlike the climbing clock,
  // can still change during a slip, when the feet lose their purchase.
  double release=S16((panic-.08)/.74);
  double work=hold*cling16*(1-release);
  double sway=Math.Sin(phaseClimb-.16)*work;
  double load=Math.Sin(2*phaseClimb-.32)*work;
  double shift=free*(run*.042*Math.Sin(step)+.015*Math.Sin(.6*a))
    +hold*side*(-.075-.047*sway-.032*work-.036*load)+side*.068*effort
    +side*panic*(.105+.04*scramble);
  double bob=free*(.009+.012*breathe+.028*run*Math.Abs(Math.Sin(step))+.043*air*beat-.062*sleep)
    +hold*.009*breathe-.025*effort-.047*load+.041*panic*flutter;
  double yaw=free*((.8*run+.54*air)*approach+.045*Math.Sin(.44*a)+.09*gaze16)
    -side*(1.07*hold+.07*effort+.164*work+.124*sway-.94*panic);
  double bank=free*(.016*Math.Sin(.86*a)+.023*run*Math.Sin(step)+air*approach*.29)
    +side*(.068*sway-.028*work+panic*(.086+.114*scramble));
  shift+=rider*(.034*thrash-.047*side31*sliding);
  bob+=rider*(.032*shake-.048*sliding)-.088*recoil;
  yaw+=rider*(.094*thrash-.08*side31*sliding)+recoil*side31*.27;
  bank+=rider*(.083*thrash-side31*.128*sliding);
  V16 pivot=new V16(0,0,1.46),neck=new V16(0,0,1.48);
  double squat=.161*hold*(1-release);
  bob-=.11*squeeze21;
  M16 root=Joint16(pivot,pivot+new V16(shift,0,bob),-.055*air+.10*sneeze-.051*work+.039*load+.067*panic-squat,bank,yaw);
  M16 head=Joint16(neck,neck,
    free*(.035*Math.Cos(a)+.137*sleep+.144*sneeze-.008*air*lean16)-.048*hold+.105*effort-.108*work+.041*load+.084*panic*scramble+squat,
    free*(.048*Math.Sin(.72*a)+.096*sleep+.083*gaze16+.032*talk*Math.Sin(7*sec16))+side*(-.058*hold+.07*effort-.039*sway-.113*panic),
    free*(.062*Math.Sin(.53*a)+.176*gaze16)-yaw*.34+side*(hold*.21-.057*work-.16*panic));
  double tilt21=.14*faint21-.195*lift21-.116*peek21;
  if(startled>0)head.Append(Joint16(neck,neck,
    -.094*alarm+.045*shake*alarm+.213*recoil,
    -.08*alarm*thrash+.098*side31*recoil,
    alarm*(.20*Math.Sin(clock31*8.4)-.17*side31*sliding)));
  if(tilt21!=0)head.Append(Joint16(neck,neck,.54*tilt21,faintDirection21*tilt21,0));
  head.Append(root);
  // Lean back into the display while the hands keep their wall targets.
  if(ac!=null&&ac.inside&&hold>0){
   double look=side*hold*(1-release);
   var baseNeck=Point16(root,neck);
   head.Append(Joint16(baseNeck,baseNeck,0,.154*look,.325*look));
  }
  double glance=look19;
  if(ac!=null&&ac.saveFace>0){
   double u=1-ac.saveFace/49.0;
   glance+=.51*Math.Sin(u*2*Math.PI)*Math.Sin(u*Math.PI)*1.42;
  }
  if(glance!=0){var n=Point16(root,neck);head.Append(Joint16(n,n,0,-.16*glance,glance));}
  Put16(pose,0,root);Put16(pose,1,head);
  double mouthOpen=(.931+.063*Math.Sin(a*2)+talk*.18*Math.Sin(14*sec16)+.087*effort+.19*sneeze+.31*panic-.105*load)*(1-.68*sleep);
  mouthOpen*=1-.52*faint21+.20*peek21;
  mouthOpen+=startled*(.30+.064*shake);
  var mouth=M16.Identity;mouth.ScaleAt(new V16(1,1,Clamp(mouthOpen,.26,1.24)),new P16(0,-.83,1.858));mouth.Append(head);
  Put16(pose,2,mouth);
  if(sec16-blinkAt16>.215){blinkNumber16++;blinkAt16=sec16+3.42+.86*Math.Cos(blinkNumber16*2.23);}
  double lid=1-S16((sec16-blinkAt16)/.078)*S16((blinkAt16+.21-sec16)/.112);
  Lid16=Clamp((lid+(1-lid)*panic)*(1-sleep)*(1-.89*sneeze)*(1-.18*Math.Abs(effort)-.16*Math.Max(0,load)),0,1);
  Lid16*=1-S16((faint21-.05)/.6);
  Lid16+=(1-Lid16)*alarm;
  if(hit31>0)Lid16*=S16((age31-.075)/.14);
  for(int s=-1;s<=1;s+=2){
   int id=s<0?3:10;
   double local=s*side;
   double wingPulse=air*beat+run*.29*Math.Sin(step)+talk*.17*Math.Sin(sec16*10);
   V16 hinge=new V16(.318*s,.225,1.142);
   // A leading sweep and a lagging feather angle give the edge of the
   // membrane an oval path. Offset the wings on a startled recovery.
   double flap=Math.Sin(flap17+.18*local);
   double sweep31=flutter31+.18*s*side31+.17*s*sliding;
   double gust=alarm*(.7+.3*rider);
   M16 wing=Joint16(hinge,hinge+new V16(.08*s*rider,0,.18*rider),.035*breathe+.18*panic*Math.Cos(flap17)+.21*gust*Math.Cos(sweep31),
    -s*(.24*wingPulse*(1-gust)+.087*sway+panic*(.63*flap+.106)
       +gust*(.76*Math.Sin(sweep31)+.34)+recoil*.23),
    s*(.077*Math.Sin(.8*a)+.33*wingPulse+.16*hold+.10*effort+.34*sleep+.34*faint21
      +panic*(-.095+.27*Math.Cos(flap17+.18*local))
      +gust*(.238*Math.Cos(sweep31)-.21)+recoil*.53));
   wing.Append(root);Put16(pose,id+6,wing);
   // An arm target lives in body space while free and in the contact frame
   // while climbing. Bend toward the elbow pole after blending these goals.
   V16 shoulder=new V16(.287*s,0,1.236),elbow=new V16(.586*s,-.209,1.057),palm=new V16(.717*s,-.428,1.465);
   double brace=local*sway;
   var armStart=Point16(root,shoulder+new V16(0,-.111*hold-.044*brace,.054*brace+.023*load));
   double gesture=run*s*Math.Sin(step)+.29*air*beat;
   V16 handFree=Point16(root,new V16(
    s*(.704+.027*breathe+.057*talk-.215*sleep-.12*run),
    -.428-.132*gesture+.076*sleep,
    1.412+.044*breathe+.087*talk*Math.Sin(9*sec16+s)+.073*gesture-.405*sleep-.283*run-.122*air));
   if(reach19>0)handFree=Lerp16(handFree,Point16(root,new V16(.23*s,-.68,1.59+.06*Math.Cos(6*sec16))),reach19);
   if(faint21>0||lift21>0){
    // Top paw folds across the chest. Lower arm braces against the floor.
    bool upper=s*faintDirection21<0;
    var curled=upper?new V16(.18*s,-.705,1.27+.14*peek21):new V16(.67*s,-.28,1.02);
    handFree=Lerp16(handFree,Point16(root,curled),faint21);
    if(!upper)handFree=Lerp16(handFree,Point16(root,new V16(.835*s,-.32,1.06)),lift21);
   }
   double u=Wrap16(lift16+(local>0?1:13)/24.0);
   double returnPhase=Clamp((24*u-14)/10,0,1);
   double recover=Math.Pow(Math.Sin(Math.PI*returnPhase),2)*cling16;
   double lift=.19*Span16*(7.0/24-u+Smoother16(returnPhase));
   // Lock the forward pad of the hand, not the wrist, to the actual edge.
   // Include the camera's small downward tilt when changing depth or height.
   const double wall=.165*Span16,viewCos=.995328,viewTan=.096546/viewCos;
   double letGo=local>0?S16((panic-.22)/.69):S16(panic/.61);
   double wristY=side*((local>0?-1.12:-.42)+.45*recover+.42*letGo*scramble);
   double wristX=.18*recover+.18*letGo*flutter,wristZ=-.14*s;
   var pad=Joint16(new V16(),new V16(),wristX,wristY,wristZ).Transform(new V16(.076*s,-.012,.098));
   double hy=(local>0?-.71:-.389)-.16*recover;
   double hz=1.418+(lift*cling16+.19*Span16*.25*local*(1-cling16)
     +Clamp(slip17/size*Span16,0,.19)*(1-letGo))/viewCos-viewTan*(hy+.6);
   var handWall=new V16(side*(-wall+.348*recover),hy,hz)-pad;
   var clutch=new V16(side*(-.215+.371*local+.181*local*scramble),local>0?-.737:-.543,
     1.57+.226*local*Math.Cos(flap17*.52));
   handWall=Lerp16(handWall,clutch,letGo);
   var hand=Lerp16(handFree,handWall,hold);
   // Trailing wrist peels first. Pin the other wrist in screen space, allowing
   // the forearm to reach around the cushion without dragging the whole torso.
   double peel31=s*side31<0?S16((sliding-.04)/.63):S16((sliding-.69)/.31);
   double plant31=rider*(1-peel31);
   double wave31=clock31*16.7+s*1.28;
   var reach31=Point16(root,new V16(s*(.759+.12*Math.Cos(wave31)),-.393,
       1.49+.32*Math.Sin(wave31)+.1*recoil));
   hand=Lerp16(hand,reach31,startled);
   if(plant31>0){
    double unit=Span16/size;
    var hook=new V16(.585*s-bedOffset31.X*unit,-.604,
     1.919-(.202*Span16-bedOffset31.Y*unit)/viewCos+.604*viewTan);
    V16 arm=hook-armStart;
    if(arm.Length>.94)hook=armStart+arm*(.94/arm.Length);
    hand=Lerp16(hand,hook,plant31);
   }
   V16 pole=root.Transform(new V16(s*.50,-.39,-.92));
   pole=Lerp16(pole,new V16(.34*side,local>0?-.53:.19,-1),hold);
   pole=Lerp16(pole,new V16(.91*s,.08,-.54),plant31);
   Chain16(pose,id,shoulder,elbow,palm,armStart,hand,pole);
   M16 wrist=Joint16(palm,hand,hold*wristX+plant31*.86,
     (free*s*(.11+.42*run+sleep*.95+.17*air)+hold*wristY)*(1-plant31)-.38*s*plant31,
     (free*yaw+wristZ*hold)*(1-plant31)-.19*s*plant31);
   Put16(pose,id+2,wrist);
   // During stance, travelling +dx in desktop space is cancelled by -dx
   // in model space. Lift the returning foot over the floor on the swing.
   double stride=Wrap16(clockStep16+(s>0?.5:0));
   double swing=Clamp((stride-.50)*2,0,1);
   double travel=.94*(.25-stride+Smoother16(swing));
   double up=.146*Math.Pow(Math.Sin(Math.PI*swing),2);
   V16 hip=new V16(.212*s,0,.566),knee=new V16(.212*s,-.108,.35),ankle=new V16(.212*s,0,.15);
   var legStart=Point16(root,hip);
   V16 floor=new V16(.212*s+travel*run,0,.15+up*run);
   V16 kick=Point16(root,new V16(.212*s,.126+.113*s*Math.Sin(7*sec16),.229+.068*s*Math.Cos(7*sec16)));
   var foot=Lerp16(floor,kick,air);
   if(faint21>0){
    bool upper=s*faintDirection21<0;
    foot=Lerp16(foot,Point16(root,new V16((upper?.32:.20)*s,upper?-.19:.06,upper?.26:.16)),faint21);
   }
   // Brace with the diagonally opposing foot. Its toe stays planted until
   // the other leg takes the load. Peel the toe away during the swing.
   double fu=Wrap16(u+.46),fs=Clamp((fu-.55)/.45,0,1);
   double peel=Math.Pow(Math.Sin(Math.PI*fs),2)*cling16;
   double stepHeight=.19*Span16*(.275-fu+Smoother16(fs))/viewCos;
   double shoeX=.18-.35*peel-.11*(1-cling16),shoeZ=-1.45*side;
   var toe=Joint16(new V16(),new V16(),shoeX,0,shoeZ).Transform(new V16(0,-.333,-.03));
   var stepWall=new V16(side*(-wall+.179*peel),local>0?-.317:.194,
     .329+stepHeight*cling16+.045*effort+.053*peel-.104*local*(1-cling16))-toe;
   var scrambleFoot=Point16(root,new V16(.24*s,-.07+.251*local*scramble,
     .227+.155*local*Math.Cos(flap17*.52)));
   foot=Lerp16(foot,Lerp16(stepWall,scrambleFoot,release),hold);
   foot=Lerp16(foot,Point16(root,new V16(.26*s,-.07+.218*s*shake,
      .293+.133*s*thrash+.059*recoil)),startled);
   V16 kneePole=Lerp16(root.Transform(new V16(.095*s,-1,0)),new V16(-.41*side,-.52*local,.87),hold*(1-release));
   Chain16(pose,id+3,hip,knee,ankle,legStart,foot,kneePole);
   double planted=hold*(1-release);
   Put16(pose,id+5,Joint16(ankle,foot,.29*air+shoeX*planted+.42*panic*scramble*local,
    .1*s*air,yaw*(.58*run+air+hold*release)+shoeZ*planted));
  }
  if(roll!=0){
   V16 mid=new V16(0,0,1.92);
   var turn=Joint16(mid,mid,0,roll,0);
   for(int i=0;i<joints16.Length;i++){int k=joints16[i];if(k>=0&&k<pose.Length)pose[k].Append(turn);}
  }
 }
}
