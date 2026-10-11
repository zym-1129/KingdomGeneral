"""Read-only KR1-6 resource extraction and audited LuaJIT decompilation.

Original bytes, readable derivatives, compiler checks and failed/partial files
are kept separate. Never loads/executes game Lua; LuaJIT only parses generated
source via luaL_loadbuffer. The external LJD checkout is an explicit input.
"""
import argparse
from concurrent.futures import ThreadPoolExecutor, as_completed
import ctypes
import hashlib
from io import BytesIO
import json
import os
from pathlib import Path, PurePosixPath
import plistlib
import subprocess
import sys
import zipfile

from PIL import Image

GAMES = {1: 'Kingdom Rush', 2: 'Kingdom Rush Frontiers', 3: 'Kingdom Rush Origins',
         4: 'Kingdom Rush Vengeance', 5: 'Kingdom Rush Alliance', 6: 'Kingdom Rush Genesis'}


def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def save_json(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')


def safe_target(root, name):
    name = PurePosixPath(name.replace('\\', '/'))
    if name.is_absolute() or any(x in ('..', '') or ':' in x for x in name.parts):
        raise ValueError(f'Unsafe archive member: {name}')
    target = root.joinpath(*name.parts).resolve()
    if not target.is_relative_to(root.resolve()):
        raise ValueError(f'Archive path escapes destination: {name}')
    return target


def put(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    if path.exists():
        if path.read_bytes() != data:
            raise FileExistsError(f'Refusing to replace differing file: {path}')
    else:
        path.write_bytes(data)


def snapshot(common):
    result = {}
    for number, name in GAMES.items():
        folder = common/name
        result[str(number)] = {str(p.relative_to(folder)).replace('\\', '/'): digest(p)
                               for p in sorted(folder.rglob('*')) if p.is_file()}
        print(f'Baseline KR{number}: {len(result[str(number)])} installed files', flush=True)
    return result


def extract(args):
    args.output.mkdir(parents=True, exist_ok=True)
    baseline_path = args.output/'source-before.json'
    if baseline_path.exists():
        raise FileExistsError('An export already exists; do not overwrite its original baseline.')
    # Existing requested folders may be empty, but no unknown content is replaced.
    for number in GAMES:
        folder = args.output/f'王国保卫战{number}'
        if folder.exists() and any(folder.iterdir()):
            raise FileExistsError(f'Destination is not empty: {folder}')
    baseline = snapshot(args.common)
    save_json(baseline_path, baseline)
    for number, name in GAMES.items():
        source = args.common/name
        target = args.output/f'王国保卫战{number}'
        raw = target/'原始解包'
        entries = []
        exe = source/(name+'.exe')
        if zipfile.is_zipfile(exe):
            with zipfile.ZipFile(exe) as archive:
                seen = set()
                for info in archive.infolist():
                    if info.is_dir():
                        continue
                    dest = safe_target(raw, info.filename)
                    key = str(dest).casefold()
                    if key in seen:
                        raise ValueError(f'Duplicate Windows archive path: {info.filename}')
                    seen.add(key)
                    data = archive.read(info)  # ZIP CRC is checked on read.
                    put(dest, data)
                    entries.append({'path': str(dest.relative_to(target)).replace('\\', '/'),
                                    'source': 'exe_zip:'+info.filename, 'bytes': len(data),
                                    'sha256': hashlib.sha256(data).hexdigest()})
            # Keep loose wallpapers, runtime files, licenses, etc. separately.
            for path in sorted(source.rglob('*')):
                if path.is_file() and path != exe:
                    dest = safe_target(target/'安装附加文件', str(path.relative_to(source)))
                    data = path.read_bytes(); put(dest, data)
                    entries.append({'path': str(dest.relative_to(target)).replace('\\', '/'),
                                    'source': str(path.relative_to(source)).replace('\\', '/'),
                                    'bytes': len(data), 'sha256': hashlib.sha256(data).hexdigest()})
        else:
            for path in sorted(source.rglob('*')):
                if path.is_file():
                    dest = safe_target(raw, str(path.relative_to(source)))
                    data = path.read_bytes(); put(dest, data)
                    entries.append({'path': str(dest.relative_to(target)).replace('\\', '/'),
                                    'source': str(path.relative_to(source)).replace('\\', '/'),
                                    'bytes': len(data), 'sha256': hashlib.sha256(data).hexdigest()})
        save_json(target/'提取清单.json', {'game': number, 'installed_name': name,
                  'source_directory': str(source), 'source_exe_sha256': digest(exe), 'files': entries})
        print(f'Extracted KR{number}: {len(entries)} files, {sum(e["bytes"] for e in entries):,} bytes', flush=True)


def compiler(dll):
    # Compile source without calling lua_pcall/lua_call or executing its contents.
    directory = os.add_dll_directory(str(dll.parent))
    lib = ctypes.CDLL(str(dll))
    lib.luaL_newstate.restype = ctypes.c_void_p
    lib.luaL_loadbuffer.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_size_t, ctypes.c_char_p]
    lib.luaL_loadbuffer.restype = ctypes.c_int
    lib.lua_tolstring.argtypes = [ctypes.c_void_p, ctypes.c_int, ctypes.POINTER(ctypes.c_size_t)]
    lib.lua_tolstring.restype = ctypes.c_char_p
    lib.lua_close.argtypes = [ctypes.c_void_p]
    def check(data):
        state = lib.luaL_newstate()
        if not state:
            raise MemoryError('Cannot create compile-only Lua state')
        try:
            status = lib.luaL_loadbuffer(state, data, len(data), b'@decompiled-reference.lua')
            return None if status == 0 else (lib.lua_tolstring(state, -1, None) or b'compile failed').decode('utf-8', 'replace')
        finally:
            lib.lua_close(state)
    check.directory = directory
    return check


def decompile_one(job):
    source, tool, work, timeout = job
    work.mkdir(parents=True, exist_ok=True)
    out = work/'source.lua'
    logs = []
    status = 'failed'
    for tolerant in (False, True):
        command = [sys.executable, str(tool/'main.py'), '-f', str(source), '-o', str(out)]
        if tolerant:
            command.append('--catch_asserts')
        try:
            run = subprocess.run(command, capture_output=True, timeout=timeout,
                                 env={**os.environ, 'PYTHONIOENCODING': 'utf-8'},
                                 creationflags=getattr(subprocess, 'CREATE_NO_WINDOW', 0))
            log = (run.stdout+run.stderr).decode('utf-8', 'replace')
            logs.append(('tolerant' if tolerant else 'strict')+'\n'+log)
            if run.returncode == 0 and out.exists() and out.stat().st_size:
                status = 'partial' if tolerant or 'Decompilation Error' in log else 'decompiled'
                break
        except subprocess.TimeoutExpired:
            logs.append(f'timeout after {timeout}s')
            break
    data = out.read_bytes() if status != 'failed' else None
    return status, data, '\n'.join(logs)


def assembly(source, tool):
    # Parse bytecode and dump instructions/constants only; avoid AST decompilation.
    code = ('import sys;sys.path.insert(0,sys.argv[1]);import main,ljd.rawdump.parser,ljd.pseudoasm.writer;'
            'h,p=ljd.rawdump.parser.parse(sys.argv[2],lambda h:main.set_luajit_version(2.0 if h.version==1 else 2.1));'
            'assert p is not None;ljd.pseudoasm.writer.write(sys.stdout,h,p)')
    run = subprocess.run([sys.executable, '-c', code, str(tool), str(source)],
                         capture_output=True, timeout=30,
                         env={**os.environ, 'PYTHONIOENCODING': 'utf-8'},
                         creationflags=getattr(subprocess, 'CREATE_NO_WINDOW', 0))
    return run.returncode, run.stdout, run.stderr.decode('utf-8', 'replace')


def dds_png(source, dest):
    """Decode a browsing copy, preserving any existing, matching PNG."""
    with Image.open(source) as image:
        rgba = image.convert('RGBA')
        if dest.exists():
            with Image.open(dest) as existing:
                if existing.size != rgba.size or existing.convert('RGBA').tobytes() != rgba.tobytes():
                    raise FileExistsError(f'Refusing to replace differing PNG: {dest}')
        else:
            buffer = BytesIO()
            rgba.save(buffer, format='PNG')
            put(dest, buffer.getvalue())


def derivatives(args):
    tool = args.ljd.resolve()
    commit = subprocess.check_output(['git', '-C', str(tool), 'rev-parse', 'HEAD']).decode().strip()
    syntax_check = compiler(args.common/GAMES[6]/'lua51.dll')
    jobs, targets, reports = {}, {}, {n: [] for n in GAMES}
    for number in GAMES:
        root = args.output/f'王国保卫战{number}'
        for source in sorted((root/'原始解包').rglob('*.lua')):
            relative = source.relative_to(root/'原始解包')
            key = digest(source)
            jobs.setdefault(key, (source, tool, args.work/key, args.timeout))
            targets.setdefault(key, []).append((number, relative))
    print(f'Lua: {sum(map(len,targets.values()))} files, {len(jobs)} unique bytecode hashes', flush=True)
    with ThreadPoolExecutor(max_workers=args.workers) as pool:
        futures = {pool.submit(decompile_one, job): key for key, job in jobs.items()}
        for index, future in enumerate(as_completed(futures), 1):
            key = futures[future]
            status, data, log = future.result()
            if data is not None:
                error = syntax_check(data)
                if error:
                    status = 'partial'; log += '\nCompile-only syntax check: '+error
            asm = None
            if status != 'decompiled':
                try:
                    rc, asm, err = assembly(jobs[key][0], tool)
                    if rc:
                        asm = None; log += '\nAssembly error: '+err
                except subprocess.TimeoutExpired:
                    log += '\nAssembly timeout'
            for number, relative in targets[key]:
                root = args.output/f'王国保卫战{number}'
                record = {'path': relative.as_posix(), 'bytecode_sha256': key, 'status': status,
                          'syntax_valid': data is not None and syntax_check(data) is None}
                if data is not None:
                    folder = '反编译脚本' if status == 'decompiled' else '不完整脚本'
                    dest = root/folder/relative; put(dest, data)
                    record['output'] = dest.relative_to(root).as_posix()
                    record['sha256'] = hashlib.sha256(data).hexdigest()
                if asm:
                    dest = root/'字节码反汇编'/relative.with_suffix('.asm.txt'); put(dest, asm)
                    record['assembly'] = dest.relative_to(root).as_posix()
                if log.strip():
                    dest = root/'处理日志'/relative.with_suffix('.log.txt'); put(dest, log.encode('utf-8'))
                reports[number].append(record)
            if index % 100 == 0 or index == len(jobs):
                print(f'Decompile {index}/{len(jobs)} unique; current={status}', flush=True)
    for number in GAMES:
        root = args.output/f'王国保卫战{number}'
        images, configs = [], []
        for source in sorted((root/'原始解包').rglob('*')):
            if not source.is_file():
                continue
            relative = source.relative_to(root/'原始解包')
            if source.suffix.lower() == '.dds':
                dest = root/'可浏览图片'/relative.with_suffix('.png'); dest.parent.mkdir(parents=True, exist_ok=True)
                try:
                    dds_png(source, dest)
                    images.append({'source': relative.as_posix(), 'output': dest.relative_to(root).as_posix(), 'status': 'converted', 'sha256': digest(dest)})
                except Exception as exc:
                    images.append({'source': relative.as_posix(), 'status': 'failed', 'error': str(exc)})
            elif source.suffix.lower() == '.plist':
                data = source.read_bytes()
                if data.startswith(b'bplist'):
                    dest = root/'可读配置'/relative
                    put(dest, plistlib.dumps(plistlib.loads(data), fmt=plistlib.FMT_XML, sort_keys=False))
                    configs.append({'source': relative.as_posix(), 'output': dest.relative_to(root).as_posix(), 'sha256': digest(dest)})
        report = {'game': number, 'tool': 'https://github.com/Aussiemon/ljd', 'tool_commit': commit,
                  'lua': sorted(reports[number], key=lambda x:x['path']), 'dds': images, 'binary_plist': configs}
        save_json(root/'处理报告.json', report)
        counts = {s: sum(x['status'] == s for x in reports[number]) for s in ('decompiled','partial','failed')}
        (root/'阅读说明.md').write_text(
            f'# 王国保卫战{number}：{GAMES[number]}\n\n'
            '原始解包保留安装资源的原始目录及字节；提取清单记录来源、大小和SHA256。\n\n'
            f'反编译脚本：{counts["decompiled"]}份通过严格反编译及语法解析；不完整脚本：{counts["partial"]}份；未恢复Lua：{counts["failed"]}份。'
            '这些文件用于阅读，不保证与原始源码语义完全一致，不自动运行或替换游戏脚本。缺失原注释/变量名无法保证恢复。\n\n'
            '不完整/失败项见处理报告与处理日志；可用的指令及常量保存在字节码反汇编，原始字节码仍在原始解包。\n\n'
            f'可浏览图片保存DDS解码后的PNG（{sum(x["status"]=="converted" for x in images)}张）；原始PNG可直接在原始解包打开。'
            '图片是原图集，不宣称每个精灵帧已独立裁切；EXO3、着色器二进制等保留原始格式。音频Ogg/MP3保留原音频。\n\n'
            f'可读配置包含{len(configs)}份二进制plist的XML副本；原XML/JSON/CSV/TSV直接查原始解包。\n\n'
            + ('本机四代为原生程序，未提供Lua字节码。已提取全部散装图片、音频、配置并保留程序；未将其C++机器码还原成完整源码。\n\n' if number == 4 else '')
            + f'工具：Aussiemon/ljd，提交{commit}，GPL-3.0及上游MIT；本次不执行游戏Lua，仅调用LuaJIT解析生成文本的语法。\n', encoding='utf-8')
        print(f'Derivatives KR{number}: {counts}, DDS={len(images)}, plist={len(configs)}', flush=True)


def verify(args):
    before = json.loads((args.output/'source-before.json').read_text(encoding='utf-8'))
    after = snapshot(args.common)
    if before != after:
        raise AssertionError('Installed source file hashes or full file sets changed')
    save_json(args.output/'source-after.json', after)
    summaries = []
    for number in GAMES:
        root = args.output/f'王国保卫战{number}'
        entries = json.loads((root/'提取清单.json').read_text(encoding='utf-8'))['files']
        formats = {}
        unexpected = []
        for item in entries:
            path = safe_target(root, item['path'])
            assert path.stat().st_size == item['bytes'] and digest(path) == item['sha256'], path
            ext = path.suffix.lower()
            if ext in ('.png','.dds','.ogg','.mp3','.lua','.plist','.exo3'):
                with path.open('rb') as stream:
                    header = stream.read(16)
                expected = {'.png': (b'\x89PNG\r\n\x1a\n',), '.dds': (b'DDS ',),
                            '.ogg': (b'OggS',), '.mp3': (b'ID3', b'\xff\xfb'),
                            '.lua': (b'\x1bLJ\x01',b'\x1bLJ\x02'),
                            '.plist': (b'<?xml',b'bplist'), '.exo3': (b'return {',)}[ext]
                formats[ext] = formats.get(ext, 0)+1
                if not header.startswith(expected):
                    unexpected.append({'path': item['path'], 'header': header.hex()})
        report = json.loads((root/'处理报告.json').read_text(encoding='utf-8'))
        luas = {p.relative_to(root/'原始解包').as_posix() for p in (root/'原始解包').rglob('*.lua')}
        assert luas == {x['path'] for x in report['lua']}
        for item in report['lua'] + report['dds'] + report['binary_plist']:
            if 'output' in item:
                assert digest(safe_target(root, item['output'])) == item['sha256']
            if 'assembly' in item:
                assert safe_target(root, item['assembly']).stat().st_size > 0
        summary = {'game': number, 'original_files': len(entries), 'lua_total': len(luas),
                   **{s: sum(x['status'] == s for x in report['lua']) for s in ('decompiled','partial','failed')},
                   'dds_converted': sum(x['status'] == 'converted' for x in report['dds']),
                   'dds_failed': sum(x['status'] == 'failed' for x in report['dds']),
                   'binary_plist_xml': len(report['binary_plist'])}
        summaries.append(summary)
        save_json(root/'文件格式核验.json', {'standard_header_counts': formats, 'unexpected': unexpected})
        assert not unexpected, unexpected
        print('Verified '+json.dumps(summary), flush=True)
    save_json(args.output/'总清单.json', {'source_unchanged': True, 'games': summaries})
    print('PASS: all six installed source trees unchanged; originals and derivative hashes verified.', flush=True)


def retry_timeouts(args):
    """Give large timed-out chunks a longer budget; retain initial failure evidence."""
    check = compiler(args.common/GAMES[6]/'lua51.dll')
    known = json.loads(args.recovered.read_text(encoding='utf-8')) if args.recovered else {}
    jobs, records, reports = {}, {}, {}
    for number in GAMES:
        root = args.output/f'王国保卫战{number}'
        report = json.loads((root/'处理报告.json').read_text(encoding='utf-8'))
        reports[number] = report
        for item in report['lua']:
            if item['status'] != 'failed':
                continue
            log = root/'处理日志'/Path(item['path']).with_suffix('.log.txt')
            if not log.exists() or 'timeout' not in log.read_text(encoding='utf-8'):
                continue
            key = item['bytecode_sha256']
            if args.recovered_only and key not in known:
                continue
            source = safe_target(root/'原始解包', item['path'])
            assert digest(source) == key
            jobs.setdefault(key, (source, args.ljd.resolve(), args.work/'retry'/key, args.timeout))
            records.setdefault(key, []).append((number, item))
    def run(key, job):
        if key in known:
            cache = known[key]; path = Path(cache['output'])
            assert digest(path) == cache['sha256'] and check(path.read_bytes()) is None
            return 'decompiled', path.read_bytes(), 'Prior strict retry succeeded; generated Lua syntax checked.'
        return decompile_one(job)
    with ThreadPoolExecutor(max_workers=args.workers) as pool:
        futures = {pool.submit(run, key, job): key for key, job in jobs.items()}
        for future in as_completed(futures):
            key = futures[future]; status, data, log = future.result()
            if data is not None and check(data) is not None:
                status = 'partial'
            for number, item in records[key]:
                root = args.output/f'王国保卫战{number}'
                dest = root/'处理日志'/Path(item['path']).with_suffix('.retry.log.txt')
                put(dest, log.encode('utf-8'))
                item['long_retry_seconds'] = args.timeout
                if data is not None:
                    dest = root/('反编译脚本' if status == 'decompiled' else '不完整脚本')/item['path']
                    put(dest, data)
                    item.update(status=status, output=dest.relative_to(root).as_posix(),
                                sha256=digest(dest), syntax_valid=check(data) is None)
            print(f'Long retry {records[key][0][1]["path"]}: {status}', flush=True)
    for number, report in reports.items():
        root = args.output/f'王国保卫战{number}'
        save_json(root/'处理报告.json', report)
        counts = {s: sum(x['status'] == s for x in report['lua']) for s in ('decompiled','partial','failed')}
        path = root/'阅读说明.md'; text = path.read_text(encoding='utf-8')
        start = text.index('反编译脚本：'); end = text.index('这些文件用于阅读', start)
        text = (text[:start] + f'反编译脚本：{counts["decompiled"]}份通过严格反编译及语法解析；不完整脚本：{counts["partial"]}份；未恢复Lua：{counts["failed"]}份。' + text[end:])
        path.write_text(text, encoding='utf-8')


def media_index(root, report):
    """Index original media and animation candidates without guessing bindings."""
    entries = json.loads((root/'提取清单.json').read_text(encoding='utf-8'))['files']
    images, audio, animations = [], [], []
    lua_outputs = {x['path']: x.get('output') for x in report['lua']}
    converted = {x['source']: x['output'] for x in report['dds'] if x['status'] == 'converted'}
    for item in entries:
        path = Path(item['path'])
        ext = path.suffix.lower()
        record = {k: item[k] for k in ('path', 'bytes', 'sha256')}
        if ext in ('.png', '.dds'):
            with Image.open(root/path) as picture:
                record.update(width=picture.width, height=picture.height)
                picture.verify()
            if ext == '.dds':
                relative = path.relative_to('原始解包').as_posix()
                record['png_copy'] = converted.get(relative)
            images.append(record)
        elif ext in ('.ogg', '.mp3', '.wav'):
            audio.append(record)
        elif ext in ('.exo3', '.plist') or (ext == '.lua' and
                ('/images/' in item['path'] or 'animation' in item['path'].lower())):
            # Lua image tables/plists can include static atlas regions as well as animations.
            # Keep them searchable, never claim each candidate is a complete playable action.
            if ext == '.exo3':
                record['readable_copy'] = (Path('可读动画')/path.relative_to('原始解包').with_suffix('.lua')).as_posix()
            elif ext == '.lua':
                record['readable_copy'] = lua_outputs.get(path.relative_to('原始解包').as_posix())
            animations.append(record)
    index = {'images': images, 'audio': audio, 'animation_and_atlas_candidates': animations}
    save_json(root/'媒体索引.json', index)
    counts = {'png': sum(Path(x['path']).suffix.lower() == '.png' for x in images),
              'dds': sum(Path(x['path']).suffix.lower() == '.dds' for x in images),
              'audio': len(audio), 'animation_candidates': len(animations)}
    lines = ['# 图片、动画与音频导航', '',
             f'原始PNG {counts["png"]}张；DDS {counts["dds"]}张；音频{counts["audio"]}个；动画/图集配置候选{counts["animation_candidates"]}份。', '',
             '- [原始解包](原始解包/)：原PNG、Ogg/MP3及图集/动画配置，保持游戏内部目录。',
             '- [媒体索引](媒体索引.json)：完整文件路径、大小、SHA256；图片含尺寸，DDS附PNG副本路径。',
             '- DDS的PNG副本位于可浏览图片；5/6代EXO3明文表的.lua副本位于可读动画。',
             '- 动画由图集和帧/时间配置共同组成，尚未逐帧裁切或转成GIF；候选清单也含静态图集配置。',
             '- 音频原样保留，可直接播放Ogg/MP3；声音事件与文件对应关系可在原始配置/辅助反编译脚本中查找。', '',
             '## 常用素材目录', '']
    for label, records in [('图片', images), ('音频', audio), ('动画/图集配置', animations)]:
        folders = sorted({Path(x['path']).parent.as_posix() for x in records})
        lines.append(f'### {label}')
        lines.append('')
        lines += [f'- [{folder}]({folder}/)' for folder in folders]
        lines.append('')
    put(root/'素材导航.md', '\n'.join(lines).encode('utf-8'))
    return counts


def finalize(args):
    """Add browsing copies of plaintext animation/localization and tool provenance."""
    tool = args.ljd.resolve()
    tool_commit = subprocess.check_output(['git', '-C', str(tool), 'rev-parse', 'HEAD']).decode().strip()
    extras = []
    for number in GAMES:
        root = args.output/f'王国保卫战{number}'
        animations, texts = [], []
        for source in sorted((root/'原始解包').rglob('*')):
            if not source.is_file():
                continue
            if source.suffix == '.exo3':
                data = source.read_bytes()
                # These installed EXO3 files are plaintext Lua table data, not encrypted.
                if data.startswith(b'return {'):
                    dest = root/'可读动画'/source.relative_to(root/'原始解包').with_suffix('.lua')
                    put(dest, data)
                    animations.append({'source': source.relative_to(root).as_posix(),
                                       'output': dest.relative_to(root).as_posix(), 'sha256': digest(dest)})
            elif source.name.startswith('Localized_') and not source.suffix:
                data = source.read_bytes()
                data.decode('utf-8-sig')
                dest = root/'可读文本'/source.relative_to(root/'原始解包').with_suffix('.txt')
                put(dest, data)
                texts.append({'source': source.relative_to(root).as_posix(),
                              'output': dest.relative_to(root).as_posix(), 'sha256': digest(dest)})
        save_json(root/'浏览副本清单.json', {'plaintext_exo3': animations, 'plaintext_localization': texts})
        for item in animations+texts:
            assert digest(root/item['source']) == digest(root/item['output']) == item['sha256']
        report = json.loads((root/'处理报告.json').read_text(encoding='utf-8'))
        counts = media_index(root, report)
        extras.append({'game': number, 'plaintext_exo3': len(animations), 'plaintext_localization': len(texts), **counts})
    # Only this small exporter and public tool source/licenses, never personal caches.
    dest = args.output/'工具与复现'
    put(dest/'export_kingdom_rush_reference.py', Path(__file__).read_bytes())
    tool_files = []
    for source in sorted(tool.rglob('*')):
        relative = source.relative_to(tool)
        if source.is_file() and '.git' not in relative.parts and '__pycache__' not in relative.parts and source.suffix != '.pyc':
            out = dest/'ljd'/relative; put(out, source.read_bytes())
            tool_files.append({'path': out.relative_to(args.output).as_posix(), 'sha256': digest(out)})
    save_json(dest/'工具来源.json', {'url': 'https://github.com/Aussiemon/ljd',
              'commit': tool_commit, 'licenses': ['GPL-3.0','MIT upstream'], 'files': tool_files})
    save_json(args.output/'浏览副本总览.json', extras)
    summary = json.loads((args.output/'总清单.json').read_text(encoding='utf-8'))
    lines = ['# 王国保卫战1—6代本机参考档案', '',
             '整理日期：2026-10-11。来源为本机Steam目录；逐文件来源、SHA256及处理状态见各代清单。', '',
             '主要用途：查找图片、动画和音频。原始图集与动画配置配套保留，音频保持Ogg/MP3原格式；Lua反编译仅作为查找资源绑定的辅助资料。', '',
             '## 从这里开始', '']
    for row in summary['games']:
        n = row['game']
        media = next(x for x in extras if x['game'] == n)
        lines.append(f'- [王国保卫战{n}：{GAMES[n]}](王国保卫战{n}/素材导航.md)：PNG {media["png"]}张，DDS转PNG {row["dds_converted"]}张，音频{media["audio"]}个；[处理说明](王国保卫战{n}/阅读说明.md)。')
    lines += ['', '## 目录与限制', '',
              '- 原始解包：PNG/Ogg/MP3/配置/原始字节码，保留原目录和字节。1/2/3/5/6代从EXE内嵌ZIP提取；4代散装文件原样复制。',
              '- 素材导航.md/媒体索引.json：每代按图片、动画/图集配置和音频列出实际文件路径、尺寸及来源哈希。',
              '- 反编译脚本：严格LJD处理并通过LuaJIT语法解析的Lua；辅助查阅资源绑定，未执行，不保证与开发者源码语义等价。',
              '- 不完整脚本、字节码反汇编、处理日志：明确标记无法完整还原的文件；原始字节码始终保留。',
              '- 可浏览图片：DDS解码PNG副本；原PNG直接在原始解包打开。图集未逐帧拆图，原比例和透明保持。',
              '- 可读动画：5/6代原本已是明文Lua表的EXO3，另存.lua方便阅读，不是新还原的代码。',
              '- 可读文本：4代无扩展名的明文本地化文件另存.txt；其他代的本地化位于反编译脚本/_assets。',
              '- 四代原生C++程序未还原成完整源码；其图片、音频、设置、动画、关卡和文本可查原始解包/KR4、KR4_PC。', '',
              '## 加密与验证', '',
              '五个内嵌ZIP无加密标志，全部条目解包时校验CRC；所有Lua文件具有标准LuaJIT字节码头，属于编译格式。四代PNG/plist/Ogg具标准文件头，中文明文可读；DDS和EXO3是资源格式，不因无法用记事本直接读就判为加密。', '',
              'source-before.json/source-after.json完整安装文件SHA256和集合一致；总清单及各代提取清单/处理报告记录原件和衍生文件核验。未改安装目录、存档或Mod部署。', '',
              '## 工具', '',
              f'[Aussiemon/ljd](https://github.com/Aussiemon/ljd)，提交`{tool_commit}`；GPL-3.0及上游MIT许可证随工具保存。',
              '工具与复现包含本次导出脚本和公开LJD源码；依赖Python 3.11+、Pillow与本机64位LuaJIT DLL。extract阶段只接受空输出目录；derive生成可读副本；retry用较长时限补查超时文件；verify核对原件/衍生哈希与全部安装文件；finalize生成浏览索引。无需也不应运行导出的游戏脚本。', '',
              '复现时用--common指定Steam common、--output指定新的空目录、--ljd指定本目录工具与复现/ljd、--work指定临时目录。五阶段保持相同路径参数，依次extract、derive、可选retry、verify、finalize；本次derive使用--workers 4 --timeout 90，二代game_templates另以300秒预算恢复后合并。不要对现有档案再次extract。', '']
    put(args.output/'README.md', '\n'.join(lines).encode('utf-8'))
    print('Finalized '+json.dumps(extras), flush=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('mode', choices=['extract','derive','retry','verify','finalize'])
    parser.add_argument('--common', type=Path, default=Path('D:/steam/steamapps/common'))
    parser.add_argument('--output', type=Path, default=Path('C:/Users/Lenovo/Desktop/王国保卫战反编译文件'))
    parser.add_argument('--ljd', type=Path, default=Path('.work/tools/ljd'))
    parser.add_argument('--work', type=Path, default=Path('.work/kr-reference-export'))
    parser.add_argument('--workers', type=int, default=4)
    parser.add_argument('--timeout', type=int, default=45)
    parser.add_argument('--recovered', type=Path, help='Previously completed strict retry results indexed by bytecode SHA256')
    parser.add_argument('--recovered-only', action='store_true', help='Merge known retry results without starting additional decompilation jobs')
    args = parser.parse_args()
    args.output = args.output.resolve(); args.common = args.common.resolve(); args.work = args.work.resolve()
    if args.workers < 1 or args.timeout <= 0:
        parser.error('workers and timeout must be positive')
    if args.output == args.common or args.output.is_relative_to(args.common):
        raise ValueError('Output must never be inside a game installation')
    {'extract': extract, 'derive': derivatives, 'retry': retry_timeouts,
     'verify': verify, 'finalize': finalize}[args.mode](args)
