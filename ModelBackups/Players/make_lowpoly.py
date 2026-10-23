import bpy, os, bmesh
from mathutils.bvhtree import BVHTree
ROOT = r'C:\Users\abdul\Desktop\Claude\RockBottomResort\ModelBackups\Players'
# clothing/hair/etc. targets (faces); body is trimmed first, then decimated
CLOTH = ('jacket', 'suit', 'shirt', 'top', 'pants', 'shorts', 'tank', 't-shirt')
SHOES = ('shoes', 'sneakers', 'sandals')
TARGET = {'Body': 2400, 'jacket': 2200, 'suit': 2800, 'shirt': 1400, 'top': 1400, 'tank': 1400, 't-shirt': 1400, 'pants': 1100, 'shorts': 700,
          'shoes': 450, 'sneakers': 450, 'sandals': 300, 'hair': 450, 'short': 450, 'ponytail': 450, 'bob': 450,
          'afro': 450, 'glasses': 300, 'optical': 300}
def tgt_for(n):
    for k, v in TARGET.items():
        if k.lower() in n.lower(): return v
def bake_mods(objs):
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
    for o in objs:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); o.modifiers.clear(); o.data = me
def make(name):
    bpy.ops.wm.open_mainfile(filepath=os.path.join(ROOT, name + '_MakeHuman.blend'))
    objs = [o for o in bpy.data.objects if o.type == 'MESH']
    for o in objs:
        if 'eyelash' in o.name: bpy.data.objects.remove(o, do_unlink=True)
    objs = [o for o in bpy.data.objects if o.type == 'MESH']
    for o in objs:
        if o.data.shape_keys: o.shape_key_clear() if False else None
    bake_mods(objs)
    body = [o for o in objs if o.name.endswith('_Body')][0]
    covers = [o for o in objs if any(k in o.name.lower() for k in CLOTH + SHOES)]
    # trim body faces hidden under clothing
    bm = bmesh.new(); verts = []; polys = []; off = 0
    for c in covers:
        m = c.data
        verts += [c.matrix_world @ v.co for v in m.vertices]
        polys += [tuple(i + off for i in p.vertices) for p in m.polygons]; off += len(m.vertices)
    bvh = BVHTree.FromPolygons(verts, polys)
    b = bmesh.new(); b.from_mesh(body.data); b.faces.ensure_lookup_table()
    kill = []; mw = body.matrix_world; nm = mw.to_3x3()
    b.verts.ensure_lookup_table(); hit = {}
    for v in b.verts:
        p = mw @ v.co; n = (nm @ v.normal).normalized()
        h = bvh.ray_cast(p + n * 0.002, n, 0.06)
        hit[v.index] = h[0] is not None
    for f in b.faces:
        if sum(hit[v.index] for v in f.verts) >= 0.6 * len(f.verts): kill.append(f)
    bmesh.ops.delete(b, geom=kill, context='FACES'); b.to_mesh(body.data); b.free()
    # push garments + hair outward a few mm so the skin cannot poke through
    HAIR = ('hair', 'short', 'ponytail', 'bob', 'afro')
    for o in [o for o in bpy.data.objects if o.type == 'MESH' and not o.name.endswith('_Body')]:
        nl = o.name.lower(); d = 0.0055 if any(k in nl for k in HAIR) else (0.006 if any(k in nl for k in CLOTH + SHOES) else 0.0)
        if d == 0.0: continue
        bm2 = bmesh.new(); bm2.from_mesh(o.data); bm2.normal_update()
        for v in bm2.verts: v.co += v.normal * d
        bm2.to_mesh(o.data); bm2.free()
    # decimate to targets
    for o in [o for o in bpy.data.objects if o.type == 'MESH']:
        t = tgt_for(o.name)
        if t and len(o.data.polygons) > t * 1.1:
            m = o.modifiers.new('Dec', 'DECIMATE'); m.ratio = t / len(o.data.polygons)
    bake_mods([o for o in bpy.data.objects if o.type == 'MESH'])
    parts = [o for o in bpy.data.objects if o.type == 'MESH']
    for o in bpy.data.objects: o.select_set(False)
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    with bpy.context.temp_override(active_object=parts[0], selected_editable_objects=parts, selected_objects=parts, object=parts[0]):
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active; ob.name = name + '_LP'
    for p in ob.data.polygons: p.use_smooth = True
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, name + '_LowPoly.blend'))
    return len(ob.data.polygons), len(ob.data.materials)
