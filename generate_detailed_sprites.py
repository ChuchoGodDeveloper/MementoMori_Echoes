import os
import math
from PIL import Image, ImageDraw

base_dir = 
        $rel = import os
import math
from PIL import Image, ImageDraw

base_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "Assets", "_Project", "Sprites")

def make_sheet(rel_path, w, h, frames, draw_fn):
    img = Image.new("RGBA", (w * frames, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for i in range(frames):
        draw_fn(d, i * w, 0, i, frames, w, h)
    full = os.path.join(base_dir, rel_path)
    os.makedirs(os.path.dirname(full), exist_ok=True)
    img.save(full)

def draw_lumen_base(d, cx, cy, f, action):
    # Capa rasgada con bordes etÃ©reos cian/violeta
    bob = int(math.sin(f * math.pi / 3.0) * 2) if action == "idle" else 0
    tilt = 4 if action == "run" else (6 if action == "dash" else (-3 if action == "hurt" else 0))
    cy += bob

    if action == "dash":
        for t in range(1, 4):
            alpha = int(130 / t)
            tx = cx - t * 8
            d.ellipse([tx - 10, cy - 14, tx + 8, cy + 16], fill=(56, 189, 248, alpha))
            d.ellipse([tx - 12, cy - 10, tx + 4, cy + 12], fill=(139, 92, 246, alpha // 2))

    if action == "death":
        alpha = max(30, 255 - f * 42)
        spread = f * 4
        d.ellipse([cx - 10 - spread, cy - 12, cx + 10 + spread, cy + 14], fill=(38, 42, 62, alpha))
        for p in range(6):
            px = cx + int(math.cos(p + f) * (6 + spread))
            py = cy - f * 4 + (p % 3) * 4
            d.ellipse([px - 2, py - 2, px + 2, py + 2], fill=(103, 232, 249, alpha))
        return

    # TÃºnica / capa principal
    cloak_flare = 4 if action in ("jump", "fall") else (f % 2) * 2
    d.polygon([
        (cx - 8 + tilt, cy - 4), (cx + 8 + tilt, cy - 4),
        (cx + 13 + cloak_flare, cy + 20), (cx + 5, cy + 17),
        (cx, cy + 22), (cx - 6, cy + 17),
        (cx - 13 - cloak_flare, cy + 20)
    ], fill=(28, 32, 48, 255))
    # Borde etÃ©reo cian/violeta en la capa
    d.line([(cx - 13 - cloak_flare, cy + 20), (cx, cy + 22), (cx + 13 + cloak_flare, cy + 20)], fill=(124, 58, 237, 200), width=2)
    d.line([(cx - 12 - cloak_flare, cy + 18), (cx, cy + 20), (cx + 12 + cloak_flare, cy + 18)], fill=(56, 189, 248, 170), width=1)

    # Capucha gÃ³tica
    hx = cx + tilt
    hy = cy - 14
    d.polygon([
        (hx - 9, hy + 10), (hx - 10, hy), (hx - 4, hy - 10),
        (hx + 5, hy - 10), (hx + 10, hy), (hx + 9, hy + 10)
    ], fill=(20, 23, 34, 255))
    d.ellipse([hx - 6, hy - 5, hx + 6, hy + 7], fill=(8, 10, 16, 255))
    # Ojos luminosos expresivos
    eye_col = (255, 80, 100, 255) if action == "hurt" else (125, 249, 255, 255)
    d.ellipse([hx - 4, hy - 1, hx - 1, hy + 2], fill=eye_col)
    d.ellipse([hx + 1, hy - 1, hx + 4, hy + 2], fill=eye_col)

    # NÃºcleo de Memoria pulsante en el pecho
    pulse = 1 if f % 2 == 0 else 0
    d.ellipse([cx - 5 - pulse, cy - 1 - pulse, cx + 5 + pulse, cy + 9 + pulse], fill=(34, 211, 238, 130))
    d.ellipse([cx - 3, cy + 1, cx + 3, cy + 7], fill=(224, 255, 255, 255))

def draw_lumen_action(action):
    def _fn(d, ox, oy, f, total, w, h):
        cx, cy = ox + w // 2, oy + h // 2 + 2
        if action == "run":
            cy += (f % 2) * 2 - 1
        elif action == "jump":
            cy -= 3 - (f % 2)
        elif action == "fall":
            cy += 2 + (f % 2)
        draw_lumen_base(d, cx, cy, f, action)

        prog = f / max(1, total - 1)
        if action == "attack_h":
            ax = cx + int(10 + prog * 18)
            ay = cy - int(14 - prog * 22)
            d.line([(cx + 2, cy + 4), (ax, ay)], fill=(220, 230, 245, 255), width=2)
            d.polygon([(ax, ay), (ax + 14, ay - 6), (ax + 16, ay + 6), (ax + 4, ay + 6)], fill=(56, 238, 224, 240))
            d.arc([cx - 4, cy - 22, cx + 34, cy + 22], start=285, end=75, fill=(103, 232, 249, 200), width=3)
        elif action == "attack_up":
            ax = cx + int(-12 + prog * 24)
            ay = cy - 24
            d.line([(cx, cy - 4), (ax, ay)], fill=(220, 230, 245, 255), width=2)
            d.polygon([(ax, ay), (ax - 6, ay - 12), (ax + 8, ay - 10)], fill=(56, 238, 224, 240))
            d.arc([cx - 22, cy - 38, cx + 22, cy + 2], start=200, end=340, fill=(103, 232, 249, 200), width=3)
        elif action == "attack_down":
            ax = cx + int(-12 + prog * 24)
            ay = cy + 26
            d.line([(cx, cy + 4), (ax, ay)], fill=(220, 230, 245, 255), width=2)
            d.polygon([(ax, ay), (ax - 6, ay + 12), (ax + 8, ay + 10)], fill=(56, 238, 224, 240))
            d.arc([cx - 22, cy, cx + 22, cy + 38], start=20, end=160, fill=(103, 232, 249, 200), width=3)
        elif action == "cast":
            r = 4 + (f % 3) * 2
            d.ellipse([cx + 12 - r, cy - 2 - r, cx + 12 + r, cy - 2 + r], fill=(56, 189, 248, 170))
            d.ellipse([cx + 9, cy - 5, cx + 15, cy + 1], fill=(255, 255, 255, 255))
    return _fn

for act, w, h in [
    ("idle", 64, 64), ("run", 64, 64), ("jump", 64, 64), ("fall", 64, 64),
    ("dash", 64, 64), ("attack_h", 80, 64), ("attack_up", 64, 80),
    ("attack_down", 64, 80), ("cast", 64, 64), ("hurt", 64, 64), ("death", 64, 64)
]:
    make_sheet(f"Characters/Lumen/lumen_{act}.png", w, h, 6, draw_lumen_action(act))

# El GuardiÃ¡n (64x64, 6 frames)
def draw_guardian(talking):
    def _fn(d, ox, oy, f, total, w, h):
        cx, cy = ox + 32, oy + 34 + int(math.sin(f * math.pi / 3.0) * 2)
        # TÃºnica ornamentada alta
        d.polygon([(cx - 14, cy + 24), (cx - 10, cy - 12), (cx, cy - 24), (cx + 10, cy - 12), (cx + 14, cy + 24)], fill=(20, 22, 30, 255))
        d.line([(cx, cy - 10), (cx, cy + 24)], fill=(234, 179, 8, 140), width=2)
        # CrÃ¡neo de cuervo
        d.polygon([(cx - 7, cy - 22), (cx + 7, cy - 22), (cx + 9, cy - 10), (cx, cy - 2), (cx - 9, cy - 10)], fill=(232, 224, 198, 255))
        d.polygon([(cx - 3, cy - 10), (cx + 3, cy - 10), (cx, cy + 4)], fill=(160, 148, 120, 255))
        d.point((cx - 4, cy - 16), fill=(250, 204, 21, 255))
        d.point((cx + 4, cy - 16), fill=(250, 204, 21, 255))
        # BÃ¡culo y farol flotante
        sx = cx + 16
        sy_off = -6 - (f % 3) * 2 if talking else 0
        d.line([(sx, cy + 24), (sx, cy - 14 + sy_off)], fill=(120, 100, 75, 255), width=2)
        d.ellipse([sx - 5, cy - 22 + sy_off, sx + 5, cy - 12 + sy_off], fill=(250, 204, 21, 160))
        d.ellipse([sx - 2, cy - 19 + sy_off, sx + 2, cy - 15 + sy_off], fill=(255, 255, 220, 255))
    return _fn

make_sheet("Characters/guardian_idle.png", 64, 64, 6, draw_guardian(False))
make_sheet("Characters/guardian_talking.png", 64, 64, 6, draw_guardian(True))

# Sombra Menor (64x64, 6 frames) - RediseÃ±o Fase 8B
def draw_shadow(state):
    def _fn(d, ox, oy, f, total, w, h):
        cx, cy = ox + 32, oy + 40
        if state == "death":
            a = max(20, 255 - f * 44)
            d.ellipse([cx - 14 - f * 3, cy - 8, cx + 14 + f * 3, cy + 10], fill=(20, 15, 26, a))
            for k in range(5):
                px = cx + int(math.cos(k * 1.3 + f) * (8 + f * 4))
                py = cy - f * 3 + (k % 3) * 3
                d.ellipse([px - 2, py - 2, px + 2, py + 2], fill=(225, 29, 72, a))
            return

        crouch = 4 if state == "telegraph" else 0
        stretch = 6 if state == "attack" else 0
        bob = (f % 2) * 2 - 1 if state == "patrol" else 0
        cy += bob

        body_col = (220, 50, 50, 255) if state == "hurt" else ((65, 20, 32, 255) if state == "telegraph" else (14, 12, 20, 255))
        rim_col = (255, 110, 140, 220) if state in ("telegraph", "attack") else (168, 85, 247, 175)

        # Estela oscura y zarcillos de humo
        for t in range(1, 4):
            alpha = max(35, 140 - t * 35)
            d.ellipse([cx - 18 - t * 4, cy - 10 + t, cx - 2 - t * 2, cy + 8 - t], fill=(35, 18, 48, alpha))
        d.line([(cx - 12, cy - 6), (cx - 22, cy - 18 - (f % 2) * 3)], fill=(65, 28, 82, 210), width=2)
        d.line([(cx - 4, cy - 11), (cx - 12, cy - 23 + (f % 2) * 3)], fill=(65, 28, 82, 210), width=2)

        # Torso bestial encorvado + contorno luminoso
        d.ellipse([cx - 17 - stretch, cy - 13 + crouch, cx + 17 + stretch, cy + 11], fill=rim_col)
        d.ellipse([cx - 15 - stretch, cy - 11 + crouch, cx + 15 + stretch, cy + 10], fill=body_col)
        # Espinas dorsales
        for sp in (-10, -3, 4):
            d.polygon([(cx + sp - 2, cy - 11 + crouch), (cx + sp, cy - 18 + crouch), (cx + sp + 3, cy - 10 + crouch)], fill=(42, 24, 52, 255))

        # Cabeza y mandÃ­bula espectral
        hx = cx + 10 + stretch
        hy = cy - 4 + crouch
        d.polygon([(hx - 7, hy - 8), (hx + 9, hy - 5), (hx + 11, hy + 2), (hx - 4, hy + 4)], fill=body_col)
        d.line([(hx - 6, hy - 8), (hx + 9, hy - 5)], fill=rim_col, width=1)
        # MandÃ­bula inferior con colmillos
        jaw_open = 4 if state in ("telegraph", "attack") else 1
        d.polygon([(hx - 3, hy + 3 + jaw_open), (hx + 10, hy + 2 + jaw_open), (hx + 6, hy + 7 + jaw_open)], fill=(26, 20, 34, 255))
        for tx in (hx + 1, hx + 5, hx + 8):
            d.line([(tx, hy + 2), (tx, hy + 4 + jaw_open)], fill=(235, 240, 250, 255), width=1)

        # Ojos carmesÃ­ brillantes
        eye = (255, 200, 70, 255) if state == "telegraph" else (255, 35, 75, 255)
        d.ellipse([hx - 2, hy - 4, hx + 2, hy - 1], fill=eye)
        d.ellipse([hx + 3, hy - 4, hx + 6, hy - 1], fill=eye)

        # Garras afiladas (delanteras y traseras)
        step = (f % 2) * 4 - 2
        d.line([(cx - 10, cy + 8), (cx - 14 + step, cy + 18)], fill=(195, 205, 225, 255), width=2)
        d.line([(cx + 9 + stretch, cy + 6), (cx + 15 + stretch - step, cy + 18)], fill=(230, 238, 255, 255), width=2)
        d.line([(cx + 12 + stretch, cy + 4), (cx + 20 + stretch, cy + 12)], fill=(244, 63, 94, 230), width=2)
    return _fn

for st in ["patrol", "telegraph", "attack", "hurt", "death"]:
    make_sheet(f"Characters/Enemies/shadow_{st}.png", 64, 64, 6, draw_shadow(st))

# Corruptor (64x64, 6 frames) - RediseÃ±o Fase 8B
def draw_corruptor(state):
    def _fn(d, ox, oy, f, total, w, h):
        cx, cy = ox + 32, oy + 30 + int(math.sin(f * math.pi / 3.0) * 3)
        if state == "death":
            a = max(20, 255 - f * 44)
            d.ellipse([cx - 14 - f * 3, cy - 14 - f * 3, cx + 14 + f * 3, cy + 14 + f * 3], fill=(109, 40, 217, a))
            return
        wing_span = 24 if state in ("telegraph", "attack") else 17 + (f % 2) * 3
        aura = (255, 80, 100, 195) if state == "hurt" else ((216, 180, 254, 215) if state == "telegraph" else (139, 92, 246, 165))
        rim = (232, 121, 249, 220) if state in ("telegraph", "attack") else (167, 139, 250, 190)

        # Alas sombrÃ­as articuladas con plumas rasgadas
        for s in (-1, 1):
            d.polygon([
                (cx + s * 6, cy - 5),
                (cx + s * wing_span, cy - 18),
                (cx + s * (wing_span + 2), cy - 4),
                (cx + s * (wing_span - 5), cy + 8),
                (cx + s * (wing_span - 10), cy + 2)
            ], fill=(34, 14, 72, 230))
            d.line([(cx + s * 6, cy - 5), (cx + s * wing_span, cy - 18)], fill=rim, width=1)

        # TÃºnica rasgada con capas y flecos
        d.polygon([
            (cx - 11, cy - 15), (cx, cy - 22), (cx + 11, cy - 15),
            (cx + 14, cy + 12), (cx + 8, cy + 22), (cx + 2, cy + 15),
            (cx - 2, cy + 23), (cx - 8, cy + 15), (cx - 14, cy + 12)
        ], fill=(22, 16, 38, 255))
        d.line([(cx - 11, cy - 15), (cx, cy - 22), (cx + 11, cy - 15)], fill=rim, width=1)
        # Capucha profunda y ojos arcanos
        d.ellipse([cx - 7, cy - 17, cx + 7, cy - 5], fill=(8, 6, 16, 255))
        d.point((cx - 3, cy - 11), fill=(240, 171, 252, 255))
        d.point((cx + 3, cy - 11), fill=(240, 171, 252, 255))

        # NÃºcleo arcano pulsante + runas orbitales
        pulse = 1 if f % 2 == 0 else 0
        d.ellipse([cx - 8 - pulse, cy - 5 - pulse, cx + 8 + pulse, cy + 11 + pulse], fill=aura)
        d.ellipse([cx - 4, cy - 1, cx + 4, cy + 7], fill=(250, 232, 255, 255))
        ang = f * math.pi / 3.0
        ox1, oy1 = cx + int(math.cos(ang) * 11), cy + 3 + int(math.sin(ang) * 6)
        d.ellipse([ox1 - 2, oy1 - 2, ox1 + 2, oy1 + 2], fill=(217, 70, 239, 240))
    return _fn

for st in ["idle", "telegraph", "attack", "hurt", "death"]:
    make_sheet(f"Characters/Enemies/corruptor_{st}.png", 64, 64, 6, draw_corruptor(st))

# Centinela UmbrÃ­o (64x64, 6 frames) - Nuevo enemigo Fase 8B con Escudo Frontal
def draw_sentinel(state):
    def _fn(d, ox, oy, f, total, w, h):
        cx, cy = ox + 32, oy + 35
        if state == "death":
            a = max(20, 255 - f * 44)
            d.rectangle([cx - 12 - f * 2, cy - 14 + f * 3, cx + 12 + f * 2, cy + 16], fill=(30, 24, 42, a))
            return
        bob = (f % 2) if state in ("patrol", "guard") else 0
        cy += bob
        body_col = (210, 55, 65, 255) if state == "hurt" else ((180, 145, 50, 255) if state == "stunned" else (24, 22, 36, 255))
        rim_col = (250, 204, 21, 230) if state == "stunned" else ((244, 63, 94, 220) if state in ("telegraph", "attack") else (139, 92, 246, 200))

        # Capa y armadura pesada
        d.polygon([(cx - 14, cy + 20), (cx - 10, cy - 12), (cx + 8, cy - 12), (cx + 12, cy + 20)], fill=body_col)
        d.rectangle([cx - 9, cy - 10, cx + 7, cy + 14], fill=(38, 34, 54, 255), outline=rim_col, width=1)
        # Yelmo con cuernos
        d.polygon([(cx - 7, cy - 12), (cx - 8, cy - 22), (cx + 6, cy - 22), (cx + 7, cy - 12)], fill=(32, 28, 46, 255))
        d.line([(cx - 7, cy - 20), (cx - 12, cy - 27)], fill=(210, 215, 230, 255), width=2)
        d.line([(cx + 5, cy - 20), (cx + 10, cy - 27)], fill=(210, 215, 230, 255), width=2)
        eye_col = (250, 204, 21, 255) if state == "stunned" else (244, 63, 94, 255)
        d.rectangle([cx + 1, cy - 18, cx + 5, cy - 16], fill=eye_col)

        # Alabarda / EspadÃ³n
        if state == "attack":
            d.line([(cx + 4, cy + 2), (cx + 28, cy - 2)], fill=(220, 230, 245, 255), width=3)
            d.polygon([(cx + 24, cy - 8), (cx + 30, cy - 2), (cx + 24, cy + 4)], fill=(244, 63, 94, 245))
        elif state == "telegraph":
            d.line([(cx - 2, cy - 4), (cx - 18, cy - 24)], fill=(220, 230, 245, 255), width=3)
        else:
            d.line([(cx - 8, cy + 12), (cx - 14, cy - 20)], fill=(195, 205, 225, 255), width=2)

        # Escudo frontal de obsidiana (baja cuando estÃ¡ aturdido o atacando)
        if state != "stunned":
            sx = cx + 11 if state != "attack" else cx + 7
            d.polygon([
                (sx - 4, cy - 14), (sx + 6, cy - 11),
                (sx + 6, cy + 11), (sx - 2, cy + 17), (sx - 5, cy + 10)
            ], fill=(18, 16, 28, 255), outline=(168, 85, 247, 255) if state == "guard" else rim_col, width=2)
            d.line([(sx + 1, cy - 8), (sx + 1, cy + 10)], fill=(244, 63, 94, 220), width=2)
        else:
            # Estrellas de aturdimiento al romper guardia
            ang = f * math.pi / 3.0
            d.ellipse([cx + int(math.cos(ang) * 9) - 2, cy - 26 - 2, cx + int(math.cos(ang) * 9) + 2, cy - 26 + 2], fill=(250, 204, 21, 255))
            d.ellipse([cx - int(math.cos(ang) * 9) - 2, cy - 24 - 2, cx - int(math.cos(ang) * 9) + 2, cy - 24 + 2], fill=(250, 204, 21, 255))
    return _fn

for st in ["patrol", "guard", "telegraph", "attack", "stunned", "hurt", "death"]:
    make_sheet(f"Characters/Enemies/sentinel_{st}.png", 64, 64, 6, draw_sentinel(st))

# La Sombra Mayor (128x128, 6 frames)
def draw_boss(state):
    def _fn(d, ox, oy, f, total, w, h):
        cx, cy = ox + 64, oy + 66 + int(math.sin(f * math.pi / 3.0) * 3)
        if state == "death":
            a = max(20, 255 - f * 44)
            d.ellipse([cx - 38 - f * 6, cy - 38 - f * 6, cx + 38 + f * 6, cy + 38 + f * 6], fill=(120, 20, 40, a))
            return
        arm_lift = -18 if state == "telegraph" else (12 if state == "attack" else (f % 2) * 4)
        core_col = (255, 200, 120, 255) if state == "telegraph" else (244, 63, 94, 255)
        body_col = (180, 40, 55, 255) if state == "hurt" else (16, 14, 24, 255)

        for s in (-1, 1):
            d.polygon([(cx + s * 18, cy - 14), (cx + s * 48, cy - 28 + arm_lift), (cx + s * 54, cy - 10 + arm_lift), (cx + s * 22, cy + 4)], fill=body_col)
            d.line([(cx + s * 48, cy - 28 + arm_lift), (cx + s * 58, cy - 34 + arm_lift)], fill=(244, 63, 94, 255), width=3)
            d.polygon([(cx + s * 18, cy + 8), (cx + s * 46, cy + 24), (cx + s * 38, cy + 38), (cx + s * 14, cy + 20)], fill=(24, 18, 34, 255))

        # Torso y corona espectral
        d.polygon([(cx - 24, cy - 26), (cx + 24, cy - 26), (cx + 28, cy + 28), (cx, cy + 44), (cx - 28, cy + 28)], fill=body_col)
        for spike_x in (-16, -8, 0, 8, 16):
            d.polygon([(cx + spike_x - 4, cy - 42), (cx + spike_x, cy - 58), (cx + spike_x + 4, cy - 42)], fill=(225, 29, 72, 230))
        d.polygon([(cx - 18, cy - 44), (cx + 18, cy - 44), (cx + 20, cy - 24), (cx, cy - 14), (cx - 20, cy - 24)], fill=(215, 208, 196, 255))
        d.ellipse([cx - 12, cy - 36, cx - 4, cy - 28], fill=(255, 30, 60, 255))
        d.ellipse([cx + 4, cy - 36, cx + 12, cy - 28], fill=(255, 30, 60, 255))
        d.ellipse([cx - 12, cy - 6, cx + 12, cy + 18], fill=core_col)
        d.ellipse([cx - 6, cy, cx + 6, cy + 12], fill=(255, 230, 235, 255))
    return _fn

for st in ["idle", "telegraph", "attack", "hurt", "death"]:
    make_sheet(f"Characters/Enemies/boss_{st}.png", 128, 128, 6, draw_boss(st))

# Props interactivos (6 frames)
def draw_lantern(ignite):
    def _fn(d, ox, oy, f, total, w, h):
        cx = ox + 24
        d.rectangle([cx - 8, 52, cx + 8, 60], fill=(45, 52, 66, 255))
        d.rectangle([cx - 2, 38, cx + 2, 52], fill=(60, 68, 82, 255))
        d.polygon([(cx - 10, 18), (cx + 10, 18), (cx + 8, 38), (cx - 8, 38)], fill=(28, 34, 46, 255))
        d.polygon([(cx - 12, 18), (cx + 12, 18), (cx, 10)], fill=(75, 85, 100, 255))
        fh = (f % 3) * 3 + (6 if ignite else 0)
        col = (125, 249, 255, 230) if ignite else (34, 211, 238, 210)
        d.ellipse([cx - 6 - (2 if ignite else 0), 22 - fh, cx + 6 + (2 if ignite else 0), 34], fill=col)
        d.ellipse([cx - 3, 25 - fh // 2, cx + 3, 33], fill=(255, 255, 255, 255))
    return _fn

make_sheet("Environment/blue_lantern.png", 48, 64, 6, draw_lantern(False))
make_sheet("Environment/blue_lantern_ignite.png", 48, 64, 6, draw_lantern(True))

def draw_fragment(d, ox, oy, f, total, w, h):
    cx, cy = ox + 24, oy + 24 + int(math.sin(f * math.pi / 3.0) * 3)
    width_x = max(3, int(abs(math.cos(f * math.pi / 6.0)) * 10))
    d.ellipse([cx - 14, cy - 14, cx + 14, cy + 14], fill=(56, 189, 248, 70))
    d.polygon([(cx, cy - 12), (cx + width_x, cy), (cx, cy + 12), (cx - width_x, cy)], fill=(186, 230, 253, 255))
    d.line([(cx, cy - 12), (cx, cy + 12)], fill=(255, 255, 255, 255), width=2)

make_sheet("Environment/memory_fragment.png", 48, 48, 6, draw_fragment)

def draw_rune(active):
    def _fn(d, ox, oy, f, total, w, h):
        cx, cy = ox + 24, oy + 24
        d.ellipse([cx - 16, cy - 16, cx + 16, cy + 16], fill=(38, 42, 54, 255))
        d.ellipse([cx - 13, cy - 13, cx + 13, cy + 13], fill=(20, 22, 30, 255))
        glow = (34, 211, 238, 255) if active else (245, 158, 11, 180 + (f % 2) * 50)
        d.line([(cx, cy - 10), (cx, cy + 10)], fill=glow, width=2)
        d.line([(cx - 7, cy - 3), (cx + 7, cy - 3)], fill=glow, width=2)
        d.line([(cx - 5, cy + 4), (cx + 5, cy + 4)], fill=glow, width=2)
    return _fn

make_sheet("Environment/rune_switch_idle.png", 48, 48, 6, draw_rune(False))
make_sheet("Environment/rune_switch_active.png", 48, 48, 6, draw_rune(True))

print("All detailed 6-frame Phase 7B spritesheets generated!")
.Groups[1].Value -replace '\\', '", "'
        'os.path.join(os.path.dirname(os.path.abspath(__file__)), "' + $rel + '")'
    

def make_sheet(rel_path, w, h, frames, draw_fn):
    img = Image.new("RGBA", (w * frames, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for i in range(frames):
        draw_fn(d, i * w, 0, i, frames, w, h)
    full = os.path.join(base_dir, rel_path)
    os.makedirs(os.path.dirname(full), exist_ok=True)
    img.save(full)

def draw_lumen_base(d, cx, cy, f, action):
    # Capa rasgada con bordes etÃ©reos cian/violeta
    bob = int(math.sin(f * math.pi / 3.0) * 2) if action == "idle" else 0
    tilt = 4 if action == "run" else (6 if action == "dash" else (-3 if action == "hurt" else 0))
    cy += bob

    if action == "dash":
        for t in range(1, 4):
            alpha = int(130 / t)
            tx = cx - t * 8
            d.ellipse([tx - 10, cy - 14, tx + 8, cy + 16], fill=(56, 189, 248, alpha))
            d.ellipse([tx - 12, cy - 10, tx + 4, cy + 12], fill=(139, 92, 246, alpha // 2))

    if action == "death":
        alpha = max(30, 255 - f * 42)
        spread = f * 4
        d.ellipse([cx - 10 - spread, cy - 12, cx + 10 + spread, cy + 14], fill=(38, 42, 62, alpha))
        for p in range(6):
            px = cx + int(math.cos(p + f) * (6 + spread))
            py = cy - f * 4 + (p % 3) * 4
            d.ellipse([px - 2, py - 2, px + 2, py + 2], fill=(103, 232, 249, alpha))
        return

    # TÃºnica / capa principal
    cloak_flare = 4 if action in ("jump", "fall") else (f % 2) * 2
    d.polygon([
        (cx - 8 + tilt, cy - 4), (cx + 8 + tilt, cy - 4),
        (cx + 13 + cloak_flare, cy + 20), (cx + 5, cy + 17),
        (cx, cy + 22), (cx - 6, cy + 17),
        (cx - 13 - cloak_flare, cy + 20)
    ], fill=(28, 32, 48, 255))
    # Borde etÃ©reo cian/violeta en la capa
    d.line([(cx - 13 - cloak_flare, cy + 20), (cx, cy + 22), (cx + 13 + cloak_flare, cy + 20)], fill=(124, 58, 237, 200), width=2)
    d.line([(cx - 12 - cloak_flare, cy + 18), (cx, cy + 20), (cx + 12 + cloak_flare, cy + 18)], fill=(56, 189, 248, 170), width=1)

    # Capucha gÃ³tica
    hx = cx + tilt
    hy = cy - 14
    d.polygon([
        (hx - 9, hy + 10), (hx - 10, hy), (hx - 4, hy - 10),
        (hx + 5, hy - 10), (hx + 10, hy), (hx + 9, hy + 10)
    ], fill=(20, 23, 34, 255))
    d.ellipse([hx - 6, hy - 5, hx + 6, hy + 7], fill=(8, 10, 16, 255))
    # Ojos luminosos expresivos
    eye_col = (255, 80, 100, 255) if action == "hurt" else (125, 249, 255, 255)
    d.ellipse([hx - 4, hy - 1, hx - 1, hy + 2], fill=eye_col)
    d.ellipse([hx + 1, hy - 1, hx + 4, hy + 2], fill=eye_col)

    # NÃºcleo de Memoria pulsante en el pecho
    pulse = 1 if f % 2 == 0 else 0
    d.ellipse([cx - 5 - pulse, cy - 1 - pulse, cx + 5 + pulse, cy + 9 + pulse], fill=(34, 211, 238, 130))
    d.ellipse([cx - 3, cy + 1, cx + 3, cy + 7], fill=(224, 255, 255, 255))

def draw_lumen_action(action):
    def _fn(d, ox, oy, f, total, w, h):
        cx, cy = ox + w // 2, oy + h // 2 + 2
        if action == "run":
            cy += (f % 2) * 2 - 1
        elif action == "jump":
            cy -= 3 - (f % 2)
        elif action == "fall":
            cy += 2 + (f % 2)
        draw_lumen_base(d, cx, cy, f, action)

        prog = f / max(1, total - 1)
        if action == "attack_h":
            ax = cx + int(10 + prog * 18)
            ay = cy - int(14 - prog * 22)
            d.line([(cx + 2, cy + 4), (ax, ay)], fill=(220, 230, 245, 255), width=2)
            d.polygon([(ax, ay), (ax + 14, ay - 6), (ax + 16, ay + 6), (ax + 4, ay + 6)], fill=(56, 238, 224, 240))
            d.arc([cx - 4, cy - 22, cx + 34, cy + 22], start=285, end=75, fill=(103, 232, 249, 200), width=3)
        elif action == "attack_up":
            ax = cx + int(-12 + prog * 24)
            ay = cy - 24
            d.line([(cx, cy - 4), (ax, ay)], fill=(220, 230, 245, 255), width=2)
            d.polygon([(ax, ay), (ax - 6, ay - 12), (ax + 8, ay - 10)], fill=(56, 238, 224, 240))
            d.arc([cx - 22, cy - 38, cx + 22, cy + 2], start=200, end=340, fill=(103, 232, 249, 200), width=3)
        elif action == "attack_down":
            ax = cx + int(-12 + prog * 24)
            ay = cy + 26
            d.line([(cx, cy + 4), (ax, ay)], fill=(220, 230, 245, 255), width=2)
            d.polygon([(ax, ay), (ax - 6, ay + 12), (ax + 8, ay + 10)], fill=(56, 238, 224, 240))
            d.arc([cx - 22, cy, cx + 22, cy + 38], start=20, end=160, fill=(103, 232, 249, 200), width=3)
        elif action == "cast":
            r = 4 + (f % 3) * 2
            d.ellipse([cx + 12 - r, cy - 2 - r, cx + 12 + r, cy - 2 + r], fill=(56, 189, 248, 170))
            d.ellipse([cx + 9, cy - 5, cx + 15, cy + 1], fill=(255, 255, 255, 255))
    return _fn

for act, w, h in [
    ("idle", 64, 64), ("run", 64, 64), ("jump", 64, 64), ("fall", 64, 64),
    ("dash", 64, 64), ("attack_h", 80, 64), ("attack_up", 64, 80),
    ("attack_down", 64, 80), ("cast", 64, 64), ("hurt", 64, 64), ("death", 64, 64)
]:
    make_sheet(f"Characters/Lumen/lumen_{act}.png", w, h, 6, draw_lumen_action(act))

# El GuardiÃ¡n (64x64, 6 frames)
def draw_guardian(talking):
    def _fn(d, ox, oy, f, total, w, h):
        cx, cy = ox + 32, oy + 34 + int(math.sin(f * math.pi / 3.0) * 2)
        # TÃºnica ornamentada alta
        d.polygon([(cx - 14, cy + 24), (cx - 10, cy - 12), (cx, cy - 24), (cx + 10, cy - 12), (cx + 14, cy + 24)], fill=(20, 22, 30, 255))
        d.line([(cx, cy - 10), (cx, cy + 24)], fill=(234, 179, 8, 140), width=2)
        # CrÃ¡neo de cuervo
        d.polygon([(cx - 7, cy - 22), (cx + 7, cy - 22), (cx + 9, cy - 10), (cx, cy - 2), (cx - 9, cy - 10)], fill=(232, 224, 198, 255))
        d.polygon([(cx - 3, cy - 10), (cx + 3, cy - 10), (cx, cy + 4)], fill=(160, 148, 120, 255))
        d.point((cx - 4, cy - 16), fill=(250, 204, 21, 255))
        d.point((cx + 4, cy - 16), fill=(250, 204, 21, 255))
        # BÃ¡culo y farol flotante
        sx = cx + 16
        sy_off = -6 - (f % 3) * 2 if talking else 0
        d.line([(sx, cy + 24), (sx, cy - 14 + sy_off)], fill=(120, 100, 75, 255), width=2)
        d.ellipse([sx - 5, cy - 22 + sy_off, sx + 5, cy - 12 + sy_off], fill=(250, 204, 21, 160))
        d.ellipse([sx - 2, cy - 19 + sy_off, sx + 2, cy - 15 + sy_off], fill=(255, 255, 220, 255))
    return _fn

make_sheet("Characters/guardian_idle.png", 64, 64, 6, draw_guardian(False))
make_sheet("Characters/guardian_talking.png", 64, 64, 6, draw_guardian(True))

# Sombra Menor (64x64, 6 frames) - RediseÃ±o Fase 8B
def draw_shadow(state):
    def _fn(d, ox, oy, f, total, w, h):
        cx, cy = ox + 32, oy + 40
        if state == "death":
            a = max(20, 255 - f * 44)
            d.ellipse([cx - 14 - f * 3, cy - 8, cx + 14 + f * 3, cy + 10], fill=(20, 15, 26, a))
            for k in range(5):
                px = cx + int(math.cos(k * 1.3 + f) * (8 + f * 4))
                py = cy - f * 3 + (k % 3) * 3
                d.ellipse([px - 2, py - 2, px + 2, py + 2], fill=(225, 29, 72, a))
            return

        crouch = 4 if state == "telegraph" else 0
        stretch = 6 if state == "attack" else 0
        bob = (f % 2) * 2 - 1 if state == "patrol" else 0
        cy += bob

        body_col = (220, 50, 50, 255) if state == "hurt" else ((65, 20, 32, 255) if state == "telegraph" else (14, 12, 20, 255))
        rim_col = (255, 110, 140, 220) if state in ("telegraph", "attack") else (168, 85, 247, 175)

        # Estela oscura y zarcillos de humo
        for t in range(1, 4):
            alpha = max(35, 140 - t * 35)
            d.ellipse([cx - 18 - t * 4, cy - 10 + t, cx - 2 - t * 2, cy + 8 - t], fill=(35, 18, 48, alpha))
        d.line([(cx - 12, cy - 6), (cx - 22, cy - 18 - (f % 2) * 3)], fill=(65, 28, 82, 210), width=2)
        d.line([(cx - 4, cy - 11), (cx - 12, cy - 23 + (f % 2) * 3)], fill=(65, 28, 82, 210), width=2)

        # Torso bestial encorvado + contorno luminoso
        d.ellipse([cx - 17 - stretch, cy - 13 + crouch, cx + 17 + stretch, cy + 11], fill=rim_col)
        d.ellipse([cx - 15 - stretch, cy - 11 + crouch, cx + 15 + stretch, cy + 10], fill=body_col)
        # Espinas dorsales
        for sp in (-10, -3, 4):
            d.polygon([(cx + sp - 2, cy - 11 + crouch), (cx + sp, cy - 18 + crouch), (cx + sp + 3, cy - 10 + crouch)], fill=(42, 24, 52, 255))

        # Cabeza y mandÃ­bula espectral
        hx = cx + 10 + stretch
        hy = cy - 4 + crouch
        d.polygon([(hx - 7, hy - 8), (hx + 9, hy - 5), (hx + 11, hy + 2), (hx - 4, hy + 4)], fill=body_col)
        d.line([(hx - 6, hy - 8), (hx + 9, hy - 5)], fill=rim_col, width=1)
        # MandÃ­bula inferior con colmillos
        jaw_open = 4 if state in ("telegraph", "attack") else 1
        d.polygon([(hx - 3, hy + 3 + jaw_open), (hx + 10, hy + 2 + jaw_open), (hx + 6, hy + 7 + jaw_open)], fill=(26, 20, 34, 255))
        for tx in (hx + 1, hx + 5, hx + 8):
            d.line([(tx, hy + 2), (tx, hy + 4 + jaw_open)], fill=(235, 240, 250, 255), width=1)

        # Ojos carmesÃ­ brillantes
        eye = (255, 200, 70, 255) if state == "telegraph" else (255, 35, 75, 255)
        d.ellipse([hx - 2, hy - 4, hx + 2, hy - 1], fill=eye)
        d.ellipse([hx + 3, hy - 4, hx + 6, hy - 1], fill=eye)

        # Garras afiladas (delanteras y traseras)
        step = (f % 2) * 4 - 2
        d.line([(cx - 10, cy + 8), (cx - 14 + step, cy + 18)], fill=(195, 205, 225, 255), width=2)
        d.line([(cx + 9 + stretch, cy + 6), (cx + 15 + stretch - step, cy + 18)], fill=(230, 238, 255, 255), width=2)
        d.line([(cx + 12 + stretch, cy + 4), (cx + 20 + stretch, cy + 12)], fill=(244, 63, 94, 230), width=2)
    return _fn

for st in ["patrol", "telegraph", "attack", "hurt", "death"]:
    make_sheet(f"Characters/Enemies/shadow_{st}.png", 64, 64, 6, draw_shadow(st))

# Corruptor (64x64, 6 frames) - RediseÃ±o Fase 8B
def draw_corruptor(state):
    def _fn(d, ox, oy, f, total, w, h):
        cx, cy = ox + 32, oy + 30 + int(math.sin(f * math.pi / 3.0) * 3)
        if state == "death":
            a = max(20, 255 - f * 44)
            d.ellipse([cx - 14 - f * 3, cy - 14 - f * 3, cx + 14 + f * 3, cy + 14 + f * 3], fill=(109, 40, 217, a))
            return
        wing_span = 24 if state in ("telegraph", "attack") else 17 + (f % 2) * 3
        aura = (255, 80, 100, 195) if state == "hurt" else ((216, 180, 254, 215) if state == "telegraph" else (139, 92, 246, 165))
        rim = (232, 121, 249, 220) if state in ("telegraph", "attack") else (167, 139, 250, 190)

        # Alas sombrÃ­as articuladas con plumas rasgadas
        for s in (-1, 1):
            d.polygon([
                (cx + s * 6, cy - 5),
                (cx + s * wing_span, cy - 18),
                (cx + s * (wing_span + 2), cy - 4),
                (cx + s * (wing_span - 5), cy + 8),
                (cx + s * (wing_span - 10), cy + 2)
            ], fill=(34, 14, 72, 230))
            d.line([(cx + s * 6, cy - 5), (cx + s * wing_span, cy - 18)], fill=rim, width=1)

        # TÃºnica rasgada con capas y flecos
        d.polygon([
            (cx - 11, cy - 15), (cx, cy - 22), (cx + 11, cy - 15),
            (cx + 14, cy + 12), (cx + 8, cy + 22), (cx + 2, cy + 15),
            (cx - 2, cy + 23), (cx - 8, cy + 15), (cx - 14, cy + 12)
        ], fill=(22, 16, 38, 255))
        d.line([(cx - 11, cy - 15), (cx, cy - 22), (cx + 11, cy - 15)], fill=rim, width=1)
        # Capucha profunda y ojos arcanos
        d.ellipse([cx - 7, cy - 17, cx + 7, cy - 5], fill=(8, 6, 16, 255))
        d.point((cx - 3, cy - 11), fill=(240, 171, 252, 255))
        d.point((cx + 3, cy - 11), fill=(240, 171, 252, 255))

        # NÃºcleo arcano pulsante + runas orbitales
        pulse = 1 if f % 2 == 0 else 0
        d.ellipse([cx - 8 - pulse, cy - 5 - pulse, cx + 8 + pulse, cy + 11 + pulse], fill=aura)
        d.ellipse([cx - 4, cy - 1, cx + 4, cy + 7], fill=(250, 232, 255, 255))
        ang = f * math.pi / 3.0
        ox1, oy1 = cx + int(math.cos(ang) * 11), cy + 3 + int(math.sin(ang) * 6)
        d.ellipse([ox1 - 2, oy1 - 2, ox1 + 2, oy1 + 2], fill=(217, 70, 239, 240))
    return _fn

for st in ["idle", "telegraph", "attack", "hurt", "death"]:
    make_sheet(f"Characters/Enemies/corruptor_{st}.png", 64, 64, 6, draw_corruptor(st))

# Centinela UmbrÃ­o (64x64, 6 frames) - Nuevo enemigo Fase 8B con Escudo Frontal
def draw_sentinel(state):
    def _fn(d, ox, oy, f, total, w, h):
        cx, cy = ox + 32, oy + 35
        if state == "death":
            a = max(20, 255 - f * 44)
            d.rectangle([cx - 12 - f * 2, cy - 14 + f * 3, cx + 12 + f * 2, cy + 16], fill=(30, 24, 42, a))
            return
        bob = (f % 2) if state in ("patrol", "guard") else 0
        cy += bob
        body_col = (210, 55, 65, 255) if state == "hurt" else ((180, 145, 50, 255) if state == "stunned" else (24, 22, 36, 255))
        rim_col = (250, 204, 21, 230) if state == "stunned" else ((244, 63, 94, 220) if state in ("telegraph", "attack") else (139, 92, 246, 200))

        # Capa y armadura pesada
        d.polygon([(cx - 14, cy + 20), (cx - 10, cy - 12), (cx + 8, cy - 12), (cx + 12, cy + 20)], fill=body_col)
        d.rectangle([cx - 9, cy - 10, cx + 7, cy + 14], fill=(38, 34, 54, 255), outline=rim_col, width=1)
        # Yelmo con cuernos
        d.polygon([(cx - 7, cy - 12), (cx - 8, cy - 22), (cx + 6, cy - 22), (cx + 7, cy - 12)], fill=(32, 28, 46, 255))
        d.line([(cx - 7, cy - 20), (cx - 12, cy - 27)], fill=(210, 215, 230, 255), width=2)
        d.line([(cx + 5, cy - 20), (cx + 10, cy - 27)], fill=(210, 215, 230, 255), width=2)
        eye_col = (250, 204, 21, 255) if state == "stunned" else (244, 63, 94, 255)
        d.rectangle([cx + 1, cy - 18, cx + 5, cy - 16], fill=eye_col)

        # Alabarda / EspadÃ³n
        if state == "attack":
            d.line([(cx + 4, cy + 2), (cx + 28, cy - 2)], fill=(220, 230, 245, 255), width=3)
            d.polygon([(cx + 24, cy - 8), (cx + 30, cy - 2), (cx + 24, cy + 4)], fill=(244, 63, 94, 245))
        elif state == "telegraph":
            d.line([(cx - 2, cy - 4), (cx - 18, cy - 24)], fill=(220, 230, 245, 255), width=3)
        else:
            d.line([(cx - 8, cy + 12), (cx - 14, cy - 20)], fill=(195, 205, 225, 255), width=2)

        # Escudo frontal de obsidiana (baja cuando estÃ¡ aturdido o atacando)
        if state != "stunned":
            sx = cx + 11 if state != "attack" else cx + 7
            d.polygon([
                (sx - 4, cy - 14), (sx + 6, cy - 11),
                (sx + 6, cy + 11), (sx - 2, cy + 17), (sx - 5, cy + 10)
            ], fill=(18, 16, 28, 255), outline=(168, 85, 247, 255) if state == "guard" else rim_col, width=2)
            d.line([(sx + 1, cy - 8), (sx + 1, cy + 10)], fill=(244, 63, 94, 220), width=2)
        else:
            # Estrellas de aturdimiento al romper guardia
            ang = f * math.pi / 3.0
            d.ellipse([cx + int(math.cos(ang) * 9) - 2, cy - 26 - 2, cx + int(math.cos(ang) * 9) + 2, cy - 26 + 2], fill=(250, 204, 21, 255))
            d.ellipse([cx - int(math.cos(ang) * 9) - 2, cy - 24 - 2, cx - int(math.cos(ang) * 9) + 2, cy - 24 + 2], fill=(250, 204, 21, 255))
    return _fn

for st in ["patrol", "guard", "telegraph", "attack", "stunned", "hurt", "death"]:
    make_sheet(f"Characters/Enemies/sentinel_{st}.png", 64, 64, 6, draw_sentinel(st))

# La Sombra Mayor (128x128, 6 frames)
def draw_boss(state):
    def _fn(d, ox, oy, f, total, w, h):
        cx, cy = ox + 64, oy + 66 + int(math.sin(f * math.pi / 3.0) * 3)
        if state == "death":
            a = max(20, 255 - f * 44)
            d.ellipse([cx - 38 - f * 6, cy - 38 - f * 6, cx + 38 + f * 6, cy + 38 + f * 6], fill=(120, 20, 40, a))
            return
        arm_lift = -18 if state == "telegraph" else (12 if state == "attack" else (f % 2) * 4)
        core_col = (255, 200, 120, 255) if state == "telegraph" else (244, 63, 94, 255)
        body_col = (180, 40, 55, 255) if state == "hurt" else (16, 14, 24, 255)

        for s in (-1, 1):
            d.polygon([(cx + s * 18, cy - 14), (cx + s * 48, cy - 28 + arm_lift), (cx + s * 54, cy - 10 + arm_lift), (cx + s * 22, cy + 4)], fill=body_col)
            d.line([(cx + s * 48, cy - 28 + arm_lift), (cx + s * 58, cy - 34 + arm_lift)], fill=(244, 63, 94, 255), width=3)
            d.polygon([(cx + s * 18, cy + 8), (cx + s * 46, cy + 24), (cx + s * 38, cy + 38), (cx + s * 14, cy + 20)], fill=(24, 18, 34, 255))

        # Torso y corona espectral
        d.polygon([(cx - 24, cy - 26), (cx + 24, cy - 26), (cx + 28, cy + 28), (cx, cy + 44), (cx - 28, cy + 28)], fill=body_col)
        for spike_x in (-16, -8, 0, 8, 16):
            d.polygon([(cx + spike_x - 4, cy - 42), (cx + spike_x, cy - 58), (cx + spike_x + 4, cy - 42)], fill=(225, 29, 72, 230))
        d.polygon([(cx - 18, cy - 44), (cx + 18, cy - 44), (cx + 20, cy - 24), (cx, cy - 14), (cx - 20, cy - 24)], fill=(215, 208, 196, 255))
        d.ellipse([cx - 12, cy - 36, cx - 4, cy - 28], fill=(255, 30, 60, 255))
        d.ellipse([cx + 4, cy - 36, cx + 12, cy - 28], fill=(255, 30, 60, 255))
        d.ellipse([cx - 12, cy - 6, cx + 12, cy + 18], fill=core_col)
        d.ellipse([cx - 6, cy, cx + 6, cy + 12], fill=(255, 230, 235, 255))
    return _fn

for st in ["idle", "telegraph", "attack", "hurt", "death"]:
    make_sheet(f"Characters/Enemies/boss_{st}.png", 128, 128, 6, draw_boss(st))

# Props interactivos (6 frames)
def draw_lantern(ignite):
    def _fn(d, ox, oy, f, total, w, h):
        cx = ox + 24
        d.rectangle([cx - 8, 52, cx + 8, 60], fill=(45, 52, 66, 255))
        d.rectangle([cx - 2, 38, cx + 2, 52], fill=(60, 68, 82, 255))
        d.polygon([(cx - 10, 18), (cx + 10, 18), (cx + 8, 38), (cx - 8, 38)], fill=(28, 34, 46, 255))
        d.polygon([(cx - 12, 18), (cx + 12, 18), (cx, 10)], fill=(75, 85, 100, 255))
        fh = (f % 3) * 3 + (6 if ignite else 0)
        col = (125, 249, 255, 230) if ignite else (34, 211, 238, 210)
        d.ellipse([cx - 6 - (2 if ignite else 0), 22 - fh, cx + 6 + (2 if ignite else 0), 34], fill=col)
        d.ellipse([cx - 3, 25 - fh // 2, cx + 3, 33], fill=(255, 255, 255, 255))
    return _fn

make_sheet("Environment/blue_lantern.png", 48, 64, 6, draw_lantern(False))
make_sheet("Environment/blue_lantern_ignite.png", 48, 64, 6, draw_lantern(True))

def draw_fragment(d, ox, oy, f, total, w, h):
    cx, cy = ox + 24, oy + 24 + int(math.sin(f * math.pi / 3.0) * 3)
    width_x = max(3, int(abs(math.cos(f * math.pi / 6.0)) * 10))
    d.ellipse([cx - 14, cy - 14, cx + 14, cy + 14], fill=(56, 189, 248, 70))
    d.polygon([(cx, cy - 12), (cx + width_x, cy), (cx, cy + 12), (cx - width_x, cy)], fill=(186, 230, 253, 255))
    d.line([(cx, cy - 12), (cx, cy + 12)], fill=(255, 255, 255, 255), width=2)

make_sheet("Environment/memory_fragment.png", 48, 48, 6, draw_fragment)

def draw_rune(active):
    def _fn(d, ox, oy, f, total, w, h):
        cx, cy = ox + 24, oy + 24
        d.ellipse([cx - 16, cy - 16, cx + 16, cy + 16], fill=(38, 42, 54, 255))
        d.ellipse([cx - 13, cy - 13, cx + 13, cy + 13], fill=(20, 22, 30, 255))
        glow = (34, 211, 238, 255) if active else (245, 158, 11, 180 + (f % 2) * 50)
        d.line([(cx, cy - 10), (cx, cy + 10)], fill=glow, width=2)
        d.line([(cx - 7, cy - 3), (cx + 7, cy - 3)], fill=glow, width=2)
        d.line([(cx - 5, cy + 4), (cx + 5, cy + 4)], fill=glow, width=2)
    return _fn

make_sheet("Environment/rune_switch_idle.png", 48, 48, 6, draw_rune(False))
make_sheet("Environment/rune_switch_active.png", 48, 48, 6, draw_rune(True))

print("All detailed 6-frame Phase 7B spritesheets generated!")
