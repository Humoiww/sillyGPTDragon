import bpy as b,bmesh,json,math
from pathlib import Path
s=b.context.scene
out={}
for o in s.objects:
 if o.type!='MESH':continue
 bm=bmesh.new();bm.from_mesh(o.data)
 out[o.name]=[len(bm.faces),sum(len(f.verts)!=4 for f in bm.faces),sum(e.is_boundary for e in bm.edges),sum(f.calc_area()<1e-10 for f in bm.faces)]
 bm.free()
checks=0
for i in range(2,241):
 s.frame_set(i//2,subframe=(i%2)*.5)
 for o in s.objects:
  if o.type=='EMPTY':
   assert all(math.isfinite(x) for row in o.matrix_world for x in row)
   checks+=1
s.frame_set(1)
o=b.data.objects['Nod'];r=o.rotation_euler.copy();o.rotation_euler.z+=.3;b.context.view_layer.update();o.rotation_euler=r;b.context.view_layer.update()
assert abs(o.rotation_euler.z-r.z)<1e-6
report=dict(objects=len(out),totals=list(map(sum,zip(*out.values()))),matrix_checks=checks,fields=['faces','nonquad','boundary','zero_area'],meshes=out)
print(report['objects'],report['totals'],checks)
Path(b.data.filepath).with_name('mesh-review.json').write_text(json.dumps(report,indent=1))
for a in b.context.screen.areas:
 if a.type=='VIEW_3D':a.spaces.active.shading.type='MATERIAL'
b.ops.wm.save_as_mainfile(filepath=str(Path(b.data.filepath).with_name('Aba_Studio.blend')))
