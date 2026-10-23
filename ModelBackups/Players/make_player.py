# Player character generator. Run inside Blender after opening Bellboy_split.blend (we reuse its 17-bone rig and idle/yurume/kos actions).
# All parts are rigid, bone-parented primitives (PS1 look, no weight painting). Face is toward -Y.
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

OUT_DIR = r"C:\Users\abdul\Desktop\Claude\RockBottomResort\ModelBackups\Players"

def lin(hexs):
    h = hexs.lstrip('#'); return tuple(((int(h[i:i+2], 16) / 255.0) ** 2.2) for i in (0, 2, 4))

def build(P):
    scene = bpy.context.scene
    for o in list(bpy.data.objects):
        if o.type != 'ARMATURE': bpy.data.objects.remove(o, do_unlink=True)
    for a in ('ding', 'surukle'):
        if a in bpy.data.actions: bpy.data.actions.remove(bpy.data.actions[a])
    for m in list(bpy.data.meshes): bpy.data.meshes.remove(m)
    for m in list(bpy.data.materials): bpy.data.materials.remove(m)
    rig = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
    rig.name = P['name'] + '_Rig'
    rig.data.pose_position = 'REST'
    if rig.animation_data: rig.animation_data.action = None
    bpy.context.view_layer.update()
    mats = {}

    def mat(hexs):
        if hexs in mats: return mats[hexs]
        m = bpy.data.materials.new('M_' + hexs.lstrip('#'))
        m.use_nodes = True
        b = [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0]
        c = lin(hexs)
        b.inputs['Base Color'].default_value = (c[0], c[1], c[2], 1)
        b.inputs['Roughness'].default_value = 0.95
        m.diffuse_color = (c[0], c[1], c[2], 1)
        mats[hexs] = m; return m

    def attach(o, bone):
        pb = rig.pose.bones[bone]
        m = pb.matrix.copy(); m.translation = pb.tail
        o.parent = rig; o.parent_type = 'BONE'; o.parent_bone = bone
        o.matrix_parent_inverse = (rig.matrix_world @ m).inverted()

    def mk(name, bm, col, bone):
        me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
        o = bpy.data.objects.new(P['name'] + '_' + name, me)
        bpy.context.collection.objects.link(o)
        me.materials.append(mat(col))
        attach(o, bone); return o

    def sphere(name, c, r, col, bone, sc=(1, 1, 1), seg=10, ring=7, zmin=None):
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=ring, radius=r)
        for v in bm.verts: v.co = Vector((v.co.x * sc[0], v.co.y * sc[1], v.co.z * sc[2]))
        if zmin is not None:
            bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < zmin], context='VERTS')
            edges = [e for e in bm.edges if e.is_boundary]
            if edges: bmesh.ops.holes_fill(bm, edges=edges, sides=0)
        bmesh.ops.translate(bm, verts=bm.verts, vec=Vector(c))
        return mk(name, bm, col, bone)

    def limb(name, p1, p2, r1, r2, col, bone, seg=8):
        p1, p2 = Vector(p1), Vector(p2); d = p2 - p1
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r1, radius2=r2, depth=d.length)
        q = Vector((0, 0, 1)).rotation_difference(d.normalized())
        bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=q.to_matrix())
        bmesh.ops.translate(bm, verts=bm.verts, vec=(p1 + p2) / 2)
        return mk(name, bm, col, bone)

    def box(name, c, size, col, bone):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts: v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        bmesh.ops.translate(bm, verts=bm.verts, vec=Vector(c))
        return mk(name, bm, col, bone)

    skin, shirt, accent = P['skin'], P['shirt'], P['accent']
    bw = P.get('belly', 0.0)
    # ---- torso ----
    box('Pelvis', (0, 0.06, 0.98), (0.34 * P['hip'], 0.21, 0.2), P['shorts'], 'Hips')
    sphere('Torso', (0, 0.06, 1.22), 0.25, shirt, 'Chest', sc=(0.98 * P['shoulder'], 0.78, 1.08))
    sphere('Belly', (0, 0.0, 1.08), 0.2 + 0.1 * bw, shirt, 'Spine', sc=(1.05, 0.95 + bw, 0.9))
    for i, (x, z, y) in enumerate(P['flowers']):
        sphere('Flower%d' % i, (x, y, z), 0.05, accent, 'Chest' if z > 1.15 else 'Spine', sc=(1, 0.35, 1), seg=6, ring=4)
    # ---- arms ----
    for s, side in ((1, 'L'), (-1, 'R')):
        sh = (0.18 * s * P['shoulder'], 0.10, 1.38); el = (0.48 * s, 0.11, 1.25); wr = (0.66 * s, 0.11, 1.14)
        mid = tuple((sh[i] * 0.45 + el[i] * 0.55) for i in range(3))
        sphere('Shoulder' + side, sh, 0.09, shirt, 'UpperArm_' + side)
        limb('Sleeve' + side, sh, mid, 0.085, 0.078, shirt, 'UpperArm_' + side)
        limb('UpperArm' + side, mid, el, 0.062, 0.055, skin, 'UpperArm_' + side)
        sphere('Elbow' + side, el, 0.056, skin, 'UpperArm_' + side)
        limb('LowerArm' + side, el, wr, 0.054, 0.044, skin, 'LowerArm_' + side)
        sphere('Hand' + side, (0.74 * s, 0.10, 1.10), 0.075, skin, 'Hand_' + side, sc=(1.1, 0.9, 0.9))
    wb0, wb1 = (0.62, 0.108, 1.16), (0.67, 0.11, 1.135)
    limb('Wristband', wb0, wb1, 0.062, 0.062, P['band'], 'LowerArm_L', seg=10)
    # ---- legs ----
    for s, side in ((1, 'L'), (-1, 'R')):
        x = 0.11 * s
        limb('Thigh' + side, (x, 0.06, 0.96), (x, 0.06, 0.58), 0.115, 0.1, P['shorts'], 'UpperLeg_' + side, seg=9)
        limb('Knee' + side, (x, 0.06, 0.58), (x, 0.06, 0.5), 0.075, 0.07, skin, 'UpperLeg_' + side)
        limb('Shin' + side, (x, 0.06, 0.5), (x, 0.06, 0.2), 0.07, 0.055, skin, 'LowerLeg_' + side)
        limb('Sock' + side, (x, 0.06, 0.22), (x, 0.06, 0.1), 0.062, 0.066, P['sock'], 'LowerLeg_' + side)
        box('Shoe' + side, (x, -0.03, 0.045), (0.15, 0.31, 0.085), P['shoe'], 'Foot_' + side)
    # ---- head ----
    hc = (0, 0.05, 1.70); hr = 0.235 * P['head']
    limb('Neck', (0, 0.05, 1.40), (0, 0.05, 1.54), 0.07, 0.065, skin, 'Neck')
    sphere('Head', hc, hr, skin, 'Head', sc=(1, 0.95, 1.04), seg=12, ring=9)
    sphere('Nose', (0, 0.05 - hr * 0.95, 1.67), 0.042, P['nose'], 'Head')
    for s in (1, -1):
        sphere('Eye%d' % s, (0.085 * s, 0.05 - hr * 0.9, 1.73), 0.036, '#F4F4F0', 'Head', sc=(1, 0.5, 1.2), seg=8, ring=5)
        sphere('Pupil%d' % s, (0.085 * s, 0.05 - hr * 0.9 - 0.02, 1.73), 0.017, '#151515', 'Head', sc=(1, 0.5, 1.2), seg=6, ring=4)
    sphere('Mouth', (0, 0.05 - hr * 0.9, 1.595), 0.05, '#7A1F1F', 'Head', sc=(1.2, 0.25, 0.45), seg=8, ring=5)
    if P.get('mustache'): box('Mustache', (0, 0.05 - hr * 0.97, 1.635), (0.16, 0.035, 0.035), P['hair'], 'Head')
    # hair under / behind the hat
    sphere('HairBack', (0, 0.05 + hr * 0.45, 1.72), hr * 0.78, P['hair'], 'Head', sc=(1, 0.8, 0.9))
    for s in (1, -1): sphere('Sideburn%d' % s, (0.205 * s, 0.07, 1.70), 0.06, P['hair'], 'Head', sc=(0.6, 1, 1.4), seg=6, ring=4)
    # ---- hard hat (always on) ----
    hz = 1.80
    sphere('Hat', (0, 0.05, hz), hr * 1.14, P['hat'], 'Head', sc=(1, 1.02, 0.95), seg=14, ring=8, zmin=0.0)
    limb('HatBrim', (0, 0.0, hz + 0.005), (0, 0.0, hz + 0.02), hr * 1.32, hr * 1.32, P['hat'], 'Head', seg=14)
    box('HatRidge', (0, 0.05, hz + hr * 1.08 * 0.95), (0.05, hr * 1.6, 0.04), P['hat'], 'Head')
    limb('LampBody', (0, 0.05 - hr * 1.0, hz + 0.1), (0, 0.05 - hr * 1.0 - 0.07, hz + 0.1), 0.05, 0.045, '#8E8E8E', 'Head')
    limb('LampLens', (0, 0.05 - hr * 1.0 - 0.07, hz + 0.1), (0, 0.05 - hr * 1.0 - 0.08, hz + 0.1), 0.04, 0.04, '#FFF2A0', 'Head')

    # ---- finish: pose mode, idle ----
    rig.data.pose_position = 'POSE'
    if 'idle' in bpy.data.actions:
        if not rig.animation_data: rig.animation_data_create()
        rig.animation_data.action = bpy.data.actions['idle']
        if hasattr(rig.animation_data, 'action_suitable_slots') and rig.animation_data.action_suitable_slots:
            rig.animation_data.action_slot = rig.animation_data.action_suitable_slots[0]
    scene.frame_set(1)
    os.makedirs(OUT_DIR, exist_ok=True)
    return rig

def preview(P):
    scene = bpy.context.scene
    rig = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
    rig.data.pose_position = 'REST'
    bpy.context.view_layer.update()
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'STUDIO'; scene.display.shading.color_type = 'MATERIAL'
    scene.render.resolution_x, scene.render.resolution_y = 520, 760
    w = scene.world or bpy.data.worlds.new('W'); scene.world = w; w.color = (0.35, 0.37, 0.4)
    cam = bpy.data.objects.get('PreviewCam')
    if not cam:
        cam = bpy.data.objects.new('PreviewCam', bpy.data.cameras.new('PreviewCam')); bpy.context.collection.objects.link(cam)
    scene.camera = cam; cam.data.lens = 50
    outs = []
    for tag, loc in (('front', (0, -6.2, 1.1)), ('three', (3.6, -5.0, 1.5)), ('back', (-3.0, 5.2, 1.4))):
        cam.location = loc
        cam.rotation_euler = (Vector((0, 0.05, 1.0)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = os.path.join(OUT_DIR, 'preview_%s_%s.png' % (P['name'], tag))
        bpy.ops.render.render(write_still=True); outs.append(scene.render.filepath)
    rig.data.pose_position = 'POSE'
    return outs

GARY = dict(name='Gary', skin='#E5AE86', nose='#D99A74', shirt='#F08A24', accent='#FFD21F', shorts='#C9B27A',
            sock='#F2F2F2', shoe='#7A4A28', hair='#4A2E1A', hat='#F2C400', band='#1FB5A8',
            belly=0.25, hip=1.0, shoulder=1.0, head=1.0, mustache=True,
            flowers=[(-0.11, 1.34, -0.115), (0.12, 1.26, -0.12), (-0.06, 1.18, -0.135), (0.1, 1.08, -0.2), (-0.12, 1.02, -0.19)])
