import gzip,sys
cols='id name size weight favor reclevel reqlevel nodrop loregroup loreequippedgroup prestige attunable heirloom slots classes races damage delay ac hp mana endurance astr asta aint awis aagi adex acha heroic_str heroic_sta heroic_int heroic_wis heroic_agi heroic_dex heroic_cha mr fr cr dr pr svcorruption minluck maxluck attack regen manaregen enduranceregen healamt spelldmg clairvoyance augslot1type augslot2type augslot3type augslot4type augslot5type augslot6type augtype itemtype clickeffect clicktype casttime recastdelay recasttype proceffect worneffect focuseffect lore icon clickname procname wornname focusname'.split()
f=gzip.open(sys.argv[1],'rt',errors='replace'); H=f.readline().rstrip('\n').split('|')
rows=[]; lvl=int(sys.argv[3]) if len(sys.argv)>3 else 0
for l in f:
    v=l.rstrip('\n').split('|')
    if len(v)!=len(H): continue
    d=dict(zip(H,v))
    if d['slots']=='0' and d['augtype'] in ('0',''): continue
    if max(int(d['reqlevel'] or 0),int(d['reclevel'] or 0))<lvl: continue
    d['lore']='1' if d['lore']==d['name'] else ''
    out=[]
    for c in cols:
        x=d[c].replace('\t',' ')
        out.append('' if (x=='0' or x=='-1' and c not in ('loregroup','loreequippedgroup')) and c not in ('nodrop','size','id') else x)
    rows.append('\t'.join(out))
with gzip.GzipFile(sys.argv[2],'wb',9,mtime=0) as o:
    # the names on the first line, then one line per column: alike values sit together and pack much tighter
    o.write(('\t'.join(cols)+'\n'+'\n'.join('\t'.join(c) for c in zip(*(r.split('\t') for r in rows)))+'\n').encode())
print(len(rows))
