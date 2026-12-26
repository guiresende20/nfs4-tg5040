#!/usr/bin/env bash
# Testa o motor do instalador com cartões simulados em build/instalador/teste (Git Bash). Precisa de iso/NFS.ISO, jogo/nfs4hs e
# ext/dl/nfs4_modern_patch.7z. Antes: bash tools/installer/build.sh cli. Uso: bash tools/installer/testar.sh
cd "$(dirname "$0")/../.."; X=$PWD/build/instalador/cli.exe; ISO=iso/NFS.ISO; P7=ext/dl/nfs4_modern_patch.7z; rc=0
T=$(mktemp -d build/instalador/teste.XXXXXX); echo "pasta: $T"; C=$T/copias
cli() { "$X" "$@" > "$T/saida.txt" 2>&1; r=$?; }
ok() { if [ "$r" = "$2" ] && grep -qE -- "$3" "$T/saida.txt"; then echo "ok   $1"; else echo "FALHA $1 (saida $r)"; tail -5 "$T/saida.txt"; rc=1; fi; }
sim() { if eval "$2"; then echo "ok   $1"; else echo "FALHA $1"; rc=1; fi; }
cartao() { mkdir -p "$T/$1/spruce" "$T/$1/App/PortMaster" "$T/$1/Roms"; echo "${2:-4.7.0}" > "$T/$1/spruce/spruce"; echo x > "$T/$1/App/PortMaster/launch.sh"; }

python -I - "$T" <<'PY'
import sys,struct,os
t=sys.argv[1]
def iso(nome,sis,arqs):
    b=bytearray(60*2048); d=16*2048; b[d]=1; b[d+1:d+6]=b'CD001'; b[d+8:d+40]=sis.ljust(32).encode()
    def reg(n,s,l,f):
        n=n if isinstance(n,bytes) else n.encode(); k=33+len(n); k+=k&1; r=bytearray(k); r[0]=k; r[2:6]=struct.pack('<I',s); r[10:14]=struct.pack('<I',l); r[25]=f; r[32]=len(n); r[33:33+len(n)]=n; return r
    b[d+156:d+190]=reg(b'\0',20,2048,2); r=reg(b'\0',20,2048,2)+reg(b'\1',20,2048,2)
    for n,f in arqs: r+=reg(n,30,2048 if f else 100,f)
    b[20*2048:20*2048+len(r)]=r; open(os.path.join(t,nome),'wb').write(b); return b
p=iso('psx.iso','PLAYSTATION',[('SYSTEM.CNF;1',0)])
iso('psx2.iso','',[('SYSTEM.CNF;1',0),('ZZDATA',2)])
iso('outro.iso','WIN',[('SETUP.EXE;1',0)])
iso('fuga.iso','',[('DATA',2),('SAVEDATA',2)])
raw=b''.join(b'\0'+b'\xff'*10+b'\0'+bytes(4)+bytes(8)+bytes(p[i*2048:(i+1)*2048])+bytes(280) for i in range(60))
open(os.path.join(t,'psx.bin'),'wb').write(raw); open(os.path.join(t,'pc.bin'),'wb').write(raw.replace(b'PLAYSTATION',b'WINDOWS    '))
open(os.path.join(t,'jogo.cue'),'w').write('FILE "x.bin" BINARY'); open(os.path.join(t,'lixo.iso'),'wb').write(os.urandom(200000))
f=open('iso/NFS.ISO','rb'); open(os.path.join(t,'cortada.iso'),'wb').write(f.read(60<<20))
PY
for c in "psx.iso:PlayStation" "psx2.iso:PlayStation" "psx.bin:PlayStation" "pc.bin:Converta para ISO" "jogo.cue:Converta para ISO" "lixo.iso:não é uma ISO" "outro.iso:falta DATA" "cortada.iso:incompleta ou corrompida"; do
  cli origem --origem "$T/${c%%:*}"; ok "recusa ${c%%:*}" 2 "${c#*:}"; done
cli origem --origem "$T/psx.iso" --idioma en; ok "recusa em ingles" 2 "PlayStation .PSX. version"
cli origem --origem "$T/fuga.iso"; ok "ISO com pastas em circulo ou lixo" 2 "Vermelho"
cli origem --origem jogo/nfs4hs; ok "pasta com o patch: amarelo" 1 "arquivos iguais"
cartao a; cartao novo 4.7.1; mkdir -p "$T/vazio" "$T/sempm/spruce"; echo 4.7.0 > "$T/sempm/spruce/spruce"
cli cartao --cartao "$T/a"; ok "cartao 4.7.0" 0 "Verde"; cli cartao --cartao "$T/novo"; ok "cartao 4.7.1" 1 "4.7.1, versão não testada"
cli cartao --cartao "$T/vazio"; ok "sem spruce" 2 "SpruceOS não foi"; cli cartao --cartao "$T/sempm"; ok "sem portmaster" 2 "PortMaster não foi"
cli patch --patch "$P7"; ok "patch do arquivo" 0 "63 arquivos"; cli patch --patch "$T/lixo.iso"; ok "patch errado" 10 "não é a versão testada"
cli patch --url https://veg.by/nao-existe.7z; ok "site sem o arquivo" 10 "Baixe pela página"; cli patch --url https://127.0.0.1:9/x; ok "site fora do ar" 10 "Baixe pela página"
cli patch; ok "patch baixado do autor" 0 "63 arquivos"

G=$T/a/Roms/ports/nfs4hs; I="--cartao $T/a --copias $C --patch $P7 --origem $ISO"
cli instalar $I --livre 100000000; ok "cartao cheio" 10 "Não há espaço"; sim "cartao cheio: nada gravado" '[ ! -e "$G" ]'
cli instalar $I --cancelar-em 30000000; ok "cancelar" 11 "CANCELADO"; sim "cancelar: sem sobras .part" '[ -z "$(find "$T/a" -name "*.part")" ]'
cli instalar $I --parar-em 300; ok "cabo solto no meio" 99 "Copiando"; cli cartao --cartao "$T/a"; ok "estado: incompleto" 0 "estado: Incompleto"
cli atualizar --cartao "$T/a" --copias "$C"; ok "atualizar incompleto: recusa" 10 "Use Reparar"
cli instalar $I; ok "retoma e termina" 0 "estado: Instalado"; sim "retomou de onde parou" 'grep -qE "iguais [3-9][0-9][0-9]" "$T/saida.txt"'
sim "dados iguais aos do jogo que ja funciona" '[ -z "$(diff -rq jogo/nfs4hs "$G/gamedata" | grep -vE ": (nfs4.exe|eacsnd.dll|drivers|readme_..\.txt)$")" ]'
sim "pastas vazias de SAVEDATA" '[ -d "$G/gamedata/SAVEDATA/SAVES" ] && [ -d "$G/gamedata/SAVEDATA/CARS" ]'
sim "nenhum .exe ou .dll no cartao" '[ -z "$(find "$T/a" -iname "*.exe" -o -iname "*.dll" -o -iname "*.7z")" ]'
sim "port igual ao pacote" 'python -I -c "
import zipfile,sys
z=zipfile.ZipFile(\"build/port/nfs4hs.zip\")
sys.exit(any(z.read(n)!=open(sys.argv[1]+\"/\"+n,\"rb\").read() for n in z.namelist() if \"gamedata\" not in n))" "$T/a/Roms/ports"'
cli instalar $I; ok "repetir nao copia nada" 0 "copiados 0"
echo meu > "$G/gamedata/SAVEDATA/RECORDS.DAT"; echo "vibracao = 7" > "$G/controles.txt"; echo aniso=4 > "$G/gamedata/SAVEDATA/trimui.cfg"
F=$(find "$G/gamedata/DATA/TRACKS" -type f | head -1); printf X | dd of="$F" bs=1 seek=100 conv=notrunc 2>/dev/null; rm "$(find "$G/gamedata/DATA/CARS" -type f | head -1)"
cli instalar $I; ok "reparar: so os 2 com defeito" 0 "copiados 2,"
sim "reparar: saves e ajustes ficam" 'grep -q meu "$G/gamedata/SAVEDATA/RECORDS.DAT" && grep -q "= 7" "$G/controles.txt" && grep -q aniso "$G/gamedata/SAVEDATA/trimui.cfg"'
echo velho > "$G/nfs4_sdl"; cli atualizar --cartao "$T/a" --copias "$C" --idioma en; ok "atualizar" 0 "copiados 2,"
sim "atualizar: jogo novo, idioma, ajustes" '[ $(stat -c %s "$G/nfs4_sdl") -gt 100000 ] && grep -q en "$G/idioma.txt" && grep -q "= 7" "$G/controles.txt" && grep -q meu "$G/gamedata/SAVEDATA/RECORDS.DAT"'
echo "D|nfs4hs/../../../fora.txt|1|x" >> "$G/instalacao.txt"; echo x > "$T/fora.txt"; echo x > "$T/a/fora.txt"; echo x > "$G/meu_arquivo.txt"; echo "minha capa" > "$T/a/Roms/ports/Imgs/NFS4 High Stakes.png"; echo outro > "$T/a/Roms/ports/Outro.sh"
cli remover --cartao "$T/a" --copias "$C"; ok "remover" 0 "ficaram 1,"
sim "remover: so o que e do port" '[ "$(cd "$T/a"; find . -type f | sort | tr "\n" " ")" = "./App/PortMaster/launch.sh ./Roms/ports/Imgs/NFS4 High Stakes.png ./Roms/ports/Outro.sh ./Roms/ports/nfs4hs/meu_arquivo.txt ./fora.txt ./spruce/spruce " ]'
sim "remover: saves no PC" 'grep -rq meu "$C" && [ -n "$(find "$C" -name trimui.cfg)" ]'
cartao r; cli retentar --cartao "$T/r" --copias "$C" --patch "$P7" --origem $ISO --cancelar-em 200000000; ok "cancelar e tentar de novo na mesma janela" 0 "estado: Instalado"
G=$T/r/Roms/ports/nfs4hs; sim "tentar de novo: tudo no lugar certo" '[ ! -e "$G/gamedata/nfs4hs" ] && [ -z "$(diff -rq jogo/nfs4hs "$G/gamedata" | grep -vE ": (nfs4.exe|eacsnd.dll|drivers|readme_..\.txt)$")" ]'
rm "$G/instalacao.txt"; echo velho > "$G/nfs4_sdl"; cli atualizar --cartao "$T/r" --copias "$C"; ok "instalacao manual: atualizar" 0 "copiados 1,"
cli remover --cartao "$T/r" --copias "$C"; ok "instalacao manual: remover" 0 "ficaram 0,"; sim "instalacao manual: nada sobra" '[ ! -e "$G" ]'
echo "== $([ $rc = 0 ] && echo tudo certo || echo HOUVE FALHAS)"; exit $rc
