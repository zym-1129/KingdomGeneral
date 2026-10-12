"""Read a closed subset of literal Lua tables. Never evaluates Lua or calls."""
import ast
import re

TOKEN = re.compile(r"\s*(?:(--[^\n]*(?:\n|$))|('[^'\\]*(?:\\.[^'\\]*)*'|\"[^\"\\]*(?:\\.[^\"\\]*)*\")|(-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?)|([A-Za-z_][A-Za-z_0-9]*)|([{}\[\]=,;]))")

def read_literal(raw):
    text = raw.decode('utf-8-sig') if isinstance(raw, bytes) else raw
    tokens=[]; pos=0
    while text[pos:].strip():
        m=TOKEN.match(text,pos)
        if not m: raise ValueError(('Non-literal Lua text',text[pos:pos+80]))
        pos=m.end()
        if m[1] is None: tokens.append(next(v for v in m.groups()[1:] if v is not None))
    index=0
    def take(value=None):
        nonlocal index
        result=tokens[index];index+=1
        if value is not None: assert result==value,(result,value)
        return result
    def value():
        token=take()
        if token=='{':
            result={}; n=1
            while tokens[index]!='}':
                if tokens[index]=='[':
                    take('[');key=value();take(']');take('=');result[key]=value()
                elif index+1<len(tokens) and tokens[index+1]=='=':
                    key=take();take('=');result[key]=value()
                else:result[n]=value();n+=1
                if tokens[index] in (',',';'):take()
                else:assert tokens[index]=='}'
            take('}');return result
        if token[0] in ('\"',"'"):return ast.literal_eval(token)
        if token in ('true','false','nil'):return {'true':True,'false':False,'nil':None}[token]
        if re.fullmatch(r'-?\d+(?:\.\d+)?(?:[eE][+-]?\d+)?',token):return float(token) if any(c in token for c in '.eE') else int(token)
        raise ValueError(('Not a literal value',token))
    take('return');result=value();assert index==len(tokens)
    return result
