#!/usr/bin/env python3
"""Desenha as capas do pacote (arte própria, nada do jogo). Uso (WSL): python3 -I tools/capa.py
-> port/nfs4hs/cover.png e port/nfs4hs/capa_diagnostico.png"""
import os, random
from PIL import Image, ImageDraw, ImageFilter, ImageFont

S, W, H = 3, 640, 480                       # desenha 3x maior e reduz
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'port', 'nfs4hs')
FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'


def p(pts): return [(x * S, y * S) for x, y in pts]


def lerp(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def glow(im, shape, color, blur):
    m = Image.new('L', im.size, 0)
    shape(ImageDraw.Draw(m))
    im.paste(Image.new('RGB', im.size, color), (0, 0), m.filter(ImageFilter.GaussianBlur(blur * S)))


def text(im, xy, s, size, fill, spread=0):
    f = ImageFont.truetype(FONT, size * S)
    d = ImageDraw.Draw(im)
    x = xy[0] * S - (d.textlength(s, font=f) + spread * S * (len(s) - 1)) / 2
    for c in s:
        d.text((x + 3 * S, xy[1] * S + 3 * S), c, font=f, fill=(8, 4, 20))
        d.text((x, xy[1] * S), c, font=f, fill=fill)
        x += d.textlength(c, font=f) + spread * S


def capa(nome, sub, luz):
    random.seed(4)
    im = Image.new('RGB', (W * S, H * S))
    d = ImageDraw.Draw(im)
    hz = 268
    for y in range(hz * S):                 # céu
        t = y / (hz * S)
        d.line([(0, y), (W * S, y)], fill=lerp((16, 10, 48), (150, 36, 92), t / .7) if t < .7 else lerp((150, 36, 92), (255, 150, 60), (t - .7) / .3))
    glow(im, lambda m: m.ellipse(p([(230, 178), (410, 358)]), fill=255), (255, 214, 120), 16)
    d = ImageDraw.Draw(im)
    for base, amp, cor in ((250, 60, (74, 24, 74)), (264, 34, (34, 14, 48))):    # serras
        pts, x = [(0, hz)], 0
        while x < W + 40:
            pts.append((x, base - random.random() * amp * (.4 + abs(x - 320) / 320)))
            x += random.randint(22, 48)
        d.polygon(p(pts + [(W + 40, hz)]), fill=cor)
    for y in range(hz * S, H * S):          # chão
        d.line([(0, y), (W * S, y)], fill=lerp((40, 18, 44), (10, 8, 20), (y / S - hz) / (H - hz)))
    d.polygon(p([(312, hz), (328, hz), (690, H), (-50, H)]), fill=(26, 26, 36))
    for a, b in (((311, 313), (-62, -34)), ((327, 329), (674, 702))):
        d.polygon(p([(a[0], hz), (a[1], hz), (b[1], H), (b[0], H)]), fill=(235, 235, 240))
    for i in range(9):                      # faixa central em perspectiva
        y0, y1 = hz + (H - hz) * (i / 9) ** 2, hz + (H - hz) * ((i + .55) / 9) ** 2
        w0, w1 = .5 + (y0 - hz) / 30, .5 + (y1 - hz) / 30
        d.polygon(p([(320 - w0, y0), (320 + w0, y0), (320 + w1, y1), (320 - w1, y1)]), fill=(255, 196, 60))

    # carro genérico visto de trás
    glow(im, lambda m: m.ellipse(p([(196, 424), (444, 462)]), fill=235), (4, 4, 10), 5)
    d = ImageDraw.Draw(im)
    for x in (214, 382):
        d.rounded_rectangle(p([(x, 400), (x + 44, 446)]), 8 * S, fill=(10, 10, 14))
    d.polygon(p([(256, 330), (384, 330), (412, 374), (228, 374)]), fill=(120, 10, 22))
    d.polygon(p([(263, 336), (377, 336), (398, 370), (242, 370)]), fill=(22, 24, 44))
    d.polygon(p([(290, 336), (312, 336), (296, 370), (268, 370)]), fill=(70, 56, 92))
    d.polygon(p([(228, 370), (412, 370), (436, 392), (432, 428), (208, 428), (204, 392)]), fill=(196, 18, 34))
    d.polygon(p([(228, 370), (412, 370), (426, 383), (214, 383)]), fill=(236, 60, 62))
    d.polygon(p([(206, 416), (434, 416), (424, 438), (216, 438)]), fill=(28, 10, 20))
    d.rounded_rectangle(p([(206, 352), (434, 360)]), 3 * S, fill=(150, 12, 26))
    for x in (238, 394):
        d.rectangle(p([(x, 358), (x + 8, 372)]), fill=(90, 8, 18))
    for a, b in (((216, 392), (264, 408)), ((376, 392), (424, 408))):
        glow(im, lambda m: m.ellipse(p([(a[0] - 10, a[1] - 10), (b[0] + 10, b[1] + 10)]), fill=200), luz, 9)
        ImageDraw.Draw(im).rounded_rectangle(p([a, b]), 6 * S, fill=lerp(luz, (255, 255, 255), .45))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle(p([(290, 394), (350, 412)]), 2 * S, fill=(236, 236, 226))
    f = ImageFont.truetype(FONT, 12 * S)
    d.text((320 * S, 403 * S), 'TG5040', font=f, fill=(24, 24, 40), anchor='mm')

    text(im, (320, 28), 'NFS4', 104, (255, 255, 255), 4)
    text(im, (320, 146), sub, 30, (255, 206, 84), 5)
    im.resize((W, H), Image.LANCZOS).save(os.path.join(OUT, nome), optimize=True)


capa('cover.png', 'HIGH STAKES', (255, 40, 40))
capa('capa_diagnostico.png', 'DIAGNÓSTICO', (60, 200, 255))
