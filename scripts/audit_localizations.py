"""Validate General's locale keys, metadata, formatting tokens and original names."""
from collections import Counter
import hashlib
import json
import argparse
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
LOCALIZATION = ROOT/'src/KingdomGeneral/Localization'
CARD_TEXT = {'name', 'description', 'baseText', 'upgradedText'}


def audit_locale(language):
    sources = sorted((LOCALIZATION/'zhs').glob('*.json'))
    assert {p.name for p in sources} == {p.name for p in (LOCALIZATION/language).glob('*.json')}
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
            if language == 'eng': assert not re.search(r'[\u3400-\u9fff]', target), (path, 'untranslated Chinese')
            # Native English plural formatter adds grammar only, not an effect
            # variable. Require an existing diff variable and text-only branches.
            if language == 'eng':
                for match in re.finditer(r'\{(\w+):plural:([A-Za-z ]*)\|([A-Za-z ]*)\}', target):
                    assert '{'+match[1]+':diff()}' in source, (path, 'unknown plural variable')
                target = re.sub(r'\{\w+:plural:[A-Za-z ]*\|[A-Za-z ]*\}', '', target)
            # Translators may edit prose inside show/choose branches. Names,
            # formatter calls, tags, numeric values and newline boundaries stay.
            for pattern in [r'\{([A-Za-z_][A-Za-z_0-9]*)', r':([A-Za-z_][A-Za-z_0-9]*)\(', r'\[[^\]]*\]', r'\d+(?:\.\d+)?', r'\n']:
                a, b = re.findall(pattern, source), re.findall(pattern, target)
                assert (Counter(a) == Counter(b) if language == 'eng' else a == b), (path, pattern, a, b)
            assert source.count('{') == target.count('{') and source.count('}') == target.count('}'), path
        else: assert source == target, path

    for source in sources:
        target = LOCALIZATION/language/source.name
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
        files[source.name] = {locale: hashlib.sha256((LOCALIZATION/locale/source.name).read_bytes()).hexdigest() for locale in ['zhs', language]}
    assert counts['cards'] == 98 and counts['dialogueLines'] == 57
    return dict(counts=counts, files=files, placeholdersAndMetadataPreserved=True)


def audit():
    traditional, english = audit_locale('zht'), audit_locale('eng')
    provenance = json.loads((ROOT/'docs/localization/english-name-sources.json').read_text('utf-8'))
    cards = {c['id']:c for c in json.loads((LOCALIZATION/'eng/cards.json').read_text('utf-8'))}
    powers = json.loads((LOCALIZATION/'eng/powers.json').read_text('utf-8'))
    for key, record in provenance['names'].items():
        if key.startswith('card.'):
            assert cards['GENERAL_'+key.removeprefix('card.')]['name'] == record['english'], key
        if record['kind'] == 'card name reference':
            assert record['english'] in [cards[record['card']]['name'], 'Hero: '+cards[record['card']]['name']], key
            if key.startswith('power.') and key.removeprefix('power.') in powers:
                assert powers[key.removeprefix('power.')]['title'] == record['english'], key
        if record['kind'] == 'Kingdom Rush original':
            raw, english_name = record['raw'], record['english']
            adaptation = record['adaptation']
            if adaptation == 'trim whitespace only': assert raw.strip() == english_name, key
            elif adaptation == 'remove skill rank I': assert re.sub(r' I$', '', raw.strip()) == english_name, key
            elif adaptation == 'selected noun phrase': assert english_name in raw, key
            elif adaptation == 'singular unit noun; title case': assert english_name.upper()+'S' in raw, key
            else: raise AssertionError((key, adaptation))
    assert len([key for key in provenance['names'] if key.startswith('card.')]) == 98
    return dict(locales=['zhs','zht','eng'], counts=traditional['counts'], englishCounts=english['counts'],
                originalNameRecords=len(provenance['names']), files={locale:report['files'] for locale,report in [('zht',traditional),('eng',english)]},
                placeholdersAndMetadataPreserved=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--summary', action='store_true')
    args = parser.parse_args()
    result = audit()
    print(json.dumps({k:v for k,v in result.items() if k != 'files'} if args.summary else result, ensure_ascii=False))
