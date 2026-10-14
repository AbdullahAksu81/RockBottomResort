import math
from math import pi
exec(open(r"C:\Users\abdul\Desktop\Claude\RockBottomResort\Tools\Blender\partlib.py", encoding="utf-8").read())
HX = (0, pi/2, 0)   # cylinder axis along X
HY = (pi/2, 0, 0)   # cylinder axis along Y

def build_shaft():
    p=[cyl(0.06,1.3,(0,0,0),"Steel",HX,24,0.01)]
    p+=[cyl(0.085,0.16,(x,0,0),"Orange",HX,24,0.015) for x in(-0.55,0.55)]
    p+=[cyl(0.1,0.05,(x,0,0),"SteelDark",HX,24,0.01) for x in(-0.64,0.64)]
    p+=[cyl(0.075,0.1,(x,0,0),"Yellow",HX,24,0.01) for x in(-0.2,0.2)]
    p.append(box((0.3,0.05,0.05),(0,0,0.06),"SteelLight",bevel=0.01))
    return join(p,"Shaft")

def build_guiderail():
    p=[box((1.3,0.1,0.05),(0,0,0.12),"Steel",bevel=0.012),
       box((1.3,0.045,0.2),(0,0,0.02),"Steel",bevel=0.01),
       box((1.3,0.1,0.05),(0,0,-0.08),"Steel",bevel=0.012)]
    for x in(-0.55,-0.18,0.18,0.55):
        p.append(box((0.06,0.16,0.05),(x,0,-0.08),"Yellow",bevel=0.01))
        p.append(cyl(0.018,0.02,(x,0,0.16),"SteelDark",(0,0,0),12,0.004))
    p.append(box((0.03,0.105,0.2),(-0.64,0,0.02),"Orange",bevel=0.006))
    p.append(box((0.03,0.105,0.2),(0.64,0,0.02),"Orange",bevel=0.006))
    return join(p,"GuideRail")

def build_counterweight():
    p=[box((0.8,0.28,0.12),(0,0,0.06+i*0.125),"SteelDark",bevel=0.015) for i in range(4)]
    p.append(box((0.84,0.3,0.05),(0,0,0.025),"Orange",bevel=0.01))
    p.append(box((0.8,0.06,0.5),(0,0.17,0.3),"Yellow",bevel=0.012))
    p+=[cyl(0.03,0.6,(x,0,0.3),"SteelLight",(0,0,0),12,0.005) for x in(-0.3,0.3)]
    p.append(torus(0.08,0.022,(0,0,0.65),"SteelLight",(pi/2,0,0)))
    return join(p,"Counterweight")

def build_brake():
    outer=[(0.3*math.cos(a)*0.0+0.0,0) for a in()]
    p=[box((0.6,0.12,0.4),(0,0,0.2),"Orange",bevel=0.02),
       box((0.55,0.04,0.34),(0,-0.08,0.2),"Rubber",bevel=0.015),
       box((0.5,0.14,0.05),(0,0.01,0.43),"SteelDark",bevel=0.01)]
    for x in(-0.22,0.22):
        p.append(cyl(0.04,0.03,(x,0.07,0.28),"SteelLight",HY,16,0.006))
        p.append(cyl(0.04,0.03,(x,0.07,0.12),"SteelLight",HY,16,0.006))
    for i in range(3): p.append(box((0.02,0.05,0.3),(-0.15+i*0.15,-0.1,0.2),"Black",bevel=0.004))
    return join(p,"Brake")

def build_cabledrum():
    p=[cyl(0.3,0.04,(0,y,0.3),"Orange",HY,32,0.008) for y in(-0.2,0.2)]
    p.append(cyl(0.14,0.4,(0,0,0.3),"SteelDark",HY,24,0.01))
    p.append(cyl(0.255,0.36,(0,0,0.3),"Yellow",HY,32,0.01))
    p.append(torus(0.2,0.022,(0,-0.1,0.3),"Red",(pi/2,0,0)))
    p.append(cyl(0.05,0.5,(0,0,0.3),"SteelLight",HY,16,0.006))
    p.append(box((0.5,0.5,0.03),(0,0,0.015),"SteelDark",bevel=0.008))
    return join(p,"CableDrum")

def build_panel():
    p=[box((0.6,0.2,0.45),(0,0,0.225),"SteelDark",bevel=0.025),
       box((0.52,0.03,0.38),(0,-0.1,0.24),"Black",bevel=0.01),
       box((0.2,0.02,0.12),(-0.12,-0.12,0.32),"GlowGreen",bevel=0.006)]
    for i,m in enumerate(("Red","Yellow","Blue")):
        p.append(cyl(0.04,0.04,(-0.2+i*0.1,-0.12,0.16),m,HY,16,0.006))
    p.append(cyl(0.05,0.05,(0.18,-0.12,0.3),"Red",HY,20,0.008))
    for i in range(3): p.append(box((0.04,0.03,0.08),(0.1+i*0.07,-0.125,0.14),"SteelLight",bevel=0.006))
    p.append(box((0.6,0.22,0.03),(0,0,0.015),"Yellow",bevel=0.006))
    return join(p,"ControlPanel")

def build_motorcoil():
    p=[cyl(0.14,0.5,(0,0,0.16),"Blue",HX,32,0.015)]
    p+=[cyl(0.16,0.04,(x,0,0.16),"SteelLight",HX,32,0.008) for x in(-0.12,0.12)]
    p.append(cyl(0.05,0.3,(0.36,0,0.16),"SteelLight",HX,20,0.008))
    p.append(cyl(0.075,0.07,(0.2,0,0.16),"SteelDark",HX,20,0.01))
    p.append(cyl(0.075,0.07,(-0.28,0,0.16),"SteelDark",HX,20,0.01))
    p.append(box((0.5,0.34,0.03),(0,0,0.015),"SteelDark",bevel=0.008))
    p.append(cyl(0.035,0.1,(0,0,0.34),"Orange",(0,0,0),16,0.008))
    return join(p,"MotorCoil")

def build_battery():
    p=[box((0.5,0.28,0.3),(0,0,0.15),"Blue",bevel=0.02),
       box((0.52,0.3,0.05),(0,0,0.325),"SteelDark",bevel=0.012)]
    p+=[cyl(0.04,0.06,(x,-0.08,0.38),"Red" if x<0 else "Black",(0,0,0),16,0.006) for x in(-0.15,0.15)]
    p.append(box((0.3,0.01,0.12),(0,-0.14,0.17),"Cream",bevel=0.003))
    p.append(box((0.18,0.015,0.04),(0,-0.145,0.17),"Yellow",bevel=0.003))
    return join(p,"Battery")

def build_tank():
    p=[cyl(0.17,0.5,(0,0,0.32),"GlowGreen",(0,0,0),32,0.02)]
    for z in(0.07,0.57): p.append(cyl(0.2,0.07,(0,0,z),"SteelDark",(0,0,0),32,0.012))
    import math as m
    for i in range(6):
        a=i*pi/3; p.append(cyl(0.015,0.5,(0.2*m.cos(a),0.2*m.sin(a),0.32),"SteelLight",(0,0,0),10,0.003))
    p.append(cyl(0.05,0.06,(0,0,0.63),"Orange",(0,0,0),16,0.008))
    return join(p,"GlowTank")

def build_gauge():
    p=[cyl(0.04,0.18,(0,0,0.09),"SteelDark",(0,0,0),16,0.006),
       cyl(0.14,0.07,(0,0,0.28),"SteelLight",HY,32,0.012),
       cyl(0.115,0.02,(0,-0.04,0.28),"Cream",HY,32,0.004),
       box((0.01,0.012,0.09),(0.015,-0.055,0.31),"Red",rot=(0,-0.6,0),bevel=0.002)]
    p.append(cyl(0.05,0.2,(0,0,0.02),"Red",HX,16,0.008))
    p.append(cyl(0.025,0.22,(0,0,0.06),"SteelDark",(0,0,0),12,0.004))
    p.append(torus(0.06,0.018,(0,0,0.2),"Red",(0,0,0)))
    return join(p,"Gauge")

def build_lamp():
    p=[cyl(0.17,0.08,(0,0,0.04),"SteelDark",(0,0,0),24,0.012),
       cyl(0.13,0.2,(0,0,0.18),"Red",(0,0,0),24,0.02),
       sphere(0.13,(0,0,0.28),"Red",(1,1,0.75),24),
       cyl(0.15,0.03,(0,0,0.1),"Yellow",(0,0,0),24,0.008)]
    for i in range(3):
        a=i*2*pi/3; p.append(box((0.025,0.02,0.1),(0.14*math.cos(a),0.14*math.sin(a),0.2),"SteelLight",rot=(0,0,a),bevel=0.004))
    return join(p,"AlarmLamp")

def build_buttonbox():
    p=[box((0.4,0.22,0.35),(0,0,0.175),"Yellow",bevel=0.02),
       box((0.34,0.02,0.28),(0,-0.115,0.19),"SteelDark",bevel=0.008),
       cyl(0.06,0.05,(-0.07,-0.14,0.26),"Red",HY,24,0.01),
       cyl(0.025,0.03,(0.1,-0.13,0.28),"GlowGreen",HY,16,0.005)]
    p.append(box((0.04,0.03,0.14),(0.08,-0.14,0.16),"Red",rot=(0,0.5,0),bevel=0.008))
    p.append(sphere(0.03,(0.12,-0.14,0.22),"Red"))
    p.append(box((0.42,0.24,0.03),(0,0,0.015),"SteelDark",bevel=0.006))
    return join(p,"ButtonBox")

def build_flange():
    p=[cyl(0.24,0.06,(0,0,0.03),"SteelLight",(0,0,0),32,0.012),
       cyl(0.12,0.2,(0,0,0.16),"Steel",(0,0,0),24,0.015),
       cyl(0.24,0.06,(0,0,0.29),"SteelLight",(0,0,0),32,0.012)]
    for i in range(8):
        a=i*pi/4; p.append(cyl(0.025,0.34,(0.18*math.cos(a),0.18*math.sin(a),0.16),"Orange",(0,0,0),12,0.004))
    p.append(cyl(0.07,0.02,(0,0,0.31),"SteelDark",(0,0,0),20,0.005))
    return join(p,"Flange")

BUILD_ALL = {
 "Part_Shaft":build_shaft,"Part_GuideRail":build_guiderail,"Part_Counterweight":build_counterweight,
 "Part_BrakePad":build_brake,"Part_CableDrum":build_cabledrum,"Part_ControlPanel":build_panel,"Part_MotorCoil":build_motorcoil,
 "Decor_Battery":build_battery,"Decor_GlowTank":build_tank,"Decor_Gauge":build_gauge,"Decor_AlarmLamp":build_lamp,
 "Decor_ButtonBox":build_buttonbox,"Decor_Flange":build_flange}
