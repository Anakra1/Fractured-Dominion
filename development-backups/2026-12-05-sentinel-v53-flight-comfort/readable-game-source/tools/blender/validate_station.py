"""Check the actual published station GLB contract without launching an editor."""
from pathlib import Path
import struct,json,hashlib

root=Path(__file__).resolve().parents[2];folder=root/'assets/stations/TCD/AsterAnchorage'
data=(folder/'TCD_AsterAnchorage.glb').read_bytes()
magic,version,length=struct.unpack_from('<III',data)
assert magic==0x46546c67 and version==2 and length==len(data)
size,kind=struct.unpack_from('<II',data,12);assert kind==0x4e4f534a
gltf=json.loads(data[20:20+size]);names={n.get('name','') for n in gltf['nodes']}
assert {'LOD0','LOD1','LOD2'}.issubset(names)
assert sum(x.startswith('DOCK_') for x in names)>=27
assert sum(x.startswith('TurretYaw_') for x in names)>=8
for mesh in gltf['meshes']:
 for part in mesh['primitives']:
  assert {'POSITION','NORMAL','TEXCOORD_0','TANGENT'}.issubset(part['attributes']),mesh.get('name')
assert all('bufferView' in image for image in gltf['images'])
meta=json.loads((folder/'metadata.json').read_text())
assert meta['lod_triangles'][0]>meta['lod_triangles'][1]>meta['lod_triangles'][2]>0
assert meta['sha256']==hashlib.sha256(data).hexdigest()
assert (folder/meta['editable_source']).exists()
runtime=root/'src/Client/assets/stations/TCD/AsterAnchorage/TCD_AsterAnchorage.glb'
assert runtime.read_bytes()==data
report=dict(passed=True,meshes=len(gltf['meshes']),materials=len(gltf['materials']),embedded_images=len(gltf['images']),lod_triangles=meta['lod_triangles'],docking_sockets=sum(x.startswith('DOCK_') for x in names),sha256=meta['sha256'])
(folder/'validation.json').write_text(json.dumps(report,indent=2));print('STATION_GLB_PASS',json.dumps(report))
