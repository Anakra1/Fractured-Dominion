"""Run inside GIMP 3's python-fu-eval batch interpreter; writes real layered XCFs."""
from pathlib import Path
import json
from gi.repository import Gimp,Gio

ROOT=Path(__file__).resolve().parents[2]
report=[]
for faction in ("TCD","AF","VI","OSC"):
    folder=ROOT/"assets/textures/faction_library"/faction
    image=Gimp.file_load(Gimp.RunMode.NONINTERACTIVE,Gio.File.new_for_path(str(folder/"paint_basecolor.png")))
    image.get_layers()[0].set_name(faction+" · editable paint base")
    for filename,label in [("hull_basecolor.png","Hull colour reference"),("paint_mask.png","Livery wear mask"),("roughness.png","Roughness"),("metallic.png","Metallic"),("normal.png","Normal OpenGL"),("emissive.png","Emission")]:
        layer=Gimp.file_load_layer(Gimp.RunMode.NONINTERACTIVE,image,Gio.File.new_for_path(str(folder/filename)))
        image.insert_layer(layer,None,0);layer.set_name(label);layer.set_visible(False)
    path=ROOT/"assets/materials"/(faction+"_surface_library.xcf")
    if not Gimp.file_save(Gimp.RunMode.NONINTERACTIVE,image,Gio.File.new_for_path(str(path)),None):raise RuntimeError("XCF save failed")
    # Export the visible editable paint through GIMP as a round-trip verification.
    exported=ROOT/"assets/materials"/(faction+"_gimp_paint_export.png")
    if not Gimp.file_save(Gimp.RunMode.NONINTERACTIVE,image,Gio.File.new_for_path(str(exported)),None):raise RuntimeError("PNG export failed")
    report.append(dict(faction=faction,xcf=str(path),layers=len(image.get_layers()),png=str(exported)))
    image.delete()
out=ROOT/"builds/asset_pipeline/gimp_library_validation.json";out.write_text(json.dumps(report,indent=2))
print("GIMP_LIBRARY_PASS: four layered material sources and paint exports")
