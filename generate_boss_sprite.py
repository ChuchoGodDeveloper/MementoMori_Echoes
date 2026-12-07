import os
from PIL import Image, ImageDraw

base_dir = 
        $rel = import os
from PIL import Image, ImageDraw

base_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "Assets", "_Project", "Sprites", "Characters", "Enemies")

# La Sombra Mayor (80x80: Amalgama gigante de almas perdidas, mÃºltiples brazos y nÃºcleo rojo)
img = Image.new("RGBA", (80, 80), (0, 0, 0, 0))
d = ImageDraw.Draw(img)

cx, cy = 40, 42

# Aura oscura exterior
d.ellipse([cx - 34, cy - 34, cx + 34, cy + 34], fill=(20, 10, 28, 110))
# Brazos / garras laterales superiores e inferiores
for side in (-1, 1):
    # Brazo superior
    d.polygon([
        (cx + side * 12, cy - 12),
        (cx + side * 32, cy - 26),
        (cx + side * 36, cy - 14),
        (cx + side * 16, cy - 4)
    ], fill=(18, 16, 24, 255))
    # Garras superiores
    d.line([(cx + side * 32, cy - 26), (cx + side * 38, cy - 30)], fill=(200, 50, 70, 255), width=2)
    d.line([(cx + side * 36, cy - 14), (cx + side * 39, cy - 12)], fill=(200, 50, 70, 255), width=2)
    # Brazo inferior
    d.polygon([
        (cx + side * 12, cy + 4),
        (cx + side * 30, cy + 16),
        (cx + side * 26, cy + 24),
        (cx + side * 10, cy + 12)
    ], fill=(24, 20, 32, 255))

# Torso central oscuro
d.polygon([
    (cx - 16, cy - 18), (cx + 16, cy - 18),
    (cx + 20, cy + 18), (cx + 8, cy + 30),
    (cx - 8, cy + 30), (cx - 20, cy + 18)
], fill=(14, 13, 20, 255))

# CrÃ¡neo principal esquelÃ©tico
d.polygon([
    (cx - 12, cy - 30), (cx + 12, cy - 30),
    (cx + 14, cy - 16), (cx + 7, cy - 8),
    (cx - 7, cy - 8), (cx - 14, cy - 16)
], fill=(210, 205, 195, 255))

# Cuernos oscuros
d.polygon([(cx - 10, cy - 28), (cx - 18, cy - 38), (cx - 6, cy - 30)], fill=(30, 25, 40, 255))
d.polygon([(cx + 10, cy - 28), (cx + 18, cy - 38), (cx + 6, cy - 30)], fill=(30, 25, 40, 255))

# Ojos rojos brillantes
d.ellipse([cx - 8, cy - 23, cx - 3, cy - 18], fill=(255, 40, 65, 255))
d.ellipse([cx + 3, cy - 23, cx + 8, cy - 18], fill=(255, 40, 65, 255))

# NÃºcleo de almas en el pecho
d.ellipse([cx - 7, cy - 2, cx + 7, cy + 12], fill=(220, 38, 68, 220))
d.ellipse([cx - 3, cy + 2, cx + 3, cy + 8], fill=(255, 180, 190, 255))

img.save(os.path.join(base_dir, "greater_shadow.png"))
print("Greater Shadow boss sprite generated!")
.Groups[1].Value -replace '\\', '", "'
        'os.path.join(os.path.dirname(os.path.abspath(__file__)), "' + $rel + '")'
    

# La Sombra Mayor (80x80: Amalgama gigante de almas perdidas, mÃºltiples brazos y nÃºcleo rojo)
img = Image.new("RGBA", (80, 80), (0, 0, 0, 0))
d = ImageDraw.Draw(img)

cx, cy = 40, 42

# Aura oscura exterior
d.ellipse([cx - 34, cy - 34, cx + 34, cy + 34], fill=(20, 10, 28, 110))
# Brazos / garras laterales superiores e inferiores
for side in (-1, 1):
    # Brazo superior
    d.polygon([
        (cx + side * 12, cy - 12),
        (cx + side * 32, cy - 26),
        (cx + side * 36, cy - 14),
        (cx + side * 16, cy - 4)
    ], fill=(18, 16, 24, 255))
    # Garras superiores
    d.line([(cx + side * 32, cy - 26), (cx + side * 38, cy - 30)], fill=(200, 50, 70, 255), width=2)
    d.line([(cx + side * 36, cy - 14), (cx + side * 39, cy - 12)], fill=(200, 50, 70, 255), width=2)
    # Brazo inferior
    d.polygon([
        (cx + side * 12, cy + 4),
        (cx + side * 30, cy + 16),
        (cx + side * 26, cy + 24),
        (cx + side * 10, cy + 12)
    ], fill=(24, 20, 32, 255))

# Torso central oscuro
d.polygon([
    (cx - 16, cy - 18), (cx + 16, cy - 18),
    (cx + 20, cy + 18), (cx + 8, cy + 30),
    (cx - 8, cy + 30), (cx - 20, cy + 18)
], fill=(14, 13, 20, 255))

# CrÃ¡neo principal esquelÃ©tico
d.polygon([
    (cx - 12, cy - 30), (cx + 12, cy - 30),
    (cx + 14, cy - 16), (cx + 7, cy - 8),
    (cx - 7, cy - 8), (cx - 14, cy - 16)
], fill=(210, 205, 195, 255))

# Cuernos oscuros
d.polygon([(cx - 10, cy - 28), (cx - 18, cy - 38), (cx - 6, cy - 30)], fill=(30, 25, 40, 255))
d.polygon([(cx + 10, cy - 28), (cx + 18, cy - 38), (cx + 6, cy - 30)], fill=(30, 25, 40, 255))

# Ojos rojos brillantes
d.ellipse([cx - 8, cy - 23, cx - 3, cy - 18], fill=(255, 40, 65, 255))
d.ellipse([cx + 3, cy - 23, cx + 8, cy - 18], fill=(255, 40, 65, 255))

# NÃºcleo de almas en el pecho
d.ellipse([cx - 7, cy - 2, cx + 7, cy + 12], fill=(220, 38, 68, 220))
d.ellipse([cx - 3, cy + 2, cx + 3, cy + 8], fill=(255, 180, 190, 255))

img.save(os.path.join(base_dir, "greater_shadow.png"))
print("Greater Shadow boss sprite generated!")
