#!/usr/bin/env bash
# Compila o instalador (Git Bash no Windows, com o csc do .NET Framework). Antes: bash tools/device/pack.sh (WSL).
# Uso: bash tools/installer/build.sh        -> build/instalador/Instalar NFS4 no TrimUI.exe
#      bash tools/installer/build.sh cli    -> build/instalador/cli.exe (testes)
set -e
cd "$(dirname "$0")/../.."; O=build/instalador; I=tools/installer; mkdir -p $O
CSC=/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe
[ -f build/port/nfs4hs.zip ] || { echo "falta build/port/nfs4hs.zip: bash tools/device/pack.sh"; exit 1; }
R=(-nologo -utf8output -codepage:65001 -optimize+ -platform:anycpu -r:System.IO.Compression.dll -r:System.dll -r:System.Core.dll
   "-res:build\\port\\nfs4hs.zip,nfs4hs.zip" "-res:tools\\installer\\edicao_testada.txt,edicao_testada.txt" "-res:tools\\installer\\patch_indice.txt,patch_indice.txt")
M=('tools\installer\Base.cs' 'tools\installer\Origem.cs' 'tools\installer\Patch.cs' 'tools\installer\Cartao.cs')
export MSYS_NO_PATHCONV=1
if [ "$1" = cli ]; then "$CSC" "${R[@]}" -target:exe "-out:build\\instalador\\cli.exe" "${M[@]}" 'tools\installer\Linha.cs'; exit; fi
for a in $I/arte/*.png $I/arte/*.jpg; do [ -f "$a" ] && R+=("-res:tools\\installer\\arte\\$(basename "$a"),$(basename "$a")"); done
ALVO='Instalar NFS4 no TrimUI.exe'; T=-target:winexe
[ "$1" = telas ] && { ALVO=telas.exe; T=-target:exe; R+=(-define:TESTE); }      # fotografa as telas (testar_telas.sh)
"$CSC" "${R[@]}" $T -win32icon:'tools\installer\arte\icone.ico' -win32manifest:'tools\installer\app.manifest' \
  -r:System.Drawing.dll -r:System.Windows.Forms.dll "-out:build\\instalador\\$ALVO" "${M[@]}" 'tools\installer\Janela.cs'
sha256sum "$O/$ALVO"
