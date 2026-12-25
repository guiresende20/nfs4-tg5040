#!/usr/bin/env bash
# Portão de compatibilidade: cada ELF deve ser ARM64, pedir glibc até 2.33 e só depender de bibliotecas esperadas.
# Uso: bash tools/device/elfcheck.sh <arquivo...>
rc=0
for f in "$@"; do
  llvm-readelf -h "$f" | grep -q AArch64 || { echo "FALHA $f: nao e ARM64"; rc=1; }
  v=$(llvm-readelf -V "$f" | grep -oE 'GLIBC_2\.[0-9]+' | sort -Vu | tail -1)
  need=$(llvm-readelf -d "$f" | grep NEEDED | grep -oE '\[[^]]+\]' | tr -d '[]' | tr '\n' ' ')
  [ "$(printf '%s\nGLIBC_2.33\n' "$v" | sort -V | tail -1)" = GLIBC_2.33 ] || { echo "FALHA $f: pede $v"; rc=1; }
  for n in $need; do case $n in libc.so.6|libm.so.6|libdl.so.2|libpthread.so.0|librt.so.1|ld-linux-aarch64.so.1|libSDL3.so.0) ;;
    *) echo "FALHA $f: depende de $n"; rc=1 ;; esac; done
  echo "$(basename "$f"): maior $v; depende de: $need"
done
exit $rc
