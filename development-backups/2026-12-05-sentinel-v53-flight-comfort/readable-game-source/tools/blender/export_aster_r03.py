"""Batch thousands of static station parts once, preserving UVs and split normals.
The complete editable source remains untouched; only the working export is batched.
"""
import bpy,sys,json,hashlib,numpy as np
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2];sys.path.insert(0,str(ROOT/'tools/blender/extensions'))
from fractured_dominion_asset_builder import geometry as g,exporting
OUT=ROOT/'assets/stations/TCD/AsterAnchorage_R03';source=OUT/'TCD_AsterAnchorage_R03.blend'
before=hashlib.sha256(source.read_bytes()).hexdigest();bpy.ops.wm.open_mainfile(filepath=str(source))
root=bpy.data.objects['TCD_AsterAnchorage_R03'];lod=bpy.data.objects['LOD0'];bpy.context.view_layer.update();inverse=lod.matrix_world.inverted();graph=bpy.context.evaluated_depsgraph_get()
def moving(ob):
    p=ob.parent
    while p and p!=lod:
        if p.name.startswith(('TurretYaw','TurretPitch')):return True
        p=p.parent
    return False
objects=[o for o in lod.children_recursive if o.type in {'MESH','CURVE','FONT'} and not moving(o)]
vertices=[];faces=[];uvs=[];normals=[];indices=[];mats=[];offset=0
for i,ob in enumerate(objects):
    mesh=bpy.data.meshes.new_from_object(ob.evaluated_get(graph),preserve_all_data_layers=True,depsgraph=graph)
    mesh.transform(inverse@ob.matrix_world);mesh.update();mesh.calc_loop_triangles();layer=mesh.uv_layers.active
    vertices.extend(tuple(v.co) for v in mesh.vertices)
    local=[mats.index(m) if m in mats else (mats.append(m) or len(mats)-1) for m in mesh.materials]
    for tri in mesh.loop_triangles:
        faces.append(tuple(offset+v for v in tri.vertices));indices.append(local[tri.material_index])
        for li in tri.loops:
            uvs.append(tuple(layer.data[li].uv) if layer else (0,0));normals.append(tuple(mesh.corner_normals[li].vector))
    offset+=len(mesh.vertices);bpy.data.meshes.remove(mesh)
    if i%1500==0:print('STATION_BATCH',i,'/',len(objects),flush=True)
data=bpy.data.meshes.new('Station_R03_batched_static');data.from_pydata(vertices,[],faces);data.update()
for m in mats:data.materials.append(m)
data.polygons.foreach_set('material_index',indices);uv=data.uv_layers.new(name='UVMap');uv.data.foreach_set('uv',np.asarray(uvs,dtype=np.float32).ravel())
data.normals_split_custom_set(normals)
batched=bpy.data.objects.new('Station_StaticStructure',data);bpy.context.scene.collection.objects.link(batched);batched.parent=lod
for ob in objects:bpy.data.objects.remove(ob,do_unlink=True)
print('STATION_BATCH_READY',len(objects),'parts /',len(faces),'static triangles',flush=True)
M={m.get('fd_material_role'):m for m in bpy.data.materials if m.get('fd_material_role')}
meta=exporting.export_asset(root,OUT,M,'assets/artwork/pack_01/stations/TCD_aster_anchorage_concept.png',ratios=(1,.48,.18),save_source=False)
meta.update(id=root.name,status='Owner-directed station revision; artistic review pending',construction_to_metres=240,game_visual_scale=.15,nominal_outer_diameter_metres=85920,internal_docking_ports=json.loads(root['internal_docking_ports']),districts=root['districts'],original_source_sha256=root['original_source_sha256'],editable_source=source.name,source_preserved=hashlib.sha256(source.read_bytes()).hexdigest()==before,static_authoring_parts=len(objects),capacity_note='Visual districts and internal docking corridors; walkable interiors, station production jobs and berth reservations remain future systems')
assert meta['source_preserved'];(OUT/'metadata.json').write_text(json.dumps(meta,indent=2));print('ASTER_R03_EXPORT_PASS',json.dumps(meta),flush=True)
