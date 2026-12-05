"""Reusable node materials; source licence records stay beside downloaded maps."""
import bpy
from pathlib import Path

ROLES={
 'gunmetal':('#303941',.92,.47),'olive':('#414633',.38,.57),
 'titanium':('#8b9198',.95,.34),'graphite':('#20262d',.78,.56),
 'ceramic':('#b9bcb8',.05,.44),'crimson':('#55252a',.38,.55),
 'yellow':('#a58635',.3,.6),'orange':('#805039',.3,.65),
 'steel':('#737b80',1,.36),'emissive':('#dea15b',.05,.4)}

def linear(hex_value):
    values=[int(hex_value[i:i+2],16)/255 for i in [1,3,5]]
    return tuple(v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4 for v in values)+(1,)

def library(project):
    return {role:make(role,Path(project)) for role in ROLES}

def make(role,project):
    name='FD_PBR_'+role
    if name in bpy.data.materials:return bpy.data.materials[name]
    colour,metal,rough=ROLES[role];mat=bpy.data.materials.new(name);mat.use_nodes=True
    mat.diffuse_color=linear(colour);mat['fd_material_role']=role;mat['fd_requires_bake']=True
    n=mat.node_tree.nodes;l=mat.node_tree.links;bs=n.get('Principled BSDF');bs.inputs['Base Color'].default_value=linear(colour);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=rough
    uv=n.new('ShaderNodeTexCoord');uv.label='UVs: reusable 4 m trim/material density'
    image=n.new('ShaderNodeTexImage');image.label='CC0 ambientCG Metal037 surface grain'
    path=project/'assets/textures/sources/ambientCG-Metal037/Metal037_1K-PNG_Color.png'
    if not path.exists():raise FileNotFoundError('CC0 source missing: '+str(path))
    image.image=bpy.data.images.load(str(path),check_existing=True);l.new(uv.outputs['UV'],image.inputs['Vector'])
    bw=n.new('ShaderNodeRGBToBW');l.new(image.outputs['Color'],bw.inputs[0])
    grain=n.new('ShaderNodeMapRange');grain.inputs['From Min'].default_value=0;grain.inputs['From Max'].default_value=1;grain.inputs['To Min'].default_value=.72;grain.inputs['To Max'].default_value=1.12;l.new(bw.outputs[0],grain.inputs['Value'])
    base=n.new('ShaderNodeMixRGB');base.blend_type='MULTIPLY';base.inputs[0].default_value=1;base.inputs[1].default_value=linear(colour);l.new(grain.outputs['Result'],base.inputs[2])
    # Periodic 4D coordinates avoid seams in the reusable procedural material tiles.
    separate=n.new('ShaderNodeSeparateXYZ');l.new(uv.outputs['UV'],separate.inputs[0]);trig=[]
    for axis in ['X','Y']:
        angle=n.new('ShaderNodeMath');angle.operation='MULTIPLY';angle.inputs[1].default_value=6.283185307;l.new(separate.outputs[axis],angle.inputs[0])
        for mode in ['SINE','COSINE']:
            node=n.new('ShaderNodeMath');node.operation=mode;l.new(angle.outputs[0],node.inputs[0]);trig.append(node)
    vector=n.new('ShaderNodeCombineXYZ')
    for i in range(3):l.new(trig[i].outputs[0],vector.inputs[i])
    noise=n.new('ShaderNodeTexNoise');noise.noise_dimensions='4D';noise.inputs['Scale'].default_value=12;noise.inputs['Detail'].default_value=3
    l.new(vector.outputs[0],noise.inputs['Vector']);l.new(trig[3].outputs[0],noise.inputs['W'])
    mask=n.new('ShaderNodeValToRGB');mask.label='Restrained chipped paint mask';mask.color_ramp.elements[0].position=.69;mask.color_ramp.elements[1].position=.77;l.new(noise.outputs['Fac'],mask.inputs[0])
    damage=n.new('ShaderNodeAttribute');damage.attribute_name='FD_BATTLE_DAMAGE';damage.label='Artist-directed damage attribute'
    maximum=n.new('ShaderNodeMath');maximum.operation='MAXIMUM';l.new(mask.outputs['Color'],maximum.inputs[0]);l.new(damage.outputs['Fac'],maximum.inputs[1])
    chipped=n.new('ShaderNodeMixRGB');l.new(maximum.outputs[0],chipped.inputs[0]);l.new(base.outputs[0],chipped.inputs[1]);chipped.inputs[2].default_value=linear('#59636a');l.new(chipped.outputs[0],bs.inputs['Base Color'])
    if role in {'olive','crimson','yellow','orange','ceramic'}:
        metallic=n.new('ShaderNodeMapRange');metallic.inputs['To Min'].default_value=metal;metallic.inputs['To Max'].default_value=.95;l.new(maximum.outputs[0],metallic.inputs['Value']);l.new(metallic.outputs[0],bs.inputs['Metallic'])
    roughness=n.new('ShaderNodeMapRange');roughness.inputs['To Min'].default_value=max(.2,rough-.07);roughness.inputs['To Max'].default_value=min(.9,rough+.12);l.new(noise.outputs['Fac'],roughness.inputs['Value']);l.new(roughness.outputs[0],bs.inputs['Roughness'])
    bump=n.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.13;bump.inputs['Distance'].default_value=.012;l.new(noise.outputs['Fac'],bump.inputs['Height']);l.new(bump.outputs['Normal'],bs.inputs['Normal'])
    if role=='orange':
        rust_path=project/'assets/textures/sources/PolyHaven-rusty_painted_metal/rusty_painted_metal_diff_1k.png'
        if rust_path.exists():
            rust=n.new('ShaderNodeTexImage');rust.image=bpy.data.images.load(str(rust_path),check_existing=True);rust.label='CC0 Poly Haven rusty_painted_metal';l.new(uv.outputs['UV'],rust.inputs['Vector'])
            mix=n.new('ShaderNodeMixRGB');mix.inputs[0].default_value=.35;l.new(chipped.outputs[0],mix.inputs[1]);l.new(rust.outputs[0],mix.inputs[2]);l.new(mix.outputs[0],bs.inputs['Base Color'])
    if role=='emissive':
        bs.inputs['Emission Color'].default_value=linear(colour);bs.inputs['Emission Strength'].default_value=3
    # Clear left-to-right shader layout for subsequent hand editing/Ucupaint work.
    for i,node in enumerate(n):node.location=((i%7)*230,-(i//7)*220)
    return mat

def baked_material(name,maps,emission_strength=3):
    mat=bpy.data.materials.new(name);mat.use_nodes=True;n=mat.node_tree.nodes;l=mat.node_tree.links;bs=n.get('Principled BSDF')
    for channel,socket in [('basecolor','Base Color'),('metallic','Metallic'),('roughness','Roughness'),('emissive','Emission Color')]:
        tex=n.new('ShaderNodeTexImage');tex.image=maps[channel];l.new(tex.outputs['Color'],bs.inputs[socket])
    normal=n.new('ShaderNodeNormalMap');normal.inputs['Strength'].default_value=1;tex=n.new('ShaderNodeTexImage');tex.image=maps['normal'];l.new(tex.outputs['Color'],normal.inputs['Color']);l.new(normal.outputs['Normal'],bs.inputs['Normal'])
    bs.inputs['Emission Strength'].default_value=emission_strength
    mat['fd_baked']=True;mat['fd_material_role']=name;return mat
