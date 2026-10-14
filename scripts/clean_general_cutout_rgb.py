"""Clear invisible matte RGB; retain every visible character RGB and alpha.

The user explicitly authorized local background removal of the original v12.
--check verifies decoded output without writing.
"""
import argparse
import hashlib
import json
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'docs/art/general/game-unit'
SOURCE = ART / 'general-idle-v15.png'
OUTPUT = ART / 'general-idle-v16.png'
MANIFEST = ART / 'local-cutout-v16.json'


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--check', action='store_true')
    args = parser.parse_args()
    first = json.loads((ART / 'local-cutout-v15.json').read_text(encoding='utf8'))
    assert sha(SOURCE) == first['sha256']
    source = Image.open(SOURCE).convert('RGBA')
    alpha = source.getchannel('A')
    visible = alpha.point(lambda x: 255 if x else 0)
    rgb = Image.composite(source.convert('RGB'), Image.new('RGB', source.size), visible)
    result = rgb.convert('RGBA')
    result.putalpha(alpha)
    assert result.size == source.size
    assert result.getchannel('A').tobytes() == alpha.tobytes()
    assert Image.composite(source.convert('RGB'), result.convert('RGB'), visible).tobytes() == result.convert('RGB').tobytes()
    original = Image.open(ART / 'general-idle-v12.png').convert('RGB')
    assert Image.composite(original, result.convert('RGB'), visible).tobytes() == result.convert('RGB').tobytes()
    if args.check:
        record = json.loads(MANIFEST.read_text(encoding='utf8'))
        assert sha(OUTPUT) == record['sha256']
        assert sha(Path(__file__)) == record['scriptSha256']
        assert Image.open(OUTPUT).tobytes() == result.tobytes()
    else:
        assert not OUTPUT.exists(), 'Do not overwrite previous cutout'
        result.save(OUTPUT)
        record = dict(file=OUTPUT.name, sha256=sha(OUTPUT), source=first['source'],
            intermediate=dict(file=SOURCE.name, sha256=sha(SOURCE)),
            script='scripts/clean_general_cutout_rgb.py', scriptSha256=sha(Path(__file__)),
            authorization='改用本地抠图，保留原图人物', method='Reuse v15 alpha mask; clear RGB only where alpha==0',
            width=result.width, height=result.height, alphaExtrema=list(alpha.getextrema()),
            alphaBounds=list(alpha.getbbox()), visibleCharacterRgbUnchanged=True,
            alphaUnchangedFromV15=True, invisibleBackgroundRgbCleared=True,
            scaled=False, translated=False, redrawn=False, userApproved=False, gameIntegrated=False,
            status='v12人物与双眉获认可；v16透明人物已去除背景/柔光及隐藏背景RGB，边缘待查看，未接入')
        MANIFEST.write_text(json.dumps(record, ensure_ascii=False, indent=2)+'\n', encoding='utf8')
    print('PASS: v16 visible character RGB matches v12 exactly; alpha matches v15; invisible background RGB is zero.')


if __name__ == '__main__':
    main()
