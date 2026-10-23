# Bellboy stage 3: rig the new body with the OLD Bellboy skeleton (same bone names + the 5 legacy clips), bell in the right hand.
import bpy, os, math
from mathutils import Vector, Matrix
R = r'C:\Users\abdul\Desktop\Claude\RockBottomResort\ModelBackups\Players'
OUT = r'C:\Users\abdul\Desktop\Claude\RockBottomResort\Assets\Models\Players\Bellboy'
OLD = r'C:\Users\abdul\Desktop\Claude\RockBottomResort\Assets\Resources\Monsters\Bellboy.fbx'
def ov(**k): return bpy.context.temp_override(window=bpy.context.window_manager.windows[0], **k)

def rig():
    bpy.ops.wm.open_mainfile(filepath=os.path.join(R, 'Bellboy_Final.blend'))
    body, mask, hat = bpy.data.objects['Body'], bpy.data.objects['Mask'], bpy.data.objects['Hat']
    for a in list(bpy.data.actions): bpy.data.actions.remove(a)
    before = set(bpy.data.objects.keys())
    with ov(): bpy.ops.import_scene.fbx(filepath=OLD)
    arm = bpy.data.objects['Bellboy_Rig']; bell = bpy.data.objects['BB_Bell']
    vs = [v.co.copy() for v in body.data.vertices]
    lo = min(v.z for v in vs); hi = max(v.z for v in vs); H = hi - lo; sc = H / 1.80
    # ---- bell: keep its offset from the old right hand, bake to world
    oldHand = arm.matrix_world @ arm.data.bones['Hand_R'].head_local
    old_ml = arm.data.bones['Hand_R'].matrix_local.copy()
    old_dir = {b.name: (b.tail_local - b.head_local).normalized() for b in arm.data.bones}
    mw = bell.matrix_world.copy(); bell.parent = None
    for v in bell.data.vertices: v.co = mw @ v.co
    bell.matrix_world = Matrix(); bell.modifiers.clear()
    bell_old = [v.co.copy() for v in bell.data.vertices]
    # ---- new joint positions from the body geometry
    def band(zc, dz, f=lambda v: True):
        return [v for v in vs if abs(v.z - zc) < dz and f(v)]
    torso = band(1.25 * sc + lo, 0.05, lambda v: abs(v.x) < 0.1)
    dy = sum(v.y for v in torso) / len(torso) - 0.06            # old rig sits at y=0.06
    legs = band(0.5 * sc + lo, 0.05, lambda v: v.x > 0.02); lx = sum(v.x for v in legs) / len(legs)
    # arm centreline: bins along x over arm/hand vertices
    arm_v = [v for v in vs if v.x > 0.24 and v.z > 0.9]; xmax = max(v.x for v in arm_v)
    pts = []; x = 0.24
    while x < xmax:
        b = [v for v in arm_v if x <= v.x < x + 0.04]
        if b: pts.append(Vector((sum(v.x for v in b) / len(b), sum(v.y for v in b) / len(b), sum(v.z for v in b) / len(b))))
        x += 0.04
    d0 = (pts[1] - pts[0]).normalized(); sh = pts[0] - d0 * ((pts[0].x - 0.18) / d0.x)   # extrapolate to x=0.18
    chain = [sh] + pts; L = [0.0]
    for i in range(1, len(chain)): L.append(L[-1] + (chain[i] - chain[i - 1]).length)
    def at(frac):
        t = frac * L[-1]
        for i in range(1, len(chain)):
            if L[i] >= t: a = (t - L[i - 1]) / max(1e-6, L[i] - L[i - 1]); return chain[i - 1].lerp(chain[i], a)
        return chain[-1]
    J = {}
    def P(old): return Vector((old.x * sc, old.y - 0.06 + dy + 0.06, old.z * sc + lo))
    ob = {b.name: b for b in arm.data.bones}
    for n, b in ob.items(): J[n] = (P(b.head_local), P(b.tail_local))   # default: scaled old rig
    for s, sg in (('L', 1), ('R', -1)):
        for n in ('UpperLeg', 'LowerLeg', 'Foot'):
            h, t = J[n + '_' + s]; J[n + '_' + s] = (Vector((sg * lx, h.y, h.z)), Vector((sg * lx, t.y, t.z)))
        tip = at(1.0); dd = (tip - sh).normalized(); w = tip - dd * 0.19; e = sh + (w - sh) * 0.58
        m = lambda p: Vector((sg * p.x, p.y, p.z))
        J['UpperArm_' + s] = (m(sh), m(e)); J['LowerArm_' + s] = (m(e), m(w)); J['Hand_' + s] = (m(w), m(tip))
    # centre every spine/leg/head joint front-to-back inside the body slice at its own height
    def ymid(z, xc, hw):
        b = [v for v in vs if abs(v.z - z) < 0.04 and abs(v.x - xc) < hw]; return (min(v.y for v in b) + max(v.y for v in b)) / 2
    def shift(n, hw, xc=0.0):
        h, t = J[n]; d = Vector((0, ymid(h.z, xc, hw) - h.y, 0)); J[n] = (h + d, t + d)
    for n in ('Hips', 'Spine', 'Chest', 'Neck'): shift(n, 0.12)
    shift('Head', 0.09)
    for s_, sg in (('L', 1), ('R', -1)):
        for n in ('UpperLeg', 'LowerLeg', 'Foot'): shift(n + '_' + s_, 0.10, sg * lx)
    # leaf bones keep their direction (the old clips rely on it) but get short enough to sit inside the body
    for n, mx in (('Foot_L', 0.10), ('Foot_R', 0.10), ('Head', 0.20)):
        h, t = J[n]; v = t - h; J[n] = (h, h + v.normalized() * min(v.length, mx))
    # connect chains: parent's tail = child's head
    for n, b in ob.items():
        for c in b.children:
            if c.name.startswith('UpperLeg') or c.name.startswith('UpperArm'): continue
            J[n] = (J[n][0], J[c.name][0])
    J['Hips'] = (J['Hips'][0], J['Spine'][0])
    with ov(active_object=arm, object=arm, selected_objects=[arm]):
        bpy.ops.object.mode_set(mode='EDIT')
        eb = arm.data.edit_bones
        for n, (h, t) in J.items(): eb[n].head = h; eb[n].tail = t
        bpy.ops.object.mode_set(mode='OBJECT')
    # bell follows the right hand: same offset from the hand as in the old rig
    # ---- skin
    for o in (body, mask, hat, bell):
        o.parent = arm; o.parent_type = 'OBJECT'; o.matrix_parent_inverse = arm.matrix_world.inverted()
        md = o.modifiers.new('Armature', 'ARMATURE'); md.object = arm
    for o, bn in ((mask, 'Head'), (hat, 'Head'), (bell, 'Hand_R')):
        vg = o.vertex_groups.new(name=bn); vg.add([v.index for v in o.data.vertices], 1.0, 'REPLACE')
    # body: proximity weights to bone segments (smooth falloff, top 3 bones)
    segs = {n: (J[n][0], J[n][1]) for n in J}
    def dist(p, a, b):
        ab = b - a; t = max(0.0, min(1.0, (p - a).dot(ab) / max(1e-9, ab.dot(ab)))); return (p - (a + ab * t)).length
    groups = {n: body.vertex_groups.new(name=n) for n in segs}
    bad = 0
    for v in body.data.vertices:
        p = v.co
        side = 1 if p.x >= 0 else -1
        ds = []
        for n, (a, b) in segs.items():
            # a vertex may only be driven by bones of its own side (+ centre)
            if n.endswith('_L') and p.x < -0.03: continue
            if n.endswith('_R') and p.x > 0.03: continue
            ds.append((dist(p, a, b), n))
        ds.sort(); top = ds[:3]; w = [1.0 / (d + 0.02) ** 4 for d, _ in top]; s = sum(w)
        for (d, n), wi in zip(top, w):
            if wi / s > 0.03: groups[n].add([v.index], wi / s, 'REPLACE')
    # ---- re-pose arms to the old rig's rest directions (so the old clips play correctly), bake meshes, move bones
    with ov(active_object=arm, object=arm, selected_objects=[arm]):
        bpy.ops.object.mode_set(mode='POSE')
        for n in ('UpperArm', 'LowerArm', 'Hand'):
            for s_ in ('L', 'R'):
                pb = arm.pose.bones[n + '_' + s_]; cur = (pb.tail - pb.head).normalized(); tgt = old_dir[n + '_' + s_]
                Rm = cur.rotation_difference(tgt).to_matrix().to_4x4(); pb.matrix = Matrix.Translation(pb.head) @ Rm @ Matrix.Translation(-pb.head) @ pb.matrix
                bpy.context.view_layer.update()
        bpy.ops.object.mode_set(mode='OBJECT')
    dg = bpy.context.evaluated_depsgraph_get(); ev = body.evaluated_get(dg); me = ev.to_mesh()
    pos = [v.co.copy() for v in me.vertices]; ev.to_mesh_clear()
    for v, c in zip(body.data.vertices, pos): v.co = c
    posed = {pb.name: pb.matrix.copy() for pb in arm.pose.bones}
    with ov(active_object=arm, object=arm, selected_objects=[arm]):
        bpy.ops.object.mode_set(mode='POSE')
        for pb in arm.pose.bones: pb.matrix_basis = Matrix()
        bpy.ops.object.mode_set(mode='EDIT')
        for n, m in posed.items(): arm.data.edit_bones[n].matrix = m
        bpy.ops.object.mode_set(mode='OBJECT')
    new_ml = arm.data.bones['Hand_R'].matrix_local
    for v, c in zip(bell.data.vertices, bell_old): v.co = new_ml @ (old_ml.inverted() @ c)
    # put the bell where the old model hung it in the idle pose: ~8 cm below + 6 cm behind the right wrist
    idle = [a for a in bpy.data.actions if a.name.endswith('idle')][0]
    ad = arm.animation_data or arm.animation_data_create(); ad.action = idle
    try: ad.action_slot = idle.slots[0]
    except Exception: pass
    bpy.context.scene.frame_set(int(idle.frame_range[0])); bpy.context.view_layer.update()
    Mp = arm.pose.bones['Hand_R'].matrix.copy(); Mr = arm.data.bones['Hand_R'].matrix_local.copy()
    wrist = Mp.translation.copy(); target = wrist + Vector((0.0, -0.08, -0.155))
    cen_old = sum(bell_old, Vector()) / len(bell_old)
    for v, c in zip(bell.data.vertices, bell_old): v.co = Mr @ Mp.inverted() @ (target + (c - cen_old))   # bell stays upright (mouth down) in the idle pose
    # bell becomes a plain child of the Hand_R bone (like the old model) so it can be moved/rotated freely in Object Mode
    bell.modifiers.clear(); bell.vertex_groups.clear()
    bell.parent = arm; bell.parent_type = 'BONE'; bell.parent_bone = 'Hand_R'; bell.matrix_parent_inverse = Matrix()
    cen_b = sum((v.co for v in bell.data.vertices), Vector()) / len(bell.data.vertices)
    for v in bell.data.vertices: v.co -= cen_b       # pivot = middle of the bell, so G / R feel natural
    bell.matrix_world = Mp @ Mr.inverted() @ Matrix.Translation(cen_b)   # keeps it exactly where it hangs in the idle pose (frame 1)
    # ---- actions -> short clip names, export
    for a in bpy.data.actions: a.name = a.name.split('|')[-1]
    for o in list(bpy.data.objects):
        if o.name not in ('Body', 'Mask', 'Hat', 'BB_Bell', 'Bellboy_Rig'): bpy.data.objects.remove(o, do_unlink=True)
    bell.name = 'Bell'; arm.name = 'Bellboy_Rig'
    objs = [arm, body, mask, hat, bell]
    for o in bpy.data.objects: o.select_set(False)
    for o in objs: o.select_set(True)
    with ov(active_object=arm, selected_objects=objs, selected_editable_objects=objs, scene=bpy.context.scene, view_layer=bpy.context.view_layer):
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'Bellboy_Rigged.fbx'), use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
                                 bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, path_mode='AUTO')
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(R, 'Bellboy_Rigged.blend'))
    return dict(H=round(H, 3), sc=round(sc, 3), dy=round(dy, 3), lx=round(lx, 3), arm_len=round(L[-1], 3), actions=[a.name for a in bpy.data.actions],
                joints={n: [round(c, 2) for c in J[n][0]] for n in ('Hips', 'Head', 'UpperArm_L', 'LowerArm_L', 'Hand_L', 'UpperLeg_L', 'Foot_L')})
