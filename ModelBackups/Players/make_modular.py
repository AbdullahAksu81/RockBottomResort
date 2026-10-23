import bpy, os, json, glob, bmesh
R = r'C:\Users\abdul\Desktop\Claude\RockBottomResort\ModelBackups\Players'
OUT = r'C:\Users\abdul\Desktop\Claude\RockBottomResort\Assets\Models\Players\Modular'
os.makedirs(OUT, exist_ok=True)
mk = {}; exec(open(R + r'\make_mh_player.py').read(), mk)
lp = {}; exec(open(R + r'\make_lowpoly.py').read(), lp)
SUIT = {'M': 'elvs_racing_fire_suit_male1', 'F': 'elvs_racing_fire_suit_female1'}
BODIES = {
 'M1': ('M', dict(age=0.55, muscle=0.25, weight=0.25, height=0.40)),   # slim
 'M2': ('M', dict(age=0.55, muscle=0.40, weight=0.50, height=0.465)),   # average
 'M3': ('M', dict(age=0.50, muscle=0.80, weight=0.55, height=0.53)),   # big / tall
 'F1': ('F', dict(age=0.60, muscle=0.30, weight=0.35, height=0.55)),   # slim / short
 'F2': ('F', dict(age=0.55, muscle=0.35, weight=0.55, height=0.57)),   # average
 'F3': ('F', dict(age=0.60, muscle=0.50, weight=0.72, height=0.56)),   # curvy
}
HAIRS = ['afro01', 'bob01', 'bob02', 'braid01', 'long01', 'ponytail01', 'short01', 'short02', 'short03', 'short04']
GLASSES = {'round': 'toigo_round_glasses_leopard', 'optic': 'kwnet_at_optical_glasses', 'library': 'frankyaye_glasses_library_male'}

def spec(bid):
    g, macro = BODIES[bid]; m = dict(gender=1.0 if g == 'M' else 0.0, proportions=0.5); m.update(macro)
    P = mk['mk']('Mod_' + bid, m)
    P.update(top=dict(asset=SUIT[g], mat=('atlas', 'neutral_suit.png')), bottom=None,
             shoes='culturalibre_sneakers' if g == 'M' else 'punkduck_running_shoes_01',
             hair=None, hair_col='#FFFFFF', skin='#FFFFFF', eye_color='brown', extras=[])
    return P

def export(o, path):
    for x in bpy.data.objects: x.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active = o
    win = bpy.context.window_manager.windows[0]
    with bpy.context.temp_override(window=win, active_object=o, selected_objects=[o], selected_editable_objects=[o], scene=bpy.context.scene, view_layer=bpy.context.view_layer):
        bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, path_mode='AUTO')

def bake_one(o):
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); o.modifiers.clear(); o.data = me; return me

def bbox(m):
    xs = [v.co.x for v in m.vertices]; ys = [v.co.y for v in m.vertices]; zs = [v.co.z for v in m.vertices]
    return (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs))

def part_export(o, fname, push, target, mat):
    for m in o.modifiers:
        if m.type == 'SUBSURF': m.levels = 1; m.render_levels = 1
    me = bake_one(o)
    bm = bmesh.new(); bm.from_mesh(me); bm.normal_update()
    for v in bm.verts: v.co += v.normal * push
    bm.to_mesh(me); bm.free()
    if len(me.polygons) > target * 1.2:
        keep = me.copy(); b0 = bbox(me)
        md = o.modifiers.new('Dec', 'DECIMATE'); md.ratio = target / len(me.polygons); me2 = bake_one(o); b1 = bbox(me2)
        ext = lambda b: max(b[1] - b[0], b[3] - b[2], b[5] - b[4])
        if ext(b1) > ext(b0) * 1.1 or len(me2.polygons) == 0:   # collapse sent verts flying: keep the undecimated mesh
            o.data = keep
    o.data.materials.clear(); o.data.materials.append(mat)
    o.parent = None; o.name = fname
    export(o, os.path.join(OUT, fname + '.fbx'))
    n = len(o.data.polygons); bpy.data.objects.remove(o, do_unlink=True); return n

def run(bid):
    P = spec(bid); g = BODIES[bid][0]
    mk['clear_all'](); base = mk['build2'](P)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(R, 'Mod_' + bid + '_MakeHuman.blend'))
    # parts are fitted to basemesh vertex indices: use a fresh, untouched human (build2 deletes helper verts at the end)
    mk['clear_all']()
    d = mk['T'].get_default_macro_info_dict(); d.update(P['macro']); d['race'] = P['race']
    base = mk['H'].create_human(mask_helpers=False, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=True, scale=0.1, macro_detail_dict=d)
    ud = mk['LS'].get_user_data(''); H = mk['H']
    hair_mat = mk['flat_mat']('Hair', '#FFFFFF'); gl_mat = mk['flat_mat']('Glasses', '#0A0A0C'); hair_mat.use_fake_user = True; gl_mat.use_fake_user = True
    res = {}
    def add(sub, typ):
        fs = glob.glob(os.path.join(ud, sub, '*.mhclo'))
        before = set(bpy.data.objects.keys())
        H.add_mhclo_asset(fs[0], base, asset_type=typ, material_type='MAKESKIN', set_up_rigging=False)
        new = [bpy.data.objects[k] for k in bpy.data.objects.keys() if k not in before]
        return new[0]
    for h in HAIRS:
        o = add('hair/' + h, 'Hair'); res['Hair_%s_%s' % (h, bid)] = part_export(o, 'Hair_%s_%s' % (h, bid), 0.0055, 450, hair_mat)
    for k, a in GLASSES.items():
        o = add('clothes/' + a, 'Clothes'); res['Glasses_%s_%s' % (k, bid)] = part_export(o, 'Glasses_%s_%s' % (k, bid), 0.0, 350, gl_mat)
    # body: reopen the saved file and run the low-poly pipeline, then export
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(R, 'Mod_' + bid + '_Parts.blend'))
    n = lp['make']('Mod_' + bid)
    ob = [o for o in bpy.data.objects if o.type == 'MESH'][0]; ob.name = 'Body_' + bid
    dg = bpy.context.evaluated_depsgraph_get(); zs = [(ob.matrix_world @ v.co).z for v in ob.data.vertices]
    export(ob, os.path.join(OUT, 'Body_' + bid + '.fbx'))
    res['Body_' + bid] = (n, round(max(zs) - min(zs), 3), [m.name for m in ob.data.materials])
    json.dump(res, open(os.path.join(OUT, 'log_' + bid + '.json'), 'w'))
    return res
