import os
from PIL import Image, ImageDraw

base_dir = 
        $rel = import os
from PIL import Image, ImageDraw

base_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "Assets", "_Project", "Sprites")

def make_lumen_frame(draw, ox, oy, step=0, action="idle"):
    # ox, oy: top-left of 48x48 box
    cx, cy = ox + 24, oy + 26
    
    bob = 0
    leg_offset = 0
    scythe = False
    dash_trail = False
    
    if action == "idle":
        bob = 1 if step in (1, 2) else 0
    elif action == "run":
        bob = (step % 2) * 1
        leg_offset = (step - 2.5) * 1.5
    elif action == "jump":
        bob = -2 if step == 0 else 1
    elif action == "dash":
        bob = 1
        dash_trail = True
    elif action == "attack":
        scythe = True
        
    cy += int(bob)

    # 1. Dash trail
    if dash_trail:
        for t in range(3):
            tx = cx - (t + 1) * 6
            alpha = int(140 / (t + 1.5))
            draw.ellipse([tx - 6, cy - 10, tx + 6, cy + 12], fill=(61, 240, 255, alpha))

    # 2. Cloak / Body (Ethereal grim reaper soul)
    # Hood & Head
    draw.polygon([
        (cx - 5, cy - 14), (cx + 5, cy - 14),
        (cx + 8, cy - 8), (cx + 7, cy - 1),
        (cx - 7, cy - 1), (cx - 8, cy - 8)
    ], fill=(26, 28, 38, 255))
    
    # Shadowed face inside hood
    draw.ellipse([cx - 4, cy - 11, cx + 4, cy - 4], fill=(12, 13, 18, 255))
    # Glowing eyes
    eye_col = (112, 255, 255, 255)
    draw.point((cx - 2, cy - 8), fill=eye_col)
    draw.point((cx + 2, cy - 8), fill=eye_col)

    # Torso / Robe
    t_left = cx - 8 - int(leg_offset * 0.4)
    t_right = cx + 8 + int(leg_offset * 0.4)
    draw.polygon([
        (cx - 6, cy - 1), (cx + 6, cy - 1),
        (t_right, cy + 14), (cx + 2, cy + 13),
        (cx - 2, cy + 13), (t_left, cy + 14)
    ], fill=(38, 42, 58, 255))
    
    # Robe tatters / edges
    draw.line([(t_left, cy + 14), (cx - 3, cy + 16)], fill=(56, 60, 81, 255), width=1)
    draw.line([(cx + 3, cy + 16), (t_right, cy + 14)], fill=(56, 60, 81, 255), width=1)

    # 3. Glowing Memory Core (NÃºcleo de Memoria celeste en el pecho)
    glow_col = (77, 238, 234, 180)
    core_col = (200, 255, 255, 255)
    draw.ellipse([cx - 4, cy + 1, cx + 4, cy + 7], fill=glow_col)
    draw.ellipse([cx - 2, cy + 2, cx + 2, cy + 6], fill=core_col)
    
    # 4. Scythe during attack or idle hint
    if scythe:
        # GuadaÃ±a de Cristal
        progress = step / 3.0
        # Blade arc
        ax = cx + int(12 + progress * 8)
        ay = cy - int(10 - progress * 14)
        # Silver hilt
        draw.line([(cx - 2, cy + 8), (ax, ay)], fill=(210, 218, 232, 255), width=2)
        # Crystal Scythe Blade
        draw.polygon([
            (ax, ay), (ax + 12, ay - 8), (ax + 16, ay + 4), (ax + 4, ay + 6)
        ], fill=(78, 226, 236, 240))
        # Crystal shine highlight
        draw.line([(ax + 2, ay), (ax + 14, ay - 6)], fill=(220, 255, 255, 255), width=1)
        # Slash slash trail
        slash_alpha = int(220 * (1.0 - abs(progress - 0.5)))
        draw.arc([cx - 4, cy - 18, cx + 28, cy + 18], start=280, end=70, fill=(77, 238, 234, slash_alpha), width=3)

# 1. Lumen Idle (4 frames, 48x48)
img_idle = Image.new("RGBA", (48 * 4, 48), (0, 0, 0, 0))
d_idle = ImageDraw.Draw(img_idle)
for i in range(4):
    make_lumen_frame(d_idle, i * 48, 0, step=i, action="idle")
img_idle.save(os.path.join(base_dir, "Characters", "Lumen", "lumen_idle.png"))

# 2. Lumen Run (6 frames, 48x48)
img_run = Image.new("RGBA", (48 * 6, 48), (0, 0, 0, 0))
d_run = ImageDraw.Draw(img_run)
for i in range(6):
    make_lumen_frame(d_run, i * 48, 0, step=i, action="run")
img_run.save(os.path.join(base_dir, "Characters", "Lumen", "lumen_run.png"))

# 3. Lumen Jump (2 frames: Up & Down)
img_jump = Image.new("RGBA", (48 * 2, 48), (0, 0, 0, 0))
d_jump = ImageDraw.Draw(img_jump)
for i in range(2):
    make_lumen_frame(d_jump, i * 48, 0, step=i, action="jump")
img_jump.save(os.path.join(base_dir, "Characters", "Lumen", "lumen_jump.png"))

# 4. Lumen Dash (4 frames, 48x48)
img_dash = Image.new("RGBA", (48 * 4, 48), (0, 0, 0, 0))
d_dash = ImageDraw.Draw(img_dash)
for i in range(4):
    make_lumen_frame(d_dash, i * 48, 0, step=i, action="dash")
img_dash.save(os.path.join(base_dir, "Characters", "Lumen", "lumen_dash.png"))

# 5. Lumen Attack (4 frames, 64x48)
img_atk = Image.new("RGBA", (64 * 4, 48), (0, 0, 0, 0))
d_atk = ImageDraw.Draw(img_atk)
for i in range(4):
    make_lumen_frame(d_atk, i * 64 + 4, 0, step=i, action="attack")
img_atk.save(os.path.join(base_dir, "Characters", "Lumen", "lumen_attack.png"))

# 6. Sombra Menor (4 frames, 32x32: crawling shadow beast)
img_shadow = Image.new("RGBA", (32 * 4, 32), (0, 0, 0, 0))
d_shadow = ImageDraw.Draw(img_shadow)
for i in range(4):
    ox = i * 32
    cx, cy = ox + 16, 20
    wiggle = (i % 2) * 2
    # Shadow body mass
    d_shadow.ellipse([cx - 10, cy - 6 + wiggle, cx + 10, cy + 6], fill=(14, 15, 20, 255))
    d_shadow.ellipse([cx - 6, cy - 8 + wiggle, cx + 6, cy + 2], fill=(28, 20, 36, 255))
    # Red glowing eyes
    d_shadow.point((cx - 3, cy - 3 + wiggle), fill=(255, 42, 77, 255))
    d_shadow.point((cx + 3, cy - 3 + wiggle), fill=(255, 42, 77, 255))
    # Crawling sharp claws
    leg_x = -7 if i % 2 == 0 else 7
    d_shadow.line([(cx - 7, cy + 4), (cx - 10 + leg_x, cy + 10)], fill=(200, 210, 240, 255), width=2)
    d_shadow.line([(cx + 7, cy + 4), (cx + 10 - leg_x, cy + 10)], fill=(200, 210, 240, 255), width=2)
img_shadow.save(os.path.join(base_dir, "Characters", "Enemies", "lesser_shadow.png"))

# 7. Corruptor (4 frames, 40x40: floating purple corrupted skull entity)
img_corruptor = Image.new("RGBA", (40 * 4, 40), (0, 0, 0, 0))
d_corruptor = ImageDraw.Draw(img_corruptor)
for i in range(4):
    ox = i * 40
    cx, cy = ox + 20, 20
    float_y = 1 if i in (1, 2) else -1
    cy += float_y
    # Purple corrupted aura
    d_corruptor.ellipse([cx - 14, cy - 14, cx + 14, cy + 14], fill=(124, 58, 237, 70))
    d_corruptor.ellipse([cx - 10, cy - 10, cx + 10, cy + 10], fill=(76, 29, 149, 180))
    # Floating skeletal mask
    d_corruptor.polygon([
        (cx - 7, cy - 9), (cx + 7, cy - 9),
        (cx + 8, cy - 1), (cx + 4, cy + 7),
        (cx - 4, cy + 7), (cx - 8, cy - 1)
    ], fill=(217, 206, 178, 255))
    # Purple eye sockets
    d_corruptor.ellipse([cx - 5, cy - 4, cx - 1, cy], fill=(192, 132, 252, 255))
    d_corruptor.ellipse([cx + 1, cy - 4, cx + 5, cy], fill=(192, 132, 252, 255))
    # Trailing tendrils
    d_corruptor.line([(cx - 4, cy + 7), (cx - 6, cy + 14 + (i%2)*2)], fill=(124, 58, 237, 200), width=2)
    d_corruptor.line([(cx + 4, cy + 7), (cx + 6, cy + 14 + ((i+1)%2)*2)], fill=(124, 58, 237, 200), width=2)
img_corruptor.save(os.path.join(base_dir, "Characters", "Enemies", "corruptor.png"))

# 8. Blue Lantern Checkpoint (4 frames, 32x48)
img_lantern = Image.new("RGBA", (32 * 4, 48), (0, 0, 0, 0))
d_lantern = ImageDraw.Draw(img_lantern)
for i in range(4):
    ox = i * 32
    cx, cy = ox + 16, 24
    # Stone/iron stand
    d_lantern.rectangle([cx - 6, 40, cx + 6, 46], fill=(45, 52, 64, 255))
    d_lantern.rectangle([cx - 2, 28, cx + 2, 40], fill=(60, 68, 82, 255))
    # Lantern housing
    d_lantern.polygon([
        (cx - 8, 14), (cx + 8, 14),
        (cx + 6, 28), (cx - 6, 28)
    ], fill=(30, 35, 45, 255))
    # Lantern roof cap
    d_lantern.polygon([(cx - 9, 14), (cx + 9, 14), (cx, 8)], fill=(75, 85, 99, 255))
    # Blue mystical flame inside
    flame_h = (i % 3) * 2
    d_lantern.ellipse([cx - 5, 17 - flame_h, cx + 5, 26], fill=(34, 211, 238, 120))
    d_lantern.ellipse([cx - 3, 19 - flame_h, cx + 3, 25], fill=(103, 232, 249, 230))
    d_lantern.point((cx, 21 - flame_h), fill=(255, 255, 255, 255))
img_lantern.save(os.path.join(base_dir, "Environment", "blue_lantern.png"))

# 9. Light Orb VFX (4 frames, 24x24)
img_orb = Image.new("RGBA", (24 * 4, 24), (0, 0, 0, 0))
d_orb = ImageDraw.Draw(img_orb)
for i in range(4):
    ox = i * 24
    cx, cy = ox + 12, 12
    pulse = (i % 2)
    d_orb.ellipse([cx - 9 - pulse, cy - 9 - pulse, cx + 9 + pulse, cy + 9 + pulse], fill=(2, 132, 199, 80))
    d_orb.ellipse([cx - 6, cy - 6, cx + 6, cy + 6], fill=(56, 189, 248, 200))
    d_orb.ellipse([cx - 3, cy - 3, cx + 3, cy + 3], fill=(255, 255, 255, 255))
img_orb.save(os.path.join(base_dir, "VFX", "light_orb.png"))

# 10. Bone Spear VFX (32x16)
img_spear = Image.new("RGBA", (32, 16), (0, 0, 0, 0))
d_spear = ImageDraw.Draw(img_spear)
d_spear.ellipse([2, 2, 30, 14], fill=(147, 51, 234, 90))
d_spear.polygon([(26, 8), (4, 4), (8, 8), (4, 12)], fill=(235, 230, 210, 255))
d_spear.line([(4, 8), (26, 8)], fill=(255, 255, 255, 255), width=1)
img_spear.save(os.path.join(base_dir, "VFX", "bone_spear.png"))

# 11. Rune Switch (2 frames, 32x32: Inactive Amber vs Active Cyan)
img_rune = Image.new("RGBA", (32 * 2, 32), (0, 0, 0, 0))
d_rune = ImageDraw.Draw(img_rune)
for i, glow in enumerate([(245, 158, 11), (34, 211, 238)]):
    ox = i * 32
    cx, cy = ox + 16, 16
    # Stone disc
    d_rune.ellipse([cx - 12, cy - 12, cx + 12, cy + 12], fill=(40, 44, 52, 255))
    d_rune.ellipse([cx - 10, cy - 10, cx + 10, cy + 10], fill=(24, 26, 32, 255))
    # Carved ancient glyph
    d_rune.ellipse([cx - 6, cy - 6, cx + 6, cy + 6], fill=(*glow, 70))
    d_rune.line([(cx, cy - 7), (cx, cy + 7)], fill=(*glow, 255), width=2)
    d_rune.line([(cx - 5, cy - 2), (cx + 5, cy - 2)], fill=(*glow, 255), width=2)
    d_rune.line([(cx - 4, cy + 3), (cx + 4, cy + 3)], fill=(*glow, 255), width=2)
img_rune.save(os.path.join(base_dir, "Environment", "rune_switch.png"))

# 12. Plataforma / Tileset (64x64: Bosque del Olvido)
img_tile = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
d_tile = ImageDraw.Draw(img_tile)
# Stone base
d_tile.rectangle([0, 8, 64, 64], fill=(28, 32, 42, 255))
# Stone brick details
for y in (16, 32, 48):
    d_tile.line([(0, y), (64, y)], fill=(18, 20, 28, 255), width=2)
d_tile.line([(24, 16), (24, 32)], fill=(18, 20, 28, 255), width=2)
d_tile.line([(48, 32), (48, 48)], fill=(18, 20, 28, 255), width=2)
# Ethereal luminescent grass on top
d_tile.rectangle([0, 4, 64, 9], fill=(20, 80, 85, 255))
d_tile.line([(0, 4), (64, 4)], fill=(45, 212, 191, 255), width=2)
for gx in range(4, 64, 6):
    d_tile.line([(gx, 4), (gx, 1)], fill=(94, 234, 212, 255), width=1)
img_tile.save(os.path.join(base_dir, "Environment", "platform_tile.png"))

print("All dark fantasy spritesheets generated successfully!")
.Groups[1].Value -replace '\\', '", "'
        'os.path.join(os.path.dirname(os.path.abspath(__file__)), "' + $rel + '")'
    

def make_lumen_frame(draw, ox, oy, step=0, action="idle"):
    # ox, oy: top-left of 48x48 box
    cx, cy = ox + 24, oy + 26
    
    bob = 0
    leg_offset = 0
    scythe = False
    dash_trail = False
    
    if action == "idle":
        bob = 1 if step in (1, 2) else 0
    elif action == "run":
        bob = (step % 2) * 1
        leg_offset = (step - 2.5) * 1.5
    elif action == "jump":
        bob = -2 if step == 0 else 1
    elif action == "dash":
        bob = 1
        dash_trail = True
    elif action == "attack":
        scythe = True
        
    cy += int(bob)

    # 1. Dash trail
    if dash_trail:
        for t in range(3):
            tx = cx - (t + 1) * 6
            alpha = int(140 / (t + 1.5))
            draw.ellipse([tx - 6, cy - 10, tx + 6, cy + 12], fill=(61, 240, 255, alpha))

    # 2. Cloak / Body (Ethereal grim reaper soul)
    # Hood & Head
    draw.polygon([
        (cx - 5, cy - 14), (cx + 5, cy - 14),
        (cx + 8, cy - 8), (cx + 7, cy - 1),
        (cx - 7, cy - 1), (cx - 8, cy - 8)
    ], fill=(26, 28, 38, 255))
    
    # Shadowed face inside hood
    draw.ellipse([cx - 4, cy - 11, cx + 4, cy - 4], fill=(12, 13, 18, 255))
    # Glowing eyes
    eye_col = (112, 255, 255, 255)
    draw.point((cx - 2, cy - 8), fill=eye_col)
    draw.point((cx + 2, cy - 8), fill=eye_col)

    # Torso / Robe
    t_left = cx - 8 - int(leg_offset * 0.4)
    t_right = cx + 8 + int(leg_offset * 0.4)
    draw.polygon([
        (cx - 6, cy - 1), (cx + 6, cy - 1),
        (t_right, cy + 14), (cx + 2, cy + 13),
        (cx - 2, cy + 13), (t_left, cy + 14)
    ], fill=(38, 42, 58, 255))
    
    # Robe tatters / edges
    draw.line([(t_left, cy + 14), (cx - 3, cy + 16)], fill=(56, 60, 81, 255), width=1)
    draw.line([(cx + 3, cy + 16), (t_right, cy + 14)], fill=(56, 60, 81, 255), width=1)

    # 3. Glowing Memory Core (NÃºcleo de Memoria celeste en el pecho)
    glow_col = (77, 238, 234, 180)
    core_col = (200, 255, 255, 255)
    draw.ellipse([cx - 4, cy + 1, cx + 4, cy + 7], fill=glow_col)
    draw.ellipse([cx - 2, cy + 2, cx + 2, cy + 6], fill=core_col)
    
    # 4. Scythe during attack or idle hint
    if scythe:
        # GuadaÃ±a de Cristal
        progress = step / 3.0
        # Blade arc
        ax = cx + int(12 + progress * 8)
        ay = cy - int(10 - progress * 14)
        # Silver hilt
        draw.line([(cx - 2, cy + 8), (ax, ay)], fill=(210, 218, 232, 255), width=2)
        # Crystal Scythe Blade
        draw.polygon([
            (ax, ay), (ax + 12, ay - 8), (ax + 16, ay + 4), (ax + 4, ay + 6)
        ], fill=(78, 226, 236, 240))
        # Crystal shine highlight
        draw.line([(ax + 2, ay), (ax + 14, ay - 6)], fill=(220, 255, 255, 255), width=1)
        # Slash slash trail
        slash_alpha = int(220 * (1.0 - abs(progress - 0.5)))
        draw.arc([cx - 4, cy - 18, cx + 28, cy + 18], start=280, end=70, fill=(77, 238, 234, slash_alpha), width=3)

# 1. Lumen Idle (4 frames, 48x48)
img_idle = Image.new("RGBA", (48 * 4, 48), (0, 0, 0, 0))
d_idle = ImageDraw.Draw(img_idle)
for i in range(4):
    make_lumen_frame(d_idle, i * 48, 0, step=i, action="idle")
img_idle.save(os.path.join(base_dir, "Characters", "Lumen", "lumen_idle.png"))

# 2. Lumen Run (6 frames, 48x48)
img_run = Image.new("RGBA", (48 * 6, 48), (0, 0, 0, 0))
d_run = ImageDraw.Draw(img_run)
for i in range(6):
    make_lumen_frame(d_run, i * 48, 0, step=i, action="run")
img_run.save(os.path.join(base_dir, "Characters", "Lumen", "lumen_run.png"))

# 3. Lumen Jump (2 frames: Up & Down)
img_jump = Image.new("RGBA", (48 * 2, 48), (0, 0, 0, 0))
d_jump = ImageDraw.Draw(img_jump)
for i in range(2):
    make_lumen_frame(d_jump, i * 48, 0, step=i, action="jump")
img_jump.save(os.path.join(base_dir, "Characters", "Lumen", "lumen_jump.png"))

# 4. Lumen Dash (4 frames, 48x48)
img_dash = Image.new("RGBA", (48 * 4, 48), (0, 0, 0, 0))
d_dash = ImageDraw.Draw(img_dash)
for i in range(4):
    make_lumen_frame(d_dash, i * 48, 0, step=i, action="dash")
img_dash.save(os.path.join(base_dir, "Characters", "Lumen", "lumen_dash.png"))

# 5. Lumen Attack (4 frames, 64x48)
img_atk = Image.new("RGBA", (64 * 4, 48), (0, 0, 0, 0))
d_atk = ImageDraw.Draw(img_atk)
for i in range(4):
    make_lumen_frame(d_atk, i * 64 + 4, 0, step=i, action="attack")
img_atk.save(os.path.join(base_dir, "Characters", "Lumen", "lumen_attack.png"))

# 6. Sombra Menor (4 frames, 32x32: crawling shadow beast)
img_shadow = Image.new("RGBA", (32 * 4, 32), (0, 0, 0, 0))
d_shadow = ImageDraw.Draw(img_shadow)
for i in range(4):
    ox = i * 32
    cx, cy = ox + 16, 20
    wiggle = (i % 2) * 2
    # Shadow body mass
    d_shadow.ellipse([cx - 10, cy - 6 + wiggle, cx + 10, cy + 6], fill=(14, 15, 20, 255))
    d_shadow.ellipse([cx - 6, cy - 8 + wiggle, cx + 6, cy + 2], fill=(28, 20, 36, 255))
    # Red glowing eyes
    d_shadow.point((cx - 3, cy - 3 + wiggle), fill=(255, 42, 77, 255))
    d_shadow.point((cx + 3, cy - 3 + wiggle), fill=(255, 42, 77, 255))
    # Crawling sharp claws
    leg_x = -7 if i % 2 == 0 else 7
    d_shadow.line([(cx - 7, cy + 4), (cx - 10 + leg_x, cy + 10)], fill=(200, 210, 240, 255), width=2)
    d_shadow.line([(cx + 7, cy + 4), (cx + 10 - leg_x, cy + 10)], fill=(200, 210, 240, 255), width=2)
img_shadow.save(os.path.join(base_dir, "Characters", "Enemies", "lesser_shadow.png"))

# 7. Corruptor (4 frames, 40x40: floating purple corrupted skull entity)
img_corruptor = Image.new("RGBA", (40 * 4, 40), (0, 0, 0, 0))
d_corruptor = ImageDraw.Draw(img_corruptor)
for i in range(4):
    ox = i * 40
    cx, cy = ox + 20, 20
    float_y = 1 if i in (1, 2) else -1
    cy += float_y
    # Purple corrupted aura
    d_corruptor.ellipse([cx - 14, cy - 14, cx + 14, cy + 14], fill=(124, 58, 237, 70))
    d_corruptor.ellipse([cx - 10, cy - 10, cx + 10, cy + 10], fill=(76, 29, 149, 180))
    # Floating skeletal mask
    d_corruptor.polygon([
        (cx - 7, cy - 9), (cx + 7, cy - 9),
        (cx + 8, cy - 1), (cx + 4, cy + 7),
        (cx - 4, cy + 7), (cx - 8, cy - 1)
    ], fill=(217, 206, 178, 255))
    # Purple eye sockets
    d_corruptor.ellipse([cx - 5, cy - 4, cx - 1, cy], fill=(192, 132, 252, 255))
    d_corruptor.ellipse([cx + 1, cy - 4, cx + 5, cy], fill=(192, 132, 252, 255))
    # Trailing tendrils
    d_corruptor.line([(cx - 4, cy + 7), (cx - 6, cy + 14 + (i%2)*2)], fill=(124, 58, 237, 200), width=2)
    d_corruptor.line([(cx + 4, cy + 7), (cx + 6, cy + 14 + ((i+1)%2)*2)], fill=(124, 58, 237, 200), width=2)
img_corruptor.save(os.path.join(base_dir, "Characters", "Enemies", "corruptor.png"))

# 8. Blue Lantern Checkpoint (4 frames, 32x48)
img_lantern = Image.new("RGBA", (32 * 4, 48), (0, 0, 0, 0))
d_lantern = ImageDraw.Draw(img_lantern)
for i in range(4):
    ox = i * 32
    cx, cy = ox + 16, 24
    # Stone/iron stand
    d_lantern.rectangle([cx - 6, 40, cx + 6, 46], fill=(45, 52, 64, 255))
    d_lantern.rectangle([cx - 2, 28, cx + 2, 40], fill=(60, 68, 82, 255))
    # Lantern housing
    d_lantern.polygon([
        (cx - 8, 14), (cx + 8, 14),
        (cx + 6, 28), (cx - 6, 28)
    ], fill=(30, 35, 45, 255))
    # Lantern roof cap
    d_lantern.polygon([(cx - 9, 14), (cx + 9, 14), (cx, 8)], fill=(75, 85, 99, 255))
    # Blue mystical flame inside
    flame_h = (i % 3) * 2
    d_lantern.ellipse([cx - 5, 17 - flame_h, cx + 5, 26], fill=(34, 211, 238, 120))
    d_lantern.ellipse([cx - 3, 19 - flame_h, cx + 3, 25], fill=(103, 232, 249, 230))
    d_lantern.point((cx, 21 - flame_h), fill=(255, 255, 255, 255))
img_lantern.save(os.path.join(base_dir, "Environment", "blue_lantern.png"))

# 9. Light Orb VFX (4 frames, 24x24)
img_orb = Image.new("RGBA", (24 * 4, 24), (0, 0, 0, 0))
d_orb = ImageDraw.Draw(img_orb)
for i in range(4):
    ox = i * 24
    cx, cy = ox + 12, 12
    pulse = (i % 2)
    d_orb.ellipse([cx - 9 - pulse, cy - 9 - pulse, cx + 9 + pulse, cy + 9 + pulse], fill=(2, 132, 199, 80))
    d_orb.ellipse([cx - 6, cy - 6, cx + 6, cy + 6], fill=(56, 189, 248, 200))
    d_orb.ellipse([cx - 3, cy - 3, cx + 3, cy + 3], fill=(255, 255, 255, 255))
img_orb.save(os.path.join(base_dir, "VFX", "light_orb.png"))

# 10. Bone Spear VFX (32x16)
img_spear = Image.new("RGBA", (32, 16), (0, 0, 0, 0))
d_spear = ImageDraw.Draw(img_spear)
d_spear.ellipse([2, 2, 30, 14], fill=(147, 51, 234, 90))
d_spear.polygon([(26, 8), (4, 4), (8, 8), (4, 12)], fill=(235, 230, 210, 255))
d_spear.line([(4, 8), (26, 8)], fill=(255, 255, 255, 255), width=1)
img_spear.save(os.path.join(base_dir, "VFX", "bone_spear.png"))

# 11. Rune Switch (2 frames, 32x32: Inactive Amber vs Active Cyan)
img_rune = Image.new("RGBA", (32 * 2, 32), (0, 0, 0, 0))
d_rune = ImageDraw.Draw(img_rune)
for i, glow in enumerate([(245, 158, 11), (34, 211, 238)]):
    ox = i * 32
    cx, cy = ox + 16, 16
    # Stone disc
    d_rune.ellipse([cx - 12, cy - 12, cx + 12, cy + 12], fill=(40, 44, 52, 255))
    d_rune.ellipse([cx - 10, cy - 10, cx + 10, cy + 10], fill=(24, 26, 32, 255))
    # Carved ancient glyph
    d_rune.ellipse([cx - 6, cy - 6, cx + 6, cy + 6], fill=(*glow, 70))
    d_rune.line([(cx, cy - 7), (cx, cy + 7)], fill=(*glow, 255), width=2)
    d_rune.line([(cx - 5, cy - 2), (cx + 5, cy - 2)], fill=(*glow, 255), width=2)
    d_rune.line([(cx - 4, cy + 3), (cx + 4, cy + 3)], fill=(*glow, 255), width=2)
img_rune.save(os.path.join(base_dir, "Environment", "rune_switch.png"))

# 12. Plataforma / Tileset (64x64: Bosque del Olvido)
img_tile = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
d_tile = ImageDraw.Draw(img_tile)
# Stone base
d_tile.rectangle([0, 8, 64, 64], fill=(28, 32, 42, 255))
# Stone brick details
for y in (16, 32, 48):
    d_tile.line([(0, y), (64, y)], fill=(18, 20, 28, 255), width=2)
d_tile.line([(24, 16), (24, 32)], fill=(18, 20, 28, 255), width=2)
d_tile.line([(48, 32), (48, 48)], fill=(18, 20, 28, 255), width=2)
# Ethereal luminescent grass on top
d_tile.rectangle([0, 4, 64, 9], fill=(20, 80, 85, 255))
d_tile.line([(0, 4), (64, 4)], fill=(45, 212, 191, 255), width=2)
for gx in range(4, 64, 6):
    d_tile.line([(gx, 4), (gx, 1)], fill=(94, 234, 212, 255), width=1)
img_tile.save(os.path.join(base_dir, "Environment", "platform_tile.png"))

print("All dark fantasy spritesheets generated successfully!")
