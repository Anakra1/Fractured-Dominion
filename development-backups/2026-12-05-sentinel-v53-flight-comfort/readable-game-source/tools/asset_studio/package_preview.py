"""Package the installed Blender extension and preserve first-proof evidence."""
from pathlib import Path
import zipfile,hashlib,json,shutil
ROOT=Path(__file__).resolve().parents[2]
source=ROOT/'tools/blender/extensions/fractured_dominion_asset_builder'
installed=ROOT/'.cache/blender/extensions/fractured_dominion/fractured_dominion_asset_builder'
for path in source.glob('*.py'):assert (installed/path.name).read_bytes()==path.read_bytes(),'Installed extension is stale: '+path.name
dist=ROOT/'tools/asset_studio/dist';dist.mkdir(parents=True,exist_ok=True)
archive=dist/'FracturedDominionAssetStudio-0.2.0.zip'
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED) as z:
    for path in sorted(source.iterdir()):
        if path.suffix in {'.py','.toml'} or path.name=='LICENSE':z.write(path,path.name)
with zipfile.ZipFile(archive) as z:
    assert z.testzip() is None
    assert {'blender_manifest.toml','__init__.py','hybrid.py'}<=set(z.namelist())
    for name in z.namelist():assert z.read(name)==(source/name).read_bytes()
candidate=ROOT/'assets/production/TCD_Sentinel_Hybrid_R01'
validation=candidate/'validation';validation.mkdir(exist_ok=True)
for name in ['source-inspection','export-validation','tool-validation','acquisition-validation','godot-review']:
    shutil.copy2(ROOT/'builds/hybrid-review'/(name+'.json'),validation/(name+'.json'))
shutil.copy2(ROOT/'builds/asset_builder/custom-addon-install.json',validation/'addon-install.json')
review=ROOT/'assets/source_models/review';review.mkdir(exist_ok=True)
for name in ['vinish_dreadnought.png','vinish_strike_frigate.png','designersoup-contact.png','source-inspection.json']:
    shutil.copy2(ROOT/'builds/hybrid-review'/name,review/name)
manifest_path=ROOT/'assets/source_models/acquisition_manifest.json';manifest=json.loads(manifest_path.read_text())
for entry in manifest['assets']:
    if entry.get('id')=='designersoup':
        entry['files']=[dict(path=str(p.relative_to(ROOT)),bytes=p.stat().st_size,sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for p in sorted((ROOT/entry['local_path']).rglob('*.fbx'))]
    if entry.get('format')=='GLB' and entry.get('local_path'):
        p=ROOT/entry['local_path'];assert hashlib.sha256(p.read_bytes()).hexdigest()==entry['sha256']
        (p.parent/'source_licence.json').write_text(json.dumps(entry,indent=2))
manifest_path.write_text(json.dumps(manifest,indent=2))
record=dict(package=str(archive.relative_to(ROOT)),sha256=hashlib.sha256(archive.read_bytes()).hexdigest(),bytes=archive.stat().st_size,installed_source_matches=True)
(dist/'package.json').write_text(json.dumps(record,indent=2));print(json.dumps(record))
