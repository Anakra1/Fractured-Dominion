"""Restore this checkpoint to a NEW empty directory; Python 3.10+ and Git required."""
import argparse,hashlib,json,subprocess,zipfile
from pathlib import Path

def restore(destination):
    stage=Path(__file__).resolve().parent
    manifest=json.loads((stage/'backup-manifest.json').read_text())
    destination=Path(destination).resolve()
    if destination.exists() and any(destination.iterdir()):raise SystemExit('Choose a new or empty restore directory.')
    destination.mkdir(parents=True,exist_ok=True)
    archive_dir=destination/'archives';archive_dir.mkdir()
    for archive in manifest['archives']:
        output=archive_dir/archive['name'];whole=hashlib.sha256()
        with output.open('wb') as sink:
            for part in archive['parts']:
                source=stage/part['file'];data=source.read_bytes()
                if len(data)!=part['bytes'] or hashlib.sha256(data).hexdigest()!=part['sha256']:raise SystemExit('Backup part missing or damaged: '+source.name)
                sink.write(data);whole.update(data)
        if whole.hexdigest()!=archive['sha256']:raise SystemExit('Archive checksum failed: '+archive['name'])
    bundle=archive_dir/'game-history.bundle'
    subprocess.run(['git','clone','--branch',manifest['game_tag'],str(bundle),str(destination/'game')],check=True)
    subprocess.run(['git','bundle','verify',str(bundle)],cwd=destination/'game',check=True)
    head=subprocess.check_output(['git','rev-parse','HEAD'],cwd=destination/'game').decode().strip()
    if head!=manifest['game_commit']:raise SystemExit('Restored game commit mismatch')
    with zipfile.ZipFile(archive_dir/'asset-studio-concepts.zip') as z:z.extractall(destination/'asset-studio-concepts')
    cc=stage/manifest['command_centre_source']['file']
    with cc.open('rb') as source:
        if hashlib.file_digest(source,'sha256').hexdigest()!=manifest['command_centre_source']['sha256']:raise SystemExit('Command Centre checksum failed')
    with zipfile.ZipFile(cc) as z:z.extractall(destination/'command-centre-source')
    print('Restored verified game checkpoint, concept history and Command Centre source to',destination)

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('destination');restore(parser.parse_args().destination)
