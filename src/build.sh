#!/bin/bash
# needs: apt install mono-devel. Build against the 4.8 API libraries, or it can crash on Windows.
cd "$(dirname "$0")"
A=/usr/lib/mono/4.8-api
RES="-resource:gear.dat.gz,gear.dat.gz -resource:luck.tsv,luck.tsv -resource:aug-slots.tsv,aug-slots.tsv -resource:item-aug-slots.tsv,item-aug-slots.tsv -resource:convertible-augs.tsv,convertible-augs.tsv -resource:velium-augs.tsv,velium-augs.tsv -resource:primary-augs.tsv,primary-augs.tsv -resource:fof-augs.tsv,fof-augs.tsv -resource:evolving-items.tsv,evolving-items.tsv -resource:evolving-steps.tsv,evolving-steps.tsv -resource:fof-weapon-augs.tsv,fof-weapon-augs.tsv -resource:all-gear.tsv.gz,all-gear.tsv.gz -resource:all-augs.tsv.gz,all-augs.tsv.gz -resource:more-augs.tsv.gz,more-augs.tsv.gz -resource:trophies.tsv,trophies.tsv -resource:details.tsv.gz,details.tsv.gz"
for f in art/*.png art/*.jpg art/*.txt art/*.ico; do RES="$RES -resource:$f,$(basename $f)"; done
mcs -target:winexe -nostdlib -noconfig -optimize+ -win32icon:art/app.ico -out:EQGearAdvisor.exe $RES -r:$A/mscorlib.dll -r:$A/System.dll -r:$A/System.Core.dll -r:$A/System.Windows.Forms.dll -r:$A/System.Drawing.dll -r:$A/System.IO.Compression.dll app.cs icons.cs skin.cs map.cs win.cs scoring.cs special-augs.cs fit.cs evolving.cs fulldata.cs aas.cs achievements.cs itemupdate.cs targets.cs picker.cs trophies.cs appupdate.cs itemcard.cs
