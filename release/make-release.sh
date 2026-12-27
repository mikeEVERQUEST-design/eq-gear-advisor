#!/bin/bash
# Usage: UPDATE_KEY=<update-key.pem> PRIVATE_NAMES=<private-names.txt> release/make-release.sh <version, e.g. 1.2> <output folder>
# Builds src/ and writes EQGearAdvisor-<version>.zip (what the in-app updater downloads, signed), the installer
# EQGearAdvisor-Setup-<version>.exe and notes.md. The updater finds releases by that zip name.
# The key and the list of names that must never ship (one per line) stay outside this repository.
# Needs: mono-devel, zip, openssl, nsis.
set -euo pipefail
V=$1; OUT=$(mkdir -p "$2" && cd "$2" && pwd); ROOT=$(cd "$(dirname "$0")/.." && pwd)
[ -r "${UPDATE_KEY:-}" ] || { echo "UPDATE_KEY must point to the signing key" >&2; exit 1; }
[ -s "${PRIVATE_NAMES:-}" ] || { echo "PRIVATE_NAMES must point to the list of private names" >&2; exit 1; }
grep -q "AssemblyVersion(\"$V.0.0\")" "$ROOT/src/app.cs" || { echo "app.cs is not version $V" >&2; exit 1; }
T=$(mktemp -d); trap 'rm -rf "$T"' EXIT
cp -r "$ROOT/src" "$T/src"; B="$T/src"
# guild logos are private: there is no permission to share them
rm -f "$B"/art/guild_*.png "$B/EQGearAdvisor.exe"
bash "$B/build.sh"
R="$T/rel/EQGearAdvisor-$V"; mkdir -p "$R"
cp "$B/EQGearAdvisor.exe" "$B/Cinzel-font-license.txt" "$R/"
sed 's/\r*$/\r/' "$ROOT/MANUAL.md" > "$R/README.txt"; sed 's/\r*$/\r/' "$ROOT/CHANGELOG.md" > "$R/CHANGELOG.txt"
sed -i 's/ Undivided Faith also gets its logo\.//' "$R/README.txt" "$R/CHANGELOG.txt"
if grep -aq guild_undivided "$R/EQGearAdvisor.exe"; then echo "guild logo still inside" >&2; exit 1; fi
while IFS= read -r w || [ -n "$w" ]; do
  [ -n "$w" ] || continue
  if { cat "$R"/*.txt; strings -a "$R"/*.exe; strings -a -el "$R"/*.exe; } | grep -iF -- "$w"; then echo "private name inside: $w" >&2; exit 1; fi
done < "$PRIVATE_NAMES"
# sign the files the updater installs; without update.sig the app refuses the download
{ echo "EQGearAdvisor $V"; for f in EQGearAdvisor.exe README.txt CHANGELOG.txt; do echo "$f $(sha256sum "$R/$f" | cut -d' ' -f1)"; done; } > "$T/signed"
openssl dgst -sha256 -sign "$UPDATE_KEY" -out "$R/update.sig" "$T/signed"
rm -f "$OUT/EQGearAdvisor-$V.zip"; (cd "$T/rel" && zip -qr "$OUT/EQGearAdvisor-$V.zip" "EQGearAdvisor-$V")
makensis -V2 -DVERSION="$V" -DSRC="$R" -DICON="$B/art/app.ico" -DOUTFILE="$OUT/EQGearAdvisor-Setup-$V.exe" "$ROOT/release/installer.nsi"
awk -v h="## Version $V" '{sub(/\r$/,"")} $0==h{p=1;next} /^## Version /{p=0} p && NF' "$R/CHANGELOG.txt" > "$OUT/notes.md"
echo "Version $V ready"; sha256sum "$OUT/EQGearAdvisor-$V.zip" "$OUT/EQGearAdvisor-Setup-$V.exe"
