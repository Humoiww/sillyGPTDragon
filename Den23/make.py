import bpy,math,struct,os
from math import sin,cos,pi
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
colors=['58427d','a079ce','e0c5fc','fff1e0','ffbc65','fc8ca6','674b95','8dd8e7','8650bf']
mats=[]
for i,h in enumerate(colors):
 m=bpy.data.materials.new(['Plum','Lilac','Iris','Ivory','Gilt','Rose','Velvet','Ice','Treasure'][i])
 m.diffuse_color=tuple((int(h[j:j+2],16)/255)**2.2 for j in (0,2,4))+(1,)
 mats.append(m)
parts=[]
def finish(n,c,l=0,smooth=True):
 o=bpy.context.object;o.name=n;o.data.materials.append(mats[c])
 for f in o.data.polygons:f.use_smooth=smooth
 parts.append((o,c,l))
def ball(n,xyz,scale,c,l=0,r=0):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=14,location=xyz)
 o=bpy.context.object;o.scale=scale;o.rotation_euler.y=r;finish(n,c,l)
def ring(n,x,y,z,a,b,c,l,phase=0):
 vs=[];fs=[];N=64;K=12
 for i in range(N+1):
  t=phase+i*pi/N
  for j in range(K):
   u=2*pi*j/K
   vs.append(((x+a*cos(u))*cos(t),(y+a*cos(u))*sin(t),z+b*sin(u)+.048*cos(t)**2))
   if i:
    p=i*K+j;q=i*K+(j+1)%K
    fs.append((p-K,p,q,q-K))
 mesh=bpy.data.meshes.new(n);mesh.from_pydata(vs,[],fs);o=bpy.data.objects.new(n,mesh);bpy.context.collection.objects.link(o);bpy.context.view_layer.objects.active=o;finish(n,c,l)
ball('Foot',(0,0,.15),(.89,.62,.145),0)
ball('Cloud mattress',(0,0,.26),(.87,.64,.16),2)
ball('Sunken seat',(0,-.01,.34),(.73,.47,.095),6)
for i in range(-3,4):
 t=i*.33
 x=.84*sin(t);y=.46*cos(t);z=.66-.14*t*t
 ball('Shell piping',(x,y,z),(.233,.174,.608-.15*t*t),4,r=t*.59)
 ball('Silk petal',(x,y-.033,z),(.219,.179,.588-.15*t*t),1 if i%2 else 2,r=t*.59)
 ball('Pearl button',(x,y-.206,z+.04),(.042,)*3,3)
for l in [0,1]:
 for n,x,y,z,a,b,c in [('Lining',.8,.55,.236,.15,.169,1),('Lower welt',.922,.674,.17,.025,.022,4),('Pillow',.817,.59,.395,.161,.118,2),('Braid',.958,.733,.358,.021,.022,3)]:
  ring(n,x,y,z,a,b,c,l,l*pi)
for i in range(-7,8):
 t=i*.194
 ball('Beads',(.96*sin(t),-.712*cos(t),.27+.048*sin(t)**2),(.03,)*3,3,1)
for s in [-1,1]:
 for i in range(3):
  ball('Wing',(s*(.79+.059*i),-.38,.57-.057*i),(.071,.068,.223-.037*i),3,1,s*(.25+.365*i))
 ball('Ribbon',(s*.174,-.747,.35),(.17,.082,.114),5,1,-s*.4)
 ball('Ribbon fold',(s*.144,-.823,.376),(.081,.021,.039),3,1,-s*.4)
 ball('Tail',(s*.115,-.745,.221),(.061,.042,.142),5,1,-s*.68)
ball('Brooch',(0,-.84,.36),(.131,.066,.15),4,1)
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,location=(0,-.91,.36));bpy.context.object.scale=(.101,.076,.12);finish('Moonstone',8,2,False)
ball('Glint',(-.036,-.971,.425),(.021,)*3,3,2)
for i in range(12):
 t=2*pi*i/12
 ball('Crown',(0.146*cos(t),.434,1.22+.146*sin(t)),(.034,)*3,4)
ball('Crown jewel',(0,.421,1.22),(.113,.057,.113),7)
bpy.context.view_layer.update()
out=os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(out,'shell.bin'),'wb') as f:
 for o,c,l in parts:
  m=o.data;m.calc_loop_triangles();M=o.matrix_world;R=M.to_3x3().inverted().transposed()
  f.write(struct.pack('<BBii',l,c,len(m.vertices),len(m.loop_triangles)))
  for v in m.vertices:f.write(struct.pack('<6f',*(M@v.co),*(R@v.normal).normalized()))
  for t in m.loop_triangles:f.write(struct.pack('<3H',*t.vertices))
bpy.ops.object.camera_add(location=(0,-5,2.41),rotation=(1.22,0,0));cam=bpy.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=2.35;bpy.context.scene.camera=cam
bpy.ops.object.light_add(type='AREA',location=(-2,-3,4));bpy.context.object.data.energy=380;bpy.context.object.data.shape='DISK';bpy.context.object.data.size=4
bpy.context.scene.render.film_transparent=True
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'MoonShell.blend'))
