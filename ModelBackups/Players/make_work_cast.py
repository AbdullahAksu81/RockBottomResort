import bpy, os
R = r'C:\Users\abdul\Desktop\Claude\RockBottomResort\ModelBackups\Players'
mk = {}; exec(open(R + r'\make_mh_player.py').read(), mk)
SUIT = {'M': 'elvs_racing_fire_suit_male1', 'F': 'elvs_racing_fire_suit_female1'}
def spec(name, g, macro, hair, hcol, skin, eye, extras=(), race=(0, 0, 1)):
    m = dict(gender=1.0 if g == 'M' else 0.0, proportions=0.5); m.update(macro)
    P = mk['mk']('Work_' + name, m, race)
    P['g'] = g
    P.update(top=dict(asset=SUIT[g], mat=('atlas', 'coverall_male.png' if g == 'M' else 'coverall_female.png')), bottom=None, shoes='punkduck_running_shoes_01' if g == 'F' else 'culturalibre_sneakers',
             hair=hair, hair_col=hcol, skin=skin, eye_color=eye, extras=list(extras))
    return P
CAST = {
 'Gary':   spec('Gary', 'M', dict(age=0.55, muscle=0.4, weight=0.55, height=0.45), 'short02', '#5A3A22', '#D9A07C', 'brown'),
 'Chad':   spec('Chad', 'M', dict(age=0.5, muscle=0.8, weight=0.4, height=0.62), 'short04', '#C8A24A', '#E8B898', 'blue'),
 'Milo':   spec('Milo', 'M', dict(age=0.5, muscle=0.25, weight=0.25, height=0.38), 'short03', '#3C5FA0', '#E3B596', 'bluegreen'),
 'Walt':   spec('Walt', 'M', dict(age=0.7, muscle=0.2, weight=0.22, height=0.35), None, '#000000', '#D8B091', 'grey', ['kwnet_at_optical_glasses']),
 'Brenda': spec('Brenda', 'F', dict(age=0.6, muscle=0.5, weight=0.72, height=0.30), 'afro01', '#4A3020', '#8A5A3C', 'brown'),
 'Pearl':  spec('Pearl', 'F', dict(age=0.78, muscle=0.3, weight=0.35, height=0.20), 'bob01', '#8A8A8A', '#C4967A', 'green', ['toigo_round_glasses_leopard']),
 'Tina':   spec('Tina', 'F', dict(age=0.5, muscle=0.35, weight=0.68, height=0.26), 'ponytail01', '#2B1D14', '#B67F5E', 'brownlight'),
}
def run(names=None):
    out = {}
    for n, P in CAST.items():
        if names and n not in names: continue
        mk['clear_all'](); mk['build2'](P); number_decal(n, P['g'])
        mk['render']([('front', (0, -4.6, 0.95), (0, 0, 0.85)), ('back', (0, 4.6, 0.95), (0, 0, 0.85))], 'work_' + n)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(R, 'Work_' + n + '_MakeHuman.blend')); out[n] = 'ok'
    return out

# ---------------- back-number decal: projected from behind, baked into the suit atlas ----------------
import numpy as np
from mathutils import Matrix, Vector
INK = np.array([205, 198, 170], 'f4')
def number_decal(name, g):
    scene = bpy.context.scene; dg = bpy.context.evaluated_depsgraph_get()
    suit = [o for o in bpy.data.objects if 'racing_fire_suit' in o.name][0]
    body = [o for o in bpy.data.objects if o.name.endswith('_Body')][0]
    eb = body.evaluated_get(dg); bm_ = eb.to_mesh(); bv = [eb.matrix_world @ v.co for v in bm_.vertices]
    zt = max(v.z for v in bv); zb = min(v.z for v in bv); H = zt - zb
    es = suit.evaluated_get(dg); sm = es.to_mesh(); sv = [es.matrix_world @ v.co for v in sm.vertices]
    band = [v for v in sv if zb + 0.62 * H < v.z < zb + 0.80 * H]
    cx = (min(v.x for v in band) + max(v.x for v in band)) / 2; backy = max(v.y for v in band)
    zc = zb + 0.735 * H; size = 0.24 * H
    e = bpy.data.objects.new('Proj', None); bpy.context.collection.objects.link(e)
    e.matrix_world = Matrix(((-1, 0, 0, cx), (0, 0, 1, backy + 0.2), (0, 1, 0, zc), (0, 0, 0, 1)))   # X = viewer right, Y = up, Z = toward viewer
    mat = bpy.data.materials.new('NumBake'); mat.use_nodes = True; nt = mat.node_tree; nt.nodes.clear()
    tc = nt.nodes.new('ShaderNodeTexCoord'); tc.object = e
    mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1 / size, 1 / (size * 0.5), 1); mp.inputs['Location'].default_value = (0.5, 0.5, 0)
    # Mapping: vector*scale + location (type POINT applies scale then location); fix order by using location in scaled space
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(R + r'\tex\num_%s.png' % name.lower()); t.extension = 'CLIP'; t.interpolation = 'Linear'
    gn = nt.nodes.new('ShaderNodeNewGeometry'); dot = nt.nodes.new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'; dot.inputs[1].default_value = (0, 1, 0)
    gt = nt.nodes.new('ShaderNodeMath'); gt.operation = 'GREATER_THAN'; gt.inputs[1].default_value = 0.35
    mul = nt.nodes.new('ShaderNodeMath'); mul.operation = 'MULTIPLY'
    em = nt.nodes.new('ShaderNodeEmission'); out = nt.nodes.new('ShaderNodeOutputMaterial'); rgb = nt.nodes.new('ShaderNodeCombineColor')
    nt.links.new(tc.outputs['Object'], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], t.inputs['Vector'])
    nt.links.new(gn.outputs['Normal'], dot.inputs[0]); nt.links.new(dot.outputs['Value'], gt.inputs[0])
    sep = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(t.outputs['Color'], sep.inputs['Color'])
    nt.links.new(sep.outputs['Red'], mul.inputs[0]); nt.links.new(gt.outputs['Value'], mul.inputs[1])
    for ch in ('Red', 'Green', 'Blue'): nt.links.new(mul.outputs['Value'], rgb.inputs[ch])
    nt.links.new(rgb.outputs['Color'], em.inputs['Color']); nt.links.new(em.outputs['Emission'], out.inputs['Surface'])
    bimg = bpy.data.images.new('bake_mask', 1024, 1024, alpha=False); bimg.colorspace_settings.name = 'Non-Color'
    bt = nt.nodes.new('ShaderNodeTexImage'); bt.image = bimg; nt.nodes.active = bt
    orig = [m for m in suit.data.materials]
    suit.data.materials.clear(); suit.data.materials.append(mat)
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 1; scene.cycles.device = 'CPU'
    scene.render.bake.margin = 6; scene.render.bake.use_clear = True
    for o in bpy.data.objects: o.select_set(False)
    suit.select_set(True); bpy.context.view_layer.objects.active = suit
    with bpy.context.temp_override(active_object=suit, object=suit, selected_objects=[suit], selected_editable_objects=[suit]):
        bpy.ops.object.bake(type='EMIT')
    suit.data.materials.clear(); [suit.data.materials.append(m) for m in orig]
    scene.render.engine = 'BLENDER_EEVEE'
    # composite onto the suit atlas
    mask = np.array(bimg.pixels[:], 'f4').reshape(1024, 1024, 4)[..., 0]
    atlas = bpy.data.images.load(R + r'\tex\coverall_%s.png' % ('male' if g == 'M' else 'female'))
    a = np.array(atlas.pixels[:], 'f4').reshape(atlas.size[1], atlas.size[0], 4)
    rng = np.random.default_rng(5); wear = 0.6 + 0.4 * rng.random((64, 64)).astype('f4')
    wear = np.kron(wear, np.ones((a.shape[0] // 64, a.shape[1] // 64), 'f4'))
    k = (mask * wear * 0.92)[..., None]
    a[..., :3] = a[..., :3] * (1 - k) + (INK / 255.0) ** 2.2 * k
    res = bpy.data.images.new('work_' + name, a.shape[1], a.shape[0]); res.pixels = a.ravel().tolist()
    res.filepath_raw = R + r'\tex\work_%s.png' % name.lower(); res.file_format = 'PNG'; res.save()
    for m in suit.data.materials:
        for n_ in m.node_tree.nodes:
            if n_.type == 'TEX_IMAGE': n_.image = res
    bpy.data.objects.remove(e)
    return R + r'\tex\work_%s.png' % name.lower()
