#!/bin/bash
# Prova do aparelho: não precisa dos arquivos do jogo. Grava tudo em nfs4hs/diagnostico/
XDG_DATA_HOME=${XDG_DATA_HOME:-$HOME/.local/share}
controlfolder="$XDG_DATA_HOME/PortMaster"
[ -f "$controlfolder/control.txt" ] && source "$controlfolder/control.txt" && get_controls
GAMEDIR="$(cd "$(dirname "$0")" && pwd)/nfs4hs"
[ -d "$GAMEDIR" ] || GAMEDIR="/$directory/ports/nfs4hs"
# capas para a lista do Spruce (Roms/ports/Imgs); uma imagem que já exista fica como está
I="$(dirname "$GAMEDIR")/Imgs"
if [ -d "$I" ]; then
  [ -e "$I/NFS4 High Stakes.png" ] || cp "$GAMEDIR/cover.png" "$I/NFS4 High Stakes.png"
  [ -e "$I/NFS4 Diagnostico.png" ] || cp "$GAMEDIR/capa_diagnostico.png" "$I/NFS4 Diagnostico.png"
fi
D="$GAMEDIR/diagnostico"; mkdir -p "$D/imagens"; cd "$GAMEDIR" || exit 1
{
  date; uname -a
  echo "== glibc"; for l in /lib/libc.so.6 /lib64/libc.so.6 /usr/lib/libc.so.6; do [ -e "$l" ] && ls -l "$l" && grep -aoE 'GNU C Library[^\n]{0,60}' "$l" | head -1; done
  echo "== memoria"; head -3 /proc/meminfo
  echo "== cpu"; grep -m1 -i "model name\|CPU part" /proc/cpuinfo; cat /sys/devices/system/cpu/cpu0/cpufreq/scaling_governor /sys/devices/system/cpu/cpu0/cpufreq/scaling_cur_freq 2>/dev/null
  echo "== tela"; cat /sys/class/graphics/fb0/virtual_size /sys/class/graphics/fb0/bits_per_pixel 2>/dev/null
  echo "== bibliotecas"; ls -l /usr/lib/libEGL* /usr/lib/libGLESv2* /usr/lib/libasound.so* 2>/dev/null
  echo "== entrada"; cat /proc/bus/input/devices
  echo "== ambiente"; env | grep -E '^(SDL|LD_LIBRARY|PLATFORM|CFW|DEVICE|DISPLAY)'
} > "$D/sistema.txt" 2>&1
export LD_LIBRARY_PATH="$GAMEDIR/libs.aarch64:$LD_LIBRARY_PATH" SDL_VIDEO_DRIVER=tg5040 RENDER_TEST_FULLSCREEN=1
[ -n "$sdl_controllerconfig" ] && export SDL_GAMECONTROLLERCONFIG="$sdl_controllerconfig"
unset SDL_VIDEODRIVER
# sem udev, como o SDL do handkit, testado no mesmo chip: a detecção do controle não depende do udevd do firmware
export SDL_JOYSTICK_DISABLE_UDEV=1
export SDL3THRASH_FXAA=0 SDL3THRASH_MSAA=0 SDL3THRASH_ANISOTROPY=0 SDL3THRASH_SMOOTH_IMAGES=0
chmod +x ./render_test
RENDER_TEST_DEVICE=1 SDL3THRASH_RENDER=640x480 ./render_test "$D/imagens" > "$D/render.txt" 2>&1; echo "saida $?" >> "$D/render.txt"
n=1
for r in 640x480 854x480 960x720 1280x720; do
  RENDER_TEST_ETAPA="$n/5" SDL3THRASH_VSYNC=0 SDL3THRASH_RENDER=$r ./render_test /tmp/nfs4-vel 300 > "$D/velocidade_$r.txt" 2>&1
  n=$((n + 1))
done
# o mesmo primeiro teste, com o buffer circular de vértices (desligado no jogo: foi lento neste driver)
RENDER_TEST_ETAPA="5/5" SDL3THRASH_VBO_RING=1 SDL3THRASH_VSYNC=0 SDL3THRASH_RENDER=640x480 ./render_test /tmp/nfs4-vel 300 > "$D/velocidade_640x480_com_ring.txt" 2>&1
rm -rf /tmp/nfs4-vel; sync
