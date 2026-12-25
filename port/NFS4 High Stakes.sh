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

# perfil.txt: fidelidade (padrão, 640x480 como o original), nitido ou melhorado
perfil=$(tr -d ' \r\n' < "$GAMEDIR/perfil.txt" 2>/dev/null)
export SDL3THRASH_MSAA=0
case "$perfil" in
  melhorado) export SDL3THRASH_RENDER=960x720 SDL3THRASH_FXAA=1 SDL3THRASH_ANISOTROPY=2 SDL3THRASH_SMOOTH_IMAGES=1 ;;
  nitido)    export SDL3THRASH_RENDER=960x720 SDL3THRASH_FXAA=0 SDL3THRASH_ANISOTROPY=0 SDL3THRASH_SMOOTH_IMAGES=0 ;;
  *) perfil=fidelidade
     export SDL3THRASH_RENDER=640x480 SDL3THRASH_FXAA=0 SDL3THRASH_ANISOTROPY=0 SDL3THRASH_SMOOTH_IMAGES=0 ;;
esac
echo "perfil: $perfil"

$ESUDO chmod +x "$GAMEDIR/nfs4_sdl"
$GPTOKEYB "nfs4_sdl" &
type pm_platform_helper >/dev/null 2>&1 && pm_platform_helper "$GAMEDIR/nfs4_sdl"
cd "$DATA" && "$GAMEDIR/nfs4_sdl"
echo "saida $?"
type pm_finish >/dev/null 2>&1 && pm_finish
