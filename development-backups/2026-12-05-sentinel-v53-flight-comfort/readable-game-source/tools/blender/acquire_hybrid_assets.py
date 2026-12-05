"""Small, licensed review library. Downloads data only; never executes archive content."""
from pathlib import Path, PurePosixPath
import hashlib, json, struct, urllib.request, zipfile

ROOT=Path(__file__).resolve().parents[2]
LIB=ROOT/'assets/source_models'
MANIFEST=LIB/'acquisition_manifest.json'
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def checked_glb(data):
    if len(data)<20 or data[:4]!=b'glTF':raise ValueError('Response is not a binary glTF model')
    version,length=struct.unpack_from('<II',data,4)
    if version!=2 or length!=len(data):raise ValueError('Invalid GLB length/version')
    size,kind=struct.unpack_from('<II',data,12)
    if kind!=0x4E4F534A:raise ValueError('Missing glTF JSON chunk')
    doc=json.loads(data[20:20+size]);return doc
def safe_extract_models(archive,target):
    target=target.resolve();target.mkdir(parents=True,exist_ok=True)
    with zipfile.ZipFile(archive) as z:
        if z.testzip():raise ValueError('Damaged ZIP')
        if sum(x.file_size for x in z.infolist())>300_000_000:raise ValueError('Archive exceeds review limit')
        for item in z.infolist():
            relative=PurePosixPath(item.filename.replace('\\','/'))
            if relative.is_absolute() or '..' in relative.parts or ':' in item.filename:raise ValueError('Unsafe ZIP path')
            if (item.external_attr>>16)&0o170000==0o120000:raise ValueError('Archive symlink rejected')
            if item.is_dir() or relative.suffix.lower()!='.fbx':continue
            path=target.joinpath(*relative.parts).resolve()
            if not path.is_relative_to(target):raise ValueError('ZIP path escapes destination')
            path.parent.mkdir(parents=True,exist_ok=True)
            payload=z.read(item)
            if path.exists():
                if hashlib.sha256(path.read_bytes()).digest()!=hashlib.sha256(payload).digest():raise ValueError('Existing source differs from original archive: '+str(relative))
            else:path.write_bytes(payload)
    return sorted(target.rglob('*.fbx'))
def acquire():
    LIB.mkdir(parents=True,exist_ok=True);entries=[]
    candidates=[
        ('vinish_dreadnought','Dreadnought','vinish.dev','https://vinish.dev/free-3d-models/capital-starships','https://vinish-models.pages.dev/capital-starships/dreadnought.glb','CC-BY-4.0'),
        ('vinish_strike_frigate','Strike Frigate','vinish.dev','https://vinish.dev/free-3d-models/capital-starships','https://vinish-models.pages.dev/capital-starships/strike-frigate.glb','CC-BY-4.0'),
        ('scifi_freighter','Sci-Fi Freighter','tevy','https://tevy.dev/models/scifi-freighter','https://tevy.dev/models/scifi-freighter/v1/lod0.glb','CC0-1.0')]
    for ident,name,creator,source,url,licence in candidates:
        folder=LIB/'spacecraft'/ident;folder.mkdir(parents=True,exist_ok=True);path=folder/'source.glb'
        entry=dict(id=ident,name=name,creator=creator,source_url=source,download_url=url,licence=licence,commercial_use=True,modification=True,attribution_required=licence.startswith('CC-BY'),format='GLB',local_path=str(path.relative_to(ROOT)),import_status='pending',quality='unreviewed')
        try:
            if not path.exists():
                with urllib.request.urlopen(url,timeout=30) as response:
                    data=response.read(30_000_001)
                    if response.status!=200 or len(data)>30_000_000:raise ValueError('Response exceeds review limit or failed')
                    checked_glb(data);path.write_bytes(data)
            doc=checked_glb(path.read_bytes());entry.update(download_status='verified',file_size=path.stat().st_size,sha256=sha(path),embedded_copyright=doc.get('asset',{}).get('copyright',''))
        except Exception as error:entry.update(download_status='failed',error=str(error))
        (folder/'source_licence.json').write_text(json.dumps(entry,indent=2));entries.append(entry)
    original=Path('D:/Googlebackup/Designersoup Kitbash Components.zip')
    if original.exists():
        files=safe_extract_models(original,LIB/'kitbash/designersoup')
        entries.append(dict(id='designersoup',name='Free Kitbash Parts',creator='designersoup',source_url='https://designersoup.itch.io/free-kitbash-parts',licence='CC-BY-4.0',commercial_use=True,modification=True,attribution_required=True,format='FBX',original_archive=str(original),sha256=sha(original),file_size=original.stat().st_size,model_count=len(files),download_status='reused_existing_archive',import_status='pending',quality='unreviewed',local_path=str((LIB/'kitbash/designersoup').relative_to(ROOT))))
    for name,url,status in [
        ('Assault Frigate','https://sketchfab.com/3d-models/assault-frigate-model-3602f36759714da29d3a21d760aeaabc','EXCLUDED: creator description identifies Star Wars Rebel Assault Frigate; franchise fan art'),
        ('Rotor Nexus','https://sketchfab.com/3d-models/sci-fi-space-station-rotor-nexus-bed59d60b4c24c528737e3a505e124c5','source access blocked; licence/download not verified'),
        ('Orion Republic','https://pinshape.com/items/52279','CC0 listed on creator page; download requires login')]:entries.append(dict(name=name,source_url=url,download_status='not_downloaded',reason=status,production_use=False))
    if MANIFEST.exists():
        previous=json.loads(MANIFEST.read_text())
        for entry in entries:
            old=next((a for a in previous['assets'] if a.get('source_url')==entry.get('source_url')),None)
            if old and old.get('sha256')==entry.get('sha256'):
                for key in ['import_status','import_error','geometry','quality','preview']:
                    if key in old:entry[key]=old[key]
        known={entry.get('source_url') for entry in entries}
        entries.extend(a for a in previous['assets'] if a.get('source_url') not in known)
    MANIFEST.write_text(json.dumps(dict(schema_version=1,review_status='candidate library; no artistic approval',assets=entries),indent=2))
    print(json.dumps([{'name':x['name'],'status':x['download_status']} for x in entries],indent=2))
if __name__=='__main__':acquire()
