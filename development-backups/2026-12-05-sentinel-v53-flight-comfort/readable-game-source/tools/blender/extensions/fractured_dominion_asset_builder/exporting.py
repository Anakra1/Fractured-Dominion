"""Editable source and isolated, baked, LOD game exports. Never edits game stats."""
import bpy,bmesh,json,hashlib
from pathlib import Path
from mathutils import Vector
from . import geometry as g

def descendants(root):return [root]+list(root.children_recursive)
def triangle_count(objects):
    total=0
    for ob in objects:
        if ob.type=='MESH':ob.data.calc_loop_triangles();total+=len(ob.data.loop_triangles)
    return total

def generate_lods(root,ratios=(1,.45,.14)):
    """Make evaluated export variants; preserve hierarchy and independent turrets."""
    source=next((x for x in root.children_recursive if x.name=='LOD0'),None)
    if source is None:raise ValueError('Asset must contain an editable LOD0 root')
    col=g.collection('FD_EXPORT_TEMP');copy_root=g.empty('FD_EXPORT_'+root.name,col=col)
    source_scale=source.parent;scale=g.empty('FD_EXPORT_AssetScale',copy_root,col=col);scale.matrix_world=source_scale.matrix_world.copy()
    originals=[o for o in source.children_recursive if not o.get('fd_cutter')]
    bpy.context.view_layer.update();graph=bpy.context.evaluated_depsgraph_get()
    matrices={ob:ob.matrix_world.copy() for ob in originals}
    snapshots={ob:bpy.data.meshes.new_from_object(ob.evaluated_get(graph),preserve_all_data_layers=True,depsgraph=graph) for ob in originals if ob.type in {'MESH','CURVE','FONT'}}
    levels=[];counts=[]
    for level,ratio in enumerate(ratios):
        lod=g.empty('FD_EXPORT_LOD'+str(level),scale,col=col);lod.matrix_local=source.matrix_local.copy();mapping={source:lod}
        for ob in originals:
            parent=mapping.get(ob.parent,lod);name='FD_EXPORT_'+ob.name.replace('_LOD0','_LOD'+str(level))+'__L'+str(level)
            if ob in snapshots:
                dup=bpy.data.objects.new(name,snapshots[ob].copy());col.objects.link(dup);dup.parent=parent;dup.matrix_local=ob.matrix_local.copy()
            else:
                dup=g.empty(name,parent,col=col);dup.matrix_local=ob.matrix_local.copy()
                for key in ob.keys():dup[key]=ob[key]
            mapping[ob]=dup
        bpy.context.view_layer.update()
        batches={}
        for ob in lod.children_recursive:
            if ob.type!='MESH':continue
            ancestor=ob.parent;moving=None
            while ancestor and ancestor!=lod:
                if 'TurretYaw' in ancestor.name or 'TurretPitch' in ancestor.name:moving=ancestor;break
                ancestor=ancestor.parent
            batches.setdefault(moving or lod,[]).append(ob)
        for parent,objects in batches.items():
            bpy.ops.object.select_all(action='DESELECT')
            for ob in objects:ob.select_set(True)
            bpy.context.view_layer.objects.active=objects[0]
            if len(objects)>1:bpy.ops.object.join()
            joined=bpy.context.object;matrix=joined.matrix_world.copy();joined.parent=parent;joined.matrix_parent_inverse=parent.matrix_world.inverted();joined.matrix_basis=matrix
            joined.name='FD_EXPORT_'+('StaticStructure' if parent==lod else parent.name.removeprefix('FD_EXPORT_'))+'_LOD'+str(level)
            if ratio<1:
                mod=joined.modifiers.new('FD / distance simplification','DECIMATE');mod.ratio=ratio;bpy.ops.object.modifier_apply(modifier=mod.name)
            bm=bmesh.new();bm.from_mesh(joined.data);bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.to_mesh(joined.data);bm.free()
            joined.data.validate(clean_customdata=True);joined.data.update()
        levels.append(lod);counts.append(triangle_count(lod.children_recursive))
    for data in snapshots.values():
        if data.users==0:bpy.data.meshes.remove(data)
    return col,copy_root,levels,counts

def export_asset(root,directory,baked,reference=None,ratios=(1,.45,.14),save_source=True):
    directory=Path(directory);directory.mkdir(parents=True,exist_ok=True)
    # Source retains modifiers, component hierarchy, node materials and local reference.
    for image in bpy.data.images:
        if image.source=='FILE':image.pack()
    if save_source:bpy.ops.wm.save_as_mainfile(filepath=str(directory/(root.name+'.blend')),copy=True)
    col=None;old_selection=list(bpy.context.selected_objects);old_active=bpy.context.view_layer.objects.active
    try:
        col,export_root,levels,counts=generate_lods(root,ratios)
        for ob in export_root.children_recursive:
            if ob.type!='MESH':continue
            for slot in ob.material_slots:
                role=slot.material.get('fd_material_role') if slot.material else None
                if role:
                    if role not in baked:raise ValueError('Bake material role before export: '+role)
                    slot.material=baked[role]
        # Collision authoring data is exported separately and hidden by the runtime.
        proxy_root=g.empty('COLLISIONS',export_root,col=col)
        source_proxies=[ob for ob in root.children_recursive if ob.name.startswith('COLLISION_')]
        for ob in source_proxies:
            dup=g.evaluated_meshes([ob],col,proxy_root)[0];dup.name=ob.name;dup.hide_render=False
        bpy.ops.object.select_all(action='DESELECT')
        for ob in descendants(export_root):ob.select_set(True)
        path=directory/(root.name+'.glb')
        bpy.ops.export_scene.gltf(filepath=str(path),export_format='GLB',use_selection=True,export_yup=True,export_apply=True,export_texcoords=True,export_normals=True,export_tangents=True)
        normalize_glb_names(path)
        points=[ob.matrix_world@Vector(corner) for ob in levels[0].children_recursive if ob.type=='MESH' for corner in ob.bound_box]
        lower=[min(p[i] for p in points) for i in range(3)];upper=[max(p[i] for p in points) for i in range(3)]
        meta=dict(schema_version=1,id=root.name,status='Reference-led model; creative approval pending',reference=reference,dimensions_metres=[upper[i]-lower[i] for i in range(3)],lod_triangles=counts,materials=list(baked),collision_proxies=len(source_proxies),sha256=hashlib.sha256(path.read_bytes()).hexdigest(),source=root.name+'.blend',orientation='Blender +Y forward / +Z up; glTF -Z forward / +Y up',maps='Baked base colour, metallic, roughness, tangent normal, emissive and ORM (R=1)')
        (directory/'metadata.json').write_text(json.dumps(meta,indent=2));print('FD_EXPORT_PASS',json.dumps(meta),flush=True);return meta
    finally:
        if col:
            for ob in list(col.objects):bpy.data.objects.remove(ob,do_unlink=True)
            bpy.data.collections.remove(col)
        for ob in old_selection:
            if ob.name in bpy.data.objects:ob.select_set(True)
        if old_active and old_active.name in bpy.data.objects:bpy.context.view_layer.objects.active=old_active

def render_views(root,directory,resolution=1280):
    """Six inspection views framed from actual bounds, with neutral studio light."""
    directory=Path(directory);directory.mkdir(parents=True,exist_ok=True);scene=bpy.context.scene
    points=[ob.matrix_world@Vector(c) for ob in root.children_recursive if ob.type=='MESH' and not ob.hide_render for c in ob.bound_box]
    lo=Vector([min(p[i] for p in points) for i in range(3)]);hi=Vector([max(p[i] for p in points) for i in range(3)]);centre=(lo+hi)*.5;extent=max(hi-lo)
    col=g.collection('FD_REVIEW_TEMP');data=bpy.data.cameras.new('FD_ReviewCamera');cam=bpy.data.objects.new(data.name,data);col.objects.link(cam);data.type='ORTHO';data.ortho_scale=extent*1.2;data.clip_end=extent*10;data.clip_start=.1
    original=(scene.camera,scene.world,scene.render.engine,scene.render.resolution_x,scene.render.resolution_y,scene.render.resolution_percentage,scene.render.filepath)
    old_samples=scene.cycles.samples;world=bpy.data.worlds.new('FD_NeutralReview');world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.06,.075,.095,1);world.node_tree.nodes['Background'].inputs[1].default_value=.4
    for name,vector,energy in [('Key',(-1,-1,1.4),1),('Fill',(1,-.2,.3),.3),('Rim',(0,1,1),.7)]:
        light=bpy.data.lights.new('FD_'+name,'AREA');light.energy=extent*extent*energy*3;light.shape='DISK';light.size=extent*.8
        ob=bpy.data.objects.new(light.name,light);col.objects.link(ob);ob.location=centre+Vector(vector)*extent;ob.rotation_euler=(centre-ob.location).to_track_quat('-Z','Y').to_euler()
    try:
        scene.camera=cam;scene.world=world;scene.render.engine='CYCLES';scene.cycles.samples=16
        scene.render.resolution_x=resolution;scene.render.resolution_y=resolution;scene.render.resolution_percentage=100
        for name,vector,up in [('front',(0,1,0),'Z'),('rear',(0,-1,0),'Z'),('side',(1,0,0),'Z'),('top',(0,0,1),'Y'),('bottom',(0,0,-1),'Y'),('three-quarter',(1,1.35,.65),'Z')]:
            cam.location=centre+Vector(vector)*extent*2;cam.rotation_euler=look_rotation(centre-cam.location,Vector((0,0,1)) if up=='Z' else Vector((0,1,0)));scene.render.filepath=str(directory/(name+'.png'));bpy.ops.render.render(write_still=True)
    finally:
        scene.camera,scene.world,scene.render.engine,scene.render.resolution_x,scene.render.resolution_y,scene.render.resolution_percentage,scene.render.filepath=original;scene.cycles.samples=old_samples
        for ob in list(col.objects):bpy.data.objects.remove(ob,do_unlink=True)
        bpy.data.collections.remove(col);bpy.data.worlds.remove(world)


def look_rotation(direction,up):
    from mathutils import Matrix
    forward=direction.normalized();right=forward.cross(up).normalized();vertical=right.cross(forward)
    return Matrix((right,vertical,-forward)).transposed().to_euler()

def normalize_glb_names(path):
    import struct,re
    data=path.read_bytes();length,kind=struct.unpack_from('<II',data,12)
    doc=json.loads(data[20:20+length])
    for node in doc.get('nodes',[]):
        if node.get('name','').startswith('FD_EXPORT_'):
            node['name']=re.sub(r'__L[0-9]+$', '', node['name'][10:])
    payload=json.dumps(doc,separators=(',',':')).encode();payload+=b' '*((-len(payload))%4)
    tail=data[20+length:];total=20+len(payload)+len(tail)
    path.write_bytes(struct.pack('<III',0x46546c67,2,total)+struct.pack('<II',len(payload),kind)+payload+tail)
