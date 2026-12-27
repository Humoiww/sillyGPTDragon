import bpy as b,sys,math,json,struct
from pathlib import Path
from mathutils import Vector as V
home=Path(b.data.filepath).parent
out=Path(sys.argv[sys.argv.index('--')+1])
d=json.loads((out/'bind.json').read_text('utf8'))
scene=b.context.scene
rig=next(o for o in scene.objects if o.type=='ARMATURE')
skin=next(o for o in scene.objects if o.type=='MESH')
me=skin.data
assert rig==skin.parent==skin.modifiers[0].object
with (out/'dragon.bin').open('rb') as f:
 nb,nv,nt=struct.unpack('<iii',f.read(12))
 assert (nb,nv,nt)==(len(rig.data.bones),len(me.vertices),len(me.polygons))
 names=[f.read(struct.unpack('<i',f.read(4))[0]).decode('utf8') for i in range(nb)]
 for k in names:
  bd=d['skin'][k];j=rig.data.bones[k]
  assert (V(bd['joint'])-j.head_local).length<1.e-6
  assert bd['parent']==(j.parent.name if j.parent else None)
 err=0;ew=0;blend=0;used=set()
 for v in me.vertices:
  x,y,z,u,n,w,m,a,c,t=struct.unpack('<6fiiif',f.read(40))
  err=max(err,(v.co-V((x,y,z))).length)
  ws={skin.vertex_groups[g.group].name:g.weight for g in v.groups}
  assert len(ws)==(1 if a==c else 2)
  blend+=int(len(ws)==2)
  ew=max(ew,abs(ws[names[a]]-t),abs(sum(ws.values())-1.))
  if a!=c:ew=max(ew,abs(ws[names[c]]-(1.-t)))
  used.update(ws)
 for face in me.polygons:assert tuple(face.vertices)==struct.unpack('<iii',f.read(12))
 assert not f.read(1)
 assert ew<1.e-6 and err<1.e-6 and len(used)==nb
 print("V16 RIG CHECK",nb,nv,nt,"max error",err,"max weight error",ew,"blended",blend)
# Use a rest-space attribute on the editable rig, so the procedural ink follows any head rotation.
material=next(m for m in me.materials if m.name.startswith('V16'))
tree=material.node_tree
if 'BindXYZ' not in me.attributes:
 attr=me.attributes.new('BindXYZ','FLOAT_VECTOR','POINT')
 for v in me.vertices:attr.data[v.index].vector=v.co
 bind=tree.nodes.new('ShaderNodeAttribute');bind.attribute_name='BindXYZ'
 sep=next(n for n in tree.nodes if n.type=='SEPXYZ')
 bind.location=(sep.location.x-230,sep.location.y-190)
 tree.links.new(bind.outputs['Vector'],sep.inputs[0])
 b.context.preferences.filepaths.save_version=0
 b.ops.wm.save_as_mainfile(filepath=b.data.filepath,compress=True)
scene.render.filepath=str(home/'Rest.png')
b.ops.render.render(write_still=True)
rig.pose.bones['Head'].rotation_euler.y=math.radians(-24)
rig.pose.bones['HairL1'].rotation_euler.z=math.radians(-10)
rig.pose.bones['Tail1'].rotation_euler.x=.36
scene.render.filepath=str(home/'Pose_check.png')
b.ops.render.render(write_still=True)
