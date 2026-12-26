# AGENTS.md: instruções para agentes (Claude Code, Codex)

Adaptação do [ehasis/nfs4](https://github.com/ehasis/nfs4) (Need for Speed: High Stakes recompilado em C, SDL3) para o
**TrimUI Smart Pro TG5040** (Allwinner A133P, PowerVR GE8300, 1280x720), **SpruceOS 4.7.0** e **PortMaster**. A meta é
fidelidade 1:1 ao jogo de PC.

Leia no começo: `STATUS.md` (onde paramos, próximos passos) e `TESTES.md` (o que cada mudança precisa passar). Ao mexer
no código do jogo, leia também `upstream/AGENTS.md`: as regras dele valem dentro de `upstream/`. Este arquivo é a fonte
única das regras; `CLAUDE.md` só o importa.

## Pastas

| Pasta | Conteúdo | No git |
| --- | --- | --- |
| `upstream/` | código do jogo, commit fixado em `tools/upstream.sh`, com o nosso patch | não |
| `patches/nfs4-tg5040.patch` | **a fonte da verdade** das mudanças em `upstream/` | sim |
| `platform/sdl3-tg5040/` | SDL 3.4.20 com o backend de vídeo do PowerVR | sim |
| `tools/`, `tools/device/` | scripts gerais e do portátil | sim |
| `tests/render/` | teste do renderer sem arquivos do jogo | sim |
| `port/` | lançadores e pacote do PortMaster | sim |
| `tools/installer/` | instalador de Windows (motor, janela, artes, testes) | sim |
| `docs/` | análises (`docs/gles.md`) | sim |
| `ext/`, `build/` | toolchains baixados e saídas | não |
| `iso/`, `jogo/` | arquivos comerciais do usuário | **nunca** |

## Regras

- Nada comercial (ISO, dados, `nfs4.exe`, capturas de dados) entra no git ou no pacote. `iso/` é só leitura.
- Mudança em `upstream/` só vale depois de `bash tools/upstream.sh exportar`. Antes de começar: `... conferir`.
- Mudança só do portátil fica atrás de `NFS4_GLES`. O exe Windows deve continuar **byte-idêntico** ao do commit fixado
  (SHA-1 em `STATUS.md`). Não edite arquivos gerados (`upstream/src/include/data/`).
- Não mude a simulação, a física ou a precisão para ganhar desempenho: `-ffp-contract=off`, sem `-ffast-math`.
- O que só rodou em QEMU ou no Mesa **não** está "testado no aparelho". Diga onde foi testado.
- Peça autorização antes de abrir o jogo visível, mexer na pasta do jogo, publicar ou enviar algo ao aparelho.
- Commit só quando o usuário pedir. Mensagens no formato Conventional Commits.

## Trabalho a dois (Claude Code e Codex)

- Um agente por vez em `upstream/` e no patch. Em paralelo, só em pastas diferentes, declaradas em `STATUS.md`
  ("Em andamento").
- Ao terminar: exporte o patch, rode os testes da mudança, atualize `STATUS.md` (feito, evidência, próximo passo) e tire
  sua linha de "Em andamento".

## Comandos

No Windows, os scripts do WSL rodam assim (Git Bash):
`MSYS_NO_PATHCONV=1 wsl -d Ubuntu-26.04 -u root --cd "$(pwd -W)" --exec bash <script>`

```bash
bash tools/setup.sh                       # clone novo. Git Bash: ext/ conferido, upstream/ e junção; no WSL (root): pacotes
bash tools/upstream.sh aplicar            # Git Bash: clona e aplica o patch (o setup já faz)
cd upstream && bash tools/build.sh        # Git Bash: build Windows (toolchain em ext/, ver upstream/BUILDING.md)
bash tools/driver_audit.sh                # WSL: o driver PowerVR real exporta tudo o que pedimos?
bash tools/device/env.sh                  # WSL: sysroot ARM64 (glibc 2.31) em ~/nfs4-tg5040
bash tools/device/sdl3.sh                 # WSL: SDL3 do portátil
bash tools/device/build.sh                # WSL: jogo -> build/tg5040 (FAST=1; HEADLESS=1 -> build/tg5040-headless)
bash tools/render_test.sh                 # WSL: OpenGL 3.3 x OpenGL ES 3.0
bash tools/device/render_qemu.sh          # WSL: o renderer ARM64 no QEMU (depois do anterior)
bash tools/net_local.sh gravar|conferir   # Git Bash: rede headless do Windows com os nossos dados (camada 4)
bash tools/device/headless_qemu.sh        # WSL: a mesma rede com o binário do portátil
bash tools/unit_tests.sh linux|tg5040     # WSL: testes unitários do upstream
bash tools/device/pack.sh                 # WSL: build/port/nfs4hs.zip
bash tools/device/launcher_test.sh        # WSL: ensaio dos lançadores com um PortMaster falso
python -I tools/installer/arte.py <pasta> # Git Bash: recorta as artes do instalador (só se mudarem)
bash tools/installer/build.sh [cli|telas] # Git Bash: build/instalador/ (depois do pack.sh; leva o nfs4hs.zip dentro)
bash tools/installer/testar.sh            # Git Bash: motor do instalador com cartões simulados (depois de build.sh cli)
bash tools/installer/testar_telas.sh      # Git Bash: percorre e fotografa a janela, fora da área visível
```

## Armadilhas

- A distro se chama `Ubuntu-26.04`, e os scripts do upstream procuram `Ubuntu`. Rode-os dentro do WSL, ou use
  `NFS4_WSL_DISTRO=Ubuntu-26.04` nas ferramentas Python. `LINUX=1 bash tools/build.sh` do Git Bash não a encontra.
- `upstream/ext` é uma junção para `ext/`, criada por `tools/setup.sh`.
- O caminho do projeto tem espaços: use aspas sempre.
- glibc do aparelho: teto de 2.33 (`tools/device/elfcheck.sh` reprova acima disso). O ARM64 do próprio upstream usa a
  glibc do Ubuntu 26.04 e não serve para o aparelho.
- No OpenGL ES, os atributos do contexto vêm **antes** de `SDL_CreateWindow` (`sdlv_gl_attributes`).
