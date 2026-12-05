"""Structural checks for the supplied Sentinel adaptation, independent of Blender."""
import json, struct, hashlib, math
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
asset=ROOT/'assets/production/TCD_Sentinel_SC741_v53'
meta=json.loads((asset/'metadata.json').read_text())
raw=(asset/'TCD_Sentinel_SC741_v53.glb').read_bytes()
assert struct.unpack_from('<III',raw)==(0x46546c67,2,len(raw))
length,kind=struct.unpack_from('<II',raw,12);assert kind==0x4e4f534a
data=json.loads(raw[20:20+length]);nodes=data['nodes'];names=[n.get('name','') for n in nodes]
assert all(f'LOD{i}' in names for i in range(4))
assert sum(n.startswith('TurretYaw_') for n in names)==40
assert sum(n.startswith('TurretPitch_') for n in names)==40
assert sum(n.startswith('ENGINE_') for n in names)==8
assert sum(n.startswith('COLLISION_') for n in names)==3
assert 'MUZZLE_00' in names and 'HARDPOINT_01' in names
assert all('bufferView' in image for image in data['images'])
assert len(data['meshes'])<=100
for mesh in data['meshes']:
    for primitive in mesh['primitives']:
        assert all(a in primitive['attributes'] for a in ['POSITION','NORMAL','TEXCOORD_0'])
for node in nodes:
    for key in ['translation','rotation','scale','matrix']:
        assert all(math.isfinite(n) for n in node.get(key,[]))
assert all(meta['triangle_counts'][f'LOD{i}']>meta['triangle_counts'][f'LOD{i+1}']>0 for i in range(3))
assert hashlib.sha256(Path(meta['source']).read_bytes()).hexdigest()==meta['source_sha256']
supplied=Path(meta['source']).parent/'Sentinel_SC741_SquaredSmallRectangle_v53.blend'
assert hashlib.sha256(supplied.read_bytes()).digest()==hashlib.sha256((asset/supplied.name).read_bytes()).digest()
published=ROOT/'src/Client/assets/ships/TCD/SentinelSC741v53/TCD_Sentinel_SC741_v53.glb'
assert published.read_bytes()==raw
report={'result':'PASS','meshes_all_lods':len(data['meshes']),'embedded_images':len(data['images']),'materials':len(data['materials']),'source_glb_preserved':True,'source_blend_copy_verified':True,'four_lods':meta['triangle_counts'],'turrets_per_lod':10,'engines_per_lod':2}
(ROOT/'builds/sentinel-v53/structure-validation.json').write_text(json.dumps(report,indent=2)+'\n')
print(json.dumps(report))
