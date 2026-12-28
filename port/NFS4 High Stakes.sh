#!/bin/bash
# Need for Speed: High Stakes (recompilado) - TrimUI Smart Pro TG5040, SpruceOS 4.7.0, PortMaster
XDG_DATA_HOME=${XDG_DATA_HOME:-$HOME/.local/share}
if [ -d "/opt/system/Tools/PortMaster/" ]; then controlfolder="/opt/system/Tools/PortMaster"
elif [ -d "/opt/tools/PortMaster/" ]; then controlfolder="/opt/tools/PortMaster"
elif [ -d "$XDG_DATA_HOME/PortMaster/" ]; then controlfolder="$XDG_DATA_HOME/PortMaster"
else controlfolder="/roms/ports/PortMaster"; fi
source "$controlfolder/control.txt"
[ -f "${controlfolder}/mod_${CFW_NAME}.txt" ] && source "${controlfolder}/mod_${CFW_NAME}.txt"
get_controls

GAMEDIR="/$directory/ports/nfs4hs"
DATA="$GAMEDIR/gamedata"
cd "$GAMEDIR" || exit 1
# idioma do painel e das mensagens: pt (sem o arquivo) ou en; o instalador grava
IDIOMA=pt; grep -qi "^en" idioma.txt 2>/dev/null && IDIOMA=en
export SDL3THRASH_LANG=$IDIOMA
exec > "$GAMEDIR/log.txt" 2>&1
echo "$(date) CFW=$CFW_NAME PLATFORM=$PLATFORM"

# capas para a lista do Spruce (Roms/ports/Imgs); uma imagem que já exista fica como está
I="$(cd "$(dirname "$0")" && pwd)/Imgs"
if [ -d "$I" ]; then
  [ -e "$I/NFS4 High Stakes.png" ] || cp "$GAMEDIR/cover.png" "$I/NFS4 High Stakes.png"
  [ -e "$I/NFS4 Diagnostico.png" ] || cp "$GAMEDIR/capa_diagnostico.png" "$I/NFS4 Diagnostico.png"
fi

# O cartão (FAT/exFAT) não diferencia maiúsculas; em ext4 os nomes podem variar, por isso a busca com -iname
falta=""
# (só -maxdepth e -iname, que o find do BusyBox também tem)
acha() { find "$1" -maxdepth 1 -iname "$2" 2>/dev/null | head -n 1; }
for f in Data SaveData nfs4.ini; do [ -n "$(acha "$DATA" "$f")" ] || falta="$falta $f"; done
dados=$(acha "$DATA" Data)
for f in Cars Tracks; do [ -n "$dados" ] && [ -n "$(acha "$dados" "$f")" ] || falta="$falta Data/$f"; done
if [ -n "$falta" ]; then
  echo "Faltam arquivos do jogo em $DATA:$falta (veja LEIAME.md)"
  type pm_message >/dev/null 2>&1 && if [ $IDIOMA = en ]; then pm_message "Game files missing in nfs4hs/gamedata:$falta"
  else pm_message "Faltam arquivos do jogo em nfs4hs/gamedata:$falta"; fi
  sleep 4; exit 1
fi

export LD_LIBRARY_PATH="$GAMEDIR/libs.aarch64:$LD_LIBRARY_PATH"
export SDL_GAMECONTROLLERCONFIG="$sdl_controllerconfig"
# o PortMaster ou o firmware podem apontar o SDL2 para outro driver; o nosso SDL3 tem o seu
unset SDL_VIDEODRIVER
export SDL_VIDEO_DRIVER=tg5040
# sem udev, como o SDL do handkit, testado no mesmo chip: a detecção do controle não depende do udevd do firmware
export SDL_JOYSTICK_DISABLE_UDEV=1

# controles.txt: botões dos menus e gatilhos (as ações da corrida se trocam no próprio jogo, em Options > Controllers)
# (cada opção tem o nome em português e em inglês)
opcao() { grep -iE "^ *($1) *=" "$GAMEDIR/controles.txt" 2>/dev/null | head -n 1 | cut -d= -f2 | tr -d ' \r\n' | tr 'A-Z' 'a-z'; }
v=$(opcao "confirmar|confirm"); export NFS4SDL_PADCONFIRM="${v:-a}"
v=$(opcao "voltar|back");    export NFS4SDL_PADBACK="${v:-b}"
v=$(opcao "pausa|pause");     export NFS4SDL_PADPAUSE="${v:-start}"
case "$(opcao "gatilhos|triggers")" in eixo|axis) export NFS4SDL_PADTRIGGERS=0 ;; *) export NFS4SDL_PADTRIGGERS=1 ;; esac
echo "controles: confirmar=$NFS4SDL_PADCONFIRM voltar=$NFS4SDL_PADBACK pausa=$NFS4SDL_PADPAUSE gatilhos=$NFS4SDL_PADTRIGGERS"
# acelerar e frear no analógico direito; sem a linha no controles.txt (instalação antiga), fica ligado
case "$(opcao "analogico_direito|right_stick")" in comandos|commands) export NFS4SDL_PADPEDALS=0 ;; *) export NFS4SDL_PADPEDALS=1 ;; esac
v=$(opcao "zona_morta|dead_zone"); case "$v" in ''|*[!0-9]*) v=12 ;; esac
export NFS4SDL_PADPEDALDEAD="$v"
echo "analogico direito: pedais=$NFS4SDL_PADPEDALS zona_morta=$v"

# o desenho num segundo núcleo; sem a linha no controles.txt (instalação antiga), fica ligado
case "$(opcao "nucleos|cores")" in 1) export SDL3THRASH_THREAD=0 ;; *) export SDL3THRASH_THREAD=1 ;; esac
echo "segundo nucleo: $SDL3THRASH_THREAD"

# vibração: o motor é um pino do aparelho, não do controle. controles.txt: vibracao = 0 a 100
MOTOR=/sys/class/gpio/gpio227/value
v=$(opcao "vibracao|vibration"); case "$v" in ''|*[!0-9]*) v=100 ;; esac
export NFS4SDL_RUMBLEGAIN="$v"
if [ -w "$MOTOR" ]; then export NFS4SDL_MOTOR="$MOTOR"; else MOTOR=""; export NFS4SDL_RUMBLE=0; fi
echo "vibracao: $v motor=${MOTOR:-nenhum}"
# o spruce cria esta pasta logo antes de dormir: a corrida pausa
export NFS4SDL_SLEEPFLAG=/tmp/sleep_helper_started

# corrida em tela inteira. A resolução dela, 1280x720 (padrão) ou 853x480, se escolhe no jogo, em Options > Graphics; aqui vai a
# menor (em 16:9 a altura manda) e a dos menus
export NFS4SDL_WIDESCREEN=1 SDL3THRASH_RENDER=640x480
export SDL3THRASH_MSAA=0 SDL3THRASH_FXAA=0 SDL3THRASH_ANISOTROPY=0 SDL3THRASH_SMOOTH_IMAGES=0

$ESUDO chmod +x "$GAMEDIR/nfs4_sdl"
# sem -c: o gptokeyb só fecha o jogo (Start + Select); com -c mandaria teclas também, e cada toque valeria dois
$GPTOKEYB "nfs4_sdl" &
type pm_platform_helper >/dev/null 2>&1 && pm_platform_helper "$GAMEDIR/nfs4_sdl"
cd "$DATA" || exit 1
# os 3 registros anteriores ficam guardados: cada abertura começa um novo
for i in 2 1; do [ -f "nfs4_sdl_$i.log" ] && mv -f "nfs4_sdl_$i.log" "nfs4_sdl_$((i + 1)).log"; done
[ -f nfs4_sdl.log ] && mv -f nfs4_sdl.log nfs4_sdl_1.log
# com o trap, o pedido de encerrar do sistema espera o jogo sair e segue até o fim deste arquivo
trap 'echo "encerrado pelo sistema"' TERM
"$GAMEDIR/nfs4_sdl"
echo "saida $?"
[ -n "$MOTOR" ] && printf 0 > "$MOTOR"   # se o jogo morrer com o motor ligado; o pino recusa a quebra de linha do echo
type pm_finish >/dev/null 2>&1 && pm_finish
