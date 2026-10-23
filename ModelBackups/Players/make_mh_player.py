# MakeHuman-based player builder (MPFB). Run in Blender after read_homefile(use_empty=True) in a SEPARATE call.
import bpy, bmesh, os, glob
from mathutils import Vector
from bl_ext.blender_org.mpfb.services.humanservice import HumanService as H
from bl_ext.blender_org.mpfb.services.targetservice import TargetService as T
from bl_ext.blender_org.mpfb.services.locationservice import LocationService as LS
ROOT = r"C:\Users\abdul\Desktop\Claude\RockBottomResort\ModelBackups\Players"
TEX = ROOT + r"\tex"

def hexlin(h): return tuple(((int(h[i:i+2], 16) / 255) ** 2.2) for i in (1, 3, 5))

def flat_mat(name, hexs, rough=0.9):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0]
    b.inputs['Base Color'].default_value = (*hexlin(hexs), 1); b.inputs['Roughness'].default_value = rough; return m

def tex_mat(name, img, scale):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree
    b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(img); t.interpolation = 'Closest'
    mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (scale, scale, scale); tc = nt.nodes.new('ShaderNodeTexCoord')
    nt.links.new(tc.outputs['UV'], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], t.inputs['Vector']); nt.links.new(t.outputs['Color'], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = 0.95; return m

def img_mat(name, img, alpha=False, scale=1.0):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree
    b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(img); t.interpolation = 'Linear'
    nt.links.new(t.outputs['Color'], b.inputs['Base Color']); b.inputs['Roughness'].default_value = 0.35 if not alpha else 0.9
    if alpha:
        nt.links.new(t.outputs['Alpha'], b.inputs['Alpha'])
        try: m.surface_render_method = 'BLENDED'
        except Exception: pass
    return m

def cut_region(bm, verts_ok, co, no):
    """Cut with a plane, but only inside the given vertex set (so a slanted plane cannot slice the torso)."""
    vs = [v for v in bm.verts if v.index in verts_ok]
    es = [e for e in bm.edges if e.verts[0].index in verts_ok and e.verts[1].index in verts_ok]
    fs = [f for f in bm.faces if all(v.index in verts_ok for v in f.verts)]
    bmesh.ops.bisect_plane(bm, geom=vs + es + fs, plane_co=co, plane_no=no, clear_outer=True, clear_inner=False)

def build(P):
    ud = LS.get_user_data('')
    d = T.get_default_macro_info_dict(); d.update(P['macro']); d['race'] = P['race']
    base = H.create_human(mask_helpers=False, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=True, scale=0.1, macro_detail_dict=d)
    for sub, typ in P['assets']:
        H.add_mhclo_asset(glob.glob(os.path.join(ud, sub, '*.mhclo'))[0], base, asset_type=typ, material_type='MAKESKIN', set_up_rigging=False)
    suit = bpy.data.objects['Human.' + P['suit']]
    bm = bmesh.new(); bm.from_mesh(suit.data); bm.verts.ensure_lookup_table()
    # sleeves: vertices close to the arm axis
    for s in (1, -1):
        dv = Vector((s * 0.58, 0, -0.82)).normalized(); sh = Vector((s * 0.20, 0, 1.40))
        ok = set()
        for v in bm.verts:
            r = v.co - sh; t = r.dot(dv)
            if t > 0.0 and (r - dv * t).length < 0.12: ok.add(v.index)
        cut_region(bm, ok, sh + dv * P['sleeve'], dv)
    # shorts: horizontal plane (legs only are below it)
    allv = {v.index for v in bm.verts if v.co.z < 0.9}
    cut_region(bm, allv, Vector((0, 0, P['short_z'])), Vector((0, 0, -1)))
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    # 1) drop the inner layer where the shirt covers the trousers (two stacked surfaces z-fight at the waist)
    from mathutils.bvhtree import BVHTree
    bm.faces.ensure_lookup_table(); bvh = BVHTree.FromBMesh(bm)
    inner = []
    for f in bm.faces:
        c = f.calc_center_median()
        if 0.84 < c.z < 1.08:
            hit = bvh.ray_cast(c + f.normal * 0.002, f.normal, 0.03)
            if hit[0] is not None: inner.append(f)
    bmesh.ops.delete(bm, geom=inner, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    # 2) connected pieces: drop tiny floating bits, the highest piece is the shirt, the other the shorts
    bm.verts.ensure_lookup_table(); seen = set(); comps = []
    for v0 in bm.verts:
        if v0.index in seen: continue
        st = [v0]; comp = []; seen.add(v0.index)
        while st:
            x = st.pop(); comp.append(x)
            for e in x.link_edges:
                y = e.other_vert(x)
                if y.index not in seen: seen.add(y.index); st.append(y)
        comps.append(comp)
    comps.sort(key=len, reverse=True)
    for comp in comps:
        if len(comp) < 0.25 * len(comps[0]): bmesh.ops.delete(bm, geom=comp, context='VERTS')
    bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
    # re-collect pieces by faces
    vi = {}; pieces = []
    for v0 in bm.verts:
        if v0.index in vi: continue
        st = [v0]; vi[v0.index] = len(pieces); n = 0
        while st:
            x = st.pop(); n += 1
            for e in x.link_edges:
                y = e.other_vert(x)
                if y.index not in vi: vi[y.index] = len(pieces); st.append(y)
        pieces.append(n)
    zmean = {}
    for v in bm.verts: zmean.setdefault(vi[v.index], []).append(v.co.z)
    shirt_piece = max(zmean, key=lambda k: sum(zmean[k]) / len(zmean[k])) if len(zmean) > 1 else None
    if shirt_piece is None: face_mat = [0 if f.calc_center_median().z > 0.9 else 1 for f in bm.faces]
    else: face_mat = [0 if vi[f.verts[0].index] == shirt_piece else 1 for f in bm.faces]
    print('suit pieces:', len(pieces), 'sizes', pieces)
    bm.to_mesh(suit.data); bm.free()
    suit.data.materials.clear()
    suit.data.materials.append(tex_mat('Shirt', TEX + '\\' + P['shirt_tex'], 3.0)); suit.data.materials.append(tex_mat('Shorts', TEX + '\\' + P['shorts_tex'], 3.0))
    for p, m in zip(suit.data.polygons, face_mat): p.material_index = m
    md = suit.modifiers.new('Hem', 'SOLIDIFY'); md.thickness = 0.008; md.offset = 1.0; md.use_even_offset = True
    with bpy.context.temp_override(object=suit, active_object=suit, selected_objects=[suit]): bpy.ops.object.modifier_apply(modifier='Hem')
    for m in list(base.modifiers):
        if m.type == 'MASK': base.modifiers.remove(m)
    g = base.vertex_groups['body']; keep = {v.index for v in base.data.vertices if any(vg.group == g.index and vg.weight > 0 for vg in v.groups)}
    bb = bmesh.new(); bb.from_mesh(base.data); bb.verts.ensure_lookup_table()
    bmesh.ops.delete(bb, geom=[v for v in bb.verts if v.index not in keep], context='VERTS'); bb.to_mesh(base.data); bb.free()
    def setmat(o, m): o.data.materials.clear(); o.data.materials.append(m)
    setmat(base, flat_mat('Skin', P['skin']))
    setmat(bpy.data.objects['Human.' + P['hair']], flat_mat('Hair', P['hair_col']))
    setmat(bpy.data.objects['Human.' + P['shoes']], flat_mat('Shoes', P['shoe_col']))
    eye_png = os.path.join(ud, 'eyes', 'materials', P.get('eye_color', 'brown') + '_eye.png')
    setmat(bpy.data.objects['Human.low-poly'], img_mat('Eyes', eye_png))
    for key, sub in (('brow', P.get('eyebrows', 'eyebrows/eyebrow001')), ('lash', P.get('eyelashes', 'eyelashes/eyelashes01'))):
        H.add_mhclo_asset(glob.glob(os.path.join(ud, sub, '*.mhclo'))[0], base, asset_type='Eyebrows' if key == 'brow' else 'Eyelashes', material_type='MAKESKIN', set_up_rigging=False)
        o = bpy.data.objects['Human.' + os.path.basename(sub)]
        setmat(o, img_mat(key, os.path.join(ud, sub, os.path.basename(sub) + '.png'), alpha=True))
    return base

def render(tags, prefix):
    scene = bpy.context.scene; scene.render.engine = 'BLENDER_EEVEE'; scene.render.resolution_x, scene.render.resolution_y = 700, 700
    w = bpy.data.worlds.new('W'); w.use_nodes = True; scene.world = w
    [n for n in w.node_tree.nodes if n.type == 'BACKGROUND'][0].inputs['Color'].default_value = (0.01, 0.012, 0.015, 1)
    cam = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); bpy.context.collection.objects.link(cam); scene.camera = cam; cam.data.lens = 50
    for n, e, col, loc in (('Key', 200, (1.0, 0.82, 0.55), (0.8, -2.0, 1.9)), ('Fill', 30, (0.5, 0.6, 0.9), (-1.5, 1.2, 1.4))):
        l = bpy.data.lights.new(n, 'POINT'); l.energy = e; l.color = col; o = bpy.data.objects.new(n, l); bpy.context.collection.objects.link(o); o.location = loc
    outs = []
    for tag, loc, tgt in tags:
        cam.location = loc; cam.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = ROOT + '\\%s_%s.png' % (prefix, tag); bpy.ops.render.render(write_still=True); outs.append(scene.render.filepath)
    return outs

GARY = dict(macro={"gender": 1.0, "age": 0.62, "muscle": 0.45, "weight": 0.72, "proportions": 0.5, "height": 0.5},
            race={"african": 0.0, "asian": 0.0, "caucasian": 1.0},
            assets=[('clothes/male_casualsuit01', 'Clothes'), ('clothes/shoes01', 'Clothes'), ('hair/short02', 'Hair'), ('eyes/low-poly', 'Eyes')],
            suit='male_casualsuit01', hair='short02', shoes='shoes01', sleeve=0.20, short_z=0.60,
            shirt_tex='gary_shirt.png', shorts_tex='gary_shorts.png', skin='#B98260', hair_col='#3A2616', shoe_col='#6B4426')

# ======================= cast builder (separate top / bottom garments) =======================
def clear_all():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)
    for m in list(bpy.data.materials): bpy.data.materials.remove(m)

def garment_mat(spec, name):
    kind, val = spec
    if kind == 'atlas':
        m = img_mat(name, TEX + '\\' + val); [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0].inputs['Roughness'].default_value = 0.92; return m
    if kind == 'tex' and os.path.exists(TEX + '\\' + val): return tex_mat(name, TEX + '\\' + val, 3.0)
    return flat_mat(name, val[1] if isinstance(val, tuple) else val)

def build2(P):
    ud = LS.get_user_data('')
    d = T.get_default_macro_info_dict(); d.update(P['macro']); d['race'] = P['race']
    base = H.create_human(mask_helpers=False, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=True, scale=0.1, macro_detail_dict=d)
    def add(sub, typ='Clothes'):
        fs = glob.glob(os.path.join(ud, sub, '*.mhclo'))
        if not fs: print('MISSING asset', sub); return None
        H.add_mhclo_asset(fs[0], base, asset_type=typ, material_type='MAKESKIN', set_up_rigging=False)
        return bpy.data.objects.get('Human.' + os.path.basename(sub))
    def find_cloth(n):
        for r in ('clothes', 'glasses'):
            if glob.glob(os.path.join(ud, r, n, '*.mhclo')): return r + '/' + n
        return None
    top = add('clothes/' + P['top']['asset']); bot = add('clothes/' + P['bottom']['asset']) if P.get('bottom') else None
    shoes = add('clothes/' + P['shoes'])
    hair = add('hair/' + P['hair'], 'Hair') if P.get('hair') else None
    eyes = add('eyes/low-poly', 'Eyes')
    acc = []
    for g in P.get('extras', []):
        loc = find_cloth(g)
        if loc: acc.append(add(loc))
    # cut bottoms to shorts
    if bot and P['bottom'].get('cut_z'):
        bm = bmesh.new(); bm.from_mesh(bot.data)
        cut_region(bm, {v.index for v in bm.verts}, Vector((0, 0, P['bottom']['cut_z'])), Vector((0, 0, -1)))
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bm.to_mesh(bot.data); bm.free()
        md = bot.modifiers.new('Hem', 'SOLIDIFY'); md.thickness = 0.008; md.offset = 1.0
        with bpy.context.temp_override(object=bot, active_object=bot, selected_objects=[bot]): bpy.ops.object.modifier_apply(modifier='Hem')
    def setmat(o, m): o.data.materials.clear(); o.data.materials.append(m)
    setmat(top, garment_mat(P['top']['mat'], 'Top'))
    if bot: setmat(bot, garment_mat(P['bottom']['mat'], 'Bottom'))
    if hair: setmat(hair, flat_mat('Hair', P['hair_col']))
    eye_png = os.path.join(ud, 'eyes', 'materials', P.get('eye_color', 'brown') + '_eye.png')
    setmat(eyes, img_mat('Eyes', eye_png))
    for key, sub in (('brow', P.get('eyebrows', 'eyebrows/eyebrow001')), ('lash', P.get('eyelashes', 'eyelashes/eyelashes01'))):
        o = add(sub, 'Eyebrows' if key == 'brow' else 'Eyelashes')
        if o: setmat(o, img_mat(key, os.path.join(ud, sub, os.path.basename(sub) + '.png'), alpha=True))
    for m in list(base.modifiers):
        if m.type == 'MASK': base.modifiers.remove(m)
    g = base.vertex_groups['body']; keep = {v.index for v in base.data.vertices if any(vg.group == g.index and vg.weight > 0 for vg in v.groups)}
    bb = bmesh.new(); bb.from_mesh(base.data); bb.verts.ensure_lookup_table()
    bmesh.ops.delete(bb, geom=[v for v in bb.verts if v.index not in keep], context='VERTS'); bb.to_mesh(base.data); bb.free()
    setmat(base, flat_mat('Skin', P['skin']))
    base.name = P['name'] + '_Body'
    return base

def mk(name, macro, race_w=(0, 0, 1)):
    return dict(name=name, macro=macro, race={"african": race_w[0], "asian": race_w[1], "caucasian": race_w[2]})

def cast():
    F = lambda **k: dict(gender=0.0, **k); M = lambda **k: dict(gender=1.0, **k)
    C = {}
    C['Brenda'] = dict(mk('Brenda', dict(gender=0.0, age=0.6, muscle=0.5, weight=0.72, proportions=0.5, height=0.2)),
        top=dict(asset='toigo_keyhole_tank_top', mat=('tex', 'brenda_top.png') if False else ('tex', 'brenda_top.png')), bottom=dict(asset='cortu_cargo_pants', mat=('tex', 'brenda_bottom.png')),
        shoes='dressupdoc_sandals1', hair='afro01', hair_col='#4A3020', skin='#C99274', eye_color='brown', extras=[])
    C['Chad'] = dict(mk('Chad', dict(gender=1.0, age=0.5, muscle=0.92, weight=0.45, proportions=0.5, height=0.85)),
        top=dict(asset='namuhekam_male_polo_shirt', mat=('tex', 'chad_top.png')), bottom=dict(asset='cortu_cargo_pants', mat=('tex', 'chad_bottom.png'), cut_z=0.62),
        shoes='culturalibre_sneakers', hair='short04', hair_col='#C8A24A', skin='#D9A07C', eye_color='blue', extras=[])
    C['Milo'] = dict(mk('Milo', dict(gender=1.0, age=0.5, muscle=0.25, weight=0.25, proportions=0.5, height=0.72)),
        top=dict(asset='namuhekam_male_polo_shirt', mat=('tex', 'milo_top.png')), bottom=dict(asset='toigo_wool_pants', mat=('tex', 'milo_bottom.png')),
        shoes='punkduck_running_shoes_01', hair='short03', hair_col='#3C5FA0', skin='#E3B596', eye_color='bluegreen', extras=[])
    C['Walt'] = dict(mk('Walt', dict(gender=1.0, age=0.7, muscle=0.2, weight=0.22, proportions=0.5, height=0.5)),
        top=dict(asset='namuhekam_male_polo_shirt', mat=('tex', 'walt_top.png')), bottom=dict(asset='toigo_wool_pants', mat=('tex', 'walt_bottom.png')),
        shoes='punkduck_tennis_shoes', hair=None, hair_col='#000000', skin='#D8B091', eye_color='grey', extras=['kwnet_at_optical_glasses'])
    C['Pearl'] = dict(mk('Pearl', dict(gender=0.0, age=0.78, muscle=0.3, weight=0.35, proportions=0.5, height=0.08)),
        top=dict(asset='joepal_crude_t-shirt_female', mat=('tex', 'pearl_top.png')), bottom=dict(asset='cortu_jeans_shorts', mat=('tex', 'pearl_bottom.png')),
        shoes='punkduck_comfortable_sneakers', hair='bob01', hair_col='#8A8A8A', skin='#C4967A', eye_color='green', extras=['toigo_round_glasses_leopard'])
    C['Tina'] = dict(mk('Tina', dict(gender=0.0, age=0.5, muscle=0.35, weight=0.68, proportions=0.5, height=0.12)),
        top=dict(asset='joepal_crude_t-shirt_female', mat=('tex', 'tina_top.png')), bottom=dict(asset='cortu_jeans_shorts', mat=('tex', 'tina_bottom.png')),
        shoes='punkduck_running_shoes_01', hair='ponytail01', hair_col='#2B1D14', skin='#B67F5E', eye_color='brownlight', extras=[])
    # fallback flat colours when a texture file does not exist yet
    FLAT = {'Brenda': ('#C47A8C', '#5E6B45'), 'Chad': ('#6FA84A', '#2B2E33'), 'Milo': ('#8A8CC4', '#5A6270'),
            'Walt': ('#8E9E7A', '#5A4636'), 'Pearl': ('#B68AA0', '#3F5C80'), 'Tina': ('#A3363A', '#4F6D91')}
    for n, (t, b) in FLAT.items():
        for part, col in (('top', t), ('bottom', b)):
            kind, f = C[n][part]['mat']
            C[n][part]['mat'] = ('tex', f) if os.path.exists(TEX + '\\' + f) else ('flat', ('c', col))
    return C
