"""Build one original editable station study from the supplied TCD concept.
Construction units are 80 metres. Export is metres; Godot uses the existing .15
ship presentation scale. This is an authored study awaiting creative approval.
"""
import bpy, bmesh, math, json, sys, shutil, hashlib
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parent))
from ship_generator import Builder

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'assets/stations/TCD/AsterAnchorage'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
b=Builder(dict(id='TCD_AsterAnchorage',faction='TCD',seed=1201))
# Dedicated station treatment: restrained gunmetal/olive and subtle normal grain.
for role,mat in b.mats.items():
 nodes=mat.node_tree.nodes;links=mat.node_tree.links;bsdf=nodes.get('Principled BSDF')
 if role!='emissive':
  original=bsdf.inputs['Base Color'].links[0].from_socket
  tint=nodes.new('ShaderNodeMixRGB');tint.blend_type='MULTIPLY';tint.inputs[0].default_value=1
  tint.inputs[2].default_value=(.5,.52,.49,1) if role=='paint' else (.62,.65,.68,1) if role=='steel' else (.65,.67,.7,1)
  links.new(original,tint.inputs[1]);links.new(tint.outputs[0],bsdf.inputs['Base Color'])
 for node in nodes:
  if node.type=='NORMAL_MAP':node.inputs['Strength'].default_value=.12

def simple(name,colour,metal=.6,rough=.45,emission=0):
 m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes.get('Principled BSDF')
 n.inputs['Base Color'].default_value=(*colour,1);n.inputs['Metallic'].default_value=metal;n.inputs['Roughness'].default_value=rough
 if emission:n.inputs['Emission Color'].default_value=(*colour,1);n.inputs['Emission Strength'].default_value=emission
 return m
b.mats['amber']=simple('ASTER_WarmOccupiedWindows',(.95,.39,.085),.1,.4,3)
b.mats['white']=simple('ASTER_DockingGuide',(.48,.72,.9),.1,.3,4)
b.mats['yellow']=simple('ASTER_IndustrialSafetyPaint',(.5,.32,.065),.45,.62)
b.mats['red']=simple('ASTER_NavigationRed',(.8,.025,.01),0,.4,4)

def polar(r,a,z):return (r*math.cos(a),r*math.sin(a),z)
def beam(name,a,c,width=.65,mat='steel',group='StructuralTrusses'):
 return b.cylinder(name,a,c,width,mat,group,segments=6)
def radial_box(name,r,a,z,size,mat='hull',group='Ring',bevel=.15):
 # Builder vertices are already in construction coordinates; rotate around origin.
 ob=b.box(name,(r,0,z),size,mat,group,bevel=bevel)
 for v in ob.data.vertices:
  x,y=v.co.x,v.co.y;v.co.x=x*math.cos(a)-y*math.sin(a);v.co.y=x*math.sin(a)+y*math.cos(a)
 return ob
def sector(name,a0,a1,profile,mat='hull',group='Ring',steps=3,bevel=.16,open_wall=False):
 verts=[polar(r,a0+(a1-a0)*i/steps,z) for i in range(steps+1) for r,z in profile];n=len(profile)
 faces=[tuple(reversed(range(n))),tuple(range(steps*n,(steps+1)*n))]
 for j in range(steps):
  for k in range(n):
   if open_wall and k==4:continue
   faces.append((j*n+k,j*n+(k+1)%n,(j+1)*n+(k+1)%n,(j+1)*n+k))
 return b.mesh(name,verts,faces,mat,group,bevel=bevel)

# Large and medium shapes: a continuous inhabited ring with protected service decks.
profile=[(111,-9),(111,4),(117,14),(138,14),(146,5),(146,-9),(137,-14),(118,-14)]
for i in range(24):
 a=i*math.tau/24;lo=a+.012;hi=a+math.tau/24-.012;mid=(lo+hi)/2
 sector(f'Ring pressure district {i:02}',lo,hi,profile,'paint','Districts',open_wall=i%2==0)
 if i%2==0:
  wall=[(145.7,-9),(146.4,-9),(146.4,5),(145.7,5)]
  sector('Hangar flanking wall',lo,mid-.047,wall,'paint','Hangars')
  sector('Hangar flanking wall',mid+.047,hi,wall,'paint','Hangars')
  sector('Hangar lintel armour',mid-.047,mid+.047,[(145.7,1),(146.4,1),(146.4,5),(145.7,5)],'paint','Hangars')
 sector(f'Outer recessed service belt {i:02}',lo,hi,[(146,-6),(147,-6),(147,1),(146,1)],'dark','Services')
 sector(f'Inner service balcony {i:02}',lo,hi,[(108,-9),(112,-9),(112,-5),(108,-5)],'steel','Services')
 # Three broad armour courses with discrete edge plates, not a random box field.
 for j in range(3):
  r=118+j*8
  for panel in range(5):
   p0=lo+.014+(hi-lo-.028)*panel/5;p1=lo+.014+(hi-lo-.028)*(panel+1)/5-.004
   sector(f'Roof armour {i:02}-{j}-{panel}',p0,p1,[(r,14.2),(r+7.2,14.2),(r+7.2,15),(r,15)],'hull' if (j+panel)%4==0 else 'paint','Armour',steps=1,bevel=.12)
   for edge_r in [r+.7,r+6.5]:
    radial_box('Armour locking lug',edge_r,(p0+p1)/2,15.15,(.4,.6,.25),'steel','Armour',0)
 for side in [-1,1]:
  r=147 if side==1 else 110
  for win in range(9):
   ang=lo+(hi-lo)*(win+.5)/9
   radial_box('Occupied district windows',r,ang,-2,(.25,.55,.32),'amber','Lighting',0)
  for z in [-6,3]:
   beam('Service belt longitudinal pipe',polar(r,lo,z),polar(r,hi,z),.22,'steel','Services')
 for ang in [lo+.025,hi-.025]:
  radial_box('Ring expansion joint',128,ang,15,(32,.65,.8),'steel','Armour')
 # Functional radiator panels under alternate districts.
 if i%2==0:
  radial_box('Thermal radiator frame',128,mid,-22,(13,15,1.1),'dark','Radiators')
  for fin in range(7):radial_box('Radiator cooling vane',123+fin*1.6,mid,-22.8,(.6,14,.7),'steel','Radiators',0)
 if i%6==0:
  radial_box('District hazard recognition',132,mid,15.4,(11,5,.25),'yellow','Markings',0)
  for line in range(3):radial_box('Hazard inset',128+line*3,mid,15.6,(1.1,5,.12),'dark','Markings',0)

# Armoured command/industrial keep: discrete vertical decks and projecting roof
# courses. No smooth tapered cooling-tower shell.
for k,(z0,z1,r0,r1,mat) in enumerate([(-49,-35,16,16,'dark'),(-35,-27,26,26,'dark'),(-27,-17,34,34,'hull'),(-17,9,37,37,'dark'),(9,14,46,43,'paint'),(14,19,43,31,'paint'),(19,26,28,28,'dark'),(26,29,34,34,'hull'),(29,34,34,25,'paint'),(34,39,23,23,'dark'),(39,42,25,22,'hull')]):
 ob=b.cylinder('Armoured command deck '+str(k),(0,0,z0),(0,0,z1),r0,mat,'CentralHub',segments=12,end_radius=r1)
 for face in ob.data.polygons:face.use_smooth=False
for level in [-23,-7,18,33]:
 for i in range(48):radial_box('Hub occupancy windows',35 if level<0 else 30 if level==18 else 25,i*math.tau/48,level,(.3,.7,.45),'amber','Lighting',0)
for i in range(12):
 a=i*math.tau/12
 beam('Hub structural buttress',polar(42,a,-29),polar(42,a,9),1.35,'steel','CentralHub')
 radial_box('Hub maintenance hatch',42,a,-12,(1.2,5,8),'dark','CentralHub')
for i in range(6):
 a=i*math.tau/6
 # Enclosed personnel/logistics routes surrounded by load-bearing trusses.
 radial_box('Radial transit spine',77,a,0,(75,8,7),'hull','TransitSpokes')
 for side in [-1,1]:
  for z in [-5,5]:
   t=Vector((-math.sin(a)*side*6,math.cos(a)*side*6,0))
   beam('Radial truss chord',Vector(polar(37,a,z))+t,Vector(polar(111,a,z))+t,.7,'steel')
  for j in range(6):
   r=40+j*11
   # Tangential offset keeps diagonal lattice distinct from its central transit tube.
   tangent=Vector((-math.sin(a)*side*6,math.cos(a)*side*6,0))
   p=Vector(polar(r,a,-5))+tangent;q=Vector(polar(r+11,a,5))+tangent
   beam('Radial lattice diagonal',p,q,.42)
 for j in range(10):radial_box('Transit observation slit',48+j*6,a,3.6,(1.8,.5,.2),'amber','Lighting',0)
 # Capital manufacturing berths hang beneath the ring, opening radially outward.
 if i%2==0:
  radial_box('Capital construction dock foundation',146,a,-32,(65,35,5),'hull','CapitalShipyards')
  radial_box('Capital dock recessed work pit',149,a,-29.4,(48,25,.8),'dark','CapitalShipyards')
  for side in [-1,1]:
   # Deep armoured shipyard sidewalls, not a bare flat access ramp.
   for j in range(5):
    r=119+j*12
    radial_box('Shipyard armoured service pontoon',r,a+side*18/r,-28,(11.5,5,9),'paint','CapitalShipyards',bevel=.6)
    radial_box('Pontoon recessed machinery',r,a+side*21/r,-28,(9,.7,4),'dark','CapitalShipyards')
    radial_box('Pontoon running worklights',r,a+side*21.5/r,-26,(6,.2,.4),'amber','Lighting',0)
   # Cantilevered repair crane, tower and articulated working boom.
   p=Vector(polar(161,a,-24))+Vector((-math.sin(a)*side*17,math.cos(a)*side*17,0))
   b.box('Fabrication crane tower',tuple(p+Vector((0,0,10))),(2.4,2.4,20),'yellow','ShipyardCranes',bevel=.25)
   q=p+Vector((0,0,22))+Vector((math.cos(a)*10,math.sin(a)*10,0))
   beam('Fabrication crane boom',p+Vector((0,0,21)),q,.55,'yellow','ShipyardCranes')
   beam('Fabrication crane suspended rigging',q,q-Vector((0,0,15)),.09,'steel','ShipyardCranes')
  for side in [-1,1]:
   t=Vector((-math.sin(a)*side*16,math.cos(a)*side*16,0))
   for j in range(5):
    p=Vector(polar(116+j*13,a,-30))+t;q=p+Vector((0,0,23))
    b.box('Capital shipyard load-bearing pylon',tuple((p+q)*.5),(2.2,2.2,23),'paint','CapitalShipyards',bevel=.22)
    b.box('Bay work light',tuple(q),(1,1,.4),'white','Lighting',bevel=0)
   beam('Capital bay longitudinal girder',Vector(polar(115,a,-8))+t,Vector(polar(179,a,-8))+t,1.1,'paint','CapitalShipyards')
  for j in range(5):
   radial_box('Capital assembly cradle',125+j*10,a,-28,(2.5,21,3),'steel','CapitalShipyards')
   radial_box('Cradle safety marking',125+j*10,a,-26.4,(.6,20,.15),'yellow','Markings',0)
  for j in range(4):
   r=120+j*16
   p=Vector(polar(r,a,-8));t=Vector((-math.sin(a)*17,math.cos(a)*17,0))
   beam('Overhead fabrication gantry',p-t,p+t,1.2,'steel','CapitalShipyards')
  # A partially built hull makes the purpose and scale of one dock explicit.
  if i==0:
   for j in range(9):
    x=135+j*3;half=2.5+2*math.sin(j*math.pi/8)
    corners=[(x,-half,-25),(x,half,-25),(x,half,-20),(x,-half,-20)]
    for k in range(4):beam('Capital hull assembly transverse rib',corners[k],corners[(k+1)%4],.25,'steel','HullUnderConstruction')
   for y in [-3,3]:beam('Capital hull assembly keel',(135,y,-25),(159,y,-25),.4,'hull','HullUnderConstruction')
   for j in range(4):b.box('Installed ship armour section',(139+j*5,0,-24),(4.5,7,1.2),'hull','HullUnderConstruction',bevel=.3)
   b.box('Ship engineering compartment',(138,0,-21),(7,6,5),'paint','HullUnderConstruction',bevel=.65)
  for s in range(4):
   pos=Vector(polar(124+s*12,a,-29))
   b.socket(f'DOCK_CAPITAL_{i:02}_{s:02}',tuple(pos),'capital_berth')
  b.socket(f'DOCK_APPROACH_{i:02}',polar(190,a,-20),'approach')

# Smaller-ship logistics districts have multiple hangar mouths around the rim.
for i in range(12):
 a=(i*2+.5)*math.tau/24
 radial_box('Hangar interior rear bulkhead',122,a,-3,(1,13,9),'dark','Hangars')
 radial_box('Hangar interior roof',134,a,1,(26,13,1),'dark','Hangars')
 radial_box('Hangar interior floor',134,a,-7,(26,13,1),'steel','Hangars')
 for side in [-1,1]:
  radial_box('Hangar recessed side wall',134,a+side*.048,-3,(26,1,8),'hull','Hangars')
  for j in range(5):
   r=124+j*4.5
   radial_box('Hangar illuminated interior ribs',r,a+side*.043,-1,(.7,.3,5),'white','Lighting',0)
   radial_box('Hangar dock guidance lights',r,a+side*.035,-6,(.6,.4,.25),'amber','Lighting',0)
 for z in [-7,1]:radial_box('Hangar door surround',148,a,z,(1.5,12,1.1),'hull','Hangars')
 for offset in [-5.5,5.5]:
  ang=a+offset/148;radial_box('Hangar jamb',148,ang,-3,(1.5,.9,8),'hull','Hangars')
 radial_box('Hangar approach apron',153,a,-7,(12,12,.8),'steel','Hangars')
 radial_box('Hangar lintel lights',149,a,1,(.4,8,.35),'white','Lighting',0)
 b.socket(f'DOCK_FRIGATE_{i:02}',polar(153,a,-4),'frigate_berth')

# Purposeful shipbuilding cranes, with lifting gear and suspended equipment.
for i in range(3):
 a=(i+.2)*math.tau/3;origin=Vector(polar(125,a,16))
 b.cylinder('Crane turntable',origin,origin+Vector((0,0,3)),3,'dark','ShipyardCranes',segments=16)
 top=origin+Vector((0,0,26));end=top+Vector((math.cos(a)*34,math.sin(a)*34,10))
 beam('Crane mast',origin,top,1.2,'yellow','ShipyardCranes');beam('Crane lifting boom',top,end,.9,'yellow','ShipyardCranes')
 beam('Crane tension chord',top+Vector((0,0,5)),end+Vector((0,0,2)),.35,'steel','ShipyardCranes')
 for j in range(6):
  p=top.lerp(end,j/6);q=top.lerp(end,(j+1)/6)
  beam('Crane triangulation',p,q+Vector((0,0,2)),.27,'yellow','ShipyardCranes')
 beam('Crane hoist cable',end,end-Vector((0,0,14)),.10,'steel','ShipyardCranes')
 b.box('Suspended manufacturing module',tuple(end-Vector((0,0,16))),(7,5,4),'hull','ShipyardCranes')

# Distributed external services, fuel/manufacturing tanks and defensive installations.
for i in range(8):
 a=i*math.tau/8
 x,y,z=polar(132,a,16);b.turret(x,y,z,index=i,size=1.15)
for i in range(6):
 a=i*math.tau/6
 for j in range(3):
  p=Vector(polar(44+j*6,a,-21));b.cylinder('Process reactor vessel',p,p-Vector((0,0,18)),2.1,'steel','Manufacturing',segments=12)
  for z in [-3,-14]:b.cylinder('Process vessel collar',p+Vector((0,0,z)),p+Vector((0,0,z-.7)),2.4,'dark','Manufacturing',segments=12)
for i in range(9):
 a=i*math.tau/9;p=Vector(polar(11+(i%3)*4,a,43));height=9+(i%3)*7
 beam('Communications mast',p,p+Vector((0,0,height)),.22,'steel','Communications')
 for j in [-1,1]:beam('Antenna crossbar',p+Vector((j*2,0,height-3)),p+Vector((0,0,height-3)),.1,'steel','Communications')
 b.box('Mast navigation beacon',tuple(p+Vector((0,0,height))),( .5,.5,.5),'red','Lighting',bevel=0)
# Actual dished paraboloid, with a visible rim and feed support.
verts=[(0,0,0)];faces=[];rings=6;sides=32
for j in range(1,rings+1):
 r=10*j/rings
 for k in range(sides):verts.append((r*math.cos(k*math.tau/sides),r*math.sin(k*math.tau/sides),r*r/35))
for k in range(sides):faces.append((0,1+k,1+(k+1)%sides))
for j in range(rings-1):
 for k in range(sides):faces.append((1+j*sides+k,1+j*sides+(k+1)%sides,1+(j+1)*sides+(k+1)%sides,1+(j+1)*sides+k))
dish=b.mesh('Parabolic communications dish',verts,faces,'steel','Communications');dish.location=(10,0,55);dish.rotation_euler=(.65,.3,0)
beam('Dish feed',(10,0,55),(10,0,66),.22,'steel','Communications')

# Deep central engineering spine, pressure vaults and distribution trunks.
for j,(z,r) in enumerate([(-43,20),(-53,16),(-63,13),(-73,10),(-83,6),(-94,3)]):
 ob=b.cylinder('Lower engineering vault',(0,0,z-7),(0,0,z+4),r,'hull','EngineeringSpine',segments=12,end_radius=r*.8)
 for face in ob.data.polygons:face.use_smooth=False
 for i in range(6):
  a=i*math.tau/6
  radial_box('Engineering vault distribution cabinet',r,a,z,(3,4,7),'paint','EngineeringSpine')
  radial_box('Engineering vault lit service hatch',r+1.6,a,z+1,(.2,1.6,.5),'amber','Lighting',0)
  beam('Engineering spine protected conduit',polar(r+2,a,z+4),polar(r*.75+2,a,z-9),.35,'steel','EngineeringSpine')
for i in range(6):
 a=i*math.tau/6;beam('Lower communications whisker',polar(5,a,-77),polar(6,a,-110),.15,'steel','Communications')

# Authored service/armour courses break the large pressure shell into engineered
# sections, with recessed galleries and machinery below the protective roof.
for i in range(24):
 a=i*math.tau/24;lo=a+.025;hi=a+math.tau/24-.025;mid=(lo+hi)/2
 for j,(r0,z0,r1,z1) in enumerate([(39,-16,39,7),(46,9,33,18),(34,29,26,34)]):
  sector('Hub armoured petal',lo,hi,[(r0,z0),(r0+.8,z0),(r1+.8,z1),(r1,z1)],'paint' if i%3 else 'hull','HubArmour',steps=2,bevel=.1)
 radial_box('Hub recessed machinery cabinet',43,mid,-16,(3,5,9),'dark','Manufacturing')
 radial_box('Hub access bridge',47,mid,-19,(8,4,.8),'steel','Manufacturing')
 for level in [-9,2,22,36]:
  r=39 if level<10 else 29 if level==22 else 24
  radial_box('Recessed command gallery',r,mid,level,(1.2,7,2.8),'dark','CentralHub')
  for j in range(6):radial_box('Command gallery windows',r+.7,mid+(j-2.5)*.021,level,(.12,.45,.45),'amber','Lighting',0)
 # District end ribs follow the outer chamfer instead of protruding as random blocks.
 sector('District end reinforcement',lo,lo+.012,[(110,-12),(110,5),(117,16),(138,16),(148,5),(148,-12)],'steel','RingFrames',steps=1)
 for j in range(5):
  ang=lo+(hi-lo)*(j+.5)/5
  radial_box('External power trunk cabinet',147.8,ang,-11,(1.4,2.8,2),'hull','Services')
  radial_box('Service cabinet lit indicator',148.6,ang,-10.5,(.12,.5,.2),'amber','Lighting',0)
 for row in range(3):
  for j in range(12):
   ang=lo+(hi-lo)*(j+.5)/12
   radial_box('Habitat gallery window cluster',147.3,ang,-4.5+row*.75,(.16,.22,.18),'amber','Lighting',0)
 for j in range(3):
  radial_box('Armour service hatch',120+j*7,mid,15.25,(4,5,.4),'dark','Armour')
  radial_box('Hatch fastener strip',120+j*7,mid+.025,15.5,(3,.2,.2),'steel','Armour',0)
 # Recessed ventilation racks, pipe runs and thick roof equipment foundations.
 radial_box('District roof equipment foundation',130,mid,16,(9,6,1.4),'hull','Services')
 for j in range(6):radial_box('District ventilation louvre',126+j*1.5,mid,16.85,(.6,5,.45),'dark','Services',0)
 for side in [-1,1]:
  p=Vector(polar(119,mid+side*.07,17));q=Vector(polar(139,mid+side*.07,17))
  beam('District roof protected pipework',p,q,.25,'steel','Services')
for i in range(6):
 a=(i+.25)*math.tau/6
 radial_box('Factory deck lower module',83,a,-15,(31,13,12),'hull','Manufacturing')
 radial_box('Factory recessed side',83,a,-14,(26,14,6),'dark','Manufacturing')
 for j in range(5):radial_box('Factory crossframe',71+j*6,a,-15,(1.2,15,14),'steel','Manufacturing')
 for side in [-1,1]:
  for j in range(7):radial_box('Factory production lights',74+j*3,a+side*.09,-11,(1,.15,.5),'amber','Lighting',0)

# Proxy shapes are named authoring data only; gameplay collision is not enabled.
proxy=b.empty('COLLISIONS',b.scale_root)
for i in range(24):
 ob=radial_box('Collision_Ring_'+str(i),128,i*math.tau/24,0,(36,34,30),'dark','CollisionAuthoring',0)
 ob.parent=proxy;ob.hide_render=True;ob.display_type='WIRE'
for name,dim in [('REFERENCE_FRIGATE_80m',(80,22,15)),('REFERENCE_BATTLESHIP_1000m',(1000,240,180))]:
 ob=b.empty(name,b.scale_root);ob['dimensions_metres']=json.dumps(dim)

# Evaluate all edge treatments in one dependency-graph pass. Avoid thousands of
# context-sensitive apply operators and their quadratic scene updates.
print('ASTER_BUILD: geometry authored; evaluating edge treatments',flush=True)
graph=bpy.context.evaluated_depsgraph_get()
baked=[(ob,bpy.data.meshes.new_from_object(ob.evaluated_get(graph),preserve_all_data_layers=True,depsgraph=graph)) for ob in bpy.context.scene.objects if ob.type=='MESH' and ob.modifiers]
for ob,mesh in baked:ob.modifiers.clear();ob.data=mesh
for ob in bpy.context.scene.objects:
 if ob.type=='MESH':
  bm=bmesh.new();bm.from_mesh(ob.data);bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.to_mesh(ob.data);bm.free()
for ob in bpy.context.scene.objects:
 if ob.type=='MESH':ob.data.calc_loop_triangles()
triangles=sum(len(ob.data.loop_triangles) for ob in b.lod.children_recursive if ob.type=='MESH')
b.scale_root.scale=(80,80,80)
for image in bpy.data.images:
 if image.source=='FILE':image.pack()
b.root['status']='Concept-guided 3D study; creative approval pending'
b.root['nominal_outer_diameter_metres']=28640
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'TCD_AsterAnchorage.blend'))

# Publish batched static meshes by material; turrets keep independent pivots.
# The editable .blend above is intentionally saved BEFORE destructive batching.
for ob in list(proxy.children):bpy.data.objects.remove(ob,do_unlink=True)
bpy.data.objects.remove(proxy,do_unlink=True)
static=[ob for ob in b.lod.children_recursive if ob.type=='MESH' and not any(p.name.startswith('Turret') for p in [ob.parent,ob.parent.parent if ob.parent else None] if p)]
bpy.ops.object.select_all(action='DESELECT')
for ob in static:ob.select_set(True)
bpy.context.view_layer.objects.active=static[0];bpy.ops.object.join();joined=bpy.context.object;joined.name='Batched_Station_Structure';joined.parent=b.lod
counts=[sum(len(o.data.loop_triangles) for o in b.lod.children_recursive if o.type=='MESH')]
for index,ratio in [(1,.42),(2,.12)]:
 lod=b.empty('LOD'+str(index),b.scale_root)
 for ob in [o for o in b.lod.children_recursive if o.type=='MESH']:
  dup=ob.copy();dup.data=ob.data.copy();bpy.context.collection.objects.link(dup);world=ob.matrix_world.copy();dup.parent=lod;dup.matrix_world=world
  # Static structure and turrets remain visible; distant tiers bake turret pose.
  mod=dup.modifiers.new('Distance simplification','DECIMATE');mod.ratio=ratio;bpy.context.view_layer.objects.active=dup;bpy.ops.object.modifier_apply(modifier=mod.name);dup.data.calc_loop_triangles()
  mod=dup.modifiers.new('Export tangent triangles','TRIANGULATE');bpy.ops.object.modifier_apply(modifier=mod.name);dup.data.calc_loop_triangles()
 counts.append(sum(len(o.data.loop_triangles) for o in lod.children_recursive if o.type=='MESH'))
bpy.ops.object.select_all(action='DESELECT')
for ob in [b.root]+list(b.root.children_recursive):ob.select_set(True)
export=OUT/'TCD_AsterAnchorage.glb'
bpy.ops.export_scene.gltf(filepath=str(export),export_format='GLB',use_selection=True,export_yup=True,export_apply=True,export_texcoords=True,export_normals=True,export_tangents=True)
metadata=dict(id='TCD_AsterAnchorage',status='Concept-guided study; not approved final art',construction_to_metres=80,game_visual_scale=.15,nominal_outer_diameter_metres=28640,frigate_reference_metres=80,battleship_reference_metres=1000,capital_berths=12,frigate_hangar_districts=12,capacity_note='Districts imply internal berthing/manufacturing volume. Hundreds of operational berths and production jobs are not implemented.',lod_triangles=counts,sockets=b.sockets,editable_source='TCD_AsterAnchorage.blend',sha256=hashlib.sha256(export.read_bytes()).hexdigest(),reference='assets/artwork/pack_01/stations/TCD_aster_anchorage_concept.png',collision_proxies='24 ring-sector boxes in editable source; no gameplay collision enabled',materials='Existing TCD PBR library (original project work plus recorded ambientCG Metal037 CC0 source); new authored local lighting/safety materials')
(OUT/'metadata.json').write_text(json.dumps(metadata,indent=2))
dest=ROOT/'src/Client/assets/stations/TCD/AsterAnchorage';dest.mkdir(parents=True,exist_ok=True);shutil.copy2(export,dest/export.name);shutil.copy2(OUT/'metadata.json',dest/'metadata.json')
print('ASTER_ASSET_PASS',json.dumps(metadata))

# Multiple neutral-lit geometry reviews; no planet/backdrop baked into the asset.
bpy.context.scene.render.engine='CYCLES';bpy.context.scene.cycles.samples=16
bpy.context.scene.render.resolution_x=1200;bpy.context.scene.render.resolution_y=900;bpy.context.scene.render.resolution_percentage=100
for ob in b.scale_root.children:
 if ob.name.startswith('LOD') and ob!=b.lod:ob.hide_render=True
world=bpy.data.worlds.new('Neutral Review');world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.16,.19,.23,1);world.node_tree.nodes['Background'].inputs[1].default_value=.5;bpy.context.scene.world=world
for name,pos,power,size in [('Key',(-12000,-13000,18000),3e9,14000),('Rim',(12000,5000,12000),2e9,10000)]:
 data=bpy.data.lights.new(name,'AREA');data.energy=power;data.shape='DISK';data.size=size;ob=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(ob);ob.location=pos;ob.rotation_euler=(-ob.location).to_track_quat('-Z','Y').to_euler()
data=bpy.data.cameras.new('Review Camera');cam=bpy.data.objects.new('Review Camera',data);bpy.context.collection.objects.link(cam);bpy.context.scene.camera=cam;data.type='ORTHO';data.ortho_scale=35000;data.clip_end=150000
for name,pos in [('perspective',(24000,-32000,23000)),('front',(0,-38000,0)),('side',(38000,0,0)),('top',(0,0,38000))]:
 cam.location=pos;cam.rotation_euler=(-cam.location+Vector((0,0,300))).to_track_quat('-Z','Y').to_euler();bpy.context.scene.render.filepath=str(OUT/(name+'.png'));bpy.ops.render.render(write_still=True)
