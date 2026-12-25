# STATUS.md

Atualizado em 2026-12-25 (Claude Code). Upstream fixado em `80c74da`; patch `f25dd80b24ae35e0...` (SHA-256).

## Resumo

O jogo compila para o TG5040 (ARM64, glibc 2.31, OpenGL ES 3.0, SDL 3.4.20 com backend PowerVR) e há um pacote pronto em
`build/port/nfs4hs.zip`. **Nada foi testado no aparelho, e o jogo nunca foi aberto com dados**: faltam o hardware na
bancada e o jogo instalado.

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
| Lançadores e diagnóstico | `launcher_test.sh`: 7 de 7, com PortMaster falso |
| Binários pedem glibc até 2.30 | `tools/device/elfcheck.sh` |

## Ressalvas conhecidas

- O backend PowerVR (`tg5040_video.c`) nunca abriu uma tela: no QEMU não há framebuffer. O handkit, de onde ele vem, foi testado no
  TrimUI Brick Pro (mesmo chip); Smart Pro e spruce constam lá só como "esperado".
- `sdl_file` no Windows falha **com e sem o patch**, e o número varia por rodada (40 a 44 de 5065). A maioria é de busca
  com curingas, e o padrão aponta para nomes curtos 8.3 do NTFS (hipótese não confirmada).
- O handkit compila o SDL sem udev; o nosso tem udev, e os lançadores o desligam para o controle
  (`SDL_JOYSTICK_DISABLE_UDEV=1`). Se o controle não aparecer, comece por aí.
- A conferência com GCC no Windows não rodou (falta `ext/gcc-x86_64`); o GCC foi coberto só nos testes unitários do Linux.
- Sem os dados, o jogo ARM64 no QEMU aborta com violação de acesso e código 0. O lançador confere os dados antes de abrir.
- O upstream não dá licença sobre o código derivado do jogo (`upstream/NOTICE`): não publicar o pacote sem avaliar isso.

## Próximos passos

1. **Usuário:** copiar `build/port/nfs4hs.zip` para o portátil, rodar **NFS4 Diagnostico** e trazer `nfs4hs/diagnostico/`.
   Não precisa da ISO, e responde ao maior risco (vídeo, som, controles, velocidade).
2. **Usuário:** pôr a ISO em `iso/` e instalar o jogo 4.50 com o Modern Patch (`TESTES.md`, Preparação).
3. Camada 4 no desktop (`headless_check.py`, também `--build x87`); depois ligar `build/tg5040-headless` à rede no QEMU.
4. Abrir o jogo no aparelho no perfil `fidelidade` e medir os quadros.
5. Otimizar só o que a medida apontar (`docs/gles.md`, Riscos) e ajustar os controles.

## Decisões

- **OpenGL ES 3.0 direto, sem gl4es:** o renderer cabe em ES 3.0 com poucas mudanças.
- **SDL3 próprio no pacote:** o jogo usa `SDL_SavePNG` e pede SDL 3.4; o backend do handkit era para 3.2.10.
- **Sysroot Debian 11 com o Clang do upstream:** glibc 2.31, abaixo da 2.33 que o handkit indica, e as mesmas verificações.
- **`upstream/` fora do git, com patch exportado:** histórico limpo e reproduzível pelos dois agentes.
- **Perfil `fidelidade` (640x480) como padrão:** é o 1:1 e o mais leve; os outros ficam em `perfil.txt`.
