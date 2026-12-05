"""Upgrade priority collision coverage and publish reusable, metre-scale components."""
import bpy, sys, json,argparse
from pathlib import Path
from mathutils import Vector, Matrix
sys.path.insert(0,str(Path(__file__).resolve().parent))
from fleet_catalog import ROOT, fleet
from ship_generator import Builder, apply_modifiers

parser=argparse.ArgumentParser();parser.add_argument('--ships',default='priority')
args=parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
selected=[s for s in fleet() if s['priority'] and (args.ships=='priority' or s['id'] in args.ships.split(','))]
registry=[]
registry_path=ROOT/'assets/components/registry.json'
if args.ships!='priority' and registry_path.exists():
    registry=[r for r in json.loads(registry_path.read_text())['components'] if r['id'].split('_')[0] not in {s['faction'] for s in selected}]
for spec in selected:
    folder=ROOT/'assets/ships'/spec['faction']/spec['name']
    source=folder/(spec['id']+'.blend')
    bpy.ops.wm.open_mainfile(filepath=str(source))
    bpy.context.preferences.filepaths.save_version=0
    root=bpy.data.objects[spec['id']]; scale=bpy.data.objects['AssetScale']; lod=bpy.data.objects['LOD0']
    collision=bpy.data.objects['COLLISIONS']; collision.hide_viewport=False
    for obj in list(collision.children_recursive):bpy.data.objects.remove(obj,do_unlink=True)
    builder=Builder.__new__(Builder);builder.mats={key:bpy.data.materials[spec['faction']+'_'+key.upper()] for key in ('hull','paint','dark','steel','markings','emissive')}
    inverse=scale.matrix_world.inverted()
    for group in lod.children:
        if not any(tag in group.name for tag in ('Hull','Armour','Engine_','Bridge','Cargo_','OreBay','Bastion','Fuel','MiningArmPivot','Expedition','DroneBay')):continue
        points=[inverse@o.matrix_world@Vector(c) for o in group.children_recursive if o.type=='MESH' for c in o.bound_box]
        if not points:continue
        low=Vector(tuple(min(p[i] for p in points) for i in range(3)));high=Vector(tuple(max(p[i] for p in points) for i in range(3)))
        proxy=builder.box('COLLISION_'+group.name,(low+high)*.5,high-low,'dark',parent=collision,bevel=0)
        proxy.hide_render=True;proxy['collision_proxy']=True
        apply_modifiers(proxy)
    # Export each priority ship again with the expanded convex proxy set.
    for obj in scale.children:obj.hide_viewport=False
    bpy.ops.object.select_all(action='DESELECT')
    for obj in [root]+list(root.children_recursive):obj.select_set(True)
    bpy.ops.export_scene.gltf(filepath=str(folder/(spec['id']+'.glb')),export_format='GLB',use_selection=True,export_apply=True,export_extras=True,export_tangents=True,export_animations=False,export_cameras=False,export_lights=False,export_yup=True)
    for obj in scale.children:
        if obj.name in ('LOD1','LOD2','COLLISIONS'):obj.hide_viewport=True
    bpy.ops.wm.save_as_mainfile(filepath=str(source))
    # A small first library: one of each major assembly per faction, plus industrial cargo/arms.
    if spec['id'] not in ('TCD_Sentinel','AF_Spectre','VI_Reaper','OSC_Harvester','OSC_Wayfarer'):continue
    for group in list(lod.children):
        kind=next((k for k in ('Hull','Bridge','Armour','Engine_00','Cargo_00','MiningArmPivot_00','TurretYaw_00') if k in group.name),None)
        if kind is None:continue
        component_id=spec['faction']+'_'+kind.replace('_00','')
        if any(r['id']==component_id for r in registry):continue
        points=[o.matrix_world@Vector(c) for o in group.children_recursive if o.type=='MESH' for c in o.bound_box]
        if not points:continue
        low=Vector(tuple(min(p[i] for p in points) for i in range(3)));high=Vector(tuple(max(p[i] for p in points) for i in range(3)));center=(low+high)*.5
        scene=bpy.data.scenes.new(component_id);scene.unit_settings.system='METRIC'
        collection=bpy.data.collections.new(component_id);scene.collection.children.link(collection)
        def duplicate(obj,parent=None):
            copy=obj.copy()
            if obj.type=='MESH':copy.data=obj.data.copy()
            collection.objects.link(copy);copy.parent=parent
            if parent is None:copy.matrix_world=Matrix.Translation(-center)@obj.matrix_world
            else:copy.matrix_local=obj.matrix_local.copy()
            copy.hide_viewport=False;copy.hide_render=False
            for child in obj.children:duplicate(child,copy)
            return copy
        assembly=duplicate(group);assembly.name=component_id;assembly['units']='metres';assembly['component_interface_version']=1
        mount=bpy.data.objects.new('ASSEMBLY_MOUNT',None);collection.objects.link(mount)
        mount['socket_type']='component-mount';mount['interface_version']=1
        out=ROOT/'assets/components'/spec['faction'];out.mkdir(parents=True,exist_ok=True)
        # Library collections avoid Blender 5.2's scene PartialWriteContext crash.
        bpy.data.libraries.write(str(out/(component_id+'.blend')),{collection},fake_user=True,compress=True)
        old_scene=bpy.context.window.scene;bpy.context.window.scene=scene
        bpy.ops.object.select_all(action='SELECT')
        bpy.ops.export_scene.gltf(filepath=str(out/(component_id+'.glb')),export_format='GLB',use_selection=True,export_apply=True,export_extras=True,export_tangents=True,export_animations=False)
        bpy.context.window.scene=old_scene
        registry.append(dict(id=component_id,source_ship=spec['id'],kind=kind,dimensions_m=list(high-low),mount='ASSEMBLY_MOUNT',interface_version=1,blend=str((out/(component_id+'.blend')).relative_to(ROOT)).replace('\\','/'),glb=str((out/(component_id+'.glb')).relative_to(ROOT)).replace('\\','/'),status='editable prototype component; socket alignment requires blueprint-specific adapter'))
        bpy.data.scenes.remove(scene)
    print('PRIORITY_FINISHED '+spec['id'],flush=True)
(ROOT/'assets/components/registry.json').write_text(json.dumps(dict(schema_version=1,units='metres',components=registry),indent=2))
