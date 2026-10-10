"""Read LuaJIT literal constants for source audits; never execute game scripts."""
import struct
from extract_hero_portraits import Reader

def prototypes(raw):
    r=Reader(raw); assert r.take(3)==b'\x1bLJ'; version=r.take(1)[0]; assert version in (1,2)
    flags=r.uleb(); assert not flags&1
    if not flags&2:r.take(r.uleb())
    result=[]; stack=[]
    while (length:=r.uleb()):
        end=r.pos+length
        pflags,params,frames,uv=r.take(4); ngc,nnum,ncode=r.uleb(),r.uleb(),r.uleb()
        debug=0
        if not flags&2:
            debug=r.uleb()
            if debug:r.uleb();r.uleb()
        code=r.take(ncode*4);r.take(uv*2)
        gc=[]
        for _ in range(ngc):
            kind=r.uleb()
            if kind>=5:value=r.take(kind-5).decode('utf-8')
            elif kind==1:
                array,hashes=r.uleb(),r.uleb();value={i:r.constant() for i in range(array)}
                for _ in range(hashes):key=r.constant();value[key]=r.constant()
            elif kind==0:value={'__child':stack.pop()}
            else:raise ValueError(('KGC',kind))
            gc.append(value)
        for _ in range(nnum):
            number=r.uleb()
            if number&1:r.uleb()
        r.take(debug);assert r.pos==end
        gc.reverse(); result.append({'gc':gc,'code':list(struct.iter_unpack('BBBB',code)),'version':version,'params':params,'uv':uv,'nnum':nnum})
        stack.append(len(result)-1)
    assert r.pos==len(raw)
    return result
