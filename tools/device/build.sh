#!/usr/bin/env bash
# Compila o jogo para o TG5040: ARM64, glibc 2.31, OpenGL ES 3.0 -> build/tg5040/ (nfs4_sdl, libSDL3.so.0, render_test).
# Uso (WSL): bash tools/device/build.sh   (FAST=1: só o que mudou)
#   HEADLESS=1: o modo de testes do upstream com a glibc, o SDL3 e o driver GLES do portátil -> build/tg5040-headless/
set -e
cd "$(dirname "$0")/../.."
P=$PWD; export NFS4_ARM64=${NFS4_TG5040:-$HOME/nfs4-tg5040}; TOP=$NFS4_ARM64; O=$P/build/tg5040; B=$TOP/build-game; HL=OFF
if [ -n "$HEADLESS" ]; then O=$O-headless; B=$B-headless; HL=ON; fi
L=$TOP/sysroot/usr/lib/aarch64-linux-gnu
[ -f "$L/libSDL3.so.0" ] || { echo "build: antes, tools/device/env.sh e tools/device/sdl3.sh"; exit 1; }
mkdir -p "$O"
(cd upstream && python3 -I tools/gen_re.py protos)
# -mtune só muda a ordem das instruções, não os resultados; o conserto do erro 843419 do Cortex-A53 é do linker
export CFLAGS="-mtune=cortex-a53" LDFLAGS="-Wl,--fix-cortex-a53-843419"
cmake -S upstream -B "$B" -G Ninja -DCMAKE_TOOLCHAIN_FILE="$P/upstream/cmake/linux-arm64-clang.cmake" \
  -DNFS4_GLES=ON -DNFS4_HEADLESS=$HL -DNFS4_GAME_OPT=-O2 -DNFS4_X87=OFF > "$TOP/game-configure.log" 2>&1 || { tail -20 "$TOP/game-configure.log"; exit 1; }
C=--clean-first; [ -n "$FAST" ] && C=
cmake --build "$B" $C > "$O/build.txt" 2>&1 || { grep -E 'error|FAILED' "$O/build.txt" | cut -c1-300 | head -20; exit 1; }
if grep -q 'warning:' "$O/build.txt"; then grep 'warning:' "$O/build.txt" | head; echo "build: ha avisos"; exit 1; fi
cp "$B/nfs4_sdl" "$B/linked.map" "$O/"; cp -L "$L/libSDL3.so.0" "$O/"
(cd upstream && python3 -I tools/static_noasm_check.py "$B/linked.map" && python3 -I tools/lp64_check.py && python3 -I tools/libc_check.py)
[ $HL = OFF ] || { bash tools/device/elfcheck.sh "$O/nfs4_sdl"; exit 0; }
U=upstream
CC="clang --target=aarch64-linux-gnu --sysroot=$TOP/sysroot -O2 -funsigned-char -fwrapv -fno-strict-aliasing -ffp-contract=off -mtune=cortex-a53 -DNFS4_GLES -I$U/src/include -I$U/src/include/platform -I$U/src/platform"
$CC -DSDL_GL_SwapWindow=test_swap -c $U/src/platform/sdl_video.c -o "$B/rt_video.o"
$CC "$B/rt_video.o" $U/src/platform/sdl_texpack.c tests/render/render_test.c -o "$O/render_test" -fuse-ld=lld -lSDL3 -lm -s
bash tools/device/elfcheck.sh "$O/nfs4_sdl" "$O/libSDL3.so.0" "$O/render_test"
ls -l "$O" | awk '{print $5, $9}'
