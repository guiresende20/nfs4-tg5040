# STATUS.md

Atualizado em 2026-12-25 (Claude Code). Upstream fixado em `80c74da`; patch `d5509b280db57f6a...` (SHA-256).

## Resumo

O jogo compila para o TG5040 (ARM64, glibc 2.31, OpenGL ES 3.0, SDL 3.4.20 com backend PowerVR), há um pacote pronto em
`build/port/nfs4hs.zip`, e **com os dados reais a variante headless do portátil se comporta como a do Windows** (21 de
21 roteiros idênticos, no QEMU). **Nada foi testado no aparelho.** O jogo original (`nfs4.exe`) ainda não foi executado.

## Em andamento

(ninguém)

## Feito, com evidência

| Item | Evidência |
| --- | --- |
| WSL 3.0.5 com Ubuntu 26.04 (só o usuário root por enquanto) | `wsl -l -v` |
| Toolchains em `ext/`, conferidos com o SHA-256 publicado | `tools/setup.sh`; exceto o SDK da TrimUI, não conferido com hash publicado |
| Exe Windows idêntico com e sem o patch | SHA-1 `1cb0cef8f6e5131a1bfca1840f3fe3ec77513c58`; a base é `80c74da` mais as aspas no `-I` do RC, sem as quais não compila num caminho com espaços |
| Linux x86-64 (OpenGL 3.3) compila com o patch | verificações do upstream ok |
| Driver PowerVR exporta as 66 funções pedidas | `tools/driver_audit.sh`; `docs/gles.md` |
| OpenGL 3.3 = OpenGL ES 3.0 no Mesa | 50 de 50 imagens com diferença 0 (5 configurações, incluindo 1280x720), sem arquivos do jogo |
| Renderer ARM64 com o SDL3 do portátil, no QEMU | 10 de 10; diferença máxima de 2/255 (versões distintas do Mesa) |
| Testes unitários do upstream | 8 de 8 em Linux x86-64 e 8 de 8 em ARM64 (QEMU) |
| Backend `tg5040` registrado no SDL3 do pacote | no QEMU ele responde "cannot open /dev/fb0" |
| Lançadores e diagnóstico | `launcher_test.sh`: 12 de 12, com PortMaster falso e os utilitários do BusyBox |
| Lógica portátil = desktop, dados reais (refeito com controles e widescreen no código) | canais M, C, R, A, F idênticos em 21 de 21 roteiros, no QEMU (`tools/device/headless_qemu.sh`) |
| O desktop é determinístico com os nossos dados | `tools/net_local.sh conferir`: 21 de 21 |
| ARM64 headless com relógio real | 1000 ticks de corrida em cerca de 17 s no QEMU, sem desenhar |
| Executável do pacote com os dados crus do CD | no QEMU, abre, passa pelos vídeos e carrega as texturas do menu; uma corrida de 40 ticks termina com código 0 (194 s, OpenGL por software emulado) |
| Imagem com dados reais, OpenGL 3.3 = ES 3.0 | 69 de 69 quadros com diferença 0 (`race_quick`, `race_snow`), Mesa x86-64; refeito depois dos controles e do widescreen |
| Controles nos menus e na corrida | com um controle virtual (`NFS4SDL_PADTEST`), GLES em Linux x86-64: menu, corrida em 16:9, pausa, Quit to Main Menu e de novo o menu, num só processo; em outros: acelerar, virar, câmera, resultados de uma corrida terminada e sair pelo menu com código 0 |
| Mapeamento | na tela Controllers: trocar um botão, Done, sair, reabrir: a troca continua. As 19 ações têm botão no padrão |
| Widescreen não muda o jogo | mesma corrida com e sem 16:9: `cars` do `--summary` idêntico em 2 corridas (8 e 9 carros); mostradores redondos, texto dentro dos quadros, tela dividida em 4:3, retrovisor igual ao do 4:3 |
| Binários pedem glibc até 2.30 | `tools/device/elfcheck.sh` |

## Ressalvas conhecidas

- Nos roteiros do controle virtual, os primeiros toques só pulam os vídeos de abertura.
- Controles: a posição física de A/B/X/Y, o tipo de L2/R2 e a zona morta só se confirmam no aparelho, com o diagnóstico.
- O perfil `widescreen` desenha 3 vezes os pixels do `fidelidade` e 1,33 vez os do `nitido`: medir antes de recomendá-lo.

- O backend PowerVR (`tg5040_video.c`) nunca abriu uma tela: no QEMU não há framebuffer. O handkit, de onde ele vem, foi testado no
  TrimUI Brick Pro (mesmo chip); Smart Pro e spruce constam lá só como "esperado".
- `sdl_file` no Windows falha **com e sem o patch**, e o número varia por rodada (40 a 44 de 5065). A maioria é de busca
  com curingas, e o padrão aponta para nomes curtos 8.3 do NTFS (hipótese não confirmada).
- O handkit compila o SDL sem udev; o nosso tem udev, e os lançadores o desligam para o controle
  (`SDL_JOYSTICK_DISABLE_UDEV=1`). Se o controle não aparecer, comece por aí.
- A conferência com GCC no Windows não rodou (falta `ext/gcc-x86_64`); o GCC foi coberto só nos testes unitários do Linux.
- As referências do upstream (`ref-sse` e `ref`) **não batem com a nossa instalação**: 0 de 25, também no exe Windows, em SSE
  e x87. Causa não identificada; a hipótese é outra cópia ou configuração do jogo. Pista: `options` para
  ao sair de Gráficos (linha 44) e `opt_display`, em `Z_BUFFER`. Usamos referências próprias, em
  `build/rede`. Consequência: o elo com o original pelo x87 não foi reproduzido aqui; resta a camada 6.
- 4 dos 25 roteiros param no meio com os nossos dados, no mesmo ponto no Windows e no portátil. Não foram comparados.
- Placa Intel x Mesa, ambos em OpenGL 3.3: os menus diferem em 5 a 6% dos pixels (até 74/255); a corrida, quase nada. É do
  driver, não do patch. Espere algo parecido no PowerVR.
- No QEMU, o binário ARM64 desenhou só os primeiros 14 e 15 quadros capturados em 7 min (OpenGL por software emulado); os
  da corrida ficaram dentro do limite. Não diz nada sobre a velocidade no aparelho.
- `car_screens` falhou 1 vez (1 tick de atraso num menu) com a CPU saturada por outro teste; sem carga, 6 de 6. Rode a rede
  com a máquina livre.
- No QEMU, o jogo ignorou o SIGTERM. Conferir no aparelho se Start + Select fecha.
- Sem os dados, o jogo ARM64 no QEMU aborta com violação de acesso e código 0. O lançador confere os dados antes de abrir.
- O upstream não dá licença sobre o código derivado do jogo (`upstream/NOTICE`): não publicar o pacote sem avaliar isso.

## Dados do jogo

| Item | SHA |
| --- | --- |
| `iso/NFS.ISO` (reedição Sold Out) | SHA-1 `d53803922c7567b668fbeb4ab109864d6cd1118e` |
| `ext/dl/nfs4_modern_patch.7z` (v0.1.0, de veg.by) | SHA-256 `cb4d34ff0e8be17c4b236ac58857f89442dd9a937235e2c1bb4397fa1bd6e015` |
| `nfs4.exe` do Modern Patch (baseado na 4.50) | SHA-1 `42de6dfda4a5f86d7b83474bb4f64af8fa5e1b98` |

`jogo/nfs4hs` = `DATA` e `SAVEDATA` do CD com o Modern Patch por cima (`tools/make_game.py`). Nada foi instalado nem
executado a partir do CD.

## Próximos passos

1. **Usuário:** levar `build/port/nfs4hs.zip` ao portátil, rodar **NFS4 Diagnostico** e trazer `nfs4hs/diagnostico/`.
2. **Usuário:** copiar o conteúdo de `jogo/nfs4hs` (530 MB) para `nfs4hs/gamedata/`, abrir **NFS4 High Stakes** e trazer
   `nfs4hs/log.txt` e `gamedata/nfs4_sdl.log`. Medir os quadros no perfil `fidelidade`.
3. Camada 6: abrir o original e o desktop (precisa de autorização, abre janela) e comparar as cenas de `TESTES.md`.
4. Ajustar os 4 roteiros que não rodam com os nossos dados: `options`, `career`, `career_auto`, `opt_display`.
5. Otimizar só o que a medida apontar (`docs/gles.md`, Riscos).

## Decisões

- **O controle vira teclado só fora da corrida** (`pad_tick`, em `sdl_plat.c`): os menus originais só leem teclado e mouse.
  Na corrida o jogo lê o controle direto. O gptokeyb roda sem `-c`: assim só fecha o jogo e não manda teclas.
- **L2 e R2 são os botões 10 e 11**, não o eixo Z do DirectInput; `gatilhos = eixo` em `controles.txt` volta ao original.
- **Widescreen só na corrida e opcional** (perfil `widescreen`): modo 1280x720 no fim da lista do driver, com os 15 graus a mais
  de visão do widescreen original. O 2D é desenhado na faixa 4:3 central (`sdlv_flat`). Menus e tela dividida ficam em 4:3.

- **OpenGL ES 3.0 direto, sem gl4es:** o renderer cabe em ES 3.0 com poucas mudanças.
- **SDL3 próprio no pacote:** o jogo usa `SDL_SavePNG` e pede SDL 3.4; o backend do handkit era para 3.2.10.
- **Sysroot Debian 11 com o Clang do upstream:** glibc 2.31, abaixo da 2.33 que o handkit indica, e as mesmas verificações.
- **`upstream/` fora do git, com patch exportado:** histórico limpo e reproduzível pelos dois agentes.
- **Perfil `fidelidade` (640x480) como padrão:** é o 1:1 e o mais leve; os outros ficam em `perfil.txt`.
