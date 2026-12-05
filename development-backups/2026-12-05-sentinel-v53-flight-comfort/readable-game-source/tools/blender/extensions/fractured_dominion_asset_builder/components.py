"""Curated reusable mechanical assemblies, not a random hull kit."""
import math
from . import geometry as g

KINDS=['armour','vent','engine','turret','sensor','dock','cooling']

def build(kind,name,parent,col,mats,scale=1):
    root=g.empty(name,parent,col=col);root['component_type']=kind;root['interface_version']=1
    def box(label,c,size,role='gunmetal',bevel=.03):return g.box(label,c,size,material=mats[role],parent=root,col=col,bevel=bevel)
    def tube(label,a,b,r,role='steel',**kw):return g.tube(label,a,b,r,material=mats[role],parent=root,col=col,**kw)
    if kind=='armour':
        g.plate('Layered chamfered armour',[(-1,-1),(.7,-1),(1,-.6),(1,1),(-.7,1),(-1,.7)],0,.15,material=mats['olive'],parent=root,col=col,bevel=.035)
        for x in [-.75,.75]:
            for y in [-.75,.75]:tube('Captive armour fastener',(x,y,.15),(x,y,.2),.055,sides=6)
    elif kind=='vent':
        box('Recessed ventilation housing',(0,0,.12),(2,1.4,.24),'graphite')
        for x in [-1,1]:box('Vent edge rail',(x,0,.25),(.08,1.5,.13))
        for i in range(9):box('Angled heat-exchanger louvre',(-.8+i*.2,0,.27),(.09,1.25,.13),'steel',.01)
    elif kind=='engine':
        tube('Reactor pressure vessel',(0,1.8,0),(0,-.2,0),.75,'graphite',sides=24)
        for y in [-.1,.4,1.2,1.7]:tube('Engine containment collar',(0,y,0),(0,y+.12,0),.88,sides=24)
        tube('Expanding engine bell',(0,-.2,0),(0,-1.2,0),.52,'gunmetal',end_radius=1.05,sides=32)
        tube('Engine throat illumination',(0,-1.19,0),(0,-1.21,0),.84,'emissive',sides=32)
        for i in range(8):
            a=i*math.tau/8;x,z=math.cos(a)*.78,math.sin(a)*.78
            tube('Engine cooling artery',(x,1.6,z),(x,-.25,z),.055,sides=8)
        g.socket('ENGINE_'+name,(0,-1.22,0),root,'engine',col)
    elif kind=='turret':
        g.socket('HARDPOINT_'+name,(0,0,0),root,'weapon',col)
        yaw=g.empty('TurretYaw_'+name+'_LOD0',root,col=col);pitch=g.empty('TurretPitch_'+name+'_LOD0',yaw,(0,0,.45),col)
        g.tube('Rotating turret bearing',(0,0,0),(0,0,.3),1,material=mats['graphite'],parent=yaw,col=col,sides=24)
        g.profile('Armoured gun mantle',[(-.8,1.6,.7,0),(.5,1.8,.9,0),(1.1,1.2,.6,0)],material=mats['olive'],parent=pitch,col=col,bevel=.06)
        for x in [-.42,.42]:
            g.tube('Separate railgun barrel',(x,.7,0),(x,3.8,0),.13,material=mats['steel'],parent=pitch,col=col,sides=12)
            g.box('Railgun cooling jacket',(x,1.8,0),(.38,1.4,.35),material=mats['graphite'],parent=pitch,col=col,bevel=.035)
        g.socket('MUZZLE_'+name,(0,3.8,0),pitch,'muzzle',col)
    elif kind=='sensor':
        box('Sensor armoured base',(0,0,.2),(1.5,1.5,.4),'olive')
        tube('Antenna mast',(0,0,.4),(0,0,4),.07,sides=8)
        for z in [1.3,2.1,3]:tube('Cross-polar sensor element',(-.7,0,z),(.7,0,z),.025,sides=6)
        box('Sensor status beacon',(0,0,4.05),(.13,.13,.13),'emissive',0)
    elif kind=='dock':
        box('Dock internal pressure bulkhead',(0,1.4,1.1),(3,.25,2.5),'graphite')
        for x in [-1.6,1.6]:box('Dock armoured door jamb',(x,0,1.1),(.45,3,2.8),'gunmetal',.08)
        for z in [-.3,2.5]:box('Dock lintel and deck',(0,0,z),(3.7,3,.35),'gunmetal',.08)
        for i in range(5):
            for x in [-1.3,1.3]:box('Dock interior guidance strip',(x,-1.1+i*.5,2.2),(.08,.2,.06),'emissive',0)
        g.socket('DOCK_'+name,(0,-2,1.1),root,'docking_port',col)
    elif kind=='cooling':
        box('Radiator service frame',(0,0,.08),(2.2,2.8,.16),'graphite')
        for i in range(14):box('Radiator fin',(-.95+i*.145,0,.28),(.045,2.5,.4),'steel',.005)
        for x in [-1,1]:tube('Coolant manifold',(x,-1.3,.3),(x,1.3,.3),.08,sides=8)
    else:raise ValueError('Unknown mechanical component '+kind)
    root.scale=(scale,)*3;return root
