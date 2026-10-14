"""User-authorized local alpha-only cutout of the approved General v12.

Never redraws, scales, moves, recolors or overwrites the source. PIL only.
Run --check for read-only deterministic verification of decoded pixels.
"""
import argparse
import hashlib
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'docs/art/general/game-unit'
SOURCE = ART / 'general-idle-v12.png'
OUTPUT = ART / 'general-idle-v15.png'
MASK = ART / 'general-idle-v15-mask.png'
MANIFEST = ART / 'local-cutout-v15.json'


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def make_cutout(source):
    # Source v12 has nonzero alpha across the entire canvas. High-confidence
    # foreground seeds retain a surrounding outline; interior alpha noise is
    # filled before a small contour contraction removes the diffuse aura.
    mask = source.getchannel('A').point(lambda x: 255 if x >= 249 else 0)
    mask = mask.filter(ImageFilter.MedianFilter(7)).filter(ImageFilter.MaxFilter(5))
    ImageDraw.floodfill(mask, (0, 0), 128, thresh=0)
    mask = mask.point(lambda x: 0 if x == 128 else 255)
    mask = mask.filter(ImageFilter.MinFilter(9)).filter(ImageFilter.GaussianBlur(0.6))
    result = source.copy()
    result.putalpha(mask)
    assert result.size == source.size
    assert result.convert('RGB').tobytes() == source.convert('RGB').tobytes()
    return result, mask


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--check', action='store_true')
    args = parser.parse_args()
    generation = json.loads((ART / 'generation-v12.json').read_text(encoding='utf8'))
    assert digest(SOURCE) == generation['sha256'], 'Approved input changed'
    source = Image.open(SOURCE).convert('RGBA')
    result, mask = make_cutout(source)
    histogram = mask.histogram()
    assert histogram[0] > source.width * source.height // 2
    assert histogram[255] > 300000
    assert mask.getbbox() == (305, 163, 1174, 886)
    assert all(mask.getpixel(p) == 0 for p in [(0, 0), (768, 50), (250, 600), (768, 950)])
    if args.check:
        manifest = json.loads(MANIFEST.read_text(encoding='utf8'))
        assert digest(SOURCE) == manifest['source']['sha256']
        assert digest(OUTPUT) == manifest['sha256']
        assert digest(MASK) == manifest['maskSha256']
        assert digest(Path(__file__)) == manifest['scriptSha256']
        assert Image.open(OUTPUT).tobytes() == result.tobytes()
        assert Image.open(MASK).tobytes() == mask.tobytes()
    else:
        assert not OUTPUT.exists() and not MASK.exists(), 'Do not overwrite existing cutout'
        result.save(OUTPUT)
        mask.save(MASK)
        manifest = dict(
            file=OUTPUT.name, sha256=digest(OUTPUT), mask=MASK.name,
            maskSha256=digest(MASK), script='scripts/cutout_general_unit.py',
            scriptSha256=digest(Path(__file__)), tool='User-authorized local PIL alpha-mask edit',
            authorization='改用本地抠图，保留原图人物',
            source=dict(file=SOURCE.name, sha256=digest(SOURCE)),
            width=result.width, height=result.height, mode=result.mode,
            alphaExtrema=list(mask.getextrema()), alphaBounds=list(mask.getbbox()),
            transparentPixels=histogram[0], opaquePixels=histogram[255],
            partialAlphaPixels=sum(histogram[1:255]), rgbPixelsUnchanged=True,
            scaled=False, translated=False, redrawn=False,
            algorithm='Alpha>=249 seeds; MedianFilter7; MaxFilter5; outer flood-fill; fill internal alpha noise; MinFilter9; GaussianBlur0.6 narrow antialias',
            sourceAlphaExtrema=list(source.getchannel('A').getextrema()),
            review='Light #eee9dd and dark #26313a composites visually checked; only transparent character delivered',
            status='v12人物与双眉获用户认可；v15本地透明抠图完成，待用户查看边缘，未接入游戏',
            userApproved=False, gameIntegrated=False,
        )
        MANIFEST.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
        previews = ROOT / '.work/general-cutout'
        previews.mkdir(parents=True, exist_ok=True)
        for name, color in [('white', '#eee9dd'), ('dark', '#26313a')]:
            preview = Image.new('RGBA', result.size, color)
            preview.alpha_composite(result)
            preview.convert('RGB').save(previews / ('v15-' + name + '.png'))
    print(json.dumps(dict(result='PASS', mode='check' if args.check else 'create',
        rgbPixelsUnchanged=True, alphaBounds=mask.getbbox(), transparentPixels=histogram[0],
        opaquePixels=histogram[255], partialAlphaPixels=sum(histogram[1:255]))))


if __name__ == '__main__':
    main()
