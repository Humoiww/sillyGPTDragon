import bpy as b, bmesh, sys, os, math, json
from math import sin,cos,pi
from mathutils import Vector as V
from pathlib import Path
lunar='night' in sys.argv
P=Path(__file__).parent
P.mkdir(exist_ok=True)
b.ops.wm.read_factory_settings(use_empty=True)
S=b.context.scene
S.render.engine='CYCLES'
S.cycles.samples=6
S.cycles.max_bounces=3
S.cycles.use_denoising=True
S.render.film_transparent=True
S.render.resolution_x=S.render.resolution_y=440
S.render.resolution_percentage=100
S.view_settings.view_transform='AgX'
S.view_settings.look='AgX - Medium High Contrast'
S.world=b.data.worlds.new('天空')
S.world.color=(.72,.8,1)
mats={}
def mat(c):
 if c not in mats:
  m=b.data.materials.new(c)
  m.diffuse_color=(*[(i/255)**2.2 for i in bytes.fromhex(c)],1)
  m.roughness=.39
  if c==gold:m.metallic=.56
  m.use_nodes=True
  p=m.node_tree.nodes.get('Principled BSDF').inputs
  p['Base Color'].default_value=m.diffuse_color;p['Metallic'].default_value=m.metallic;p['Roughness'].default_value=.46
  p['Specular IOR Level'].default_value=.17
  p['Emission Color'].default_value=m.diffuse_color;p['Emission Strength'].default_value=.24
  mats[c]=m
 return mats[c]
ink='222039'; dark='18405A'; teal='147C89'; mint='44CEBC'; light='9DF5D8'; gold='FFB837'; peach='FFD1B5'; pink='FF7779'; white='FFFADE'; red='DD493B'; night='343357'
if lunar:
 mint='C6B4FA';light='FFF2FF';teal='625393';red='475BDA';dark='352C68';night='32265B'
def group(name,pt,parent=None):
 o=b.data.objects.new(name,None); S.collection.objects.link(o); o.empty_display_size=.13;o.location=pt
 if parent:o.parent=parent;o.location=V(pt)-parent.matrix_world.translation
 b.context.view_layer.update()
 return o
root=group('Bounce',(0,0,0))
head=group('Nod',(0,0,1.48),root)
eyes=group('Blink',(0,-.79,2.04),head)
mouth=group('Aba',(0,-.83,1.858),head)
def mesh(name,v,f,c,g,sub=1):
 m=b.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free()
 o=b.data.objects.new(name,m);S.collection.objects.link(o);o.parent=g;o.location=-g.matrix_world.translation
 m.materials.append(mat(c))
 for p in m.polygons:p.use_smooth=True
 if sub:
  mod=o.modifiers.new('Smooth','SUBSURF');mod.levels=mod.render_levels=sub
 return o
def tube(name,c,g,pts,n=12,sub=1):
 centers=[V(p[:3]) for p in pts];v=[];f=[];u=None
 for i,p in enumerate(centers):
  t=(centers[min(i+1,len(pts)-1)]-centers[max(0,i-1)]).normalized()
  if u==None:u=V((1,0,0)) if abs(t.x)<.87 else V((0,1,0))
  u=(u-t*t.dot(u)).normalized();w=t.cross(u)
  a=pts[i][3];d=pts[i][-1]
  for j in range(n):
   h=2*pi*j/n;v.append(p+u*(a*cos(h))+w*(d*sin(h)))
   if i:
    k=i*n+j;l=i*n+(j+1)%n;f.append((k-n,l-n,l,k))
 for i in (0,len(centers)-1):
  k=len(v);v.append(centers[i]);f.extend((k,i*n+j,i*n+(j+1)%n,i*n+(j+2)%n) for j in range(0,n,2))
 return mesh(name,v,f,c,g,sub)
def ball(name,c,g,x,y,z,a,d,h,rot=0,n=12):
 pts=[]
 for i in range(1,10):
  t=pi*i/10;r=-cos(t)*h
  pts.append((x+r*sin(rot),y,z+r*cos(rot),a*sin(t),d*sin(t)))
 return tube(name,c,g,pts,n)
def line(c,g,pts,r):
 return tube('Detail',c,g,[(*p,r) for p in pts],8)
def star(g,x,y,z,r):
 for i in range(2):ball('Star',gold,g,x,y,z,r*(.36 if not i else 1),r*.35,r*(1.18 if not i else .36))

ink='482535';dark='77619E';lav='AE8ADB';hair='E9DFFC';silk='FFFAFF';shadow='CDC0EA';skin='FFC3A1';aqua='57DFFF';rose='FF8786'
def knot(g,x,y,z,r):
 ball('Setting',dark,g,x,y+.024,z,r,r*.44,r)
 for j in range(6):
  t=j*pi/3
  def loop(u):
   a=t+u*.68;d=r*(.19+.69*sin(u))
   return (x+cos(a)*d,y-.035-r*.21*cos(u),z+sin(a)*d)
  line(silk,g,[loop(i*pi/12) for i in range(13)],r*.147)
 ball('Pearl',shadow,g,x,y-.078,z,r*.23,.04,r*.23)
 for j in range(3):ball('Beads',lav,g,x,y,z-r*(1.1+.34*j),r*.169,.032,r*.169)
 for j in range(-2,3):
  tube('Tassel',hair,g,[(x,y,z-1.91*r,.019),(x+j*r*.11,y,z-2.4*r,.023),(x+j*r*.153,y,z-3.1*r,.019)])
def skirt(z,r,h,c,g):
 n=80;v=[];f=[]
 for k,(a,bh) in enumerate([(.62,1),(.71,.82),(.97,.27),(1,0),(.949,.044),(.58,.9)]):
  for j in range(n):
   t=2*pi*j/n;w=cos(16*t);u=r*a*(1+.04*w)
   v.append((u*sin(t),-.789*u*cos(t),z+h*bh-.027*w))
   l=k*n+j;m=k*n+(j+1)%n;f.append((l,m,(m+n)%(6*n),(l+n)%(6*n)))
 mesh('Pleats',v,f,c,g)
ball('Back',shadow,head,0,.21,2.227,1.074,.9,1.054,n=28)
tube('Face',skin,head,[(0,-.06,z,x,y) for z,x,y in [(1.41,.19,.22),(1.44,.559,.55),(1.565,.839,.732),(1.842,.995,.815),(2.16,.955,.817),(2.54,.855,.761),(2.79,.625,.577),(2.91,.18,.2)]],32,2)
ball('Crown',hair,head,0,.087,2.55,1.09,.982,.814,n=28)
for j in range(-4,5):
 x=j*.216;y=1.06-.545*x*x
 tube('Cascade',hair if j%2 else 'E6DAFA',head,[(x*.45,.396,3.21,.161),(x*.91,y-.131,2.85,.242),(x,y,2.143,.24),(x*1.169,y-.08,1.585,.258),(x*1.609+.117,y-.175,1.177,.232),(x*.933,y-.191,.772,.167),(x*1.51-.12,y-.243,.618+.105*sin(j*2),.02)])
for s in (-1,1):
 def T(name,c,pts,g=head,n=12):
  return tube(name,c,g,[(s*x,y,z,*a) for x,y,z,*a in pts],n)
 def B(name,c,x,y,z,a,d,h,rot=0,g=head,n=12):
  return ball(name,c,g,s*x,y,z,a,d,h,s*rot,n)
 def horn(t):return (.73+.285*sin(t*3.741)+.393*t**6,.024+.191*t,2.855+.717*t,.231*(1-t)**.68+.003)
 T('Horn',lav,[horn(j/20) for j in range(21)],head,16)
 for j in range(6):
  t=.075+j*.138
  T('Ridge',shadow if j%2 else 'CBB0F5',[(*horn(t+k)[:3],horn(t+k)[3]*a) for k,a in [(-.045,.991),(-.015,1.104),(.02,1.106),(.064,1.01)]])
 T('Ear',skin,[(.766,-.03,1.905,.164),(.952,-.056,1.92,.146),(1.229,-.03,1.999,.008)])
 T('Inner',rose,[(.836,-.182,1.89,.061),(1.015,-.174,1.947,.051),(1.157,-.086,1.99,.003)])
 for j in range(3):
  y=-.203+j*.255
  T('Curl',hair if j!=1 else shadow,[(.535,y,3.11,.24),(.831,y,2.59,.28),(.921,y,2.197,.206),(1.009,y,2.082,.102),(1.216-j*.052,y,2.218+j*.174,.003)])
 T('Cheek lock',hair,[(.399,-.38,3.132,.207),(.769,-.481,2.759,.235),(.884,-.449,2.242,.158),(.818,-.529,1.902,.139),(.593,-.699,1.76,.006)])
 T('Long lock',hair,[(.931,-.155,2.2,.115),(.892,-.286,1.778,.195),(.602,-.223,1.39,.135),(.667,-.242,1.224,.097),(.834,-.333,1.203,.006)])
 B('Blush','FF978D',.556,-.688,1.866,.159,.026,.062)
 for j in range(3):
  x=.479+j*.061;B('Flush','F56F74',x,-.747+(x-.476)*.43,1.862,.009,.01,.039,.45)
 T('Brow','9C8096',[(.243,-.812,2.381,.006),(.368,-.784,2.437,.022),(.524,-.704,2.382,.006)])
 T('Drool',aqua,[(.112,-.916,1.737,.037),(.141,-.919,1.721,.044),(.139,-.913,1.656,.014),(.141,-.913,1.622,.023)],mouth)
 B('Drop',aqua,.141,-.912,1.624,.031,.031,.042,0,mouth)
 B('Gloss','FFFFFF',.151,-.939,1.634,.009,.012,.012,0,mouth)
 leg=group('Step'+str(s),(.212*s,0,.566),root)
 B('Leg',skin,.209,0,.414,.144,.142,.313,0,leg)
 B('Slipper',silk,.217,-.081,.15,.168,.245,.157,0,leg)
 B('Sole',dark,.217,-.087,.052,.166,.235,.042,0,leg)
 B('Pearl',lav,.218,-.307,.21,.053,.032,.044,0,leg)
 B('Sock',shadow,.212,0,.264,.153,.155,.08,0,leg)
 arm=group('Paw'+str(s),(.287*s,0,1.236),root)
 T('Arm',skin,[(.264,0,1.21,.095),(.47,-.134,1.287,.125),(.69,-.384,1.439,.084)],arm)
 T('Sleeve',silk,[(.397,-.108,1.24,.128),(.456,-.168,1.271,.154),(.559,-.231,1.298,.235),(.562,-.239,1.301,.249)],arm)
 B('Palm',skin,.717,-.428,1.465,.122,.078,.119,0,arm)
 for j,t in enumerate([-.5,.35,.975,1.578]):
  T('Digit',skin,[(.711,-.436,1.46,.053),(.719+.115*sin(t),-.45,1.46+.115*cos(t),.055),(.72+.188*sin(t),-.459,1.46+.188*cos(t),.026)],arm)
 wing=group('Wing'+str(s),(.318*s,.225,1.142),root)
 def wp(u,v):
  return (.32+.26*v+u*(1.292-.26*v),.055-.338*u-.099*sin(pi*v),1.119+.41*sin(2.7*u)-.299*u-v*(1-u)*(.559+.131*sin(pi*u)+.144*(1-abs(sin(pi*u*3)))))
 verts=[];faces=[]
 for j in range(9):
  for k in range(31):
   x,y,z=wp(k/30,j/8);verts.append((s*x,y,z))
   if j*k:
    i=len(verts)-1;faces.append((i-32,i-31,i,i-1))
 w=mesh('Wing web',verts,faces,'AE84DF',wing);w.modifiers.new('Membrane','SOLIDIFY').thickness=.023
 for j in (0,1):T('Spar',dark if j else lav,[(*wp(i/30,j),.039-.023*i/30 if not j else .012) for i in range(31)],wing)
 for j in (1,2):T('Rib',shadow,[(*wp(j/3,i/8),.02) for i in range(9)],wing)
# hairline
for x,y,z,w,dx in [(-.624,-.635,2.247,.182,-.126),(.586,-.656,2.215,.187,.125),(.191,-.769,2.171,.226,-.21),(-.163,-.819,2.122,.244,.232)]:
 tube('Fringe',hair,head,[(x*.375,-.347,3.244,.156),(x*.845,y+.095,2.977,w,.188),(x,y,2.648,w,.146),(x+dx*.42,y-.061,z+.186,w*.56,.097),(x+dx,y-.045,z,.004)])
tube('Ahoge',hair,head,[(-.096,0,3.181,.069),(-.177,-.053,3.54,.081),(.093,-.076,3.768,.074),(.316,-.068,3.693,.046),(.361,-.096,3.567,.005)])
knot(head,.796,-.718,2.458,.209)
# mouth curved rim
ball('Open', '803541',mouth,0,-.866,1.828,.239,.033,.121,n=24)
ball('Tongue','FF8884',mouth,0,-.891,1.784,.183,.019,.068,n=20)
for s in (-1,1):line(ink,mouth,[(s*x,-.902,z) for x,z in [(0,1.939),(.089,1.901),(.175,1.928),(.207,1.949),(.219,1.842)]],.013)
tube('Gown',silk,root,[(0,0,.53,.518,.417),(0,0,.826,.376,.328),(0,0,1.016,.288,.276),(0,0,1.247,.341,.271),(0,0,1.435,.18,.166)],24)
for i in range(3):skirt(.429+.108*i,.838-.074*i,.228,'F9F6FF' if i!=1 else shadow,root)
ball('Neck lace',lav,root,0,0,1.358,.272,.256,.097)
for s in [-1,1]:
 knot(root,.31*s,-.382,.829,.131)
 for i in range(8):
  ball('Belt',lav,root,s*i*.035,-.417+.001*i*i,.779+.001*i*i,.019,.024,.019)
 for j in range(3):ball('Bodice',shadow,root,s*.05,-.276,1.207-.09*j,.037,.025,.037)
tail=group('Tail',(0,.21,.692),root)
tube('Tail',lav,tail,[(0,.227,.72,.184),(.13,.64,.515,.231),(.562,.817,.283,.204),(1.027,.676,.207,.167),(1.334,.437,.338,.117),(1.499,.241,.599,.081),(1.53,.19,.72,.004)])
for i in range(5):ball('Spine',shadow,tail,.665+.149*i,.641-.057*i,.426+.009*i*i,.102,.093,.136,.593)

for o in head.children:
 if o.name.startswith('Blush'):
  for v in o.data.vertices:v.co.y+=(abs(v.co.x)-.556)*.54

# Curved ink mask in face-local coordinates, driven by the Blink controller
face=b.data.objects['Face']
paint=face.data.materials[0].copy();paint.name='Ink on porcelain';face.data.materials[0]=paint
nodes=paint.node_tree.nodes;links=paint.node_tree.links
def bind(sock,value):
 if isinstance(value,(float,int)):sock.default_value=value
 else:links.new(value,sock)
def calc(op,*args):
 n=nodes.new('ShaderNodeMath');n.operation=op
 for j,arg in enumerate(args):bind(n.inputs[j],arg)
 return n.outputs[0]
def add(x,y):return calc('ADD',x,y)
def mul(x,y):return calc('MULTIPLY',x,y)
def absn(x):return calc('ABSOLUTE',x)
def sq(x):return mul(x,x)
def inside(x,r):return calc('LESS_THAN',x,r)
coord=nodes.new('ShaderNodeTexCoord')
sep=nodes.new('ShaderNodeSeparateXYZ');bind(sep.inputs[0],coord.outputs['Object'])
x,y,z=sep.outputs
u=add(absn(x),-.382)
blink=nodes.new('ShaderNodeValue');blink.label='Blink';val=blink.outputs[0];val.default_value=1
drv=val.driver_add('default_value').driver;drv.type='AVERAGE'
var=drv.variables.new();var.name='open';var.type='SINGLE_PROP';var.targets[0].id=eyes;var.targets[0].data_path='scale.z'
v=add(add(z,-2.065),mul(.126,u))
def oval(a,h,offset):
 rx=calc('POWER',absn(mul(u,1/a)),2.36)
 ry=calc('POWER',absn(calc('DIVIDE',add(v,offset),h)),2.34)
 return inside(add(rx,ry),1)
outside=oval(.217,add(.016,mul(.116,val)),-.002)
inner=mul(oval(.186,mul(.096,val),.009),calc('GREATER_THAN',val,.2))
lash=mul(inside(absn(add(u,-.208)),.055),inside(absn(add(add(v,mul(val,-.07)),mul(-.37,add(u,-.191)))),.014))
ps=nodes.get('Principled BSDF');color=ps.inputs['Base Color'].default_value[:]
for mask,rgba in [(calc('MAXIMUM',outside,lash),(.079,.024,.039,1)),(inner,(1,.943,.947,1))]:
 mix=nodes.new('ShaderNodeMixRGB');bind(mix.inputs[0],mul(inside(y,-.35),mask))
 if isinstance(color,tuple):mix.inputs[1].default_value=color
 else:bind(mix.inputs[1],color)
 mix.inputs[2].default_value=rgba;color=mix.outputs[0]
for channel in ('Base Color','Emission Color'):bind(ps.inputs[channel],color)
ps.inputs['Specular IOR Level'].default_value=.04
for j,n in enumerate(nodes):
 n.location=(j%11*217-2050,-(j//11)*314)
def aim(o,pt):
 o.rotation_euler=(V(pt)-o.location).to_track_quat('-Z','Y').to_euler()
for pos,power,size,color in [((-4,-5,7),549,5,(1,.823,.708)),((3,-4,4),229,4,(.736,.864,1)),((1,3,5),850,3,(1,.921,.71))]:
 b.ops.object.light_add(type='AREA',location=pos);l=b.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=size;l.data.color=color;aim(l,(0,0,2))
b.ops.object.camera_add(location=(0,-10,2.89));cam=S.camera=b.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=4.53;aim(cam,(0,0,1.919))
S.render.fps=16
S.frame_end=120
for i in range(120):
 mode=i//24; t=i%24*pi/12; a=sin(t);q=cos(t)
 root.location.z=[.021*(1-q),.088*abs(a),.115*(1-q),.012*(1-q),0][mode]
 root.rotation_euler.z=[-.058*a,-.385,-.25,.1,0][mode]
 head.rotation_euler=(.042*q+(.128 if mode==3 else 0),.083*a+(.133 if mode==3 else 0),.101*a)
 eyes.scale.z=.124 if mode==3 or i in (10,11,39,67) else (.51 if i in (9,12,38,40) else 1)
 mouth.scale.z=.285 if mode==3 else .91+.09*cos(2*t) if mode!=4 else 1.19+.116*a
 tail.rotation_euler=(.174*a,0,.17*q)
 for s in (-1,1):
  b.data.objects['Paw'+str(s)].rotation_euler=(.25*s*a if mode==1 else .08*q,s*(.135+.222*a if mode==2 else .98+.29*s*a if mode==1 else .09+.124*a if mode in (0,4) else 1.32),0)
  b.data.objects['Step'+str(s)].rotation_euler.x=-.69*s*a if mode==1 else 0
  b.data.objects['Wing'+str(s)].rotation_euler.z=s*(.36 if mode==2 else .184)*sin(2*t)
 for o in [x for x in S.objects if x.type=='EMPTY']:
  for k in ('rotation_euler','scale','location'):o.keyframe_insert(k,frame=i+1)
for i,k in enumerate(['Idle','Run','Flap','Nap','Blank']):S.timeline_markers.new(k,frame=i*24+1)
S.frame_set(1)
b.ops.object.select_all(action='DESELECT')
for area in b.context.screen.areas:
 if area.type=='VIEW_3D':
  area.spaces.active.region_3d.view_perspective='CAMERA';area.spaces.active.overlay.show_overlays=False;area.spaces.active.shading.color_type='MATERIAL'
b.ops.wm.save_as_mainfile(filepath=str(P/'White.blend'))
for i,x in enumerate([0,.84,2.62]):
 cam.location=(10*sin(x),-10*cos(x),2.89);aim(cam,(0,0,1.919));S.render.filepath=str(P/f'view{i}.png');b.ops.render.render(write_still=True)

