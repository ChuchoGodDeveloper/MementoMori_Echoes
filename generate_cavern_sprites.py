import os
from PIL import Image, ImageDraw

base_dir = 
        $rel = import os
from PIL import Image, ImageDraw

base_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "Assets", "_Project", "Sprites", "Environment")

# 1. Cavern Tile (64x64: Roca oscura de caverna con vetas amatista/azules)
img_cavern = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
d_cav = ImageDraw.Draw(img_cavern)
d_cav.rectangle([0, 4, 64, 64], fill=(22, 20, 32, 255))
for y in (16, 32, 48):
    d_cav.line([(0, y), (64, y)], fill=(12, 10, 20, 255), width=2)
d_cav.line([(20, 16), (20, 32)], fill=(12, 10, 20, 255), width=2)
d_cav.line([(44, 32), (44, 48)], fill=(12, 10, 20, 255), width=2)
# Cristales y musgo violÃ¡ceo en el borde superior
d_cav.rectangle([0, 2, 64, 7], fill=(59, 38, 84, 255))
d_cav.line([(0, 2), (64, 2)], fill=(139, 92, 246, 255), width=2)
for cx in range(6, 60, 14):
    d_cav.polygon([(cx, 2), (cx + 3, 0), (cx + 6, 2)], fill=(167, 139, 250, 255))
img_cavern.save(os.path.join(base_dir, "cavern_tile.png"))

# 2. Spike Trap (32x32: Pinchos afilados de hierro oscuro y hueso)
img_spikes = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
d_sp = ImageDraw.Draw(img_spikes)
for sx in (0, 10, 20):
    d_sp.polygon([(sx + 1, 31), (sx + 5, 6), (sx + 10, 31)], fill=(65, 70, 85, 255))
    d_sp.line([(sx + 5, 6), (sx + 3, 31)], fill=(180, 190, 210, 255), width=1)
    # Punta con ligero rastro carmesÃ­ oscuro
    d_sp.point((sx + 5, 7), fill=(220, 60, 80, 255))
img_spikes.save(os.path.join(base_dir, "spikes.png"))

# 3. Toxic Mist (64x32: Neblina tÃ³xica etÃ©rea con ondas translÃºcidas)
img_mist = Image.new("RGBA", (64, 32), (0, 0, 0, 0))
d_mist = ImageDraw.Draw(img_mist)
# Base oscura abajo, degradando hacia arriba
d_mist.rectangle([0, 16, 64, 32], fill=(12, 58, 44, 210))
d_mist.rectangle([0, 8, 64, 16], fill=(18, 84, 62, 140))
# Ondas luminiscentes superiores
for mx in range(0, 64, 8):
    d_mist.ellipse([mx - 6, 4, mx + 10, 18], fill=(28, 128, 92, 110))
    d_mist.point((mx + 2, 6), fill=(74, 222, 128, 180))
img_mist.save(os.path.join(base_dir, "toxic_mist.png"))

print("Cavern & Toxic Mist sprites generated successfully!")
.Groups[1].Value -replace '\\', '", "'
        'os.path.join(os.path.dirname(os.path.abspath(__file__)), "' + $rel + '")'
    

# 1. Cavern Tile (64x64: Roca oscura de caverna con vetas amatista/azules)
img_cavern = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
d_cav = ImageDraw.Draw(img_cavern)
d_cav.rectangle([0, 4, 64, 64], fill=(22, 20, 32, 255))
for y in (16, 32, 48):
    d_cav.line([(0, y), (64, y)], fill=(12, 10, 20, 255), width=2)
d_cav.line([(20, 16), (20, 32)], fill=(12, 10, 20, 255), width=2)
d_cav.line([(44, 32), (44, 48)], fill=(12, 10, 20, 255), width=2)
# Cristales y musgo violÃ¡ceo en el borde superior
d_cav.rectangle([0, 2, 64, 7], fill=(59, 38, 84, 255))
d_cav.line([(0, 2), (64, 2)], fill=(139, 92, 246, 255), width=2)
for cx in range(6, 60, 14):
    d_cav.polygon([(cx, 2), (cx + 3, 0), (cx + 6, 2)], fill=(167, 139, 250, 255))
img_cavern.save(os.path.join(base_dir, "cavern_tile.png"))

# 2. Spike Trap (32x32: Pinchos afilados de hierro oscuro y hueso)
img_spikes = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
d_sp = ImageDraw.Draw(img_spikes)
for sx in (0, 10, 20):
    d_sp.polygon([(sx + 1, 31), (sx + 5, 6), (sx + 10, 31)], fill=(65, 70, 85, 255))
    d_sp.line([(sx + 5, 6), (sx + 3, 31)], fill=(180, 190, 210, 255), width=1)
    # Punta con ligero rastro carmesÃ­ oscuro
    d_sp.point((sx + 5, 7), fill=(220, 60, 80, 255))
img_spikes.save(os.path.join(base_dir, "spikes.png"))

# 3. Toxic Mist (64x32: Neblina tÃ³xica etÃ©rea con ondas translÃºcidas)
img_mist = Image.new("RGBA", (64, 32), (0, 0, 0, 0))
d_mist = ImageDraw.Draw(img_mist)
# Base oscura abajo, degradando hacia arriba
d_mist.rectangle([0, 16, 64, 32], fill=(12, 58, 44, 210))
d_mist.rectangle([0, 8, 64, 16], fill=(18, 84, 62, 140))
# Ondas luminiscentes superiores
for mx in range(0, 64, 8):
    d_mist.ellipse([mx - 6, 4, mx + 10, 18], fill=(28, 128, 92, 110))
    d_mist.point((mx + 2, 6), fill=(74, 222, 128, 180))
img_mist.save(os.path.join(base_dir, "toxic_mist.png"))

print("Cavern & Toxic Mist sprites generated successfully!")
