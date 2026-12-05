"""Sentinel silhouette revision: a stepped warship, not an extruded slab.

Construction volumes have separate engineering purposes and deliberate negative space.
The common builder supplies UVs, material roles, sockets and export preparation.
"""
import math,bpy

def build_sentinel(b):
    # A narrow forward keel, pinched waist and high aft engineering block.
    b.profile('Load-bearing stepped keel',[
        (-44,7,3,-1),(-33,10,5,-1),(-20,9,5,0),(-8,7,4,0),
        (5,5.5,3,-1),(25,5,3,-1),(44,3,2,-1),(55,.6,.9,-1)],'hull','Hull')
    b.profile('Aft reactor containment hull',[
        (-43,5,4,1),(-36,8,6,1),(-24,7,6,2),(-17,5,4,2)],'hull','Engineering')
    b.profile('Forward armoured fighting compartment',[
        (-10,5.5,3,1),(-2,8,4,2),(14,7,4,1),(29,5,3,0),(42,3,1.7,-.4)],'hull','Hull')
    b.profile('Ventral pressure hull',[
        (-29,5,2,-6),(-22,7,3,-7),(-3,5,2.7,-6),(15,2,1,-4)],'dark','VentralKeel')
    # Forward split armour cheeks leave a visible recessed sensor/weapon trench.
    for side in (-1,1):
        points=[(side*2,52),(side*5.5,39),(side*9,14),(side*8.5,1),(side*4,5),(side*3,30)]
        if side<0:points.reverse()
        b.wing('Tapered prow cheek',points,1.4,3.3,'hull','Armour')
        # Raised stepped shoulders: individually angled, rather than a flat tiled roof.
        for index,(y,reach,z) in enumerate([(-21,15,5.5),(-10,13,4.8),(1,11,3.8)]):
            points=[(side*6,y-6),(side*reach,y-4),(side*(reach+1.5),y+1),
                    (side*(reach-2),y+6),(side*6,y+4)]
            if side<0:points.reverse()
            plate=b.wing('Faceted shoulder armour',points,z,2.2,'paint' if index==1 else 'hull','Armour')
            # Under-plate stand-offs and visible recessed machinery in the gaps.
            for offset in (-2,2):
                b.cylinder('Armour shock strut',(side*7,y+offset,1),(side*(reach-1),y+offset,z-.8),.35,'steel','ArmourSupports',segments=10)
            for j in range(4):
                b.box('Shoulder inset heat exchanger',(side*(reach-3),y-2+j*1.2,z+1.25),(3.5,.28,.25),'dark','Radiators',bevel=.03)
        # Aft propulsion is enclosed by sloped armoured fairings, with exposed bells.
        x=side*12
        shell=b.profile('Engine armoured coupling fairing',[
            (-35,3.3,3.4,0),(-29,4,4,0),(-23,3.5,3,0),(-19,1.8,1.8,0)],'hull','EngineHousing_'+str(side))
        shell.location.x=x
        b.engine(x,-43,0,1.2,0 if side<0 else 1)
        # Shallow angular collar at the forward end makes the engine part of the hull.
        b.cylinder('Reactor thrust transfer',(side*6,-27,-2),(x,-32,-2),1.8,'dark','EngineMounts',segments=12)
        for z in (-2.8,2.8):
            b.cylinder('Engine structural brace',(side*6,-22,z),(side*15,-36,z),.48,'steel','EngineMounts',segments=10)
        for j in range(3):
            b.box('Shroud service cooling slit',(x,-32+j*2.7,4.1),(4,.38,.3),'dark','EngineHousing_'+str(side),bevel=.04)
        for zz in (-3.3,3.3):
            for dx in (-2.2,2.2):
                b.cylinder('External engine protection rail',(x+dx,-44,zz),(x+dx,-28,zz),.20,'steel','EngineCage',segments=10)
        for y in (-41,-36):
            b.box('Engine inspection gantry',(x,y,3.6),(5,.55,.45),'hull','EngineCage',bevel=.12)
        # Recessed fuel/thermal lines along exposed waist, behind the armour edge.
        for i in range(3):
            b.cylinder('Protected service trunk',(side*(6.4+i*.7),-21,-2.2),(side*(5+i*.45),9,-2.7),.22,'steel' if i==0 else 'dark','Pipework',segments=8)
        for y in (-24,-14,-4,6):
            b.box('Service trunk clamp',(side*7,y,-2.5),(3,.5,1.2),'hull','Pipework',bevel=.08)
        # Small broadside missile cells sit in armoured shoulders, not on deck blocks.
        for j in range(3):
            y=-13+j*2.4
            b.cylinder('Recessed broadside missile cell',(side*11.5,y,1.8),(side*12.2,y,1.8),.7,'dark','Missiles',segments=12)
            b.cylinder('Missile cell outer lip',(side*12,y,1.8),(side*12.3,y,1.8),.85,'steel','Missiles',segments=12)
        # RCS blocks are clustered on actual extremities.
        for index,(y,z,xx) in enumerate([(38,-1,5),(-38,0,17),(2,-4,7)]):
            b.box('RCS armoured socket',(side*xx,y,z),(1.7,2.7,2.5),'hull','Thrusters',bevel=.25)
            for zz in (-.6,.6):
                b.cylinder('RCS recessed nozzle',(side*(xx+.7),y,z+zz),(side*(xx+1.1),y,z+zz),.32,'dark','Thrusters',segments=12)
            b.socket(f'THRUSTER_{"L" if side<0 else "R"}_{index:02}',(side*(xx+1.2),y,z),'thruster')
        # Faction bands are narrow recognition marks on structural armour.
        b.box('Olive shoulder recognition stripe',(side*10,-10,6.08),(1.15,7,.18),'paint','Registration',bevel=.025)
        for j in range(3):
            b.box('Muted warning chevron',(side*9.9,-17+j*.65,6.6),(2,.25,.12),'markings','Registration',bevel=.015)
        b.box('Recessed navigation light',(side*5,35,1.9),(.4,1,.3),'emissive','Navigation',bevel=.03)
    # Tall offset command volumes produce an identifiable side profile.
    b.profile('Armoured command neck',[
        (-22,4.5,2.5,8),(-16,5,3,10),(-9,4,2,10),(-5,2.5,1.5,8)],'hull','Bridge')
    b.profile('Sloped command observation blister',[
        (-18,4.2,1.2,13),(-10,4.8,1.4,13),(-5,3,1,11.5)],'paint','Bridge')
    for side in (-1,1):
        # Windows are small recessed armoured strips, not a glowing toy cockpit.
        for j in range(4):
            b.box('Armoured command viewport',(side*(1+j*.7),-5.05,11.8),(.42,.16,.38),'dark','Bridge',bevel=.04)
    b.box('Bridge dorsal recess',(0,-14,14.5),(5,5,.24),'dark','Bridge')
    for i in range(6):b.box('Bridge heat rejection fins',(0,-16+i*.7,14.7),(4,.18,.35),'steel','Bridge',bevel=.035)
    # Central engineering trench: tanks, cables and cross-ribs are visibly recessed.
    for side in (-1,1):
        b.cylinder('Reactor cooling manifold',(side*3,-39,8),(side*3,-25,8),.75,'dark','Reactor',segments=16)
        b.cylinder('Reactor pressure feed',(side*1.4,-40,8.2),(side*1.4,-22,8.2),.28,'steel','Reactor',segments=10)
    for j in range(5):
        b.box('Engineering trench cross-rib',(0,-38+j*3.1,8.5),(8,.55,.7),'hull','Reactor',bevel=.15)
    for side in (-1,1):
        for y in (-35,-27,-2,9,20):
            x=side*(8 if y<0 else 4.5)
            b.box('Inset maintenance access',(x,y,4.5 if y<0 else 4.2),(2.6,3,.16),'dark','Maintenance',bevel=.06)
            b.box('Raised access panel',(x,y,4.62 if y<0 else 4.32),(2.3,2.7,.12),'hull','Maintenance',bevel=.05)
            for offset in (-.8,.8):
                b.cylinder('Captive panel fastener',(x+offset,y+1,4.65 if y<0 else 4.35),(x+offset,y+1,4.8 if y<0 else 4.5),.10,'steel','Fasteners',segments=8)
    # Service bays built into the shoulder voids: small valves, cables and sloped covers.
    for side in (-1,1):
        for bay,y in enumerate((-16,-5,7,19,30)):
            xx=side*(8.1 if y<0 else 6.3 if y<15 else 4.5)
            for j in range(5):
                b.cylinder('Recessed conduit bundle',(xx,y-3+j*.18,-1.6+j*.4),(xx,y+3,-1.6+j*.4),.11,'steel' if j%3==0 else 'dark','ServiceBays',segments=8)
            for j in range(3):
                b.box('Valve junction housing',(xx,y-1.6+j*1.5,.6),(.9,.8,.8),'dark','ServiceBays',bevel=.12)
                b.cylinder('Valve access cap',(xx-side*.3,y-1.6+j*1.5,.6),(xx+side*.7,y-1.6+j*1.5,.6),.22,'steel','ServiceBays',segments=10)
            for offset in (-3.5,3.5):
                b.box('Service bay recessed frame',(xx,y+offset,-.3),(1,.45,4),'hull','ServiceBays',bevel=.12)
        for y in (-30,-16,-3,13,27):
            xx=side*(6 if y<0 else 4)
            for index in range(5):
                b.box('Ventral thermal louvre',(xx,y+index*.5,-7 if y<0 else -3.8),(3.3,.18,.5),'dark','Radiators',bevel=.025)
        # Asymmetrically sized auxiliary equipment creates believable scale cues.
        for j in range(7):
            y=-32+j*7;xx=side*(4.5 if y<0 else 3)
            b.box('Flush avionics service cassette',(xx,y,7.2 if y<0 else 4.5),(1.7,2.1,.4),'hull','Maintenance',bevel=.10)
            for k in range(4):b.box('Cassette cooling slot',(xx,y-.7+k*.4,7.46 if y<0 else 4.76),(1.1,.12,.12),'dark','Maintenance',bevel=.015)
    # One prominent dorsal rail turret and an independent ventral mount.
    b.turret(0,9,6.3,0,1.12)
    b.turret(0,-24,-10.5,1,.72)
    bpy.data.objects[b.turrets[-1]].rotation_euler=(0,math.pi,0)
    # An original low-profile phased array replaces the satellite-dish silhouette.
    array=b.profile('Angled phased-array housing',[
        (-27,2.2,.9,11),(-23,3.3,1.3,11),(-20,2.5,.9,11)],'dark','Sensors')
    for j in range(5):b.box('Phased-array ceramic element',((j-2)*.8,-20.2,11.1),(.48,.35,1.1),'steel','Sensors',bevel=.05)
    b.cylinder('Communications mast',(-3,-18,13),(-3,-18,19),.15,'steel','Sensors',segments=10)
    b.cylinder('Communications cross aerial',(-5,-18,17),(-1,-18,17),.11,'dark','Sensors',segments=8)
    b.labels(5,5)
    b.socket('HULL_FRONT_INTERFACE',(0,30,-1),'hull-section')
    b.socket('HULL_AFT_INTERFACE',(0,-28,0),'hull-section')
    b.socket('BRIDGE_INTERFACE',(0,-14,10),'bridge')
    b.socket('CORPORATION_LOGO',(8,-10,5),'decal')
    return b
