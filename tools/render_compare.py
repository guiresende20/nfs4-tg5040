"""Compara duas pastas de PNGs (render_test, ou capturas com o mesmo nome): diferença máxima por canal, porcentagem de
pixels acima da tolerância e PSNR. Sai com 1 se algum par passar do limite ou faltar.

    python3 -I tools/render_compare.py <referência> <teste> [--tol 2] [--max-pct 0.1] [--diff <pasta>] [--json r.json]
"""
import argparse
import json
import math
import os
import sys

from PIL import Image, ImageChops


def compare(a, b, tol):
    a, b = Image.open(a).convert('RGB'), Image.open(b).convert('RGB')
    if a.size != b.size:
        return {'erro': 'tamanhos %s e %s' % (a.size, b.size)}, None
    d = ImageChops.difference(a, b)
    worst = d.split()[0]
    for ch in d.split()[1:]:
        worst = ImageChops.lighter(worst, ch)
    n = a.size[0] * a.size[1]
    over = sum(worst.histogram()[tol + 1:])
    h = d.histogram()
    mse = sum(h[c * 256 + v] * v * v for c in range(3) for v in range(256)) / (3.0 * n)
    return {'max': worst.getextrema()[1], 'pct': 100.0 * over / n,
            'psnr': None if mse == 0 else round(10 * math.log10(255 * 255 / mse), 2)}, worst


def main():
    p = argparse.ArgumentParser()
    p.add_argument('ref')
    p.add_argument('test')
    p.add_argument('--tol', type=int, default=2)
    p.add_argument('--max-pct', type=float, default=0.1)
    p.add_argument('--diff')
    p.add_argument('--json')
    o = p.parse_args()
    names = sorted(f for f in os.listdir(o.ref) if f.lower().endswith('.png'))
    if not names:
        sys.exit('render_compare: nenhum PNG em ' + o.ref)
    bad, res = 0, {}
    for f in names:
        t = os.path.join(o.test, f)
        if not os.path.isfile(t):
            r, w = {'erro': 'ausente no teste'}, None
        else:
            r, w = compare(os.path.join(o.ref, f), t, o.tol)
        ok = 'erro' not in r and r['pct'] <= o.max_pct
        bad += not ok
        res[f] = dict(r, ok=ok)
        print('%-4s %-28s %s' % ('ok' if ok else 'FALHA', f, r.get('erro') or
              'max %3d  acima da tolerancia %.3f%%  PSNR %s' % (r['max'], r['pct'], r['psnr'] or 'identico')))
        if o.diff and w is not None and not ok:
            os.makedirs(o.diff, exist_ok=True)
            w.point(lambda v: min(255, v * 8)).save(os.path.join(o.diff, f))
    if o.json:
        with open(o.json, 'w', encoding='utf-8', newline='\n') as fh:
            json.dump({'tol': o.tol, 'max_pct': o.max_pct, 'imagens': res}, fh, indent=1)
    print('%d imagens, %d falhas' % (len(names), bad))
    return bad != 0


if __name__ == '__main__':
    sys.exit(main())
