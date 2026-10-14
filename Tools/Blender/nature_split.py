import bpy, bmesh, mathutils, math
exec(open(r"C:\Users\abdul\Desktop\Claude\RockBottomResort\Tools\Blender\partlib.py", encoding="utf-8").read())
SRC=r"C:\Users\abdul\Desktop\Claude\RockBottomResort\Assets\Models\3D Models\colorful+mushroom+3d+model.fbx"
ROWS=["Red","Green","Blue","CrystalBig","CrystalSmall"]

def load_and_islands():
    for x in list(bpy.data.objects): bpy.data.objects.remove(x, do_unlink=True)
    bpy.ops.import_scene.fbx(filepath=SRC)
    o=[x for x in bpy.data.objects if x.type=="MESH"][0]
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active=o
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)   # Z-up world, mushrooms standing
    bm=bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
    seen=set(); comp_of={}; comps=[]
    for v in bm.verts:
        if v.index in seen: continue
        st=[v]; seen.add(v.index); comp=[v.index]
        while st:
            c=st.pop()
            for e in c.link_edges:
                w=e.other_vert(c)
                if w.index not in seen: seen.add(w.index); st.append(w); comp.append(w.index)
        for i in comp: comp_of[i]=len(comps)
        comps.append(comp)
    def cell(ci):
        vs=[bm.verts[i].co for i in comps[ci]]; n=len(vs)
        x=sum(v.x for v in vs)/n; z=sum(v.z for v in vs)/n
        col=0 if x<-0.27 else (1 if x<0.0 else (2 if x<0.28 else 3))
        row=0 if z>=0.49 else (1 if z>=0.37 else (2 if z>=0.23 else (3 if z>=0.07 else 4)))
        return (row,col)
    cells=[cell(i) for i in range(len(comps))]
    face_comp=[comp_of[f.verts[0].index] for f in bm.faces]
    return o,bm,comps,cells,face_comp

def make_object(o,bm,face_idx,name):
    d=o.copy(); d.data=o.data.copy(); bpy.context.collection.objects.link(d)
    b2=bmesh.new(); b2.from_mesh(d.data); b2.faces.ensure_lookup_table()
    keep=set(face_idx); bmesh.ops.delete(b2,geom=[f for f in b2.faces if f.index not in keep],context="FACES")
    b2.to_mesh(d.data); b2.free(); d.name=name
    return d

def base_scale_export(d,name,target,mode="max",outdir=None):
    bpy.ops.object.select_all(action="DESELECT"); d.select_set(True); bpy.context.view_layer.objects.active=d
    d.location=(0,0,0); bpy.ops.object.transform_apply(location=True,rotation=False,scale=False)
    dim=d.dimensions
    ref = max(dim.x,dim.y) if mode=="xy" else (dim.z if mode=="z" else max(dim.x,dim.y,dim.z))
    s=target/ref; d.scale=(s,s,s); bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    bb=[d.matrix_world@mathutils.Vector(c) for c in d.bound_box]
    cx=sum(c.x for c in bb)/8; cy=sum(c.y for c in bb)/8; mz=min(c.z for c in bb)
    d.location=(-cx,-cy,-mz); bpy.ops.object.transform_apply(location=True,rotation=False,scale=False)
    d.name=name
    if outdir:
        bpy.ops.object.select_all(action="DESELECT"); d.select_set(True)
        bpy.ops.export_scene.fbx(filepath=outdir+"\\"+name+".fbx",use_selection=True,apply_unit_scale=True,apply_scale_options="FBX_SCALE_ALL",axis_forward="-Z",axis_up="Y",path_mode="STRIP")
    return tuple(round(v,3) for v in d.dimensions)
