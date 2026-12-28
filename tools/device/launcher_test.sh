#!/usr/bin/env bash
# Ensaia os lançadores fora do aparelho, com um PortMaster falso e programas falsos no lugar dos ARM64: sem dados (deve
# recusar), com dados, e o diagnóstico. Uso (WSL): bash tools/device/launcher_test.sh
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
printf '#!/bin/sh\necho "RODOU em $(pwd) render=$SDL3THRASH_RENDER fxaa=$SDL3THRASH_FXAA wide=$NFS4SDL_WIDESCREEN driver=$SDL_VIDEO_DRIVER mapa=$SDL_GAMECONTROLLERCONFIG lib=$LD_LIBRARY_PATH idioma=$SDL3THRASH_LANG"\n' | tee "$G/nfs4_sdl" > "$G/render_test"
ok() { if grep -q "$2" "$3"; then echo "ok   $1"; else echo "FALHA $1"; cat "$3"; rc=1; fi; }
I=$T/roms/ports/Imgs; mkdir "$I"; echo minha > "$I/NFS4 Diagnostico.png"
bash "$T/roms/ports/NFS4 High Stakes.sh"; ok "sem dados: recusa" "MENSAGEM Faltam" "$G/log.txt"
grep -q RODOU "$G/log.txt" && { echo "FALHA abriu sem dados"; rc=1; }
# a estrutura do CD com o Modern Patch: os carros e as pistas ficam dentro de DATA
mkdir -p "$G/gamedata/DATA/TRACKS" "$G/gamedata/SAVEDATA"; touch "$G/gamedata/nfs4.ini"
bash "$T/roms/ports/NFS4 High Stakes.sh"; ok "jogo incompleto: diz o que falta" "gamedata: Data/Cars " "$G/log.txt"
mkdir "$G/gamedata/DATA/CARS"
bash "$T/roms/ports/NFS4 High Stakes.sh"; ok "corrida em tela inteira" "RODOU em $G/gamedata render=640x480 fxaa=0 wide=1 driver=tg5040 mapa=mapa-falso lib=$G/libs.aarch64" "$G/log.txt"
ok "controles: padrao" "confirmar=a voltar=b pausa=start gatilhos=1" "$G/log.txt"
ok "pedais: ligados sem a linha" "pedais=1 zona_morta=12" "$G/log.txt"
ok "nucleo: ligado sem a linha" "segundo nucleo: 1" "$G/log.txt"
ok "vibracao: padrao" "vibracao: 100 motor=nenhum" "$G/log.txt"
printf "# x\r\nconfirmar = B\r\nvoltar=a\r\ngatilhos = eixo\r\n" > "$G/controles.txt"
bash "$T/roms/ports/NFS4 High Stakes.sh"; ok "controles: trocados" "confirmar=b voltar=a pausa=start gatilhos=0" "$G/log.txt"
cp "$G/controls.en.txt" "$G/controles.txt"; echo en > "$G/idioma.txt"
sed -i 's/^confirm = a/confirm = b/; s/^dead_zone = 12/dead_zone = 20/; s/^triggers = buttons/triggers = axis/; s/^right_stick = pedals/right_stick = commands/; s/^vibration = 100/vibration = 40/; s/^cores = 2/cores = 1/' "$G/controles.txt"
bash "$T/roms/ports/NFS4 High Stakes.sh"; ok "ingles: controles" "confirmar=b voltar=b pausa=start gatilhos=0" "$G/log.txt"; ok "ingles: nucleo" "segundo nucleo: 0" "$G/log.txt"; ok "ingles: pedais" "pedais=0 zona_morta=20" "$G/log.txt"; ok "ingles: vibracao" "vibracao: 40" "$G/log.txt"; ok "ingles: idioma" "idioma=en" "$G/log.txt"
mv "$G/gamedata/DATA/CARS" "$T/carros"; bash "$T/roms/ports/NFS4 High Stakes.sh"; ok "ingles: mensagem" "MENSAGEM Game files missing" "$G/log.txt"; mv "$T/carros" "$G/gamedata/DATA/CARS"; rm "$G/idioma.txt"
bash "$T/roms/ports/NFS4 Diagnostico.sh"; ok "diagnostico" "RODOU em $G render=640x480 fxaa=0 wide= driver=tg5040" "$G/diagnostico/render.txt"
ok "diagnostico: velocidade" "render=854x480" "$G/diagnostico/velocidade_854x480.txt"; ok "diagnostico: 1280x720" "render=1280x720" "$G/diagnostico/velocidade_1280x720.txt"; ok "diagnostico: sistema" "== entrada" "$G/diagnostico/sistema.txt"
cmp -s "$G/cover.png" "$I/NFS4 High Stakes.png" && grep -q minha "$I/NFS4 Diagnostico.png" && echo "ok   capa: copia e respeita a existente" || { echo "FALHA capa"; rc=1; }
rm "$I"/*; bash "$T/roms/ports/NFS4 Diagnostico.sh"; [ -s "$I/NFS4 High Stakes.png" ] && [ -s "$I/NFS4 Diagnostico.png" ] && echo "ok   capa: pelo diagnostico" || { echo "FALHA capa diagnostico"; rc=1; }
L=$G/gamedata; rm -f "$L"/nfs4_sdl*.log; for i in 1 2 3 4 5; do echo "vez $i" > "$L/nfs4_sdl.log"; bash "$T/roms/ports/NFS4 High Stakes.sh"; done
[ "$(cat "$L/nfs4_sdl_1.log" "$L/nfs4_sdl_2.log" "$L/nfs4_sdl_3.log" | tr '\n' ,)" = "vez 5,vez 4,vez 3," ] && echo "ok   registros anteriores guardados" || { echo "FALHA registros"; ls "$L"; rc=1; }
# o spruce encerra um port com TERM na sessão inteira: o lançador espera o jogo e chega ao fim
printf '#!/bin/bash\ntrap "echo JOGO SAIU; exit 0" TERM\nfor i in 1 2 3 4 5 6 7 8 9; do sleep 0.3; done\n' > "$G/nfs4_sdl"
setsid bash "$T/roms/ports/NFS4 High Stakes.sh" & s=$!; sleep 1; kill -TERM -$s 2>/dev/null; wait $s
ok "encerrar: o jogo sai" "JOGO SAIU" "$G/log.txt"; ok "encerrar: o lancador termina" "saida 0" "$G/log.txt"
exit $rc
