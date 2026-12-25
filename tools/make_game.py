"""Monta a pasta do jogo (jogo/nfs4hs) com os dados do CD e o Modern Patch, sem instalador e sem executar nada.

    python -I tools/make_game.py <pasta com DATA e SAVEDATA do CD> <pasta do Modern Patch extraído> <destino>

O patch entra por cima do CD, juntando nomes que só diferem em maiúsculas. O destino não pode existir.
"""
import os
import shutil
import sys


def overlay(src, dst, count):
    os.makedirs(dst, exist_ok=True)
    have = {n.lower(): n for n in os.listdir(dst)}
    for n in sorted(os.listdir(src)):
        s, d = os.path.join(src, n), os.path.join(dst, have.get(n.lower(), n))
        if os.path.isdir(s):
            overlay(s, d, count)
        else:
            count['trocados' if os.path.exists(d) else 'novos'] += 1
            shutil.copyfile(s, d)


def main():
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    cd, patch, dst = sys.argv[1:]
    if os.path.exists(dst):
        sys.exit('make_game: ja existe: ' + dst)
    for src in (cd, patch):
        c = {'novos': 0, 'trocados': 0}
        overlay(src, dst, c)
        print(src, c)
    low = {n.lower() for n in os.listdir(dst)}
    falta = {'data', 'savedata', 'nfs4.exe', 'nfs4.ini'} - low
    if falta:
        sys.exit('make_game: faltam %s' % sorted(falta))


main()
