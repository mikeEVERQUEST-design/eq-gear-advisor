from PIL import Image,ImageDraw,ImageFont
import gzip,struct,colorsys
ids=set()
for l in gzip.open('gear.dat.gz','rt',encoding='utf-8'):
    f=l.rstrip('\n').split('\t')
    if f[0]=='I' and int(f[10])>=500: ids.add(int(f[10]))
    if f[0]=='G' and int(f[8])>=500: ids.add(int(f[8]))
sheets=sorted({(i-500)//36+1 for i in ids}|{1})
fo=ImageFont.load_default(13)
for n in sheets:
    im=Image.new('RGBA',(256,256),(0,0,0,0)); d=ImageDraw.Draw(im)
    for c in range(36):
        i=500+(n-1)*36+c; x,y=c//6*40,c%6*40
        r,g,b=[int(v*255) for v in colorsys.hsv_to_rgb((i*0.137)%1,.6,.7)]
        d.ellipse((x+2,y+2,x+37,y+37),fill=(r,g,b,255)); d.text((x+20,y+20),str(i),font=fo,anchor='mm',fill='white')
    p=f'/tmp/g/eq/uifiles/default/dragitem{n}.dds'
    if n%3==0: im.save(p)                      # raw
    else: im.save(p,pixel_format='DXT5' if n%3==1 else 'DXT3')
print(len(sheets),'sheets')
