"""Fractured Dominion original modular hard-surface ship production.
Run: blender -b --python tools/blender/ship_generator.py -- --ships TCD_Sentinel
"""
import bpy, bmesh, math, random, json, sys, time, argparse
from pathlib import Path
from mathutils import Vector
sys.path.insert(0, str(Path(__file__).resolve().parent))
from fleet_catalog import ROOT, fleet, PALETTES
from material_generator import materials

class Builder:
    def __init__(self, spec):
        self.spec=spec; self.random=random.Random(spec["seed"]); self.mats=materials(spec["faction"])
        self.root=self.empty(spec["id"]); self.scale_root=self.empty("AssetScale",self.root)
        self.lod=self.empty("LOD0",self.scale_root); self.groups={}; self.sockets=[]; self.turrets=[]
    def empty(self,name,parent=None,location=(0,0,0)):
        obj=bpy.data.objects.new(name,None); bpy.context.collection.objects.link(obj); obj.parent=parent; obj.location=location; return obj
    def group(self,name):
        if name not in self.groups:
            self.groups[name]=self.empty("COMP_"+name,self.lod); self.groups[name]["component_type"]=name.split("_")[0]; self.groups[name]["interface_version"]=1
        return self.groups[name]
    def mesh(self,name,vertices,faces,material="hull",group="Hull",parent=None,bevel=0):
        mesh=bpy.data.meshes.new(name); mesh.from_pydata(vertices,[],faces); mesh.update()
        obj=bpy.data.objects.new(name,mesh); bpy.context.collection.objects.link(obj); obj.parent=parent or self.group(group); mesh.materials.append(self.mats[material])
        uv=mesh.uv_layers.new(name="UVMap")
        for face in mesh.polygons:
            axis=max(range(3),key=lambda i: abs(face.normal[i])); a,b=[i for i in range(3) if i!=axis]
            for index in face.loop_indices:
                co=mesh.vertices[mesh.loops[index].vertex_index].co; uv.data[index].uv=(co[a]*.095,co[b]*.095)
        if bevel:
            mod=obj.modifiers.new("Machined edge breaks","BEVEL"); mod.width=bevel; mod.segments=2; mod.affect="EDGES"
            mod=obj.modifiers.new("Weighted manufacturing normals","WEIGHTED_NORMAL"); mod.keep_sharp=True; mod.weight=50
        return obj
    def box(self,name,position,size,material="hull",group="Hull",parent=None,bevel=.12):
        x,y,z=position; a,b,c=[s*.5 for s in size]
        v=[(x+sx*a,y+sy*b,z+sz*c) for sx,sy,sz in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
        return self.mesh(name,v,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],material,group,parent,bevel)
    def profile(self,name,sections,material="hull",group="Hull",parent=None):
        vertices=[]
        for y,w,h,z in sections:
            vertices.extend([(x*w,y,z+v*h) for x,v in [(-.72,-1),(.72,-1),(1,-.62),(1,.62),(.72,1),(-.72,1),(-1,.62),(-1,-.62)]])
        faces=[tuple(reversed(range(8))),tuple(range((len(sections)-1)*8,len(sections)*8))]
        for j in range(len(sections)-1):
            for i in range(8): faces.append((j*8+i,j*8+(i+1)%8,(j+1)*8+(i+1)%8,(j+1)*8+i))
        return self.mesh(name,vertices,faces,material,group,parent,bevel=.08)
    def wing(self,name,points,z,height,material="paint",group="Hull"):
        n=len(points); vertices=[(x,y,z+sz*height*.5) for sz in (-1,1) for x,y in points]
        faces=[tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
        return self.mesh(name,vertices,faces,material,group,bevel=.13)
    def cylinder(self,name,a,b,radius,material="steel",group="Machinery",parent=None,segments=16,end_radius=None):
        a,b=Vector(a),Vector(b); direction=(b-a).normalized(); reference=Vector((0,0,1)) if abs(direction.z)<.9 else Vector((1,0,0)); u=direction.cross(reference).normalized(); v=direction.cross(u).normalized()
        vertices=[]
        for center,r in [(a,radius),(b,end_radius if end_radius is not None else radius)]:
            vertices.extend([center+(u*math.cos(i*math.tau/segments)+v*math.sin(i*math.tau/segments))*r for i in range(segments)])
        faces=[tuple(reversed(range(segments))),tuple(range(segments,2*segments))]+[(i,(i+1)%segments,(i+1)%segments+segments,i+segments) for i in range(segments)]
        obj=self.mesh(name,vertices,faces,material,group,parent)
        for polygon in obj.data.polygons: polygon.use_smooth=len(polygon.vertices)==4
        return obj
    def socket(self,name,position,kind,parent=None):
        obj=self.empty(name,parent or self.scale_root,position); obj["socket_type"]=kind; obj["interface_version"]=1
        self.sockets.append(dict(name=name,kind=kind,position=list(position))); return obj
    def engine(self,x,y,z,size=1,index=0,integrated=False):
        group=f"Engine_{index:02}"; r=2.6*size
        self.cylinder("Engine pressure vessel",(x,y+7*size,z),(x,y-1*size,z),r,"dark",group,segments=24)
        for offset in [-.5,1.5,4,6.5]:
            self.cylinder("Engine reinforcement collar",(x,y+offset*size,z),(x,y+(offset+.38)*size,z),r*1.12,"steel",group,segments=24)
        self.cylinder("Bell heat shield",(x,y-1*size,z),(x,y-5.7*size,z),r*.8,"dark",group,segments=32,end_radius=r*1.3)
        self.cylinder("EngineGlow_%02d"%index,(x,y-5.63*size,z),(x,y-5.7*size,z),r*.90,"emissive",group,segments=24)
        for i in range(8):
            a=i*math.tau/8; xx=x+math.cos(a)*r; zz=z+math.sin(a)*r
            self.cylinder("Cooling artery",(xx,y+5*size,zz),(xx,y-.3*size,zz),.18*size,"steel",group,segments=8)
        if not integrated: self.box("Engine coupling",(x,y+6*size,z),(r*1.8,4*size,r*1.5),"paint",group)
        self.socket(f"ENGINE_{index:02}",(x,y-5.8*size,z),"engine")
    def turret(self,x,y,z,index=0,size=1,weapon="rail"):
        mount=self.socket(f"HARDPOINT_{index:02}",(x,y,z),"weapon")
        yaw=self.empty(f"TurretYaw_{index:02}_LOD0",self.lod,(x,y,z)); yaw["axis"]="yaw"; yaw["hardpoint"]=mount.name
        pitch=self.empty(f"TurretPitch_{index:02}_LOD0",yaw,(0,0,1.2*size)); pitch["axis"]="pitch"
        self.cylinder("Turret ring",(0,0,0),(0,0,.9*size),2.2*size,"dark",parent=yaw,segments=24)
        self.box("Turret mantle",(0,0,0),(4.3*size,4.8*size,2.1*size),"paint",parent=pitch,bevel=.22*size)
        for side in (-1,1):
            xx=side*.95*size
            self.cylinder("Independent gun barrel",(xx,1.7*size,0),(xx,8*size,0),.38*size,"steel",parent=pitch,segments=12)
            self.box("Rail cooling shroud",(xx,3.4*size,.25*size),(.7*size,3.6*size,.7*size),"dark",parent=pitch)
            self.cylinder("Muzzle brake",(xx,7*size,0),(xx,8.3*size,0),.55*size,"dark",parent=pitch,segments=12)
        self.socket(f"MUZZLE_{index:02}",(0,8.5*size,0),"muzzle",pitch)
        self.turrets.append(yaw.name)
    def missile_pod(self,x,y,z,index):
        g=f"Missiles_{index}"; self.box("Missile armoured cassette",(x,y,z),(4.4,8,3.4),"paint",g)
        for xx in (-1.1,1.1):
            for zz in (-.8,.8): self.cylinder("Recessed launch tube",(x+xx,y+3.9,z+zz),(x+xx,y+4.08,z+zz),.65,"dark",g,segments=12)
    def detail(self,width=10,height=5,rows=12,wide=False):
        rnd=self.random
        for i in range(rows):
            y=-31+i*64/max(1,rows-1)
            for side in (-1,1):
                # Inset maintenance trays, overlapping armour and dark panel gutters.
                self.box("Maintenance recess",(side*width,y,height+.18),(width*.8,4.5,.35),"dark","Armour")
                self.box("Armour service plate",(side*width,y+.12,height+.5),(width*.76,4.15,.42),"paint" if i%4 else "hull","Armour",bevel=.09)
                self.box("Layered flank plate",(side*(width*1.5),y,0),(1.4,4.8,height*1.4),"hull","Armour",bevel=.22)
                for j in range(3):
                    self.box("Thermal vent fin",(side*width,y-1.3+j*.55,height+.85),(width*.55,.18,.25),"dark","Radiators",bevel=.025)
                for j in range(2):
                    self.cylinder("Captive fastener",(side*width+(j-.5)*width*.55,y+1.5,height+.67),(side*width+(j-.5)*width*.55,y+1.5,height+.86),.13,"steel","Fasteners",segments=8)
        for i in range(rows*3):
            y=rnd.uniform(-36,34); x=rnd.uniform(-width*.65,width*.65)
            self.box("Recessed mechanical manifold",(x,y,height+.5),(rnd.uniform(.5,1.8),rnd.uniform(1,3),rnd.uniform(.25,.7)),"steel" if i%5==0 else "dark","Machinery",bevel=.04)
        for side in (-1,1):
            for y in (-31,0,31):
                self.box("RCS recessed mount",(side*(width*1.5+1),y,-1),(1.3,2.2,2),"dark","Thrusters")
                self.cylinder("RCS nozzle",(side*(width*1.5+1),y,-1),(side*(width*1.5+1.8),y,-1),.48,"steel","Thrusters",segments=12)
                self.socket(f"THRUSTER_{'L' if side<0 else 'R'}_{y+31:02}",(side*(width*1.5+1.8),y,-1),"thruster")
        self.socket("HULL_FRONT_INTERFACE",(0,38,0),"hull-section")
        self.socket("HULL_AFT_INTERFACE",(0,-38,0),"hull-section")
        self.socket("BRIDGE_INTERFACE",(0,-16,height+2),"bridge")
        self.socket("CORPORATION_LOGO",(width,10,height+1),"decal")
    def labels(self,width,height):
        # Original line-stencil alphabet: no redistributed font files.
        glyphs={"0":"abcedf","1":"bc","2":"abged","3":"abgcd","4":"fgbc","5":"afgcd","6":"afgedc","7":"abc","8":"abcdefg","9":"abfgcd","T":"ahi","C":"afed","D":"abced","A":"abcefg","F":"afge","V":"fej","I":"adi","O":"abcdef","S":"afgcd","-":"g"}
        segments={"a":((0,1),(.6,1)),"b":((.6,1),(.6,.5)),"c":((.6,.5),(.6,0)),"d":((0,0),(.6,0)),"e":((0,0),(0,.5)),"f":((0,.5),(0,1)),"g":((0,.5),(.6,.5)),"h":((.3,1),(.3,.5)),"i":((.3,.5),(.3,0)),"j":((0,0),(.6,.5))}
        text=self.spec["registration"]; size=1.2; origin=-len(text)*size*.4
        for index,char in enumerate(text):
            for segment in glyphs.get(char,"g"):
                a,b=segments[segment]; x=origin+index*size*.85
                self.cylinder("Hull registration stencil",(x+a[0]*size,13+a[1]*size,height+1.0),(x+b[0]*size,13+b[1]*size,height+1.0),.07,"markings","Registration",segments=4)
        # Faction-specific original geometric badges and restrained recognition stripes.
        for i in range(3):
            if self.spec["faction"]=="AF": self.wing("Precision insignia",[(width-1+i*.6,20),(width+1+i*.6,21.5),(width-1+i*.6,23)],height+.9,.10,"markings","Registration")
            else: self.box("Faction insignia bar",(width*.75+i*.8,21,height+1),(0.4,3+i*.5,.13),"markings","Registration",bevel=.02)
        for side in (-1,1): self.box("Recognition band",(side*width,5,height+.95),(.35,7,.13),"markings","Registration",bevel=.015)
    def mining_arm(self,side,y,index,armored=False):
        pivot=self.empty(f"MiningArmPivot_{index:02}_LOD0",self.lod,(side*14,y,0)); pivot["axis"]="mining_arm"
        end=(side*15,7,-3)
        self.box("Mining shoulder",(side*1,0,0),(5,6,4),"paint",parent=pivot)
        for z in (-1,1): self.cylinder("Articulated extraction beam",(0,0,z),(end[0],end[1],end[2]+z),.65,"steel",parent=pivot,segments=12)
        self.cylinder("Hydraulic actuator",(side*2,-1,0),(side*11,5,-2),.9,"dark",parent=pivot,segments=16)
        self.cylinder("Mining cutter",end,(end[0],end[1]+6,end[2]),2,"paint",parent=pivot,segments=20,end_radius=1.1)
        for i in range(6):
            angle=i*math.tau/6
            self.box("Cutter tooth",(end[0]+math.cos(angle)*1.5,end[1]+5.8,end[2]+math.sin(angle)*1.5),(.5,1.1,.5),"steel",parent=pivot)
        self.socket(f"MINING_TOOL_{index:02}",(side*29,y+13,-3),"mining-tool")
    def sensor(self,x,y,z,index=0):
        group=f"Sensor_{index}"; self.cylinder("Sensor mast",(x,y,z),(x,y,z+6),.3,"steel",group,segments=10)
        self.cylinder("Aperture dish",(x,y,z+6),(x,y,z+7),2.4,"dark",group,segments=20,end_radius=3)
        self.box("Sensor focal block",(x,y,z+7),(1,1,1),"paint",group)
        for i in range(3): self.box("Array antenna",(x+(i-1)*1.4,y,z+9),(0.15,.15,4-i*.3),"steel",group,bevel=.025)
    def build(self):
        if self.spec['id']=='TCD_Sentinel':
            from sentinel_design import build_sentinel
            return build_sentinel(self)
        faction=self.spec["faction"]; role=self.spec["role"]; variant=self.spec["variant"]
        mining=role=="Mining"; cargo=role=="Industrial"; science=role=="Exploration"; logistics=role=="Logistics"
        large=role in ("Cruiser","Battlecruiser","Battleship")
        rows=12 if not large else 18 if role=="Cruiser" else 24 if role=="Battlecruiser" else 34
        if faction=="TCD":
            width=7 if variant==2 else 18 if variant in (3,4) else 8 if science else 10
            self.profile("Armoured keel",[(-43,width*.7,5,0),(-32,width,6,0),(25,width,6,0),(42,width*.8,4,0),(48,width*.6,3,0)])
            self.profile("Protected command citadel",[(-25,width*.5,2.5,7),(-13,width*.55,2.5,7),(-7,width*.43,1.6,7)],"paint","Bridge")
            self.box("Citadel recessed roof",(0,-16,9.8),(width*.8,10,.25),"dark","Bridge")
            self.box("Recessed command glazing",(0,-6.9,7.8),(width*.85,.3,1.1),"dark","Bridge")
            for side in (-1,1):
                self.box("Engine outrigger",(side*13,-34,0),(11,10,3),"hull","EngineMounts")
                self.engine(side*16,-40,0,1.15,0 if side<0 else 1)
                if variant==4: self.engine(side*26,-38,-2,.9,2 if side<0 else 3)
                if not mining and not cargo: self.missile_pod(side*width,18,6,0 if side<0 else 1)
            self.detail(width,6,rows); self.labels(width,6)
            for side in (-1,1):
                self.cylinder("Exposed reactor feed",(side*4,-32,-5),(side*4,-5,-5),.5,"steel","Reactor")
                for j in range(7): self.box("Ventral radiator vane",(side*7,-27+j*3,-6),(6,.45,3),"dark","Radiators")
                self.box("Recessed navigation light",(side*7,37,3),(1.2,.25,.3),"emissive","Navigation")
            if variant==2:
                for side in (-1,1): self.cylinder("Longbow spinal rail",(side*2,0,8),(side*2,57,8),.9,"steel","SpinalWeapon",segments=16)
        elif faction=="AF":
            width=7 if not large else 12
            self.profile("Precision central spar",[(-42,6,3,0),(-25,9,4,0),(9,8,3,0),(52,1.2,1,0)],"hull")
            for side in (-1,1):
                wing_width=18 if science else [24,19,28,34,38,24,24,24,18][variant]
                points=[(side*5,40),(side*wing_width,-4),(side*(wing_width*.8),-31),(side*7,-41)]
                if side<0: points.reverse()
                self.wing("Swept ceramic flight shell",points,0,5,"paint","Armour")
                self.wing("Layered precision armour",[(x*.96,y*.85+1) for x,y in points],3,1,"hull","Armour")
                self.engine(side*12,-34,-1,.85,0 if side<0 else 1,True)
                for j in range(5): self.box("Shield projector tile",(side*12,-18+j*7,3.5),(2,3,.8),"dark","Projectors")
            self.profile("Integrated command pod",[(-17,4,2,5),(-5,3.5,2,5),(7,1,1,4)],"dark","Bridge")
            self.detail(width,4,rows); self.labels(width,4)
            if variant==2:
                for side in (-1,1): self.sensor(side*20,8,5,3 if side<0 else 4)
        elif faction=="VI":
            width=12 if not large else 19
            self.profile("Brutalist siege keel",[(-40,width*.6,7,0),(-14,width,9,0),(30,width*1.15,8,0),(50,4,5,0)],"dark")
            for side in (-1,1):
                self.wing("Layered wedge armour",[(side*2,52),(side*(width*1.5),28),(side*(width*1.35),-22),(side*5,-38)],3,7,"hull","Armour")
                for j in range(8): self.box("Crimson siege recognition plate",(side*(width*.8),-25+j*8,8),(3,3.5,.7),"paint" if j%2 else "dark","Armour")
                self.engine(side*10,-39,-2,1.35,0 if side<0 else 1)
                if large: self.engine(side*20,-37,-2,1.05,2 if side<0 else 3)
                self.cylinder("Forward siege accelerator",(side*8,17,3),(side*8,50,3),1.3,"steel","SpinalWeapon",segments=16)
                if variant==3:
                    for i in range(3): self.missile_pod(side*22,-10+i*14,9,i+(0 if side<0 else 3))
            self.box("Armoured recessed command tower",(0,-22,10),(9,15,7),"hull","Bridge",bevel=.6)
            self.detail(width,9,rows); self.labels(width,9)
        else:
            width=11; self.box("Exposed structural keel",(0,0,0),(6,87,7),"dark","Hull",bevel=.5)
            for side in (-1,1):
                for z in (-3,3): self.cylinder("Load-bearing longitudinal spar",(side*width,-39,z),(side*width,39,z),.8,"steel","Frame",segments=12)
                for j in range(9):
                    y=-36+j*9
                    self.cylinder("Diagonal truss brace",(side*width,y,-3),(side*width,y+9,3),.4,"steel","Frame",segments=8)
                    self.box("Frame crossmember",(0,y,0),(width*2+3,1.2,1.2),"hull","Frame")
                self.engine(side*12,-39,0,1.2,0 if side<0 else 1)
                self.cylinder("Exposed fuel cylinder",(side*7,-28,-6),(side*7,-3,-6),3,"paint","Fuel",segments=20)
            self.box("Offset command cabin",(-6,30,6),(13,12,8),"hull","Bridge",bevel=.65)
            self.box("Repaired bridge cladding",(-6,30,10.4),(11.5,10,.6),"paint","Bridge")
            self.detail(7,4,max(9,rows-3)); self.labels(7,4)
            if variant==2:
                for side in (-1,1):
                    self.box("Drone carrier hangar shell",(side*21,-1,0),(18,55,13),"hull","DroneBay")
                    self.box("Recessed launch aperture",(side*21,26.7,0),(14,.4,8),"dark","DroneBay")
            if variant==4:
                for side in (-1,1):
                    for j in range(4): self.box("Converted freight armour",(side*18,-22+j*15,0),(11,12,12),"paint","ConvertedHull",bevel=.7)
        # Role-specific silhouette and functional modules, not paint-only variants.
        if mining:
            for i,(side,y) in enumerate([(-1,20),(1,20),(-1,-1),(1,-1)] if faction!="OSC" else [(-1,25),(1,25),(-1,5),(1,5),(-1,-15),(1,-15)]): self.mining_arm(side,y,i)
            self.box("Ore hopper recessed interior",(0,7,7),(15,32,2),"dark","OreBay")
            for side in (-1,1): self.box("Ore hopper raised wall",(side*8,7,10),(1.5,34,7),"paint","OreBay")
        elif cargo:
            for j in range(4):
                for side in (-1,1):
                    group=f"Cargo_{j}_{side+1}"; y=-22+j*17
                    self.box("Interchangeable cargo module",(side*17,y,0),(13,15,12),"paint" if j%2 else "hull",group,bevel=.5)
                    for k in range(6): self.box("Container reinforcement rib",(side*17,y-6+k*2.4,6.3),(13.3,.5,.6),"steel",group)
                    self.socket(f"CARGO_{j}_{side+1}",(side*17,y,0),"cargo")
        elif science:
            self.sensor(0,25,7,0); self.sensor(-12,-1,5,1); self.sensor(12,-10,5,2)
            for side in (-1,1): self.cylinder("Long-range expedition tank",(side*18,-20,-5),(side*18,11,-5),3,"hull","Expedition",segments=20)
        elif logistics:
            for i,side in enumerate((-1,1)): self.mining_arm(side,7,i)
            for j in range(3): self.box("Medical and repair service module",(0,-15+j*14,8),(13,10,5),"paint","RepairModules")
            self.sensor(0,28,7)
        else:
            count=1 if role=="Frigate" else 3 if role=="Destroyer" else 4 if role=="Cruiser" else 6 if role=="Battlecruiser" else 10
            for i in range(count):
                x=0 if i==0 else (-1 if i%2 else 1)*(9 if not large else 16); y=20 if i==0 else -24+(i//2)*14
                self.turret(x,y,7 if faction!="VI" else 11,i,1 if not large else 1.3)
            self.sensor(0,-28,11)
        if role=="Battleship":
            for side in (-1,1):
                self.box("Siege lateral bastion",(side*26,-4,0),(14,58,12),"hull","Bastions",bevel=1)
                for j in range(8): self.box("Bastion reinforced cheek",(side*32,-25+j*7,2),(2,5,9),"paint" if j%3==0 else "hull","Bastions")
        # Attach universal equipment interfaces even to noncombat ships.
        if not self.turrets:
            self.turret(0,-15,11,0,.7)
        if len(self.turrets)==1: self.socket("HARDPOINT_01",(0,27,-5),"weapon")
        return self

def apply_modifiers(obj):
    bpy.context.view_layer.objects.active=obj; obj.select_set(True)
    for modifier in list(obj.modifiers):
        try: bpy.ops.object.modifier_apply(modifier=modifier.name)
        except RuntimeError: obj.modifiers.remove(modifier)
    obj.select_set(False)
    mesh=obj.data; mesh.validate(clean_customdata=False)
    bm=bmesh.new(); bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bmesh.ops.triangulate(bm,faces=list(bm.faces))
    bm.to_mesh(mesh); bm.free(); mesh.update()

def triangles(objects):
    count=0
    for obj in objects:
        if obj.type=="MESH": obj.data.calc_loop_triangles(); count+=len(obj.data.loop_triangles)
    return count

def prepare(builder):
    # Apply manufacturing bevels, then merge static pieces by logical component.
    bpy.ops.object.select_all(action="DESELECT")
    for obj in list(builder.lod.children_recursive):
        if obj.type=="MESH": apply_modifiers(obj)
    for group in builder.groups.values():
        objects=[o for o in group.children if o.type=="MESH"]
        if len(objects)>1:
            for obj in objects: obj.select_set(True)
            bpy.context.view_layer.objects.active=objects[0]; bpy.ops.object.join()
            objects[0].name=group.name+"_Geometry"; objects[0].select_set(False)
    # Keep dynamic yaw/pitch hierarchies independent; merge each pivot's own pieces.
    for pivot in [o for o in builder.lod.children_recursive if o.type=="EMPTY" and ("Turret" in o.name or "MiningArmPivot" in o.name)]:
        objects=[o for o in pivot.children if o.type=="MESH"]
        if len(objects)>1:
            for obj in objects: obj.select_set(True)
            bpy.context.view_layer.objects.active=objects[0]; bpy.ops.object.join(); objects[0].name=pivot.name+"_Geometry"; objects[0].select_set(False)
    all_meshes=[o for o in builder.lod.children_recursive if o.type=="MESH"]
    coordinates=[o.matrix_world@Vector(corner) for o in all_meshes for corner in o.bound_box]
    minimum=Vector(tuple(min(p[i] for p in coordinates) for i in range(3))); maximum=Vector(tuple(max(p[i] for p in coordinates) for i in range(3)))
    scale=builder.spec["length_m"]/(maximum.y-minimum.y)
    builder.scale_root.scale=(scale,)*3; builder.scale_root.location=-(minimum+maximum)*.5*scale
    bpy.context.view_layer.update()
    # True lower-detail meshes retain transforms, UVs, materials and independent pivots.
    counts={"LOD0":triangles(all_meshes)}
    def duplicate_tree(source,parent,level,ratio):
        copy=source.copy(); copy.name=source.name.replace("LOD0",f"LOD{level}")
        if source.type=="MESH":
            copy.data=source.data.copy(); bpy.context.collection.objects.link(copy); copy.parent=parent
            dec=copy.modifiers.new("Production LOD reduction","DECIMATE"); dec.ratio=ratio; dec.use_collapse_triangulate=True; apply_modifiers(copy)
        else: bpy.context.collection.objects.link(copy); copy.parent=parent
        for child in source.children: duplicate_tree(child,copy,level,ratio)
        return copy
    for level,ratio in [(1,.48),(2,.16)]:
        lod=duplicate_tree(builder.lod,builder.scale_root,level,ratio); lod.hide_render=True
        counts[f"LOD{level}"]=triangles(lod.children_recursive)
    # Simple convex proxies, separate from render meshes and separately inspectable.
    collision=builder.empty("COLLISIONS",builder.scale_root)
    inverse=builder.scale_root.matrix_world.inverted()
    groups=list(builder.groups.values())+[x for x in builder.lod.children if x.name.startswith("MiningArmPivot")]
    for group in groups:
        if not any(tag in group.name for tag in ("Hull","Armour","Engine_","Bridge","Cargo_","OreBay","Bastion","Fuel","MiningArmPivot","Expedition","DroneBay")):continue
        points=[inverse@obj.matrix_world@Vector(c) for obj in group.children_recursive if obj.type=="MESH" for c in obj.bound_box]
        if not points:continue
        lower=Vector(tuple(min(p[i] for p in points) for i in range(3))); upper=Vector(tuple(max(p[i] for p in points) for i in range(3)))
        proxy=builder.box("COLLISION_"+group.name,(lower+upper)*.5,upper-lower,"dark",parent=collision,bevel=0)
        proxy.hide_render=True;proxy["collision_proxy"]=True
    # Root-level sockets use normalised construction units beneath the metre-scale root.
    builder.root["asset_id"]=builder.spec["id"]; builder.root["asset_version"]=1; builder.root["forward_axis"]="-Z in glTF/Godot"; builder.root["units"]="metres"
    bounds=[(maximum[i]-minimum[i])*scale for i in range(3)]
    return counts,bounds,scale

def render_views(builder,folder,views=("perspective","rear","front","side","top"),resolution=900):
    scene=bpy.context.scene; scene.render.engine="BLENDER_EEVEE"
    scene.render.resolution_x=resolution; scene.render.resolution_y=int(resolution*.72); scene.render.resolution_percentage=100
    if scene.world is None: scene.world=bpy.data.worlds.new("Asset studio")
    scene.world.color=(.04,.04,.04)
    scene.world.use_nodes=True; scene.world.node_tree.nodes["Background"].inputs[0].default_value=(.055,.065,.08,1); scene.world.node_tree.nodes["Background"].inputs[1].default_value=.45
    scene.view_settings.view_transform="AgX"
    length=builder.spec["length_m"]
    camera_data=bpy.data.cameras.new("Asset review camera"); camera=bpy.data.objects.new("Asset review camera",camera_data); scene.collection.objects.link(camera); scene.camera=camera
    camera_data.type="ORTHO"; camera_data.ortho_scale=length*1.35; camera_data.lens=52; camera_data.clip_end=length*20
    lights=[]
    for name,position,power,size,color in [
        ("Neutral key",(1.0,.7,1.4),length*length*55,length*.9,(.85,.9,1)),
        ("Warm fill",(-.9,.1,.5),length*length*28,length*.8,(1,.83,.65)),
        ("Rim strip",(.2,-1,.7),length*length*65,length*.6,(.55,.72,1))]:
        data=bpy.data.lights.new(name,"AREA"); data.energy=power; data.shape="DISK"; data.size=size; data.color=color
        light=bpy.data.objects.new(name,data); scene.collection.objects.link(light); light.location=Vector(position)*length
        light.rotation_euler=(-light.location).to_track_quat("-Z","Y").to_euler(); lights.append(light)
    positions={"perspective":(1.1,1.3,.85),"rear":(-1,-1.4,.65),"front":(0,2,.10),"side":(2,0,.05),"top":(0,0,2)}
    folder.mkdir(parents=True,exist_ok=True)
    for view in views:
        camera_data.ortho_scale=length*(1.6 if view=="top" else 1.35)
        camera.location=Vector(positions[view])*length; camera.rotation_euler=(-camera.location).to_track_quat("-Z","Y").to_euler()
        scene.render.filepath=str(folder/(view+".png")); bpy.ops.render.render(write_still=True)
    return [camera]+lights

def produce(spec,render=True,views=None):
    started=time.perf_counter(); bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene; scene.unit_settings.system="METRIC"; scene.unit_settings.scale_length=1
    bpy.context.preferences.filepaths.save_version=0
    builder=Builder(spec).build(); bpy.context.view_layer.update(); counts,bounds,scale=prepare(builder)
    folder=ROOT/"assets/ships"/spec["faction"]/spec["name"]; folder.mkdir(parents=True,exist_ok=True)
    metadata=dict(schema_version=1,**spec,dimensions_m=dict(width=bounds[0],length=bounds[1],height=bounds[2]),triangle_counts=counts,
        material_slots=[m.name for m in builder.mats.values()],socket_interfaces=builder.sockets,construction_to_metres=scale,
        turret_pivots=builder.turrets,lod_ratios=[1,.48,.16],source="original procedural Fractured Dominion geometry",texture_source="ambientCG Metal037 (CC0) plus original procedural weathering",licence="Project-original geometry; ambientCG texture contribution CC0-1.0",approval="Awaiting creative review; not final approved art")
    blend=folder/(spec["id"]+".blend"); glb=folder/(spec["id"]+".glb")
    # Relative image paths and packed copies make every source editable/portable.
    bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=str(blend))
    bpy.ops.object.select_all(action="DESELECT"); builder.root.select_set(True)
    for obj in builder.root.children_recursive: obj.select_set(True)
    bpy.ops.export_scene.gltf(filepath=str(glb),export_format="GLB",use_selection=True,export_apply=True,export_extras=True,export_tangents=True,export_animations=False,export_cameras=False,export_lights=False,export_yup=True)
    for obj in builder.scale_root.children:
        if obj.name in ("LOD1","LOD2","COLLISIONS"): obj.hide_viewport=True
    metadata["files"]={"blend":str(blend.relative_to(ROOT)).replace("\\","/"),"glb":str(glb.relative_to(ROOT)).replace("\\","/")}
    if render:
        render_views(builder,ROOT/"assets/previews"/spec["id"],views or ("perspective","rear","front","side","top"),900 if spec["priority"] else 700)
        bpy.ops.wm.save_as_mainfile(filepath=str(blend))
    metadata["build_seconds"]=round(time.perf_counter()-started,3)
    (folder/"metadata.json").write_text(json.dumps(metadata,indent=2))
    print("ASSET_BUILT "+json.dumps(dict(id=spec["id"],triangles=counts,seconds=metadata["build_seconds"])),flush=True)
    return metadata

def main():
    parser=argparse.ArgumentParser(); parser.add_argument("--ships",default="priority"); parser.add_argument("--no-render",action="store_true"); parser.add_argument("--views",default="")
    args=parser.parse_args(sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else [])
    ships=fleet()
    if args.ships=="priority": ships=[x for x in ships if x["priority"]]
    elif args.ships=="expansion":ships=[x for x in ships if not x["priority"]]
    elif args.ships!="all": ships=[x for x in ships if x["id"] in args.ships.split(",")]
    results=[produce(spec,not args.no_render,args.views.split(",") if args.views else None) for spec in ships]
    path=ROOT/"builds/asset_pipeline"; path.mkdir(parents=True,exist_ok=True); (path/"last_build.json").write_text(json.dumps(results,indent=2))

if __name__=="__main__": main()
