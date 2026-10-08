"""Keep the embedded dialogue catalog synchronized with the formal overview."""
import argparse
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument('--check', action='store_true')
args = parser.parse_args()
source = (ROOT / 'docs/将军角色设计总览.md').read_text(encoding='utf-8')
source = source[source.index('## 先古之民与建筑师专属对话'):source.index('### 本地化与触发')]
entries = []
pattern = r'\*\*[^\n]*`(GENERAL_DIALOGUE_([A-Z]+)_([A-Z]+))`\*\*\s*\n\n((?:>[^\n]*\n)+)'
for match in re.finditer(pattern, source):
    identifier, ancient, kind, block = match.groups()
    ancient = 'THE_ARCHITECT' if ancient == 'ARCHITECT' else ancient
    lines = []
    for line in block.splitlines():
        speaker, text = line[2:].rstrip().split('：', 1)
        lines.append({'speaker': 'char' if speaker == '将军' else 'ancient', 'text': text})
    entries.append({'id': identifier, 'ancient': ancient,
                    'visitIndex': {'FIRST': 0, 'SECOND': 1, 'THIRD': 2}.get(kind),
                    'repeating': kind in ['REPEAT', 'DEMONS', 'THIRD'], 'lines': lines})
assert len(entries) == len({entry['id'] for entry in entries}) == 21
assert sum(len(entry['lines']) for entry in entries) == 57
assert {entry['ancient'] for entry in entries} == {'NEOW', 'DARV', 'TEZCATARA', 'OROBAS', 'PAEL', 'NONUPEIPE', 'TANX', 'VAKUU', 'THE_ARCHITECT'}
destination = ROOT / 'src/KingdomGeneral/Localization/zhs/dialogues.json'
if args.check:
    assert json.loads(destination.read_text(encoding='utf-8')) == entries, 'Dialogue catalog is out of sync; run sync_dialogue_catalog.py.'
else:
    destination.write_text(json.dumps(entries, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(json.dumps({'dialogues': 21, 'lines': 57, 'check': args.check}))
