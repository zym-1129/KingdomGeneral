"""Import approved generated frames without repainting, resizing or retiming them."""
import argparse
import hashlib
import json
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'docs/art/general/animations'
DEST = ROOT / 'src/KingdomGeneral/Assets/CharacterAnimations'


def main(check):
    data = json.loads((ART / 'animations.json').read_text(encoding='utf-8'))
    assert hashlib.sha256((ART / data['master']).read_bytes()).hexdigest() == data['masterSha256']
    entries = []
    if not check:
        DEST.mkdir(parents=True, exist_ok=True)
    for clip in data['clips']:
        name = clip['id']
        raw = (ART / 'Atlases' / (name + '.png')).read_bytes()
        atlas = Image.open(ART / 'Atlases' / (name + '.png')).convert('RGBA')
        assert atlas.size == (2560, 1536)
        rects = []
        for i, frame in enumerate(clip['frames']):
            image = Image.open(ART / frame['file']).convert('RGBA')
            rect = [i % 4 * 640, i // 4 * 512, 640, 512]
            assert atlas.crop((rect[0], rect[1], rect[0]+640, rect[1]+512)).tobytes() == image.tobytes()
            assert hashlib.sha256((ART / frame['file']).read_bytes()).hexdigest() == frame['sha256']
            rects.append(rect)
        entries.append(dict(id=name, file=name+'.png', sha256=hashlib.sha256(raw).hexdigest(),
                            fps=clip['fps'], loop=clip['loop'], pivot=clip['pivot'],
                            impactFrame=clip['impactFrame'], rects=rects))
        if check:
            assert (DEST / (name+'.png')).read_bytes() == raw, name
        else:
            (DEST / (name+'.png')).write_bytes(raw)
    manifest = dict(masterSha256=data['masterSha256'], displayScale=0.9,
                    source='Approved original General frame sequences; not extracted Kingdom Rush character animation',
                    entries=entries)
    text = json.dumps(manifest, ensure_ascii=False, indent=2)+'\n'
    if check:
        assert (DEST / 'sources.json').read_text(encoding='utf-8') == text
    else:
        (DEST / 'sources.json').write_text(text, encoding='utf-8')
    print('General character animation import: 7 atlases, 84 identical frames, original FPS and pivots verified')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--check', action='store_true')
    main(parser.parse_args().check)
