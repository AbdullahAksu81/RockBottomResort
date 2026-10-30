"""Blender side of the weapon pipeline (run inside Blender with the DragonFF add-on enabled):
imports the weapon models (.dff + .txd, the owner's own GTA mod files), puts the pivot at the grip, turns the muzzle to -Y (Unity +Z), smooths the shading,
and writes Assets/Weapons/Models/*.fbx, Assets/Weapons/Textures/*.png and Assets/Weapons/weapons_manifest.json.
Then in Unity run  Weapons > Build Prefabs  (Assets/Editor/WeaponImporter.cs).

    exec(open(r'C:\\Users\\abdul\\Desktop\\Claude\\RockBottomResort\\Tools\\export_weapons.py', encoding='utf-8').read()); result = run()

Safe to run again: it clears its own 'Weapons' collection and imports from the .dff files again.
"""
import bpy, bmesh, os, json, math
import numpy as np
from mathutils import Matrix, Vector

SRC = r'C:\Users\abdul\Desktop\weapons'
PROJECT = r'C:\Users\abdul\Desktop\Claude\RockBottomResort'
OUT = os.path.join(PROJECT, 'Assets', 'Weapons')
# name in the game -> (dff/txd file, kind). 'gun': pivot at the grip, muzzle to -Y. 'item': pivot at the centre, orientation unchanged.
WEAPONS = {'Revolver': ('revolver', 'gun'), 'Sawnoff': ('sawnoff', 'gun'), 'Satchel': ('satchel', 'item')}

def _clean(name):
    # 'revolver.txd/texture/0' -> 'texture'
    parts = name.split('/')
    return (parts[1] if len(parts) >= 2 else name).replace(' ', '_').replace('.', '_')

def _import(file_stem):
    before = set(o.name for o in bpy.data.objects)
    bpy.ops.import_scene.dff(filepath=os.path.join(SRC, file_stem + '.dff'), read_mat_split=True)   # read_mat_split: faces keep their own materials
    bpy.ops.import_scene.dff(filepath=os.path.join(SRC, file_stem + '.txd'))
    new = [bpy.data.objects[n] for n in set(o.name for o in bpy.data.objects) - before]
    meshes = [o for o in new if o.type == 'MESH']
    if not meshes: raise RuntimeError('no mesh in ' + file_stem)
    return meshes[0], new

def _grip_point(me, kind):
    co = np.array([v.co[:] for v in me.vertices])
    lo, hi = co.min(0), co.max(0)
    if kind == 'item': return Vector(((lo + hi) / 2).tolist())
    sel = (co[:, 2] < lo[2] + 0.4 * (hi[2] - lo[2])) & (co[:, 0] < lo[0] + 0.5 * (hi[0] - lo[0]))   # the lower, rear part: the grip
    c = co[sel].mean(0) if sel.any() else (lo + hi) / 2
    return Vector((float(c[0]), float((lo[1] + hi[1]) / 2), float(c[2])))

def run():
    report = {}
    col = bpy.data.collections.get('Weapons')
    if col is not None:
        for o in list(col.objects): bpy.data.objects.remove(o, do_unlink=True)
    else:
        col = bpy.data.collections.new('Weapons'); bpy.context.scene.collection.children.link(col)
    os.makedirs(os.path.join(OUT, 'Models'), exist_ok=True); os.makedirs(os.path.join(OUT, 'Textures'), exist_ok=True)
    manifest = {'weapons': []}
    for name, (stem, kind) in WEAPONS.items():
        obj, new = _import(stem)
        for o in new:                                      # tidy: only the mesh stays, in the Weapons collection
            if o is not obj: bpy.data.objects.remove(o, do_unlink=True)
        for c in list(obj.users_collection): c.objects.unlink(obj)
        col.objects.link(obj); obj.name = name; obj.data.name = name
        obj.location = (0, 0, 0); obj.rotation_euler = (0, 0, 0); obj.scale = (1, 1, 1)
        me = obj.data
        bm = bmesh.new(); bm.from_mesh(me)                 # the DFFs carry stray vertices without faces (they stretch the bounds): drop them
        stray = [v for v in bm.verts if not v.link_faces]
        bmesh.ops.delete(bm, geom=stray, context='VERTS'); bm.to_mesh(me); bm.free(); me.update()
        grip = _grip_point(me, kind)
        me.transform(Matrix.Translation(-grip))            # pivot to the grip (or the centre of an item)
        if kind == 'gun': me.transform(Matrix.Rotation(-math.pi / 2, 4, 'Z'))   # muzzle +X -> -Y (Blender "front" = Unity +Z)
        # shading: smooth, with sharp edges where the surface bends more than 40 degrees
        me.polygons.foreach_set('use_smooth', [True] * len(me.polygons))
        try: me.set_sharp_from_angle(angle=math.radians(40))
        except Exception: pass
        me.update()
        # textures: one PNG per distinct image, slots keep their order
        slots = []
        for s in obj.material_slots:
            img = next((n.image for n in s.material.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image), None) if s.material and s.material.use_nodes else None
            if img is None: slots.append(None); continue
            fn = '%s_%s.png' % (name.lower(), _clean(img.name)); path = os.path.join(OUT, 'Textures', fn)
            if not os.path.exists(path) or True:
                cp = img.copy(); cp.filepath_raw = path; cp.file_format = 'PNG'; cp.save(); bpy.data.images.remove(cp)
            slots.append(fn)
        # fbx
        for o in bpy.data.objects: o.select_set(False)
        obj.select_set(True); bpy.context.view_layer.objects.active = obj
        fbx = os.path.join(OUT, 'Models', name + '.fbx')
        bpy.ops.export_scene.fbx(filepath=fbx, use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                                 bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='OFF', path_mode='STRIP', embed_textures=False,
                                 add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=True)
        dims = [round(v, 3) for v in obj.dimensions]
        manifest['weapons'].append({'name': name, 'kind': kind, 'fbx': 'Models/%s.fbx' % name, 'slots': slots, 'source': stem + '.dff', 'size_blender': dims,
                                    'triangles': len(me.polygons)})
        report[name] = {'boyut': dims, 'üçgen': len(me.polygons), 'slotlar': slots, 'fbx': fbx}
    with open(os.path.join(OUT, 'weapons_manifest.json'), 'w', encoding='utf-8') as f: json.dump(manifest, f, indent=1)
    # lay them out in a row for a look
    for i, name in enumerate(WEAPONS): bpy.data.objects[name].location = (i * 0.7, 0, 0)
    return report
