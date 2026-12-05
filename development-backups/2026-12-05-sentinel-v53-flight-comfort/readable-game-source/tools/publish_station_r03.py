"""Publish station art and its explicit shared-authority docking corridors."""
import json,shutil,hashlib,math
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1];SOURCE=ROOT/'assets/stations/TCD/AsterAnchorage_R03'
meta=json.loads((SOURCE/'metadata.json').read_text());assert meta['nominal_outer_diameter_metres']==85920
ports=meta['internal_docking_ports'];assert len(ports)==12
dest=ROOT/'src/Client/assets/stations/TCD/AsterAnchorage_R03';dest.mkdir(parents=True,exist_ok=True)
for name in ['TCD_AsterAnchorage_R03.glb','metadata.json']:shutil.copy2(SOURCE/name,dest/name)
def point(values):
    x,y,z=values;factor=meta['construction_to_metres']*.15
    return dict(X=round(x*factor,5),Y=round(z*factor,5),Z=round(-y*factor,5))
settings=dict(LayoutVersion=3,RestoreExclusionRadius=4200,Ports=[dict(Id=p['id'],Approach=point(p['approach']),Threshold=point(p['threshold']),Berth=point(p['berth']),ClearWidth=p['clear_width']*36,ClearHeight=p['clear_height']*36) for p in ports])
path=ROOT/'src/Client/data/system.json';content=json.loads(path.read_text());content['StationDocking']=settings
for location in content['Locations']:
    if location['Id']=='station':location['Radius']=6450
    if location['Id']=='drone':
        exit=settings['Ports'][0]['Approach'];a=ports[0]['angle'];location.update(X=exit['X']+math.cos(a)*154,Y=exit['Y']+15,Z=exit['Z']-math.sin(a)*154)
    if location['Id']=='pirate':location.update(X=11500,Y=600,Z=650)
path.write_text(json.dumps(content,indent=2))
print('STATION_R03_PUBLISHED',meta['nominal_outer_diameter_metres'],'metres;',len(ports),'internal routes; sha256',hashlib.sha256((dest/'TCD_AsterAnchorage_R03.glb').read_bytes()).hexdigest())
