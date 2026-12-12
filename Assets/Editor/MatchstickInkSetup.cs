using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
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
        private const string Level1ScenePath = "Assets/Scenes/Level1_Tutorial.unity";
        private const string SceneVersionKey = "MatchstickInk_Level1Version";
        private const int CurrentSceneVersion = 4;

        // Terrain_GroundBlock is 512px tall with walkable grass line at y=42px from top -> pivotY = (512 - 42)/512
        private const float GroundTopPivotY = 470f / 512f;

        static MatchstickInkSetup()
        {
            if (EditorPrefs.GetInt(SceneVersionKey, 0) >= CurrentSceneVersion)
                return;

            EditorApplication.delayCall += TryAutoBuildLevel1;
        }

        private static void TryAutoBuildLevel1()
        {
            if (EditorPrefs.GetInt(SceneVersionKey, 0) >= CurrentSceneVersion)
                return;
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            EditorPrefs.SetInt(SceneVersionKey, CurrentSceneVersion);
            BuildPrefabsAndLevel1();
        }

        [MenuItem("Tools/Kibrit ve Mürekkep/1. Configure Art Import Settings & Slice Sprites", priority = 1)]
        public static void ConfigureAllArtImports()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot });
            int slicedCount = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                string fileName = Path.GetFileNameWithoutExtension(path);
                bool isBackground = path.Contains("/Environment/Backgrounds/");
                bool isTileableStrip = fileName.Contains("Tether_Beam") || fileName.Contains("DeepWaterPool") ||
                                       fileName == "Terrain_GroundBlock" || fileName == "Terrain_WaterBed";
                bool isCharacterSheet = path.Contains("/Characters/") && (fileName.EndsWith("_4f") || fileName.EndsWith("_5f"));

                importer.textureType = TextureImporterType.Sprite;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.spritePixelsPerUnit = isBackground ? 100f : 128f;
                importer.wrapMode = (isBackground || isTileableStrip) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

                if (isCharacterSheet)
                {
                    int frameCount = fileName.EndsWith("_4f") ? 4 : 5;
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
                    else if (IsBottomAnchoredProp(fileName))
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

        private static bool IsBottomAnchoredProp(string fileName)
        {
            return fileName.StartsWith("Prop_Lanternpost_") ||
                   fileName.StartsWith("Prop_WoodenBarrier_") ||
                   fileName == "Prop_FloraSprout" ||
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

        [MenuItem("Tools/Kibrit ve Mürekkep/2. Build Prefabs & Level 1 Tutorial Scene", priority = 2)]
        public static void BuildPrefabsAndLevel1()
        {
            ConfigureAllArtImports();

            EnsureFolder(PrefabsRoot);
            EnsureFolder(MaterialsRoot);
            EnsureFolder("Assets/Scenes");

            Sprite[] lumaIdle = LoadOrderedSprites("Assets/Art/Characters/Luma/Luma_Idle_4f.png");
            Sprite[] lumaMove = LoadOrderedSprites("Assets/Art/Characters/Luma/Luma_FloatMove_5f.png");
            Sprite[] lumaJump = LoadOrderedSprites("Assets/Art/Characters/Luma/Luma_AirJump_5f.png");
            Sprite[] lumaBloom = LoadOrderedSprites("Assets/Art/Characters/Luma/Luma_BloomCast_5f.png");

            Sprite[] noxIdle = LoadOrderedSprites("Assets/Art/Characters/Nox/Nox_Idle_4f.png");
            Sprite[] noxMove = LoadOrderedSprites("Assets/Art/Characters/Nox/Nox_SlideDash_5f.png");
            Sprite[] noxJump = LoadOrderedSprites("Assets/Art/Characters/Nox/Nox_BounceJump_5f.png");
            Sprite[] noxIgnite = LoadOrderedSprites("Assets/Art/Characters/Nox/Nox_Ignite_5f.png");

            GameObject vfxBloom = CreateVfxPrefab("VFX_BloomBurst", "Assets/Art/VFX/VFX_CoolSparkles.png", new Color(0.85f, 0.98f, 1f, 0.95f), 0.5f, 0.35f, 1.3f);
            GameObject vfxInk = CreateVfxPrefab("VFX_InkBurst", "Assets/Art/VFX/VFX_InkSplash.png", Color.white, 0.45f, 0.45f, 1.35f);
            GameObject vfxMagic = CreateVfxPrefab("VFX_MagicBurst", "Assets/Art/VFX/VFX_MagicBurst.png", Color.white, 0.45f, 0.4f, 1.45f);
            GameObject vfxGlowOrb = CreateVfxPrefab("VFX_WarmGlowOrb", "Assets/Art/VFX/VFX_WarmGlowOrb.png", Color.white, 0.6f, 0.45f, 1.4f);

            GameObject lumaPrefab = CreateLumaPrefab(lumaIdle, lumaMove, lumaJump, lumaBloom, vfxBloom);
            GameObject noxPrefab = CreateNoxPrefab(noxIdle, noxMove, noxJump, noxIgnite, vfxInk, vfxMagic);
            GameObject floraBridgePrefab = CreateFloraBridgePrefab(vfxBloom);
            GameObject woodenBarrierPrefab = CreateObstaclePrefab("WoodenBarrier", DestructibleObstacle.ObstacleKind.WoodenBarrier,
                "Assets/Art/Props/Prop_WoodenBarrier_Intact.png", "Assets/Art/Props/Prop_WoodenBarrier_Burning.png", false, vfxInk, vfxMagic);
            GameObject darkBramblesPrefab = CreateObstaclePrefab("DarkBrambles", DestructibleObstacle.ObstacleKind.DarkBrambles,
                "Assets/Art/Props/Hazard_DarkBrambles.png", null, true, vfxInk, vfxMagic);
            GameObject lanternPrefab = CreateLanternPrefab(vfxGlowOrb);
            GameObject deepWaterPrefab = CreateHazardPrefab("DeepWaterPool", HazardZone.HazardType.DeepWater,
                "Assets/Art/Props/Hazard_DeepWaterPool.png", false, true, new Vector2(3.8f, 1.45f), new Color(1f, 1f, 1f, 0.94f));
            GameObject moonbeamPrefab = CreateHazardPrefab("SoftMoonbeam", HazardZone.HazardType.Moonbeam,
                "Assets/Art/Props/Hazard_SoftMoonbeam.png", false, true, new Vector2(1.25f, 3.3f), new Color(1f, 1f, 1f, 0.90f));

            Material tetherMat = CreateTetherMaterial();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- CAMERA & GLOBAL LIGHT ---
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.2f;
            cam.backgroundColor = new Color(0.84f, 0.89f, 0.95f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(2.8f, 2.2f, -10f);

            CameraFollow2D camFollow = camGo.AddComponent<CameraFollow2D>();
            SetField(camFollow, "followOffset", new Vector3(0f, 1.55f, -10f));
            SetField(camFollow, "useBounds", true);
            SetField(camFollow, "minBounds", new Vector2(2.8f, 2.2f));
            SetField(camFollow, "maxBounds", new Vector2(33.5f, 5.4f));

            GameObject globalLightGo = new GameObject("Global Light 2D");
            Light2D globalLight = globalLightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.93f, 0.96f, 1.0f, 1f);
            globalLight.intensity = 0.95f;

            // --- PARALLAX BACKGROUNDS ---
            CreateParallaxHierarchy(camGo.transform);

            // --- MANAGERS ---
            GameObject managersGo = new GameObject("--- MANAGERS ---");
            managersGo.AddComponent<GameInput>();
            GameManager gameManager = managersGo.AddComponent<GameManager>();
            CharacterSwitcher switcher = managersGo.AddComponent<CharacterSwitcher>();

            GameObject tetherGo = new GameObject("ResonantTether");
            tetherGo.transform.SetParent(managersGo.transform);
            LineRenderer lr = tetherGo.AddComponent<LineRenderer>();
            lr.startWidth = 0.34f;
            lr.endWidth = 0.34f;
            lr.sortingOrder = 5;
            lr.sharedMaterial = tetherMat;
            TetherController tether = tetherGo.AddComponent<TetherController>();

            GameObject spawnAnchor = new GameObject("InitialSpawnPoint");
            spawnAnchor.transform.position = new Vector3(-2.4f, 0.8f, 0f);

            // --- CHARACTERS ---
            GameObject lumaGo = (GameObject)PrefabUtility.InstantiatePrefab(lumaPrefab);
            lumaGo.transform.position = new Vector3(-1.8f, 0.85f, 0f);
            LumaController lumaCtrl = lumaGo.GetComponent<LumaController>();

            GameObject noxGo = (GameObject)PrefabUtility.InstantiatePrefab(noxPrefab);
            noxGo.transform.position = new Vector3(-3.5f, 0.15f, 0f);
            NoxController noxCtrl = noxGo.GetComponent<NoxController>();

            SetField(switcher, "luma", lumaCtrl);
            SetField(switcher, "nox", noxCtrl);
            SetField(switcher, "startingCharacter", CharacterType.Luma);

            SetField(gameManager, "characterSwitcher", switcher);
            SetField(gameManager, "initialSpawnPoint", spawnAnchor.transform);

            SetField(tether, "characterSwitcher", switcher);
            SetField(camFollow, "characterSwitcher", switcher);

            // --- HAND-PAINTED 4-ZONE LEVEL 1 ---
            GameObject envRoot = new GameObject("--- ENVIRONMENT (LEVEL 1) ---");
            float groundBodyH = 470f / 128f;          // 3.671875 units below grass line
            float groundHalfH = groundBodyH * 0.5f;   // 1.8359375

            // Zone 1 — Awakening Glade (x = -6.0 .. +8.38, y = 0.0)
            CreateSolidGroundBlock(envRoot.transform, "Ground_Z1_A", new Vector3(-2.0f, 0f, 0f),
                "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
            CreateSolidGroundBlock(envRoot.transform, "Ground_Z1_B", new Vector3(2.0f, 0f, 0f),
                "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
            CreateSolidGroundBlock(envRoot.transform, "Cliff_Z1_Right", new Vector3(7.5f, 0f, 0f),
                "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeRight.png", new Vector2(2.38f, groundBodyH), new Vector2(-0.31f, -groundHalfH));

            // Decorative overhead floating vine island in Zone 1
            CreateFloatingPlatform(envRoot.transform, "Zone1_OverlookVine", new Vector3(-1.4f, 3.1f, 0f),
                "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.45f), new Vector2(0f, -0.22f));

            // Zone 2 — Mirror Lake (x = 8.38 .. 15.12)
            CreateSolidGroundBlock(envRoot.transform, "WaterBasin_Bed", new Vector3(11.75f, -2.25f, 0f),
                "Assets/Art/Environment/Tilesets/Terrain_WaterBed.png", new Vector2(8.0f, 2.2f), new Vector2(0f, -0.1f), -2);
            CreateFloatingPlatform(envRoot.transform, "Zone2_HighVine_Left", new Vector3(10.3f, 2.25f, 0f),
                "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.45f), new Vector2(0f, -0.22f));
            CreateFloatingPlatform(envRoot.transform, "Zone2_HighVine_Right", new Vector3(13.5f, 3.05f, 0f),
                "Assets/Art/Environment/Tilesets/Platform_FloatingVine.png", new Vector2(2.65f, 0.45f), new Vector2(0f, -0.22f));

            // Zone 3 — Lantern Overlook (x = 15.12 .. 25.5, y = 0.0)
            CreateSolidGroundBlock(envRoot.transform, "Cliff_Z3_Left", new Vector3(16.0f, 0f, 0f),
                "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeLeft.png", new Vector2(2.38f, groundBodyH), new Vector2(0.31f, -groundHalfH));
            CreateSolidGroundBlock(envRoot.transform, "Ground_Z3_A", new Vector3(21.5f, 0f, 0f),
                "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));

            // Zone 4 — Ink-Stone Ascent & Moonlit Sanctuary (steps up to y = 2.0)
            CreateFloatingPlatform(envRoot.transform, "Zone4_InkStep_1", new Vector3(26.4f, 0.9f, 0f),
                "Assets/Art/Environment/Tilesets/Platform_InkStone.png", new Vector2(2.75f, 0.45f), new Vector2(0f, -0.22f));
            CreateFloatingPlatform(envRoot.transform, "Zone4_InkStep_2", new Vector3(28.5f, 1.65f, 0f),
                "Assets/Art/Environment/Tilesets/Platform_InkStone.png", new Vector2(2.75f, 0.45f), new Vector2(0f, -0.22f));

            CreateSolidGroundBlock(envRoot.transform, "Cliff_Z4_Left", new Vector3(31.2f, 2.0f, 0f),
                "Assets/Art/Environment/Tilesets/Terrain_CliffEdgeLeft.png", new Vector2(2.38f, groundBodyH), new Vector2(0.31f, -groundHalfH));
            CreateSolidGroundBlock(envRoot.transform, "Ground_Z4_A", new Vector3(36.7f, 2.0f, 0f),
                "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));
            CreateSolidGroundBlock(envRoot.transform, "Ground_Z4_B", new Vector3(40.7f, 2.0f, 0f),
                "Assets/Art/Environment/Tilesets/Terrain_GroundBlock.png", new Vector2(8.0f, groundBodyH), new Vector2(0f, -groundHalfH));

            // Continuous deep bedrock skirt underneath the whole level so no sky/void ever shows below
            for (float bx = -6f; bx <= 44f; bx += 8f)
            {
                GameObject skirtGo = new GameObject($"BedrockSkirt_{bx:0}");
                skirtGo.transform.SetParent(envRoot.transform, false);
                skirtGo.transform.position = new Vector3(bx, -4.2f, 0f);
                SpriteRenderer skirtSr = skirtGo.AddComponent<SpriteRenderer>();
                skirtSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Environment/Tilesets/Terrain_WaterBed.png");
                skirtSr.color = new Color(0.65f, 0.70f, 0.82f, 1f);
                skirtSr.sortingOrder = -3;
            }

            // World Safety Boundaries & Fall Catch Trigger
            CreateInvisibleBox(envRoot.transform, "WorldWall_Left", new Vector3(-6.2f, 4f, 0f), new Vector2(0.8f, 18f));
            CreateInvisibleBox(envRoot.transform, "WorldWall_Right", new Vector3(42.0f, 4f, 0f), new Vector2(0.8f, 18f));
            GameObject fallCatch = new GameObject("FallRespawnBoundary");
            fallCatch.transform.SetParent(envRoot.transform, false);
            fallCatch.transform.position = new Vector3(18f, -5.5f, 0f);
            BoxCollider2D fallCol = fallCatch.AddComponent<BoxCollider2D>();
            fallCol.isTrigger = true;
            fallCol.size = new Vector2(72f, 2f);
            fallCatch.AddComponent<FallRespawnBoundary>();

            // --- INTERACTABLES & HAZARDS ---
            GameObject interactRoot = new GameObject("--- INTERACTABLES & HAZARDS ---");

            // Zone 1: Wooden Barrier (Nox Ignite / Dash)
            GameObject barrier = (GameObject)PrefabUtility.InstantiatePrefab(woodenBarrierPrefab, interactRoot.transform);
            barrier.transform.position = new Vector3(4.6f, -0.02f, 0f);

            // Zone 2: Mirror Lake Water + Flora Bridge
            GameObject water = (GameObject)PrefabUtility.InstantiatePrefab(deepWaterPrefab, interactRoot.transform);
            water.transform.position = new Vector3(11.75f, -1.15f, 0f);
            water.transform.localScale = new Vector3(1.85f, 1.0f, 1f);

            GameObject flora1 = (GameObject)PrefabUtility.InstantiatePrefab(floraBridgePrefab, interactRoot.transform);
            flora1.transform.position = new Vector3(7.85f, -0.02f, 0f);
            FloraBridge fb = flora1.GetComponent<FloraBridge>();
            SetField(fb, "bridgeOffset", new Vector3(3.9f, 0.25f, 0f));
            SetField(fb, "bridgeTargetScale", new Vector3(2.05f, 1.15f, 1f));

            // Zone 3: Checkpoint Lantern + Dark Brambles
            GameObject lanternMid = (GameObject)PrefabUtility.InstantiatePrefab(lanternPrefab, interactRoot.transform);
            lanternMid.transform.position = new Vector3(19.0f, -0.02f, 0f);

            GameObject brambles = (GameObject)PrefabUtility.InstantiatePrefab(darkBramblesPrefab, interactRoot.transform);
            brambles.transform.position = new Vector3(23.5f, -0.02f, 0f);

            // Zone 4: Soft Moonbeam (Nox waits safely, Luma glides through) -> Goal Lantern
            GameObject moonbeam = (GameObject)PrefabUtility.InstantiatePrefab(moonbeamPrefab, interactRoot.transform);
            moonbeam.transform.position = new Vector3(33.6f, 1.98f, 0f);

            GameObject lanternGoal = (GameObject)PrefabUtility.InstantiatePrefab(lanternPrefab, interactRoot.transform);
            lanternGoal.name = "GoalLantern";
            lanternGoal.transform.position = new Vector3(38.0f, 1.98f, 0f);
            SetField(lanternGoal.GetComponent<LanternCheckpoint>(), "isLevelGoal", true);

            // --- HUD & EVENT SYSTEM ---
            CreateHudCanvas(switcher, tether);
            CreateEventSystem();

            EditorSceneManager.SaveScene(scene, Level1ScenePath);
            AddSceneToBuildSettings(Level1ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Matchstick & Ink] Hand-painted Level 1 Tutorial scene built successfully at " + Level1ScenePath);
        }

        private static GameObject CreateLumaPrefab(Sprite[] idle, Sprite[] move, Sprite[] jump, Sprite[] bloom, GameObject vfxBloom)
        {
            GameObject go = new GameObject("Luma");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 6;
            if (idle.Length > 0) sr.sprite = idle[0];
            else if (move.Length > 0) sr.sprite = move[0];

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 2.0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CapsuleCollider2D col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.75f, 1.15f);
            col.offset = new Vector2(0f, -0.02f);

            SpriteSheetAnimator anim = go.AddComponent<SpriteSheetAnimator>();
            anim.SetFrames(idle, move, jump, bloom);

            LumaController ctrl = go.AddComponent<LumaController>();
            SetField(ctrl, "bloomVfxPrefab", vfxBloom);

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

        private static GameObject CreateNoxPrefab(Sprite[] idle, Sprite[] move, Sprite[] jump, Sprite[] ignite, GameObject vfxInk, GameObject vfxMagic)
        {
            GameObject go = new GameObject("Nox");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 6;
            if (idle.Length > 0) sr.sprite = idle[0];
            else if (move.Length > 0) sr.sprite = move[0];

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 2.8f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.88f, 0.85f);
            col.offset = new Vector2(0f, 0.42f);

            SpriteSheetAnimator anim = go.AddComponent<SpriteSheetAnimator>();
            anim.SetFrames(idle, move, jump, ignite);

            NoxController ctrl = go.AddComponent<NoxController>();
            SetField(ctrl, "groundCheckOffset", new Vector2(0f, -0.05f));
            SetField(ctrl, "inkSplashVfxPrefab", vfxInk);
            SetField(ctrl, "igniteVfxPrefab", vfxMagic);

            string path = $"{PrefabsRoot}/Nox.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateFloraBridgePrefab(GameObject vfxBloom)
        {
            GameObject go = new GameObject("FloraBridge");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 3;

            Sprite sprout = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/Prop_FloraSprout.png");
            Sprite bridge = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/Prop_VineBridge.png");
            sr.sprite = sprout;

            BoxCollider2D solidCol = go.AddComponent<BoxCollider2D>();
            solidCol.size = new Vector2(3.3f, 0.38f);
            solidCol.offset = new Vector2(0f, -0.22f);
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
            SetField(fb, "bridgeTargetScale", new Vector3(2.05f, 1.15f, 1f));
            SetField(fb, "bloomVfxPrefab", vfxBloom);

            string path = $"{PrefabsRoot}/FloraBridge.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateObstaclePrefab(string name, DestructibleObstacle.ObstacleKind kind,
            string intactPath, string burningPath, bool hurtsLuma, GameObject vfxInk, GameObject vfxMagic)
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
                col.size = new Vector2(1.4f, 1.25f);
                col.offset = new Vector2(0f, 0.625f);
            }
            else
            {
                col.size = new Vector2(1.9f, 1.25f);
                col.offset = new Vector2(0f, 0.625f);
            }

            DestructibleObstacle obs = go.AddComponent<DestructibleObstacle>();
            SetField(obs, "obstacleKind", kind);
            SetField(obs, "intactSprite", intact);
            SetField(obs, "burningSprite", burning);
            SetField(obs, "solidCollider", col);
            SetField(obs, "damagesLumaOnTouch", hurtsLuma);
            SetField(obs, "inkSplashVfxPrefab", vfxInk);
            SetField(obs, "magicBurstVfxPrefab", vfxMagic);

            string path = $"{PrefabsRoot}/{name}.prefab";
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
            string spritePath, bool hurtsLuma, bool hurtsNox, Vector2 boxSize, Color tint)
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

            HazardZone hz = go.AddComponent<HazardZone>();
            hz.Configure(type, hurtsLuma, hurtsNox, 1);

            string path = $"{PrefabsRoot}/{name}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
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

        private static GameObject CreateParallaxHierarchy(Transform camTransform)
        {
            GameObject root = new GameObject("--- PARALLAX BACKGROUNDS ---");
            ParallaxBackground pb = root.AddComponent<ParallaxBackground>();

            ParallaxBackground.ParallaxLayer l1 = CreateParallaxLayer(root.transform, "BG_Layer1_FarMountains",
                "Assets/Art/Environment/Backgrounds/BG_Layer1_FarMountains.png", -30, new Vector2(0.88f, 0.35f), new Vector3(14f, 2.6f, 0f), 1.35f);
            ParallaxBackground.ParallaxLayer l2 = CreateParallaxLayer(root.transform, "BG_Layer2_MidForest",
                "Assets/Art/Environment/Backgrounds/BG_Layer2_MidForest.png", -20, new Vector2(0.62f, 0.22f), new Vector3(14f, 3.2f, 0f), 1.30f);
            ParallaxBackground.ParallaxLayer l3 = CreateParallaxLayer(root.transform, "BG_Layer3_ForegroundVines",
                "Assets/Art/Environment/Backgrounds/BG_Layer3_ForegroundVines.png", -12, new Vector2(0.40f, 0.12f), new Vector3(14f, 1.5f, 0f), 1.30f);

            SetField(pb, "cameraTransform", camTransform);
            SetField(pb, "layers", new[] { l1, l2, l3 });
            return root;
        }

        private static ParallaxBackground.ParallaxLayer CreateParallaxLayer(Transform parent, string name, string spritePath, int sortingOrder,
            Vector2 multiplier, Vector3 pos, float uniformScale)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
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
            sr.sortingOrder = 1;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = colSize;
            col.offset = colOffset;
        }

        private static void CreateInvisibleBox(Transform parent, string name, Vector3 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void CreateHudCanvas(CharacterSwitcher switcher, TetherController tether)
        {
            GameObject canvasGo = new GameObject("--- HUD CANVAS ---");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            UIManager ui = canvasGo.AddComponent<UIManager>();
            SetField(ui, "characterSwitcher", switcher);
            SetField(ui, "tetherController", tether);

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
            SetField(ui, "tetherFillImage", fillImg);

            GameObject hintBgGo = new GameObject("ControlsHintBg");
            hintBgGo.transform.SetParent(canvasGo.transform, false);
            RectTransform hintBgRt = hintBgGo.AddComponent<RectTransform>();
            hintBgRt.anchorMin = hintBgRt.anchorMax = new Vector2(0.5f, 1f);
            hintBgRt.pivot = new Vector2(0.5f, 1f);
            hintBgRt.anchoredPosition = new Vector2(0f, -104f);
            hintBgRt.sizeDelta = new Vector2(780f, 38f);
            Image hintBgImg = hintBgGo.AddComponent<Image>();
            hintBgImg.color = new Color(0.14f, 0.18f, 0.28f, 0.72f);

            GameObject hintGo = new GameObject("ControlsHintText");
            hintGo.transform.SetParent(hintBgGo.transform, false);
            RectTransform hintRt = hintGo.AddComponent<RectTransform>();
            hintRt.anchorMin = Vector2.zero;
            hintRt.anchorMax = Vector2.one;
            hintRt.offsetMin = hintRt.offsetMax = Vector2.zero;
            Text hintTxt = CreateUiText(hintGo, uiFont, "", 20, TextAnchor.MiddleCenter, new Color(0.94f, 0.96f, 1f, 1f));
            SetField(ui, "statusHintText", hintTxt);

            Button mobToggle = CreateSimpleTextButton(canvasGo.transform, uiFont, "ToggleMobileBtn", "Mobil Kontroller", new Vector2(1f, 1f), new Vector2(-130f, -48f), new Vector2(200f, 48f));
            SetField(ui, "toggleMobileButton", mobToggle);

            GameObject mobileRoot = CreateMobileControlsPanel(canvasGo.transform, uiFont);
            SetField(ui, "mobileControlsRoot", mobileRoot);

            GameObject bannerGo = new GameObject("LevelCompleteBanner");
            bannerGo.transform.SetParent(canvasGo.transform, false);
            RectTransform banRt = bannerGo.AddComponent<RectTransform>();
            banRt.anchorMin = banRt.anchorMax = new Vector2(0.5f, 0.5f);
            banRt.sizeDelta = new Vector2(680f, 140f);
            Image banBg = bannerGo.AddComponent<Image>();
            banBg.color = new Color(0.12f, 0.16f, 0.25f, 0.90f);
            GameObject banTxtGo = new GameObject("BannerText");
            banTxtGo.transform.SetParent(bannerGo.transform, false);
            RectTransform btRt = banTxtGo.AddComponent<RectTransform>();
            btRt.anchorMin = Vector2.zero;
            btRt.anchorMax = Vector2.one;
            btRt.offsetMin = btRt.offsetMax = Vector2.zero;
            CreateUiText(banTxtGo, uiFont, "BOLUM 1 TAMAMLANDI!\nKibrit ve Murekkep Birlikte Parliyor", 32, TextAnchor.MiddleCenter, new Color(0.98f, 0.90f, 0.62f, 1f));
            SetField(ui, "levelCompleteBanner", bannerGo);
        }

        private static Text CreateUiText(GameObject go, Font font, string content, int size, TextAnchor align, Color color)
        {
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.raycastTarget = false;
            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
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

        private static Button CreateSimpleTextButton(Transform parent, Font font, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size)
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
            CreateUiText(tGo, font, label, 20, TextAnchor.MiddleCenter, Color.white);
            return btn;
        }

        private static GameObject CreateMobileControlsPanel(Transform parent, Font font)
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

            return panel;
        }

        private static void CreateTouchActionBtn(Transform parent, Font font, string name, string label, Sprite sp, Vector2 pos, Vector2 size,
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
                Text txt = go.transform.GetChild(0).gameObject.AddComponent<Text>();
                txt.font = font;
                txt.text = label;
                txt.fontSize = 18;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = new Color(0.18f, 0.22f, 0.34f, 1f);
                txt.raycastTarget = false;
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
