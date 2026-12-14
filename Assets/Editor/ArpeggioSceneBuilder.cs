using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Arpeggio.Editor
{
    /// <summary>
    /// Builds the 2.5D side-scrolling "Arpeggio: Four Seasons" MainPrototype scene along the X-Y gameplay lane (Z = 0)
    /// with 3D parallax background/foreground depth, 4 Vivaldi Seasons, enemies, Guardian of Silence boss,
    /// Resonance Altar, and Ori-inspired uGUI HUD.
    /// </summary>
    public static class ArpeggioSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainPrototype.unity";
        private const string MaterialsDir = "Assets/Materials";
        private const string SettingsDir = "Assets/Settings";
        private const string VolumeProfilePath = "Assets/Settings/ArpeggioPostProcess.asset";

        [MenuItem("Arpeggio/Rebuild MainPrototype Scene")]
        public static void BuildMainPrototypeScene()
        {
            EnsureDirectories();
            SetHighestDesktopQualityTier();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. URP Materials
            var mats = CreateMaterials();

            // 2. Lighting, Post-Processing Volume & 2.5D Side-Scroll Camera
            var dirLight = CreateDirectionalLight();
            CreateGlobalPostProcessVolume();
            var cam = CreateSideScrollCamera();

            // 3. Managers
            var managersRoot = new GameObject("_Managers");
            var gm = managersRoot.AddComponent<GameManager>();
            managersRoot.AddComponent<SeasonalMusicManager>();
            var atmo = managersRoot.AddComponent<SeasonAtmosphereManager>();

            // 4. 2.5D Side-Scrolling Four Seasons World (Left -> Right along +X, Z = 0 lane)
            var worldRoot = new GameObject("SanctuaryWorld_25D");

            // --- Central Courtyard (x: -10..12) ---
            var courtyardParent = new GameObject("00_CentralCourtyard");
            courtyardParent.transform.SetParent(worldRoot.transform);
            CreateFloorBlock("Courtyard_Floor", new Vector3(1f, -0.5f, 0f), new Vector3(22f, 1f, 4.4f), mats["courtyard"], courtyardParent.transform);
            CreateFloorBlock("Courtyard_LeftWall", new Vector3(-10.5f, 3f, 0f), new Vector3(1f, 8f, 4.4f), mats["stone"], courtyardParent.transform);
            CreateZoneTrigger("Trigger_Courtyard", "CentralCourtyard", "Central Courtyard", SeasonType.Courtyard, false,
                new Vector3(1f, 3f, 0f), new Vector3(20f, 8f, 5f), courtyardParent.transform);
            BuildLantern(new Vector3(-5f, 0f, -1.8f), mats["stone"], mats["lanternWarm"], courtyardParent.transform);
            BuildLantern(new Vector3(7f, 0f, 1.8f), mats["stone"], mats["lanternWarm"], courtyardParent.transform);
            BuildCherryTree(new Vector3(-4f, 0f, 5.2f), mats["trunk"], mats["cherryBlossom"], courtyardParent.transform);
            BuildCherryTree(new Vector3(6f, 0f, 7.5f), mats["trunk"], mats["cherryBlossom"], courtyardParent.transform);
            BuildBgHill(new Vector3(2f, 1.5f, 14f), new Vector3(28f, 9f, 5f), mats["courtyard"], courtyardParent.transform);

            // --- Zone 1: Spring Garden / La Primavera (x: 12..44) ---
            var springParent = new GameObject("01_Zone1_Garden_Spring");
            springParent.transform.SetParent(worldRoot.transform);
            CreateFloorBlock("Spring_Ground", new Vector3(28f, -0.5f, 0f), new Vector3(32f, 1f, 4.4f), mats["springGrass"], springParent.transform);
            CreateFloorBlock("Spring_Ledge_1", new Vector3(31f, 1.5f, 0f), new Vector3(5.5f, 0.5f, 3.6f), mats["courtyard"], springParent.transform);
            CreateFloorBlock("Spring_Ledge_Note", new Vector3(38f, 2.3f, 0f), new Vector3(5.5f, 0.5f, 3.6f), mats["courtyard"], springParent.transform);
            CreateZoneTrigger("Trigger_Spring", "Zone1_Garden", "Spring Garden (La Primavera)", SeasonType.Spring, false,
                new Vector3(28f, 3.5f, 0f), new Vector3(31f, 9f, 5f), springParent.transform);

            BuildCherryTree(new Vector3(17f, 0f, 4.6f), mats["trunk"], mats["cherryBlossom"], springParent.transform);
            BuildCherryTree(new Vector3(26f, 0f, 6.8f), mats["trunk"], mats["cherryBlossom"], springParent.transform);
            BuildCherryTree(new Vector3(36f, 0f, 4.8f), mats["trunk"], mats["cherryBlossom"], springParent.transform);
            BuildLantern(new Vector3(14f, 0f, -1.9f), mats["stone"], mats["lanternWarm"], springParent.transform);
            BuildBgHill(new Vector3(28f, 2.5f, 15f), new Vector3(34f, 11f, 6f), mats["springGrass"], springParent.transform);

            CreateAbilityShrine("Shrine_WindDash", new Vector3(22.5f, 0f, 0f), AbilityType.WindDash, mats["stone"], mats["shrineCyan"], springParent.transform);
            CreateMusicalNote("Note_Do_Spring", new Vector3(38f, 3.6f, 0f), NoteId.Do, SeasonType.Spring, mats["goldNote"], springParent.transform);
            CreateEnemy("ShadowWisp_Spring_1", EnemyArchetype.ShadowWisp, new Vector3(27f, 0.9f, 0f), mats["wisp"], mats["shield"], 3.5f, springParent.transform);
            CreateEnemy("ShadowWisp_Spring_2", EnemyArchetype.ShadowWisp, new Vector3(39f, 0.9f, 0f), mats["wisp"], mats["shield"], 3.5f, springParent.transform);
            var springFx = CreateSeasonParticles("Particles_SpringPetals", new Vector3(28f, 7f, 0f), new Vector3(32f, 1f, 8f), new Color(1f, 0.72f, 0.84f), mats["particle"], springParent.transform);

            // --- Zone 2: Summer Bridge / L'Estate (x: 44..80, 7.2u chasm x: 52..59.2) ---
            var summerParent = new GameObject("02_Zone2_Bridge_Summer");
            summerParent.transform.SetParent(worldRoot.transform);
            CreateFloorBlock("Summer_Bridge_West", new Vector3(48f, -0.5f, 0f), new Vector3(8f, 1f, 4.2f), mats["summerStone"], summerParent.transform);
            // Broken Bridge Chasm from x = 52 to x = 59.2 (7.2 units — crossed via Jump [Space] + Wind Dash [Shift])
            CreateFloorBlock("Summer_Bridge_East", new Vector3(69.6f, -0.5f, 0f), new Vector3(20.8f, 1f, 4.2f), mats["summerSand"], summerParent.transform);
            CreateFloorBlock("Summer_Ledge_Note", new Vector3(76f, 2.1f, 0f), new Vector3(5.5f, 0.5f, 3.6f), mats["summerStone"], summerParent.transform);
            CreateZoneTrigger("Trigger_Summer", "Zone2_Bridge", "Summer Bridge (L'Estate)", SeasonType.Summer, false,
                new Vector3(62f, 3.5f, 0f), new Vector3(35f, 10f, 5f), summerParent.transform);

            BuildLantern(new Vector3(51f, 0f, 1.8f), mats["stone"], mats["lanternWarm"], summerParent.transform);
            BuildLantern(new Vector3(60.2f, 0f, 1.8f), mats["stone"], mats["lanternWarm"], summerParent.transform);
            BuildBgHill(new Vector3(64f, 2.0f, 14f), new Vector3(36f, 12f, 6f), mats["summerSand"], summerParent.transform);

            CreateAbilityShrine("Shrine_SpiritArc", new Vector3(64f, 0f, 0f), AbilityType.SpiritArc, mats["stone"], mats["shrineCyan"], summerParent.transform);
            CreateMusicalNote("Note_Mi_Summer", new Vector3(76f, 3.4f, 0f), NoteId.Mi, SeasonType.Summer, mats["goldNote"], summerParent.transform);
            CreateEnemy("DissonantCaster_Summer_1", EnemyArchetype.DissonantCaster, new Vector3(69f, 0.9f, 0f), mats["caster"], mats["shield"], 3.5f, summerParent.transform);
            CreateEnemy("DissonantCaster_Summer_2", EnemyArchetype.DissonantCaster, new Vector3(76f, 0.9f, 0f), mats["caster"], mats["shield"], 3.0f, summerParent.transform);
            var summerFx = CreateSeasonParticles("Particles_SummerSun", new Vector3(62f, 7f, 0f), new Vector3(34f, 1f, 8f), new Color(1f, 0.88f, 0.42f), mats["particle"], summerParent.transform);

            // --- Zone 3: Autumn Lanterns / L'Autunno (x: 80..116) ---
            var autumnParent = new GameObject("03_Zone3_Lanterns_Autumn");
            autumnParent.transform.SetParent(worldRoot.transform);
            CreateFloorBlock("Autumn_Ground", new Vector3(98f, -0.5f, 0f), new Vector3(36f, 1f, 4.4f), mats["autumnFloor"], autumnParent.transform);
            CreateFloorBlock("Autumn_Ledge_Mid", new Vector3(103f, 1.7f, 0f), new Vector3(5.5f, 0.5f, 3.6f), mats["stone"], autumnParent.transform);
            CreateFloorBlock("Autumn_Ledge_Note", new Vector3(110f, 2.6f, 0f), new Vector3(5.5f, 0.5f, 3.6f), mats["stone"], autumnParent.transform);
            CreateZoneTrigger("Trigger_Autumn", "Zone3_Lanterns", "Autumn Lanterns (L'Autunno)", SeasonType.Autumn, false,
                new Vector3(98f, 3.5f, 0f), new Vector3(35f, 9f, 5f), autumnParent.transform);

            BuildCherryTree(new Vector3(85f, 0f, 5.0f), mats["trunk"], mats["autumnLeaves"], autumnParent.transform);
            BuildCherryTree(new Vector3(99f, 0f, 6.5f), mats["trunk"], mats["autumnLeaves"], autumnParent.transform);
            BuildCherryTree(new Vector3(112f, 0f, 4.8f), mats["trunk"], mats["autumnLeaves"], autumnParent.transform);
            BuildLantern(new Vector3(83f, 0f, -1.9f), mats["stone"], mats["lanternWarm"], autumnParent.transform);
            BuildLantern(new Vector3(95f, 0f, 1.9f), mats["stone"], mats["lanternWarm"], autumnParent.transform);
            BuildLantern(new Vector3(107f, 0f, -1.9f), mats["stone"], mats["lanternWarm"], autumnParent.transform);
            BuildBgHill(new Vector3(98f, 2.5f, 15f), new Vector3(38f, 12f, 6f), mats["autumnFloor"], autumnParent.transform);

            CreateAbilityShrine("Shrine_ChordSmash", new Vector3(88f, 0f, 0f), AbilityType.ChordSmash, mats["stone"], mats["shrineCyan"], autumnParent.transform);
            CreateMusicalNote("Note_Sol_Autumn", new Vector3(110f, 3.9f, 0f), NoteId.Sol, SeasonType.Autumn, mats["goldNote"], autumnParent.transform);
            CreateEnemy("ShieldedSpirit_Autumn", EnemyArchetype.ShieldedSpirit, new Vector3(96f, 0.9f, 0f), mats["shieldedEnemy"], mats["shield"], 4.0f, autumnParent.transform);
            CreateEnemy("ShadowWisp_Autumn", EnemyArchetype.ShadowWisp, new Vector3(108f, 0.9f, 0f), mats["wisp"], mats["shield"], 4.0f, autumnParent.transform);
            var autumnFx = CreateSeasonParticles("Particles_AutumnLeaves", new Vector3(98f, 7f, 0f), new Vector3(36f, 1f, 8f), new Color(0.95f, 0.45f, 0.16f), mats["particle"], autumnParent.transform);

            // --- Zone 4: Winter Pavilion / L'Inverno (x: 116..150) ---
            var winterParent = new GameObject("04_Zone4_Pavilion_Winter");
            winterParent.transform.SetParent(worldRoot.transform);
            CreateFloorBlock("Winter_Ground", new Vector3(133f, -0.5f, 0f), new Vector3(34f, 1f, 4.4f), mats["winterFloor"], winterParent.transform);
            CreateFloorBlock("Winter_Ledge_1", new Vector3(135f, 1.5f, 0f), new Vector3(5.0f, 0.5f, 3.6f), mats["winterFloor"], winterParent.transform);
            CreateFloorBlock("Winter_Ledge_Note", new Vector3(142f, 2.4f, 0f), new Vector3(5.5f, 0.5f, 3.6f), mats["winterFloor"], winterParent.transform);
            CreateZoneTrigger("Trigger_Winter", "Zone4_Pavilion", "Winter Pavilion (L'Inverno)", SeasonType.Winter, false,
                new Vector3(133f, 3.5f, 0f), new Vector3(33f, 9f, 5f), winterParent.transform);

            BuildPavilion(new Vector3(138f, 0f, 4.6f), mats["stone"], mats["winterRoof"], winterParent.transform);
            BuildCherryTree(new Vector3(122f, 0f, 5.2f), mats["trunk"], mats["winterTree"], winterParent.transform);
            BuildCherryTree(new Vector3(147f, 0f, 5.2f), mats["trunk"], mats["winterTree"], winterParent.transform);
            BuildBgHill(new Vector3(133f, 3.0f, 15f), new Vector3(36f, 13f, 6f), mats["winterFloor"], winterParent.transform);

            CreateMusicalNote("Note_Si_Winter", new Vector3(142f, 3.7f, 0f), NoteId.Si, SeasonType.Winter, mats["goldNote"], winterParent.transform);
            CreateEnemy("ShadowWisp_Winter", EnemyArchetype.ShadowWisp, new Vector3(126f, 0.9f, 0f), mats["wisp"], mats["shield"], 4.0f, winterParent.transform);
            CreateEnemy("DissonantCaster_Winter", EnemyArchetype.DissonantCaster, new Vector3(139f, 0.9f, 0f), mats["caster"], mats["shield"], 3.5f, winterParent.transform);
            var winterFx = CreateSeasonParticles("Particles_WinterSnow", new Vector3(133f, 7f, 0f), new Vector3(34f, 1f, 8f), new Color(0.85f, 0.95f, 1f), mats["particle"], winterParent.transform);

            // --- Temple Gate & Boss Arena (x: 150..188) ---
            var bossParent = new GameObject("05_BossArena_Sanctum");
            bossParent.transform.SetParent(worldRoot.transform);
            var gate = CreateTempleGate(new Vector3(151f, 2.5f, 0f), mats["gateGold"], bossParent.transform);
            CreateFloorBlock("BossArena_Floor", new Vector3(169f, -0.5f, 0f), new Vector3(38f, 1f, 5.2f), mats["silenceFloor"], bossParent.transform);
            CreateFloorBlock("BossArena_RightWall", new Vector3(188.5f, 3f, 0f), new Vector3(1f, 8f, 5.2f), mats["stone"], bossParent.transform);
            CreateZoneTrigger("Trigger_BossArena", "BossArena", "Sanctum of Silence", SeasonType.Silence, true,
                new Vector3(170f, 3.5f, 0f), new Vector3(34f, 9f, 5f), bossParent.transform);

            var bossCtrl = CreateBoss(new Vector3(168f, 1.6f, 0f), mats["bossShadow"], mats["shield"], 154f, 182f, bossParent.transform);
            var altar = CreateResonanceAltar(new Vector3(179.5f, 0f, 0f), mats["stone"], bossParent.transform);

            // Configure Atmosphere Profiles
            atmo.ConfigureProfiles(dirLight, new[]
            {
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Courtyard,
                    displayTitle = "Central Courtyard",
                    directionalLightColor = new Color(1.0f, 0.94f, 0.88f),
                    lightIntensity = 1.25f,
                    ambientColor = new Color(0.38f, 0.36f, 0.40f),
                    fogColor = new Color(0.88f, 0.83f, 0.85f),
                    fogDensity = 0.007f
                },
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Spring,
                    displayTitle = "Spring Garden (La Primavera)",
                    directionalLightColor = new Color(1.0f, 0.88f, 0.93f),
                    lightIntensity = 1.35f,
                    ambientColor = new Color(0.45f, 0.38f, 0.42f),
                    fogColor = new Color(0.95f, 0.83f, 0.88f),
                    fogDensity = 0.008f,
                    ambientParticles = springFx
                },
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Summer,
                    displayTitle = "Summer Bridge (L'Estate)",
                    directionalLightColor = new Color(1.0f, 0.90f, 0.65f),
                    lightIntensity = 1.5f,
                    ambientColor = new Color(0.46f, 0.40f, 0.28f),
                    fogColor = new Color(0.96f, 0.87f, 0.68f),
                    fogDensity = 0.007f,
                    ambientParticles = summerFx
                },
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Autumn,
                    displayTitle = "Autumn Lanterns (L'Autunno)",
                    directionalLightColor = new Color(1.0f, 0.72f, 0.45f),
                    lightIntensity = 1.2f,
                    ambientColor = new Color(0.42f, 0.28f, 0.22f),
                    fogColor = new Color(0.86f, 0.62f, 0.46f),
                    fogDensity = 0.010f,
                    ambientParticles = autumnFx
                },
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Winter,
                    displayTitle = "Winter Pavilion (L'Inverno)",
                    directionalLightColor = new Color(0.75f, 0.88f, 1.0f),
                    lightIntensity = 1.15f,
                    ambientColor = new Color(0.30f, 0.38f, 0.48f),
                    fogColor = new Color(0.76f, 0.86f, 0.95f),
                    fogDensity = 0.011f,
                    ambientParticles = winterFx
                },
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Silence,
                    displayTitle = "Sanctum of Silence",
                    directionalLightColor = new Color(0.65f, 0.58f, 0.82f),
                    lightIntensity = 0.85f,
                    ambientColor = new Color(0.20f, 0.16f, 0.28f),
                    fogColor = new Color(0.25f, 0.20f, 0.34f),
                    fogDensity = 0.013f
                },
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Restored,
                    displayTitle = "Four Seasons Harmony Restored",
                    directionalLightColor = new Color(1.0f, 0.95f, 0.78f),
                    lightIntensity = 1.55f,
                    ambientColor = new Color(0.48f, 0.44f, 0.38f),
                    fogColor = new Color(0.98f, 0.92f, 0.82f),
                    fogDensity = 0.005f,
                    ambientParticles = springFx
                }
            });

            // 5. Player Cat Character on Z = 0
            var playerCtrl = CreatePlayerCat(new Vector3(0f, 0.5f, 0f), mats);
            cam.SetTarget(playerCtrl.transform);
            gm.ConfigureSceneRefs(gate, bossCtrl, altar, playerCtrl);

            // 6. uGUI HUD
            BuildHudCanvas();

            // 7. Save Scene & Register in Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Arpeggio] 2.5D MainPrototype scene built and saved successfully at " + ScenePath);
        }

        private static void EnsureDirectories()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory(MaterialsDir);
            Directory.CreateDirectory(SettingsDir);
        }

        private static void SetHighestDesktopQualityTier()
        {
            int count = QualitySettings.names.Length;
            if (count > 0) QualitySettings.SetQualityLevel(count - 1, true);
        }

        private static Dictionary<string, Material> CreateMaterials()
        {
            var dict = new Dictionary<string, Material>();
            dict["courtyard"] = CreateUrpLitMat("Mat_CourtyardStone", new Color(0.70f, 0.69f, 0.66f), 0.1f, 0.35f);
            dict["springGrass"] = CreateUrpLitMat("Mat_SpringGrass", new Color(0.50f, 0.75f, 0.44f), 0f, 0.25f);
            dict["summerStone"] = CreateUrpLitMat("Mat_SummerBridge", new Color(0.82f, 0.73f, 0.52f), 0.05f, 0.35f);
            dict["summerSand"] = CreateUrpLitMat("Mat_SummerIsland", new Color(0.88f, 0.78f, 0.46f), 0f, 0.3f);
            dict["autumnFloor"] = CreateUrpLitMat("Mat_AutumnFloor", new Color(0.68f, 0.42f, 0.26f), 0f, 0.3f);
            dict["winterFloor"] = CreateUrpLitMat("Mat_WinterSnow", new Color(0.84f, 0.91f, 0.97f), 0.05f, 0.65f);
            dict["silenceFloor"] = CreateUrpLitMat("Mat_SilenceStone", new Color(0.24f, 0.22f, 0.30f), 0.1f, 0.4f);

            dict["stone"] = CreateUrpLitMat("Mat_PillarStone", new Color(0.56f, 0.56f, 0.58f), 0.05f, 0.3f);
            dict["trunk"] = CreateUrpLitMat("Mat_TreeTrunk", new Color(0.36f, 0.24f, 0.17f), 0f, 0.2f);
            dict["cherryBlossom"] = CreateUrpLitMat("Mat_CherryBlossom", new Color(0.98f, 0.68f, 0.79f), 0f, 0.35f);
            dict["autumnLeaves"] = CreateUrpLitMat("Mat_AutumnLeaves", new Color(0.92f, 0.42f, 0.16f), 0f, 0.3f);
            dict["winterTree"] = CreateUrpLitMat("Mat_WinterCanopy", new Color(0.66f, 0.85f, 0.96f), 0f, 0.5f);
            dict["winterRoof"] = CreateUrpLitMat("Mat_WinterRoof", new Color(0.32f, 0.52f, 0.68f), 0.1f, 0.5f);

            dict["catOrange"] = CreateUrpLitMat("Mat_CatOrange", new Color(0.93f, 0.62f, 0.30f), 0f, 0.4f);
            dict["catCream"] = CreateUrpLitMat("Mat_CatCream", new Color(0.97f, 0.91f, 0.80f), 0f, 0.35f);
            dict["catScarf"] = CreateUrpLitMat("Mat_CatScarf", new Color(0.86f, 0.20f, 0.22f), 0f, 0.35f);
            dict["baton"] = CreateUrpLitMat("Mat_BatonCyan", new Color(0.42f, 0.92f, 1.0f), 0.2f, 0.8f, new Color(0.35f, 0.85f, 1.0f) * 1.4f);

            dict["goldNote"] = CreateUrpLitMat("Mat_GoldNote", new Color(1.0f, 0.84f, 0.25f), 0.4f, 0.8f, new Color(1.0f, 0.78f, 0.18f) * 1.6f);
            dict["shrineCyan"] = CreateUrpLitMat("Mat_ShrineCyan", new Color(0.28f, 0.88f, 1.0f), 0.2f, 0.85f, new Color(0.20f, 0.82f, 1.0f) * 1.6f);
            dict["lanternWarm"] = CreateUrpLitMat("Mat_LanternWarm", new Color(1.0f, 0.76f, 0.32f), 0f, 0.5f, new Color(1.0f, 0.65f, 0.20f) * 1.8f);
            dict["gateGold"] = CreateUrpLitMat("Mat_TempleGate", new Color(0.45f, 0.40f, 0.52f), 0.3f, 0.5f);

            dict["wisp"] = CreateUrpLitMat("Mat_ShadowWisp", new Color(0.46f, 0.18f, 0.68f), 0f, 0.4f, new Color(0.32f, 0.08f, 0.55f) * 0.8f);
            dict["caster"] = CreateUrpLitMat("Mat_DissonantCaster", new Color(0.68f, 0.16f, 0.58f), 0f, 0.45f, new Color(0.45f, 0.10f, 0.42f) * 0.8f);
            dict["shieldedEnemy"] = CreateUrpLitMat("Mat_ShieldedSpirit", new Color(0.28f, 0.24f, 0.55f), 0.2f, 0.5f);
            dict["bossShadow"] = CreateUrpLitMat("Mat_BossShadow", new Color(0.18f, 0.10f, 0.28f), 0.1f, 0.5f, new Color(0.45f, 0.12f, 0.75f) * 1.1f);
            dict["shield"] = CreateTranslucentUrpMat("Mat_TranslucentShield", new Color(0.55f, 0.25f, 0.95f, 0.38f));

            dict["particle"] = CreateParticleMat("Mat_SeasonParticle");
            return dict;
        }

        private static Material CreateUrpLitMat(string name, Color color, float metallic, float smoothness, Color? emission = null)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null && GraphicsSettings.currentRenderPipeline != null)
            {
                mat = new Material(GraphicsSettings.currentRenderPipeline.defaultMaterial);
            }
            else if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", color);
            mat.color = color;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateTranslucentUrpMat(string name, Color color)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = 3000;
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateParticleMat(string name)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Light CreateDirectionalLight()
        {
            var go = new GameObject("Directional Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.94f, 0.88f);
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(38f, -22f, 0f);
            return light;
        }

        private static void CreateGlobalPostProcessVolume()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet<Tonemapping>(out var tonemap))
                tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet<Bloom>(out var bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.55f);
            bloom.threshold.Override(0.9f);

            if (!profile.TryGet<Vignette>(out var vignette))
                vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.22f);

            EditorUtility.SetDirty(profile);

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        private static IsometricCamera CreateSideScrollCamera()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 45f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.14f, 0.13f, 0.18f);
            camGo.AddComponent<AudioListener>();

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            var sideCam = camGo.AddComponent<IsometricCamera>();
            camGo.transform.position = new Vector3(1.5f, 3.9f, -15.5f);
            camGo.transform.LookAt(new Vector3(0f, 1.3f, 0f));
            return sideCam;
        }

        private static PlayerController CreatePlayerCat(Vector3 pos, Dictionary<string, Material> mats)
        {
            var root = new GameObject("PlayerCat");
            root.transform.position = pos;

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.6f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 0.8f, 0f);

            var visuals = new GameObject("Visuals");
            visuals.transform.SetParent(root.transform, false);

            CreatePrimitiveChild("Body", PrimitiveType.Capsule, new Vector3(0f, 0.65f, 0f), new Vector3(0.75f, 0.55f, 0.75f), mats["catOrange"], visuals.transform, false);
            CreatePrimitiveChild("Head", PrimitiveType.Sphere, new Vector3(0f, 1.32f, 0.05f), new Vector3(0.68f, 0.62f, 0.65f), mats["catOrange"], visuals.transform, false);
            CreatePrimitiveChild("Ear_L", PrimitiveType.Cube, new Vector3(-0.22f, 1.72f, 0.05f), new Vector3(0.18f, 0.24f, 0.16f), mats["catCream"], visuals.transform, false);
            CreatePrimitiveChild("Ear_R", PrimitiveType.Cube, new Vector3(0.22f, 1.72f, 0.05f), new Vector3(0.18f, 0.24f, 0.16f), mats["catCream"], visuals.transform, false);
            CreatePrimitiveChild("Scarf", PrimitiveType.Cylinder, new Vector3(0f, 1.02f, 0f), new Vector3(0.62f, 0.10f, 0.62f), mats["catScarf"], visuals.transform, false);
            CreatePrimitiveChild("Tail", PrimitiveType.Capsule, new Vector3(0f, 0.55f, -0.5f), new Vector3(0.18f, 0.38f, 0.18f), mats["catOrange"], visuals.transform, false)
                .transform.localRotation = Quaternion.Euler(-48f, 0f, 0f);
            var baton = CreatePrimitiveChild("ConductorBaton", PrimitiveType.Cylinder, new Vector3(0.45f, 0.95f, 0.45f), new Vector3(0.08f, 0.45f, 0.08f), mats["baton"], visuals.transform, false);
            baton.transform.localRotation = Quaternion.Euler(55f, 0f, -15f);

            return root.AddComponent<PlayerController>();
        }

        private static void BuildBgHill(Vector3 pos, Vector3 scale, Material mat, Transform parent)
        {
            CreatePrimitiveChild("ParallaxBackdrop", PrimitiveType.Cube, pos, scale, mat, parent, false);
        }

        private static void BuildCherryTree(Vector3 pos, Material trunkMat, Material canopyMat, Transform parent)
        {
            var tree = new GameObject("SeasonalTree");
            tree.transform.SetParent(parent);
            tree.transform.position = pos;
            CreatePrimitiveChild("Trunk", PrimitiveType.Cylinder, new Vector3(0f, 1.6f, 0f), new Vector3(0.6f, 1.6f, 0.6f), trunkMat, tree.transform, false);
            CreatePrimitiveChild("CanopyMain", PrimitiveType.Sphere, new Vector3(0f, 3.8f, 0f), new Vector3(3.2f, 2.4f, 2.8f), canopyMat, tree.transform, false);
            CreatePrimitiveChild("CanopySide", PrimitiveType.Sphere, new Vector3(1.1f, 3.2f, 0.4f), new Vector3(2.2f, 1.8f, 2.0f), canopyMat, tree.transform, false);
        }

        private static void BuildLantern(Vector3 pos, Material stoneMat, Material glowMat, Transform parent)
        {
            var lantern = new GameObject("SanctuaryLantern");
            lantern.transform.SetParent(parent);
            lantern.transform.position = pos;
            CreatePrimitiveChild("Post", PrimitiveType.Cylinder, new Vector3(0f, 0.7f, 0f), new Vector3(0.32f, 0.7f, 0.32f), stoneMat, lantern.transform, false);
            CreatePrimitiveChild("Glow", PrimitiveType.Cube, new Vector3(0f, 1.55f, 0f), new Vector3(0.48f, 0.48f, 0.48f), glowMat, lantern.transform, false);
            CreatePrimitiveChild("Cap", PrimitiveType.Cube, new Vector3(0f, 1.9f, 0f), new Vector3(0.68f, 0.16f, 0.68f), stoneMat, lantern.transform, false);
        }

        private static void BuildPavilion(Vector3 pos, Material stoneMat, Material roofMat, Transform parent)
        {
            var pav = new GameObject("WinterPavilion");
            pav.transform.SetParent(parent);
            pav.transform.position = pos;
            float offset = 2.6f;
            CreatePrimitiveChild("Pillar_NW", PrimitiveType.Cylinder, new Vector3(-offset, 1.8f, offset), new Vector3(0.4f, 1.8f, 0.4f), stoneMat, pav.transform, false);
            CreatePrimitiveChild("Pillar_NE", PrimitiveType.Cylinder, new Vector3(offset, 1.8f, offset), new Vector3(0.4f, 1.8f, 0.4f), stoneMat, pav.transform, false);
            CreatePrimitiveChild("Pillar_SW", PrimitiveType.Cylinder, new Vector3(-offset, 1.8f, -offset), new Vector3(0.4f, 1.8f, 0.4f), stoneMat, pav.transform, false);
            CreatePrimitiveChild("Pillar_SE", PrimitiveType.Cylinder, new Vector3(offset, 1.8f, -offset), new Vector3(0.4f, 1.8f, 0.4f), stoneMat, pav.transform, false);
            CreatePrimitiveChild("Roof", PrimitiveType.Cube, new Vector3(0f, 3.85f, 0f), new Vector3(6.6f, 0.45f, 6.6f), roofMat, pav.transform, false);
        }

        private static void CreateFloorBlock(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
        {
            CreatePrimitiveChild(name, PrimitiveType.Cube, pos, scale, mat, parent, true);
        }

        private static void CreateZoneTrigger(string name, string locId, string display, SeasonType season, bool bossTrigger, Vector3 pos, Vector3 size, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var trig = go.AddComponent<SeasonZoneTrigger>();
            trig.Configure(locId, display, season, bossTrigger);
        }

        private static void CreateAbilityShrine(string name, Vector3 pos, AbilityType ability, Material stoneMat, Material crystalMat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var trig = go.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.radius = 2.2f;
            trig.center = new Vector3(0f, 0.8f, 0f);

            CreatePrimitiveChild("Pedestal", PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0.4f), new Vector3(1.1f, 0.45f, 1.1f), stoneMat, go.transform, false);
            var crystal = CreatePrimitiveChild("Crystal", PrimitiveType.Cube, new Vector3(0f, 1.45f, 0.4f), new Vector3(0.55f, 0.55f, 0.55f), crystalMat, go.transform, false);
            crystal.transform.localRotation = Quaternion.Euler(35f, 45f, 35f);

            var shrine = go.AddComponent<AbilityShrine>();
            shrine.Configure(ability, crystal.GetComponent<Renderer>());
        }

        private static void CreateMusicalNote(string name, Vector3 pos, NoteId noteId, SeasonType season, Material goldMat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var trig = go.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.radius = 1.4f;

            CreatePrimitiveChild("NoteHead", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.62f, 0.48f, 0.48f), goldMat, go.transform, false);
            CreatePrimitiveChild("NoteStem", PrimitiveType.Cube, new Vector3(0.24f, 0.55f, 0f), new Vector3(0.12f, 0.95f, 0.12f), goldMat, go.transform, false);
            CreatePrimitiveChild("NoteFlag", PrimitiveType.Cube, new Vector3(0.45f, 0.9f, 0f), new Vector3(0.4f, 0.16f, 0.12f), goldMat, go.transform, false);

            var pickup = go.AddComponent<MusicalNotePickup>();
            pickup.Configure(noteId, season);
        }

        private static void CreateEnemy(string name, EnemyArchetype type, Vector3 pos, Material bodyMat, Material shieldMat, float halfPatrol, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var col = go.AddComponent<CapsuleCollider>();
            col.height = 1.6f;
            col.radius = 0.55f;

            var body = CreatePrimitiveChild("Body", PrimitiveType.Capsule, Vector3.zero, new Vector3(0.95f, 0.85f, 0.95f), bodyMat, go.transform, false);
            var shield = CreatePrimitiveChild("ShieldDome", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 2.1f, shieldMat, go.transform, false);
            shield.SetActive(type == EnemyArchetype.ShieldedSpirit);

            var enemy = go.AddComponent<EnemyController>();
            enemy.Configure(type, body.GetComponent<Renderer>(), shield, halfPatrol);
        }

        private static TempleGate CreateTempleGate(Vector3 pos, Material mat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "TempleGate";
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.0f, 5.2f, 4.6f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.AddComponent<TempleGate>();
        }

        private static BossController CreateBoss(Vector3 pos, Material bodyMat, Material shieldMat, float minX, float maxX, Transform parent)
        {
            var go = new GameObject("GuardianOfSilence_Boss");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var col = go.AddComponent<CapsuleCollider>();
            col.height = 2.6f;
            col.radius = 1.15f;

            var body = CreatePrimitiveChild("BossBody", PrimitiveType.Capsule, Vector3.zero, new Vector3(1.9f, 1.35f, 1.9f), bodyMat, go.transform, false);
            CreatePrimitiveChild("BossCrown", PrimitiveType.Cube, new Vector3(0f, 1.4f, 0f), new Vector3(1.2f, 0.5f, 1.2f), bodyMat, go.transform, false);
            var shield = CreatePrimitiveChild("BossShieldDome", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 3.4f, shieldMat, go.transform, false);
            shield.SetActive(false);

            var boss = go.AddComponent<BossController>();
            boss.Configure(body.GetComponent<Renderer>(), shield, minX, maxX);
            return boss;
        }

        private static ResonanceAltar CreateResonanceAltar(Vector3 pos, Material stoneMat, Transform parent)
        {
            var go = new GameObject("ResonanceAltar");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var trig = go.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.size = new Vector3(10.5f, 4f, 4.5f);
            trig.center = new Vector3(0f, 1.5f, 0f);

            var renderers = new Renderer[4];
            float[] xs = { -3.6f, -1.2f, 1.2f, 3.6f };
            string[] names = { "Pedestal_1_Do", "Pedestal_2_Mi", "Pedestal_3_Sol", "Pedestal_4_Si" };
            for (int i = 0; i < 4; i++)
            {
                var p = CreatePrimitiveChild(names[i], PrimitiveType.Cylinder, new Vector3(xs[i], 0.65f, 0.7f), new Vector3(0.9f, 0.65f, 0.9f), stoneMat, go.transform, false);
                renderers[i] = p.GetComponent<Renderer>();
            }

            var altar = go.AddComponent<ResonanceAltar>();
            altar.Configure(renderers);
            return altar;
        }

        private static ParticleSystem CreateSeasonParticles(string name, Vector3 pos, Vector3 boxScale, Color color, Material particleMat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 4.5f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startColor = color;
            main.gravityModifier = 0.08f;

            var emission = ps.emission;
            emission.rateOverTime = 28f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxScale;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (rend != null) rend.sharedMaterial = particleMat;
            return ps;
        }

        private static GameObject CreatePrimitiveChild(string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat, Transform parent, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static void BuildHudCanvas()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("HUDCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            var hud = canvasGo.AddComponent<ArpeggioHUD>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Top-Left Musical Staff Panel
            var staffPanel = CreatePanel("TopLeft_MusicalStaff", canvasGo.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -24f), new Vector2(440f, 118f), new Color(0.08f, 0.09f, 0.14f, 0.78f));

            var zoneText = CreateText("ZoneSeasonText", staffPanel.transform, font, "Central Courtyard (0/4 Notes)",
                new Vector2(16f, -12f), new Vector2(410f, 30f), 20, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.58f));

            var noteIcons = new Image[4];
            var noteLabels = new Text[4];
            string[] noteNames = { "Do\nSpring", "Mi\nSummer", "Sol\nAutumn", "Si\nWinter" };
            for (int i = 0; i < 4; i++)
            {
                var slot = CreatePanel($"NoteSlot_{i}", staffPanel.transform,
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(16f + i * 102f, 12f), new Vector2(92f, 58f), new Color(0.14f, 0.16f, 0.22f, 0.9f));
                noteIcons[i] = slot.GetComponent<Image>();
                noteLabels[i] = CreateText($"NoteLabel_{i}", slot.transform, font, noteNames[i],
                    Vector2.zero, new Vector2(92f, 58f), 15, TextAnchor.MiddleCenter, Color.white);
                StretchToFill(noteLabels[i].rectTransform);
            }

            // Bottom-Center Ori-Style HUD (5 Life Cells | 4 Abilities | 5 Energy Cells)
            var bottomBar = CreatePanel("BottomCenter_OriHUD", canvasGo.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 22f), new Vector2(820f, 96f), new Color(0.07f, 0.08f, 0.13f, 0.80f));

            var lifeImgs = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var cell = CreatePanel($"LifeCell_{i}", bottomBar.transform,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(22f + i * 38f, 0f), new Vector2(28f, 28f), new Color(0.28f, 0.92f, 0.48f));
                cell.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                lifeImgs[i] = cell.GetComponent<Image>();
            }

            var skillImgs = new Image[4];
            var skillTxts = new Text[4];
            string[] skillNames = { "Slash\nLMB", "Dash\nShift", "Arc\nRMB", "Smash\nQ" };
            for (int i = 0; i < 4; i++)
            {
                var slot = CreatePanel($"AbilitySlot_{i}", bottomBar.transform,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-126f + i * 84f, 0f), new Vector2(72f, 72f), new Color(0.20f, 0.38f, 0.56f, 0.95f));
                skillImgs[i] = slot.GetComponent<Image>();
                skillTxts[i] = CreateText($"SkillLabel_{i}", slot.transform, font, skillNames[i],
                    Vector2.zero, new Vector2(72f, 72f), 15, TextAnchor.MiddleCenter, Color.white);
                StretchToFill(skillTxts[i].rectTransform);
            }

            var energyImgs = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var cell = CreatePanel($"EnergyCell_{i}", bottomBar.transform,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-190f + i * 38f, 0f), new Vector2(28f, 28f), new Color(0.24f, 0.78f, 1.0f));
                cell.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                energyImgs[i] = cell.GetComponent<Image>();
            }

            // Bottom-Right Compact Controls Legend
            var controlsBar = CreatePanel("BottomRight_Controls", canvasGo.transform,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 22f), new Vector2(460f, 64f), new Color(0.07f, 0.08f, 0.13f, 0.72f));
            var controlsTxt = CreateText("ControlsText", controlsBar.transform, font,
                "A/D Move | Space Jump | LMB Slash | Shift Dash\nRMB Arc | Q Smash | E Interact | R Reset",
                Vector2.zero, new Vector2(440f, 56f), 14, TextAnchor.MiddleCenter, new Color(0.85f, 0.88f, 0.94f));
            StretchToFill(controlsTxt.rectTransform);

            // Top-Center Boss HP Bar
            var bossPanel = CreatePanel("TopCenter_BossPanel", canvasGo.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(560f, 74f), new Color(0.09f, 0.06f, 0.14f, 0.85f));
            var bossName = CreateText("BossName", bossPanel.transform, font, "Guardian of Silence (12/12)",
                new Vector2(0f, -8f), new Vector2(520f, 26f), 20, TextAnchor.MiddleCenter, new Color(0.9f, 0.75f, 1f));
            CenterTopRect(bossName.rectTransform, new Vector2(0f, -6f), new Vector2(520f, 26f));

            var hpBg = CreatePanel("BossHpBg", bossPanel.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -4f), new Vector2(500f, 16f), new Color(0.18f, 0.12f, 0.24f, 1f));
            var hpFillObj = CreatePanel("BossHpFill", hpBg.transform,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.75f, 0.22f, 0.88f, 1f));
            var hpFillImg = hpFillObj.GetComponent<Image>();
            hpFillImg.type = Image.Type.Filled;
            hpFillImg.fillMethod = Image.FillMethod.Horizontal;
            StretchToFill(hpFillImg.rectTransform);

            var bossShield = CreateText("BossShieldText", bossPanel.transform, font, "",
                new Vector2(0f, -50f), new Vector2(520f, 22f), 15, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f));
            CenterTopRect(bossShield.rectTransform, new Vector2(0f, -50f), new Vector2(520f, 22f));
            bossPanel.SetActive(false);

            // Context Prompt & Toast Messages
            var promptObj = new GameObject("PromptText", typeof(RectTransform), typeof(Text));
            promptObj.transform.SetParent(canvasGo.transform, false);
            var promptRt = promptObj.GetComponent<RectTransform>();
            promptRt.anchorMin = new Vector2(0.5f, 0f);
            promptRt.anchorMax = new Vector2(0.5f, 0f);
            promptRt.pivot = new Vector2(0.5f, 0f);
            promptRt.anchoredPosition = new Vector2(0f, 132f);
            promptRt.sizeDelta = new Vector2(780f, 38f);
            var promptTxt = promptObj.GetComponent<Text>();
            promptTxt.font = font;
            promptTxt.fontSize = 22;
            promptTxt.alignment = TextAnchor.MiddleCenter;
            promptTxt.color = new Color(0.45f, 0.96f, 1f);

            var toastObj = new GameObject("ToastText", typeof(RectTransform), typeof(Text));
            toastObj.transform.SetParent(canvasGo.transform, false);
            var toastRt = toastObj.GetComponent<RectTransform>();
            toastRt.anchorMin = new Vector2(0.5f, 1f);
            toastRt.anchorMax = new Vector2(0.5f, 1f);
            toastRt.pivot = new Vector2(0.5f, 1f);
            toastRt.anchoredPosition = new Vector2(0f, -112f);
            toastRt.sizeDelta = new Vector2(900f, 44f);
            var toastTxt = toastObj.GetComponent<Text>();
            toastTxt.font = font;
            toastTxt.fontSize = 22;
            toastTxt.alignment = TextAnchor.MiddleCenter;
            toastTxt.color = new Color(1f, 0.92f, 0.62f);

            // Victory Banner
            var victoryPanel = CreatePanel("VictoryPanel", canvasGo.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(680f, 200f), new Color(0.08f, 0.10f, 0.16f, 0.92f));
            var vTitle = CreateText("VictoryTitle", victoryPanel.transform, font,
                "HARMONY RESTORED!\nVivaldi's Four Seasons resound across the Sanctuary.\n\nPress [R] to Reset Prototype",
                Vector2.zero, new Vector2(640f, 170f), 24, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.45f));
            StretchToFill(vTitle.rectTransform);
            victoryPanel.SetActive(false);

            hud.BindReferences(zoneText, noteIcons, noteLabels, lifeImgs, energyImgs, skillImgs, skillTxts,
                bossPanel, bossName, hpFillImg, bossShield, promptTxt, toastTxt, victoryPanel);
        }

        private static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static Text CreateText(string name, Transform parent, Font font, string content, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var txt = go.GetComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            return txt;
        }

        private static void CenterTopRect(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void StretchToFill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
