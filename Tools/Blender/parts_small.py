# Small parts: Gear, Fuse, Circuit, Cable, Relay. Each builder returns the finished joined object (origin = base centre).
exec(open(r"C:\Users\abdul\Desktop\Claude\RockBottomResort\Tools\Blender\partlib.py", encoding="utf-8").read())

def build_gear():
    teeth = 9
    body = ring_prism(gear_outline(0.15, 0.19, teeth), circle_pts(0.075, teeth * 4), 0, 0.07, material="Orange", bevel=0.006, name="g_body")
    hub = ring_prism(circle_pts(0.108, 36), circle_pts(0.062, 36), 0.0, 0.082, material="SteelDark", bevel=0.005, name="g_hub")
    # little chips of rust on the rim keep it from looking brand new
    bump = [sphere(0.018, (0.17 * math.cos(a), 0.17 * math.sin(a), 0.07), "OrangeRust", scale=(1, 1, 0.5)) for a in (0.4, 2.0, 3.6, 5.2)]
    o = join([body, hub] + bump, "Part_Gear")
    return to_base_origin(o)

def build_fuse():
    glass = cyl(0.052, 0.20, (0, 0, 0), "GlowBlue", rot=(0, math.pi / 2, 0), verts=24, bevel=0, name="f_glass")
    cap1 = cyl(0.062, 0.07, (-0.12, 0, 0), "SteelLight", rot=(0, math.pi / 2, 0), verts=24, bevel=0.006, name="f_cap1")
    cap2 = cyl(0.062, 0.07, (0.12, 0, 0), "SteelLight", rot=(0, math.pi / 2, 0), verts=24, bevel=0.006, name="f_cap2")
    pin1 = cyl(0.036, 0.05, (-0.175, 0, 0), "Steel", rot=(0, math.pi / 2, 0), verts=20, bevel=0.004, name="f_pin1")
    pin2 = cyl(0.036, 0.05, (0.175, 0, 0), "Steel", rot=(0, math.pi / 2, 0), verts=20, bevel=0.004, name="f_pin2")
    glow = cyl(0.045, 0.08, (0.045, 0, 0), "Orange", rot=(0, math.pi / 2, 0), verts=20, bevel=0, name="f_glow")
    wire = [cyl(0.008, 0.07, (-0.06 + 0.03 * i, 0, 0.02 * (-1) ** i), "Black", rot=(0, math.pi / 2, 0), verts=8, bevel=0, name="f_w%d" % i) for i in range(4)]
    o = join([glass, cap1, cap2, pin1, pin2, glow] + wire, "Part_Fuse")
    return to_base_origin(o)

def build_circuit():
    pcb = box((0.30, 0.30, 0.028), (0, 0, 0.014), "Teal", bevel=0.006, name="c_pcb")
    chip = box((0.15, 0.15, 0.03), (0, 0, 0.043), "SteelDark", bevel=0.008, name="c_chip")
    top = box((0.10, 0.10, 0.012), (0, 0, 0.064), "SteelLight", bevel=0.006, name="c_top")
    spark = box((0.04, 0.04, 0.012), (0, 0, 0.074), "GlowGreen", bevel=0.004, name="c_spark")
    parts = [pcb, chip, top, spark]
    for side in range(4):
        for k in range(4):
            off = -0.105 + 0.07 * k
            loc = [(off, 0.165, 0.016), (off, -0.165, 0.016), (0.165, off, 0.016), (-0.165, off, 0.016)][side]
            sz = (0.026, 0.055, 0.016) if side < 2 else (0.055, 0.026, 0.016)
            parts.append(box(sz, loc, "Steel", bevel=0.004, name="c_leg"))
    for k in range(5):
        parts.append(box((0.10 if k % 2 else 0.06, 0.006, 0.004), (-0.1 + 0.05 * k, 0.11 - 0.05 * k, 0.03), "GlowGreen", bevel=0, name="c_trace"))
    o = join(parts, "Part_Circuit")
    return to_base_origin(o)

def build_cable():
    parts = []
    cols = ["Blue", "Red", "Yellow"]
    for i, c in enumerate(cols):
        R = 0.15 - i * 0.012
        parts.append(torus(R, 0.026, (0, 0, 0.026 + i * 0.012), c, major=44, minor=12, name="cab_ring"))
    for i, c in enumerate(cols):
        R = 0.155 - i * 0.012
        parts.append(torus(R, 0.026, (0, 0, 0.026 + 0.056 + i * 0.01), c, major=44, minor=12, name="cab_ring2"))
    # plugs hanging off the coil
    parts.append(cyl(0.04, 0.09, (-0.17, -0.13, 0.04), "SteelDark", rot=(0, math.pi / 2, 0.6), verts=20, bevel=0.006, name="cab_plugA"))
    parts.append(cyl(0.04, 0.09, (0.17, -0.13, 0.04), "Yellow", rot=(0, math.pi / 2, -0.6), verts=20, bevel=0.006, name="cab_plugB"))
    o = join(parts, "Part_Cable")
    return to_base_origin(o)

def build_relay():
    body = box((0.30, 0.12, 0.26), (0, 0, 0.13), "SteelDark", bevel=0.012, name="r_body")
    inner = box((0.24, 0.02, 0.20), (0, -0.056, 0.13), "Black", bevel=0.004, name="r_inner")
    door = box((0.15, 0.012, 0.25), (-0.145, -0.15, 0.13), "Steel", rot=(0, 0, 0.0), bevel=0.01, name="r_door")
    bolt = box((0.04, 0.014, 0.10), (-0.145, -0.158, 0.13), "Yellow", bevel=0.004, name="r_bolt")
    parts = [body, inner, door, bolt]
    for i, c in enumerate(("Red", "Blue", "Yellow")):
        parts.append(cyl(0.012, 0.16, (-0.06 + 0.06 * i, -0.058, 0.17), c, verts=10, bevel=0, name="r_wire"))
        parts.append(box((0.03, 0.03, 0.05), (-0.06 + 0.06 * i, -0.065, 0.09), c, bevel=0.004, name="r_sw"))
    parts.append(box((0.14, 0.03, 0.05), (0, -0.062, 0.09), "SteelLight", bevel=0.004, name="r_rail"))
    o = join(parts, "Part_Relay")
    return to_base_origin(o)

BUILDERS_SMALL = {"Gear": build_gear, "Fuse": build_fuse, "Circuit": build_circuit, "Cable": build_cable, "Relay": build_relay}
