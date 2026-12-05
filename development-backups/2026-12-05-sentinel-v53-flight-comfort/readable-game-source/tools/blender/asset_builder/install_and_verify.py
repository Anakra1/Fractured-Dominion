"""Install the project-owned local extension on G:, then exercise real operators."""
import bpy,addon_utils,sys,json,shutil,hashlib
from pathlib import Path

ROOT=Path(__file__).resolve().parents[3]
SOURCE=ROOT/'tools/blender/extensions/fractured_dominion_asset_builder'
REPO=ROOT/'.cache/blender/extensions/fractured_dominion'
DEST=REPO/'fractured_dominion_asset_builder';DEST.mkdir(parents=True,exist_ok=True)
for source in SOURCE.glob('*'):
    if source.suffix in {'.py','.toml'} or source.name=='LICENSE':shutil.copy2(source,DEST/source.name)
repos=bpy.context.preferences.extensions.repos
repo=next((r for r in repos if r.module=='fractured_dominion'),None)
if repo is None:repo=repos.new(name='Fractured Dominion local tools',module='fractured_dominion',custom_directory=str(REPO))
module='bl_ext.fractured_dominion.fractured_dominion_asset_builder'
if module in sys.modules:
    addon_utils.disable(module,default_set=False)
    for name in list(sys.modules):
        if name==module or name.startswith(module+'.'):del sys.modules[name]
addon_utils.enable(module,default_set=True,persistent=True)
assert addon_utils.check(module)[1],'Custom extension did not enable'
bpy.context.scene.fd_asset.project_root=str(ROOT)
bpy.ops.wm.save_userpref()
report=dict(installed=True,module=module,source=str(SOURCE),installed_path=str(DEST),blender=bpy.app.version_string,source_hashes={p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in SOURCE.glob('*.py')})
out=ROOT/'builds/asset_builder';out.mkdir(parents=True,exist_ok=True);(out/'custom-addon-install.json').write_text(json.dumps(report,indent=2))
print('FD_ADDON_INSTALL_PASS',json.dumps(report),flush=True)

if '--verify' in sys.argv:
    from importlib import import_module
    fd=import_module(module)
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    s=bpy.context.scene.fd_asset;s.asset_id='FD_ValidationAsset';s.asset_root=None;s.role='gunmetal'
    s.profile_json='[[-4,3,2,0],[-1,5,3,0],[3,4,2,0],[5,1,1,0]]'
    assert bpy.ops.fd_asset.add_profile()=={'FINISHED'};hull=bpy.context.object
    parent=fd.authoring(bpy.context);col=fd.g.collection('FD_ValidationMechanics');mats=fd.materials.library(ROOT)
    components=[]
    for i,kind in enumerate(fd.components.KINDS):
        ob=fd.components.build(kind,'TEST_'+kind,parent,col,mats);ob.location=(8+(i%4)*5,-4+(i//4)*7,0);components.append(ob)
    cutter=fd.g.box('Validation recess cutter',(0,0,1.2),(1,2,2),parent=parent,col=col);fd.g.recess(hull,cutter)
    hull.vertex_groups.new(name='FD_DETAIL_MASK').add([v.index for v in hull.data.vertices],.02,'REPLACE')
    kit=fd.g.collection('FD_ValidationDetailKit');detail=fd.components.build('vent','Test masked vent',None,kit,mats,.08)
    detail.location=(0,0,0);kit.hide_render=True
    fd.g.masked_greebles(hull,kit,density=.01,seed=9)
    # Put selected faces through the actual armour operator rather than only building helpers.
    fd.activate(hull)
    for face in hull.data.polygons:face.select=face.normal.z>.5
    assert bpy.ops.fd_asset.extract_armour()=={'FINISHED'}
    fd.activate(hull);assert bpy.ops.fd_asset.unwrap()=={'FINISHED'}
    proxy_col=fd.g.collection('FD_ValidationProxies');proxy_root=fd.g.empty('COLLISIONS',fd.root(bpy.context),col=proxy_col);fd.g.convex_proxy(hull,proxy_col,proxy_root)
    bpy.context.view_layer.update()
    baked=fd.baking.bake_library(ROOT,ROOT/'assets/production/material_library',1024)
    output=ROOT/'assets/production/validation';meta=fd.exporting.export_asset(fd.root(bpy.context),output,baked,reference='Technical validation fixture; not a proposed ship or station')
    assert meta['lod_triangles'][0]>meta['lod_triangles'][1]>meta['lod_triangles'][2]>0
    assert len(baked)==10;assert len([o for o in bpy.data.objects if o.name=='LOD0'])==1,'Export changed the editable source hierarchy'
    for role in baked:
        for channel in fd.baking.CHANNELS+['orm']:assert (ROOT/'assets/production/material_library'/role/(channel+'.png')).stat().st_size>100
    library=ROOT/'assets/production/components/FD_MechanicalLibrary.blend';library.parent.mkdir(parents=True,exist_ok=True)
    for ob in components:ob.asset_mark()
    bpy.data.libraries.write(str(library),{col},fake_user=True,path_remap='RELATIVE')
    report.update(operator_checks=['profile loft','seven mechanical assemblies','editable boolean recess','mask-based Geometry Nodes','face-derived armour','UV unwrap','convex collision hull','10 actual Cycles PBR bakes','source-safe three LOD export'],validation=meta)
    (out/'custom-addon-verification.json').write_text(json.dumps(report,indent=2))
    print('FD_ADDON_VERIFICATION_PASS',json.dumps(report),flush=True)
