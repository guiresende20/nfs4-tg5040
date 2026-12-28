# OpenGL 3.3 para OpenGL ES 3.0 no PowerVR GE8300

## Conclusão

Viável, com um patch pequeno. O driver de vídeo do upstream (`src/platform/sdl_video.c`) concentra todo o OpenGL do jogo
e usa quase só o que existe em ES 3.0. Não é preciso gl4es nem reescrever o renderer.

## O driver do aparelho

Lido do SDK oficial da TrimUI (`SDK_usr_tg5040_a133p.tgz`, release 20231018), com `tools/driver_audit.sh`:

- `OpenGL ES 3.2 build 1.11@5516664`, `PowerVR Rogue GE8300`, GLSL ES 3.20;
- as 66 funções que o nosso driver pede são exportadas por `libGLESv2.so`;
- EGL sem sistema de janelas (`libpvrNULL_WSEGL.so`): a janela nativa é `0`;
- citadas nas bibliotecas: anisotropia, `EXT_texture_format_BGRA8888`, `EXT_multisampled_render_to_texture`. Não aparece
  S3TC: os texture packs em BC1/BC3/BC7 não servem ali.

São strings do SDK de 2023. A versão que o SpruceOS 4.7.0 usa sai do `NFS4 Diagnostico`.

## O que mudou (tudo atrás de `NFS4_GLES`)

| OpenGL 3.3 | OpenGL ES 3.0 |
| --- | --- |
| contexto core 3.3 pedido em `THRASH_init` | contexto ES 3.0 pedido antes de criar a janela |
| `#version 330 core` | `#version 300 es`, com `precision highp` (float, int, sampler2D) |
| `glClearDepth` | `glClearDepthf` |
| upload `GL_BGRA` em `GL_RGBA8` | upload `GL_RGBA` e troca de R e B por `GL_TEXTURE_SWIZZLE_*` |
| `g_stex` (também é alvo de desenho) | pixels montados em RGBA na CPU, sem swizzle |
| `glReadPixels` em 565 e BGRA | leitura em RGBA8; 565 convertido com arredondamento |
| `GL_TEXTURE_LOD_BIAS` no sampler | parâmetro de bias de `texture()` |
| superfície comum | superfície **linear** pedida explicitamente |

O último item foi achado pelos testes: o EGL entregava uma superfície sRGB, e o ES converte sozinho nesse caso. A imagem
saía lavada (95,156,208 virava 164,205,233).

Fora do GLES, o patch corrige: `-I` com espaços no compilador de recursos, `build.sh` que abortava sem `local.cfg`, e o
link explícito de `pthread` e `dl`, que a glibc anterior à 2.34 exige.

## O segundo núcleo (`sdl_vthread.h`)

O jogo não chama mais o driver: grava as chamadas (com cópia dos vértices e das texturas) num buffer, e uma thread própria,
dona do contexto OpenGL e de todo o estado do driver, as executa, com a troca de quadro. O driver em si não mudou. São dois
buffers: o jogo fica no máximo um quadro à frente (até um quadro a mais entre o comando e a tela). O que devolve algo (criar
textura, trocar de modo, ler pixels) espera a thread. `nucleos = 1` em `controles.txt` (`SDL3THRASH_THREAD=0`) desliga e volta
às chamadas diretas. O registro ganha a linha `two cores:`, com o tempo ocupado e à espera de cada lado; com ela, o `rest` da
linha `frames:` é o driver esperando o jogo.

## O farol nas pistas noturnas

O farol é uma segunda passada, somada, sobre os mesmos triângulos do chão, com x, y e z iguais e outro `rhw`. No Direct3D a
profundidade é só o z; aqui ela passa por `z*w/w`, arredonda diferente e reprovava pixels em pentes escuros. O renderer
OpenGL 3.3 do upstream tem o mesmo defeito. Correção: `glPolygonOffset` só na luz somada que não grava profundidade.
`SDL3THRASH_LIGHTZ` é a força (1 é o padrão, 0 desliga).

## Riscos que só o aparelho responde

- **Desempenho.** Cada troca de estado gera um lote com `glBufferData` no mesmo VBO, e o GE8300 é uma GPU por ladrilhos.
  Medir com o diagnóstico antes de otimizar. Candidatos: anel de VBOs com `glMapBufferRange`; `glInvalidateFramebuffer`
  na profundidade; variantes do shader sem `discard`, que atrapalha a remoção de superfícies ocultas.
- **`glReadPixels` por quadro.** O brilho do sol lê 2x2 pixels a cada 8 quadros e pode travar a fila da GPU.
- **CPU.** Quatro Cortex-A53, com a simulação em uma thread. Sem medida ainda.
- **Precisão e filtros** do PowerVR diferem do Mesa: comparar com tolerância (`TESTES.md`, camada 3).
