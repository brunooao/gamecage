#!/usr/bin/env python3
"""Desenha os ícones da interface, a moldura de dano e o logo. Uso: python3 Tools/gerar_icones.py"""
import math, random
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

OUT = Path(__file__).resolve().parent.parent / "Assets/Resources/Icons"
N = 512  # desenha grande e reduz, para as bordas saírem lisas
STEEL, LIGHT, DARK = (150, 162, 190), (222, 230, 245), (42, 46, 62)
ORANGE, BLUE, GREEN, PINK = (255, 165, 40), (80, 160, 255), (80, 235, 140), (255, 95, 180)
RED, PURPLE, YELLOW = (240, 70, 85), (190, 100, 255), (255, 215, 80)
INK = (12, 14, 22)


def poly(d, points, fill, width=14):
    d.polygon(points, fill=fill)
    d.line(points + points[:2], fill=INK, width=width, joint="curve")


def rect(d, box, fill, radius=24, width=14):
    d.rounded_rectangle(box, radius, fill=fill, outline=INK, width=width)


def dot(d, x, y, r, fill, width=14):
    d.ellipse((x - r, y - r, x + r, y + r), fill=fill, outline=INK, width=width)


def drill(d):
    rect(d, (150, 60, 362, 230), ORANGE)
    rect(d, (185, 30, 327, 80), STEEL)
    poly(d, [(160, 230), (352, 230), (256, 470)], LIGHT)
    for y in (285, 345, 400):
        half = (470 - y) * 0.4
        d.line((256 - half, y - 15, 256 + half, y + 15), fill=INK, width=14)


def turret(d):
    rect(d, (130, 380, 382, 450), DARK)
    poly(d, [(200, 380), (312, 380), (290, 290), (222, 290)], STEEL)
    rect(d, (130, 140, 320, 310), BLUE, 40)
    rect(d, (300, 165, 460, 210), LIGHT, 10)
    rect(d, (300, 240, 460, 285), LIGHT, 10)
    dot(d, 215, 225, 40, RED)


def generator(d):
    rect(d, (110, 110, 402, 440), STEEL, 50)
    rect(d, (180, 60, 332, 115), DARK)
    poly(d, [(290, 140), (170, 300), (250, 300), (215, 420), (345, 250), (265, 250)], GREEN)


def refinery(d):
    rect(d, (90, 190, 270, 450), STEEL, 70)
    rect(d, (300, 80, 370, 450), DARK)
    rect(d, (390, 260, 440, 450), LIGHT)
    rect(d, (140, 270, 220, 370), PINK)
    for x, y, r in ((335, 55, 30), (395, 45, 22)):
        dot(d, x, y, r, LIGHT, 10)


def belt(d):
    rect(d, (40, 270, 472, 390), DARK, 60)
    for x in (105, 205, 307, 407):
        dot(d, x, 330, 38, STEEL, 12)
    for x, c in ((70, ORANGE), (210, ORANGE), (350, ORANGE)):
        poly(d, [(x, 160), (x + 55, 120), (x + 100, 170), (x + 80, 250), (x + 20, 250)], c)


def excavator(d):
    rect(d, (60, 90, 452, 170), ORANGE)
    rect(d, (80, 160, 130, 450), STEEL, 10)
    rect(d, (382, 160, 432, 450), STEEL, 10)
    rect(d, (180, 160, 332, 280), DARK, 40)
    for x in (190, 240, 290):
        poly(d, [(x, 280), (x + 32, 280), (x + 16, 390)], LIGHT, 10)


def extractor(d):
    rect(d, (90, 410, 420, 460), DARK)
    poly(d, [(190, 415), (322, 415), (276, 160), (236, 160)], STEEL)
    poly(d, [(70, 200), (440, 110), (450, 165), (80, 255)], (80, 215, 240))
    rect(d, (400, 120, 470, 290), (60, 170, 200), 20)
    dot(d, 110, 230, 48, DARK)


def foundry(d):
    rect(d, (90, 70, 180, 230), DARK)
    rect(d, (80, 200, 432, 450), STEEL, 40)
    rect(d, (160, 290, 352, 450), ORANGE, 60)
    poly(d, [(256, 310), (305, 390), (280, 440), (232, 440), (208, 390)], YELLOW, 8)


def borer(d):
    rect(d, (90, 300, 390, 400), (60, 66, 84, 255), radius=40)
    for i in range(3):
        rect(d, (110 + i * 80, 170 - i * 8, 200 + i * 80, 300), (170, 120, 255, 255), radius=30)
    poly(d, [(330, 150), (470, 235), (330, 320)], (205, 212, 230, 255))


def alloy(d):
    poly(d, [(130, 180), (400, 180), (470, 350), (60, 350)], (255, 120, 70))
    poly(d, [(60, 350), (470, 350), (440, 420), (90, 420)], (175, 60, 45))
    d.line((165, 220, 365, 220), fill=(255, 200, 160), width=24)


def bomb(d):
    dot(d, 240, 300, 150, DARK)
    rect(d, (270, 110, 350, 190), STEEL)
    d.arc((300, 40, 440, 190), 180, 300, fill=LIGHT, width=22)
    star(d, 420, 80, 60, YELLOW)
    d.arc((135, 195, 345, 405), 190, 260, fill=LIGHT, width=24)


def star(d, x, y, r, fill):
    points = []
    for i in range(16):
        a, k = i * math.pi / 8, r if i % 2 == 0 else r * 0.45
        points.append((x + math.cos(a) * k, y + math.sin(a) * k))
    poly(d, points, fill, 8)


def scanner(d):
    dot(d, 256, 256, 210, DARK)
    for r in (150, 90):
        d.ellipse((256 - r, 256 - r, 256 + r, 256 + r), outline=GREEN, width=14)
    d.pieslice((66, 66, 446, 446), -80, -20, fill=GREEN)
    dot(d, 175, 300, 28, ORANGE, 8)
    dot(d, 290, 355, 20, ORANGE, 8)


def kit(d):
    rect(d, (190, 70, 322, 150), STEEL)
    rect(d, (60, 130, 452, 440), LIGHT, 50)
    poly(d, [(215, 185), (297, 185), (297, 245), (357, 245), (357, 325), (297, 325), (297, 385), (215, 385),
             (215, 325), (155, 325), (155, 245), (215, 245)], RED)


def weapon(d):
    rect(d, (60, 190, 330, 300), STEEL)
    poly(d, [(110, 300), (210, 300), (175, 440), (85, 440)], DARK)
    rect(d, (320, 215, 430, 275), DARK, 8)
    for x in (130, 190, 250):
        rect(d, (x, 165, x + 35, 325), BLUE, 10, 10)
    star(d, 440, 245, 65, YELLOW)


def ore(d):
    poly(d, [(256, 40), (380, 170), (320, 450), (200, 450), (130, 170)], ORANGE)
    d.polygon([(256, 55), (265, 175), (150, 172)], fill=(255, 215, 130))
    d.polygon([(265, 185), (360, 178), (310, 430)], fill=(205, 110, 20))
    poly(d, [(90, 260), (160, 330), (140, 450), (60, 440), (40, 340)], ORANGE)
    poly(d, [(420, 250), (480, 340), (450, 445), (370, 450), (355, 340)], ORANGE)


def coal(d):
    for points in ([(60, 300), (150, 180), (270, 220), (290, 380), (180, 450), (80, 410)],
                   [(250, 160), (360, 90), (460, 180), (440, 300), (320, 320)],
                   [(280, 330), (420, 300), (470, 400), (380, 460), (290, 430)]):
        poly(d, points, (70, 72, 86))
        d.line(points[1:4], fill=STEEL, width=16)


def copper(d):
    for x, y in ((60, 320), (272, 320), (166, 180)):
        poly(d, [(x + 40, y), (x + 140, y), (x + 180, y + 120), (x, y + 120)], (222, 125, 75))
        d.line((x + 52, y + 24, x + 128, y + 24), fill=(255, 195, 150), width=18)


def heart(d):
    points = []
    for i in range(80):
        t = i * math.tau / 80
        x = 16 * math.sin(t) ** 3
        y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        points.append((256 + x * 13, 235 - y * 13))
    poly(d, points, RED, 18)
    d.arc((110, 110, 240, 240), 170, 260, fill=(255, 180, 185), width=26)


def icons():
    for name, paint in dict(perfuratriz=drill, torre=turret, gerador=generator, refinaria=refinery, esteira=belt,
                            escavadeira=excavator, extrator=extractor, fundicao=foundry, tatu=borer, liga=alloy,
                            carga=bomb, scanner=scanner, kit=kit, arma=weapon, minerio=ore, carvao=coal,
                            cobre=copper, vida=heart).items():
        image = Image.new("RGBA", (N, N))
        paint(ImageDraw.Draw(image))
        image.resize((128, 128), Image.LANCZOS).save(OUT / f"{name}.png")


def vignette():
    """Branco, transparente no meio e opaco nas bordas; o jogo pinta por cima."""
    size = 256
    image = Image.new("RGBA", (size, size))
    for y in range(size):
        for x in range(size):
            d = math.hypot(x / (size - 1) * 2 - 1, y / (size - 1) * 2 - 1)
            a = max(0.0, min(1.0, (d - 0.55) / 0.75))
            image.putpixel((x, y), (255, 255, 255, int(255 * a ** 1.4)))
    image.save(OUT / "moldura.png")


def logo():
    random.seed(7)
    w, h = 1600, 420
    font = ImageFont.truetype("/usr/share/fonts/truetype/google-fonts/Poppins-Bold.ttf", 210)
    mask = Image.new("L", (w, h))
    ImageDraw.Draw(mask).text((w / 2, h / 2), "CORE BREAKER", font=font, anchor="mm", fill=255)
    # Uma rachadura atravessa o nome.
    crack = ImageDraw.Draw(mask)
    points, x = [], w / 2 + 70
    for y in range(60, 381, 40):
        points.append((x + random.uniform(-28, 28), y))
        x -= 13
    crack.line(points, fill=0, width=9)

    fill = Image.new("RGBA", (w, h))
    paint = ImageDraw.Draw(fill)
    stops = [(110, (255, 236, 170)), (210, (255, 150, 40)), (320, (175, 45, 45))]
    for y in range(h):
        lo = stops[0] if y < stops[1][0] else stops[1]
        hi = stops[1] if y < stops[1][0] else stops[2]
        t = max(0.0, min(1.0, (y - lo[0]) / (hi[0] - lo[0])))
        paint.line((0, y, w, y), fill=tuple(int(a + (b - a) * t) for a, b in zip(lo[1], hi[1])) + (255,))

    image = Image.new("RGBA", (w, h))
    glow = mask.filter(ImageFilter.GaussianBlur(22))
    image.paste((255, 90, 20, 255), (0, 0), glow.point(lambda v: int(v * 0.75)))
    edge = mask.filter(ImageFilter.MaxFilter(13))
    image.paste(INK + (255,), (0, 10), edge)
    image.paste(INK + (255,), (0, 0), edge)
    image.paste(fill, (0, 0), mask)
    shine = Image.new("L", (w, h))
    shine.paste(mask, (0, 0))
    shine.paste(0, (0, 6), mask)
    image.paste((255, 250, 225, 255), (0, 0), shine)
    image.resize((800, 210), Image.LANCZOS).save(OUT / "logo.png")


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    icons()
    vignette()
    logo()
    print("ok")
