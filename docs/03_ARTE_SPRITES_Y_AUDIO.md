# 03. Arte, Sprites, Animación y Audio

## 1. Inventario de Arte (`Assets/Art/Sprites/`)
Todos los sprites pixel art finales viven bajo `Assets/Art/Sprites/` (69 archivos `.png`):
- **`Backgrounds/` (12):** `ForestRuinsBg_01..04.png`, `LamentCavernsBg_01..04.png`, `JudgmentTowerBg_01..04.png`.
- **`Characters/` (1):** `Lumen_01.png`.
- **`Bosses/` (4):** `ThresholdCaptainBoss_01.png`, `AshWeaverBoss_01.png`, `PrimevalEchoBoss_01.png`, `GreaterShadowBoss_01.png`.
- **`Enemies/` (18):** variantes `_01.._04` de `AbyssalBrute`, `CinderBroodmother`, `Corruptor`, `LesserShadow`, `OblivionMimic`, `ShadowSentinel`, `VeilWeaver`, `WingedHarbinger`, `WispKamikaze`.
- **`Props_Traps/` (20):** `AshenUrn_01`, `BlueLantern_01/02`, `IronChest_01`, `MemoryCrystal_01`, `MemoryFragment_01/02`, `MossyBarrel_01/02`, `RelicPedestal_01`, `RuneObelisk_01/02`, `RunicSkullKey_01`, `SealedDoor_01/02`, `SkeletalCrow_01`, `SoulVial_01/02`, `StoneSpikes_01/02`.
- **`Tiles_Platforms/` (6):** `ForestGroundTile_01.png` (`645x645` recortado), `ForestGroundTile_02.png` (`516x513` recortado), `FloatingMossPlatform_01.png` (`660x396` recortado), `FloatingMossPlatform_02.png` (`711x246` recortado), `ObsidianWall_01.png` (`32x32`), `StoneWall_Dark.png` (`2048x2048`).
- **`VFX/` (1):** `ArcaneBurstVfx_01.png`.
- **`Weapons_Projectiles/` (6):** `CrystalScythe_01/02`, `LightOrb_01/02`, `BoneSpear_01/02`.

Prefabs en `Assets/_Project/Prefabs/`:
- `LightOrb.prefab` (usa `LightOrb_01/02` con `SpriteVariantSelector`).
- `BoneSpear.prefab` (usa `BoneSpear_01/02` con `SpriteVariantSelector`).

## 2. Reglas de Importación (`Assets/Editor/SpriteImportConfigurator.cs`)
`SpriteImportConfigurator.ConfigureAllArtSprites()` (`Memento Mori/Art/Configure & Reimport Sprites`) configura automáticamente cada `.png` bajo `Assets/Art/Sprites/`:
- **Parámetros globales:** `TextureType = Sprite`, `SpriteImportMode = Single`, `FilterMode = Point`, `TextureCompression = Uncompressed`, `mipmapEnabled = false`, `alphaIsTransparency = true`.
- **`Tiles_Platforms/` y `Backgrounds/`:** `SpriteMeshType = FullRect` e `isReadable = true` (para verificación de píxeles opacos en pruebas).
  - `StoneWall_Dark.png`: `PPU = 100`, `WrapMode = Repeat`.
  - `FloatingMossPlatform_01/02`: `PPU = texHeight / 0.50f` (recortados físicamente a su rectángulo opaco para encajar en colliders de alto `0.50u` en `Tiled`).
  - `ForestGroundTile_01/02` y `ObsidianWall_01`: `PPU = texHeight / 1.00f` (recortados sin margen transparente para evitar huecos al repetir en `Tiled`).
  - `Backgrounds/`: `PPU = 64`.
- **Pivotes:**
  - `Lumen_01`: pivote personalizado alineado a los pies respecto al `CapsuleCollider2D` (`0.65 x 1.0`).
  - Enemigos, jefes, farol, barriles, urnas, obeliscos, cofres, puertas, pinchos y `SkeletalCrow`: pivote en la base opaca inferior (`bottomPadding / texHeight`) para asentar sobre el piso sin flotar.
  - Proyectiles, ítems flotantes (`MemoryFragment`, `SoulVial`, etc.) y fondos: `Center`.

## 3. Animación Procedural (`ProceduralSpriteAnimator.cs`)
Los `Animator` legacy que referenciaban sprites viejos fueron deshabilitados (`enabled = false`). En su lugar, `ProceduralSpriteAnimator` anima a `Lumen`, enemigos y jefes por código sin alterar `SpriteRenderer.sprite`:
- **Idle:** respiración suave en `localScale.y` (`±3.5%`).
- **Correr/Patrullar:** rebote vertical rítmico (`runBounceSpeed = 12`, `runBounceAmplitude = 0.045`), inclinación en `Z` (`±6°`) y `flipX` automático en enemigos/jefes.
- **Salto / Aterrizaje:** *squash & stretch* (`0.86, 1.16` al despegar; `1.18, 0.82` al aterrizar).
- **Dash:** estiramiento horizontal (`1.24, 0.80`), flash cian y partículas `SpawnDashAfterimage`.
- **Ataque (`Q`):** `TriggerAttackLunge(facing)` sincronizado con el arco rotado de `ScytheSlash_Visual` (`CrystalScythe_01`/`02`).
- **Daño:** parpadeo rojo/blanco breve suscrito a `EnemyBase.OnDamaged` y `PlayerStats.OnHealthChanged`.

## 4. Audio y VFX (`AudioManager` y `VFXManager`)
- **`AudioManager` (`Assets/_Project/Scripts/Core/AudioManager.cs`):** genera en `Awake()` 14 clips procedurales en memoria (`22050 Hz`: `SFX_Jump`, `SFX_Dash`, `SFX_Slash`, `SFX_Hit`, `SFX_Orb`, `SFX_Damage`, `SFX_Chime`, `SFX_Victory`, `SFX_HealStart`, `SFX_HealComplete`, `SFX_HealInterrupt`, `SFX_PostureBreak`, `SFX_MemoryRend`, `SFX_Explosion`) reproducidos vía `AudioSource.PlayOneShot` (`volume = 0.35f`). No requiere archivos `.wav`/`.ogg` externos.
- **`VFXManager` (`Assets/_Project/Scripts/Core/VFXManager.cs`):** gestiona motas ambientales, estelas de corte (`SpawnSlashTrail`), chispas de impacto (`SpawnHitSparks` + flash de `ArcaneBurstVfx_01`), estelas de dash, partículas de curación y explosiones.
- **Charcos de ácido (`AcidPoolVisual.cs`):** textura procedural `Point`/`RGBA32` (`64x24`) con PPU exacto al alto del pozo (`texHeight / poolSize.y`) para no repetir verticalmente, degradado `#0E3B1E -> #22A83B -> #7DFF3B/#C8FF6B`, crestas animadas y `ParticleSystem` `AcidBubbles_PS`.
