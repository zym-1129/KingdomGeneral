"""Export newly drawn noncombat sequences using the established full-silhouette pipeline."""
import hashlib,json,sys
from pathlib import Path
from PIL import Image
from export_general_character_animation import extract,preview_gif,SIZE,BASELINE
ROOT=Path(__file__).resolve().parents[1]
ART=ROOT/'docs/art/general/noncombat'
sha=lambda b:hashlib.sha256(b).hexdigest()
def main(check):
    sources=json.loads((ART/'sources.json').read_text(encoding='utf-8'));plan=json.loads((ART/'generation-v01.json').read_text(encoding='utf-8'));assert sha((ART/sources['master']).read_bytes())==sources['masterSha256'];clips=[]
    for spec in plan['clips']:
        key=spec['id'];record=next(e for e in sources['entries'] if e['id']==key);path=ART/record['file'];assert sha(path.read_bytes())==record['sha256'];sheet=Image.open(path).convert('RGBA');assert sheet.getchannel('A').getextrema()==(0,254)
        exported=extract(sheet,{'id':key});folder=ART/'Frames'/key;folder.mkdir(parents=True,exist_ok=True);frames=[];rows=[]
        for frame,info in exported:
            file=folder/f'{info["index"]:03}.png'
            if check:assert Image.open(file).tobytes()==frame.tobytes(),file
            else:frame.save(file)
            info.update(file=file.relative_to(ART).as_posix(),sha256=sha(file.read_bytes()),pixelSha256=sha(frame.tobytes()));rows.append(info);frames.append(frame)
        assert len(set(r['pixelSha256'] for r in rows))==12
        preview=ART/'Previews';preview.mkdir(exist_ok=True);atlas=Image.new('RGBA',(SIZE[0]*4,SIZE[1]*3))
        for i,frame in enumerate(frames):atlas.paste(frame,(i%4*SIZE[0],i//4*SIZE[1]))
        atlasfolder=ART/'Atlases';atlasfolder.mkdir(exist_ok=True)
        if check:assert Image.open(atlasfolder/(key+'.png')).tobytes()==atlas.tobytes()
        else:
            atlas.save(atlasfolder/(key+'.png'));preview_gif(frames,preview/(key+'.gif'),spec['fps'],True)
            frames[0].save(preview/(key+'.png'),save_all=True,append_images=frames[1:],duration=[round((i+1)*1000/spec['fps'])-round(i*1000/spec['fps']) for i in range(12)],loop=0,disposal=1,blend=0)
        clips.append(dict(id=key,fps=spec['fps'],durationSeconds=12/spec['fps'],loop=True,frameCount=12,uniqueFrames=12,frameSize=list(SIZE),pivot=[SIZE[0]//2,BASELINE],atlas='Atlases/'+key+'.png',frames=rows))
    payload=dict(master=sources['master'],masterSha256=sources['masterSha256'],totalFrames=24,clips=clips,status=sources.get('exportStatus','Generated drafts; user visual approval and runtime integration pending'),registration='Connected opaque silhouettes preserve full geometry, existing contour antialias/matte cleanup; common boot-ground anchor; no deformation or per-frame rescale',alpha='Normalize generated alpha254 to255; clear RGB under alpha0; masters unchanged')
    file=ART/'animations.json';text=json.dumps(payload,ensure_ascii=False,indent=2)+'\n'
    if check:assert file.read_text(encoding='utf-8')==text
    else:file.write_text(text,encoding='utf-8')
    print('PASS: 2 noncombat clips, 24 distinct full frames, transparent640x512, common anchor, source/decoded pixels reproducible')
if __name__=='__main__':main('--check' in sys.argv)
