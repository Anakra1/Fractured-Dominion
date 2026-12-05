"""Data-only model import and measured working copies for the hybrid workflow."""
from pathlib import Path
import bpy, math
from mathutils import Vector, Matrix

FORMATS={'.glb','.gltf','.fbx','.obj','.stl','.ply','.blend'}
def bounds(objects):
    bpy.context.view_layer.update()
    points=[o.matrix_world@Vector(c) for o in objects if o.type=='MESH' for c in o.bound_box]
    if not points:raise ValueError('Imported asset contains no mesh geometry')
    return Vector([min(v[i] for v in points) for i in range(3)]),Vector([max(v[i] for v in points) for i in range(3)])
def inspect(objects):
    lo,hi=bounds(objects);triangles=0;materials=set();meshes=[o for o in objects if o.type=='MESH']
    for ob in meshes:
        ob.data.calc_loop_triangles();triangles+=len(ob.data.loop_triangles)
        materials.update(m.name for m in ob.data.materials if m)
    return dict(mesh_count=len(meshes),triangles=triangles,dimensions=list(hi-lo),materials=sorted(materials),meshes_without_uv=sum(not bool(o.data.uv_layers) for o in meshes),components=[o.name for o in objects if o.parent not in objects])
def import_model(path,parent=None):
    path=Path(path).resolve()
    if not path.is_file() or path.suffix.lower() not in FORMATS:raise ValueError('Choose an existing supported model file')
    before=set(bpy.data.objects);suffix=path.suffix.lower()
    try:
        if suffix in {'.glb','.gltf'}:bpy.ops.import_scene.gltf(filepath=str(path))
        elif suffix=='.fbx':bpy.ops.import_scene.fbx(filepath=str(path),use_anim=False)
        elif suffix=='.obj':bpy.ops.wm.obj_import(filepath=str(path))
        elif suffix=='.stl':bpy.ops.wm.stl_import(filepath=str(path))
        elif suffix=='.ply':bpy.ops.wm.ply_import(filepath=str(path))
        else:
            with bpy.data.libraries.load(str(path),link=False) as (source,target):target.objects=source.objects
            for ob in target.objects:
                if ob:bpy.context.scene.collection.objects.link(ob)
    except Exception:
        for ob in set(bpy.data.objects)-before:bpy.data.objects.remove(ob,do_unlink=True)
        raise
    objects=list(set(bpy.data.objects)-before)
    if not any(o.type=='MESH' for o in objects):
        for ob in objects:bpy.data.objects.remove(ob,do_unlink=True)
        raise ValueError('Source has no usable mesh')
    for ob in objects:
        ob['fd_source_path']=str(path);ob['fd_imported']=True
        if parent and ob.parent not in objects:
            matrix=ob.matrix_world.copy();ob.parent=parent;ob.matrix_world=matrix
        if ob.type in {'LIGHT','CAMERA'}:ob.hide_render=True
    return objects
def centre_and_scale(root,objects,length=80,axis=1):
    if not math.isfinite(length) or length<=0:raise ValueError('Length must be positive and finite')
    if axis not in {0,1,2}:raise ValueError('Choose an X, Y or Z length axis')
    if any(ob.parent!=root and ob.parent not in objects for ob in objects):raise ValueError('Working copy must be parented to the normalization root')
    lo,hi=bounds(objects);extent=(hi-lo)[axis]
    if extent<1e-6:raise ValueError('Cannot scale degenerate geometry')
    centre=(lo+hi)*.5
    # One world-space transform preserves the hierarchy, including translated parents.
    transform=Matrix.Translation(root.matrix_world.translation)@Matrix.Scale(length/extent,4)@Matrix.Translation(-centre)
    root.matrix_world=transform@root.matrix_world;bpy.context.view_layer.update()
    return inspect(objects)
