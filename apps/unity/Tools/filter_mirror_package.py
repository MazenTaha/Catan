"""Keep Mirror middleware and its licenses, excluding third-party sample game art."""
import argparse
import hashlib
from pathlib import Path, PurePosixPath
import tarfile

parser = argparse.ArgumentParser()
parser.add_argument('source', type=Path)
parser.add_argument('destination', type=Path)
parser.add_argument('--project', type=Path, help='Install the filtered assets in an existing Catnight Unity project.')
args = parser.parse_args()
expected = '8c622bacba2c06e417bf3f28c8247eaed9a0ad824467baaed23eadb06d3c7570'
if hashlib.sha256(args.source.read_bytes()).hexdigest() != expected:
    raise SystemExit('Expected the unmodified official Mirror 96.11.6 Unity package.')

with tarfile.open(args.source, 'r:gz') as source:
    allowed = set()
    paths = {}
    for member in source.getmembers():
        if not member.name.endswith('/pathname'):
            continue
        path = source.extractfile(member).read().decode('utf-8').strip()
        if '..' in PurePosixPath(path).parts or not path.startswith('Assets/Mirror/'):
            raise SystemExit(f'Unexpected asset path: {path}')
        if not path.startswith(('Assets/Mirror/Examples', 'Assets/Mirror/Tests')):
            guid = member.name.split('/')[0]
            allowed.add(guid)
            paths[guid] = path
    args.destination.parent.mkdir(parents=True, exist_ok=True)
    with tarfile.open(args.destination, 'w:gz') as output:
        for member in source.getmembers():
            if member.name.split('/')[0] not in allowed:
                continue
            if not member.isfile() and not member.isdir():
                raise SystemExit('Unexpected link in Unity package.')
            output.addfile(member, source.extractfile(member) if member.isfile() else None)
    if args.project:
        project = args.project.resolve(strict=True)
        if not (project / 'ProjectSettings/ProjectVersion.txt').is_file():
            raise SystemExit('Expected a Unity project folder.')
        mirror = project / 'Assets/Mirror'
        if mirror.exists():
            raise SystemExit('Mirror already exists. Review it before any replacement.')
        members = {item.name: item for item in source.getmembers()}
        for guid, pathname in sorted(paths.items(), key=lambda pair: pair[1]):
            asset = project / pathname
            if not asset.resolve().is_relative_to(mirror):
                raise SystemExit(f'Asset path escapes Mirror: {pathname}')
            asset.parent.mkdir(parents=True, exist_ok=True)
            file_member = members.get(f'{guid}/asset')
            if file_member and file_member.isfile():
                asset.write_bytes(source.extractfile(file_member).read())
            else:
                asset.mkdir(exist_ok=True)
            meta = members.get(f'{guid}/asset.meta')
            if meta:
                asset.with_name(asset.name + '.meta').write_bytes(source.extractfile(meta).read())
print(f'Prepared {len(allowed)} Mirror middleware assets; excluded sample games and their art.')
