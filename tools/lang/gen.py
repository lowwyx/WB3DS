# en.tsv (German <tab> English) -> source/lang_en.h, and checks: every text of the game translated, same % arguments, translating twice changes nothing.
# Run from the main folder after every change of a text: python tools/lang/gen.py
import re,sys
sys.path.insert(0,'tools/lang'); from extract import literals
sys.stdout.reconfigure(encoding='utf8')
D={}
for n,l in enumerate(open('tools/lang/en.tsv',encoding='utf8').read().split('\n')):
    if not l or l.startswith('#'): continue
    a,b=l.split('\t'); a=a.replace('\\n','\n'); b=b.replace('\\n','\n')
    if a in D: print('twice:',a)
    D[a]=b
bad=0
SPEC=re.compile(r'%(?:(\d+)\$)?([-+#0-9.l]*)([a-z%*])')
def args(s):
    r={}; q=0
    for m in SPEC.finditer(s):
        if m.group(3)=='%': continue
        if m.group(1): p=int(m.group(1))-1
        else: p=q; q+=1
        c=m.group(3); r[p]='d' if c in 'duxc' else c
    return r
keep=set(open('tools/lang/same.txt',encoding='utf8').read().split('\n')) # texts that are the same in both languages, and names of files
L=literals()
for k,(f,l,c) in L.items():
    e=k.replace('\n','\\n')
    if not re.search(r'[A-Za-zÄÖÜäöü]{2}',re.sub(r'%[-+.\d]*l?[a-z]','',k)) or k in D or e in keep or re.match(r'(Graf|König|Burg|Haus) \S+( \S+)?$',k): continue
    print(f'not translated: {f}:{l} {e}'); bad+=1
for a,b in D.items():
    if a not in L: print('no longer used:',a.replace('\n','\\n'))
    A,B=args(a),args(b)
    if any(B[p]!=A.get(p) for p in B) or '*' in A.values(): print('arguments differ:',a,'|',b); bad+=1
    elif len(B)<len(A): print('argument left out (fine if meant):',b.replace('\n','\\n'))
    if b in D and D[b]!=b: print('would be translated twice:',a,'->',b,'->',D[b]); bad+=1
    if len(a.encode())<72<=len(b.encode())+1: print('longer than a button text:',b)
esc=lambda s:s.replace('\\','\\\\').replace('"','\\"').replace('\n','\\n')
open('source/lang_en.h','w',encoding='utf8',newline='\n').write('/* made by tools/lang/gen.py */\n'+''.join(f'{{"{esc(a)}","{esc(b)}"}},\n' for a,b in D.items()))
print(len(D),'texts,',bad,'problems'); sys.exit(bad>0)
