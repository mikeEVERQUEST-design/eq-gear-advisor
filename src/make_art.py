import numpy as np, cv2, cairocffi as cairo, math, os
os.makedirs('out',exist_ok=True)
R=np.random.default_rng(11)
def noise(h,w,cell,oct=5,gain=.5):
    out=np.zeros((h,w),np.float32); a=1;tot=0
    for _ in range(oct):
        g=R.random((int(h/cell)+3,int(w/cell)+3),dtype=np.float32)
        out+=a*cv2.resize(g,(w,h),interpolation=cv2.INTER_CUBIC); tot+=a; a*=gain; cell=max(1.2,cell/2)
    return out/tot
def normals(h,k):
    gx=cv2.Sobel(h,cv2.CV_32F,1,0,ksize=3)*k; gy=cv2.Sobel(h,cv2.CV_32F,0,1,ksize=3)*k
    l=np.sqrt(gx*gx+gy*gy+1); return -gx/l,-gy/l,1/l
def ramp(t,stops):
    t=np.clip(t,0,1); xs=[s[0] for s in stops]
    return np.dstack([np.interp(t,xs,[s[1][c] for s in stops]) for c in range(3)]).astype(np.float32)  # RGB
GOLD=[(0,(18,10,4)),(.22,(74,44,16)),(.45,(150,100,40)),(.65,(214,164,82)),(.82,(250,220,150)),(1,(255,250,228))]
IRON=[(0,(8,9,11)),(.25,(34,35,38)),(.5,(74,74,76)),(.7,(122,118,112)),(.88,(182,174,160)),(1,(236,228,212))]
def metal(height,k,stops,seed=0):
    nx,ny,nz=normals(height,k)
    d=np.clip(-.50*nx-.70*ny+.50*nz,0,1)
    env=.5+.5*np.sin((ny*2.3-nx*1.1)*2.4+.5)
    spec=np.clip(-.42*nx-.60*ny+.68*nz,0,1)**26
    t=.10+.52*d+.20*env*d+.50*spec
    h,w=height.shape; t+= (noise(h,w,10,4)-.5)*.10
    return ramp(t,stops)
def save(name,rgb,a):
    a=np.clip(a,0,1); im=np.dstack([rgb[...,2],rgb[...,1],rgb[...,0],a*255]); cv2.imwrite('out/'+name,np.clip(im,0,255).astype(np.uint8))
def over(rgb,a,rgb2,a2):  # 2 over 1, straight alpha
    o=a2+a*(1-a2); c=(rgb2*a2[...,None]+rgb*(a*(1-a2))[...,None])/np.maximum(o,1e-5)[...,None]; return c,o
def draw(w,h,fn,ss=1):
    s=cairo.ImageSurface(cairo.FORMAT_A8,w,h); c=cairo.Context(s); c.set_source_rgba(1,1,1,1); fn(c); s.flush()
    b=np.frombuffer(bytes(s.get_data()),np.uint8).reshape(h,s.get_stride())[:,:w]; return (b/255).astype(np.float32)
def dome(mask,r):
    d=cv2.distanceTransform((mask>.5).astype(np.uint8),cv2.DIST_L2,5); d=np.minimum(d,r)/r
    return cv2.GaussianBlur(np.sqrt(1-(1-d)**2)*r,(0,0),1.1)
def gem(img,a,cx,cy,r,col,shape='o'):
    h,w=a.shape; yy,xx=np.mgrid[0:h,0:w].astype(np.float32); dx,dy=(xx-cx)/r,(yy-cy)/r
    d=np.abs(dx)+np.abs(dy) if shape=='d' else np.sqrt(dx*dx+dy*dy)
    m=np.clip((1-d)*r,0,1); col=np.array(col,np.float32)
    lum=.28+.75*np.clip(.5+.55*(dx*.5+dy*.8),0,1)**1.5
    c=col*lum[...,None]
    hl=np.exp(-(((dx+.32)/.26)**2+((dy+.38)/.17)**2)); c=c+(255-c)*(hl*.95)[...,None]
    rim=np.exp(-((d-.93)/.08)**2); c=c*(1-.75*rim[...,None])
    return over(img,a,c,m)

# ---------- backdrop: carved, torch-lit stone ----------
W,H=2560,1600
ht=(noise(H,W,220,7,.55)-.5)*60+(noise(H,W,26,5,.6)-.5)*16
bh=200; seam=np.full((H,W),99,np.float32); tone=np.zeros((H,W),np.float32)
warp=((noise(H,W,60,4)-.5)*16).astype(np.float32); yy,xx=np.mgrid[0:H,0:W].astype(np.float32)
X=xx+warp; Y=yy+np.roll(warp,300,1)
y0=-60; row=0
while y0<H+80:
    x0=-R.integers(0,300); 
    while x0<W+80:
        bw=int(R.integers(290,480))
        a,b=max(0,int(x0)-20),min(W,int(x0+bw)+20); c,e=max(0,y0-20),min(H,y0+bh+20)
        if b>a and e>c:
            sx,sy=X[c:e,a:b],Y[c:e,a:b]
            d=np.minimum(np.minimum(sx-x0,x0+bw-sx),np.minimum(sy-y0,y0+bh-sy)); ins=d>0
            seam[c:e,a:b]=np.where(ins,d,seam[c:e,a:b]); tone[c:e,a:b]=np.where(ins,R.random()*.24-.12,tone[c:e,a:b])
        x0+=bw
    y0+=bh; row+=1
edge=np.clip(seam/13,0,1); ht+=26*np.sqrt(np.clip(1-(1-edge)**2,0,1))
nx,ny,nz=normals(cv2.GaussianBlur(ht,(0,0),.8),.10)
base=np.array([64,61,60],np.float32)*(1+tone+(noise(H,W,90,5)-.5)*.5)[...,None]
def light(px,py,z,rad,col,power):
    dx,dy=px-xx,py-yy; l=np.sqrt(dx*dx+dy*dy+z*z)
    dif=np.clip((nx*dx+ny*dy+nz*z)/l,0,1); fall=1/(1+(l/rad)**2.2)
    return (dif*fall*power)[...,None]*np.array(col,np.float32)
L=np.array([.07,.08,.11],np.float32)+light(W*.05,-60,260,820,(1.0,.60,.27),2.1)+light(W*.98,-90,300,760,(1.0,.58,.26),1.45)+light(W*.5,H*1.1,420,900,(.25,.40,.75),.75)+light(W*.32,H*.4,700,900,(.75,.68,.6),.55)
c=base*L*np.clip(.35+.65*seam/9,0,1)[...,None]
vig=1-.5*(((xx/W-.5)*1.5)**2+((yy/H-.45)*1.5)**2); c*=np.clip(vig,.15,1)[...,None]
c+=np.array([120,58,18],np.float32)*(np.exp(-(((xx-W*.05)/620)**2+((yy+60)/420)**2))*.30+np.exp(-(((xx-W*.98)/520)**2+((yy+90)/360)**2))*.2)[...,None]
c=255*(1-np.exp(-c/150)); c+=R.normal(0,1.1,(H,W,1))
cv2.imwrite('out/bg.jpg',np.clip(c[...,::-1],0,255).astype(np.uint8),[cv2.IMWRITE_JPEG_QUALITY,86])

# ---------- panel frame, 9-slice, corner cell 150 of 600 ----------
N=600; yy,xx=np.mgrid[0:N,0:N].astype(np.float32); d=np.minimum(np.minimum(xx,yy),np.minimum(N-1-xx,N-1-yy))-12
def ridge(d,a,b): t=np.clip((d-a)/(b-a),0,1); return np.sqrt(np.clip(1-(2*t-1)**2,0,1))*(b-a)/2
hgt=ridge(d,0,13)+ridge(d,17,23)+ridge(d,26,30); hgt=cv2.GaussianBlur(hgt,(0,0),.9)
m=np.clip(d+.5,0,1)*np.clip(30.5-d,0,1); rgb=metal(hgt,.42,GOLD)
rgb*=np.where((d>13)&(d<17)|(d>23)&(d<26),.28,1)[...,None]
shadow=np.exp(-np.clip(d-30,0,None)/11)*.75*(d>29)+np.where(d<0,np.exp(d/4.5)*.8,0)
A=np.maximum(shadow,m); C=np.where(m[...,None]>0,rgb*m[...,None],0)/np.maximum(np.maximum(m,.001),A)[...,None]
C=rgb*(m/np.maximum(A,1e-4))[...,None]
def corner(c):
    p=30
    c.move_to(p,p-26); c.line_to(p+26,p); c.line_to(p,p+26); c.line_to(p-26,p); c.close_path(); c.fill()
    for sw in(0,1):
        c.save()
        if sw: c.transform(cairo.Matrix(0,1,1,0,0,0))
        c.move_to(52,12); c.curve_to(78,8,104,16,146,27); c.curve_to(112,32,86,38,60,48); c.curve_to(66,36,62,24,52,12); c.fill()
        c.set_line_width(6); c.set_line_cap(1)
        c.move_to(58,44); c.curve_to(84,40,98,50,92,62); c.curve_to(86,72,72,66,77,57); c.stroke()
        c.arc(116,42,5,0,7); c.fill(); c.arc(128,38,3.4,0,7); c.fill()
        c.restore()
    c.set_line_width(5); c.arc(58,58,13,2.2,5.8); c.stroke(); c.arc(66,66,6,0,7); c.fill()
cm=draw(150,150,corner); big=np.zeros((N,N),np.float32); big[:150,:150]=cm
big=np.maximum.reduce([big,big[:,::-1],big[::-1],big[::-1,::-1]])
sh=cv2.GaussianBlur(np.roll(big,(5,4),(0,1)),(0,0),6)*.8
C,A=over(C,A,np.zeros_like(C),np.clip(sh,0,1))
C,A=over(C,A,metal(dome(big,8),.40,GOLD),big)
for x in(30,N-31):
    for y in(30,N-31): C,A=gem(C,A,x,y,15,(210,30,34),'d')
save('frame.png',C,A)

# ---------- item slots ----------
def slot(name,rim,jewel,glow):
    N=288; yy,xx=np.mgrid[0:N,0:N].astype(np.float32); u,v=np.abs(xx-143.5),np.abs(yy-143.5)
    r=26; q=np.sqrt(np.clip(u-(128-r),0,None)**2+np.clip(v-(128-r),0,None)**2)+np.minimum(np.maximum(u,v)-(128-r),0); d=r-q
    d=np.where((u<128-r)|(v<128-r),128-np.maximum(u,v),d)
    # recessed interior
    k=np.exp(-(((xx-143)/110)**2+((yy-165)/110)**2)); inner=np.array([26,24,25],np.float32)+k[...,None]*np.array(glow,np.float32)*.42
    inner*=np.clip(.25+(d-20)/40,.25,1)[...,None]; inner*= (1-.45*np.exp(-(yy-34)/26)*(yy>34))[...,None]
    C=inner; A=np.clip(d+.5,0,1)
    h=ridge(d,0,11)+ridge(d,13,20); mm=np.clip(d+.5,0,1)*np.clip(20.5-d,0,1)
    C,A=over(C,A,metal(cv2.GaussianBlur(h,(0,0),.9),.42,rim)*np.where((d>10.6)&(d<13.2),.25,1)[...,None],mm)
    if jewel:
        line=np.exp(-((d-22.5)/1.6)**2)*.95+np.exp(-np.clip(d-22,0,None)/9)*(d>21)*.55
        C,A=over(C,A,np.ones_like(C)*np.array(glow,np.float32),np.clip(line,0,1)*(d>0))
        for a,b in((17,17),(271,17),(17,271),(271,271)):
            hm=draw(N,N,lambda c:(c.arc(a+(9 if a<99 else -9),b+(9 if b<99 else -9),15,0,7),c.fill()))
            C,A=over(C,A,metal(dome(hm,7),.40,rim),hm); C,A=gem(C,A,a+(9 if a<99 else -9),b+(9 if b<99 else -9),9.5,jewel)
    s=np.exp(np.minimum(d,0)/5)*.75; A2=np.maximum(A,np.where(d<0,s,0)); C=C*(A/np.maximum(A2,1e-4))[...,None]
    save(name,C,A2)
slot('slot0.png',IRON,None,(70,72,80))
slot('slot1.png',GOLD,(40,130,255),(90,175,255))     # free
slot('slot2.png',GOLD,(255,140,20),(255,165,60))     # to get
slot('slot3.png',GOLD,(40,190,80),(90,215,120))      # best
# soft halo
N=384; yy,xx=np.mgrid[0:N,0:N].astype(np.float32); u,v=np.abs(xx-191.5),np.abs(yy-191.5)
q=np.sqrt(np.clip(u-104,0,None)**2+np.clip(v-104,0,None)**2); a=np.exp(-(q/24)**1.25)*np.clip((188-np.maximum(u,v))/20,0,1)
for n,c in(('halo1.png',(70,165,255)),('halo2.png',(255,150,40)),('halo4.png',(255,240,205))): save(n,np.ones((N,N,3),np.float32)*np.array(c,np.float32),a*.9)

# ---------- class crest ----------
N=640; yy,xx=np.mgrid[0:N,0:N].astype(np.float32); rr=np.sqrt((xx-320)**2+(yy-320)**2)
C=np.zeros((N,N,3),np.float32); A=np.exp(-(rr/250)**4)*.55
ring=ridge(rr,236,272)+ridge(rr,222,232); mk=np.clip(rr-221.5,0,1)*np.clip(272.5-rr,0,1)
disc=np.clip(222.5-rr,0,1); f=np.clip(1-rr/230,0,1)
C,A=over(C,A,np.array([18,24,38],np.float32)+f[...,None]*np.array([40,58,92],np.float32)+((noise(N,N,60,5)-.5)*26)[...,None],disc)
rays=draw(N,N,lambda c:[(c.move_to(320,320),c.arc(320,320,214,i*math.pi/8-.05,i*math.pi/8+.05),c.close_path(),c.fill()) for i in range(16)])
C,A=over(C,A,metal(dome(rays,5),.3,GOLD),rays*.5*np.clip((rr-110)/50,0,1))
C,A=over(C,A,metal(cv2.GaussianBlur(ring,(0,0),1),.4,GOLD),mk)
def shield(c,g=0):
    c.move_to(190+g,190+g); c.curve_to(240,196+g,290,188+g,320,166+g*1.3); c.curve_to(350,188+g,400,196+g,450-g,190+g)
    c.curve_to(460-g,330,420-g,420-g,320,486-g*1.4); c.curve_to(220+g,420-g,180+g,330,190+g,190+g); c.close_path(); c.fill()
s1=draw(N,N,shield); s2=draw(N,N,lambda c:shield(c,17))
C,A=over(C,A,np.zeros_like(C),cv2.GaussianBlur(np.roll(s1,10,0),(0,0),12)*.8)
C,A=over(C,A,metal(dome(s1,11),.42,GOLD),s1)
fill=np.array([96,22,24],np.float32)*(.55+.75*np.clip(1-(yy-170)/330,0,1)+(noise(N,N,30,4)-.5)*.35)[...,None]
fill*=np.clip(.45+cv2.distanceTransform((s2>.5).astype(np.uint8),cv2.DIST_L2,5)/40,0,1)[...,None]
C,A=over(C,A,fill,s2)
for i in range(8):
    t=i*math.pi/4+math.pi/8*0; cx,cy=320+254*math.cos(t),320+254*math.sin(t)
    hm=draw(N,N,lambda c:(c.arc(cx,cy,19,0,7),c.fill())); C,A=over(C,A,metal(dome(hm,8),.4,GOLD),hm); C,A=gem(C,A,cx,cy,12,(60,140,240))
save('crest.png',C,A)

# ---------- buttons, 9-slice 48 of 192 ----------
def button(name,top,bot,rim,bright):
    N=192; yy,xx=np.mgrid[0:N,0:N].astype(np.float32); d=np.minimum(np.minimum(xx,yy),np.minimum(N-1-xx,N-1-yy))-4
    cut=np.minimum(np.minimum(xx+yy,N-1-xx+yy),np.minimum(xx+N-1-yy,2*N-2-xx-yy))/1.414-16; d=np.minimum(d,cut)
    t=(yy/N)[...,None]; C=(np.array(top,np.float32)*(1-t)+np.array(bot,np.float32)*t)*(1+(noise(N,N,14,4)-.5)*.25)[...,None]
    C+= (np.exp(-((yy-20)/14)**2)*bright)[...,None]
    A=np.clip(d+.5,0,1); mm=A*np.clip(8.5-d,0,1); C,A=over(C,A,metal(cv2.GaussianBlur(ridge(d,0,8),(0,0),.8),.5,rim),mm)
    s=np.where(d<0,np.exp(d/2)*.8,0); A2=np.maximum(A,s); save(name,C*(A/np.maximum(A2,1e-4))[...,None],A2)
button('btn0.png',(52,48,46),(22,20,20),IRON,14); button('btn1.png',(84,70,52),(34,28,24),GOLD,22); button('btn2.png',(132,92,38),(58,34,14),GOLD,40)

# ---------- program icon ----------
im=cv2.imread('out/crest.png',-1)[40:600,40:600]
from PIL import Image
Image.fromarray(cv2.cvtColor(cv2.resize(im,(256,256),interpolation=cv2.INTER_AREA),cv2.COLOR_BGRA2RGBA)).save('out/app.ico',sizes=[(s,s) for s in(16,24,32,48,64,128,256)])
Image.fromarray(cv2.cvtColor(cv2.resize(im,(256,256),interpolation=cv2.INTER_AREA),cv2.COLOR_BGRA2RGBA)).save('out/logo.png')
from fontTools.ttLib import TTFont
f=TTFont('package/files/cinzel-latin-700-normal.woff'); f.flavor=None; f.save('out/cinzel.ttf'); print(f['name'].getDebugName(1),'|',f['name'].getDebugName(16),f['OS/2'].usWeightClass)
# contact sheet
S=cv2.resize(cv2.imread('out/bg.jpg'),(1600,1000),interpolation=cv2.INTER_AREA).astype(np.float32)
def put(n,x,y,w):
    i=cv2.imread('out/'+n,-1).astype(np.float32); h=int(w*i.shape[0]/i.shape[1]); i=cv2.resize(i,(w,h),interpolation=cv2.INTER_AREA); a=i[...,3:]/255; S[y:y+h,x:x+w]=S[y:y+h,x:x+w]*(1-a)+i[...,:3]*a
put('frame.png',40,40,600); put('crest.png',130,130,420)
put('halo1.png',812,2,384)
for i in range(4): put(f'slot{i}.png',[700,860,1080,1300][i],[330,50,330,330][i],[288,288,200,200][i])
for i in range(3): put(f'btn{i}.png',700+i*210,650,192)
cv2.imwrite('sheet.jpg',S)
