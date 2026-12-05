"""Repack edited faction textures, export, and render a consistent review set."""
import bpy,json,sys
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parent))
from fleet_catalog import ROOT,fleet
from material_generator import generate_maps,role_colour

generate_maps(force=True)
def reload_maps(faction):
    for image in bpy.data.images:
        filename=Path(image.filepath).name
        path=ROOT/'assets/textures/faction_library'/faction/filename
        if not path.is_file():continue
        if image.packed_file:image.unpack(method='REMOVE')
        image.filepath=str(path);image.reload();image.pack()
    for material in bpy.data.materials:
        role=material.name.split('_')[-1].lower()
        if role in ('hull','paint','dark','steel','markings'):material.diffuse_color=tuple(role_colour(faction,role))+(1,)
def export(path,objects):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:obj.hide_viewport=False;obj.select_set(True)
    bpy.ops.export_scene.gltf(filepath=str(path),export_format='GLB',use_selection=True,export_apply=True,export_extras=True,export_tangents=True,export_animations=False,export_cameras=False,export_lights=False,export_yup=True)

for spec in fleet():
    folder=ROOT/'assets/ships'/spec['faction']/spec['name'];blend=folder/(spec['id']+'.blend')
    if not blend.exists():continue
    bpy.ops.wm.open_mainfile(filepath=str(blend));bpy.context.preferences.filepaths.save_version=0
    reload_maps(spec['faction']);root=bpy.data.objects[spec['id']]
    export(folder/(spec['id']+'.glb'),[root]+list(root.children_recursive))
    for child in bpy.data.objects['AssetScale'].children:
        if child.name in ('LOD1','LOD2','COLLISIONS'):child.hide_viewport=True
    scene=bpy.context.scene;length=spec['length_m'];camera=scene.camera
    preview=ROOT/'assets/previews'/spec['id']
    positions={'perspective':(1.1,1.3,.85),'rear':(-1,-1.4,.65),'front':(0,2,.1),'side':(2,0,.05),'top':(0,0,2)}
    for view,position in positions.items():
        camera.data.ortho_scale=length*(1.6 if view=='top' else 1.35)
        camera.location=Vector(position)*length;camera.rotation_euler=(-camera.location).to_track_quat('-Z','Y').to_euler()
        scene.render.filepath=str(preview/(view+'.png'));bpy.ops.render.render(write_still=True)
    # A true geometry silhouette, rather than thresholding the shaded render.
    camera.location=Vector(positions['perspective'])*length;camera.rotation_euler=(-camera.location).to_track_quat('-Z','Y').to_euler()
    original_engine=scene.render.engine;scene.render.engine='BLENDER_WORKBENCH'
    shading=scene.display.shading;shading.light='FLAT';shading.color_type='SINGLE';shading.single_color=(0,0,0)
    shading.show_shadows=False;shading.show_cavity=False;shading.show_specular_highlight=False
    camera.data.ortho_scale=length*1.35
    scene.render.film_transparent=True;scene.render.filepath=str(preview/'silhouette.png');bpy.ops.render.render(write_still=True)
    scene.render.engine=original_engine;scene.render.film_transparent=False
    bpy.ops.wm.save_as_mainfile(filepath=str(blend))
    print('SURFACES_REVIEWED '+spec['id'],flush=True)

registry=json.loads((ROOT/'assets/components/registry.json').read_text())
for entry in registry['components']:
    blend=ROOT/entry['blend'];bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(str(blend),link=False) as (source,target):target.collections=source.collections
    for collection in target.collections:bpy.context.scene.collection.children.link(collection)
    reload_maps(entry['id'].split('_')[0]);export(ROOT/entry['glb'],list(bpy.context.scene.objects))
    bpy.data.libraries.write(str(blend),set(target.collections),fake_user=True,compress=True)
print('SURFACE_REFRESH_PASS',flush=True)
