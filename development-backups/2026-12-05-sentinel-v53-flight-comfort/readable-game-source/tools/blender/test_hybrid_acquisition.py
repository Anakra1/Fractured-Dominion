"""Acquisition guards run without network access or modifying original downloads."""
import sys,zipfile,tempfile,struct,json
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from acquire_hybrid_assets import checked_glb,safe_extract_models,ROOT
checked_glb((ROOT/'assets/source_models/spacecraft/vinish_strike_frigate/source.glb').read_bytes())
for invalid in [b'<html>download</html>',b'glTF'+struct.pack('<II',2,200)+b'12345678']:
    try:checked_glb(invalid);raise AssertionError('Malformed model accepted')
    except ValueError:pass
with tempfile.TemporaryDirectory(dir=ROOT/'builds/hybrid-review') as name:
    base=Path(name)
    for index,entry in enumerate(['../escape.fbx','/absolute.fbx','C:/escape.fbx','nested/../../escape.fbx']):
        archive=base/(str(index)+'.zip')
        with zipfile.ZipFile(archive,'w') as z:z.writestr(entry,b'not a model')
        try:safe_extract_models(archive,base/'extracted');raise AssertionError('Unsafe archive accepted')
        except ValueError:pass
    archive=base/'valid.zip'
    with zipfile.ZipFile(archive,'w') as z:
        z.writestr('parts/test.fbx',b'FBX data');z.writestr('untrusted.py',b'raise RuntimeError()')
    files=safe_extract_models(archive,base/'good');assert len(files)==1
    assert not (base/'good/untrusted.py').exists()
    files[0].write_bytes(b'modified')
    try:safe_extract_models(archive,base/'good');raise AssertionError('Source mismatch ignored')
    except ValueError:pass
report={'passed':True,'checks':['valid GLB','HTML/bad-length GLB rejection','ZIP traversal/absolute path rejection','data-only extraction','modified source detection']}
(ROOT/'builds/hybrid-review/acquisition-validation.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
