# Rock Bottom Resort: Blender -> Unity otel aktarimi (modullu, tekrar calistirilabilir)
# Kullanim (Blender icinde):  exec(open(r'<proje>\Tools\export_hotel.py').read()); export_modules(['corridor'])  veya export_modules('all')
import bpy, os, json, re, shutil
from mathutils import Vector

UNITY = r'C:\Users\abdul\Desktop\Claude\RockBottomResort'
OUT = os.path.join(UNITY, 'Assets', 'Hotel')
MODELS = os.path.join(OUT, 'Models'); TEX = os.path.join(OUT, 'Textures')
MANIFEST = os.path.join(OUT, 'hotel_manifest.json')
MAXTEX = 2048
MISSING = []
SHELL = ('Hotel_Walls', 'Hotel_Floors', 'Hotel_Ceilings', 'Hotel_Thresholds', 'Hotel_Props')
CORR_PREF = ('RDoor_', 'Arch', 'Plate_10', 'Pic_', 'Cor_', 'Corridor', 'Sign_10', 'Num_', 'CorLight_')
ALL_MODULES = ['shell', 'lobby', 'corridor', 'casino', 'pool', 'guest_rooms', 'bathrooms', 'cleaning', 'elevator', 'hof_door', 'cave_frame']

def safe(n): return re.sub(r'[^A-Za-z0-9_.-]', '_', n)

def bbox(o):
    w = [o.matrix_world @ Vector(c) for c in o.bound_box]
    return [min(v[i] for v in w) for i in range(3)], [max(v[i] for v in w) for i in range(3)]

def module_of(o):
    n = o.name; cols = {c.name for c in o.users_collection}
    if o.hide_render or n.startswith('_') or o.name not in bpy.context.view_layer.objects: return None
    if n in SHELL: return 'shell'
    if n.startswith('CaveFrame'): return 'cave_frame'
    if 'ElevatorCabin' in cols or n.startswith('Elev_'): return 'elevator'
    if 'Bathrooms' in cols: return 'bathrooms'
    if 'HallDoor' in cols: return 'hof_door'
    mn, mx = bbox(o); cx = (mn[0] + mx[0]) / 2; cy = (mn[1] + mx[1]) / 2
    if not (-18 < cx < 56 and 22 < cy < 60) or mn[2] > 6: return None
    if n.startswith('Door_POOL'): return 'pool'
    if n.startswith(CORR_PREF) or (18 < cx < 54.4 and 39.3 < cy < 42.7): return 'corridor'
    if 23.6 <= cx <= 39.7 and 23 <= cy <= 39.2: return 'pool'
    if 23.6 <= cx <= 39.7 and 42.6 <= cy <= 59: return 'casino'
    if 18.2 < cx < 23.4 and 32.6 < cy < 39.2: return 'cleaning'
    if 39.7 < cx < 54.4 and 33.7 < cy < 48.3: return 'guest_rooms'
    if -10.5 < cx < 18.2 and 29 < cy < 53: return 'lobby'
    return None

def collect():
    mods = {m: [] for m in ALL_MODULES}
    for o in bpy.data.objects:
        if o.type != 'MESH': continue
        m = module_of(o)
        if m: mods[m].append(o)
    return mods

def principled(m):
    if m.use_nodes and m.node_tree:
        return next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)

def mat_info(m):
    d = {'name': m.name, 'base': list(m.diffuse_color), 'metallic': float(m.metallic), 'roughness': float(m.roughness),
         'emission': [0, 0, 0], 'emission_strength': 0.0, 'alpha': 1.0, 'blend': False, 'image': None,
         'emission_map': False, 'tiling': [1, 1], 'offset': [0, 0]}
    p = principled(m)
    if p:
        bc = p.inputs['Base Color']; d['base'] = list(bc.default_value)
        d['metallic'] = float(p.inputs['Metallic'].default_value); d['roughness'] = float(p.inputs['Roughness'].default_value)
        d['alpha'] = float(p.inputs['Alpha'].default_value)
        if 'Emission Strength' in p.inputs:
            es = p.inputs['Emission Strength'].default_value
            ec = p.inputs['Emission Color']
            d['emission_strength'] = float(es); d['emission'] = list(ec.default_value)[:3]
            if ec.is_linked and ec.links[0].from_node.type == 'TEX_IMAGE': d['emission_map'] = True
        if bc.is_linked and bc.links[0].from_node.type == 'TEX_IMAGE':
            tx = bc.links[0].from_node
            if tx.image: d['image'] = tx.image
            vin = tx.inputs['Vector']
            if vin.is_linked and vin.links[0].from_node.type == 'MAPPING':
                mp = vin.links[0].from_node
                d['tiling'] = [mp.inputs['Scale'].default_value[0], mp.inputs['Scale'].default_value[1]]
                d['offset'] = [mp.inputs['Location'].default_value[0], mp.inputs['Location'].default_value[1]]
        al = p.inputs['Alpha']
        if al.is_linked: d['blend'] = True
    try:
        if m.surface_render_method == 'BLENDED' or d['alpha'] < 0.999: d['blend'] = True
    except Exception: pass
    return d

def export_image(img, need_alpha):
    if img.size[0] == 0: return None
    if not img.has_data:
        try: img.reload()
        except Exception: pass
    if not img.has_data:
        MISSING.append(img.name); return None
    base = safe(os.path.splitext(img.name)[0]); ext = '.png' if need_alpha else '.jpg'
    path = os.path.join(TEX, base + ext)
    w, h = img.size; k = min(1.0, MAXTEX / max(w, h)); nw, nh = max(1, int(w * k)), max(1, int(h * k))
    if os.path.exists(path) and os.path.getmtime(path) >= os.path.getmtime(bpy.data.filepath or path) and False: return base + ext
    src = bpy.path.abspath(img.filepath) if img.source == 'FILE' else ''
    c = bpy.data.images.load(src, check_existing=False) if (src and os.path.exists(src)) else img.copy()
    try:
        c.pixels[0]
        if (nw, nh) != (w, h): c.scale(nw, nh)
        c.filepath_raw = path; c.file_format = 'PNG' if need_alpha else 'JPEG'
        c.save()
    except RuntimeError:
        MISSING.append(img.name); return None
    finally:
        bpy.data.images.remove(c)
    return base + ext


# ---- lamba nesnelerinden ve sabit dolgu noktalarindan Unity isiklari (Blender koordinatinda) ----
# kind: 'POINT' ya da 'SPOT' (dir: Blender yonu, angle: koni acisi); ref: 'center' | 'top' (nesne bbox'inda konum referansi)
LAMP_RULES = [  # (regex, renk, siddet, menzil, dz, ref, kind, dir, angle)
    (r'^Sconce_\d+$', (1.0, 0.72, 0.42), 1.3, 6.0, -0.10, 'center', 'POINT', None, 0),
    (r'^CSconce_[NS]\d+$', (1.0, 0.72, 0.42), 1.0, 5.0, -0.10, 'center', 'POINT', None, 0),
    (r'^FL\d?(\.\d+)?$', (1.0, 0.75, 0.45), 1.2, 6.0, -0.30, 'top', 'POINT', None, 0),          # abajur hizasi
    (r'^Chandelier$', (1.0, 0.85, 0.60), 2.6, 15.0, -0.9, 'top', 'POINT', None, 0),
    (r'^ChandelierSmall_\d$', (1.0, 0.85, 0.60), 1.5, 9.0, -0.75, 'top', 'POINT', None, 0),
    (r'^Casino_Chandelier$', (1.0, 0.82, 0.55), 2.4, 13.0, -0.9, 'top', 'POINT', None, 0),
    # komodin lambasi: abajurdan yukari (tavan/duvar yikanir) guclu, asagi (masa/zemin) cok zayif
    (r'^R\d_Nightstand_L$', (1.0, 0.72, 0.42), 1.7, 5.0, -0.12, 'top', 'SPOT', (0, 0, 1), 120),
    (r'^R\d_Nightstand_L$', (1.0, 0.72, 0.42), 0.12, 2.2, -0.12, 'top', 'SPOT', (0, 0, -1), 70),
]
FILL_LIGHTS = [  # (ad, x, y, z, renk, siddet, menzil, kind, dir, angle)
    ('CasinoFill_0', 27, 47, 3.9, (1.0, 0.75, 0.5), 1.6, 9, 'SPOT', (0, 0, -1), 110), ('CasinoFill_1', 36, 47, 3.9, (1.0, 0.75, 0.5), 1.6, 9, 'SPOT', (0, 0, -1), 110),
    ('CasinoFill_2', 27, 54, 3.9, (1.0, 0.75, 0.5), 1.6, 9, 'SPOT', (0, 0, -1), 110), ('CasinoFill_3', 36, 54, 3.9, (1.0, 0.75, 0.5), 1.6, 9, 'SPOT', (0, 0, -1), 110),
    ('CasinoNeonGlow', 31.6, 57.6, 3.2, (1.0, 0.25, 0.4), 1.8, 9, 'POINT', None, 0),
    ('CleaningLight', 20.8, 35.9, 2.8, (0.85, 0.92, 1.0), 1.0, 6, 'POINT', None, 0),
]

def lamp_lights():
    out = []
    for o in bpy.data.objects:
        if o.type != 'MESH' or o.hide_render or o.name not in bpy.context.view_layer.objects: continue
        mn, mx = bbox(o)
        for rx, col, inten, rng, dz, ref, kind, d, ang in LAMP_RULES:
            if re.match(rx, o.name):
                z = (mx[2] if ref == 'top' else (mn[2] + mx[2]) / 2) + dz
                out.append({'name': 'L_' + o.name + ('_' + ('up' if d and d[2] > 0 else 'down') if kind == 'SPOT' else ''), 'type': kind,
                            'pos': [(mn[0] + mx[0]) / 2, (mn[1] + mx[1]) / 2, z], 'color': list(col), 'energy': 0.0, 'size': [0, 0],
                            'intensity': inten, 'range': rng, 'dir': list(d) if d else [0, 0, -1], 'angle': float(ang)})
        # (ayni nesne birden fazla kurala uyabilir: komodin lambasi yukari+asagi)
    for n, x, y, z, col, inten, rng, kind, d, ang in FILL_LIGHTS:
        out.append({'name': n, 'type': kind, 'pos': [x, y, z], 'color': list(col), 'energy': 0.0, 'size': [0, 0], 'intensity': inten, 'range': rng,
                    'dir': list(d) if d else [0, 0, -1], 'angle': float(ang)})
    return out


# ---- oyun koordinatlarina yerlesim (HotelLayout.cs): asansor kabini merkezi = Hotel.CabinCenter (600,0,5.5), yaw -90 ----
GAME_G = (600.0, 0.0, 5.5)
CABIN_B = (-12.8, 41.0)          # Blender'da kabin ic merkezi (4 x 5 m kabin; kapi duzlemi x=-10.3)

def to_game(b):
    ux, uy, uz = -b[0], b[2], -b[1]                   # Blender -> Unity (FBX): (-x, z, -y)
    cx, cz = -CABIN_B[0] * 1.0, -(-CABIN_B[1]) * -1.0  # u_c = (12.8, 0, -41)
    cx, cz = 12.8, -41.0
    dx, dz = ux - cx, uz - cz
    return (GAME_G[0] + (-dz), GAME_G[1] + uy, GAME_G[2] + dx)   # yaw -90: (x,z) -> (-z, x)

def _bbox_center(name_prefix):
    for o in bpy.data.objects:
        if o.name.startswith(name_prefix) and o.type == 'MESH':
            mn, mx = bbox(o); return [(mn[i] + mx[i]) / 2 for i in range(3)], mn, mx
    return None

def write_layout():
    def v(t): return 'new Vector3(%.3ff, %.3ff, %.3ff)' % t
    doors = []; beds = []
    for n in range(1, 7):
        o = bpy.data.objects.get('RDoor_10%d' % n)
        loc = o.matrix_world.translation if o else Vector((0, 0, 0))
        doors.append(v(to_game((loc.x, loc.y, 1.0))))
        c = _bbox_center('R%d_tripo_54f0fc' % n)
        beds.append(v(to_game((c[0][0], c[0][1], 0.0))) if c else v(GAME_G))
    pool = _bbox_center('Pool_Basin'); hub = (4.0, 41.0, 0.0)
    ru = _bbox_center('Reception'); chalk = _bbox_center('WallChalkboard')
    root = to_game((0, 0, 0))                                          # model (0,0,0) -> oyun
    # kok konumu: modelin FBX-cercevesi basi (u=0) oyundaki karsiligi
    ux0 = (0 - 12.8, 0, 0 - (-41.0))
    rootpos = (GAME_G[0] + (-(0 - (-41.0))), 0.0, GAME_G[2] + (0 - 12.8))
    src = ('using UnityEngine;\n\nnamespace RockBottom.World\n{\n'
           '    /// <summary>Tools/export_hotel.py tarafindan uretilir; elle degistirmeyin.</summary>\n'
           '    public static class HotelLayout\n    {\n'
           '        public static readonly Vector3 RootPosition = %s;\n        public const float RootYaw = -90f;\n'
           '        public static readonly Vector3[] Doors = { %s };\n        public static readonly Vector3[] Beds = { %s };\n'
           '        public static readonly Vector3 CabinRootOffset = %s;      // model kökü - kabin merkezi (Cabin.cs, otel ve mağara)\n'
           '        public static readonly Vector3 Hub = %s;\n        public static readonly Vector3 Pool = %s;\n'
           '        public static readonly Vector3 Reception = %s;     // masa ust yuzu, lobiye bakan on kenar ortasi\n'
           '        public static readonly Vector3 Board = %s;         // kara tahta merkezi (canli pano yazisi)\n'
           '        /// <summary>Blender metre koordinatini oyun koordinatina cevirir.</summary>\n'
           '        public static Vector3 FromBlender(float bx, float by, float bz)\n        {\n'
           '            // Unity FBX: (-x, z, -y); kabin merkezine gore yaw -90\n'
           '            float dx = -bx - 12.8f, dz = -by + 41f;\n'
           '            return new Vector3(600f + (-dz), bz, 5.5f + dx);\n        }\n    }\n}\n') % (
        v(rootpos), ',\n            '.join(doors), ',\n            '.join(beds), v((rootpos[0] - GAME_G[0], 0.0, rootpos[2] - GAME_G[2])), v(to_game(hub)),
        v(to_game((pool[0][0], pool[0][1], 0.0))) if pool else v(GAME_G),
        v(to_game((5.5, 49.13, 1.08))), v(to_game((-9.95, 37.1, 1.85))))
    open(os.path.join(OUT, 'HotelLayout.cs'), 'w', encoding='utf-8').write(src)
    return src

def hotel_scene_present():
    """Blender'da gercek otel sahnesi acik mi? Bos/baska bir sahnede export, isik listesini ve HotelLayout.cs'i
    varsayilanlarla ezip oyunu bozuyordu (26 Ekim 2026). Yoksa o iki cikti dokunulmadan birakilir."""
    n = bpy.data.objects.keys()
    return 'RDoor_101' in n and any(x.startswith('Pool_Basin') for x in n) and any(x.startswith('Reception') for x in n)


def export_modules(which='all', export_fbx=True):
    os.makedirs(MODELS, exist_ok=True); os.makedirs(TEX, exist_ok=True)
    mods = collect(); names = ALL_MODULES if which == 'all' else list(which)
    full = hotel_scene_present()
    if not full: print('[export_hotel] UYARI: otel sahnesi Blender\'da yok (RDoor_101/Pool_Basin/Reception); isiklar, spawn ve HotelLayout.cs GUNCELLENMEYECEK.')
    # mevcut manifesti koru (modul modul guncelleme)
    man = {'materials': {}, 'modules': {}, 'lights': [], 'spawns': []}
    if os.path.exists(MANIFEST):
        try: man = json.load(open(MANIFEST, encoding='utf-8'))
        except Exception: pass
    report = {}
    for mod in names:
        objs = mods.get(mod, [])
        if not objs: report[mod] = 'bos'; continue
        # malzemeler
        for o in objs:
            for s in o.material_slots:
                m = s.material
                if not m or m.name in man['materials'] and mod not in names: continue
                info = mat_info(m); img = info.pop('image')
                if img is not None: info['image'] = export_image(img, info['blend'] or info['emission_map'])
                else: info['image'] = None
                man['materials'][m.name] = info
        man['modules'][mod] = [o.name for o in objs]
        if export_fbx:
            bpy.ops.object.select_all(action='DESELECT')
            saved = [(o, o.hide_get(), o.hide_viewport) for o in objs]
            for o in objs:                      # gizli nesneler secilemez, dışa aktarilamaz
                o.hide_viewport = False; o.hide_set(False)
            for o in objs: o.select_set(True)
            bpy.context.view_layer.objects.active = objs[0]
            bpy.ops.export_scene.fbx(filepath=os.path.join(MODELS, mod + '.fbx'), use_selection=True, object_types={'MESH'},
                apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
                axis_forward='-Z', axis_up='Y', use_mesh_modifiers=True, mesh_smooth_type='FACE',
                add_leaf_bones=False, bake_anim=False, path_mode='STRIP', embed_textures=False)
            for o, h, hv in saved:
                o.hide_set(h); o.hide_viewport = hv
        report[mod] = len(objs)
    if full:
        # isiklar ve yer isaretcileri (Blender koordinatinda; Unity'de donusturulur)
        man['lights'] = [{'name': o.name, 'type': o.data.type, 'pos': list(o.matrix_world.translation), 'color': list(o.data.color),
                          'energy': float(o.data.energy), 'size': [float(getattr(o.data, 'size', 0)), float(getattr(o.data, 'size_y', 0))]}
                         for o in bpy.data.objects if o.type == 'LIGHT' and o.name != 'Light' and not o.hide_render]
        for l in man['lights']: l.setdefault('intensity', 0.0); l.setdefault('range', 0.0); l.setdefault('dir', [0, 0, -1]); l.setdefault('angle', 0.0)
        man['lights'] += lamp_lights()
        man['spawns'] = [{'name': o.name, 'pos': list(o.matrix_world.translation), 'props': {k: o[k] for k in o.keys() if isinstance(o[k], (str, int, float))}}
                         for o in bpy.data.objects if o.type == 'EMPTY' and o.name.startswith('Spawn_')]
    man['material_list'] = [dict(v, name=k, base_color=v.pop('base', None) or v.get('base_color')) if False else {**{kk: vv for kk, vv in v.items() if kk != 'base'}, 'name': k, 'base_color': v.get('base', v.get('base_color'))} for k, v in man['materials'].items()]
    json.dump(man, open(MANIFEST, 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
    if full: write_layout()
    report['_gorsel_verisi_olmayan'] = sorted(set(MISSING))
    if not full: report['_UYARI'] = 'otel sahnesi yok: isik/spawn/HotelLayout guncellenmedi'
    return report
