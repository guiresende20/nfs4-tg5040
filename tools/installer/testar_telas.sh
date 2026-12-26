#!/usr/bin/env bash
# Percorre a janela de verdade, fora da área visível, com cartões simulados: fotografa cada tela em 100% e 150%, nos dois idiomas,
# e acusa texto que não coube. Precisa de iso/NFS.ISO, jogo/nfs4hs e internet. Uso: bash tools/installer/testar_telas.sh
cd "$(dirname "$0")/../.."; bash tools/installer/build.sh telas > /dev/null || exit 1
T=$(mktemp -d build/instalador/telas.XXXXXX); echo "pasta: $T"; mkdir -p "$T/fotos" "$T/c/spruce" "$T/c/App/PortMaster" "$T/psx"; echo 4.7.0 > "$T/c/spruce/spruce"; echo x > "$T/c/App/PortMaster/launch.sh"; echo x > "$T/psx/SYSTEM.CNF"
W=$(cygpath -w "$PWD/$T"); build/instalador/telas.exe "$W\\fotos" "$W\\c" "$(cygpath -w "$PWD/iso/NFS.ISO")" "$W\\psx" "$(cygpath -w "$PWD/jogo/nfs4hs")"
