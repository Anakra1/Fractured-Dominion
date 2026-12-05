"""Adapt the supplied v53 export to the existing game asset contract; never edit its source."""
import bpy, math, json, hashlib, shutil
from pathlib import Path
from mathutils import Vector, Matrix

ROOT = Path(__file__).resolve().parents[2]
SUPPLIED = Path(r'G:\Codex\FracturedDominion-CommandCentre\workspace')
SOURCE = SUPPLIED / 'sentinel-v53.glb'
OUT = ROOT / 'assets/production/TCD_Sentinel_SC741_v53'
OUT.mkdir(parents=True, exist_ok=True)
source_hash = hashlib.sha256(SOURCE.read_bytes()).hexdigest()
shutil.copy2(SUPPLIED/'Sentinel_SC741_SquaredSmallRectangle_v53.blend', OUT/'Sentinel_SC741_SquaredSmallRectangle_v53.blend')
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(SOURCE))
original = list(bpy.context.scene.objects)
original_empties = [o for o in original if o.type == 'EMPTY']
meshes = [o for o in original if o.type == 'MESH']
def points(o): return [o.matrix_world @ Vector(c) for c in o.bound_box]
def centre(o):
    pts = points(o)
    return Vector([(min(p[i] for p in pts)+max(p[i] for p in pts))/2 for i in range(3)])
pts = [p for o in meshes for p in points(o)]
lo = Vector([min(p[i] for p in pts) for i in range(3)])
hi = Vector([max(p[i] for p in pts) for i in range(3)])
scale = 80/(hi.x-lo.x)
normalise = Matrix.Scale(scale,4) @ Matrix.Rotation(math.pi/2,4,'Z') @ Matrix.Translation(-(lo+hi)/2)

def empty(name, parent=None, transform=None):
    o=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(o);o.parent=parent
    if transform is not None:o.matrix_world=transform
    return o
def keep_parent(o,parent):
    world=o.matrix_world.copy();o.parent=parent;o.matrix_world=world
def frame(pos,up):
    forward=Vector((1,0,0));up=Vector(up).normalized();right=forward.cross(up).normalized()
    return Matrix(((right.x,forward.x,up.x,pos.x),(right.y,forward.y,up.y,pos.y),(right.z,forward.z,up.z,pos.z),(0,0,0,1)))

lod0=empty('LOD0')
groups={};rigs=[]
for i in range(1,10):
    old_yaw=next(o for o in original if o.name==f'PD-{i:02} | Traverse pivot')
    old_pitch=next(o for o in original if o.name==f'PD-{i:02} | Elevation pivot')
    up=(0,-.66 if i<=3 else .66,.75) if i<=6 else (0,0,1 if i==7 else -1)
    yaw=empty(f'TurretYaw_PD{i:02}',lod0,normalise @ frame(old_yaw.matrix_world.translation,up))
    pitch=empty(f'TurretPitch_PD{i:02}',yaw,normalise @ frame(old_pitch.matrix_world.translation,up))
    rigs.append((old_yaw,old_pitch,yaw,pitch))

platform=next(o for o in meshes if o.name=='Main dorsal cannon rotating platform')
main_pos=centre(platform)
receiver=next(o for o in meshes if o.name=='Main dorsal cannon chamfered receiver')
main_yaw=empty('TurretYaw_Main',lod0,normalise @ frame(main_pos,(0,0,1)))
main_pitch=empty('TurretPitch_Main',main_yaw,normalise @ frame(centre(receiver),(0,0,1)))
barrels=[o for o in meshes if o.name.startswith('Main dorsal cannon hollow barrel')]
muzzle=max((p for o in barrels for p in points(o)),key=lambda p:p.x)
engine_centres=[centre(o) for o in meshes if o.name.startswith('Plasma chamber face')]
assert len(engine_centres)==2

for o in meshes:
    ancestors=[];p=o.parent
    while p:ancestors.append(p);p=p.parent
    target=lod0
    for old_yaw,old_pitch,yaw,pitch in rigs:
        if old_pitch in ancestors:target=pitch;break
        if old_yaw in ancestors:target=yaw;break
    if o.name.startswith('Main dorsal cannon') and not any(k in o.name for k in ['foundation','recessed bearing']):
        target=main_yaw if 'rotating platform' in o.name else main_pitch
    world=normalise @ o.matrix_world
    o.parent=target;o.matrix_world=world
    groups.setdefault(target,[]).append(o)

# Join static surfaces and each moving assembly, keeping material assignments and UVs.
for parent,parts in groups.items():
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    if len(parts)>1:bpy.ops.object.join()
    joined=bpy.context.object
    joined.name='Surface_'+parent.name
    # Bake object scale so decimation and later rig transforms remain independent.
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
for o in original_empties:
    bpy.data.objects.remove(o,do_unlink=True)

def socket(name,pos,parent=lod0):
    o=empty(name,parent);o.matrix_world.translation=normalise@Vector(pos);return o
socket('MUZZLE_00',muzzle,main_pitch)
socket('MUZZLE_01',muzzle+Vector((0,.2,0)),main_pitch)
socket('HARDPOINT_00',main_pos)
socket('HARDPOINT_01',(25,0,4.1))
for i,p in enumerate(engine_centres):socket(f'ENGINE_{i:02}',p)
socket('THRUSTER_PORT',(0,-7,0));socket('THRUSTER_STARBOARD',(0,7,0))

def descendants(o):
    for child in o.children:yield child;yield from descendants(child)
def triangles(root):
    total=0
    for o in descendants(root):
        if o.type=='MESH':o.data.calc_loop_triangles();total+=len(o.data.loop_triangles)
    return total
counts=[triangles(lod0)]
# Full-resolution hero shape retained. Lower LODs are derived only in the game copy.
for level,ratio in [(1,.48),(2,.18),(3,.055)]:
    mapping={}
    for old in [lod0,*descendants(lod0)]:
        new=old.copy()
        if old.type=='MESH':new.data=old.data.copy()
        bpy.context.collection.objects.link(new);mapping[old]=new
        new.name='LOD'+str(level) if old==lod0 else old.name+'_L'+str(level)
    for old,new in mapping.items():
        new.parent=mapping.get(old.parent);new.matrix_local=old.matrix_local.copy()
        if new.type=='MESH':
            bpy.context.view_layer.objects.active=new
            mod=new.modifiers.new('Distance simplification','DECIMATE');mod.ratio=ratio
            bpy.ops.object.modifier_apply(modifier=mod.name)
    counts.append(triangles(mapping[lod0]))

# Conservative asset-only proxies; gameplay collision remains a separate system.
for i,(pos,size) in enumerate([((0,0,0),(65,12,12)),((-34,0,0),(12,16,12)),((0,0,7),(25,10,8))]):
    bpy.ops.mesh.primitive_cube_add(size=1)
    o=bpy.context.object;o.name=f'COLLISION_{i:02}';o.matrix_world=normalise@Matrix.Translation(Vector(pos))@Matrix.Diagonal(Vector((*size,1)))

for mat in bpy.data.materials:
    # Unique names avoid the runtime's shared-material key aliasing distinct source materials.
    mat.name='SC741_v53_'+mat.name
    if 'olive' in mat.name.lower():mat.name='Sentinel_olive'
for image in bpy.data.images:
    if image.has_data:image.pack()
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'TCD_Sentinel_SC741_v53_Game.blend'))
bpy.ops.export_scene.gltf(filepath=str(OUT/'TCD_Sentinel_SC741_v53.glb'),export_format='GLB',export_yup=True,export_texcoords=True,export_normals=True,export_tangents=True,export_materials='EXPORT',export_extras=True)
report=dict(source=str(SOURCE),source_sha256=source_hash,length_m=80,dimensions_m=dict(width=(hi.y-lo.y)*scale,height=(hi.z-lo.z)*scale,length=80),triangle_counts={f'LOD{i}':n for i,n in enumerate(counts)},turret_count=10,engine_count=2,collision_proxy_count=3,source_mesh_count=len(meshes),runtime_mesh_count=sum(o.type=='MESH' for o in bpy.context.scene.objects),material_count=len(bpy.data.materials),notes=['Supplied materials preserved; no new art or material bake','Full hero mesh retained; fleet budgets require further measurement','Nine PD rigs adapted; main cannon given separate yaw/pitch pivots'])
(OUT/'metadata.json').write_text(json.dumps(report,indent=2))
assert hashlib.sha256(SOURCE.read_bytes()).hexdigest()==source_hash
print('SENTINEL_V53_PREPARED',json.dumps(report))
