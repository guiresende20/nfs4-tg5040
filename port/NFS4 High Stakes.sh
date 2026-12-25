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
  type pm_message >/dev/null 2>&1 && pm_message "Faltam arquivos do jogo em nfs4hs/gamedata:$falta"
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
opcao() { grep -i "^ *$1 *=" "$GAMEDIR/controles.txt" 2>/dev/null | head -n 1 | cut -d= -f2 | tr -d ' \r\n' | tr 'A-Z' 'a-z'; }
v=$(opcao confirmar); export NFS4SDL_PADCONFIRM="${v:-a}"
v=$(opcao voltar);    export NFS4SDL_PADBACK="${v:-b}"
v=$(opcao pausa);     export NFS4SDL_PADPAUSE="${v:-start}"
case "$(opcao gatilhos)" in eixo) export NFS4SDL_PADTRIGGERS=0 ;; *) export NFS4SDL_PADTRIGGERS=1 ;; esac
echo "controles: confirmar=$NFS4SDL_PADCONFIRM voltar=$NFS4SDL_PADBACK pausa=$NFS4SDL_PADPAUSE gatilhos=$NFS4SDL_PADTRIGGERS"

# perfil.txt: fidelidade (padrão, 640x480 como o original), nitido, melhorado, widescreen (corrida em 853x480),
# widescreen_rapido (640x360) ou widescreen_nitido (1280x720)
export NFS4SDL_WIDESCREEN=0
perfil=$(tr -d ' \r\n' < "$GAMEDIR/perfil.txt" 2>/dev/null)
export SDL3THRASH_MSAA=0
case "$perfil" in
  melhorado) export SDL3THRASH_RENDER=960x720 SDL3THRASH_FXAA=1 SDL3THRASH_ANISOTROPY=2 SDL3THRASH_SMOOTH_IMAGES=1 ;;
  nitido)    export SDL3THRASH_RENDER=960x720 SDL3THRASH_FXAA=0 SDL3THRASH_ANISOTROPY=0 SDL3THRASH_SMOOTH_IMAGES=0 ;;
  widescreen) export SDL3THRASH_RENDER=640x480   # em 16:9 a altura manda: a corrida sai em 853x480
     export NFS4SDL_WIDESCREEN=1 SDL3THRASH_FXAA=0 SDL3THRASH_ANISOTROPY=0 SDL3THRASH_SMOOTH_IMAGES=0 ;;
  widescreen_rapido) export SDL3THRASH_RENDER=480x360   # corrida em 640x360
     export NFS4SDL_WIDESCREEN=1 SDL3THRASH_FXAA=0 SDL3THRASH_ANISOTROPY=0 SDL3THRASH_SMOOTH_IMAGES=0 ;;
  widescreen_nitido) unset SDL3THRASH_RENDER   # cada modo na resolução da tela: menus 960x720, corrida 1280x720
     export NFS4SDL_WIDESCREEN=1 SDL3THRASH_FXAA=0 SDL3THRASH_ANISOTROPY=0 SDL3THRASH_SMOOTH_IMAGES=0 ;;
  *) perfil=fidelidade
     export SDL3THRASH_RENDER=640x480 SDL3THRASH_FXAA=0 SDL3THRASH_ANISOTROPY=0 SDL3THRASH_SMOOTH_IMAGES=0 ;;
esac
echo "perfil: $perfil"

$ESUDO chmod +x "$GAMEDIR/nfs4_sdl"
# sem -c: o gptokeyb só fecha o jogo (Start + Select); com -c mandaria teclas também, e cada toque valeria dois
$GPTOKEYB "nfs4_sdl" &
type pm_platform_helper >/dev/null 2>&1 && pm_platform_helper "$GAMEDIR/nfs4_sdl"
cd "$DATA" || exit 1
# os 3 registros anteriores ficam guardados: cada abertura começa um novo
for i in 2 1; do [ -f "nfs4_sdl_$i.log" ] && mv -f "nfs4_sdl_$i.log" "nfs4_sdl_$((i + 1)).log"; done
[ -f nfs4_sdl.log ] && mv -f nfs4_sdl.log nfs4_sdl_1.log
# três imagens da tela com o carro em 3D (captura_menu_1 a 3.png), para achar defeitos
SDL3THRASH_CAPTURE=1 "$GAMEDIR/nfs4_sdl"
echo "saida $?"
type pm_finish >/dev/null 2>&1 && pm_finish
