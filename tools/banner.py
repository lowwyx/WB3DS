# Builds homemenu/banner.bnr: the animated 3D banner of the HOME Menu (CBMD > CGFX model + skeleton animation, CWAV sound).
# File layout learned from pycgfx by skyfloogle (MIT licence, github.com/skyfloogle/pycgfx); written new for this game.
# Only rigid parts move (one bone each, no skinning): skinned banners are reported to freeze real consoles.
import struct,math,zlib,sys,os
import numpy as np
OUT='build/home/'
# ------------------------------------------------ small object tree: every entry is 4 bytes unless it is raw
class O:
    def __init__(s,*f): s.f=list(f)
class Ref:
    def __init__(s,o): s.o=o
class Raw:
    def __init__(s,b): assert len(b)%4==0; s.b=b
class Sig(str): pass
class Data(bytes): pass
def flat(f):
    for v in f:
        if isinstance(v,(list,tuple)): yield from flat(v)
        else: yield v
def size(o): return sum(len(v.b) if isinstance(v,Raw) else 8 if isinstance(v,Data) else 4 for v in flat(o.f))
def lst(*v): return (len(v),O(*v) if v else None)
def matrix(m): return [float(x) for x in np.array(m)[:3].ravel()]
ID=np.eye(4)
# dictionaries are Patricia trees over the names
class Nd: pass
def bit(n,b): return (ord(n[b//8])>>(b&7))&1
def patricia(names):
    L=max(map(len,names)); root=Nd(); root.r=L*8-1; root.l=root.g=root; root.i=0; root.n='\0'*L; nodes={}
    def find(n,mn=-1):
        c=root; l=c.l
        while c.r>l.r and l.r>mn: c=l; l=c.g if bit(n,c.r) else c.l
        return l,c
    for i,n0 in sorted(enumerate(names),key=lambda k:-len(k[1])):
        n=n0.ljust(L,'\0'); q=Nd(); q.n=n; q.i=i+1; l,_=find(n); b=L*8-1
        while bit(l.n,b)==bit(n,b): b-=1
        l,c=find(n,b); q.r=b; q.l=l if bit(n,b) else q; q.g=q if bit(n,b) else l
        if bit(n,c.r): c.g=q
        else: c.l=q
        nodes[i]=q
    return root,nodes
def dic(items=()):
    items=list(items)
    if not items: return (0,None)
    r,nd=patricia([k for k,_ in items]); f=[Sig('DICT'),12+16*(len(items)+1),len(items),-1,r.l.i|(r.g.i<<16),None,None]
    for i,(k,v) in enumerate(items): q=nd[i]; f+=[q.r,q.l.i|(q.g.i<<16),k,v]
    return (len(items),O(*f))
def pack(root,imag_first=0x14):
    order=[]; strs={}; dats={}; pos={}
    def walk(o,p):
        pos[id(o)]=p; order.append(o); p+=size(o)
        for v in flat(o.f):
            if isinstance(v,O): p=walk(v,p)
            elif isinstance(v,Data): dats.setdefault(bytes(v),0) if len(v) else None
            elif isinstance(v,str) and not isinstance(v,Sig): strs.setdefault(v,0)
        return p
    end=walk(root,0); sb=b''
    for k in strs: strs[k]=end+len(sb); sb+=k.encode()+b'\0'
    # the graphics chip reads textures only from addresses that are multiples of 128: a banner with others looks fine in emulators but freezes the HOME Menu of a real console
    sb+=b'\0'*((120-(end+len(sb)))%128); im=end+len(sb)+8; ib=b''; assert im%128==0
    for k in dats: dats[k]=im+len(ib); ib+=k+b'\0'*(-len(k)%128)
    ib+=b'\0'*(-len(ib)%128); out=bytearray()
    for o in order:
        assert pos[id(o)]==len(out)
        for v in flat(o.f):
            h=len(out)
            if isinstance(v,O): out+=struct.pack('<i',pos[id(v)]-h)
            elif isinstance(v,Ref): out+=struct.pack('<i',pos[id(v.o)]-h if v.o is not None else 0)
            elif isinstance(v,Raw): out+=v.b
            elif isinstance(v,Sig): out+=v.encode()
            elif isinstance(v,Data): out+=struct.pack('<Ii',len(v),dats[bytes(v)]-h-4 if len(v) else 0)
            elif isinstance(v,str): out+=struct.pack('<i',strs[v]-h)
            elif v is None: out+=b'\0\0\0\0'
            elif isinstance(v,(float,np.floating)): out+=struct.pack('<f',v)
            else: out+=struct.pack('<I',int(v)&0xffffffff)
    out+=sb; struct.pack_into('<I',out,0x18,len(out)-0x14); out+=b'IMAG'+struct.pack('<I',len(ib)+8)+ib; struct.pack_into('<I',out,0xc,len(out)); return bytes(out)
# ------------------------------------------------ textures (RGB8, 8x8 tiles, bottom row first)
def swz():
    r=[]
    for y in range(8):
        for x in range(8): r.append(sum(((x>>b)&1)<<(2*b)|((y>>b)&1)<<(2*b+1) for b in range(3)))
    return r
Z=swz()
def texture(name,im,small=False):
    a=np.frombuffer(open(OUT+im,'rb').read(),np.uint8); k=int((len(a)/3)**.5); a=a.reshape(k,k,3)[::-1,:,::-1]; h,w=a.shape[:2]; o=np.zeros((h*w,3),np.uint8); n=0
    for ty in range(0,h,8):
        for tx in range(0,w,8):
            t=a[ty:ty+8,tx:tx+8].reshape(64,3); o[n+np.array(Z)]=t; n+=64
    if small: # RGB565 with a little noise against bands
        q=o.astype(float)+np.random.default_rng(1).uniform(-1,1,o.shape)*[4,2,4]; q=np.clip(q,0,255).astype(np.uint16); raw=((q[:,0]>>3)|(q[:,1]>>2)<<5|(q[:,2]>>3)<<11).astype('<u2').tobytes()
    else: raw=o.tobytes()
    img=O(h,w,Data(raw),0,0,0,0); return O(0x20000011,Sig('TXOB'),0x5000000,name,0,None,h,w,0,0,1,0,0,3 if small else 1,img)
# ------------------------------------------------ materials
def fb(c): return Raw(bytes(int(x*255) for x in c))
def material(name,tx,shine,power):
    col=[(0,0,0,0),(0,0,0,1),(1,1,1,1),(1,1,1,0),(0,0,0,0),(shine,)*3+(1,),(.30,.30,.30,1)]+[(0,0,0,0)]*4
    cols=[[float(x) for x in c] for c in col]+[fb(c) for c in col]+[0]
    ras=[0,2,0.,2,0x10040]; dep=[3,0x41,0x10107,0x3000000,0x80126]; ble=[1,0.,0.,0.,1.,0xE40100,0x803F0100,0x01010000,0,0xff000000,0]; ste=[0,0xD0105,0,0xF0106]
    crd=[0,0,0,0,1.,1.,0.,0.,0.,0]+matrix(ID); smp=O(0x80000000,None,0,0.,0.,0.,0.)
    ti=O(0x80000000,0,O(0x20000004,Sig('TXOB'),0x5000000,'',0,None,tx,Ref(TEX[tx])),smp,0,0x1008E,0xFF000000,0x809F0081,0,3,*([0]*8),0x38); smp.f[1]=Ref(ti)
    shd=O(0x80000001,Sig('SHDR'),0x5000000,'',0,None,'DefaultShader',0)
    lut=O(0x40000000,'LutSet',name,0); flt=O(None,None,None,O(0,0,lut),None,None)
    def tev(i,const=0,rgb=0xFFF,al=0xFFF,crgb=0,cal=0): return [const,rgb|al<<16,0x804F0000|((0xC0 if i<4 else 0xD0)+i*8),0,crgb|cal<<16,0,0]
    # texture; times (light + a base value, so that it is never black); plus the shine
    tv=[tev(0,0,0x003,0x003),tev(1,1,0xFE1,0xFFF,9,0),tev(2,0,0xFE2,0xFFF,8,0),tev(3),tev(4),tev(5)]
    fs=O(0.,0.,0.,0.,2,0,0,0,0,0,flt,tv,0|(7<<4)|(128<<8),0xF0104,0xFF000000,0xF00FD,0,0x200E0,0x400,0x201C3)
    h=lambda t:zlib.crc32((t+name).encode())
    return O(0x8000000,Sig('MTOB'),0x6000000,name,0,None,1,0,0,cols,ras,dep,ble,ste,1,crd,crd,crd,ti,None,None,None,shd,fs,0,0,0,0,0, 0,0,0,h('s'),0,0,0,0,0,h('l'),0,0,0, 0)
def lut_table(name,power):
    v=[(i/256)**power for i in range(256)]; a=[min(int(x*0x1000),0xfff) for x in v]; d=[min(int(abs(q-p)*0x800),0x7ff) for p,q in zip(v,v[1:])]+[0]; w=[struct.pack('<I',k<<12|x) for x,k in zip(a,d)]; c=b'\xc8\x01\xff\x07'
    return O(0x80000000,name,1,Data(w[0]+c+b''.join(w[1:128])+b'\0'*4+w[128]+c+b''.join(w[129:])+b'\0'*4))
# ------------------------------------------------ shapes
def shape(name,arr,bone):
    u,inv=np.unique(np.round(arr,4),axis=0,return_inverse=True); assert len(u)<65536; idx=inv.reshape(-1).astype('<u2').tobytes()
    def va(use,a): return O(0x40000001,use,0,0,0,Data(a.astype('<f4').tobytes()),0,0,0x1406,a.shape[1],1.,0)
    ix=O(0x1403,Raw(b'\0\1\0\0'),Data(idx),0,0,0,0,0,0,0); pr=O(*lst(ix),*lst(0),0,0); ps=O(*lst(bone),0,*lst(pr)); lo=u[:,:3].min(0); hi=u[:,:3].max(0)
    bb=O(0x80000000,*[float(x) for x in (lo+hi)/2],1.,0.,0.,0.,1.,0.,0.,0.,1.,*[float(x) for x in hi-lo]); print('  shape',name,len(u),'corners',len(arr)//3,'triangles')
    return O(0x10000001,Sig('SOBJ'),0,name,0,None,0,bb,0.,0.,0.,*lst(ps),0,*lst(va(0,u[:,:3]),va(1,u[:,3:6]),va(4,u[:,6:8])),0)
# ------------------------------------------------ the scene and its movement (60 frames a second)
FR=600; T=np.arange(0,FR+1,2.)
def ease(t,a,b,back=0.):
    x=np.clip((t-a)/(b-a),0,1); 
    if back: y=x-1; return 1+(back+1)*y**3+back*y**2
    return x*x*(3-2*x)
idle=ease(T,90,140)*(1-ease(T,500,540)); PI2=2*math.pi
def track(**k): return k
out=ease(T,550,596); grow=.02+.98*ease(T,2,34,1.4)*(1-ease(T,560,598)); C=(0.,2.6)
bump=np.exp(-np.clip(T-44,0,None)/7)*np.sin(np.clip(T-44,0,None)*.75)*(T>44)
spin=-PI2*1.5*(1-ease(T,0,40))**1.0+PI2*ease(T,290,350)+PI2*1.5*0
M={}
M['Shield']=track(s=grow,ry=(-PI2*1.5*(1-np.clip(1-(1-np.clip(T/42,0,1))**3,0,1)))+PI2*ease(T,285,350)+PI2*.5*out+idle*.34*np.sin((T-140)*PI2/180),rx=idle*.07*np.sin((T-140)*PI2/120)+bump*.10,x=np.full(len(T),C[0]),y=C[1]+idle*.18*np.sin((T-140)*PI2/120)+bump*-.35,z=1.5+8.2*np.sin(math.pi*np.clip((T-278)/80,0,1))**.8)
inn=np.clip((T-22)/22,0,1)**2; far=(1-inn)+ease(T,520,552)
for n,sg in(('SwordL',1),('SwordR',-1)):
    a=.80*sg; d=np.array([math.sin(a),-math.cos(a)]) # they come from below along their own blade
    M[n]=track(s=np.full(len(T),1.),rz=np.full(len(T),a)+idle*.035*sg*np.sin((T-140)*PI2/120)+bump*.05*sg,ry=PI2*2*sg*(1-inn),x=C[0]+d[0]*far*34,y=C[1]+d[1]*far*34+idle*.18*np.sin((T-140)*PI2/120),z=np.full(len(T),-1.2 if sg>0 else -2.3))
up=ease(T,46,72,1.7)*(1-ease(T,505,535)); M['Title']=track(s=np.full(len(T),1.),rx=-1.2*(1-ease(T,46,74))+idle*.06*np.sin((T-140)*PI2/120+1),ry=idle*.10*np.sin((T-140)*PI2/180+.6),x=np.zeros(len(T)),y=-19+11.0*up,z=np.full(len(T),4.2))
NS=10
for i in range(NS):
    a=PI2*(i+.5)/NS; t=np.clip(T-44,0,70); v=.34+.10*((i*7)%5)/4; M['Spark%d'%i]=track(s=np.where((T>=44)&(T<114),np.clip(1-t/70,.01,1)*1.5,.01),ry=t*.2,rz=t*.13,x=C[0]+math.cos(a)*(4+t*v*(1-t/200)),y=C[1]+math.sin(a)*(4+t*v*(1-t/200))-t*t*.0016,z=2.5+t*.05)
BONES=list(M)
def curve(v):
    v=np.asarray(v,float); keep=[0]
    if np.ptp(v)<1e-6: return float(v[0])
    # leave out keys that a straight line already covers
    i=0
    while i<len(v)-1:
        j=i+1
        while j+1<len(v) and j+1-i<30 and np.abs(np.interp(T[i:j+2],[T[i],T[j+1]],[v[i],v[j+1]])-v[i:j+2]).max()<.004: j+=1
        keep.append(j); i=j
    k=[]; 
    for i in keep: k+=[float(T[i]),float(v[i])]
    return O(0.,float(FR),0,0,1,O(0.,float(FR),1<<2|6<<5,len(keep),1./FR,*k))
def canm():
    it=[]
    for n in BONES:
        m=M[n]; z=np.zeros(len(T)); ch=[m['s']]*3+[m.get(k,z) for k in('rx','ry','rz')]+[m.get(k,z) for k in 'xyz']; cs=[curve(c) for c in ch]; fl=0
        for i,c in enumerate(cs):
            if isinstance(c,float): fl|=(0x40,0x80,0x100,0x200,0x400,0x800,0x2000,0x4000,0x8000)[i]
        it.append((n,O(fl,n,'','',5,*cs[:6],0,*cs[6:])))
    return O(Sig('CANM'),0x5000000,'COMMON','SkeletalAnimation',1,float(FR),*dic(it),0,None)
def member(ty,path,mem,obj,off,sz,unk,ft,vi,par,fi=None): return O(ty,path,mem,obj,off,sz,unk,ft,vi,0,*( (par,fi or 0) if ft<=5 else (par,)))
def groups(meshes,mats):
    vis=[('IsVisible',member(0x10000000,'IsVisible',None,None,212,1,0,6,1,0))]+[('Meshes[%d].IsVisible'%i,member(0x1000000,'Meshes[%d].IsVisible'%i,str(i),None,36,1,0,7,0,i)) for i in range(meshes)]
    ske=[(b,member(0x40000000,b,b,None,0,0,0,0,0,b)) for b in ['Root']+BONES]; ma=[]
    for m in mats:
        P='Materials["%s"].'%m
        for i,k in enumerate(['Emission','Ambient','Diffuse','Specular0','Specular1']+['Constant%d'%j for j in range(6)]): ma.append((P+'MaterialColor.'+k,member(0x8000000,P+'MaterialColor.'+k,m,'MaterialColor',16*i,16,0,1,i,m)))
        ma.append((P+'TextureMappers[0].Texture',member(0x20000000,P+'TextureMappers[0].Texture',m,'TextureMappers[0]',8,4,1,3,0,m)))
        for i,(k,o,z,u) in enumerate((('Scale',16,8,2),('Rotate',24,4,3),('Translate',28,8,2))): ma.append((P+'TextureCoordinators[0].'+k,member(0x80000000,P+'FragmentOperation.TextureCoordinators[0].'+k,m,'TextureCoordinators[0]',o,z,u,5,i,m)))
        ma.append((P+'FragmentOperation.BlendOperation.BlendColor',member(0x4000000,P+'FragmentOperation.BlendOperation.BlendColor',m,'FragmentOperation.BlendOperation',4,16,0,4,0,m)))
    g=lambda n,fl,ty,it,bl,ev:(n,O(0x80000000,fl,n,ty,*dic(it),*lst(*bl),ev))
    return dic([g('VisibilityAnimation',0,3,vis,[0],0),g('SkeletalAnimation',1,1,ske,[8],1),g('MaterialAnimation',0,2,ma,[3,7,5,2],1)])
def rot(rx,ry,rz):
    cx,sx,cy,sy,cz,sz=math.cos(rx),math.sin(rx),math.cos(ry),math.sin(ry),math.cos(rz),math.sin(rz); return np.array([[cz,-sz,0],[sz,cz,0],[0,0,1.]])@np.array([[cy,0,sy],[0,1.,0],[-sy,0,cy]])@np.array([[1.,0,0],[0,cx,-sx],[0,sx,cx]])
def skeleton():
    rest=T.tolist().index(200.); bs=[]
    root=O('Root',0x41,0,-1,Ref(None),None,Ref(None),Ref(None),1.,1.,1.,0.,0.,0.,0.,0.,0.,matrix(ID),matrix(ID),matrix(ID),0,0,0); bs.append(root)
    for i,n in enumerate(BONES):
        m=M[n]; g=lambda k:float(m[k][rest]) if k in m else 0.; s=g('s'); m4=np.eye(4); m4[:3,:3]=rot(g('rx'),g('ry'),g('rz'))*s; m4[:3,3]=[g('x'),g('y'),g('z')]
        bs.append(O(n,0x1C0,i+1,0,Ref(root),Ref(None),Ref(None),Ref(None),s,s,s,g('rx'),g('ry'),g('rz'),g('x'),g('y'),g('z'),matrix(m4),matrix(m4),matrix(ID),0,0,0))
    root.f[5]=Ref(bs[1])
    for i in range(1,len(bs)):
        if i>1: bs[i].f[6]=Ref(bs[i-1])
        if i+1<len(bs): bs[i].f[7]=Ref(bs[i+1])
    return O(0x2000000,Sig('SOBJ'),0,'',0,None,*dic([('Root',root)]+list(zip(BONES,bs[1:]))),Ref(root),0,0)
def build():
    z=np.load(OUT+'mesh.npz'); mats=['face','metal']; meshes=[]; shapes=[]; model=O()
    def add(bone,part,mat):
        a=z[part+'_'+mat]; key=part+'_'+mat
        if part=='Title': a=a.reshape(-1,3,8); a=a[(a[:,:,2].mean(1)>-.45)&(a[:,:,5].mean(1)>-.5)].reshape(-1,8)
        n='%s_%s'%(bone,mat); shapes.append(shape(n,a,1+BONES.index(bone))); meshes.append(O(0x1000000,Sig('SOBJ'),0,n,0,None,len(shapes)-1,mats.index(mat),Ref(model),Raw(b'\1\0\xff\xff'),Raw(b'\0'*72),''))
    add('Shield','Shield','face'); add('Shield','Shield','metal'); add('SwordL','Sword','metal'); add('SwordR','Sword','metal'); add('Title','Title','metal')
    for i in range(NS): add('Spark%d'%i,'Spark','metal')
    model.f=[0x40000092,Sig('CMDL'),0x7000000,'COMMON',0,None,1,0,0,0,*groups(len(meshes),mats),1.,1.,1.,0.,0.,0.,0.,0.,0.,matrix(ID),matrix(ID),*lst(*meshes),*dic([('face',material('face','face',.12,18)),('metal',material('metal','metal',.60,30))]),*lst(*shapes),0,None,1,0,0,skeleton()]
    luts=O(0x4000000,Sig('LUTS'),0x4000000,'LutSet',0,None,*dic([('face',lut_table('face',18)),('metal',lut_table('metal',30))]))
    lig=O(0x400000A2,Sig('CFLT'),0x6000000,'TheLight',0,None,1,0,0,0,0,None,1.,1.,1.,0.,0.,0.,0.,0.,0.,matrix(ID),matrix(ID),1,0,*([1.]*16),Raw(b'\xff'*16),.38,-.50,-.778,0,0,0,0,0x3f000,0x80000,0)
    env=O(0x800000,Sig('CENV'),0x6000000,'Scene',0,None,0,None,*lst(O(0,*lst(O(0,'TheLight',0)))),0,None)
    E=(0,None); root=O(Sig('CGFX'),0x14FEFF,0x5000000,0,2,Sig('DATA'),0,*dic([('COMMON',model)]),*dic(TEX.items()),*dic([('LutSet',luts)]),*E,*E,*E,*dic([('TheLight',lig)]),*E,*dic([('Scene',env)]),*dic([('COMMON',canm())]),*(E*5)); return pack(root)
# ------------------------------------------------ LZ11 (as the HOME Menu expects it)
def lz11(b):
    n=len(b); o=bytearray(struct.pack('<I',0x11|n<<8)); heads={}; i=0
    while i<n:
        fl=0; at=len(o); o.append(0)
        for k in range(8):
            if i>=n: break
            best=0; bd=0; key=b[i:i+4]
            if len(key)==4:
                for p in reversed(heads.get(key,())[-24:]):
                    if i-p>4096: break
                    l=4; mx=min(n-i,0xff)
                    while l<mx and b[p+l]==b[i+l]: l+=1
                    if l>best: best=l; bd=i-p
                    if l==mx: break
            step=best or 1
            if best:
                fl|=0x80>>k; d=bd-1
                if best<=16: o+=bytes(((best-1)<<4|d>>8,d&255))
                else: q=best-17; o+=bytes((q>>4,(q&15)<<4|d>>8,d&255))
            else: o.append(b[i])
            for j in range(i,min(i+step,n-3)): heads.setdefault(b[j:j+4],[]).append(j)
            i+=step
        o[at]=fl
    return bytes(o)+b'\0'*(-len(o)%4)
# ------------------------------------------------ sound: 32000 Hz, two channels, under three seconds; drum, swords, horn
def sound():
    r=32000; n=int(r*2.9); t=np.arange(n)/r; L=np.zeros(n); Rr=np.zeros(n); g=np.random.default_rng(3)
    def at(s,x,l=1.,q=1.): i=int(s*r); m=min(len(x),n-i); L[i:i+m]+=x[:m]*l; Rr[i:i+m]+=x[:m]*q
    u=np.arange(int(r*1.4))/r; drum=lambda f,a:a*np.sin(PI2*(f*u+f*.05*(1-np.exp(-u*30))*1.6))*np.exp(-u*4.2)+a*.3*g.normal(size=len(u))*np.exp(-u*70)
    w=np.arange(int(r*.36))/r; wh=g.normal(size=len(w)); wh=np.convolve(wh,np.ones(9)/9,'same')*np.sin(math.pi*w/.36)**2*.9; at(.33,wh,1,.3); at(.36,wh[::-1],.3,1)
    at(.0,drum(62,.35)); hit=44/60; at(hit,drum(52,1.)); v=np.arange(int(r*1.9))/r; cl=sum(a*np.sin(PI2*f*v+p)*np.exp(-v*d) for f,a,d,p in((1870,.30,5,0),(2790,.26,6,1),(3960,.22,8,2),(5230,.18,11,.5),(6710,.13,15,3),(1241,.16,4,1.2)))+g.normal(size=len(v))*.5*np.exp(-v*90); at(hit,cl*.75,1,.75); at(hit+.045,cl*.35,.4,1)
    h=np.arange(int(r*2.0))/r; env=np.clip(h/.12,0,1)*np.clip((2.0-h)/.9,0,1)
    for f,a in((146.8,.20),(220.,.15),(293.7,.12)): at(.85,sum(a/k*np.sin(PI2*f*k*(h+.0006*np.sin(PI2*5*h)/5)) for k in range(1,7))*env)
    at(1.25,drum(56,.6)); ch=np.stack([L,Rr]); ch=np.tanh(ch*1.1); ch*=.82/abs(ch).max(); ch*=np.clip((n/r-t)/.5,0,1); return (ch*32767).astype('<i2')
def cwav(ch,r=32000):
    n=ch.shape[1]; al=lambda v:(v+31)//32*32; c=2; tb=0x20+8*c; inf=al(tb+0x14*c); sp=al(n*2); da=0x20+sp*c
    i=bytearray(inf); struct.pack_into('<4sIBBHIIII',i,0,b'INFO',inf,1,0,0,r,0,n,0); struct.pack_into('<I',i,0x1c,c)
    for k in range(c): struct.pack_into('<HHI',i,0x20+8*k,0x7100,0,4+8*c+0x14*k); struct.pack_into('<HHIHHiI',i,tb+0x14*k,0x1f00,0,0x18+sp*k,0,0,-1,0)
    d=bytearray(da); struct.pack_into('<4sI',d,0,b'DATA',da)
    for k in range(c): b=ch[k].tobytes(); d[0x20+sp*k:0x20+sp*k+len(b)]=b
    h=bytearray(0x40); struct.pack_into('<4sHHIIHHHHIIHHII',h,0,b'CWAV',0xFEFF,0x40,0x02010000,0x40+inf+da,2,0,0x7000,0,0x40,inf,0x7001,0,0x40+inf,da); return bytes(h+i+d)
if __name__=='__main__':
    TEX={'face':texture('face','face_256.rgb',True),'metal':texture('metal','metal_128.rgb')}
    g=build(); open(OUT+'banner.cgfx','wb').write(g); print('model',len(g),'bytes of',0x80000); assert len(g)<0x80000
    s=sound(); import wave; w=wave.open(OUT+'banner.wav','wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(32000); w.writeframes(s.T.tobytes()); w.close()
    z=lz11(g); z+=b'\0'*(-(0x88+len(z))%32); os.makedirs('homemenu',exist_ok=True); b=struct.pack('<4sII',b'CBMD',0,0x88)+b'\0'*0x78+struct.pack('<I',0x88+len(z))+z+cwav(s); open('homemenu/banner.bnr','wb').write(b); print('banner.bnr',len(b))
