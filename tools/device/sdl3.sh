#!/usr/bin/env bash
# Compila o SDL3 do TG5040 (platform/sdl3-tg5040) e o instala no sysroot e na pasta mesa/ (testes no QEMU).
# Uso (WSL): bash tools/device/sdl3.sh
set -e
cd "$(dirname "$0")/../.."
P=$PWD; TOP=${NFS4_TG5040:-$HOME/nfs4-tg5040}; V=3.4.20
[ -f "$TOP/ok" ] || { echo "sdl3: antes, bash tools/device/env.sh"; exit 1; }
if [ ! -d "$TOP/src/SDL3-$V" ]; then
  echo "f3bb06f55bed9557227a700af2ea62e49497ebdf58037732a731a5fb3ef8581f  $P/ext/dl/SDL3-$V.tar.gz" | sha256sum -c --quiet
  mkdir -p "$TOP/src"; tar -xzf "$P/ext/dl/SDL3-$V.tar.gz" -C "$TOP/src"
fi
export NFS4_ARM64=$TOP PKG_CONFIG_LIBDIR=$TOP/sysroot/usr/lib/aarch64-linux-gnu/pkgconfig PKG_CONFIG_SYSROOT_DIR=$TOP/sysroot
cmake -S platform/sdl3-tg5040 -B "$TOP/build-sdl3" -G Ninja -DCMAKE_BUILD_TYPE=Release -DSDL_SRC="$TOP/src/SDL3-$V" \
  -DCMAKE_TOOLCHAIN_FILE="$P/upstream/cmake/linux-arm64-clang.cmake" \
  -DCMAKE_C_FLAGS="-mcpu=cortex-a53+nocrc" \
  -DCMAKE_SHARED_LINKER_FLAGS="-fuse-ld=lld -Wl,--fix-cortex-a53-843419" \
  -DCMAKE_INSTALL_PREFIX=/usr \
  -DCMAKE_INSTALL_LIBDIR=lib/aarch64-linux-gnu > "$TOP/sdl3-configure.log" 2>&1 || { tail -30 "$TOP/sdl3-configure.log"; exit 1; }
cmake --build "$TOP/build-sdl3" > "$TOP/sdl3-build.log" 2>&1 || { grep -E 'error' "$TOP/sdl3-build.log" | head -20; exit 1; }
for d in sysroot mesa; do DESTDIR="$TOP/$d" cmake --install "$TOP/build-sdl3" --strip > /dev/null; done
grep -E 'SDL_(ALSA|LIBUDEV|OPENGLES|OFFSCREEN|LINUXEV)|Video drivers|Audio drivers|  ALSA|Joystick' "$TOP/sdl3-configure.log" | head -20
bash tools/device/elfcheck.sh "$TOP/sysroot/usr/lib/aarch64-linux-gnu/libSDL3.so.0"
