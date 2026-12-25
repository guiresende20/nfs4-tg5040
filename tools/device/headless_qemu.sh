#!/usr/bin/env bash
# Camada 4 do TESTES.md: a rede headless do upstream com o binário do portátil, no QEMU, contra as referências
# do Windows com os nossos dados (tools/net_local.sh gravar); sem elas, contra as do upstream (outra instalação).
# Antes: HEADLESS=1 bash tools/device/build.sh; python3 -I tools/linux_game.py (em upstream/, com local.cfg).
# Uso (WSL): bash tools/device/headless_qemu.sh [opções e roteiros do headless_check.py; sem nada, tests/roteiros.txt]
set -e
cd "$(dirname "$0")/../.."
export NFS4_ARM64=${NFS4_TG5040:-$HOME/nfs4-tg5040}
[ -d ~/nfs4hs ] || { echo "headless_qemu: falta ~/nfs4hs: python3 -I tools/linux_game.py em upstream/"; exit 1; }
# uma cópia dos testes no ext4: o upstream procura o exe em build/linux-arm64-headless-sdl da própria árvore
W=$NFS4_ARM64/rede; O=$W/build/linux-arm64-headless-sdl; mkdir -p "$O"
rm -rf "$W/tools" "$W/tests"; cp -r upstream/tools "$W/"; mkdir -p "$W/tests"; cp -r upstream/tests/headless "$W/tests/"
if [ -d build/rede/tests/headless/ref-sse ]; then rm -rf "$W/tests/headless/ref-sse"; cp -r build/rede/tests/headless/ref-sse "$W/tests/headless/"; echo "referencias: build/rede"; fi
cp build/tg5040-headless/{nfs4_sdl,linked.map,libSDL3.so.0} "$O/"
# sem argumentos: os roteiros que rodam com os nossos dados
[ $# -gt 0 ] || set -- --jobs 6 $(cat tests/roteiros.txt)
cd "$W"; exec python3 -I tools/headless_check.py --no-build --build linux-arm64 "$@"
