"""Blockbench .bbmodel -> FBX batch converter (run inside Blender: exec(open(path).read())).

Rock Bottom Resort: Tools/Blender/bbmodel_to_fbx.py
- Blockbench (x,y,z; Y up; 1 unit = 1/16 m) -> Blender (x,-z,y), base at z=0, centred on xy.
- Uniform scale so the largest dimension matches TARGET_MAX (metres). Targets from the old models in the game
  (or explicit numbers for models that had none).
- One material per model "PAL_<name>" + palette PNG next to the FBX (Unity script binds them).
- Only faces that have a texture are exported (Blockbench hides texture-less faces).
"""
import bpy, bmesh, json, os, math, base64, mathutils

SRC = r"C:\Users\abdul\Desktop\blockbench\antigravity\duzeltilmis"
OUT = r"C:\Users\abdul\Desktop\blockbench\antigravity\duzeltilmis\_export"
GAME = r"C:\Users\abdul\Desktop\Claude\RockBottomResort\Assets\Resources"

# bbmodel name -> (output sub-folder, output name)
MAP = {
 # parts
 'ikaz_lambasi': ('PartModels', 'Part_AlarmLamp'), 'sanayi_akusu': ('PartModels', 'Part_Battery'),
 'fren_kaliperi': ('PartModels', 'Part_BrakePad'), 'acil_durum_butonu': ('PartModels', 'Part_ButtonBox'),
 'kablo_demeti': ('PartModels', 'Part_Cable'), 'kablo_vinci': ('PartModels', 'Part_CableDrum'),
 'entegre_cip': ('PartModels', 'Part_Circuit'), 'kontrol_konsolu': ('PartModels', 'Part_ControlPanel'),
 'vinc_agirligi': ('PartModels', 'Part_Counterweight'), 'boru_kaplini': ('PartModels', 'Part_Flange'),
 'enerji_hucresi': ('PartModels', 'Part_Fuse'), 'manometre': ('PartModels', 'Part_Gauge'),
 'turuncu_disli': ('PartModels', 'Part_Gear'), 'kuresel_tank': ('PartModels', 'Part_GlowTank'),
 'kilavuz_ray': ('PartModels', 'Part_GuideRail'), 'hidrolik_silindir': ('PartModels', 'Part_MotorCoil'),
 'elektrik_panosu': ('PartModels', 'Part_Relay'), 'mil_disli': ('PartModels', 'Part_Shaft'),
 # mushrooms
 'benekli_kirmizi_mantar': ('NatureModels', 'Mushroom_Red_0'), 'dalgali_kirmizi_mantar': ('NatureModels', 'Mushroom_Red_1'),
 'ikili_kirmizi_mantar': ('NatureModels', 'Mushroom_Red_2'), 'uclu_kirmizi_mantar': ('NatureModels', 'Mushroom_Red_3'),
 'burgulu_yesil_mantar': ('NatureModels', 'Mushroom_Green_0'), 'ikili_yesil_mantar': ('NatureModels', 'Mushroom_Green_1'),
 'katmanli_yesil_mantar': ('NatureModels', 'Mushroom_Green_2'), 'yuvarlak_yesil_mantar': ('NatureModels', 'Mushroom_Green_3'),
 'benekli_mavi_mantar': ('NatureModels', 'Mushroom_Blue_0'), 'ikili_mavi_mantar': ('NatureModels', 'Mushroom_Blue_1'),
 'mavi_mantar_kumesi': ('NatureModels', 'Mushroom_Blue_2'), 'parlayan_mavi_mantar': ('NatureModels', 'Mushroom_Blue_3'),
 # crystals (4 big, 4 shards)
 'kayali_kristal_kumesi': ('NatureModels', 'CrystalBig_0'), 'yildiz_kristal_kumesi': ('NatureModels', 'CrystalBig_1'),
 'jeot_kaya_kristali': ('NatureModels', 'CrystalBig_2'), 'ikili_kristal_prizma': ('NatureModels', 'CrystalBig_3'),
 'kirik_kristal_uclusu': ('NatureModels', 'CrystalShard_0'), 'uclu_dik_kristal_kirigi': ('NatureModels', 'CrystalShard_1'),
 'tasli_kristal_kirigi': ('NatureModels', 'CrystalShard_2'), 'dagilmis_kristal_parcalari': ('NatureModels', 'CrystalShard_3'),
 # new (no old model)
 'fps_kazmasi': ('HeldModels', 'Pickaxe'), 'orumcek': ('HeldModels', 'Spider'), 'pompali_tufek': ('HeldModels', 'Shotgun'),
}
# explicit target max dimension (m) for models with no old FBX
EXPLICIT = {'Pickaxe': None, 'Spider': None, 'Shotgun': None}  # filled via TARGETS_OVERRIDE below
TARGETS_OVERRIDE = globals().get('TARGETS_OVERRIDE', {})


def old_max_dim(sub, name):
    p = os.path.join(GAME, sub, name + '.fbx')
    if not os.path.exists(p):
        return None
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=p)
    new = [o for o in bpy.data.objects if o not in before]
    pts = []
    for o in new:
        if o.type == 'MESH':
            pts += [o.matrix_world @ mathutils.Vector(c) for c in o.bound_box]
    dims = [max(v[i] for v in pts) - min(v[i] for v in pts) for i in range(3)] if pts else None
    for o in new:
        bpy.data.objects.remove(o, do_unlink=True)
    return max(dims) if dims else None


def rot_x(v, o, deg):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a)
    y, z = v[1] - o[1], v[2] - o[2]
    return (v[0], o[1] + y * c - z * s, o[2] + y * s + z * c)


def cube_faces(f, t):
    x1, y1, z1 = f; x2, y2, z2 = t
    # corner indexes: faces given CCW seen from outside, in Blockbench space
    return {
        'north': [(x2, y1, z1), (x1, y1, z1), (x1, y2, z1), (x2, y2, z1)],
        'south': [(x1, y1, z2), (x2, y1, z2), (x2, y2, z2), (x1, y2, z2)],
        'east':  [(x2, y1, z2), (x2, y1, z1), (x2, y2, z1), (x2, y2, z2)],
        'west':  [(x1, y1, z1), (x1, y1, z2), (x1, y2, z2), (x1, y2, z1)],
        'up':    [(x1, y2, z2), (x2, y2, z2), (x2, y2, z1), (x1, y2, z1)],
        'down':  [(x1, y1, z1), (x2, y1, z1), (x2, y1, z2), (x1, y1, z2)],
    }


def build(name, d):
    uw = float(d['resolution']['width']); uh = float(d['resolution']['height'])
    tex = d['textures'][0]
    uvw = float(tex.get('uv_width') or uw); uvh = float(tex.get('uv_height') or uh)
    me = bpy.data.meshes.new(name); bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap')
    M = lambda p: (p[0] / 16.0, -p[2] / 16.0, p[1] / 16.0)  # bb px -> metres, Blender axes

    def add(points, uvs):
        try:
            vs = [bm.verts.new(M(p)) for p in points]
            face = bm.faces.new(vs)
        except ValueError:
            return
        for lp, uv in zip(face.loops, uvs):
            lp[uvl].uv = (uv[0] / uvw, 1.0 - uv[1] / uvh)

    for e in d['elements']:
        if not e.get('export', True) or not e.get('visibility', True):
            continue
        if e['type'] == 'cube':
            org = e.get('origin', [0, 0, 0]); rot = e.get('rotation', [0, 0, 0])
            for side, pts in cube_faces(e['from'], e['to']).items():
                fc = e['faces'].get(side)
                if not fc or fc.get('texture') is None:
                    continue
                if rot[0]:
                    pts = [rot_x(p, org, rot[0]) for p in pts]
                u1, v1, u2, v2 = fc['uv']
                add(pts, [(u1, v2), (u2, v2), (u2, v1), (u1, v1)] if side not in ('up', 'down') else [(u1, v2), (u2, v2), (u2, v1), (u1, v1)])
        elif e['type'] == 'mesh':
            vert = e['vertices']
            for fc in e['faces'].values():
                if fc.get('texture') is None:
                    continue
                ids = fc['vertices']
                if len(ids) < 3:
                    continue
                add([tuple(vert[i]) for i in ids], [tuple(fc['uv'][i]) for i in ids])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bm.to_mesh(me); bm.free()
    for p in me.polygons:
        p.use_smooth = False
    return me


# ---- Hierarchical + animated models (bones = Blockbench groups) ----------------------------------------------
# Output: <Name>.fbx (rest pose) + <Name>@<anim>.fbx per animation (Unity "Model@Anim" convention).
# Mapping here also turns the model 180 deg about the vertical so Blockbench "north" (-Z, the front) faces Unity +Z.
HIER = {'orumcek'}
FPS = 24
QM = mathutils.Matrix(((-1, 0, 0), (0, 0, 1), (0, 1, 0)))  # bb (x,y,z) -> Blender (-x, z, y)


def _pts(d):
    out = []
    for e in d['elements']:
        if e['type'] == 'cube':
            f, t = e['from'], e['to']
            out += [(x, y, z) for x in (f[0], t[0]) for y in (f[1], t[1]) for z in (f[2], t[2])]
        elif e['type'] == 'mesh':
            out += [tuple(v) for v in e['vertices'].values()]
    return out


def build_hier(bbname, outname, sub, target):
    d = json.load(open(os.path.join(SRC, bbname + '.bbmodel'), encoding='utf-8'))
    P = _pts(d)
    mn = [min(p[i] for p in P) for i in range(3)]; mx = [max(p[i] for p in P) for i in range(3)]
    ext = [mx[i] - mn[i] for i in range(3)]
    k = (target / max(ext)) if target else 1.0 / 16.0           # metres per bb unit
    offset = QM @ mathutils.Vector(((mn[0] + mx[0]) / 2, mn[1], (mn[2] + mx[2]) / 2)) * k
    groups = {g['uuid']: g for g in d['groups'] if isinstance(g, dict)}
    elems = {e['uuid']: e for e in d['elements']}
    uw = float(d['resolution']['width']); uh = float(d['resolution']['height'])
    tex = d['textures'][0]; uvw = float(tex.get('uv_width') or uw); uvh = float(tex.get('uv_height') or uh)

    # material + palette
    odir = os.path.join(OUT, sub); os.makedirs(odir, exist_ok=True)
    png = os.path.join(odir, outname + '_pal.png')
    with open(png, 'wb') as fh:
        fh.write(base64.b64decode(tex['source'].split(',', 1)[1]))
    mat = bpy.data.materials.new('PAL_' + outname); mat.use_nodes = True
    img = bpy.data.images.load(png)
    nt = mat.node_tree
    tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = img; tn.interpolation = 'Closest'
    bsdf = nt.nodes.get('Principled BSDF') or nt.nodes.new('ShaderNodeBsdfPrincipled')
    if not any(n.bl_idname == 'ShaderNodeOutputMaterial' for n in nt.nodes):
        o = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(bsdf.outputs['BSDF'], o.inputs['Surface'])
    nt.links.new(tn.outputs['Color'], bsdf.inputs['Base Color'])

    bones = {}   # group uuid -> empty object
    allobjs = []

    def make_mesh(e, gorigin, parent):
        me = bpy.data.meshes.new(e['name']); bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap')
        Mv = lambda p: tuple(QM @ (mathutils.Vector(p) - mathutils.Vector(gorigin)) * k)

        def add(points, uvs):
            try:
                face = bm.faces.new([bm.verts.new(Mv(p)) for p in points])
            except ValueError:
                return
            for lp, uv in zip(face.loops, uvs):
                lp[uvl].uv = (uv[0] / uvw, 1.0 - uv[1] / uvh)
        if e['type'] == 'cube':
            org = e.get('origin', [0, 0, 0]); rot = e.get('rotation', [0, 0, 0])
            for side, pts in cube_faces(e['from'], e['to']).items():
                fc = e['faces'].get(side)
                if not fc or fc.get('texture') is None:
                    continue
                if rot[0]:
                    pts = [rot_x(p, org, rot[0]) for p in pts]
                u1, v1, u2, v2 = fc['uv']
                add(pts, [(u1, v2), (u2, v2), (u2, v1), (u1, v1)])
        else:
            vert = e['vertices']
            for fc in e['faces'].values():
                if fc.get('texture') is None or len(fc['vertices']) < 3:
                    continue
                ids = fc['vertices']
                add([tuple(vert[i]) for i in ids], [tuple(fc['uv'][i]) for i in ids])
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
        bm.to_mesh(me); bm.free()
        for p in me.polygons:
            p.use_smooth = False
        me.materials.append(mat)
        ob = bpy.data.objects.new(e['name'], me); bpy.context.scene.collection.objects.link(ob)
        ob.parent = parent
        allobjs.append(ob)

    def walk(nodes, parent, porigin):
        for n in nodes:
            if isinstance(n, dict):
                g = groups[n['uuid']]
                org = g.get('origin', [0, 0, 0])
                em = bpy.data.objects.new(g['name'], None); em.empty_display_size = 0.05
                bpy.context.scene.collection.objects.link(em)
                em.parent = parent
                loc = QM @ (mathutils.Vector(org) - mathutils.Vector(porigin)) * k
                if parent is None:
                    loc = QM @ mathutils.Vector(org) * k - offset
                em.location = loc
                bones[n['uuid']] = em; allobjs.append(em)
                walk(n.get('children', []), em, org)
            else:
                e = elems.get(n)
                if e and e.get('export', True):
                    make_mesh(e, porigin, parent)
    walk(d['outliner'], None, [0, 0, 0])
    return d, bones, allobjs, k, odir


def export_selected(objs, path, anim=False, frames=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    kw = dict(filepath=path, use_selection=True, object_types={'MESH', 'EMPTY'}, mesh_smooth_type='FACE', path_mode='STRIP',
              bake_anim=anim)
    if anim:
        kw.update(bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.0)
    bpy.ops.export_scene.fbx(**kw)


def run_hier(bbname, outname, sub, target):
    d, bones, objs, k, odir = build_hier(bbname, outname, sub, target)
    scn = bpy.context.scene; scn.render.fps = FPS
    export_selected(objs, os.path.join(odir, outname + '.fbx'))
    names = []
    rest_loc = {uid: ob.location.copy() for uid, ob in bones.items()}
    for a in d.get('animations', []):
        act = bpy.data.actions.new(a['name'])
        for uid, an in a['animators'].items():
            ob = bones.get(uid)
            if ob is None:
                continue
            ob.rotation_mode = 'XYZ'
            ob.animation_data_create(); ob.animation_data.action = act
            rest = rest_loc[uid]
            prev = mathutils.Euler((0, 0, 0), 'XYZ')
            for kf in sorted(an['keyframes'], key=lambda q: q['time']):
                dp = kf['data_points'][0]
                try:
                    v = [float(dp[c]) for c in 'xyz']
                except (TypeError, ValueError):
                    v = [0.0, 0.0, 0.0]
                frame = kf['time'] * FPS
                if kf['channel'] == 'rotation':
                    Rbb = mathutils.Euler([math.radians(x) for x in v], 'XYZ').to_matrix()   # three.js 'ZYX' == mathutils 'XYZ'
                    Rbl = QM @ Rbb @ QM.transposed()
                    prev = Rbl.to_euler('XYZ', prev)
                    ob.rotation_euler = prev
                    ob.keyframe_insert('rotation_euler', frame=frame)
                elif kf['channel'] == 'position':
                    ob.location = rest + QM @ mathutils.Vector(v) * k
                    ob.keyframe_insert('location', frame=frame)
        scn.frame_start = 0; scn.frame_end = int(round(a.get('length', 1) * FPS))
        export_selected(objs, os.path.join(odir, outname + '@' + a['name'] + '.fbx'), anim=True)
        names.append(a['name'])
        for ob in objs:
            if ob.animation_data:
                ob.animation_data.action = None
        bpy.data.actions.remove(act)
        for uid, ob in bones.items():       # back to rest pose for the next animation
            ob.rotation_euler = (0, 0, 0); ob.location = rest_loc[uid]
    for ob in objs:
        bpy.data.objects.remove(ob, do_unlink=True)
    return {'src': bbname, 'anims': names, 'faces': 0, 'scale': k, 'old_max': target, 'new_dims': []}


def run(only=None):
    report = {}
    os.makedirs(OUT, exist_ok=True)
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)
    for bbname, (sub, outname) in MAP.items():
        if only and bbname not in only:
            continue
        if bbname in HIER:
            report[outname] = run_hier(bbname, outname, sub, TARGETS_OVERRIDE.get(outname) or old_max_dim(sub, outname))
            continue
        d = json.load(open(os.path.join(SRC, bbname + '.bbmodel'), encoding='utf-8'))
        me = build(outname, d)
        ob = bpy.data.objects.new(outname, me)
        bpy.context.scene.collection.objects.link(ob)
        pts = [mathutils.Vector(c) for c in ob.bound_box]
        mn = [min(p[i] for p in pts) for i in range(3)]; mx = [max(p[i] for p in pts) for i in range(3)]
        dims = [mx[i] - mn[i] for i in range(3)]
        target = TARGETS_OVERRIDE.get(outname) or old_max_dim(sub, outname)
        s = (target / max(dims)) if target else (1.0)
        # centre xy, base z=0, scale
        c = ((mn[0] + mx[0]) / 2, (mn[1] + mx[1]) / 2, mn[2])
        for v in me.vertices:
            v.co = ((v.co.x - c[0]) * s, (v.co.y - c[1]) * s, (v.co.z - c[2]) * s)
        me.update()
        # palette texture + material
        odir = os.path.join(OUT, sub); os.makedirs(odir, exist_ok=True)
        png = os.path.join(odir, outname + '_pal.png')
        with open(png, 'wb') as fh:
            fh.write(base64.b64decode(d['textures'][0]['source'].split(',', 1)[1]))
        mat = bpy.data.materials.new('PAL_' + outname)
        mat.use_nodes = True
        img = bpy.data.images.load(png)
        tn = mat.node_tree.nodes.new('ShaderNodeTexImage'); tn.image = img; tn.interpolation = 'Closest'
        nt = mat.node_tree
        bsdf = nt.nodes.get('Principled BSDF') or nt.nodes.new('ShaderNodeBsdfPrincipled')
        if not any(n.bl_idname == 'ShaderNodeOutputMaterial' for n in nt.nodes):
            outn = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(bsdf.outputs['BSDF'], outn.inputs['Surface'])
        nt.links.new(tn.outputs['Color'], bsdf.inputs['Base Color'])
        me.materials.append(mat)
        # export only this object
        bpy.ops.object.select_all(action='DESELECT')
        ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=os.path.join(odir, outname + '.fbx'), use_selection=True,
                                 object_types={'MESH'}, mesh_smooth_type='FACE', path_mode='STRIP')
        report[outname] = {'src': bbname, 'old_max': round(target, 3) if target else None,
                           'scale': round(s, 5), 'new_dims': [round(x * s, 3) for x in dims],
                           'faces': len(me.polygons)}
        bpy.data.objects.remove(ob, do_unlink=True); bpy.data.meshes.remove(me)
        bpy.data.materials.remove(mat); bpy.data.images.remove(img)
    return report


result = {'report': run(globals().get('ONLY'))}
