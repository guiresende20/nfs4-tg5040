# TESTES.md: protocolo de fidelidade 1:1

Três versões são comparadas:

- **O**: o original de PC, `nfs4.exe` 4.50 com o Modern Patch, no Windows;
- **D**: a recompilação desktop (`upstream/build/sdl/nfs4_sdl.exe`);
- **P**: a versão do portátil, `build/tg5040/nfs4_sdl`.

O elo O-D em ponto flutuante já existe no upstream: `tests/headless/ref` veio do build i686, que o projeto declara provado
igual ao original, e o build x87 é comparado com ela. D usa SSE e tem a sua referência, `ref-sse`. Nós provamos **P = D** com exatidão
na lógica e com tolerância na imagem, e conferimos **D = O** e **P = O** no que se vê e ouve.

## Preparação (quando a ISO chegar)

1. Instalar o jogo da ISO numa pasta própria (`jogo/`, fora do git), na versão 4.50 com o Modern Patch. **A ISO sozinha
   não basta**, mas o Modern Patch já traz o `nfs4.exe` 4.50. Sem instalador: `DATA` e `SAVEDATA` do CD mais o patch, com
   `python -I tools/make_game.py <cd> <patch> jogo/nfs4hs`.
2. Anotar em `STATUS.md` o SHA-1 da ISO, do `nfs4.exe` e do pacote do patch. O, D e P usam **os mesmos dados**.
3. `upstream/local.cfg` com `game_dir`; no WSL, `python3 -I tools/linux_game.py`.
4. Partidas idênticas: `SaveData` do instantâneo `upstream/tests/headless/savedata`.

**Perfil de fidelidade**, obrigatório em D e P (os padrões do upstream melhoram a imagem, logo não são 1:1):
`SDL3THRASH_RENDER=640x480 SDL3THRASH_FXAA=0 SDL3THRASH_MSAA=0 SDL3THRASH_ANISOTROPY=0 SDL3THRASH_SMOOTH_IMAGES=0`,
sem texture packs. Além disso, escolher **640x480 nas opções do jogo** em O, D e P: `SDL3THRASH_RENDER` muda só o tamanho
do desenho, não o modo do jogo. O original roda sem melhorias do driver ou do wrapper.

## Camadas

| # | O que prova | Como | Aprova | Precisa do jogo |
| --- | --- | --- | --- | --- |
| 0 | o desktop não mudou | SHA-1 do exe Windows com e sem o patch | idêntico | não |
| 1 | base do sistema | `tools/unit_tests.sh linux` e `tg5040`; `elfcheck.sh` | tudo ok | não |
| 2 | renderer GL = GLES | `tools/render_test.sh`; `tools/device/render_qemu.sh` | até 0,1% dos pixels com diferença > 2/255 | não |
| 3 | driver real | `NFS4 Diagnostico` no aparelho, imagens x `build/render/aparelho/gl` | até 1% com diferença > 8/255 (provisório) | não |
| 4 | lógica P = D | rede headless, canais M, C, R, A, F | **idêntico**, sem tolerância | sim |
| 5 | imagem P = D | corridas com relógio determinístico e `--shot` | até 1% com diferença > 8/255 (provisório) | sim |
| 6 | O = D = P para o jogador | roteiro abaixo | sem diferença perceptível não explicada | sim |
| 7 | tempo, som, entrada | medidas abaixo | limites abaixo | sim |

Os limites provisórios viram definitivos após a primeira medida no aparelho. Afrouxar um limite exige explicar a causa
em `STATUS.md`.

### Camada 4: lógica

```bash
bash tools/net_local.sh gravar <roteiros>           # Git Bash: referências de D com os nossos dados
bash tools/net_local.sh conferir <roteiros>         # Git Bash: D de novo (determinismo, ou depois de uma mudança)
bash tools/device/headless_qemu.sh --jobs 6 <roteiros>   # WSL: P contra as referências de D
```

As referências do upstream não servem para a nossa cópia do jogo (`STATUS.md`, Ressalvas).

Para P: `HEADLESS=1 bash tools/device/build.sh` gera o mesmo modo de testes com a glibc e o SDL3 do portátil. Depois do QEMU, repetir no aparelho: o QEMU não mostra erros de
ordem de memória entre threads.

### Camada 5: imagem P = D

O build headless com `--driver builtin` desenha de verdade sobre o relógio determinístico. O mesmo comando em D e P:

```bash
python -I tools/headless_run.py --det --driver builtin -- --race --track Uk --node 300 --camera near --auto \
    --ticks 1200 --shot 700:build/a.png --shot 1000:build/b.png --summary build/r.json --exit
python3 -I ../tools/render_compare.py <D> <P> --tol 8 --max-pct 1 --diff <pasta>
```

Matriz mínima: Uk, Snowy, Hills e Hometown; dia, `--night`, `--weather`; cabine e `chase`; `--split`; `--pursuit classic`.
Os `--summary` devem ser idênticos.

### Camada 6: contra o original

O original não tem relógio determinístico: comparam-se cenas paradas e a mesma gravação, não quadros soltos.

| Cena | O que comparar |
| --- | --- |
| telas do menu, opções, garagem, escolha de carro | captura 640x480: textos, posições, cores |
| grade de largada, carro parado, cada câmera | captura: carro, céu, neblina, painel, retrovisor |
| o mesmo `replay.rp4` aberto em O, D e P | trajetória, voltas, batidas, câmeras; tempo final |
| corrida manual de 2 voltas, mesmo carro e pista | direção, IA, polícia, danos, tempos por volta |
| carreira: comprar, consertar, correr, salvar, reabrir | dinheiro, danos, saves trocados entre O, D e P |
| vídeos, música, motor, sirenes, rádio da polícia | presença, sincronia, volume |

Imagens de O x D: alinhar a 640x480 e usar `render_compare.py --tol 16 --diff`. Diferenças de pontilhado de 16 bits e do
filtro da placa são esperadas em O. Registre-as com captura e causa.

### Camada 7: tempo, som, entrada

- **Tempo de jogo:** 60 s no cronômetro do jogo contra relógio externo: diferença até 0,5% em O, D e P.
- **Quadros em P:** média, 1% piores e duração, em 853x480 e em 1280x720, em Hills com 7 oponentes, noite e chuva. Meta
  inicial: média de 30 ou mais, sem queda abaixo de 25. A simulação não pode desacelerar quando o quadro cai.
- **Som:** 10 min sem falhas; em D x P, o canal A da camada 4 é idêntico.
- **Entrada:** todos os botões e analógicos do diagnóstico; navegar no menu, acelerar, frear, marcha, câmera, pausa,
  sair, remapear em Options > Controllers e reabrir. Sem o aparelho: `NFS4SDL_PADTEST=<arquivo>`, com linhas
  `<ms> <botão do SDL> <0|1>`, cria um controle virtual (só na versão GLES).
- **Widescreen:** a mesma corrida com `NFS4SDL_WIDESCREEN` 0 e 1 dá o mesmo `cars` no `--summary`; HUD sem deformar, espelho,
  pausa, carregamento e tela dividida conferidos por captura.
- **Resistência em P:** 30 min de corrida, dormir e acordar, memória livre no início e no fim, temperatura.

## Registro

Uma pasta por rodada em `build/testes/<data>-<versão>/`: SHA-1 dos executáveis, SHA-256 do patch, perfil, comando,
capturas e JSON. Em `STATUS.md` entra o resumo, com **onde** rodou: Mesa, QEMU ou aparelho.

## O que rodar por tipo de mudança

| Mudança | Camadas |
| --- | --- |
| `sdl_video.c`, `glcore.h`, shaders | 0, 2, 3 e 5 |
| outros arquivos de `upstream/src/platform` | 0, 1 e 4 |
| código do jogo (evitar) | 0, 1, 4 com `--build x87`, 5 e 6 |
| `platform/sdl3-tg5040`, toolchain | 1, 2 e 3 |
| `port/` | `pack.sh`, `launcher_test.sh`, abrir no aparelho |
