"""Closed LuaJIT v1 literal table decoder. No calls/globals/control flow accepted."""
import copy
from kr_luajit_constants import prototypes

def literal_table(raw):
    p, = prototypes(raw)
    assert p['version']==1 and p['nnum']==p['params']==p['uv']==0
    registers={};result=None
    for op,a,c,b in p['code']:
        d=c+256*b
        if op==51:registers[a]=copy.deepcopy(p['gc'][d])
        elif op==50:registers[a]={}
        elif op==37:registers[a]=p['gc'][d]
        elif op==39:registers[a]=d-65536 if d>=32768 else d
        elif op==18:registers[a]=-registers[d]
        elif op==58:registers[b][p['gc'][c]]=registers[a]
        elif op==57:registers[b][registers[c]]=registers[a]
        elif op==59:registers[b][c]=registers[a]
        elif op==72:result=registers[a]
        else:raise ValueError(('Not a literal table instruction',op))
    assert isinstance(result,dict)
    return result

def array(value):
    # Lua TDUP reserves key 0 as nil; array values start at one.
    keys=sorted(k for k in value if isinstance(k,int) and k>0)
    assert keys==list(range(1,len(keys)+1))
    return [value[k] for k in keys]
