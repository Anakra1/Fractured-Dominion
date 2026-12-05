"""Round-trip geometry check, including real open corridors for a battleship envelope."""
import bpy,sys,json,hashlib
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ROOT=Path(__file__).resolve().parents[2];sys.path.insert(0,str(ROOT/'tools/blender/extensions'))
from fractured_dominion_asset_builder import hybrid
OUT=ROOT/'assets/stations/TCD/AsterAnchorage_R03';meta=json.loads((OUT/'metadata.json').read_text());glb=OUT/'TCD_AsterAnchorage_R03.glb'
assert hashlib.sha256(glb.read_bytes()).hexdigest()==meta['sha256']
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False);objects=hybrid.import_model(glb)
lods={o.name:o for o in objects if o.name in {'LOD0','LOD1','LOD2'}};assert len(lods)==3
stats={name:hybrid.inspect(ob.children_recursive) for name,ob in lods.items()}
assert [stats['LOD'+str(i)]['triangles'] for i in range(3)]==meta['lod_triangles']
assert all(v['meshes_without_uv']==0 for v in stats.values())
for value in stats.values():assert 75000<max(value['dimensions'][:2])<90000,value['dimensions']
assert sum(o.name.startswith('INTERNAL_DOCK_') for o in objects)==108
vertices=[];faces=[]
for ob in lods['LOD0'].children_recursive:
    if ob.type!='MESH':continue
    base=len(vertices);ob.data.calc_loop_triangles();vertices.extend(ob.matrix_world@v.co for v in ob.data.vertices)
    faces.extend(tuple(base+i for i in tri.vertices) for tri in ob.data.loop_triangles)
tree=BVHTree.FromPolygons(vertices,faces,all_triangles=True);checks=[]
for port in meta['internal_docking_ports']:
    start=Vector(port['approach'])*240;end=Vector(port['berth'])*240;direction=(end-start).normalized();length=(end-start).length
    tangent=direction.cross(Vector((0,0,1))).normalized()
    for side in [-720,0,720]:
        for vertical in [-180,0,180]:
            origin=start+tangent*side+Vector((0,0,vertical));hit=tree.ray_cast(origin,direction,length)
            assert hit[0] is None,dict(port=port['id'],side=side,vertical=vertical,blocked_at=list(hit[0]) if hit[0] else None)
    checks.append(dict(bay=port['id'],parallel_clearance_rays=9,checked_width_metres=1440,checked_height_metres=360))
report=dict(passed=True,roundtrip=stats,internal_routes=len(checks),clearance=checks,editable_source_preserved=meta['source_preserved'],source_glb_matches_runtime=(ROOT/'src/Client/assets/stations/TCD/AsterAnchorage_R03'/glb.name).read_bytes()==glb.read_bytes())
(OUT/'validation.json').write_text(json.dumps(report,indent=2));print('ASTER_R03_GEOMETRY_PASS',json.dumps(dict(lod_triangles=meta['lod_triangles'],bays=12,clearance_rays=108,width_metres=1440,height_metres=360)),flush=True)
