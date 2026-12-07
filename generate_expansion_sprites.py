import os
from PIL import Image, ImageDraw

base_dir = 
        $rel = import os
from PIL import Image, ImageDraw

base_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "Assets", "_Project", "Sprites")

# 1. El GuardiÃ¡n (Cuervo esquelÃ©tico gigante con manto y ojo amarillo brillante - 64x64, 4 frames)
img_guardian = Image.new("RGBA", (64 * 4, 64), (0, 0, 0, 0))
d_guardian = ImageDraw.Draw(img_guardian)

for i in range(4):
    ox = i * 64
    cx, cy = ox + 32, 34
    breath = (i % 2) * 1
    cy += breath

    # Dark feathered cloak / wings
    d_guardian.polygon([
        (cx - 18, cy + 24), (cx - 14, cy - 8),
        (cx, cy - 18), (cx + 14, cy - 8),
        (cx + 18, cy + 24), (cx + 8, cy + 28),
        (cx - 8, cy + 28)
    ], fill=(22, 24, 30, 255))
    
    # Feather tatters / shadow edges
    for f in range(-16, 20, 8):
        d_guardian.line([(cx + f, cy + 20), (cx + f + 2, cy + 28)], fill=(12, 14, 18, 255), width=2)

    # Giant Avian Skull / Raven Head
    d_guardian.polygon([
        (cx - 8, cy - 18), (cx + 8, cy - 18),
        (cx + 10, cy - 6), (cx + 2, cy + 2),
        (cx - 2, cy + 2), (cx - 10, cy - 6)
    ], fill=(228, 222, 198, 255))

    # Long curved predatory beak
    d_guardian.polygon([
        (cx - 3, cy - 4), (cx + 3, cy - 4),
        (cx + 1, cy + 12), (cx - 1, cy + 12)
    ], fill=(160, 150, 125, 255))
    d_guardian.line([(cx, cy - 4), (cx, cy + 13)], fill=(100, 90, 75, 255), width=1)

    # Glowing amber / yellow mentor eye
    eye_glow = (250, 204, 21, 255)
    d_guardian.ellipse([cx - 7, cy - 12, cx - 3, cy - 8], fill=(18, 16, 12, 255))
    d_guardian.point((cx - 5, cy - 10), fill=eye_glow)
    d_guardian.ellipse([cx + 3, cy - 12, cx + 7, cy - 8], fill=(18, 16, 12, 255))
    d_guardian.point((cx + 5, cy - 10), fill=eye_glow)

    # Spectral yellow wisp aura
    d_guardian.ellipse([cx - 20, cy - 22, cx + 20, cy + 18], outline=(234, 179, 8, 40), width=1)

img_guardian.save(os.path.join(base_dir, "Characters", "guardian.png"))

# 2. Fragmento de Memoria (Cristal brillante flotante de recuerdos - 32x32, 4 frames)
img_frag = Image.new("RGBA", (32 * 4, 32), (0, 0, 0, 0))
d_frag = ImageDraw.Draw(img_frag)

for i in range(4):
    ox = i * 32
    cx, cy = ox + 16, 16
    float_y = 1 if i in (1, 2) else -1
    cy += float_y
    pulse = (i % 2)

    # Outer celestial aura
    d_frag.ellipse([cx - 10 - pulse, cy - 10 - pulse, cx + 10 + pulse, cy + 10 + pulse], fill=(56, 189, 248, 60))
    d_frag.ellipse([cx - 7, cy - 7, cx + 7, cy + 7], fill=(14, 165, 233, 140))

    # Memory crystal shard
    d_frag.polygon([
        (cx, cy - 8), (cx + 6, cy),
        (cx, cy + 8), (cx - 6, cy)
    ], fill=(186, 230, 253, 255))
    
    # Diamond facet highlights
    d_frag.line([(cx, cy - 8), (cx, cy + 8)], fill=(255, 255, 255, 255), width=1)
    d_frag.line([(cx - 6, cy), (cx + 6, cy)], fill=(255, 255, 255, 255), width=1)

img_frag.save(os.path.join(base_dir, "Environment", "memory_fragment.png"))

print("Guardian and Memory Fragment sprites generated successfully!")
.Groups[1].Value -replace '\\', '", "'
        'os.path.join(os.path.dirname(os.path.abspath(__file__)), "' + $rel + '")'
    

# 1. El GuardiÃ¡n (Cuervo esquelÃ©tico gigante con manto y ojo amarillo brillante - 64x64, 4 frames)
img_guardian = Image.new("RGBA", (64 * 4, 64), (0, 0, 0, 0))
d_guardian = ImageDraw.Draw(img_guardian)

for i in range(4):
    ox = i * 64
    cx, cy = ox + 32, 34
    breath = (i % 2) * 1
    cy += breath

    # Dark feathered cloak / wings
    d_guardian.polygon([
        (cx - 18, cy + 24), (cx - 14, cy - 8),
        (cx, cy - 18), (cx + 14, cy - 8),
        (cx + 18, cy + 24), (cx + 8, cy + 28),
        (cx - 8, cy + 28)
    ], fill=(22, 24, 30, 255))
    
    # Feather tatters / shadow edges
    for f in range(-16, 20, 8):
        d_guardian.line([(cx + f, cy + 20), (cx + f + 2, cy + 28)], fill=(12, 14, 18, 255), width=2)

    # Giant Avian Skull / Raven Head
    d_guardian.polygon([
        (cx - 8, cy - 18), (cx + 8, cy - 18),
        (cx + 10, cy - 6), (cx + 2, cy + 2),
        (cx - 2, cy + 2), (cx - 10, cy - 6)
    ], fill=(228, 222, 198, 255))

    # Long curved predatory beak
    d_guardian.polygon([
        (cx - 3, cy - 4), (cx + 3, cy - 4),
        (cx + 1, cy + 12), (cx - 1, cy + 12)
    ], fill=(160, 150, 125, 255))
    d_guardian.line([(cx, cy - 4), (cx, cy + 13)], fill=(100, 90, 75, 255), width=1)

    # Glowing amber / yellow mentor eye
    eye_glow = (250, 204, 21, 255)
    d_guardian.ellipse([cx - 7, cy - 12, cx - 3, cy - 8], fill=(18, 16, 12, 255))
    d_guardian.point((cx - 5, cy - 10), fill=eye_glow)
    d_guardian.ellipse([cx + 3, cy - 12, cx + 7, cy - 8], fill=(18, 16, 12, 255))
    d_guardian.point((cx + 5, cy - 10), fill=eye_glow)

    # Spectral yellow wisp aura
    d_guardian.ellipse([cx - 20, cy - 22, cx + 20, cy + 18], outline=(234, 179, 8, 40), width=1)

img_guardian.save(os.path.join(base_dir, "Characters", "guardian.png"))

# 2. Fragmento de Memoria (Cristal brillante flotante de recuerdos - 32x32, 4 frames)
img_frag = Image.new("RGBA", (32 * 4, 32), (0, 0, 0, 0))
d_frag = ImageDraw.Draw(img_frag)

for i in range(4):
    ox = i * 32
    cx, cy = ox + 16, 16
    float_y = 1 if i in (1, 2) else -1
    cy += float_y
    pulse = (i % 2)

    # Outer celestial aura
    d_frag.ellipse([cx - 10 - pulse, cy - 10 - pulse, cx + 10 + pulse, cy + 10 + pulse], fill=(56, 189, 248, 60))
    d_frag.ellipse([cx - 7, cy - 7, cx + 7, cy + 7], fill=(14, 165, 233, 140))

    # Memory crystal shard
    d_frag.polygon([
        (cx, cy - 8), (cx + 6, cy),
        (cx, cy + 8), (cx - 6, cy)
    ], fill=(186, 230, 253, 255))
    
    # Diamond facet highlights
    d_frag.line([(cx, cy - 8), (cx, cy + 8)], fill=(255, 255, 255, 255), width=1)
    d_frag.line([(cx - 6, cy), (cx + 6, cy)], fill=(255, 255, 255, 255), width=1)

img_frag.save(os.path.join(base_dir, "Environment", "memory_fragment.png"))

print("Guardian and Memory Fragment sprites generated successfully!")
