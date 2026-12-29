# STATUS.md

Atualizado em 2026-12-29 (Claude Code). Upstream fixado em `80c74da`; patch `ee83d0be1dcec7fe...` (SHA-256).

## Resumo

O jogo compila para o TG5040 (ARM64, glibc 2.31, OpenGL ES 3.0, SDL 3.4.20 com backend PowerVR), há um pacote pronto em
`build/port/nfs4hs.zip`, e **com os dados reais a variante headless do portátil se comporta como a do Windows** (21 de
21 roteiros idênticos, no QEMU). **No aparelho, corre em 1280x720 a cerca de 60 quadros/s** (2026-12-29, sessão de 112 min).
O jogo original (`nfs4.exe`) ainda não foi executado.

## Em andamento

Nada em código. Segundo núcleo e farol noturno aprovados no aparelho e na `main`. O `glFinish` da tela de pausa fica como
está (decisão do usuário). `v0.1.0-beta.2` publicada em 2026-12-28 no repositório público `nfs4-tg5040` (histórico limpo):
segundo núcleo, farol e artes novas do instalador. **O instalador ainda não foi testado em um cartão real.** Branches
`antigo-*` e remoto `antigo` (privado) guardam o histórico velho: **nunca os envie ao `origin`**, que é público.

## Feito, com evidência

| Item | Evidência |
| --- | --- |
| WSL 3.0.5 com Ubuntu 26.04 (só o usuário root por enquanto) | `wsl -l -v` |
| Toolchains em `ext/`, conferidos com o SHA-256 publicado | `tools/setup.sh`; exceto o SDK da TrimUI, não conferido com hash publicado |
| Exe Windows idêntico com e sem o patch | SHA-1 `1cb0cef8f6e5131a1bfca1840f3fe3ec77513c58`; a base é `80c74da` mais as aspas no `-I` do RC, sem as quais não compila num caminho com espaços |
| Linux x86-64 (OpenGL 3.3) compila com o patch | verificações do upstream ok |
| Driver PowerVR exporta as 69 funções pedidas | `tools/driver_audit.sh`; `docs/gles.md` |
| OpenGL 3.3 = OpenGL ES 3.0 no Mesa | 55 de 55 imagens com diferença 0 (5 configurações, 11 cenas; a 11 cobre todas as combinações do shader), sem arquivos do jogo |
| Renderer ARM64 com o SDL3 do portátil, no QEMU | 10 de 10; diferença máxima de 2/255 (versões distintas do Mesa) |
| Testes unitários do upstream | 8 de 8 em Linux x86-64 e 8 de 8 em ARM64 (QEMU) |
| Backend `tg5040` registrado no SDL3 do pacote | no QEMU ele responde "cannot open /dev/fb0" |
| Lançadores e diagnóstico | `launcher_test.sh`: 12 de 12 (saíram os 6 perfis, entrou 1 teste), com PortMaster falso e os utilitários do BusyBox |
| Lógica portátil = desktop, dados reais (refeito com controles e widescreen no código) | canais M, C, R, A, F idênticos em 21 de 21 roteiros, no QEMU (`tools/device/headless_qemu.sh`) |
| O desktop é determinístico com os nossos dados | `tools/net_local.sh conferir`: 21 de 21 |
| ARM64 headless com relógio real | 1000 ticks de corrida em cerca de 17 s no QEMU, sem desenhar |
| Executável do pacote com os dados crus do CD | no QEMU, abre, passa pelos vídeos e carrega as texturas do menu; uma corrida de 40 ticks termina com código 0 (194 s, OpenGL por software emulado) |
| Imagem com dados reais, OpenGL 3.3 = ES 3.0 | 67 de 69 quadros com diferença 0; nos outros 2, um pixel difere em 1/255 desde as variantes do shader (`race_quick`, `race_snow`), Mesa x86-64, com `SDL3THRASH_OPAQUE=2` (otimizações também no modo 640x480) e a profundidade envenenada entre os quadros (`SDL3THRASH_Z_POISON=1`) |
| Controles nos menus e na corrida | com um controle virtual (`NFS4SDL_PADTEST`), GLES em Linux x86-64: menu, corrida em 16:9, pausa, Quit to Main Menu e de novo o menu, num só processo; em outros: acelerar, virar, câmera, resultados de uma corrida terminada e sair pelo menu com código 0 |
| Mapeamento | na tela Controllers: trocar um botão, Done, sair, reabrir: a troca continua. As 19 ações têm botão no padrão |
| Widescreen não muda o jogo | mesma corrida com e sem 16:9: `cars` do `--summary` idêntico em 2 corridas (8 e 9 carros); mostradores redondos, texto dentro dos quadros, tela dividida em 4:3, retrovisor igual ao do 4:3 |
| **No aparelho, 1ª versão** (2026-12-25, spruce 4.7.0, registros lidos do cartão) | jogo abre, corre e sai com código 0; som ALSA; vídeo PowerVR (`OpenGL ES 3.2 build 1.19@6345021`); 565 exato; controle `045e:028e`, L2/R2 como eixos. Corrida (modo 1024x768, desenhada em 640x480): 860 quadros em 22,6 s, 38/s. `render_test`: 10,3 quadros/s em 640x480, 4,7 em 960x720, 3,6 em 1280x720 |
| **No aparelho, 2ª versão** | widescreen em tela inteira (relato do usuário), cerca de 15 quadros/s na corrida (relato). O registro só tem menus: 8 quadros/s com 243 lotes, 120 ms fora do `present`, contra uns 50 na 1ª versão. Causa: `glMapBufferRange` por lote, confirmada na 3ª versão. Compilar os 32 shaders leva 595 ms |
| **No aparelho, 3ª versão** (perfil `widescreen`, 853x480) | menus a 54-59 quadros/s; corrida entre 36 e 57. Por lote: 108 us com um buffer cada, 422 us no ring. O limite é o driver na CPU: `vertices` 6 a 10 ms e `draw` 4 a 7 ms por quadro; `present` só 2 ms, a GPU não segura. A 4ª versão ataca isso (fila de lotes, abaixo). Nenhuma `captura_menu`: o jogo não desenhou 3D com profundidade nos menus dessa sessão |
| Fila de lotes (4ª versão): um envio de vértices por quadro, em vez de uns 270; mesma ordem de desenho | 276 de 276 quadros reais idênticos com e sem ela (`SDL3THRASH_QUEUE=0` desliga), em 6 roteiros, no PC. **No aparelho**: corrida em 853x480 a 59.8 quadros/s em média, mínimo de 57.2 por trecho de 5 s, no limite de 60 da tela; por lote 21,8 us contra 105,8. `vertices` caiu de 7,6 para 1.1 ms e `draw` de 5,7 para 2.7 |
| Otimização de CPU no build ARM64 (`build.sh` e `sdl3.sh`): `-O3`, `-flto=thin`, `-mcpu=cortex-a53+nocrc`, `--fix-cortex-a53-843419` (mantendo `-ffp-contract=off`) | `headless_qemu.sh`: 21 de 21 roteiros bit-idênticos (canais M, C, R, A, F); `unit_tests.sh tg5040`: 8/8; `render_test.sh`: 55/55 dif 0; `render_qemu.sh`: 11/11; `driver_audit.sh`: 69/69; `launcher_test.sh`: 17/17; `elfcheck.sh`: glibc ≤ 2.30; pacote `build/port/nfs4hs.zip` pronto. A 4ª versão, medida no aparelho, já foi compilada assim: o ganho dela não separa a fila destas opções |
| Resolução no jogo (Options > Graphics > Screen Size): 1280 x 720 (padrão desde 2026-12-26) ou 853 x 480 | no PC, com dados reais: instalação nova corre em 1280x720, a troca para 853x480 vale e continua ao reabrir, e as escolhas gravadas pela versão anterior são mantidas. **No aparelho** (2026-12-26): corrida em 1280x720 a 59.8 quadros/s em média em 24 trechos de 5 s (16 deles a 60 ou mais, pior 56.4, pior quadro 30.8 ms), som sem falhas |
| Leitura adiada do brilho do sol (2x2 pixels a cada 8 quadros): copiada no fim do quadro e lida no seguinte, quando o jogo a usa, para não esperar a GPU | no PC, em Kindiak Park, com o sol na tela: 96 leituras adiadas iguais às imediatas (`SDL3THRASH_LATE_READ=2` compara, `0` desliga) e 660 de 660 quadros idênticos em 3 corridas (16:9 e 4:3). **Não testado no aparelho**; antes dela, cada leitura custava 5,7 a 9,7 ms em 1280x720 e 3,2 a 4,5 em 853x480 (campo `readrect` da linha `frames:`, que é a média por quadro) |
| Vibração: os efeitos do jogo no motor do portátil, um GPIO ligado/desligado (`gpio227`), com a força no tempo ligado de cada 10 ms; `vibracao` em `controles.txt` | no PC, com um arquivo no lugar do motor: 0% em pista limpa, 4 a 47% em batida e derrapagem, e desligado ao pausar e ao sair. **Não testado no aparelho** (força, ruído, se o pino aceita a escrita) |
| Pausa ao dormir (`/tmp/sleep_helper_started` do spruce, ou o relógio que andou sem o jogo) e saída limpa com SIGTERM, antes ignorado | no PC: a corrida pausa quando a pasta aparece; TERM na corrida e no menu sai com código 0 em 0,1 s; o lançador chega ao fim. **Não testado no aparelho**; o caminho do relógio não foi exercitado |
| Contador de quadros: segurar L e apertar Select | no PC, 1280x720: aparece ao lado dos painéis, fora dos quadros do jogo; o Select não chega à corrida |
| L2 e R2 analógicos: **não feito** | o diagnóstico do aparelho só mostrou o valor cheio (32767) em cada gatilho, uma vez. O registro agora diz `triggers: 10 presses, N readings between released and full`: N > 0 no aparelho mudaria a decisão |
| Pedais no analógico direito: para cima acelera, para baixo freia, somados a L2/R2 sem mudar o mapa salvo; comandos policiais com L e depois o analógico; `analogico_direito` e `zona_morta` em `controles.txt` | no PC, controle virtual, com os bytes que a corrida recebe: 10% = 0, 25% = 48, 50% = 142, 80% ou mais = 255, e R2 por cima = 255. **Não testado no aparelho**: nenhum registro mostra ainda o curso do analógico direito; o registro agora diz `right stick: 10 pushes, N readings between...` |
| Painel TrimUI (`Options > Graphics`, também na pausa, tecla **X**; salvo em `SaveData/trimui.cfg`): anisotrópico 2x/4x, MSAA 2x/4x (próxima corrida), painéis 4:3 ou nos cantos 16:9, vibração, contador de FPS. Tudo gráfico vem **desligado**. Feito pelo Antigravity, revisado e corrigido pelo Claude Code | no PC, 1280x720: com tudo desligado, 76 de 76 quadros idênticos ao commit `4f5d226`; anisotrópico e HUD trocados no meio da corrida dão os mesmos quadros de quando já começam ligados; painel aberto, mudado e fechado com controle virtual pela pausa e pelo menu principal, arquivo salvo e relido; em 853x480, 33 de 33 quadros idênticos com tudo desligado. `render_test` 55/55, dados reais 67/69 (os 2 de um pixel já conhecidos), 69 funções, QEMU 21/21 e renderer 11/11, lançadores 16/16, testes unitários linux e tg5040, exe Windows idêntico. **Não testado no aparelho** |
| Corrigido na revisão: o painel não abria pelo menu principal (`sdlp_gfxopt_register` agora tem uma vaga por tela); fechar com B também saía de Graphics; filtro ligado na pausa não chegava às texturas já carregadas (`tex_mips_step`); textos e marcha cortados à direita no HUD 16:9 (`font_set_screen_clip`); minimapa fora do lugar ao trocar o HUD na pausa; contador de FPS sob o painel de voltas; aviso `[X] TRIMUI` sobre os botões; escolha salva perdida se o vídeo iniciasse depois do controle; MSAA recusado pelo driver impediria a corrida (agora desliga sozinho); o painel só passa por cima de `vibracao` se a força for mudada nele | os testes da linha acima; a recusa do MSAA e a ordem de início invertida **não** foram provocadas |
| Acelerador no analógico direito: a inclinação para o lado não tira mais força, e o painel escolhe SUAVE (80% do curso), NORMAL (60%, padrão) ou RAPIDO (40%) | **relatado no aparelho: acelerava fraco.** Causa: o câmbio automático do jogo só sobe de marcha com o acelerador acima de 90% (`cardyn_apply_auto_shift`), e com menos o carro fica na 1ª. No PC, largada na mesma pista: antes, analógico a 95% inclinado 45 graus = preso na 1ª; agora = R2. O registro passa a dizer `stick throttle ... whole N%`. Pacote `1433aa021455` instalado no cartão em 2026-12-26. **Correção não testada no aparelho** |
| Leitura do brilho do sol sem espera (cópia num buffer e cerca; enquanto a GPU não termina, vale o brilho anterior) | PC, pista com sol: 0 imagens diferentes no modo normal; com 4 quadros de atraso forçado (`SDL3THRASH_LATE_READ=4` e `5`), 1 de 472 muda. O Mesa lê na hora, então o ganho **só o aparelho mostra**: linhas `late read ... asked in ... read in` do registro. Se o driver travar na cópia, muda de método sozinho depois de 16 leituras. Pacote `03a69624114e`, instalado no cartão em 2026-12-26 |
| **Aparelho, versão `a3f3733`** (registro em `build/aparelho10`), 1280x720, anisotrópico 4x, HUD 16:9 | leitura do sol: de uns 9 ms para 1,4 ms cada, 1,7 quadro depois. Largada com ~490 lotes: média de 55 quadros/s (antes 51,5); corrida inteira 58,5, e outra, mais leve, 60. Acelerador no analógico: 97 a 99% do tempo no máximo. 0 falhas de som. **Aprovado pelo usuário, que dispensou a versão de dois núcleos.** Resta: 50 quadros/s nos últimos 5 s da corrida (lógica do jogo, 14 ms). O erro do lançador ao desligar o motor (o pino recusa a quebra de linha do `echo`) foi corrigido depois, com `printf`: ensaio 16 de 16, pacote `5db4723d00be` no cartão, **não testado no aparelho** |
| Aparelho, versão `d7f4ac8` (registro em `build/aparelho8`), 1280x720 | anisotrópico 4x sem MSAA: média de cerca de 57 quadros/s, 48 a 56 nos primeiros 35 s com o pelotão, depois quase sempre 60; uma queda de 10 s a 46 sem causa conhecida. Anisotrópico 2x com MSAA 2x (`on-chip yes`): cerca de 41. Leitura do sol: uns 9 ms cada |
| Aparelho, versão `4f5d226` (registro em `build/aparelho7`): motor vibra (confirmado pelo usuário), analógico direito dá valores intermediários e vai a 95%/99%, 0 falhas de som, corrida em 1280x720 com média de cerca de 58 quadros/s | a leitura adiada do sol **não** baixou o custo: ainda 7 a 9 ms por leitura |
| Português e inglês no port: painel TrimUI, mensagens dos lançadores, diagnóstico, `controls.en.txt` e `README.md` do pacote; `idioma.txt` escolhe | no PC: painel fotografado em inglês, lançadores 21 de 21, 21 de 21 roteiros no QEMU, exe Windows idêntico. **Não testado no aparelho** |
| Instalador de Windows (`tools/installer/`, um `.exe`, C# do .NET Framework): lê ISO, CD ou pasta, confere a edição, baixa o Modern Patch do autor (só menus e `nfs4.ini`; nenhum `.exe` ou `.dll` dele é gravado), instala, retoma, repara, atualiza e remove, com cópia dos saves | `testar.sh`: 46 de 46 com cartões simulados em pastas (ISO de PSX, cartão cheio, interrupção, arquivo corrompido, site fora do ar); dados iguais, byte a byte, aos de `jogo/nfs4hs`; `testar_telas.sh`: a janela percorrida em 100% e 150%, nos 2 idiomas (cancelar, voltar, retomar, atualizar, remover), 66 fotos sem texto cortado; o jogo abre com o resultado: vídeo, menus e corrida pelo menu, no PC. **Não testado num cartão real (a detecção da unidade removível e a leitura sem cache em FAT32/exFAT nunca rodaram), no aparelho, nem em outro PC** |
| Segundo núcleo: o driver de vídeo numa thread própria (`sdl_vthread.h`, `docs/gles.md`); `nucleos = 1` desliga | PC: 158 de 158 imagens idênticas com e sem ela (5 roteiros e uma corrida noturna), e mais 5 corridas (MSAA 4x, cabine, leitura do sol, e de noite e de dia em 1280x720 com anisotrópico 4x e HUD 16:9); painel TrimUI mexido em plena corrida; SIGTERM na corrida e no menu sai com código 0 em até 0,2 s; ThreadSanitizer no `render_test`: 0 avisos; rede 21 de 21 no Windows e no QEMU (esta sem desenhar); renderer ARM64 11 de 11 no QEMU. PC |
| **Aparelho, segundo núcleo (`1f7c4fe`)**, registro em `build/aparelho12`, 1280x720, anisotrópico 4x, HUD 16:9 | correndo: 321 trechos de 5 s, média no limite de 60, mínimo 55,9 (760 lotes), só 1 abaixo de 57; jogo ocupado no máximo 10,7 ms, desenho até 18 ms. As quedas que restam (44 a 57) são trechos com um `THRASH_sync` por quadro, que é o da tela de pausa (`rframe_draw_frame`): `glFinish` de uns 8 a 10 ms. Atenção: antes desta versão essa espera caía no `rest`, que não era só jogo. A corrida anterior chegou a 1069 lotes; esta, a 760 |
| **Aparelho, sessão longa (código de `1f7c4fe`)**, 112 min num só processo, registro lido pela rede (SFTPGo do spruce, só leitura) em 2026-12-29 | 1280x720: 923 trechos de 5 s, mediana 60,3 quadros/s, 15 abaixo de 57 e 5 abaixo de 50, mínimo 47,3; `rest` (jogo) p95 2,8 ms, máximo 11,8. Pior cena: dois trechos seguidos a 47-50 com cerca de 480 lotes, pista não identificada. Um quadro de 1 s na passagem do menu para a corrida (provável carregamento). 0 falhas de som, saída com código 0 |
| Farol nas pistas noturnas: sumiram os pentes escuros no chão | PC (Mesa), pistas 3 e 5 à noite, e na 3 também cabine, MSAA 4x e tela dividida: só pixels mais claros, nenhum mais escuro; de dia (pista 6), imagem igual; estado dos carros igual. **Aparelho:** o usuário diz que o farol, a princípio, está ok |
| Binários pedem glibc até 2.30 | `tools/device/elfcheck.sh` |

## Ressalvas conhecidas

- **Encerrado (2026-12-26): o carro que não aparecia no menu de seleção.** O usuário confirma que nada some mais, e as fotos do
  showroom tiradas pelo jogo no aparelho (`captura_menu_1..3.png`, verificadas em 2026-12-26) mostram o BMW Z3 3D no showroom com reflexos, faróis e piloto. Causa não isolada: nunca foi reproduzido no PC. Os menus deixaram de usar
  o descarte da profundidade e o atalho dos lotes opacos; não os religue neles sem testar no aparelho. `SDL3THRASH_CAPTURE=1` foi desligado do lançador na versão final (pode ser religado manualmente se precisar investigar de novo).
- **MSAA on-chip não foi exercitado em lugar nenhum:** o Mesa diz `on-chip no` e usa o MSAA comum. Só o registro do aparelho (`msaa: max N, on-chip yes`) e a imagem mostram se o caminho do PowerVR funciona e quanto custa.
- **Texturas ASTC:** o carregador e `tools/texpack_astc.py` compilam, mas nenhum pacote foi testado.
- Nos roteiros do controle virtual, os primeiros toques só pulam os vídeos de abertura.
- Controles: a posição física de A/B/X/Y, o tipo de L2/R2 e a zona morta só se confirmam no aparelho, com o diagnóstico.
- O `render_test` empilha umas 47 camadas por quadro e mede só o preenchimento; a corrida tem umas 4. Não use a velocidade dele
  como a do jogo: o jogo escreve uma linha `frames:` a cada 5 s em `nfs4_sdl.log` (quadros/s, `present`, `readrect`, `state`, `vertices`, `draw`, resto) e, ao abrir, uma linha `vertices:` com o custo por lote dos dois modos.
- O jogo liga o teste de alfa e a mistura em **todos** os lotes. O renderer GLES os dispensa quando textura e vértices são
  opacos (cerca de 28% dos lotes, 60% da área). Se `rest` passar de 16 ms no aparelho, o limite é a CPU, não o shader.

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
- O upstream não dá licença sobre o código derivado do jogo (`upstream/NOTICE`): o usuário avaliou e decidiu publicar (beta), sem ISO, patch nem dados do jogo.

## Dados do jogo

| Item | SHA |
| --- | --- |
| `iso/NFS.ISO` (reedição Sold Out) | SHA-1 `d53803922c7567b668fbeb4ab109864d6cd1118e` |
| `ext/dl/nfs4_modern_patch.7z` (v0.1.0, de veg.by) | SHA-256 `cb4d34ff0e8be17c4b236ac58857f89442dd9a937235e2c1bb4397fa1bd6e015` |
| `nfs4.exe` do Modern Patch (baseado na 4.50) | SHA-1 `42de6dfda4a5f86d7b83474bb4f64af8fa5e1b98` |

`jogo/nfs4hs` = `DATA` e `SAVEDATA` do CD com o Modern Patch por cima (`tools/make_game.py`). Nada foi instalado nem
executado a partir do CD.

## Próximos passos

1. **Usuário:** testar o instalador da `beta.2` em um cartão real.
2. Camada 6: abrir o original e o desktop (precisa de autorização, abre janela) e comparar as cenas de `TESTES.md`.
3. Ajustar os 4 roteiros que não rodam com os nossos dados: `options`, `career`, `career_auto`, `opt_display`.
4. Otimizar só o que a medida apontar (`docs/gles.md`, Riscos).

## Decisões

- **O controle vira teclado só fora da corrida** (`pad_tick`, em `sdl_plat.c`): os menus originais só leem teclado e mouse.
  Na corrida o jogo lê o controle direto. O gptokeyb roda sem `-c`: assim só fecha o jogo e não manda teclas.
- **L2 e R2 são os botões 10 e 11**, não o eixo Z do DirectInput; `gatilhos = eixo` em `controles.txt` volta ao original.
- **Corrida sempre em tela inteira no portátil** (pedido do usuário): modo 1280x720 no fim da lista do driver, desenhado em
  853x480 ou 1280x720, com os 15 graus a mais de visão do widescreen original. O 2D fica na faixa 4:3 central
  (`sdlv_flat`); menus (640x480) e tela dividida, em 4:3.
- **Duas resoluções, escolhidas no jogo:** a lista é a do jogo (`gfxopt_enum_modes`), gravada pela largura. `perfil.txt`
  saiu. Para o teste 1:1, o 4:3 continua por variáveis: `NFS4SDL_WIDESCREEN=0` e `SDL3THRASH_RENDER=640x480`.

- **OpenGL ES 3.0 direto, sem gl4es:** o renderer cabe em ES 3.0 com poucas mudanças.
- **SDL3 próprio no pacote:** o jogo usa `SDL_SavePNG` e pede SDL 3.4; o backend do handkit era para 3.2.10.
- **Sysroot Debian 11 com o Clang do upstream:** glibc 2.31, abaixo da 2.33 que o handkit indica, e as mesmas verificações.
- **`upstream/` fora do git, com patch exportado:** histórico limpo e reproduzível pelos dois agentes.
