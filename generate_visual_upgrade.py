import os
import math
from PIL import Image, ImageDraw

base_dir = 
        $rel = import os
import math
from PIL import Image, ImageDraw

base_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "Assets", "_Project", "Sprites")
env_dir = os.path.join(base_dir, "Environment")
vfx_dir = os.path.join(base_dir, "VFX")

# 1. Platform Tile mejorado (64x64: Bosque del Olvido con rim-light cian brillante)
img_tile = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
d_tile = ImageDraw.Draw(img_tile)
d_tile.rectangle([0, 6, 64, 64], fill=(26, 32, 46, 255))
# Textura de piedra interna con luces y sombras
for y in (16, 32, 48):
    d_tile.line([(0, y), (64, y)], fill=(14, 18, 28, 255), width=2)
    d_tile.line([(0, y + 2), (64, y + 2)], fill=(42, 50, 70, 255), width=1)
for x, y0, y1 in [(20, 16, 32), (48, 32, 48), (12, 48, 64), (38, 6, 16)]:
    d_tile.line([(x, y0), (x, y1)], fill=(14, 18, 28, 255), width=2)
# Borde superior rim-light cian / musgo luminiscente
d_tile.rectangle([0, 3, 64, 8], fill=(18, 95, 105, 255))
d_tile.line([(0, 3), (64, 3)], fill=(56, 238, 224, 255), width=2)
d_tile.line([(0, 1), (64, 1)], fill=(165, 243, 252, 220), width=1)
for gx in range(3, 64, 6):
    d_tile.line([(gx, 3), (gx, 0)], fill=(103, 232, 249, 255), width=1)
img_tile.save(os.path.join(env_dir, "platform_tile.png"))

# 2. Cavern Tile mejorado (64x64: Cavernas/TorreÃ³n con rim-light violeta intenso y vetas cristalinas)
img_cav = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
d_cav = ImageDraw.Draw(img_cav)
d_cav.rectangle([0, 5, 64, 64], fill=(24, 20, 38, 255))
for y in (16, 32, 48):
    d_cav.line([(0, y), (64, y)], fill=(12, 10, 22, 255), width=2)
    d_cav.line([(0, y + 2), (64, y + 2)], fill=(46, 36, 72, 255), width=1)
for x, y0, y1 in [(18, 16, 32), (44, 32, 48), (28, 48, 64)]:
    d_cav.line([(x, y0), (x, y1)], fill=(12, 10, 22, 255), width=2)
# Vetas de cristal amatista internas
d_cav.line([(8, 22), (14, 28)], fill=(124, 58, 237, 160), width=1)
d_cav.line([(50, 38), (56, 44)], fill=(167, 139, 250, 160), width=1)
# Rim-light superior violeta
d_cav.rectangle([0, 3, 64, 7], fill=(76, 42, 118, 255))
d_cav.line([(0, 2), (64, 2)], fill=(167, 139, 250, 255), width=2)
for cx in range(6, 60, 12):
    d_cav.polygon([(cx, 2), (cx + 3, 0), (cx + 6, 2)], fill=(216, 180, 254, 255))
img_cav.save(os.path.join(env_dir, "cavern_tile.png"))

# 3. Glow Halo radial suave (64x64)
img_halo = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
px = img_halo.load()
for y in range(64):
    for x in range(64):
        dx = (x - 31.5) / 31.5
        dy = (y - 31.5) / 31.5
        dist = math.sqrt(dx * dx + dy * dy)
        if dist < 1.0:
            alpha = int(255 * ((1.0 - dist) ** 2.2))
            px[x, y] = (255, 255, 255, alpha)
img_halo.save(os.path.join(vfx_dir, "glow_halo.png"))

# 4. Fondo Parallax: Bosque del Olvido (512x256, siluetas de Ã¡rboles muertos y ruinas)
img_bg_f = Image.new("RGBA", (512, 256), (10, 14, 24, 255))
d_bg_f = ImageDraw.Draw(img_bg_f)
# Gradiente vertical sutil
for y in range(256):
    shade = int(12 + (y / 256.0) * 14)
    d_bg_f.line([(0, y), (512, y)], fill=(shade - 2, shade + 2, shade + 14, 255))
# Siluetas de Ã¡rboles muertos y ruinas
for tx in range(30, 512, 95):
    d_bg_f.rectangle([tx - 6, 40, tx + 6, 256], fill=(16, 22, 34, 220))
    d_bg_f.line([(tx, 90), (tx - 28, 55)], fill=(16, 22, 34, 220), width=4)
    d_bg_f.line([(tx, 115), (tx + 32, 75)], fill=(16, 22, 34, 220), width=3)
    # LuciÃ©rnagas/esporas distantes
    d_bg_f.ellipse([tx + 18, 70, tx + 21, 73], fill=(56, 189, 248, 130))
for rx in range(75, 512, 160):
    d_bg_f.rectangle([rx - 14, 150, rx + 14, 256], fill=(20, 26, 40, 200))
    d_bg_f.rectangle([rx - 18, 146, rx + 18, 152], fill=(24, 32, 48, 220))
img_bg_f.save(os.path.join(env_dir, "bg_forest.png"))

# 5. Fondo Parallax: Cavernas del Lamento (512x256, estalactitas y cristales)
img_bg_c = Image.new("RGBA", (512, 256), (14, 10, 24, 255))
d_bg_c = ImageDraw.Draw(img_bg_c)
for y in range(256):
    shade = int(10 + (y / 256.0) * 12)
    d_bg_c.line([(0, y), (512, y)], fill=(shade + 4, shade - 2, shade + 16, 255))
for sx in range(20, 512, 55):
    h = 45 + (sx * 17) % 60
    d_bg_c.polygon([(sx - 12, 0), (sx + 12, 0), (sx, h)], fill=(22, 16, 38, 230))
    d_bg_c.polygon([(sx - 10, 256), (sx + 10, 256), (sx, 256 - h // 2)], fill=(20, 14, 34, 230))
for cx in range(50, 512, 110):
    d_bg_c.polygon([(cx, 170), (cx + 8, 145), (cx + 16, 170), (cx + 8, 195)], fill=(124, 58, 237, 90))
img_bg_c.save(os.path.join(env_dir, "bg_caverns.png"))

# 6. Fondo Parallax: TorreÃ³n del Juicio (512x256, arcos gÃ³ticos y cadenas)
img_bg_t = Image.new("RGBA", (512, 256), (10, 10, 18, 255))
d_bg_t = ImageDraw.Draw(img_bg_t)
for y in range(256):
    shade = int(8 + (y / 256.0) * 10)
    d_bg_t.line([(0, y), (512, y)], fill=(shade + 2, shade, shade + 10, 255))
for ax in range(64, 512, 128):
    # Pilares y arco gÃ³tico
    d_bg_t.rectangle([ax - 44, 30, ax - 30, 256], fill=(18, 18, 30, 230))
    d_bg_t.rectangle([ax + 30, 30, ax + 44, 256], fill=(18, 18, 30, 230))
    d_bg_t.arc([ax - 38, 10, ax + 38, 90], start=180, end=360, fill=(24, 24, 40, 230), width=10)
    # Cadena colgante
    for cy in range(0, 190, 10):
        d_bg_t.ellipse([ax - 2, cy, ax + 2, cy + 7], outline=(50, 52, 72, 180), width=1)
img_bg_t.save(os.path.join(env_dir, "bg_tower.png"))

print("Visual upgrade sprites & parallax backgrounds generated!")
.Groups[1].Value -replace '\\', '", "'
        'os.path.join(os.path.dirname(os.path.abspath(__file__)), "' + $rel + '")'
    
env_dir = os.path.join(base_dir, "Environment")
vfx_dir = os.path.join(base_dir, "VFX")

# 1. Platform Tile mejorado (64x64: Bosque del Olvido con rim-light cian brillante)
img_tile = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
d_tile = ImageDraw.Draw(img_tile)
d_tile.rectangle([0, 6, 64, 64], fill=(26, 32, 46, 255))
# Textura de piedra interna con luces y sombras
for y in (16, 32, 48):
    d_tile.line([(0, y), (64, y)], fill=(14, 18, 28, 255), width=2)
    d_tile.line([(0, y + 2), (64, y + 2)], fill=(42, 50, 70, 255), width=1)
for x, y0, y1 in [(20, 16, 32), (48, 32, 48), (12, 48, 64), (38, 6, 16)]:
    d_tile.line([(x, y0), (x, y1)], fill=(14, 18, 28, 255), width=2)
# Borde superior rim-light cian / musgo luminiscente
d_tile.rectangle([0, 3, 64, 8], fill=(18, 95, 105, 255))
d_tile.line([(0, 3), (64, 3)], fill=(56, 238, 224, 255), width=2)
d_tile.line([(0, 1), (64, 1)], fill=(165, 243, 252, 220), width=1)
for gx in range(3, 64, 6):
    d_tile.line([(gx, 3), (gx, 0)], fill=(103, 232, 249, 255), width=1)
img_tile.save(os.path.join(env_dir, "platform_tile.png"))

# 2. Cavern Tile mejorado (64x64: Cavernas/TorreÃ³n con rim-light violeta intenso y vetas cristalinas)
img_cav = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
d_cav = ImageDraw.Draw(img_cav)
d_cav.rectangle([0, 5, 64, 64], fill=(24, 20, 38, 255))
for y in (16, 32, 48):
    d_cav.line([(0, y), (64, y)], fill=(12, 10, 22, 255), width=2)
    d_cav.line([(0, y + 2), (64, y + 2)], fill=(46, 36, 72, 255), width=1)
for x, y0, y1 in [(18, 16, 32), (44, 32, 48), (28, 48, 64)]:
    d_cav.line([(x, y0), (x, y1)], fill=(12, 10, 22, 255), width=2)
# Vetas de cristal amatista internas
d_cav.line([(8, 22), (14, 28)], fill=(124, 58, 237, 160), width=1)
d_cav.line([(50, 38), (56, 44)], fill=(167, 139, 250, 160), width=1)
# Rim-light superior violeta
d_cav.rectangle([0, 3, 64, 7], fill=(76, 42, 118, 255))
d_cav.line([(0, 2), (64, 2)], fill=(167, 139, 250, 255), width=2)
for cx in range(6, 60, 12):
    d_cav.polygon([(cx, 2), (cx + 3, 0), (cx + 6, 2)], fill=(216, 180, 254, 255))
img_cav.save(os.path.join(env_dir, "cavern_tile.png"))

# 3. Glow Halo radial suave (64x64)
img_halo = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
px = img_halo.load()
for y in range(64):
    for x in range(64):
        dx = (x - 31.5) / 31.5
        dy = (y - 31.5) / 31.5
        dist = math.sqrt(dx * dx + dy * dy)
        if dist < 1.0:
            alpha = int(255 * ((1.0 - dist) ** 2.2))
            px[x, y] = (255, 255, 255, alpha)
img_halo.save(os.path.join(vfx_dir, "glow_halo.png"))

# 4. Fondo Parallax: Bosque del Olvido (512x256, siluetas de Ã¡rboles muertos y ruinas)
img_bg_f = Image.new("RGBA", (512, 256), (10, 14, 24, 255))
d_bg_f = ImageDraw.Draw(img_bg_f)
# Gradiente vertical sutil
for y in range(256):
    shade = int(12 + (y / 256.0) * 14)
    d_bg_f.line([(0, y), (512, y)], fill=(shade - 2, shade + 2, shade + 14, 255))
# Siluetas de Ã¡rboles muertos y ruinas
for tx in range(30, 512, 95):
    d_bg_f.rectangle([tx - 6, 40, tx + 6, 256], fill=(16, 22, 34, 220))
    d_bg_f.line([(tx, 90), (tx - 28, 55)], fill=(16, 22, 34, 220), width=4)
    d_bg_f.line([(tx, 115), (tx + 32, 75)], fill=(16, 22, 34, 220), width=3)
    # LuciÃ©rnagas/esporas distantes
    d_bg_f.ellipse([tx + 18, 70, tx + 21, 73], fill=(56, 189, 248, 130))
for rx in range(75, 512, 160):
    d_bg_f.rectangle([rx - 14, 150, rx + 14, 256], fill=(20, 26, 40, 200))
    d_bg_f.rectangle([rx - 18, 146, rx + 18, 152], fill=(24, 32, 48, 220))
img_bg_f.save(os.path.join(env_dir, "bg_forest.png"))

# 5. Fondo Parallax: Cavernas del Lamento (512x256, estalactitas y cristales)
img_bg_c = Image.new("RGBA", (512, 256), (14, 10, 24, 255))
d_bg_c = ImageDraw.Draw(img_bg_c)
for y in range(256):
    shade = int(10 + (y / 256.0) * 12)
    d_bg_c.line([(0, y), (512, y)], fill=(shade + 4, shade - 2, shade + 16, 255))
for sx in range(20, 512, 55):
    h = 45 + (sx * 17) % 60
    d_bg_c.polygon([(sx - 12, 0), (sx + 12, 0), (sx, h)], fill=(22, 16, 38, 230))
    d_bg_c.polygon([(sx - 10, 256), (sx + 10, 256), (sx, 256 - h // 2)], fill=(20, 14, 34, 230))
for cx in range(50, 512, 110):
    d_bg_c.polygon([(cx, 170), (cx + 8, 145), (cx + 16, 170), (cx + 8, 195)], fill=(124, 58, 237, 90))
img_bg_c.save(os.path.join(env_dir, "bg_caverns.png"))

# 6. Fondo Parallax: TorreÃ³n del Juicio (512x256, arcos gÃ³ticos y cadenas)
img_bg_t = Image.new("RGBA", (512, 256), (10, 10, 18, 255))
d_bg_t = ImageDraw.Draw(img_bg_t)
for y in range(256):
    shade = int(8 + (y / 256.0) * 10)
    d_bg_t.line([(0, y), (512, y)], fill=(shade + 2, shade, shade + 10, 255))
for ax in range(64, 512, 128):
    # Pilares y arco gÃ³tico
    d_bg_t.rectangle([ax - 44, 30, ax - 30, 256], fill=(18, 18, 30, 230))
    d_bg_t.rectangle([ax + 30, 30, ax + 44, 256], fill=(18, 18, 30, 230))
    d_bg_t.arc([ax - 38, 10, ax + 38, 90], start=180, end=360, fill=(24, 24, 40, 230), width=10)
    # Cadena colgante
    for cy in range(0, 190, 10):
        d_bg_t.ellipse([ax - 2, cy, ax + 2, cy + 7], outline=(50, 52, 72, 180), width=1)
img_bg_t.save(os.path.join(env_dir, "bg_tower.png"))

print("Visual upgrade sprites & parallax backgrounds generated!")
