"""Blender side of the item pipeline for the Tripo models (first aid kit, pill bottle): cleanup helpers first; the export part comes next.
Run inside Blender:  exec(open(r'C:\\Users\\abdul\\Desktop\\Claude\\RockBottomResort\\Tools\\export_items.py', encoding='utf-8').read())
"""
import bpy, bmesh, numpy as np
from mathutils import kdtree

def clean_pill_bottle(obj, y_ring=(0.095, 0.115)):
    """The Tripo pill bottle has a round boss on one side (local -Z). The body is a bottle of revolution, so the cleanest fix is to cut the bottle in
    half through its axis, throw away the half with the boss and mirror the good half: no boss, no hole, perfectly symmetric, and the mirrored half
    reuses the good half's UVs and colours. The axis is found by fitting a circle to a ring of the body just above the base, and moved to the origin
    (x = z = 0) so the mirror plane is z = 0. Returns a small report."""
    me = obj.data
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table()
    ring = np.array([[v.co.x, v.co.z] for v in bm.verts if y_ring[0] <= v.co.y <= y_ring[1]])
    A = np.c_[2 * ring[:, 0], 2 * ring[:, 1], np.ones(len(ring))]                      # circle fit: x^2 + z^2 = 2 a x + 2 b z + c
    sol = np.linalg.lstsq(A, (ring ** 2).sum(1), rcond=None)[0]
    cx, cz = float(sol[0]), float(sol[1]); R = float(np.sqrt(sol[2] + cx * cx + cz * cz))
    bmesh.ops.translate(bm, vec=(-cx, 0.0, -cz), verts=bm.verts)                       # the bottle's axis is now the Y axis
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-5, plane_co=(0, 0, 0), plane_no=(0, 0, 1), clear_inner=True, clear_outer=False)   # drop the z < 0 half (the boss side)
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    bmesh.ops.symmetrize(bm, input=geom, direction='Z', dist=1e-4)                    # mirror the kept half onto the other side
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    zs = [v.co.z for v in bm.verts]
    rep = {'eksen_merkezi': [round(cx, 3), round(cz, 3)], 'yarıçap': round(R, 3), 'z_aralığı': [round(min(zs), 3), round(max(zs), 3)], 'köşe': len(bm.verts)}
    bm.normal_update(); bm.to_mesh(me); bm.free(); me.update()
    return rep
