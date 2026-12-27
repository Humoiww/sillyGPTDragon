# Aba V14 / Blender 5.3. Run on the original V08/White.blend.
import bpy as b, math, sys
from math import sin,cos,pi
from mathutils import Vector as V,Matrix,Euler
from pathlib import Path
S=b.context.scene
O=b.data.objects
folder=Path(b.data.filepath).parent.parent/'V14'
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
S.frame_set(1);S.frame_end=192
S.render.resolution_x=440;S.render.resolution_y=440;S.render.resolution_percentage=85
S.render.film_transparent=True
S.render.image_settings.file_format='PNG';S.render.image_settings.color_mode='RGBA'
S.render.use_persistent_data=True
S.render.filepath='//frames/'
arms={}
for s in (-1,1):
 old=O['Paw'+str(s)]
 upper=obj('Bell sleeve '+str(s));fore=obj('Wrist '+str(s));hand=obj('Grip '+str(s))
 upper.rotation_mode=fore.rotation_mode='QUATERNION'
 segment('Sleeve','FFFAFF',upper,[(-.21,.02),(-.1,.14),(.32,.147),(.8,.206),(.91,.233),(1,.213),(1.02,.06)])
 segment('Braid','AE8ADB',upper,[(.828,.19),(.86,.226),(.92,.226),(.95,.19)])
 segment('Lace cuff','CDC0EA',upper,[(.96,.16),(.99,.199),(1.08,.205),(1.12,.12)])
 segment('Forearm','FFC3A1',fore,[(-.18,.07),(-.1,.121),(.19,.119),(.83,.09),(1,.083),(1.08,.02)])
 for child in old.children:
  if child.name.startswith(('Palm','Digit')):
   o=child.copy();S.collection.objects.link(o);o.parent=hand;o.location=(-.717*s,.428,-1.465)
 arms[s]=(upper,fore,hand)
 for g in arms[s]:
  g.scale=(0,0,0);key(g,1);key(g,120)
def limb(g,a,d,i):
 g.location=a;g.rotation_quaternion=(d-a).to_track_quat('Z','Y');g.scale=(1,1,(d-a).length);key(g,i)
for i,title in [(121,'01 • Hand over hand'),(145,'02 • Brace & tow'),(169,'03 • Wall hug')]:S.timeline_markers.new(title,frame=i)
for i in range(121,193):
 S.frame_set(i)
 mode=(i-121)//24;f=(i-121)%24;t=f*pi/12;climb=mode==0;pull=mode==1;hang=mode==2
 a=sin(t);c=cos(t);q=sin(2*t);effort=(1-c)/2
 yaw=-.89+.055*a if climb else -1.02+.065*q if pull else -.76+.06*a
 lift=.031*(1-cos(2*t)) if climb else .038*(1-cos(2*t+.4)) if pull else .022*(1-c)
 x=.022*a if climb else .103*effort if pull else .015*q
 root.location=(x,0,lift)
 root.rotation_euler=(0,0,yaw)
 head.rotation_euler=(-.105+.048*c if climb else .103*effort if pull else -.065+.066*a, -.08+.074*q if climb else .024+.117*effort if pull else -.14+.068*c, .33+.075*a if climb else .37+.083*a if pull else .53+.119*a)
 blink.scale.z=.105 if (pull and 9<=f<=14) or (hang and f in (17,18)) or (climb and f==13) else .64 if (pull and f in (8,15)) or (hang and f in (16,19)) else 1
 mouth.scale.z=.73+.18*q if climb else .88+.41*effort if pull else .89+.12*a
 tail.rotation_euler=(.17*sin(t-.45),.093*c,-.14+.18*cos(t-.45))
 for g in (root,head,blink,mouth,tail):key(g,i)
 for s in (-1,1):
  old=O['Paw'+str(s)];old.scale=(0,0,0);key(old,i)
  leg=O['Step'+str(s)];wing=O['Wing'+str(s)]
  leg.rotation_euler=(s*.81*a-.21 if climb else s*.49*a+.24 if pull else .33+.29*s*a,s*(.23+.12*q),0)
  wing.rotation_euler=(.11*q, -.17*s*a, s*(.17+.19*sin(2*t-.45) if climb else .34+.26*q if pull else .11+.16*a))
  key(leg,i);key(wing,i)
  start=V(root.location)+Matrix.Rotation(yaw,3,'Z')@V((.27*s,0,1.24))
  if climb:
   reach=max(0,s*c)
   grip=V((-.81+.13*reach,-.92 if s>0 else -.655,1.352+.319*a*s+.05*reach))
  elif pull:
   grip=V((-.725,-.86 if s>0 else -.67,1.208-.152*s-.057*effort))
  else:
   grip=V((-.732,-.921 if s>0 else -.742,1.345-.179*s+.037*q))
  elbow=start.lerp(grip,.47)+V((.102*s,-.156,-.149-.09*effort))
  up,fore,hand=arms[s];limb(up,start,elbow,i);limb(fore,elbow,grip,i)
  hand.location=grip;hand.scale=(1,1,1); hand.rotation_euler=(.055*q,(-1.26 if s>0 else -.36)+.19*s*c,-.18*s);key(hand,i)
S.frame_set(126)
b.ops.object.select_all(action='DESELECT')
if 'preview' not in sys.argv:
 folder.mkdir(parents=True,exist_ok=True)
 out.mkdir(parents=True,exist_ok=True)
 b.ops.wm.save_as_mainfile(filepath=str(folder/'Aba_Window.blend'))
 if Path(__file__).resolve()!=(folder/'motion.py').resolve():(folder/'motion.py').write_text(Path(__file__).read_text(encoding='utf-8-sig'),encoding='utf8')
for i in ([125,139,157,169] if 'preview' in sys.argv else range(121,193)):
 S.frame_set(i)
 S.render.filepath=str(out/(f'{i:04}.png'));b.ops.render.render(write_still=True)

