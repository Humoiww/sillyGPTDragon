# V16: run in Blender 5.3 with Aba_Window_V15.blend open. Pass -- <Rig16 directory> [<V16 directory>]
import bpy as b, math, json, struct, sys
from pathlib import Path
from mathutils import Vector as V, Matrix
from collections import Counter
from math import sin, cos, pi
argv=sys.argv[sys.argv.index('--')+1:]
out=Path(argv[0]);out.mkdir(exist_ok=True)
save=Path(argv[1]) if len(argv)>1 else None
O=b.data.objects
source=b.context.scene
source.frame_set(1)
pivots={};parents={}
def bone(name,pt,parent=None):
 pivots[name]=V(pt);parents[name]=parent
bone("Root",(0,0,0));bone("Head",(0,0,1.48),"Root")
bone("Mouth",(0,-.83,1.858),"Head")
bone("Ahoge",(-.096,0,3.181),"Head")
for i,pt in enumerate([(0,.21,.692),(.36,.74,.405),(.86,.74,.236),(1.334,.437,.338)]):
 bone('Tail'+str(i),pt,'Tail'+str(i-1) if i else 'Root')
for side,s in [('L',-1),('R',1)]:
 bone("Upper"+side,(.287*s,0,1.236),'Root')
 bone("Fore"+side,(.586*s,-.209,1.057),'Upper'+side)
 bone("Hand"+side,(.717*s,-.428,1.465),'Fore'+side)
 bone("Thigh"+side,(.212*s,0,.566),'Root')
 bone("Shin"+side,(.212*s,-.108,.35),'Thigh'+side)
 bone("Foot"+side,(.212*s,0,.15),'Shin'+side)
 bone("Wing"+side,(.318*s,.225,1.142),'Root')
 bone("Hair"+side+'0',(.48*s,.85,2.45),'Head')
 bone("Hair"+side+'1',(.55*s,.82,1.84),'Hair'+side+'0')
 bone("Hair"+side+'2',(.69*s,.73,1.23),'Hair'+side+'1')
 bone("Lock"+side,(.90*s,-.30,2.20),'Head')
ids={k:i for i,k in enumerate(pivots)}
def segment_matrix(a,b):
 delta=pivots[b]-pivots[a]
 return Matrix.LocRotScale(pivots[a],delta.to_track_quat('Z','Y'),(1,1,delta.length))
def mesh_target(o):
 g=o.parent.name
 name=o.name.split('.')[0]
 if g.startswith("Paw") or name=="Leg":return None,None
 if g.startswith(("Step","Wing","Bell sleeve","Wrist","Grip")):
  side="L" if g.endswith("-1") else "R"
  if g.startswith("Step"):return "Foot"+side,Matrix.Identity(4)
  if g.startswith("Wing"):return "Wing"+side,Matrix.Identity(4)
  if g.startswith("Bell sleeve"):return "Upper"+side,segment_matrix('Upper'+side,'Fore'+side)
  if g.startswith("Wrist"):return "Fore"+side,segment_matrix('Fore'+side,'Hand'+side)
  return "Hand"+side,Matrix.Translation(pivots['Hand'+side]+o.location)
 group={'Bounce':'Root','Nod':'Head','Tail':'Tail','Aba':'Mouth'}[g]
 if name=='Cascade':
  x=sum(v.co.x for v in o.data.vertices)/len(o.data.vertices)
  group="HairL" if x<0 else "HairR"
 if name in ('Long lock','Cheek lock','Curl'):
  x=sum(v.co.x for v in o.data.vertices)/len(o.data.vertices)
  group='LockL' if x<0 else 'LockR'
 if name=='Ahoge':group='Ahoge'
 return group,Matrix.Identity(4)
def smooth(x):
 u=max(0.,min(1.,x));return (3.-2.*u)*u*u
def pair(a,b,t):
 if t<=.00001:return (a,a,1.)
 if t>=.99999:return (b,b,1.)
 return (a,b,1.-t)
def weights(gr,p):
 if gr in ('HairL','HairR'):
  q=2.45-p.z
  if q<.31:return pair('Head',gr+'0',smooth((q+.15)/.46))
  if q<.93:return pair(gr+'0',gr+'1',smooth((q-.31)/.62))
  return pair(gr+'1',gr+'2',smooth((q-.93)/.61))
 if gr.startswith('Lock'):return pair('Head',gr,smooth((2.34-p.z)/.48))
 if gr=='Ahoge':return pair('Head',gr,smooth((p.z-3.20)/.33))
 if gr=='Tail':
  x=p.x
  if x<.04:return pair('Root','Tail0',smooth((p.y-.16)/.35))
  if x<.61:return pair('Tail0','Tail1',smooth((x-.11)/.50))
  if x<1.10:return pair('Tail1','Tail2',smooth((x-.61)/.49))
  return pair('Tail2','Tail3',smooth((x-1.10)/.45))
 return (gr,gr,1.)
def legpiece(gr,a,d,r):
 # Low-poly rounded capsule between the hip/knee/ankle pivots.
 shape=[(-.105,.28),(-.079,.65),(-.035,.92),(.016,1),(d-.022,.98),(d+.04,.90),(d+.08,.62),(d+.096,.25)]
 n=10;v=[];f=[]
 for i,(z,sz) in enumerate(shape):
  for j in range(n):
   q=2*pi*j/n
   v.append(a@V((r*sz*cos(q),r*sz*sin(q),z)))
   k=i*n+j;l=i*n+(j+1)%n
   if i:f.append((k-n,l-n,l,k))
 f.extend((tuple(reversed(range(n))),tuple(range(len(v)-n,len(v)))))
 m=b.data.meshes.new(gr)
 m.from_pydata(v,[],f);m.update()
 return m
verts=[];norms=[];binding=[];tri=[];color=[];pieces=[];counts=Counter()
def append_mesh(m,xf,gr,mat,name):
 m.calc_loop_triangles()
 start=len(verts);tstart=len(tri)
 nmat=xf.to_3x3().inverted().transposed()
 for v in m.vertices:
  p=xf@v.co
  verts.append(tuple(p));norms.append(tuple((nmat@v.normal).normalized()))
  binding.append(weights(gr,p));color.append(mat)
 for t in m.loop_triangles:
  if t.area>1e-10:tri.append(tuple(start+i for i in t.vertices))
 counts[name.split('.')[0]]+=len(tri)-tstart
 pieces.append((name,start,len(verts),tstart,len(tri),mat))
for o in list(source.objects):
 if o.type!='MESH' or not o.parent:continue
 gr,xf=mesh_target(o)
 if gr is None:continue
 name=o.name.split('.')[0]
 mat=0x01FFC3A1 if name=='Face' else int(o.data.materials[0].name.split('.')[0],16)
 orig=o.data
 for mod in o.modifiers:
  if mod.type=='SUBSURF':mod.levels=1
  if mod.type=='SOLIDIFY':mod.show_viewport=False
 dg=b.context.evaluated_depsgraph_get()
 ev=o.evaluated_get(dg);smoothmesh=ev.to_mesh()
 if name in ('Face','Crown','Ahoge','Fringe','Cheek lock','Long lock'):
  # Keep enough loops around the silhouette and the face for curved eye masks.
  append_mesh(smoothmesh,xf,gr,mat,o.name)
 else:
  # Project the original cage onto the CC limit surface while preserving rings.
  m=orig.copy()
  if len(smoothmesh.vertices)>=len(m.vertices):
   for v in m.vertices:v.co=smoothmesh.vertices[v.index].co
  m.update()
  append_mesh(m,xf,gr,mat,o.name)
  b.data.meshes.remove(m)
 ev.to_mesh_clear()
for side in ('L','R'):
 for gr,child,r in [('Thigh','Shin',.139),('Shin','Foot',.126)]:
  a=pivots[gr+side];q=pivots[child+side]-a
  xf=Matrix.LocRotScale(a,q.to_track_quat('Z','Y'),(1,1,1))
  m=legpiece(gr+side,xf,q.length,r)
  append_mesh(m,Matrix.Identity(4),gr+side,0xffc3a1,gr+side);b.data.meshes.remove(m)
def writebin():
 with (out/'dragon.bin').open('wb') as f:
  f.write(struct.pack('<iii',len(ids),len(verts),len(tri)))
  for name in ids:
   buf=name.encode('utf-8');f.write(struct.pack('<i',len(buf)));f.write(buf)
  for v,n,mat,(a,c,t) in zip(verts,norms,color,binding):
   f.write(struct.pack('<6fiiif',*v,*n,mat,ids[a],ids[c],t))
  for face in tri:f.write(struct.pack('<iii',*face))
 (out/'bind.json').write_text(json.dumps({'axis':'X right, Y back, Z up','vertices':len(verts),'triangles':len(tri),'skin':{k:{'id':ids[k],'parent':parents[k],'joint':list(map(lambda x:round(x,6),v))} for k,v in pivots.items()},'counts':counts,'parts':pieces},indent=2),encoding='utf8')
print('EXPORT',len(ids),len(verts),len(tri))
writebin()

# A true armature with a single skinned mesh. Rest matrices and the binary
# use identical world axes and pivots. The app evaluates IK and follow-through.
if save:
 save.mkdir(exist_ok=True,parents=True)
 scene=b.data.scenes.new("Aba V16")
 b.context.window.scene=scene
 scene.world=source.world
 scene.render.engine='CYCLES'
 scene.cycles.samples=8
 scene.cycles.use_denoising=True
 scene.render.film_transparent=True
 scene.render.resolution_x=scene.render.resolution_y=512;scene.render.resolution_percentage=100
 scene.view_settings.view_transform='AgX'
 scene.view_settings.look='AgX - Medium High Contrast'
 for o in source.objects:
  if o.type in ('LIGHT','CAMERA'):
   ob=o.copy();scene.collection.objects.link(ob)
   if o.type=='CAMERA':scene.camera=ob
 arm=b.data.armatures.new('Aba 30-joint skeleton')
 rig=b.data.objects.new('Aba V16 • pose',arm);scene.collection.objects.link(rig)
 arm.display_type='STICK'
 b.context.view_layer.objects.active=rig;rig.select_set(True)
 b.ops.object.mode_set(mode='EDIT')
 tails={'Root':(.0,.0,1.34),'Head':(.0,0,2.85),'Ahoge':(.24,0.,3.69),'Mouth':(0,-.84,1.66),'Tail3':(1.53,.19,.72)}
 for side,s in [('L',-1),('R',1)]:
  tails.update({'Wing'+side:(1.55*s,-.21,1.03),'Lock'+side:(.75*s,-.29,1.37),'Hair'+side+'2':(.60*s,.77,.76),'Hand'+side:(.79*s,-.48,1.628),'Foot'+side:(.212*s,-.26,.154)})
 for name,pivot in pivots.items():
  j=arm.edit_bones.new(name);j.head=pivot
  j.tail=tails[name] if name in tails else pivots[next(k for k in pivots if parents[k]==name)]
  if parents[name]:
   j.parent=arm.edit_bones[parents[name]]
   j.use_connect=(j.head-j.parent.tail).length<.00001
 b.ops.object.mode_set(mode='OBJECT')
 for group,fn in [('Body',lambda k:k in ('Root','Head','Mouth')),('Hair',lambda k:k.startswith(('Hair','Lock','Ahoge'))),('Wings and tail',lambda k:k.startswith(('Wing','Tail'))),('Arms',lambda k:k.startswith(('Upper','Fore','Hand'))),('Legs',lambda k:k.startswith(('Thigh','Shin','Foot')))]:
  col=arm.collections.new(group)
  for j in arm.bones:
   if fn(j.name):col.assign(j)
 rig['Blink']=1.
 rig.id_properties_ui('Blink').update(min=0.,max=1.,description='Eye opening. Zero closes both eyes on the face shader.')
 rig['Coordinate space']='X right, Y back, Z up. Skin matrices are world pose multiplied by inverse world bind.'
 me=b.data.meshes.new('Aba Skinned Mesh')
 me.from_pydata(verts,[],tri);me.update()
 skin=b.data.objects.new('White dragon',me);scene.collection.objects.link(skin)
 skin.parent=rig
 groups={k:skin.vertex_groups.new(name=k) for k in pivots}
 for idx,(a,c,w) in enumerate(binding):
  groups[a].add([idx],w,'REPLACE')
  if c!=a:groups[c].add([idx],1.-w,'REPLACE')
 sm=skin.modifiers.new('Aba skin','ARMATURE');sm.object=rig;sm.use_deform_preserve_volume=False
 materialmap={}
 for name,l,r,x,y,mat in pieces:
  if mat not in materialmap:
   if mat>0xffffff:
    m=b.data.materials['Ink on porcelain'].copy();m.name='V16 • Curved eye mask'
    for drv in m.node_tree.animation_data.drivers:
     target=drv.driver.variables[0].targets[0]
     target.id=rig;target.data_path='["Blink"]'
   else:m=b.data.materials['%06X'%mat]
   materialmap[mat]=len(me.materials);me.materials.append(m)
  for i in range(x,y):
   face=me.polygons[i];face.material_index=materialmap[mat];face.use_smooth=True
 material=next(m for m in me.materials if m.name.startswith('V16'))
 tree=material.node_tree
 attr=me.attributes.new('BindXYZ','FLOAT_VECTOR','POINT')
 for v in me.vertices:attr.data[v.index].vector=v.co
 bind=tree.nodes.new('ShaderNodeAttribute');bind.attribute_name='BindXYZ'
 sep=next(n for n in tree.nodes if n.type=='SEPXYZ')
 bind.location=(sep.location.x-230,sep.location.y-190)
 tree.links.new(bind.outputs['Vector'],sep.inputs[0])
 # Preserve authored normals on the sparse silhouette cage.
 me.normals_split_custom_set_from_vertices(norms)
 scene.render.fps=30;scene.frame_start=1;scene.frame_end=120
 scene.frame_set(1)
 for j in rig.pose.bones:j.rotation_mode='XYZ'
 # The editable model opens at bind pose, with no action overriding hand edits.
 note=b.data.texts.new('About V16')
 note.write('White dragon • live rig\n30 deform bones. Hair and tail use two-joint skinning. The Blink custom property controls the curved face mask from zero to one.\nRuntime IK, dynamics and transitions run in the Windows companion.\n')
 for area in b.context.screen.areas:
  if area.type=='VIEW_3D':
   view=area.spaces.active
   view.region_3d.view_perspective='CAMERA';view.overlay.show_overlays=False;view.shading.color_type='MATERIAL'
 b.context.view_layer.update()
 b.data.scenes.remove(source)
 b.context.view_layer.update()
 b.ops.wm.save_as_mainfile(filepath=str(save/'Aba_RealTime_V16.blend'),compress=True)
 (save/'export.py').write_text(Path(__file__).read_text(encoding='utf-8-sig'),encoding='utf-8')
 scene.render.filepath=str(save/'Rest.png')
 b.ops.render.render(write_still=True)
