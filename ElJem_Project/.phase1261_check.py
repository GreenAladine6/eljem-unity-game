import ast
import hashlib
import json
import math
from array import array
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree


root=Path(bpy.data.filepath).parent
C=bpy.data.collections
O=bpy.data.objects
manifest=json.loads((root/'.phase1261_manifest.json').read_text())
parsed=ast.parse((root/'.phase1261_build.py').read_text())
helpers=[node for node in parsed.body if isinstance(node,ast.FunctionDef) and node.name in ('fingerprint','point')]
exec(compile(ast.Module(body=helpers,type_ignores=[]),'<verification helpers>','exec'))
assert fingerprint(*(manifest[k] for k in ('meshes','objects','scenes','materials')))==manifest['fingerprint']
for name,baseline in manifest['roman_collections'].items():
    c=C[name]
    assert [sorted(c.objects.keys()),sorted(c.children.keys()),c.hide_viewport,c.hide_render]==baseline,name
pd=C['30_02_PRESENT_DAY']
assert pd in C['30_DUAL_STATE_RECONSTRUCTION'].children[:]
assert {c['condition_category'] for c in pd.children}=={'ANCIENT_SURVIVING','DOCUMENTED_LOSSES','MODERN_RESTORATION',
    'DAMAGED_OR_FRAGMENTARY','ESTIMATED','UNKNOWN','PRESENT_DAY_REFERENCES'}
models=[O[n] for n in manifest['present_meshes']]
assert len(models)>75 and len(set(ob.data for ob in models))==len(models)
assert all(ob.data.name not in manifest['meshes'] for ob in models)
for ob in models:
    assert ob.type=='MESH' and ob['classification']=='ESTIMATED' and ob['sources'] and ob['basis']
    bm=bmesh.new()
    bm.from_mesh(ob.data)
    assert all(e.is_manifold and e.is_contiguous and e.calc_length()>1e-5 for e in bm.edges),ob.name
    assert all(f.calc_area()>1e-8 for f in bm.faces) and bm.calc_volume(signed=True)>0,ob.name
    bm.free()
for category,rating in [('DOCUMENTED_LOSSES','DOCUMENTED'),('UNKNOWN','UNKNOWN')]:
    assert all(ob.type=='EMPTY' and ob['classification']==rating for ob in C[category].objects),category
assert all('MODERN' in ob['fabric_status'] for ob in C['MODERN_RESTORATION'].all_objects if ob.type=='MESH')

windows=0
for ob in models:
    if not ob.name.startswith('PD South L'):
        continue
    mesh=ob.data
    mesh.calc_loop_triangles()
    tree=BVHTree.FromPolygons([v.co for v in mesh.vertices],[tuple(p.vertices) for p in mesh.loop_triangles],all_triangles=True)
    t=math.radians(sum(ob['plan_angle_deg'])/2)
    bottom=min(v.co.z for v in mesh.vertices)
    top=max(v.co.z for v in mesh.vertices)
    direction=Vector(point(73.95,61.1,t,-2,0))-Vector(point(73.95,61.1,t,1,0))
    for z in (bottom+.15,bottom+1.8,bottom+3.1):
        p=point(73.95,61.1,t,1.4,z)
        assert tree.ray_cast(p,direction,4)[0] is None, ob.name
        windows+=1
    assert tree.ray_cast(point(73.95,61.1,t,1.4,top-.4),direction,4)[0] is not None,ob.name

scene=bpy.data.scenes['PRESENT_DAY_INSPECTION']
assert bpy.context.window.scene==scene
assert scene.unit_settings.system=='METRIC' and scene.unit_settings.scale_length==1
visible=set(ob.name for ob in scene.objects if ob.type=='MESH' and ob.visible_get())
assert visible==set(manifest['present_meshes']),(len(visible),len(manifest['present_meshes']))
roman=bpy.data.scenes['01 Complete exterior | Roman-period reconstruction']
assert not any(ob.visible_get(view_layer=roman.view_layers[0]) for ob in models)
assert [m.frame for m in sorted(scene.timeline_markers,key=lambda m:m.frame)]==[1,40,80,120,160]
comp=scene.view_layers['Comparison | Both states']
bpy.context.window.view_layer=comp
scene.frame_set(160)
assert scene.camera.name.startswith('05 Comparison')
both=comp.layer_collection.children['Comparison | State instances']
roman_vis=both.children['Comparison visibility | Roman-period reconstruction']
present_vis=both.children['Comparison visibility | Present-day reconstruction']
assert not roman_vis.exclude and not present_vis.exclude


def instances():
    bpy.context.view_layer.update()
    return {inst.parent.original.name for inst in bpy.context.evaluated_depsgraph_get().object_instances if inst.is_instance and inst.parent and inst.object.type=='MESH'}


assert {'Roman-period reconstruction','Present-day reconstruction'}<=instances()
roman_vis.exclude=True
assert 'Roman-period reconstruction' not in instances() and 'Present-day reconstruction' in instances()
roman_vis.exclude=False
present_vis.exclude=True
assert 'Present-day reconstruction' not in instances() and 'Roman-period reconstruction' in instances()
print(f'PASS {len(models)} new manifold meshes, {windows} open-arcade rays, two independent state toggles.')
print(f'PASS {len(manifest["objects"])} original objects, {len(manifest["meshes"])} original mesh datablocks, {len(manifest["materials"])} original materials, five original scenes; {len(manifest["roman_collections"])} Roman-period collections.')
