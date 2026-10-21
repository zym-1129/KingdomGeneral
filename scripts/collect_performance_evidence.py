"""Read-only inventory for stalls; never loads a run in-game or modifies saves.

PNG RGBA8 sizes are an inventory estimate, not measured resident/VRAM use.
JSON parsing timings exclude filesystem/Steam/cloud writes and game serializers.
The output deliberately omits save contents, Steam IDs and complete raw logs.
"""
import argparse
import collections
import hashlib
import json
import os
from pathlib import Path
import re
import statistics
import struct
import time

ROOT = Path(__file__).resolve().parents[1]


def digest(data):
    return hashlib.sha256(data).hexdigest()


def collect(user_data):
    logs = []
    for path in sorted((user_data / 'logs').glob('godot*.log')):
        data = path.read_bytes()
        lines = data.decode('utf-8', errors='replace').splitlines()
        save_sizes = collections.defaultdict(list)
        for line in lines:
            match = re.search(r'Wrote (\d+) bytes to path=.*[/\\]([^/\\ ]+\.save)', line)
            if match:
                save_sizes[match[2]].append(int(match[1]))
        logs.append(dict(
            file=path.name, sha256=digest(data), bytes=len(data),
            saveWriteRanges={k: dict(min=min(v), max=max(v), count=len(v)) for k, v in save_sizes.items()},
            canceledActionLines=[i for i, line in enumerate(lines, 1)
                                 if 'finished execution, but was in state Canceled' in line],
            errorGroups=dict(collections.Counter(
                line for line in lines if line.startswith(('ERROR:', '[ERROR]')))),
            loadedGeneral=[line for line in lines if '[KingdomGeneral]' in line and ' loaded:' in line],
        ))
    saves = []
    for path in sorted((user_data / 'steam').rglob('*.save')):
        if path.parent.name != 'saves':
            continue
        data = path.read_bytes()
        before = digest(data)
        elapsed = []
        error = None
        for _ in range(7):
            start = time.perf_counter()
            try:
                json.loads(data)
            except (ValueError, UnicodeError) as exc:
                error = type(exc).__name__
                break
            elapsed.append((time.perf_counter() - start) * 1000)
        saves.append(dict(
            # Preserve profile distinctions without publishing account IDs.
            file='/'.join(path.relative_to(user_data / 'steam').parts[1:]),
            bytes=len(data), sha256=before,
            unchangedAfterRead=(before == digest(path.read_bytes())),
            jsonParseMedianMs=round(statistics.median(elapsed), 3) if elapsed else None,
            jsonParseMaxMs=round(max(elapsed), 3) if elapsed else None,
            parseError=error,
        ))
    groups = collections.defaultdict(lambda: dict(images=0, pngBytes=0, rgba8LogicalBytes=0))
    for path in (ROOT / 'src/KingdomGeneral/Assets').rglob('*.png'):
        if 'SourceImages' in path.parts:
            continue
        with path.open('rb') as stream:
            header = stream.read(24)
        if header[:8] != b'\x89PNG\r\n\x1a\n':
            raise ValueError(f'Invalid PNG: {path.name}')
        width, height = struct.unpack('>II', header[16:24])
        group = groups[path.relative_to(ROOT / 'src/KingdomGeneral/Assets').parts[0]]
        group['images'] += 1
        group['pngBytes'] += path.stat().st_size
        group['rgba8LogicalBytes'] += width * height * 4
    return dict(
        schemaVersion=1, capturedAt=time.strftime('%Y-%m-%dT%H:%M:%S%z'),
        limits=[
            'No live freeze has been reproduced by this inventory.',
            'Cached JSON parse timings are not game save/load or disk/cloud latency.',
            'PNG RGBA8 inventory is not measured RAM/VRAM or simultaneous residency.',
            'Exit resource warnings alone do not prove an in-session leak.',
            'Canceled action logs alone do not identify a cause or a stuck action.',
        ], logs=logs, saves=saves, pngGroups=groups,
    )


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--user-data', type=Path, default=Path(os.environ['APPDATA']) / 'SlayTheSpire2')
    parser.add_argument('--output', type=Path, default=ROOT / '.work/performance/inventory.json')
    args = parser.parse_args()
    # Refuse to write outputs into the input user-data tree.
    if args.output.resolve().is_relative_to(args.user_data.resolve()):
        parser.error('Output must be outside player data.')
    report = collect(args.user_data)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(dict(output=str(args.output), logs=len(report['logs']), saves=len(report['saves']),
                          savesUnchanged=all(s['unchangedAfterRead'] for s in report['saves'])), ensure_ascii=False))


if __name__ == '__main__':
    main()
