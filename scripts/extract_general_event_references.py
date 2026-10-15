"""Read-only event-art references from original game atlases and retained research."""
import hashlib,io,json,zipfile
from pathlib import Path
from PIL import Image
from extract_hero_portraits import read_atlas
from extract_technology_portraits import GAMES
from kr_literal_tables import array,literal_table
ROOT=Path(__file__).resolve().parents[1];OUT=ROOT/'docs/art/general/events/References';OUT.mkdir(parents=True,exist_ok=True)
sha=lambda b:hashlib.sha256(b).hexdigest()

def main():
    entries=[];quotes=[]
    for g,atlas,key,name in [(2,'_assets/kr2-desktop/images/fullhd/go_stage15.lua','finalBoss_0001','kr2-umbra-unit'),(2,'_assets/kr2-desktop/images/fullhd/go_stage15_bg.lua','Stage15_0001','kr2-stage15'),(5,'_assets/kr5-desktop/images/ipadhd_bc3/go_stage11_bg.lua','Stage11_0001','kr5-stage11')]:
        with zipfile.ZipFile(Path('D:/steam/steamapps/common')/GAMES[g]/(GAMES[g]+'.exe')) as z:
            raw=z.read(atlas);v=read_atlas(raw)[key];tex=atlas.rsplit('/',1)[0]+'/'+v['a_name'];pixels=z.read(tex);im=Image.open(io.BytesIO(pixels)).convert('RGBA');x,y,w,h=array(v['f_quad']);im=im.crop((x,y,x+w,y+h));p=OUT/(name+'.png');im.save(p)
            entries.append(dict(game=g,file=p.name,frame=key,atlas=atlas,texture=tex,atlasSha256=sha(raw),textureSha256=sha(pixels),sha256=sha(p.read_bytes()),size=list(im.size),method='Exact original unscaled atlas frame crop; no source writes or Lua execution'))
    for game,source,csv,name,role in [(2,'.work/general-story/comics/game2-04-page1.png','kr2-desktop/data/comics/04.csv','kr2-comic04','Original final campaign ritual/crystal story, not current Mod event literal staging'),(5,'.work/general-story/comics/game5-04-page2.png','kr5/data/comics/04.csv','kr5-comic04-portal','Original crystal gate/corrupted realm and army; color/staging reference'),(5,'.work/general-story/comics/game5-05-page1.png','kr5/data/comics/05.csv','kr5-comic05-overseer','Original Overseer anatomy and comic drawing style')]:
        p=OUT/(name+'.png');p.write_bytes((ROOT/source).read_bytes())
        with zipfile.ZipFile(Path('D:/steam/steamapps/common')/GAMES[game]/(GAMES[game]+'.exe')) as z:raw=z.read(csv)
        entries.append(dict(game=game,file=p.name,sha256=sha(p.read_bytes()),sourceCsv=csv,sourceCsvSha256=sha(raw),role=role,method='Retained read-only static visible-layer assembly from original CSV/atlas; not native playback or exact complete source layout'))
    asset=ROOT/'src/KingdomGeneral/Assets/EventMonsterAnimations';config=json.loads((asset/'sources.json').read_text('utf8'));e=next(x for x in config['entries'] if x['id']=='Acolyte');print('Acolyte keys',list(e))
    im=Image.open(asset/'Acolyte-1.png').convert('RGBA');w,h=e['canvas'];p=OUT/'kr5-acolyte-unit.png';im.crop((0,0,w,h)).save(p);entries.append(dict(game=5,file=p.name,sha256=sha(p.read_bytes()),source='src/KingdomGeneral/Assets/EventMonsterAnimations/Acolyte-1.png',sourceSha256=sha((asset/'Acolyte-1.png').read_bytes()),sourceManifestSha256=sha((asset/'sources.json').read_bytes()),method='Frame0 of already verified original Acolyte idle atlas; no repaint'))
    for source,name,role in [('docs/art/general/References/kr5-overseer-preview.png','kr5-overseer-unit','Original verified monster-layer static pose, identity only'),('docs/art/general/References/kr5-loading00.png','kr5-loading-style','Original KR5 loading illustration, comic/key-art drawing style only'),('docs/art/general/general-concept-v01.png','general-identity','User-approved original General identity; no original-game claim')]:
        p=OUT/(name+'.png');p.write_bytes((ROOT/source).read_bytes());entries.append(dict(file=p.name,source=source,sha256=sha(p.read_bytes()),role=role,method='Byte-identical retained reference copy'))
    for g,keys in [(2,['LEVEL_15_HISTORY','EB_UMBRA_DESCRIPTION','ENEMY_UMBRA_MINION_DESCRIPTION']),(5,['LEVEL_8_HISTORY','LEVEL_11_HISTORY','LEVEL_12_HISTORY','LEVEL_16_HISTORY','ENEMY_ACOLYTE_DESCRIPTION','ENEMY_ACOLYTE_TENTACLE_DESCRIPTION'])]:
        with zipfile.ZipFile(Path('D:/steam/steamapps/common')/GAMES[g]/(GAMES[g]+'.exe')) as z:
            path=f'_assets/kr{g}-desktop/strings/zh-Hans.lua';raw=z.read(path);strings=read_atlas(raw);quotes.append(dict(game=g,source=path,sha256=sha(raw),keys={k:strings[k] for k in keys}))
            if g==2:
                path='kr2/data/game_animations.lua';raw=z.read(path);binding=literal_table(raw)['animations']['eb_umbra_idle'];assert binding=={'prefix':'finalBoss','from':1,'to':24};quotes.append(dict(game=2,source=path,sha256=sha(raw),binding=binding,method='Closed literal decoder reconstructs original animation bytecode table; eb_umbra_idle→finalBoss0001..0024, readable template sprite prefix cross-reference. Not an animation-controller port.'))
    (OUT/'sources.json').write_text(json.dumps(dict(entries=entries,quotes=quotes),ensure_ascii=False,indent=2)+'\n','utf8')
    print('Event reference images',len(entries))

if __name__=='__main__':main()
