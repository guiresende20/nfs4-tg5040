#!/usr/bin/env bash
# Prepara um clone novo. Baixa os toolchains fixados para ext/, confere o SHA-256 e extrai. Pode ser repetido.
#   Git Bash:  bash tools/setup.sh         ext/ (Windows), depois upstream/ com o patch e a junção upstream/ext
#   WSL:       sudo bash tools/setup.sh    os pacotes do Ubuntu 26.04
set -e
cd "$(dirname "$0")/.."
if [ "$(uname -s)" = Linux ]; then
  export DEBIAN_FRONTEND=noninteractive
  apt-get update -qq
  apt-get install -y -qq clang lld llvm gcc g++ cmake ninja-build pkg-config libsdl3-dev gdb python3 python3-pil xz-utils \
    unzip xvfb libgl1-mesa-dri libegl1 libgles2 libgl1 libasound2-dev qemu-user busybox debian-archive-keyring
  echo "setup: pacotes prontos; agora tools/device/env.sh, sdl3.sh e build.sh"; exit 0
fi
G=https://github.com
mkdir -p ext/dl
get() { # <arquivo> <sha256> <url>
  [ -f "ext/dl/$1" ] || { curl -fsSL --retry 2 -o "ext/dl/$1.parte" "$3" && mv "ext/dl/$1.parte" "ext/dl/$1"; }
  echo "$2  ext/dl/$1" | sha256sum -c --quiet && echo "ok $1"
}
pids=()
get SDL3-3.4.20.tar.gz f3bb06f55bed9557227a700af2ea62e49497ebdf58037732a731a5fb3ef8581f $G/libsdl-org/SDL/releases/download/release-3.4.20/SDL3-3.4.20.tar.gz & pids+=($!)
get SDL3-mingw.zip   5d321d3d2d499cfabad3023921e4b56bbec03558060f4e195ce626d200126442 $G/libsdl-org/SDL/releases/download/release-3.4.20/SDL3-devel-3.4.20-mingw.zip & pids+=($!)
get llvm-mingw.zip   89853ceeae5863c9e69b13576d0da910b586aff5b250a3a4c2951cd71b497158 $G/mstorsjo/llvm-mingw/releases/download/20261202/llvm-mingw-20261202-ucrt-x86_64.zip & pids+=($!)
get cmake.zip        bfe6eadb245dc8213e0d3feea316b520cb2aae92f5667ffd76059ba6b05c430c $G/Kitware/CMake/releases/download/v4.5.1/cmake-4.5.1-windows-x86_64.zip & pids+=($!)
get ninja.zip        07fc8261b42b20e71d1720b39068c2e14ffcee6396b76fb7a795fb460b78dc65 $G/ninja-build/ninja/releases/download/v1.13.2/ninja-win.zip & pids+=($!)
# o SDK da TrimUI: não conferido com um hash publicado; este é o do arquivo baixado em 2026-12-25
get tg5040-sdk.tgz   b6b615d03204e9d9bb1a91c31de0c3402434f6b8fc780743fa88a5f1da6f3c79 $G/trimui/toolchain_sdk_smartpro/releases/download/20231018/SDK_usr_tg5040_a133p.tgz & pids+=($!)
for p in "${pids[@]}"; do wait "$p"; done
python -I - <<'PY'
import os, shutil, zipfile
for z, dest, strip in (('llvm-mingw.zip', 'llvm-mingw', 1), ('cmake.zip', 'cmake', 1), ('ninja.zip', 'ninja', 0), ('SDL3-mingw.zip', 'sdl3-mingw', 0)):
    d = 'ext/' + dest
    if os.path.isdir(d):
        continue
    shutil.rmtree(d + '.tmp', ignore_errors=True)
    zipfile.ZipFile('ext/dl/' + z).extractall(d + '.tmp')
    if strip:
        os.rename(os.path.join(d + '.tmp', os.listdir(d + '.tmp')[0]), d); os.rmdir(d + '.tmp')
    else:
        os.rename(d + '.tmp', d)
    print('extraido', d)
PY
[ -d upstream ] || bash tools/upstream.sh aplicar
[ -e upstream/ext ] || powershell.exe -NoProfile -Command "New-Item -ItemType Junction -Path 'upstream\\ext' -Target '$(cygpath -w "$PWD/ext")' | Out-Null"
echo "setup: pronto"
