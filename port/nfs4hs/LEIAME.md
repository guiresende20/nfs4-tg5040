# Need for Speed: High Stakes (recompilado) no TrimUI Smart Pro

Experimental: compilado e testado em emulação (QEMU); **ainda não testado no aparelho**.

1. Extraia o zip em `Roms/PORTS` do cartão (ou instale pelo PortMaster, autoinstall).
2. Rode primeiro **NFS4 Diagnostico**. Ele não precisa do jogo: mostra telas de teste, toca um tom e registra os botões
   por 12 segundos. O resultado fica em `nfs4hs/diagnostico/`.
3. Copie sua instalação do jogo (PC, 4.50 com o Modern Patch) para `nfs4hs/gamedata/`. Ela pode ser montada sem instalar:
   as pastas `DATA` e `SAVEDATA` do CD, com o conteúdo do Modern Patch por cima.
4. Abra **NFS4 High Stakes**. O registro fica em `nfs4hs/log.txt` e em `gamedata/nfs4_sdl.log`.

`perfil.txt` escolhe a imagem: `fidelidade` (640x480, sem melhorias), `nitido` (960x720) ou `melhorado` (960x720 com
FXAA e filtro). A tela mostra o jogo em 4:3, 960x720 no centro.

Sair à força: Start + Select.
