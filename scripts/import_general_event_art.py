"""Copy approved event masters byte-for-byte; check provenance without source writes."""
import argparse,hashlib,io,json,zipfile
from pathlib import Path
from PIL import Image
from extract_hero_portraits import read_atlas
from extract_technology_portraits import GAMES
from kr_literal_tables import literal_table
ROOT=Path(__file__).resolve().parents[1]
DOC=ROOT/'docs/art/general/events'
OUT=ROOT/'src/KingdomGeneral/Assets/EventArt'
sha=lambda b:hashlib.sha256(b).hexdigest()

def main(check):
    count=0
    def verify(ok,why):
        nonlocal count
        assert ok,why
        count+=1
    source=json.loads((DOC/'sources.json').read_text('utf8'))
    plan=json.loads((DOC/'generation-v01.json').read_text('utf8'))
    refs=json.loads((DOC/'References/sources.json').read_text('utf8'))
    loc=json.loads((ROOT/'src/KingdomGeneral/Localization/zhs/events.json').read_text('utf-8-sig'))
    entries=[]
    for e,p in zip(source['entries'],plan['entries'],strict=True):
        raw=(DOC/e['file']).read_bytes();im=Image.open(io.BytesIO(raw))
        verify(e['userApproved'] and e['runtimeIntegrated'],'approved/integrated flags')
        verify(sha(raw)==e['sha256'],'unchanged approved master')
        verify(list(im.size)==e['size']==[1774,887] and im.mode=='RGB','full opaque 2:1 art')
        verify(e['designId']==p['designId'],'matching prompt identity')
        verify([Path(r['path']).name for r in e['references']]==p['refs'],'ordered generation inputs')
        for r in e['references']:
            verify(sha((DOC/'References'/Path(r['path']).name).read_bytes())==r['sha256'],'ordered input SHA256')
        verify(loc[e['designId']]['pages.INITIAL.description']==e['initialNarrative'],'current narrative matches illustration brief')
        file=e['id']+'.png'
        if check:verify((OUT/file).read_bytes()==raw,'runtime image identical to approved master')
        else:OUT.mkdir(parents=True,exist_ok=True);(OUT/file).write_bytes(raw)
        entries.append(dict(id=e['id'],designId=e['designId'],file=file,size=e['size'],sha256=e['sha256'],master='docs/art/general/events/'+e['file']))
    for r in refs['entries']:
        raw=(DOC/'References'/r['file']).read_bytes();verify(sha(raw)==r['sha256'],'archived original input')
        if 'atlas' in r:
            with zipfile.ZipFile(Path('D:/steam/steamapps/common')/GAMES[r['game']]/(GAMES[r['game']]+'.exe')) as z:
                meta=z.read(r['atlas']);tex=z.read(r['texture']);verify(sha(meta)==r['atlasSha256'] and sha(tex)==r['textureSha256'],'original atlas/texture')
                v=read_atlas(meta)[r['frame']];x,y,w,h=[v['f_quad'][i] for i in range(1,5)]
                expected=Image.open(io.BytesIO(tex)).convert('RGBA').crop((x,y,x+w,y+h));verify(expected.tobytes()==Image.open(io.BytesIO(raw)).convert('RGBA').tobytes(),'exact source pixels')
        if 'sourceCsv' in r:
            with zipfile.ZipFile(Path('D:/steam/steamapps/common')/GAMES[r['game']]/(GAMES[r['game']]+'.exe')) as z:verify(sha(z.read(r['sourceCsv']))==r['sourceCsvSha256'],'comic CSV original')
        if 'source' in r:verify(sha((ROOT/r['source']).read_bytes())==r.get('sourceSha256',r['sha256']),'retained reference source')
    for q in refs['quotes']:
        with zipfile.ZipFile(Path('D:/steam/steamapps/common')/GAMES[q['game']]/(GAMES[q['game']]+'.exe')) as z:raw=z.read(q['source'])
        verify(sha(raw)==q['sha256'],'original narrative/binding bytes')
        if 'keys' in q:
            text=read_atlas(raw);verify(all(text[k]==v for k,v in q['keys'].items()),'original narrative text')
        if 'binding' in q:verify(literal_table(raw)['animations']['eb_umbra_idle']==q['binding'],'Umbra original sprite identity')
    result=dict(runtimePathPrefix='res://KingdomGeneral/events/',version='0.13.43',masterCount=2,method='Byte-identical approved generated masters; original references are inputs, not extracted final art',entries=entries)
    raw=(json.dumps(result,ensure_ascii=False,indent=2)+'\n').encode()
    if check:verify((OUT/'sources.json').read_bytes()==raw,'runtime manifest')
    else:(OUT/'sources.json').write_bytes(raw)
    print(json.dumps(dict(eventArtChecks=count,masters=2,runtimeTextures=2,byteIdentical=True)))

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--check',action='store_true');main(parser.parse_args().check)
