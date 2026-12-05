import bpy, addon_utils, json, tomllib
from pathlib import Path
root=Path(bpy.path.abspath('//')) if bpy.data.filepath else Path.cwd()
report={'blender':bpy.app.version_string,'extensions':[]}
for name in ['nd','hardflow','ucupaint','bool_tool']:
 module='bl_ext.blender_org.'+name
 location=Path(bpy.utils.user_resource('EXTENSIONS'))/'blender_org'/name
 manifest=tomllib.loads((location/'blender_manifest.toml').read_text())
 errors=[]
 try:
  addon_utils.enable(module,default_set=True,persistent=True,handle_error=lambda:errors.append('registration error'))
  enabled=addon_utils.check(module)[1]
 except Exception as e: errors.append(str(e));enabled=False
 report['extensions'].append(dict(id=name,version=manifest['version'],minimum=manifest['blender_version_min'],license=manifest['license'],enabled=enabled,errors=errors,path=str(location)))
print('REPO_NEW_PARAMETERS',[(p.identifier,p.type) for p in bpy.context.preferences.extensions.repos.bl_rna.functions['new'].parameters])
try:
 prefs=bpy.context.preferences.addons['cycles'].preferences
 prefs.get_devices()
 report['compute_devices']=[dict(name=d.name,type=d.type) for d in prefs.devices]
except Exception as e:report['compute_error']=str(e)
if all(x['enabled'] for x in report['extensions']): bpy.ops.wm.save_userpref()
(root/'builds/asset_builder/extensions-verification.json').write_text(json.dumps(report,indent=2))
print('FD_EXTENSION_VERIFICATION',json.dumps(report))
