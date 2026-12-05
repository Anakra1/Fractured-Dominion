"""Render actual imported candidates and a kitbash contact sheet before selecting a base."""
import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2];sys.path.insert(0,str(ROOT/'tools/blender/extensions'))
from fractured_dominion_asset_builder import hybrid,geometry as g
OUT=ROOT/'builds/hybrid-review';OUT.mkdir(parents=True,exist_ok=True)
scene=bpy.context.scene
def reset():
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def studio(centre,extent,width=1280,height=800):
    scene.render.engine='CYCLES';scene.cycles.samples=16;scene.cycles.use_denoising=True
    from fractured_dominion_asset_builder.baking import cuda_device
    scene.cycles.device='GPU' if cuda_device() else 'CPU'
    scene.render.resolution_x=width;scene.render.resolution_y=height;scene.render.resolution_percentage=100
    world=bpy.data.worlds.new('Neutral inspection');world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.08,.10,.14,1);world.node_tree.nodes['Background'].inputs[1].default_value=.35;scene.world=world
    for name,direction,power,size in [('Key',(1,1,1.6),7,.85),('Rim',(-1,-.7,1),5,.6),('Fill',(.2,-1,.4),2,1)]:
        light=bpy.data.lights.new(name,'AREA');light.energy=extent*extent*power;light.shape='DISK';light.size=extent*size
        ob=bpy.data.objects.new(name,light);scene.collection.objects.link(ob);ob.location=centre+Vector(direction)*extent;ob.rotation_euler=(centre-ob.location).to_track_quat('-Z','Y').to_euler()
    cam=bpy.data.objects.new('Inspection camera',bpy.data.cameras.new('Inspection camera'));scene.collection.objects.link(cam);cam.location=centre+Vector((1.3,1.6,1))*extent;cam.rotation_euler=(centre-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=extent*1.3;cam.data.clip_end=extent*10;scene.camera=cam
    scene.view_settings.view_transform='AgX'
def render(path):scene.render.filepath=str(path);bpy.ops.render.render(write_still=True)
manifest=json.loads((ROOT/'assets/source_models/acquisition_manifest.json').read_text());reports=[]
for entry in manifest['assets']:
    if entry.get('format')!='GLB' or entry['download_status']!='verified':continue
    reset();root=g.empty(entry['id'])
    try:objects=hybrid.import_model(ROOT/entry['local_path'],root)
    except Exception as error:
        entry.update(import_status='failed',import_error=str(error),quality='unusable in current Blender importer');reports.append(entry);continue
    source_stats=hybrid.inspect(objects);hybrid.centre_and_scale(root,objects)
    root.rotation_euler.z=math.pi;lo,hi=hybrid.bounds(objects);studio((lo+hi)*.5,max(hi-lo))
    if not (OUT/(entry['id']+'.png')).exists():render(OUT/(entry['id']+'.png'))
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/(entry['id']+'.blend')),copy=True)
    entry.update(import_status='imported_in_blender',geometry=source_stats,preview=str((OUT/(entry['id']+'.png')).relative_to(ROOT)));reports.append(entry)
reset();kit=[];neutral=bpy.data.materials.new('Kit inspection steel');neutral.diffuse_color=(.24,.28,.31,1);neutral.use_nodes=True;bs=neutral.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(.24,.28,.31,1);bs.inputs['Metallic'].default_value=.75;bs.inputs['Roughness'].default_value=.4
for i,path in enumerate(sorted((ROOT/'assets/source_models/kitbash/designersoup').rglob('*.fbx'))):
    root=g.empty('KIT_'+path.stem);objects=hybrid.import_model(path,root);lo,hi=hybrid.bounds(objects);axis=max(range(3),key=lambda a:(hi-lo)[a]);hybrid.centre_and_scale(root,objects,9,axis)
    root.location=((i%7)*14,(i//7)*14,0)
    for ob in objects:
        if ob.type=='MESH':ob.data.materials.clear();ob.data.materials.append(neutral)
    kit.append(dict(name=path.stem,path=str(path.relative_to(ROOT)),**hybrid.inspect(objects)))
lo,hi=hybrid.bounds([o for o in bpy.data.objects if o.type=='MESH']);studio((lo+hi)*.5,max(hi-lo),1800,1500);scene.camera.location=(lo+hi)*.5+Vector((0,-.45,1.8))*max(hi-lo);scene.camera.rotation_euler=(((lo+hi)*.5)-scene.camera.location).to_track_quat('-Z','Y').to_euler();scene.camera.data.ortho_scale=max(hi-lo)*1.22
render(OUT/'designersoup-contact.png');bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'assets/source_models/kitbash/designersoup_inspection.blend'),copy=True)
(OUT/'source-inspection.json').write_text(json.dumps(dict(assets=reports,kitbash=kit),indent=2));(ROOT/'assets/source_models/acquisition_manifest.json').write_text(json.dumps(manifest,indent=2));print('HYBRID_SOURCE_REVIEW_PASS',len(reports),'hulls',len(kit),'mechanical parts',flush=True)
