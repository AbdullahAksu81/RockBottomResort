import bpy, bmesh, mathutils, math, json, os
SRCDIR=r"C:\Users\abdul\Desktop\Claude\RockBottomResort\Assets\Models\3dmodels_allnew"
OUT=r"C:\Users\abdul\Desktop\Claude\RockBottomResort\Assets\Resources\CaveModels"
META=r"C:\Users\abdul\Desktop\Claude\RockBottomResort\Tools\Blender\previews\allnew"

def bbox(o):
    bb=[o.matrix_world@mathutils.Vector(c) for c in o.bound_box]
    return mathutils.Vector((min(c.x for c in bb),min(c.y for c in bb),min(c.z for c in bb))), mathutils.Vector((max(c.x for c in bb),max(c.y for c in bb),max(c.z for c in bb)))

def sel(o):
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active=o

def decimate(o, tf):
    n=len(o.data.polygons)
    if n<=tf: return n
    sel(o)
    m=o.modifiers.new("d","DECIMATE"); m.ratio=max(tf/n,0.0005)
    bpy.ops.object.modifier_apply(modifier="d")
    return len(o.data.polygons)

def process(fname, prefix, size_m, group=True, tf_single=3500, tf_max=3000, tf_min=250, export=True, mingroup_diag=0.0, force_hang=None, merge=True):
    for x in list(bpy.data.objects): bpy.data.objects.remove(x, do_unlink=True)
    bpy.ops.import_scene.fbx(filepath=SRCDIR+"\\"+fname)
    o=[x for x in bpy.data.objects if x.type=="MESH"][0]
    sel(o); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    s=size_m/max(o.dimensions); o.scale=(s,s,s); bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    parts=[o]
    if group:
        sel(o); bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.separate(type="LOOSE"); bpy.ops.object.mode_set(mode="OBJECT")
        parts=[x for x in bpy.data.objects if x.type=="MESH"]
        parts=[p for p in parts if len(p.data.polygons)>=20 or bpy.data.objects.remove(p,do_unlink=True)]
        parts=[x for x in bpy.data.objects if x.type=="MESH"]
        # union by bbox overlap
        bbs=[bbox(p) for p in parts]; par=list(range(len(parts)))
        def f(i):
            while par[i]!=i: par[i]=par[par[i]]; i=par[i]
            return i
        for i in range(len(parts)):
            for j in range(i+1,len(parts)):
                a,b=bbs[i],bbs[j]
                if merge and all(a[0][k]<=b[1][k] and b[0][k]<=a[1][k] for k in range(3)): par[f(i)]=f(j)
        groups={}
        for i in range(len(parts)): groups.setdefault(f(i),[]).append(parts[i])
        merged=[]
        for g in groups.values():
            if len(g)>1:
                bpy.ops.object.select_all(action="DESELECT")
                for x in g: x.select_set(True)
                bpy.context.view_layer.objects.active=g[0]; bpy.ops.object.join(); merged.append(g[0])
            else: merged.append(g[0])
        parts=merged
    res=[]
    diags=[(bbox(p)[1]-bbox(p)[0]).length for p in parts]
    md=max(diags)
    for p,dg in zip(parts,diags):
        if dg < mingroup_diag:
            bpy.data.objects.remove(p,do_unlink=True); continue
        if group: tf=int(tf_min+(tf_max-tf_min)*(dg/md))
        else: tf=tf_single
        before=len(p.data.polygons); after=decimate(p,tf)
        a,b=bbox(p); c=(a+b)/2; h=b.z-a.z
        def ext(zlo,zhi):
            vs=[(p.matrix_world@v.co) for v in p.data.vertices if zlo<=(p.matrix_world@v.co).z<=zhi]
            if not vs: return 0
            return (max(v.x for v in vs)-min(v.x for v in vs))*(max(v.y for v in vs)-min(v.y for v in vs))
        top=ext(b.z-0.2*h,b.z); bot=ext(a.z,a.z+0.2*h)
        hang = (top>bot*1.5) if force_hang is None else force_hang
        res.append(dict(p=p,before=before,after=after,dims=tuple(round(v,2) for v in (b-a)),cx=c.x,cz=c.z,hang=hang))
    res.sort(key=lambda r:(-round(r["cz"],1), r["cx"]))
    meta=[]
    for i,r in enumerate(res):
        p=r["p"]; name="%s_%02d"%(prefix,i)
        a,b=bbox(p); cx=(a.x+b.x)/2; cy=(a.y+b.y)/2; z=b.z if r["hang"] else a.z
        p.location=(p.location.x-cx,p.location.y-cy,p.location.z-z); sel(p); bpy.ops.object.transform_apply(location=True,rotation=False,scale=False)
        p.name=name
        if export:
            sel(p)
            bpy.ops.export_scene.fbx(filepath=OUT+"\\"+name+".fbx",use_selection=True,apply_unit_scale=True,apply_scale_options="FBX_SCALE_ALL",axis_forward="-Z",axis_up="Y",path_mode="STRIP")
        meta.append(dict(name=name,faces=r["after"],was=r["before"],dims=r["dims"],hang=bool(r["hang"]),sheet_x=round(r["cx"],3),sheet_z=round(r["cz"],3)))
    os.makedirs(META,exist_ok=True)
    json.dump(meta,open(META+"\\"+prefix+".json","w"),indent=1)
    return meta
