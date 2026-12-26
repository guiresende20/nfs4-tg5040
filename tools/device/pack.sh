#!/usr/bin/env bash
# Monta build/port/nfs4hs.zip para o PortMaster. Recusa qualquer arquivo que não esteja na lista (nada do jogo entra).
# Uso (WSL): bash tools/device/pack.sh   (depois de tools/device/build.sh)
set -e
cd "$(dirname "$0")/../.."; O=build/port; S=$O/stage; T=build/tg5040
bash tools/device/elfcheck.sh $T/nfs4_sdl $T/libSDL3.so.0 $T/render_test
for f in port/*.sh; do bash -n "$f"; done
rm -rf $S; mkdir -p $S/nfs4hs/libs.aarch64 $S/nfs4hs/licenses $S/nfs4hs/gamedata
cp port/*.sh $S/
cp port/nfs4hs/{port.json,LEIAME.md,README.md,controles.txt,controls.en.txt,cover.png,capa_diagnostico.png} $S/nfs4hs/; cp port/nfs4hs/gamedata/COPIE_O_JOGO_AQUI.txt $S/nfs4hs/gamedata/
cp $T/nfs4_sdl $T/render_test $S/nfs4hs/; cp $T/libSDL3.so.0 $S/nfs4hs/libs.aarch64/
cp upstream/LICENSE $S/nfs4hs/licenses/nfs4-LICENSE.txt; cp upstream/NOTICE $S/nfs4hs/licenses/nfs4-NOTICE.txt
cp platform/sdl3-tg5040/LICENSE.handkit $S/nfs4hs/licenses/handkit-LICENSE.txt
tar -xzOf ext/dl/SDL3-3.4.20.tar.gz SDL3-3.4.20/LICENSE.txt > $S/nfs4hs/licenses/SDL3-LICENSE.txt
python3 -I - "$S" "$O/nfs4hs.zip" <<'PY'
import json, os, sys, zipfile
s, z = sys.argv[1:]
json.load(open(s + '/nfs4hs/port.json', encoding='utf-8'))
ok = {'.sh', '.json', '.md', '.txt', '.png', '.0', ''}
with zipfile.ZipFile(z, 'w', zipfile.ZIP_DEFLATED) as out:
    for d, ds, fs in os.walk(s):
        ds.sort()
        for f in sorted(fs):
            p = os.path.join(d, f); n = os.path.relpath(p, s)
            assert os.path.splitext(f)[1] in ok and '\r' not in (open(p, encoding='utf-8').read() if f.endswith('.sh') else ''), n
            i = zipfile.ZipInfo(n, (2026, 1, 1, 0, 0, 0)); i.compress_type = zipfile.ZIP_DEFLATED
            i.external_attr = (0o755 if f.endswith('.sh') or '.' not in f else 0o644) << 16
            out.writestr(i, open(p, 'rb').read()); print(n)
PY
sha256sum $O/nfs4hs.zip
