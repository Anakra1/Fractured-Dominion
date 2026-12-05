"""Owner-directed expansion: 3x dimensions, internal capital-clearance bays and central districts."""
import bpy,sys,math,json
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2];sys.path.insert(0,str(ROOT/'tools/blender/extensions'))
from fractured_dominion_asset_builder import geometry as g
OUT=ROOT/'assets/stations/TCD/AsterAnchorage_R03';path=OUT/'TCD_AsterAnchorage_R03.blend'
bpy.ops.wm.open_mainfile(filepath=str(path));root=bpy.data.objects['TCD_AsterAnchorage_R03'];lod=bpy.data.objects['LOD0'];scale=bpy.data.objects['AssetScale']
if root.get('owner_expansion_applied'):raise RuntimeError('Expansion already applied; rebuild the unexpanded draft before running this recipe again')
M={m.get('fd_material_role'):m for m in bpy.data.materials if m.get('fd_material_role')};group=g.empty('R03_Owner_Directed_Expansion',lod)
def p(r,a,z):return Vector((r*math.cos(a),r*math.sin(a),z))
def box(n,r,a,z,size,role='gunmetal',bevel=.09):
    ob=g.box(n,(0,0,0),size,material=M[role],parent=group,bevel=bevel);ob.location=p(r,a,z);ob.rotation_euler.z=a;return ob
def tube(n,a,b,r=.2,role='steel'):return g.tube(n,a,b,r,sides=8,material=M[role],parent=group)
def sector(n,a0,a1,profile,role='gunmetal',steps=3,open_outer=False):
    verts=[p(r,a0+(a1-a0)*i/steps,z) for i in range(steps+1) for r,z in profile];count=len(profile)
    faces=[tuple(reversed(range(count))),tuple(range(steps*count,(steps+1)*count))]
    for i in range(steps):
        for k in range(count):
            if open_outer and k==4:continue
            faces.append((i*count+k,i*count+(k+1)%count,(i+1)*count+(k+1)%count,(i+1)*count+k))
    return g.mesh(n,verts,faces,M[role],group,bevel=.08)
def label(value,r,a,z,size=1.4,vertical=False):
    data=bpy.data.curves.new(value,'FONT');data.body=value;data.size=size;data.align_x='CENTER';data.extrude=.006
    ob=bpy.data.objects.new('SIGN_'+value,data);bpy.context.scene.collection.objects.link(ob);ob.parent=group;ob.location=p(r,a,z);ob.rotation_euler=(math.pi/2,0,a+math.pi/2) if vertical else (0,0,a-math.pi/2);data.materials.append(M['stencil'])
def centre(ob):return sum((Vector(c) for c in ob.bound_box),Vector())/8
for ob in list(lod.children_recursive):
    if ob.type not in {'MESH','EMPTY','FONT'}:continue
    remove=ob.name.startswith(('Hangar ','Apron inset guidance','LIGHT_BAY_','Recessed outer utility gallery','Communications mast','Antenna crossbar','Mast navigation beacon','Dish feed'))
    if ob.name.startswith('Ring pressure district'):
        index=int(ob.name.split()[-1]);remove|=index%2==0
    if ob.type=='MESH' and ob.name.startswith(('Occupied district windows','Habitat gallery window cluster')):
        c=centre(ob);a=math.atan2(c.y,c.x)%math.tau
        remove|=math.hypot(c.x,c.y)>140 and min(abs((a-(j*2+.5)*math.tau/24+math.pi)%math.tau-math.pi) for j in range(12))<.09
    if remove:bpy.data.objects.remove(ob,do_unlink=True)
profile=[(111,-9),(111,4),(117,14),(138,14),(146,5),(146,-9),(137,-14),(118,-14)]
ports=[]
for i in range(24):
    lo=i*math.tau/24+.012;hi=(i+1)*math.tau/24-.012;a=(lo+hi)/2
    if i%2==0:sector('Expanded pressure district',lo,hi,profile,open_outer=True)
    portions=[(lo,a-.087),(a+.087,hi)] if i%2==0 else [(lo,hi)]
    for x,y in portions:
        sector('Open-bay gallery flank',x,y,[(146,-9),(147.1,-9),(147.1,5),(146,5)],'graphite')
    if i%2:continue
    # About 5.8 km wide and 3 km high after the owner-requested 3x expansion.
    box('Internal hangar rear bulkhead',116,a,-2,(1.0,25,14),'graphite')
    box('Internal hangar deck',133,a,-9,(34,25,1),'steel')
    box('Internal hangar ceiling',133,a,4.5,(34,25,1),'graphite')
    for s in [-1,1]:
        box('Internal hangar wall',133,a+s*12/133,-2,(34,1,13),'gunmetal')
        for j,r in enumerate([120,126,132,138,144]):
            box('Hangar structural portal',r,a+s*11.7/r,-2,(.5,.7,12),'steel')
            box('Hangar interior light strip',r+.3,a+s*11.15/r,-1.4,(.15,.2,8.3),'white',.015)
            box('Hangar service equipment',r,a+s*10.6/r,-6.2,(2.5,1.6,3.8),'gunmetal')
            box('Hangar service indicator',r+.1,a+s*9.75/r,-5.3,(1.5,.10,.18),'amber',.01)
        for j in range(17):box('Internal landing guide',117+j*1.8,a+s*8/133,-8.45,(.55,.22,.025),'amber' if j%3 else 'white',.005)
    box('Hangar upper lintel',147,a,4,(2.0,25,1.4),'gunmetal')
    box('Hangar illuminated lintel',148.1,a,3.6,(.16,20,.30),'white',.015)
    for s in [-1,1]:box('Hangar mouth jamb',147.6,a+s*12.2/148,-2,(2,1,13),'gunmetal')
    label('INTERNAL DOCK %02d'%(i//2+1),148.8,a,5.3,1.35,True)
    box('Threshold safety marking',148,a,-8.4,(.7,23,.05),'yellow',.015)
    for r,kind in [(122,'rear'),(134,'interior'),(145,'mouth')]:g.socket('LIGHT_BAY_%02d_%s'%(i//2,kind),p(r,a,1),group,'worklight')
    port=dict(id='bay_%02d'%(i//2+1),angle=a,approach=list(p(157,a,-2.2)),threshold=list(p(148,a,-2.2)),berth=list(p(138,a,-2.2)),clear_width=24,clear_height=12,depth=31)
    ports.append(port)
    for name in ['approach','threshold','berth']:g.socket('INTERNAL_DOCK_%02d_%s'%(i//2,name.upper()),port[name],group,'internal_dock_'+name)

# A recognisable control tower rises above the central armoured hub.
for z,r,height in [(42,25,3),(47,18,6),(53,16,5),(58,20,3),(63,16,6),(68,19,2.5),(72,13,5)]:
    g.tube('Central control tower deck',(0,0,z),(0,0,z+height),r,sides=12,material=M['gunmetal' if int(z)%2 else 'olive'],parent=group)
    for i in range(12):
        a=i*math.tau/12
        box('Control tower inset gallery',r,a,z+height*.65,(.8,5.1,1.4),'graphite')
        for j in range(4):box('Control tower observation panes',r+.45,a+(j-1.5)*.065,z+height*.65,(.1,.62,.32),'amber',.01)
    if z in {47,63}:
        for i in range(6):tube('Control tower vertical brace',p(r+1,i*math.tau/6,z),p(r+1,i*math.tau/6,z+height),.4,'steel')
for i in range(4):
    a=i*math.tau/4;bottom=p(9,a,76);top=bottom+Vector((0,0,12+i*3))
    tube('Command communications antenna',bottom,top,.16,'steel')
    for z in [5,9]:tube('Antenna cross-arm',bottom+Vector((-2,0,z)),bottom+Vector((2,0,z)),.07)
    g.socket('NAV_BEACON_TOWER_'+str(i),top,group,'navigation_beacon')
for ob in lod.children_recursive:
    if ob.name.startswith('Parabolic communications dish'):ob.location=(24,0,74)
tube('Dish support pedestal',(24,0,67),(24,0,76),.8,'steel')

# Central lower neighbourhoods and commerce districts, distinct from the engineering spine.
for tier,(z,r) in enumerate([(-24,53),(-37,45),(-50,35)]):
    g.tube('Lower central district pressure deck',(0,0,z-4),(0,0,z+4),r,sides=16,material=M['graphite'],parent=group)
    for i in range(16):
        a=i*math.tau/16;lo=a+.025;hi=a+math.tau/16-.025
        sector('Habitat and market district armour',lo,hi,[(r,z-4),(r+2,z-4),(r+2,z+4),(r,z+4)],'olive' if i%4==0 else 'gunmetal',steps=2)
        box('Lower district observation recess',r+2.2,a+.17,z,(.5,9,3),'graphite')
        for row in [-.8,.8]:
            for k in range(7):box('Habitat occupied window cluster',r+2.55,a+.17+(k-3)*.022,z+row,(.08,.32,.12),'amber',.008)
        box('Lower district service gantry',r+5,a+.17,z-4.3,(7,10,.65),'steel')
        if i%4==0:label(['HABITAT / RESIDENCES','MARKET / GALLERIA','STORAGE / LOGISTICS'][tier],r+2.6,a+.17,z+2.3,.72,True)
for i in range(8):
    a=i*math.tau/8
    box('Central lower logistics warehouse',45,a,-55,(14,13,9),'gunmetal')
    for j in range(4):box('Warehouse freight access panels',52.15,a+(j-1.5)*.05,-55,(.18,1.8,5.7),'graphite')
    box('Warehouse freight lighting',52.3,a,-51.8,(.10,10,.24),'amber',.01)

scale.scale=(240,240,240)
for ob in root.children_recursive:
    if ob.name.startswith('COLLISION_'):ob.scale*=3;ob.location*=3
root['owner_expansion_applied']=True;root['construction_to_metres']=240;root['nominal_outer_diameter_metres']=85920;root['internal_docking_ports']=json.dumps(ports)
root['districts']='Upper central control tower; lower central habitats, market galleria and logistics warehouses'
bpy.ops.wm.save_as_mainfile(filepath=str(path));print('ASTER_EXPANSION_PASS',len(ports),'internal bays / 3x linear scale / 27x envelope volume',flush=True)
