#!/usr/bin/env bash
# O código do jogo (upstream/, fora do git deste projeto) fixado num commit, mais o nosso patch.
#   bash tools/upstream.sh aplicar    clona em upstream/ (se faltar), no commit fixado, e aplica patches/nfs4-tg5040.patch
#   bash tools/upstream.sh exportar   grava as mudanças de upstream/ no patch (faça isso antes de terminar a sessão)
#   bash tools/upstream.sh conferir   diz se upstream/ e o patch são iguais
set -e
cd "$(dirname "$0")/.."
REPO=https://github.com/ehasis/nfs4.git; REV=80c74da; PATCH=$PWD/patches/nfs4-tg5040.patch
diffp() { git -C upstream add -AN . && git -C upstream -c core.autocrlf=false diff --no-color --no-ext-diff --full-index $REV; }
case $1 in
  aplicar)
    [ -d upstream ] || git clone -q $REPO upstream
    [ -z "$(git -C upstream status --porcelain)" ] || { echo "upstream/ tem mudancas: exporte ou descarte antes"; exit 1; }
    git -C upstream checkout -q -B tg5040-gles $REV
    git -C upstream apply --whitespace=nowarn "$PATCH"; echo "aplicado sobre $REV" ;;
  exportar) mkdir -p patches; diffp > "$PATCH.novo"; mv "$PATCH.novo" "$PATCH"; echo "patch: $(grep -c '^diff ' "$PATCH") arquivos" ;;
  conferir) diffp | cmp -s - "$PATCH" && echo "patch em dia" || { echo "upstream/ difere do patch: bash tools/upstream.sh exportar"; exit 1; } ;;
  *) sed -n 2,6p "$0"; exit 2 ;;
esac
