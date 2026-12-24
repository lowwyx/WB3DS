# Own emblem for the HOME Menu: round shield with a horse head, two crossed swords, title.
# blender -b --python tools/emblem.py   -> build/home/emblem_big.png, build/home/mesh.npz, build/home/tex_*.png
import bpy, bmesh, math, os, numpy as np
from mathutils import Matrix, Vector
OUT=os.path.abspath('build/home'); os.makedirs(OUT,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
R=6.4
def smooth(pts,closed=True,n=5,sharp=()):
    o=[]; N=len(pts)
    for i in range(N):
        p0,p1,p2,p3=[np.array(pts[(i+k)%N],float) for k in(-1,0,1,2)]
        if i in sharp: p0=p1
        if (i+1)%N in sharp: p3=p2
        for t in np.linspace(0,1,n,endpoint=False): o.append(tuple(.5*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+(-p0+3*p1-3*p2+p3)*t**3)))
    return o
HEAD=[(.12,1.10),(.0,.86),(-.12,.72),(-.33,.42),(-.54,.20),(-.63,.06),(-.58,-.08),(-.45,-.11),(-.34,-.01),(-.18,.07),(.0,.05),(.06,-.10),(.0,-.34),(-.14,-.60),(-.22,-.88),
      (.50,-.88),(.60,-.50),(.62,-.10),(.56,.26),(.44,.56),(.30,.76),(.24,.84)]
SH=(0,14,15,21)
MANE=[(.20,.98),(.44,.92),(.70,.80),(.62,.66),(.88,.52),(.76,.40),(1.00,.18),(.84,.08),(1.04,-.20),(.86,-.26),(1.00,-.56),(.80,-.58),(.86,-.86),(.40,-.86),(.40,.0),(.24,.60)]
MS=(0,3,5,7,9,11,12,13,15)
def mesh_obj(name,bm,mat):
    me=bpy.data.meshes.new(name); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); ob=bpy.data.objects.new(name,me); sc.collection.objects.link(ob); me.materials.append(MAT[mat]); ob['m']=mat; return ob
def lathe(prof,seg=48,axis='z'):
    bm=bmesh.new(); rings=[]
    for r,z in prof:
        if r<1e-6: rings.append([bm.verts.new((0,0,z))])
        else: rings.append([bm.verts.new((r*math.cos(a),r*math.sin(a),z)) for a in [2*math.pi*k/seg for k in range(seg)]])
    for a,b in zip(rings,rings[1:]):
        for k in range(seg):
            l=(k+1)%seg
            v=[a[k%len(a)],a[l%len(a)],b[l%len(b)],b[k%len(b)]]; u=[]
            for x in v:
                if x not in u: u.append(x)
            if len(u)>2: bm.faces.new(u)
    return bm
def prism(poly,z0,z1,bev):
    cu=bpy.data.curves.new('c','CURVE'); cu.dimensions='2D'; cu.fill_mode='BOTH'; cu.extrude=(z1-z0)/2-bev; cu.bevel_depth=bev; cu.bevel_resolution=1
    for P in poly:
        s=cu.splines.new('POLY'); s.points.add(len(P)-1); s.use_cyclic_u=True
        for p,q in zip(s.points,P): p.co=(q[0],q[1],0,1)
    ob=bpy.data.objects.new('c',cu); sc.collection.objects.link(ob); bpy.context.view_layer.update(); me=bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(ob)
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.translate(bm,verts=bm.verts,vec=(0,0,(z0+z1)/2)); bmesh.ops.triangulate(bm,faces=bm.faces); return bm
def material(n,col,met,rou,img=None):
    m=bpy.data.materials.new(n); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*col,1); b.inputs['Metallic'].default_value=met; b.inputs['Roughness'].default_value=rou
    if img:
        t=m.node_tree.nodes.new('ShaderNodeTexImage'); t.image=img; m.node_tree.links.new(t.outputs[0],b.inputs['Base Color'])
    return m
# ---- painted shield face
N=512; y,x=np.mgrid[0:N,0:N]; X=(x+.5)/N*2-1; Y=(y+.5)/N*2-1; r=np.hypot(X,Y); rng=np.random.default_rng(5)
def noise(sx,sy):
    g=rng.random((sy+2,sx+2)); u=(X+1)/2*sx; v=(Y+1)/2*sy; i=u.astype(int); j=v.astype(int); fu=u-i; fv=v-j; fu=fu*fu*(3-2*fu); fv=fv*fv*(3-2*fv); return (g[j,i]*(1-fu)+g[j,i+1]*fu)*(1-fv)+(g[j+1,i]*(1-fu)+g[j+1,i+1]*fu)*fv
grain=noise(60,6)*.5+noise(130,14)*.3+noise(9,9)*.4; q=(X*Y>0)
red=np.array([.46,.035,.03]); dark=np.array([.055,.05,.065]); face=np.where(q[...,None],red,dark)*(.62+.62*grain[...,None])
gold=np.array([.83,.55,.16])
line=np.minimum(abs(X),abs(Y)); a=np.clip((.022-line)*120,0,1)*(r<.8); face=face*(1-a[...,None])+gold*a[...,None]*(.7+.4*grain[...,None])
ring=np.clip((.028-abs(r-.80))*120,0,1); face=face*(1-ring[...,None])+gold*ring[...,None]*(.75+.35*grain[...,None])
band=(r>.83); face=np.where(band[...,None],np.array([.16,.075,.035])*(.6+.8*grain[...,None]),face)
an=np.arctan2(Y,X); k=np.round(an/(math.pi/8))*(math.pi/8); rv=np.hypot(X-.895*np.cos(k),Y-.895*np.sin(k)); a=np.clip((.036-rv)*120,0,1); sh=.75+.9*(-(X-.895*np.cos(k))+(Y-.895*np.sin(k)))/.05*.5
face=face*(1-a[...,None])+gold*np.clip(sh,.35,1.4)[...,None]*a[...,None]; scr=(noise(200,200)>.93)*.12; face=np.clip(face+scr[...,None],0,1)
srgb=lambda c:np.where(c<=.0031308,c*12.92,1.055*np.clip(c,0,1)**(1/2.4)-.055)
def save(n,arr,h,w):
    im=bpy.data.images.new(n,w,h); px=np.ones((h,w,4),np.float32); px[...,:3]=srgb(arr); im.pixels.foreach_set(px.ravel()); im.filepath_raw=os.path.join(OUT,'tex_'+n+'.png'); im.file_format='PNG'; im.save(); return im
fimg=save('face',face,N,N)
# ---- metal shades looked up by the surface direction: steel, gold, leather, dark back
T=128; yy,xx=np.mgrid[0:T,0:T]; nx=(xx+.5)/T*2-1; ny=(yy+.5)/T*2-1; nz=np.sqrt(np.clip(1-nx*nx-ny*ny,0,1)); 
def cap(lo,mid,hi,sharp):
    d=np.clip(nx*-.45+ny*.65+nz*.6,0,1); s=np.clip(nx*-.35+ny*.55+nz*.76,0,1)**sharp; rim=np.clip(-ny*.6+nx*.3,0,1)**2*.35; b=np.where(d<.55,d/.55,1)[...,None]; t=np.clip((d-.45)/.55,0,1)[...,None]
    return np.clip(np.array(lo)*(1-b)+np.array(mid)*b+(np.array(hi)-np.array(mid))*t*.55+s[...,None]*np.array(hi)*.8+rim[...,None]*np.array(mid),0,1)
atlas=np.zeros((256,256,3)); caps=[cap([.03,.035,.05],[.20,.225,.27],[.80,.86,.95],16),cap([.10,.035,.004],[.50,.25,.035],[1,.74,.28],14),cap([.02,.008,.004],[.17,.07,.03],[.4,.2,.1],6),cap([.02,.015,.012],[.09,.06,.045],[.2,.15,.1],4)]
for i,c in enumerate(caps): atlas[(i//2)*T:(i//2)*T+T,(i%2)*T:(i%2)*T+T]=c
save('metal',atlas,256,256)
MAT={'face':material('face',(1,1,1),.15,.45,fimg),'steel':material('steel',(.55,.58,.63),1,.22),'gold':material('gold',(.9,.55,.14),1,.25),'leather':material('leather',(.13,.05,.02),0,.6),'dark':material('dark',(.05,.035,.025),.2,.7)}
CAPN={'steel':0,'gold':1,'leather':2,'dark':3}; parts={}
# ---- shield
dome=lambda r:1.5*(1-(r/R)**2)
sf=mesh_obj('face',lathe([(0,dome(0))]+[(R*t,dome(R*t)) for t in(.2,.4,.6,.8,.93,1)]),'face'); uv=sf.data.uv_layers.new(name='uv')
for l in sf.data.loops: c=sf.data.vertices[l.vertex_index].co; uv.data[l.index].uv=(c.x/R*.5+.5,c.y/R*.5+.5)
rim=[]; 
for k in range(9): a=2*math.pi*k/8; rim.append((R+.05+.42*math.cos(a),.05+.42*math.sin(a)))
rm=mesh_obj('rim',lathe(rim),'gold'); bk=mesh_obj('back',lathe([(R,-.05),(R*.6,.35),(0,.6)],32),'dark')
if sum(p.normal.z for p in bk.data.polygons)>0: bk.data.flip_normals()
S=4.2; ox,oy=-.75,-.45; hp=[(p[0]*S+ox,p[1]*S+oy) for p in smooth(HEAD,n=4,sharp=SH)]; mp=[(p[0]*S+ox,p[1]*S+oy) for p in smooth(MANE,n=3,sharp=MS)]; eye=[(-.03*S+ox+.27*math.cos(a)*(1.35),.55*S+oy+.2*math.sin(a)+.12*math.cos(a)) for a in [2*math.pi*k/8 for k in range(8)]]
hd=mesh_obj('head',prism([hp,eye],.75,2.3,.17),'gold'); mn=mesh_obj('mane',prism([mp],.7,1.85,.14),'steel')
parts['Shield']=[sf,rm,bk,hd,mn]
# ---- sword along +y, origin in the middle of the blade
def sword():
    bm=bmesh.new(); L=11.6; W=.74
    pr=[(-7.0,1),(8.2,.84),(L-1.2,.62)]; rings=[[bm.verts.new(v) for v in((-W*s,y,0),(0,y,.24*s),(W*s,y,0),(0,y,-.24*s))] for y,s in pr]; tip=bm.verts.new((0,L,0))
    for a,b in zip(rings,rings[1:]):
        for k in range(4): bm.faces.new((a[k],a[(k+1)%4],b[(k+1)%4],b[k]))
    for k in range(4): bm.faces.new((rings[-1][k],rings[-1][(k+1)%4],tip))
    bl=mesh_obj('blade',bm,'steel')
    g=smooth([(-2.5,-6.7),(-2.55,-7.25),(-.7,-7.6),(.7,-7.6),(2.55,-7.25),(2.5,-6.7),(.8,-6.95),(-.8,-6.95)],n=3); gu=mesh_obj('guard',prism([g],-.42,.42,.13),'gold')
    gr=lathe([(0,0),(.40,0),(.46,.6),(.38,1.1),(.44,1.7),(.36,2.3),(0,2.3)],12); gr.transform(Matrix.Translation((0,-9.8,0))@Matrix.Rotation(-math.pi/2,4,'X')); gp=mesh_obj('grip',gr,'leather')
    pm=lathe([(0,-.75),(.5,-.6),(.78,-.15),(.78,.2),(.5,.6),(0,.75)],12); pm.transform(Matrix.Translation((0,-10.35,0))); po=mesh_obj('pommel',pm,'gold')
    return [bl,gu,gp,po]
parts['Sword']=sword()
# ---- title
cu=bpy.data.curves.new('t','FONT'); cu.body='WB3DS'; cu.font=bpy.data.fonts.load('C:/Windows/Fonts/constanb.ttf'); cu.size=5.2; cu.extrude=.42; cu.bevel_depth=.09; cu.bevel_resolution=0; cu.resolution_u=2; cu.align_x='CENTER'; cu.space_character=1.06
to=bpy.data.objects.new('t',cu); sc.collection.objects.link(to); bpy.context.view_layer.update(); me=bpy.data.meshes.new_from_object(to.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(to)
bm=bmesh.new(); bm.from_mesh(me); parts['Title']=[mesh_obj('title',bm,'gold')]
bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=1,radius=.26); parts['Spark']=[mesh_obj('spark',bm,'gold')]
# ---- export with split normals and shades
exp={}
for name,obs in parts.items():
    byt={}
    for ob in obs:
        me=ob.data; m=ob['m']; me.calc_loop_triangles(); auto=math.radians(38)
        for p in me.polygons: p.use_smooth=True
        bpy.context.view_layer.objects.active=ob; me.set_sharp_from_angle(angle=auto); me.calc_loop_triangles(); nor=[c.vector.copy() for c in me.corner_normals]
        out=byt.setdefault('face' if m=='face' else 'metal',[])
        for t in me.loop_triangles:
            for l in t.loops:
                v=me.vertices[me.loops[l].vertex_index].co; n=nor[l]
                if m=='face': u=(v.x/R*.5+.5,v.y/R*.5+.5)
                else: c=CAPN[m]; f=.47; u=((c%2)*.5+.25+n.x*f*.5,(c//2)*.5+.25+n.y*f*.5)
                out.append((*v,*n,*u))
    for t,o in byt.items(): exp[name+'_'+t]=np.array(o,np.float32); print('PART',name,t,len(o)//3,'tris')
np.savez(os.path.join(OUT,'mesh.npz'),**exp)
# ---- the big picture for the icon
for o in parts['Title']+parts['Spark']: o.hide_render=True
for o in parts['Shield']: o.location=(0,0,.9)
sw=parts['Sword']; sw2=[o.copy() for o in sw]
for o in sw2: sc.collection.objects.link(o)
for g,a in((sw,.80),(sw2,-.80)):
    for o in g: o.matrix_world=Matrix.Translation((0,0,-.4 if a>0 else -.95))@Matrix.Rotation(a,4,'Z')
cd=bpy.data.cameras.new('c'); cam=bpy.data.objects.new('c',cd); sc.collection.objects.link(cam); cam.location=(0,0,60); cd.type='ORTHO'; cd.ortho_scale=17.2; sc.camera=cam
def light(loc,e,s,c):
    l=bpy.data.lights.new('l','AREA'); l.energy=e; l.size=s; l.color=c; o=bpy.data.objects.new('l',l); sc.collection.objects.link(o); o.location=loc; o.rotation_euler=(-Vector(loc)).to_track_quat('-Z','Y').to_euler()
light((-12,16,18),9000,9,(1,.95,.85)); light((16,-4,14),3500,10,(1,.75,.5)); light((0,-16,10),1500,8,(.6,.7,1))
wd=bpy.data.worlds.new('w'); sc.world=wd; wd.use_nodes=True; wd.node_tree.nodes['Background'].inputs[0].default_value=(.35,.36,.4,1); wd.node_tree.nodes['Background'].inputs[1].default_value=.8
sc.render.engine='CYCLES'; sc.cycles.samples=96; sc.cycles.use_denoising=False; sc.render.film_transparent=True; sc.render.resolution_x=sc.render.resolution_y=768; sc.view_settings.view_transform='Standard'; sc.render.filepath=os.path.join(OUT,'emblem_big.png'); bpy.ops.render.render(write_still=True)
