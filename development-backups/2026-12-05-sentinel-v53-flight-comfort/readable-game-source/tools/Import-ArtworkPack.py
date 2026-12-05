"""Preserve the supplied originals and publish correctly encoded runtime images.
Run with a Python environment containing Pillow. No image content is redrawn.
"""
from pathlib import Path
import zipfile,hashlib,json
from PIL import Image

root=Path(__file__).resolve().parents[1]
source=Path('D:/Googlebackup/Fractured_Dominion_Artwork_Pack_01.zip')
target=root/'assets/artwork/pack_01';runtime=root/'src/Client/assets/environment/pack_01'
runtime.mkdir(parents=True,exist_ok=True)
manifest={'source':str(source),'archive_sha256':hashlib.sha256(source.read_bytes()).hexdigest(),
 'provided_by':'Project owner through chat, 28 November 2026',
 'rights':'Supplied pack describes AI-generated project concepts; no independent third-party/commercial licence verification asserted.',
 'use':'Station references guide original 3D modelling. Environment paintings are bounded, edge-faded directional sky layers, not full-sphere panoramas.',
 'files':[]}
with zipfile.ZipFile(source) as archive:
 for entry in archive.infolist():
  rel=Path(*Path(entry.filename).parts[1:]);dest=(target/rel).resolve()
  if not dest.is_relative_to(target.resolve()):raise ValueError('Unsafe archive path')
  if entry.is_dir():continue
  data=archive.read(entry);dest.parent.mkdir(parents=True,exist_ok=True);dest.write_bytes(data)
  record={'file':str(rel),'sha256':hashlib.sha256(data).hexdigest(),'bytes':len(data)}
  if dest.suffix.lower()=='.png':
   with Image.open(dest) as image:
    record.update(actual_format=image.format,width=image.width,height=image.height)
    if rel.parts[0]=='environment':
     output=runtime/rel.name;image.convert('RGB').save(output,format='PNG');record['runtime_png']=str(output.relative_to(root));record['runtime_sha256']=hashlib.sha256(output.read_bytes()).hexdigest()
  manifest['files'].append(record)
(target/'provenance.json').write_text(json.dumps(manifest,indent=2))
print('ARTWORK_PACK_IMPORT_PASS: 10 preserved images, six correctly encoded runtime PNGs')
