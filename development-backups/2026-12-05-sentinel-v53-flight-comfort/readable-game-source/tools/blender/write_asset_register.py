"""Preserve actual build/QC evidence alongside the editable assets."""
import json,shutil,hashlib
from pathlib import Path
from fleet_catalog import ROOT,fleet
from validate_assets import glb_json

out=ROOT/'docs/art';out.mkdir(parents=True,exist_ok=True)
rows=['# Ship asset register','','Generated from on-disk asset metadata, not a planned production list. The Sentinel has a silhouette revision following user rejection of the original slab hull. The other 35 remain first-pass procedural drafts requiring substantial art work. No ship is final approved artwork. All geometry is original project work; surface grain includes CC0 ambientCG Metal037. See [provenance](../../assets/licences/ASSET_PROVENANCE.md).','','| Asset | Role | Length m | LOD0 / LOD1 / LOD2 triangles | Review status | Sources |','| --- | --- | ---: | --- | --- | --- |']
for spec in fleet():
    folder=ROOT/'assets/ships'/spec['faction']/spec['name'];meta=json.loads((folder/'metadata.json').read_text());t=meta['triangle_counts']
    path=f"../../assets/ships/{spec['faction']}/{spec['name']}"
    rows.append(f"| {spec['id']} | {spec['role']} | {spec['length_m']} | {t['LOD0']:,} / {t['LOD1']:,} / {t['LOD2']:,} | {'Silhouette revision' if spec['id']=='TCD_Sentinel' else 'First-pass draft'} | [BLEND]({path}/{spec['id']}.blend) · [GLB]({path}/{spec['id']}.glb) · [metadata]({path}/metadata.json) |")
rows+=['','Every ship includes six review images under `assets/previews/<id>/`: perspective, front, rear, side, top and transparent silhouette. Render coverage is not a claim of final artistic approval.','','## Reusable component library','','Collection BLEND files are opened through Blender File → Append → Collection; complete ship BLEND files open directly. Components are centred metre-scale prototype assemblies with a versioned mount interface. Arbitrary cross-hull interchange still needs mount adapters and engineering rules.','','| Component | Source ship | Files |','| --- | --- | --- |']
registry=json.loads((ROOT/'assets/components/registry.json').read_text());component_results=[]
for entry in registry['components']:
    glb=ROOT/entry['glb'];data=glb_json(glb);errors=[]
    if not (ROOT/entry['blend']).exists():errors.append('Missing Blender collection library')
    if not any(n.get('name','').startswith('ASSEMBLY_MOUNT') for n in data.get('nodes',[])):errors.append('Missing mount')
    for mesh in data.get('meshes',[]):
        for p in mesh['primitives']:
            if not all(a in p['attributes'] for a in ('POSITION','NORMAL','TANGENT','TEXCOORD_0')):errors.append('Missing vertex attributes')
    component_results.append(dict(id=entry['id'],passed=not errors,errors=errors,sha256=hashlib.sha256(glb.read_bytes()).hexdigest()))
    rows.append(f"| {entry['id']} | {entry['source_ship']} | [BLEND](../../{entry['blend']}) · [GLB](../../{entry['glb']}) |")
(out/'ASSET_REGISTER.md').write_text('\n'.join(rows)+'\n',encoding='utf-8')
(out/'component_validation.json').write_text(json.dumps(component_results,indent=2))
for filename in ('structural_validation.json','godot_import_validation.json','godot_gpu_benchmark.json','gimp_library_validation.json'):
    source=ROOT/'builds/asset_pipeline'/filename
    if source.exists():shutil.copy2(source,out/filename)
if any(not x['passed'] for x in component_results):raise RuntimeError('Component validation failed')
print(f"Asset register: {len(fleet())} ships, {len(component_results)} validated reusable components")
