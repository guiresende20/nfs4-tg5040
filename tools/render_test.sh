#!/usr/bin/env bash
# Teste do renderer sem arquivos do jogo: tests/render/render_test.c em OpenGL 3.3 e em OpenGL ES 3.0 no Mesa (llvmpipe),
# em 5 configurações (a "aparelho", 1280x720 em tela cheia, é a referência das imagens do portátil), comparando as imagens. Uso (WSL): bash tools/render_test.sh   -> build/render/
set -e
cd "$(dirname "$0")/.."
U=upstream; O=build/render; mkdir -p $O
CF="-O2 -funsigned-char -fwrapv -fno-strict-aliasing -ffp-contract=off -I$U/src/include -I$U/src/include/platform -I$U/src/platform $(pkg-config --cflags sdl3)"
one() { # <gl|gles> <definição>
  clang $CF $2 -DSDL_GL_SwapWindow=test_swap -c $U/src/platform/sdl_video.c -o $O/video_$1.o
  clang $CF $2 $O/video_$1.o $U/src/platform/sdl_texpack.c tests/render/render_test.c -o $O/render_test_$1 $(pkg-config --libs sdl3) -lm
}
one gl "" & a=$!; one gles -DNFS4_GLES & b=$!; wait $a; wait $b
export LIBGL_ALWAYS_SOFTWARE=1 SDL_VIDEO_DRIVER=x11 SDL_AUDIO_DRIVER=dummy LP_NUM_THREADS=1
run() { # <configuração> <variáveis...>
  local n=$1 api; shift
  for api in gl gles; do
    rm -rf $O/$n/$api; mkdir -p $O/$n
    env "$@" timeout 50 xvfb-run -a -s "-screen 0 1280x720x24" $O/render_test_$api $O/$n/$api > $O/$n/$api.log 2>&1 \
      || { echo "$n/$api: saida $?"; grep -E 'ERROR' $O/$n/$api.log | head -5; }
  done
  python3 -I tools/render_compare.py $O/$n/gl $O/$n/gles --diff $O/$n/diff --json $O/$n/resultado.json > $O/$n/resumo.txt && local rc=0 || local rc=1
  { echo "== $n"; cat $O/$n/resumo.txt; } ; return $rc
}
F="SDL3THRASH_FXAA=0 SDL3THRASH_MSAA=0 SDL3THRASH_ANISOTROPY=0 SDL3THRASH_SMOOTH_IMAGES=0"
rc=0; pids=()
run fidelidade SDL3THRASH_RENDER=640x480 $F & pids+=($!)
run aparelho RENDER_TEST_FULLSCREEN=1 SDL3THRASH_RENDER=640x480 $F & pids+=($!)
run nativo SDL3THRASH_RENDER=960x720 $F & pids+=($!)
run padrao SDL3THRASH_RENDER=960x720 & pids+=($!)
run msaa4 SDL3THRASH_RENDER=960x720 SDL3THRASH_MSAA=4 SDL3THRASH_FXAA=0 & pids+=($!)
for p in ${pids[@]}; do wait $p || rc=1; done
grep -h "GL: " $O/fidelidade/*.log
[ $rc = 0 ] && echo "render_test: tudo certo" || echo "render_test: ha diferencas"
exit $rc
