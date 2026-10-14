# Shared helpers for the Rock Bottom Resort part/prop models. Units = metres, Z up in Blender.
# Every part: origin at the centre of its base (rests on the floor), +Y is "front", one mesh with several material slots.
import bpy, bmesh, math
from mathutils import Vector, Matrix

OUT_DIR = r"C:\Users\abdul\Desktop\Claude\RockBottomResort\Assets\Resources\PartModels"

PALETTE = {
    "Steel":      ((0.58, 0.61, 0.68), 0.45, 0.25),
    "SteelDark":  ((0.30, 0.32, 0.39), 0.55, 0.25),
    "SteelLight": ((0.76, 0.79, 0.84), 0.40, 0.25),
    "Orange":     ((0.95, 0.50, 0.14), 0.60, 0.0),
    "OrangeRust": ((0.80, 0.38, 0.12), 0.75, 0.0),
    "Yellow":     ((0.98, 0.80, 0.14), 0.55, 0.0),
    "Red":        ((0.86, 0.14, 0.14), 0.45, 0.0),
    "Blue":       ((0.20, 0.45, 0.92), 0.45, 0.0),
    "Green":      ((0.20, 0.72, 0.32), 0.45, 0.0),
    "Teal":       ((0.08, 0.42, 0.38), 0.50, 0.0),
    "Black":      ((0.09, 0.09, 0.11), 0.70, 0.0),
    "Rubber":     ((0.16, 0.16, 0.19), 0.85, 0.0),
    "Cream":      ((0.93, 0.90, 0.80), 0.60, 0.0),
    "GlowBlue":   ((0.30, 0.85, 1.00), 0.25, 0.0),
    "GlowGreen":  ((0.45, 1.00, 0.55), 0.25, 0.0),
    "Concrete":   ((0.30, 0.31, 0.35), 0.85, 0.0),
}
_mats = {}

def mat(name):
    if name in _mats and _mats[name].name in bpy.data.materials:
        return _mats[name]
    col, rough, metal = PALETTE[name]
    m = bpy.data.materials.get("M_" + name) or bpy.data.materials.new("M_" + name)
    m.use_nodes = True
    b = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if b is None:
        b = m.node_tree.nodes.new("ShaderNodeBsdfPrincipled")
        out = next((n for n in m.node_tree.nodes if n.type == "OUTPUT_MATERIAL"), None) or m.node_tree.nodes.new("ShaderNodeOutputMaterial")
        m.node_tree.links.new(b.outputs["BSDF"], out.inputs["Surface"])
    b.inputs["Base Color"].default_value = (*col, 1.0)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    m.diffuse_color = (*col, 1.0)
    if name.startswith("Glow"):
        for k in ("Emission Color",):
            if k in b.inputs: b.inputs[k].default_value = (*col, 1.0)
        if "Emission Strength" in b.inputs: b.inputs["Emission Strength"].default_value = 0.6
    _mats[name] = m
    return m

def clear_scene():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for me in list(bpy.data.meshes):
        if me.users == 0: bpy.data.meshes.remove(me)

def _finish(o, material, bevel=0.0, smooth=True, segs=2):
    o.data.materials.clear()
    o.data.materials.append(mat(material))
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    if bevel > 0:
        md = o.modifiers.new("bev", "BEVEL")
        md.width = bevel; md.segments = segs; md.limit_method = "ANGLE"
        bpy.ops.object.modifier_apply(modifier="bev")
    if smooth:
        bpy.ops.object.shade_smooth()
    o.select_set(False)
    return o

def box(size, loc=(0, 0, 0), material="Steel", rot=(0, 0, 0), bevel=0.012, name="box"):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = bpy.context.active_object; o.name = name
    o.scale = size; bpy.ops.object.transform_apply(scale=True)
    return _finish(o, material, bevel)

def cyl(r, depth, loc=(0, 0, 0), material="Steel", rot=(0, 0, 0), verts=28, bevel=0.01, name="cyl", r2=None):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, vertices=verts, location=loc, rotation=rot)
    else:
        bpy.ops.mesh.primitive_cone_add(radius1=r, radius2=r2, depth=depth, vertices=verts, location=loc, rotation=rot)
    o = bpy.context.active_object; o.name = name
    return _finish(o, material, bevel)

def sphere(r, loc=(0, 0, 0), material="Steel", scale=(1, 1, 1), segs=24, name="sph"):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, segments=segs, ring_count=segs // 2, location=loc)
    o = bpy.context.active_object; o.name = name
    o.scale = scale; bpy.ops.object.transform_apply(scale=True)
    return _finish(o, material, 0)

def torus(R, r, loc=(0, 0, 0), material="Steel", rot=(0, 0, 0), major=40, minor=12, name="tor", arc=None):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=major, minor_segments=minor, location=loc, rotation=rot)
    o = bpy.context.active_object; o.name = name
    return _finish(o, material, 0)

def ring_prism(outer, inner, z0, z1, loc=(0, 0, 0), material="Steel", rot=(0, 0, 0), bevel=0.008, name="ringprism"):
    """Extrude a closed outline (outer = list of (x,y), inner = same count) between z0 and z1: gears, flanges, drums."""
    assert len(outer) == len(inner)
    n = len(outer)
    bm = bmesh.new()
    ov0 = [bm.verts.new((x, y, z0)) for x, y in outer]; ov1 = [bm.verts.new((x, y, z1)) for x, y in outer]
    iv0 = [bm.verts.new((x, y, z0)) for x, y in inner]; iv1 = [bm.verts.new((x, y, z1)) for x, y in inner]
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((ov1[i], ov1[j], iv1[j], iv1[i]))      # top
        bm.faces.new((ov0[j], ov0[i], iv0[i], iv0[j]))      # bottom
        bm.faces.new((ov0[i], ov0[j], ov1[j], ov1[i]))      # outer wall
        bm.faces.new((iv1[i], iv1[j], iv0[j], iv0[i]))      # inner wall
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    o.location = loc; o.rotation_euler = rot
    return _finish(o, material, bevel, segs=1)

def circle_pts(r, n, phase=0.0):
    return [(r * math.cos(phase + 2 * math.pi * i / n), r * math.sin(phase + 2 * math.pi * i / n)) for i in range(n)]

def gear_outline(r_in, r_out, teeth):
    pts = []
    step = 2 * math.pi / teeth
    for t in range(teeth):
        for f, rr in ((0.0, r_in), (0.16, r_out), (0.50, r_out), (0.66, r_in)):
            ang = t * step + step * f
            pts.append((rr * math.cos(ang), rr * math.sin(ang)))
    return pts

def join(objs, name):
    for o in bpy.data.objects: o.select_set(False)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.active_object; o.name = name
    # merge duplicate material slots
    bpy.ops.object.material_slot_remove_unused()
    return o

def to_base_origin(o, scale_to=None):
    """Move origin to the centre of the bottom of the bounding box; optional uniform scale so the longest side equals scale_to."""
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.origin_set(type="ORIGIN_GEOMETRY", center="BOUNDS")
    bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
    lo = min(v.z for v in bb)
    o.location.z -= (lo - 0.0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if scale_to:
        dims = o.dimensions; k = scale_to / max(dims)
        o.scale = (k, k, k); bpy.ops.object.transform_apply(scale=True)
    # origin at world (0,0,0) base centre
    bpy.context.scene.cursor.location = (o.location.x, o.location.y, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    o.select_set(False)
    return o

def export(o, filename):
    import os
    os.makedirs(OUT_DIR, exist_ok=True)
    for x in bpy.data.objects: x.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active = o
    path = os.path.join(OUT_DIR, filename + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", object_types={"MESH"}, mesh_smooth_type="FACE", path_mode="COPY", embed_textures=False)
    return path

def preview(path, objs=None, res=(1400, 520), cam_dir=(1.0, -1.0, 0.85), ortho_scale=None):
    """Render a contact sheet of the current scene (isometric-ish) to a PNG for checking the models."""
    import os
    sc = bpy.context.scene
    for o in [o for o in bpy.data.objects if o.type in ("CAMERA", "LIGHT")]:
        bpy.data.objects.remove(o, do_unlink=True)
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    mn = Vector((1e9, 1e9, 1e9)); mx = Vector((-1e9, -1e9, -1e9))
    for o in meshes:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            mn = Vector((min(mn.x, w.x), min(mn.y, w.y), min(mn.z, w.z))); mx = Vector((max(mx.x, w.x), max(mx.y, w.y), max(mx.z, w.z)))
    ctr = (mn + mx) / 2; ext = max((mx - mn).x, (mx - mn).y, (mx - mn).z)
    cam_d = bpy.data.cameras.new("PrevCam"); cam_d.type = "ORTHO"
    cam_d.ortho_scale = ortho_scale or max((mx - mn).x * 1.25, (mx - mn).y * 1.6 + (mx - mn).z * 1.2, 0.4)
    cam = bpy.data.objects.new("PrevCam", cam_d); sc.collection.objects.link(cam)
    d = Vector(cam_dir).normalized()
    cam.location = ctr + d * 6
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    sc.camera = cam
    sun_d = bpy.data.lights.new("PrevSun", "SUN"); sun_d.energy = 3.5
    sun = bpy.data.objects.new("PrevSun", sun_d); sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(35))
    fill_d = bpy.data.lights.new("PrevFill", "SUN"); fill_d.energy = 1.2
    fill = bpy.data.objects.new("PrevFill", fill_d); sc.collection.objects.link(fill)
    fill.rotation_euler = (math.radians(70), 0, math.radians(-140))
    sc.world = sc.world or bpy.data.worlds.new("W")
    sc.world.use_nodes = True
    bg = next((n for n in sc.world.node_tree.nodes if n.type == "BACKGROUND"), None)
    if bg: bg.inputs[0].default_value = (0.92, 0.93, 0.95, 1); bg.inputs[1].default_value = 1.0
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.film_transparent = False
    sc.render.filepath = path
    try:
        sc.view_settings.view_transform = "Standard"
    except Exception:
        pass
    bpy.ops.render.render(write_still=True)
    return path
