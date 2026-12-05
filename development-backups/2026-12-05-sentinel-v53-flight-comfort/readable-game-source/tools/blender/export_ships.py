"""Publish validated source GLBs and visual metadata into the Godot project."""
import json,shutil,sys
from pathlib import Path
from fleet_catalog import ROOT,PALETTES,fleet
from validate_assets import validate

def main():
    models=[]; client=ROOT/"src/Client/assets/ships"; client.mkdir(parents=True,exist_ok=True)
    design_order={item['id']:index for index,item in enumerate(fleet())}
    statuses={item['id']:item['status'] for item in fleet()}
    specs=ROOT/"assets/ships/fleet_specifications.json"; specs.write_text(json.dumps(dict(schema_version=1,factions=PALETTES,ships=fleet()),indent=2))
    for source in sorted((ROOT/"assets/ships").glob("*/*/*.glb")):
        result=validate(source)
        if not result["passed"]: raise RuntimeError(result)
        info=json.loads((source.parent/"metadata.json").read_text())
        info['status']=statuses[info['id']]
        info['approval']='Sentinel silhouette revision awaiting user review' if info['id']=='TCD_Sentinel' else 'First-pass procedural draft; further art work required following visual feedback'
        (source.parent/'metadata.json').write_text(json.dumps(info,indent=2))
        folder=client/info["faction"]/info["name"]; folder.mkdir(parents=True,exist_ok=True)
        shutil.copy2(source,folder/source.name)
        info["resource"]=f"res://assets/ships/{info['faction']}/{info['name']}/{source.name}"
        info["paint_mask_resource"]=f"res://assets/ships/masks/{info['faction']}_paint_mask.png"
        info["sha256"]=result["sha256"]; (folder/"metadata.json").write_text(json.dumps(info,indent=2)); models.append(info)
    for faction in PALETTES:
        path=client/"masks"; path.mkdir(exist_ok=True); shutil.copy2(ROOT/f"assets/textures/faction_library/{faction}/paint_mask.png",path/f"{faction}_paint_mask.png")
    (client/"catalog.json").write_text(json.dumps(dict(schema_version=1,factions=PALETTES,ships=sorted(models,key=lambda m:design_order[m['id']])),indent=2))
    print(f"Published {len(models)} structurally validated assets into Godot.")
    approved=ROOT/'assets/production/TCD_Sentinel_Hybrid_R01/metadata.json'
    if approved.exists() and json.loads(approved.read_text()).get('creative_approval'):
        sys.path.insert(0,str(ROOT/'tools'))
        from publish_approved_sentinel import publish
        publish()

if __name__=="__main__":main()
