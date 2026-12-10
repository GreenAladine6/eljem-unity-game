"""Generate the approved estimated 64-bay facade in Blender.

Run only in Blender on ElJem_Phase12_2_2_D1_Interface_Corrected.blend.
All outputs are isolated in collection 30_ESTIMATED_COMPLETED_FACADE.
"""
import bpy, bmesh, math, hashlib, os
from mathutils import Vector

SOURCE = r"C:\Users\doura\Documents\blender\ElJem_Phase12_2_2_D1_Interface_Corrected.blend"
BACKUP = r"C:\Users\doura\Documents\blender\ElJem_Phase12_2_2_Finish_Prework_D1_20261112.blend"
OUTPUT = r"C:\Users\doura\Documents\blender\ElJem_Completed_Facade_Presentation.blend"
REPORT = r"C:\Users\doura\Documents\blender\ElJem_Completed_Facade_Presentation_Report.txt"
A, B, TOL, TAU = 73.95, 61.10, 0.001, 2.0*math.pi
OPENING_ARC_M = 6.0432
LEVELS = {
    1: dict(base=.004, spring=10.646, entlo=14.404, enthi=15.604),
    2: dict(base=15.604, spring=22.346, entlo=25.904, enthi=26.504),
    3: dict(base=26.504, spring=32.146, entlo=35.700, enthi=36.200),
}

def fingerprint_originals():
    h=hashlib.sha256(); seen=set()
    cols=sorted((c for c in bpy.data.collections if c.name[:2].isdigit() and 0<=int(c.name[:2])<=28),key=lambda c:c.name)
    for c in cols:
        h.update(c.name.encode())
        for o in sorted(c.objects,key=lambda x:x.name):
            if o.name in seen: continue
            seen.add(o.name); h.update(o.name.encode())
            h.update(repr(tuple(round(x,9) for row in o.matrix_world for x in row)).encode())
            if o.type=='MESH':
                for v in o.data.vertices: h.update(repr(tuple(round(x,9) for x in v.co)).encode())
                for p in o.data.polygons: h.update(repr(tuple(p.vertices)).encode())
    return h.hexdigest()

def ellipse(t,a=A,b=B): return Vector((a*math.cos(t),b*math.sin(t)))
def wrap(t): return t % TAU
def normal(t): return Vector((math.cos(t)/A,math.sin(t)/B)).normalized()
def speed(t): return math.sqrt((A*math.sin(t))**2+(B*math.cos(t))**2)
def arc(t0,dt):
    n=12; h=dt/n; s=speed(t0)+speed(t0+dt)
    for k in range(1,n): s+=(4 if k%2 else 2)*speed(t0+k*h)
    return s*h/3
def signed_arc(t0,t1):
    d=(t1-t0+math.pi)%TAU-math.pi
    return 0.0 if abs(d)<1e-12 else math.copysign(abs(arc(t0,d)),d)
def theta_from_arc(t0,s):
    if abs(s)<1e-10:return wrap(t0)
    sign=1 if s>0 else -1; lo=0.0; hi=.15
    for _ in range(28):
        m=(lo+hi)/2
        if abs(arc(t0,sign*m))<abs(s):lo=m
        else:hi=m
    return wrap(t0+sign*(lo+hi)/2)
def arc_mid(t0,t1):
    d=(t1-t0)%TAU; target=arc(t0,d)/2; lo=0.0; hi=d
    for _ in range(28):
        m=(lo+hi)/2
        if arc(t0,m)<target:lo=m
        else:hi=m
    return wrap(t0+(lo+hi)/2)
def bay_flanks(i):
    o=bpy.data.objects[f"P12_2_Pier_B{i:02d}_L1_C01"]; pts=set()
    for v in o.data.vertices:
        p=o.matrix_world@v.co; pts.add((round(p.x,6),round(p.y,6)))
    pts=sorted(pts,key=lambda p:(p[0]/A)**2+(p[1]/B)**2,reverse=True)[:2]
    pts=sorted(pts,key=lambda p:wrap(math.atan2(p[1]/B,p[0]/A)))
    p0,p1=Vector(pts[0]),Vector(pts[1]); t0=wrap(math.atan2(p0.y/B,p0.x/A)); t1=wrap(math.atan2(p1.y/B,p1.x/A))
    if (t1-t0)%TAU>math.pi: p0,p1=p1,p0; t0,t1=t1,t0
    d=(t1-t0)%TAU
    if d>math.pi: raise RuntimeError(f"Invalid flank interval bay {i}")
    return dict(left=t0,right=t1,center=wrap(t0+d/2),span=d,p0=p0,p1=p1)

def mesh_from_components(name,components):
    vs=[]; fs=[]
    for v,f in components:
        off=len(vs);vs.extend(v);fs.extend(tuple(i+off for i in face) for face in f)
    me=bpy.data.meshes.new(name+"_Mesh"); me.from_pydata(vs,[],fs); me.update(); return me
def sector(t0,t1,z0,z1,radial_depth=1.5,n=16,outer_offset=0.0):
    d=(t1-t0)%TAU
    if d<1e-9:d=TAU
    vs=[]
    for j in range(n+1):
        t=wrap(t0+d*j/n); po=ellipse(t)+normal(t)*outer_offset; pi=ellipse(t)+normal(t)*(outer_offset-radial_depth)
        vs.extend([(po.x,po.y,z0),(po.x,po.y,z1),(pi.x,pi.y,z0),(pi.x,pi.y,z1)])
    fs=[]
    for j in range(n):
        a=4*j;b=a+4
        fs.extend([(a,b,b+1,a+1),(a+2,a+3,b+3,b+2),(a+1,b+1,b+3,a+3),(a,b,b+2,a+2)])
    b=4*n;fs.extend([(0,1,3,2),(b,b+2,b+3,b+1)])
    return vs,fs
def add_mesh(name,coll,verts,faces,props):
    me=bpy.data.meshes.new(name+"_Mesh");me.from_pydata(verts,[],faces);me.update()
    ob=bpy.data.objects.new(name,me);coll.objects.link(ob)
    for k,v in props.items():ob[k]=v
    return ob

def run():
    if bpy.data.filepath!=SOURCE: raise RuntimeError("Wrong active source: "+bpy.data.filepath)
    if not os.path.exists(BACKUP): raise RuntimeError("Required prework backup is absent")
    if os.path.exists(OUTPUT) or os.path.exists(REPORT): raise RuntimeError("Refusing to overwrite output or report")
    if bpy.data.collections.get('30_ESTIMATED_COMPLETED_FACADE'): raise RuntimeError("Generated collection already exists; refusing duplicate build")
    fp0=fingerprint_originals()
    measured=[bay_flanks(i) for i in range(64)]; centers=[r['center'] for r in measured]
    steps=[(centers[(i+1)%64]-centers[i])%TAU for i in range(64)]
    if min(steps)<=0 or max(steps)>.2: raise RuntimeError(f"Nonmonotonic/nonuniform C01 order: {min(steps)}, {max(steps)}")
    # D1 prototype opening arc is held at 6.0432m; C01 supplies the bay centers.
    # The measured C01 edge pairs vary in width and are not used as a surveyed opening profile.
    rows=[]
    for r in measured:
        left=theta_from_arc(r['center'],-OPENING_ARC_M/2);right=theta_from_arc(r['center'],OPENING_ARC_M/2)
        rows.append(dict(r,left=left,right=right,span=(right-left)%TAU))
    boundaries=[arc_mid(centers[i],centers[(i+1)%64]) for i in range(64)]
    # Prototype basis and profile traces from the diagnostic Bay08 arches.
    srcrow=rows[8]; st=(srcrow['p1']-srcrow['p0']).normalized(); sn=normal(srcrow['center']); base=ellipse(srcrow['center'])
    templates={}; profs={}
    for L in (1,2,3):
        ob=bpy.data.objects[f'P12_2_2_Arch_Bay08_L{L}']; pts=[ob.matrix_world@v.co for v in ob.data.vertices]
        ss=[]; rr=[]; zz=[]; source_spring=min(p.z for p in pts)
        for p in pts:
            v=Vector((p.x,p.y))-base; ss.append(v.dot(st)); rr.append(v.dot(sn)); zz.append(p.z-source_spring)
        templates[L]=ob;profs[L]=dict(s=ss,r=rr,z=zz,spring=source_spring,even0=ss[0],even1=ss[48],odd0=ss[1],odd1=ss[49])
    root=bpy.data.collections.new('30_ESTIMATED_COMPLETED_FACADE');bpy.context.scene.collection.children.link(root)
    coll={}
    for suf in ('ARCHES','ASHLAR_SPANDRELS','PIER_CELLS','ENGAGED_COLUMNS','ENTABLATURE_SEGMENTS'):
        c=bpy.data.collections.new('30_'+suf);root.children.link(c);coll[suf]=c
    counts={k:0 for k in coll};seam_errors=[];all_arch=[]
    for bay,row in enumerate(rows):
        leftb=boundaries[(bay-1)%64];rightb=boundaries[bay]
        lb=signed_arc(row['center'],leftb); rb=signed_arc(row['center'],rightb)
        ol=signed_arc(row['center'],row['left']);orr=signed_arc(row['center'],row['right'])
        for L,lev in LEVELS.items():
            pr=profs[L];src=templates[L]
            vv=[]
            for idx in range(len(src.data.vertices)):
                k=idx%50;par=k%2;s=pr['s'][idx];ro=pr['r'][idx]
                face=idx//50
                if par==1 and k in (1,49):
                    # Canonicalize the two copies of each shared inter-bay spring endpoint.
                    ro=(pr['r'][face*50+1]+pr['r'][face*50+49])*.5
                if par==0:
                    s0=pr['s'][face*50];s1=pr['s'][face*50+48]
                    q=(s-s0)/(s1-s0); ss=ol+q*(orr-ol)
                else:
                    s0=pr['s'][face*50+1];s1=pr['s'][face*50+49]
                    q=(s-s0)/(s1-s0); ss=lb+q*(rb-lb)
                th=theta_from_arc(row['center'],ss);xy=ellipse(th)+normal(th)*ro
                vv.append((xy.x,xy.y,pr['z'][idx]+lev['spring']))
            faces=[tuple(p.vertices) for p in src.data.polygons]
            nm=f'FF_Arch_Bay{bay:02d}_L{L}'
            ob=add_mesh(nm,coll['ARCHES'],vv,faces,dict(evidence_class='ESTIMATED',role='remapped arcade arch',bay=bay,level=L,provisional=True))
            counts['ARCHES']+=1;all_arch.append(ob)
            # Ashlar spandrel strip: bottom uses the two exact extrados chains of the remapped arch.
            pv=[]
            for j in range(25):
                idx=1+2*j; front=Vector(vv[idx]);back=Vector(vv[idx+50])
                tf=theta_from_arc(row['center'],lb+(pr['s'][idx]-pr['s'][1])/(pr['s'][49]-pr['s'][1])*(rb-lb))
                tb=theta_from_arc(row['center'],lb+(pr['s'][idx+50]-pr['s'][51])/(pr['s'][99]-pr['s'][51])*(rb-lb))
                topf=ellipse(tf);topb=ellipse(tb)+normal(tb)*(-1.5)
                pv.extend([tuple(front),tuple(back),(topf.x,topf.y,lev['entlo']),(topb.x,topb.y,lev['entlo'])])
            pf=[]
            for j in range(24):
                a=4*j;b=a+4
                pf.extend([(a,a+2,b+2,b),(a+1,b+1,b+3,a+3),(a,a+1,b+1,b),(a+2,b+2,b+3,a+3)])
            pf.extend([(0,2,3,1),(96,97,99,98)])
            nm=f'FF_Spandrel_Bay{bay:02d}_L{L}'
            po=add_mesh(nm,coll['ASHLAR_SPANDRELS'],pv,pf,dict(evidence_class='ESTIMATED',interpretation='User-approved ashlar infill hypothesis; archaeological status unverified',bay=bay,level=L,provisional=True))
            counts['ASHLAR_SPANDRELS']+=1
            # Side pier cells terminate at spring level; they occupy the measured left and right flanks.
            parts=[sector(leftb,row['left'],lev['base'],lev['spring'],1.5,8,.10),sector(row['right'],rightb,lev['base'],lev['spring'],1.5,8,.10)]
            nm=f'FF_PierCell_Bay{bay:02d}_L{L}';pm=mesh_from_components(nm,parts)
            pobj=bpy.data.objects.new(nm,pm);coll['PIER_CELLS'].objects.link(pobj)
            pobj['evidence_class']='ESTIMATED';pobj['interpretation']='Parametric radial side masonry cell within Phase 11B ellipse';pobj['bay']=bay;pobj['level']=L;pobj['provisional']=True
            counts['PIER_CELLS']+=1
            # Entablature segment; shared analytical ellipse endpoints at each nonuniform boundary.
            ev,ef=sector(leftb,rightb,lev['entlo'],lev['enthi'],1.5,24)
            nm=f'FF_Entablature_Bay{bay:02d}_L{L}'
            eo=add_mesh(nm,coll['ENTABLATURE_SEGMENTS'],ev,ef,dict(evidence_class='ESTIMATED',role='parametric entablature segment',bay=bay,level=L,z_range_m=f"{lev['entlo']:.3f}-{lev['enthi']:.3f}",provisional=True))
            counts['ENTABLATURE_SEGMENTS']+=1
            # One variable-width shared half-round engaged column at the inter-opening boundary.
            gap=(rows[(bay+1)%64]['left']-row['right'])%TAU; gapm=arc(row['right'],gap); width=gapm
            t=rightb; cv=[]; n=16; outline=[]
            # Back chord reuses the exact angular stations of both adjacent pier meshes.
            left_open=row['right'];right_open=rows[(bay+1)%64]['left']
            dleft=(t-left_open)%TAU;dright=(right_open-t)%TAU
            back_t=[wrap(left_open+dleft*q/8) for q in range(9)]
            back_t.extend(wrap(t+dright*q/8) for q in range(1,9))
            for th in back_t:
                p=ellipse(th)+normal(th)*.10;outline.append((p.x,p.y))
            # Semicircular front profile protrudes outward; no volumetric penetration into masonry.
            for q in range(1,n):
                phi=math.pi*q/n; u=width*.5*math.cos(phi); ro=.10+width*.5*math.sin(phi)
                th=theta_from_arc(t,u); p=ellipse(th)+normal(th)*ro; outline.append((p.x,p.y))
            m=len(outline)
            for z in (lev['base'],lev['spring']):cv.extend([(x,y,z) for x,y in outline])
            cf=[(q,(q+1)%m,(q+1)%m+m,q+m) for q in range(m)]
            cf.extend([tuple(range(m-1,-1,-1)),tuple(range(m,2*m))])
            nm=f'FF_EngagedColumn_Gap{bay:02d}_{(bay+1)%64:02d}_L{L}'
            co=add_mesh(nm,coll['ENGAGED_COLUMNS'],cv,cf,dict(evidence_class='ESTIMATED',interpretation='Half-round engaged profile; assumed flush surface bearing on adjacent masonry',boundary=bay,level=L,gap_width_m=width,radial_embedment_m=0.0,provisional=True))
            counts['ENGAGED_COLUMNS']+=1
    # Mesh manifold audit for every generated asset.
    bad=[];face_total=0
    for key,c in coll.items():
        for ob in c.objects:
            bm=bmesh.new();bm.from_mesh(ob.data);boundary=sum(e.is_boundary for e in bm.edges);nonman=sum(not e.is_manifold for e in bm.edges);face_total+=len(bm.faces);bm.free()
            if boundary or nonman:bad.append((ob.name,boundary,nonman))
    fp1=fingerprint_originals()
    if fp0!=fp1: raise RuntimeError('Original collection 00-28 fingerprint changed')
    return dict(fp=fp1,counts=counts,bad=bad,faces=face_total,steps=steps,rows=rows,bounds=boundaries)

RESULT=run()
print('RESULT',RESULT['counts'],'objects',sum(RESULT['counts'].values()),'faces',RESULT['faces'],'manifold_failures',len(RESULT['bad']),'examples',RESULT['bad'][:5])
print('BAY_CENTER_SPACING_RAD',min(RESULT['steps']),max(RESULT['steps']),'opening_span_deg',min(r['span'] for r in RESULT['rows'])*180/math.pi,max(r['span'] for r in RESULT['rows'])*180/math.pi)
print('ORIGINAL_COLLECTIONS_00_28_FINGERPRINT',RESULT['fp'])
