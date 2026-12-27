# Turns the title font into plain outlines, so titles draw the same on every system without loading a font.
from fontTools.ttLib import TTFont
from fontTools.pens.basePen import BasePen
f=TTFont('art/cinzel.ttf'); gs=f.getGlyphSet(); cmap=f.getBestCmap(); upm=f['head'].unitsPerEm
class P(BasePen):
    def __init__(s): super().__init__(gs); s.o=[]
    def _n(s,*p): return ' '.join(f'{int(round(v))}' for q in p for v in q)
    def _moveTo(s,p): s.o.append('M '+s._n(p))
    def _lineTo(s,p): s.o.append('L '+s._n(p))
    def _curveToOne(s,a,b,c): s.o.append('C '+s._n(a,b,c))
    def _closePath(s): s.o.append('Z')
out=[f'{upm}\t{f["OS/2"].sCapHeight}']
for u in sorted(cmap):
    if u<0x20 or u>0x2200: continue
    p=P(); gs[cmap[u]].draw(p); out.append(f'{u}\t{gs[cmap[u]].width}\t{" ".join(p.o)}')
open('art/cinzel.txt','w').write('\n'.join(out))
print(len(out))
