"""Blender integration checks for source-safe import, normalization and rollback."""
import bpy,sys,json,hashlib,math
from pathlib import Path
from mathutils import Vector
ROOT=Path(__file__).resolve().parents[2];sys.path.insert(0,str(ROOT/'tools/blender/extensions'))
import fractured_dominion_asset_builder as fd
from fractured_dominion_asset_builder import hybrid
fd.register();settings=bpy.context.scene.fd_asset;settings.project_root=str(ROOT)
source=ROOT/'assets/source_models/spacecraft/vinish_strike_frigate/source.glb';before=hashlib.sha256(source.read_bytes()).hexdigest()
settings.asset_id='HYBRID_IMPORT_TEST';settings.model_path=str(source);settings.import_length=80
assert bpy.ops.fd_asset.import_working_copy()=={'FINISHED'}
holder=bpy.context.object;assert holder.get('fd_source_path')==str(source.resolve())
objects=list(holder.children_recursive);lo,hi=hybrid.bounds(objects);assert abs((hi-lo).y-80)<.001
assert all(o.data.uv_layers for o in objects if o.type=='MESH')
# Normalization also preserves proportions under a translated parent and root.
old=hi-lo;holder.location+=(Vector((17,-11,5)));bpy.context.view_layer.update();centre=holder.matrix_world.translation.copy()
hybrid.centre_and_scale(holder,objects,40);lo,hi=hybrid.bounds(objects)
assert ((lo+hi)*.5-centre).length<.001
assert ((hi-lo)-old*.5).length<.001
for length in [-1,float('nan'),float('inf')]:
    try:hybrid.centre_and_scale(holder,objects,length);raise AssertionError('Invalid length accepted')
    except ValueError:pass
# A failing native importer must not leave a partially imported spacecraft in the scene.
objects_before=set(bpy.data.objects)
try:hybrid.import_model(ROOT/'assets/source_models/spacecraft/scifi_freighter/source.glb');raise AssertionError('Unsupported texture import unexpectedly succeeded')
except RuntimeError:pass
assert set(bpy.data.objects)==objects_before,'Failed import left partial geometry'
assert hashlib.sha256(source.read_bytes()).hexdigest()==before
fd.unregister();fd.register();assert hasattr(bpy.context.scene,'fd_asset');fd.unregister()
report=dict(passed=True,checks=['actual registered import operator','source hash unchanged','UV preservation','80 m normalization','translated-root normalization','invalid scale rejection','failed compressed-texture import rollback','register/unregister/re-register'])
(ROOT/'builds/hybrid-review/tool-validation.json').write_text(json.dumps(report,indent=2));print('HYBRID_TOOLS_PASS',json.dumps(report),flush=True)
