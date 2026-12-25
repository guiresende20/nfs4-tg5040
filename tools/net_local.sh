#!/usr/bin/env bash
# Referências da rede headless feitas com os NOSSOS dados do jogo: as do upstream (tests/headless/ref-sse) vêm de outra
# instalação e não servem para esta. Trabalha numa cópia (build/rede), sem tocar em upstream/.
# Antes: em upstream/, HEADLESS=1 bash tools/build.sh, com local.cfg.
# Uso (Git Bash): bash tools/net_local.sh gravar     grava as referências com o build do Windows
#                 bash tools/net_local.sh conferir   roda de novo e compara (determinismo, ou depois de uma mudança)
set -e
cd "$(dirname "$0")/.."; P=$PWD; W=$P/build/rede; mkdir -p "$W/tests" "$W/build/headless-sdl"
cp upstream/local.cfg "$W/"; rm -rf "$W/tools"; cp -r upstream/tools "$W/"
[ -d "$W/tests/headless" ] || cp -r upstream/tests/headless "$W/tests/"
cp upstream/build/headless-sdl/*.exe upstream/build/headless-sdl/*.dll upstream/build/headless-sdl/linked.map "$W/build/headless-sdl/"
modo=$1; shift || true
case $modo in gravar) U=--update ;; conferir) U= ;; *) sed -n 5,6p "$0"; exit 2 ;; esac
# sem roteiros na linha: os que rodam com os nossos dados
[ $# -gt 0 ] || set -- $(cat tests/roteiros.txt)
cd "$W"; exec python -I tools/headless_check.py --no-build --jobs "${JOBS:-5}" $U "$@"
