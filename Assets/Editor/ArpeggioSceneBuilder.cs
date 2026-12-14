using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Arpeggio.Editor
{
    /// <summary>
    /// Builds the showcase 2.5D "Arpeggio: Four Seasons" demo scene using custom URP stylized shaders,
    /// procedural 3D meshes, multi-layer parallax mountains & foreground silhouettes, combat juice,
    /// floating enemy HP bars, and a full Title / Controls / Pause / Victory demo shell.
    /// </summary>
    public static class ArpeggioSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainPrototype.unity";
        private const string MaterialsDir = "Assets/Materials";
        private const string TexturesDir = "Assets/Textures";
        private const string SettingsDir = "Assets/Settings";
        private const string VolumeProfilePath = "Assets/Settings/ArpeggioPostProcess.asset";

        [MenuItem("Arpeggio/Rebuild MainPrototype Scene")]
        public static void BuildMainPrototypeScene()
        {
            EnsureDirectories();
            SetHighestDesktopQualityTier();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Procedural Textures, 3D Meshes & Custom URP Shader Materials
            var textures = CreateProceduralTextures();
            var meshes = ArpeggioMeshFactory.CreateOrLoadAllMeshes();
            var mats = CreateMaterials(textures);
            ConfigurePaletteSkybox();

            // 2. Lighting, Post-Processing Volume, Animated Sky Backdrop & 2.5D Camera
            var dirLight = CreateDirectionalLight();
            var globalVol = CreateGlobalPostProcessVolume();
            var skyBackdrop = CreateSkyBackdrop(mats["skyBackdrop"]);
            var cam = CreateSideScrollCamera();

            // 3. Managers
            var managersRoot = new GameObject("_Managers");
            var gm = managersRoot.AddComponent<GameManager>();
            managersRoot.AddComponent<SeasonalMusicManager>();
            var atmo = managersRoot.AddComponent<SeasonAtmosphereManager>();
            var feel = managersRoot.AddComponent<GameFeelManager>();

            // 4. 2.5D Four Seasons World (Left -> Right along +X, Z = 0 lane)
            var worldRoot = new GameObject("SanctuaryWorld_25D");

            // --- Central Courtyard (x: -10..12) ---
            var courtyardParent = new GameObject("00_CentralCourtyard");
            courtyardParent.transform.SetParent(worldRoot.transform);
            BuildGroundedPlatform("Courtyard_Floor", new Vector3(1f, 0f, 0f), 22f, 4.6f, 6.5f, mats["courtyard"], mats["stoneFoundation"], courtyardParent.transform);
            CreateFloorBlock("Courtyard_LeftWall", new Vector3(-10.5f, 3.5f, 0f), new Vector3(1.2f, 8f, 4.6f), mats["stone"], courtyardParent.transform);
            CreateZoneTrigger("Trigger_Courtyard", "CentralCourtyard", "Central Courtyard", SeasonType.Courtyard, false,
                new Vector3(1f, 3.5f, 0f), new Vector3(20f, 8f, 5f), courtyardParent.transform);
            BuildLantern(new Vector3(-5f, 0f, -1.8f), mats["stone"], mats["lanternWarm"], courtyardParent.transform, true);
            BuildLantern(new Vector3(7f, 0f, 1.9f), mats["stone"], mats["lanternWarm"], courtyardParent.transform, true);
            BuildStylizedTree(new Vector3(-4.5f, 0f, 4.8f), 1.15f, mats["trunk"], mats["cherryBlossom"], meshes["blossom"], courtyardParent.transform);
            BuildStylizedTree(new Vector3(5.5f, 0f, 7.2f), 1.3f, mats["trunk"], mats["cherryBlossom"], meshes["blossom"], courtyardParent.transform);
            BuildParallaxMountain("Mtn_Courtyard_Near", new Vector3(1f, -0.5f, 16f), Vector3.one, mats["bgSpring"], meshes["mountain"], courtyardParent.transform);
            BuildParallaxMountain("Mtn_Courtyard_Far", new Vector3(4f, 0.5f, 24f), new Vector3(1.3f, 1.35f, 1f), mats["bgFar"], meshes["mountain"], courtyardParent.transform);
            BuildForegroundSilhouette("Fg_Branch_Courtyard", new Vector3(-6.5f, 4.6f, -3.1f), new Vector3(3.4f, 0.55f, 0.4f), mats["fgSilhouette"], courtyardParent.transform);
            BuildToriiGate(new Vector3(12f, 0f, 0f), mats["toriiWood"], mats["stone"], meshes["arch"], courtyardParent.transform);

            // --- Zone 1: Spring Garden / La Primavera (x: 12..44) ---
            var springParent = new GameObject("01_Zone1_Garden_Spring");
            springParent.transform.SetParent(worldRoot.transform);
            BuildGroundedPlatform("Spring_Ground", new Vector3(28f, 0f, 0f), 32f, 4.6f, 6.5f, mats["springGrass"], mats["stoneFoundation"], springParent.transform);
            BuildFloatingLedge("Spring_Ledge_1", new Vector3(31f, 2.35f, 0f), 5.5f, 3.6f, mats["springGrass"], mats["stone"], springParent.transform);
            BuildFloatingLedge("Spring_Ledge_Note", new Vector3(38.5f, 3.85f, 0f), 5.8f, 3.6f, mats["springGrass"], mats["stone"], springParent.transform);
            CreateZoneTrigger("Trigger_Spring", "Zone1_Garden", "Spring Garden (La Primavera)", SeasonType.Spring, false,
                new Vector3(28f, 3.5f, 0f), new Vector3(31f, 9f, 5f), springParent.transform);

            BuildStylizedTree(new Vector3(16.5f, 0f, 4.4f), 1.25f, mats["trunk"], mats["cherryBlossom"], meshes["blossom"], springParent.transform);
            BuildStylizedTree(new Vector3(26f, 0f, 6.8f), 1.45f, mats["trunk"], mats["cherryBlossom"], meshes["blossom"], springParent.transform);
            BuildStylizedTree(new Vector3(36.5f, 0f, 4.8f), 1.2f, mats["trunk"], mats["cherryBlossom"], meshes["blossom"], springParent.transform);
            BuildLantern(new Vector3(14f, 0f, -1.9f), mats["stone"], mats["lanternWarm"], springParent.transform, true);
            BuildParallaxMountain("Mtn_Spring_Near", new Vector3(28f, -0.5f, 16f), Vector3.one * 1.05f, mats["bgSpring"], meshes["mountain"], springParent.transform);
            BuildParallaxMountain("Mtn_Spring_Far", new Vector3(32f, 0.5f, 24f), new Vector3(1.35f, 1.4f, 1f), mats["bgFar"], meshes["mountain"], springParent.transform);
            BuildForegroundSilhouette("Fg_Branch_Spring", new Vector3(29f, 5.8f, -3.1f), new Vector3(4.0f, 0.5f, 0.4f), mats["fgSilhouette"], springParent.transform);
            BuildToriiGate(new Vector3(44f, 0f, 0f), mats["toriiWood"], mats["stone"], meshes["arch"], springParent.transform);

            CreateAbilityShrine("Shrine_WindDash", new Vector3(21.5f, 0f, 0f), AbilityType.WindDash, mats["stone"], mats["shrineCyan"], meshes["crystal"], springParent.transform);
            var wispS1 = CreateEnemy("ShadowWisp_Spring_1", EnemyArchetype.ShadowWisp, new Vector3(27f, 0.86f, 0f), mats["wisp"], mats["eyeGlow"], mats["shield"], mats["hpFill"], mats["hpBg"], 2.8f, springParent.transform);
            var wispS2 = CreateEnemy("ShadowWisp_Spring_2", EnemyArchetype.ShadowWisp, new Vector3(39.5f, 0.86f, 0f), mats["wisp"], mats["eyeGlow"], mats["shield"], mats["hpFill"], mats["hpBg"], 2.8f, springParent.transform);
            CreateMusicalNote("Note_Do_Spring", new Vector3(38.5f, 5.15f, 0f), NoteId.Do, SeasonType.Spring, mats["goldNote"], mats["shield"],
                new[] { wispS1, wispS2 }, null, "Sealed! Defeat the Spring Shadow Wisps to awaken Spring.", springParent.transform);

            CreateMelodyShard("Shard_Spring_1", new Vector3(17f, 1.2f, 0f), SeasonType.Spring, 0, mats["goldNote"], springParent.transform);
            CreateMelodyShard("Shard_Spring_2", new Vector3(24.5f, 1.2f, 0f), SeasonType.Spring, 1, mats["goldNote"], springParent.transform);
            CreateMelodyShard("Shard_Spring_3", new Vector3(31f, 3.55f, 0f), SeasonType.Spring, 2, mats["goldNote"], springParent.transform);
            CreateMelodyShard("Shard_Spring_4", new Vector3(34.8f, 4.4f, 0f), SeasonType.Spring, 3, mats["goldNote"], springParent.transform);
            var springFx = CreateSeasonParticles("Particles_SpringPetals", new Vector3(28f, 7.5f, 0f), new Vector3(32f, 1f, 8f), new Color(1f, 0.72f, 0.85f), mats["particle"], springParent.transform);

            // --- Zone 2: Summer Bridge / L'Estate (x: 44..80, 7.2u chasm x: 52..59.2) ---
            var summerParent = new GameObject("02_Zone2_Bridge_Summer");
            summerParent.transform.SetParent(worldRoot.transform);
            BuildGroundedPlatform("Summer_Bridge_West", new Vector3(48f, 0f, 0f), 8f, 4.4f, 6.5f, mats["summerStone"], mats["stoneFoundation"], summerParent.transform);
            BuildBridgePier(new Vector3(51.4f, -3.5f, 0f), mats["stoneFoundation"], summerParent.transform);
            BuildBridgePier(new Vector3(59.8f, -3.5f, 0f), mats["stoneFoundation"], summerParent.transform);
            CreateWaterStream("Summer_Stream", new Vector3(55.6f, -3.2f, 0.8f), new Vector3(14f, 0.4f, 12f), mats["waterStream"], summerParent.transform);
            BuildArchSupport(new Vector3(55.6f, -3.2f, 2.2f), mats["stoneFoundation"], meshes["arch"], summerParent.transform);

            BuildGroundedPlatform("Summer_Bridge_East", new Vector3(69.6f, 0f, 0f), 20.8f, 4.4f, 6.5f, mats["summerSand"], mats["stoneFoundation"], summerParent.transform);
            BuildFloatingLedge("Summer_Ledge_Note", new Vector3(76f, 2.4f, 0f), 5.8f, 3.6f, mats["summerStone"], mats["stone"], summerParent.transform);
            CreateZoneTrigger("Trigger_Summer", "Zone2_Bridge", "Summer Bridge (L'Estate)", SeasonType.Summer, false,
                new Vector3(62f, 3.5f, 0f), new Vector3(35f, 10f, 5f), summerParent.transform);

            BuildLantern(new Vector3(51f, 0f, 1.9f), mats["stone"], mats["lanternWarm"], summerParent.transform, true);
            BuildLantern(new Vector3(60.2f, 0f, 1.9f), mats["stone"], mats["lanternWarm"], summerParent.transform, true);
            BuildParallaxMountain("Mtn_Summer_Near", new Vector3(63f, -0.5f, 16f), Vector3.one * 1.1f, mats["bgSummer"], meshes["mountain"], summerParent.transform);
            BuildParallaxMountain("Mtn_Summer_Far", new Vector3(66f, 0.6f, 24f), new Vector3(1.35f, 1.45f, 1f), mats["bgFar"], meshes["mountain"], summerParent.transform);
            BuildToriiGate(new Vector3(80f, 0f, 0f), mats["toriiWood"], mats["stone"], meshes["arch"], summerParent.transform);

            CreateAbilityShrine("Shrine_SpiritArc", new Vector3(63.5f, 0f, 0f), AbilityType.SpiritArc, mats["stone"], mats["shrineCyan"], meshes["crystal"], summerParent.transform);
            var summerBell = CreateResonanceBell("Bell_Summer_Mi", new Vector3(72.5f, 5.8f, 0f), NoteId.Mi, mats["goldNote"], mats["stone"], summerParent.transform);
            CreateMusicalNote("Note_Mi_Summer", new Vector3(76f, 3.7f, 0f), NoteId.Mi, SeasonType.Summer, mats["goldNote"], mats["shield"],
                null, summerBell, "Sealed! Shoot the high Golden Bell above with Spirit Arc [RMB]!", summerParent.transform);
            CreateEnemy("DissonantCaster_Summer_1", EnemyArchetype.DissonantCaster, new Vector3(68.5f, 0.86f, 0f), mats["caster"], mats["eyeGlow"], mats["shield"], mats["hpFill"], mats["hpBg"], 2.8f, summerParent.transform);
            CreateEnemy("DissonantCaster_Summer_2", EnemyArchetype.DissonantCaster, new Vector3(75.5f, 0.86f, 0f), mats["caster"], mats["eyeGlow"], mats["shield"], mats["hpFill"], mats["hpBg"], 2.5f, summerParent.transform);

            CreateMelodyShard("Shard_Summer_1", new Vector3(53.2f, 2.2f, 0f), SeasonType.Summer, 0, mats["goldNote"], summerParent.transform);
            CreateMelodyShard("Shard_Summer_2", new Vector3(55.6f, 2.5f, 0f), SeasonType.Summer, 1, mats["goldNote"], summerParent.transform);
            CreateMelodyShard("Shard_Summer_3", new Vector3(58.0f, 2.2f, 0f), SeasonType.Summer, 2, mats["goldNote"], summerParent.transform);
            CreateMelodyShard("Shard_Summer_4", new Vector3(72.5f, 3.6f, 0f), SeasonType.Summer, 3, mats["goldNote"], summerParent.transform);
            var summerFx = CreateSeasonParticles("Particles_SummerSun", new Vector3(62f, 7.5f, 0f), new Vector3(34f, 1f, 8f), new Color(1f, 0.90f, 0.45f), mats["particle"], summerParent.transform);

            // --- Zone 3: Autumn Lanterns / L'Autunno (x: 80..116) ---
            var autumnParent = new GameObject("03_Zone3_Lanterns_Autumn");
            autumnParent.transform.SetParent(worldRoot.transform);
            BuildGroundedPlatform("Autumn_Ground", new Vector3(98f, 0f, 0f), 36f, 4.6f, 6.5f, mats["autumnFloor"], mats["stoneFoundation"], autumnParent.transform);
            BuildFloatingLedge("Autumn_Ledge_Mid", new Vector3(103f, 2.35f, 0f), 5.5f, 3.6f, mats["autumnFloor"], mats["stone"], autumnParent.transform);
            BuildFloatingLedge("Autumn_Ledge_Note", new Vector3(110f, 3.85f, 0f), 5.8f, 3.6f, mats["autumnFloor"], mats["stone"], autumnParent.transform);
            CreateZoneTrigger("Trigger_Autumn", "Zone3_Lanterns", "Autumn Lanterns (L'Autunno)", SeasonType.Autumn, false,
                new Vector3(98f, 3.5f, 0f), new Vector3(35f, 9f, 5f), autumnParent.transform);

            BuildStylizedTree(new Vector3(85f, 0f, 4.8f), 1.3f, mats["trunk"], mats["autumnLeaves"], meshes["blossom"], autumnParent.transform);
            BuildStylizedTree(new Vector3(99f, 0f, 6.5f), 1.45f, mats["trunk"], mats["autumnLeaves"], meshes["blossom"], autumnParent.transform);
            BuildStylizedTree(new Vector3(112f, 0f, 4.8f), 1.25f, mats["trunk"], mats["autumnLeaves"], meshes["blossom"], autumnParent.transform);
            BuildLantern(new Vector3(83f, 0f, -1.9f), mats["stone"], mats["lanternWarm"], autumnParent.transform, true);
            BuildLantern(new Vector3(95f, 0f, 1.9f), mats["stone"], mats["lanternWarm"], autumnParent.transform, true);
            BuildLantern(new Vector3(107f, 0f, -1.9f), mats["stone"], mats["lanternWarm"], autumnParent.transform, true);
            BuildParallaxMountain("Mtn_Autumn_Near", new Vector3(98f, -0.5f, 16f), Vector3.one * 1.15f, mats["bgAutumn"], meshes["mountain"], autumnParent.transform);
            BuildParallaxMountain("Mtn_Autumn_Far", new Vector3(101f, 0.5f, 24f), new Vector3(1.35f, 1.4f, 1f), mats["bgFar"], meshes["mountain"], autumnParent.transform);
            BuildForegroundSilhouette("Fg_Pillar_Autumn", new Vector3(92f, 2.5f, -3.1f), new Vector3(0.45f, 5.2f, 0.45f), mats["fgSilhouette"], autumnParent.transform);
            BuildToriiGate(new Vector3(116f, 0f, 0f), mats["toriiWood"], mats["stone"], meshes["arch"], autumnParent.transform);

            CreateAbilityShrine("Shrine_ChordSmash", new Vector3(88f, 0f, 0f), AbilityType.ChordSmash, mats["stone"], mats["shrineCyan"], meshes["crystal"], autumnParent.transform);
            var shieldedA1 = CreateEnemy("ShieldedSpirit_Autumn", EnemyArchetype.ShieldedSpirit, new Vector3(96f, 0.86f, 0f), mats["shieldedEnemy"], mats["eyeGlow"], mats["shield"], mats["hpFill"], mats["hpBg"], 3.2f, autumnParent.transform);
            var wispA2 = CreateEnemy("ShadowWisp_Autumn", EnemyArchetype.ShadowWisp, new Vector3(108f, 0.86f, 0f), mats["wisp"], mats["eyeGlow"], mats["shield"], mats["hpFill"], mats["hpBg"], 3.2f, autumnParent.transform);
            CreateMusicalNote("Note_Sol_Autumn", new Vector3(110f, 5.15f, 0f), NoteId.Sol, SeasonType.Autumn, mats["goldNote"], mats["shield"],
                new[] { shieldedA1, wispA2 }, null, "Sealed! Shatter the Shielded Spirit [Q] and clear Autumn!", autumnParent.transform);

            CreateMelodyShard("Shard_Autumn_1", new Vector3(84.5f, 1.2f, 0f), SeasonType.Autumn, 0, mats["goldNote"], autumnParent.transform);
            CreateMelodyShard("Shard_Autumn_2", new Vector3(92f, 1.2f, 0f), SeasonType.Autumn, 1, mats["goldNote"], autumnParent.transform);
            CreateMelodyShard("Shard_Autumn_3", new Vector3(103f, 3.55f, 0f), SeasonType.Autumn, 2, mats["goldNote"], autumnParent.transform);
            CreateMelodyShard("Shard_Autumn_4", new Vector3(106.5f, 4.4f, 0f), SeasonType.Autumn, 3, mats["goldNote"], autumnParent.transform);
            var autumnFx = CreateSeasonParticles("Particles_AutumnLeaves", new Vector3(98f, 7.5f, 0f), new Vector3(36f, 1f, 8f), new Color(0.95f, 0.46f, 0.16f), mats["particle"], autumnParent.transform);

            // --- Zone 4: Winter Pavilion / L'Inverno (x: 116..150) ---
            var winterParent = new GameObject("04_Zone4_Pavilion_Winter");
            winterParent.transform.SetParent(worldRoot.transform);
            BuildGroundedPlatform("Winter_Ground", new Vector3(133f, 0f, 0f), 34f, 4.6f, 6.5f, mats["winterFloor"], mats["stoneFoundation"], winterParent.transform);
            BuildFloatingLedge("Winter_Ledge_1", new Vector3(135f, 2.35f, 0f), 5.2f, 3.6f, mats["winterFloor"], mats["stone"], winterParent.transform);
            BuildFloatingLedge("Winter_Ledge_Note", new Vector3(142.5f, 3.85f, 0f), 5.8f, 3.6f, mats["winterFloor"], mats["stone"], winterParent.transform);
            CreateZoneTrigger("Trigger_Winter", "Zone4_Pavilion", "Winter Pavilion (L'Inverno)", SeasonType.Winter, false,
                new Vector3(133f, 3.5f, 0f), new Vector3(33f, 9f, 5f), winterParent.transform);

            BuildPavilion(new Vector3(138f, 0f, 4.6f), mats["stone"], mats["winterRoof"], winterParent.transform);
            BuildStylizedTree(new Vector3(122f, 0f, 5.2f), 1.3f, mats["trunk"], mats["winterTree"], meshes["blossom"], winterParent.transform);
            BuildStylizedTree(new Vector3(147f, 0f, 5.2f), 1.35f, mats["trunk"], mats["winterTree"], meshes["blossom"], winterParent.transform);
            BuildParallaxMountain("Mtn_Winter_Near", new Vector3(133f, -0.5f, 16f), Vector3.one * 1.15f, mats["bgWinter"], meshes["mountain"], winterParent.transform);
            BuildParallaxMountain("Mtn_Winter_Far", new Vector3(135f, 0.5f, 24f), new Vector3(1.35f, 1.45f, 1f), mats["bgFar"], meshes["mountain"], winterParent.transform);

            var wispW1 = CreateEnemy("ShadowWisp_Winter", EnemyArchetype.ShadowWisp, new Vector3(126f, 0.86f, 0f), mats["wisp"], mats["eyeGlow"], mats["shield"], mats["hpFill"], mats["hpBg"], 3.5f, winterParent.transform);
            var casterW2 = CreateEnemy("DissonantCaster_Winter", EnemyArchetype.DissonantCaster, new Vector3(139f, 0.86f, 0f), mats["caster"], mats["eyeGlow"], mats["shield"], mats["hpFill"], mats["hpBg"], 3.0f, winterParent.transform);
            CreateMusicalNote("Note_Si_Winter", new Vector3(142.5f, 5.15f, 0f), NoteId.Si, SeasonType.Winter, mats["goldNote"], mats["shield"],
                new[] { wispW1, casterW2 }, null, "Sealed! Defeat the Winter Spirits to unseal Note Si!", winterParent.transform);

            CreateMelodyShard("Shard_Winter_1", new Vector3(121f, 1.2f, 0f), SeasonType.Winter, 0, mats["goldNote"], winterParent.transform);
            CreateMelodyShard("Shard_Winter_2", new Vector3(130f, 1.2f, 0f), SeasonType.Winter, 1, mats["goldNote"], winterParent.transform);
            CreateMelodyShard("Shard_Winter_3", new Vector3(135f, 3.55f, 0f), SeasonType.Winter, 2, mats["goldNote"], winterParent.transform);
            CreateMelodyShard("Shard_Winter_4", new Vector3(139f, 4.4f, 0f), SeasonType.Winter, 3, mats["goldNote"], winterParent.transform);
            var winterFx = CreateSeasonParticles("Particles_WinterSnow", new Vector3(133f, 7.5f, 0f), new Vector3(34f, 1f, 8f), new Color(0.86f, 0.96f, 1f), mats["particle"], winterParent.transform);

            // --- Temple Gate & Boss Arena (x: 150..188) ---
            var bossParent = new GameObject("05_BossArena_Sanctum");
            bossParent.transform.SetParent(worldRoot.transform);
            BuildToriiGate(new Vector3(150.5f, 0f, 0f), mats["gateGold"], mats["silenceFloor"], meshes["arch"], bossParent.transform);
            var gate = CreateTempleGate(new Vector3(151f, 2.5f, 0f), mats["gateGold"], bossParent.transform);
            BuildGroundedPlatform("BossArena_Floor", new Vector3(169f, 0f, 0f), 38f, 5.4f, 6.5f, mats["silenceFloor"], mats["stoneFoundation"], bossParent.transform);
            CreateFloorBlock("BossArena_RightWall", new Vector3(188.5f, 3.5f, 0f), new Vector3(1.2f, 8f, 5.4f), mats["silenceFloor"], bossParent.transform);
            CreateZoneTrigger("Trigger_BossArena", "BossArena", "Sanctum of Silence", SeasonType.Silence, true,
                new Vector3(170f, 3.5f, 0f), new Vector3(34f, 9f, 5f), bossParent.transform);

            BuildPointLight("BossSanctumLight", new Vector3(169f, 5.5f, -1.5f), new Color(0.65f, 0.35f, 1f), 4.5f, 18f, bossParent.transform);
            var bossCtrl = CreateBoss(new Vector3(168f, 1.8f, 0f), mats["bossShadow"], mats["eyeGlow"], mats["shield"], meshes["crystal"], 154f, 182f, bossParent.transform);
            var altar = CreateResonanceAltar(new Vector3(179.5f, 0f, 0f), mats["stone"], bossParent.transform);

            // Configure Trilight & Sky Shader Profiles (including Global Volume for muted-to-vibrant awakening)
            atmo.ConfigureProfiles(dirLight, skyBackdrop.GetComponent<Renderer>(), globalVol, new[]
            {
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Courtyard,
                    displayTitle = "Central Courtyard",
                    directionalLightColor = new Color(1.0f, 0.94f, 0.86f),
                    lightIntensity = 1.25f,
                    ambientSkyColor = new Color(0.62f, 0.65f, 0.82f),
                    ambientEquatorColor = new Color(0.55f, 0.48f, 0.52f),
                    ambientGroundColor = new Color(0.28f, 0.24f, 0.22f),
                    skyTopColor = new Color(0.36f, 0.44f, 0.72f),
                    skyMidColor = new Color(0.82f, 0.64f, 0.76f),
                    skyHorizonColor = new Color(1.0f, 0.90f, 0.82f),
                    skySunColor = new Color(1.0f, 0.94f, 0.78f),
                    fogColor = new Color(0.88f, 0.82f, 0.86f),
                    fogDensity = 0.0055f
                },
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Spring,
                    displayTitle = "Spring Garden (La Primavera)",
                    directionalLightColor = new Color(1.0f, 0.90f, 0.93f),
                    lightIntensity = 1.35f,
                    ambientSkyColor = new Color(0.75f, 0.68f, 0.84f),
                    ambientEquatorColor = new Color(0.66f, 0.52f, 0.58f),
                    ambientGroundColor = new Color(0.28f, 0.32f, 0.24f),
                    skyTopColor = new Color(0.46f, 0.56f, 0.86f),
                    skyMidColor = new Color(0.95f, 0.68f, 0.82f),
                    skyHorizonColor = new Color(1.0f, 0.90f, 0.92f),
                    skySunColor = new Color(1.0f, 0.94f, 0.84f),
                    fogColor = new Color(0.94f, 0.82f, 0.88f),
                    fogDensity = 0.006f,
                    ambientParticles = springFx
                },
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Summer,
                    displayTitle = "Summer Bridge (L'Estate)",
                    directionalLightColor = new Color(1.0f, 0.91f, 0.68f),
                    lightIntensity = 1.48f,
                    ambientSkyColor = new Color(0.62f, 0.76f, 0.95f),
                    ambientEquatorColor = new Color(0.68f, 0.58f, 0.40f),
                    ambientGroundColor = new Color(0.35f, 0.28f, 0.18f),
                    skyTopColor = new Color(0.22f, 0.52f, 0.88f),
                    skyMidColor = new Color(0.72f, 0.78f, 0.64f),
                    skyHorizonColor = new Color(1.0f, 0.88f, 0.56f),
                    skySunColor = new Color(1.0f, 0.96f, 0.72f),
                    fogColor = new Color(0.95f, 0.86f, 0.66f),
                    fogDensity = 0.0055f,
                    ambientParticles = summerFx
                },
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Autumn,
                    displayTitle = "Autumn Lanterns (L'Autunno)",
                    directionalLightColor = new Color(1.0f, 0.74f, 0.46f),
                    lightIntensity = 1.25f,
                    ambientSkyColor = new Color(0.68f, 0.52f, 0.48f),
                    ambientEquatorColor = new Color(0.60f, 0.38f, 0.28f),
                    ambientGroundColor = new Color(0.28f, 0.18f, 0.14f),
                    skyTopColor = new Color(0.38f, 0.24f, 0.46f),
                    skyMidColor = new Color(0.84f, 0.44f, 0.30f),
                    skyHorizonColor = new Color(1.0f, 0.72f, 0.42f),
                    skySunColor = new Color(1.0f, 0.76f, 0.38f),
                    fogColor = new Color(0.86f, 0.60f, 0.44f),
                    fogDensity = 0.007f,
                    ambientParticles = autumnFx
                },
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Winter,
                    displayTitle = "Winter Pavilion (L'Inverno)",
                    directionalLightColor = new Color(0.80f, 0.90f, 1.0f),
                    lightIntensity = 1.18f,
                    ambientSkyColor = new Color(0.50f, 0.66f, 0.88f),
                    ambientEquatorColor = new Color(0.42f, 0.52f, 0.65f),
                    ambientGroundColor = new Color(0.22f, 0.28f, 0.36f),
                    skyTopColor = new Color(0.18f, 0.30f, 0.52f),
                    skyMidColor = new Color(0.44f, 0.62f, 0.82f),
                    skyHorizonColor = new Color(0.82f, 0.92f, 1.0f),
                    skySunColor = new Color(0.88f, 0.96f, 1.0f),
                    fogColor = new Color(0.75f, 0.86f, 0.96f),
                    fogDensity = 0.0075f,
                    ambientParticles = winterFx
                },
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Silence,
                    displayTitle = "Sanctum of Silence",
                    directionalLightColor = new Color(0.66f, 0.58f, 0.84f),
                    lightIntensity = 0.90f,
                    ambientSkyColor = new Color(0.32f, 0.24f, 0.48f),
                    ambientEquatorColor = new Color(0.24f, 0.18f, 0.34f),
                    ambientGroundColor = new Color(0.12f, 0.10f, 0.18f),
                    skyTopColor = new Color(0.08f, 0.06f, 0.16f),
                    skyMidColor = new Color(0.22f, 0.14f, 0.36f),
                    skyHorizonColor = new Color(0.38f, 0.24f, 0.52f),
                    skySunColor = new Color(0.75f, 0.45f, 1.0f),
                    fogColor = new Color(0.24f, 0.18f, 0.34f),
                    fogDensity = 0.010f
                },
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Restored,
                    displayTitle = "Four Seasons Harmony Restored",
                    directionalLightColor = new Color(1.0f, 0.95f, 0.78f),
                    lightIntensity = 1.55f,
                    ambientSkyColor = new Color(0.80f, 0.78f, 0.92f),
                    ambientEquatorColor = new Color(0.72f, 0.65f, 0.50f),
                    ambientGroundColor = new Color(0.34f, 0.30f, 0.24f),
                    skyTopColor = new Color(0.40f, 0.60f, 0.92f),
                    skyMidColor = new Color(0.96f, 0.78f, 0.84f),
                    skyHorizonColor = new Color(1.0f, 0.95f, 0.76f),
                    skySunColor = new Color(1.0f, 0.96f, 0.70f),
                    fogColor = new Color(0.98f, 0.92f, 0.82f),
                    fogDensity = 0.004f,
                    ambientParticles = springFx
                }
            });

            // 5. Stylized Animated Player Cat Hero
            var playerCtrl = CreatePlayerCat(new Vector3(0f, 0.5f, 0f), mats, meshes["slashArc"]);
            cam.SetTarget(playerCtrl.transform, skyBackdrop.transform);
            gm.ConfigureSceneRefs(gate, bossCtrl, altar, playerCtrl, 16);

            // 6. Full Demo Shell + Ori HUD + Floating Text Layer
            var floatingLayer = BuildHudAndDemoShell(mats["baton"]);
            feel.Configure(floatingLayer, mats["baton"]);

            // 7. Save Scene & Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Arpeggio] Showcase 2.5D Demo scene built successfully at " + ScenePath);
        }

        private static void EnsureDirectories()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory(MaterialsDir);
            Directory.CreateDirectory(TexturesDir);
            Directory.CreateDirectory(SettingsDir);
        }

        private static void SetHighestDesktopQualityTier()
        {
            int count = QualitySettings.names.Length;
            if (count > 0) QualitySettings.SetQualityLevel(count - 1, true);
        }

        // --- Procedural Painterly Textures ---
        private static Dictionary<string, Texture2D> CreateProceduralTextures()
        {
            var dict = new Dictionary<string, Texture2D>();
            dict["cobble"] = GenerateCobbleTexture("Tex_Cobblestone");
            dict["terrain"] = GenerateMottledTexture("Tex_Terrain", 256, 12f, 0.18f);
            dict["bark"] = GenerateBarkTexture("Tex_Bark");
            dict["foliage"] = GenerateMottledTexture("Tex_Foliage", 256, 20f, 0.22f);
            dict["sanctum"] = GenerateSanctumTexture("Tex_SanctumStone");
            AssetDatabase.Refresh();
            return dict;
        }

        private static Texture2D SavePngTexture(string name, Texture2D tex, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            string path = $"{TexturesDir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.wrapMode = wrap;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Texture2D GenerateCobbleTexture(string name)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int row = y / 32;
                    int offset = (row % 2) * 32;
                    int lx = (x + offset) % 64;
                    int ly = y % 32;
                    bool mortar = lx < 3 || ly < 3;
                    float n = Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
                    float v = mortar ? 0.58f : Mathf.Lerp(0.84f, 1.0f, n);
                    tex.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            }
            tex.Apply();
            return SavePngTexture(name, tex);
        }

        private static Texture2D GenerateMottledTexture(string name, int size, float freq, float contrast)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size * freq;
                    float v = (float)y / size * freq;
                    float n = Mathf.PerlinNoise(u, v) * 0.65f + Mathf.PerlinNoise(u * 2.3f + 11f, v * 2.3f + 7f) * 0.35f;
                    float shade = 1f - contrast * (1f - n);
                    tex.SetPixel(x, y, new Color(shade, shade, shade, 1f));
                }
            }
            tex.Apply();
            return SavePngTexture(name, tex);
        }

        private static Texture2D GenerateBarkTexture(string name)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float streak = Mathf.PerlinNoise(x * 0.22f, y * 0.03f);
                    float shade = Mathf.Lerp(0.68f, 1.0f, streak);
                    tex.SetPixel(x, y, new Color(shade, shade * 0.96f, shade * 0.92f, 1f));
                }
            }
            tex.Apply();
            return SavePngTexture(name, tex);
        }

        private static Texture2D GenerateSanctumTexture(string name)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool trim = (x % 64 < 3) || (y % 64 < 3);
                    float n = Mathf.PerlinNoise(x * 0.06f, y * 0.06f);
                    float v = trim ? 0.62f : Mathf.Lerp(0.80f, 1.0f, n);
                    tex.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            }
            tex.Apply();
            return SavePngTexture(name, tex);
        }

        // --- Custom Shader Materials ---
        private static Dictionary<string, Material> CreateMaterials(Dictionary<string, Texture2D> tex)
        {
            var dict = new Dictionary<string, Material>();
            Color warmRim = new Color(1.0f, 0.94f, 0.82f);
            Color coolShadow = new Color(0.45f, 0.42f, 0.58f);

            dict["courtyard"] = CreateStylizedLitMat("Mat_CourtyardStone", new Color(0.76f, 0.74f, 0.70f), coolShadow, warmRim, 0.25f, tex["cobble"], new Vector2(4f, 1f));
            dict["stoneFoundation"] = CreateStylizedLitMat("Mat_StoneFoundation", new Color(0.36f, 0.34f, 0.40f), new Color(0.22f, 0.20f, 0.30f), warmRim, 0.15f, tex["cobble"], new Vector2(4f, 2f));
            dict["springGrass"] = CreateStylizedLitMat("Mat_SpringGrass", new Color(0.46f, 0.76f, 0.44f), new Color(0.32f, 0.52f, 0.44f), new Color(0.85f, 1f, 0.75f), 0.30f, tex["terrain"], new Vector2(6f, 1f));
            dict["summerStone"] = CreateStylizedLitMat("Mat_SummerBridge", new Color(0.86f, 0.75f, 0.50f), new Color(0.58f, 0.44f, 0.36f), warmRim, 0.32f, tex["cobble"], new Vector2(3f, 1f));
            dict["summerSand"] = CreateStylizedLitMat("Mat_SummerIsland", new Color(0.89f, 0.77f, 0.44f), new Color(0.62f, 0.46f, 0.32f), warmRim, 0.28f, tex["terrain"], new Vector2(5f, 1f));
            dict["autumnFloor"] = CreateStylizedLitMat("Mat_AutumnFloor", new Color(0.74f, 0.42f, 0.24f), new Color(0.46f, 0.24f, 0.24f), new Color(1f, 0.75f, 0.45f), 0.30f, tex["terrain"], new Vector2(6f, 1f));
            dict["winterFloor"] = CreateStylizedLitMat("Mat_WinterSnow", new Color(0.85f, 0.92f, 0.99f), new Color(0.48f, 0.62f, 0.82f), Color.white, 0.45f, tex["terrain"], new Vector2(6f, 1f));
            dict["silenceFloor"] = CreateStylizedLitMat("Mat_SilenceStone", new Color(0.24f, 0.21f, 0.32f), new Color(0.12f, 0.10f, 0.20f), new Color(0.65f, 0.45f, 0.95f), 0.35f, tex["sanctum"], new Vector2(6f, 1f));

            dict["stone"] = CreateStylizedLitMat("Mat_PillarStone", new Color(0.58f, 0.57f, 0.60f), coolShadow, warmRim, 0.28f, tex["cobble"], Vector2.one);
            dict["toriiWood"] = CreateStylizedLitMat("Mat_ToriiWood", new Color(0.68f, 0.22f, 0.20f), new Color(0.40f, 0.14f, 0.20f), warmRim, 0.35f, tex["bark"], Vector2.one);
            dict["trunk"] = CreateStylizedLitMat("Mat_TreeTrunk", new Color(0.38f, 0.25f, 0.18f), new Color(0.24f, 0.16f, 0.18f), warmRim, 0.20f, tex["bark"], new Vector2(1f, 2f));
            dict["cherryBlossom"] = CreateStylizedLitMat("Mat_CherryBlossom", new Color(0.99f, 0.68f, 0.81f), new Color(0.68f, 0.42f, 0.60f), new Color(1f, 0.90f, 0.96f), 0.55f, tex["foliage"], Vector2.one);
            dict["autumnLeaves"] = CreateStylizedLitMat("Mat_AutumnLeaves", new Color(0.95f, 0.44f, 0.16f), new Color(0.62f, 0.24f, 0.22f), new Color(1f, 0.78f, 0.40f), 0.50f, tex["foliage"], Vector2.one);
            dict["winterTree"] = CreateStylizedLitMat("Mat_WinterCanopy", new Color(0.68f, 0.86f, 0.98f), new Color(0.42f, 0.58f, 0.78f), Color.white, 0.55f, tex["foliage"], Vector2.one);
            dict["winterRoof"] = CreateStylizedLitMat("Mat_WinterRoof", new Color(0.32f, 0.52f, 0.68f), new Color(0.18f, 0.30f, 0.48f), Color.white, 0.40f, tex["sanctum"], Vector2.one);

            dict["bgSpring"] = CreateStylizedLitMat("Mat_BgSpringHill", new Color(0.74f, 0.62f, 0.74f), new Color(0.55f, 0.48f, 0.66f), warmRim, 0.18f, tex["terrain"], new Vector2(3f, 2f));
            dict["bgSummer"] = CreateStylizedLitMat("Mat_BgSummerHill", new Color(0.84f, 0.70f, 0.48f), new Color(0.60f, 0.48f, 0.40f), warmRim, 0.18f, tex["terrain"], new Vector2(3f, 2f));
            dict["bgAutumn"] = CreateStylizedLitMat("Mat_BgAutumnHill", new Color(0.68f, 0.44f, 0.34f), new Color(0.48f, 0.30f, 0.32f), warmRim, 0.18f, tex["terrain"], new Vector2(3f, 2f));
            dict["bgWinter"] = CreateStylizedLitMat("Mat_BgWinterHill", new Color(0.64f, 0.76f, 0.88f), new Color(0.45f, 0.56f, 0.72f), Color.white, 0.22f, tex["terrain"], new Vector2(3f, 2f));
            dict["bgFar"] = CreateStylizedLitMat("Mat_BgFarRidge", new Color(0.56f, 0.58f, 0.72f), new Color(0.46f, 0.48f, 0.64f), warmRim, 0.12f, null, null);
            dict["fgSilhouette"] = CreateStylizedLitMat("Mat_FgSilhouette", new Color(0.14f, 0.12f, 0.18f), new Color(0.10f, 0.08f, 0.14f), new Color(0.35f, 0.32f, 0.45f), 0.15f, null, null);

            dict["catOrange"] = CreateStylizedLitMat("Mat_CatOrange", new Color(0.94f, 0.58f, 0.26f), new Color(0.64f, 0.36f, 0.24f), new Color(1f, 0.92f, 0.72f), 0.70f, tex["foliage"], Vector2.one);
            dict["catCream"] = CreateStylizedLitMat("Mat_CatCream", new Color(0.98f, 0.93f, 0.84f), new Color(0.72f, 0.66f, 0.62f), Color.white, 0.55f);
            dict["catPink"] = CreateStylizedLitMat("Mat_CatInnerEar", new Color(0.96f, 0.64f, 0.70f), new Color(0.72f, 0.44f, 0.52f), Color.white, 0.35f);
            dict["catDark"] = CreateStylizedLitMat("Mat_CatDarkAccent", new Color(0.14f, 0.12f, 0.16f), new Color(0.08f, 0.06f, 0.12f), warmRim, 0.25f);
            dict["catScarf"] = CreateStylizedLitMat("Mat_CatScarf", new Color(0.88f, 0.20f, 0.24f), new Color(0.52f, 0.10f, 0.18f), new Color(1f, 0.65f, 0.60f), 0.65f);
            dict["baton"] = CreateStylizedLitMat("Mat_BatonCyan", new Color(0.42f, 0.94f, 1.0f), new Color(0.2f, 0.6f, 0.8f), Color.white, 0.8f, null, null, new Color(0.35f, 0.90f, 1.0f) * 1.9f);

            dict["goldNote"] = CreateStylizedLitMat("Mat_GoldNote", new Color(1.0f, 0.84f, 0.25f), new Color(0.72f, 0.48f, 0.14f), Color.white, 0.9f, null, null, new Color(1.0f, 0.78f, 0.18f) * 2.0f);
            dict["shrineCyan"] = CreateStylizedLitMat("Mat_ShrineCyan", new Color(0.28f, 0.88f, 1.0f), new Color(0.16f, 0.52f, 0.72f), Color.white, 0.9f, null, null, new Color(0.22f, 0.82f, 1.0f) * 1.9f);
            dict["lanternWarm"] = CreateStylizedLitMat("Mat_LanternWarm", new Color(1.0f, 0.78f, 0.34f), new Color(0.75f, 0.45f, 0.20f), Color.white, 0.6f, null, null, new Color(1.0f, 0.68f, 0.22f) * 2.1f);
            dict["gateGold"] = CreateStylizedLitMat("Mat_TempleGate", new Color(0.48f, 0.42f, 0.56f), new Color(0.24f, 0.20f, 0.34f), warmRim, 0.45f, tex["sanctum"], Vector2.one);

            dict["wisp"] = CreateStylizedLitMat("Mat_ShadowWisp", new Color(0.44f, 0.16f, 0.66f), new Color(0.20f, 0.08f, 0.34f), new Color(0.95f, 0.45f, 1f), 0.95f, null, null, new Color(0.30f, 0.08f, 0.52f) * 0.9f);
            dict["caster"] = CreateStylizedLitMat("Mat_DissonantCaster", new Color(0.68f, 0.16f, 0.58f), new Color(0.34f, 0.08f, 0.34f), new Color(1f, 0.55f, 0.90f), 0.95f, null, null, new Color(0.45f, 0.10f, 0.42f) * 0.9f);
            dict["shieldedEnemy"] = CreateStylizedLitMat("Mat_ShieldedSpirit", new Color(0.26f, 0.24f, 0.56f), new Color(0.14f, 0.12f, 0.34f), new Color(0.65f, 0.80f, 1f), 0.85f, tex["sanctum"], Vector2.one);
            dict["bossShadow"] = CreateStylizedLitMat("Mat_BossShadow", new Color(0.16f, 0.09f, 0.26f), new Color(0.08f, 0.04f, 0.16f), new Color(0.88f, 0.42f, 1f), 1.15f, null, null, new Color(0.45f, 0.12f, 0.75f) * 1.2f);
            dict["eyeGlow"] = CreateStylizedLitMat("Mat_EyeGlow", new Color(1.0f, 0.86f, 0.98f), Color.white, Color.white, 0.5f, null, null, new Color(1.0f, 0.45f, 0.95f) * 2.6f);

            dict["hpFill"] = CreateStylizedLitMat("Mat_EnemyHpFill", new Color(0.95f, 0.24f, 0.36f), Color.red, Color.white, 0f, null, null, new Color(0.95f, 0.2f, 0.3f) * 1.4f);
            dict["hpBg"] = CreateStylizedLitMat("Mat_EnemyHpBg", new Color(0.12f, 0.10f, 0.16f), Color.black, Color.black, 0f);

            dict["shield"] = CreateTranslucentUrpMat("Mat_TranslucentShield", new Color(0.55f, 0.25f, 0.95f, 0.34f));
            dict["waterStream"] = CreateCustomShaderMat("Mat_WaterStream", "Arpeggio/StylizedWater");
            dict["skyBackdrop"] = CreateCustomShaderMat("Mat_SkyBackdrop", "Arpeggio/SkyBackdrop");
            dict["particle"] = CreateParticleMat("Mat_SeasonParticle");
            return dict;
        }

        private static Material CreateStylizedLitMat(string name, Color baseColor, Color shadowColor, Color rimColor, float rimStrength, Texture2D baseMap = null, Vector2? tiling = null, Color? emission = null)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Arpeggio/StylizedLit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.color = baseColor;
            if (mat.HasProperty("_ShadowColor")) mat.SetColor("_ShadowColor", shadowColor);
            if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", rimColor);
            if (mat.HasProperty("_RimStrength")) mat.SetFloat("_RimStrength", rimStrength);
            if (mat.HasProperty("_RimPower")) mat.SetFloat("_RimPower", 3.2f);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission ?? Color.black);

            if (baseMap != null)
            {
                mat.SetTexture("_BaseMap", baseMap);
                mat.mainTexture = baseMap;
                if (tiling.HasValue) mat.mainTextureScale = tiling.Value;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateCustomShaderMat(string name, string shaderName)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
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

        private static void ConfigurePaletteSkybox()
        {
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null) return;

            string path = $"{MaterialsDir}/Mat_SanctuarySky.mat";
            var skyMat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (skyMat == null)
            {
                skyMat = new Material(skyShader);
                AssetDatabase.CreateAsset(skyMat, path);
            }
            skyMat.SetColor("_SkyTint", new Color(0.68f, 0.62f, 0.82f));
            skyMat.SetColor("_GroundColor", new Color(0.40f, 0.34f, 0.38f));
            skyMat.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(skyMat);
            RenderSettings.skybox = skyMat;
        }

        private static Light CreateDirectionalLight()
        {
            var go = new GameObject("Directional Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.94f, 0.86f);
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(40f, -26f, 0f);
            return light;
        }

        private static Volume CreateGlobalPostProcessVolume()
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
            bloom.intensity.Override(0.45f);
            bloom.threshold.Override(0.92f);

            if (!profile.TryGet<Vignette>(out var vignette))
                vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.24f);

            if (!profile.TryGet<ColorAdjustments>(out var colorAdj))
                colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.saturation.Override(10f);
            colorAdj.contrast.Override(8f);

            if (!profile.TryGet<WhiteBalance>(out var wb))
                wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(6f);

            EditorUtility.SetDirty(profile);

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            return vol;
        }

        private static GameObject CreateSkyBackdrop(Material skyMat)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "SkyBackdrop";
            quad.transform.position = new Vector3(1.5f, 7.9f, 32f);
            quad.transform.localScale = new Vector3(115f, 54f, 1f);
            var col = quad.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var r = quad.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = skyMat;
            return quad;
        }

        private static IsometricCamera CreateSideScrollCamera()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 45f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            var sideCam = camGo.AddComponent<IsometricCamera>();
            camGo.transform.position = new Vector3(1.5f, 3.9f, -15.5f);
            camGo.transform.LookAt(new Vector3(0f, 1.3f, 0f));
            return sideCam;
        }

        // --- Stylized Cat Hero ---
        private static PlayerController CreatePlayerCat(Vector3 pos, Dictionary<string, Material> mats, Mesh slashArcMesh)
        {
            var root = new GameObject("PlayerCat");
            root.transform.position = pos;

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.6f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 0.8f, 0f);
            cc.skinWidth = 0.03f;

            var visuals = new GameObject("Visuals");
            visuals.transform.SetParent(root.transform, false);

            CreatePrimitiveChild("Body", PrimitiveType.Capsule, new Vector3(0f, 0.66f, 0f), new Vector3(0.70f, 0.46f, 0.72f), mats["catOrange"], visuals.transform, false);
            CreatePrimitiveChild("Belly", PrimitiveType.Sphere, new Vector3(0f, 0.62f, 0.16f), new Vector3(0.50f, 0.52f, 0.46f), mats["catCream"], visuals.transform, false);

            CreatePrimitiveChild("Paw_FL", PrimitiveType.Sphere, new Vector3(-0.20f, 0.16f, 0.18f), new Vector3(0.22f, 0.24f, 0.24f), mats["catCream"], visuals.transform, false);
            CreatePrimitiveChild("Paw_FR", PrimitiveType.Sphere, new Vector3(0.20f, 0.16f, 0.18f), new Vector3(0.22f, 0.24f, 0.24f), mats["catCream"], visuals.transform, false);
            CreatePrimitiveChild("Paw_BL", PrimitiveType.Sphere, new Vector3(-0.20f, 0.16f, -0.18f), new Vector3(0.22f, 0.24f, 0.24f), mats["catOrange"], visuals.transform, false);
            CreatePrimitiveChild("Paw_BR", PrimitiveType.Sphere, new Vector3(0.20f, 0.16f, -0.18f), new Vector3(0.22f, 0.24f, 0.24f), mats["catOrange"], visuals.transform, false);

            var head = new GameObject("HeadGroup").transform;
            head.SetParent(visuals.transform, false);
            head.localPosition = new Vector3(0f, 1.32f, 0.04f);

            CreatePrimitiveChild("Head", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.72f, 0.64f, 0.68f), mats["catOrange"], head, false);
            CreatePrimitiveChild("Muzzle", PrimitiveType.Sphere, new Vector3(0f, -0.10f, 0.28f), new Vector3(0.36f, 0.26f, 0.24f), mats["catCream"], head, false);
            CreatePrimitiveChild("Nose", PrimitiveType.Cube, new Vector3(0f, -0.04f, 0.39f), new Vector3(0.08f, 0.07f, 0.06f), mats["catDark"], head, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            CreatePrimitiveChild("Eye_L", PrimitiveType.Sphere, new Vector3(-0.15f, 0.06f, 0.30f), new Vector3(0.11f, 0.13f, 0.08f), mats["catDark"], head, false);
            CreatePrimitiveChild("Eye_R", PrimitiveType.Sphere, new Vector3(0.15f, 0.06f, 0.30f), new Vector3(0.11f, 0.13f, 0.08f), mats["catDark"], head, false);
            CreatePrimitiveChild("EyeDot_L", PrimitiveType.Sphere, new Vector3(-0.14f, 0.09f, 0.34f), new Vector3(0.04f, 0.04f, 0.03f), mats["catCream"], head, false);
            CreatePrimitiveChild("EyeDot_R", PrimitiveType.Sphere, new Vector3(0.16f, 0.09f, 0.34f), new Vector3(0.04f, 0.04f, 0.03f), mats["catCream"], head, false);

            var earL = CreatePrimitiveChild("Ear_L", PrimitiveType.Cube, new Vector3(-0.24f, 0.38f, 0f), new Vector3(0.22f, 0.30f, 0.12f), mats["catOrange"], head, false);
            earL.transform.localRotation = Quaternion.Euler(0f, 0f, 16f);
            CreatePrimitiveChild("EarInner_L", PrimitiveType.Cube, new Vector3(0f, 0f, 0.25f), new Vector3(0.55f, 0.6f, 0.4f), mats["catPink"], earL.transform, false);

            var earR = CreatePrimitiveChild("Ear_R", PrimitiveType.Cube, new Vector3(0.24f, 0.38f, 0f), new Vector3(0.22f, 0.30f, 0.12f), mats["catOrange"], head, false);
            earR.transform.localRotation = Quaternion.Euler(0f, 0f, -16f);
            CreatePrimitiveChild("EarInner_R", PrimitiveType.Cube, new Vector3(0f, 0f, 0.25f), new Vector3(0.55f, 0.6f, 0.4f), mats["catPink"], earR.transform, false);

            CreatePrimitiveChild("ScarfCollar", PrimitiveType.Cylinder, new Vector3(0f, 1.00f, 0.02f), new Vector3(0.62f, 0.09f, 0.62f), mats["catScarf"], visuals.transform, false);
            var scarfPivot = new GameObject("ScarfPivot").transform;
            scarfPivot.SetParent(visuals.transform, false);
            scarfPivot.localPosition = new Vector3(0f, 0.98f, -0.25f);
            CreatePrimitiveChild("ScarfRibbon", PrimitiveType.Cube, new Vector3(0f, -0.18f, -0.12f), new Vector3(0.20f, 0.42f, 0.07f), mats["catScarf"], scarfPivot, false);

            var tailPivot = new GameObject("TailPivot").transform;
            tailPivot.SetParent(visuals.transform, false);
            tailPivot.localPosition = new Vector3(0f, 0.45f, -0.28f);
            CreatePrimitiveChild("Tail", PrimitiveType.Capsule, new Vector3(0f, 0.30f, 0f), new Vector3(0.16f, 0.34f, 0.16f), mats["catOrange"], tailPivot, false);
            CreatePrimitiveChild("TailTip", PrimitiveType.Sphere, new Vector3(0f, 0.62f, 0f), new Vector3(0.18f, 0.18f, 0.18f), mats["catCream"], tailPivot, false);

            var batonPivot = new GameObject("BatonPivot").transform;
            batonPivot.SetParent(visuals.transform, false);
            batonPivot.localPosition = new Vector3(0.42f, 0.78f, 0.25f);
            CreatePrimitiveChild("ConductorBaton", PrimitiveType.Cylinder, new Vector3(0f, 0.32f, 0f), new Vector3(0.07f, 0.42f, 0.07f), mats["baton"], batonPivot, false);
            CreatePrimitiveChild("BatonTip", PrimitiveType.Sphere, new Vector3(0f, 0.72f, 0f), new Vector3(0.16f, 0.16f, 0.16f), mats["baton"], batonPivot, false);
            BuildPointLight("HeroBatonLight", new Vector3(0.45f, 1.25f, 0.4f), new Color(0.45f, 0.92f, 1f), 1.6f, 6f, visuals.transform);

            var anim = root.AddComponent<CatProceduralAnimator>();
            anim.Configure(visuals.transform, tailPivot, scarfPivot, batonPivot);

            var pc = root.AddComponent<PlayerController>();
            pc.ConfigureVfx(slashArcMesh, mats["baton"]);
            return pc;
        }

        // --- World Architecture & Sculpted Meshes ---
        private static GameObject CreateMeshObj(string name, Mesh mesh, Vector3 localPos, Vector3 localScale, Material mat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static void BuildGroundedPlatform(string name, Vector3 topCenter, float width, float depth, float foundationHeight, Material topMat, Material baseMat, Transform parent)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent);
            CreatePrimitiveChild("TopCap", PrimitiveType.Cube, new Vector3(topCenter.x, topCenter.y - 0.18f, topCenter.z),
                new Vector3(width, 0.36f, depth), topMat, group.transform, true);
            CreatePrimitiveChild("Foundation", PrimitiveType.Cube, new Vector3(topCenter.x, topCenter.y - 0.36f - foundationHeight * 0.5f, topCenter.z),
                new Vector3(width - 0.16f, foundationHeight, depth - 0.25f), baseMat, group.transform, true);
        }

        private static void BuildFloatingLedge(string name, Vector3 topCenter, float width, float depth, Material topMat, Material rimMat, Transform parent)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent);
            CreatePrimitiveChild("LedgeTop", PrimitiveType.Cube, new Vector3(topCenter.x, topCenter.y - 0.14f, topCenter.z),
                new Vector3(width, 0.28f, depth), topMat, group.transform, true);
            CreatePrimitiveChild("LedgeUnder", PrimitiveType.Cube, new Vector3(topCenter.x, topCenter.y - 0.42f, topCenter.z),
                new Vector3(width * 0.88f, 0.34f, depth * 0.86f), rimMat, group.transform, true);
        }

        private static void BuildBridgePier(Vector3 pos, Material stoneMat, Transform parent)
        {
            CreatePrimitiveChild("BridgePier", PrimitiveType.Cube, pos, new Vector3(1.6f, 7f, 3.8f), stoneMat, parent, false);
        }

        private static void CreateWaterStream(string name, Vector3 pos, Vector3 scale, Material waterMat, Transform parent)
        {
            CreatePrimitiveChild(name, PrimitiveType.Cube, pos, scale, waterMat, parent, false);
        }

        private static void BuildArchSupport(Vector3 pos, Material mat, Mesh archMesh, Transform parent)
        {
            var arch = CreateMeshObj("BridgeStoneArch", archMesh, pos, new Vector3(1.45f, 1.15f, 1.4f), mat, parent);
            arch.transform.localRotation = Quaternion.identity;
        }

        private static void BuildParallaxMountain(string name, Vector3 pos, Vector3 scale, Material mat, Mesh mtnMesh, Transform parent)
        {
            CreateMeshObj(name, mtnMesh, pos, scale, mat, parent);
        }

        private static void BuildForegroundSilhouette(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent)
        {
            CreatePrimitiveChild(name, PrimitiveType.Cube, pos, scale, mat, parent, false);
        }

        private static void BuildToriiGate(Vector3 pos, Material beamMat, Material baseMat, Mesh archMesh, Transform parent)
        {
            var gate = new GameObject("SanctuaryToriiGate");
            gate.transform.SetParent(parent);
            gate.transform.position = pos;
            CreatePrimitiveChild("Pillar_Back", PrimitiveType.Cylinder, new Vector3(0f, 2.7f, 2.6f), new Vector3(0.45f, 2.7f, 0.45f), beamMat, gate.transform, false);
            CreatePrimitiveChild("Pillar_Front", PrimitiveType.Cylinder, new Vector3(0f, 2.7f, -2.6f), new Vector3(0.45f, 2.7f, 0.45f), beamMat, gate.transform, false);
            CreatePrimitiveChild("Base_Back", PrimitiveType.Cube, new Vector3(0f, 0.25f, 2.6f), new Vector3(0.8f, 0.5f, 0.8f), baseMat, gate.transform, false);
            CreatePrimitiveChild("Base_Front", PrimitiveType.Cube, new Vector3(0f, 0.25f, -2.6f), new Vector3(0.8f, 0.5f, 0.8f), baseMat, gate.transform, false);
            CreatePrimitiveChild("CrossBeam", PrimitiveType.Cube, new Vector3(0f, 4.7f, 0f), new Vector3(0.55f, 0.36f, 6.0f), beamMat, gate.transform, false);
            CreatePrimitiveChild("TopRoof", PrimitiveType.Cube, new Vector3(0f, 5.5f, 0f), new Vector3(0.85f, 0.42f, 6.8f), baseMat, gate.transform, false);
            var arch = CreateMeshObj("GateArchCrown", archMesh, new Vector3(0f, 3.6f, 0f), new Vector3(1.1f, 0.72f, 1.0f), baseMat, gate.transform);
            arch.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        }

        private static void BuildStylizedTree(Vector3 pos, float scale, Material trunkMat, Material canopyMat, Mesh blossomMesh, Transform parent)
        {
            var tree = new GameObject("SeasonalTree");
            tree.transform.SetParent(parent);
            tree.transform.position = pos;
            tree.transform.localScale = Vector3.one * scale;
            CreatePrimitiveChild("Trunk", PrimitiveType.Cylinder, new Vector3(0f, 1.6f, 0f), new Vector3(0.55f, 1.6f, 0.55f), trunkMat, tree.transform, false);
            CreatePrimitiveChild("Branch_L", PrimitiveType.Cylinder, new Vector3(-0.6f, 2.6f, 0f), new Vector3(0.28f, 0.9f, 0.28f), trunkMat, tree.transform, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 32f);
            CreateMeshObj("CanopyMain", blossomMesh, new Vector3(0f, 3.9f, 0f), new Vector3(2.9f, 2.2f, 2.6f), canopyMat, tree.transform);
            CreateMeshObj("CanopyLeft", blossomMesh, new Vector3(-1.3f, 3.4f, 0.3f), new Vector3(2.0f, 1.6f, 1.8f), canopyMat, tree.transform);
            CreateMeshObj("CanopyRight", blossomMesh, new Vector3(1.2f, 3.2f, -0.2f), new Vector3(1.9f, 1.5f, 1.7f), canopyMat, tree.transform);
        }

        private static void BuildLantern(Vector3 pos, Material stoneMat, Material glowMat, Transform parent, bool addLight)
        {
            var lantern = new GameObject("SanctuaryLantern");
            lantern.transform.SetParent(parent);
            lantern.transform.position = pos;
            CreatePrimitiveChild("Base", PrimitiveType.Cube, new Vector3(0f, 0.15f, 0f), new Vector3(0.58f, 0.3f, 0.58f), stoneMat, lantern.transform, false);
            CreatePrimitiveChild("Post", PrimitiveType.Cylinder, new Vector3(0f, 0.85f, 0f), new Vector3(0.28f, 0.7f, 0.28f), stoneMat, lantern.transform, false);
            CreatePrimitiveChild("Glow", PrimitiveType.Cube, new Vector3(0f, 1.68f, 0f), new Vector3(0.48f, 0.52f, 0.48f), glowMat, lantern.transform, false);
            CreatePrimitiveChild("Cap", PrimitiveType.Cube, new Vector3(0f, 2.05f, 0f), new Vector3(0.76f, 0.18f, 0.76f), stoneMat, lantern.transform, false);
            if (addLight)
            {
                BuildPointLight("LanternLight", new Vector3(0f, 1.7f, 0f), new Color(1f, 0.74f, 0.35f), 2.2f, 8.5f, lantern.transform);
            }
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
            CreatePrimitiveChild("RoofLower", PrimitiveType.Cube, new Vector3(0f, 3.85f, 0f), new Vector3(6.8f, 0.35f, 6.8f), roofMat, pav.transform, false);
            CreatePrimitiveChild("RoofUpper", PrimitiveType.Cube, new Vector3(0f, 4.35f, 0f), new Vector3(4.6f, 0.45f, 4.6f), roofMat, pav.transform, false);
        }

        private static void BuildPointLight(string name, Vector3 localPos, Color color, float intensity, float range, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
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

        private static void CreateAbilityShrine(string name, Vector3 pos, AbilityType ability, Material stoneMat, Material crystalMat, Mesh crystalMesh, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var trig = go.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.radius = 2.3f;
            trig.center = new Vector3(0f, 0.8f, 0f);

            // Placed cleanly behind the Z=0 gameplay lane so the cat never clips into the pedestal!
            CreatePrimitiveChild("Pedestal", PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 1.55f), new Vector3(1.25f, 0.45f, 1.25f), stoneMat, go.transform, false);
            var crystal = CreateMeshObj("Crystal", crystalMesh, new Vector3(0f, 1.6f, 1.55f), Vector3.one * 0.72f, crystalMat, go.transform);
            crystal.AddComponent<AmbientBobAndSpin>().Configure(0.14f, 2.2f, new Vector3(0f, 70f, 0f));
            BuildPointLight("ShrineLight", new Vector3(0f, 1.6f, 1.55f), new Color(0.3f, 0.88f, 1f), 2.5f, 7f, go.transform);

            var shrine = go.AddComponent<AbilityShrine>();
            shrine.Configure(ability, crystal.GetComponent<Renderer>());
        }

        private static ResonanceBell CreateResonanceBell(string name, Vector3 pos, NoteId noteId, Material bellMat, Material frameMat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.1f;

            CreatePrimitiveChild("BellMount", PrimitiveType.Cube, new Vector3(0f, 0.9f, 0.8f), new Vector3(0.4f, 0.4f, 1.8f), frameMat, go.transform, false);
            var bellBody = CreatePrimitiveChild("BellBody", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.05f, 0.65f, 1.05f), frameMat, go.transform, false);
            CreatePrimitiveChild("BellClapper", PrimitiveType.Sphere, new Vector3(0f, -0.55f, 0f), Vector3.one * 0.34f, bellMat, go.transform, false);
            BuildPointLight("BellLight", Vector3.zero, new Color(1f, 0.85f, 0.35f), 2.2f, 7f, go.transform);

            var bell = go.AddComponent<ResonanceBell>();
            bell.Configure(bellBody.GetComponent<Renderer>(), noteId);
            return bell;
        }

        private static void CreateMelodyShard(string name, Vector3 pos, SeasonType season, int step, Material goldMat, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var trig = go.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.radius = 0.9f;

            CreatePrimitiveChild("ShardCore", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.36f, 0.30f, 0.30f), goldMat, go.transform, false);
            CreatePrimitiveChild("ShardStem", PrimitiveType.Cube, new Vector3(0.14f, 0.30f, 0f), new Vector3(0.08f, 0.52f, 0.08f), goldMat, go.transform, false);

            var shard = go.AddComponent<MelodyShardPickup>();
            shard.Configure(season, step);
        }

        private static void CreateMusicalNote(string name, Vector3 pos, NoteId noteId, SeasonType season, Material goldMat, Material sealMat, EnemyController[] reqEnemies, ResonanceBell reqBell, string sealedHint, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var trig = go.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.radius = 1.45f;

            CreatePrimitiveChild("NoteHead", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.64f, 0.50f, 0.50f), goldMat, go.transform, false);
            CreatePrimitiveChild("NoteStem", PrimitiveType.Cube, new Vector3(0.24f, 0.56f, 0f), new Vector3(0.12f, 0.98f, 0.12f), goldMat, go.transform, false);
            CreatePrimitiveChild("NoteFlag", PrimitiveType.Cube, new Vector3(0.46f, 0.92f, 0f), new Vector3(0.42f, 0.16f, 0.12f), goldMat, go.transform, false);
            var sealCage = CreatePrimitiveChild("SilenceSealCage", PrimitiveType.Sphere, new Vector3(0f, 0.4f, 0f), Vector3.one * 2.1f, sealMat, go.transform, false);
            BuildPointLight("NoteLight", new Vector3(0f, 0.4f, 0f), new Color(1f, 0.82f, 0.25f), 2.4f, 6.5f, go.transform);

            var pickup = go.AddComponent<MusicalNotePickup>();
            pickup.Configure(noteId, season, reqEnemies, reqBell, sealCage, sealedHint);
        }

        private static EnemyController CreateEnemy(string name, EnemyArchetype type, Vector3 pos, Material bodyMat, Material eyeMat, Material shieldMat, Material hpFillMat, Material hpBgMat, float halfPatrol, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var col = go.AddComponent<CapsuleCollider>();
            col.height = 1.6f;
            col.radius = 0.55f;

            var body = CreatePrimitiveChild("Body", PrimitiveType.Capsule, Vector3.zero, new Vector3(0.95f, 0.85f, 0.95f), bodyMat, go.transform, false);
            CreatePrimitiveChild("Eye_L", PrimitiveType.Sphere, new Vector3(-0.18f, 0.26f, 0.42f), new Vector3(0.16f, 0.16f, 0.12f), eyeMat, go.transform, false);
            CreatePrimitiveChild("Eye_R", PrimitiveType.Sphere, new Vector3(0.18f, 0.26f, 0.42f), new Vector3(0.16f, 0.16f, 0.12f), eyeMat, go.transform, false);
            CreatePrimitiveChild("Crest_L", PrimitiveType.Cube, new Vector3(-0.26f, 0.72f, 0f), new Vector3(0.18f, 0.34f, 0.18f), bodyMat, go.transform, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 20f);
            CreatePrimitiveChild("Crest_R", PrimitiveType.Cube, new Vector3(0.26f, 0.72f, 0f), new Vector3(0.18f, 0.34f, 0.18f), bodyMat, go.transform, false)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -20f);

            var shield = CreatePrimitiveChild("ShieldDome", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 2.2f, shieldMat, go.transform, false);
            shield.SetActive(type == EnemyArchetype.ShieldedSpirit);

            // World-space floating HP bar
            var hpBarRoot = new GameObject("WorldHpBar");
            hpBarRoot.transform.SetParent(go.transform, false);
            hpBarRoot.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            CreatePrimitiveChild("HpBg", PrimitiveType.Cube, Vector3.zero, new Vector3(1.36f, 0.18f, 0.05f), hpBgMat, hpBarRoot.transform, false);
            var hpFill = CreatePrimitiveChild("HpFill", PrimitiveType.Cube, new Vector3(0f, 0f, -0.02f), new Vector3(1.3f, 0.14f, 0.06f), hpFillMat, hpBarRoot.transform, false);
            var worldHp = hpBarRoot.AddComponent<EnemyWorldHpBar>();
            worldHp.Configure(hpFill.transform, 1.3f);

            var enemy = go.AddComponent<EnemyController>();
            enemy.Configure(type, body.GetComponent<Renderer>(), shield, worldHp, halfPatrol);
            return enemy;
        }

        private static TempleGate CreateTempleGate(Vector3 pos, Material mat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "TempleGate";
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.85f, 5.2f, 4.2f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.AddComponent<TempleGate>();
        }

        private static BossController CreateBoss(Vector3 pos, Material bodyMat, Material eyeMat, Material shieldMat, Mesh crystalMesh, float minX, float maxX, Transform parent)
        {
            var go = new GameObject("GuardianOfSilence_Boss");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var col = go.AddComponent<CapsuleCollider>();
            col.height = 2.6f;
            col.radius = 1.15f;

            var body = CreatePrimitiveChild("BossBody", PrimitiveType.Capsule, Vector3.zero, new Vector3(1.9f, 1.35f, 1.9f), bodyMat, go.transform, false);
            CreatePrimitiveChild("BossCrown", PrimitiveType.Cube, new Vector3(0f, 1.45f, 0f), new Vector3(1.3f, 0.55f, 1.3f), bodyMat, go.transform, false);
            CreatePrimitiveChild("BossEye_L", PrimitiveType.Sphere, new Vector3(-0.34f, 0.45f, 0.85f), new Vector3(0.28f, 0.24f, 0.16f), eyeMat, go.transform, false);
            CreatePrimitiveChild("BossEye_R", PrimitiveType.Sphere, new Vector3(0.34f, 0.45f, 0.85f), new Vector3(0.28f, 0.24f, 0.16f), eyeMat, go.transform, false);

            var shard1 = CreateMeshObj("BossShard_L", crystalMesh, new Vector3(-1.65f, 0.5f, 0f), Vector3.one * 0.55f, eyeMat, go.transform);
            shard1.AddComponent<AmbientBobAndSpin>().Configure(0.24f, 2.5f, new Vector3(15f, 90f, 20f));
            var shard2 = CreateMeshObj("BossShard_R", crystalMesh, new Vector3(1.65f, 0.5f, 0f), Vector3.one * 0.55f, eyeMat, go.transform);
            shard2.AddComponent<AmbientBobAndSpin>().Configure(0.24f, 2.8f, new Vector3(-15f, -90f, 20f));

            var shield = CreatePrimitiveChild("BossShieldDome", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 3.5f, shieldMat, go.transform, false);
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

            CreatePrimitiveChild("AltarDais", PrimitiveType.Cube, new Vector3(0f, 0.12f, 1.5f), new Vector3(9.6f, 0.24f, 2.4f), stoneMat, go.transform, false);

            var renderers = new Renderer[4];
            float[] xs = { -3.6f, -1.2f, 1.2f, 3.6f };
            string[] names = { "Pedestal_1_Do", "Pedestal_2_Mi", "Pedestal_3_Sol", "Pedestal_4_Si" };
            for (int i = 0; i < 4; i++)
            {
                var p = CreatePrimitiveChild(names[i], PrimitiveType.Cylinder, new Vector3(xs[i], 0.78f, 1.5f), new Vector3(0.9f, 0.65f, 0.9f), stoneMat, go.transform, false);
                renderers[i] = p.GetComponent<Renderer>();
            }
            BuildPointLight("AltarGlow", new Vector3(0f, 2.2f, 1.5f), new Color(1f, 0.85f, 0.45f), 2.2f, 11f, go.transform);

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
            main.startLifetime = 4.8f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
            main.startColor = color;
            main.gravityModifier = 0.08f;

            var emission = ps.emission;
            emission.rateOverTime = 36f;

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

        // --- Polished Ori HUD + Full Demo Shell (Title, Controls, Pause, Floating Text Layer) ---
        private static RectTransform BuildHudAndDemoShell(Material unused)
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
            var shell = canvasGo.AddComponent<DemoShellUI>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Color goldFrame = new Color(0.86f, 0.72f, 0.34f, 0.85f);

            // Floating Popup Text Layer
            var floatLayerGo = new GameObject("FloatingTextLayer", typeof(RectTransform));
            floatLayerGo.transform.SetParent(canvasGo.transform, false);
            var floatLayerRt = floatLayerGo.GetComponent<RectTransform>();
            StretchToFill(floatLayerRt);

            // Top-Left Musical Staff, Shard Counter & Clear Objective Panel
            var staffFrame = CreatePanel("TopLeft_MusicalStaff_Frame", canvasGo.transform,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -22f), new Vector2(546f, 166f), goldFrame);
            var staffPanel = CreatePanel("TopLeft_MusicalStaff", staffFrame.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(540f, 160f), new Color(0.08f, 0.09f, 0.14f, 0.86f));

            var zoneText = CreateText("ZoneSeasonText", staffPanel.transform, font, "Central Courtyard (0/4 Sacred Notes)",
                new Vector2(16f, -10f), new Vector2(340f, 28f), 18, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.58f));
            var shardText = CreateText("ShardCountText", staffPanel.transform, font, "Melody Shards: 0/16",
                new Vector2(360f, -10f), new Vector2(165f, 28f), 15, TextAnchor.MiddleRight, new Color(0.52f, 0.92f, 1f));

            var noteIcons = new Image[4];
            var noteLabels = new Text[4];
            string[] noteNames = { "Do\nSpring", "Mi\nSummer", "Sol\nAutumn", "Si\nWinter" };
            for (int i = 0; i < 4; i++)
            {
                var slot = CreatePanel($"NoteSlot_{i}", staffPanel.transform,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(16f + i * 128f, -44f), new Vector2(118f, 54f), new Color(0.14f, 0.16f, 0.22f, 0.92f));
                noteIcons[i] = slot.GetComponent<Image>();
                noteLabels[i] = CreateText($"NoteLabel_{i}", slot.transform, font, noteNames[i],
                    Vector2.zero, new Vector2(118f, 54f), 15, TextAnchor.MiddleCenter, Color.white);
                StretchToFill(noteLabels[i].rectTransform);
            }

            var objectiveText = CreateText("ObjectiveText", staffPanel.transform, font, "Head East into the muted Spring Garden.",
                new Vector2(16f, -108f), new Vector2(508f, 44f), 15, TextAnchor.MiddleLeft, new Color(0.90f, 0.94f, 1f));

            // Bottom-Center Ori-Style HUD
            var bottomFrame = CreatePanel("BottomCenter_OriHUD_Frame", canvasGo.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 20f), new Vector2(826f, 102f), goldFrame);
            var bottomBar = CreatePanel("BottomCenter_OriHUD", bottomFrame.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(820f, 96f), new Color(0.07f, 0.08f, 0.13f, 0.88f));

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
                new Vector2(-24f, 22f), new Vector2(460f, 64f), new Color(0.07f, 0.08f, 0.13f, 0.80f));
            var controlsTxt = CreateText("ControlsText", controlsBar.transform, font,
                "A/D Move | Space Jump | LMB Slash | Shift Dash\nRMB Arc | Q Smash | E Interact | Esc Pause",
                Vector2.zero, new Vector2(440f, 56f), 14, TextAnchor.MiddleCenter, new Color(0.88f, 0.90f, 0.96f));
            StretchToFill(controlsTxt.rectTransform);

            // Top-Center Boss HP Bar
            var bossPanel = CreatePanel("TopCenter_BossPanel", canvasGo.transform,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(560f, 74f), new Color(0.09f, 0.06f, 0.14f, 0.88f));
            var bossName = CreateText("BossName", bossPanel.transform, font, "Guardian of Silence (12/12)",
                new Vector2(0f, -8f), new Vector2(520f, 26f), 20, TextAnchor.MiddleCenter, new Color(0.92f, 0.78f, 1f));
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
            var promptObj = new GameObject("PromptText", typeof(RectTransform), typeof(Text), typeof(Shadow));
            promptObj.transform.SetParent(canvasGo.transform, false);
            var promptRt = promptObj.GetComponent<RectTransform>();
            promptRt.anchorMin = new Vector2(0.5f, 0f);
            promptRt.anchorMax = new Vector2(0.5f, 0f);
            promptRt.pivot = new Vector2(0.5f, 0f);
            promptRt.anchoredPosition = new Vector2(0f, 134f);
            promptRt.sizeDelta = new Vector2(780f, 38f);
            var promptTxt = promptObj.GetComponent<Text>();
            promptTxt.font = font;
            promptTxt.fontSize = 22;
            promptTxt.alignment = TextAnchor.MiddleCenter;
            promptTxt.color = new Color(0.45f, 0.96f, 1f);
            ConfigureDropShadow(promptObj.GetComponent<Shadow>());

            var toastObj = new GameObject("ToastText", typeof(RectTransform), typeof(Text), typeof(Shadow));
            toastObj.transform.SetParent(canvasGo.transform, false);
            var toastRt = toastObj.GetComponent<RectTransform>();
            toastRt.anchorMin = new Vector2(0.5f, 1f);
            toastRt.anchorMax = new Vector2(0.5f, 1f);
            toastRt.pivot = new Vector2(0.5f, 1f);
            toastRt.anchoredPosition = new Vector2(0f, -196f);
            toastRt.sizeDelta = new Vector2(900f, 44f);
            var toastTxt = toastObj.GetComponent<Text>();
            toastTxt.font = font;
            toastTxt.fontSize = 22;
            toastTxt.alignment = TextAnchor.MiddleCenter;
            toastTxt.color = new Color(1f, 0.92f, 0.62f);
            ConfigureDropShadow(toastObj.GetComponent<Shadow>());

            // Victory Banner with Restart button
            var victoryFrame = CreatePanel("VictoryPanel", canvasGo.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(720f, 260f), goldFrame);
            var victoryPanel = CreatePanel("VictoryInner", victoryFrame.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(712f, 252f), new Color(0.08f, 0.10f, 0.16f, 0.94f));
            var vTitle = CreateText("VictoryTitle", victoryPanel.transform, font,
                "HARMONY RESTORED!\nVivaldi's Four Seasons resound across the Sanctuary.\n\nPress [R] to Reset Prototype",
                Vector2.zero, new Vector2(660f, 165f), 23, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.45f));
            CenterTopRect(vTitle.rectTransform, new Vector2(0f, -16f), new Vector2(660f, 165f));
            CreateMenuButton("Btn_VictoryRestart", victoryPanel.transform, font, "Play Again", new Vector2(0f, -78f), new Vector2(220f, 46f),
                new Color(0.22f, 0.52f, 0.68f, 1f), shell.OnRestartClicked);
            victoryFrame.SetActive(false);

            // Title Screen Overlay
            var titleBackdrop = CreatePanel("TitleScreenPanel", canvasGo.transform,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.05f, 0.05f, 0.10f, 0.72f));
            StretchToFill(titleBackdrop.GetComponent<RectTransform>());

            var titleCardFrame = CreatePanel("TitleCardFrame", titleBackdrop.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(660f, 380f), goldFrame);
            var titleCard = CreatePanel("TitleCard", titleCardFrame.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(652f, 372f), new Color(0.08f, 0.09f, 0.16f, 0.95f));

            var tHead = CreateText("TitleHeading", titleCard.transform, font, "ARPEGGIO",
                Vector2.zero, new Vector2(600f, 70f), 54, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.48f));
            CenterTopRect(tHead.rectTransform, new Vector2(0f, -28f), new Vector2(600f, 70f));

            var tSub = CreateText("TitleSubtitle", titleCard.transform, font,
                "The Guardian of Silence froze the Four Seasons.\nGather 16 Melody Shards & awaken the 4 Sacred Notes to restore Harmony!",
                Vector2.zero, new Vector2(600f, 54f), 17, TextAnchor.MiddleCenter, new Color(0.86f, 0.90f, 0.98f));
            CenterTopRect(tSub.rectTransform, new Vector2(0f, -96f), new Vector2(600f, 54f));

            CreateMenuButton("Btn_PlayDemo", titleCard.transform, font, "Play Demo  [Enter]", new Vector2(0f, 12f), new Vector2(280f, 54f),
                new Color(0.20f, 0.58f, 0.46f, 1f), shell.OnPlayDemoClicked);
            CreateMenuButton("Btn_TitleControls", titleCard.transform, font, "Controls & Guide", new Vector2(0f, -54f), new Vector2(280f, 48f),
                new Color(0.22f, 0.34f, 0.52f, 1f), shell.ToggleControlsPanel);
            var titleMuteTxt = CreateMenuButton("Btn_TitleMute", titleCard.transform, font, "Sound: ON", new Vector2(0f, -114f), new Vector2(280f, 44f),
                new Color(0.26f, 0.24f, 0.36f, 1f), shell.OnToggleMuteClicked);

            // Controls Overlay
            var controlsModalFrame = CreatePanel("ControlsPanel", canvasGo.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(680f, 380f), goldFrame);
            var controlsModal = CreatePanel("ControlsInner", controlsModalFrame.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(672f, 372f), new Color(0.07f, 0.08f, 0.14f, 0.97f));
            var cBody = CreateText("ControlsBody", controlsModal.transform, font,
                "CONTROLS & GOAL\n\n" +
                "• A / D : Run Left / Right   |   Space / W : Jump\n" +
                "• Left Click (or J) : Spirit Slash (+1 Energy on hit)\n" +
                "• Left Shift (or K) : Wind Dash (Unlock in Spring, crosses bridge gap)\n" +
                "• Right Click (or L) : Spirit Arc (Unlock in Summer)\n" +
                "• Q : Chord Smash (Unlock in Autumn, breaks Enemy & Boss Shields)\n" +
                "• E : Attune Shrines   |   1-4 : Play Do-Mi-Sol-Si at Resonance Altar",
                Vector2.zero, new Vector2(620f, 260f), 18, TextAnchor.MiddleLeft, Color.white);
            CenterTopRect(cBody.rectTransform, new Vector2(0f, -22f), new Vector2(620f, 260f));
            CreateMenuButton("Btn_CloseControls", controlsModal.transform, font, "Close", new Vector2(0f, -135f), new Vector2(200f, 44f),
                new Color(0.32f, 0.28f, 0.42f, 1f), shell.ToggleControlsPanel);
            controlsModalFrame.SetActive(false);

            // Pause Menu [Esc]
            var pauseBackdrop = CreatePanel("PausePanel", canvasGo.transform,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.04f, 0.04f, 0.08f, 0.72f));
            StretchToFill(pauseBackdrop.GetComponent<RectTransform>());
            var pauseFrame = CreatePanel("PauseFrame", pauseBackdrop.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(420f, 310f), goldFrame);
            var pauseCard = CreatePanel("PauseCard", pauseFrame.transform,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(412f, 302f), new Color(0.08f, 0.09f, 0.16f, 0.96f));
            var pTitle = CreateText("PauseTitle", pauseCard.transform, font, "PAUSED",
                Vector2.zero, new Vector2(360f, 44f), 30, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.48f));
            CenterTopRect(pTitle.rectTransform, new Vector2(0f, -22f), new Vector2(360f, 44f));

            CreateMenuButton("Btn_Resume", pauseCard.transform, font, "Resume", new Vector2(0f, 28f), new Vector2(240f, 44f),
                new Color(0.20f, 0.58f, 0.46f, 1f), shell.OnResumeClicked);
            CreateMenuButton("Btn_PauseRestart", pauseCard.transform, font, "Restart Demo", new Vector2(0f, -28f), new Vector2(240f, 44f),
                new Color(0.24f, 0.36f, 0.54f, 1f), shell.OnRestartClicked);
            var pauseMuteTxt = CreateMenuButton("Btn_PauseMute", pauseCard.transform, font, "Sound: ON", new Vector2(0f, -84f), new Vector2(240f, 44f),
                new Color(0.26f, 0.24f, 0.36f, 1f), shell.OnToggleMuteClicked);
            pauseBackdrop.SetActive(false);

            hud.BindReferences(zoneText, objectiveText, shardText, noteIcons, noteLabels, lifeImgs, energyImgs, skillImgs, skillTxts,
                bossPanel, bossName, hpFillImg, bossShield, promptTxt, toastTxt, victoryFrame);
            shell.BindReferences(titleBackdrop, controlsModalFrame, pauseBackdrop, vTitle, new[] { titleMuteTxt, pauseMuteTxt });

            return floatLayerRt;
        }

        private static Text CreateMenuButton(string name, Transform parent, Font font, string label, Vector2 pos, Vector2 size, Color bgColor, UnityAction onClick)
        {
            var btnGo = CreatePanel(name, parent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                pos, size, bgColor);
            var btn = btnGo.AddComponent<Button>();
            UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, onClick);

            var txt = CreateText(name + "_Label", btnGo.transform, font, label,
                Vector2.zero, size, 19, TextAnchor.MiddleCenter, Color.white);
            StretchToFill(txt.rectTransform);
            return txt;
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
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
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
            ConfigureDropShadow(go.GetComponent<Shadow>());
            return txt;
        }

        private static void ConfigureDropShadow(Shadow shadow)
        {
            if (shadow == null) return;
            shadow.effectColor = new Color(0f, 0f, 0f, 0.78f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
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
