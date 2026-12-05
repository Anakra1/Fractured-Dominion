"""Content coordinates derived from the exported 200x authored station."""
import json,math
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
path=ROOT/'src/Client/data/system.json';c=json.loads(path.read_text())
ports=[]
for i,(angle,width) in enumerate(((285,26),(335,18))):
    a=math.radians(angle)
    def point(r):return {'X':round(r*math.cos(a)*3000,5),'Y':-36600,'Z':round(-r*math.sin(a)*3000,5)}
    ports.append(dict(Id=f'bay_{i+1:02}',Approach=point(75+400/3000),Threshold=point(75),Berth=point(75-600/3000),ClearWidth=(width-1)*3000,ClearHeight=29700))
c['StationDocking']=dict(LayoutVersion=4,RestoreExclusionRadius=350000,Ports=ports)
for loc in c['Locations']:
    if loc['Id']=='station':loc['Radius']=250000
    elif loc['Id'] in ('star','planet','belt'):
        # Explicit constants make re-publishing idempotent.
        x,y,z={'star':(-1400000,1000000,-1800000),'planet':(560000,0,-600000),'belt':(-700000,0,-360000)}[loc['Id']]
        loc.update(X=x,Y=y,Z=z)
    elif loc['Id'] in ('drone','pirate'):
        p=ports[0]['Approach'];distance=154 if loc['Id']=='drone' else 80000
        a=math.radians(285);loc.update(X=p['X']+math.cos(a)*distance,Y=p['Y']+(15 if loc['Id']=='drone' else 600),Z=p['Z']-math.sin(a)*distance)
c['JumpDrive']['MaxDistance']=4000000
path.write_text(json.dumps(c,indent=2))
print('R04_SHARED_CONTENT_UPDATED: 2120km ring, two interior-entry berths, layout4, safe POIs')
