"""Validate General's checked-in zhs/zht keys, card metadata and formatting tokens."""
import hashlib
import json
import argparse
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
LOCALIZATION = ROOT/'src/KingdomGeneral/Localization'
CARD_TEXT = {'name', 'description', 'baseText', 'upgradedText'}


def audit():
    sources = sorted((LOCALIZATION/'zhs').glob('*.json'))
    assert {p.name for p in sources} == {p.name for p in (LOCALIZATION/'zht').glob('*.json')}
    counts = {'tables': len(sources), 'strings': 0, 'changedStrings': 0, 'cards': 0, 'dialogueLines': 0}
    files = {}

    def compare(source, target, path):
        assert type(source) is type(target), path
        if isinstance(source, dict):
            assert source.keys() == target.keys(), path
            for key in source: compare(source[key], target[key], path+'.'+key)
        elif isinstance(source, list):
            assert len(source) == len(target), path
            for index, (left, right) in enumerate(zip(source, target)): compare(left, right, f'{path}[{index}]')
        elif isinstance(source, str):
            assert source == '' or target.strip(), path
            counts['strings'] += 1
            counts['changedStrings'] += source != target
            # Translators may edit prose inside show/choose branches. Names,
            # formatter calls, tags, numeric values and newline boundaries stay.
            for pattern in [r'\{([A-Za-z_][A-Za-z_0-9]*)', r':([A-Za-z_][A-Za-z_0-9]*)\(', r'\[[^\]]*\]', r'\d+(?:\.\d+)?', r'\n']:
                assert re.findall(pattern, source) == re.findall(pattern, target), (path, pattern)
            assert source.count('{') == target.count('{') and source.count('}') == target.count('}'), path
        else: assert source == target, path

    for source in sources:
        target = LOCALIZATION/'zht'/source.name
        left, right = json.loads(source.read_text('utf-8')), json.loads(target.read_text('utf-8'))
        compare(left, right, source.name)
        if source.name == 'cards.json':
            assert len(left) == 98
            for a, b in zip(left, right):
                assert {k:v for k,v in a.items() if k not in CARD_TEXT} == {k:v for k,v in b.items() if k not in CARD_TEXT}, a['id']
            counts['cards'] = len(left)
        if source.name == 'dialogues.json':
            for a,b in zip(left,right):
                assert {k:v for k,v in a.items() if k != 'lines'} == {k:v for k,v in b.items() if k != 'lines'}, a['id']
                assert [l['speaker'] for l in a['lines']] == [l['speaker'] for l in b['lines']]
            counts['dialogueLines'] = sum(len(d['lines']) for d in left)
        files[source.name] = {language: hashlib.sha256((LOCALIZATION/language/source.name).read_bytes()).hexdigest() for language in ['zhs', 'zht']}
    assert counts['cards'] == 98 and counts['dialogueLines'] == 57
    return dict(locales=['zhs', 'zht'], counts=counts, files=files, placeholdersAndMetadataPreserved=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--summary', action='store_true')
    args = parser.parse_args()
    result = audit()
    print(json.dumps({k:v for k,v in result.items() if k != 'files'} if args.summary else result, ensure_ascii=False))
