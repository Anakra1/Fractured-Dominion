"""Publish the owner-approved Sentinel visual without changing ship gameplay data."""
import json,struct,hashlib,shutil
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'assets/production/TCD_Sentinel_Hybrid_R01'
CLIENT=ROOT/'src/Client/assets/ships'
def publish():
    original=SOURCE/'TCD_Sentinel_Hybrid_R01.glb';data=original.read_bytes()
    length,kind=struct.unpack_from('<II',data,12);document=json.loads(data[20:20+length])
    aliases={'HARDPOINT_-1':'HARDPOINT_00','HARDPOINT_1':'HARDPOINT_01','MUZZLE_Main-0.62':'MUZZLE_00','MUZZLE_Main0.62':'MUZZLE_01'}
    for node in document['nodes']:
        if node.get('name') in aliases:node['name']=aliases[node['name']]
    payload=json.dumps(document,separators=(',',':')).encode();payload+=b' '*(-len(payload)%4)
    tail=data[20+length:];published=struct.pack('<III',0x46546c67,2,20+len(payload)+len(tail))+struct.pack('<II',len(payload),kind)+payload+tail
    folder=CLIENT/'TCD/SentinelHybrid';folder.mkdir(parents=True,exist_ok=True)
    destination=folder/'TCD_Sentinel_Hybrid_R01.glb';destination.write_bytes(published)
    catalog_path=CLIENT/'catalog.json';catalog=json.loads(catalog_path.read_text());info=next(x for x in catalog['ships'] if x['id']=='TCD_Sentinel')
    meta=json.loads((SOURCE/'metadata.json').read_text());width,length,height=meta['dimensions_metres']
    identity={key:info[key] for key in ['id','name','faction','role','priority','registration']}
    info.clear();info.update(identity,schema_version=1,licence='Original hull/armour with adapted designersoup CC-BY-4.0 mechanical meshes; ambientCG CC0 textures. See CREDITS.md',texture_source='Original wear tiles using ambientCG Metal001 and Metal037',collision_proxy_count=3,turret_count=5)
    info.update(resource='res://assets/ships/TCD/SentinelHybrid/'+destination.name,status='approved_first_ship',approval='Owner approved Hybrid R01 on 29 November 2026; further adaptation permitted',dimensions_m=dict(width=width,length=length,height=height),length_m=80,triangle_counts={'LOD'+str(i):n for i,n in enumerate(meta['lod_triangles'])},sha256=hashlib.sha256(published).hexdigest(),source_sha256=hashlib.sha256(data).hexdigest(),source=dict(blend=str((SOURCE/(original.stem+'.blend')).relative_to(ROOT)),glb=str(original.relative_to(ROOT))),visual_revision='Hybrid_R01')
    # Legacy construction coordinates describe the previous hull, not this revision.
    for key in ['hardpoints','sockets','engines','collision_proxies','construction_to_metres','root_offset']:
        info.pop(key,None)
    info['attachment_metadata']='Use actual imported socket transforms; production metadata retained beside source'
    catalog_path.write_text(json.dumps(catalog,indent=2));(folder/'metadata.json').write_text(json.dumps(info,indent=2))
    shutil.copy2(SOURCE/'CREDITS.md',folder/'CREDITS.md')
    assert hashlib.sha256(original.read_bytes()).hexdigest()==info['source_sha256']
    print(json.dumps(dict(published=str(destination),sha256=info['sha256'],source_preserved=True,length_m=80,lods=info['triangle_counts']),indent=2))
if __name__=='__main__':publish()
