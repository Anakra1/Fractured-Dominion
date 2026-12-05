"""Actual Cycles channel baking into portable PBR tiles, with state restoration."""
from pathlib import Path
import bpy,numpy as np
from . import geometry as g,materials

CHANNELS=['basecolor','metallic','roughness','normal','emissive']

def cuda_device():
    prefs=bpy.context.preferences.addons.get('cycles')
    if not prefs:return False
    prefs=prefs.preferences
    try:
        prefs.compute_device_type='CUDA';prefs.get_devices()
        for device in prefs.devices:device.use=device.type=='CUDA'
        return any(d.type=='CUDA' for d in prefs.devices)
    except Exception:return False

def _socket_value(node,socket,emission):
    value=node.inputs[socket]
    if value.is_linked:return value.links[0].from_socket
    emission.inputs[0].default_value=(*([value.default_value]*3),1) if isinstance(value.default_value,(int,float)) else value.default_value
    return None

def bake_library(project,directory,resolution=1024,roles=None):
    if resolution not in [512,1024,2048]:raise ValueError('Use 512/1024/2048 for the 6 GB production profile')
    directory=Path(directory);directory.mkdir(parents=True,exist_ok=True);scene=bpy.context.scene
    old_engine=scene.render.engine;old_active=bpy.context.view_layer.objects.active;old_selection=list(bpy.context.selected_objects)
    old_device=scene.cycles.device;old_samples=scene.cycles.samples
    old_bake=(scene.render.bake.margin,scene.render.bake.use_clear,scene.render.bake.use_selected_to_active)
    col=g.collection('FD_BAKE_TEMP');plane=g.mesh('FD_BAKE_UV_TILE',[(-2,-2,0),(2,-2,0),(2,2,0),(-2,2,0)],[(0,1,2,3)],col=col)
    for i,uv in enumerate([(0,0),(1,0),(1,1),(0,1)]):plane.data.uv_layers.active.data[i].uv=uv
    result={};lib=materials.library(project)
    try:
        scene.render.engine='CYCLES';scene.cycles.device='GPU' if cuda_device() else 'CPU';scene.cycles.samples=4
        scene.render.bake.margin=8;scene.render.bake.use_clear=True;scene.render.bake.use_selected_to_active=False
        bpy.ops.object.select_all(action='DESELECT');plane.select_set(True);bpy.context.view_layer.objects.active=plane
        for role in roles or list(materials.ROLES):
            mat=lib[role];plane.data.materials.clear();plane.data.materials.append(mat);n=mat.node_tree.nodes;l=mat.node_tree.links
            bs=n.get('Principled BSDF');output=next(x for x in n if x.type=='OUTPUT_MATERIAL');original=output.inputs['Surface'].links[0].from_socket
            emitter=n.new('ShaderNodeEmission');emitter.inputs[1].default_value=1;target=n.new('ShaderNodeTexImage');maps={}
            try:
                for channel in CHANNELS:
                    path=directory/role/(channel+'.png');path.parent.mkdir(parents=True,exist_ok=True)
                    image=bpy.data.images.new('FD_'+role+'_'+channel,width=resolution,height=resolution,alpha=False)
                    image.colorspace_settings.name='sRGB' if channel in ['basecolor','emissive'] else 'Non-Color'
                    target.image=image;n.active=target
                    for node in n:node.select=node==target
                    if channel=='normal':
                        l.new(original,output.inputs['Surface']);bpy.ops.object.bake(type='NORMAL',normal_space='TANGENT')
                    else:
                        for link in list(emitter.inputs[0].links):l.remove(link)
                        socket={'basecolor':'Base Color','metallic':'Metallic','roughness':'Roughness','emissive':'Emission Color'}[channel]
                        value=_socket_value(bs,socket,emitter)
                        if value:l.new(value,emitter.inputs[0])
                        l.new(emitter.outputs[0],output.inputs['Surface']);bpy.ops.object.bake(type='EMIT')
                    image.filepath_raw=str(path);image.file_format='PNG';image.save();image.pack();maps[channel]=image
                # ORM uses an explicit unoccluded R channel; no invented AO bake.
                rough=np.empty(resolution*resolution*4,dtype=np.float32);metal=np.empty_like(rough)
                maps['roughness'].pixels.foreach_get(rough);maps['metallic'].pixels.foreach_get(metal)
                pixels=np.ones((resolution*resolution,4),np.float32);pixels[:,1]=rough.reshape(-1,4)[:,0];pixels[:,2]=metal.reshape(-1,4)[:,0]
                orm=bpy.data.images.new('FD_'+role+'_orm',width=resolution,height=resolution,alpha=False);orm.colorspace_settings.name='Non-Color';orm.pixels.foreach_set(pixels.ravel());orm.filepath_raw=str(directory/role/'orm.png');orm.file_format='PNG';orm.save();orm.pack();maps['orm']=orm
                result[role]=materials.baked_material('FD_BAKED_'+role,maps)
                print('FD_BAKE_PASS',role,resolution,scene.cycles.device,flush=True)
            finally:
                l.new(original,output.inputs['Surface']);n.remove(emitter);n.remove(target)
        return result
    finally:
        bpy.data.objects.remove(plane,do_unlink=True);bpy.data.collections.remove(col)
        scene.render.engine=old_engine;scene.cycles.device=old_device;scene.cycles.samples=old_samples
        scene.render.bake.margin,scene.render.bake.use_clear,scene.render.bake.use_selected_to_active=old_bake
        for ob in old_selection:
            if ob.name in bpy.data.objects:ob.select_set(True)
        if old_active and old_active.name in bpy.data.objects:bpy.context.view_layer.objects.active=old_active

def unwrap_selected(margin=.02):
    objects=[ob for ob in bpy.context.selected_objects if ob.type=='MESH']
    if not objects:raise ValueError('Select mesh objects to unwrap')
    if bpy.context.object and bpy.context.object.mode!='OBJECT':bpy.ops.object.mode_set(mode='OBJECT')
    bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    try:bpy.ops.uv.smart_project(island_margin=margin)
    finally:bpy.ops.object.mode_set(mode='OBJECT')
