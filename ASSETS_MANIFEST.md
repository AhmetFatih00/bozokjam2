# Kibrit ve Mürekkep (Matchstick & Ink) — Unity 2D Asset & Sistem Manifesti

Bu dosya, Unity 6 (`6000.7.0f1` URP 2D) projesine aktarılan tüm el çizimi suluboya asset'leri, C# mimarisini ve **Level 1** sahnesini tek tıkla kurmak için gereken adımları içerir.

---

## 1. Hızlı Kurulum (Unity Editör İçi Otomatik Oluşturma)

Unity Editör'e geçip script derlemesinin bitmesini bekledikten sonra üst menüden çalıştırın:

1. **`Tools -> Kibrit ve Mürekkep -> 2. Build Prefabs & Level 1 Tutorial Scene`**
   - Otomatik olarak adım 1'i (`Configure Art Import Settings & Slice Sprites`) de çalıştırır:
     - Tüm `Assets/Art/` görsellerini `Sprite (2D and UI)`, `Filter Mode: Bilinear`, `Compression: None` olarak ayarlar.
     - 8 karakter sprite sheet'ini `256 x 256` grid olarak keser (Nox: `Bottom`, Luma: `Center` pivot).
     - Zemin bloklarının yürüme çim çizgisini (`pivotY = 470/512`) ve zemin objelerinin alt tabanlarını (`BottomCenter`) otomatik hizalar.
   - `Assets/Prefabs/` altına tüm prefab'ları üretir ve 4 bölgeli, çok katlı **`Assets/Scenes/Level1_Tutorial.unity`** sahnesini kurup kaydeder.
2. **Play** tuşuna basıp hemen oynayın!

---

## 2. Kontroller

| Eylem | Klavye | Gamepad | Mobil HUD |
|---|---|---|---|
| Hareket | `A` / `D` veya `Sol` / `Sağ Ok` | Sol Analog / D-Pad | Sol Alt D-Pad |
| Zıplama (Luma basılı tutunca **Süzülme**) | `Space` / `W` / `Yukarı Ok` | South (`A`/`X`) | `ZIPLA` |
| Özel Yetenek (**Bloom Cast** / **Ignite**) | `E` / `F` | West (`X`/`Kare`) | `YETENEK` |
| Atılma / Kayma (**Nox Slide/Dash**) | `Shift` / `K` | East (`B`/`Daire`) | `DASH` |
| Karakter Değiştir (Luma ↔ Nox) | `Tab` | North (`Y`/`Üçgen`) | `DEGISTIR` veya Portre İkonu |

---

## 3. Üretilen El Çizimi Asset'ler (`Assets/Art/`)

- **Karakterler (`Assets/Art/Characters/`):**
  - Luma: `Luma_Idle_4f.png` (`1024x256`), `Luma_FloatMove_5f.png`, `Luma_AirJump_5f.png`, `Luma_BloomCast_5f.png` (`1280x256`)
  - Nox: `Nox_Idle_4f.png` (`1024x256`), `Nox_SlideDash_5f.png`, `Nox_BounceJump_5f.png`, `Nox_Ignite_5f.png` (`1280x256`)
- **Parallax (`Assets/Art/Environment/Backgrounds/`, `1920x1080`, `Repeat`, PPU `100`):**
  - `BG_Layer1_FarMountains.png`, `BG_Layer2_MidForest.png`, `BG_Layer3_ForegroundVines.png`
- **Zemin & Yüzen Platformlar (`Assets/Art/Environment/Tilesets/`, PPU `128`):**
  - `Terrain_GroundBlock.png` (`1024x512`, `Repeat`), `Terrain_CliffEdgeLeft.png`, `Terrain_CliffEdgeRight.png`, `Terrain_WaterBed.png` (`Repeat`), `Platform_FloatingVine.png`, `Platform_InkStone.png`
- **Etkileşimli Objeler & Tehlikeler (`Assets/Art/Props/`, PPU `128`):**
  - `Prop_FloraSprout.png`, `Prop_VineBridge.png`, `Prop_Lanternpost_Off.png`, `Prop_Lanternpost_On.png`, `Prop_WoodenBarrier_Intact.png`, `Prop_WoodenBarrier_Burning.png`
  - `Hazard_DarkBrambles.png`, `Hazard_DeepWaterPool.png` (`Repeat`), `Hazard_SoftMoonbeam.png`
- **VFX, Tether & UI (`Assets/Art/VFX/` & `Assets/Art/UI/`):**
  - `Tether_Beam_Tileable.png` (`Repeat`), `VFX_InkSplash.png`, `VFX_WarmGlowOrb.png`, `VFX_CoolSparkles.png`, `VFX_WaterDrip.png`, `VFX_MagicBurst.png`
  - `UI_Heart_Full/Half/Empty.png`, `UI_Portrait_Luma/Nox.png`, `UI_TetherBar_Frame/Fill.png`, `UI_Controls_Dpad/Button.png`
