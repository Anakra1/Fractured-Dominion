"""Reference-guided station R03. Preserve the original study; export with fixed transforms.
Blender: --background --factory-startup --python this.py [-- --draft | --finish]
"""
import bpy,sys,math,json,hashlib,shutil,numpy as np
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2];sys.path.insert(0,str(ROOT/'tools/blender/extensions'))
from fractured_dominion_asset_builder import geometry as g,materials,exporting,hybrid
OUT=ROOT/'assets/stations/TCD/AsterAnchorage_R03';OUT.mkdir(parents=True,exist_ok=True)
REVIEW=OUT/'review';REVIEW.mkdir(exist_ok=True)
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
source=ROOT/'assets/stations/TCD/AsterAnchorage/TCD_AsterAnchorage.blend'
source_hash=hashlib.sha256(source.read_bytes()).hexdigest()
if '--finish' in args:
    bpy.ops.wm.open_mainfile(filepath=str(OUT/'TCD_AsterAnchorage_R03.blend'))
    root=bpy.data.objects['TCD_AsterAnchorage_R03'];scale=bpy.data.objects['AssetScale'];lod=bpy.data.objects['LOD0']
    M={m.get('fd_material_role'):m for m in bpy.data.materials if m.get('fd_material_role')}
else:
    bpy.ops.wm.open_mainfile(filepath=str(source))
    root=bpy.data.objects['TCD_AsterAnchorage'];root.name='TCD_AsterAnchorage_R03';scale=bpy.data.objects['AssetScale'];lod=bpy.data.objects['LOD0']
    M={};textures=OUT/'textures';textures.mkdir(exist_ok=True)
    for role in ['gunmetal','olive','graphite','steel','yellow']:
        maps={}
        for channel in ['basecolor','metallic','roughness','normal','emissive']:
            src=ROOT/'assets/production/TCD_Sentinel_Hybrid_R01/textures'/(role+'_'+channel+'.png')
            dest=textures/(role+'_'+channel+'.png');shutil.copy2(src,dest)
            im=bpy.data.images.load(str(dest),check_existing=True)
            im.colorspace_settings.name='sRGB' if channel in {'basecolor','emissive'} else 'Non-Color'
            if channel=='basecolor':
                values=np.empty(len(im.pixels),np.float32);im.pixels.foreach_get(values);values.reshape(-1,4)[:,:3]*=.55 if role in {'gunmetal','olive'} else .72
                im.pixels.foreach_set(values);im.filepath_raw=str(dest);im.save()
            maps[channel]=im
        mat=materials.baked_material('ASTER_R03_'+role,maps,0);mat['fd_material_role']=role
        for node in mat.node_tree.nodes:
            if node.type=='NORMAL_MAP':node.inputs['Strength'].default_value=.18
        M[role]=mat
    def glow(role,colour,strength):
        mat=bpy.data.materials.new('ASTER_R03_'+role);mat.use_nodes=True;bs=mat.node_tree.nodes.get('Principled BSDF')
        bs.inputs['Base Color'].default_value=materials.linear(colour);bs.inputs['Metallic'].default_value=0;bs.inputs['Roughness'].default_value=.45
        bs.inputs['Emission Color'].default_value=materials.linear(colour);bs.inputs['Emission Strength'].default_value=strength
        mat['fd_material_role']=role;M[role]=mat
    glow('amber','#FFC27E',3.2);glow('white','#DBE8F2',2.7);glow('red','#E0482A',3);glow('stencil','#C1BBA3',0)
    roles={'HULL':'gunmetal','PAINT':'olive','DARK':'graphite','STEEL':'steel','MARKING':'yellow','EMISSIVE':'white'}
    for ob in list(lod.children_recursive):
        if ob.type!='MESH':continue
        for slot in ob.material_slots:
            if not slot.material:continue
            name=slot.material.name
            role=next((role for key,role in roles.items() if key in name),None)
            if 'WarmOccupied' in name:role='amber'
            if 'DockingGuide' in name:role='white'
            if 'SafetyPaint' in name:role='yellow'
            if 'NavigationRed' in name:role='red'
            if role:slot.material=M[role]
    # Open bays properly: remove the continuous service belt and pipes across mouths.
    removed=[]
    def centre(ob):return sum((Vector(c) for c in ob.bound_box),Vector())/8
    for ob in list(lod.children_recursive):
        if ob.type!='MESH':continue
        c=centre(ob);r=math.hypot(c.x,c.y);angle=math.atan2(c.y,c.x)%math.tau
        nearest=min(abs((angle-(i*2+.5)*math.tau/24+math.pi)%math.tau-math.pi) for i in range(12))
        blocked=ob.name.startswith('Outer recessed service belt') or (ob.name.startswith('Service belt longitudinal pipe') and r>140)
        blocked|=ob.name.startswith(('Occupied district windows','Habitat gallery window cluster')) and r>140 and nearest<.059
        if blocked:
            removed.append(ob.name);bpy.data.objects.remove(ob,do_unlink=True);continue
        # Occupied windows are groups of real-sized panes rather than enormous cubes.
        if ob.name.startswith(('Occupied district windows','Hub occupancy windows','Habitat gallery window cluster','Command gallery windows')):
            for v in ob.data.vertices:v.co.z=c.z+(v.co.z-c.z)*.23
    structure=g.empty('R03_Authored_Structure',lod);details=g.empty('R03_Service_Equipment',lod);light_nodes=g.empty('R03_Light_Interfaces',lod)
    def polar(r,a,z):return Vector((r*math.cos(a),r*math.sin(a),z))
    def rbox(name,r,a,z,size,role='gunmetal',parent=structure,bevel=.08):
        ob=g.box(name,(0,0,0),size,material=M[role],parent=parent,bevel=bevel);ob.location=polar(r,a,z);ob.rotation_euler.z=a;return ob
    def tube(name,a,b,r=.16,role='steel',parent=details):return g.tube(name,a,b,r,sides=8,material=M[role],parent=parent)
    def sector(name,a0,a1,profile,role='gunmetal',steps=4,parent=structure,bevel=.07):
        verts=[polar(r,a0+(a1-a0)*i/steps,z) for i in range(steps+1) for r,z in profile];n=len(profile)
        faces=[tuple(reversed(range(n))),tuple(range(steps*n,(steps+1)*n))]
        for j in range(steps):
            for k in range(n):faces.append((j*n+k,j*n+(k+1)%n,(j+1)*n+(k+1)%n,(j+1)*n+k))
        return g.mesh(name,verts,faces,M[role],parent,bevel=bevel)
    def label(name,value,r,a,z,size=1.5,vertical=False):
        data=bpy.data.curves.new(name,'FONT');data.body=value;data.size=size;data.align_x='CENTER';data.extrude=.008
        ob=bpy.data.objects.new(name,data);bpy.context.scene.collection.objects.link(ob);ob.parent=details;ob.location=polar(r,a,z)
        # Text lies on the deck; exterior identification boards face radially outward.
        ob.rotation_euler=(math.pi/2,0,a+math.pi/2) if vertical else (0,0,a-math.pi/2)
        data.materials.append(M['stencil']);return ob
    # District armour shoulders, open service galleries and curated manufacturing equipment.
    for i in range(24):
        a=i*math.tau/24;lo=a+.014;hi=a+math.tau/24-.014;mid=(lo+hi)/2
        portions=[(lo,mid-.057),(mid+.057,hi)] if i%2==0 else [(lo,hi)]
        for p,q in portions:
            sector('Recessed outer utility gallery',p,q,[(146,-6.8),(147.1,-6.8),(147.1,1),(146,1)],'graphite')
            for z in [-7.3,2.2]:tube('Utility main',polar(147,p,z),polar(147,q,z),.16)
        # Tapered armour above galleries, preserving the swept roof rather than a flat slab.
        for k in range(3):
            p=lo+(hi-lo)*k/3+.01;q=lo+(hi-lo)*(k+1)/3-.01
            sector('Shoulder applique armour',p,q,[(139.2,12.8),(145.3,5.8),(146,5.8),(140,13.5)],'olive' if (i+k)%4==0 else 'gunmetal',steps=2)
        sector('Lower district structural sill',lo,hi,[(142,-13),(148,-10),(148,-11),(142,-14)],'gunmetal',steps=3)
        # Roof service cassettes have distinct lids, vent slots and cooling connections.
        for k,r in enumerate([119.5,129,138]):
            rbox('Roof equipment mounting sill',r,mid,16.1,(5.5,6,.35),'graphite',details,.04)
            rbox('Sealed service cassette',r,mid,16.7,(4.8,5.5,.9),'gunmetal',details,.10)
            for n in range(6):rbox('Cooling outlet',r-1.7+n*.65,mid,17.2,(.22,4.7,.14),'graphite',details,.015)
            for off in [-2.1,2.1]:
                tangent=Vector((-math.sin(mid),math.cos(mid),0))*off
                tube('Cassette coolant feed',polar(r-2.5,mid,16.7)+tangent,polar(r+2.5,mid,16.7)+tangent,.09)
        # Asymmetric role districts interrupt the uniform ring silhouette.
        if i in {2,8,14,20}:
            rbox('Shielded sensor foundation',127,mid,19,(9,9,4),'graphite')
            rbox('Raised communications house',127,mid,22,(7.5,7,3),'olive')
            for z in [21.4,22.4]:rbox('Communications observation band',131,mid,z,(.12,5.6,.18),'amber',details,.01)
        label('District deck designation','ASTER / %02d'%(i+1),133,lo+.045,15.22,.9)
        if i%2:
            for k in range(3):rbox('Service warning stripe',143,mid+(k-1)*.012,8.5,(1.3,.55,.10),'yellow',details,.01)
        beacon=g.socket('NAV_BEACON_%02d'%i,polar(148,mid,6),light_nodes,'navigation_beacon');beacon['phase']=i*.17
    # Central keep: broad angled armour with recessed inner galleries and ribbed buttresses.
    for i in range(24):
        a=i*math.tau/24;lo=a+.022;hi=a+math.tau/24-.022;mid=(lo+hi)/2
        sector('Command citadel outer armour',lo,hi,[(47,5),(40,19),(40.8,19),(48,5)],'olive' if i%4==0 else 'gunmetal',steps=2)
        sector('Command citadel inset field',lo+.014,hi-.014,[(47.8,6),(41.2,17.5),(41.5,17.5),(48.1,6)],'gunmetal',steps=1,bevel=.025)
        for r,z in [(40,21),(34,27.4),(25,39.4)]:
            rbox('Command-gallery shadow recess',r,mid,z,(1.0,5.8,1.8),'graphite',details,.06)
            for k in range(5):rbox('Command gallery occupied panes',r+.55,mid+(k-2)*.023,z,(.1,.42,.13),'amber',details,.01)
        tube('External citadel reinforcement',polar(47.7,lo,5),polar(41.6,lo,19),.32,'steel',structure)
        rbox('Citadel access machinery',43,mid,-13,(4,4.5,7),'gunmetal',details,.15)
        for z in [-15,-12,-9]:rbox('Citadel maintenance inset',45.1,mid,z,(.16,3.4,.8),'graphite',details,.03)
    # Replace thin, simple crane booms with open triangular steel trusses.
    for ob in list(lod.children_recursive):
        if ob.name.startswith(('Crane lifting boom','Crane tension chord','Crane triangulation')):bpy.data.objects.remove(ob,do_unlink=True)
    for i in range(3):
        a=(i+.2)*math.tau/3;origin=polar(125,a,16);top=origin+Vector((0,0,26));end=top+Vector((math.cos(a)*34,math.sin(a)*34,10));tangent=Vector((-math.sin(a),math.cos(a),0))
        offsets=[tangent*1.4,tangent*-1.4,Vector((0,0,2.6))]
        for off in offsets:tube('Triangular crane boom chord',top+off,end+off,.30,'yellow')
        for j in range(9):
            p=top.lerp(end,j/9);q=top.lerp(end,(j+1)/9)
            for k in range(3):
                tube('Crane transverse frame',p+offsets[k],p+offsets[(k+1)%3],.12,'yellow')
                tube('Crane diagonal bracing',p+offsets[k],q+offsets[(k+1)%3],.12,'yellow')
        for s in [-1,1]:tube('Crane mast load brace',origin+tangent*s*3,top+tangent*s*1.4,.35,'yellow')
    # True open berth frames, illuminated inner workspaces and separate approach sockets.
    for i in range(12):
        a=(i*2+.5)*math.tau/24
        for j,r in enumerate([126,134,142]):
            for side in [-1,1]:
                rbox('Hangar portal structural rib',r,a+side*6/r,-3,(.45,.45,7.1),'steel',details,.06)
                rbox('Hangar portal light strip',r+.26,a+side*5.7/r,-2,(.12,.16,4.3),'white',details,.02)
            rbox('Hangar overhead frame',r,a,.45,(.45,12,.55),'steel',details,.06)
        for s in [-1,1]:
            for j in range(8):rbox('Apron inset guidance stud',148+j*1.4,a+s*4.2/153,-6.51,(.30,.22,.035),'white' if j%3==0 else 'amber',details,.008)
        rbox('Hangar threshold',147.3,a,-6.3,(.8,11,.08),'yellow',details,.01)
        label('Hangar identification','BAY %02d'%(i+1),148.2,a,2.0,1.6,True)
        for r,z,kind in [(132,-1,'interior'),(145,-.5,'mouth')]:
            ob=g.socket('LIGHT_BAY_%02d_%s'%(i,kind),polar(r,a,z),light_nodes,'worklight');ob['light_colour']='warm' if kind=='interior' else 'cool'
    # Capital repair pits: cranes, gantry rails, lift tools and marked work zones.
    for i in range(0,6,2):
        a=i*math.tau/6;tangent=Vector((-math.sin(a),math.cos(a),0))
        for s in [-1,1]:
            for r in [124,139,154,170]:
                p=polar(r,a,-25)+tangent*s*15
                tube('Shipyard protected cable tray',p,p+Vector((0,0,13)),.18,'steel')
                g.socket('LIGHT_YARD_%d_%d_%d'%(i,s,r),p+Vector((0,0,13)),light_nodes,'yard_worklight')
            for r in [122,134,146,158,170]:
                rbox('Shipyard service hatch',r,a+s*19/r,-23.4,(5,2.8,.2),'graphite',details,.05)
        for j,r in enumerate([130,151,172]):
            rbox('Mobile repair carriage',r,a,-7,(3.6,21,1.5),'yellow',details,.16)
            rbox('Repair carriage inset',r,a,-6.15,(2.9,18,.15),'graphite',details,.04)
            tube('Repair manipulator suspension',polar(r,a,-8),polar(r,a,-18),.28,'steel')
            rbox('Repair manipulator toolhead',r,a,-18,(3,4,2.5),'gunmetal',details,.12)
        label('Capital repair berth','CAPITAL ASSEMBLY / %02d'%(i//2+1),176,a,-25.35,1.0)
    # Preserve collision authoring, but keep it outside the render LODs.
    for ob in list(bpy.data.objects):
        if ob.name.startswith('Collision_Ring_'):
            world=ob.matrix_world.copy();ob.parent=root;ob.matrix_world=world;ob.name='COLLISION_'+ob.name.removeprefix('Collision_');ob.hide_render=True
    root['status']='Station R03 / concept-guided review revision; owner approval pending'
    root['removed_hangar_obstructions']=json.dumps(removed)
    root['original_source_sha256']=source_hash
    for image in bpy.data.images:
        if image.source=='FILE':image.pack()

# Consistent neutral studio views; local fixtures illuminate real recessed interiors.
scene=bpy.context.scene
factor=scale.scale.x/80
for ob in list(scene.objects):
    if ob.type in {'LIGHT','CAMERA'}:bpy.data.objects.remove(ob,do_unlink=True)
scene.render.engine='CYCLES';scene.cycles.samples=20;scene.cycles.use_denoising=True
from fractured_dominion_asset_builder.baking import cuda_device
scene.cycles.device='GPU' if cuda_device() else 'CPU'
world=bpy.data.worlds.new('R03 neutral review');world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.035,.045,.065,1);world.node_tree.nodes['Background'].inputs[1].default_value=.55;scene.world=world
for name,pos,power,size,colour in [('Key',(-18000,-22000,26000),8e9,16000,(1,.9,.76)),('Fill',(19000,-8000,10000),3e9,18000,(.66,.79,1)),('Rim',(5000,18000,20000),7e9,11000,(.7,.82,1))]:
    data=bpy.data.lights.new(name,'AREA');data.energy=power*factor*factor;data.shape='DISK';data.size=size*factor;data.color=colour
    ob=bpy.data.objects.new(name,data);scene.collection.objects.link(ob);ob.location=Vector(pos)*factor;ob.rotation_euler=(-ob.location).to_track_quat('-Z','Y').to_euler()
bpy.context.view_layer.update()
for socket in lod.children_recursive:
    if socket.name.startswith('LIGHT_BAY_'):
        data=bpy.data.lights.new(socket.name,'POINT');data.energy=2.8e6*factor*factor;data.color=(1,.58,.28) if 'interior' in socket.name else (.68,.82,1);data.shadow_soft_size=50*factor
        ob=bpy.data.objects.new(data.name,data);scene.collection.objects.link(ob);ob.location=socket.matrix_world.translation
cam=bpy.data.objects.new('R03 Review Camera',bpy.data.cameras.new('R03 Review Camera'));scene.collection.objects.link(cam);scene.camera=cam;cam.data.type='ORTHO';cam.data.clip_end=150000*factor
scene.view_settings.view_transform='AgX';scene.render.resolution_percentage=100
def render(name,direction,centre=(0,0,-700),span=33000):
    centre=Vector(centre)*factor;cam.location=centre+Vector(direction).normalized()*50000*factor;cam.rotation_euler=exporting.look_rotation(centre-cam.location,Vector((0,1,0)) if direction[0]==direction[1]==0 else Vector((0,0,1)))
    cam.data.ortho_scale=span*factor;scene.render.resolution_x=1600;scene.render.resolution_y=1100;scene.render.filepath=str(REVIEW/(name+'.png'));bpy.ops.render.render(write_still=True)
render('perspective',(1,-1.5,1.05))
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'TCD_AsterAnchorage_R03.blend'))
if '--draft' not in args:
    for name,direction in [('front',(0,-1,.1)),('rear',(0,1,.1)),('side',(1,0,.1)),('top',(0,0,1)),('bottom',(0,0,-1))]:render(name,direction)
    render('hangar-detail',(1,-1,.35),(11600,1500,-200),7000)
    render('hub-detail',(1,-1,.7),(0,0,500),12000)
    render('capital-dock',(1,-1,.5),(12000,0,-1800),10000)
    # Batched export preserves the fully editable source saved above.
    import runpy
    runpy.run_path(str(ROOT/'tools/blender/export_aster_r03.py'),run_name='__main__')
print('ASTER_R03_REVIEW_READY',str(OUT),flush=True)
