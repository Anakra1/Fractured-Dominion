"""Publish the owner's assembled 200x station, preserving its editable source.
Blender -b --python this_file. Authoring source is read, never overwritten.
"""
import bpy,bmesh,json,math,hashlib,shutil,numpy as np
from pathlib import Path
from mathutils import Matrix,Vector
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'assets/stations/TCD/AsterAnchorage_R04'
SOURCE=Path('G:/Codex/Station-Armed/output/station_armed_200x.blend')
OUT.mkdir(parents=True,exist_ok=True); (OUT/'textures').mkdir(exist_ok=True)
shutil.copy2(SOURCE,OUT/'TCD_AsterAnchorage_R04.blend')
bpy.ops.wm.open_mainfile(filepath=str(SOURCE)); scene=bpy.context.scene
scene.unit_settings.scale_length=1
bpy.context.view_layer.update(); graph=bpy.context.evaluated_depsgraph_get()

def empty(name,parent=None):
    ob=bpy.data.objects.new(name,None); scene.collection.objects.link(ob); ob.parent=parent; return ob
root=empty('TCD_AsterAnchorage_R04'); scale=empty('AssetScale',root); scale.scale=(100,)*3

# Portable PBR replacements for the station's Blender-only object projections.
roles={'FD_Gunmetal':('gunmetal',(.24,.28,.32),.9,.35),
 'FD_Grey_Steel':('steel',(.48,.52,.56),.9,.30),
 'FD_Graphite':('graphite',(.16,.19,.22),.9,.43),
 'FD_TCD_Olive':('olive',(.19,.23,.125),.32,.43),
 'FD_Recess':('graphite',(.025,.033,.042),.7,.52),
 'FD_Machined':('steel',(.38,.42,.46),.95,.24),
 'FD_Window_Unlit':('graphite',(.025,.055,.075),.38,.16),
 'FD_Window_Occupied':('emissive',(.12,.14,.15),.18,.25)}
portable={}
def portable_material(mat):
    if mat is None: raise ValueError('Unassigned station material')
    if mat.name.startswith('FDW_'): return mat
    if mat in portable: return portable[mat]
    p=mat.node_tree.nodes.get('Principled BSDF') if mat.use_nodes else None
    values=next((v for k,v in roles.items() if mat.name.startswith(k)),None)
    color=values[1] if values else tuple(p.inputs['Base Color'].default_value)[:3] if p else (.15,.17,.19)
    metal=values[2] if values else p.inputs['Metallic'].default_value if p else .7
    rough=values[3] if values else p.inputs['Roughness'].default_value if p else .45
    m=bpy.data.materials.new('R04_'+mat.name); m.use_nodes=True; n,l=m.node_tree.nodes,m.node_tree.links; bs=n.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=(*color,1);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=rough
    if p:
        ec=p.inputs.get('Emission Color'); es=p.inputs.get('Emission Strength')
        if ec and es:bs.inputs['Emission Color'].default_value=ec.default_value;bs.inputs['Emission Strength'].default_value=es.default_value
    # Retain subdued room glow and dark reflective glass, no new ring light band.
    if 'Window_Occupied' in mat.name:
        bs.inputs['Emission Color'].default_value=(.65,.48,.30,1); bs.inputs['Emission Strength'].default_value=.65
    if values and not 'Window' in mat.name and not 'Recess' in mat.name:
        source=ROOT/'assets/textures/sources/ambientCG-Metal037'
        base=bpy.data.images.load(str(source/'Metal037_1K-PNG_Color.png'),check_existing=True)
        a=np.empty(len(base.pixels),dtype=np.float32);base.pixels.foreach_get(a); a=a.reshape((-1,4))
        variation=a[:,:3].mean(axis=1);a[:,:3]=np.array(color)[None,:]*(.78+.27*variation[:,None]);a[:,3]=1
        im=bpy.data.images.new(m.name+'_basecolor',width=base.size[0],height=base.size[1]);im.pixels.foreach_set(a.ravel())
        im.filepath_raw=str(OUT/'textures'/(m.name+'_basecolor.png'));im.file_format='PNG';im.save();im.pack()
        tex=n.new('ShaderNodeTexImage');tex.image=im;l.new(tex.outputs[0],bs.inputs['Base Color'])
        for suffix,socket in [('Roughness','Roughness'),('NormalGL','Normal')]:
            im=bpy.data.images.load(str(source/('Metal037_1K-PNG_'+suffix+'.png')),check_existing=True);im.colorspace_settings.name='Non-Color';im.pack()
            tex=n.new('ShaderNodeTexImage');tex.image=im
            if suffix=='NormalGL':
                normal=n.new('ShaderNodeNormalMap');normal.inputs['Strength'].default_value=.15;l.new(tex.outputs[0],normal.inputs['Color']);l.new(normal.outputs[0],bs.inputs[socket])
            else:l.new(tex.outputs[0],bs.inputs[socket])
    portable[mat]=m;return m

def scenery(ob):
    while ob:
        if ob.name.startswith(('Planet','Moon','Asteroid','Patrol')) or '_Reference' in ob.name:return True
        ob=ob.parent
    return False
originals=[o for o in scene.objects if o.type=='MESH' and not o.hide_render and not scenery(o)]
static=[o for o in originals if not o.name.startswith('StationWeapon_')]
weapons=[o for o in scene.objects if o.name.startswith('StationWeapon_')]
print('R04_SOURCE',len(static),'static parts',len(weapons),'weapon nodes',flush=True)
verts=[]; faces=[]; indices=[]; uv_values=[]; normal_values=[]; mats=[]
for i,ob in enumerate(static):
    mesh=bpy.data.meshes.new_from_object(ob.evaluated_get(graph),preserve_all_data_layers=True,depsgraph=graph)
    mesh.transform(ob.matrix_world);mesh.update();mesh.calc_loop_triangles();uv=mesh.uv_layers.active
    local=[]
    for slot in ob.material_slots:
        mat=portable_material(slot.material)
        if mat not in mats:mats.append(mat)
        local.append(mats.index(mat))
    off=len(verts);verts.extend(tuple(v.co) for v in mesh.vertices)
    for tri in mesh.loop_triangles:
        faces.append(tuple(off+k for k in tri.vertices));indices.append(local[tri.material_index])
        axes=sorted(range(3),key=lambda a:abs(tri.normal[a]))[:2]
        for li in tri.loops:
            v=mesh.vertices[mesh.loops[li].vertex_index].co
            uv_values.append(tuple(uv.data[li].uv) if uv else (v[axes[0]]*.00325,v[axes[1]]*.00325))
            normal_values.append(tuple(mesh.corner_normals[li].vector))
    bpy.data.meshes.remove(mesh)
data=bpy.data.meshes.new('R04_Static');data.from_pydata(verts,[],faces);data.update()
for mat in mats:data.materials.append(mat)
data.polygons.foreach_set('material_index',indices)
uv=data.uv_layers.new(name='UVMap');uv.data.foreach_set('uv',np.asarray(uv_values,dtype=np.float32).ravel())
data.normals_split_custom_set(normal_values)

def decimate(me,ratio,name):
    if ratio==1:return me
    ob=bpy.data.objects.new('TEMP_Decimate',me.copy());scene.collection.objects.link(ob)
    bpy.context.view_layer.objects.active=ob
    mod=ob.modifiers.new('Distance_Simplification','DECIMATE');mod.ratio=ratio
    bpy.ops.object.modifier_apply(modifier=mod.name);result=ob.data;result.name=name
    bpy.data.objects.remove(ob,do_unlink=True);return result

counts=[]; sockets=[]
for level,ratio in enumerate((1,.40,.10)):
    lod=empty('LOD'+str(level),scale)
    mesh=decimate(data,ratio,'R04_Static_LOD'+str(level))
    body=bpy.data.objects.new('Station_StaticStructure_LOD'+str(level),mesh);scene.collection.objects.link(body);body.parent=lod
    mapping={};cache={};level_count=len(mesh.loop_triangles) if mesh.loop_triangles else sum(len(p.vertices)-2 for p in mesh.polygons)
    pending=set(weapons)
    while pending:
        for ob in list(pending):
            if ob.parent in pending:continue
            parent=mapping.get(ob.parent,lod)
            if ob.type=='MESH':
                key=ob.data.as_pointer()
                if key not in cache:cache[key]=decimate(ob.data,ratio,ob.data.name+'_LOD'+str(level))
                dup=bpy.data.objects.new(ob.name+'__L'+str(level),cache[key]);scene.collection.objects.link(dup);dup.parent=parent
                for j,slot in enumerate(ob.material_slots):
                    dup.material_slots[j].link='OBJECT';dup.material_slots[j].material=portable_material(slot.material)
                level_count+=sum(len(p.vertices)-2 for p in cache[key].polygons)
            else:dup=empty(ob.name+'__L'+str(level),parent)
            dup.matrix_local=ob.parent.matrix_world.inverted()@ob.matrix_world if ob.parent in mapping else ob.matrix_world
            mapping[ob]=dup;pending.remove(ob)
    # Authoring bay positions x=27 at the mouth, z=-12.2. 3000 scene units
    # per original authoring unit = 200x *100 metres *0.15 presentation.
    for i,angle in enumerate((285,335)):
        a=math.radians(angle)
        def point(radial,z):return (radial*math.cos(a)*200,radial*math.sin(a)*200,z*200)
        for tag,radial in [('THRESHOLD',75),('APPROACH',75+400/3000),('BERTH',75-600/3000)]:
            marker=empty(f'INTERNAL_DOCK_{i:02d}_{tag}__L{level}',lod);marker.location=point(radial,-12.2)
        for j in (-1,1):
            marker=empty(f'LIGHT_BAY_{i:02d}_{j}__L{level}',lod)
            marker.location=((75*math.cos(a)-j*3*math.sin(a))*200,(75*math.sin(a)+j*3*math.cos(a))*200,-9*200)
    for i in range(16):
        a=math.tau*i/16;marker=empty(f'NAV_BEACON_{i:02d}__L{level}',lod);marker.location=(53*math.cos(a)*200,53*math.sin(a)*200,4*200)
    counts.append(level_count);print('R04_LOD',level,level_count,flush=True)

proxies=empty('COLLISIONS',root)
for k in range(24):
    a=math.tau*k/24;bm=bmesh.new();bmesh.ops.create_cube(bm,size=1)
    me=bpy.data.meshes.new('Collision_Ring');bm.to_mesh(me);bm.free()
    ob=bpy.data.objects.new('COLLISION_RING_%02d'%k,me);scene.collection.objects.link(ob);ob.parent=proxies
    ob.location=(48*math.cos(a)*20000,48*math.sin(a)*20000,0);ob.rotation_euler.z=a
    ob.scale=(6*20000,10*20000,7*20000)
bpy.ops.object.select_all(action='DESELECT')
for ob in [root]+list(root.children_recursive):ob.select_set(True)
path=OUT/'TCD_AsterAnchorage_R04.glb'
bpy.ops.export_scene.gltf(filepath=str(path),export_format='GLB',use_selection=True,use_active_scene=True,export_apply=True,export_tangents=True)
# Keep socket names identical between export and gameplay for LOD0; other LOD
# suffixes remain to avoid Godot renaming them unpredictably.
import struct
raw=path.read_bytes();n=struct.unpack_from('<I',raw,12)[0];doc=json.loads(raw[20:20+n])
for node in doc.get('nodes',[]):
    if node.get('name','').endswith('__L0'):node['name']=node['name'][:-4]
payload=json.dumps(doc,separators=(',',':')).encode();payload+=b' '*((-len(payload))%4)
tail=raw[20+n:];path.write_bytes(struct.pack('<III',0x46546c67,2,20+len(payload)+len(tail))+struct.pack('<II',len(payload),0x4e4f534a)+payload+tail)
meta={'id':'TCD_AsterAnchorage_R04','nominal_outer_diameter_metres':2120000,'author_requested_multiplier':200,
      'metres_per_original_authoring_unit':20000,'game_visual_scale':.15,'lod_triangles':counts,
      'source':'TCD_AsterAnchorage_R04.blend','authoring_source':str(SOURCE),'static_parts':len(static),'railguns':10,'point_defence':42,
      'sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'layout_version':4,
      'collision_scope':'Hidden authoring proxies; existing gameplay has no general physical collision avoidance.',
      'docking_scope':'Two huge hangars; playable berths just inside their entrances. Ship stats and size unchanged.'}
(OUT/'metadata.json').write_text(json.dumps(meta,indent=2))
shutil.copy2(Path('G:/Codex/Station-Weapons/detailed_reconstruction/CREDITS.txt'),OUT/'CREDITS.txt')
dest=ROOT/'src/Client/assets/stations/TCD/AsterAnchorage_R04';dest.mkdir(parents=True,exist_ok=True)
for name in (path.name,'metadata.json','CREDITS.txt'):shutil.copy2(OUT/name,dest/name)
print('R04_EXPORT_PASS',json.dumps(meta),flush=True)
