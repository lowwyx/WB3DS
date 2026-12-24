# collects the string literals of the game -> list of (string, first place)
import re,sys,os
SRC=['main.c','game.c','engine.c','world0.h','campaign.h','lifedef.h','life.h','menus.h','inv.h','work.h','cut.h','game.h']
def unesc(s): return s.replace('\\"','"').replace('\\n','\n').replace('\\\\','\\')
TOK=re.compile(r'//[^\n]*|/\*.*?\*/|"((?:\\.|[^"\\\n])*)"|\'(?:\\.|[^\'\\])+\'|#include[^\n]*',re.S)
def literals(root='source'):
    out={}
    for f in SRC:
        s=open(os.path.join(root,f),encoding='utf8').read(); last=None; cur=None; start=0
        def flush():
            if cur is not None and unesc(cur) not in out: out[unesc(cur)]=(f,s.count('\n',0,start)+1,s[max(0,start-60):start].replace('\n',' '))
        for m in TOK.finditer(s):
            if m.group(1) is None: continue
            if cur is not None and s[last:m.start()].strip()=='' : cur+=m.group(1); last=m.end(); continue
            flush(); cur=m.group(1); start=m.start(); last=m.end()
        flush()
    return out
if __name__=='__main__':
    L=literals(); n=0
    for k,(f,l,c) in L.items():
        print(f'{f}:{l}\t{k!r}'); n+=len(k)
    print(len(L),n,file=sys.stderr)
