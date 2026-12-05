"""Deterministic textured PBR material library, incorporating licensed CC0 metal grain."""
from pathlib import Path
import bpy
import numpy as np
from fleet_catalog import ROOT, PALETTES

# Palette lists describe faction colours; material roles are deliberately separate.
# Crimson/orange are recognition accents, never the default recessed hull finish.
ROLE_INDICES={"TCD":[0,1,2,3,4],"AF":[0,1,1,0,3],"VI":[0,1,0,3,2],"OSC":[0,1,3,1,2]}
def role_colour(faction,role):
    value=PALETTES[faction][ROLE_INDICES[faction][["hull","paint","dark","steel","markings"].index(role)]]
    colour=np.array([int(value[i:i+2],16)/255 for i in (0,2,4)],np.float32)
    return colour*(.45 if role=="dark" and faction=="AF" else .7 if role=="dark" and faction=="VI" else 1)

def rgba_image(name, data, path, noncolor=False):
    height, width = data.shape[:2]
    image = bpy.data.images.new(name, width=width, height=height, alpha=True)
    # Write encoded RGB values unchanged; reload colour maps explicitly as sRGB.
    image.colorspace_settings.name = "Non-Color"
    if data.ndim == 2:
        rgba = np.ones((height, width, 4), np.float32); rgba[:, :, :3] = data[:, :, None]
    else:
        rgba = np.ones((height, width, 4), np.float32); rgba[:, :, :data.shape[2]] = data
    image.pixels.foreach_set(np.ascontiguousarray(rgba, dtype=np.float32).ravel())
    path.parent.mkdir(parents=True, exist_ok=True)
    image.filepath_raw = str(path); image.file_format = "PNG"; image.save()
    bpy.data.images.remove(image)

def generate_maps(size=1024,force=False):
    target = ROOT / "assets/textures/faction_library"
    if not force and (target / "OSC/orm.png").exists(): return
    rng = np.random.default_rng(62491)
    v, u = np.mgrid[0:size, 0:size].astype(np.float32) / size
    # Sparse inset panel seams, brushed grain, pitting and directional scratches.
    seam = ((np.mod(u, .5) < .006) | (np.mod(v + np.floor(u*2)*.25, .5) < .006)).astype(np.float32)
    wear = np.clip(rng.normal(.0, .13, (size,size)), -.35, .35)
    brush = rng.normal(0, .05, (size,1)) + np.sin(u*2400)*.022
    scratch = ((rng.random((size,size)) > .997) * rng.uniform(.1,.5,(size,size))).astype(np.float32)
    for n in range(1, 11): scratch = np.maximum(scratch, np.roll(scratch, n, axis=1) * .92)
    source = ROOT / "assets/textures/sources/ambientCG-Metal037/Metal037_1K-PNG_Color.png"
    metal_grain = np.ones((size,size), np.float32)*.6
    if source.exists():
        image = bpy.data.images.load(str(source), check_existing=True)
        image.scale(size,size); pixels = np.empty(size*size*4, np.float32); image.pixels.foreach_get(pixels)
        metal_grain = pixels.reshape(size,size,4)[:,:,:3].mean(axis=2)
    mottling = .84 + .13*np.sin(u*37+np.sin(v*19)*2)*np.cos(v*31) + .17*(metal_grain-.5)
    roughness = np.clip(.61 + wear*.35 + brush*.4 - scratch*.25 + seam*.2, .32, .92)
    mm_files=list((ROOT/"assets/materials/mm_export").glob("*roughness*.png"))
    if mm_files:
        mm=bpy.data.images.load(str(mm_files[0]),check_existing=True); mm.colorspace_settings.name="Non-Color"; mm.scale(size,size)
        values=np.empty(size*size*4,np.float32); mm.pixels.foreach_get(values); roughness=roughness*.6+values.reshape(size,size,4)[:,:,0]*.4
    height = brush*.04 + wear*.014 - seam*.12 + scratch*.018
    dy, dx = np.gradient(height)
    normal = np.dstack((-dx*18, -dy*18, np.ones_like(dx))); normal /= np.linalg.norm(normal,axis=2,keepdims=True); normal = normal*.5+.5
    mask = np.clip(.88 - scratch*2 - seam, 0, 1)
    for faction, colors in PALETTES.items():
        folder = target/faction
        for role in ["hull", "paint", "dark", "steel", "markings"]:
            color=role_colour(faction,role)
            # Keep paint muted, with narrow exposed-steel scratches and inset seams.
            base = color[None,None,:] * (mottling + wear*.13 + brush*.2)[:,:,None]
            base = base*(1-scratch[:,:,None]*.7) + np.array([.38,.39,.38])*scratch[:,:,None]*.7
            base *= (1-seam*.65)[:,:,None]
            rgba_image(f"{faction}_{role}_basecolor", np.clip(base,0,1), folder/f"{role}_basecolor.png")
        rgba_image(f"{faction}_roughness", roughness, folder/"roughness.png", True)
        rgba_image(f"{faction}_metallic", np.clip(.78 - seam*.3 + scratch*.12,0,1), folder/"metallic.png", True)
        rgba_image(f"{faction}_orm", np.dstack((np.ones_like(roughness),roughness,np.clip(.78-seam*.3+scratch*.12,0,1))),folder/"orm.png",True)
        rgba_image(f"{faction}_normal", normal, folder/"normal.png", True)
        rgba_image(f"{faction}_paint_mask", mask, folder/"paint_mask.png", True)
        emission = np.zeros((size,size,3),np.float32)
        emission[(np.mod(u,.25)<.012) & (v>.45) & (v<.49)] = np.array([.32,.55,.65])
        rgba_image(f"{faction}_emissive", emission, folder/"emissive.png")

def materials(faction):
    generate_maps()
    folder = ROOT / "assets/textures/faction_library" / faction
    result = {}
    for role in ["hull", "paint", "dark", "steel", "markings", "emissive"]:
        name = f"{faction}_{role.upper()}"
        mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        bsdf.inputs["Metallic"].default_value = .75
        bsdf.inputs["Roughness"].default_value = .65
        def texture(file, socket, noncolor=False):
            tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
            tex.image = bpy.data.images.load(str(folder/file), check_existing=True)
            tex.image.colorspace_settings.name = "Non-Color" if noncolor else "sRGB"
            mat.node_tree.links.new(tex.outputs["Color"], socket)
        if role == "emissive":
            bsdf.inputs["Base Color"].default_value = (.018,.035,.045,1)
            bsdf.inputs["Emission Color"].default_value = (.12,.30,.40,1)
            bsdf.inputs["Emission Strength"].default_value = 1.5
            texture("emissive.png", bsdf.inputs["Emission Color"])
        else:
            texture(f"{role}_basecolor.png", bsdf.inputs["Base Color"])
        orm=mat.node_tree.nodes.new("ShaderNodeTexImage"); orm.image=bpy.data.images.load(str(folder/"orm.png"),check_existing=True); orm.image.colorspace_settings.name="Non-Color"
        separate=mat.node_tree.nodes.new("ShaderNodeSeparateColor"); mat.node_tree.links.new(orm.outputs["Color"],separate.inputs["Color"])
        mat.node_tree.links.new(separate.outputs["Green"],bsdf.inputs["Roughness"]); mat.node_tree.links.new(separate.outputs["Blue"],bsdf.inputs["Metallic"])
        normal_tex = mat.node_tree.nodes.new("ShaderNodeTexImage"); normal_tex.image=bpy.data.images.load(str(folder/"normal.png"),check_existing=True); normal_tex.image.colorspace_settings.name="Non-Color"
        normal = mat.node_tree.nodes.new("ShaderNodeNormalMap"); normal.inputs["Strength"].default_value=.45
        mat.node_tree.links.new(normal_tex.outputs["Color"],normal.inputs["Color"]); mat.node_tree.links.new(normal.outputs["Normal"],bsdf.inputs["Normal"])
        mat["paint_mask_path"] = str(folder/"paint_mask.png")
        mat["customisable_role"] = role
        # A useful material-preview swatch when opened without shader rendering.
        mat.diffuse_color = tuple(role_colour(faction,role))+(1,) if role!="emissive" else (.31,.49,.55,1)
        result[role] = mat
    return result
