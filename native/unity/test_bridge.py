"""Exercise the actual DLL boundary against the browser's golden game corpus."""
import argparse
import ctypes
import json
from pathlib import Path
import time

ROOT = Path(__file__).resolve().parents[2]
parser = argparse.ArgumentParser()
parser.add_argument('--limit', type=int, default=0)
args = parser.parse_args()
library = ctypes.CDLL(str(ROOT / 'native/build/CatnightRulesUnity.dll'))
library.catnight_request.argtypes = [ctypes.c_char_p]
library.catnight_request.restype = ctypes.c_void_p
library.catnight_free.argtypes = [ctypes.c_void_p]
library.catnight_free.restype = None


def request(value, raw=False):
    encoded = value if raw else json.dumps(value, ensure_ascii=False).encode('utf-8')
    pointer = library.catnight_request(encoded)
    assert pointer, 'DLL returned no response'
    try:
        return json.loads(ctypes.string_at(pointer).decode('utf-8'))
    finally:
        library.catnight_free(pointer)


assert request(None, raw=True)['error']['code'] == 'BAD_REQUEST'
assert request(b'{invalid', raw=True)['error']['code'] == 'BAD_JSON'
assert request({'op': 'snapshot', 'session': -1})['error']['code'] == 'BAD_SESSION'
topology = request({'op': 'topology'})
assert len(topology['vertices']) == 54 and len(topology['edges']) == 72

start = time.monotonic()
files = sorted((ROOT / 'native/golden/data').glob('*.json'))
assert files, 'Run pnpm golden first'
if args.limit:
    files = files[:args.limit]
steps = 0
for number, path in enumerate(files, 1):
    golden = json.loads(path.read_text(encoding='utf-8'))
    response = request({'op': 'create', 'config': golden['config']})
    assert response['ok'], (path.name, response)
    session = response['session']
    assert response['stateHash'] == golden['initial'], path.name
    last_hash = response['stateHash']
    for index, step in enumerate(golden['steps']):
        response = request({'op': 'dispatch', 'session': session, 'action': step['action']})
        assert response['ok'] == step['ok'], (path.name, index, response)
        if step['ok']:
            assert response['stateHash'] == step['state'], (path.name, index, 'state')
            assert response['eventHash'] == step['events'], (path.name, index, 'events')
            last_hash = response['stateHash']
        else:
            assert response['error'] == {'code': step['code'], 'message': step['message']}, (path.name, index, response)
            # Rejection must not change the current match or its save history.
            assert request({'op': 'snapshot', 'session': session})['stateHash'] == last_hash
        steps += 1
    record = request({'op': 'record', 'session': session})['record']
    restored = request({'op': 'restore', 'record': record})
    assert restored['ok'] and restored['stateHash'] == golden['final'], (path.name, 'restore')
    for identifier in (session, restored['session']):
        assert request({'op': 'destroy', 'session': identifier})['ok']
        assert not request({'op': 'snapshot', 'session': identifier})['ok']
    if number % 25 == 0 or number == len(files):
        print(f'{number}/{len(files)} games; {steps} actions; {time.monotonic() - start:.1f}s', flush=True)

# UTF-8 round-trip through the same buffer ownership and marshalling as Unity.
config = golden['config'].copy()
config['seats'] = [dict(seat) for seat in config['seats']]
config['seats'][0]['name'] = 'فارس — Éowyn'
response = request({'op': 'create', 'config': config})
assert response['state']['players'][0]['name'] == config['seats'][0]['name']
identifier = response['session']
before = response['stateHash']
bad_record = {'format': 'hexfall-record', 'version': 1, 'config': config, 'actions': [{'type': 'bogus'}]}
assert not request({'op': 'restore', 'record': bad_record})['ok']
assert request({'op': 'snapshot', 'session': identifier})['stateHash'] == before
assert request({'op': 'destroy', 'session': identifier})['ok']
print(f'PASS: DLL boundary, UTF-8, rejected actions, save/restore; {len(files)} games / {steps} golden actions', flush=True)
