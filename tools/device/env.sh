#!/usr/bin/env bash
# Ambiente do TG5040 no WSL, em ~/nfs4-tg5040 (NFS4_TG5040 muda a pasta). Mesmo formato da pasta de
# upstream/tools/linux/arm64_env.sh, para que cmake/linux-arm64-clang.cmake e os testes do upstream a usem com NFS4_ARM64:
#   sysroot/  Debian 11 arm64 (glibc 2.31, ALSA); o SDL3 do portátil entra aqui (tools/device/sdl3.sh)
#   mesa/     o mesmo Debian 11 com o Mesa arm64, só para rodar os testes no QEMU
#   qemu      roda um programa ARM64 com as bibliotecas de mesa/
#   sdk/      SDK oficial da TrimUI (o driver PowerVR real, só para inspeção)
# Uso: bash tools/device/env.sh   (FORCE=1 refaz sysroot/ e mesa/)
set -e
[ "$(uname -s)" = Linux ] || { echo "env: rode no WSL"; exit 1; }
cd "$(dirname "$0")/../.."
P=$PWD; TOP=${NFS4_TG5040:-$HOME/nfs4-tg5040}; KEY=/usr/share/keyrings/debian-archive-keyring.gpg
mkdir -p "$TOP"
command -v qemu-aarch64 >/dev/null && [ -f $KEY ] || { echo "env: sudo apt-get install -y qemu-user debian-archive-keyring"; exit 1; }
if [ -n "$FORCE" ]; then rm -rf "$TOP/sysroot" "$TOP/mesa" "$TOP/ok"; fi
fetch() { # <pasta> <pacotes...>
  local dest=$TOP/$1 apt=$TOP/apt-$1 d; shift
  [ -f "$dest/.completo" ] && return 0
  rm -rf "$dest" "$apt"
  mkdir -p "$apt/state/lists/partial" "$apt/cache/archives/partial" "$apt/etc/preferences.d" "$apt/etc/apt.conf.d" "$dest"
  : > "$apt/status"
  echo "deb [arch=arm64 signed-by=$KEY] ${DEBIAN_MIRROR:-http://deb.debian.org/debian} bullseye main" > "$apt/etc/sources.list"
  cat > "$apt/apt.conf" <<EOC
APT::Architecture "arm64";
APT::Architectures { "arm64"; };
APT::Install-Recommends "false";
Acquire::Languages "none";
Dir::State "$apt/state";
Dir::State::status "$apt/status";
Dir::Cache "$apt/cache";
Dir::Etc "$apt/etc";
Dir::Etc::sourcelist "$apt/etc/sources.list";
Dir::Etc::sourceparts "-";
Debug::NoLocking "true";
EOC
  APT_CONFIG=$apt/apt.conf apt-get -qq update
  APT_CONFIG=$apt/apt.conf apt-get -qq -y --download-only -o APT::Sandbox::User="$(id -un)" install "$@" > "$apt/log" 2>&1 || { tail "$apt/log"; exit 1; }
  for d in bin lib sbin lib64; do mkdir -p "$dest/usr/$d"; ln -sfn "usr/$d" "$dest/$d"; done
  for d in "$apt"/cache/archives/*.deb; do
    case $(basename "$d") in base-files_*) continue ;; esac
    dpkg-deb --fsys-tarfile "$d" | tar -x -C "$dest" --keep-directory-symlink --no-same-owner
  done
  find "$dest" -type l -lname '/*' | while read -r l; do
    ln -sfn "$(realpath -m --relative-to="$(dirname "$l")" "$dest$(readlink "$l")")" "$l"
  done
  rm -rf "$apt"; touch "$dest/.completo"
}
fetch sysroot libc6-dev libgcc-10-dev libasound2-dev libudev-dev & a=$!
fetch mesa libc6 libgcc-s1 libasound2 libegl1 libgles2 libegl-mesa0 libgl1-mesa-dri & b=$!
wait $a; wait $b
if [ ! -f "$TOP/sdk/.ok" ]; then
  T=$P/ext/dl/tg5040-sdk.tgz
  echo "b6b615d03204e9d9bb1a91c31de0c3402434f6b8fc780743fa88a5f1da6f3c79  $T" | sha256sum -c --quiet
  mkdir -p "$TOP/sdk"; tar -xzf "$T" -C "$TOP/sdk" --no-same-owner; touch "$TOP/sdk/.ok"
fi
cat > "$TOP/qemu" <<EOC
#!/bin/sh
exec qemu-aarch64 -L "$TOP/mesa" "\$@"
EOC
chmod +x "$TOP/qemu"; touch "$TOP/ok"
echo "env: $TOP pronto (glibc $(ls "$TOP"/sysroot/usr/lib/aarch64-linux-gnu/libc-*.so | grep -oE '2\.[0-9]+'))"
