"""Focused QA correction: uncropped top elevations and unlit black silhouettes."""
import bpy,sys,argparse
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).resolve().parent))
from fleet_catalog import ROOT,fleet
parser=argparse.ArgumentParser();parser.add_argument('--ships',default='all')
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
for spec in [s for s in fleet() if args.ships=='all' or s['id'] in args.ships.split(',')]:
    blend=ROOT/'assets/ships'/spec['faction']/spec['name']/(spec['id']+'.blend')
    bpy.ops.wm.open_mainfile(filepath=str(blend));bpy.context.preferences.filepaths.save_version=0
    scene=bpy.context.scene;camera=scene.camera;length=spec['length_m'];folder=ROOT/'assets/previews'/spec['id']
    camera.location=(0,0,length*2);camera.rotation_euler=(-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.ortho_scale=length*1.6
    scene.render.filepath=str(folder/'top.png');bpy.ops.render.render(write_still=True)
    original_engine=scene.render.engine;scene.render.engine='BLENDER_WORKBENCH'
    shading=scene.display.shading;shading.light='FLAT';shading.color_type='SINGLE';shading.single_color=(0,0,0)
    shading.show_shadows=False;shading.show_cavity=False;shading.show_specular_highlight=False
    camera.location=Vector((1.1,1.3,.85))*length;camera.rotation_euler=(-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.ortho_scale=length*1.35
    scene.render.film_transparent=True;scene.render.filepath=str(folder/'silhouette.png');bpy.ops.render.render(write_still=True)
    scene.render.engine=original_engine;scene.render.film_transparent=False;bpy.ops.wm.save_as_mainfile(filepath=str(blend));print('VIEWS_PASS '+spec['id'],flush=True)
