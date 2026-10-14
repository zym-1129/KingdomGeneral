"""Read-only native energy art references; does not import or edit game assets."""
import hashlib
import json
import re
import subprocess
import sys
from pathlib import Path
from PIL import Image
from test_portrait_backdrop_render import read_pck, pack

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT/'docs/art/general/energy/References'
WORK = ROOT/'.work/general-energy-reference'
GAME = Path('D:/steam/steamapps/common/Slay the Spire 2')
SHA = lambda b: hashlib.sha256(b).hexdigest()


def main():
    OUT.mkdir(parents=True,exist_ok=True); WORK.mkdir(parents=True,exist_ok=True)
    pck = GAME/'SlayTheSpire2.pck'
    files = {'project.godot': b'config_version=5\n[application]\nconfig/name="Energy reference extraction"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n', '.godot/global_script_class_cache.cfg': b'list=[]\n'}
    entries = []
    paths = [(f'large-layer-{i}',f'images/ui/combat/energy_counters/ironclad/ironclad_orb_layer_{i}.png',None) for i in range(1,6)]
    paths.append(('inline-icon','images/packed/sprite_fonts/ironclad_energy_icon.png',None))
    atlas_path = 'images/atlases/ui_atlas.sprites/card/energy_ironclad.tres'
    atlas_raw = read_pck(pck,atlas_path)
    atlas = re.search(rb'path="res://([^"]+)"',atlas_raw)[1].decode()
    rect = list(map(int,re.search(rb'Rect2\(([^)]+)\)',atlas_raw)[1].split(b',')))
    paths.append(('card-cost-icon',atlas,rect))
    script = 'extends SceneTree\nfunc _initialize():\n'
    for idx,(name,path,crop) in enumerate(paths):
        metadata = read_pck(pck,path+'.import')
        imports = re.findall(rb'"res://([^"\n]+\.ctex)"',metadata)
        imported = next((s for s in imports if b'.bptc.' in s),imports[0]).decode()
        raw = read_pck(pck,imported);files[name+'.ctex'] = raw
        script += f'\tvar im{idx} = load("res://{name}.ctex").get_image()\n\tim{idx}.decompress()\n'
        if crop: script += f'\tim{idx} = im{idx}.get_region(Rect2i({crop[0]},{crop[1]},{crop[2]},{crop[3]}))\n'
        script += f'\tim{idx}.save_png('+json.dumps((OUT/(name+'.png')).as_posix(),ensure_ascii=False)+')\n'
        entries.append(dict(id=name,path=path,metadataSha256=SHA(metadata),imported=imported,importedSha256=SHA(raw),crop=crop,file=name+'.png'))
    script += '\tprint("ENERGY_REFERENCE_OK")\n\tquit()\n'
    files['extract.gd'] = script.encode();target = WORK/'reference.pck';target.write_bytes(pack(files))
    startup=subprocess.STARTUPINFO();startup.dwFlags|=subprocess.STARTF_USESHOWWINDOW;startup.wShowWindow=0
    result=subprocess.run([str(GAME/'SlayTheSpire2.exe'),'--main-pack',str(target),'--script','res://extract.gd','--headless','--audio-driver','Dummy','--log-file',str(WORK/'extract.log')],capture_output=True,startupinfo=startup,timeout=30)
    assert result.returncode==0 and b'ENERGY_REFERENCE_OK' in result.stdout,result.stdout+result.stderr
    for e in entries:
        im=Image.open(OUT/e['file']).convert('RGBA');e.update(size=list(im.size),sha256=SHA((OUT/e['file']).read_bytes()),alphaExtrema=list(im.getchannel('A').getextrema()))
    scene='scenes/combat/energy_counters/ironclad_energy_counter.tscn'
    data=dict(entries=entries,scene=dict(path=scene,sha256=SHA(read_pck(pck,scene)),controlSize=[128,128],layerCount=5,separateText='3/3 is a native Label, never baked into art'),cardCostAtlas=dict(path=atlas_path,sha256=SHA(atlas_raw),region=rect),scope='Native format/scale references only; UI style and palette to follow General. No full-game project, saves or Mods loaded.')
    (OUT/'sources.json').write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps([(e['id'],e['size']) for e in entries]))


def check():
    d=json.loads((OUT/'sources.json').read_text(encoding='utf-8'));pck=GAME/'SlayTheSpire2.pck'
    for e in d['entries']:
        assert SHA(read_pck(pck,e['path']+'.import'))==e['metadataSha256']
        assert SHA(read_pck(pck,e['imported']))==e['importedSha256']
        assert SHA((OUT/e['file']).read_bytes())==e['sha256']
    for e in [d['scene'],d['cardCostAtlas']]: assert SHA(read_pck(pck,e['path']))==e['sha256']
    print('PASS: 7 native energy reference images, energy scene and card-cost atlas binding unchanged')


if __name__=='__main__':
    check() if '--check' in sys.argv else main()
