using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace MatchstickAndInk.EditorTools
{
    /// <summary>
    /// One-click Unity 6 URP 2D setup tools for "Kibrit ve Murekkep (Matchstick & Ink)":
    /// 1) Configures unified hand-painted watercolor sprite imports, exact ground/prop pivots, & slices character sheets.
    /// 2) Builds reusable prefabs and the cohesive, multi-elevation Level1_Tutorial puzzle scene.
    /// </summary>
    [InitializeOnLoad]
    public static class MatchstickInkSetup
    {
        private const string ArtRoot = "Assets/Art";
        private const string PrefabsRoot = "Assets/Prefabs";
        private const string MaterialsRoot = "Assets/Materials";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string Level1ScenePath = "Assets/Scenes/Level1_Tutorial.unity";
        private const string TmpFontAssetPath = "Assets/Fonts/MatchstickUI_SDF.asset";
        private const string SceneVersionKey = "MatchstickInk_Level1Version";
        private const int CurrentSceneVersion = 23;
        private const string MainMenuVersionKey = "MatchstickInk_MainMenuVersion";
        private const int CurrentMainMenuVersion = 6;

        private enum SegmentKind
        {
            Flat,
            StaticBridgeGap,
            FloraBridgeGap,
            DoubleBridgeLake,
            InkLakeCrossing,
            SkyVineArchipelago,
            ElevatedTerraceStep,
            DescendingTerraceStep,
            SplitRoute,
            MovingLakeCrossing,
            BounceCanyon,
            UpdraftSkyClimb,
            VerticalInkTower,
            MoonbeamGauntlet,
            DualTierCoopPuzzle
        }

        private struct PropPlacement
        {
            public string Kind;
            public float OffsetX;
            public float OffsetY;
        }

        private class LevelSegmentSpec
        {
            public SegmentKind Kind;
            public float FlatWidth = 8f;
            public PropPlacement[] Props;
        }

        private class LevelSpec
        {
            public int Number;
            public string SceneName;
            public string DisplayName;
            public string BiomeName = "Serin Sabah Sisi";
            public string IntroQuote = "";
            public float IntroDuration = 2.5f;
            public string NextSceneName;
            public float StartElevation;
            public Color SkyColor;
            public Color LightColor;
            public float LightIntensity;
            public Color MountainTint = Color.white;
            public Color ForestTint = Color.white;
            public Color MistTint = new Color(1f, 1f, 1f, 0.55f);
            public int FireflyCount = 24;
            public Color FireflyPrimaryColor = new Color(1.0f, 0.90f, 0.58f, 1f);
            public Color FireflySecondaryColor = new Color(0.66f, 0.94f, 1f, 1f);
            public float FireflyScaleMult = 1.0f;
            public float FireflyAlphaMult = 1.0f;
            public float FireflyPulseMult = 1.0f;
            public bool HasInkFloodChase = false;
            public LevelSegmentSpec[] Segments;
        }

        private struct PrefabBundle
        {
            public GameObject Luma;
            public GameObject Nox;
            public GameObject FloraBridge;
            public GameObject WoodenBarrier;
            public GameObject DarkBrambles;
            public GameObject Lantern;
            public GameObject DeepWater;
            public GameObject Moonbeam;
            public GameObject NextLevelPortal;
            public GameObject LightSpark;
            public GameObject MovingPlatformVine;
            public GameObject MovingPlatformInk;
            public GameObject CrumblingPlatform;
            public GameObject WindUpdraft;
            public GameObject BouncePad;
            public GameObject PulsingMoonbeam;
            public GameObject RuneGate;
            public GameObject LumaRuneSwitch;
            public GameObject NoxRuneSwitch;
            public GameObject InkFloodWave;
            public Sprite EclipseWaveSprite;
            public GameObject BloomVfx;
            public GameObject IgniteVfx;
            public Material TetherMat;

            // 16 New Watercolor Obstacle Prefabs
            public GameObject BirchLogBarrier;
            public GameObject PaleWoodBarricade;
            public GameObject WhiteRootWall;
            public GameObject CharredStump;
            public GameObject DarkSpikeRock;
            public GameObject InkThornWall;
            public GameObject IronWoodBarricade;
            public GameObject ThornyFallenLog;
            public GameObject IceCrystalSpikes;
            public GameObject LimestoneCluster;
            public GameObject BrokenMarblePillar;
            public GameObject WhiteRockStairs;
            public GameObject WhiteStoneCairn;
            public GameObject DarkObelisk;
            public GameObject RuinedStoneWall;
            public GameObject DarkRootArch;
        }

        // Terrain_GroundBlock is 512px tall with walkable grass line at y=42px from top -> pivotY = (512 - 42)/512
        private const float GroundTopPivotY = 470f / 512f;

        static MatchstickInkSetup()
        {
            if (EditorPrefs.GetInt(SceneVersionKey, 0) < CurrentSceneVersion)
            {
                EditorApplication.delayCall += TryAutoBuildLevel1;
            }
            else if (EditorPrefs.GetInt(MainMenuVersionKey, 0) < CurrentMainMenuVersion)
            {
                EditorApplication.delayCall += TryAutoRebuildMainMenu;
            }
        }

        private static void TryAutoBuildLevel1()
        {
            if (EditorPrefs.GetInt(SceneVersionKey, 0) >= CurrentSceneVersion)
                return;
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            EditorPrefs.SetInt(SceneVersionKey, CurrentSceneVersion);
            EditorPrefs.SetInt(MainMenuVersionKey, CurrentMainMenuVersion);
            BuildPrefabsAndLevel1();
        }

        private static void TryAutoRebuildMainMenu()
        {
            if (EditorPrefs.GetInt(MainMenuVersionKey, 0) >= CurrentMainMenuVersion)
                return;
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            EditorPrefs.SetInt(MainMenuVersionKey, CurrentMainMenuVersion);
            RebuildMainMenuOnly();
        }

        [MenuItem("Tools/Kibrit ve Mürekkep/1. Configure Art Import Settings & Slice Sprites", priority = 1)]
        public static void ConfigureAllArtImports()
        {
            AssetDatabase.Refresh();
            EnsureNextLevelArrowSprite();

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot });
            int slicedCount = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                string fileName = Path.GetFileNameWithoutExtension(path);
                bool isBackground = path.Contains("/Environment/Backgrounds/");
                bool isNewObstacle = path.Contains("/NewObstacles/");
                bool isTileableStrip = fileName.Contains("Tether_Beam") || fileName.Contains("DeepWaterPool") ||
                                       fileName == "Terrain_GroundBlock" || fileName == "Terrain_WaterBed";
                int parsedFrameCount = 0;
                bool isCharacterSheet = path.Contains("/Characters/") && TryGetCharacterSheetFrameCount(fileName, out parsedFrameCount);

                importer.textureType = TextureImporterType.Sprite;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.spritePixelsPerUnit = isBackground ? 100f : (isNewObstacle ? 480f : 128f);
                importer.wrapMode = (isBackground || isTileableStrip) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

                if (isCharacterSheet)
                {
                    int frameCount = parsedFrameCount;
                    Vector2 pivot = path.Contains("/Nox/")
                        ? new Vector2(0.5f, 0.0625f)
                        : new Vector2(0.5f, 0.5f);

                    importer.spriteImportMode = SpriteImportMode.Multiple;
                    importer.SaveAndReimport();

                    SliceCharacterSheet(importer, fileName, frameCount, 256, 256, pivot);
                    slicedCount++;
                }
                else
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    TextureImporterSettings texSettings = new TextureImporterSettings();
                    importer.ReadTextureSettings(texSettings);

                    if (fileName == "Terrain_GroundBlock" || fileName == "Terrain_CliffEdgeLeft" || fileName == "Terrain_CliffEdgeRight")
                    {
                        texSettings.spriteAlignment = (int)SpriteAlignment.Custom;
                        texSettings.spritePivot = new Vector2(0.5f, GroundTopPivotY);
                    }
                    else if (fileName == "Platform_FloatingVine" || fileName == "Platform_InkStone")
                    {
                        texSettings.spriteAlignment = (int)SpriteAlignment.Custom;
                        texSettings.spritePivot = new Vector2(0.5f, 0.80f);
                    }
                    else if (isNewObstacle || IsBottomAnchoredProp(fileName))
                    {
                        texSettings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                        texSettings.spritePivot = new Vector2(0.5f, 0f);
                    }
                    else
                    {
                        texSettings.spriteAlignment = (int)SpriteAlignment.Center;
                        texSettings.spritePivot = new Vector2(0.5f, 0.5f);
                    }

                    importer.SetTextureSettings(texSettings);
                    importer.SaveAndReimport();
                }
            }

            AssetDatabase.Refresh();
            Debug.Log($"[Matchstick & Ink] Configured {guids.Length} textures and sliced {slicedCount} character sprite sheets.");
        }

        private static bool TryGetCharacterSheetFrameCount(string fileName, out int frameCount)
        {
            frameCount = 0;
            if (string.IsNullOrEmpty(fileName) || !fileName.EndsWith("f"))
                return false;

            int sep = fileName.LastIndexOf('_');
            if (sep < 0 || sep >= fileName.Length - 2)
                return false;

            string countStr = fileName.Substring(sep + 1, fileName.Length - sep - 2);
            return int.TryParse(countStr, out frameCount) && frameCount > 1;
        }

        private static bool IsBottomAnchoredProp(string fileName)
        {
            return fileName.StartsWith("Prop_Lanternpost_") ||
                   fileName.StartsWith("Prop_WoodenBarrier_") ||
                   fileName == "Prop_FloraSprout" ||
                   fileName == "Prop_VineBridge" ||
                   fileName == "Hazard_DarkBrambles" ||
                   fileName == "Hazard_SoftMoonbeam";
        }

        private static void SliceCharacterSheet(TextureImporter importer, string baseName, int frameCount, int cellW, int cellH, Vector2 pivot)
        {
            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            List<SpriteRect> rects = new List<SpriteRect>(frameCount);
            for (int i = 0; i < frameCount; i++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{baseName}_{i}",
                    rect = new Rect(i * cellW, 0, cellW, cellH),
                    alignment = SpriteAlignment.Custom,
                    pivot = pivot,
                    spriteID = GUID.Generate()
                });
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        [MenuItem("Tools/Kibrit ve Mürekkep/2. Build Prefabs & All 10 Levels", priority = 2)]
        public static void BuildPrefabsAndLevel1()
        {
            BuildPrefabsAndAllLevels();
        }

        [MenuItem("Tools/Kibrit ve Mürekkep/3. Rebuild Main Menu Only", priority = 3)]
        public static void RebuildMainMenuOnly()
        {
            AssetDatabase.Refresh();
            ConfigureAllArtImports();
            EnsureTmpUiFontAsset();
            BuildMainMenuScene(MainMenuScenePath);
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Matchstick & Ink] Rebuilt hand-painted LUMA VE NOX MainMenu scene at " + MainMenuScenePath);
        }

        public static void BuildPrefabsAndAllLevels()
        {
            ConfigureAllArtImports();

            EnsureFolder(PrefabsRoot);
            EnsureFolder($"{PrefabsRoot}/Obstacles");
            EnsureFolder(MaterialsRoot);
            EnsureFolder("Assets/Scenes");
            EnsureTmpUiFontAsset();

            Sprite[] lumaIdle = LoadOrderedSprites("Assets/Art/Characters/Luma/Luma_Idle_8f.png");
            Sprite[] lumaMove = LoadOrderedSprites("Assets/Art/Characters/Luma/Luma_FloatMove_8f.png");
            Sprite[] lumaJump = LoadOrderedSprites("Assets/Art/Characters/Luma/Luma_AirJump_8f.png");
            Sprite[] lumaBloom = LoadOrderedSprites("Assets/Art/Characters/Luma/Luma_BloomCast_5f.png");

            Sprite[] noxIdle = LoadOrderedSprites("Assets/Art/Characters/Nox/Nox_Idle_8f.png");
            Sprite[] noxMove = LoadOrderedSprites("Assets/Art/Characters/Nox/Nox_SlideDash_8f.png");
            Sprite[] noxJump = LoadOrderedSprites("Assets/Art/Characters/Nox/Nox_BounceJump_8f.png");
            Sprite[] noxIgnite = LoadOrderedSprites("Assets/Art/Characters/Nox/Nox_Ignite_5f.png");

            GameObject vfxBloom = CreateVfxPrefab("VFX_BloomBurst", "Assets/Art/VFX/VFX_CoolSparkles.png", new Color(0.85f, 0.98f, 1f, 0.95f), 0.5f, 0.35f, 1.3f);
            GameObject vfxInk = CreateVfxPrefab("VFX_InkBurst", "Assets/Art/VFX/VFX_InkSplash.png", Color.white, 0.45f, 0.45f, 1.35f);
            GameObject vfxMagic = CreateVfxPrefab("VFX_MagicBurst", "Assets/Art/VFX/VFX_MagicBurst.png", Color.white, 0.45f, 0.4f, 1.45f);
            GameObject vfxGlowOrb = CreateVfxPrefab("VFX_WarmGlowOrb", "Assets/Art/VFX/VFX_WarmGlowOrb.png", Color.white, 0.6f, 0.45f, 1.4f);

            PhysicsMaterial2D noFrictionMat = CreateNoFrictionPhysicsMaterial();

            PrefabBundle bundle = new PrefabBundle
            {
                Luma = CreateLumaPrefab(lumaIdle, lumaMove, lumaJump, lumaBloom, vfxBloom, noFrictionMat),
                Nox = CreateNoxPrefab(noxIdle, noxMove, noxJump, noxIgnite, vfxInk, vfxMagic, noFrictionMat),
                FloraBridge = CreateFloraBridgePrefab(vfxBloom),
                WoodenBarrier = CreateObstaclePrefab("WoodenBarrier", DestructibleObstacle.ObstacleKind.WoodenBarrier,
                    "Assets/Art/Props/Prop_WoodenBarrier_Intact.png", "Assets/Art/Props/Prop_WoodenBarrier_Burning.png", false, vfxInk, vfxMagic),
                DarkBrambles = CreateObstaclePrefab("DarkBrambles", DestructibleObstacle.ObstacleKind.DarkBrambles,
                    "Assets/Art/Props/Hazard_DarkBrambles.png", null, true, vfxInk, vfxMagic),
                Lantern = CreateLanternPrefab(vfxGlowOrb),
                DeepWater = CreateHazardPrefab("DeepWaterPool", HazardZone.HazardType.DeepWater,
                    "Assets/Art/Props/Hazard_DeepWaterPool.png", true, true, new Vector2(3.8f, 1.35f), new Color(1f, 1f, 1f, 0.94f), true),
                Moonbeam = CreateMoonbeamPrefab(),
                NextLevelPortal = CreateNextLevelPortalPrefab(),
                LightSpark = CreateLightSparkPrefab(vfxBloom),
                MovingPlatformVine = CreateMovingPlatformPrefab("MovingPlatformVine", "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f)),
                MovingPlatformInk = CreateMovingPlatformPrefab("MovingPlatformInk", "Assets/Art/Environment/Tilesets/Platform_InkStone.png", new Vector2(2.75f, 0.42f)),
                CrumblingPlatform = CreateCrumblingPlatformPrefab(vfxInk),
                WindUpdraft = CreateWindUpdraftPrefab(),
                BouncePad = CreateBouncePadPrefab(vfxInk),
                PulsingMoonbeam = CreatePulsingMoonbeamPrefab(),
                RuneGate = CreateRuneGatePrefab(vfxMagic),
                LumaRuneSwitch = CreateRuneSwitchPrefab("LumaRuneSwitch", SpiritRuneSwitch.SwitchSpirit.LumaBloom, vfxBloom),
                NoxRuneSwitch = CreateRuneSwitchPrefab("NoxRuneSwitch", SpiritRuneSwitch.SwitchSpirit.NoxIgnite, vfxMagic),
                InkFloodWave = CreateInkFloodPrefab(vfxInk),
                EclipseWaveSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_EclipseWave.png"),
                BloomVfx = vfxBloom,
                IgniteVfx = vfxMagic,
                TetherMat = CreateTetherMaterial(),

                // Nox-destructible light wood / root / charred barriers (no contact damage to Luma)
                BirchLogBarrier = CreateObstaclePrefab("BirchLogBarrier", DestructibleObstacle.ObstacleKind.WoodenBarrier,
                    "Assets/Art/Props/NewObstacles/Light/02_acik_beyaz_hus_kutuk_engeli.png", null, false, vfxInk, vfxMagic,
                    new Vector2(1.85f, 1.05f), $"{PrefabsRoot}/Obstacles"),
                PaleWoodBarricade = CreateObstaclePrefab("PaleWoodBarricade", DestructibleObstacle.ObstacleKind.WoodenBarrier,
                    "Assets/Art/Props/NewObstacles/Light/04_acik_solgun_ahsap_barikat.png", null, false, vfxInk, vfxMagic,
                    new Vector2(1.80f, 1.15f), $"{PrefabsRoot}/Obstacles"),
                WhiteRootWall = CreateObstaclePrefab("WhiteRootWall", DestructibleObstacle.ObstacleKind.WoodenBarrier,
                    "Assets/Art/Props/NewObstacles/Light/06_acik_beyaz_kurumus_kok_duvari.png", null, false, vfxInk, vfxMagic,
                    new Vector2(1.90f, 1.35f), $"{PrefabsRoot}/Obstacles"),
                CharredStump = CreateObstaclePrefab("CharredStump", DestructibleObstacle.ObstacleKind.WoodenBarrier,
                    "Assets/Art/Props/NewObstacles/Dark/03_koyu_komurlesmis_agac_kutugu.png", null, false, vfxInk, vfxMagic,
                    new Vector2(1.60f, 1.40f), $"{PrefabsRoot}/Obstacles"),

                // Nox-destructible dark thorny / spiked barriers (hurts Luma on touch)
                DarkSpikeRock = CreateObstaclePrefab("DarkSpikeRock", DestructibleObstacle.ObstacleKind.DarkBrambles,
                    "Assets/Art/Props/NewObstacles/Dark/01_koyu_sivri_kaya_bariyeri.png", null, true, vfxInk, vfxMagic,
                    new Vector2(1.85f, 1.45f), $"{PrefabsRoot}/Obstacles"),
                InkThornWall = CreateObstaclePrefab("InkThornWall", DestructibleObstacle.ObstacleKind.DarkBrambles,
                    "Assets/Art/Props/NewObstacles/Dark/02_koyu_murekkep_diken_duvari.png", null, true, vfxInk, vfxMagic,
                    new Vector2(1.85f, 1.65f), $"{PrefabsRoot}/Obstacles"),
                IronWoodBarricade = CreateObstaclePrefab("IronWoodBarricade", DestructibleObstacle.ObstacleKind.DarkBrambles,
                    "Assets/Art/Props/NewObstacles/Dark/04_koyu_demir_ve_ahsap_barikat.png", null, true, vfxInk, vfxMagic,
                    new Vector2(1.95f, 1.35f), $"{PrefabsRoot}/Obstacles"),
                ThornyFallenLog = CreateObstaclePrefab("ThornyFallenLog", DestructibleObstacle.ObstacleKind.DarkBrambles,
                    "Assets/Art/Props/NewObstacles/Dark/07_koyu_dikenli_devrik_govde.png", null, true, vfxInk, vfxMagic,
                    new Vector2(2.05f, 1.35f), $"{PrefabsRoot}/Obstacles"),

                // Light/Ice Crystal Hazard (Luma-safe, hurts Nox like light crystals)
                IceCrystalSpikes = CreateIceCrystalPrefab(),

                // Solid climbable / steppable stone terrain props
                LimestoneCluster = CreateSolidStoneObstaclePrefab("LimestoneCluster",
                    "Assets/Art/Props/NewObstacles/Light/01_acik_kirectasi_kaya_kumesi.png", new Vector2(1.60f, 1.05f)),
                BrokenMarblePillar = CreateSolidStoneObstaclePrefab("BrokenMarblePillar",
                    "Assets/Art/Props/NewObstacles/Light/05_acik_mermer_kirik_sutun.png", new Vector2(1.30f, 1.35f)),
                WhiteRockStairs = CreateSolidStoneObstaclePrefab("WhiteRockStairs",
                    "Assets/Art/Props/NewObstacles/Light/07_acik_likenli_beyaz_kaya_basamagi.png", new Vector2(1.85f, 0.62f),
                    null, true, new Vector2(0.95f, 1.22f), new Vector2(0.45f, 0.61f)),
                WhiteStoneCairn = CreateSolidStoneObstaclePrefab("WhiteStoneCairn",
                    "Assets/Art/Props/NewObstacles/Light/08_acik_beyaz_tas_yigini_engeli.png", new Vector2(1.45f, 1.55f),
                    new Vector3(0.82f, 0.82f, 1f)),
                DarkObelisk = CreateSolidStoneObstaclePrefab("DarkObelisk",
                    "Assets/Art/Props/NewObstacles/Dark/05_koyu_catlak_tas_dikilitas.png", new Vector2(1.25f, 1.65f),
                    new Vector3(0.85f, 0.85f, 1f)),
                RuinedStoneWall = CreateSolidStoneObstaclePrefab("RuinedStoneWall",
                    "Assets/Art/Props/NewObstacles/Dark/08_koyu_yikik_tas_duvar.png", new Vector2(1.90f, 0.65f),
                    null, false, new Vector2(0.95f, 1.28f), new Vector2(0.48f, 0.64f)),

                // Thorny root archway (blocks & hurts Luma; Nox can ignite or dash through)
                DarkRootArch = CreateObstaclePrefab("DarkRootArch", DestructibleObstacle.ObstacleKind.DarkBrambles,
                    "Assets/Art/Props/NewObstacles/Dark/06_koyu_kok_kemeri_engeli.png", null, true, vfxInk, vfxMagic,
                    new Vector2(2.35f, 1.45f), $"{PrefabsRoot}/Obstacles")
            };

            LevelSpec[] levels = GetAllLevelSpecs();
            List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>(levels.Length + 1);

            BuildMainMenuScene(MainMenuScenePath);
            buildScenes.Add(new EditorBuildSettingsScene(MainMenuScenePath, true));

            for (int i = 0; i < levels.Length; i++)
            {
                string scenePath = $"Assets/Scenes/{levels[i].SceneName}.unity";
                BuildLevelScene(levels[i], levels.Length, bundle, scenePath);
                buildScenes.Add(new EditorBuildSettingsScene(scenePath, true));
            }

            // MainMenu at index 0, followed by Levels 1..10 at indices 1..10.
            EditorBuildSettings.scenes = buildScenes.ToArray();
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Matchstick & Ink] Built MainMenu and all {levels.Length} levels successfully and registered them in Build Settings.");
        }

        private static LevelSpec[] GetAllLevelSpecs()
        {
            return new[]
            {
                // --- BİYOM 1 (Bölüm 1–3): Serin Sabah Sisi (buz mavisi & adaçayı yeşili) ---
                new LevelSpec
                {
                    Number = 1,
                    SceneName = "Level1_Tutorial",
                    DisplayName = "Uyanış Çayırı",
                    BiomeName = "Serin Sabah Sisi",
                    IntroQuote = "Karanlık ormanda kopmayan tek şey, ışıkla mürekkebin bağıydı. [Tab] ile iki ruhu yönet, yolu birlikte aç.",
                    IntroDuration = 3.8f,
                    NextSceneName = "Level2_WhisperingBrook",
                    SkyColor = new Color(0.82f, 0.90f, 0.95f, 1f),
                    LightColor = new Color(0.92f, 0.97f, 0.99f, 1f),
                    LightIntensity = 0.97f,
                    MountainTint = new Color(0.90f, 0.96f, 1.00f, 1f),
                    ForestTint = new Color(0.86f, 0.96f, 0.91f, 1f),
                    MistTint = new Color(0.90f, 0.98f, 0.97f, 0.54f),
                    FireflyCount = 24,
                    FireflyPrimaryColor = new Color(0.74f, 0.95f, 1.00f, 1f),
                    FireflySecondaryColor = new Color(0.76f, 0.96f, 0.80f, 1f),
                    Segments = new[]
                    {
                        SegFlat(16f, Prop("PaleWoodBarricade", 12.8f)),
                        Seg(SegmentKind.StaticBridgeGap),
                        SegFlat(16f, Prop("Lantern", 2.2f), Prop("LimestoneCluster", 6.8f), Prop("DarkBrambles", 12.2f)),
                        Seg(SegmentKind.FloraBridgeGap),
                        Seg(SegmentKind.ElevatedTerraceStep, Prop("BirchLogBarrier", 14.2f), Prop("SoftMoonbeam", 19.0f))
                    }
                },
                new LevelSpec
                {
                    Number = 2,
                    SceneName = "Level2_WhisperingBrook",
                    DisplayName = "Fısıltılı İkiz Göl",
                    BiomeName = "Serin Sabah Sisi",
                    IntroQuote = "Suyun üstünde süzülen ışık, kıyıdaki mürekkebe köprü kurar.",
                    IntroDuration = 2.5f,
                    NextSceneName = "Level3_BrambleHollow",
                    SkyColor = new Color(0.78f, 0.90f, 0.94f, 1f),
                    LightColor = new Color(0.90f, 0.98f, 0.98f, 1f),
                    LightIntensity = 0.95f,
                    MountainTint = new Color(0.86f, 0.95f, 0.98f, 1f),
                    ForestTint = new Color(0.82f, 0.95f, 0.88f, 1f),
                    MistTint = new Color(0.86f, 0.98f, 0.96f, 0.52f),
                    FireflyCount = 26,
                    FireflyPrimaryColor = new Color(0.72f, 0.94f, 1.00f, 1f),
                    FireflySecondaryColor = new Color(0.78f, 0.96f, 0.82f, 1f),
                    Segments = new[]
                    {
                        SegFlat(16f, Prop("BirchLogBarrier", 12.0f)),
                        Seg(SegmentKind.MovingLakeCrossing),
                        Seg(SegmentKind.DoubleBridgeLake, Prop("Lantern", 14.8f)),
                        Seg(SegmentKind.SplitRoute, Prop("BouncePad", 3.6f), Prop("ThornyFallenLog", 8.5f), Prop("WhiteRockStairs", 12.2f)),
                        SegFlat(16f, Prop("WhiteRootWall", 5.5f), Prop("IceCrystalSpikes", 11.5f))
                    }
                },
                new LevelSpec
                {
                    Number = 3,
                    SceneName = "Level3_BrambleHollow",
                    DisplayName = "Dikenli Kanyon",
                    BiomeName = "Serin Sabah Sisi",
                    IntroQuote = "Keskin dikenler ışığı yaralar; ama mürekkebin ateşi yol açar.",
                    IntroDuration = 2.5f,
                    NextSceneName = "Level4_TwinBridges",
                    StartElevation = 2.2f,
                    SkyColor = new Color(0.76f, 0.88f, 0.91f, 1f),
                    LightColor = new Color(0.90f, 0.96f, 0.96f, 1f),
                    LightIntensity = 0.94f,
                    MountainTint = new Color(0.84f, 0.93f, 0.96f, 1f),
                    ForestTint = new Color(0.78f, 0.90f, 0.84f, 1f),
                    MistTint = new Color(0.84f, 0.95f, 0.92f, 0.55f),
                    FireflyCount = 26,
                    FireflyPrimaryColor = new Color(0.74f, 0.94f, 0.98f, 1f),
                    FireflySecondaryColor = new Color(0.82f, 0.96f, 0.84f, 1f),
                    Segments = new[]
                    {
                        SegFlat(16f, Prop("DarkRootArch", 10.5f)),
                        Seg(SegmentKind.BounceCanyon, Prop("Lantern", 2.0f)),
                        Seg(SegmentKind.DescendingTerraceStep, Prop("Lantern", 14.0f), Prop("CharredStump", 19.2f)),
                        Seg(SegmentKind.InkLakeCrossing, Prop("BirchLogBarrier", 9.0f, 1.25f)),
                        SegFlat(16f, Prop("DarkSpikeRock", 4.8f), Prop("SoftMoonbeam", 11.2f))
                    }
                },
                // --- BİYOM 2 (Bölüm 4–6): Ay Işığı Tapınağı (lavanta & gümüş mavi) ---
                new LevelSpec
                {
                    Number = 4,
                    SceneName = "Level4_TwinBridges",
                    DisplayName = "Rüzgarlı Gökyüzü Köprüleri",
                    BiomeName = "Ay Işığı Tapınağı",
                    IntroQuote = "Yükselen rüzgârda Luma süzülür, gökyüzündeki mühürleri uyandırır.",
                    IntroDuration = 2.5f,
                    NextSceneName = "Level5_InkstoneSteps",
                    SkyColor = new Color(0.74f, 0.77f, 0.92f, 1f),
                    LightColor = new Color(0.84f, 0.86f, 1.00f, 1f),
                    LightIntensity = 0.86f,
                    MountainTint = new Color(0.82f, 0.83f, 0.99f, 1f),
                    ForestTint = new Color(0.74f, 0.78f, 0.95f, 1f),
                    MistTint = new Color(0.84f, 0.84f, 1.00f, 0.56f),
                    FireflyCount = 30,
                    FireflyPrimaryColor = new Color(0.84f, 0.82f, 1.00f, 1f),
                    FireflySecondaryColor = new Color(0.72f, 0.92f, 1.00f, 1f),
                    FireflyScaleMult = 1.06f,
                    FireflyAlphaMult = 1.08f,
                    Segments = new[]
                    {
                        SegFlat(16f, Prop("BrokenMarblePillar", 9.5f), Prop("PaleWoodBarricade", 13.5f)),
                        Seg(SegmentKind.UpdraftSkyClimb, Prop("Lantern", 2.4f)),
                        Seg(SegmentKind.MovingLakeCrossing),
                        Seg(SegmentKind.FloraBridgeGap),
                        Seg(SegmentKind.DescendingTerraceStep, Prop("IronWoodBarricade", 16.5f))
                    }
                },
                new LevelSpec
                {
                    Number = 5,
                    SceneName = "Level5_InkstoneSteps",
                    DisplayName = "Mürekkep Kuleleri",
                    BiomeName = "Ay Işığı Tapınağı",
                    IntroQuote = "Çöken taşlarda bekleme; çevik sıçrayışla zirveye tırman.",
                    IntroDuration = 2.5f,
                    NextSceneName = "Level6_MoonlitSanctuary",
                    SkyColor = new Color(0.68f, 0.72f, 0.89f, 1f),
                    LightColor = new Color(0.80f, 0.83f, 1.00f, 1f),
                    LightIntensity = 0.83f,
                    MountainTint = new Color(0.78f, 0.80f, 0.97f, 1f),
                    ForestTint = new Color(0.68f, 0.74f, 0.92f, 1f),
                    MistTint = new Color(0.80f, 0.82f, 1.00f, 0.58f),
                    FireflyCount = 32,
                    FireflyPrimaryColor = new Color(0.84f, 0.80f, 1.00f, 1f),
                    FireflySecondaryColor = new Color(0.74f, 0.90f, 1.00f, 1f),
                    FireflyScaleMult = 1.08f,
                    FireflyAlphaMult = 1.12f,
                    Segments = new[]
                    {
                        SegFlat(16f, Prop("IronWoodBarricade", 11.8f)),
                        Seg(SegmentKind.VerticalInkTower, Prop("Lantern", 2.0f)),
                        Seg(SegmentKind.SkyVineArchipelago),
                        Seg(SegmentKind.DescendingTerraceStep, Prop("DarkObelisk", 14.2f), Prop("InkThornWall", 19.2f)),
                        SegFlat(16f, Prop("PulsingMoonbeam", 5.5f), Prop("SoftMoonbeam", 11.5f))
                    }
                },
                new LevelSpec
                {
                    Number = 6,
                    SceneName = "Level6_MoonlitSanctuary",
                    DisplayName = "Ay Işığı Tapınağı",
                    BiomeName = "Ay Işığı Tapınağı",
                    IntroQuote = "Ay ışığı mürekkebi yakar — ritmi izle, sırayla ilerle.",
                    IntroDuration = 2.5f,
                    NextSceneName = "Level7_FloatingVines",
                    SkyColor = new Color(0.62f, 0.67f, 0.86f, 1f),
                    LightColor = new Color(0.76f, 0.80f, 0.99f, 1f),
                    LightIntensity = 0.80f,
                    MountainTint = new Color(0.74f, 0.76f, 0.96f, 1f),
                    ForestTint = new Color(0.64f, 0.70f, 0.90f, 1f),
                    MistTint = new Color(0.76f, 0.80f, 1.00f, 0.60f),
                    FireflyCount = 34,
                    FireflyPrimaryColor = new Color(0.86f, 0.80f, 1.00f, 1f),
                    FireflySecondaryColor = new Color(0.76f, 0.92f, 1.00f, 1f),
                    FireflyScaleMult = 1.10f,
                    FireflyAlphaMult = 1.15f,
                    Segments = new[]
                    {
                        SegFlat(16f, Prop("DarkRootArch", 10.2f)),
                        Seg(SegmentKind.MoonbeamGauntlet, Prop("Lantern", 2.2f)),
                        Seg(SegmentKind.DualTierCoopPuzzle, Prop("Lantern", 2.2f)),
                        Seg(SegmentKind.InkLakeCrossing, Prop("SoftMoonbeam", 9.0f, 1.25f)),
                        SegFlat(16f, Prop("WhiteStoneCairn", 4.8f), Prop("GrandMoonbeam", 11.0f))
                    }
                },
                // --- BİYOM 3 (Bölüm 7–9): Kehribar Alacakaranlık (sıcak altın & derin lacivert) ---
                new LevelSpec
                {
                    Number = 7,
                    SceneName = "Level7_FloatingVines",
                    DisplayName = "Yüzen Adalar Takımadası",
                    BiomeName = "Kehribar Alacakaranlık",
                    IntroQuote = "Alacakaranlıkta süzülen adalar, yalnızca uyum içindeki iki ruhu taşır.",
                    IntroDuration = 2.5f,
                    NextSceneName = "Level8_EmberCrossing",
                    SkyColor = new Color(0.86f, 0.73f, 0.66f, 1f),
                    LightColor = new Color(1.00f, 0.88f, 0.76f, 1f),
                    LightIntensity = 0.88f,
                    MountainTint = new Color(0.94f, 0.80f, 0.76f, 1f),
                    ForestTint = new Color(0.46f, 0.50f, 0.72f, 1f),
                    MistTint = new Color(0.96f, 0.84f, 0.72f, 0.50f),
                    FireflyCount = 34,
                    FireflyPrimaryColor = new Color(1.00f, 0.84f, 0.44f, 1f),
                    FireflySecondaryColor = new Color(0.58f, 0.76f, 1.00f, 1f),
                    FireflyScaleMult = 1.12f,
                    FireflyAlphaMult = 1.15f,
                    Segments = new[]
                    {
                        SegFlat(16f, Prop("WhiteRootWall", 12.0f)),
                        Seg(SegmentKind.MovingLakeCrossing),
                        Seg(SegmentKind.UpdraftSkyClimb, Prop("Lantern", 2.2f)),
                        Seg(SegmentKind.SkyVineArchipelago),
                        Seg(SegmentKind.BounceCanyon, Prop("Lantern", 2.0f)),
                        SegFlat(16f, Prop("WhiteRockStairs", 5.0f), Prop("DarkSpikeRock", 11.2f))
                    }
                },
                new LevelSpec
                {
                    Number = 8,
                    SceneName = "Level8_EmberCrossing",
                    DisplayName = "Köz Kalesi",
                    BiomeName = "Kehribar Alacakaranlık",
                    IntroQuote = "Beyaz tohum ışığı, siyah tohum mürekkebi çağırır; kapı birlikte açılır.",
                    IntroDuration = 2.5f,
                    NextSceneName = "Level9_TwinTerraces",
                    SkyColor = new Color(0.79f, 0.65f, 0.62f, 1f),
                    LightColor = new Color(0.98f, 0.85f, 0.72f, 1f),
                    LightIntensity = 0.84f,
                    MountainTint = new Color(0.88f, 0.74f, 0.72f, 1f),
                    ForestTint = new Color(0.38f, 0.43f, 0.66f, 1f),
                    MistTint = new Color(0.94f, 0.78f, 0.66f, 0.52f),
                    FireflyCount = 36,
                    FireflyPrimaryColor = new Color(1.00f, 0.82f, 0.40f, 1f),
                    FireflySecondaryColor = new Color(0.56f, 0.74f, 1.00f, 1f),
                    FireflyScaleMult = 1.15f,
                    FireflyAlphaMult = 1.18f,
                    Segments = new[]
                    {
                        SegFlat(16f, Prop("IronWoodBarricade", 9.8f), Prop("CharredStump", 13.6f)),
                        Seg(SegmentKind.DualTierCoopPuzzle, Prop("Lantern", 2.2f)),
                        Seg(SegmentKind.BounceCanyon),
                        Seg(SegmentKind.MoonbeamGauntlet, Prop("Lantern", 2.2f)),
                        Seg(SegmentKind.DescendingTerraceStep, Prop("DarkObelisk", 14.5f), Prop("GrandMoonbeam", 19.8f))
                    }
                },
                new LevelSpec
                {
                    Number = 9,
                    SceneName = "Level9_TwinTerraces",
                    DisplayName = "Basamaklı Vadi",
                    BiomeName = "Kehribar Alacakaranlık",
                    IntroQuote = "Yükselirken düşme, inerken ayrılma — zirve hemen ileride.",
                    IntroDuration = 2.5f,
                    NextSceneName = "Level10_MoonlitFinale",
                    SkyColor = new Color(0.66f, 0.56f, 0.62f, 1f),
                    LightColor = new Color(0.96f, 0.83f, 0.68f, 1f),
                    LightIntensity = 0.80f,
                    MountainTint = new Color(0.76f, 0.68f, 0.76f, 1f),
                    ForestTint = new Color(0.30f, 0.36f, 0.58f, 1f),
                    MistTint = new Color(0.88f, 0.74f, 0.68f, 0.54f),
                    FireflyCount = 38,
                    FireflyPrimaryColor = new Color(1.00f, 0.84f, 0.42f, 1f),
                    FireflySecondaryColor = new Color(0.60f, 0.76f, 1.00f, 1f),
                    FireflyScaleMult = 1.18f,
                    FireflyAlphaMult = 1.22f,
                    Segments = new[]
                    {
                        SegFlat(16f, Prop("LimestoneCluster", 9.5f), Prop("DarkSpikeRock", 13.5f)),
                        Seg(SegmentKind.VerticalInkTower, Prop("Lantern", 2.0f)),
                        Seg(SegmentKind.MovingLakeCrossing),
                        Seg(SegmentKind.DescendingTerraceStep, Prop("Lantern", 13.5f), Prop("InkThornWall", 19.0f)),
                        Seg(SegmentKind.DualTierCoopPuzzle),
                        SegFlat(16f, Prop("IceCrystalSpikes", 5.0f), Prop("GrandMoonbeam", 11.2f))
                    }
                },
                // --- BİYOM 4 (Bölüm 10): Yıldızlı Gece Zirvesi (Mürekkep Tufanı Kovalamacası!) ---
                new LevelSpec
                {
                    Number = 10,
                    SceneName = "Level10_MoonlitFinale",
                    DisplayName = "Işık ve Mürekkep Zirvesi",
                    BiomeName = "Yıldızlı Gece Zirvesi",
                    IntroQuote = "Dev mürekkep tufanı yükseliyor! Luma ile köprüleri aç, Nox ile barikatları kır ve zirveye kaç!",
                    IntroDuration = 3.2f,
                    NextSceneName = "",
                    HasInkFloodChase = true,
                    SkyColor = new Color(0.24f, 0.29f, 0.48f, 1f),
                    LightColor = new Color(0.68f, 0.76f, 0.98f, 1f),
                    LightIntensity = 0.68f,
                    MountainTint = new Color(0.44f, 0.50f, 0.76f, 1f),
                    ForestTint = new Color(0.32f, 0.38f, 0.62f, 1f),
                    MistTint = new Color(0.46f, 0.56f, 0.84f, 0.58f),
                    FireflyCount = 52,
                    FireflyPrimaryColor = new Color(1.00f, 0.92f, 0.56f, 1f),
                    FireflySecondaryColor = new Color(0.66f, 0.96f, 1.00f, 1f),
                    FireflyScaleMult = 1.35f,
                    FireflyAlphaMult = 1.40f,
                    FireflyPulseMult = 1.30f,
                    Segments = new[]
                    {
                        SegFlat(16f, Prop("PaleWoodBarricade", 9.5f), Prop("DarkBrambles", 13.5f)),
                        Seg(SegmentKind.FloraBridgeGap, Prop("Lantern", 1.8f)),
                        Seg(SegmentKind.BounceCanyon, Prop("PaleWoodBarricade", 12.2f)),
                        Seg(SegmentKind.DoubleBridgeLake, Prop("Lantern", 1.8f)),
                        Seg(SegmentKind.UpdraftSkyClimb, Prop("DarkBrambles", 18.2f)),
                        Seg(SegmentKind.VerticalInkTower, Prop("Lantern", 1.8f)),
                        Seg(SegmentKind.DualTierCoopPuzzle, Prop("Lantern", 1.8f)),
                        SegFlat(14f, Prop("DarkSpikeRock", 4.5f), Prop("IceCrystalSpikes", 8.8f))
                    }
                }
            };
        }

        private static LevelSegmentSpec SegFlat(float width, params PropPlacement[] props)
        {
            return new LevelSegmentSpec { Kind = SegmentKind.Flat, FlatWidth = width, Props = props };
        }

        private static LevelSegmentSpec Seg(SegmentKind kind, params PropPlacement[] props)
        {
            return new LevelSegmentSpec { Kind = kind, Props = props };
        }

        private static PropPlacement Prop(string kind, float offsetX, float offsetY = 0f)
        {
            return new PropPlacement { Kind = kind, OffsetX = offsetX, OffsetY = offsetY };
        }

        private static void BuildLevelScene(LevelSpec spec, int totalLevels, PrefabBundle bundle, string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            float startY = spec.StartElevation;

            // --- CAMERA & GLOBAL LIGHT ---
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.0f;
            cam.backgroundColor = spec.SkyColor;
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(-3.0f, startY + 2.4f, -10f);

            CameraFollow2D camFollow = camGo.AddComponent<CameraFollow2D>();
            SetField(camFollow, "followOffset", new Vector3(0f, 1.55f, -10f));
            SetField(camFollow, "smoothTime", 0.18f);
            SetField(camFollow, "lookAheadX", 1.6f);
            SetField(camFollow, "useBounds", true);
            SetField(camFollow, "clampToViewportExtents", true);

            GameObject globalLightGo = new GameObject("Global Light 2D");
            Light2D globalLight = globalLightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = spec.LightColor;
            globalLight.intensity = spec.LightIntensity;

            // --- PARALLAX BACKGROUNDS ---
            CreateParallaxHierarchy(camGo.transform, spec.MountainTint, spec.ForestTint, spec.MistTint);

            // --- MANAGERS ---
            GameObject managersGo = new GameObject("--- MANAGERS ---");
            managersGo.AddComponent<GameInput>();
            GameManager gameManager = managersGo.AddComponent<GameManager>();
            managersGo.AddComponent<GameFeelController>();
            CharacterSwitcher switcher = managersGo.AddComponent<CharacterSwitcher>();
            ResonanceEclipseController eclipseCtrl = managersGo.AddComponent<ResonanceEclipseController>();

            GameObject tetherGo = new GameObject("ResonantTether");
            tetherGo.transform.SetParent(managersGo.transform);
            LineRenderer lr = tetherGo.AddComponent<LineRenderer>();
            lr.startWidth = 0.24f;
            lr.endWidth = 0.24f;
            lr.sortingOrder = 5;
            lr.sharedMaterial = bundle.TetherMat;
            TetherController tether = tetherGo.AddComponent<TetherController>();

            GameObject spawnAnchor = new GameObject("InitialSpawnPoint");
            spawnAnchor.transform.position = new Vector3(-3.5f, startY + 0.8f, 0f);

            // --- CHARACTERS ---
            GameObject lumaGo = (GameObject)PrefabUtility.InstantiatePrefab(bundle.Luma);
            lumaGo.transform.position = new Vector3(-3.0f, startY + 0.85f, 0f);
            LumaController lumaCtrl = lumaGo.GetComponent<LumaController>();

            GameObject noxGo = (GameObject)PrefabUtility.InstantiatePrefab(bundle.Nox);
            noxGo.transform.position = new Vector3(-5.0f, startY + 1.55f, 0f);
            NoxController noxCtrl = noxGo.GetComponent<NoxController>();

            SetField(switcher, "luma", lumaCtrl);
            SetField(switcher, "nox", noxCtrl);
            SetField(switcher, "startingCharacter", CharacterType.Luma);

            SetField(gameManager, "characterSwitcher", switcher);
            SetField(gameManager, "initialSpawnPoint", spawnAnchor.transform);
            SetField(gameManager, "levelNumber", spec.Number);
            SetField(gameManager, "totalLevels", totalLevels);
            SetField(gameManager, "levelDisplayName", spec.DisplayName);
            SetField(gameManager, "biomeDisplayName", spec.BiomeName);
            SetField(gameManager, "levelIntroQuote", spec.IntroQuote);
            SetField(gameManager, "levelIntroDuration", spec.IntroDuration);
            SetField(gameManager, "nextSceneName", spec.NextSceneName);
            SetField(gameManager, "totalSparksInLevel", 3);

            SetField(tether, "characterSwitcher", switcher);
            SetField(camFollow, "characterSwitcher", switcher);
            SetField(eclipseCtrl, "characterSwitcher", switcher);
            SetField(eclipseCtrl, "eclipseWaveSprite", bundle.EclipseWaveSprite);
            SetField(eclipseCtrl, "bloomVfxPrefab", bundle.BloomVfx);
            SetField(eclipseCtrl, "igniteVfxPrefab", bundle.IgniteVfx);

            // --- ENVIRONMENT & INTERACTABLES ---
            GameObject envRoot = new GameObject($"--- ENVIRONMENT (LEVEL {spec.Number}) ---");
            GameObject interactRoot = new GameObject("--- INTERACTABLES & HAZARDS ---");

            AmbientFireflies fireflies = envRoot.AddComponent<AmbientFireflies>();
            Sprite ffOrb = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_WarmGlowOrb.png");
            Sprite ffSpark = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_CoolSparkles.png");
            SetField(fireflies, "moteSprites", new Sprite[] { ffOrb, ffSpark });
            SetField(fireflies, "count", spec.FireflyCount);
            SetField(fireflies, "primaryColor", spec.FireflyPrimaryColor);
            SetField(fireflies, "secondaryColor", spec.FireflySecondaryColor);
            SetField(fireflies, "minScale", 0.10f * spec.FireflyScaleMult);
            SetField(fireflies, "maxScale", 0.24f * spec.FireflyScaleMult);
            SetField(fireflies, "minAlpha", 0.28f * spec.FireflyAlphaMult);
            SetField(fireflies, "maxAlpha", 0.56f * spec.FireflyAlphaMult);
            SetField(fireflies, "pulseSpeedMultiplier", spec.FireflyPulseMult);

            var builtSegments = new List<(SegmentKind kind, float startX, float endX, float startY, float endY)>(spec.Segments.Length);

            float groundBodyH = 470f / 128f;
            float groundHalfH = groundBodyH * 0.5f;

            // Left safety cap beyond WorldWall_Left so wide screens never show void
            CreateSolidGroundBlock(envRoot.transform, "Ground_StartCap", new Vector3(-12.0f, startY, 0f),
                "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
            if (startY > 0.1f)
            {
                CreateSolidGroundBlock(envRoot.transform, "Ground_StartCapBase", new Vector3(-12.0f, startY - 3.6f, 0f),
                    "Assets/Art/Environment/Tilesets/Terrain_WaterBed.png", new Vector2(8.0f, 2.2f), new Vector2(0f, -0.1f), -2);
            }

            // Starting Lantern
            GameObject lanternStart = (GameObject)PrefabUtility.InstantiatePrefab(bundle.Lantern, interactRoot.transform);
            lanternStart.name = "Lantern_Start";
            lanternStart.transform.position = new Vector3(-5.8f, startY - 0.04f, 0f);

            float curX = -8.0f;
            float curY = startY;
            float minElevation = startY;
            float maxElevation = startY;
            int segIdx = 0;

            for (int s = 0; s < spec.Segments.Length; s++)
            {
                LevelSegmentSpec seg = spec.Segments[s];
                segIdx++;
                float segStartX = curX;
                float segStartY = curY;

                switch (seg.Kind)
                {
                    case SegmentKind.Flat:
                    {
                        int count = Mathf.Max(1, Mathf.RoundToInt(seg.FlatWidth / 8f));
                        for (int k = 0; k < count; k++)
                        {
                            CreateSolidGroundBlock(envRoot.transform, $"Ground_S{segIdx}_{k}", new Vector3(curX + 4f, curY, 0f),
                                "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
                            curX += 8f;
                        }
                        break;
                    }
                    case SegmentKind.StaticBridgeGap:
                    {
                        CreateSolidGroundBlock(envRoot.transform, $"CliffRight_S{segIdx}", new Vector3(curX + 1.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeRight.png", new Vector2(2.65f, groundBodyH), new Vector2(-0.175f, -groundHalfH), 2);
                        CreateSolidGroundBlock(envRoot.transform, $"WaterBed_S{segIdx}", new Vector3(curX + 5.5f, curY - 2.6f, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_WaterBed.png", new Vector2(8.0f, 2.2f), new Vector2(0f, -0.1f), -1);

                        GameObject water = (GameObject)PrefabUtility.InstantiatePrefab(bundle.DeepWater, interactRoot.transform);
                        water.name = $"DeepWater_S{segIdx}";
                        water.transform.position = new Vector3(curX + 5.5f, curY - 1.25f, 0f);
                        water.transform.localScale = new Vector3(1.65f, 1.0f, 1f);
                        water.GetComponent<SpriteRenderer>().sortingOrder = 1;

                        CreateStaticVineBridge(envRoot.transform, $"Bridge_S{segIdx}", new Vector3(curX + 5.5f, curY - 0.35f, 0f), new Vector3(1.82f, 1.05f, 1f));

                        CreateSolidGroundBlock(envRoot.transform, $"CliffLeft_S{segIdx}", new Vector3(curX + 9.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeLeft.png", new Vector2(2.65f, groundBodyH), new Vector2(0.175f, -groundHalfH), 2);
                        curX += 11.0f;
                        break;
                    }
                    case SegmentKind.FloraBridgeGap:
                    {
                        CreateSolidGroundBlock(envRoot.transform, $"CliffRight_S{segIdx}", new Vector3(curX + 1.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeRight.png", new Vector2(2.65f, groundBodyH), new Vector2(-0.175f, -groundHalfH), 2);
                        CreateSolidGroundBlock(envRoot.transform, $"WaterBed_S{segIdx}", new Vector3(curX + 5.5f, curY - 2.6f, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_WaterBed.png", new Vector2(8.0f, 2.2f), new Vector2(0f, -0.1f), -1);

                        GameObject water = (GameObject)PrefabUtility.InstantiatePrefab(bundle.DeepWater, interactRoot.transform);
                        water.name = $"DeepWater_S{segIdx}";
                        water.transform.position = new Vector3(curX + 5.5f, curY - 1.25f, 0f);
                        water.transform.localScale = new Vector3(1.65f, 1.0f, 1f);
                        water.GetComponent<SpriteRenderer>().sortingOrder = 1;

                        GameObject flora = (GameObject)PrefabUtility.InstantiatePrefab(bundle.FloraBridge, interactRoot.transform);
                        flora.name = $"FloraBridge_S{segIdx}";
                        flora.transform.position = new Vector3(curX + 1.6f, curY - 0.04f, 0f);
                        FloraBridge fb = flora.GetComponent<FloraBridge>();
                        SetField(fb, "bridgeOffset", new Vector3(3.9f, -0.31f, 0f));
                        SetField(fb, "bridgeTargetScale", new Vector3(1.82f, 1.05f, 1f));

                        CreateSolidGroundBlock(envRoot.transform, $"CliffLeft_S{segIdx}", new Vector3(curX + 9.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeLeft.png", new Vector2(2.65f, groundBodyH), new Vector2(0.175f, -groundHalfH), 2);
                        curX += 11.0f;
                        break;
                    }
                    case SegmentKind.DoubleBridgeLake:
                    {
                        // Stream A (Static walk-on bridge) -> Central Pier (8u GroundBlock + Cliffs) -> Stream B (FloraBridge)
                        CreateSolidGroundBlock(envRoot.transform, $"CliffRightA_S{segIdx}", new Vector3(curX + 1.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeRight.png", new Vector2(2.65f, groundBodyH), new Vector2(-0.175f, -groundHalfH), 2);
                        CreateSolidGroundBlock(envRoot.transform, $"WaterBedA_S{segIdx}", new Vector3(curX + 5.5f, curY - 2.6f, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_WaterBed.png", new Vector2(8.0f, 2.2f), new Vector2(0f, -0.1f), -1);

                        GameObject waterA = (GameObject)PrefabUtility.InstantiatePrefab(bundle.DeepWater, interactRoot.transform);
                        waterA.name = $"DeepWaterA_S{segIdx}";
                        waterA.transform.position = new Vector3(curX + 5.5f, curY - 1.25f, 0f);
                        waterA.transform.localScale = new Vector3(1.65f, 1.0f, 1f);
                        waterA.GetComponent<SpriteRenderer>().sortingOrder = 1;

                        CreateStaticVineBridge(envRoot.transform, $"BridgeA_S{segIdx}", new Vector3(curX + 5.5f, curY - 0.35f, 0f), new Vector3(1.82f, 1.05f, 1f));

                        CreateSolidGroundBlock(envRoot.transform, $"CliffLeftA_S{segIdx}", new Vector3(curX + 9.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeLeft.png", new Vector2(2.65f, groundBodyH), new Vector2(0.175f, -groundHalfH), 2);
                        CreateSolidGroundBlock(envRoot.transform, $"PierGround_S{segIdx}", new Vector3(curX + 15.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
                        CreateSolidGroundBlock(envRoot.transform, $"CliffRightB_S{segIdx}", new Vector3(curX + 20.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeRight.png", new Vector2(2.65f, groundBodyH), new Vector2(-0.175f, -groundHalfH), 2);

                        CreateSolidGroundBlock(envRoot.transform, $"WaterBedB_S{segIdx}", new Vector3(curX + 24.5f, curY - 2.6f, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_WaterBed.png", new Vector2(8.0f, 2.2f), new Vector2(0f, -0.1f), -1);

                        GameObject waterB = (GameObject)PrefabUtility.InstantiatePrefab(bundle.DeepWater, interactRoot.transform);
                        waterB.name = $"DeepWaterB_S{segIdx}";
                        waterB.transform.position = new Vector3(curX + 24.5f, curY - 1.25f, 0f);
                        waterB.transform.localScale = new Vector3(1.65f, 1.0f, 1f);
                        waterB.GetComponent<SpriteRenderer>().sortingOrder = 1;

                        GameObject floraB = (GameObject)PrefabUtility.InstantiatePrefab(bundle.FloraBridge, interactRoot.transform);
                        floraB.name = $"FloraBridgeB_S{segIdx}";
                        floraB.transform.position = new Vector3(curX + 20.6f, curY - 0.04f, 0f);
                        FloraBridge fbB = floraB.GetComponent<FloraBridge>();
                        SetField(fbB, "bridgeOffset", new Vector3(3.9f, -0.31f, 0f));
                        SetField(fbB, "bridgeTargetScale", new Vector3(1.82f, 1.05f, 1f));

                        CreateSolidGroundBlock(envRoot.transform, $"CliffLeftB_S{segIdx}", new Vector3(curX + 28.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeLeft.png", new Vector2(2.65f, groundBodyH), new Vector2(0.175f, -groundHalfH), 2);
                        curX += 30.0f;
                        break;
                    }
                    case SegmentKind.InkLakeCrossing:
                    {
                        CreateSolidGroundBlock(envRoot.transform, $"CliffRight_S{segIdx}", new Vector3(curX + 1.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeRight.png", new Vector2(2.65f, groundBodyH), new Vector2(-0.175f, -groundHalfH), 2);
                        CreateSolidGroundBlock(envRoot.transform, $"WaterBedA_S{segIdx}", new Vector3(curX + 5.5f, curY - 2.6f, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_WaterBed.png", new Vector2(8.0f, 2.2f), new Vector2(0f, -0.1f), -1);
                        CreateSolidGroundBlock(envRoot.transform, $"WaterBedB_S{segIdx}", new Vector3(curX + 12.5f, curY - 2.6f, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_WaterBed.png", new Vector2(8.0f, 2.2f), new Vector2(0f, -0.1f), -1);

                        GameObject water = (GameObject)PrefabUtility.InstantiatePrefab(bundle.DeepWater, interactRoot.transform);
                        water.name = $"DeepWater_S{segIdx}";
                        water.transform.position = new Vector3(curX + 9.0f, curY - 1.25f, 0f);
                        water.transform.localScale = new Vector3(3.45f, 1.0f, 1f);
                        water.GetComponent<SpriteRenderer>().sortingOrder = 1;

                        CreateFloatingPlatform(envRoot.transform, $"InkSlabA_S{segIdx}", new Vector3(curX + 5.2f, curY + 0.65f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_InkStone.png", new Vector2(2.75f, 0.42f), new Vector2(0f, -0.22f));
                        CreateFloatingPlatform(envRoot.transform, $"InkSlabB_S{segIdx}", new Vector3(curX + 9.0f, curY + 1.25f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_InkStone.png", new Vector2(2.75f, 0.42f), new Vector2(0f, -0.22f));
                        CreateFloatingPlatform(envRoot.transform, $"InkSlabC_S{segIdx}", new Vector3(curX + 12.8f, curY + 0.65f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_InkStone.png", new Vector2(2.75f, 0.42f), new Vector2(0f, -0.22f));

                        CreateSolidGroundBlock(envRoot.transform, $"CliffLeft_S{segIdx}", new Vector3(curX + 16.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeLeft.png", new Vector2(2.65f, groundBodyH), new Vector2(0.175f, -groundHalfH), 2);
                        curX += 18.0f;
                        break;
                    }
                    case SegmentKind.SkyVineArchipelago:
                    {
                        CreateSolidGroundBlock(envRoot.transform, $"CliffRight_S{segIdx}", new Vector3(curX + 1.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeRight.png", new Vector2(2.65f, groundBodyH), new Vector2(-0.175f, -groundHalfH), 2);
                        CreateSolidGroundBlock(envRoot.transform, $"WaterBedA_S{segIdx}", new Vector3(curX + 6.5f, curY - 2.6f, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_WaterBed.png", new Vector2(8.0f, 2.2f), new Vector2(0f, -0.1f), -1);
                        CreateSolidGroundBlock(envRoot.transform, $"WaterBedB_S{segIdx}", new Vector3(curX + 14.5f, curY - 2.6f, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_WaterBed.png", new Vector2(8.0f, 2.2f), new Vector2(0f, -0.1f), -1);

                        GameObject water = (GameObject)PrefabUtility.InstantiatePrefab(bundle.DeepWater, interactRoot.transform);
                        water.name = $"DeepWater_S{segIdx}";
                        water.transform.position = new Vector3(curX + 10.5f, curY - 1.25f, 0f);
                        water.transform.localScale = new Vector3(4.20f, 1.0f, 1f);
                        water.GetComponent<SpriteRenderer>().sortingOrder = 1;

                        CreateFloatingPlatform(envRoot.transform, $"VineIsleA_S{segIdx}", new Vector3(curX + 5.0f, curY + 0.80f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f), new Vector2(0f, -0.22f));
                        CreateFloatingPlatform(envRoot.transform, $"VineIsleB_S{segIdx}", new Vector3(curX + 8.6f, curY + 1.70f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f), new Vector2(0f, -0.22f));
                        CreateFloatingPlatform(envRoot.transform, $"VineIsleC_S{segIdx}", new Vector3(curX + 12.2f, curY + 2.30f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f), new Vector2(0f, -0.22f));
                        CreateFloatingPlatform(envRoot.transform, $"VineIsleD_S{segIdx}", new Vector3(curX + 15.8f, curY + 1.20f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f), new Vector2(0f, -0.22f));

                        CreateSolidGroundBlock(envRoot.transform, $"CliffLeft_S{segIdx}", new Vector3(curX + 19.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeLeft.png", new Vector2(2.65f, groundBodyH), new Vector2(0.175f, -groundHalfH), 2);
                        curX += 21.0f;
                        break;
                    }
                    case SegmentKind.ElevatedTerraceStep:
                    {
                        CreateSolidGroundBlock(envRoot.transform, $"GroundLowA_S{segIdx}", new Vector3(curX + 4.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
                        CreateSolidGroundBlock(envRoot.transform, $"GroundLowB_S{segIdx}", new Vector3(curX + 12.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));

                        CreateFloatingPlatform(envRoot.transform, $"InkStep1_S{segIdx}", new Vector3(curX + 5.2f, curY + 1.05f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_InkStone.png", new Vector2(2.75f, 0.42f), new Vector2(0f, -0.22f));
                        CreateFloatingPlatform(envRoot.transform, $"InkStep2_S{segIdx}", new Vector3(curX + 8.8f, curY + 1.85f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_InkStone.png", new Vector2(2.75f, 0.42f), new Vector2(0f, -0.22f));

                        curY += 2.2f;
                        if (curY > maxElevation) maxElevation = curY;
                        CreateSolidGroundBlock(envRoot.transform, $"CliffHigh_S{segIdx}", new Vector3(curX + 11.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeLeft.png", new Vector2(2.65f, groundBodyH), new Vector2(0.175f, -groundHalfH), 2);
                        CreateSolidGroundBlock(envRoot.transform, $"GroundHigh_S{segIdx}", new Vector3(curX + 17.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH), 2);
                        curX += 21.0f;
                        break;
                    }
                    case SegmentKind.DescendingTerraceStep:
                    {
                        float lowY = curY - 2.2f;
                        CreateSolidGroundBlock(envRoot.transform, $"CliffHighDrop_S{segIdx}", new Vector3(curX + 1.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeRight.png", new Vector2(2.65f, groundBodyH), new Vector2(-0.175f, -groundHalfH), 2);

                        CreateSolidGroundBlock(envRoot.transform, $"GroundLowA_S{segIdx}", new Vector3(curX + 4.0f, lowY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
                        CreateSolidGroundBlock(envRoot.transform, $"GroundLowB_S{segIdx}", new Vector3(curX + 12.0f, lowY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
                        CreateSolidGroundBlock(envRoot.transform, $"GroundLowC_S{segIdx}", new Vector3(curX + 20.0f, lowY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));

                        CreateFloatingPlatform(envRoot.transform, $"InkDesc1_S{segIdx}", new Vector3(curX + 5.2f, curY - 0.75f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_InkStone.png", new Vector2(2.75f, 0.42f), new Vector2(0f, -0.22f));
                        CreateFloatingPlatform(envRoot.transform, $"InkDesc2_S{segIdx}", new Vector3(curX + 8.8f, curY - 1.50f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_InkStone.png", new Vector2(2.75f, 0.42f), new Vector2(0f, -0.22f));

                        curY = lowY;
                        curX += 24.0f;
                        break;
                    }
                    case SegmentKind.SplitRoute:
                    {
                        CreateSolidGroundBlock(envRoot.transform, $"GroundLowA_S{segIdx}", new Vector3(curX + 4.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
                        CreateSolidGroundBlock(envRoot.transform, $"GroundLowB_S{segIdx}", new Vector3(curX + 12.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));

                        CreateFloatingPlatform(envRoot.transform, $"SkyVineA_S{segIdx}", new Vector3(curX + 5.5f, curY + 2.75f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f), new Vector2(0f, -0.22f));
                        CreateFloatingPlatform(envRoot.transform, $"SkyVineB_S{segIdx}", new Vector3(curX + 10.5f, curY + 2.75f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f), new Vector2(0f, -0.22f));
                        curX += 16.0f;
                        break;
                    }
                    case SegmentKind.MovingLakeCrossing:
                    {
                        CreateSolidGroundBlock(envRoot.transform, $"CliffRight_S{segIdx}", new Vector3(curX + 1.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeRight.png", new Vector2(2.65f, groundBodyH), new Vector2(-0.175f, -groundHalfH), 2);
                        CreateSolidGroundBlock(envRoot.transform, $"WaterBedA_S{segIdx}", new Vector3(curX + 6.5f, curY - 2.6f, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_WaterBed.png", new Vector2(8.0f, 2.2f), new Vector2(0f, -0.1f), -1);
                        CreateSolidGroundBlock(envRoot.transform, $"WaterBedB_S{segIdx}", new Vector3(curX + 14.5f, curY - 2.6f, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_WaterBed.png", new Vector2(8.0f, 2.2f), new Vector2(0f, -0.1f), -1);

                        GameObject water = (GameObject)PrefabUtility.InstantiatePrefab(bundle.DeepWater, interactRoot.transform);
                        water.name = $"DeepWater_S{segIdx}";
                        water.transform.position = new Vector3(curX + 11.0f, curY - 1.25f, 0f);
                        water.transform.localScale = new Vector3(4.35f, 1.0f, 1f);
                        water.GetComponent<SpriteRenderer>().sortingOrder = 1;

                        GameObject platA = (GameObject)PrefabUtility.InstantiatePrefab(bundle.MovingPlatformVine, interactRoot.transform);
                        platA.name = $"MovingPlatA_S{segIdx}";
                        platA.transform.position = new Vector3(curX + 7.2f, curY + 0.55f, 0f);
                        MovingPlatform mpA = platA.GetComponent<MovingPlatform>();
                        SetField(mpA, "moveOffset", new Vector2(2.5f, 0f));
                        SetField(mpA, "speed", 1.35f);
                        SetField(mpA, "phaseOffset", 0f);

                        GameObject platB = (GameObject)PrefabUtility.InstantiatePrefab(bundle.MovingPlatformInk, interactRoot.transform);
                        platB.name = $"MovingPlatB_S{segIdx}";
                        platB.transform.position = new Vector3(curX + 14.8f, curY + 0.85f, 0f);
                        MovingPlatform mpB = platB.GetComponent<MovingPlatform>();
                        SetField(mpB, "moveOffset", new Vector2(2.3f, 0.65f));
                        SetField(mpB, "speed", 1.35f);
                        SetField(mpB, "phaseOffset", 1.57f);

                        CreateSolidGroundBlock(envRoot.transform, $"CliffLeft_S{segIdx}", new Vector3(curX + 20.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeLeft.png", new Vector2(2.65f, groundBodyH), new Vector2(0.175f, -groundHalfH), 2);
                        curX += 22.0f;
                        break;
                    }
                    case SegmentKind.BounceCanyon:
                    {
                        float canyonY = curY - 1.6f;
                        minElevation = Mathf.Min(minElevation, canyonY);

                        CreateSolidGroundBlock(envRoot.transform, $"CliffRight_S{segIdx}", new Vector3(curX + 1.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeRight.png", new Vector2(2.65f, groundBodyH), new Vector2(-0.175f, -groundHalfH), 2);
                        CreateSolidGroundBlock(envRoot.transform, $"CanyonFloorA_S{segIdx}", new Vector3(curX + 7.0f, canyonY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
                        CreateSolidGroundBlock(envRoot.transform, $"CanyonFloorB_S{segIdx}", new Vector3(curX + 15.0f, canyonY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));

                        InstantiateSimpleProp(bundle.BouncePad, $"BouncePadA_S{segIdx}", new Vector3(curX + 5.2f, canyonY - 0.04f, 0f), interactRoot.transform);
                        InstantiateSimpleProp(bundle.DarkBrambles, $"CanyonBrambles_S{segIdx}", new Vector3(curX + 10.6f, canyonY - 0.04f, 0f), interactRoot.transform);
                        InstantiateSimpleProp(bundle.BouncePad, $"BouncePadB_S{segIdx}", new Vector3(curX + 16.0f, canyonY - 0.04f, 0f), interactRoot.transform);

                        CreateFloatingPlatform(envRoot.transform, $"CanyonVineMid_S{segIdx}", new Vector3(curX + 10.6f, curY + 1.45f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f), new Vector2(0f, -0.22f));
                        InstantiateSimpleProp(bundle.PaleWoodBarricade, $"CanyonSkyBarrier_S{segIdx}", new Vector3(curX + 10.6f, curY + 1.45f, 0f), interactRoot.transform);

                        CreateSolidGroundBlock(envRoot.transform, $"CliffLeft_S{segIdx}", new Vector3(curX + 20.5f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeLeft.png", new Vector2(2.65f, groundBodyH), new Vector2(0.175f, -groundHalfH), 2);
                        curX += 22.0f;
                        break;
                    }
                    case SegmentKind.UpdraftSkyClimb:
                    {
                        CreateSolidGroundBlock(envRoot.transform, $"GroundLowA_S{segIdx}", new Vector3(curX + 4.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
                        CreateSolidGroundBlock(envRoot.transform, $"GroundLowB_S{segIdx}", new Vector3(curX + 12.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));

                        InstantiateSimpleProp(bundle.WindUpdraft, $"WindUpdraft_S{segIdx}", new Vector3(curX + 4.6f, curY - 0.04f, 0f), interactRoot.transform);
                        InstantiateSimpleProp(bundle.BouncePad, $"NoxBoostPad_S{segIdx}", new Vector3(curX + 9.4f, curY - 0.04f, 0f), interactRoot.transform);

                        float highY = curY + 3.4f;
                        maxElevation = Mathf.Max(maxElevation, highY);

                        CreateFloatingPlatform(envRoot.transform, $"SkyBalconyA_S{segIdx}", new Vector3(curX + 7.6f, curY + 3.25f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f), new Vector2(0f, -0.22f));
                        CreateFloatingPlatform(envRoot.transform, $"SkyBalconyB_S{segIdx}", new Vector3(curX + 11.4f, curY + 3.25f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f), new Vector2(0f, -0.22f));

                        CreateSolidGroundBlock(envRoot.transform, $"CliffHigh_S{segIdx}", new Vector3(curX + 15.3f, highY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeLeft.png", new Vector2(2.65f, groundBodyH), new Vector2(0.175f, -groundHalfH), 2);
                        CreateSolidGroundBlock(envRoot.transform, $"GroundHigh_S{segIdx}", new Vector3(curX + 18.0f, highY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH), 2);

                        GameObject gateGo = (GameObject)PrefabUtility.InstantiatePrefab(bundle.RuneGate, interactRoot.transform);
                        gateGo.name = $"RuneGate_S{segIdx}";
                        gateGo.transform.position = new Vector3(curX + 16.4f, highY - 0.04f, 0f);
                        RuneGate gate = gateGo.GetComponent<RuneGate>();
                        SetField(gate, "requiredSwitches", 1);

                        GameObject swGo = (GameObject)PrefabUtility.InstantiatePrefab(bundle.LumaRuneSwitch, interactRoot.transform);
                        swGo.name = $"LumaRuneSwitch_S{segIdx}";
                        swGo.transform.position = new Vector3(curX + 11.4f, curY + 3.25f, 0f);
                        SetField(swGo.GetComponent<SpiritRuneSwitch>(), "linkedGate", gate);

                        curY = highY;
                        curX += 22.0f;
                        break;
                    }
                    case SegmentKind.VerticalInkTower:
                    {
                        CreateSolidGroundBlock(envRoot.transform, $"TowerBaseA_S{segIdx}", new Vector3(curX + 4.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
                        CreateSolidGroundBlock(envRoot.transform, $"TowerBaseB_S{segIdx}", new Vector3(curX + 12.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));

                        InstantiateSimpleProp(bundle.BouncePad, $"TowerPad_S{segIdx}", new Vector3(curX + 5.0f, curY - 0.04f, 0f), interactRoot.transform);

                        CreateFloatingPlatform(envRoot.transform, $"TowerTier1_S{segIdx}", new Vector3(curX + 7.2f, curY + 1.85f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f), new Vector2(0f, -0.22f));
                        InstantiateSimpleProp(bundle.CrumblingPlatform, $"CrumbleStep_S{segIdx}", new Vector3(curX + 10.3f, curY + 2.25f, 0f), interactRoot.transform);
                        CreateFloatingPlatform(envRoot.transform, $"TowerTier2_S{segIdx}", new Vector3(curX + 13.5f, curY + 2.55f, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_InkStone.png", new Vector2(2.75f, 0.42f), new Vector2(0f, -0.22f));
                        InstantiateSimpleProp(bundle.CharredStump, $"TowerBarrier_S{segIdx}", new Vector3(curX + 13.5f, curY + 2.55f, 0f), interactRoot.transform);

                        GameObject elev = (GameObject)PrefabUtility.InstantiatePrefab(bundle.MovingPlatformInk, interactRoot.transform);
                        elev.name = $"TowerElevator_S{segIdx}";
                        elev.transform.position = new Vector3(curX + 16.6f, curY + 3.45f, 0f);
                        MovingPlatform elevMp = elev.GetComponent<MovingPlatform>();
                        SetField(elevMp, "moveOffset", new Vector2(0f, 1.15f));
                        SetField(elevMp, "speed", 1.45f);

                        float topY = curY + 4.4f;
                        maxElevation = Mathf.Max(maxElevation, topY);
                        CreateSolidGroundBlock(envRoot.transform, $"CliffHigh_S{segIdx}", new Vector3(curX + 19.3f, topY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeLeft.png", new Vector2(2.65f, groundBodyH), new Vector2(0.175f, -groundHalfH), 2);
                        CreateSolidGroundBlock(envRoot.transform, $"GroundHigh_S{segIdx}", new Vector3(curX + 22.0f, topY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH), 2);

                        curY = topY;
                        curX += 26.0f;
                        break;
                    }
                    case SegmentKind.MoonbeamGauntlet:
                    {
                        CreateSolidGroundBlock(envRoot.transform, $"GauntletA_S{segIdx}", new Vector3(curX + 4.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
                        CreateSolidGroundBlock(envRoot.transform, $"GauntletB_S{segIdx}", new Vector3(curX + 12.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
                        CreateSolidGroundBlock(envRoot.transform, $"GauntletC_S{segIdx}", new Vector3(curX + 20.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));

                        float[] beamOffsets = { 6.5f, 11.2f, 15.8f };
                        for (int b = 0; b < beamOffsets.Length; b++)
                        {
                            GameObject beam = (GameObject)PrefabUtility.InstantiatePrefab(bundle.PulsingMoonbeam, interactRoot.transform);
                            beam.name = $"PulsingBeam{b}_S{segIdx}";
                            beam.transform.position = new Vector3(curX + beamOffsets[b], curY - 0.04f, 0f);
                            SetField(beam.GetComponent<PulsingMoonbeam>(), "phaseOffset", b * 1.35f);
                        }

                        InstantiateSimpleProp(bundle.PaleWoodBarricade, $"GauntletWood_S{segIdx}", new Vector3(curX + 8.8f, curY - 0.04f, 0f), interactRoot.transform);
                        InstantiateSimpleProp(bundle.DarkSpikeRock, $"GauntletSpike_S{segIdx}", new Vector3(curX + 13.5f, curY - 0.04f, 0f), interactRoot.transform);

                        GameObject gateGo = (GameObject)PrefabUtility.InstantiatePrefab(bundle.RuneGate, interactRoot.transform);
                        gateGo.name = $"RuneGate_S{segIdx}";
                        gateGo.transform.position = new Vector3(curX + 21.6f, curY - 0.04f, 0f);
                        RuneGate gate = gateGo.GetComponent<RuneGate>();
                        SetField(gate, "requiredSwitches", 1);

                        GameObject swGo = (GameObject)PrefabUtility.InstantiatePrefab(bundle.NoxRuneSwitch, interactRoot.transform);
                        swGo.name = $"NoxRuneSwitch_S{segIdx}";
                        swGo.transform.position = new Vector3(curX + 18.4f, curY - 0.04f, 0f);
                        SetField(swGo.GetComponent<SpiritRuneSwitch>(), "linkedGate", gate);

                        curX += 24.0f;
                        break;
                    }
                    case SegmentKind.DualTierCoopPuzzle:
                    {
                        CreateSolidGroundBlock(envRoot.transform, $"CoopLowA_S{segIdx}", new Vector3(curX + 4.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
                        CreateSolidGroundBlock(envRoot.transform, $"CoopLowB_S{segIdx}", new Vector3(curX + 12.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
                        CreateSolidGroundBlock(envRoot.transform, $"CoopLowC_S{segIdx}", new Vector3(curX + 20.0f, curY, 0f),
                            "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));

                        float skyY = curY + 3.35f;
                        maxElevation = Mathf.Max(maxElevation, skyY);

                        InstantiateSimpleProp(bundle.WindUpdraft, $"CoopUpdraft_S{segIdx}", new Vector3(curX + 4.2f, curY - 0.04f, 0f), interactRoot.transform);
                        CreateFloatingPlatform(envRoot.transform, $"CoopSkyA_S{segIdx}", new Vector3(curX + 8.2f, skyY, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f), new Vector2(0f, -0.22f));
                        CreateFloatingPlatform(envRoot.transform, $"CoopSkyB_S{segIdx}", new Vector3(curX + 12.5f, skyY, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f), new Vector2(0f, -0.22f));
                        CreateFloatingPlatform(envRoot.transform, $"CoopSkyC_S{segIdx}", new Vector3(curX + 16.5f, skyY, 0f),
                            "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f), new Vector2(0f, -0.22f));

                        InstantiateSimpleProp(bundle.IronWoodBarricade, $"CoopWood_S{segIdx}", new Vector3(curX + 9.2f, curY - 0.04f, 0f), interactRoot.transform);
                        InstantiateSimpleProp(bundle.DarkBrambles, $"CoopBrambles_S{segIdx}", new Vector3(curX + 13.0f, curY - 0.04f, 0f), interactRoot.transform);

                        GameObject gateGo = (GameObject)PrefabUtility.InstantiatePrefab(bundle.RuneGate, interactRoot.transform);
                        gateGo.name = $"DualRuneGate_S{segIdx}";
                        gateGo.transform.position = new Vector3(curX + 21.5f, curY - 0.04f, 0f);
                        RuneGate gate = gateGo.GetComponent<RuneGate>();
                        SetField(gate, "requiredSwitches", 2);

                        GameObject lumaSw = (GameObject)PrefabUtility.InstantiatePrefab(bundle.LumaRuneSwitch, interactRoot.transform);
                        lumaSw.name = $"LumaRuneSwitch_S{segIdx}";
                        lumaSw.transform.position = new Vector3(curX + 12.5f, skyY, 0f);
                        SetField(lumaSw.GetComponent<SpiritRuneSwitch>(), "linkedGate", gate);

                        GameObject noxSw = (GameObject)PrefabUtility.InstantiatePrefab(bundle.NoxRuneSwitch, interactRoot.transform);
                        noxSw.name = $"NoxRuneSwitch_S{segIdx}";
                        noxSw.transform.position = new Vector3(curX + 17.8f, curY - 0.04f, 0f);
                        SetField(noxSw.GetComponent<SpiritRuneSwitch>(), "linkedGate", gate);

                        curX += 24.0f;
                        break;
                    }
                }

                minElevation = Mathf.Min(minElevation, curY);
                maxElevation = Mathf.Max(maxElevation, curY);

                // Place segment props using the segment's surface Y
                if (seg.Props != null)
                {
                    for (int p = 0; p < seg.Props.Length; p++)
                    {
                        PropPlacement prop = seg.Props[p];
                        float px = segStartX + prop.OffsetX;
                        bool usesEndElevation = seg.Kind == SegmentKind.ElevatedTerraceStep || seg.Kind == SegmentKind.DescendingTerraceStep;
                        float py = (usesEndElevation ? curY : segStartY) + prop.OffsetY;
                        InstantiateLevelProp(prop.Kind, new Vector3(px, py - 0.04f, 0f), envRoot.transform, interactRoot.transform, bundle, $"S{segIdx}_{p}");
                    }
                }

                builtSegments.Add((seg.Kind, segStartX, curX, segStartY, curY));
            }

            // Place 3 collectible Light Sparks per level (early, mid, late exploration arcs)
            PlaceLevelLightSparks(bundle.LightSpark, interactRoot.transform, builtSegments);

            // Dedicated Final Sanctuary Pad so GoalLantern and NextLevelPortal never collide with obstacles
            CreateSolidGroundBlock(envRoot.transform, "Ground_FinalSanctuary", new Vector3(curX + 4.0f, curY, 0f),
                "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH), 2);
            curX += 8.0f;

            // Goal Lantern & Next-Level Arrow Portal on final flat sanctuary pad
            GameObject lanternGoal = (GameObject)PrefabUtility.InstantiatePrefab(bundle.Lantern, interactRoot.transform);
            lanternGoal.name = "GoalLantern";
            lanternGoal.transform.position = new Vector3(curX - 4.8f, curY - 0.04f, 0f);
            SetField(lanternGoal.GetComponent<LanternCheckpoint>(), "isLevelGoal", true);

            GameObject exitPortal = (GameObject)PrefabUtility.InstantiatePrefab(bundle.NextLevelPortal, interactRoot.transform);
            exitPortal.name = "NextLevelPortal";
            exitPortal.transform.position = new Vector3(curX - 1.6f, curY - 0.04f, 0f);

            // Right safety ground caps so wide cameras never see an open edge
            CreateSolidGroundBlock(envRoot.transform, "Ground_EndCapA", new Vector3(curX + 4.0f, curY, 0f),
                "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH), 2);
            CreateSolidGroundBlock(envRoot.transform, "Ground_EndCapB", new Vector3(curX + 12.0f, curY, 0f),
                "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH), 2);

            // Continuous three-row deep bedrock skirt underneath the whole level
            float[] skirtRows = { minElevation - 2.2f, minElevation - 4.2f, minElevation - 6.5f };
            Sprite waterBedSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Environment/Tilesets/Terrain_WaterBed.png");
            for (int row = 0; row < skirtRows.Length; row++)
            {
                for (float bx = -16f; bx <= curX + 16f; bx += 8f)
                {
                    GameObject skirtGo = new GameObject($"BedrockSkirt_R{row}_{bx:0}");
                    skirtGo.transform.SetParent(envRoot.transform, false);
                    skirtGo.transform.position = new Vector3(bx, skirtRows[row], 0f);
                    SpriteRenderer skirtSr = skirtGo.AddComponent<SpriteRenderer>();
                    skirtSr.sprite = waterBedSprite;
                    skirtSr.color = new Color(0.62f, 0.68f, 0.80f, 1f);
                    skirtSr.sortingOrder = -3;
                }
            }

            // World Safety Boundaries & Fall Catch Trigger
            float wallMidY = (minElevation + maxElevation) * 0.5f + 4f;
            float wallHeight = Mathf.Max(32f, (maxElevation - minElevation) + 32f);
            CreateInvisibleBox(envRoot.transform, "WorldWall_Left", new Vector3(-11.5f, wallMidY, 0f), new Vector2(0.8f, wallHeight));
            CreateInvisibleBox(envRoot.transform, "WorldWall_Right", new Vector3(curX + 0.8f, wallMidY, 0f), new Vector2(0.8f, wallHeight));

            float levelCenterX = (-16f + (curX + 16f)) * 0.5f;
            float levelSpan = (curX + 16f) - (-16f);
            GameObject fallCatch = new GameObject("FallRespawnBoundary");
            fallCatch.transform.SetParent(envRoot.transform, false);
            fallCatch.transform.position = new Vector3(levelCenterX, minElevation - 6.5f, 0f);
            BoxCollider2D fallCol = fallCatch.AddComponent<BoxCollider2D>();
            fallCol.isTrigger = true;
            fallCol.size = new Vector2(levelSpan + 8f, 2f);
            fallCatch.AddComponent<FallRespawnBoundary>();

            if (spec.HasInkFloodChase && bundle.InkFloodWave != null)
            {
                GameObject floodGo = (GameObject)PrefabUtility.InstantiatePrefab(bundle.InkFloodWave, interactRoot.transform);
                floodGo.name = "InkFloodWave";
                floodGo.transform.position = new Vector3(-16.5f, startY + 2.5f, 0f);
            }

            SetField(camFollow, "minBounds", new Vector2(-12.0f, minElevation - 3.2f));
            SetField(camFollow, "maxBounds", new Vector2(curX + 8.0f, maxElevation + 10.5f));

            // --- HUD & EVENT SYSTEM ---
            CreateHudCanvas(switcher, tether, spec, totalLevels);
            CreateEventSystem();

            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void InstantiateLevelProp(string kind, Vector3 pos, Transform envParent, Transform interactParent, PrefabBundle bundle, string tag)
        {
            switch (kind)
            {
                case "WoodenBarrier":
                {
                    GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(bundle.WoodenBarrier, interactParent);
                    go.name = $"WoodenBarrier_{tag}";
                    go.transform.position = pos;
                    break;
                }
                case "StackedWoodenWall":
                {
                    GameObject low = (GameObject)PrefabUtility.InstantiatePrefab(bundle.WoodenBarrier, interactParent);
                    low.name = $"StackedWoodLow_{tag}";
                    low.transform.position = pos;

                    GameObject high = (GameObject)PrefabUtility.InstantiatePrefab(bundle.WoodenBarrier, interactParent);
                    high.name = $"StackedWoodHigh_{tag}";
                    high.transform.position = pos + new Vector3(0.05f, 1.15f, 0f);
                    high.transform.localScale = new Vector3(0.92f, 0.92f, 1f);
                    break;
                }
                case "DoubleWoodenGate":
                {
                    GameObject first = (GameObject)PrefabUtility.InstantiatePrefab(bundle.WoodenBarrier, interactParent);
                    first.name = $"WoodGateA_{tag}";
                    first.transform.position = pos;

                    GameObject second = (GameObject)PrefabUtility.InstantiatePrefab(bundle.WoodenBarrier, interactParent);
                    second.name = $"WoodGateB_{tag}";
                    second.transform.position = pos + new Vector3(2.4f, 0f, 0f);
                    break;
                }
                case "DarkBrambles":
                {
                    GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(bundle.DarkBrambles, interactParent);
                    go.name = $"DarkBrambles_{tag}";
                    go.transform.position = pos;
                    break;
                }
                case "BrambleThicket":
                {
                    GameObject left = (GameObject)PrefabUtility.InstantiatePrefab(bundle.DarkBrambles, interactParent);
                    left.name = $"BrambleThicketA_{tag}";
                    left.transform.position = pos + new Vector3(-0.65f, 0f, 0f);

                    GameObject right = (GameObject)PrefabUtility.InstantiatePrefab(bundle.DarkBrambles, interactParent);
                    right.name = $"BrambleThicketB_{tag}";
                    right.transform.position = pos + new Vector3(0.65f, 0f, 0f);
                    right.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
                    break;
                }
                case "SoftMoonbeam":
                {
                    GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(bundle.Moonbeam, interactParent);
                    go.name = $"SoftMoonbeam_{tag}";
                    go.transform.position = pos;
                    break;
                }
                case "TwinMoonbeam":
                {
                    GameObject left = (GameObject)PrefabUtility.InstantiatePrefab(bundle.Moonbeam, interactParent);
                    left.name = $"TwinMoonbeamA_{tag}";
                    left.transform.position = pos;

                    GameObject right = (GameObject)PrefabUtility.InstantiatePrefab(bundle.Moonbeam, interactParent);
                    right.name = $"TwinMoonbeamB_{tag}";
                    right.transform.position = pos + new Vector3(5.2f, 0f, 0f);
                    break;
                }
                case "GrandMoonbeam":
                {
                    GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(bundle.Moonbeam, interactParent);
                    go.name = $"GrandMoonbeam_{tag}";
                    go.transform.position = pos;
                    go.transform.localScale = new Vector3(1.35f, 1.35f, 1f);
                    break;
                }
                case "Lantern":
                {
                    GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(bundle.Lantern, interactParent);
                    go.name = $"LanternCheckpoint_{tag}";
                    go.transform.position = pos;
                    break;
                }
                case "DualLantern":
                {
                    GameObject left = (GameObject)PrefabUtility.InstantiatePrefab(bundle.Lantern, interactParent);
                    left.name = $"DualLanternA_{tag}";
                    left.transform.position = pos + new Vector3(-1.6f, 0f, 0f);

                    GameObject right = (GameObject)PrefabUtility.InstantiatePrefab(bundle.Lantern, interactParent);
                    right.name = $"DualLanternB_{tag}";
                    right.transform.position = pos + new Vector3(1.6f, 0f, 0f);
                    break;
                }
                case "HighVine":
                {
                    CreateFloatingPlatform(envParent, $"HighVine_{tag}", pos,
                        "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.42f), new Vector2(0f, -0.22f));
                    break;
                }
                case "HighInkStone":
                {
                    CreateFloatingPlatform(envParent, $"HighInkStone_{tag}", pos,
                        "Assets/Art/Environment/Tilesets/Platform_InkStone.png", new Vector2(2.75f, 0.42f), new Vector2(0f, -0.22f));
                    break;
                }
                case "BirchLogBarrier":
                    InstantiateSimpleProp(bundle.BirchLogBarrier, $"BirchLogBarrier_{tag}", pos, interactParent);
                    break;
                case "PaleWoodBarricade":
                    InstantiateSimpleProp(bundle.PaleWoodBarricade, $"PaleWoodBarricade_{tag}", pos, interactParent);
                    break;
                case "WhiteRootWall":
                    InstantiateSimpleProp(bundle.WhiteRootWall, $"WhiteRootWall_{tag}", pos, interactParent);
                    break;
                case "CharredStump":
                    InstantiateSimpleProp(bundle.CharredStump, $"CharredStump_{tag}", pos, interactParent);
                    break;
                case "DarkSpikeRock":
                    InstantiateSimpleProp(bundle.DarkSpikeRock, $"DarkSpikeRock_{tag}", pos, interactParent);
                    break;
                case "InkThornWall":
                    InstantiateSimpleProp(bundle.InkThornWall, $"InkThornWall_{tag}", pos, interactParent);
                    break;
                case "IronWoodBarricade":
                    InstantiateSimpleProp(bundle.IronWoodBarricade, $"IronWoodBarricade_{tag}", pos, interactParent);
                    break;
                case "ThornyFallenLog":
                    InstantiateSimpleProp(bundle.ThornyFallenLog, $"ThornyFallenLog_{tag}", pos, interactParent);
                    break;
                case "IceCrystalSpikes":
                    InstantiateSimpleProp(bundle.IceCrystalSpikes, $"IceCrystalSpikes_{tag}", pos, interactParent);
                    break;
                case "LimestoneCluster":
                    InstantiateSimpleProp(bundle.LimestoneCluster, $"LimestoneCluster_{tag}", pos, envParent);
                    break;
                case "BrokenMarblePillar":
                    InstantiateSimpleProp(bundle.BrokenMarblePillar, $"BrokenMarblePillar_{tag}", pos, envParent);
                    break;
                case "WhiteRockStairs":
                    InstantiateSimpleProp(bundle.WhiteRockStairs, $"WhiteRockStairs_{tag}", pos, envParent);
                    break;
                case "WhiteStoneCairn":
                    InstantiateSimpleProp(bundle.WhiteStoneCairn, $"WhiteStoneCairn_{tag}", pos, envParent);
                    break;
                case "DarkObelisk":
                    InstantiateSimpleProp(bundle.DarkObelisk, $"DarkObelisk_{tag}", pos, envParent);
                    break;
                case "RuinedStoneWall":
                    InstantiateSimpleProp(bundle.RuinedStoneWall, $"RuinedStoneWall_{tag}", pos, envParent);
                    break;
                case "DarkRootArch":
                    InstantiateSimpleProp(bundle.DarkRootArch, $"DarkRootArch_{tag}", pos, interactParent);
                    break;
                case "BouncePad":
                    InstantiateSimpleProp(bundle.BouncePad, $"BouncePad_{tag}", pos, interactParent);
                    break;
                case "WindUpdraft":
                    InstantiateSimpleProp(bundle.WindUpdraft, $"WindUpdraft_{tag}", pos, interactParent);
                    break;
                case "PulsingMoonbeam":
                    InstantiateSimpleProp(bundle.PulsingMoonbeam, $"PulsingMoonbeam_{tag}", pos, interactParent);
                    break;
                case "CrumblingBridge":
                    InstantiateSimpleProp(bundle.CrumblingPlatform, $"CrumblingPlatform_{tag}", pos, interactParent);
                    break;
            }
        }

        private static void InstantiateSimpleProp(GameObject prefab, string instanceName, Vector3 pos, Transform parent)
        {
            if (prefab == null) return;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = instanceName;
            go.transform.position = pos;
        }

        private static GameObject CreateLumaPrefab(Sprite[] idle, Sprite[] move, Sprite[] jump, Sprite[] bloom, GameObject vfxBloom, PhysicsMaterial2D noFrictionMat)
        {
            GameObject go = new GameObject("Luma");

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 1.55f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CapsuleCollider2D col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.75f, 1.15f);
            col.offset = new Vector2(0f, -0.02f);
            col.sharedMaterial = noFrictionMat;

            GameObject visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(go.transform, false);
            visualGo.transform.localPosition = Vector3.zero;
            SpriteRenderer sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 6;
            if (idle.Length > 0) sr.sprite = idle[0];
            else if (move.Length > 0) sr.sprite = move[0];

            SpriteSheetAnimator anim = visualGo.AddComponent<SpriteSheetAnimator>();
            anim.SetFrames(idle, move, jump, bloom);
            SetField(anim, "idleFps", 10f);
            SetField(anim, "moveFps", 13f);
            SetField(anim, "jumpFps", 11f);
            SetField(anim, "actionFps", 12f);

            LumaController ctrl = go.AddComponent<LumaController>();
            SetField(ctrl, "bloomVfxPrefab", vfxBloom);

            SpiritTrailEmitter trail = go.AddComponent<SpiritTrailEmitter>();
            Sprite lumaSparkSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_CoolSparkles.png");
            Sprite lumaOrbSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_WarmGlowOrb.png");
            SetField(trail, "moteSprites", new Sprite[] { lumaSparkSp, lumaOrbSp });
            SetField(trail, "primaryTint", new Color(0.75f, 0.96f, 1.0f, 0.85f));
            SetField(trail, "secondaryTint", new Color(1.0f, 0.92f, 0.65f, 0.80f));
            SetField(trail, "gravityAccel", -0.45f);
            SetField(trail, "emitOffset", new Vector3(0f, -0.05f, 0f));

            GameObject lightGo = new GameObject("LumaAuraLight");
            lightGo.transform.SetParent(go.transform, false);
            Light2D aura = lightGo.AddComponent<Light2D>();
            aura.lightType = Light2D.LightType.Point;
            aura.color = new Color(0.76f, 0.92f, 1.0f, 1f);
            aura.intensity = 0.65f;
            aura.pointLightOuterRadius = 3.2f;

            string path = $"{PrefabsRoot}/Luma.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateNoxPrefab(Sprite[] idle, Sprite[] move, Sprite[] jump, Sprite[] ignite, GameObject vfxInk, GameObject vfxMagic, PhysicsMaterial2D noFrictionMat)
        {
            GameObject go = new GameObject("Nox");

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 2.45f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.72f, 0.69f);
            col.offset = new Vector2(0f, 0.425f);
            col.edgeRadius = 0.08f;
            col.sharedMaterial = noFrictionMat;

            GameObject visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(go.transform, false);
            visualGo.transform.localPosition = Vector3.zero;
            SpriteRenderer sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 6;
            if (idle.Length > 0) sr.sprite = idle[0];
            else if (move.Length > 0) sr.sprite = move[0];

            SpriteSheetAnimator anim = visualGo.AddComponent<SpriteSheetAnimator>();
            anim.SetFrames(idle, move, jump, ignite);
            SetField(anim, "idleFps", 10f);
            SetField(anim, "moveFps", 13f);
            SetField(anim, "jumpFps", 11f);
            SetField(anim, "actionFps", 12f);

            NoxController ctrl = go.AddComponent<NoxController>();
            SetField(ctrl, "groundCheckOffset", new Vector2(0f, -0.05f));
            SetField(ctrl, "inkSplashVfxPrefab", vfxInk);
            SetField(ctrl, "igniteVfxPrefab", vfxMagic);

            SpiritTrailEmitter trail = go.AddComponent<SpiritTrailEmitter>();
            Sprite noxInkSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_InkSplash.png");
            Sprite noxDripSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_WaterDrip.png");
            SetField(trail, "moteSprites", new Sprite[] { noxInkSp, noxDripSp });
            SetField(trail, "primaryTint", new Color(0.26f, 0.24f, 0.52f, 0.85f));
            SetField(trail, "secondaryTint", new Color(0.45f, 0.34f, 0.72f, 0.78f));
            SetField(trail, "gravityAccel", 2.4f);
            SetField(trail, "emitOffset", new Vector3(0f, 0.18f, 0f));

            string path = $"{PrefabsRoot}/Nox.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateLightSparkPrefab(GameObject vfxBloom)
        {
            GameObject go = new GameObject("LightSpark");

            GameObject outerGo = new GameObject("OuterOrb");
            outerGo.transform.SetParent(go.transform, false);
            outerGo.transform.localScale = Vector3.one * 0.56f;
            SpriteRenderer outerSr = outerGo.AddComponent<SpriteRenderer>();
            outerSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_WarmGlowOrb.png");
            outerSr.color = new Color(1.0f, 0.94f, 0.68f, 0.92f);
            outerSr.sortingOrder = 5;

            GameObject innerGo = new GameObject("InnerSparkle");
            innerGo.transform.SetParent(go.transform, false);
            innerGo.transform.localScale = Vector3.one * 0.38f;
            SpriteRenderer innerSr = innerGo.AddComponent<SpriteRenderer>();
            innerSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_CoolSparkles.png");
            innerSr.color = new Color(0.75f, 0.96f, 1.0f, 0.96f);
            innerSr.sortingOrder = 6;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.65f;
            col.isTrigger = true;

            Light2D glow = go.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = new Color(1.0f, 0.90f, 0.58f, 1f);
            glow.intensity = 0.75f;
            glow.pointLightOuterRadius = 2.2f;

            LightSparkCollectible spark = go.AddComponent<LightSparkCollectible>();
            SetField(spark, "outerVisual", outerGo.transform);
            SetField(spark, "innerVisual", innerGo.transform);
            SetField(spark, "collectVfxPrefab", vfxBloom);

            string path = $"{PrefabsRoot}/LightSpark.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void PlaceLevelLightSparks(GameObject sparkPrefab, Transform interactRoot,
            List<(SegmentKind kind, float startX, float endX, float startY, float endY)> builtSegments)
        {
            if (sparkPrefab == null || builtSegments == null || builtSegments.Count == 0)
                return;

            int n = builtSegments.Count;
            int idx0 = 0;
            int idx1 = Mathf.Clamp(n / 2, 0, n - 1);
            if (n > 1 && idx1 == idx0) idx1 = 1;
            int idx2 = n - 1;

            int[] indices = { idx0, idx1, idx2 };
            for (int i = 0; i < indices.Length; i++)
            {
                var seg = builtSegments[indices[i]];
                Vector3 pos = GetSparkPositionForSegment(seg.kind, seg.startX, seg.endX, seg.startY, seg.endY);
                GameObject spark = (GameObject)PrefabUtility.InstantiatePrefab(sparkPrefab, interactRoot);
                spark.name = $"LightSpark_{i + 1}";
                spark.transform.position = pos;
            }
        }

        private static Vector3 GetSparkPositionForSegment(SegmentKind kind, float startX, float endX, float startY, float endY)
        {
            switch (kind)
            {
                case SegmentKind.StaticBridgeGap:
                case SegmentKind.FloraBridgeGap:
                    return new Vector3(startX + 5.5f, startY + 2.55f, 0f);
                case SegmentKind.DoubleBridgeLake:
                    return new Vector3(startX + 15.0f, startY + 2.65f, 0f);
                case SegmentKind.InkLakeCrossing:
                    return new Vector3(startX + 9.0f, startY + 2.75f, 0f);
                case SegmentKind.SkyVineArchipelago:
                    return new Vector3(startX + 12.2f, startY + 3.45f, 0f);
                case SegmentKind.ElevatedTerraceStep:
                    return new Vector3(startX + 16.5f, endY + 2.45f, 0f);
                case SegmentKind.DescendingTerraceStep:
                    return new Vector3(startX + 17.0f, endY + 2.45f, 0f);
                case SegmentKind.SplitRoute:
                    return new Vector3(startX + 8.0f, startY + 3.85f, 0f);
                case SegmentKind.MovingLakeCrossing:
                    return new Vector3(startX + 11.0f, startY + 2.65f, 0f);
                case SegmentKind.BounceCanyon:
                    return new Vector3(startX + 10.6f, startY + 3.35f, 0f);
                case SegmentKind.UpdraftSkyClimb:
                    return new Vector3(startX + 7.6f, startY + 4.45f, 0f);
                case SegmentKind.VerticalInkTower:
                    return new Vector3(startX + 10.3f, startY + 3.85f, 0f);
                case SegmentKind.MoonbeamGauntlet:
                    return new Vector3(startX + 11.2f, startY + 2.85f, 0f);
                case SegmentKind.DualTierCoopPuzzle:
                    return new Vector3(startX + 12.5f, startY + 4.55f, 0f);
                default:
                    return new Vector3(Mathf.Lerp(startX, endX, 0.44f), startY + 2.40f, 0f);
            }
        }

        private static GameObject CreateFloraBridgePrefab(GameObject vfxBloom)
        {
            GameObject go = new GameObject("FloraBridge");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 2;

            Sprite sprout = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/Prop_FloraSprout.png");
            Sprite bridge = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/Prop_VineBridge.png");
            sr.sprite = sprout;

            EdgeCollider2D solidCol = ApplyArchedBridgeCollider(go);
            solidCol.enabled = false;

            GameObject trigGo = new GameObject("BloomTrigger");
            trigGo.transform.SetParent(go.transform, false);
            CircleCollider2D trigCol = trigGo.AddComponent<CircleCollider2D>();
            trigCol.radius = 1.6f;
            trigCol.offset = new Vector2(0f, 0.4f);
            trigCol.isTrigger = true;

            FloraBridge fb = go.AddComponent<FloraBridge>();
            SetField(fb, "sproutSprite", sprout);
            SetField(fb, "bridgeSprite", bridge);
            SetField(fb, "bridgeSolidCollider", solidCol);
            SetField(fb, "interactTrigger", trigCol);
            SetField(fb, "sproutScale", Vector3.one * 0.85f);
            SetField(fb, "bridgeTargetScale", new Vector3(1.82f, 1.05f, 1f));
            SetField(fb, "bloomVfxPrefab", vfxBloom);

            string path = $"{PrefabsRoot}/FloraBridge.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static EdgeCollider2D ApplyArchedBridgeCollider(GameObject go)
        {
            EdgeCollider2D col = go.AddComponent<EdgeCollider2D>();
            col.edgeRadius = 0.04f;
            col.points = new[]
            {
                new Vector2(-1.95f, 0.22f),
                new Vector2(-1.55f, 0.32f),
                new Vector2(-0.90f, 0.50f),
                new Vector2(0.00f, 0.58f),
                new Vector2(0.90f, 0.50f),
                new Vector2(1.55f, 0.32f),
                new Vector2(1.95f, 0.22f)
            };
            return col;
        }

        private static PhysicsMaterial2D CreateNoFrictionPhysicsMaterial()
        {
            string path = $"{MaterialsRoot}/CharacterNoFriction.physicsMaterial2D";
            PhysicsMaterial2D mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (mat == null)
            {
                mat = new PhysicsMaterial2D("CharacterNoFriction");
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.friction = 0f;
            mat.bounciness = 0f;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreateObstaclePrefab(string name, DestructibleObstacle.ObstacleKind kind,
            string intactPath, string burningPath, bool hurtsLuma, GameObject vfxInk, GameObject vfxMagic,
            Vector2? customColliderSize = null, string folder = null)
        {
            GameObject go = new GameObject(name);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 4;

            Sprite intact = AssetDatabase.LoadAssetAtPath<Sprite>(intactPath);
            Sprite burning = string.IsNullOrEmpty(burningPath) ? null : AssetDatabase.LoadAssetAtPath<Sprite>(burningPath);
            sr.sprite = intact;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            if (kind == DestructibleObstacle.ObstacleKind.WoodenBarrier)
            {
                Vector2 sz = customColliderSize ?? new Vector2(1.4f, 1.25f);
                col.size = sz;
                col.offset = new Vector2(0f, sz.y * 0.5f);
            }
            else
            {
                Vector2 sz = customColliderSize ?? new Vector2(1.95f, 1.50f);
                col.size = sz;
                col.offset = new Vector2(0f, sz.y * 0.5f);

                BoxCollider2D thornTrigger = go.AddComponent<BoxCollider2D>();
                thornTrigger.isTrigger = true;
                Vector2 trigSz = new Vector2(sz.x + 0.25f, sz.y + 0.20f);
                thornTrigger.size = trigSz;
                thornTrigger.offset = new Vector2(0f, trigSz.y * 0.5f);
            }

            DestructibleObstacle obs = go.AddComponent<DestructibleObstacle>();
            SetField(obs, "obstacleKind", kind);
            SetField(obs, "intactSprite", intact);
            SetField(obs, "burningSprite", burning);
            SetField(obs, "solidCollider", col);
            SetField(obs, "damagesLumaOnTouch", hurtsLuma);
            SetField(obs, "inkSplashVfxPrefab", vfxInk);
            SetField(obs, "magicBurstVfxPrefab", vfxMagic);

            string targetFolder = string.IsNullOrEmpty(folder) ? PrefabsRoot : folder;
            string path = $"{targetFolder}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateIceCrystalPrefab()
        {
            Sprite crystalSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/NewObstacles/Light/03_acik_buzul_kristal_sivri_engel.png");

            GameObject go = new GameObject("IceCrystalSpikes");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;
            sr.sprite = crystalSprite;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.45f, 1.55f);
            col.offset = new Vector2(0f, 0.775f);

            HazardZone hz = go.AddComponent<HazardZone>();
            hz.Configure(HazardZone.HazardType.Moonbeam, false, true, 1, false);

            GameObject lightGo = new GameObject("IceCrystalLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            Light2D light2d = lightGo.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Point;
            light2d.color = new Color(0.58f, 0.88f, 1.0f, 1f);
            light2d.intensity = 1.25f;
            light2d.pointLightOuterRadius = 2.2f;

            string path = $"{PrefabsRoot}/Obstacles/IceCrystalSpikes.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateSolidStoneObstaclePrefab(string name, string spritePath, Vector2 boxSize,
            Vector3? scale = null, bool flipX = false, Vector2? upperStepSize = null, Vector2? upperStepOffset = null)
        {
            GameObject go = new GameObject(name);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 4;
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.flipX = flipX;

            if (scale.HasValue)
            {
                go.transform.localScale = scale.Value;
            }

            BoxCollider2D lowCol = go.AddComponent<BoxCollider2D>();
            lowCol.size = boxSize;
            lowCol.offset = new Vector2(0f, boxSize.y * 0.5f);

            if (upperStepSize.HasValue && upperStepOffset.HasValue)
            {
                BoxCollider2D highCol = go.AddComponent<BoxCollider2D>();
                highCol.size = upperStepSize.Value;
                highCol.offset = upperStepOffset.Value;
            }

            string path = $"{PrefabsRoot}/Obstacles/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateLanternPrefab(GameObject vfxGlowOrb)
        {
            GameObject go = new GameObject("LanternCheckpoint");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 3;

            Sprite offSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/Prop_Lanternpost_Off.png");
            Sprite onSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/Prop_Lanternpost_On.png");
            sr.sprite = offSp;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.radius = 1.4f;
            col.offset = new Vector2(0f, 0.9f);
            col.isTrigger = true;

            GameObject lightGo = new GameObject("LanternPointLight2D");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0.18f, 1.45f, 0f);
            Light2D light2d = lightGo.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Point;
            light2d.intensity = 0f;

            LanternCheckpoint cp = go.AddComponent<LanternCheckpoint>();
            SetField(cp, "offSprite", offSp);
            SetField(cp, "onSprite", onSp);
            SetField(cp, "pointLight", light2d);
            SetField(cp, "lightVfxPrefab", vfxGlowOrb);

            string path = $"{PrefabsRoot}/LanternCheckpoint.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateHazardPrefab(string name, HazardZone.HazardType type,
            string spritePath, bool hurtsLuma, bool hurtsNox, Vector2 boxSize, Color tint, bool respawnOnTouch = false)
        {
            GameObject go = new GameObject(name);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = type == HazardZone.HazardType.DeepWater ? 2 : 5;
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.color = tint;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = boxSize;
            if (type == HazardZone.HazardType.Moonbeam)
            {
                col.offset = new Vector2(0f, boxSize.y * 0.5f);
            }
            else if (type == HazardZone.HazardType.DeepWater)
            {
                col.offset = new Vector2(0f, -0.15f);
            }

            HazardZone hz = go.AddComponent<HazardZone>();
            hz.Configure(type, hurtsLuma, hurtsNox, 1, respawnOnTouch);

            string path = $"{PrefabsRoot}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateMoonbeamPrefab()
        {
            Sprite beamSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/Hazard_SoftMoonbeam.png");
            Sprite glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_WarmGlowOrb.png");

            GameObject go = new GameObject("SoftMoonbeam");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;
            sr.sprite = beamSprite;
            sr.color = new Color(0.46f, 0.38f, 0.98f, 0.96f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.45f, 3.45f);
            col.offset = new Vector2(0f, 1.725f);

            HazardZone hz = go.AddComponent<HazardZone>();
            hz.Configure(HazardZone.HazardType.Moonbeam, false, true, 1, false);

            GameObject coreGo = new GameObject("MoonbeamCore");
            coreGo.transform.SetParent(go.transform, false);
            coreGo.transform.localScale = new Vector3(0.45f, 0.98f, 1f);
            SpriteRenderer coreSr = coreGo.AddComponent<SpriteRenderer>();
            coreSr.sprite = beamSprite;
            coreSr.color = new Color(0.82f, 0.92f, 1.0f, 0.95f);
            coreSr.sortingOrder = 5;

            GameObject baseGlow = new GameObject("MoonbeamGroundGlow");
            baseGlow.transform.SetParent(go.transform, false);
            baseGlow.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            baseGlow.transform.localScale = new Vector3(1.55f, 0.36f, 1f);
            SpriteRenderer glowSr = baseGlow.AddComponent<SpriteRenderer>();
            glowSr.sprite = glowSprite;
            glowSr.color = new Color(0.60f, 0.55f, 1.0f, 0.92f);
            glowSr.sortingOrder = 4;

            GameObject lightGo = new GameObject("MoonbeamLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            Light2D light2d = lightGo.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Point;
            light2d.color = new Color(0.58f, 0.52f, 1.0f, 1f);
            light2d.intensity = 1.5f;
            light2d.pointLightOuterRadius = 3.8f;

            string path = $"{PrefabsRoot}/SoftMoonbeam.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateMovingPlatformPrefab(string name, string spritePath, Vector2 colliderSize)
        {
            GameObject go = new GameObject(name);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingOrder = 3;

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = colliderSize;
            col.offset = new Vector2(0f, -0.22f);

            go.AddComponent<MovingPlatform>();

            string path = $"{PrefabsRoot}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateCrumblingPlatformPrefab(GameObject crumbleVfx)
        {
            GameObject go = new GameObject("CrumblingPlatform");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Environment/Tilesets/Platform_InkStone.png");
            sr.color = new Color(0.84f, 0.80f, 0.96f, 1f);
            sr.sortingOrder = 3;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.75f, 0.42f);
            col.offset = new Vector2(0f, -0.22f);

            CrumblingPlatform cp = go.AddComponent<CrumblingPlatform>();
            SetField(cp, "crumbleVfxPrefab", crumbleVfx);

            string path = $"{PrefabsRoot}/CrumblingPlatform.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateWindUpdraftPrefab()
        {
            Sprite beamSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/Hazard_SoftMoonbeam.png");
            Sprite sparkSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_CoolSparkles.png");

            GameObject go = new GameObject("WindUpdraft");
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.2f, 5.2f);
            col.offset = new Vector2(0f, 2.6f);

            GameObject ribbonGo = new GameObject("UpdraftColumnVisual");
            ribbonGo.transform.SetParent(go.transform, false);
            ribbonGo.transform.localScale = new Vector3(1.15f, 1.35f, 1f);
            SpriteRenderer sr = ribbonGo.AddComponent<SpriteRenderer>();
            sr.sprite = beamSp;
            sr.color = new Color(0.46f, 0.96f, 0.88f, 0.34f);
            sr.sortingOrder = 3;

            GameObject lightGo = new GameObject("UpdraftLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            Light2D light2d = lightGo.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Point;
            light2d.color = new Color(0.55f, 0.98f, 0.88f, 1f);
            light2d.intensity = 0.95f;
            light2d.pointLightOuterRadius = 3.5f;

            WindUpdraftZone zone = go.AddComponent<WindUpdraftZone>();
            SetField(zone, "wispSprite", sparkSp);

            string path = $"{PrefabsRoot}/WindUpdraft.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateBouncePadPrefab(GameObject bounceVfx)
        {
            GameObject go = new GameObject("BouncePad");
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.45f, 0.55f);
            col.offset = new Vector2(0f, 0.25f);

            GameObject visGo = new GameObject("BounceVisual");
            visGo.transform.SetParent(go.transform, false);
            visGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            visGo.transform.localScale = new Vector3(0.85f, 0.48f, 1f);
            SpriteRenderer sr = visGo.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_InkSplash.png");
            sr.color = new Color(0.52f, 0.42f, 0.96f, 0.95f);
            sr.sortingOrder = 4;

            GameObject glowGo = new GameObject("PadGlow");
            glowGo.transform.SetParent(visGo.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            glowGo.transform.localScale = new Vector3(0.9f, 0.35f, 1f);
            SpriteRenderer glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_WarmGlowOrb.png");
            glowSr.color = new Color(0.65f, 0.86f, 1.0f, 0.85f);
            glowSr.sortingOrder = 5;

            BouncePad pad = go.AddComponent<BouncePad>();
            SetField(pad, "bounceVfxPrefab", bounceVfx);
            SetField(pad, "visualRoot", visGo.transform);

            string path = $"{PrefabsRoot}/BouncePad.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreatePulsingMoonbeamPrefab()
        {
            Sprite beamSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/Hazard_SoftMoonbeam.png");

            GameObject go = new GameObject("PulsingMoonbeam");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;
            sr.sprite = beamSprite;
            sr.color = new Color(0.52f, 0.36f, 1.0f, 0.96f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.45f, 3.45f);
            col.offset = new Vector2(0f, 1.725f);

            HazardZone hz = go.AddComponent<HazardZone>();
            hz.Configure(HazardZone.HazardType.Moonbeam, false, true, 1, false);

            GameObject coreGo = new GameObject("MoonbeamCore");
            coreGo.transform.SetParent(go.transform, false);
            coreGo.transform.localScale = new Vector3(0.45f, 0.98f, 1f);
            SpriteRenderer coreSr = coreGo.AddComponent<SpriteRenderer>();
            coreSr.sprite = beamSprite;
            coreSr.color = new Color(0.86f, 0.94f, 1.0f, 0.95f);
            coreSr.sortingOrder = 5;

            GameObject lightGo = new GameObject("BeamLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            Light2D light2d = lightGo.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Point;
            light2d.color = new Color(0.62f, 0.50f, 1.0f, 1f);
            light2d.intensity = 1.6f;
            light2d.pointLightOuterRadius = 3.6f;

            go.AddComponent<PulsingMoonbeam>();

            string path = $"{PrefabsRoot}/PulsingMoonbeam.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateRuneGatePrefab(GameObject openVfx)
        {
            GameObject go = new GameObject("RuneGate");

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(1.1f, 3.35f);
            col.offset = new Vector2(0f, 1.675f);

            GameObject bodyGo = new GameObject("GatePillar");
            bodyGo.transform.SetParent(go.transform, false);
            bodyGo.transform.localScale = new Vector3(0.65f, 1.62f, 1f);
            SpriteRenderer bodySr = bodyGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/NewObstacles/Dark/05_koyu_catlak_tas_dikilitas.png");
            bodySr.color = new Color(0.76f, 0.84f, 0.98f, 1f);
            bodySr.sortingOrder = 5;

            Sprite orbSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_WarmGlowOrb.png");
            SpriteRenderer[] pips = new SpriteRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                GameObject pipGo = new GameObject($"RunePip_{i}");
                pipGo.transform.SetParent(go.transform, false);
                pipGo.transform.localPosition = new Vector3(0f, 1.15f + i * 0.85f, 0f);
                pipGo.transform.localScale = Vector3.one * 0.36f;
                SpriteRenderer pSr = pipGo.AddComponent<SpriteRenderer>();
                pSr.sprite = orbSp;
                pSr.sortingOrder = 6;
                pips[i] = pSr;
            }

            RuneGate gate = go.AddComponent<RuneGate>();
            SetField(gate, "runePipRenderers", pips);
            SetField(gate, "openVfxPrefab", openVfx);

            string path = $"{PrefabsRoot}/RuneGate.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateRuneSwitchPrefab(string name, SpiritRuneSwitch.SwitchSpirit spirit, GameObject activateVfx)
        {
            bool isLuma = spirit == SpiritRuneSwitch.SwitchSpirit.LumaBloom;

            GameObject go = new GameObject(name);
            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.85f;
            col.offset = new Vector2(0f, 0.50f);

            GameObject baseGo = new GameObject("SwitchPedestal");
            baseGo.transform.SetParent(go.transform, false);
            baseGo.transform.localScale = Vector3.one * 0.82f;
            SpriteRenderer baseSr = baseGo.AddComponent<SpriteRenderer>();
            baseSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/Prop_FloraSprout.png");
            baseSr.color = isLuma
                ? new Color(1.0f, 1.0f, 1.0f, 1f)
                : new Color(0.16f, 0.13f, 0.24f, 1f);
            baseSr.sortingOrder = 4;

            GameObject orbGo = new GameObject("SwitchOrb");
            orbGo.transform.SetParent(go.transform, false);
            orbGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            orbGo.transform.localScale = Vector3.one * 0.44f;
            SpriteRenderer orbSr = orbGo.AddComponent<SpriteRenderer>();
            orbSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                isLuma ? "Assets/Art/VFX/VFX_CoolSparkles.png" : "Assets/Art/VFX/VFX_WarmGlowOrb.png");
            orbSr.color = isLuma
                ? new Color(0.92f, 0.99f, 1.0f, 0.98f)
                : new Color(0.32f, 0.18f, 0.56f, 0.95f);
            orbSr.sortingOrder = 5;

            GameObject lightGo = new GameObject("SwitchLight");
            lightGo.transform.SetParent(orbGo.transform, false);
            Light2D light2d = lightGo.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Point;
            light2d.color = isLuma ? new Color(0.88f, 0.98f, 1.0f, 1f) : new Color(0.58f, 0.34f, 0.96f, 1f);
            light2d.intensity = 0.85f;
            light2d.pointLightOuterRadius = 2.6f;

            SpiritRuneSwitch sw = go.AddComponent<SpiritRuneSwitch>();
            SetField(sw, "requiredSpirit", spirit);
            SetField(sw, "orbRenderer", orbSr);
            SetField(sw, "runeLight", light2d);
            SetField(sw, "activateVfxPrefab", activateVfx);

            string path = $"{PrefabsRoot}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateInkFloodPrefab(GameObject splashVfx)
        {
            Sprite wallSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_InkFloodWall.png");

            GameObject go = new GameObject("InkFloodWave");
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(16.0f, 34.0f);
            col.offset = new Vector2(-7.8f, 0f);

            GameObject mainGo = new GameObject("WaveFrontPrimary");
            mainGo.transform.SetParent(go.transform, false);
            mainGo.transform.localPosition = new Vector3(-2.4f, 0f, 0f);
            mainGo.transform.localScale = new Vector3(5.6f, 4.4f, 1f);
            SpriteRenderer mainSr = mainGo.AddComponent<SpriteRenderer>();
            mainSr.sprite = wallSprite;
            mainSr.color = new Color(0.95f, 0.94f, 1.0f, 0.97f);
            mainSr.sortingOrder = 12;

            GameObject crestGo = new GameObject("WaveFrontCrest");
            crestGo.transform.SetParent(go.transform, false);
            crestGo.transform.localPosition = new Vector3(-2.05f, 0.6f, 0f);
            crestGo.transform.localScale = new Vector3(5.6f, 4.4f, 1f);
            SpriteRenderer crestSr = crestGo.AddComponent<SpriteRenderer>();
            crestSr.sprite = wallSprite;
            crestSr.color = new Color(0.84f, 0.72f, 1.0f, 0.58f);
            crestSr.sortingOrder = 13;

            GameObject lightGo = new GameObject("WaveFrontLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0.4f, 0f, 0f);
            Light2D light2d = lightGo.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Point;
            light2d.color = new Color(0.58f, 0.42f, 1.0f, 1f);
            light2d.intensity = 1.6f;
            light2d.pointLightOuterRadius = 8.5f;

            InkFloodWave flood = go.AddComponent<InkFloodWave>();
            SetField(flood, "primaryWaveVisual", mainGo.transform);
            SetField(flood, "crestWaveVisual", crestGo.transform);
            SetField(flood, "waveLight", light2d);
            SetField(flood, "splashVfxPrefab", splashVfx);

            string path = $"{PrefabsRoot}/InkFloodWave.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateNextLevelPortalPrefab()
        {
            Sprite arrowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/Prop_NextLevelArrow.png");
            Sprite glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_WarmGlowOrb.png");

            GameObject go = new GameObject("NextLevelPortal");
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.1f, 3.0f);
            col.offset = new Vector2(0f, 1.5f);

            GameObject arrowGo = new GameObject("ArrowVisual");
            arrowGo.transform.SetParent(go.transform, false);
            arrowGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            arrowGo.transform.localScale = new Vector3(1.05f, 1.05f, 1f);
            SpriteRenderer arrowSr = arrowGo.AddComponent<SpriteRenderer>();
            arrowSr.sprite = arrowSprite;
            arrowSr.sortingOrder = 6;

            GameObject glowGo = new GameObject("PortalGlow");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            glowGo.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            SpriteRenderer glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = glowSprite;
            glowSr.color = new Color(0.55f, 0.92f, 1.0f, 0.65f);
            glowSr.sortingOrder = 4;

            GameObject lightGo = new GameObject("PortalLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            Light2D light2d = lightGo.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Point;
            light2d.color = new Color(0.65f, 0.92f, 1.0f, 1f);
            light2d.intensity = 1.3f;
            light2d.pointLightOuterRadius = 4.2f;

            LevelExitPortal portal = go.AddComponent<LevelExitPortal>();
            SetField(portal, "arrowVisual", arrowGo.transform);

            string path = $"{PrefabsRoot}/NextLevelPortal.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void EnsureNextLevelArrowSprite()
        {
            string arrowPath = "Assets/Art/Props/Prop_NextLevelArrow.png";
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), arrowPath);
            if (File.Exists(fullPath)) return;

            EnsureFolder("Assets/Art/Props");
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 outline = new Color32(36, 46, 72, 255);
            Color32 fillLeft = new Color32(108, 224, 248, 255);
            Color32 fillRight = new Color32(252, 214, 118, 255);

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - size * 0.5f) / (size * 0.5f); // -1..1
                    float ny = (y - size * 0.5f) / (size * 0.5f); // -1..1
                    float absY = Mathf.Abs(ny);

                    bool inside = false;
                    bool isBorder = false;

                    // Arrow shaft: x in [-0.72, 0.12], |y| <= 0.24
                    // Arrow head: x in [0.05, 0.78], |y| <= 0.62 * (0.78 - x) / 0.73
                    float headHalfH = (nx >= 0.04f && nx <= 0.80f) ? 0.62f * (0.80f - nx) / 0.76f : -1f;
                    bool inShaft = nx >= -0.74f && nx <= 0.12f && absY <= 0.24f;
                    bool inHead = nx >= 0.04f && nx <= 0.80f && absY <= headHalfH;

                    float headBorderH = (nx >= 0.00f && nx <= 0.86f) ? 0.69f * (0.86f - nx) / 0.86f : -1f;
                    bool inOuterShaft = nx >= -0.80f && nx <= 0.16f && absY <= 0.30f;
                    bool inOuterHead = nx >= 0.00f && nx <= 0.86f && absY <= headBorderH;

                    if (inShaft || inHead)
                    {
                        inside = true;
                    }
                    else if (inOuterShaft || inOuterHead)
                    {
                        isBorder = true;
                    }

                    if (inside)
                    {
                        float t = Mathf.Clamp01((nx + 0.74f) / 1.54f);
                        pixels[y * size + x] = Color32.Lerp(fillLeft, fillRight, t);
                    }
                    else if (isBorder)
                    {
                        pixels[y * size + x] = outline;
                    }
                    else
                    {
                        pixels[y * size + x] = clear;
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(arrowPath, ImportAssetOptions.ForceUpdate);
        }

        private static GameObject CreateVfxPrefab(string name, string spritePath, Color tint, float lifetime, float startScale, float endScale)
        {
            GameObject go = new GameObject(name);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 8;
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.color = tint;

            SimpleVfxBurst burst = go.AddComponent<SimpleVfxBurst>();
            SetField(burst, "lifetime", lifetime);
            SetField(burst, "startScale", startScale);
            SetField(burst, "endScale", endScale);

            string path = $"{PrefabsRoot}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static Material CreateTetherMaterial()
        {
            string matPath = $"{MaterialsRoot}/TetherBeamMaterial.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/VFX/Tether_Beam_Tileable.png");
            if (tex != null) mat.mainTexture = tex;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreateParallaxHierarchy(Transform camTransform, Color mountainTint, Color forestTint, Color mistTint)
        {
            GameObject root = new GameObject("--- PARALLAX BACKGROUNDS ---");
            ParallaxBackground pb = root.AddComponent<ParallaxBackground>();

            ParallaxBackground.ParallaxLayer l1 = CreateParallaxLayer(root.transform, "BG_Layer1_FarMountains",
                "Assets/Art/Environment/Backgrounds/BG_Layer1_FarMountains.png", -30, new Vector2(0.85f, 0.25f), new Vector3(0f, 2.4f, 0f), 1.45f, mountainTint);
            ParallaxBackground.ParallaxLayer l2 = CreateParallaxLayer(root.transform, "BG_Layer2_MidForest",
                "Assets/Art/Environment/Backgrounds/BG_Layer2_MidForest.png", -20, new Vector2(0.58f, 0.18f), new Vector3(0f, 3.8f, 0f), 1.35f, forestTint);
            ParallaxBackground.ParallaxLayer l3 = CreateParallaxLayer(root.transform, "BG_Layer3_ForegroundVines",
                "Assets/Art/Environment/Backgrounds/BG_Layer3_ForegroundVines.png", -10, new Vector2(0.35f, 0.10f), new Vector3(0f, 2.4f, 0f), 1.35f, mistTint);

            SetField(pb, "cameraTransform", camTransform);
            SetField(pb, "layers", new[] { l1, l2, l3 });
            return root;
        }

        private static ParallaxBackground.ParallaxLayer CreateParallaxLayer(Transform parent, string name, string spritePath, int sortingOrder,
            Vector2 multiplier, Vector3 pos, float uniformScale, Color tint)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.color = tint;
            sr.sortingOrder = sortingOrder;

            return new ParallaxBackground.ParallaxLayer
            {
                name = name,
                layerTransform = go.transform,
                parallaxMultiplier = multiplier,
                infiniteHorizontalLoop = true,
                tileWidth = 0f
            };
        }

        private static void CreateSolidGroundBlock(Transform parent, string name, Vector3 pos, string spritePath,
            Vector2 colSize, Vector2 colOffset, int sortingOrder = 0)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = sortingOrder;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = colSize;
            col.offset = colOffset;
        }

        private static void CreateFloatingPlatform(Transform parent, string name, Vector3 pos, string spritePath,
            Vector2 colSize, Vector2 colOffset)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = 2;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = colSize;
            col.offset = colOffset;
        }

        private static void CreateStaticVineBridge(Transform parent, string name, Vector3 pos, Vector3 scale)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/Prop_VineBridge.png");
            sr.sortingOrder = 2;

            ApplyArchedBridgeCollider(go);
        }

        private static void CreateInvisibleBox(Transform parent, string name, Vector3 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void CreateHudCanvas(CharacterSwitcher switcher, TetherController tether, LevelSpec spec, int totalLevels)
        {
            GameObject canvasGo = new GameObject("--- HUD CANVAS ---");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            TMP_FontAsset uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontAssetPath) ?? EnsureTmpUiFontAsset();

            UIManager ui = canvasGo.AddComponent<UIManager>();
            SetField(ui, "characterSwitcher", switcher);
            SetField(ui, "tetherController", tether);

            // Screen-wide Resonance Eclipse gold-violet tint & Left-edge Ink Flood warning mist
            GameObject eclipseTintGo = new GameObject("EclipseScreenOverlay");
            eclipseTintGo.transform.SetParent(canvasGo.transform, false);
            RectTransform ecRt = eclipseTintGo.AddComponent<RectTransform>();
            ecRt.anchorMin = Vector2.zero;
            ecRt.anchorMax = Vector2.one;
            ecRt.offsetMin = ecRt.offsetMax = Vector2.zero;
            Image ecImg = eclipseTintGo.AddComponent<Image>();
            ecImg.color = new Color(0.92f, 0.74f, 1.0f, 0f);
            ecImg.raycastTarget = false;
            SetField(ui, "eclipseScreenOverlay", ecImg);

            GameObject floodWarnGo = new GameObject("InkFloodWarningOverlay");
            floodWarnGo.transform.SetParent(canvasGo.transform, false);
            RectTransform fwRt = floodWarnGo.AddComponent<RectTransform>();
            fwRt.anchorMin = new Vector2(0f, 0f);
            fwRt.anchorMax = new Vector2(0f, 1f);
            fwRt.pivot = new Vector2(0f, 0.5f);
            fwRt.anchoredPosition = Vector2.zero;
            fwRt.sizeDelta = new Vector2(300f, 0f);
            Image fwImg = floodWarnGo.AddComponent<Image>();
            fwImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_InkFloodWall.png");
            fwImg.color = new Color(0.55f, 0.42f, 0.96f, 0f);
            fwImg.raycastTarget = false;
            SetField(ui, "inkFloodWarningOverlay", fwImg);

            Sprite heartFull = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_Heart_Full.png");
            Sprite heartHalf = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_Heart_Half.png");
            Sprite heartEmpty = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_Heart_Empty.png");
            SetField(ui, "fullHeartSprite", heartFull);
            SetField(ui, "halfHeartSprite", heartHalf);
            SetField(ui, "emptyHeartSprite", heartEmpty);

            Image[] hearts = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject hGo = new GameObject($"Heart_{i}");
                hGo.transform.SetParent(canvasGo.transform, false);
                RectTransform rt = hGo.AddComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(36f + i * 74f, -32f);
                rt.sizeDelta = new Vector2(64f, 64f);
                Image img = hGo.AddComponent<Image>();
                img.sprite = heartFull;
                hearts[i] = img;
            }
            SetField(ui, "heartImages", hearts);

            Sprite lumaPortSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_Portrait_Luma.png");
            Sprite noxPortSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_Portrait_Nox.png");

            Button lumaBtn = CreatePortraitButton(canvasGo.transform, "Portrait_Luma", lumaPortSp, new Vector2(82f, -158f), out Image lumaImg);
            Button noxBtn = CreatePortraitButton(canvasGo.transform, "Portrait_Nox", noxPortSp, new Vector2(186f, -158f), out Image noxImg);
            SetField(ui, "lumaPortraitImage", lumaImg);
            SetField(ui, "noxPortraitImage", noxImg);
            SetField(ui, "lumaPortraitButton", lumaBtn);
            SetField(ui, "noxPortraitButton", noxBtn);

            Sprite hudBadgeSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_HUD_LevelBadge.png");
            Sprite hudModalSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_HUD_ModalCard.png");
            Sprite btnPrimarySp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/UI_MenuBtn_Primary_Hover.png");
            Sprite btnSecondarySp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/UI_MenuBtn_Secondary.png");
            Sprite btnDarkInkSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/UI_MenuBtn_DarkInk.png");
            Sprite hudMenuBtnSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_HUD_Btn_Menu.png");
            Sprite hudGuideBtnSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_HUD_Btn_Guide.png");
            Sprite hudMobileBtnSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_HUD_Btn_Mobile.png");
            Color darkInkText = new Color(0.16f, 0.21f, 0.34f, 1f);

            // Top-left Level Badge (hand-painted watercolor nameplate)
            GameObject lvlBadge = new GameObject("LevelTitleBadge");
            lvlBadge.transform.SetParent(canvasGo.transform, false);
            RectTransform lvlBadgeRt = lvlBadge.AddComponent<RectTransform>();
            lvlBadgeRt.anchorMin = lvlBadgeRt.anchorMax = new Vector2(0f, 1f);
            lvlBadgeRt.pivot = new Vector2(0f, 1f);
            lvlBadgeRt.anchoredPosition = new Vector2(32f, -214f);
            lvlBadgeRt.sizeDelta = new Vector2(456f, 70f);
            Image lvlBg = lvlBadge.AddComponent<Image>();
            lvlBg.sprite = hudBadgeSp;
            lvlBg.color = Color.white;
            lvlBg.raycastTarget = false;

            GameObject lvlTxtGo = new GameObject("LevelTitleText");
            lvlTxtGo.transform.SetParent(lvlBadge.transform, false);
            RectTransform lvlTxtRt = lvlTxtGo.AddComponent<RectTransform>();
            lvlTxtRt.anchorMin = Vector2.zero;
            lvlTxtRt.anchorMax = Vector2.one;
            lvlTxtRt.offsetMin = new Vector2(52f, 10f);
            lvlTxtRt.offsetMax = new Vector2(-28f, -10f);
            TMP_Text lvlTxt = CreateUiText(lvlTxtGo, uiFont, $"BÖLÜM {spec.Number}/{totalLevels}  —  {spec.DisplayName}", 18, TextAlignmentOptions.MidlineLeft, darkInkText, FontStyles.Bold, 0f, false);
            lvlTxt.enableAutoSizing = true;
            lvlTxt.fontSizeMin = 13f;
            lvlTxt.fontSizeMax = 18f;
            lvlTxt.overflowMode = TextOverflowModes.Ellipsis;
            SetField(ui, "levelTitleText", lvlTxt);

            // Top-left Collectible Light Spark Counter Badge (hand-painted dark ink plaque)
            GameObject sparkBadge = new GameObject("SparkCounterBadge");
            sparkBadge.transform.SetParent(canvasGo.transform, false);
            RectTransform sparkBadgeRt = sparkBadge.AddComponent<RectTransform>();
            sparkBadgeRt.anchorMin = sparkBadgeRt.anchorMax = new Vector2(0f, 1f);
            sparkBadgeRt.pivot = new Vector2(0f, 1f);
            sparkBadgeRt.anchoredPosition = new Vector2(498f, -215f);
            sparkBadgeRt.sizeDelta = new Vector2(158f, 68f);
            Image sparkBadgeBg = sparkBadge.AddComponent<Image>();
            sparkBadgeBg.sprite = btnDarkInkSp;
            sparkBadgeBg.preserveAspect = true;
            sparkBadgeBg.color = Color.white;
            sparkBadgeBg.raycastTarget = false;

            GameObject sparkIconGo = new GameObject("SparkIcon");
            sparkIconGo.transform.SetParent(sparkBadge.transform, false);
            RectTransform sparkIconRt = sparkIconGo.AddComponent<RectTransform>();
            sparkIconRt.anchorMin = sparkIconRt.anchorMax = new Vector2(0f, 0.5f);
            sparkIconRt.pivot = new Vector2(0f, 0.5f);
            sparkIconRt.anchoredPosition = new Vector2(20f, 0f);
            sparkIconRt.sizeDelta = new Vector2(26f, 26f);
            Image sparkIconImg = sparkIconGo.AddComponent<Image>();
            sparkIconImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_WarmGlowOrb.png");
            sparkIconImg.preserveAspect = true;

            GameObject sparkTxtGo = new GameObject("SparkCountText");
            sparkTxtGo.transform.SetParent(sparkBadge.transform, false);
            RectTransform sparkTxtRt = sparkTxtGo.AddComponent<RectTransform>();
            sparkTxtRt.anchorMin = Vector2.zero;
            sparkTxtRt.anchorMax = Vector2.one;
            sparkTxtRt.offsetMin = new Vector2(48f, 4f);
            sparkTxtRt.offsetMax = new Vector2(-16f, -4f);
            TMP_Text sparkTxt = CreateUiText(sparkTxtGo, uiFont, "0 / 3", 20, TextAlignmentOptions.Center, new Color(1f, 0.91f, 0.56f, 1f), FontStyles.Bold, 0f, false);
            SetField(ui, "sparkCountText", sparkTxt);
            SetField(ui, "sparkBadgeTransform", sparkBadgeRt);

            GameObject tbFrame = new GameObject("TetherBar_Frame");
            tbFrame.transform.SetParent(canvasGo.transform, false);
            RectTransform tbRt = tbFrame.AddComponent<RectTransform>();
            tbRt.anchorMin = tbRt.anchorMax = new Vector2(0.5f, 1f);
            tbRt.pivot = new Vector2(0.5f, 1f);
            tbRt.anchoredPosition = new Vector2(0f, -28f);
            tbRt.sizeDelta = new Vector2(360f, 68f);
            Image tbFrameImg = tbFrame.AddComponent<Image>();
            tbFrameImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_TetherBar_Frame.png");

            GameObject tbFill = new GameObject("TetherBar_Fill");
            tbFill.transform.SetParent(tbFrame.transform, false);
            RectTransform fillRt = tbFill.AddComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0.12f, 0.28f);
            fillRt.anchorMax = new Vector2(0.96f, 0.72f);
            fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
            Image fillImg = tbFill.AddComponent<Image>();
            fillImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_TetherBar_Fill.png");
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 1f;
            SetField(ui, "tetherFillImage", fillImg);

            GameObject readyGo = new GameObject("TetherReadyHintText");
            readyGo.transform.SetParent(tbFrame.transform, false);
            RectTransform readyRt = readyGo.AddComponent<RectTransform>();
            readyRt.anchorMin = readyRt.anchorMax = new Vector2(0.5f, 0f);
            readyRt.pivot = new Vector2(0.5f, 1f);
            readyRt.anchoredPosition = new Vector2(12f, -2f);
            readyRt.sizeDelta = new Vector2(320f, 26f);
            TMP_Text readyTxt = CreateUiText(readyGo, uiFont, "[R] TUTULMA HAZIR!", 15, TextAlignmentOptions.Center,
                new Color(1.0f, 0.92f, 0.58f, 1f), FontStyles.Bold, 0f, false);
            SetField(ui, "tetherReadyHintText", readyTxt);

            if (spec.HasInkFloodChase)
            {
                GameObject floodBar = new GameObject("InkFloodBar_Frame");
                floodBar.transform.SetParent(canvasGo.transform, false);
                RectTransform fbRt = floodBar.AddComponent<RectTransform>();
                fbRt.anchorMin = fbRt.anchorMax = new Vector2(0.5f, 0f);
                fbRt.pivot = new Vector2(0.5f, 0f);
                fbRt.anchoredPosition = new Vector2(0f, 22f);
                fbRt.sizeDelta = new Vector2(440f, 68f);
                Image fbFrameImg = floodBar.AddComponent<Image>();
                fbFrameImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_TetherBar_Frame.png");
                fbFrameImg.color = Color.white;
                fbFrameImg.raycastTarget = false;

                GameObject fbFill = new GameObject("InkFloodBar_Fill");
                fbFill.transform.SetParent(floodBar.transform, false);
                RectTransform fbFillRt = fbFill.AddComponent<RectTransform>();
                fbFillRt.anchorMin = new Vector2(0.12f, 0.28f);
                fbFillRt.anchorMax = new Vector2(0.96f, 0.72f);
                fbFillRt.offsetMin = fbFillRt.offsetMax = Vector2.zero;
                Image fbFillImg = fbFill.AddComponent<Image>();
                fbFillImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_TetherBar_Fill.png");
                fbFillImg.type = Image.Type.Filled;
                fbFillImg.fillMethod = Image.FillMethod.Horizontal;
                fbFillImg.fillAmount = 0f;
                fbFillImg.raycastTarget = false;

                GameObject fbIcon = new GameObject("FloodWaveIcon");
                fbIcon.transform.SetParent(floodBar.transform, false);
                RectTransform fbIconRt = fbIcon.AddComponent<RectTransform>();
                fbIconRt.anchorMin = fbIconRt.anchorMax = new Vector2(0.055f, 0.5f);
                fbIconRt.pivot = new Vector2(0.5f, 0.5f);
                fbIconRt.anchoredPosition = Vector2.zero;
                fbIconRt.sizeDelta = new Vector2(32f, 32f);
                Image fbIconImg = fbIcon.AddComponent<Image>();
                fbIconImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_InkSplash.png");
                fbIconImg.preserveAspect = true;
                fbIconImg.color = new Color(0.86f, 0.76f, 1.0f, 0.96f);
                fbIconImg.raycastTarget = false;

                GameObject fbPlaque = new GameObject("InkFloodBar_LabelPlaque");
                fbPlaque.transform.SetParent(floodBar.transform, false);
                RectTransform fbPlaqueRt = fbPlaque.AddComponent<RectTransform>();
                fbPlaqueRt.anchorMin = fbPlaqueRt.anchorMax = new Vector2(0.5f, 0f);
                fbPlaqueRt.pivot = new Vector2(0.5f, 0f);
                fbPlaqueRt.anchoredPosition = new Vector2(12f, 62f);
                fbPlaqueRt.sizeDelta = new Vector2(336f, 34f);
                Image fbPlaqueImg = fbPlaque.AddComponent<Image>();
                fbPlaqueImg.sprite = btnDarkInkSp;
                fbPlaqueImg.color = new Color(0.96f, 0.92f, 1f, 0.92f);
                fbPlaqueImg.raycastTarget = false;

                GameObject fbTxtGo = new GameObject("InkFloodBar_LabelText");
                fbTxtGo.transform.SetParent(fbPlaque.transform, false);
                RectTransform fbTxtRt = fbTxtGo.AddComponent<RectTransform>();
                fbTxtRt.anchorMin = Vector2.zero;
                fbTxtRt.anchorMax = Vector2.one;
                fbTxtRt.offsetMin = new Vector2(14f, 2f);
                fbTxtRt.offsetMax = new Vector2(-14f, -2f);
                TMP_Text fbTxt = CreateUiText(fbTxtGo, uiFont, "MÜREKKEP DALGASI  ·  UZAK", 14,
                    TextAlignmentOptions.Center, new Color(0.95f, 0.92f, 1.0f, 1f), FontStyles.Bold, 0f, false);
                fbTxt.enableAutoSizing = true;
                fbTxt.fontSizeMin = 11f;
                fbTxt.fontSizeMax = 14f;

                SetField(ui, "inkFloodBarRoot", floodBar);
                SetField(ui, "inkFloodBarFillImage", fbFillImg);
                SetField(ui, "inkFloodBarFrameImage", fbFrameImg);
                SetField(ui, "inkFloodBarLabelText", fbTxt);
            }

            Button pauseToggle = CreateHandLetteredTopRightButton(canvasGo.transform, "OpenPauseBtn", hudMenuBtnSp, new Vector2(-344f, -18f), new Vector2(144f, 54f));
            SetField(ui, "openPauseButton", pauseToggle);

            Button guideToggle = CreateHandLetteredTopRightButton(canvasGo.transform, "OpenGuideBtn", hudGuideBtnSp, new Vector2(-186f, -18f), new Vector2(144f, 54f));
            SetField(ui, "openGuideButton", guideToggle);

            Button mobToggle = CreateHandLetteredTopRightButton(canvasGo.transform, "ToggleMobileBtn", hudMobileBtnSp, new Vector2(-28f, -18f), new Vector2(144f, 54f));
            SetField(ui, "toggleMobileButton", mobToggle);

            GameObject mobileRoot = CreateMobileControlsPanel(canvasGo.transform, uiFont);
            SetField(ui, "mobileControlsRoot", mobileRoot);

            BuildLevelIntroCard(canvasGo.transform, uiFont, spec, totalLevels, ui);

            BuildPauseMenuPanel(canvasGo.transform, uiFont, hudModalSp, btnSecondarySp, ui);

            GameObject guideOverlay = new GameObject("ControlsGuidePanel");
            guideOverlay.transform.SetParent(canvasGo.transform, false);
            RectTransform goRt = guideOverlay.AddComponent<RectTransform>();
            goRt.anchorMin = Vector2.zero;
            goRt.anchorMax = Vector2.one;
            goRt.offsetMin = goRt.offsetMax = Vector2.zero;
            Image goBg = guideOverlay.AddComponent<Image>();
            goBg.color = new Color(0.04f, 0.06f, 0.12f, 0.82f);

            BuildControlsGuideContent(guideOverlay.transform, uiFont, lumaPortSp, noxPortSp, "DEVAM ET  (Enter)", out Button closeGuideBtn);
            SetField(ui, "guidePanel", guideOverlay);
            SetField(ui, "closeGuideButton", closeGuideBtn);
            SetField(ui, "showGuideOnStartIfDirectLevel1", false);
            guideOverlay.SetActive(false);

            GameObject bannerGo = new GameObject("LevelCompleteBanner");
            bannerGo.transform.SetParent(canvasGo.transform, false);
            RectTransform banRt = bannerGo.AddComponent<RectTransform>();
            banRt.anchorMin = banRt.anchorMax = new Vector2(0.5f, 0.5f);
            banRt.sizeDelta = new Vector2(740f, 380f);
            Image banBg = bannerGo.AddComponent<Image>();
            banBg.sprite = hudModalSp;
            banBg.color = Color.white;

            GameObject banTxtGo = new GameObject("BannerText");
            banTxtGo.transform.SetParent(bannerGo.transform, false);
            RectTransform btRt = banTxtGo.AddComponent<RectTransform>();
            btRt.anchorMin = btRt.anchorMax = new Vector2(0.5f, 1f);
            btRt.pivot = new Vector2(0.5f, 1f);
            btRt.anchoredPosition = new Vector2(0f, -46f);
            btRt.sizeDelta = new Vector2(640f, 118f);
            string banTitle = string.IsNullOrEmpty(spec.NextSceneName)
                ? $"BÖLÜM {spec.Number}/{totalLevels} TAMAMLANDI!\nLuma ve Nox Zirveye Ulaştı!"
                : $"BÖLÜM {spec.Number}/{totalLevels} TAMAMLANDI!\n{spec.DisplayName} Geçildi";
            CreateUiText(banTxtGo, uiFont, banTitle, 28, TextAlignmentOptions.Center, darkInkText, FontStyles.Bold, 0f, false);

            GameObject banStatsGo = new GameObject("BannerStatsText");
            banStatsGo.transform.SetParent(bannerGo.transform, false);
            RectTransform bsRt = banStatsGo.AddComponent<RectTransform>();
            bsRt.anchorMin = bsRt.anchorMax = new Vector2(0.5f, 1f);
            bsRt.pivot = new Vector2(0.5f, 1f);
            bsRt.anchoredPosition = new Vector2(0f, -172f);
            bsRt.sizeDelta = new Vector2(620f, 44f);
            TMP_Text banStatsTxt = CreateUiText(banStatsGo, uiFont, "Kıvılcımlar: 0 / 3   |   Süre: 00:00", 21, TextAlignmentOptions.Center, new Color(0.12f, 0.34f, 0.48f, 1f), FontStyles.Bold, 0f, false);
            SetField(ui, "levelCompleteStatsText", banStatsTxt);

            string nextBtnText = string.IsNullOrEmpty(spec.NextSceneName) ? "Baştan Oyna" : "Sonraki Bölüm ->";
            Button nextBtn = CreateArtMenuButton(bannerGo.transform, uiFont, "NextLevelBtn", nextBtnText,
                btnPrimarySp, null, new Vector2(0f, -236f), new Vector2(340f, 96f), darkInkText, 22);
            TMP_Text nextBtnLabel = nextBtn.GetComponentInChildren<TMP_Text>();
            SetField(ui, "nextLevelButton", nextBtn);
            SetField(ui, "nextLevelButtonLabel", nextBtnLabel);
            SetField(ui, "levelCompleteBanner", bannerGo);

            if (string.IsNullOrEmpty(spec.NextSceneName))
            {
                BuildFinaleVictoryPanel(canvasGo.transform, uiFont, ui);
            }
        }

        private static Button CreateHandLetteredButton(Transform parent, string name, Sprite artSprite, Vector2 topAnchoredPos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = topAnchoredPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = artSprite;
            img.preserveAspect = true;
            img.color = Color.white;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.None;
            go.AddComponent<MenuButtonJuice>();
            return btn;
        }

        private static Button CreateHandLetteredTopRightButton(Transform parent, string name, Sprite artSprite, Vector2 topRightPos, Vector2 size)
        {
            Button btn = CreateHandLetteredButton(parent, name, artSprite, topRightPos, size);
            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = topRightPos;
            return btn;
        }

        private static void BuildLevelIntroCard(Transform parent, TMP_FontAsset uiFont, LevelSpec spec, int totalLevels, UIManager ui)
        {
            Sprite cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_HUD_LevelIntroCard.png");

            GameObject cardGo = new GameObject("LevelIntroCard");
            cardGo.transform.SetParent(parent, false);
            RectTransform cardRt = cardGo.AddComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = new Vector2(0f, 130f);
            cardRt.sizeDelta = new Vector2(940f, 264f);

            Image cardImg = cardGo.AddComponent<Image>();
            cardImg.sprite = cardSprite;
            cardImg.color = Color.white;
            cardImg.raycastTarget = false;

            CanvasGroup cg = cardGo.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            GameObject eyebrowGo = new GameObject("IntroEyebrowText");
            eyebrowGo.transform.SetParent(cardGo.transform, false);
            RectTransform eyeRt = eyebrowGo.AddComponent<RectTransform>();
            eyeRt.anchorMin = eyeRt.anchorMax = new Vector2(0.5f, 1f);
            eyeRt.pivot = new Vector2(0.5f, 1f);
            eyeRt.anchoredPosition = new Vector2(0f, -44f);
            eyeRt.sizeDelta = new Vector2(720f, 28f);
            string biomeUpper = string.IsNullOrEmpty(spec.BiomeName)
                ? $"BÖLÜM {spec.Number} / {totalLevels}"
                : $"BÖLÜM {spec.Number}  ·  {spec.BiomeName.ToUpper(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"))}";
            TMP_Text eyebrowTxt = CreateUiText(eyebrowGo, uiFont, biomeUpper, 16, TextAlignmentOptions.Center,
                new Color(0.28f, 0.37f, 0.54f, 1f), FontStyles.Bold, 0f, false);
            eyebrowTxt.characterSpacing = 3.5f;

            GameObject titleGo = new GameObject("IntroTitleText");
            titleGo.transform.SetParent(cardGo.transform, false);
            RectTransform titleRt = titleGo.AddComponent<RectTransform>();
            titleRt.anchorMin = titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -74f);
            titleRt.sizeDelta = new Vector2(740f, 52f);
            TMP_Text titleTxt = CreateUiText(titleGo, uiFont, spec.DisplayName, 36, TextAlignmentOptions.Center,
                new Color(0.13f, 0.18f, 0.32f, 1f), FontStyles.Bold, 0f, false);
            titleTxt.enableAutoSizing = true;
            titleTxt.fontSizeMin = 22f;
            titleTxt.fontSizeMax = 36f;

            GameObject quoteGo = new GameObject("IntroQuoteText");
            quoteGo.transform.SetParent(cardGo.transform, false);
            RectTransform quoteRt = quoteGo.AddComponent<RectTransform>();
            quoteRt.anchorMin = quoteRt.anchorMax = new Vector2(0.5f, 1f);
            quoteRt.pivot = new Vector2(0.5f, 1f);
            quoteRt.anchoredPosition = new Vector2(0f, -166f);
            quoteRt.sizeDelta = new Vector2(730f, 56f);
            TMP_Text quoteTxt = CreateUiText(quoteGo, uiFont, spec.IntroQuote, 18, TextAlignmentOptions.Center,
                new Color(0.20f, 0.26f, 0.40f, 1f), FontStyles.Italic, 3f, true);
            quoteTxt.enableAutoSizing = true;
            quoteTxt.fontSizeMin = 13f;
            quoteTxt.fontSizeMax = 18f;

            SetField(ui, "levelIntroCanvasGroup", cg);
            SetField(ui, "levelIntroCardTransform", cardRt);
            SetField(ui, "levelIntroEyebrowText", eyebrowTxt);
            SetField(ui, "levelIntroTitleText", titleTxt);
            SetField(ui, "levelIntroQuoteText", quoteTxt);
        }

        private static void BuildPauseMenuPanel(Transform parent, TMP_FontAsset uiFont, Sprite modalSp, Sprite btnSecondarySp, UIManager ui)
        {
            GameObject overlay = CreateModalOverlay(parent, "PauseMenuPanel");
            Image overlayImg = overlay.GetComponent<Image>();
            overlayImg.color = new Color(0.05f, 0.08f, 0.15f, 0.65f);

            GameObject card = new GameObject("PauseCard");
            card.transform.SetParent(overlay.transform, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(760f, 700f);
            Image cardBg = card.AddComponent<Image>();
            cardBg.sprite = modalSp;
            cardBg.color = Color.white;

            Color darkInk = new Color(0.16f, 0.21f, 0.34f, 1f);

            GameObject titleGo = new GameObject("PauseTitleText");
            titleGo.transform.SetParent(card.transform, false);
            RectTransform trt = titleGo.AddComponent<RectTransform>();
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -44f);
            trt.sizeDelta = new Vector2(640f, 52f);
            CreateUiText(titleGo, uiFont, "OYUN DURAKLATILDI", 34, TextAlignmentOptions.Center, darkInk, FontStyles.Bold, 0f, false);

            Sprite fillSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_TetherBar_Fill.png");
            Sprite knobSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/VFX_WarmGlowOrb.png");

            Slider musicSlider = CreateWatercolorSlider(card.transform, uiFont, "MusicVolume", "Müzik Sesi",
                new Vector2(0f, -124f), darkInk, fillSp, knobSp, 0.6f, out TMP_Text musicValTxt);
            Slider sfxSlider = CreateWatercolorSlider(card.transform, uiFont, "SfxVolume", "Efekt Sesi",
                new Vector2(0f, -192f), darkInk, fillSp, knobSp, 0.85f, out TMP_Text sfxValTxt);

            Button muteBtn = CreateArtMenuButton(card.transform, uiFont, "Btn_MuteToggle", "SES: AÇIK",
                btnSecondarySp, null, new Vector2(0f, -254f), new Vector2(270f, 76f), darkInk, 20);
            TMP_Text muteLbl = muteBtn.GetComponentInChildren<TMP_Text>();

            Sprite resumeArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_PauseBtn_Resume.png");
            Sprite restartArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_PauseBtn_Restart.png");
            Sprite mainMenuArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_PauseBtn_MainMenu.png");

            Button resumeBtn = CreateHandLetteredButton(card.transform, "Btn_ResumeGame", resumeArt, new Vector2(0f, -352f), new Vector2(360f, 100f));
            Button restartBtn = CreateHandLetteredButton(card.transform, "Btn_RestartLevel", restartArt, new Vector2(0f, -458f), new Vector2(360f, 94f));
            Button mainMenuBtn = CreateHandLetteredButton(card.transform, "Btn_PauseMainMenu", mainMenuArt, new Vector2(0f, -558f), new Vector2(335f, 98f));

            overlay.SetActive(false);
            SetField(ui, "pausePanel", overlay);
            SetField(ui, "musicVolumeSlider", musicSlider);
            SetField(ui, "sfxVolumeSlider", sfxSlider);
            SetField(ui, "musicVolumeValueText", musicValTxt);
            SetField(ui, "sfxVolumeValueText", sfxValTxt);
            SetField(ui, "muteToggleButton", muteBtn);
            SetField(ui, "muteToggleLabel", muteLbl);
            SetField(ui, "resumeButton", resumeBtn);
            SetField(ui, "restartLevelButton", restartBtn);
            SetField(ui, "pauseMainMenuButton", mainMenuBtn);
        }

        private static Slider CreateWatercolorSlider(Transform parent, TMP_FontAsset uiFont, string name, string label,
            Vector2 topAnchoredPos, Color textColor, Sprite fillSprite, Sprite knobSprite, float defaultValue, out TMP_Text valueText)
        {
            GameObject row = new GameObject(name + "_Row");
            row.transform.SetParent(parent, false);
            RectTransform rowRt = row.AddComponent<RectTransform>();
            rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 1f);
            rowRt.pivot = new Vector2(0.5f, 1f);
            rowRt.anchoredPosition = topAnchoredPos;
            rowRt.sizeDelta = new Vector2(580f, 44f);

            GameObject lblGo = new GameObject("Label");
            lblGo.transform.SetParent(row.transform, false);
            RectTransform lrt = lblGo.AddComponent<RectTransform>();
            lrt.anchorMin = lrt.anchorMax = new Vector2(0f, 0.5f);
            lrt.pivot = new Vector2(0f, 0.5f);
            lrt.anchoredPosition = new Vector2(0f, 0f);
            lrt.sizeDelta = new Vector2(150f, 40f);
            CreateUiText(lblGo, uiFont, label, 20, TextAlignmentOptions.MidlineLeft, textColor, FontStyles.Bold, 0f, false);

            GameObject valGo = new GameObject("ValueText");
            valGo.transform.SetParent(row.transform, false);
            RectTransform vrt = valGo.AddComponent<RectTransform>();
            vrt.anchorMin = vrt.anchorMax = new Vector2(1f, 0.5f);
            vrt.pivot = new Vector2(1f, 0.5f);
            vrt.anchoredPosition = Vector2.zero;
            vrt.sizeDelta = new Vector2(82f, 40f);
            valueText = CreateUiText(valGo, uiFont, $"%{Mathf.RoundToInt(defaultValue * 100f)}", 20, TextAlignmentOptions.MidlineRight, textColor, FontStyles.Bold, 0f, false);

            GameObject sliderGo = new GameObject(name + "_Slider");
            sliderGo.transform.SetParent(row.transform, false);
            RectTransform srt = sliderGo.AddComponent<RectTransform>();
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.pivot = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = new Vector2(28f, 0f);
            srt.sizeDelta = new Vector2(310f, 26f);

            GameObject bgGo = new GameObject("Background");
            bgGo.transform.SetParent(sliderGo.transform, false);
            RectTransform bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.25f);
            bgRt.anchorMax = new Vector2(1f, 0.75f);
            bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.22f, 0.28f, 0.42f, 0.26f);

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = new Vector2(4f, 0f);
            faRt.offsetMax = new Vector2(-4f, 0f);

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillArea.transform, false);
            RectTransform fRt = fillGo.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = fRt.offsetMax = Vector2.zero;
            Image fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = fillSprite;
            fillImg.color = new Color(0.32f, 0.72f, 0.96f, 0.95f);

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderGo.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(8f, 0f);
            haRt.offsetMax = new Vector2(-8f, 0f);

            GameObject handleGo = new GameObject("Handle");
            handleGo.transform.SetParent(handleArea.transform, false);
            RectTransform hRt = handleGo.AddComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(30f, 30f);
            Image handleImg = handleGo.AddComponent<Image>();
            handleImg.sprite = knobSprite;
            handleImg.preserveAspect = true;
            handleImg.color = Color.white;

            Slider slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = defaultValue;
            return slider;
        }

        private static void BuildMainMenuScene(string scenePath)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.0f;
            cam.backgroundColor = new Color(0.84f, 0.89f, 0.96f, 1f);
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 1.5f, -10f);

            GameObject globalLightGo = new GameObject("Global Light 2D");
            Light2D globalLight = globalLightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.95f, 0.97f, 1.0f, 1f);
            globalLight.intensity = 1.0f;

            GameObject canvasGo = new GameObject("--- MAIN MENU CANVAS ---");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            TMP_FontAsset uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontAssetPath) ?? EnsureTmpUiFontAsset();

            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/UI_MainMenu_Background.png");
            Sprite titleLogoSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/UI_MainMenu_TitleLogo.png");
            Sprite btnStartArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/UI_MenuBtn_Start_Art.png");
            Sprite btnLevelsArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/UI_MenuBtn_Levels_Art.png");
            Sprite btnControlsArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/UI_MenuBtn_Controls_Art.png");
            Sprite btnQuitArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/UI_MenuBtn_Quit_Art.png");
            Sprite btnSecondary = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/UI_MenuBtn_Secondary.png");
            Sprite btnDarkInk = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/UI_MenuBtn_DarkInk.png");

            // 1. Hand-painted full-bleed Main Menu Background
            GameObject bgGo = new GameObject("MenuBackground");
            bgGo.transform.SetParent(canvasGo.transform, false);
            RectTransform bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;
            AspectRatioFitter bgFitter = bgGo.AddComponent<AspectRatioFitter>();
            bgFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            bgFitter.aspectRatio = 16f / 9f;

            // 2. Stylized hand-painted title logo ("LUMA VE NOX"), with text fallback
            if (titleLogoSprite != null)
            {
                GameObject titleLogoGo = new GameObject("MenuTitleLogo");
                titleLogoGo.transform.SetParent(canvasGo.transform, false);
                RectTransform logoRt = titleLogoGo.AddComponent<RectTransform>();
                logoRt.anchorMin = logoRt.anchorMax = new Vector2(0.5f, 1f);
                logoRt.pivot = new Vector2(0.5f, 1f);
                logoRt.anchoredPosition = new Vector2(0f, -14f);
                logoRt.sizeDelta = new Vector2(900f, 196f);
                Image logoImg = titleLogoGo.AddComponent<Image>();
                logoImg.sprite = titleLogoSprite;
                logoImg.preserveAspect = true;
                logoImg.color = Color.white;
                logoImg.raycastTarget = false;
            }
            else
            {
                GameObject titleShadowGo = new GameObject("MenuTitleShadow");
                titleShadowGo.transform.SetParent(canvasGo.transform, false);
                RectTransform tsRt = titleShadowGo.AddComponent<RectTransform>();
                tsRt.anchorMin = tsRt.anchorMax = new Vector2(0.5f, 1f);
                tsRt.pivot = new Vector2(0.5f, 1f);
                tsRt.anchoredPosition = new Vector2(3f, -55f);
                tsRt.sizeDelta = new Vector2(1200f, 110f);
                CreateUiText(titleShadowGo, uiFont, "LUMA VE NOX", 84, TextAlignmentOptions.Center,
                    new Color(1f, 1f, 1f, 0.65f), FontStyles.Bold, 0f, false);

                GameObject titleGo = new GameObject("MenuTitleText");
                titleGo.transform.SetParent(canvasGo.transform, false);
                RectTransform titleRt = titleGo.AddComponent<RectTransform>();
                titleRt.anchorMin = titleRt.anchorMax = new Vector2(0.5f, 1f);
                titleRt.pivot = new Vector2(0.5f, 1f);
                titleRt.anchoredPosition = new Vector2(0f, -52f);
                titleRt.sizeDelta = new Vector2(1200f, 110f);
                CreateUiText(titleGo, uiFont, "LUMA VE NOX", 84, TextAlignmentOptions.Center,
                    new Color(0.18f, 0.22f, 0.34f, 1f), FontStyles.Bold, 0f, false);
            }

            // 3. Four hand-painted watercolor calligraphy buttons stacked in upper-center open sky (above tether)
            Button startBtn = CreateHandLetteredButton(canvasGo.transform, "Btn_StartGame", btnStartArt, new Vector2(0f, -210f), new Vector2(440f, 150f));
            Button levelSelectBtn = CreateHandLetteredButton(canvasGo.transform, "Btn_LevelSelect", btnLevelsArt, new Vector2(0f, -356f), new Vector2(390f, 114f));
            Button controlsBtn = CreateHandLetteredButton(canvasGo.transform, "Btn_Controls", btnControlsArt, new Vector2(0f, -474f), new Vector2(390f, 114f));
            Button quitBtn = CreateHandLetteredButton(canvasGo.transform, "Btn_QuitGame", btnQuitArt, new Vector2(0f, -602f), new Vector2(375f, 134f));

            // 4. Level Select Modal Panel (all 10 levels)
            LevelSpec[] levels = GetAllLevelSpecs();
            GameObject levelSelectPanel = BuildLevelSelectModal(canvasGo.transform, uiFont, levels, btnSecondary, btnDarkInk,
                out Button[] levelButtons, out string[] levelSceneNames, out TMP_Text progressSummaryText,
                out TMP_Text[] levelStatusLabels, out string[] levelDisplayNames, out Button closeLevelSelectBtn);

            // 5. Controls Guide Modal Panel (reuses existing guide card cleanly)
            GameObject controlsPanel = CreateModalOverlay(canvasGo.transform, "ControlsModal");
            Sprite lumaPortSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_Portrait_Luma.png");
            Sprite noxPortSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_Portrait_Nox.png");
            BuildControlsGuideContent(controlsPanel.transform, uiFont, lumaPortSp, noxPortSp, "GERİ  (Esc)", out Button closeControlsBtn);
            controlsPanel.SetActive(false);

            MainMenuController menuCtrl = canvasGo.AddComponent<MainMenuController>();
            SetField(menuCtrl, "startButton", startBtn);
            SetField(menuCtrl, "levelSelectButton", levelSelectBtn);
            SetField(menuCtrl, "controlsButton", controlsBtn);
            SetField(menuCtrl, "quitButton", quitBtn);
            SetField(menuCtrl, "firstLevelSceneName", "Level1_Tutorial");
            SetField(menuCtrl, "levelSelectPanel", levelSelectPanel);
            SetField(menuCtrl, "closeLevelSelectButton", closeLevelSelectBtn);
            SetField(menuCtrl, "levelButtons", levelButtons);
            SetField(menuCtrl, "levelSceneNames", levelSceneNames);
            SetField(menuCtrl, "progressSummaryText", progressSummaryText);
            SetField(menuCtrl, "levelStatusLabels", levelStatusLabels);
            SetField(menuCtrl, "levelDisplayNames", levelDisplayNames);
            SetField(menuCtrl, "controlsPanel", controlsPanel);
            SetField(menuCtrl, "closeControlsButton", closeControlsBtn);

            CreateEventSystem();
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static Button CreateArtMenuButton(Transform parent, TMP_FontAsset uiFont, string name, string label,
            Sprite normalSprite, Sprite hoverSprite, Vector2 topAnchoredPos, Vector2 size, Color textColor, float fontSize)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = topAnchoredPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = normalSprite;
            img.preserveAspect = true;
            img.color = Color.white;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            if (hoverSprite != null)
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                SpriteState ss = new SpriteState
                {
                    highlightedSprite = hoverSprite,
                    selectedSprite = hoverSprite,
                    pressedSprite = hoverSprite
                };
                btn.spriteState = ss;
            }
            else
            {
                btn.transition = Selectable.Transition.None;
            }

            go.AddComponent<MenuButtonJuice>();

            GameObject lblGo = new GameObject("Label");
            lblGo.transform.SetParent(go.transform, false);
            RectTransform lrt = lblGo.AddComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(24f, 6f);
            lrt.offsetMax = new Vector2(-24f, -6f);
            CreateUiText(lblGo, uiFont, label, fontSize, TextAlignmentOptions.Center, textColor, FontStyles.Bold, 0f, false);
            return btn;
        }

        private static GameObject CreateModalOverlay(Transform parent, string name)
        {
            GameObject overlay = new GameObject(name);
            overlay.transform.SetParent(parent, false);
            RectTransform rt = overlay.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            Image dim = overlay.AddComponent<Image>();
            dim.color = new Color(0.06f, 0.09f, 0.16f, 0.72f);
            return overlay;
        }

        private static void BuildFinaleVictoryPanel(Transform parent, TMP_FontAsset uiFont, UIManager ui)
        {
            GameObject overlay = CreateModalOverlay(parent, "FinalePanel");
            Image overlayImg = overlay.GetComponent<Image>();
            overlayImg.color = new Color(0.04f, 0.06f, 0.12f, 0.86f);

            GameObject card = new GameObject("FinaleCard");
            card.transform.SetParent(overlay.transform, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(1120f, 830f);
            Image cardBg = card.AddComponent<Image>();
            cardBg.color = new Color(0.09f, 0.13f, 0.22f, 0.97f);

            GameObject headerGo = new GameObject("FinaleTitle");
            headerGo.transform.SetParent(card.transform, false);
            RectTransform hRt = headerGo.AddComponent<RectTransform>();
            hRt.anchorMin = hRt.anchorMax = new Vector2(0.5f, 1f);
            hRt.pivot = new Vector2(0.5f, 1f);
            hRt.anchoredPosition = new Vector2(0f, -20f);
            hRt.sizeDelta = new Vector2(1040f, 52f);
            CreateUiText(headerGo, uiFont, "YOLCULUK TAMAMLANDI!", 40, TextAlignmentOptions.Center,
                new Color(1f, 0.90f, 0.54f, 1f), FontStyles.Bold, 0f, false);

            GameObject storyGo = new GameObject("FinaleStoryText");
            storyGo.transform.SetParent(card.transform, false);
            RectTransform stStoryRt = storyGo.AddComponent<RectTransform>();
            stStoryRt.anchorMin = stStoryRt.anchorMax = new Vector2(0.5f, 1f);
            stStoryRt.pivot = new Vector2(0.5f, 1f);
            stStoryRt.anchoredPosition = new Vector2(0f, -74f);
            stStoryRt.sizeDelta = new Vector2(960f, 36f);
            TMP_Text storyTxt = CreateUiText(storyGo, uiFont,
                "Işık ve mürekkep zirvede yeniden bütünleşti; ormanın fenerleri artık sonsuza dek parlıyor.",
                19, TextAlignmentOptions.Center, new Color(1f, 0.94f, 0.76f, 1f), FontStyles.Italic, 0f, false);
            storyTxt.enableAutoSizing = true;
            storyTxt.fontSizeMin = 14f;
            storyTxt.fontSizeMax = 19f;

            GameObject illuGo = new GameObject("FinaleIllustration");
            illuGo.transform.SetParent(card.transform, false);
            RectTransform illuRt = illuGo.AddComponent<RectTransform>();
            illuRt.anchorMin = illuRt.anchorMax = new Vector2(0.5f, 1f);
            illuRt.pivot = new Vector2(0.5f, 1f);
            illuRt.anchoredPosition = new Vector2(0f, -114f);
            illuRt.sizeDelta = new Vector2(800f, 450f);
            Image illuImg = illuGo.AddComponent<Image>();
            illuImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/UI_Finale_Illustration.png");
            illuImg.preserveAspect = true;
            illuImg.raycastTarget = false;

            GameObject statsGo = new GameObject("FinaleStatsText");
            statsGo.transform.SetParent(card.transform, false);
            RectTransform stRt = statsGo.AddComponent<RectTransform>();
            stRt.anchorMin = stRt.anchorMax = new Vector2(0.5f, 1f);
            stRt.pivot = new Vector2(0.5f, 1f);
            stRt.anchoredPosition = new Vector2(0f, -574f);
            stRt.sizeDelta = new Vector2(980f, 120f);
            TMP_Text statsTxt = CreateUiText(statsGo, uiFont,
                "Bölüm 10 Kıvılcımları: 0 / 3   |   Süre: 00:00\nToplam Kıvılcım: 0 / 30   |   Tamamlanan Bölüm: 10 / 10",
                22, TextAlignmentOptions.Center, new Color(0.92f, 0.96f, 1f, 1f), FontStyles.Bold, 0f, false);

            Sprite mainMenuArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_PauseBtn_MainMenu.png");
            Sprite btnSecondary = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MainMenu/UI_MenuBtn_Secondary.png");

            Button mainMenuBtn = CreateHandLetteredButton(card.transform, "Btn_FinaleMainMenu", mainMenuArt,
                new Vector2(-195f, -708f), new Vector2(340f, 96f));
            Button replayBtn = CreateArtMenuButton(card.transform, uiFont, "Btn_FinaleReplay", "BAŞTAN OYNA",
                btnSecondary, null, new Vector2(195f, -708f), new Vector2(340f, 94f),
                new Color(0.18f, 0.22f, 0.34f, 1f), 22);

            overlay.SetActive(false);
            SetField(ui, "finalePanel", overlay);
            SetField(ui, "finaleStatsText", statsTxt);
            SetField(ui, "finaleMainMenuButton", mainMenuBtn);
            SetField(ui, "finaleReplayButton", replayBtn);
        }

        private static GameObject BuildLevelSelectModal(Transform parent, TMP_FontAsset uiFont, LevelSpec[] levels,
            Sprite btnSecondary, Sprite btnDarkInk, out Button[] levelButtons, out string[] levelSceneNames,
            out TMP_Text progressSummaryText, out TMP_Text[] levelStatusLabels, out string[] levelDisplayNames, out Button closeBtn)
        {
            GameObject overlay = CreateModalOverlay(parent, "LevelSelectModal");

            GameObject card = new GameObject("LevelSelectCard");
            card.transform.SetParent(overlay.transform, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(1240f, 845f);
            Image cardBg = card.AddComponent<Image>();
            cardBg.color = new Color(0.11f, 0.15f, 0.24f, 0.96f);

            GameObject titleGo = new GameObject("HeaderText");
            titleGo.transform.SetParent(card.transform, false);
            RectTransform trt = titleGo.AddComponent<RectTransform>();
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -20f);
            trt.sizeDelta = new Vector2(1000f, 52f);
            CreateUiText(titleGo, uiFont, "BÖLÜM SEÇİMİ", 38, TextAlignmentOptions.Center,
                new Color(1f, 0.91f, 0.58f, 1f), FontStyles.Bold, 0f, false);

            GameObject summaryGo = new GameObject("ProgressSummaryText");
            summaryGo.transform.SetParent(card.transform, false);
            RectTransform srt = summaryGo.AddComponent<RectTransform>();
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f);
            srt.pivot = new Vector2(0.5f, 1f);
            srt.anchoredPosition = new Vector2(0f, -72f);
            srt.sizeDelta = new Vector2(1000f, 34f);
            progressSummaryText = CreateUiText(summaryGo, uiFont, "Tamamlanan: 0 / 10   |   Toplam Kıvılcım: 0 / 30", 21,
                TextAlignmentOptions.Center, new Color(0.76f, 0.93f, 1f, 1f), FontStyles.Bold, 0f, false);

            levelButtons = new Button[levels.Length];
            levelSceneNames = new string[levels.Length];
            levelStatusLabels = new TMP_Text[levels.Length];
            levelDisplayNames = new string[levels.Length];

            for (int i = 0; i < levels.Length; i++)
            {
                int row = i / 2;
                int col = i % 2;
                float x = (col == 0) ? -275f : 275f;
                float y = -114f - row * 112f;

                Button lvlBtn = CreateArtMenuButton(card.transform, uiFont, $"LevelBtn_{levels[i].Number}",
                    $"{levels[i].Number}. {levels[i].DisplayName}", btnSecondary, null,
                    new Vector2(x, y), new Vector2(480f, 100f), new Color(0.18f, 0.22f, 0.34f, 1f), 20);

                Transform titleChild = lvlBtn.transform.Find("Label");
                if (titleChild != null)
                {
                    RectTransform lrt = titleChild.GetComponent<RectTransform>();
                    lrt.offsetMin = new Vector2(24f, 34f);
                    lrt.offsetMax = new Vector2(-24f, -8f);
                }

                GameObject statusGo = new GameObject($"LevelStatus_{levels[i].Number}");
                statusGo.transform.SetParent(lvlBtn.transform, false);
                RectTransform stRt = statusGo.AddComponent<RectTransform>();
                stRt.anchorMin = Vector2.zero;
                stRt.anchorMax = Vector2.one;
                stRt.offsetMin = new Vector2(24f, 10f);
                stRt.offsetMax = new Vector2(-24f, -44f);
                TMP_Text stTxt = CreateUiText(statusGo, uiFont, "AÇIK  |  0/3 Kıvılcım", 15, TextAlignmentOptions.Center,
                    new Color(0.26f, 0.34f, 0.48f, 0.92f), FontStyles.Bold, 0f, false);

                levelButtons[i] = lvlBtn;
                levelSceneNames[i] = levels[i].SceneName;
                levelStatusLabels[i] = stTxt;
                levelDisplayNames[i] = levels[i].DisplayName;
            }

            closeBtn = CreateArtMenuButton(card.transform, uiFont, "CloseLevelSelectBtn", "GERİ  (Esc)",
                btnDarkInk, null, new Vector2(0f, -714f), new Vector2(300f, 98f),
                new Color(0.93f, 0.95f, 0.99f, 1f), 24);

            overlay.SetActive(false);
            return overlay;
        }

        private static GameObject BuildControlsGuideContent(Transform parent, TMP_FontAsset uiFont, Sprite lumaPortrait, Sprite noxPortrait,
            string buttonText, out Button actionButton)
        {
            GameObject card = new GameObject("GuideCard");
            card.transform.SetParent(parent, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(1540f, 940f);
            Image cardBg = card.AddComponent<Image>();
            cardBg.color = new Color(0.07f, 0.10f, 0.16f, 0.97f);

            // Header Title & Subtitle (Top-anchored)
            GameObject titleGo = new GameObject("TitleText");
            titleGo.transform.SetParent(card.transform, false);
            RectTransform titleRt = titleGo.AddComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -18f);
            titleRt.sizeDelta = new Vector2(1440f, 54f);
            CreateUiText(titleGo, uiFont, "LUMA VE NOX", 44, TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.53f, 1f), FontStyles.Bold, 0f, false);

            GameObject subGo = new GameObject("SubtitleText");
            subGo.transform.SetParent(card.transform, false);
            RectTransform subRt = subGo.AddComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 1f);
            subRt.anchorMax = new Vector2(0.5f, 1f);
            subRt.pivot = new Vector2(0.5f, 1f);
            subRt.anchoredPosition = new Vector2(0f, -74f);
            subRt.sizeDelta = new Vector2(1440f, 34f);
            CreateUiText(subGo, uiFont, "Tuşlar, Yetenekler ve Karakter Rehberi", 24, TextAlignmentOptions.Center, new Color(0.72f, 0.90f, 1.0f, 1f), FontStyles.Bold, 0f, false);

            // General Controls Strip (-118 .. -280)
            GameObject genBox = new GameObject("GeneralControlsBox");
            genBox.transform.SetParent(card.transform, false);
            RectTransform genRt = genBox.AddComponent<RectTransform>();
            genRt.anchorMin = new Vector2(0.5f, 1f);
            genRt.anchorMax = new Vector2(0.5f, 1f);
            genRt.pivot = new Vector2(0.5f, 1f);
            genRt.anchoredPosition = new Vector2(0f, -118f);
            genRt.sizeDelta = new Vector2(1440f, 162f);
            Image genBg = genBox.AddComponent<Image>();
            genBg.color = new Color(0.12f, 0.18f, 0.29f, 0.96f);

            GameObject genTxtGo = new GameObject("GeneralControlsText");
            genTxtGo.transform.SetParent(genBox.transform, false);
            RectTransform genTxtRt = genTxtGo.AddComponent<RectTransform>();
            genTxtRt.anchorMin = Vector2.zero;
            genTxtRt.anchorMax = Vector2.one;
            genTxtRt.offsetMin = new Vector2(30f, 10f);
            genTxtRt.offsetMax = new Vector2(-30f, -10f);
            CreateUiText(genTxtGo, uiFont,
                "<b><color=#FFE078>GENEL KONTROLLER</color></b>\n" +
                "• <b><color=#FFE078>[A / D]</color></b> veya <b><color=#FFE078>[Ok Tuşları]</color></b> : Sola / Sağa hareket et\n" +
                "• <b><color=#FFE078>[Space / W]</color></b> : Zıpla  (Luma ile havada basılı tutunca yavaşça süzülür)\n" +
                "• <b><color=#FFE078>[R]</color></b> : Tutulma / Rezonans Patlaması (Bar tam doluyken dikenleri kırar, ay/buz tehlikelerini 3sn söndürür)\n" +
                "• <b><color=#FFE078>[Tab]</color></b> : Karakter değiştir (Luma <-> Nox)   |   <b><color=#FFE078>[H]</color></b> : Rehber   |   <b><color=#FFE078>[F5]</color></b> : Hızlı Yeniden Başlat",
                21, TextAlignmentOptions.MidlineLeft, Color.white, FontStyles.Normal, 4f, true);

            // Character Cards Top-Anchored at -300 (clean 20px gap below -280, ends at -810)
            CreateCharacterGuideCard(card.transform, uiFont, lumaPortrait,
                "LUMA — Işık Ruhu",
                new Color(0.11f, 0.17f, 0.27f, 0.96f),
                new Color(0.60f, 0.94f, 1.0f, 1f),
                "<b><color=#FFE078>[E] BLOOM (Işık / Çiçek Yeteneği):</color></b>\n" +
                "• Su kenarındaki yeşil filizleri yürünen sarmaşık köprüye dönüştürür.\n" +
                "• Fenerleri yakıp kayıt noktası (checkpoint) alır ve canı tam doldurur.\n" +
                "• Nox yakındayken can eksilmişse +1 kalp iyileştirir.\n\n" +
                "<color=#88FFB8>[+] Güçlü Yönü:</color> Ay ışığı süzmesinden ve buz kristallerinden zarar görmez.\n" +
                "<color=#FF8C8C>[!] Dikkat:</color> Koyu dikenler, kök kemerleri ve sivri engeller can götürür!",
                new Vector2(-368f, -300f));

            CreateCharacterGuideCard(card.transform, uiFont, noxPortrait,
                "NOX — Mürekkep Ruhu",
                new Color(0.14f, 0.12f, 0.24f, 0.96f),
                new Color(0.84f, 0.76f, 1.0f, 1f),
                "<b><color=#FFE078>[E] IGNITE (Yakın Patlama):</color></b>\n" +
                "• Odun barikatları, kök duvarları, kök kemerlerini ve dikenli engelleri yakıp kırar.\n\n" +
                "<b><color=#FFE078>[Shift] SLIDE / DASH (Hızlı Atılma):</color></b>\n" +
                "• Hızla ileri atılarak yolundaki barikat ve dikenli engelleri parçalar.\n\n" +
                "<color=#88FFB8>[+] Güçlü Yönü:</color> Dikenli ve ahşap engelleri temizleyebilir.\n" +
                "<color=#FF8C8C>[!] Dikkat:</color> Ay ışığı süzmeleri ve buz kristalleri can götürür!",
                new Vector2(368f, -300f));

            // Action Button (Bottom-anchored cleanly with 24px gap below cards)
            actionButton = CreateSimpleTextButton(card.transform, uiFont, "GuideActionBtn", buttonText,
                new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(400f, 70f));
            RectTransform btnRt = actionButton.GetComponent<RectTransform>();
            if (btnRt != null)
            {
                btnRt.pivot = new Vector2(0.5f, 0f);
                btnRt.anchoredPosition = new Vector2(0f, 36f);
            }
            Image btnBg = actionButton.GetComponent<Image>();
            if (btnBg != null) btnBg.color = new Color(0.16f, 0.54f, 0.76f, 1.0f);
            TMP_Text btnLabel = actionButton.GetComponentInChildren<TMP_Text>();
            if (btnLabel != null)
            {
                btnLabel.fontSize = 26;
                btnLabel.fontStyle = FontStyles.Bold;
            }

            return card;
        }

        private static void CreateCharacterGuideCard(Transform parent, TMP_FontAsset uiFont, Sprite portrait, string heading,
            Color bgColor, Color titleColor, string bodyText, Vector2 anchoredPos)
        {
            GameObject panel = new GameObject("CharacterCard_" + heading.Split(' ')[0]);
            panel.transform.SetParent(parent, false);
            RectTransform rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(700f, 510f);
            Image bg = panel.AddComponent<Image>();
            bg.color = bgColor;

            GameObject portGo = new GameObject("Portrait");
            portGo.transform.SetParent(panel.transform, false);
            RectTransform pRt = portGo.AddComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = new Vector2(0f, 1f);
            pRt.pivot = new Vector2(0f, 1f);
            pRt.anchoredPosition = new Vector2(24f, -18f);
            pRt.sizeDelta = new Vector2(88f, 88f);
            Image pImg = portGo.AddComponent<Image>();
            pImg.sprite = portrait;

            GameObject hdrGo = new GameObject("Header");
            hdrGo.transform.SetParent(panel.transform, false);
            RectTransform hRt = hdrGo.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(0f, 1f);
            hRt.anchoredPosition = new Vector2(126f, -24f);
            hRt.sizeDelta = new Vector2(-146f, 74f);
            CreateUiText(hdrGo, uiFont, heading, 27, TextAlignmentOptions.MidlineLeft, titleColor, FontStyles.Bold, 0f, false);

            GameObject bodyGo = new GameObject("BodyText");
            bodyGo.transform.SetParent(panel.transform, false);
            RectTransform bRt = bodyGo.AddComponent<RectTransform>();
            bRt.anchorMin = Vector2.zero;
            bRt.anchorMax = Vector2.one;
            bRt.offsetMin = new Vector2(26f, 18f);
            bRt.offsetMax = new Vector2(-26f, -118f);
            CreateUiText(bodyGo, uiFont, bodyText, 22, TextAlignmentOptions.TopLeft, Color.white, FontStyles.Normal, 6f, true);
        }

        private static TMP_FontAsset EnsureTmpUiFontAsset()
        {
            EnsureFolder("Assets/Fonts");

            string ttfPath = "Assets/Fonts/StorybookSerifBold.ttf";
            if (AssetDatabase.LoadAssetAtPath<Font>(ttfPath) == null)
            {
                ttfPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
            }
            TrueTypeFontImporter ttfImp = AssetImporter.GetAtPath(ttfPath) as TrueTypeFontImporter;
            if (ttfImp != null && !ttfImp.includeFontData)
            {
                ttfImp.includeFontData = true;
                ttfImp.SaveAndReimport();
            }

            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                sourceFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontAssetPath) != null)
            {
                AssetDatabase.DeleteAsset(TmpFontAssetPath);
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (fontAsset == null)
            {
                Debug.LogError("[Matchstick & Ink] Failed to create TMP_FontAsset! Falling back to TMP_Settings.defaultFontAsset.");
                return TMP_Settings.defaultFontAsset;
            }

            fontAsset.name = "MatchstickUI_SDF";

            const string charset =
                "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 " +
                "ÇĞİÖŞÜçğıöşü•—→↔!?.,:;()[]/-+*%#&'\"<>|=";
            fontAsset.TryAddCharacters(charset, out string missingChars);
            Debug.Log($"[Matchstick & Ink] Created TMP SDF font asset at {TmpFontAssetPath}. Missing chars: '{missingChars}'");

            AssetDatabase.CreateAsset(fontAsset, TmpFontAssetPath);
            if (fontAsset.material != null)
            {
                fontAsset.material.name = "MatchstickUI_SDF Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }
            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    if (fontAsset.atlasTextures[i] != null)
                    {
                        fontAsset.atlasTextures[i].name = $"MatchstickUI_SDF Atlas {i}";
                        AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[i], fontAsset);
                    }
                }
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontAssetPath) ?? fontAsset;
        }

        private static TMP_Text CreateUiText(GameObject go, TMP_FontAsset font, string content, float size, TextAlignmentOptions align, Color color,
            FontStyles style = FontStyles.Normal, float lineSpacingEm = 0f, bool wrap = true)
        {
            TextMeshProUGUI txt = go.AddComponent<TextMeshProUGUI>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.lineSpacing = lineSpacingEm;
            txt.richText = true;
            txt.extraPadding = true;
            txt.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            txt.overflowMode = TextOverflowModes.Overflow;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreatePortraitButton(Transform parent, string name, Sprite sprite, Vector2 pos, out Image img)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(88f, 88f);
            img = go.AddComponent<Image>();
            img.sprite = sprite;
            return go.AddComponent<Button>();
        }

        private static Button CreateSimpleTextButton(Transform parent, TMP_FontAsset font, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0.20f, 0.25f, 0.36f, 0.88f);
            Button btn = go.AddComponent<Button>();

            GameObject tGo = new GameObject("Label");
            tGo.transform.SetParent(go.transform, false);
            RectTransform trt = tGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            CreateUiText(tGo, font, label, 21, TextAlignmentOptions.Center, Color.white, FontStyles.Bold, 0f, false);
            return btn;
        }

        private static GameObject CreateMobileControlsPanel(Transform parent, TMP_FontAsset font)
        {
            GameObject panel = new GameObject("MobileControls");
            panel.transform.SetParent(parent, false);
            RectTransform pRt = panel.AddComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero;
            pRt.anchorMax = Vector2.one;
            pRt.offsetMin = pRt.offsetMax = Vector2.zero;

            Sprite dpadSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_Controls_Dpad.png");
            Sprite btnSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/UI_Controls_Button.png");

            GameObject dpadGo = new GameObject("DpadVisual");
            dpadGo.transform.SetParent(panel.transform, false);
            RectTransform drt = dpadGo.AddComponent<RectTransform>();
            drt.anchorMin = drt.anchorMax = Vector2.zero;
            drt.anchoredPosition = new Vector2(180f, 150f);
            drt.sizeDelta = new Vector2(220f, 220f);
            dpadGo.AddComponent<Image>().sprite = dpadSp;

            CreateTouchActionBtn(dpadGo.transform, font, "LeftHold", "", btnSp, new Vector2(-58f, 0f), new Vector2(105f, 180f), MobileHoldButton.ButtonAction.MoveLeft, 0.05f);
            CreateTouchActionBtn(dpadGo.transform, font, "RightHold", "", btnSp, new Vector2(58f, 0f), new Vector2(105f, 180f), MobileHoldButton.ButtonAction.MoveRight, 0.05f);

            CreateTouchActionBtn(panel.transform, font, "JumpBtn", "ZIPLA", btnSp, new Vector2(-140f, 130f), new Vector2(120f, 120f), MobileHoldButton.ButtonAction.Jump, 0.9f, new Vector2(1f, 0f));
            CreateTouchActionBtn(panel.transform, font, "AbilityBtn", "YETENEK", btnSp, new Vector2(-285f, 115f), new Vector2(110f, 110f), MobileHoldButton.ButtonAction.Ability, 0.9f, new Vector2(1f, 0f));
            CreateTouchActionBtn(panel.transform, font, "DashBtn", "DASH", btnSp, new Vector2(-240f, 240f), new Vector2(100f, 100f), MobileHoldButton.ButtonAction.Dash, 0.9f, new Vector2(1f, 0f));
            CreateTouchActionBtn(panel.transform, font, "SwitchBtn", "DEGISTIR", btnSp, new Vector2(-115f, 265f), new Vector2(100f, 100f), MobileHoldButton.ButtonAction.Switch, 0.9f, new Vector2(1f, 0f));
            CreateTouchActionBtn(panel.transform, font, "ResonanceBtn", "TUTULMA", btnSp, new Vector2(-385f, 185f), new Vector2(108f, 108f), MobileHoldButton.ButtonAction.Resonance, 0.92f, new Vector2(1f, 0f));

            return panel;
        }

        private static void CreateTouchActionBtn(Transform parent, TMP_FontAsset font, string name, string label, Sprite sp, Vector2 pos, Vector2 size,
            MobileHoldButton.ButtonAction action, float alpha, Vector2? anchorOverride = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            Vector2 anchor = anchorOverride ?? new Vector2(0.5f, 0.5f);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = sp;
            img.color = new Color(1f, 1f, 1f, alpha);
            go.AddComponent<MobileHoldButton>().Configure(action);

            if (!string.IsNullOrEmpty(label))
            {
                GameObject tGo = new GameObject("Text");
                tGo.transform.SetParent(go.transform, false);
                RectTransform trt = tGo.AddComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = trt.offsetMax = Vector2.zero;
                CreateUiText(tGo, font, label, 18, TextAlignmentOptions.Center, new Color(0.18f, 0.22f, 0.34f, 1f), FontStyles.Bold, 0f, false);
            }
        }

        private static void CreateEventSystem()
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif
        }

        private static Sprite[] LoadOrderedSprites(string assetPath)
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToArray();
            return sprites.OrderBy(s => s.rect.x).ToArray();
        }

        private static void SetField(Object target, string fieldName, object value)
        {
            if (target == null) return;
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop == null)
            {
                Debug.LogWarning($"[MatchstickInkSetup] Property '{fieldName}' not found on {target.GetType().Name}");
                return;
            }

            if (value == null)
            {
                if (prop.propertyType == SerializedPropertyType.ObjectReference)
                    prop.objectReferenceValue = null;
            }
            else if (value is string sv)
            {
                prop.stringValue = sv;
            }
            else if (value is Object unityObj)
            {
                prop.objectReferenceValue = unityObj;
            }
            else if (value is bool b)
            {
                prop.boolValue = b;
            }
            else if (value is int iv)
            {
                prop.intValue = iv;
            }
            else if (value is float fv)
            {
                prop.floatValue = fv;
            }
            else if (value is Vector2 v2)
            {
                prop.vector2Value = v2;
            }
            else if (value is Vector3 v3)
            {
                prop.vector3Value = v3;
            }
            else if (value is Color col)
            {
                prop.colorValue = col;
            }
            else if (value is System.Enum en)
            {
                prop.enumValueIndex = System.Convert.ToInt32(en);
            }
            else if (value is ParallaxBackground.ParallaxLayer[] layers)
            {
                prop.arraySize = layers.Length;
                for (int i = 0; i < layers.Length; i++)
                {
                    SerializedProperty elem = prop.GetArrayElementAtIndex(i);
                    elem.FindPropertyRelative("name").stringValue = layers[i].name;
                    elem.FindPropertyRelative("layerTransform").objectReferenceValue = layers[i].layerTransform;
                    elem.FindPropertyRelative("parallaxMultiplier").vector2Value = layers[i].parallaxMultiplier;
                    elem.FindPropertyRelative("infiniteHorizontalLoop").boolValue = layers[i].infiniteHorizontalLoop;
                    elem.FindPropertyRelative("tileWidth").floatValue = layers[i].tileWidth;
                }
            }
            else if (value is Image[] imgs)
            {
                prop.arraySize = imgs.Length;
                for (int i = 0; i < imgs.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = imgs[i];
                }
            }
            else if (value is Button[] btns)
            {
                prop.arraySize = btns.Length;
                for (int i = 0; i < btns.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = btns[i];
                }
            }
            else if (value is TMP_Text[] tmps)
            {
                prop.arraySize = tmps.Length;
                for (int i = 0; i < tmps.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = tmps[i];
                }
            }
            else if (value is Sprite[] sprites)
            {
                prop.arraySize = sprites.Length;
                for (int i = 0; i < sprites.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
                }
            }
            else if (value is SpriteRenderer[] srs)
            {
                prop.arraySize = srs.Length;
                for (int i = 0; i < srs.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = srs[i];
                }
            }
            else if (value is string[] strs)
            {
                prop.arraySize = strs.Length;
                for (int i = 0; i < strs.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).stringValue = strs[i];
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            string parent = Path.GetDirectoryName(assetFolder).Replace("\\", "/");
            string name = Path.GetFileName(assetFolder);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == scenePath))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}
