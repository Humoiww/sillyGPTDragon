# Aba V15 / Blender 5.3. Run on the original V08/White.blend.
import bpy as b, math, sys
from math import sin,cos,pi
from mathutils import Vector as V,Matrix,Euler
from pathlib import Path
S=b.context.scene
O=b.data.objects
folder=Path(b.data.filepath).parent.parent/'V15'
out=folder/'frames'
if '--' in sys.argv:out=Path(sys.argv[sys.argv.index('--')+1])
def obj(n,p=None):
 g=b.data.objects.new(n,None); S.collection.objects.link(g); g.parent=p;g.empty_display_size=.05;return g
def segment(n,mat,g,rings):
 vs=[];fs=[];N=16
 for i,(z,r) in enumerate(rings):
  for j in range(N):
   a=2*pi*j/N
   vs.append((r*cos(a),r*sin(a),z))
   if i:
    m=N*i+j;q=N*i+(j+1)%N
    fs.append((m-N,q-N,q,m))
 fs+=[tuple(reversed(range(N))),tuple(range(len(vs)-N,len(vs)))]
 me=b.data.meshes.new(n);me.from_pydata(vs,[],fs);me.update()
 o=O.new(n,me);S.collection.objects.link(o);o.parent=g
 me.materials.append(b.data.materials[mat])
 for f in me.polygons:f.use_smooth=True
 o.modifiers.new('Round','SUBSURF').render_levels=2
 return o
def key(o,i):
 for k in ('location','rotation_quaternion' if o.rotation_mode=='QUATERNION' else 'rotation_euler','scale'):o.keyframe_insert(k,frame=i)
root=O['Bounce'];head=O['Nod'];mouth=O['Aba'];blink=O['Blink'];tail=O['Tail']
S.frame_set(1);S.frame_end=204
S.render.resolution_x=440;S.render.resolution_y=440;S.render.resolution_percentage=85
S.render.film_transparent=True
S.render.image_settings.file_format='PNG';S.render.image_settings.color_mode='RGBA'
S.render.use_persistent_data=True
S.cycles.samples=6
side=-1 if 'right' in sys.argv else 1
suffix='R' if side==-1 else ''
S.render.filepath='//frames/'
initial={o.name:(o.location.copy(),o.rotation_euler.copy(),o.scale.copy()) for o in O if o.type=='EMPTY'}
def sat(x):return max(0,min(x,1))
def ramp(x):
 x=sat(x);return (10+x*(-15+6*x))*x**3
def blend(a,b,f):return a+(b-a)*f
def vec(a,b,f):return V(a).lerp(V(b),f)
def home(o):return initial[o.name]
def setrot(o,rot,k):
 o.rotation_euler=vec(home(o)[1],rot,k)
def pos_world(yaw,x,loc):
 return V(loc)+Matrix.Rotation(yaw,3,'Z')@V(x)
arms={}
for s in (-1,1):
 old=O['Paw'+str(s)]
 upper=obj('Bell sleeve '+str(s));fore=obj('Wrist '+str(s));hand=obj('Grip '+str(s))
 upper.rotation_mode=fore.rotation_mode='QUATERNION'
 segment('Sleeve','FFFAFF',upper,[(-.21,.02),(-.1,.14),(.32,.147),(.8,.206),(.91,.233),(1,.213),(1.02,.06)])
 segment('Braid','AE8ADB',upper,[(.828,.19),(.86,.226),(.92,.226),(.95,.19)])
 segment('Lace cuff','CDC0EA',upper,[(.96,.16),(.99,.199),(1.08,.205),(1.12,.12)])
 segment('Forearm','FFC3A1',fore,[(-.18,.07),(-.1,.121),(.19,.119),(.83,.099),(1,.083),(1.08,.02)])
 for child in old.children:
  if child.name.startswith(('Palm','Digit')):
   o=child.copy();S.collection.objects.link(o);o.parent=hand;o.location=(-.717*s,.428,-1.465)
 arms[s]=(upper,fore,hand)
 for g in arms[s]:
  g.scale=(0,0,0);key(g,1);key(g,120)
def limb(g,a,d,i):
 g.location=a;g.rotation_quaternion=(d-a).to_track_quat('Z','Y');g.scale=(1,1,(d-a).length);key(g,i)
for i,title in [(121,'01 • Latch & step'),(145,'02 • Brace & tow'),(169,'03 • Resting hold'),(193,'04 • Approach / exit')]:S.timeline_markers.new(title,frame=i)
h=.19*4.53
for i in range(121,205):
 S.frame_set(i)
 mode=(i-121)//24;f=(i-121)%24;climb=mode==0;pull=mode==1;hang=mode==2;start=mode==3
 t=0 if start else f*pi/12
 k=ramp(f/11) if start else 1
 a=sin(t);c=cos(t);q=sin(2*t);effort=(1-c)/2
 yaw=(-.91+.025*a if climb else -.91-.071*effort if pull else -.91+.018*a)*k
 lift=(.012*(1-cos(2*t)) if climb else -.021*effort if pull else .008*(1-c))*k
 x=(-.044+.015*a if climb else -.044+.073*effort if pull else -.044+.008*a)*k
 yaw*=side;x*=side
 root.location=(x,0,lift)
 root.rotation_euler=(0,0,yaw)
 turn=(-.334+.023*sin(t-.23) if climb else -.334-.052*effort if pull else -.334+.043*a)
 pitch=(-.048+.016*a if climb else -.048+.11*effort if pull else -.048+.024*a)
 tilt=(-.058+.017*q if climb else -.058+.113*effort if pull else -.058+.044*a)
 setrot(head,(pitch,tilt*side,turn*side-yaw),k)
 blink.scale.z=1-.19*effort if pull else 1
 mouth.scale.z=blend(1,.89+.025*q if climb else .89+.194*effort if pull else .89+.068*effort,k)
 setrot(tail,(.092*a,.03*q,-.035+.089*a),k)
 for g in (root,head,blink,mouth,tail):key(g,i)
 for s in (-1,1):
  old=O['Paw'+str(s)];old.scale=(1,1,1) if i==193 else (0,0,0)
  if i==193:old.rotation_euler=home(old)[1]
  key(old,i)
  leg=O['Step'+str(s)];wing=O['Wing'+str(s)]
  zside=s*side
  stride=zside*.46*sin(t+.06) if climb else .195*zside*a if pull else .101*zside*a
  setrot(leg,(.14+.083*zside+stride+.171*(effort if pull else 0),.21*s,.01),k)
  setrot(wing,(.038*q,-.057*s*a,s*(.15+.102*sin(2*t) if climb else .15+.169*effort if pull else .15+.04*a)),k)
  key(leg,i);key(wing,i)
  anchor=pos_world(yaw,(.271*s,-.113*k,1.226),root.location)
  u=(f+(13 if zside>0 else 1))%24
  reach=sin(pi*(u-14)/10)**2 if u>14 and climb else 0
  z=1.273-h*(u-7)/24+h*ramp((u-14)/10) if climb else 1.273-zside*h*.25
  base_y=-.72 if zside>0 else -.485
  gx=-.601+reach*.235
  gy=base_y-reach*.119
  gz=z-.097*(base_y+.60)
  grip=V((gx*side,gy,gz))
  # Leave an overlap for both hands, then curl one wrist close to the body on recovery.
  rest=V(home(old)[0])+home(old)[1].to_matrix()@V((.43*s,-.428,.229))
  if start:
   p=ramp((f-(1 if zside>0 else 0))/(10 if zside>0 else 9))
   grip=vec(rest,grip,p);grip.y-=(.37 if zside>0 else .125)*sin(pi*p);grip.z-=.062*sin(pi*p)
  elbow=anchor.lerp(grip,.52)+V((.051*s,-.11-.071*reach,-.099-.051*reach))
  if start:
   elbow=vec(V((.506*s,-.175,1.235)),elbow,k)
  up,fore,hand=arms[s];limb(up,anchor,elbow,i);limb(fore,elbow,grip,i)
  hand.location=grip;hand.scale=(1,1,1)
  hand.rotation_euler=vec(home(old)[1],(.02*reach,side*((-1.25 if zside>0 else -.385)+.43*reach),-.14*s),k)
  if i==193:
   for g in (up,fore,hand):g.scale=(0,0,0);key(g,i)
  key(hand,i)
S.frame_set(125)
b.ops.object.select_all(action='DESELECT')
if 'preview' not in sys.argv:
 folder.mkdir(parents=True,exist_ok=True)
 out.mkdir(parents=True,exist_ok=True)
 b.ops.wm.save_as_mainfile(filepath=str(folder/('Aba_Window_V15'+suffix+'.blend')))
 if side==1 and Path(__file__).resolve()!=(folder/'motion.py').resolve():(folder/'motion.py').write_text(Path(__file__).read_text(encoding='utf-8-sig'),encoding='utf8')
else:
 S.render.resolution_percentage=60;S.cycles.samples=4
for i in (list(range(121,145))+[145,157,169,177]+list(range(193,205)) if 'preview' in sys.argv else range(121,205)):
 S.frame_set(i)
 S.render.filepath=str(out/(f'{i:04}.png'));b.ops.render.render(write_still=True)

