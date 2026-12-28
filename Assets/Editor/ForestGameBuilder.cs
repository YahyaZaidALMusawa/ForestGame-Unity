using System.Collections.Generic;
using ForestGame.Combat;
using ForestGame.Enemies;
using ForestGame.Items;
using ForestGame.Managers;
using ForestGame.Player;
using ForestGame.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ForestGame.Editor
{
    public static class ForestGameBuilder
    {
        private const string ScenePath = "Assets/Scenes/ForestGame.unity";
        private const string MaterialsFolder = "Assets/Materials";
        private const string TexturesFolder = "Assets/Textures";

        private static Dictionary<string, Material> _matCache;
        private static Dictionary<string, Texture2D> _texCache;
        private static Font _cachedFont;

        [MenuItem("Tools/Build Forest Game")]
        public static void BuildForestGame()
        {
            _matCache = new Dictionary<string, Material>();
            _texCache = new Dictionary<string, Texture2D>();
            _cachedFont = ResolveDefaultFont();

            EnsureFolder("Assets/Scenes");
            EnsureFolder(MaterialsFolder);
            EnsureFolder(TexturesFolder);
            EnsureTagExists("Enemy");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Lighting & Camera
            Light dirLight = CreateDirectionalLight();
            Camera mainCam = CreateMainCamera();
            EnsureEventSystem();

            // 2. Stages Configuration (1 Connected Forest, Z = 0..445)
            List<StageData> stages = CreateStageConfigs();

            // 3. Environment (Connected 4-stage Forest with procedural textures, layered trees, torches)
            GameObject envRoot = new GameObject("ForestEnvironment");
            BuildConnectedForest(envRoot.transform, stages, out GameObject[] barriers);

            // 4. Aid Items & Breakable Crates (with glowing halos & wood plank textures)
            GameObject itemsRoot = new GameObject("AidItemsAndCrates");
            PopulateAidItemsAndCrates(itemsRoot.transform);

            // 5. Articulated Stylized Player Character
            GameObject playerObj = CreatePlayer(stages[0].playerSpawnPoint);
            ThirdPersonCamera camScript = mainCam.GetComponent<ThirdPersonCamera>();
            camScript.target = playerObj.transform;

            // 6. Articulated Enemies & 4 Stage Bosses
            GameObject enemiesRoot = new GameObject("EnemiesAndBosses");
            PopulateEnemiesAndBosses(enemiesRoot.transform);

            // 7. Polished UI Canvas (Main Menu + Vignette + HUD + Boss Bar + Win/GameOver)
            GameHUD hud = CreateHUDCanvas();

            // 8. Managers & Ambient Particles
            GameObject managersObj = new GameObject("GameManagers");
            ForestAtmosphereController atmo = managersObj.AddComponent<ForestAtmosphereController>();
            atmo.directionalLight = dirLight;
            atmo.targetCamera = mainCam;

            AmbientForestVfx ambient = managersObj.AddComponent<AmbientForestVfx>();
            ambient.followTarget = playerObj.transform;

            GameManager gm = managersObj.AddComponent<GameManager>();
            gm.playerController = playerObj.GetComponent<PlayerController>();
            gm.playerStats = playerObj.GetComponent<PlayerStats>();
            gm.playerCombat = playerObj.GetComponent<PlayerCombat>();
            gm.atmosphereController = atmo;
            gm.ambientVfx = ambient;
            gm.gameHUD = hud;
            gm.stages = stages;
            gm.stageBarriers = barriers;

            atmo.ApplyStageAtmosphere(stages[0], true);
            ambient.SetStage(1);

            // 9. Save Scene & Register in Build Settings
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.Refresh();

            Selection.activeGameObject = playerObj;
            Debug.Log("[ForestGameBuilder] Upgraded 3D Forest Game built and saved to " + ScenePath);
            EditorUtility.DisplayDialog(
                "Forest Game Built (Polished Edition)",
                "The 4-stage 3D Forest Game with articulated models, procedural textures, VFX, and polished UI has been saved to:\n" + ScenePath + "\n\nPress Play (▶) to start!",
                "OK"
            );
        }

        private static List<StageData> CreateStageConfigs()
        {
            return new List<StageData>
            {
                new StageData
                {
                    stageNumber = 1,
                    stageTitle = "Stage 1: Sunlit Morning Outskirts",
                    startZ = 0f,
                    endZ = 102f,
                    playerSpawnPoint = new Vector3(0f, 1.1f, 6f),
                    bossArenaCenter = new Vector3(0f, 0f, 84f),
                    fogColor = new Color(0.60f, 0.78f, 0.64f),
                    fogDensity = 0.0065f,
                    ambientLight = new Color(0.52f, 0.58f, 0.48f),
                    directionalLightColor = new Color(1.0f, 0.94f, 0.78f),
                    directionalLightIntensity = 1.25f,
                    skyBackgroundColor = new Color(0.46f, 0.74f, 0.88f),
                    maxHealthBonus = 35f,
                    attackDamageBonus = 8f,
                    defenseReductionBonus = 0.08f
                },
                new StageData
                {
                    stageNumber = 2,
                    stageTitle = "Stage 2: Amber Sunset Woods",
                    startZ = 108f,
                    endZ = 212f,
                    playerSpawnPoint = new Vector3(0f, 1.1f, 114f),
                    bossArenaCenter = new Vector3(0f, 0f, 194f),
                    fogColor = new Color(0.56f, 0.38f, 0.25f),
                    fogDensity = 0.012f,
                    ambientLight = new Color(0.42f, 0.32f, 0.24f),
                    directionalLightColor = new Color(1.0f, 0.64f, 0.34f),
                    directionalLightIntensity = 1.0f,
                    skyBackgroundColor = new Color(0.48f, 0.30f, 0.24f),
                    maxHealthBonus = 45f,
                    attackDamageBonus = 10f,
                    defenseReductionBonus = 0.09f
                },
                new StageData
                {
                    stageNumber = 3,
                    stageTitle = "Stage 3: Indigo Twilight Grove",
                    startZ = 218f,
                    endZ = 322f,
                    playerSpawnPoint = new Vector3(0f, 1.1f, 224f),
                    bossArenaCenter = new Vector3(0f, 0f, 304f),
                    fogColor = new Color(0.16f, 0.14f, 0.30f),
                    fogDensity = 0.019f,
                    ambientLight = new Color(0.22f, 0.20f, 0.36f),
                    directionalLightColor = new Color(0.58f, 0.52f, 0.92f),
                    directionalLightIntensity = 0.68f,
                    skyBackgroundColor = new Color(0.12f, 0.11f, 0.26f),
                    maxHealthBonus = 55f,
                    attackDamageBonus = 14f,
                    defenseReductionBonus = 0.10f
                },
                new StageData
                {
                    stageNumber = 4,
                    stageTitle = "Stage 4: Crimson Abyssal Heart",
                    startZ = 328f,
                    endZ = 444f,
                    playerSpawnPoint = new Vector3(0f, 1.1f, 334f),
                    bossArenaCenter = new Vector3(0f, 0f, 418f),
                    fogColor = new Color(0.13f, 0.04f, 0.08f),
                    fogDensity = 0.026f,
                    ambientLight = new Color(0.16f, 0.08f, 0.12f),
                    directionalLightColor = new Color(0.62f, 0.20f, 0.28f),
                    directionalLightIntensity = 0.42f,
                    skyBackgroundColor = new Color(0.07f, 0.02f, 0.05f),
                    maxHealthBonus = 0f,
                    attackDamageBonus = 0f,
                    defenseReductionBonus = 0f
                }
            };
        }

        private static void BuildConnectedForest(Transform parent, List<StageData> stages, out GameObject[] barriers)
        {
            barriers = new GameObject[3];

            Color[] groundBase = new Color[]
            {
                new Color(0.22f, 0.48f, 0.18f),
                new Color(0.25f, 0.36f, 0.16f),
                new Color(0.13f, 0.19f, 0.22f),
                new Color(0.11f, 0.08f, 0.10f)
            };

            Color[] groundAccent = new Color[]
            {
                new Color(0.32f, 0.62f, 0.24f),
                new Color(0.38f, 0.44f, 0.18f),
                new Color(0.18f, 0.24f, 0.32f),
                new Color(0.20f, 0.10f, 0.14f)
            };

            Color[] pathColors = new Color[]
            {
                new Color(0.52f, 0.40f, 0.25f),
                new Color(0.44f, 0.32f, 0.20f),
                new Color(0.26f, 0.24f, 0.30f),
                new Color(0.18f, 0.12f, 0.16f)
            };

            Color[] foliageColors = new Color[]
            {
                new Color(0.16f, 0.56f, 0.20f),
                new Color(0.42f, 0.44f, 0.14f),
                new Color(0.14f, 0.20f, 0.34f),
                new Color(0.26f, 0.07f, 0.12f)
            };

            Color[] trunkColors = new Color[]
            {
                new Color(0.42f, 0.27f, 0.14f),
                new Color(0.34f, 0.22f, 0.12f),
                new Color(0.22f, 0.16f, 0.18f),
                new Color(0.14f, 0.09f, 0.10f)
            };

            float[] sectionStarts = { -5f, 102f, 212f, 322f };
            float[] sectionEnds = { 102f, 212f, 322f, 450f };

            Texture2D rockTex = GetOrCreateNoiseTexture("Tex_Rock", new Color(0.36f, 0.38f, 0.42f), new Color(0.50f, 0.52f, 0.56f), 64, 11);
            Texture2D darkRockTex = GetOrCreateNoiseTexture("Tex_DarkRock", new Color(0.14f, 0.12f, 0.18f), new Color(0.25f, 0.20f, 0.28f), 64, 22);
            Material rockMat = GetOrCreateTexturedMaterial("Mat_Rock", Color.white, rockTex, new Vector2(2f, 2f), 0.1f, 0.18f);
            Material darkRockMat = GetOrCreateTexturedMaterial("Mat_DarkRock", Color.white, darkRockTex, new Vector2(2f, 2f), 0.15f, 0.22f);

            Texture2D logTex = GetOrCreateBarkTexture("Tex_Log", new Color(0.34f, 0.20f, 0.10f), new Color(0.22f, 0.12f, 0.06f), 64);
            Material logMat = GetOrCreateTexturedMaterial("Mat_FallenLog", Color.white, logTex, new Vector2(2f, 3f), 0.05f, 0.12f);
            Material barrierMat = GetOrCreateTransparentMaterial("Mat_StageBarrier", new Color(0.2f, 0.85f, 1f, 0.30f), true);

            System.Random rng = new System.Random(2026);

            for (int s = 0; s < 4; s++)
            {
                float zStart = sectionStarts[s];
                float zEnd = sectionEnds[s];
                float length = zEnd - zStart;
                float centerZ = (zStart + zEnd) * 0.5f;

                GameObject stageFolder = new GameObject("Stage_" + (s + 1) + "_Environment");
                stageFolder.transform.SetParent(parent);

                // Textured Forest Ground
                Texture2D grassTex = GetOrCreateNoiseTexture("Tex_Grass_S" + (s + 1), groundBase[s], groundAccent[s], 128, 100 + s);
                Material floorMat = GetOrCreateTexturedMaterial("Mat_Ground_S" + (s + 1), Color.white, grassTex, new Vector2(20f, 34f), 0f, 0.08f);
                CreatePrimitive("Ground_S" + (s + 1), PrimitiveType.Cube, stageFolder.transform,
                    new Vector3(0f, -0.5f, centerZ), new Vector3(68f, 1f, length), floorMat);

                // Textured Dirt / Stone Path
                Texture2D pathTex = GetOrCreateNoiseTexture("Tex_Path_S" + (s + 1), pathColors[s], pathColors[s] * 0.72f, 128, 200 + s);
                Material pMat = GetOrCreateTexturedMaterial("Mat_Path_S" + (s + 1), Color.white, pathTex, new Vector2(2.5f, 3f), 0f, 0.1f);
                int segs = Mathf.CeilToInt(length / 10f);
                for (int p = 0; p < segs; p++)
                {
                    float pz = zStart + p * 10f + 5f;
                    float px = Mathf.Sin(pz * 0.05f) * 1.8f;
                    CreatePrimitive("PathSeg_" + p, PrimitiveType.Cube, stageFolder.transform,
                        new Vector3(px, 0.01f, pz), new Vector3(7.8f, 0.06f, 10.6f), pMat, false);
                }

                // Stage 3 Glowing Indigo Crystals & Point Lights
                if (s == 2)
                {
                    Material crystalMat = GetOrCreateEmissiveMaterial("Mat_Crystal_S3", new Color(0.42f, 0.55f, 1f), 2.0f);
                    for (float gz = zStart + 16f; gz < zEnd - 12f; gz += 22f)
                    {
                        float side = ((int)gz % 44 == 0) ? -6.8f : 6.8f;
                        GameObject cry = CreatePrimitive("TwilightCrystal", PrimitiveType.Cube, stageFolder.transform,
                            new Vector3(side, 1.0f, gz), new Vector3(0.55f, 2.0f, 0.55f), crystalMat);
                        cry.transform.rotation = Quaternion.Euler(10f, 25f, 8f);
                        AddPointLight(cry.transform, new Vector3(0f, 1.2f, 0f), new Color(0.48f, 0.58f, 1f), 2.2f, 14f);
                    }
                }

                // Stage 4 Crimson Torches & Arena Point Lights around Final Boss
                if (s == 3)
                {
                    Material torchWood = GetOrCreateMaterial("Mat_TorchWood", new Color(0.22f, 0.12f, 0.08f), 0f, 0.1f);
                    Material torchFlame = GetOrCreateEmissiveMaterial("Mat_TorchFlame", new Color(1f, 0.22f, 0.12f), 2.6f);

                    for (float gz = zStart + 14f; gz < 395f; gz += 20f)
                    {
                        float side = ((int)gz % 40 == 0) ? -6.5f : 6.5f;
                        CreateTorch(stageFolder.transform, new Vector3(side, 0f, gz), torchWood, torchFlame, new Color(1f, 0.30f, 0.15f), 2.5f, 15f);
                    }

                    // 6 Dramatic Torches ringing the Final Boss Arena (center Z = 418)
                    Vector3 bossCenter4 = stages[3].bossArenaCenter;
                    for (int k = 0; k < 6; k++)
                    {
                        float ang = k * Mathf.PI * 2f / 6f;
                        Vector3 tPos = bossCenter4 + new Vector3(Mathf.Cos(ang) * 14f, 0f, Mathf.Sin(ang) * 14f);
                        CreateTorch(stageFolder.transform, tPos, torchWood, torchFlame, new Color(1f, 0.18f, 0.22f), 3.4f, 20f);
                    }
                }

                // Multi-layered Bark-Textured Trees
                Texture2D barkTex = GetOrCreateBarkTexture("Tex_Bark_S" + (s + 1), trunkColors[s], trunkColors[s] * 0.55f, 64);
                Material trunkMat = GetOrCreateTexturedMaterial("Mat_Trunk_S" + (s + 1), Color.white, barkTex, new Vector2(2f, 4f), 0f, 0.1f);
                Material leafMatBase = GetOrCreateMaterial("Mat_LeafBase_S" + (s + 1), foliageColors[s], 0f, 0.14f);
                Material leafMatMid = GetOrCreateMaterial("Mat_LeafMid_S" + (s + 1), foliageColors[s] * 1.18f, 0f, 0.14f);
                Material leafMatTop = GetOrCreateMaterial("Mat_LeafTop_S" + (s + 1), foliageColors[s] * 1.35f, 0f, 0.16f);

                // Border trees
                for (float tz = zStart + 2f; tz < zEnd; tz += 5.5f)
                {
                    float jitter = (float)(rng.NextDouble() * 1.5 - 0.75);
                    CreateLayeredTree(stageFolder.transform, new Vector3(-26.5f + jitter, 0f, tz), 1.15f + (float)rng.NextDouble() * 0.45f, trunkMat, leafMatBase, leafMatMid, leafMatTop);
                    CreateLayeredTree(stageFolder.transform, new Vector3(26.5f - jitter, 0f, tz), 1.15f + (float)rng.NextDouble() * 0.45f, trunkMat, leafMatBase, leafMatMid, leafMatTop);
                }

                // Interior trees (increasing density)
                int interiorTreeCount = 18 + s * 11;
                Vector3 bossCenter = stages[s].bossArenaCenter;
                Vector3 spawnPos = stages[s].playerSpawnPoint;

                for (int t = 0; t < interiorTreeCount; t++)
                {
                    float rx = (float)(rng.NextDouble() * 48.0 - 24.0);
                    float rz = zStart + 6f + (float)(rng.NextDouble() * (length - 14f));

                    if (Mathf.Abs(rx) < 6.4f) continue;
                    if (Vector2.Distance(new Vector2(rx, rz), new Vector2(bossCenter.x, bossCenter.z)) < 14.5f) continue;
                    if (Vector2.Distance(new Vector2(rx, rz), new Vector2(spawnPos.x, spawnPos.z)) < 8f) continue;

                    float scale = 0.92f + s * 0.12f + (float)rng.NextDouble() * 0.5f;
                    CreateLayeredTree(stageFolder.transform, new Vector3(rx, 0f, rz), scale, trunkMat, leafMatBase, leafMatMid, leafMatTop);
                }

                // Textured Rocks
                int rockCount = 11 + s * 6;
                Material activeRockMat = s >= 2 ? darkRockMat : rockMat;
                for (int r = 0; r < rockCount; r++)
                {
                    float rx = (float)(rng.NextDouble() * 46.0 - 23.0);
                    float rz = zStart + 8f + (float)(rng.NextDouble() * (length - 16f));

                    if (Mathf.Abs(rx) < 5.6f) continue;
                    if (Vector2.Distance(new Vector2(rx, rz), new Vector2(bossCenter.x, bossCenter.z)) < 12.5f) continue;

                    Vector3 rScale = new Vector3(1.5f + (float)rng.NextDouble() * 2.2f, 1.0f + (float)rng.NextDouble() * 1.6f, 1.5f + (float)rng.NextDouble() * 2.0f);
                    GameObject rock = CreatePrimitive("Rock_" + r, PrimitiveType.Sphere, stageFolder.transform,
                        new Vector3(rx, rScale.y * 0.35f, rz), rScale, activeRockMat);
                    rock.transform.rotation = Quaternion.Euler((float)rng.NextDouble() * 20f, (float)rng.NextDouble() * 360f, 0f);
                }

                // Fallen Logs
                int logCount = 4 + s * 2;
                for (int l = 0; l < logCount; l++)
                {
                    float side = (l % 2 == 0) ? -1f : 1f;
                    float lx = side * (9.5f + (float)rng.NextDouble() * 9.5f);
                    float lz = zStart + 14f + l * ((length - 28f) / Mathf.Max(1, logCount));
                    if (Vector2.Distance(new Vector2(lx, lz), new Vector2(bossCenter.x, bossCenter.z)) < 11.5f) continue;

                    GameObject log = CreatePrimitive("FallenLog_" + l, PrimitiveType.Cylinder, stageFolder.transform,
                        new Vector3(lx, 0.55f, lz), new Vector3(1.1f, 3.3f, 1.1f), logMat);
                    log.transform.rotation = Quaternion.Euler(90f, (float)rng.NextDouble() * 70f - 35f, 0f);
                }

                if (s < 3)
                {
                    float barrierZ = zEnd - 2f;
                    GameObject barrier = CreatePrimitive("StageBarrier_" + (s + 1), PrimitiveType.Cube, parent,
                        new Vector3(0f, 4f, barrierZ), new Vector3(60f, 8f, 1.2f), barrierMat);
                    barriers[s] = barrier;
                }
            }

            CreateInvisibleWall("Boundary_Left", parent, new Vector3(-29.5f, 6f, 222f), new Vector3(1f, 12f, 460f));
            CreateInvisibleWall("Boundary_Right", parent, new Vector3(29.5f, 6f, 222f), new Vector3(1f, 12f, 460f));
            CreateInvisibleWall("Boundary_Back", parent, new Vector3(0f, 6f, -4f), new Vector3(60f, 12f, 1f));
            CreateInvisibleWall("Boundary_Front", parent, new Vector3(0f, 6f, 446f), new Vector3(60f, 12f, 1f));
        }

        private static void CreateTorch(Transform parent, Vector3 pos, Material woodMat, Material flameMat, Color lightColor, float intensity, float range)
        {
            GameObject torch = new GameObject("Torch");
            torch.transform.SetParent(parent);
            torch.transform.position = pos;

            CreatePrimitive("Pole", PrimitiveType.Cylinder, torch.transform, new Vector3(0f, 1.3f, 0f), new Vector3(0.22f, 1.3f, 0.22f), woodMat);
            CreatePrimitive("Brazier", PrimitiveType.Cylinder, torch.transform, new Vector3(0f, 2.5f, 0f), new Vector3(0.45f, 0.15f, 0.45f), woodMat, false);
            CreatePrimitive("Flame", PrimitiveType.Sphere, torch.transform, new Vector3(0f, 2.85f, 0f), new Vector3(0.42f, 0.62f, 0.42f), flameMat, false);
            AddPointLight(torch.transform, new Vector3(0f, 3.2f, 0f), lightColor, intensity, range);
        }

        private static void AddPointLight(Transform parent, Vector3 localPos, Color color, float intensity, float range)
        {
            GameObject lo = new GameObject("PointLight");
            lo.transform.SetParent(parent, false);
            lo.transform.localPosition = localPos;
            Light l = lo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
        }

        private static void CreateLayeredTree(Transform parent, Vector3 pos, float scale, Material trunkMat, Material leafBase, Material leafMid, Material leafTop)
        {
            GameObject tree = new GameObject("Tree");
            tree.transform.SetParent(parent);
            tree.transform.position = pos;

            // Flared base roots + grooved bark trunk
            CreatePrimitive("RootFlare", PrimitiveType.Cylinder, tree.transform,
                new Vector3(0f, 0.45f * scale, 0f), new Vector3(1.3f * scale, 0.45f * scale, 1.3f * scale), trunkMat, false);
            CreatePrimitive("Trunk", PrimitiveType.Cylinder, tree.transform,
                new Vector3(0f, 2.3f * scale, 0f), new Vector3(0.85f * scale, 2.3f * scale, 0.85f * scale), trunkMat, true);

            // 3-tier multi-shaded stylized foliage canopy
            CreatePrimitive("Canopy_Tier1", PrimitiveType.Sphere, tree.transform,
                new Vector3(0f, 4.5f * scale, 0f), new Vector3(4.2f * scale, 2.4f * scale, 4.2f * scale), leafBase, false);
            CreatePrimitive("Canopy_Tier2", PrimitiveType.Sphere, tree.transform,
                new Vector3(0.25f * scale, 6.0f * scale, -0.2f * scale), new Vector3(3.2f * scale, 2.1f * scale, 3.2f * scale), leafMid, false);
            CreatePrimitive("Canopy_Tier3", PrimitiveType.Sphere, tree.transform,
                new Vector3(-0.15f * scale, 7.3f * scale, 0.15f * scale), new Vector3(2.1f * scale, 1.8f * scale, 2.1f * scale), leafTop, false);
        }

        private static void PopulateAidItemsAndCrates(Transform parent)
        {
            // Stage 1
            CreatePickup(parent, AidItemType.Apple, new Vector3(-11f, 0.9f, 18f));
            CreatePickup(parent, AidItemType.Shield, new Vector3(13f, 0.9f, 26f));
            CreateCrateWithHiddenItem(parent, new Vector3(-15f, 0.7f, 34f), AidItemType.StrengthPotion);
            CreateCrateWithHiddenItem(parent, new Vector3(15f, 0.7f, 46f), AidItemType.SmokeBomb);
            CreatePickup(parent, AidItemType.FlightTool, new Vector3(-17f, 0.9f, 64f));
            CreatePickup(parent, AidItemType.Apple, new Vector3(10f, 0.9f, 70f));

            // Stage 2
            CreatePickup(parent, AidItemType.Apple, new Vector3(-12f, 0.9f, 126f));
            CreateCrateWithHiddenItem(parent, new Vector3(14f, 0.7f, 136f), AidItemType.Shield);
            CreatePickup(parent, AidItemType.StrengthPotion, new Vector3(-16f, 0.9f, 152f));
            CreateCrateWithHiddenItem(parent, new Vector3(16f, 0.7f, 166f), AidItemType.FlightTool);
            CreatePickup(parent, AidItemType.SmokeBomb, new Vector3(-13f, 0.9f, 178f));
            CreatePickup(parent, AidItemType.Apple, new Vector3(11f, 0.9f, 182f));

            // Stage 3
            CreatePickup(parent, AidItemType.Apple, new Vector3(12f, 0.9f, 236f));
            CreateCrateWithHiddenItem(parent, new Vector3(-15f, 0.7f, 248f), AidItemType.SmokeBomb);
            CreatePickup(parent, AidItemType.Shield, new Vector3(16f, 0.9f, 262f));
            CreateCrateWithHiddenItem(parent, new Vector3(-17f, 0.7f, 276f), AidItemType.StrengthPotion);
            CreatePickup(parent, AidItemType.FlightTool, new Vector3(14f, 0.9f, 288f));
            CreatePickup(parent, AidItemType.Apple, new Vector3(-10f, 0.9f, 292f));

            // Stage 4
            CreatePickup(parent, AidItemType.Apple, new Vector3(-12f, 0.9f, 346f));
            CreateCrateWithHiddenItem(parent, new Vector3(14f, 0.7f, 356f), AidItemType.Shield);
            CreateCrateWithHiddenItem(parent, new Vector3(-16f, 0.7f, 368f), AidItemType.StrengthPotion);
            CreatePickup(parent, AidItemType.SmokeBomb, new Vector3(16f, 0.9f, 380f));
            CreatePickup(parent, AidItemType.FlightTool, new Vector3(-15f, 0.9f, 394f));
            CreatePickup(parent, AidItemType.Apple, new Vector3(11f, 0.9f, 400f));
            CreateCrateWithHiddenItem(parent, new Vector3(-11f, 0.7f, 404f), AidItemType.Apple);
        }

        private static PickupItem CreatePickup(Transform parent, AidItemType type, Vector3 pos, bool hiddenInCrate = false)
        {
            GameObject go = new GameObject("Pickup_" + type);
            go.transform.SetParent(parent);
            go.transform.position = pos;

            SphereCollider col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.2f;

            Color colColor = AidItemData.GetColor(type);
            Material mat = GetOrCreateEmissiveMaterial("Mat_Item_" + type, colColor, 1.1f);
            Material haloMat = GetOrCreateTransparentMaterial("Mat_ItemHalo_" + type, new Color(colColor.r, colColor.g, colColor.b, 0.35f), true);

            GameObject halo = CreatePrimitive("HaloRing", PrimitiveType.Cylinder, go.transform, new Vector3(0f, -0.55f, 0f), new Vector3(1.5f, 0.04f, 1.5f), haloMat, false);

            switch (type)
            {
                case AidItemType.Apple:
                    CreatePrimitive("Body", PrimitiveType.Sphere, go.transform, Vector3.zero, new Vector3(0.68f, 0.65f, 0.68f), mat, false);
                    Material leafMat = GetOrCreateMaterial("Mat_AppleLeaf", new Color(0.2f, 0.88f, 0.22f), 0f, 0.25f);
                    CreatePrimitive("Leaf", PrimitiveType.Cube, go.transform, new Vector3(0.06f, 0.42f, 0f), new Vector3(0.22f, 0.22f, 0.08f), leafMat, false)
                        .transform.localRotation = Quaternion.Euler(0f, 0f, -25f);
                    break;

                case AidItemType.Shield:
                    CreatePrimitive("ShieldDisc", PrimitiveType.Cylinder, go.transform, Vector3.zero, new Vector3(0.92f, 0.14f, 0.92f), mat, false)
                        .transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                    Material trimMat = GetOrCreateEmissiveMaterial("Mat_ShieldTrim", Color.white, 1.1f);
                    CreatePrimitive("ShieldCore", PrimitiveType.Sphere, go.transform, Vector3.zero, new Vector3(0.32f, 0.32f, 0.32f), trimMat, false);
                    break;

                case AidItemType.StrengthPotion:
                    CreatePrimitive("Flask", PrimitiveType.Capsule, go.transform, Vector3.zero, new Vector3(0.55f, 0.55f, 0.55f), mat, false);
                    Material corkMat = GetOrCreateMaterial("Mat_Cork", new Color(0.6f, 0.4f, 0.2f), 0f, 0.1f);
                    CreatePrimitive("Neck", PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.48f, 0f), new Vector3(0.22f, 0.18f, 0.22f), corkMat, false);
                    break;

                case AidItemType.SmokeBomb:
                    CreatePrimitive("BombSphere", PrimitiveType.Sphere, go.transform, Vector3.zero, new Vector3(0.68f, 0.68f, 0.68f), mat, false);
                    Material fuseMat = GetOrCreateEmissiveMaterial("Mat_BombFuse", new Color(1f, 0.85f, 0.2f), 1.8f);
                    CreatePrimitive("Fuse", PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.12f, 0.22f, 0.12f), fuseMat, false);
                    break;

                case AidItemType.FlightTool:
                    GameObject wingL = CreatePrimitive("WingL", PrimitiveType.Cube, go.transform, new Vector3(-0.32f, 0.12f, 0f), new Vector3(0.82f, 0.10f, 0.38f), mat, false);
                    wingL.transform.rotation = Quaternion.Euler(0f, 0f, 26f);
                    GameObject wingR = CreatePrimitive("WingR", PrimitiveType.Cube, go.transform, new Vector3(0.32f, 0.12f, 0f), new Vector3(0.82f, 0.10f, 0.38f), mat, false);
                    wingR.transform.rotation = Quaternion.Euler(0f, 0f, -26f);
                    break;
            }

            PickupItem item = go.AddComponent<PickupItem>();
            item.itemType = type;
            item.amount = 1;
            item.startHiddenInsideCrate = hiddenInCrate;
            item.haloVisual = halo.transform;
            return item;
        }

        private static void CreateCrateWithHiddenItem(Transform parent, Vector3 pos, AidItemType hiddenType)
        {
            Texture2D crateTex = GetOrCreateWoodCrateTexture("Tex_Crate", new Color(0.56f, 0.36f, 0.16f), new Color(0.30f, 0.18f, 0.08f), 64);
            Material crateMat = GetOrCreateTexturedMaterial("Mat_Crate", Color.white, crateTex, Vector2.one, 0.05f, 0.15f);
            GameObject crate = CreatePrimitive("Crate_" + hiddenType, PrimitiveType.Cube, parent, pos, new Vector3(1.45f, 1.45f, 1.45f), crateMat, true);

            PickupItem item = CreatePickup(parent, hiddenType, pos + Vector3.up * 0.25f, true);
            BreakableCrate bc = crate.AddComponent<BreakableCrate>();
            bc.maxHealth = 18f;
            bc.hiddenItem = item;
        }

        private static GameObject CreatePlayer(Vector3 spawnPos)
        {
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = spawnPos;

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 2.05f;
            cc.radius = 0.48f;
            cc.center = new Vector3(0f, 1.02f, 0f);

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(player.transform, false);

            Material armorMat = GetOrCreateMaterial("Mat_PlayerArmor", new Color(0.16f, 0.42f, 0.78f), 0.45f, 0.65f);
            Material clothMat = GetOrCreateMaterial("Mat_PlayerCloth", new Color(0.12f, 0.22f, 0.35f), 0.05f, 0.2f);
            Material capeMat = GetOrCreateMaterial("Mat_PlayerCape", new Color(0.72f, 0.14f, 0.18f), 0.05f, 0.2f);
            Material goldMat = GetOrCreateMaterial("Mat_PlayerGold", new Color(0.92f, 0.74f, 0.24f), 0.75f, 0.8f);
            Material skinMat = GetOrCreateMaterial("Mat_PlayerSkin", new Color(0.92f, 0.76f, 0.62f), 0.05f, 0.25f);
            Material visorMat = GetOrCreateEmissiveMaterial("Mat_PlayerVisor", new Color(0.30f, 0.95f, 1f), 1.6f);
            Material bladeMat = GetOrCreateEmissiveMaterial("Mat_PlayerSwordBlade", new Color(0.85f, 0.95f, 1f), 0.65f);
            Material fireBladeMat = GetOrCreateTransparentMaterial("Mat_SwordFlame", new Color(1f, 0.55f, 0.12f, 0.68f), true);
            Material whipMat = GetOrCreateMaterial("Mat_PlayerWhip", new Color(0.82f, 0.58f, 0.18f), 0.15f, 0.35f);

            List<Renderer> bodyRenderers = new List<Renderer>();

            // Torso + Armor Chestplate + Belt + Shoulder Pauldrons
            bodyRenderers.Add(CreatePrimitive("Torso", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.12f, 0f), new Vector3(0.66f, 0.78f, 0.38f), armorMat, false).GetComponent<Renderer>());
            bodyRenderers.Add(CreatePrimitive("ChestTrim", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.20f, 0.18f), new Vector3(0.46f, 0.38f, 0.10f), goldMat, false).GetComponent<Renderer>());
            bodyRenderers.Add(CreatePrimitive("Belt", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 0.78f, 0f), new Vector3(0.70f, 0.14f, 0.42f), goldMat, false).GetComponent<Renderer>());
            bodyRenderers.Add(CreatePrimitive("PauldronL", PrimitiveType.Sphere, visualRoot.transform, new Vector3(-0.44f, 1.44f, 0f), new Vector3(0.36f, 0.28f, 0.36f), goldMat, false).GetComponent<Renderer>());
            bodyRenderers.Add(CreatePrimitive("PauldronR", PrimitiveType.Sphere, visualRoot.transform, new Vector3(0.44f, 1.44f, 0f), new Vector3(0.36f, 0.28f, 0.36f), goldMat, false).GetComponent<Renderer>());

            // Head + Hood/Helmet + Glowing Visor
            bodyRenderers.Add(CreatePrimitive("Head", PrimitiveType.Sphere, visualRoot.transform, new Vector3(0f, 1.78f, 0f), new Vector3(0.48f, 0.50f, 0.48f), skinMat, false).GetComponent<Renderer>());
            bodyRenderers.Add(CreatePrimitive("Hood", PrimitiveType.Sphere, visualRoot.transform, new Vector3(0f, 1.84f, -0.05f), new Vector3(0.54f, 0.52f, 0.54f), armorMat, false).GetComponent<Renderer>());
            bodyRenderers.Add(CreatePrimitive("Visor", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.78f, 0.22f), new Vector3(0.36f, 0.11f, 0.14f), visorMat, false).GetComponent<Renderer>());

            // Flowing Back Cape
            GameObject capePivot = new GameObject("CapePivot");
            capePivot.transform.SetParent(visualRoot.transform, false);
            capePivot.transform.localPosition = new Vector3(0f, 1.45f, -0.22f);
            bodyRenderers.Add(CreatePrimitive("CapeMesh", PrimitiveType.Cube, capePivot.transform, new Vector3(0f, -0.52f, -0.05f), new Vector3(0.62f, 1.05f, 0.06f), capeMat, false).GetComponent<Renderer>());

            // Articulated Legs
            GameObject leftLegPivot = new GameObject("LeftLegPivot");
            leftLegPivot.transform.SetParent(visualRoot.transform, false);
            leftLegPivot.transform.localPosition = new Vector3(-0.18f, 0.72f, 0f);
            bodyRenderers.Add(CreatePrimitive("LegL", PrimitiveType.Capsule, leftLegPivot.transform, new Vector3(0f, -0.32f, 0f), new Vector3(0.24f, 0.34f, 0.24f), clothMat, false).GetComponent<Renderer>());
            bodyRenderers.Add(CreatePrimitive("BootL", PrimitiveType.Cube, leftLegPivot.transform, new Vector3(0f, -0.62f, 0.06f), new Vector3(0.26f, 0.18f, 0.34f), armorMat, false).GetComponent<Renderer>());

            GameObject rightLegPivot = new GameObject("RightLegPivot");
            rightLegPivot.transform.SetParent(visualRoot.transform, false);
            rightLegPivot.transform.localPosition = new Vector3(0.18f, 0.72f, 0f);
            bodyRenderers.Add(CreatePrimitive("LegR", PrimitiveType.Capsule, rightLegPivot.transform, new Vector3(0f, -0.32f, 0f), new Vector3(0.24f, 0.34f, 0.24f), clothMat, false).GetComponent<Renderer>());
            bodyRenderers.Add(CreatePrimitive("BootR", PrimitiveType.Cube, rightLegPivot.transform, new Vector3(0f, -0.62f, 0.06f), new Vector3(0.26f, 0.18f, 0.34f), armorMat, false).GetComponent<Renderer>());

            // Right Arm + Stylized Sword + TrailRenderer + Flame Glow
            GameObject rightArmPivot = new GameObject("RightArmPivot");
            rightArmPivot.transform.SetParent(visualRoot.transform, false);
            rightArmPivot.transform.localPosition = new Vector3(0.46f, 1.38f, 0f);
            bodyRenderers.Add(CreatePrimitive("ArmR", PrimitiveType.Capsule, rightArmPivot.transform, new Vector3(0f, -0.26f, 0f), new Vector3(0.20f, 0.28f, 0.20f), armorMat, false).GetComponent<Renderer>());

            GameObject swordPivot = new GameObject("SwordPivot");
            swordPivot.transform.SetParent(rightArmPivot.transform, false);
            swordPivot.transform.localPosition = new Vector3(0f, -0.48f, 0.14f);
            CreatePrimitive("Hilt", PrimitiveType.Cylinder, swordPivot.transform, new Vector3(0f, 0f, 0.12f), new Vector3(0.08f, 0.16f, 0.08f), goldMat, false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreatePrimitive("Crossguard", PrimitiveType.Cube, swordPivot.transform, new Vector3(0f, 0f, 0.24f), new Vector3(0.36f, 0.08f, 0.08f), goldMat, false);
            CreatePrimitive("SwordBlade", PrimitiveType.Cube, swordPivot.transform, new Vector3(0f, 0f, 0.88f), new Vector3(0.07f, 0.14f, 1.25f), bladeMat, false);

            GameObject swordFlameGlow = CreatePrimitive("SwordFlameGlow", PrimitiveType.Cube, swordPivot.transform, new Vector3(0f, 0f, 0.88f), new Vector3(0.18f, 0.24f, 1.34f), fireBladeMat, false);
            swordFlameGlow.SetActive(false);

            GameObject trailTip = new GameObject("SwordTrailTip");
            trailTip.transform.SetParent(swordPivot.transform, false);
            trailTip.transform.localPosition = new Vector3(0f, 0f, 1.42f);
            TrailRenderer swordTrail = trailTip.AddComponent<TrailRenderer>();
            swordTrail.time = 0.18f;
            swordTrail.startWidth = 0.42f;
            swordTrail.endWidth = 0.02f;
            swordTrail.sharedMaterial = VfxFactory.GetParticleMaterial();
            swordTrail.startColor = new Color(0.70f, 0.95f, 1f, 0.9f);
            swordTrail.endColor = new Color(0.20f, 0.65f, 1f, 0f);
            swordTrail.emitting = false;

            // Left Arm + Whip Handle
            GameObject leftArmPivot = new GameObject("LeftArmPivot");
            leftArmPivot.transform.SetParent(visualRoot.transform, false);
            leftArmPivot.transform.localPosition = new Vector3(-0.46f, 1.38f, 0f);
            bodyRenderers.Add(CreatePrimitive("ArmL", PrimitiveType.Capsule, leftArmPivot.transform, new Vector3(0f, -0.26f, 0f), new Vector3(0.20f, 0.28f, 0.20f), armorMat, false).GetComponent<Renderer>());

            GameObject whipPivot = new GameObject("WhipPivot");
            whipPivot.transform.SetParent(leftArmPivot.transform, false);
            whipPivot.transform.localPosition = new Vector3(0f, -0.48f, 0.12f);
            CreatePrimitive("WhipHandle", PrimitiveType.Cylinder, whipPivot.transform, new Vector3(0f, 0f, 0.20f), new Vector3(0.10f, 0.24f, 0.10f), whipMat, false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Stylized Multi-Feather Luminous Wings
            GameObject wings = new GameObject("WingsVisual");
            wings.transform.SetParent(visualRoot.transform, false);
            wings.transform.localPosition = new Vector3(0f, 1.35f, -0.28f);
            Material wingMat = GetOrCreateTransparentMaterial("Mat_PlayerWings", new Color(0.45f, 0.92f, 1f, 0.78f), true);

            GameObject leftWingPivot = new GameObject("LeftWingPivot");
            leftWingPivot.transform.SetParent(wings.transform, false);
            CreatePrimitive("FeatherL1", PrimitiveType.Cube, leftWingPivot.transform, new Vector3(-0.95f, 0.22f, -0.10f), new Vector3(1.8f, 0.08f, 0.55f), wingMat, false);
            CreatePrimitive("FeatherL2", PrimitiveType.Cube, leftWingPivot.transform, new Vector3(-1.15f, -0.02f, -0.14f), new Vector3(1.4f, 0.07f, 0.42f), wingMat, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
            CreatePrimitive("FeatherL3", PrimitiveType.Cube, leftWingPivot.transform, new Vector3(-0.85f, -0.25f, -0.16f), new Vector3(1.0f, 0.06f, 0.34f), wingMat, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 26f);

            GameObject rightWingPivot = new GameObject("RightWingPivot");
            rightWingPivot.transform.SetParent(wings.transform, false);
            CreatePrimitive("FeatherR1", PrimitiveType.Cube, rightWingPivot.transform, new Vector3(0.95f, 0.22f, -0.10f), new Vector3(1.8f, 0.08f, 0.55f), wingMat, false);
            CreatePrimitive("FeatherR2", PrimitiveType.Cube, rightWingPivot.transform, new Vector3(1.15f, -0.02f, -0.14f), new Vector3(1.4f, 0.07f, 0.42f), wingMat, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
            CreatePrimitive("FeatherR3", PrimitiveType.Cube, rightWingPivot.transform, new Vector3(0.85f, -0.25f, -0.16f), new Vector3(1.0f, 0.06f, 0.34f), wingMat, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -26f);
            wings.SetActive(false);

            // Shield Bubble & Strength Floor Aura
            Material shieldBubbleMat = GetOrCreateTransparentMaterial("Mat_ShieldBubble", new Color(0.2f, 0.78f, 1f, 0.28f), true);
            GameObject shieldVis = CreatePrimitive("ShieldVisual", PrimitiveType.Sphere, player.transform, new Vector3(0f, 1.05f, 0f), new Vector3(2.2f, 2.3f, 2.2f), shieldBubbleMat, false);
            shieldVis.SetActive(false);

            Material auraMat = GetOrCreateTransparentMaterial("Mat_StrengthAura", new Color(1f, 0.55f, 0.1f, 0.40f), true);
            GameObject auraVis = CreatePrimitive("StrengthAuraVisual", PrimitiveType.Cylinder, player.transform, new Vector3(0f, 0.15f, 0f), new Vector3(1.8f, 0.08f, 1.8f), auraMat, false);
            auraVis.SetActive(false);

            PlayerStats stats = player.AddComponent<PlayerStats>();
            stats.shieldVisual = shieldVis;
            stats.strengthAuraVisual = auraVis;
            stats.swordFlameGlow = swordFlameGlow;
            stats.bodyRenderers = bodyRenderers.ToArray();

            PlayerController controller = player.AddComponent<PlayerController>();
            controller.visualRoot = visualRoot.transform;
            controller.leftArmPivot = leftArmPivot.transform;
            controller.rightArmPivot = rightArmPivot.transform;
            controller.leftLegPivot = leftLegPivot.transform;
            controller.rightLegPivot = rightLegPivot.transform;
            controller.capePivot = capePivot.transform;
            controller.wingsVisual = wings;
            controller.leftWingPivot = leftWingPivot.transform;
            controller.rightWingPivot = rightWingPivot.transform;

            PlayerCombat combat = player.AddComponent<PlayerCombat>();
            combat.rightArmPivot = rightArmPivot.transform;
            combat.leftArmPivot = leftArmPivot.transform;
            combat.swordPivot = swordPivot.transform;
            combat.whipPivot = whipPivot.transform;
            combat.swordTrail = swordTrail;

            return player;
        }

        private static void PopulateEnemiesAndBosses(Transform parent)
        {
            // STAGE 1: 2 small minions + Boss 1
            CreateMinion(parent, "Forest Imp 1", 1, new Vector3(-3.5f, 0f, 42f), 55f, 10f, 5.2f, 14f, 1.25f, false, 0.92f, new Color(0.45f, 0.72f, 0.24f), new Color(0.95f, 0.85f, 0.2f));
            CreateMinion(parent, "Forest Imp 2", 1, new Vector3(3.8f, 0f, 58f), 55f, 10f, 5.4f, 14f, 1.20f, false, 0.92f, new Color(0.45f, 0.72f, 0.24f), new Color(0.95f, 0.85f, 0.2f));
            CreateBoss(parent, "Boss 1: Forest Guardian", 1, BossArchetype.Stage1Guardian, new Vector3(0f, 0f, 84f),
                230f, 18f, 5.6f, 18f, 3.3f, 1.15f, 1.70f, new Color(0.24f, 0.60f, 0.22f), new Color(0.95f, 0.50f, 0.15f));

            // STAGE 2: 3 stronger minions + Boss 2
            CreateMinion(parent, "Moss Stalker 1", 2, new Vector3(-4.5f, 0f, 140f), 95f, 16f, 5.8f, 15f, 1.08f, true, 1.08f, new Color(0.72f, 0.44f, 0.18f), new Color(1f, 0.55f, 0.15f));
            CreateMinion(parent, "Moss Stalker 2", 2, new Vector3(4.5f, 0f, 156f), 95f, 16f, 5.8f, 15f, 1.08f, true, 1.08f, new Color(0.72f, 0.44f, 0.18f), new Color(1f, 0.55f, 0.15f));
            CreateMinion(parent, "Moss Stalker 3", 2, new Vector3(0f, 0f, 172f), 105f, 18f, 6.0f, 16f, 1.02f, true, 1.12f, new Color(0.78f, 0.38f, 0.14f), new Color(1f, 0.55f, 0.15f));
            CreateBoss(parent, "Boss 2: Iron Bark Brute", 2, BossArchetype.Stage2IronBrute, new Vector3(0f, 0f, 194f),
                390f, 26f, 5.8f, 20f, 3.8f, 1.05f, 2.05f, new Color(0.50f, 0.32f, 0.16f), new Color(1f, 0.60f, 0.10f));

            // STAGE 3: 4 minions + Boss 3
            CreateMinion(parent, "Shadow Hound 1", 3, new Vector3(-5f, 0f, 246f), 130f, 21f, 6.6f, 16f, 0.95f, true, 1.14f, new Color(0.38f, 0.18f, 0.62f), new Color(0.75f, 0.30f, 1f));
            CreateMinion(parent, "Shadow Hound 2", 3, new Vector3(5f, 0f, 258f), 130f, 21f, 6.6f, 16f, 0.95f, true, 1.14f, new Color(0.38f, 0.18f, 0.62f), new Color(0.75f, 0.30f, 1f));
            CreateMinion(parent, "Shadow Hound 3", 3, new Vector3(-3.5f, 0f, 272f), 135f, 22f, 6.8f, 16f, 0.92f, true, 1.16f, new Color(0.42f, 0.18f, 0.68f), new Color(0.75f, 0.30f, 1f));
            CreateMinion(parent, "Shadow Hound 4", 3, new Vector3(3.5f, 0f, 282f), 135f, 22f, 6.8f, 16f, 0.92f, true, 1.16f, new Color(0.42f, 0.18f, 0.68f), new Color(0.75f, 0.30f, 1f));
            CreateBoss(parent, "Boss 3: Shadow Stalker", 3, BossArchetype.Stage3ShadowStalker, new Vector3(0f, 0f, 304f),
                540f, 24f, 8.6f, 22f, 3.4f, 0.85f, 1.90f, new Color(0.22f, 0.10f, 0.40f), new Color(0.85f, 0.22f, 1f));

            // STAGE 4: 4 Elite minions + Final Overlord
            CreateMinion(parent, "Abyssal Elite 1", 4, new Vector3(-5.5f, 0f, 354f), 175f, 28f, 7.1f, 17f, 0.88f, true, 1.28f, new Color(0.55f, 0.09f, 0.18f), new Color(1f, 0.15f, 0.35f));
            CreateMinion(parent, "Abyssal Elite 2", 4, new Vector3(5.5f, 0f, 366f), 175f, 28f, 7.1f, 17f, 0.88f, true, 1.28f, new Color(0.55f, 0.09f, 0.18f), new Color(1f, 0.15f, 0.35f));
            CreateMinion(parent, "Abyssal Elite 3", 4, new Vector3(-4.0f, 0f, 382f), 185f, 30f, 7.3f, 17f, 0.84f, true, 1.32f, new Color(0.62f, 0.08f, 0.24f), new Color(1f, 0.15f, 0.35f));
            CreateMinion(parent, "Abyssal Elite 4", 4, new Vector3(4.0f, 0f, 392f), 185f, 30f, 7.3f, 17f, 0.84f, true, 1.32f, new Color(0.62f, 0.08f, 0.24f), new Color(1f, 0.15f, 0.35f));
            CreateBoss(parent, "FINAL BOSS: Abyssal Overlord", 4, BossArchetype.Stage4FinalOverlord, new Vector3(0f, 0f, 418f),
                880f, 34f, 7.0f, 24f, 4.2f, 0.92f, 2.65f, new Color(0.14f, 0.04f, 0.10f), new Color(1f, 0.14f, 0.38f));
        }

        private static void CreateMinion(Transform parent, string name, int stage, Vector3 pos, float hp, float dmg, float speed, float detectRange, float cooldown, bool strafe, float scale, Color bodyColor, Color weaponGlow)
        {
            GameObject go = new GameObject(name);
            go.tag = "Enemy";
            go.transform.SetParent(parent);
            go.transform.position = pos;

            CapsuleCollider col = go.AddComponent<CapsuleCollider>();
            col.height = 2.0f * scale;
            col.radius = 0.55f * scale;
            col.center = new Vector3(0f, 1.0f * scale, 0f);

            GameObject vis = new GameObject("VisualModel");
            vis.transform.SetParent(go.transform, false);

            Material bodyMat = GetOrCreateMaterial("Mat_MinionBody_S" + stage, bodyColor, 0.2f, 0.4f);
            Material eyeMat = GetOrCreateEmissiveMaterial("Mat_MinionEye_S" + stage, weaponGlow, 2.0f);
            Material weaponMat = GetOrCreateEmissiveMaterial("Mat_MinionWep_S" + stage, weaponGlow, 1.1f);

            List<Renderer> rends = new List<Renderer>();
            rends.Add(CreatePrimitive("Torso", PrimitiveType.Cube, vis.transform, new Vector3(0f, 1.05f * scale, 0f), new Vector3(0.68f * scale, 0.72f * scale, 0.42f * scale), bodyMat, false).GetComponent<Renderer>());
            rends.Add(CreatePrimitive("Head", PrimitiveType.Cube, vis.transform, new Vector3(0f, 1.68f * scale, 0.05f * scale), new Vector3(0.48f * scale, 0.44f * scale, 0.46f * scale), bodyMat, false).GetComponent<Renderer>());
            rends.Add(CreatePrimitive("Eyes", PrimitiveType.Cube, vis.transform, new Vector3(0f, 1.70f * scale, 0.28f * scale), new Vector3(0.34f * scale, 0.10f * scale, 0.08f * scale), eyeMat, false).GetComponent<Renderer>());

            if (stage >= 2)
            {
                rends.Add(CreatePrimitive("HornL", PrimitiveType.Cube, vis.transform, new Vector3(-0.22f * scale, 2.0f * scale, 0f), new Vector3(0.10f * scale, 0.30f * scale, 0.10f * scale), weaponMat, false).GetComponent<Renderer>());
                rends.Add(CreatePrimitive("HornR", PrimitiveType.Cube, vis.transform, new Vector3(0.22f * scale, 2.0f * scale, 0f), new Vector3(0.10f * scale, 0.30f * scale, 0.10f * scale), weaponMat, false).GetComponent<Renderer>());
            }

            // Articulated Legs
            GameObject leftLeg = new GameObject("LeftLegPivot");
            leftLeg.transform.SetParent(vis.transform, false);
            leftLeg.transform.localPosition = new Vector3(-0.18f * scale, 0.68f * scale, 0f);
            rends.Add(CreatePrimitive("LegL", PrimitiveType.Capsule, leftLeg.transform, new Vector3(0f, -0.32f * scale, 0f), new Vector3(0.22f * scale, 0.34f * scale, 0.22f * scale), bodyMat, false).GetComponent<Renderer>());

            GameObject rightLeg = new GameObject("RightLegPivot");
            rightLeg.transform.SetParent(vis.transform, false);
            rightLeg.transform.localPosition = new Vector3(0.18f * scale, 0.68f * scale, 0f);
            rends.Add(CreatePrimitive("LegR", PrimitiveType.Capsule, rightLeg.transform, new Vector3(0f, -0.32f * scale, 0f), new Vector3(0.22f * scale, 0.34f * scale, 0.22f * scale), bodyMat, false).GetComponent<Renderer>());

            // Articulated Arms + Weapon
            GameObject leftArm = new GameObject("LeftArmPivot");
            leftArm.transform.SetParent(vis.transform, false);
            leftArm.transform.localPosition = new Vector3(-0.46f * scale, 1.30f * scale, 0f);
            rends.Add(CreatePrimitive("ArmL", PrimitiveType.Capsule, leftArm.transform, new Vector3(0f, -0.25f * scale, 0f), new Vector3(0.20f * scale, 0.28f * scale, 0.20f * scale), bodyMat, false).GetComponent<Renderer>());

            GameObject rightArm = new GameObject("RightArmPivot");
            rightArm.transform.SetParent(vis.transform, false);
            rightArm.transform.localPosition = new Vector3(0.46f * scale, 1.30f * scale, 0f);
            rends.Add(CreatePrimitive("ArmR", PrimitiveType.Capsule, rightArm.transform, new Vector3(0f, -0.25f * scale, 0f), new Vector3(0.20f * scale, 0.28f * scale, 0.20f * scale), bodyMat, false).GetComponent<Renderer>());

            GameObject wepPivot = new GameObject("WeaponPivot");
            wepPivot.transform.SetParent(rightArm.transform, false);
            wepPivot.transform.localPosition = new Vector3(0f, -0.45f * scale, 0.14f * scale);
            CreatePrimitive("WeaponMesh", PrimitiveType.Cube, wepPivot.transform, new Vector3(0f, 0f, 0.48f * scale), new Vector3(0.14f * scale, 0.18f * scale, 0.95f * scale), weaponMat, false);

            GameObject confusedVis = CreateConfusedHalo(go.transform, 2.35f * scale);
            EnemyHealthBarUI hpBar = CreateWorldHealthBar(go.transform, 2.65f * scale, 2.0f, name, false);

            MinionEnemy minion = go.AddComponent<MinionEnemy>();
            minion.enemyName = name;
            minion.stageNumber = stage;
            minion.maxHealth = hp;
            minion.attackDamage = dmg;
            minion.moveSpeed = speed;
            minion.detectionRange = detectRange;
            minion.attackRange = 2.4f * scale;
            minion.attackCooldown = cooldown;
            minion.windupDuration = 0.28f;
            minion.canStrafe = strafe;
            minion.visualModel = vis.transform;
            minion.leftArmPivot = leftArm.transform;
            minion.rightArmPivot = rightArm.transform;
            minion.weaponPivot = wepPivot.transform;
            minion.leftLegPivot = leftLeg.transform;
            minion.rightLegPivot = rightLeg.transform;
            minion.confusedVisual = confusedVis;
            minion.bodyRenderers = rends.ToArray();
            minion.healthBar = hpBar;
        }

        private static void CreateBoss(Transform parent, string name, int stage, BossArchetype archetype, Vector3 pos,
            float hp, float dmg, float speed, float detectRange, float atkRange, float cooldown, float scale, Color bodyColor, Color accentColor)
        {
            GameObject go = new GameObject(name);
            go.tag = "Enemy";
            go.transform.SetParent(parent);
            go.transform.position = pos;

            CapsuleCollider col = go.AddComponent<CapsuleCollider>();
            col.height = 2.2f * scale;
            col.radius = 0.72f * scale;
            col.center = new Vector3(0f, 1.1f * scale, 0f);

            GameObject vis = new GameObject("VisualModel");
            vis.transform.SetParent(go.transform, false);

            Material bodyMat = GetOrCreateMaterial("Mat_BossBody_S" + stage, bodyColor, 0.35f, 0.55f);
            Material accentMat = GetOrCreateEmissiveMaterial("Mat_BossAccent_S" + stage, accentColor, 1.8f);

            List<Renderer> rends = new List<Renderer>();
            rends.Add(CreatePrimitive("Torso", PrimitiveType.Cube, vis.transform, new Vector3(0f, 1.25f * scale, 0f), new Vector3(1.15f * scale, 1.10f * scale, 0.72f * scale), bodyMat, false).GetComponent<Renderer>());
            rends.Add(CreatePrimitive("Shoulders", PrimitiveType.Cube, vis.transform, new Vector3(0f, 1.72f * scale, 0f), new Vector3(1.85f * scale, 0.44f * scale, 0.85f * scale), bodyMat, false).GetComponent<Renderer>());
            rends.Add(CreatePrimitive("PauldronL", PrimitiveType.Sphere, vis.transform, new Vector3(-0.95f * scale, 1.80f * scale, 0f), new Vector3(0.55f * scale, 0.48f * scale, 0.55f * scale), accentMat, false).GetComponent<Renderer>());
            rends.Add(CreatePrimitive("PauldronR", PrimitiveType.Sphere, vis.transform, new Vector3(0.95f * scale, 1.80f * scale, 0f), new Vector3(0.55f * scale, 0.48f * scale, 0.55f * scale), accentMat, false).GetComponent<Renderer>());
            rends.Add(CreatePrimitive("Head", PrimitiveType.Cube, vis.transform, new Vector3(0f, 2.22f * scale, 0.1f * scale), new Vector3(0.68f * scale, 0.62f * scale, 0.68f * scale), bodyMat, false).GetComponent<Renderer>());
            rends.Add(CreatePrimitive("Eyes", PrimitiveType.Cube, vis.transform, new Vector3(0f, 2.25f * scale, 0.42f * scale), new Vector3(0.46f * scale, 0.14f * scale, 0.10f * scale), accentMat, false).GetComponent<Renderer>());
            rends.Add(CreatePrimitive("HornL", PrimitiveType.Cube, vis.transform, new Vector3(-0.34f * scale, 2.66f * scale, 0f), new Vector3(0.16f * scale, 0.62f * scale, 0.16f * scale), accentMat, false).GetComponent<Renderer>());
            rends.Add(CreatePrimitive("HornR", PrimitiveType.Cube, vis.transform, new Vector3(0.34f * scale, 2.66f * scale, 0f), new Vector3(0.16f * scale, 0.62f * scale, 0.16f * scale), accentMat, false).GetComponent<Renderer>());

            GameObject core = CreatePrimitive("GlowingCore", PrimitiveType.Sphere, vis.transform, new Vector3(0f, 1.35f * scale, 0.36f * scale), new Vector3(0.45f * scale, 0.45f * scale, 0.28f * scale), accentMat, false);

            // Stage 4 Final Boss gets extra crown spikes + crimson PointLight
            if (stage == 4)
            {
                CreatePrimitive("CrownSpike", PrimitiveType.Cube, vis.transform, new Vector3(0f, 2.85f * scale, 0f), new Vector3(0.18f * scale, 0.72f * scale, 0.18f * scale), accentMat, false);
                AddPointLight(vis.transform, new Vector3(0f, 1.8f * scale, 0.6f * scale), accentColor, 3.5f, 16f);
            }

            // Articulated Legs
            GameObject leftLeg = new GameObject("LeftLegPivot");
            leftLeg.transform.SetParent(vis.transform, false);
            leftLeg.transform.localPosition = new Vector3(-0.32f * scale, 0.72f * scale, 0f);
            rends.Add(CreatePrimitive("LegL", PrimitiveType.Capsule, leftLeg.transform, new Vector3(0f, -0.35f * scale, 0f), new Vector3(0.38f * scale, 0.38f * scale, 0.38f * scale), bodyMat, false).GetComponent<Renderer>());

            GameObject rightLeg = new GameObject("RightLegPivot");
            rightLeg.transform.SetParent(vis.transform, false);
            rightLeg.transform.localPosition = new Vector3(0.32f * scale, 0.72f * scale, 0f);
            rends.Add(CreatePrimitive("LegR", PrimitiveType.Capsule, rightLeg.transform, new Vector3(0f, -0.35f * scale, 0f), new Vector3(0.38f * scale, 0.38f * scale, 0.38f * scale), bodyMat, false).GetComponent<Renderer>());

            // Articulated Arms + Giant Boss Weapon
            GameObject leftArm = new GameObject("LeftArmPivot");
            leftArm.transform.SetParent(vis.transform, false);
            leftArm.transform.localPosition = new Vector3(-0.85f * scale, 1.55f * scale, 0f);
            rends.Add(CreatePrimitive("ArmL", PrimitiveType.Capsule, leftArm.transform, new Vector3(0f, -0.36f * scale, 0f), new Vector3(0.34f * scale, 0.42f * scale, 0.34f * scale), bodyMat, false).GetComponent<Renderer>());

            GameObject rightArm = new GameObject("RightArmPivot");
            rightArm.transform.SetParent(vis.transform, false);
            rightArm.transform.localPosition = new Vector3(0.85f * scale, 1.55f * scale, 0f);
            rends.Add(CreatePrimitive("ArmR", PrimitiveType.Capsule, rightArm.transform, new Vector3(0f, -0.36f * scale, 0f), new Vector3(0.34f * scale, 0.42f * scale, 0.34f * scale), bodyMat, false).GetComponent<Renderer>());

            GameObject wepPivot = new GameObject("BossWeaponPivot");
            wepPivot.transform.SetParent(rightArm.transform, false);
            wepPivot.transform.localPosition = new Vector3(0f, -0.68f * scale, 0.2f * scale);
            CreatePrimitive("BossBlade", PrimitiveType.Cube, wepPivot.transform, new Vector3(0f, 0f, 0.85f * scale), new Vector3(0.24f * scale, 0.32f * scale, 1.65f * scale), accentMat, false);

            // Rotating Boss Energy Aura & Detection Ring
            Material ringMat = GetOrCreateTransparentMaterial("Mat_BossArenaRing_S" + stage, new Color(accentColor.r, accentColor.g, accentColor.b, 0.16f), true);
            CreatePrimitive("DetectionRing", PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.03f, 0f), new Vector3(detectRange * 1.1f, 0.02f, detectRange * 1.1f), ringMat, false);

            Material auraRingMat = GetOrCreateTransparentMaterial("Mat_BossAuraRing_S" + stage, new Color(accentColor.r, accentColor.g, accentColor.b, 0.45f), true);
            GameObject auraRing = CreatePrimitive("BossEnergyAura", PrimitiveType.Cube, go.transform, new Vector3(0f, 0.25f, 0f), new Vector3(2.8f * scale, 0.12f, 2.8f * scale), auraRingMat, false);

            GameObject confusedVis = CreateConfusedHalo(go.transform, 3.0f * scale);
            EnemyHealthBarUI hpBar = CreateWorldHealthBar(go.transform, 3.35f * scale, 3.4f, name, true);

            BossEnemy boss = go.AddComponent<BossEnemy>();
            boss.enemyName = name;
            boss.stageNumber = stage;
            boss.archetype = archetype;
            boss.maxHealth = hp;
            boss.attackDamage = dmg;
            boss.moveSpeed = speed;
            boss.detectionRange = detectRange;
            boss.attackRange = atkRange;
            boss.attackCooldown = cooldown;
            boss.windupDuration = stage == 3 ? 0.20f : 0.32f;
            boss.knockbackForce = 7.5f;
            boss.visualModel = vis.transform;
            boss.leftArmPivot = leftArm.transform;
            boss.rightArmPivot = rightArm.transform;
            boss.weaponPivot = wepPivot.transform;
            boss.leftLegPivot = leftLeg.transform;
            boss.rightLegPivot = rightLeg.transform;
            boss.coreVisual = core.transform;
            boss.auraRingVisual = auraRing.transform;
            boss.confusedVisual = confusedVis;
            boss.bodyRenderers = rends.ToArray();
            boss.healthBar = hpBar;
        }

        private static GameObject CreateConfusedHalo(Transform parent, float height)
        {
            GameObject halo = new GameObject("ConfusedHalo");
            halo.transform.SetParent(parent, false);
            halo.transform.localPosition = new Vector3(0f, height, 0f);

            Material starMat = GetOrCreateEmissiveMaterial("Mat_DizzyStar", new Color(1f, 0.92f, 0.20f), 1.8f);
            for (int i = 0; i < 3; i++)
            {
                float ang = i * Mathf.PI * 2f / 3f;
                CreatePrimitive("Star_" + i, PrimitiveType.Sphere, halo.transform,
                    new Vector3(Mathf.Cos(ang) * 0.55f, 0f, Mathf.Sin(ang) * 0.55f),
                    new Vector3(0.22f, 0.22f, 0.22f), starMat, false);
            }
            halo.SetActive(false);
            return halo;
        }

        private static EnemyHealthBarUI CreateWorldHealthBar(Transform parent, float heightOffset, float width, string label, bool isBoss)
        {
            GameObject canvasObj = new GameObject("HealthBarCanvas");
            canvasObj.transform.SetParent(parent);
            canvasObj.transform.localPosition = new Vector3(0f, heightOffset, 0f);
            canvasObj.transform.localScale = Vector3.one * 0.015f;

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(width * 72f, 48f);

            GameObject bg = new GameObject("Background");
            bg.transform.SetParent(canvasObj.transform, false);
            Image bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.06f, 0.06f, 0.08f, 0.88f);
            RectTransform bgRect = bg.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0f);
            bgRect.anchorMax = new Vector2(1f, 0.44f);
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            // Trailing white/gold bar
            GameObject trail = new GameObject("TrailFill");
            trail.transform.SetParent(bg.transform, false);
            Image trailImg = trail.AddComponent<Image>();
            trailImg.color = new Color(1f, 0.85f, 0.35f, 0.9f);
            RectTransform trailRect = trail.GetComponent<RectTransform>();
            StretchRect(trailRect, 2f);

            // Actual HP fill bar
            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(bg.transform, false);
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = isBoss ? new Color(0.80f, 0.16f, 0.88f) : new Color(0.92f, 0.20f, 0.22f);
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            StretchRect(fillRect, 2f);

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(canvasObj.transform, false);
            Text txt = txtObj.AddComponent<Text>();
            txt.font = _cachedFont;
            txt.fontSize = isBoss ? 22 : 18;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.text = label;
            RectTransform txtRect = txtObj.GetComponent<RectTransform>();
            txtRect.anchorMin = new Vector2(0f, 0.48f);
            txtRect.anchorMax = new Vector2(1f, 1f);
            txtRect.offsetMin = Vector2.zero;
            txtRect.offsetMax = Vector2.zero;

            EnemyHealthBarUI ui = canvasObj.AddComponent<EnemyHealthBarUI>();
            ui.fillRect = fillRect;
            ui.trailFillRect = trailRect;
            ui.fillImage = fillImg;
            ui.labelText = txt;
            return ui;
        }

        private static GameHUD CreateHUDCanvas()
        {
            GameObject canvasObj = new GameObject("GameHUDCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            GameHUD hud = canvasObj.AddComponent<GameHUD>();

            // 0. SCREEN VIGNETTE OVERLAY (Non-raycast-blocking)
            GameObject vigObj = new GameObject("ScreenVignette");
            vigObj.transform.SetParent(canvasObj.transform, false);
            Image vigImg = vigObj.AddComponent<Image>();
            vigImg.raycastTarget = false;
            vigImg.color = new Color(1f, 0f, 0f, 0f);
            StretchRect(vigImg.rectTransform);
            hud.vignetteImage = vigImg;

            // 1. TOP-LEFT PLAYER PANEL
            GameObject topLeft = CreateUIPanel("PlayerPanel", canvasObj.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -22f), new Vector2(455f, 200f),
                new Color(0.05f, 0.07f, 0.11f, 0.82f));

            hud.stageText = CreateUIText("StageText", topLeft.transform, new Vector2(16f, -12f), new Vector2(420f, 30f),
                "Stage 1: Sunlit Morning Outskirts", 20, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.65f, 1f, 0.72f));

            GameObject hpBg = CreateUIPanel("HPBarBG", topLeft.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -48f), new Vector2(422f, 34f),
                new Color(0.16f, 0.06f, 0.08f, 0.95f));
            GameObject hpTrail = CreateUIPanel("HPBarTrail", hpBg.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(1f, 0.82f, 0.25f, 0.95f));
            StretchRect(hpTrail.GetComponent<RectTransform>(), 3f);
            hud.healthTrailRect = hpTrail.GetComponent<RectTransform>();

            GameObject hpFill = CreateUIPanel("HPBarFill", hpBg.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.18f, 0.86f, 0.36f));
            StretchRect(hpFill.GetComponent<RectTransform>(), 3f);
            hud.healthFillRect = hpFill.GetComponent<RectTransform>();

            hud.healthText = CreateUIText("HPText", hpBg.transform, Vector2.zero, new Vector2(422f, 34f),
                "120 / 120 HP", 18, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            StretchRect(hud.healthText.rectTransform);

            hud.livesText = CreateUIText("LivesText", topLeft.transform, new Vector2(16f, -92f), new Vector2(150f, 28f),
                "Lives: 3 / 3", 18, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);

            hud.lifeIcons = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject icon = CreateUIPanel("LifeIcon_" + i, topLeft.transform,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(175f + i * 38f, -94f), new Vector2(28f, 24f),
                    new Color(0.98f, 0.24f, 0.32f));
                hud.lifeIcons[i] = icon.GetComponent<Image>();
            }

            hud.statsText = CreateUIText("StatsText", topLeft.transform, new Vector2(16f, -126f), new Vector2(420f, 26f),
                "ATK +0  |  Armor 0%", 17, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.98f, 0.88f, 0.52f));

            hud.buffsText = CreateUIText("BuffsText", topLeft.transform, new Vector2(16f, -158f), new Vector2(420f, 26f),
                "", 17, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(0.45f, 0.92f, 1f));

            // 2. TOP-CENTER BOSS BAR
            GameObject bossPanel = CreateUIPanel("BossPanel", canvasObj.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-350f, -22f), new Vector2(700f, 88f),
                new Color(0.10f, 0.04f, 0.14f, 0.88f));
            hud.bossPanel = bossPanel;

            hud.bossNameText = CreateUIText("BossNameText", bossPanel.transform, new Vector2(16f, -8f), new Vector2(668f, 30f),
                "Boss", 22, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.45f, 0.95f));

            GameObject bossHpBg = CreateUIPanel("BossHPBG", bossPanel.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -44f), new Vector2(660f, 30f),
                new Color(0.14f, 0.04f, 0.14f, 0.95f));
            GameObject bossHpTrail = CreateUIPanel("BossHPTrail", bossHpBg.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(1f, 0.78f, 0.28f));
            StretchRect(bossHpTrail.GetComponent<RectTransform>(), 3f);
            hud.bossHealthTrailRect = bossHpTrail.GetComponent<RectTransform>();

            GameObject bossHpFill = CreateUIPanel("BossHPFill", bossHpBg.transform,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.88f, 0.16f, 0.52f));
            StretchRect(bossHpFill.GetComponent<RectTransform>(), 3f);
            hud.bossHealthFillRect = bossHpFill.GetComponent<RectTransform>();

            hud.bossHealthText = CreateUIText("BossHPText", bossHpBg.transform, Vector2.zero, new Vector2(660f, 30f),
                "230 / 230", 17, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            StretchRect(hud.bossHealthText.rectTransform);

            // 3. NOTIFICATION BANNER
            GameObject bannerPanel = CreateUIPanel("BannerPanel", canvasObj.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-390f, -126f), new Vector2(780f, 54f),
                new Color(0.04f, 0.06f, 0.09f, 0.84f));
            hud.bannerPanel = bannerPanel;
            hud.bannerText = CreateUIText("BannerText", bannerPanel.transform, Vector2.zero, new Vector2(780f, 54f),
                "", 22, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            StretchRect(hud.bannerText.rectTransform);

            // 4. BOTTOM-CENTER AID ITEMS HOTBAR (1-5) WITH ACTIVE BUFF TIMER BARS
            GameObject hotbar = CreateUIPanel("AidItemsHotbar", canvasObj.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-390f, 18f), new Vector2(780f, 82f),
                new Color(0.05f, 0.07f, 0.11f, 0.84f));
            hotbar.GetComponent<RectTransform>().pivot = new Vector2(0f, 0f);

            hud.itemCountTexts = new Text[5];
            hud.itemSlotHighlights = new Image[5];
            hud.itemTimerFillRects = new RectTransform[5];
            hud.itemButtons = new Button[5];

            for (int i = 0; i < 5; i++)
            {
                AidItemType type = (AidItemType)i;
                GameObject slot = CreateUIPanel("Slot_" + (i + 1), hotbar.transform,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f + i * 152f, 31f), new Vector2(142f, 62f),
                    AidItemData.GetColor(type));
                hud.itemSlotHighlights[i] = slot.GetComponent<Image>();
                hud.itemButtons[i] = slot.AddComponent<Button>();

                GameObject timerBar = CreateUIPanel("TimerBar", slot.transform,
                    Vector2.zero, new Vector2(0f, 0.16f), Vector2.zero, Vector2.zero,
                    Color.white);
                RectTransform tRt = timerBar.GetComponent<RectTransform>();
                tRt.anchorMin = Vector2.zero;
                tRt.anchorMax = new Vector2(0f, 0.16f);
                tRt.offsetMin = Vector2.zero;
                tRt.offsetMax = Vector2.zero;
                hud.itemTimerFillRects[i] = tRt;

                Text slotTxt = CreateUIText("Text", slot.transform, Vector2.zero, new Vector2(142f, 62f),
                    "[" + (i + 1) + "] " + AidItemData.GetShortLabel(type) + "\nx0", 15, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
                StretchRect(slotTxt.rectTransform);
                hud.itemCountTexts[i] = slotTxt;
            }

            // 5. TOP-RIGHT CONTROLS HINT
            GameObject controlsPanel = CreateUIPanel("ControlsPanel", canvasObj.transform,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-345f, -22f), new Vector2(323f, 212f),
                new Color(0.05f, 0.07f, 0.11f, 0.76f));
            hud.controlsHelpPanel = controlsPanel;
            Text ctrlTxt = CreateUIText("ControlsText", controlsPanel.transform, new Vector2(12f, -10f), new Vector2(299f, 192f),
                "CONTROLS (H to hide)\n" +
                "Move: WASD   |   Sprint: Shift\n" +
                "Jump: Space\n" +
                "Dodge L/R: Q / E or Double-Tap A / D\n" +
                "Sword: Left Click  |  Whip: Right Click\n" +
                "Aid Items: Keys 1 - 5\n" +
                "Camera Orbit: Z / C or Mid-Mouse",
                15, FontStyle.Normal, TextAnchor.UpperLeft, new Color(0.92f, 0.95f, 0.99f));
            StretchRect(ctrlTxt.rectTransform, 12f);

            // 6. MAIN MENU PANEL
            GameObject mainMenu = CreateUIPanel("MainMenuPanel", canvasObj.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-340f, 210f), new Vector2(680f, 420f),
                new Color(0.04f, 0.08f, 0.07f, 0.92f));
            hud.mainMenuPanel = mainMenu;

            CreateUIText("MenuTitle", mainMenu.transform, new Vector2(20f, -28f), new Vector2(640f, 64f),
                "FOREST GUARDIAN: 4 STAGES", 38, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(0.55f, 1f, 0.65f));
            CreateUIText("MenuSub", mainMenu.transform, new Vector2(40f, -104f), new Vector2(600f, 165f),
                "Battle through 4 connected forest realms, collect hidden aid items,\n" +
                "defeat each Stage Boss to unlock your Luminous Wings, and vanquish\n" +
                "the Abyssal Overlord!\n\n" +
                "Sword (Left Click) | Whip (Right Click) | Dodge (Q/E or Double Tap)\n" +
                "Items (1-5): Apple, Shield, Power, Smoke Bomb, Combat Wings",
                19, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(0.92f, 0.96f, 0.94f));
            hud.startGameButton = CreateUIButton("StartGameBtn", mainMenu.transform,
                new Vector2(190f, -305f), new Vector2(300f, 68f), "START GAME (Enter)", new Color(0.18f, 0.66f, 0.34f));

            // 7. GAME OVER PANEL
            GameObject gameOverPanel = CreateUIPanel("GameOverPanel", canvasObj.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-280f, 145f), new Vector2(560f, 290f),
                new Color(0.14f, 0.03f, 0.04f, 0.94f));
            hud.gameOverPanel = gameOverPanel;

            CreateUIText("GameOverTitle", gameOverPanel.transform, new Vector2(20f, -28f), new Vector2(520f, 54f),
                "ALL 3 LIVES LOST", 36, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.3f, 0.3f));
            CreateUIText("GameOverDesc", gameOverPanel.transform, new Vector2(30f, -94f), new Vector2(500f, 70f),
                "Your progress in the forest was lost.\nReturn to Stage 1 and try again!", 20, FontStyle.Normal, TextAnchor.MiddleCenter, Color.white);
            hud.restartFromStage1Button = CreateUIButton("RestartBtn", gameOverPanel.transform,
                new Vector2(140f, -192f), new Vector2(280f, 58f), "Restart Stage 1 (R)", new Color(0.84f, 0.22f, 0.22f));

            // 8. WIN PANEL
            GameObject winPanel = CreateUIPanel("WinPanel", canvasObj.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300f, 165f), new Vector2(600f, 330f),
                new Color(0.04f, 0.14f, 0.09f, 0.95f));
            hud.winPanel = winPanel;

            CreateUIText("WinTitle", winPanel.transform, new Vector2(20f, -26f), new Vector2(560f, 58f),
                "VICTORY! FOREST CLEARED!", 34, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.25f));
            hud.winStatsText = CreateUIText("WinStats", winPanel.transform, new Vector2(30f, -104f), new Vector2(540f, 92f),
                "Time: 00:00 | Enemies Defeated: 0", 21, FontStyle.Normal, TextAnchor.MiddleCenter, Color.white);
            hud.playAgainButton = CreateUIButton("PlayAgainBtn", winPanel.transform,
                new Vector2(160f, -228f), new Vector2(280f, 58f), "Play Again", new Color(0.18f, 0.65f, 0.34f));

            return hud;
        }

        private static GameObject CreateUIPanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = color;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return go;
        }

        private static Text CreateUIText(string name, Transform parent, Vector2 anchoredPos, Vector2 sizeDelta, string content, int fontSize, FontStyle style, TextAnchor align, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = _cachedFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return txt;
        }

        private static Button CreateUIButton(string name, Transform parent, Vector2 anchoredPos, Vector2 sizeDelta, string label, Color bgColor)
        {
            GameObject btnObj = CreateUIPanel(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), anchoredPos, sizeDelta, bgColor);
            Button btn = btnObj.AddComponent<Button>();

            Text txt = CreateUIText("Label", btnObj.transform, Vector2.zero, sizeDelta, label, 20, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
            StretchRect(txt.rectTransform);
            return btn;
        }

        private static void StretchRect(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        private static Light CreateDirectionalLight()
        {
            GameObject lightObj = new GameObject("Directional Light");
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            lightObj.transform.rotation = Quaternion.Euler(46f, -34f, 0f);
            return light;
        }

        private static Camera CreateMainCamera()
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.farClipPlane = 260f;
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<ThirdPersonCamera>();
            return cam;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        private static GameObject CreatePrimitive(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider = true)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;

            if (!keepCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }

            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null)
            {
                r.sharedMaterial = mat;
            }
            return go;
        }

        private static void CreateInvisibleWall(string name, Transform parent, Vector3 pos, Vector3 scale)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(parent);
            wall.transform.position = pos;
            BoxCollider bc = wall.AddComponent<BoxCollider>();
            bc.size = scale;
        }

        private static Texture2D GetOrCreateNoiseTexture(string key, Color c1, Color c2, int size, int seed)
        {
            if (_texCache.TryGetValue(key, out Texture2D cached) && cached != null) return cached;

            string path = TexturesFolder + "/" + key + ".asset";
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
            {
                tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.filterMode = FilterMode.Bilinear;
                AssetDatabase.CreateAsset(tex, path);
            }

            System.Random rng = new System.Random(seed);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.12f + seed, y * 0.12f + seed);
                    float grain = (float)rng.NextDouble() * 0.18f;
                    tex.SetPixel(x, y, Color.Lerp(c1, c2, Mathf.Clamp01(n + grain)));
                }
            }
            tex.Apply();
            EditorUtility.SetDirty(tex);
            _texCache[key] = tex;
            return tex;
        }

        private static Texture2D GetOrCreateBarkTexture(string key, Color c1, Color c2, int size)
        {
            if (_texCache.TryGetValue(key, out Texture2D cached) && cached != null) return cached;

            string path = TexturesFolder + "/" + key + ".asset";
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
            {
                tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
                tex.wrapMode = TextureWrapMode.Repeat;
                tex.filterMode = FilterMode.Bilinear;
                AssetDatabase.CreateAsset(tex, path);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float streak = Mathf.PerlinNoise(x * 0.45f, y * 0.08f);
                    tex.SetPixel(x, y, Color.Lerp(c1, c2, streak));
                }
            }
            tex.Apply();
            EditorUtility.SetDirty(tex);
            _texCache[key] = tex;
            return tex;
        }

        private static Texture2D GetOrCreateWoodCrateTexture(string key, Color wood, Color frame, int size)
        {
            if (_texCache.TryGetValue(key, out Texture2D cached) && cached != null) return cached;

            string path = TexturesFolder + "/" + key + ".asset";
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
            {
                tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                AssetDatabase.CreateAsset(tex, path);
            }

            int border = 6;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x < border || x >= size - border || y < border || y >= size - border;
                    bool isDiag = Mathf.Abs(x - y) < 4;
                    bool isPlankGap = (y % 16) == 0;
                    Color c = (isBorder || isDiag) ? frame : (isPlankGap ? frame * 0.85f : wood * (0.9f + Mathf.PerlinNoise(x * 0.25f, y * 0.08f) * 0.2f));
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            EditorUtility.SetDirty(tex);
            _texCache[key] = tex;
            return tex;
        }

        private static Material GetOrCreateTexturedMaterial(string key, Color tint, Texture2D tex, Vector2 tiling, float metallic, float smoothness)
        {
            if (_matCache.TryGetValue(key, out Material cached) && cached != null) return cached;

            string path = MaterialsFolder + "/" + key + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = tint;
            mat.mainTexture = tex;
            mat.mainTextureScale = tiling;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);
            EditorUtility.SetDirty(mat);

            _matCache[key] = mat;
            return mat;
        }

        private static Material GetOrCreateMaterial(string key, Color color, float metallic, float smoothness)
        {
            if (_matCache.TryGetValue(key, out Material cached) && cached != null) return cached;

            string path = MaterialsFolder + "/" + key + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = color;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);
            EditorUtility.SetDirty(mat);

            _matCache[key] = mat;
            return mat;
        }

        private static Material GetOrCreateEmissiveMaterial(string key, Color color, float emissionIntensity)
        {
            if (_matCache.TryGetValue(key, out Material cached) && cached != null) return cached;

            string path = MaterialsFolder + "/" + key + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = color;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * emissionIntensity);
            EditorUtility.SetDirty(mat);

            _matCache[key] = mat;
            return mat;
        }

        private static Material GetOrCreateTransparentMaterial(string key, Color color, bool emissive)
        {
            if (_matCache.TryGetValue(key, out Material cached) && cached != null) return cached;

            string path = MaterialsFolder + "/" + key + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.color = color;
            mat.SetFloat("_Mode", 3f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;

            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(color.r, color.g, color.b) * 0.95f);
            }

            EditorUtility.SetDirty(mat);
            _matCache[key] = mat;
            return mat;
        }

        private static Font ResolveDefaultFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (f == null) f = Font.CreateDynamicFontFromOSFont("Arial", 16);
            return f;
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }

        private static void EnsureTagExists(string tagName)
        {
            Object[] asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (asset == null || asset.Length == 0) return;

            SerializedObject so = new SerializedObject(asset[0]);
            SerializedProperty tagsProp = so.FindProperty("tags");
            if (tagsProp == null) return;

            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tagName) return;
            }

            tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tagName;
            so.ApplyModifiedProperties();
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == scenePath)
                {
                    scenes[i].enabled = true;
                    EditorBuildSettings.scenes = scenes.ToArray();
                    return;
                }
            }
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
