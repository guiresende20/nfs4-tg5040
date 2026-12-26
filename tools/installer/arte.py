#!/usr/bin/env python3
"""Desenha as artes do instalador, no estilo de tools/capa.py (arte própria: carros genéricos, nada do jogo).
Uso (WSL): python3 -I tools/installer/arte.py -> tools/installer/arte/"""
import os, random
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'arte')
FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
W, H, S = 400, 640, 4                       # a coluna da janela; sai em 800x1280 (nítida a 200%)


def lerp(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * max(0, min(1, t))) for i in range(3))
def claro(c, t=.35): return lerp(c, (255, 255, 255), t)
def escuro(c, t=.4): return lerp(c, (6, 4, 14), t)


class Tela:
    def __init__(s, w, h, fundo=(0, 0, 0, 0)):
        s.im = Image.new('RGBA', (w * S, h * S), fundo); s.d = ImageDraw.Draw(s.im); s.o = (0, 0, 1)
    def em(s, x, y, e): s.o = (x, y, e); return s
    def q(s, pts): x, y, e = s.o; return [((x + a * e) * S, (y + b * e) * S) for a, b in pts]
    def pol(s, pts, c): s.d.polygon(s.q(pts), fill=c)
    def ret(s, x0, y0, x1, y1, c, r=0): s.d.rounded_rectangle(s.q([(x0, y0), (x1, y1)]), r * S * s.o[2], fill=c)
    def elip(s, x0, y0, x1, y1, c): s.d.ellipse(s.q([(x0, y0), (x1, y1)]), fill=c)
    def curva(s, pts, c, n=14):             # polígono de cantos suavizados (Chaikin)
        for _ in range(3):
            pts = [p for i in range(len(pts)) for a, b in [(pts[i], pts[(i + 1) % len(pts)])]
                   for p in ((a[0] * .75 + b[0] * .25, a[1] * .75 + b[1] * .25), (a[0] * .25 + b[0] * .75, a[1] * .25 + b[1] * .75))]
        s.pol(pts, c)
    def brilho(s, desenha, cor, raio, forca=1.0):
        m = Image.new('L', s.im.size, 0); d, s.d = s.d, ImageDraw.Draw(m); desenha(); s.d = d
        m = m.filter(ImageFilter.GaussianBlur(raio * S * s.o[2])).point(lambda v: int(v * forca))
        s.im.alpha_composite(Image.composite(Image.new('RGBA', s.im.size, cor + (255,)), Image.new('RGBA', s.im.size, cor + (0,)), m)); s.d = ImageDraw.Draw(s.im)


def sombra(t, x0, x1, y): t.brilho(lambda: t.elip(x0, y - 9, x1, y + 11, 235), (4, 4, 10), 5)


def tras(t, cor, luz=(255, 40, 40), placa='TG5040'):
    """o carro da capa, de trás; origem no meio do chão, 240 de largura"""
    sombra(t, -124, 124, 2)
    for x in (-106, 62): t.ret(x, -44, x + 44, 2, (10, 10, 14), 8)
    t.pol([(-64, -114), (64, -114), (92, -70), (-92, -70)], escuro(cor, .45))
    t.pol([(-57, -108), (57, -108), (78, -74), (-78, -74)], (22, 24, 44))
    t.pol([(-30, -108), (-8, -108), (-24, -74), (-52, -74)], (70, 56, 92))
    t.pol([(-92, -74), (92, -74), (116, -52), (112, -16), (-112, -16), (-116, -52)], cor)
    t.pol([(-92, -74), (92, -74), (106, -61), (-106, -61)], claro(cor, .22))
    t.pol([(-114, -28), (114, -28), (104, -6), (-104, -6)], (28, 10, 20))
    t.ret(-114, -92, 114, -84, escuro(cor, .25), 3)
    for x in (-82, 74): t.d.rectangle(t.q([(x, -86), (x + 8, -72)]), fill=escuro(cor, .5))
    for a in ((-104, -52, -56, -36), (56, -52, 104, -36)):
        t.brilho(lambda: t.elip(a[0] - 10, a[1] - 10, a[2] + 10, a[3] + 10, 200), luz, 9)
        t.ret(*a, claro(luz, .45), 6)
    for x in (-40, 30): t.elip(x, -20, x + 10, -10, (150, 150, 165)); t.elip(x + 2, -18, x + 8, -12, (12, 10, 16))
    t.ret(-30, -50, 30, -32, (236, 236, 226), 2)
    x, y, e = t.o
    t.d.text(t.q([(0, -41)])[0], placa, font=ImageFont.truetype(FONT, int(12 * S * e)), fill=(24, 24, 40), anchor='mm')


def frente(t, cor, farol=(255, 244, 200)):
    sombra(t, -124, 124, 2)
    for x in (-108, 66): t.ret(x, -40, x + 42, 2, (10, 10, 14), 8)
    t.pol([(-60, -112), (60, -112), (88, -70), (-88, -70)], escuro(cor, .45))
    t.pol([(-54, -107), (54, -107), (76, -72), (-76, -72)], (24, 28, 52))
    t.pol([(8, -107), (30, -107), (54, -72), (24, -72)], (84, 78, 122))
    for k in (-1, 1): t.pol([(k * 86, -78), (k * 108, -82), (k * 110, -70), (k * 88, -68)], escuro(cor, .2))
    t.pol([(-88, -72), (88, -72), (114, -48), (118, -18), (-118, -18), (-114, -48)], cor)
    t.pol([(-88, -72), (88, -72), (104, -56), (-104, -56)], claro(cor, .25))
    for k in (-1, 1): t.pol([(k * 26, -72), (k * 34, -72), (k * 44, -40), (k * 34, -40)], escuro(cor, .22))
    t.pol([(-118, -24), (118, -24), (110, -4), (-110, -4)], escuro(cor, .55))
    t.ret(-52, -34, 52, -14, (12, 10, 18), 6)
    for y in (-29, -24, -19): t.d.rectangle(t.q([(-46, y), (46, y + 1.4)]), fill=(58, 54, 72))
    for k in (-1, 1): t.ret(min(k * 66, k * 96), -22, max(k * 66, k * 96), -10, (14, 12, 20), 4)
    for k in (-1, 1):
        t.brilho(lambda: t.elip(k * 84 - 40, -76, k * 84 + 40, -12, 255), farol, 14, .85)
        t.pol([(k * 58, -52), (k * 102, -56), (k * 110, -42), (k * 66, -38)], claro(farol, .7))


def roda(t, x, y, r):
    t.elip(x - r, y - r, x + r, y + r, (12, 12, 16)); q = r * .68
    t.elip(x - q, y - q, x + q, y + q, (196, 200, 214)); q = r * .56
    t.elip(x - q, y - q, x + q, y + q, (52, 52, 66))
    import math
    for k in range(5):
        a = k * 2 * math.pi / 5 - math.pi / 2; dx, dy = math.cos(a), math.sin(a); n = r * .11
        t.pol([(x - dy * n, y + dx * n), (x + dx * r * .62 - dy * n, y + dy * r * .62 + dx * n), (x + dx * r * .62 + dy * n, y + dy * r * .62 - dx * n), (x + dy * n, y - dx * n)], (206, 210, 222))
    t.elip(x - r * .16, y - r * .16, x + r * .16, y + r * .16, (150, 154, 170))


def lado(t, cor, luzes=True):
    """de lado, andando para a direita; 300 de comprimento"""
    sombra(t, -152, 152, 2)
    t.curva([(-150, -58), (-148, -24), (-140, -12), (140, -12), (152, -20), (150, -36), (112, -48), (60, -56), (22, -88), (-46, -90), (-104, -62)], cor)
    t.curva([(-92, -60), (-44, -83), (16, -82), (46, -57)], (24, 28, 52))
    t.pol([(-20, -84), (-13, -84), (-10, -57), (-18, -57)], cor)
    t.pol([(4, -80), (12, -80), (28, -59), (14, -59)], (84, 78, 122))
    t.curva([(-148, -50), (-60, -52), (60, -52), (118, -44), (60, -46), (-60, -46), (-148, -44)], claro(cor, .35))
    t.pol([(-138, -18), (142, -18), (136, -10), (-132, -10)], escuro(cor, .6))
    t.pol([(-34, -40), (-8, -36), (-34, -30), (-52, -32)], escuro(cor, .45))
    t.pol([(-152, -78), (-112, -76), (-112, -71), (-152, -72)], escuro(cor, .25)); t.pol([(-138, -73), (-130, -73), (-124, -58), (-132, -58)], escuro(cor, .5))
    for x in (-92, 92): t.elip(x - 27, -46, x + 27, 8, escuro(cor, .75)); roda(t, x, -20, 22)
    if luzes:
        t.brilho(lambda: t.elip(122, -58, 176, -18, 255), (255, 240, 180), 10, .8)
        t.brilho(lambda: t.elip(-166, -58, -136, -28, 255), (255, 50, 40), 7, .8)
    t.pol([(118, -44), (146, -35), (144, -29), (114, -36)], (255, 250, 226)); t.ret(-150, -50, -142, -34, (255, 90, 80), 2)


def ceu(t, w, hz, cores):
    n = len(cores) - 1
    for y in range(int(hz * S)):
        k = y / (hz * S) * n; i = min(int(k), n - 1)
        t.d.line([(0, y), (w * S, y)], fill=lerp(cores[i], cores[i + 1], k - i))


def serras(t, w, hz, camadas, vale=None):
    vale = w / 2 if vale is None else vale
    for base, amp, cor in camadas:
        pts, x = [(-10, hz)], -10
        while x < w + 40:
            pts.append((x, base - random.random() * amp * (.4 + min(1, abs(x - vale) / vale)))); x += random.randint(22, 48)
        t.pol(pts + [(w + 40, hz)], cor)


def chao(t, w, h, hz, a, b):
    for y in range(int(hz * S), h * S): t.d.line([(0, y), (w * S, y)], fill=lerp(a, b, (y / S - hz) / (h - hz)))


def pista(t, w, h, hz, fuga, meia, faixa=(255, 196, 60)):
    t.pol([(fuga - 5, hz), (fuga + 5, hz), (w / 2 + meia, h), (w / 2 - meia, h)], (26, 26, 36))
    for k in (-1, 1): t.pol([(fuga + k * 5, hz), (fuga + k * 6, hz), (w / 2 + k * (meia + 14), h), (w / 2 + k * (meia - 6), h)], (235, 235, 240))
    for i in range(10):
        y0, y1 = (hz + (h - hz) * q ** 2 for q in (i / 10, (i + .55) / 10)); x0, x1 = (fuga + (w / 2 - fuga) * (y - hz) / (h - hz) for y in (y0, y1)); a, b = .5 + (y0 - hz) / 45, .5 + (y1 - hz) / 45
        t.pol([(x0 - a, y0), (x0 + a, y0), (x1 + b, y1), (x1 - b, y1)], faixa)


def estrelas(t, w, ate, n):
    for _ in range(n):
        x, y, r = random.random() * w, random.random() ** 1.5 * ate, random.choice((.4, .6, .9)); t.elip(x - r, y - r, x + r, y + r, claro((150, 160, 220), random.random() * .8))


def cidade(t, w, hz, cor, janela, alt):
    x = -6
    while x < w:
        l, a = random.randint(18, 42), random.randint(alt // 3, alt); t.d.rectangle(t.q([(x, hz - a), (x + l, hz)]), fill=lerp(cor, (6, 6, 20), random.random() * .5))
        for yy in range(int(hz - a + 6), int(hz - 6), 8):
            for xx in range(x + 4, x + l - 4, 7):
                if random.random() < .38: t.d.rectangle(t.q([(xx, yy), (xx + 3, yy + 4)]), fill=lerp(cor, janela, .35 + random.random() * .65))
        x += l + random.randint(0, 4)


def titulo(t, x, y, s, tam, cor, esp=0):
    f = ImageFont.truetype(FONT, int(tam * S)); px = x * S - (t.d.textlength(s, font=f) + esp * S * (len(s) - 1)) / 2
    for c in s:
        t.d.text((px + 2 * S, y * S + 2 * S), c, font=f, fill=(8, 4, 20)); t.d.text((px, y * S), c, font=f, fill=cor); px += t.d.textlength(c, font=f) + esp * S


def salvar(t, nome, w=W, h=H): t.im.convert('RGB').resize((w * 2, h * 2), Image.LANCZOS).save(os.path.join(OUT, nome + '.jpg'), quality=90, optimize=True, subsampling=0)


def inicio():                               # o pôr do sol da capa
    random.seed(4); t = Tela(W, H, (0, 0, 0, 255)); hz = 372
    ceu(t, W, hz, [(16, 10, 48), (64, 20, 72), (150, 36, 92), (255, 150, 60)])
    t.brilho(lambda: t.elip(112, 276, 288, 452, 255), (255, 214, 120), 16)
    serras(t, W, hz, ((350, 70, (74, 24, 74)), (368, 36, (34, 14, 48))))
    chao(t, W, H, hz, (40, 18, 44), (10, 8, 20)); pista(t, W, H, hz, 200, 300)
    tras(t.em(200, 598, 1.12), (196, 18, 34)); t.em(0, 0, 1)
    titulo(t, 200, 52, 'NFS4', 84, (255, 255, 255), 3); titulo(t, 200, 150, 'HIGH STAKES', 25, (255, 206, 84), 4)
    salvar(t, 'inicio')


def cartao():                               # cidade à noite
    random.seed(11); t = Tela(W, H, (0, 0, 0, 255)); hz = 380
    ceu(t, W, hz, [(5, 8, 30), (12, 22, 66), (28, 60, 122), (70, 130, 180)]); estrelas(t, W, 260, 90)
    t.brilho(lambda: t.elip(270, 70, 330, 130, 255), (220, 232, 255), 12, .7); t.elip(276, 76, 324, 124, (238, 242, 255))
    cidade(t, W, hz, (24, 42, 92), (120, 190, 240), 190); cidade(t, W, hz, (12, 20, 52), (255, 214, 120), 120)
    chao(t, W, H, hz, (16, 26, 54), (6, 8, 22)); pista(t, W, H, hz, 200, 300, (240, 240, 250))
    frente(t.em(200, 592, 1.12), (30, 96, 214)); t.em(0, 0, 1); salvar(t, 'cartao')


def jogo():                                 # deserto, carro de lado
    random.seed(23); t = Tela(W, H, (0, 0, 0, 255)); hz = 420
    ceu(t, W, hz, [(8, 40, 66), (16, 96, 110), (236, 168, 96), (255, 214, 140)])
    t.brilho(lambda: t.elip(230, 300, 340, 410, 255), (255, 244, 200), 12)
    for x, l, a, c in ((-20, 130, 120, (150, 70, 60)), (250, 110, 150, (134, 58, 56)), (330, 120, 90, (160, 78, 62)), (120, 70, 60, (170, 90, 70))):
        t.pol([(x, hz), (x + 14, hz - a), (x + l * .4, hz - a - 6), (x + l - 16, hz - a + 2), (x + l, hz)], c); t.pol([(x + l * .62, hz - a), (x + l - 16, hz - a + 2), (x + l, hz), (x + l * .7, hz)], escuro(c, .25))
    chao(t, W, H, hz, (196, 120, 74), (92, 46, 44))
    for x, e in ((46, 1.0), (352, .7)):
        c = (22, 74, 62); t.em(x, hz + 26, e); t.ret(-6, -70, 6, 0, c, 6); t.ret(-24, -44, -15, -22, c, 4); t.ret(-24, -30, 0, -22, c, 4); t.ret(15, -56, 24, -32, c, 4); t.ret(0, -40, 24, -32, c, 4); t.em(0, 0, 1)
    t.pol([(0, 508), (W, 508), (W, 604), (0, 604)], (30, 28, 38))
    for y in (512, 597): t.d.rectangle(t.q([(0, y), (W, y + 3)]), fill=(236, 234, 236))
    for x in range(-20, W, 62): t.d.rectangle(t.q([(x, 553), (x + 34, 557)]), fill=(255, 196, 60))
    lado(t.em(196, 580, 1.14), (240, 172, 20)); t.em(0, 0, 1); salvar(t, 'jogo')


def copia():                                # túnel de velocidade
    random.seed(31); t = Tela(W, H, (0, 0, 0, 255)); hz = 330; import math
    ceu(t, W, H, [(14, 6, 38), (44, 12, 78), (14, 6, 34)])
    t.brilho(lambda: t.elip(140, hz - 60, 260, hz + 60, 255), (255, 120, 210), 30, .8)
    for _ in range(150):
        a = random.random() * 2 * math.pi; r0 = 50 + random.random() * 300; r1 = r0 * (1.15 + random.random() * .35); n = .3 + r0 / 260; c = random.choice(((255, 90, 170), (120, 110, 255), (90, 210, 255), (255, 206, 84)))
        dx, dy = math.cos(a), math.sin(a)
        if hz + dy * r0 > hz + 40 and abs(dx) < .75: continue
        t.pol([(200 + dx * r0, hz + dy * r0), (200 + dx * r1 - dy * n, hz + dy * r1 + dx * n), (200 + dx * r1 + dy * n, hz + dy * r1 - dx * n)], lerp((40, 14, 70), c, .35 + r0 / 420))
    pista(t, W, H, hz, 200, 330, (90, 210, 255))
    tras(t.em(200, 586, 1.12), (24, 168, 104), (255, 60, 90), 'SPRUCE'); t.em(0, 0, 1); salvar(t, 'copia')


def fim():                                  # chegada
    random.seed(8); t = Tela(W, H, (0, 0, 0, 255)); hz = 372
    ceu(t, W, hz, [(34, 92, 168), (96, 168, 214), (255, 214, 150), (255, 236, 190)])
    t.brilho(lambda: t.elip(130, 270, 270, 410, 255), (255, 250, 220), 18)
    serras(t, W, hz, ((346, 60, (86, 122, 150)), (366, 34, (46, 92, 84))))
    chao(t, W, H, hz, (58, 118, 72), (22, 54, 44)); pista(t, W, H, hz, 200, 300)
    for x in (18, 370): t.d.rectangle(t.q([(x, 176), (x + 12, 520)]), fill=(222, 224, 232)); t.d.rectangle(t.q([(x + 8, 176), (x + 12, 520)]), fill=(160, 164, 180))
    for i in range(20):
        for k in range(3): t.d.rectangle(t.q([(i * 20, 170 + k * 18), (i * 20 + 20, 188 + k * 18)]), fill=(18, 18, 26) if (i + k) & 1 else (244, 244, 248))
    for _ in range(90):
        x, y, c = random.random() * W, 20 + random.random() * 430, random.choice(((255, 206, 84), (236, 60, 62), (80, 170, 255), (90, 214, 140), (255, 255, 255))); a = random.random() * 4 + 2
        t.pol([(x, y), (x + a, y + 1.5), (x + a - 1.5, y + a), (x - 1.5, y + a - 1.5)], c)
    frente(t.em(200, 592, 1.12), (206, 22, 38)); t.em(0, 0, 1); salvar(t, 'fim')


def pecas():
    t = Tela(220, 70); lado(t.em(110, 60, .5), (206, 22, 38)); t.im.resize((440, 140), Image.LANCZOS).save(os.path.join(OUT, 'carrinho.png'), optimize=True)
    t = Tela(256, 256); t.em(0, 0, 1); f = Tela(256, 256); ceu(f, 256, 256, [(30, 14, 66), (150, 36, 92), (255, 150, 60)])
    f.brilho(lambda: f.elip(70, 90, 186, 206, 255), (255, 214, 120), 12); f.pol([(0, 176), (256, 176), (256, 256), (0, 256)], (24, 16, 38)); tras(f.em(128, 226, 1.0), (206, 22, 38))
    m = Image.new('L', f.im.size, 0); ImageDraw.Draw(m).rounded_rectangle([0, 0, 256 * S - 1, 256 * S - 1], 52 * S, fill=255); f.im.putalpha(ImageChops.multiply(f.im.getchannel('A'), m))
    f.im.resize((256, 256), Image.LANCZOS).save(os.path.join(OUT, 'icone.ico'), sizes=[(k, k) for k in (16, 24, 32, 48, 64, 128, 256)])


os.makedirs(OUT, exist_ok=True)
for f in (inicio, cartao, jogo, copia, fim, pecas): f()
print({n: os.path.getsize(os.path.join(OUT, n)) for n in sorted(os.listdir(OUT))})
