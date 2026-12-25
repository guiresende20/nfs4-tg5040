#!/usr/bin/env bash
# Ensaia os lançadores fora do aparelho, com um PortMaster falso e programas falsos no lugar dos ARM64: sem dados (deve
# recusar), com dados, nos quatro perfis, e o diagnóstico. Uso (WSL): bash tools/device/launcher_test.sh
cd "$(dirname "$0")/../.."; Z=$PWD/build/port/nfs4hs.zip; T=$(mktemp -d); rc=0
trap 'rm -rf "$T"' EXIT
mkdir -p "$T/x/PortMaster" "$T/roms/ports"
cat > "$T/x/PortMaster/control.txt" <<EOC
directory="${T#/}/roms"; CFW_NAME=spruce; ESUDO=""; GPTOKEYB=true
get_controls() { sdl_controllerconfig="mapa-falso"; }
pm_message() { echo "MENSAGEM \$1"; }
EOC
python3 -I -c 'import sys,zipfile; zipfile.ZipFile(sys.argv[1]).extractall(sys.argv[2])' "$Z" "$T/roms/ports"
# os utilitários do BusyBox no lugar dos do Ubuntu, como num firmware de portátil
command -v busybox >/dev/null || { echo "launcher_test: falta o busybox (apt install busybox)"; exit 1; }
mkdir "$T/bb"; for c in find head tr cut grep date sleep uname cat; do ln -s "$(command -v busybox)" "$T/bb/$c"; done; PATH=$T/bb:$PATH
G=$T/roms/ports/nfs4hs; export XDG_DATA_HOME=$T/x HOME=$T
printf '#!/bin/sh\necho "RODOU em $(pwd) render=$SDL3THRASH_RENDER fxaa=$SDL3THRASH_FXAA wide=$NFS4SDL_WIDESCREEN driver=$SDL_VIDEO_DRIVER mapa=$SDL_GAMECONTROLLERCONFIG lib=$LD_LIBRARY_PATH"\n' | tee "$G/nfs4_sdl" > "$G/render_test"
ok() { if grep -q "$2" "$3"; then echo "ok   $1"; else echo "FALHA $1"; cat "$3"; rc=1; fi; }
bash "$T/roms/ports/NFS4 High Stakes.sh"; ok "sem dados: recusa" "MENSAGEM Faltam" "$G/log.txt"
grep -q RODOU "$G/log.txt" && { echo "FALHA abriu sem dados"; rc=1; }
# a estrutura do CD com o Modern Patch: os carros e as pistas ficam dentro de DATA
mkdir -p "$G/gamedata/DATA/TRACKS" "$G/gamedata/SAVEDATA"; touch "$G/gamedata/nfs4.ini"
bash "$T/roms/ports/NFS4 High Stakes.sh"; ok "jogo incompleto: diz o que falta" "gamedata: Data/Cars " "$G/log.txt"
mkdir "$G/gamedata/DATA/CARS"
for p in "fidelidade 640x480 fxaa=0 wide=0" "nitido 960x720 fxaa=0 wide=0" "melhorado 960x720 fxaa=1 wide=0" "widescreen auto fxaa=0 wide=1"; do set -- $p; printf '%s\r\n' $1 > "$G/perfil.txt"
  bash "$T/roms/ports/NFS4 High Stakes.sh"; ok "perfil $1" "RODOU em $G/gamedata render=${2#auto} $3 $4 driver=tg5040 mapa=mapa-falso lib=$G/libs.aarch64" "$G/log.txt"; done
ok "controles: padrao" "confirmar=a voltar=b pausa=start gatilhos=1" "$G/log.txt"
printf "# x\r\nconfirmar = B\r\nvoltar=a\r\ngatilhos = eixo\r\n" > "$G/controles.txt"
bash "$T/roms/ports/NFS4 High Stakes.sh"; ok "controles: trocados" "confirmar=b voltar=a pausa=start gatilhos=0" "$G/log.txt"
bash "$T/roms/ports/NFS4 Diagnostico.sh"; ok "diagnostico" "RODOU em $G render=640x480 fxaa=0 wide= driver=tg5040" "$G/diagnostico/render.txt"
ok "diagnostico: velocidade" "render=960x720 fxaa=1" "$G/diagnostico/velocidade_960x720_fxaa.txt"; ok "diagnostico: 1280x720" "render=1280x720" "$G/diagnostico/velocidade_1280x720.txt"; ok "diagnostico: sistema" "== entrada" "$G/diagnostico/sistema.txt"
exit $rc
