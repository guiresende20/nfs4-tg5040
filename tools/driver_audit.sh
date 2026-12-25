#!/usr/bin/env bash
# Confere, sem o aparelho, se o driver PowerVR do SDK oficial do TG5040 exporta cada função que o driver de vídeo pede
# (glcore.h com NFS4_GLES), e mostra versões, extensões e a glibc que as bibliotecas pedem. Uso (WSL): bash tools/driver_audit.sh
set -e
cd "$(dirname "$0")/.."
L=${TG5040_SDK:-$HOME/nfs4-tg5040/sdk}/usr/lib
nm=$(command -v llvm-nm)
$nm -D --defined-only "$L/libGLESv2.so" | awk '{print $3}' | sort -u > /tmp/gles.sym
clang -E -dM -DNFS4_GLES upstream/src/platform/glcore.h > /dev/null
printf '#define NFS4_GLES\n#include "glcore.h"\n#define X(r,n,a) @n@\nGLCORE_FUNCS(X)\n' \
  | clang -E -P -xc -Iupstream/src/platform -DAPIENTRY= - | grep -oE '@ ?gl[A-Za-z0-9]+ ?@' | tr -d '@ ' | sort -u > /tmp/want.sym
echo "funcoes pedidas: $(wc -l < /tmp/want.sym)"
miss=$(comm -23 /tmp/want.sym /tmp/gles.sym)
[ -z "$miss" ] && echo "todas exportadas por libGLESv2.so" || { echo "FALTAM: $miss"; exit 1; }
echo "== versao do driver"; strings -a "$L/libGLESv2.so" "$L/libsrv_um.so" "$L/libEGL.so" "$L/libIMGegl.so" | grep -E '^OpenGL ES|build [0-9]|@[0-9]{6}|Rogue|GE8300|^1\.[0-9]+@' | sort -u | head -20
echo "== extensoes de interesse"; strings -a "$L/libGLESv2.so" | grep -oE 'GL_(EXT_texture_format_BGRA8888|EXT_texture_filter_anisotropic|EXT_read_format_bgra|APPLE_texture_format_BGRA8888|IMG_[a-z_0-9A-Z]+|EXT_texture_compression_s3tc|KHR_texture_compression_astc_ldr|EXT_multisampled_render_to_texture|EXT_discard_framebuffer|OES_depth24|KHR_debug|EXT_disjoint_timer_query)\b' | sort -u
echo "== maior GLIBC pedida pelas bibliotecas do SDK"
find "$L" -maxdepth 1 -name '*.so*' -type f -print0 | xargs -0 -n40 llvm-readelf -V 2>/dev/null | grep -oE 'GLIBC_2\.[0-9]+' | sort -Vu | tail -3
echo "== limites da SDL2 da TrimUI (backend de video)"; strings -a "$L"/libSDL2-2.0.so.0.2600.1 | grep -iE 'mali|pvr|fbdev|/dev/fb|TRIMUI' | head
