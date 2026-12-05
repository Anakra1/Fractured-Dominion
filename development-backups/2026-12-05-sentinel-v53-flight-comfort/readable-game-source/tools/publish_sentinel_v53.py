"""Publish the adapted user-supplied SC741 v53 without altering gameplay or old assets."""
import json, shutil, hashlib
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
source=ROOT/'assets/production/TCD_Sentinel_SC741_v53'
target=ROOT/'src/Client/assets/ships/TCD/SentinelSC741v53'
catalog_path=ROOT/'src/Client/assets/ships/catalog.json'
checkpoint=ROOT/'builds/sentinel-v53/catalog-before.json'
checkpoint.parent.mkdir(parents=True,exist_ok=True)
if not checkpoint.exists():shutil.copy2(catalog_path,checkpoint)
target.mkdir(parents=True,exist_ok=True)
glb=source/'TCD_Sentinel_SC741_v53.glb';shutil.copy2(glb,target/glb.name)
meta=json.loads((source/'metadata.json').read_text())
catalog=json.loads(catalog_path.read_text())
ship=next(s for s in catalog['ships'] if s['id']=='TCD_Sentinel')
for k in ['hardpoints','sockets','engines','collision_proxies','construction_to_metres','root_offset','paint_mask_resource']:ship.pop(k,None)
ship.update(resource='res://assets/ships/TCD/SentinelSC741v53/'+glb.name,visual_revision='SC741_v53',status='approved_first_ship',approval='Owner requested integration of new Sentinel on 4 December 2026; not a claim of final art approval',length_m=80,dimensions_m=meta['dimensions_m'],triangle_counts=meta['triangle_counts'],turret_count=10,collision_proxy_count=3,sha256=hashlib.sha256(glb.read_bytes()).hexdigest(),source_sha256=meta['source_sha256'],source={'blend':'assets/production/TCD_Sentinel_SC741_v53/Sentinel_SC741_SquaredSmallRectangle_v53.blend','game_blend':'assets/production/TCD_Sentinel_SC741_v53/TCD_Sentinel_SC741_v53_Game.blend','glb':'assets/production/TCD_Sentinel_SC741_v53/TCD_Sentinel_SC741_v53.glb'},texture_source='Embedded user-supplied SC741 service-finish maps; preserved from supplied export',licence='User-supplied project asset; source texture provenance must be confirmed before public distribution',attachment_metadata='Use imported socket transforms')
catalog_path.write_text(json.dumps(catalog,indent=2)+'\n')
(target/'metadata.json').write_text(json.dumps(ship,indent=2)+'\n')
print(json.dumps(ship,indent=2))
