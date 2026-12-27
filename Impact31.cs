using System;
using System.Windows;

// Screen axes, DIPs per nominal 30 Hz frame. The caller owns cooldowns,
// detachment and contact with the desktop edges.
static class Impact31 {
 static Point Bed(Rect r){return new Point(r.X+.5*r.Width,r.Y+.555*r.Height);}
 static Point Pet(Rect r){return new Point(r.X+.5*r.Width,r.Y+.49*r.Height);}
 static Vector Limit(Vector v,double cap){
  double speed=v.Length;
  return speed>cap?v*(cap/speed):v;
 }

 public static bool Solve(Rect oldBed,Rect newBed,Rect oldPet,Rect newPet,
  Vector bedVelocity,Vector petVelocity,out Vector bedOut,out Vector petOut,out Vector normal){
  bedOut=bedVelocity;petOut=petVelocity;normal=new Vector();
  if(oldBed.IsEmpty||oldPet.IsEmpty||newBed.IsEmpty||newPet.IsEmpty)return false;
  Vector relative=bedVelocity-petVelocity;
  if(relative.LengthSquared<49)return false;

  // The crown tips, wing tips and the corners of the sprite aren't solid.
  // Sweep the two centres in the space of their combined contact ellipse.
  double rx=.465*oldBed.Width+.345*oldPet.Width;
  double ry=.43*oldBed.Height+.415*oldPet.Height;
  if(rx<1||ry<1)return false;
  Vector first=Pet(oldPet)-Bed(oldBed),last=Pet(newPet)-Bed(newBed);
  Vector p=new Vector(first.X/rx,first.Y/ry);
  Vector d=new Vector((last.X-first.X)/rx,(last.Y-first.Y)/ry);
  double c=p.LengthSquared-1;
  if(c>0){
   double a=d.LengthSquared,b=Vector.Multiply(p,d),delta=b*b-a*c;
   if(a<1e-12||b>=0||delta<=0)return false;
   double t=c/(-b+Math.Sqrt(delta));
   if(t>1.00000001)return false;
   p+=d*t;
  }

  // Gradient of the ellipse at first contact. Ignore separation and gentle
  // brushes, including two bodies travelling at the same speed.
  Vector n=new Vector(p.X/rx,p.Y/ry);
  if(n.LengthSquared<1e-14)n=relative;
  n.Normalize();
  double closing=Vector.Multiply(relative,n);
  if(!(closing>=7))return false;
  normal=n;
  // Bed mass 1.25, pet mass 1.0. A side strike trades a little horizontal
  // speed for an upward arc so a grounded dragon visibly leaves the floor.
  double impulse=Math.Min(125,closing)*(1+.72)/1.8;
  Vector kick=n*impulse;
  if(n.Y<.6){
   double lift=Math.Min(30,.54*impulse)*n.X*n.X*Math.Min(1,(.6-n.Y)/.4);
   kick.Y-=lift;
   if(kick.Length>impulse)kick*=impulse/kick.Length;
  }
  bedOut=Limit(bedVelocity-n*(.8*impulse),86);
  petOut=Limit(petVelocity+kick,83);
  return true;
 }
}

