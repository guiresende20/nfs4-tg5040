#!/usr/bin/env bash
# O render_test do portátil (ARM64, OpenGL ES 3.0, SDL3 do TG5040) no QEMU, com o Mesa do Debian 11, comparado com o
# OpenGL 3.3 x86-64 (build/render/fidelidade/gl, de tools/render_test.sh). Uso (WSL): bash tools/device/render_qemu.sh
cd "$(dirname "$0")/../.."; TOP=${NFS4_TG5040:-$HOME/nfs4-tg5040}; O=build/render/tg5040-qemu
rm -rf $O; mkdir -p $O
export LIBGL_ALWAYS_SOFTWARE=1 GALLIUM_DRIVER=${GALLIUM_DRIVER:-llvmpipe} SDL_VIDEO_DRIVER=offscreen SDL_AUDIO_DRIVER=dummy EGL_LOG_LEVEL=fatal
export SDL3THRASH_RENDER=640x480 SDL3THRASH_FXAA=0 SDL3THRASH_MSAA=0 SDL3THRASH_ANISOTROPY=0 SDL3THRASH_SMOOTH_IMAGES=0
timeout 100 "$TOP/qemu" build/tg5040/render_test $O/gles > $O/log.txt 2>&1; echo "render_test (qemu): saida $?"
grep -E "ERROR|GL: |565|falhas|driver de video" $O/log.txt | head
python3 -I tools/render_compare.py build/render/fidelidade/gl $O/gles --diff $O/diff --json $O/resultado.json
