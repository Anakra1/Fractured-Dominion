"""Sentinel R01: curated reference loft, authored armour and licensed mechanical parts.
Run in Blender background. Source assets are never modified. This is a review candidate.
"""
import bpy, sys, math, json, shutil, numpy as np
from pathlib import Path
from mathutils import Vector, Matrix
ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'tools/blender/extensions'))
from fractured_dominion_asset_builder import geometry as g, hybrid, exporting, materials
OUT=ROOT/'assets/production/TCD_Sentinel_Hybrid_R01'; OUT.mkdir(parents=True,exist_ok=True)
REVIEW=OUT/'review'; REVIEW.mkdir(exist_ok=True)
args=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene
root=g.empty('TCD_Sentinel_Hybrid_R01');root['status']='WORK IN PROGRESS / artistic approval pending'
root['reference']='supplied-top.webp; side elevation interpreted; twin engines side by side'
scale=g.empty('AssetScale',root);lod=g.empty('LOD0',scale)
structure=g.empty('01_Structure',lod);armour=g.empty('02_Armour',lod);machines=g.empty('03_Machinery',lod);systems=g.empty('04_Equipment',lod)
M={}
TEXTURES=OUT/'textures';TEXTURES.mkdir(exist_ok=True)
def worn_maps(role):
    """Exportable UV tiles: paint wear is surface colour, never presentation light."""
    size=1024;rng=np.random.default_rng(174+sum(map(ord,role)));yy,xx=np.mgrid[:size,:size]
    colour={'gunmetal':(77,83,86),'olive':(80,86,65),'graphite':(29,34,36),'steel':(118,125,129),'yellow':(171,134,44)}[role]
    edge=np.minimum.reduce([xx,yy,size-1-xx,size-1-yy])/size
    grain=rng.random((size,size));coarse=rng.random((32,32)).repeat(32,0).repeat(32,1)
    cc0=ROOT/'assets/textures/sources/ambientCG-Metal001/Metal001_1K-JPG_Color.jpg'
    surface=np.ones((size,size),np.float32)
    if cc0.exists():
        im=bpy.data.images.load(str(cc0),check_existing=True);pixels=np.empty(size*size*4,np.float32);im.pixels.foreach_get(pixels)
        surface=pixels.reshape(size,size,4)[:,:,:3].mean(2);surface=np.clip(surface/max(surface.mean(),.001),.25,1.5)
    chip=((edge<.008)&(grain>.22))|((edge<.021)&(coarse>.78)&(grain>.5))
    scratches=np.zeros((size,size),bool)
    for i in range(85):
        x,y=rng.integers(0,size,2);length=int(rng.integers(2,38));scratches[y:min(size,y+length),x:min(size,x+1)]=True
    chip|=scratches & (grain>.5)
    base=np.zeros((size,size,4),np.float32);base[:,:,:3]=np.array(colour)/255*(.75+.20*grain[:,:,None])*(.3+.7*surface[:,:,None]);base[chip,:3]=np.array([.30,.32,.33]);base[:,:,3]=1
    # Compact inspection marks and panel-edge seals are paint, not fake geometric shadows.
    line=((xx>100)&(xx<390)&(abs(yy-77)<2));base[line,:3]*=.55
    rough=np.ones_like(base);rough[:,:,:3]=(.48+.18*grain)[:,:,None];rough[chip,:3]=.38
    metal=np.ones_like(base);metal[:,:,:3]=0 if role in {'olive','yellow'} else .85;metal[chip,:3]=.95
    emissive=np.zeros_like(base);emissive[:,:,3]=1
    normal=np.ones_like(base);normal[:,:,:3]=(.5,.5,1)
    result={}
    for channel,pixels in [('basecolor',base),('roughness',rough),('metallic',metal),('normal',normal),('emissive',emissive)]:
        im=bpy.data.images.new(role+'_'+channel,width=size,height=size,alpha=False)
        im.colorspace_settings.name='sRGB' if channel in {'basecolor','emissive'} else 'Non-Color'
        im.pixels.foreach_set(pixels.ravel());im.filepath_raw=str(TEXTURES/(role+'_'+channel+'.png'));im.file_format='PNG';im.save();result[channel]=im
    # Tangent normal from the already downloaded CC0 metal library, not a fictitious bake.
    normal_path=ROOT/'assets/textures/sources/ambientCG-Metal037/Metal037_1K-PNG_NormalGL.png'
    if normal_path.exists():
        im=bpy.data.images.load(str(normal_path),check_existing=True);im.colorspace_settings.name='Non-Color';result['normal']=im
        shutil.copy2(normal_path,TEXTURES/(role+'_normal.png'))
    return result
for role in ['gunmetal','olive','graphite','steel','yellow']:
    maps=worn_maps(role)
    mat=materials.baked_material('Sentinel_'+role,maps,0)
    for node in mat.node_tree.nodes:
        if node.type=='NORMAL_MAP':node.inputs['Strength'].default_value=.22
    mat['fd_material_role']=role
    if role in {'olive','yellow'}:
        bs=mat.node_tree.nodes.get('Principled BSDF')
        for link in list(bs.inputs['Metallic'].links):mat.node_tree.links.remove(link)
        bs.inputs['Metallic'].default_value=0
    M[role]=mat
def solid(name,colour,metal=.0,rough=.5,emission=0):
    m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=materials.linear(colour)
    bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=materials.linear(colour);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=rough
    bs.inputs['Emission Color'].default_value=materials.linear(colour);bs.inputs['Emission Strength'].default_value=emission
    M[name]=m;return m
solid('amber','#FFB563',emission=2.8);solid('engine','#78BFFF',emission=5);solid('glass','#143848',.5,.2);solid('stencil','#B9B8A6',0,.7);solid('red','#CF3524',emission=2)
def box(n,c,s,role='gunmetal',parent=armour,bevel=.07):
    ob=g.box(n,(0,0,0),s,material=M[role],parent=parent,bevel=bevel);ob.location=c;return ob
def profile(n,sections,role='gunmetal',parent=structure,bevel=.13):return g.profile(n,sections,material=M[role],parent=parent,bevel=bevel)
def plate(n,points,z,t=.18,role='gunmetal',parent=armour):return g.plate(n,points,z,t,material=M[role],parent=parent,bevel=.055)
def tube(n,a,b,r,role='steel',parent=machines,end=None,sides=12):return g.tube(n,a,b,r,end_radius=end,sides=sides,material=M[role],parent=parent)
def ring(n,c,r,width,depth,role='gunmetal',parent=machines,rotate=None):
    verts=[];faces=[];steps=48
    for z,rad in [(-depth/2,r),(depth/2,r),(-depth/2,r-width),(depth/2,r-width)]:
        verts.extend([(math.cos(i*math.tau/steps)*rad,math.sin(i*math.tau/steps)*rad,z) for i in range(steps)])
    for i in range(steps):
        j=(i+1)%steps
        faces +=[(i,j,steps+j,steps+i),(2*steps+i,3*steps+i,3*steps+j,2*steps+j),(steps+i,steps+j,3*steps+j,3*steps+i),(i,2*steps+i,2*steps+j,j)]
    ob=g.mesh(n,verts,faces,M[role],parent,bevel=.035);ob.location=c
    if rotate:ob.rotation_euler=rotate
    return ob
def panel(n,x,y,w,l,z,role='gunmetal'):
    cut=min(.55,w*.16,l*.16)
    pts=[(x-w/2+cut,y-l/2),(x+w/2-cut,y-l/2),(x+w/2,y-l/2+cut),(x+w/2,y+l/2-cut),(x+w/2-cut,y+l/2),(x-w/2+cut,y+l/2),(x-w/2,y+l/2-cut),(x-w/2,y-l/2+cut)]
    p=plate(n,pts,z,.22,role)
    for dx in [-w/2+.28,w/2-.28]:
        for dy in [-l/2+.32,l/2-.32]:tube('Armour captive fastener',(x+dx,y+dy,z+.22),(x+dx,y+dy,z+.28),.065,'steel',armour,sides=6)
    # Complete UV tile on top and bottom armour: edge wear stays on each plate.
    uv=p.data.uv_layers.active
    for face in p.data.polygons[:2]:
        for li in face.loop_indices:
            v=p.data.vertices[p.data.loops[li].vertex_index].co
            uv.data[li].uv=((v.x-x)/w+.5,(v.y-y)/l+.5)
    return p
def text(n,value,pos,size=.5,rotation=(0,0,0),role='stencil'):
    data=bpy.data.curves.new(n,'FONT');data.body=value;data.size=size;data.extrude=.001;data.align_x='CENTER'
    ob=bpy.data.objects.new(n,data);scene.collection.objects.link(ob);ob.parent=armour;ob.location=pos;ob.rotation_euler=rotation;data.materials.append(M[role]);return ob

# Curated structural envelope: engines aft (-Y), blunt armoured bow forward (+Y).
profile('Pressure citadel',[(-29,10,6,0),(-21,14,8,0),(-12,16,8,0),(3,17,7,0),(23,16,7,0),(33,12,5,0),(36,10,4,0)])
profile('Lower keel',[(-25,6,4,-4),(-17,10,4,-4),(16,10,3.5,-4),(30,7,2.5,-3.5)],'graphite')
for s in [-1,1]:
    profile('Shoulder structural spine',[(-27,3.5,4,.2,s*8),(-22,4.3,5,.2,s*8.5),(17,4.3,5,.2,s*8.5),(29,3.6,4.5,.1,s*7.8),(34,3,4,.1,s*6.4)],'graphite')
    # Segmented belt armour leaves deliberate longitudinal maintenance channels.
    for i,y in enumerate([-22,-15.8,-9.6,-3.4,2.8,9,15.2,21.4]):
        panel('Shoulder deck plate',s*8.5,y,4.3,5.9,3.8,'olive' if i in {0,3,6} else 'gunmetal')
        profile('Segmented shoulder shell',[(y-2.8,4.8,5.8,.3,s*8.5),(y+2.8,4.8,5.8,.3,s*8.5)],'gunmetal',armour,.12)
        # Fine upper inset plate and restrained bevel-edge trim with service label.
        panel('Armour field insert',s*8.5,y,3.55,4.35,4.04,'gunmetal' if i in {0,3,6} else 'olive')
        text('Maintenance stencil','P%02d  /  TCD'%i,(s*8.5,y-1.6,4.30),.15)
        ob=box('Separate belt armour',(s*10.7,y,.45),(.38,5.85,4.3),'olive' if i%3==0 else 'gunmetal',bevel=.10)
        # Metallic recessed strip under plates; compact amber service lights.
        box('Recessed belt rail',(s*10.98,y,-1.55),(.12,5.3,.16),'steel',machines,.02)
        for dy in [-1.7,0,1.7]:box('Service window',(s*11.02,y+dy,-.6),(.035,.42,.13),'amber',systems,.01)
    for y in [-20,-7,6,19]:
        box('Armour joint reinforcement',(s*11.12,y,.4),(.22,.42,4.65),'graphite',armour,.04)
    # Broad tapered forward shoulder, not a stretched box.
    plate('Swept bow armour',[(s*6,22),(s*10.6,23),(s*8.8,31),(s*5.5,34)],3.0,.4,'olive')
    for y in [-19,-9,1,11,21]:
        for xoff in [-.32,.32]:tube('Recessed coolant trunk',(s*5.8+xoff,y-3.7,3.5),(s*5.8+xoff,y+3.7,3.5),.12,'steel')
        for dy in [-3.2,3.2]:box('Pipe saddle',(s*5.8,y+dy,3.63),(1.2,.22,.14),'graphite',machines,.025)
    # Side radiator fins housed below armour; finite deliberate assemblies.
    for y in [-16,0,16]:
        box('Radiator housing',(s*9.6,y,-3.4),(2,5.8,1.3),'graphite',machines)
        for dy in range(9):box('Radiator lamella',(s*10.1,y-2.3+dy*.56,-3.35),(2.2,.12,.9),'steel',machines,.02)

# Central deck: independent panels surround a large weapons bearing.
for y,l in [(-23,6),(-3,8),(22,9),(30,5)]:panel('Central spine plate',0,y,9,l,3.6,'gunmetal')
for s in [-1,1]:
    # Engine-room ribs and equipment leave the aft coupling region open to view.
    for y in [-25,-23,-21]:
        tube('Engine room crossmember',(s*1,y,1),(s*6,y,1),.23,'graphite')
        tube('Hydraulic actuator',(s*2,y,2),(s*5,y,2),.14,'steel')
    for y in [-2,0,2]:
        panel('Deck access cassette',s*2.2,y,3.7,1.65,3.87,'graphite')
    for y in [-20,-8,4,16,25]:
        # External utility boxes are mounted against belt rails, with lid, latch and bracket.
        box('External equipment casing',(s*11.25,y,-.25),(.8,1.9,1.5),'gunmetal',machines)
        box('Equipment face cover',(s*11.7,y,-.25),(.15,1.6,1.22),'olive',machines,.035)
        box('Equipment closure',(s*11.82,y,-.25),(.1,.18,.45),'steel',machines,.02)
    for y in [-22,-10,2,14]:
        for offset in [-.7,0,.7]:
            tube('Longitudinal power cable',(s*10.8,y-3,-2.35+offset*.2),(s*10.8,y+3,-2.35+offset*.2),.055,'steel')
for x in [-2.3,2.3]:panel('Forward armour seam',x,25,4.3,9,4.0,'olive')
ring('Main weapon bearing',(0,9,4.1),5,.45,.36,'steel');ring('Bearing outer guard',(0,9,4),5.35,.22,.45,'graphite')
for i in range(16):
    a=i*math.tau/16;x=4.76*math.cos(a);y=9+4.76*math.sin(a)
    ob=box('Bearing retaining shoe',(x,y,4.4),(.35,.65,.22),'gunmetal',machines,.03);ob.rotation_euler.z=a

# Separate turret yaw and pitch nodes; no weapons fused into the static hull.
def turret(n,pos,size=1):
    yaw=g.empty('TurretYaw_'+n,lod,pos);yaw['socket_type']='weapon_yaw'
    tube('Turret rotating race',(0,0,0),(0,0,.32*size),1.8*size,'graphite',yaw,sides=24)
    profile('Faceted gun mantlet',[(-1.5*size,3.1*size,1.8*size,1*size),(0,3.5*size,2*size,1*size),(1.6*size,2.6*size,1.3*size,1*size)],'olive',yaw,.08*size)
    pitch=g.empty('TurretPitch_'+n,yaw,(0,1*size,1*size));pitch['socket_type']='weapon_pitch'
    for x in [-.62,.62]:
        box('Railgun receiver',(x*size,1.15*size,0),(.67*size,2.8*size,.62*size),'gunmetal',pitch,.08*size)
        tube('Railgun barrel',(x*size,2*size,0),(x*size,6.4*size,0),.19*size,'steel',pitch,end=.135*size)
        for dy in [2.4,3.6,4.8]:box('Barrel cooling collar',(x*size,dy*size,0),(.50*size,.24*size,.48*size),'graphite',pitch,.025)
        box('Muzzle brake',(x*size,6.35*size,0),(.42*size,.48*size,.38*size),'gunmetal',pitch,.04)
        g.socket('MUZZLE_'+n+str(x),(x*size,6.65*size,0),pitch,'muzzle')
    return yaw
turret('Main',(0,9,4.5),1.5)
for s in [-1,1]:
    for y in [-13,20]:turret(('Port' if s<0 else 'Starboard')+str(y),(s*8.2,y,4.1),.40)
    g.socket('HARDPOINT_'+str(s),(s*10.8,-2,1),lod,'utility')

# Bridge rises from a stepped stern citadel; wraparound windows remain small at 80 m.
profile('Bridge foundation',[(-23,9,3,5),(-16,10,4,5),(-9,8.8,4,5),(-5,5.8,2.6,5)],'gunmetal',armour)
profile('Armoured command deck',[(-21,6,2,8),(-16,7,2.8,8),(-10,6,2.8,8),(-7,4.5,1.7,7.8)],'olive',armour)
panel('Bridge roof',0,-15,6.6,8.3,9.5,'gunmetal')
for s in [-1,1]:
    for y in [-20,-17,-14,-11]:
        box('Bridge armour rib',(s*3.1,y,9.6),(.18,2.0,.22),'steel',armour,.025)
    for y in [-20,-16,-12]:
        box('Citadel service inset',(s*4.5,y,5.6),(.18,1.8,.8),'graphite',machines,.03)
        for dy in [-.5,0,.5]:box('Citadel grille',(s*4.62,y+dy,5.6),(.12,.12,.72),'steel',machines,.02)
for s in [-1,1]:
    for y in [-18.8,-17.4,-16,-14.6,-13.2,-11.8]:box('Bridge glazing',(s*3.53,y,8.25),(.06,.88,.38),'glass',systems,.02)
    for y in [-18.1,-15.3,-12.5]:box('Bridge window glow',(s*3.58,y,8.3),(.025,.52,.12),'amber',systems,.01)
    tube('Sensor mast',(s*3,-22,6),(s*3,-22,12),.10,'steel',systems)
    box('Mast red beacon',(s*3,-22,12.15),(.16,.16,.20),'red',systems,.02)
    for z in [9.1,10.2]:tube('Antenna cross arm',(s*3-1,-22,z),(s*3+1,-22,z),.035,'steel',systems)
text('Hull name','T C D  /  S E N T I N E L',(0,30,4.25),.45)
text('Hull registration','TD — 017',(8.5,-3,4.05),.52,rotation=(0,0,math.pi/2))
text('Port stencil','COLONIAL DIRECTORATE',(-8.5,8,4.05),.3,rotation=(0,0,-math.pi/2))

# Engine module geometry includes open throats, nested rings, struts and feed lines.
for s in [-1,1]:
    x=s*5.5
    profile('Engine armoured nacelle',[(-36,6.6,6.6,0,x),(-32,7,7,0,x),(-28,6.4,6,0,x),(-26,4.4,4.5,0,x)],'gunmetal',machines)
    tube('Reactor coupling',(x,-26,0),(x,-21,0),1.45,'graphite',machines,sides=24)
    for y,r in [(-36.2,3.2),(-37,3.0),(-38.2,2.8),(-39.4,2.75)]:ring('Engine throat ring',(x,y,0),r,.27,.35,'steel',machines,(math.pi/2,0,0))
    tube('Engine interior shadow',(x,-37.6,0),(x,-38,0),2.5,'graphite',machines,sides=48)
    ring('Engine ion annulus',(x,-38.25,0),2.32,.22,.10,'engine',systems,(math.pi/2,0,0))
    tube('Engine luminous core',(x,-38.2,0),(x,-38.3,0),1.1,'engine',systems,sides=32)
    for a in range(8):
        angle=a*math.tau/8
        tube('Nozzle reinforcing strut',(x+math.cos(angle)*2.7,-39.5,math.sin(angle)*2.7),(x+math.cos(angle)*3.1,-35.5,math.sin(angle)*3.1),.11,'gunmetal')
    for dx in [-1.5,1.5]:
        tube('Engine feed line',(x+dx,-31,2),(x+dx,-24,2),.21,'steel')
        for y in [-29.5,-27]:ring('Feed flange',(x+dx,y,2),.32,.08,.18,'graphite',machines,(math.pi/2,0,0))
    for y in [-34.5,-32]:panel('Engine access armour',x,y,5.8,2.15,3.6,'olive')
    for a in [-1,1]:
        box('Engine service fairing',(x+a*3.35,-31.5,0),(.45,5.8,3.2),'olive',armour)
        for y in [-33,-31,-29]:box('Engine service latch',(x+a*3.6,y,0),(.1,.25,1.2),'steel',machines,.02)
    for j in range(5):
        ob=box('Engine caution stripe',(x-2.3+j*1.05,-35.4,3.65),(.38,1.0,.03),'yellow',armour,.005);ob.rotation_euler.z=-.4
    g.socket('ENGINE_'+str(s),(x,-39.6,0),lod,'engine')
    for y in [-24,25]:
        tube('RCS nozzle',(s*10.5,y,-2),(s*11.2,y,-2),.38,'graphite',systems,end=.48)
        g.socket('THRUSTER_'+str(s)+'_'+str(y),(s*11.2,y,-2),lod,'thruster')

# Import a deliberately selected reusable kit, reduce dense source tessellation once.
inspection=json.loads((ROOT/'builds/hybrid-review/source-inspection.json').read_text())
kit={entry['name']:entry for entry in inspection['kitbash']};kit_cache={};used=[]
def kitpart(name,pos,size,rotation=(0,0,0),role='steel'):
    if name not in kit_cache:
        obs=hybrid.import_model(ROOT/kit[name]['path']);object_names=[o.name for o in obs];meshobs=[o for o in obs if o.type=='MESH']
        bpy.ops.object.select_all(action='DESELECT')
        for o in meshobs:o.select_set(True)
        bpy.context.view_layer.objects.active=meshobs[0]
        if len(meshobs)>1:bpy.ops.object.join()
        ob=bpy.context.object;bpy.context.view_layer.update();matrix=ob.matrix_world.copy();ob.data.transform(matrix);ob.matrix_world=Matrix.Identity(4)
        lo,hi=hybrid.bounds([ob]);centre=(lo+hi)*.5;extent=max(hi-lo)
        ob.data.transform(Matrix.Scale(1/extent,4)@Matrix.Translation(-centre))
        ob.data.calc_loop_triangles();count=len(ob.data.loop_triangles)
        if count>1800:
            dec=ob.modifiers.new('Curated source tessellation reduction','DECIMATE');dec.ratio=1800/count;bpy.ops.object.modifier_apply(modifier=dec.name)
        data=ob.data.copy();kit_cache[name]=data
        for object_name in object_names:
            o=bpy.data.objects.get(object_name)
            if o:bpy.data.objects.remove(o,do_unlink=True)
    data=kit_cache[name].copy();data.materials.clear();data.materials.append(M[role]);ob=bpy.data.objects.new('KIT_'+name,data);scene.collection.objects.link(ob);ob.parent=machines;ob.location=pos;ob.scale=(size,)*3;ob.rotation_euler=rotation;ob['source_asset']='designersoup/'+name
    used.append(name);return ob
for s in [-1,1]:
    for y in [-20,-5,16]:kitpart('engineCoverPanel',(s*8.5,y,4.12),2.3,role='graphite')
    for y in [-16,0,16]:kitpart('latticeGirders',(s*10.95,y,-2.15),4.5,(math.pi/2,0,math.pi/2),'steel')
    kitpart('wheel cover three',(s*5.5,-28,3.3),2.7,role='steel')
    kitpart('wireClampPanel',(s*8.5,-26,3.6),3.4,role='gunmetal')
    kitpart('pipeConnector',(s*8,-25,1.5),1.7,role='steel')
kitpart('bodyworkPanelOne',(0,-15,9.75),3.4,role='olive')
kitpart('wheel cover one',(0,-21,7.1),2.2,role='steel')

# Dedicated equipment decks: mounting frames, recessed machinery, cooling and access.
for s in [-1,1]:
    for y in [-22,-9,3,16,26]:
        x=s*5.85
        box('Service deck well',(x,y,3.55),(1.7,3.7,.15),'graphite',machines,.025)
        for dy in [-1.65,1.65]:box('Service well end frame',(x,y+dy,3.9),(1.85,.16,.35),'gunmetal',machines,.025)
        for dx in [-.75,.75]:box('Service well side frame',(x+dx,y,3.85),(.14,3.5,.30),'steel',machines,.025)
        for dy in [-1,-.45,.1,.65,1.2]:box('Condenser cooling ribs',(x,y+dy,3.76),(1.35,.10,.25),'steel',machines,.01)
    for y in [-13,8,23]:
        kitpart('squarishBodyPanel',(s*8.5,y,4.38),1.8,role='gunmetal')
    kitpart('roundedPanel',(s*2.6,-13,9.82),1.9,role='graphite')
    # Angled caution panels are deliberately local to their mounts.
    for j in range(3):
        ob=box('Bow caution paint',(s*(7.2+j*.45),28,3.45),(.20,1.3,.025),'yellow',armour,.004);ob.rotation_euler.z=s*.5
    # Small search lamps under the leading armour lip.
    for y in [23,28]:box('Hull approach lamp',(s*9,y,-2.55),(.2,.7,.14),'amber',systems,.02)
    # Forward optical array gives the blunt bow a readable functional face.
    for x in [s*2.1,s*3.8]:
        box('Bow sensor bezel',(x,36.04,.1),(1.2,.15,1.2),'graphite',systems,.04)
        box('Bow sensor lens',(x,36.15,.1),(.85,.05,.78),'glass',systems,.03)
        box('Bow running light',(x,36.2,.5),(.65,.04,.10),'amber',systems,.01)
for y in [-7,-3,1]:
    for s in [-1,1]:kitpart('scifiFloorTileBig',(s*2.3,y,4.1),2.5,role='gunmetal')

# Normalize the complete graphical envelope uniformly, including imported machinery.
bpy.context.view_layer.update();low,high=hybrid.bounds([o for o in lod.children_recursive if o.type=='MESH'])
scale.scale*=80/(high.y-low.y);bpy.context.view_layer.update()
# Structural collision blocks are separate and excluded from beauty rendering.
col=g.collection('FD_COLLISIONS')
for n,c,s in [('Core',(0,3,0),(17,62,8)),('Bridge',(0,-14,6),(10,18,8)),('Engines',(0,-32,0),(18,14,7))]:
    ob=g.box('COLLISION_'+n,c,s,parent=root,col=col);ob.hide_render=True;ob.hide_set(True)
g.socket('DOCKING_PORT',(0,-1,-5),lod,'docking');g.socket('CAMERA_ANCHOR',(0,-10,7),lod,'camera')
root['kitbash_parts']=json.dumps(sorted(set(used)))
root['construction']='Original reference-led structure and armour; selected designersoup mechanical details'
for image in bpy.data.images:
    if image.source=='FILE':image.pack()

# Studio review: physically lit model, no flat lighting or baked presentation light.
scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=True
from fractured_dominion_asset_builder.baking import cuda_device
scene.cycles.device='GPU' if cuda_device() else 'CPU'
world=bpy.data.worlds.new('Sentinel neutral studio');world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.035,.045,.065,1);world.node_tree.nodes['Background'].inputs[1].default_value=.45;scene.world=world
for n,p,power,size,colour in [('Key',(-45,10,65),95000,22,(1,.89,.72)),('Cool fill',(50,20,20),36000,50,(.62,.76,1)),('Rim',(-5,-60,32),90000,20,(.68,.82,1))]:
    data=bpy.data.lights.new(n,'AREA');data.energy=power;data.shape='DISK';data.size=size;data.color=colour;ob=bpy.data.objects.new(n,data);scene.collection.objects.link(ob);ob.location=p;ob.rotation_euler=(Vector((0,0,0))-ob.location).to_track_quat('-Z','Y').to_euler()
cam=bpy.data.objects.new('Review camera',bpy.data.cameras.new('Review camera'));scene.collection.objects.link(cam);scene.camera=cam;cam.data.type='ORTHO';cam.data.clip_end=1000
scene.view_settings.view_transform='AgX';scene.render.resolution_percentage=100
def render(name,direction,centre=(0,-1,1),span=94,width=1440,height=960):
    cam.location=Vector(centre)+Vector(direction).normalized()*150;cam.rotation_euler=exporting.look_rotation(Vector(centre)-cam.location,Vector((0,1,0)) if abs(direction[2])>.99 and direction[0]==direction[1]==0 else Vector((0,0,1)))
    cam.data.ortho_scale=span;scene.render.resolution_x=width;scene.render.resolution_y=height;scene.render.filepath=str(REVIEW/(name+'.png'));bpy.ops.render.render(write_still=True)
render('three-quarter',(1,1.5,1.1))
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/(root.name+'.blend')))
if '--draft' not in args:
    for name,vec in [('front',(0,1,0)),('rear',(0,-1,0)),('left',(-1,0,0)),('right',(1,0,0)),('top',(0,0,1)),('bottom',(0,0,-1))]:render(name,vec,span=92,width=1280,height=1000)
    render('turret-detail',(1,1.5,1.4),(0,10,4),24,1200,900)
    render('engine-detail',(1,-1.8,1), (0,-32,0),31,1200,900)
    render('armour-detail',(1,1,1.2),(8,0,3),25,1200,900)
    meta=exporting.export_asset(root,OUT,{k:v for k,v in M.items()},root['reference'],ratios=(1,.6,.35,.18))
    meta.update(construction=root['construction'],kitbash_parts=sorted(set(used)),creative_approval=False,texture_library='assets/production/material_library',limitations=['Side elevation is interpreted; supplied views disagree on engine arrangement.','Not a finished or approved asset.','No MMO capacity claim.'])
    (OUT/'metadata.json').write_text(json.dumps(meta,indent=2))
    shutil.copyfile(ROOT/'assets/reference_artwork/sentinel/supplied-top.webp',OUT/'reference-top.webp')
print('SENTINEL_HYBRID_REVIEW_READY',str(OUT),flush=True)
