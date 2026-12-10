import hashlib
import json
import math
from array import array
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector


ROOT = Path(bpy.data.filepath).parent
OUT = ROOT / 'ElJem_Phase12_6_1_Present_Day_Branch.blend'
SOURCE_SHA = '1140E7B1D9B072BD6BA07517A799D1A28CE2EA5C5668AF9D64D1160B18C2EC87'
AERIAL = 'https://www.google.com/maps/@35.29639,10.70694,408m/data=!3m1!1e3'
PAPER = 'https://d-nb.info/1231217847/34'
INP = 'https://www.inp2020.tn/periodiques/AFRICA10.pdf'
PHOTO = 'https://commons.wikimedia.org/wiki/File:Amphitheater_el_djem20260719_26.jpg'
CONSERV = 'https://www.inp2020.tn/en/2024/12/11/travaux_restauration_amphitheatre_el-jem/'
UNESCO = 'https://whc.unesco.org/en/list/38/'
C = bpy.data.collections
O = bpy.data.objects
SOUTH = (196, 329)


def fingerprint(meshes, objects, scenes, materials):
    h = hashlib.sha256()
    for name in sorted(meshes):
        mesh = bpy.data.meshes[name]
        h.update(name.encode())
        for elems, attr, stride, typ in ((mesh.vertices,'co',3,'f'),(mesh.loops,'vertex_index',1,'I'),
                                         (mesh.polygons,'loop_total',1,'I'),(mesh.polygons,'material_index',1,'I')):
            values = array(typ,[0])*(len(elems)*stride)
            elems.foreach_get(attr,values)
            h.update(values)
        h.update(repr([m.name if m else None for m in mesh.materials]).encode())
    for name in sorted(objects):
        ob = O[name]
        mods = [(m.name,m.type,m.object.name if m.type=='BOOLEAN' and m.object else None) for m in ob.modifiers]
        h.update(repr((name,ob.type,ob.data.name if ob.data else None,tuple(tuple(r) for r in ob.matrix_basis),
                       ob.parent.name if ob.parent else None,sorted(c.name for c in ob.users_collection),mods,
                       ob.hide_render,ob.hide_viewport)).encode())
        if ob.type == 'CAMERA':
            h.update(repr((ob.data.type,ob.data.lens,ob.data.ortho_scale,ob.data.clip_start,ob.data.clip_end)).encode())
    for name in sorted(scenes):
        scene = bpy.data.scenes[name]
        h.update(repr((name,scene.camera.name,sorted(c.name for c in scene.collection.children),
                       scene.render.engine,scene.render.resolution_x,scene.render.resolution_y,
                       scene.unit_settings.system,scene.unit_settings.scale_length)).encode())
    for name in sorted(materials):
        mat = bpy.data.materials[name]
        h.update(repr((name,tuple(mat.diffuse_color),mat.roughness,
                       sorted(n.name for n in mat.node_tree.nodes) if mat.node_tree else None)).encode())
    return h.hexdigest()


def collection(name, parent, category=None):
    coll = C.new(name)
    parent.children.link(coll)
    if category:
        coll['condition_category'] = category
    return coll


def record(coll, name, rating, basis, *sources):
    ob = O.new(name, None)
    coll.objects.link(ob)
    ob.hide_viewport = ob.hide_render = True
    ob['classification'] = rating
    ob['basis'] = basis
    ob['sources'] = '\n'.join(sources)
    return ob


def material(name, color):
    mat = bpy.data.materials.new('Present day | '+name)
    mat.diffuse_color = (*color,1)
    return mat


def solid(name, verts, faces, coll, mat, role, basis, *sources):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    assert not mesh.validate(), name
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold and e.is_contiguous for e in bm.edges), name
    assert all(f.calc_area()>1e-8 for f in bm.faces) and bm.calc_volume(signed=True)>0, name
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    mesh.materials.append(mat)
    ob = O.new(name,mesh)
    coll.objects.link(ob)
    ob['classification'] = 'ESTIMATED'
    ob['feature_evidence'] = 'DOCUMENTED'
    ob['fabric_status'] = role
    ob['basis'] = basis
    ob['sources'] = '\n'.join(sources)
    return ob


def loft(loops):
    n = len(loops[0])
    verts = [p for loop in loops for p in loop]
    faces = [tuple(reversed(range(n))),tuple(range((len(loops)-1)*n,len(loops)*n))]
    for layer in range(len(loops)-1):
        for i in range(n):
            j = (i+1)%n
            a,b = layer*n,(layer+1)*n
            faces.append((a+i,a+j,b+j,b+i))
    return verts,faces


def point(a,b,theta,off,z):
    c,s = math.cos(theta),math.sin(theta)
    nx,ny = c/a,s/b
    length = math.hypot(nx,ny)
    return (a*c+off*nx/length,b*s+off*ny/length,z)


def sweep(a,b,start,end,profile,steps=None):
    start,end=math.radians(start),math.radians(end)
    steps=steps or max(2,math.ceil(abs(end-start)/.04))
    return loft([[point(a,b,start+(end-start)*i/steps,off,z) for off,z in profile] for i in range(steps+1)])


def rectangle(lo, hi, z0,z1):
    return [(lo,z0),(hi,z0),(hi,z1),(lo,z1)]


def from_image(p):
    # Approximate registration of the north-up z19 mosaic to shared model axes.
    e,n = (p[0]-548)/4.2,(344-p[1])/4.2
    alpha = math.radians(11)
    return Vector((e*math.cos(alpha)+n*math.sin(alpha),-e*math.sin(alpha)+n*math.cos(alpha)))


def block_along(p,q,width,z0,z1):
    cross = (q-p).normalized().orthogonal()*width/2
    return loft([[(v.x,v.y,z) for v in (p-cross,p+cross,q+cross,q-cross)] for z in (z0,z1)])


assert not OUT.exists(), OUT
assert hashlib.sha256(Path(bpy.data.filepath).read_bytes()).hexdigest().upper()==SOURCE_SHA
manifest = {'meshes': list(bpy.data.meshes.keys()),'objects':list(O.keys()),'scenes':list(bpy.data.scenes.keys()),
            'materials':list(bpy.data.materials.keys())}
manifest['fingerprint'] = fingerprint(*(manifest[k] for k in ('meshes','objects','scenes','materials')))
roman = C['Roman-period architecture | Phase 12.5.9']
roman_collections = [roman,*roman.children_recursive]
manifest['roman_collections'] = {c.name:[sorted(c.objects.keys()),sorted(c.children.keys()),c.hide_viewport,c.hide_render] for c in roman_collections}
pd = C['30_02_PRESENT_DAY']
old_sector = C['P12_4_SECTOR_01']
legacy_est = C['ESTIMATED']
ancient = C['ANCIENT_SURVIVING']
losses = C['MISSING_DOCUMENTED']
losses.name = 'DOCUMENTED_LOSSES'
unknown = C['UNKNOWN']
modern = collection('MODERN_RESTORATION',pd,'MODERN_RESTORATION')
damaged = collection('DAMAGED_OR_FRAGMENTARY',pd,'DAMAGED_OR_FRAGMENTARY')
estimated = collection('ESTIMATED',pd,'ESTIMATED')
refs = collection('PRESENT_DAY_REFERENCES',pd,'PRESENT_DAY_REFERENCES')
for c in (ancient,losses,unknown):
    c['condition_category'] = c.name
archive = collection('90 Prior present-day studies',refs)
archive.hide_viewport = archive.hide_render = True
for prior in (old_sector,legacy_est):
    archive.children.link(prior)
    pd.children.unlink(prior)
pd['source_checkpoint'] = Path(bpy.data.filepath).name
pd['source_sha256'] = SOURCE_SHA
pd['state_status'] = 'Selective present-day model. Unmodeled areas remain unknown unless separately recorded as documented losses.'
pd['registration'] = 'North-up z19 aerial mosaic fitted to arena center and main axis. Project +X points approximately 11° north of east. Approximate sector registration, no survey control or travée translation.'
pd.hide_viewport = pd.hide_render = False


def layer_find(layer,name):
    if layer.name==name: return layer
    for child in layer.children:
        found=layer_find(child,name)
        if found: return found
    return None


for scene in bpy.data.scenes:
    for layer in scene.view_layers:
        node=layer_find(layer.layer_collection,pd.name)
        if node: node.exclude=True

surviving_stone=material('Surviving sandstone envelope',(.70,.55,.36))
fragment_stone=material('Exposed masonry with unresolved fabric',(.56,.43,.30))
restored_stone=material('Reassembled cavea and modern access',(.55,.61,.61))
podium_stone=material('Arena edge and podium envelope',(.70,.59,.43))

# Surviving southern envelope. Arches are openings in new wall solids, from photograph proportions.
facade = collection('South arcades | Levels I–III',ancient)
facade['basis'] = 'Surviving southern arc in north-up imagery and southeast elevation in Rodríguez-Pascua et al. Fig. 2a. Existing repairs within the standing envelope are unregistered.'
facade_props = ((0,10.9,4.9,1.85,1.72,(196,329)),(10.9,21.25,4.45,1.63,1.6,(199,323)),
                (21.25,30.9,3.45,1.45,1.36,(210,314)))
span_total=23
spacing=(SOUTH[1]-SOUTH[0])/span_total
facade_counts=[]
for level,(base,top,spring,rise,half_width,extent) in enumerate(facade_props,1):
    coll=collection(f'Level {level} | surviving wall envelope',facade)
    count=0
    for i in range(span_total):
        a,b=SOUTH[0]+i*spacing,SOUTH[0]+(i+1)*spacing
        if a<extent[0] or b>extent[1]: continue
        center=(a+b)/2
        theta=math.radians(center)
        per_rad=math.hypot(73.95*math.sin(theta),61.1*math.cos(theta))
        half=math.degrees(half_width/per_rad)
        # The profile stations are explicit at arch jambs to prevent partially filled openings.
        stations=[(a,base),(center-half,base),(center-half,base+spring)]
        for j in range(1,24):
            v=math.pi*(1-j/24)
            stations.append((center+half*math.cos(v),base+spring+rise*math.sin(v)))
        stations.extend(((center+half,base+spring),(center+half,base),(b,base)))
        # Two jamb stations share an angle. Use a wall polygon along the arch, extruded radially.
        outline=stations+[(b,top),(a,top)]
        loops=[[point(73.95,61.1,math.radians(t),offset,z) for t,z in outline] for offset in (-1.65,.62)]
        # Triangulate the curved planar development in 2D, then sweep its connectivity to the ellipse.
        from mathutils.geometry import tessellate_polygon
        flat=[Vector((t,0,z)) for t,z in outline]
        caps=tessellate_polygon([flat])
        verts=[p for loop in loops for p in loop]
        n=len(outline)
        faces=caps+[tuple(j+n for j in reversed(f)) for f in caps]
        faces.extend((j,(j+1)%n,(j+1)%n+n,j+n) for j in range(n))
        ob=solid(f'PD South L{level} | span {count+1:02d}',verts,faces,coll,surviving_stone,'SURVIVING ENVELOPE; repair boundaries unknown',
                 'Arc extent from imagery; opening dimensions and individual spacing are estimated from the visible rhythm and project ellipse. Span IDs are local to this study.',PAPER,AERIAL)
        ob['plan_angle_deg']=[a,b]
        ob['level']=level
        count+=1
    facade_counts.append(count)

# Visible low masonry in the northern breach. The 1980s campaign rebuilt a number of these
# piers, but this plan trace cannot identify which individual masses contain rebuilt fabric.
fragment_run=collection('Northern breach | Pier remnants and exposed radial walls',damaged)
pier_plan=[(369,133),(397,124),(427,112),(460,103),(493,99),(526,97),(559,96),(594,96)]
wall_plan=[((376,145),(425,211)),((410,136),(453,199)),((445,128),(479,191)),((479,123),(506,181)),
           ((515,120),(530,176)),((551,117),(552,172)),((589,119),(576,175))]
for i, (u,v) in enumerate(pier_plan,1):
    center=from_image((u,v))
    d=Vector((center.x/73.95**2,center.y/61.1**2)).normalized()
    verts,faces=block_along(center-1.05*d, center+1.1*d, 2.35,0,2.2)
    solid(f'PD North breach | low pier {i:02d}',verts,faces,fragment_run,fragment_stone,'FRAGMENTARY / REPAIR ATTRIBUTION UNKNOWN',
          f'Center traced from aerial mosaic pixel ({u}, {v}); measured-height and stone phase data unavailable. Geometry is a low footprint envelope.',AERIAL,INP)
for i,(a,b) in enumerate(wall_plan,1):
    solid(f'PD North breach | exposed radial wall {i:02d}',*block_along(from_image(a),from_image(b),1.65,0,4.0),
          fragment_run,fragment_stone,'EXPOSED STRUCTURE / REPAIR ATTRIBUTION UNKNOWN',
          f'Visible radial masonry traced from aerial mosaic {a} to {b}. Wall width and uniform display height are estimated.',AERIAL)

# Reconstructed cavea seating and modern ramp with a north breach material distinction.
seats=collection('North cavea | Rebuilt seating and circulation',modern)
ramp=collection('West major axis | Modern access ramp',modern)
north_podium=collection('Arena perimeter | Observed interior strip',estimated)
for a,b in [(42,91),(92.5,132)]:
    solid(f'PD Podium | {a:g}–{b:g} degrees',*sweep(32,19.5,a,b,rectangle(0,1.05,0,2.85)),north_podium,podium_stone,
          'PODIUM ENVELOPE / REPAIR BOUNDARIES UNKNOWN','Photographed lower arena-facing wall. Interior sector model leaves openings and coping details unassigned.',PHOTO,UNESCO)
    solid(f'PD Arena surface | {a:g}–{b:g} degrees',*sweep(32,19.5,a,b,rectangle(-4.1,0,-.20,0)),north_podium,podium_stone,
          'VISIBLE ARENA EDGE','A partial apron represents the photographed arena edge. The interior of the arena, temporary stage and current underground openings are outside this mesh.',PHOTO,AERIAL)


def seat_profile(radial, elevation, rows, tread, riser, bottom):
    profile=[(radial,bottom),(radial+rows*tread,bottom)]
    for i in range(rows-1,-1,-1):
        top=elevation+(i+1)*riser
        profile.extend(((radial+(i+1)*tread,top),(radial+i*tread,top)))
    return profile


for start,end in ((53,88),(90,125)):
    for level,data in enumerate(((1.05,2.85,9,.68,.35,2.4),(8.72,6.0,7,.67,.38,5.6)),1):
        solid(f'PD Rebuilt cavea | tier {level} | {start}–{end}',*sweep(32,19.5,start,end,seat_profile(*data)),seats,restored_stone,
              'MODERN REASSEMBLY / INCLUDES REUSED ANCIENT MATERIAL',
              'Selective central envelope of the identifiable restored northern cavea. Slim describes the first two maeniana at travées 50–54. Exact translated limits, rows and profiles are estimated.',INP,PHOTO,AERIAL)
solid('PD Rebuilt cavea | between-tier walkway',*sweep(32,19.5,53,125,rectangle(7.17,8.72,5.6,6.0)),seats,restored_stone,
      'MODERN REASSEMBLY','Visible break between restored seating tiers. Approximate platform only; the detailed visitor circulation is unresolved.',INP,PHOTO,AERIAL)
for level,args in enumerate(((1.05,2.85,18,.34,.175,2.4),(8.72,6.0,14,.335,.19,5.6)),1):
    solid(f'PD Rebuilt cavea | stair through tier {level}',*sweep(32,19.5,88,90,seat_profile(*args)),seats,restored_stone,
          'MODERN REASSEMBLY / STAIRS','Photograph shows circulation aisles in the rebuilt seats. This stair provides a representative physical connection between the two modeled treads.',PHOTO,INP)
access_start,access_end=from_image((226,426)),from_image((418,384))
solid('PD Modern west approach | ramp envelope',*block_along(access_start,access_end,5.2,-.22,.00),ramp,restored_stone,
      'MODERN ACCESS','Modern approach along west major axis documented by Slim (printed p. 335, n. 28) and visible in plan. The travel surface is a nominal grade datum; the actual incline is unknown.',INP,AERIAL)

records=[
    (losses,'Northern breach | upper exterior façade removed','DOCUMENTED','Absence of high exterior façade is visible between the low pier run and standing shoulders. Per-bay boundaries remain unresolved.',(AERIAL,PAPER,INP)),
    (losses,'Perimeter galleries | collapsed vaults at levels II and III','DOCUMENTED','Published Fig. 2d documents collapsed vaults and surviving springers. Exact locations in the project model remain unassigned.',(PAPER,)),
    (losses,'Western corridor | interrupted perimeter','DOCUMENTED','West opening is visible on aerial and separates the northern fragments from the extant southern arc.',(AERIAL,INP)),
    (unknown,'Northeast standing wall | floor count and openings','UNKNOWN','Aerial shows standing wall bands. Reliable elevation and bay condition could not be extracted.',(AERIAL,)),
    (unknown,'Eastern exterior | unregistered wall and restoration limits','UNKNOWN','Visible losses and low walls are recorded as a sector reference. Outer arcade profiles and modern interventions are unresolved.',(AERIAL,PAPER,INP)),
    (unknown,'Southern upper crest and shoulders | exact surviving condition','UNKNOWN','Coarse standing arc is modeled; individual truncations, missing voussoirs and the detailed ends remain unmapped.',(PAPER,AERIAL)),
    (unknown,'Restored facade piers and historic circulation vaults | boundaries','UNKNOWN','Printed pp. 331–335 record the work. The specific stones and intervention limits cannot be assigned to project spans.',(INP,)),
    (unknown,'Underground galleries | current condition and interventions','UNKNOWN','UNESCO documents surviving passages and INP reports contemporary works. No present-day geometry is assigned to their unregistered condition or openings.',(UNESCO,CONSERV)),
    (unknown,'Remaining cavea and arena | fabric, levels and current access','UNKNOWN','No reconstructed Roman tier, passage or hatch is carried into the present-day condition without evidence.',(PHOTO,CONSERV)),
    (refs,'North-up aerial mosaic | approximate plan traces','DOCUMENTED','Google imagery, z19 XYZ columns 277735–277738 and rows 207140–207142. Capture date not supplied by the tiles. Trace dimensions use approximate arena-axis alignment.',(AERIAL,)),
    (refs,'Rodríguez-Pascua et al. 2021 | Figure 2','DOCUMENTED','Published southeast exterior and archive of arch and upper gallery damage.',(PAPER,)),
    (refs,'Hédi Slim | AFRICA 10 restoration account','DOCUMENTED','Printed pp. 333–335 describe cavea, restored pier work and west ramp. Report reviewed against rendered PDF pages.',(INP,)),
    (refs,'Z Thomas | Arena and cavea, 19 July 2026','DOCUMENTED','Ground-level dated reference for extant arena walls and rebuilt seating. Camera azimuth and stone-phase boundaries not provided.',(PHOTO,)),
    (refs,'INP | 2024 conservation campaign','DOCUMENTED','Records work on the monument and its underground level. Public notice does not give spatial intervention limits.',(CONSERV,)),
]
for coll,name,rating,basis,sources in records:
    record(coll,name,rating,basis,*sources)
pd_meshes=[ob for ob in pd.all_objects if ob.type=='MESH' and ob.name.startswith('PD ')]


def workbench(scene):
    scene.render.engine='BLENDER_WORKBENCH'
    scene.render.resolution_x=1440
    scene.render.resolution_y=920
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'
    scene.unit_settings.system='METRIC'
    scene.unit_settings.scale_length=1
    scene.unit_settings.length_unit='METERS'
    shading=scene.display.shading
    shading.light='STUDIO'
    shading.color_type='MATERIAL'
    shading.show_cavity=True
    shading.cavity_type='BOTH'
    shading.cavity_ridge_factor=1.1
    shading.cavity_valley_factor=.85
    shading.show_shadows=True
    shading.background_type='WORLD'
    scene.world=bpy.data.worlds.new('Present-day inspection background')
    scene.world.color=(.081,.074,.066)


def camera(name,coll,position,target,scale):
    data=bpy.data.cameras.new(name)
    ob=O.new(name,data)
    coll.objects.link(ob)
    ob.location=position
    ob.rotation_euler=(Vector(target)-ob.location).to_track_quat('-Z','Y').to_euler()
    data.type='ORTHO'
    data.ortho_scale=scale
    data.clip_end=800
    return ob


inspection=bpy.data.scenes.new('PRESENT_DAY_INSPECTION')
inspection.collection.children.link(pd)
workbench(inspection)
cam_coll=collection('Present-day inspection cameras',inspection.collection)
views=[(1,'01 Exterior overview',(118,-173,99),(0,0,9),169),
       (40,'02 Front | Northern breach',(0,191,45),(0,0,7),163),
       (80,'03 Side | West access',(-200,-12,43),(0,0,8),137),
       (120,'04 Interior | Northern cavea',(34,-54,110),(0,12,1),103),
       (160,'05 Comparison | Both states',(0,-280,238),(0,0,8),343)]
for frame,name,pos,target,scale in views:
    cam=camera(name,cam_coll,pos,target,scale)
    mark=inspection.timeline_markers.new(name,frame=frame)
    mark.camera=cam
    if frame==1: inspection.camera=cam
inspection.frame_end=160
inspection.view_layers[0].name='Present day | Architecture'
comps=collection('Comparison | State instances',inspection.collection)
for name,source,x in (('Roman-period reconstruction',C['03 ESTIMATED | Built architecture'],-88),('Present-day reconstruction',pd,88)):
    wrapper=collection(f'Comparison visibility | {name}',comps)
    ob=O.new(name,None)
    wrapper.objects.link(ob)
    ob.instance_type='COLLECTION'
    ob.instance_collection=source
    ob.location.x=x
bpy.context.window.scene=inspection
inspection.view_layers.new('Comparison | Both states')
base=inspection.view_layers['Present day | Architecture']
compare=inspection.view_layers['Comparison | Both states']
bpy.context.view_layer.update()
base.layer_collection.children[comps.name].exclude=True
compare.layer_collection.children[pd.name].exclude=True
compare.use=False
inspection['view_switching']='Frames 1, 40, 80 and 120 in Present day | Architecture. For frame 160, select Comparison | Both states in the View Layer selector. Both state instances have individual collection visibility.'
inspection['source_sha256']=SOURCE_SHA

notes=bpy.data.texts.new('Phase 12.6.1 | Present-day evidence and controls')
notes.write('''EL JEM — PHASE 12.6.1 PRESENT-DAY BRANCH

The original Roman-period scenes are preserved. PRESENT_DAY_INSPECTION is independent.
Use frames 1, 40, 80 and 120 for the exterior, north front, west side and interior camera.
Select the Comparison | Both states view layer and frame 160 for the side-by-side view.
Each comparison state has its own collection visibility. The selected present-day state has
no dependency on Roman geometry. Its approximate outline uses the shared coordinate datum.

Warm stone is the estimated standing envelope or exposed masonry. Slate identifies modeled
modern restoration. Empty outlines in the branch record documented losses and unknowns.
Apparent gaps may represent model scope. The loss records identify the documented breaches.
Every built geometry object carries source links, feature evidence and an ESTIMATED rating.
''')
manifest['present_meshes']=[ob.name for ob in pd_meshes]
manifest['facade_counts']=facade_counts
assert fingerprint(*(manifest[k] for k in ('meshes','objects','scenes','materials')))==manifest['fingerprint']
bpy.context.window.scene=inspection
bpy.context.window.view_layer=base
inspection.frame_set(1)
if bpy.context.screen:
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.overlay.show_extras=False
            area.spaces.active.region_3d.view_perspective='CAMERA'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT),compress=True)
(ROOT/'.phase1261_manifest.json').write_text(json.dumps(manifest))
print('SAVED',len(pd_meshes),'architectural meshes; south arcades per level',facade_counts, 'present hierarchy',list(pd.children.keys()))
