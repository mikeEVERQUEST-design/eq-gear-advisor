import re,sys,math,numpy as np,cv2,cairocffi as cairo
from multiprocessing import Pool
src=open('make_art.py').read()
exec(src[:src.index('# ---------- backdrop')])
PI=math.pi
def poly(c,pts,close=True):
    c.move_to(*pts[0])
    for p in pts[1:]: c.line_to(*p)
    if close: c.close_path()
def fillp(c,pts): poly(c,pts); c.fill()
def disc(c,x,y,r): c.new_sub_path(); c.arc(x,y,r,0,2*PI); c.fill()
def stroke(c,pts,w):
    c.set_line_width(w); c.set_line_cap(1); c.set_line_join(1); poly(c,pts,False); c.stroke()
def curve(c,a,b,d,e,w):
    c.set_line_width(w); c.set_line_cap(1); c.move_to(*a); c.curve_to(*b,*d,*e); c.stroke()
def star(c,x,y,n,r1,r2,rot=-PI/2): fillp(c,[(x+(r1 if i%2==0 else r2)*math.cos(rot+i*PI/n),y+(r1 if i%2==0 else r2)*math.sin(rot+i*PI/n)) for i in range(2*n)])
def clear(c): c.set_operator(cairo.OPERATOR_CLEAR)
def paint(c): c.set_operator(cairo.OPERATOR_OVER)

# ---------- deity emblems: original symbols, 256 px, drawn in a 100-unit box ----------
def s_agnostic(c): star(c,50,50,4,34,7); star(c,50,50,4,19,6,-PI/4); disc(c,50,50,8)
def s_bertox(c):
    for i in range(3):
        a=-PI/2+i*2*PI/3; disc(c,50+17*math.cos(a),50+17*math.sin(a),13)
    clear(c); disc(c,50,50,8)
    for i in range(3):
        a=-PI/2+i*2*PI/3; disc(c,50+19*math.cos(a),50+19*math.sin(a),5)
    paint(c); disc(c,50,50,4)
def s_brell(c): fillp(c,[(27,28),(73,28),(73,46),(27,46)]); fillp(c,[(45,46),(55,46),(55,78),(45,78)]); fillp(c,[(33,78),(67,78),(62,70),(38,70)])
def s_bristle(c):
    disc(c,50,44,23); clear(c); disc(c,41,40,6); disc(c,59,40,6); curve(c,(37,52),(44,64),(56,64),(63,52),5); paint(c)
    for x,a in((30,-1),(50,0),(70,1)): stroke(c,[(50+a*8,26),(x+a*4,15)],7); disc(c,x+a*5,13,5)
    stroke(c,[(36,72),(64,72)],5)
def s_cazic(c):
    fillp(c,[(24,24),(40,34),(50,30),(60,34),(76,24),(70,56),(58,76),(50,68),(42,76),(30,56)]); clear(c); fillp(c,[(33,44),(46,49),(37,54)]); fillp(c,[(67,44),(54,49),(63,54)]); fillp(c,[(44,62),(56,62),(50,57)]); paint(c)
def s_eroll(c):
    c.move_to(50,76); c.curve_to(16,52,24,24,38,26); c.curve_to(46,26,50,34,50,40); c.curve_to(50,34,54,26,62,26); c.curve_to(76,24,84,52,50,76); c.fill()
    clear(c); disc(c,50,47,8); paint(c); disc(c,50,47,4)
def s_innor(c):
    curve(c,(34,22),(16,48),(38,60),(50,60),8); curve(c,(66,22),(84,48),(62,60),(50,60),8); stroke(c,[(50,30),(50,80)],7); fillp(c,[(42,34),(50,18),(58,34)])
def s_karana(c):
    fillp(c,[(58,16),(32,54),(47,54),(38,84),(70,42),(53,42),(66,16)])
    curve(c,(20,34),(14,54),(18,66),(30,74),4); curve(c,(80,60),(82,48),(84,40),(76,28),4)
def s_mith(c):
    c.move_to(50,18); c.curve_to(62,24,72,24,78,22); c.curve_to(78,54,70,70,50,82); c.curve_to(30,70,22,54,22,22); c.curve_to(28,24,38,24,50,18); c.fill()
    clear(c); stroke(c,[(50,28),(50,70)],7); stroke(c,[(36,42),(64,42)],7); paint(c)
def s_prexus(c):
    stroke(c,[(50,36),(50,82)],7); curve(c,(28,22),(24,56),(76,56),(72,22),7); stroke(c,[(50,18),(50,48)],7)
    for x in(28,50,72): fillp(c,[(x-7,26),(x,12),(x+7,26)])
def s_quell(c):
    c.move_to(50,24); c.curve_to(62,38,62,56,50,66); c.curve_to(38,56,38,38,50,24); c.fill()
    for s in(-1,1):
        c.move_to(50,70); c.curve_to(50+s*14,44,50+s*30,44,50+s*34,42); c.curve_to(50+s*32,62,50+s*18,74,50,70); c.fill()
    stroke(c,[(28,78),(72,78)],5)
def s_rallos(c):
    for s in(1,-1):
        stroke(c,[(50-s*22,78),(50+s*18,22)],6); c.move_to(50+s*10,22); c.curve_to(50+s*26,14,50+s*34,30,50+s*30,44); c.line_to(50+s*16,30); c.close_path(); c.fill()
def s_rodcet(c):
    fillp(c,[(42,24),(58,24),(58,42),(76,42),(76,58),(58,58),(58,76),(42,76),(42,58),(24,58),(24,42),(42,42)])
    for i in range(4):
        a=PI/4+i*PI/2; stroke(c,[(50+18*math.cos(a),50+18*math.sin(a)),(50+32*math.cos(a),50+32*math.sin(a))],4)
def s_solus(c):
    c.move_to(52,14); c.curve_to(54,32,76,40,72,60); c.curve_to(70,76,58,82,50,82); c.curve_to(36,82,26,72,28,58); c.curve_to(30,46,38,42,38,32); c.curve_to(46,38,46,46,46,50); c.curve_to(56,42,52,28,52,14); c.fill()
    clear(c); c.move_to(50,56); c.curve_to(62,66,60,76,50,76); c.curve_to(40,76,38,66,50,56); c.fill(); paint(c)
def s_tribunal(c):
    stroke(c,[(50,20),(50,78)],6); stroke(c,[(24,30),(76,30)],5); stroke(c,[(36,80),(64,80)],6); disc(c,50,19,5)
    for x in(26,74): stroke(c,[(x-10,54),(x,31),(x+10,54)],2.5); c.new_sub_path(); c.arc(x,54,12,0,PI); c.fill()
def s_tunare(c):
    stroke(c,[(50,52),(50,80)],8); curve(c,(50,78),(44,76),(38,80),(30,82),4); curve(c,(50,78),(56,76),(62,80),(70,82),4)
    for x,y,r in((50,28,14),(34,38,12),(66,38,12),(40,52,10),(60,52,10),(50,44,12)): disc(c,x,y,r)
def s_veeshan(c):
    for s in(-1,1):
        fillp(c,[(50+s*6,40),(50+s*36,18),(50+s*32,44),(50+s*38,58),(50+s*24,52),(50+s*24,68),(50+s*12,56),(50+s*6,62)])
    fillp(c,[(50,22),(57,36),(54,70),(50,84),(46,70),(43,36)])
DEITY=dict(agnostic=(s_agnostic,(255,236,196)),bertoxxulous=(s_bertox,(150,225,90)),brell=(s_brell,(255,180,90)),bristlebane=(s_bristle,(205,130,255)),cazic=(s_cazic,(255,70,60)),
 erollisi=(s_eroll,(255,130,170)),innoruuk=(s_innor,(190,70,200)),karana=(s_karana,(140,195,255)),mithaniel=(s_mith,(170,205,255)),prexus=(s_prexus,(60,215,215)),quellious=(s_quell,(165,240,205)),
 rallos=(s_rallos,(255,100,45)),rodcet=(s_rodcet,(255,220,120)),solusek=(s_solus,(255,145,40)),tribunal=(s_tribunal,(190,205,230)),tunare=(s_tunare,(110,230,110)),veeshan=(s_veeshan,(130,165,255)))
def emblem(name):
    fn,col=DEITY[name]; N=512; col=np.array(col,np.float32)
    yy,xx=np.mgrid[0:N,0:N].astype(np.float32); r=np.sqrt((xx-255.5)**2+(yy-255.5)**2)
    C=np.ones((N,N,3),np.float32)*col; A=np.exp(-(r/190)**4)*.45*np.clip((255-r)/40,0,1)
    core=np.clip(172-r,0,1); f=np.clip(1-r/175,0,1)[...,None]
    C,A=over(C,A,col*(.12+.55*f**1.4),core)
    ring=np.clip(r-166,0,1)*np.clip(200-r,0,1); h=np.sqrt(np.clip(1-((r-183)/17)**2,0,1))*17
    C,A=over(C,A,metal(cv2.GaussianBlur(h.astype(np.float32),(0,0),1.5),.4,GOLD),ring)
    for i in range(8):
        a=i*PI/4; cx,cy=255.5+183*math.cos(a),255.5+183*math.sin(a)
        C,A=gem(C,A,cx,cy,10,tuple(col*.9))
    def sym(c): c.translate(96,96); c.scale(3.2,3.2); fn(c)
    s=draw(N,N,sym)
    glow=cv2.GaussianBlur(s,(0,0),14); C,A=over(C,A,np.ones_like(C)*col,np.clip(glow*1.3,0,1)*core)
    face=metal(dome(s,11),.45,GOLD)*.45+(col*.35+255*.65)*.6
    C,A=over(C,A,np.clip(face,0,255),s)
    im=np.dstack([C[...,2],C[...,1],C[...,0],np.clip(A,0,1)*255]); im=np.clip(im,0,255).astype(np.uint8)
    cv2.imwrite(f'art/deity_{name}.png',cv2.resize(im,(256,256),interpolation=cv2.INTER_AREA))

# ---------- class figures: original, 600x750 ----------
W,H=600,750
STEEL=[(0,(10,12,18)),(.3,(48,56,70)),(.55,(108,118,134)),(.75,(172,182,196)),(.9,(224,230,240)),(1,(255,255,255))]
def mat(col): c=np.array(col,float); return [(0,tuple(c*.08)),(.35,tuple(c*.45)),(.6,tuple(c)),(.85,tuple(np.clip(c*1.35+15,0,255))),(1,tuple(np.clip(c*1.6+40,0,255)))]
class Fig:
    def __init__(s,glow):
        yy,xx=np.mgrid[0:H,0:W].astype(np.float32); g=np.array(glow,np.float32)
        k=np.exp(-(((xx-300)/230)**2+((yy-300)/300)**2))
        s.C=np.array([12,12,18],np.float32)+k[...,None]*g*.42+((noise(H,W,90,5)-.5)*22)[...,None]
        fl=np.exp(-(((xx-300)/210)**2+((yy-702)/26)**2)); s.C+=fl[...,None]*g*.28
        sh=np.exp(-(((xx-300)/130)**2+((yy-704)/15)**2)); s.C*=(1-.8*sh)[...,None]
        s.A=np.ones((H,W),np.float32); s.glow=g
    def layer(s,fn,stops,r=16,k=.42,outline=True):
        m=draw(W,H,fn)
        if outline:
            o=cv2.GaussianBlur(np.roll(m,(5,4),(0,1)),(0,0),5)*.65; s.C*=(1-o)[...,None]
            e=cv2.dilate(m,np.ones((3,3),np.uint8)); s.C*=(1-.7*np.clip(e-m,0,1))[...,None]
        rgb=metal(dome(m,r),k,stops); s.C=s.C*(1-m[...,None])+rgb*m[...,None]
    def light(s,fn,col,blur=10,core=True):
        m=draw(W,H,fn); g=cv2.GaussianBlur(m,(0,0),blur)*1.7+cv2.GaussianBlur(m,(0,0),blur*3)*1.1
        col=np.array(col,np.float32); s.C+=np.clip(g,0,1)[...,None]*col*.8
        if core: s.C=s.C*(1-m[...,None])+(col*.3+255*.7)*m[...,None]
    def save(s,n):
        yy,xx=np.mgrid[0:H,0:W].astype(np.float32)
        rim=np.clip(1-.55*(((xx-300)/360)**2+((yy-375)/430)**2)**1.5,.3,1); C=s.C*rim[...,None]
        cv2.imwrite(f'art/class_{n}.jpg',np.clip(C[...,::-1],0,255).astype(np.uint8),[cv2.IMWRITE_JPEG_QUALITY,88])

SKIN=mat((250,196,158)); LEATHER=mat((112,76,48)); DARK=mat((52,44,44)); WOOD=mat((120,80,44)); BONE=mat((206,196,168)); FUR=mat((132,104,76))
def both(fn):  # mirrored pair; fn draws the left side
    def f(c):
        fn(c); c.save(); c.translate(600,0); c.scale(-1,1); fn(c); c.restore()
    return f
# armor: plate, chain, leather, cloth
def cape(f,col): f.layer(lambda c:(c.move_to(232,215),c.curve_to(150,330,150,540,128,660),c.curve_to(220,690,260,650,300,676),c.curve_to(340,650,380,690,472,660),c.curve_to(450,540,450,330,368,215),c.close_path(),c.fill()),mat(col),r=34,k=.3)
def legs(f,stops,boot):
    f.layer(both(lambda c:fillp(c,[(248,430),(300,436),(292,540),(282,650),(240,650),(242,540)])),stops,r=18)
    f.layer(both(lambda c:fillp(c,[(236,590),(286,590),(284,668),(288,694),(214,698),(216,676),(240,662)])),boot,r=15)
def arms(f,stops,glove,hand=True):
    f.layer(both(lambda c:stroke(c,[(232,246),(196,330),(188,362)],40)),stops,r=19)
    f.layer(both(lambda c:stroke(c,[(190,358),(178,428)],34)),glove,r=16)
    if hand: f.layer(both(lambda c:disc(c,175,450,21)),glove,r=16)
def torso(f,stops): f.layer(lambda c:fillp(c,[(226,222),(272,204),(328,204),(374,222),(362,320),(344,392),(352,446),(248,446),(256,392),(238,320)]),stops,r=28)
def belt(f,trim): f.layer(lambda c:fillp(c,[(250,392),(350,392),(354,420),(246,420)]),DARK,r=7); f.layer(lambda c:disc(c,300,406,17),trim,r=12)
def head(f,hair=None):
    f.layer(lambda c:fillp(c,[(283,170),(317,170),(320,212),(280,212)]),SKIN,r=12)
    f.layer(lambda c:(c.save(),c.translate(300,148),c.scale(36,44),c.arc(0,0,1,0,2*PI),c.restore(),c.fill()),SKIN,r=30,k=.32)
    f.layer(both(lambda c:(stroke(c,[(280,141),(294,143)],4),disc(c,287,150,3.4))),DARK,r=2,outline=False)
    f.layer(lambda c:(stroke(c,[(299,150),(296,166),(303,168)],2.5),stroke(c,[(290,178),(310,178)],3)),mat((140,92,72)),r=2,outline=False)
    if hair: f.layer(lambda c:(c.move_to(260,160),c.curve_to(250,88,350,88,340,160),c.curve_to(336,128,320,122,300,116),c.curve_to(284,128,266,130,260,160),c.fill()),mat(hair),r=14)
def plate(f,base,trim,tabard=None):
    legs(f,base,base); arms(f,base,base); torso(f,base)
    if tabard: f.layer(lambda c:fillp(c,[(268,232),(332,232),(336,400),(346,540),(300,562),(254,540),(264,400)]),mat(tabard),r=10,k=.3)
    else:
        f.layer(lambda c:(stroke(c,[(240,262),(300,300),(360,262)],6),stroke(c,[(300,300),(300,388)],6)),trim,r=4)
    f.layer(both(lambda c:fillp(c,[(246,440),(298,446),(292,512),(242,500)])),base,r=14)
    f.layer(both(lambda c:disc(c,262,560,24)),trim,r=20)
    belt(f,trim)
    f.layer(both(lambda c:(c.move_to(268,214),c.curve_to(214,192,176,226,180,282),c.curve_to(212,268,238,270,262,280),c.close_path(),c.fill())),base,r=30)
    f.layer(both(lambda c:(curve(c,(182,278),(214,264),(238,266),(262,278),8),curve(c,(268,214),(220,196),(184,224),(181,274),7))),trim,r=4)
    f.layer(lambda c:fillp(c,[(268,200),(332,200),(322,226),(278,226)]),trim,r=8)
def chain(f,col,trim):
    mesh=mat(col); legs(f,DARK,LEATHER); arms(f,mesh,LEATHER); torso(f,mesh)
    f.layer(lambda c:fillp(c,[(250,430),(350,430),(368,528),(300,514),(232,528)]),mesh,r=14)
    yy,xx=np.mgrid[0:H,0:W]; m=draw(W,H,lambda c:fillp(c,[(240,230),(360,230),(342,392),(368,528),(232,528),(258,392)]))
    dots=((np.sin((xx+yy)*.9)*np.sin((xx-yy)*.9))>.25)*m; f.C*=(1-.38*dots)[...,None]
    f.layer(both(lambda c:fillp(c,[(268,212),(212,214),(186,268),(236,262)])),LEATHER,r=14)
    f.layer(lambda c:stroke(c,[(238,232),(346,394)],15),LEATHER,r=7); belt(f,trim)
def leather(f,col,trim):
    hide=mat(col); legs(f,DARK,hide); arms(f,SKIN,hide); torso(f,hide)
    f.layer(lambda c:fillp(c,[(276,206),(324,206),(300,292)]),SKIN,r=10,outline=False)
    f.layer(both(lambda c:(stroke(c,[(276,206),(300,292)],7),stroke(c,[(256,320),(292,386)],5))),trim,r=4)
    f.layer(both(lambda c:fillp(c,[(248,436),(300,440),(286,540),(266,510),(240,532)])),hide,r=10)
    f.layer(both(lambda c:fillp(c,[(268,208),(222,214),(198,262),(218,250),(222,272),(240,250),(252,268)])),LEATHER,r=12)
    belt(f,trim)
def robe(f,col,trim,wide=True):
    cl=mat(col)
    f.layer(both(lambda c:fillp(c,[(236,240),(196,300),(150,436),(212,448),(246,318)])),cl,r=22,k=.3)
    f.layer(both(lambda c:disc(c,176,458,19)),SKIN,r=14)
    f.layer(lambda c:fillp(c,[(230,222),(272,204),(328,204),(370,222),(356,330),(344,400),(398 if wide else 372,684),(202 if wide else 228,684),(256,400),(244,330)]),cl,r=40,k=.3)
    f.layer(both(lambda c:(curve(c,(266,440),(260,540),(246,610),(240,682),4))),mat(tuple(np.array(col)*.5)),r=3,outline=False)
    f.layer(lambda c:(stroke(c,[(278,208),(300,262),(322,208)],9),stroke(c,[(300,262),(300,682)],13),stroke(c,[(214 if wide else 236,668),(386 if wide else 364,668)],10)),trim,r=6)
    f.layer(both(lambda c:stroke(c,[(196,424),(150,432),(210,446)],9)),trim,r=4); belt(f,trim)
# weapons
def sword(f,x,y,a,L,blade=STEEL,trim=GOLD,wide=13):
    def t(c): c.translate(x,y); c.rotate(a)
    f.layer(lambda c:(t(c),fillp(c,[(-wide,-22),(wide,-22),(wide,-L+34),(0,-L),(-wide,-L+34)])),blade,r=wide,k=.5)
    f.layer(lambda c:(t(c),stroke(c,[(0,-34),(0,-L+44)],3)),mat((90,100,120)),r=2,outline=False)
    f.layer(lambda c:(t(c),stroke(c,[(-34,-18),(34,-18)],11),disc(c,0,36,10)),trim,r=6); f.layer(lambda c:(t(c),stroke(c,[(0,-14),(0,28)],11)),LEATHER,r=6)
def shield(f,x,y,col,trim):
    def sh(g):
        def fn(c):
            c.move_to(x-70+g,y-78+g); c.curve_to(x-20,y-72+g,x,y-86+g,x,y-92+g); c.curve_to(x,y-86+g,x+20,y-72+g,x+70-g,y-78+g); c.curve_to(x+76-g,y+20,x+40-g,y+74-g,x,y+102-g*1.4); c.curve_to(x-40+g,y+74-g,x-76+g,y+20,x-70+g,y-78+g); c.fill()
        return fn
    f.layer(sh(0),trim,r=14); f.layer(sh(12),mat(col),r=40,k=.3)
def staff(f,x,top,orb):
    f.layer(lambda c:stroke(c,[(x,top+30),(x,690)],12),WOOD,r=6)
    f.layer(lambda c:(curve(c,(x,top+42),(x-34,top+22),(x-28,top-16),(x-8,top-26),9),curve(c,(x,top+42),(x+34,top+22),(x+28,top-16),(x+8,top-26),9)),GOLD,r=5)
    f.light(lambda c:disc(c,x,top,14),orb,12)
def bow(f,x):
    f.layer(lambda c:(curve(c,(x,180),(x-86,270),(x-6,370),(x-30,430),11),curve(c,(x-30,430),(x-6,490),(x-86,590),(x,680),11)),WOOD,r=6)
    f.layer(lambda c:stroke(c,[(x,180),(x,680)],2.5),BONE,r=2,outline=False)
def quiver(f):
    f.layer(lambda c:stroke(c,[(392,190),(350,330)],40),LEATHER,r=18)
    f.layer(lambda c:[stroke(c,[(386+i*13,200+i*7),(408+i*15,128+i*9)],4) for i in range(3)],WOOD,r=3)
    f.layer(lambda c:[fillp(c,[(408+i*15,128+i*9),(398+i*15,150+i*9),(402+i*15,112+i*9),(422+i*15,136+i*9)]) for i in range(3)],mat((180,40,40)),r=5)
def axe(f,x,y,a):
    def t(c): c.translate(x,y); c.rotate(a)
    f.layer(lambda c:(t(c),stroke(c,[(0,66),(0,-176)],13)),WOOD,r=6)
    f.layer(lambda c:(t(c),c.move_to(-4,-170),c.curve_to(-40,-196,-62,-176,-74,-190),c.curve_to(-92,-140,-86,-108,-64,-84),c.curve_to(-52,-112,-30,-118,-4,-106),c.close_path(),c.fill(),fillp(c,[(4,-158),(36,-140),(4,-120)])),STEEL,r=14,k=.5)
def dagger(f,x,y,a): sword(f,x,y,a,108,wide=9)
def hood(f,col):
    f.layer(lambda c:(c.move_to(244,218),c.curve_to(222,70,378,70,356,218),c.line_to(330,206),c.curve_to(356,100,244,100,270,206),c.close_path(),c.fill()),mat(col),r=24,k=.3)
def helm(f,base,trim,crest=None,open_=True):
    if crest: f.layer(lambda c:(c.move_to(292,104),c.curve_to(300,30,380,40,398,120),c.curve_to(356,84,330,84,308,110),c.fill()),mat(crest),r=12)
    f.layer(lambda c:(c.move_to(256,186),c.curve_to(240,70,360,70,344,186),c.line_to(322,178),c.line_to(322,142),c.line_to(304,136),c.line_to(300,164),c.line_to(296,136),c.line_to(278,142),c.line_to(278,178),c.close_path(),c.fill()),base,r=26)
    f.layer(lambda c:(curve(c,(258,134),(284,120),(316,120),(342,134),8),stroke(c,[(300,96),(300,128)],6)),trim,r=4)

def WAR(f):
    cape(f,(128,30,30)); plate(f,STEEL,GOLD); head(f); helm(f,STEEL,GOLD,(170,34,34)); sword(f,428,452,.24,300,wide=17); shield(f,166,410,(122,28,30),GOLD)
def CLR(f):
    cape(f,(214,206,184)); plate(f,STEEL,GOLD,(228,222,204)); head(f,(120,86,52))
    f.layer(lambda c:(stroke(c,[(300,270),(300,352)],13),stroke(c,[(274,296),(326,296)],13)),GOLD,r=7)
    f.layer(lambda c:stroke(c,[(420,500),(438,300)],13),WOOD,r=6); f.layer(lambda c:(disc(c,440,278,32),[star(c,440,278,8,50,28)]),GOLD,r=24); shield(f,166,410,(40,70,140),GOLD); f.light(lambda c:disc(c,440,278,7),(255,226,140),12)
def PAL(f):
    cape(f,(40,66,150)); plate(f,mat((168,174,190)),GOLD,(46,78,160)); head(f,(214,176,100)); helm(f,STEEL,GOLD,(230,226,215))
    f.light(lambda c:stroke(c,[(426,428),(500,170)],6),(255,224,140),14,False); sword(f,428,452,.27,300,wide=14); shield(f,166,410,(226,220,200),GOLD)
def SHD(f):
    iron=mat((70,66,84)); cape(f,(46,20,62)); plate(f,iron,mat((124,40,46))); head(f); helm(f,iron,mat((124,40,46)))
    f.layer(both(lambda c:(curve(c,(266,108),(228,100),(214,72),(220,44),13),fillp(c,[(188,232),(160,186),(214,216)]))),BONE,r=7)
    f.light(both(lambda c:disc(c,287,150,3)),(255,50,40),5); f.light(lambda c:stroke(c,[(428,430),(502,160)],10),(150,60,230),16,False); sword(f,430,452,.27,320,blade=mat((86,76,108)),trim=iron,wide=18)
def RNG(f):
    cape(f,(42,84,46)); quiver(f); chain(f,(104,114,96),GOLD); head(f,(128,82,44)); hood(f,(46,92,50)); bow(f,160); sword(f,428,452,.3,230)
def ROG(f):
    cape(f,(34,32,40)); chain(f,(78,80,94),mat((150,150,165))); head(f); hood(f,(40,38,48))
    f.layer(lambda c:fillp(c,[(268,160),(332,160),(322,196),(300,206),(278,196)]),mat((58,52,64)),r=12)
    f.layer(lambda c:[stroke(c,[(262+i*16,286+i*22),(276+i*16,268+i*22)],7) for i in range(4)],STEEL,r=4)
    dagger(f,174,450,-2.5); dagger(f,426,450,2.5)
def SHM(f):
    cape(f,(92,60,40)); chain(f,(128,112,84),BONE); head(f,(60,44,36))
    f.layer(lambda c:(c.move_to(252,158),c.curve_to(236,74,364,74,348,158),c.curve_to(330,124,270,124,252,158),c.fill(),fillp(c,[(262,106),(248,62),(288,92)]),fillp(c,[(338,106),(352,62),(312,92)])),FUR,r=20)
    f.layer(lambda c:[fillp(c,[(246+i*18,236+abs(3-i)*-6+20),(254+i*18,236+abs(3-i)*-6+20),(250+i*18,268+abs(3-i)*-6+20)]) for i in range(7)],BONE,r=4)
    staff(f,436,210,(90,230,190))
    f.layer(lambda c:[fillp(c,[(440,252+i*18),(478,268+i*26),(446,270+i*18)]) for i in range(3)],mat((178,60,40)),r=5)
def BER(f):
    iron=mat((120,110,104)); chain(f,(96,86,80),iron); arms(f,SKIN,LEATHER); head(f,(176,70,34))
    f.layer(lambda c:(c.move_to(266,166),c.curve_to(270,250,330,250,334,166),c.curve_to(318,184,282,184,266,166),c.fill()),mat((176,70,34)),r=18)
    f.layer(both(lambda c:(c.move_to(280,202),c.curve_to(226,186,184,218,180,272),c.line_to(206,258),c.line_to(214,282),c.line_to(232,256),c.line_to(250,274),c.close_path(),c.fill())),FUR,r=20)
    f.layer(both(lambda c:stroke(c,[(214,318),(238,330)],7)),mat((150,34,30)),r=3); axe(f,426,454,.32); axe(f,174,454,-.32)
def DRU(f):
    cape(f,(58,94,48)); leather(f,(96,110,56),GOLD); head(f,(96,64,36))
    f.layer(both(lambda c:(curve(c,(276,112),(246,92),(240,70),(218,52),8),curve(c,(246,86),(236,84),(222,88),(212,82),6),curve(c,(244,78),(250,62),(246,50),(250,40),6))),WOOD,r=4)
    f.layer(lambda c:[fillp(c,[(266+i*14,120-(3-abs(i-2.5))*3),(276+i*14,102-(3-abs(i-2.5))*3),(284+i*14,120-(3-abs(i-2.5))*3),(275+i*14,128-(3-abs(i-2.5))*3)]) for i in range(5)],mat((74,150,52)),r=6)
    staff(f,436,214,(110,240,100))
def MNK(f):
    leather(f,(178,106,44),DARK); head(f)
    f.layer(lambda c:stroke(c,[(264,126),(336,126)],13),mat((166,36,32)),r=6); f.layer(lambda c:(curve(c,(336,126),(366,134),(372,170),(392,186),9),curve(c,(336,126),(372,120),(388,146),(414,150),8)),mat((166,36,32)),r=5)
    f.layer(both(lambda c:[stroke(c,[(166,388+i*13),(206,396+i*13)],8) for i in range(4)]),BONE,r=4)
    f.layer(lambda c:fillp(c,[(286,420),(314,420),(326,540),(300,528),(274,540)]),mat((166,36,32)),r=9); f.light(both(lambda c:disc(c,175,450,7)),(255,180,80),16,False)
def BRD(f):
    cape(f,(104,36,108)); plate(f,mat((150,128,108)),GOLD,(112,40,116)); head(f,(196,128,60))
    f.layer(lambda c:fillp(c,[(252,122),(268,86),(340,88),(350,122),(300,110)]),mat((112,40,116)),r=14); f.layer(lambda c:(curve(c,(328,94),(360,60),(396,58),(420,34),13)),mat((230,224,206)),r=6)
    f.layer(lambda c:(curve(c,(398,376),(350,420),(380,500),(432,498),15),curve(c,(458,376),(506,420),(476,500),(424,498),15),stroke(c,[(388,380),(468,380)],12)),GOLD,r=8)
    f.layer(lambda c:[stroke(c,[(412+i*11,384),(416+i*9,492)],2.5) for i in range(5)],BONE,r=2,outline=False)
    f.light(lambda c:(disc(c,142,250,9),stroke(c,[(150,250),(150,208),(170,216)],4),disc(c,120,330,7),stroke(c,[(126,330),(126,298)],3)),(230,170,255),9)
def NEC(f):
    cape(f,(30,26,34)); robe(f,(46,38,56),mat((124,150,104))); head(f); hood(f,(36,30,46))
    f.light(both(lambda c:disc(c,287,150,3)),(130,255,110),5); staff(f,436,212,(120,255,110))
    f.layer(lambda c:(disc(c,154,424,24),fillp(c,[(142,436),(166,436),(164,460),(144,460)])),BONE,r=18); f.light(both(lambda c:disc(c,146,421,4.5)) if False else (lambda c:(disc(c,146,421,4.5),disc(c,163,421,4.5))),(120,255,110),7)
def WIZ(f):
    cape(f,(24,36,96)); robe(f,(36,62,150),GOLD); head(f)
    f.layer(lambda c:(c.move_to(268,170),c.curve_to(272,240,292,268,300,306),c.curve_to(308,268,328,240,332,170),c.curve_to(316,188,284,188,268,170),c.fill()),mat((206,206,214)),r=20)
    f.layer(lambda c:(c.move_to(252,126),c.curve_to(276,86,282,38,352,16),c.curve_to(330,44,336,92,350,126),c.close_path(),c.fill()),mat((34,56,140)),r=26,k=.3)
    f.layer(lambda c:(c.save(),c.translate(301,126),c.scale(92,17),c.arc(0,0,1,0,2*PI),c.restore(),c.fill()),mat((34,56,140)),r=14)
    f.layer(lambda c:(curve(c,(256,112),(284,120),(318,120),(348,112),9),star(c,312,66,5,13,5)),GOLD,r=5); staff(f,436,214,(90,180,255))
    f.light(lambda c:(disc(c,154,418,17),[stroke(c,[(154,418),(154+math.cos(a)*50,418+math.sin(a)*42)],2.5) for a in(-2.7,-1.6,-.7,2.4)]),(120,200,255),12)
def MAG(f):
    cape(f,(96,30,24)); robe(f,(150,48,36),GOLD); head(f,(52,36,32))
    f.layer(lambda c:(stroke(c,[(266,122),(334,122)],9),fillp(c,[(286,122),(300,92),(314,122)])),GOLD,r=5); f.light(lambda c:disc(c,300,112,5),(255,150,60),7)
    staff(f,436,214,(255,130,40))
    def fire(c):
        c.move_to(156,348); c.curve_to(166,386,198,396,188,428); c.curve_to(182,450,132,452,124,428); c.curve_to(116,404,142,400,140,376); c.curve_to(150,386,154,392,152,402); c.curve_to(166,388,156,368,156,348); c.fill()
    f.light(fire,(255,120,30),14)
def ENC(f):
    cape(f,(76,32,118)); robe(f,(118,52,168),GOLD,False); head(f,(70,40,88))
    f.layer(both(lambda c:(c.move_to(262,140),c.curve_to(236,190,250,240,268,252),c.curve_to(262,214,270,180,274,156),c.close_path(),c.fill())),mat((70,40,88)),r=10)
    f.layer(lambda c:stroke(c,[(266,120),(300,108),(334,120)],7),GOLD,r=4); f.light(lambda c:disc(c,300,108,6),(240,120,255),8)
    f.light(lambda c:(c.set_line_width(3),c.new_sub_path(),c.arc(300,150,86,.0,2*PI),c.stroke(),[star(c,300+86*math.cos(a),150+86*math.sin(a),4,10,3) for a in(-2.6,-1.57,-.5,.5,2.6)]),(220,110,255),9,False)
    f.light(both(lambda c:disc(c,176,424,10)),(235,120,255),16)
GLOW=dict(WAR=(230,80,60),CLR=(255,214,130),PAL=(130,170,255),SHD=(150,60,200),RNG=(90,190,90),ROG=(110,110,170),SHM=(70,190,160),BER=(230,90,40),DRU=(100,200,80),MNK=(240,160,60),BRD=(200,100,220),NEC=(90,210,90),WIZ=(70,140,255),MAG=(255,110,40),ENC=(200,90,240))
def figure(n):
    global R
    R=np.random.default_rng(list(GLOW).index(n)); f=Fig(GLOW[n]); globals()[n](f); f.save(n)
def beast(n='BST'):
    global R
    R=np.random.default_rng(99); f=Fig((220,150,60)); leather(f,(140,100,60),BONE); head(f,(110,78,50))
    f.layer(lambda c:(c.move_to(230,222),c.curve_to(250,190,350,190,370,222),c.curve_to(330,250,270,250,230,222),c.fill()),FUR,r=18)
    f.layer(both(lambda c:[fillp(c,[(156+i*14,458),(168+i*14,460),(150+i*13,512)]) for i in range(3)]),STEEL,r=4)
    TIG=mat((214,142,52))
    f.layer(lambda c:(curve(c,(500,590),(560,560),(556,480),(530,470),17)),TIG,r=9)
    f.layer(lambda c:fillp(c,[(398,690),(410,590),(446,560),(500,566),(516,620),(506,690),(480,690),(478,640),(452,646),(446,690)]),TIG,r=28)
    f.layer(lambda c:(disc(c,426,556,48),fillp(c,[(384,532),(386,482),(420,514)]),fillp(c,[(468,532),(466,482),(432,514)])),TIG,r=34)
    f.layer(lambda c:(disc(c,412,576,17),disc(c,440,576,17),disc(c,426,590,14)),BONE,r=12)
    f.layer(both(lambda c:None) if False else (lambda c:(fillp(c,[(418,565),(434,565),(426,576)]),[stroke(c,[(426,516+i*9),(426,520+i*9)],3) for i in range(3)],stroke(c,[(382,552),(402,560)],5),stroke(c,[(470,552),(450,560)],5),stroke(c,[(470,590),(496,610)],6),stroke(c,[(474,624),(510,636)],6))),DARK,r=4,outline=False)
    f.light(lambda c:(disc(c,409,544,5),disc(c,443,544,5)),(255,200,60),5); f.save('BST')
def job(j): return beast() if j=='BST' else emblem(j) if j in DEITY else figure(j)
if __name__=='__main__':
    with Pool(4) as p: p.map(job,list(DEITY),chunksize=1)   # every class is a painted picture now
    tiles=[cv2.resize(cv2.imread(f'art/class_{n}.jpg'),(240,300),interpolation=cv2.INTER_AREA) for n in list(GLOW)+['BST']]
    cv2.imwrite('/tmp/classes.jpg',np.vstack([np.hstack(tiles[i:i+4]) for i in range(0,16,4)]))
    e=[]
    for n in list(DEITY):
        i=cv2.imread(f'art/deity_{n}.png',-1).astype(np.float32); a=i[...,3:]/255; e.append(cv2.resize((i[...,:3]*a+25*(1-a)).astype(np.uint8),(160,160)))
    e+= [np.full((160,160,3),25,np.uint8)]*(18-len(e))
    cv2.imwrite('/tmp/emblems.png',np.vstack([np.hstack(e[i:i+6]) for i in range(0,18,6)]))
