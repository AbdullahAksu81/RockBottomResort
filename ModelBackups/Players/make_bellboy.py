# Bellboy (MakeHuman) stage 1: body + EMT uniform recoloured burgundy + oxford shoes; hands become white gloves. Run after exec(make_modular.py) -> ns
import bpy, os, json
R = r'C:\Users\abdul\Desktop\Claude\RockBottomResort\ModelBackups\Players'
OUT = r'C:\Users\abdul\Desktop\Claude\RockBottomResort\Assets\Models\Players\Bellboy'
os.makedirs(OUT, exist_ok=True)
MACRO = dict(gender=1.0, age=0.55, muscle=0.15, weight=0.12, proportions=0.5, height=0.66)

DJ = r'C:\Users\abdul\AppData\Roaming\Blender Foundation\Blender\5.2\extensions\.user\blender_org\mpfb\data\clothes\toigo_suit_with_dinner_jacket\SuitDinnerJacket.png'
def classify_suit(mk, suit):
    """Split the one-material dinner suit into Top(bordeaux) / Shirt / Black / Gold by UV island (the asset texture lays them out)."""
    import bmesh
    im = bpy.data.images.load(DJ); W, Hh = im.size; px = list(im.pixels)
    def samp(u, v):
        x = min(W - 1, max(0, int(u * W))); y = min(Hh - 1, max(0, int(v * Hh))); i = (y * W + x) * 4; return (px[i] + px[i + 1] + px[i + 2]) / 3
    for nm, hx in (('Shirt', '#F3F1E9'), ('Black', '#17171A'), ('Gold', '#EDCB61')): suit.data.materials.append(mk['flat_mat'](nm, hx))
    bm = bmesh.new(); bm.from_mesh(suit.data); bm.faces.ensure_lookup_table(); uvl = bm.loops.layers.uv.active
    key = lambda l: (round(l[uvl].uv.x, 4), round(l[uvl].uv.y, 4))
    seen = set(); cnt = {}; mw = suit.matrix_world
    for f in bm.faces:
        if f.index in seen: continue
        st = [f]; seen.add(f.index); fs = []
        while st:
            c = st.pop(); fs.append(c)
            for e in c.edges:
                for nf in e.link_faces:
                    if nf.index in seen or nf is c: continue
                    a = {key(x) for x in c.loops if x.vert in e.verts}; b = {key(x) for x in nf.loops if x.vert in e.verts}
                    if a == b: seen.add(nf.index); st.append(nf)
        us = [l[uvl].uv for q in fs for l in q.loops]; cu = sum(u.x for u in us) / len(us); cv = sum(u.y for u in us) / len(us)
        xs = [(mw @ v.co).x for q in fs for v in q.verts]; zs = [(mw @ v.co).z for q in fs for v in q.verts]; br = samp(cu, cv)
        if cv < 0.12 and cu > 0.6: m = 2                       # bow tie
        elif cu > 0.68 and cv > 0.25: m = 3                    # buttons
        elif br > 0.6 and len(fs) <= 12: m = 1                  # pocket square stays white
        elif br > 0.6 and len(fs) <= 90: m = 2                  # chest pocket welt
        elif br > 0.6: m = 1 if (max(abs(x) for x in xs) < 0.12 and min(zs) > 1.2) else 0   # shirt front/collar vs jacket body+sleeves
        else: m = 2 if len(fs) <= 90 else 0                    # small dark islands = pockets; lapels/trousers stay bordeaux
        for q in fs: q.material_index = m
        cnt[m] = cnt.get(m, 0) + len(fs)
    bm.to_mesh(suit.data); bm.free(); return cnt

def run(ns, height=None):
    mk, lp = ns['mk'], ns['lp']; m = dict(MACRO)
    if height is not None: m['height'] = height
    P = mk['mk']('Bellboy', m)
    P.update(top=dict(asset='toigo_suit_with_dinner_jacket', mat=('flat', '#7C1A32')), bottom=None,
             shoes='mindfront_shoes_oxford_male', hair=None, hair_col='#000000', skin='#CBB8AA', eye_color='brown', extras=[])
    mk['clear_all'](); mk['build2'](P)
    cnt = classify_suit(mk, bpy.data.objects['Human.toigo_suit_with_dinner_jacket'])
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(R, 'Bellboy_MakeHuman.blend'))
    n = lp['make']('Bellboy')
    ob = [o for o in bpy.data.objects if o.type == 'MESH'][0]
    zs = [(ob.matrix_world @ v.co).z for v in ob.data.vertices]; xs = [(ob.matrix_world @ v.co).x for v in ob.data.vertices]
    return dict(classes=cnt, faces=n, height=round(max(zs) - min(zs), 3), xmax=round(max(xs), 3), mats=[x.name for x in ob.data.materials])

# ---------- stage 2: gloves + accessories from the old Bellboy.fbx, fitted to the new body ----------
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
OLD = r'C:\Users\abdul\Desktop\Claude\RockBottomResort\Assets\Resources\Monsters\Bellboy.fbx'
def world_bake(o):
    mw = o.matrix_world.copy(); o.modifiers.clear(); o.parent = None
    for v in o.data.vertices: v.co = mw @ v.co
    o.matrix_world = Matrix()
def bb(o):
    c = [v.co for v in o.data.vertices]
    return Vector((min(p.x for p in c), min(p.y for p in c), min(p.z for p in c))), Vector((max(p.x for p in c), max(p.y for p in c), max(p.z for p in c)))
def mv(o, f):
    for v in o.data.vertices: v.co = f(v.co)
def fit(ns, height=None):
    r = run(ns, height)
    body = [o for o in bpy.data.objects if o.type == 'MESH'][0]; body.name = 'Body'
    lo, hi = bb(body); H = hi.z - lo.z
    # gloves: skin faces out at the hands
    gl = bpy.data.materials.new('Glove'); gl.diffuse_color = (0.93, 0.92, 0.9, 1); body.data.materials.append(gl); gi = len(body.data.materials) - 1
    si = [i for i, m in enumerate(body.data.materials) if m.name == 'Skin'][0]; ti = [i for i, m in enumerate(body.data.materials) if m.name == 'Top'][0]
    n = 0
    for p in body.data.polygons:
        if p.material_index == si and min(abs(body.data.vertices[i].co.x) for i in p.vertices) > hi.x - 0.20: p.material_index = gi; n += 1
    r['glove_faces'] = n
    # jacket surface for snapping
    vs = [v.co.copy() for v in body.data.vertices]; ps = [tuple(p.vertices) for p in body.data.polygons if p.material_index == ti]
    bvh = BVHTree.FromPolygons(vs, ps)
    # import the old model, bake world transforms
    before = set(bpy.data.objects.keys()); bpy.context.view_layer.objects.active = body; body.select_set(True)
    with bpy.context.temp_override(window=bpy.context.window_manager.windows[0]): bpy.ops.import_scene.fbx(filepath=OLD)
    old = {o.name: o for o in bpy.data.objects if o.name not in before}
    for o in old.values():
        if o.type == 'MESH': world_bake(o)
    arm = old['Bellboy_Rig']
    ohead_lo, ohead_hi = bb(old['Bellboy_Head']); obody_lo, _ = bb(old['Bellboy_Body']); oldH = ohead_hi.z - obody_lo.z
    # head parts: scale to the new head width, align top + centre
    hv = [v.co for v in body.data.vertices if v.co.z > hi.z - 0.17]
    nw = max(p.x for p in hv) - min(p.x for p in hv); ncx = (max(p.x for p in hv) + min(p.x for p in hv)) / 2; ncy = (max(p.y for p in hv) + min(p.y for p in hv)) / 2
    sh = nw / (ohead_hi.x - ohead_lo.x); oc = Vector(((ohead_hi.x + ohead_lo.x) / 2, (ohead_hi.y + ohead_lo.y) / 2, ohead_hi.z))
    nc = Vector((ncx, ncy, hi.z))
    for k in ('Bellboy_Mask', 'BB_Hat', 'BB_HatBand', 'BB_HatBand2'): mv(old[k], lambda c: nc + (c - oc) * sh)
    # torso parts: uniform scale about the feet, then snap onto the jacket
    sb = H / oldH; base0 = Vector((0, 0, obody_lo.z)); b2 = Vector((0, 0, lo.z))
    tor = []
    for k in tor: mv(old[k], lambda c: b2 + (c - base0) * sb)
    def center(o): a, b = bb(o); return (a + b) / 2
    for k in tor:
        o = old[k]; c = center(o)
        if k.startswith('BB_Button'):
            h = bvh.ray_cast(Vector((c.x, c.y - 1.0, c.z)), Vector((0, 1, 0)))
            if h[0]: d = Vector((0, h[0].y - 0.005 - c.y, 0)); mv(o, lambda q: q + d)
        elif k.startswith('BB_Epaulette'):
            h = bvh.ray_cast(Vector((c.x, c.y, c.z + 0.4)), Vector((0, 0, -1)))
            if h[0]: d = Vector((0, 0, h[0].z + 0.004 - c.z)); mv(o, lambda q: q + d)
        else:
            h = bvh.ray_cast(Vector((-1.0, c.y, c.z)), Vector((1, 0, 0)))
            if h[0]: d = Vector((h[0].x - 0.03 - c.x, 0, 0)); mv(o, lambda q: q + d)
    # group + join
    def join(names, nm):
        objs = [old[x] for x in names]
        for o in bpy.data.objects: o.select_set(False)
        for o in objs: o.select_set(True)
        with bpy.context.temp_override(active_object=objs[0], selected_editable_objects=objs, selected_objects=objs, object=objs[0]): bpy.ops.object.join()
        objs[0].name = nm; return objs[0]
    mask = old['Bellboy_Mask']; mask.name = 'Mask'
    hat = join(['BB_Hat', 'BB_HatBand', 'BB_HatBand2'], 'Hat')
    for o in list(bpy.data.objects):
        if o.name not in ('Body', 'Mask', 'Hat'): bpy.data.objects.remove(o, do_unlink=True)
    for o in (mask, hat):
        for p in o.data.polygons: p.use_smooth = True
    r.update(oldH=round(oldH, 3), sh=round(sh, 3), sb=round(sb, 3), newH=round(H, 3), head_w=round(nw, 3))
    objs = [body, mask, hat]
    for o in bpy.data.objects: o.select_set(False)
    for o in objs: o.select_set(True)
    win = bpy.context.window_manager.windows[0]
    with bpy.context.temp_override(window=win, active_object=body, selected_objects=objs, selected_editable_objects=objs, scene=bpy.context.scene, view_layer=bpy.context.view_layer):
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'Bellboy_Static.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, path_mode='AUTO')
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(R, 'Bellboy_Final.blend'))
    r['parts'] = {o.name: len(o.data.polygons) for o in objs}; r['mats'] = {o.name: [m.name for m in o.data.materials] for o in objs}
    return r
