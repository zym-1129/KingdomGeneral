"""Read-only verification of English names against the six local KR archives.

No Lua is executed. Only pure literal localization tables are parsed.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
from kr_plain_literal import read_literal

ROOT = Path(__file__).resolve().parents[1]
LONG_STRINGS = re.compile(r'''("(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*')|(\[(=*)\[(.*?)\]\3\])''', re.S)


def read_original(path, game):
    text = path.read_text('utf-8-sig')
    if game != '4':
        normalized = LONG_STRINGS.sub(lambda m: m[1] if m[1] is not None else json.dumps(m[4], ensure_ascii=False), text)
        return read_literal(normalized)
    result = {}
    for line in text.splitlines():
        match = re.fullmatch(r'([A-Za-z_0-9]+)\s*=\s*(".*")\s*', line)
        if not match: continue
        try: result[match[1]] = json.loads(match[2])
        except json.JSONDecodeError: result[match[1]] = match[2][1:-1]
    return result


def audit(archive):
    evidence = json.loads((ROOT/'docs/localization/english-name-sources.json').read_text('utf-8'))
    originals = {}
    for game, source in evidence['sourceFiles'].items():
        path = archive/source['path']
        assert hashlib.sha256(path.read_bytes()).hexdigest() == source['sha256'], path
        originals[game] = read_original(path, game)
        assert len(originals[game]) == source['entries'], path
    selected = {key:value for key,value in evidence['names'].items() if value['kind'] == 'Kingdom Rush original'}
    for key, value in selected.items():
        assert originals[str(value['game'])][value['key']] == value['raw'], key
    return dict(games=len(originals), originalNames=len(selected), records=len(evidence['names']),
                originalBytesVerified=True, luaExecuted=False)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--archive', type=Path, default=Path.home()/'Desktop/王国保卫战反编译文件')
    args = parser.parse_args()
    print(json.dumps(audit(args.archive), ensure_ascii=False))
