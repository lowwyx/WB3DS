# icon.png (48x48) for both versions from the rendered emblem
from PIL import Image,ImageDraw,ImageFilter,ImageEnhance
import math
e=Image.open('build/home/emblem_big.png').convert('RGBA'); S=768
bg=Image.new('RGB',(S,S)); px=bg.load()
for y in range(S):
    for x in range(S):
        d=math.hypot(x-S*.5,y-S*.42)/S; k=max(0,1-d*1.35); px[x,y]=(int(26+150*k*k),int(8+34*k*k),int(10+18*k*k))
sh=Image.new('RGBA',(S,S)); sh.paste((0,0,0,210),(0,14),e.split()[3]); sh=sh.filter(ImageFilter.GaussianBlur(16)); o=bg.convert('RGBA'); o.alpha_composite(sh); o.alpha_composite(e); o=ImageEnhance.Contrast(o.convert('RGB')).enhance(1.12)
i=o.resize((48,48),Image.LANCZOS).filter(ImageFilter.UnsharpMask(.7,70,0)); d=ImageDraw.Draw(i); d.rectangle((0,0,47,47),outline=(150,98,30)); i.save('homemenu/icon.png')
i.resize((384,384),Image.NEAREST).save('build/home/icon_x8.png'); v=Image.new('RGB',(384*2+20,384),(230,230,230)); v.paste(i.resize((384,384),Image.NEAREST),(0,0)); v.paste(o.resize((384,384)),(404,0)); v.save('build/home/icon_view.png')
# the same pictures as raw bytes for tools/banner.py
for n,s in(('face',256),('metal',128)): open('build/home/%s_%d.rgb'%(n,s),'wb').write(Image.open('build/home/tex_%s.png'%n).convert('RGB').resize((s,s),Image.LANCZOS).tobytes())
