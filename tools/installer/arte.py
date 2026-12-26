#!/usr/bin/env python3
"""Prepara as artes do instalador a partir das imagens geradas (Gemini 3.1 Flash Image, "Nano Banana 2").
Uso: python -I tools/installer/arte.py <pasta com inicio, cartao, jogo, copia, fim e lado .png> -> tools/installer/arte/
Os originais não ficam no git. Carros inventados: antes de trocar uma imagem, amplie-a e recuse emblema, texto ou modelo real."""
import os, sys
from PIL import Image, ImageChops, ImageDraw

DE, OUT = sys.argv[1], os.path.join(os.path.dirname(os.path.abspath(__file__)), 'arte')
def abre(n): return Image.open(os.path.join(DE, n + '.png')).convert('RGB')

for n in ('inicio', 'cartao', 'jogo', 'copia', 'fim'):      # a coluna da janela, 5:8; 800x1280 é nítida a 200%
    im = abre(n); w, h = im.size; a = w * 8 // 5; y = (h - a) * 45 // 100
    im.crop((0, y, w, y + a)).resize((800, 1280), Image.LANCZOS).save(os.path.join(OUT, n + '.jpg'), quality=88, optimize=True, subsampling=0)

# o carrinho da barra: tira o fundo verde. As rodas param a 88% da altura, onde Estrada (Janela.cs) põe o asfalto
r, g, b = abre('lado').split(); m = ImageChops.lighter(r, b); verde = ImageChops.subtract(g, m)
alfa = verde.point([max(0, min(255, 255 - (v - 24) * 255 // 130)) for v in range(256)])
claro = [min(255, int(255 * (v / 255) ** .72)) for v in range(256)]      # o fundo da janela é escuro
carro = Image.merge('RGBA', (r.point(claro), ImageChops.darker(g, m).point(claro), b.point(claro), alfa)); carro = carro.crop(alfa.point(lambda v: 255 * (v > 128)).getbbox())
e = min(116 / carro.height, 432 / carro.width); carro = carro.resize((round(carro.width * e), round(carro.height * e)), Image.LANCZOS)
t = Image.new('RGBA', (440, 140)); t.paste(carro, ((440 - carro.width) // 2, 123 - carro.height)); t.save(os.path.join(OUT, 'carrinho.png'), optimize=True)

# o ícone: o carro da abertura num quadrado de cantos redondos
q = abre('inicio').crop((40, 545, 740, 1245)).resize((1024, 1024), Image.LANCZOS)
c = Image.new('L', q.size); ImageDraw.Draw(c).rounded_rectangle((0, 0, 1023, 1023), 180, fill=255); q.putalpha(c)
q.resize((256, 256), Image.LANCZOS).save(os.path.join(OUT, 'icone.ico'), sizes=[(k, k) for k in (16, 24, 32, 48, 64, 128, 256)])
