r"""
Blender batch tool: rounds off the too-regular Blockbench props.
Run inside Blender (execute_blender_code):   exec(open(r"<project>\Tools\blender_smooth_props.py").read()); result = run_all(["Mushroom_Green_0"])
Everything happens in a temporary scene that is removed afterwards, so the open .blend is not touched.
Originals are backed up in <project>\ModelBackups\NatureModels_original before the first run.

mushroom: Catmull-Clark subdivision (UV borders kept) + soft lumpy noise + smooth shading, triangle budget capped.
crystal : tiny bevel on the edges + a hint of noise, stays flat-faceted.
"""
import bpy, math, os
from mathutils import noise, Vector

ROOT = r"C:\Users\abdul\Desktop\Claude\RockBottomResort"
SRC = ROOT + r"\ModelBackups\NatureModels_original"          # always read the untouched originals (re-running never stacks)
DST = ROOT + r"\Assets\Resources\NatureModels"
TRI_BUDGET = 8000   # clusters (several mushrooms in one mesh) need the headroom

def kind_of(name):
    return "mushroom" if name.startswith("Mushroom") else "crystal"

def tri_count(mesh):
    return sum(len(p.vertices) - 2 for p in mesh.polygons)

def baked(obj):
    dg = bpy.context.evaluated_depsgraph_get()
    return bpy.data.meshes.new_from_object(obj.evaluated_get(dg))

def world_bbox(objs):
    pts = [o.matrix_world @ v.co for o in objs for v in o.data.vertices]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx

def displace(objs, amount, freq, pin, seed, bbox):
    mn, mx = bbox
    size = max(mx.x - mn.x, mx.y - mn.y, mx.z - mn.z)
    amp, f = amount * size, freq / size
    off = Vector(((seed * 0.137) % 1.0, (seed * 0.291) % 1.0, (seed * 0.533) % 1.0)) * 97.0
    height = max(mx.z - mn.z, 1e-6)
    for o in objs:
        mw, mwi = o.matrix_world, o.matrix_world.inverted()
        for v in o.data.vertices:
            pw = mw @ v.co
            t = min(max((pw.z - mn.z) / (pin * height + 1e-6), 0.0), 1.0) if pin > 0 else 1.0
            w = t * t * (3 - 2 * t)
            d = noise.noise_vector(pw * f + off) * (amp * w)
            v.co = mwi @ (pw + d)
        o.data.update()

def spider_displace(objs, seed):
    """Per-part lumpiness: amplitude follows each part's own thickness, so thin legs stay thin. Eyes stay clean."""
    for i, o in enumerate(objs):
        if "gozler" in o.name:
            continue
        mn, mx = world_bbox([o])
        dims = sorted(max(c, 1e-4) for c in (mx - mn))
        amp, f = 0.14 * dims[0] if dims[0] > 1e-3 else 0.001, 1.6 / max(dims[2], 1e-4)
        off = Vector((((seed + i * 17) * 0.137) % 1.0, ((seed + i * 17) * 0.291) % 1.0, ((seed + i * 17) * 0.533) % 1.0)) * 97.0
        mw, mwi = o.matrix_world, o.matrix_world.inverted()
        for v in o.data.vertices:
            pw = mw @ v.co
            v.co = mwi @ (pw + noise.noise_vector(pw * f + off) * amp)
        o.data.update()

def run(name, src=None, dst=None, kind=None):
    path = os.path.join(src or SRC, name + ".fbx")
    out = os.path.join(dst or DST, name + ".fbx")
    kind = kind or kind_of(name)
    snap = {k: set(getattr(bpy.data, k).keys()) for k in ("objects", "meshes", "materials", "images", "textures", "scenes")}
    orig_scene = bpy.context.window.scene
    sc = bpy.data.scenes.new("RB_TMP")
    bpy.context.window.scene = sc
    info = {"name": name, "kind": kind}
    try:
        bpy.ops.import_scene.fbx(filepath=path)
        objs = [o for o in sc.objects if o.type == 'MESH']
        info["objects"] = len(objs)
        info["tris_before"] = sum(tri_count(o.data) for o in objs)
        info["materials"] = sorted({s.material.name for o in objs for s in o.material_slots if s.material})
        bb0 = world_bbox(objs)
        info["bbox_before"] = [round(c, 4) for c in (bb0[1] - bb0[0])]
        seed = sum(ord(c) * (i + 1) for i, c in enumerate(name))
        lbb = {}
        for o in objs:
            if kind == "spider":
                cs = [v.co.copy() for v in o.data.vertices]
                lbb[o.name] = (Vector((min(c[i] for c in cs) for i in range(3))), Vector((max(c[i] for c in cs) for i in range(3))))
            if kind == "mushroom":
                t = tri_count(o.data)
                lv = 2 if t * 16 <= TRI_BUDGET else (1 if t * 4 <= TRI_BUDGET else 0)
                if lv:
                    m = o.modifiers.new("rb_sub", 'SUBSURF')
                    m.levels = m.render_levels = lv
                    m.uv_smooth = 'PRESERVE_BOUNDARIES'
                    m.boundary_smooth = 'PRESERVE_CORNERS'
                info.setdefault("subdiv", []).append(lv)
            elif kind == "spider":
                t = tri_count(o.data)
                lv = 2 if t * 16 <= 2500 else 1
                m = o.modifiers.new("rb_sub", 'SUBSURF')
                m.levels = m.render_levels = lv
                m.uv_smooth = 'PRESERVE_BOUNDARIES'
                m.boundary_smooth = 'PRESERVE_CORNERS'
            else:
                m = o.modifiers.new("rb_bevel", 'BEVEL')
                size = max(bb0[1] - bb0[0])
                m.width = 0.012 * size
                m.segments = 1
                m.limit_method = 'ANGLE'
                m.angle_limit = math.radians(25)
            new = baked(o)
            old = o.data
            o.modifiers.clear()
            o.data = new
            bpy.data.meshes.remove(old)
        bb1 = world_bbox(objs)
        if kind == "mushroom":
            displace(objs, 0.035, 2.4, 0.25, seed, bb1)
        elif kind == "spider":
            spider_displace(objs, seed)
            for o in objs:  # subsurf shrinks small boxes: restore each part's original local bounds
                a, b = lbb[o.name]
                cs = [v.co for v in o.data.vertices]
                na = Vector((min(c[i] for c in cs) for i in range(3))); nb = Vector((max(c[i] for c in cs) for i in range(3)))
                for v in o.data.vertices:
                    v.co = Vector((a[i] + (v.co[i] - na[i]) * ((b[i] - a[i]) / (nb[i] - na[i]) if nb[i] - na[i] > 1e-6 else 1.0) for i in range(3)))
                o.data.update()
        else:
            displace(objs, 0.008, 3.0, 0.15, seed, bb1)
        for o in objs:
            if kind in ("mushroom", "spider"):
                try: o.data.shade_smooth()
                except Exception:
                    for p in o.data.polygons: p.use_smooth = True
            else:
                try: o.data.shade_flat()
                except Exception:
                    for p in o.data.polygons: p.use_smooth = False
        bb2 = world_bbox(objs)
        info["tris_after"] = sum(tri_count(o.data) for o in objs)
        info["bbox_after"] = [round(c, 4) for c in (bb2[1] - bb2[0])]
        bpy.ops.export_scene.fbx(
            filepath=out, use_selection=False, object_types={'MESH', 'EMPTY'}, axis_forward='-Z', axis_up='Y',
            apply_unit_scale=True, apply_scale_options='FBX_SCALE_NONE', bake_space_transform=False,
            mesh_smooth_type='FACE', use_tspace=False, add_leaf_bones=False, bake_anim=False,
            path_mode='AUTO', embed_textures=False)
        info["ok"] = True
    except Exception as e:
        info["error"] = repr(e)
    finally:
        bpy.context.window.scene = orig_scene
        bpy.data.scenes.remove(sc)
        for k in ("objects", "meshes", "materials", "images", "textures"):
            coll = getattr(bpy.data, k)
            for n in [n for n in coll.keys() if n not in snap[k]]:
                try: coll.remove(coll[n])
                except Exception: pass
    return info

def run_all(names):
    return [run(n) for n in names]
