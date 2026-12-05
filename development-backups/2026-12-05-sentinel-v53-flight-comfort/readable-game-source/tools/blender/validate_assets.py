"""Standalone, structural GLB validation; no Blender/Godot dependency required."""
import json,struct,hashlib,math
from pathlib import Path
from fleet_catalog import ROOT

def glb_json(path):
    data=path.read_bytes(); magic,version,length=struct.unpack_from("<III",data)
    assert magic==0x46546c67 and version==2 and length==len(data),"Invalid GLB header"
    size,kind=struct.unpack_from("<II",data,12); assert kind==0x4e4f534a
    return json.loads(data[20:20+size])

def validate(path):
    gltf=glb_json(path); errors=[]; warnings=[]
    def require(condition,message):
        if not condition: errors.append(message)
    names=[n.get("name","") for n in gltf.get("nodes",[])]
    for level in ["LOD0","LOD1","LOD2"]: require(level in names,"Missing "+level)
    for prefix in ["HARDPOINT_","ENGINE_","THRUSTER_","TurretYaw_","TurretPitch_","COLLISION_","CORPORATION_LOGO","HULL_FRONT_INTERFACE","HULL_AFT_INTERFACE"]:
        require(any(n.startswith(prefix) for n in names),"Missing interface "+prefix)
    total=0
    for mesh in gltf.get("meshes",[]):
        for primitive in mesh["primitives"]:
            attributes=primitive["attributes"]
            require("TEXCOORD_0" in attributes,"Missing UVs: "+mesh.get("name",""))
            require("NORMAL" in attributes,"Missing normals")
            require("TANGENT" in attributes,"Missing tangent basis: "+mesh.get("name",""))
            require(primitive.get("mode",4)==4,"Primitive is not triangles")
            accessor=gltf["accessors"][attributes["POSITION"]]
            require(all(math.isfinite(x) for x in accessor.get("min",[])+accessor.get("max",[])),"Nonfinite geometry")
            total+=gltf["accessors"][primitive["indices"]]["count"]//3
    materials=gltf.get("materials",[])
    require(len(materials)>=5,"Missing customisable material slots")
    for material in materials:
        require("normalTexture" in material,"Missing normal map")
        pbr=material.get("pbrMetallicRoughness",{})
        require("metallicRoughnessTexture" in pbr,"Missing packed metallic/roughness map")
    require(any("emissiveTexture" in m for m in materials),"Missing emissive map")
    images=gltf.get("images",[]); require(bool(images),"Missing embedded texture images")
    require(all("bufferView" in im for im in images),"Texture depends on an external path")
    metadata=json.loads((path.parent/"metadata.json").read_text())
    counts=metadata["triangle_counts"]
    require(counts["LOD0"]>counts["LOD1"]>counts["LOD2"]>0,"LOD counts must decrease")
    require(abs(metadata["dimensions_m"]["length"]-metadata["length_m"])<.01,"Scale mismatch")
    require(path.with_suffix(".blend").exists(),"Editable source missing")
    low,high={"Frigate":(15000,30000),"Destroyer":(25000,45000),"Cruiser":(40000,65000),"Battlecruiser":(50000,90000),"Battleship":(75000,150000)}.get(metadata["role"],(20000,60000))
    if not low<=counts["LOD0"]<=high: warnings.append(f"LOD0 {counts['LOD0']} outside provisional {low}–{high} budget")
    return dict(id=metadata["id"],errors=errors,warnings=warnings,passed=not errors,triangles=counts,all_lods_triangles=total,glb_bytes=path.stat().st_size,sha256=hashlib.sha256(path.read_bytes()).hexdigest())

def main():
    results=[validate(p) for p in sorted((ROOT/"assets/ships").glob("*/*/*.glb"))]
    folder=ROOT/"builds/asset_pipeline"; folder.mkdir(parents=True,exist_ok=True); (folder/"structural_validation.json").write_text(json.dumps(results,indent=2))
    for result in results: print(json.dumps(result))
    if not results or any(not r["passed"] for r in results): raise SystemExit(1)

if __name__=="__main__": main()
