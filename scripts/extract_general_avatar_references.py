"""Read-only installed STS2 avatar format references, never artwork style references."""
import hashlib
import json
import re
import subprocess
import sys
from pathlib import Path
from PIL import Image
from test_portrait_backdrop_render import read_pck, pack

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT/'docs/art/general/avatars/References'
WORK = ROOT/'.work/general-avatar-reference'
GAME = Path('D:/steam/steamapps/common/Slay the Spire 2')
SHA = lambda b: hashlib.sha256(b).hexdigest()


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    WORK.mkdir(parents=True, exist_ok=True)
    pck = GAME/'SlayTheSpire2.pck'
    records = []
    files = {'project.godot': b'config_version=5\n[application]\nconfig/name="Avatar reference extraction"\n[rendering]\nrenderer/rendering_method="gl_compatibility"\n',
             '.godot/global_script_class_cache.cfg': b'list=[]\n'}
    for character in ['ironclad', 'silent', 'regent']:
        for kind, path in [('selection', f'images/packed/character_select/char_select_{character}.png'),
                           ('small', f'images/ui/top_panel/character_icon_{character}.png')]:
            metadata = read_pck(pck, path+'.import')
            imports = re.findall(rb'"res://([^"\n]+\.ctex)"', metadata)
            imported = next((s for s in imports if b'.bptc.' in s), imports[0]).decode()
            raw = read_pck(pck, imported)
            name = kind+'-'+character
            files[name+'.ctex'] = raw
            records.append(dict(id=name, role='FORMAT ONLY: framing, alpha, dimensions; not drawing style',
                                path=path, metadataSha256=SHA(metadata), imported=imported,
                                importedSha256=SHA(raw), file=name+'.png'))
    script = 'extends SceneTree\nfunc _initialize():\n'
    for e in records:
        script += '\tvar tex_'+e['id'].replace('-','_')+' = load("res://'+e['id']+'.ctex")\n'
        script += '\tvar img_'+e['id'].replace('-','_')+' = tex_'+e['id'].replace('-','_')+'.get_image()\n'
        script += '\timg_'+e['id'].replace('-','_')+'.decompress()\n'
        script += '\timg_'+e['id'].replace('-','_')+'.save_png('+json.dumps((OUT/e['file']).as_posix(), ensure_ascii=False)+')\n'
    script += '\tprint("AVATAR_REFERENCE_EXTRACTION_OK")\n\tquit()\n'
    files['extract.gd'] = script.encode()
    target = WORK/'reference.pck'; target.write_bytes(pack(files))
    startup = subprocess.STARTUPINFO(); startup.dwFlags |= subprocess.STARTF_USESHOWWINDOW; startup.wShowWindow = 0
    result = subprocess.run([str(GAME/'SlayTheSpire2.exe'), '--main-pack',str(target), '--script','res://extract.gd',
                             '--headless','--audio-driver','Dummy','--log-file',str(WORK/'extract.log')],
                            capture_output=True, startupinfo=startup, timeout=30)
    assert result.returncode == 0 and b'AVATAR_REFERENCE_EXTRACTION_OK' in result.stdout, result.stdout+result.stderr
    for e in records:
        im = Image.open(OUT/e['file']).convert('RGBA')
        e.update(size=list(im.size), alphaBounds=list(im.getbbox()), sha256=SHA((OUT/e['file']).read_bytes()))
    scenes = {}
    for path in ['scenes/screens/char_select/char_select_button.tscn', 'scenes/screens/card_library/card_library.tscn',
                 'scenes/screens/card_library/library_pool_toggle.tscn', 'scenes/ui/character_icons/ironclad_icon.tscn']:
        raw = read_pck(pck,path); scenes[path] = SHA(raw)
        (WORK/Path(path).name).write_bytes(raw)
    (OUT/'sources.json').write_text(json.dumps(dict(entries=records, scenes=scenes,
        binding='card_library.tscn IroncladPool/Image and Shadow use character_icon_ironclad.png; native library filter image56x56, control64x64, scale0.9. Source texture88x88. Selection source132x195, icon display88x130 in100x148 button.',
        note='Installed native engine decodes CTEX from an isolated read-only pack, no game project/saves/Mods loaded; format reference extraction only.'),ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps(records))


if __name__ == '__main__':
    if '--check' in sys.argv:
        data = json.loads((OUT/'sources.json').read_text(encoding='utf-8'))
        for e in data['entries']:
            assert SHA(read_pck(GAME/'SlayTheSpire2.pck',e['path']+'.import')) == e['metadataSha256']
            assert SHA(read_pck(GAME/'SlayTheSpire2.pck',e['imported'])) == e['importedSha256']
            assert SHA((OUT/e['file']).read_bytes()) == e['sha256']
            assert list(Image.open(OUT/e['file']).size) == e['size']
        for path, digest in data['scenes'].items():
            assert SHA(read_pck(GAME/'SlayTheSpire2.pck',path)) == digest
        print('PASS: 6 native avatar format references and 4 scene hashes unchanged')
    else:
        main()
