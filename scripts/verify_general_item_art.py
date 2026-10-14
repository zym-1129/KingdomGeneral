"""Read-only provenance/alpha checks for item-art candidates; never invokes Lua.

Generated masters and static EXO/comic reference assemblies are verified against
retained hashes, not claimed to be deterministically generatable artwork.
Exact source atlas crops are independently recreated where recorded.
"""
import hashlib,io,json,plistlib,re,zipfile
from pathlib import Path
from PIL import Image
from extract_hero_portraits import read_atlas
from extract_technology_portraits import GAMES
from kr_literal_tables import array
ROOT=Path(__file__).resolve().parents[1]
ART=ROOT/'docs/art/general/items'
sha=lambda b:hashlib.sha256(b).hexdigest()

def main():
    archives={};checks=0
    def original(g,n):
        if g not in archives:
            archives[g]=zipfile.ZipFile(Path('D:/steam/steamapps/common')/GAMES[g]/(GAMES[g]+'.exe'))
        return archives[g].read(n)
    refs=json.loads((ART/'References/sources.json').read_text('utf8'))
    for e in refs['entries']:
        dest=ART/'References'/e['file'];assert sha(dest.read_bytes())==e['sha256'],dest;checks+=1
        if 'atlas' in e and not Path(e['atlas']).is_absolute():
            g=e['game'];raw=original(g,e['atlas']);d=read_atlas(raw);v=d.get(e['frame'])
            if v is None:
                v=next(x for x in d.values() if isinstance(x,dict) and e['frame'] in x.get('alias',{}).values())
            tex=e['atlas'].rsplit('/',1)[0]+'/'+v['a_name'];assert tex==e['texture']
            image=Image.open(io.BytesIO(original(g,tex))).convert('RGBA');x,y,w,h=array(v['f_quad'])
            assert Image.open(dest).convert('RGBA').tobytes()==image.crop((x,y,x+w,y+h)).tobytes();checks+=1
            for key,value in [('atlasSha256',raw),('textureSha256',original(g,tex))]:
                if key in e:assert sha(value)==e[key];checks+=1
        if e.get('source','').endswith('.plist'):
            p=Path(e['source']);raw=p.read_bytes();assert sha(raw)==e['atlasSha256'];texture=p.with_suffix('.png').read_bytes();assert sha(texture)==e['textureSha256']
            v=plistlib.loads(raw)['frames'][e['frame']];x,y,w,h=map(int,re.findall(r'-?\d+',v['textureRect']));im=Image.open(io.BytesIO(texture)).convert('RGBA');im=im.crop((x,y,x+(h if v['textureRotated'] else w),y+(w if v['textureRotated'] else h)))
            if v['textureRotated']:im=im.transpose(Image.Transpose.ROTATE_90)
            assert Image.open(dest).convert('RGBA').tobytes()==im.tobytes();checks+=3
        if 'sourceSha256' in e:assert sha(Path(e['source']).read_bytes())==e['sourceSha256'];checks+=1
        if 'comicCsvSha256' in e:assert sha(original(e['game'],e['source']))==e['comicCsvSha256'];checks+=1
    for key,expected in refs['characterOriginalHashes'].items():
        game,name=key.split(':',1);assert sha(original(int(game),name))==expected;checks+=1
    evidence=json.loads((ART/'lore-evidence.json').read_text('utf8'))
    for e in evidence['quotes']:
        raw=Path(e['source']).read_bytes() if Path(e['source']).is_absolute() else original(e['game'],e['source'])
        assert sha(raw)==e['sourceSha256'];checks+=1
        if not Path(e['source']).is_absolute():
            strings=read_atlas(raw)
            for key,value in e['keys'].items():assert strings[key]==value;checks+=1
    plan=json.loads((ART/'generation-v01.json').read_text('utf8'));sources=json.loads((ART/'sources.json').read_text('utf8'))
    assert len(sources['entries'])==len(plan['entries'])==len(evidence['items'])==9
    for e,spec,lore in zip(sources['entries'],plan['entries'],evidence['items']):
        assert e['id']==spec['id']==lore['id'] and e['designId']==lore['designId'];assert not e['userApproved'] and not e['runtimeIntegrated'];checks+=2
        raw=(ART/e['file']).read_bytes();assert sha(raw)==e['sha256'];assert raw==Path(e['generatedSource']).read_bytes();checks+=2
        im=Image.open(io.BytesIO(raw));assert im.mode=='RGBA' and list(im.size)==e['size'];a=im.getchannel('A');assert list(a.getextrema())==e['alphaExtrema']==[0,255];checks+=2
        bounds=a.point(lambda n:255 if n>=32 else 0).getbbox();assert list(bounds)==e['visibleBounds'];assert bounds[0]>0 and bounds[1]>0 and bounds[2]<im.width and bounds[3]<im.height;checks+=1
        assert [r['path'] for r in e['references']]==spec['referenced_image_paths']
        for r in e['references']:assert sha(Path(r['path']).read_bytes())==r['sha256'];checks+=1
    for z in archives.values():z.close()
    print(json.dumps(dict(checks=checks,generatedCandidates=9,originalReferences=len(refs['entries']),actualAlpha=True,userApproved=False,runtimeIntegrated=False,originalInputsUnchanged=True)))

if __name__=='__main__':main()
