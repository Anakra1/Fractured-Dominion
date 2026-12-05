"""Fractured Dominion Asset Builder — local authoring tools, never a runtime dependency."""
import bpy,json
from pathlib import Path
from bpy.props import StringProperty,FloatProperty,IntProperty,EnumProperty,PointerProperty
from . import geometry as g,materials,components,baking,exporting,hybrid

bl_info={'name':'Fractured Dominion Asset Studio Preview','author':'Fractured Dominion','version':(0,2,0),'blender':(5,2,0),'category':'Object','location':'View3D > Sidebar > FD Assets'}
STAGES=[('01','01 / Silhouette'),('02','02 / Structure'),('03','03 / Armour'),('04','04 / Mechanics'),('05','05 / Materials'),('06','06 / Lighting'),('07','07 / Optimisation'),('08','08 / Godot export')]

def project(context):
    value=context.scene.fd_asset.project_root
    if value:return Path(bpy.path.abspath(value)).resolve()
    for parent in [Path.cwd(),*Path(__file__).resolve().parents]:
        if (parent/'src/Client/project.godot').exists():return parent
    raise ValueError('Choose the Fractured Dominion project folder')

def root(context):
    settings=context.scene.fd_asset
    if settings.asset_root and settings.asset_root.name in bpy.data.objects:return settings.asset_root
    col=g.collection('FD_ASSET_'+settings.asset_id);ob=g.empty(settings.asset_id,col=col);ob['fd_asset_root']=True;ob['status']='Creative review pending'
    scale=g.empty('AssetScale',ob,col=col);g.empty('LOD0',scale,col=col);settings.asset_root=ob;return ob

def authoring(context):
    asset=root(context);lod=next(x for x in asset.children_recursive if x.name=='LOD0')
    stage=context.scene.fd_asset.stage;parent=next((x for x in lod.children if x.get('fd_stage')==stage),None)
    if not parent:parent=g.empty('STAGE_'+dict(STAGES)[stage],lod);parent['fd_stage']=stage
    return parent

def active_mesh(context):
    if context.object is None or context.object.type!='MESH':raise ValueError('Select a mesh first')
    return context.object

def activate(ob):
    if bpy.context.object and bpy.context.object.mode!='OBJECT':bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob

class FDSettings(bpy.types.PropertyGroup):
    project_root:StringProperty(name='Project',subtype='DIR_PATH')
    asset_id:StringProperty(name='Asset ID',default='TCD_AsterAnchorage_R02')
    asset_root:PointerProperty(type=bpy.types.Object,name='Editable root')
    reference:StringProperty(name='Concept artwork',subtype='FILE_PATH')
    stage:EnumProperty(name='Production stage',items=[(k,v,'') for k,v in STAGES],default='01')
    profile_json:StringProperty(name='Profile stations',default='[[-4,2,1,0],[0,3,2,0],[4,1,1,0]]',description='JSON stations [Y, full width, full height, Z centre, optional X centre] in metres')
    role:EnumProperty(name='Material role',items=[(k,k.replace('_',' ').title(),'') for k in materials.ROLES])
    component:EnumProperty(name='Component',items=[(k,k.title(),'') for k in components.KINDS])
    thickness:FloatProperty(name='Armour thickness',default=.12,min=.001,unit='LENGTH')
    gap:FloatProperty(name='Panel stand-off',default=.03,min=0,unit='LENGTH')
    density:FloatProperty(name='Masked kit density',default=.04,min=0,max=20)
    seed:IntProperty(name='Detail seed',default=7,min=0)
    bake_size:EnumProperty(name='PBR resolution',items=[('512','512 / test',''),('1024','1K / production',''),('2048','2K / hero','')],default='1024')
    kit_collection:PointerProperty(type=bpy.types.Collection,name='Detail kit')
    output:StringProperty(name='Asset output folder',subtype='DIR_PATH',default='//')
    model_path:StringProperty(name='Source model',subtype='FILE_PATH')
    import_length:FloatProperty(name='Working length (metres)',default=80,min=.01)
    import_axis:EnumProperty(name='Source length axis',items=[('0','X',''),('1','Y',''),('2','Z','')],default='1')

class FD_OT_ImportModel(bpy.types.Operator):
    bl_idname='fd_asset.import_working_copy';bl_label='Import model as editable working copy';bl_options={'REGISTER','UNDO'}
    def execute(self,c):
        holder=None
        try:
            s=c.scene.fd_asset;path=Path(bpy.path.abspath(s.model_path));holder=g.empty('IMPORT_'+path.stem)
            objects=hybrid.import_model(path,holder);stats=hybrid.centre_and_scale(holder,objects,s.import_length,int(s.import_axis))
            matrix=holder.matrix_world.copy();holder.parent=authoring(c);holder.matrix_world=matrix
            holder['fd_source_path']=str(path.resolve());holder['inspection']=json.dumps(stats)
            activate(holder);self.report({'INFO'},f"Working copy: {stats['triangles']:,} triangles, {stats['meshes_without_uv']} meshes need UVs");return {'FINISHED'}
        except Exception as error:
            if holder:
                for ob in list(holder.children_recursive):bpy.data.objects.remove(ob,do_unlink=True)
                bpy.data.objects.remove(holder,do_unlink=True)
            self.report({'ERROR'},str(error));return {'CANCELLED'}

class FDOperator:
    def run(self,context):raise NotImplementedError
    def execute(self,context):
        try:self.run(context);return {'FINISHED'}
        except Exception as error:self.report({'ERROR'},str(error));return {'CANCELLED'}

class FD_OT_Reference(FDOperator,bpy.types.Operator):
    bl_idname='fd_asset.load_reference';bl_label='Load concept reference';bl_options={'REGISTER','UNDO'}
    def run(self,c):
        path=Path(bpy.path.abspath(c.scene.fd_asset.reference))
        if not path.is_file():raise ValueError('Choose the approved concept image')
        image=bpy.data.images.load(str(path),check_existing=True);image.pack()
        col=g.collection('FD_REFERENCES');ob=g.empty('REFERENCE_'+path.stem,col=col);ob.empty_display_type='IMAGE';ob.data=image;ob.empty_display_size=20;ob.empty_image_depth='BACK';ob.hide_render=True
        ob['reference_only']=True;root(c)['reference']=str(path);activate(ob)

class FD_OT_Profile(FDOperator,bpy.types.Operator):
    bl_idname='fd_asset.add_profile';bl_label='Build editable profile section';bl_options={'REGISTER','UNDO'}
    def run(self,c):
        ob=g.profile('Custom hull section',json.loads(c.scene.fd_asset.profile_json),material=materials.library(project(c))[c.scene.fd_asset.role],parent=authoring(c),bevel=.06);activate(ob)

class FD_OT_Component(FDOperator,bpy.types.Operator):
    bl_idname='fd_asset.add_component';bl_label='Add mechanical assembly';bl_options={'REGISTER','UNDO'}
    def run(self,c):
        col=g.collection('FD_COMPONENT');ob=components.build(c.scene.fd_asset.component,'COMP_'+c.scene.fd_asset.component,authoring(c),col,materials.library(project(c)));ob.location=c.scene.cursor.location;activate(ob)

class FD_OT_Armour(FDOperator,bpy.types.Operator):
    bl_idname='fd_asset.extract_armour';bl_label='Armour from selected faces';bl_options={'REGISTER','UNDO'}
    def run(self,c):
        ob=g.armour_from_selection(active_mesh(c),c.scene.fd_asset.thickness,c.scene.fd_asset.gap,materials.library(project(c))[c.scene.fd_asset.role]);activate(ob)

class FD_OT_Recess(FDOperator,bpy.types.Operator):
    bl_idname='fd_asset.boolean_recess';bl_label='Editable recess from cutter';bl_options={'REGISTER','UNDO'}
    def run(self,c):
        target=active_mesh(c);cutters=[x for x in c.selected_objects if x!=target and x.type=='MESH']
        if not cutters:raise ValueError('Select a cutter and make the receiving mesh active')
        for cutter in cutters:g.recess(target,cutter)

class FD_OT_Material(FDOperator,bpy.types.Operator):
    bl_idname='fd_asset.assign_material';bl_label='Assign faction PBR role';bl_options={'REGISTER','UNDO'}
    def run(self,c):
        mat=materials.library(project(c))[c.scene.fd_asset.role]
        for ob in c.selected_objects:
            if ob.type=='MESH':ob.data.materials.clear();ob.data.materials.append(mat)

class FD_OT_Pipe(FDOperator,bpy.types.Operator):
    bl_idname='fd_asset.pipe_from_vertices';bl_label='Pipe from selected vertices';bl_options={'REGISTER','UNDO'}
    def run(self,c):
        source=active_mesh(c)
        if source.mode=='EDIT':source.update_from_editmode()
        points=[source.matrix_world@v.co for v in source.data.vertices if v.select]
        ob=g.pipe_curve('FD coolant conduit',points,c.scene.fd_asset.thickness,materials.library(project(c))['steel']);activate(ob)

class FD_OT_Greebles(FDOperator,bpy.types.Operator):
    bl_idname='fd_asset.masked_greebles';bl_label='Geometry Nodes / masked detail kit';bl_options={'REGISTER','UNDO'}
    def run(self,c):
        s=c.scene.fd_asset
        if not s.kit_collection:raise ValueError('Choose the reusable detail collection')
        g.masked_greebles(active_mesh(c),s.kit_collection,s.density,s.seed)

class FD_OT_UV(FDOperator,bpy.types.Operator):
    bl_idname='fd_asset.unwrap';bl_label='Unwrap selected meshes';bl_options={'REGISTER','UNDO'}
    def run(self,c):baking.unwrap_selected()

class FD_OT_Bake(FDOperator,bpy.types.Operator):
    bl_idname='fd_asset.bake_library';bl_label='Bake portable PBR library'
    def run(self,c):
        directory=project(c)/'assets/production/material_library';baking.bake_library(project(c),directory,int(c.scene.fd_asset.bake_size));self.report({'INFO'},'PBR maps baked to '+str(directory))

class FD_OT_Collisions(FDOperator,bpy.types.Operator):
    bl_idname='fd_asset.collision_proxies';bl_label='Convex proxies from selected meshes';bl_options={'REGISTER','UNDO'}
    def run(self,c):
        selected=[x for x in c.selected_objects if x.type=='MESH'];parent=g.empty('COLLISIONS',root(c));col=g.collection('FD_COLLISIONS')
        for ob in selected:g.convex_proxy(ob,col,parent)

class FD_OT_LODs(FDOperator,bpy.types.Operator):
    bl_idname='fd_asset.preview_lods';bl_label='Generate evaluated LOD review'
    def run(self,c):
        _,_,_,counts=exporting.generate_lods(root(c));self.report({'INFO'},'LOD triangles: '+str(counts))

class FD_OT_Export(FDOperator,bpy.types.Operator):
    bl_idname='fd_asset.export_glb';bl_label='Save source + textured GLB'
    def run(self,c):
        baked={key:bpy.data.materials.get('FD_BAKED_'+key) for key in materials.ROLES};baked={k:v for k,v in baked.items() if v}
        if not baked:raise ValueError('Bake PBR materials before the textured game export')
        path=project(c)/'assets/production'/c.scene.fd_asset.asset_id;exporting.export_asset(root(c),path,baked,c.scene.fd_asset.reference)

class FD_OT_Render(FDOperator,bpy.types.Operator):
    bl_idname='fd_asset.render_review';bl_label='Render six neutral inspection views'
    def run(self,c):exporting.render_views(root(c),project(c)/'assets/production'/c.scene.fd_asset.asset_id/'review')

class FD_PT_Assets(bpy.types.Panel):
    bl_label='Fractured Dominion Asset Studio Preview';bl_idname='FD_PT_asset_builder';bl_space_type='VIEW_3D';bl_region_type='UI';bl_category='FD Assets'
    def draw(self,c):
        l=self.layout;s=c.scene.fd_asset;l.prop(s,'project_root');l.prop(s,'asset_id');l.prop(s,'asset_root');l.prop(s,'reference');l.operator('fd_asset.load_reference');l.prop(s,'stage')
        box=l.box();box.label(text='Hybrid source library');box.prop(s,'model_path');box.prop(s,'import_length');box.prop(s,'import_axis');box.operator('fd_asset.import_working_copy')
        box=l.box();box.label(text='Reference-led geometry');box.prop(s,'profile_json');box.operator('fd_asset.add_profile');box.prop(s,'component');box.operator('fd_asset.add_component')
        box=l.box();box.label(text='Armour and mechanics');box.prop(s,'thickness');box.prop(s,'gap');box.operator('fd_asset.extract_armour');box.operator('fd_asset.boolean_recess');box.operator('fd_asset.pipe_from_vertices');box.prop(s,'kit_collection');box.prop(s,'density');box.prop(s,'seed');box.operator('fd_asset.masked_greebles')
        box=l.box();box.label(text='PBR / UV / game delivery');box.prop(s,'role');box.operator('fd_asset.assign_material');box.operator('fd_asset.unwrap');box.prop(s,'bake_size');box.operator('fd_asset.bake_library');box.operator('fd_asset.collision_proxies');box.operator('fd_asset.preview_lods');box.operator('fd_asset.render_review');box.operator('fd_asset.export_glb')

CLASSES=[FDSettings,FD_OT_ImportModel,FD_OT_Reference,FD_OT_Profile,FD_OT_Component,FD_OT_Armour,FD_OT_Recess,FD_OT_Material,FD_OT_Pipe,FD_OT_Greebles,FD_OT_UV,FD_OT_Bake,FD_OT_Collisions,FD_OT_LODs,FD_OT_Export,FD_OT_Render,FD_PT_Assets]
def register():
    for cls in CLASSES:bpy.utils.register_class(cls)
    bpy.types.Scene.fd_asset=PointerProperty(type=FDSettings)
def unregister():
    del bpy.types.Scene.fd_asset
    for cls in reversed(CLASSES):bpy.utils.unregister_class(cls)
