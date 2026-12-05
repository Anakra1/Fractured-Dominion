"""Metre-scale authoring primitives with explicit engineering roles.
No random hull generation. Reference proportions belong in an asset recipe.
"""
import bpy,bmesh,math
from mathutils import Vector,Matrix

def empty(name,parent=None,location=(0,0,0),col=None):
    ob=bpy.data.objects.new(name,None);(col or bpy.context.scene.collection).objects.link(ob)
    ob.parent=parent;ob.location=location;return ob

def collection(name,parent=None):
    col=bpy.data.collections.new(name);(parent or bpy.context.scene.collection).children.link(col);return col

def mesh(name,vertices,faces,material=None,parent=None,col=None,bevel=0):
    data=bpy.data.meshes.new(name);data.from_pydata(vertices,[],faces);data.update()
    ob=bpy.data.objects.new(name,data);(col or bpy.context.scene.collection).objects.link(ob);ob.parent=parent
    if material:data.materials.append(material)
    uv=data.uv_layers.new(name='UVMap')
    for face in data.polygons:
        axis=max(range(3),key=lambda i:abs(face.normal[i]));axes=[i for i in range(3) if i!=axis]
        for index in face.loop_indices:
            p=data.vertices[data.loops[index].vertex_index].co;uv.data[index].uv=(p[axes[0]]*.25,p[axes[1]]*.25)
    if bevel:
        mod=ob.modifiers.new('FD / machined edge radius','BEVEL');mod.width=bevel;mod.segments=2
        normal=ob.modifiers.new('FD / weighted hard-surface normals','WEIGHTED_NORMAL');normal.keep_sharp=True
    ob['fd_authored']=True;return ob

def box(name,centre,size,**kwargs):
    c=Vector(centre);s=Vector(size)*.5
    vertices=[c+Vector((x*s.x,y*s.y,z*s.z)) for x,y,z in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]]
    return mesh(name,vertices,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],**kwargs)

def profile(name,sections,**kwargs):
    """Longitudinal loft: (y, full width, full height, z centre, optional x centre)."""
    if len(sections)<2:raise ValueError('A hull profile requires at least two stations')
    if any(sections[i][0]>=sections[i+1][0] for i in range(len(sections)-1)):raise ValueError('Profile stations must increase along +Y')
    vertices=[]
    outline=[(-.7,-1),(.7,-1),(1,-.65),(1,.65),(.7,1),(-.7,1),(-1,.65),(-1,-.65)]
    for station in sections:
        y,w,h,z=station[:4];x=station[4] if len(station)>4 else 0
        if w<=0 or h<=0 or not all(math.isfinite(v) for v in station):raise ValueError('Invalid profile dimensions')
        vertices.extend([(x+u*w*.5,y,z+v*h*.5) for u,v in outline])
    faces=[tuple(reversed(range(8))),tuple(range((len(sections)-1)*8,len(sections)*8))]
    for j in range(len(sections)-1):
        for i in range(8):faces.append((j*8+i,j*8+(i+1)%8,(j+1)*8+(i+1)%8,(j+1)*8+i))
    return mesh(name,vertices,faces,**kwargs)

def plate(name,outline,z,thickness,**kwargs):
    if len(outline)<3 or thickness<=0:raise ValueError('Armour requires an outline and positive thickness')
    n=len(outline);v=[(x,y,z+dz) for dz in [0,thickness] for x,y in outline]
    return mesh(name,v,[tuple(reversed(range(n))),tuple(range(n,n*2))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],**kwargs)

def tube(name,start,end,radius,end_radius=None,sides=12,**kwargs):
    a,c=Vector(start),Vector(end);direction=c-a
    if direction.length<1e-8 or radius<=0:raise ValueError('Invalid pipe length/radius')
    axis=direction.normalized();u=axis.cross(Vector((0,0,1)) if abs(axis.z)<.9 else Vector((1,0,0))).normalized();v=axis.cross(u)
    vertices=[p+(u*math.cos(i*math.tau/sides)+v*math.sin(i*math.tau/sides))*r for p,r in [(a,radius),(c,radius if end_radius is None else end_radius)] for i in range(sides)]
    faces=[tuple(reversed(range(sides))),tuple(range(sides,sides*2))]+[(i,(i+1)%sides,(i+1)%sides+sides,i+sides) for i in range(sides)]
    return mesh(name,vertices,faces,**kwargs)

def pipe_curve(name,points,radius=.08,material=None,parent=None,col=None):
    if len(points)<2:raise ValueError('Select at least two pipe control points')
    data=bpy.data.curves.new(name,'CURVE');data.dimensions='3D';data.bevel_depth=radius;data.bevel_resolution=2
    spline=data.splines.new('BEZIER');spline.bezier_points.add(len(points)-1)
    for point,position in zip(spline.bezier_points,points):point.co=position;point.handle_left_type='AUTO';point.handle_right_type='AUTO'
    ob=bpy.data.objects.new(name,data);(col or bpy.context.scene.collection).objects.link(ob);ob.parent=parent
    if material:data.materials.append(material)
    ob['fd_authored']=True;return ob

def recess(target,cutter,solver='EXACT'):
    mod=target.modifiers.new('FD / editable mechanical recess','BOOLEAN');mod.operation='DIFFERENCE';mod.solver=solver;mod.object=cutter
    cutter.display_type='WIRE';cutter.hide_render=True;cutter['fd_cutter']=True;return mod

def socket(name,position,parent,kind,col=None):
    ob=empty(name,parent,position,col);ob['socket_type']=kind;ob['interface_version']=1;ob.empty_display_type='ARROWS';ob.empty_display_size=.3;return ob

def armour_from_selection(source,thickness=.12,gap=.03,material=None):
    if source.mode=='EDIT':source.update_from_editmode()
    faces=[p for p in source.data.polygons if p.select]
    if not faces:raise ValueError('Select the faces to turn into separate armour plates')
    vertices=[];polygons=[]
    for face in faces:
        start=len(vertices);points=[source.data.vertices[i].co+face.normal*gap for i in face.vertices]
        n=len(points);vertices+=points+[p+face.normal*thickness for p in points]
        polygons+=[tuple(start+i for i in reversed(range(n))),tuple(start+n+i for i in range(n))]
        polygons +=[(start+i,start+(i+1)%n,start+(i+1)%n+n,start+i+n) for i in range(n)]
    ob=mesh(source.name+'_Armour',vertices,polygons,material,source.parent,bevel=min(thickness*.2,.04));ob.matrix_world=source.matrix_world.copy();return ob

def evaluated_meshes(objects,col,parent=None):
    """Snapshot a batch without applying modifiers to the editable originals."""
    graph=bpy.context.evaluated_depsgraph_get();copies=[]
    for ob in objects:
        if ob.type not in {'MESH','CURVE'} or ob.get('fd_cutter'):continue
        data=bpy.data.meshes.new_from_object(ob.evaluated_get(graph),preserve_all_data_layers=True,depsgraph=graph)
        dup=bpy.data.objects.new(ob.name+'_Export',data);col.objects.link(dup);dup.parent=parent;dup.matrix_world=ob.matrix_world.copy()
        bm=bmesh.new();bm.from_mesh(data);bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.to_mesh(data);bm.free();copies.append(dup)
    return copies

def masked_greebles(target,kit_collection,density=.04,seed=0,mask='FD_DETAIL_MASK'):
    """The artist paints the mask; an unpainted hull gets no random clutter."""
    if mask not in target.vertex_groups:raise ValueError('Create and paint vertex group '+mask+' first')
    group=bpy.data.node_groups.new('FD / masked mechanical kit distribution','GeometryNodeTree')
    group.interface.new_socket(name='Geometry',in_out='INPUT',socket_type='NodeSocketGeometry');group.interface.new_socket(name='Geometry',in_out='OUTPUT',socket_type='NodeSocketGeometry')
    n=group.nodes;l=group.links;inp=n.new('NodeGroupInput');out=n.new('NodeGroupOutput')
    attr=n.new('GeometryNodeInputNamedAttribute');attr.data_type='FLOAT';attr.inputs['Name'].default_value=mask
    multiply=n.new('ShaderNodeMath');multiply.operation='MULTIPLY';multiply.inputs[1].default_value=density;l.new(attr.outputs['Attribute'],multiply.inputs[0])
    points=n.new('GeometryNodeDistributePointsOnFaces');points.inputs['Seed'].default_value=seed;l.new(inp.outputs['Geometry'],points.inputs['Mesh']);l.new(multiply.outputs[0],points.inputs['Density'])
    kit=n.new('GeometryNodeCollectionInfo');kit.inputs['Collection'].default_value=kit_collection;kit.inputs['Separate Children'].default_value=False
    instance=n.new('GeometryNodeInstanceOnPoints');instance.inputs['Pick Instance'].default_value=False
    l.new(points.outputs['Points'],instance.inputs['Points']);l.new(points.outputs['Rotation'],instance.inputs['Rotation']);l.new(kit.outputs['Instances'],instance.inputs['Instance'])
    real=n.new('GeometryNodeRealizeInstances');l.new(instance.outputs['Instances'],real.inputs['Geometry'])
    join=n.new('GeometryNodeJoinGeometry');l.new(inp.outputs['Geometry'],join.inputs['Geometry']);l.new(real.outputs['Geometry'],join.inputs['Geometry']);l.new(join.outputs['Geometry'],out.inputs['Geometry'])
    mod=target.modifiers.new('FD / mask-directed mechanical details','NODES');mod.node_group=group;return mod

def convex_proxy(source,col,parent=None):
    graph=bpy.context.evaluated_depsgraph_get();data=bpy.data.meshes.new_from_object(source.evaluated_get(graph))
    bm=bmesh.new();bm.from_mesh(data)
    bmesh.ops.delete(bm,geom=list(bm.faces),context='FACES_ONLY')
    for edge in list(bm.edges):bm.edges.remove(edge)
    bmesh.ops.convex_hull(bm,input=list(bm.verts),use_existing_faces=False)
    # Keep only the hull faces; remove interior remnants left by the hull operation.
    interior=[v for v in bm.verts if not v.link_faces]
    if interior:bmesh.ops.delete(bm,geom=interior,context='VERTS')
    bm.to_mesh(data);bm.free();ob=bpy.data.objects.new('COLLISION_'+source.name,data);col.objects.link(ob);ob.parent=parent;ob.matrix_world=source.matrix_world.copy();ob.hide_render=True;ob.display_type='WIRE';return ob
