#!/usr/bin/env bash
# Testes unitários do upstream, que não precisam do jogo. Uso (WSL): bash tools/unit_tests.sh <linux|tg5040>
#   linux: Clang e GCC x86-64    tg5040: ARM64 com a glibc e o SDL3 do portátil, no QEMU
# Trabalha numa cópia em ~/nfs4-tg5040/unit-<alvo>; registros em build/unit/<alvo>_<teste>.log
cd "$(dirname "$0")/.."; P=$PWD; T=${1:?linux ou tg5040}; TOP=${NFS4_TG5040:-$HOME/nfs4-tg5040}; W=$TOP/unit-$T
mkdir -p "$W" "$P/build/unit"
tar -C upstream --exclude=./ext --exclude=./build --exclude=./.git -cf - . | tar -C "$W" -xf -
[ "$T" = tg5040 ] && export ARM64=1 NFS4_ARM64=$TOP
cd "$W"; rc=0
for t in cc libc ptr64 types sdl_path sdl_ini sdl_file sdl_net sdl_exc sdl_texpack; do
  if [ $t = sdl_file ] || [ $t = sdl_ini ]; then echo "$T $t: so no Windows (compara com o Win32)"; continue; fi
  if timeout 60 bash tools/test_$t.sh > "$P/build/unit/${T}_$t.log" 2>&1; then echo "$T $t: ok"
  else echo "$T $t: FALHA ($(grep -vE '^\[|^ *$' "$P/build/unit/${T}_$t.log" | tail -1 | cut -c1-160))"; rc=1; fi
done
exit $rc
