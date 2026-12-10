"""Export clean Unity model copies from the final Blender checkpoint.

Run this script from a background Blender session opened on the source.
The source file is never saved by the exporter.
"""
from collections import Counter, defaultdict
import hashlib
import json
import math
from pathlib import Path
import struct
import zlib

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree


source = Path(bpy.data.filepath)
expected = '6f6c2e25a9f55d849854161ce8ca854fdd909e36dc53a623df0c4320ed53557b'
if source.name != 'ElJem_Phase12_6_4_Present_Day_Underground.blend' or hashlib.sha256(source.read_bytes()).hexdigest() != expected:
    raise RuntimeError('Open the verified Phase 12.6.4 checkpoint before exporting.')
resources = source.parent / 'ElJem_Unity_Project' / 'Assets' / 'Resources'
models = resources / 'ElJemModels'
materials = resources / 'ElJemMaterials'
models.mkdir(parents=True, exist_ok=True)
materials.mkdir(parents=True, exist_ok=True)
C = bpy.data.collections
window = bpy.context.window


def visible(scene_name):
    scene = bpy.data.scenes[scene_name]
    window.scene = scene
    window.view_layer = scene.view_layers[0]
    return [ob for ob in scene.objects if ob.type == 'MESH' and ob.visible_get(view_layer=window.view_layer)]


roman_scene = '01 Complete exterior | Roman-period reconstruction'
day_scene = 'PRESENT_DAY_INTERIOR_INSPECTION'
stair_scene = 'PRESENT_DAY_UNDERGROUND_STAIR_STUDY'
vault_scene = 'PRESENT_DAY_UNDERGROUND_VAULT_STUDY'
roles = {}
for group in C['03 ESTIMATED | Built architecture'].children:
    category = {
        '01': 'Exterior', '02': 'Arena', '03': 'Cavea', '04': 'Galleries', '05': 'Underground', '06': 'Galleries',
    }[group.name[:2]]
    roles.update((ob.name, category) for ob in group.all_objects)


def day_role(name):
    if name.startswith('PD Underground'):
        return 'Underground'
    if name.startswith(('PD Exterior', 'PD South L', 'PD North breach')):
        return 'Exterior'
    if name.startswith(('PD Podium', 'PD Arena', 'PD Interior | Arena', 'PD Interior | Podium')):
        return 'Arena'
    if 'rebuild' in name.lower() or 'cavea' in name.lower() or 'Northern terrace' in name:
        return 'Cavea'
    if any(word in name.lower() for word in ('stair', 'approach', 'radial access', 'ramp')):
        return 'Stairs'
    return 'Galleries'


state_specs = {
    'Roman_ElJem': [(roman_scene, Vector((0, 0, 0)), None)],
    'PresentDay_ElJem': [
        (day_scene, Vector((0, 0, 0)), None),
        (stair_scene, Vector((120, -8, 0)), 'Stair_Study'),
        (vault_scene, Vector((120, 8, 0)), 'Vault_Study'),
    ],
}


def source_color(mat):
    if mat is None:
        return (.64, .55, .43)
    if mat.use_nodes and mat.node_tree:
        for node in mat.node_tree.nodes:
            if node.type == 'BSDF_PRINCIPLED' and not node.inputs['Base Color'].is_linked:
                return tuple(node.inputs['Base Color'].default_value)[:3]
    return tuple(mat.diffuse_color)[:3]


palette = {'Untinted stone': source_color(None)}
for specs in state_specs.values():
    for scene_name, _, _ in specs:
        for ob in visible(scene_name):
            for slot in ob.material_slots:
                if slot.material:
                    palette[slot.material.name] = source_color(slot.material)
slots = {name: i for i, name in enumerate(palette)}
width = max(8, 1 << (len(slots)*8-1).bit_length())


def srgb(linear):
    x = min(1, max(0, linear))
    return round(255 * (12.92*x if x <= .0031308 else 1.055*x**(1/2.4)-.055))


def png_chunk(key, data):
    return struct.pack('!I', len(data)) + key + data + struct.pack('!I', zlib.crc32(key + data))


row = b''.join(bytes(map(srgb, value))*8 for value in palette.values()).ljust(width*3, b'\x00')
png_file = b'\x89PNG\r\n\x1a\n' + png_chunk(b'IHDR', struct.pack('!2I5B', width, 8, 8, 2, 0, 0, 0))
png_file += png_chunk(b'sRGB', b'\x00') + png_chunk(b'IDAT', zlib.compress((b'\x00' + row)*8))
png_file += png_chunk(b'IEND', b'')
(materials / 'ElJem_MaterialPalette.png').write_bytes(png_file)
(materials / 'BlenderMaterialMap.json').write_text(json.dumps({
    'textureWidth': width, 'sourceColorsLinear': [
        {'name': n, 'slot': slots[n], 'rgb': list(rgb)} for n, rgb in palette.items()
    ]
}, indent=2), encoding='utf-8')


def bake_mesh(ob, depsgraph):
    evaluated = ob.evaluated_get(depsgraph)
    mesh = bpy.data.meshes.new_from_object(evaluated, preserve_all_data_layers=False, depsgraph=depsgraph)
    mesh.calc_loop_triangles()
    before = len(mesh.loop_triangles)
    bm = bmesh.new()
    try:
        bm.from_mesh(mesh)
        bmesh.ops.dissolve_limit(bm, angle_limit=.0012, use_dissolve_boundaries=False,
                                 verts=list(bm.verts), edges=list(bm.edges),
                                 delimit={'NORMAL', 'SHARP', 'MATERIAL'})
        bm.to_mesh(mesh)
    finally:
        bm.free()
    mesh.update()
    while mesh.uv_layers:
        mesh.uv_layers.remove(mesh.uv_layers[0])
    uv = mesh.uv_layers.new(name='ElJem_Palette')
    names = [mat.name if mat else 'Untinted stone' for mat in mesh.materials]
    for polygon in mesh.polygons:
        material_name = names[polygon.material_index] if polygon.material_index < len(names) else 'Untinted stone'
        u = (slots.get(material_name, 0) * 8 + 4) / width
        for index in polygon.loop_indices:
            uv.uv[index].vector = (u, .5)
    mesh.calc_loop_triangles()
    return mesh, before


def linked_empty(scene, name, parent=None):
    ob = bpy.data.objects.new(name, None)
    scene.collection.objects.link(ob)
    ob.parent = parent
    return ob


def polar(theta, offset):
    t = math.radians(theta)
    c, s = math.cos(t), math.sin(t)
    length = math.hypot(c/32, s/19.5)
    return (32*c+offset*c/32/length, 19.5*s+offset*s/19.5/length)


def anchor_requests(state):
    if state == 'Roman_ElJem':
        return {
            'Arena': ([(8, -8, 0), (0, -11, 0), (-8, 8, 0)], (-1, .15)),
            'Galleries': ([(x, y, 0) for y in (1, -1, 6, -6, 55, -55) for x in (68, 66, 64, 62, 58, 55, 51, 48, 43, 40, 0)], (0, 1)),
            'Underground': ([(x, y, -4) for x in (-9, 9, 0, -15, 16) for y in (.15, .65, -.5)], (1, 0)),
        }
    return {
        'Arena': ([(6, -5, 0), (0, 0, 0)], (-.1, -1)),
        'Galleries': ([(*polar(theta, 17.55), 0) for theta in (248, 243, 255)], (1, 0)),
        'Underground': ([(-5.33, 1.22, -4), (-4.1, 1.2, -4)], (1, 0)),
        'Stair_Study': ([(117.3, -8, -4), (117.7, -8, -4)], (1, 0)),
        'Vault_Study': ([(120.45, 8, -4), (120.9, 8, -4)], (1, 0)),
    }


def add_anchors(scene, root, objects, state):
    # Test exact evaluated model surfaces rather than guessing a floor height.
    # Build a local tree only for objects that can intersect each walking probe.
    caches, bounds = {}, {}
    for ob in objects:
        corners = [ob.matrix_world @ Vector(v) for v in ob.bound_box]
        bounds[ob] = (min(p.x for p in corners), max(p.x for p in corners),
                      min(p.y for p in corners), max(p.y for p in corners),
                      min(p.z for p in corners), max(p.z for p in corners))

    def ray(x, y, z, direction, distance):
        nearest = None
        for ob, (x0, x1, y0, y1, z0, z1) in bounds.items():
            if not (x0-.001 <= x <= x1+.001 and y0-.001 <= y <= y1+.001):
                continue
            if direction > 0 and (z1 < z or z0 > z+distance):
                continue
            if direction < 0 and (z0 > z or z1 < z-distance):
                continue
            if ob not in caches:
                mesh = ob.data
                caches[ob] = BVHTree.FromPolygons([ob.matrix_world @ v.co for v in mesh.vertices],
                    [tuple(p.vertices) for p in mesh.loop_triangles], all_triangles=True)
            point, normal, _, hit = caches[ob].ray_cast((x,y,z), (0,0,direction), distance)
            if point is not None and (nearest is None or hit < nearest[0]):
                nearest = hit, point, normal
        return nearest

    anchors = linked_empty(scene, 'Walk Destinations', root)
    report = {}
    for key, (candidates, look) in anchor_requests(state).items():
        for x, y, z in candidates:
            floor = ray(x, y, z+.12, -1, .22)
            if not floor or floor[2].z < .65:
                continue
            pz = floor[1].z
            checks = [(0,0),(.29,0),(-.29,0),(0,.29),(0,-.29)]
            if not all(ray(x+u, y+v, pz+.045, -1, .15) and
                       not ray(x+u, y+v, pz+.075, 1, 1.90) for u, v in checks):
                continue
            name = linked_empty(scene, 'Explore__'+key, anchors)
            name.location = (x,y,pz)
            toward = linked_empty(scene, 'ExploreLook__'+key, anchors)
            forward = Vector((*look, 0)).normalized()
            toward.location = Vector((x,y,pz)) + forward
            report[key] = [round(x, 4), round(y, 4), round(pz, 4)]
            break
        else:
            raise RuntimeError(f'No clear destination for {state}: {key}')
    return report


def export_state(state, specs):
    stage = bpy.data.scenes.new(state + ' FBX export')
    stage.unit_settings.system = 'METRIC'
    stage.unit_settings.scale_length = 1
    root = linked_empty(stage, state)
    parents = {}
    counts = Counter()
    before, after = 0, 0
    exports = []

    def group(name, parent):
        key = (name, parent.name)
        if key not in parents:
            parents[key] = linked_empty(stage, name, parent)
        return parents[key]

    for scene_name, offset, study in specs:
        objects = visible(scene_name)
        depsgraph = bpy.context.evaluated_depsgraph_get()
        for i, ob in enumerate(objects):
            name = ob.name
            if state == 'Roman_ElJem':
                category = roles[name]
                if 'stair' in name.lower():
                    category = 'Stairs'
            else:
                category = 'Studies' if study else day_role(name)
            leaf = group(category, root)
            if study:
                leaf = group(study, leaf)
            elif category == 'Exterior':
                origin = ob.matrix_world @ (sum((Vector(p) for p in ob.bound_box), Vector())/8)
                theta = math.atan2(origin.y, origin.x) % (2*math.pi)
                leaf = group('Sector_%02d' % (1+int(theta/(2*math.pi)*8)), leaf)
            mesh, tris = bake_mesh(ob, depsgraph)
            before += tris
            after += len(mesh.loop_triangles)
            if not mesh.polygons:
                raise RuntimeError('Empty evaluated architecture object: ' + name)
            # Names are globally unique in Blender. Rename only the transient
            # in-memory source object so the exported copy keeps its exact name.
            ob.name = '~source_' + str(len(exports))
            copy = bpy.data.objects.new(name, mesh)
            stage.collection.objects.link(copy)
            copy.parent = leaf
            copy.matrix_world = Matrix.Translation(offset) @ ob.matrix_world
            copy['source_object'] = name
            copy['source_classification'] = str(ob.get('classification', ''))
            exports.append(copy)
            counts[category] += 1
    window.scene = stage
    bpy.context.view_layer.update()
    anchors = add_anchors(stage, root, exports, state)
    bpy.context.view_layer.update()
    path = models / (state + '.fbx')
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=False, object_types={'EMPTY','MESH'},
                            apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
                            axis_forward='-Z', axis_up='Y', use_mesh_modifiers=False,
                            use_custom_props=True, mesh_smooth_type='OFF',
                            add_leaf_bones=False, bake_anim=False, use_triangles=True,
                            path_mode='STRIP')
    if not path.exists():
        raise RuntimeError(f'FBX export failed: {path}')
    print(f'{state} {len(exports)} named objects; {before:,} evaluated triangles -> {after:,}; {anchors}', flush=True)
    # Only one baked branch is retained in memory at a time.
    window.scene = bpy.data.scenes[day_scene]
    meshes = [ob.data for ob in exports]
    for ob in list(stage.objects):
        bpy.data.objects.remove(ob, do_unlink=True)
    bpy.data.scenes.remove(stage)
    for mesh in meshes:
        if mesh.users == 0:
            bpy.data.meshes.remove(mesh)
    return {'name': state, 'sourceObjects': len(exports), 'groups': counts,
            'trianglesBefore': before, 'trianglesExported': after, 'anchorsBlenderMetres': anchors}


report = [export_state(state, specs) for state, specs in state_specs.items()]
(models / 'ElJem_ExportManifest.json').write_text(json.dumps({'sourceSha256': expected, 'exports': report}, indent=2), encoding='utf-8')
