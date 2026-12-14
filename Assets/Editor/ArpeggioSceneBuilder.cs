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
    /// Builds the complete low-fidelity 3D isometric "Arpeggio: Four Seasons" MainPrototype scene,
    /// URP materials, Post-Processing Volume, 4 seasonal zones, enemies, Guardian of Silence boss,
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

            // 1. Materials (URP Lit + Particle)
            var mats = CreateMaterials();

            // 2. Lighting, Post-Processing Volume & Camera
            var dirLight = CreateDirectionalLight();
            CreateGlobalPostProcessVolume();
            var cam = CreateIsometricCamera();

            // 3. Managers
            var managersRoot = new GameObject("_Managers");
            var gm = managersRoot.AddComponent<GameManager>();
            var music = managersRoot.AddComponent<SeasonalMusicManager>();
            var atmo = managersRoot.AddComponent<SeasonAtmosphereManager>();

            // 4. World Geometry & 4 Seasonal Zones
            var worldRoot = new GameObject("SanctuaryWorld");

            // Central Courtyard
            CreateFloorBlock("CentralCourtyard_Floor", new Vector3(0f, -0.5f, 0f), new Vector3(18f, 1f, 18f), mats["courtyard"], worldRoot.transform);
            CreateZoneTrigger("Trigger_Courtyard", "CentralCourtyard", "Central Courtyard", SeasonType.Courtyard, false,
                new Vector3(0f, 1.5f, 0f), new Vector3(17f, 4f, 17f), worldRoot.transform);
            BuildCourtyardProps(mats, worldRoot.transform);

            // Zone 1: Spring Garden (West, -X)
            var springParent = new GameObject("Zone1_Garden_Spring");
            springParent.transform.SetParent(worldRoot.transform);
            CreateFloorBlock("Spring_Walkway", new Vector3(-13f, -0.5f, 0f), new Vector3(8f, 1f, 5f), mats["courtyard"], springParent.transform);
            CreateFloorBlock("Spring_Floor", new Vector3(-26f, -0.5f, 0f), new Vector3(18f, 1f, 18f), mats["springGrass"], springParent.transform);
            CreateZoneTrigger("Trigger_Spring", "Zone1_Garden", "Spring Garden (La Primavera)", SeasonType.Spring, false,
                new Vector3(-26f, 1.5f, 0f), new Vector3(18f, 4f, 18f), springParent.transform);
            BuildCherryTree(new Vector3(-21f, 0f, -6f), mats["trunk"], mats["cherryBlossom"], springParent.transform);
            BuildCherryTree(new Vector3(-32f, 0f, 6f), mats["trunk"], mats["cherryBlossom"], springParent.transform);
            BuildCherryTree(new Vector3(-31f, 0f, -6.5f), mats["trunk"], mats["cherryBlossom"], springParent.transform);
            CreateAbilityShrine("Shrine_WindDash", new Vector3(-24f, 0f, 5f), AbilityType.WindDash, mats["stone"], mats["shrineCyan"], springParent.transform);
            CreateMusicalNote("Note_Do_Spring", new Vector3(-31f, 1.1f, 0f), NoteId.Do, SeasonType.Spring, mats["goldNote"], springParent.transform);
            CreateEnemy("ShadowWisp_Spring_1", EnemyArchetype.ShadowWisp, new Vector3(-22f, 0.9f, -1.5f), mats["wisp"], mats["shield"], springParent.transform);
            CreateEnemy("ShadowWisp_Spring_2", EnemyArchetype.ShadowWisp, new Vector3(-28f, 0.9f, 2.5f), mats["wisp"], mats["shield"], springParent.transform);
            var springFx = CreateSeasonParticles("Particles_SpringPetals", new Vector3(-26f, 6f, 0f), new Color(1f, 0.72f, 0.84f), mats["particle"], springParent.transform);

            // Zone 2: Summer Bridge & Sun Island (East, +X)
            var summerParent = new GameObject("Zone2_Bridge_Summer");
            summerParent.transform.SetParent(worldRoot.transform);
            // West bridge span (x: 9..14) | Broken Gap (x: 14..17.6) | East bridge span (x: 17.6..23)
            CreateFloorBlock("Summer_Bridge_West", new Vector3(11.5f, -0.5f, 0f), new Vector3(5f, 1f, 4.5f), mats["summerStone"], summerParent.transform);
            CreateFloorBlock("Summer_Bridge_East", new Vector3(20.3f, -0.5f, 0f), new Vector3(5.4f, 1f, 4.5f), mats["summerStone"], summerParent.transform);
            CreateFloorBlock("Summer_Island_Floor", new Vector3(31f, -0.5f, 0f), new Vector3(16f, 1f, 18f), mats["summerSand"], summerParent.transform);
            CreateZoneTrigger("Trigger_Summer", "Zone2_Bridge", "Summer Bridge (L'Estate)", SeasonType.Summer, false,
                new Vector3(24f, 1.5f, 0f), new Vector3(28f, 4f, 18f), summerParent.transform);
            BuildLantern(new Vector3(13.2f, 0f, 2.0f), mats["stone"], mats["lanternWarm"], summerParent.transform);
            BuildLantern(new Vector3(18.2f, 0f, 2.0f), mats["stone"], mats["lanternWarm"], summerParent.transform);
            CreateAbilityShrine("Shrine_SpiritArc", new Vector3(30f, 0f, 5.5f), AbilityType.SpiritArc, mats["stone"], mats["shrineCyan"], summerParent.transform);
            CreateMusicalNote("Note_Mi_Summer", new Vector3(36f, 1.1f, 0f), NoteId.Mi, SeasonType.Summer, mats["goldNote"], summerParent.transform);
            CreateEnemy("DissonantCaster_Summer_1", EnemyArchetype.DissonantCaster, new Vector3(28f, 0.9f, -3.5f), mats["caster"], mats["shield"], summerParent.transform);
            CreateEnemy("DissonantCaster_Summer_2", EnemyArchetype.DissonantCaster, new Vector3(34f, 0.9f, 3.5f), mats["caster"], mats["shield"], summerParent.transform);
            var summerFx = CreateSeasonParticles("Particles_SummerSun", new Vector3(30f, 6f, 0f), new Color(1f, 0.88f, 0.42f), mats["particle"], summerParent.transform);

            // Zone 3: Autumn Lanterns (South, -Z)
            var autumnParent = new GameObject("Zone3_Lanterns_Autumn");
            autumnParent.transform.SetParent(worldRoot.transform);
            CreateFloorBlock("Autumn_Walkway", new Vector3(0f, -0.5f, -13f), new Vector3(5f, 1f, 8f), mats["courtyard"], autumnParent.transform);
            CreateFloorBlock("Autumn_Floor", new Vector3(0f, -0.5f, -26f), new Vector3(18f, 1f, 18f), mats["autumnFloor"], autumnParent.transform);
            CreateZoneTrigger("Trigger_Autumn", "Zone3_Lanterns", "Autumn Lanterns (L'Autunno)", SeasonType.Autumn, false,
                new Vector3(0f, 1.5f, -26f), new Vector3(18f, 4f, 18f), autumnParent.transform);
            BuildCherryTree(new Vector3(-6.5f, 0f, -31f), mats["trunk"], mats["autumnLeaves"], autumnParent.transform);
            BuildCherryTree(new Vector3(6.5f, 0f, -22f), mats["trunk"], mats["autumnLeaves"], autumnParent.transform);
            BuildLantern(new Vector3(-2.6f, 0f, -19f), mats["stone"], mats["lanternWarm"], autumnParent.transform);
            BuildLantern(new Vector3(2.6f, 0f, -19f), mats["stone"], mats["lanternWarm"], autumnParent.transform);
            BuildLantern(new Vector3(4.5f, 0f, -29f), mats["stone"], mats["lanternWarm"], autumnParent.transform);
            CreateAbilityShrine("Shrine_ChordSmash", new Vector3(-5.5f, 0f, -23.5f), AbilityType.ChordSmash, mats["stone"], mats["shrineCyan"], autumnParent.transform);
            CreateMusicalNote("Note_Sol_Autumn", new Vector3(0f, 1.1f, -32f), NoteId.Sol, SeasonType.Autumn, mats["goldNote"], autumnParent.transform);
            CreateEnemy("ShieldedSpirit_Autumn", EnemyArchetype.ShieldedSpirit, new Vector3(1.5f, 0.9f, -26f), mats["shieldedEnemy"], mats["shield"], autumnParent.transform);
            CreateEnemy("ShadowWisp_Autumn", EnemyArchetype.ShadowWisp, new Vector3(-3.5f, 0.9f, -29f), mats["wisp"], mats["shield"], autumnParent.transform);
            var autumnFx = CreateSeasonParticles("Particles_AutumnLeaves", new Vector3(0f, 6f, -26f), new Color(0.95f, 0.45f, 0.16f), mats["particle"], autumnParent.transform);

            // Zone 4: Winter Pavilion (North-West, connected from Spring Garden and back to Temple approach)
            var winterParent = new GameObject("Zone4_Pavilion_Winter");
            winterParent.transform.SetParent(worldRoot.transform);
            CreateFloorBlock("Winter_Walkway_FromSpring", new Vector3(-26f, -0.5f, 13f), new Vector3(5f, 1f, 8f), mats["winterFloor"], winterParent.transform);
            CreateFloorBlock("Winter_Floor", new Vector3(-26f, -0.5f, 26f), new Vector3(18f, 1f, 18f), mats["winterFloor"], winterParent.transform);
            CreateFloorBlock("Winter_Bridge_ToGate", new Vector3(-10f, -0.5f, 15.5f), new Vector3(14f, 1f, 4.2f), mats["winterFloor"], winterParent.transform);
            CreateFloorBlock("Winter_CornerConnector", new Vector3(-16.5f, -0.5f, 19.5f), new Vector3(5f, 1f, 8f), mats["winterFloor"], winterParent.transform);
            CreateZoneTrigger("Trigger_Winter", "Zone4_Pavilion", "Winter Pavilion (L'Inverno)", SeasonType.Winter, false,
                new Vector3(-26f, 1.5f, 26f), new Vector3(18f, 4f, 18f), winterParent.transform);
            BuildPavilion(new Vector3(-26f, 0f, 30f), mats["stone"], mats["winterRoof"], winterParent.transform);
            BuildCherryTree(new Vector3(-32f, 0f, 20f), mats["trunk"], mats["winterTree"], winterParent.transform);
            BuildCherryTree(new Vector3(-19.5f, 0f, 31f), mats["trunk"], mats["winterTree"], winterParent.transform);
            CreateMusicalNote("Note_Si_Winter", new Vector3(-26f, 1.1f, 30f), NoteId.Si, SeasonType.Winter, mats["goldNote"], winterParent.transform);
            CreateEnemy("ShadowWisp_Winter", EnemyArchetype.ShadowWisp, new Vector3(-23f, 0.9f, 23f), mats["wisp"], mats["shield"], winterParent.transform);
            CreateEnemy("DissonantCaster_Winter", EnemyArchetype.DissonantCaster, new Vector3(-29f, 0.9f, 27f), mats["caster"], mats["shield"], winterParent.transform);
            var winterFx = CreateSeasonParticles("Particles_WinterSnow", new Vector3(-26f, 6f, 26f), new Color(0.85f, 0.95f, 1f), mats["particle"], winterParent.transform);

            // North Temple Gate & Boss Arena
            var bossParent = new GameObject("BossArena_Sanctum");
            bossParent.transform.SetParent(worldRoot.transform);
            CreateFloorBlock("Temple_Approach", new Vector3(0f, -0.5f, 14.5f), new Vector3(6f, 1f, 11f), mats["courtyard"], bossParent.transform);
            var gate = CreateTempleGate(new Vector3(0f, 2.0f, 19.5f), mats["gateGold"], bossParent.transform);
            CreateFloorBlock("BossArena_Floor", new Vector3(0f, -0.5f, 31f), new Vector3(22f, 1f, 22f), mats["silenceFloor"], bossParent.transform);
            CreateZoneTrigger("Trigger_BossArena", "BossArena", "Sanctum of Silence", SeasonType.Silence, true,
                new Vector3(0f, 1.5f, 31f), new Vector3(20f, 4f, 20f), bossParent.transform);

            var bossCtrl = CreateBoss(new Vector3(0f, 1.2f, 31.5f), mats["bossShadow"], mats["shield"], bossParent.transform);
            var altar = CreateResonanceAltar(new Vector3(0f, 0f, 39f), mats["stone"], bossParent.transform);

            // Configure Atmosphere Profiles on Manager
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
                    fogDensity = 0.008f
                },
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Spring,
                    displayTitle = "Spring Garden (La Primavera)",
                    directionalLightColor = new Color(1.0f, 0.88f, 0.93f),
                    lightIntensity = 1.35f,
                    ambientColor = new Color(0.45f, 0.38f, 0.42f),
                    fogColor = new Color(0.95f, 0.83f, 0.88f),
                    fogDensity = 0.009f,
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
                    fogDensity = 0.008f,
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
                    fogDensity = 0.011f,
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
                    fogDensity = 0.013f,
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
                    fogDensity = 0.015f
                },
                new SeasonAtmosphereProfile
                {
                    season = SeasonType.Restored,
                    displayTitle = "Four Seasons Harmony Restored",
                    directionalLightColor = new Color(1.0f, 0.95f, 0.78f),
                    lightIntensity = 1.55f,
                    ambientColor = new Color(0.48f, 0.44f, 0.38f),
                    fogColor = new Color(0.98f, 0.92f, 0.82f),
                    fogDensity = 0.006f,
                    ambientParticles = springFx
                }
            });

            // 5. Player Cat Character
            var playerCtrl = CreatePlayerCat(new Vector3(0f, 0.25f, 0f), mats);
            cam.SetTarget(playerCtrl.transform);
            gm.ConfigureSceneRefs(gate, bossCtrl, altar, playerCtrl);

            // 6. uGUI HUD (Ori-inspired bottom-center + Top-Left Golden Musical Staff)
            BuildHudCanvas();

            // 7. Save Scene & Register in Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Arpeggio] MainPrototype scene built and saved successfully at " + ScenePath);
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
            if (count > 0)
            {
                QualitySettings.SetQualityLevel(count - 1, true);
            }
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
            go.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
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

        private static IsometricCamera CreateIsometricCamera()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.14f, 0.13f, 0.18f);
            camGo.AddComponent<AudioListener>();

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            var isoCam = camGo.AddComponent<IsometricCamera>();
            camGo.transform.position = new Vector3(-13f, 17f, -13f);
            camGo.transform.LookAt(Vector3.zero);
            return isoCam;
        }

        private static PlayerController CreatePlayerCat(Vector3 pos, Dictionary<string, Material> mats)
        {
            var root = new GameObject("PlayerCat");
            root.transform.position = pos;

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.6f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 0.8f, 0f);

            // Visual Cat Placeholder (Body, Head, Ears, Tail, Scarf, Conductor Baton)
            var visuals = new GameObject("Visuals");
            visuals.transform.SetParent(root.transform, false);

            var body = CreatePrimitiveChild("Body", PrimitiveType.Capsule, new Vector3(0f, 0.65f, 0f), new Vector3(0.75f, 0.55f, 0.75f), mats["catOrange"], visuals.transform, false);
            CreatePrimitiveChild("Head", PrimitiveType.Sphere, new Vector3(0f, 1.32f, 0.05f), new Vector3(0.68f, 0.62f, 0.65f), mats["catOrange"], visuals.transform, false);
            CreatePrimitiveChild("Ear_L", PrimitiveType.Cube, new Vector3(-0.22f, 1.72f, 0.05f), new Vector3(0.18f, 0.24f, 0.16f), mats["catCream"], visuals.transform, false);
            CreatePrimitiveChild("Ear_R", PrimitiveType.Cube, new Vector3(0.22f, 1.72f, 0.05f), new Vector3(0.18f, 0.24f, 0.16f), mats["catCream"], visuals.transform, false);
            CreatePrimitiveChild("Scarf", PrimitiveType.Cylinder, new Vector3(0f, 1.02f, 0f), new Vector3(0.62f, 0.10f, 0.62f), mats["catScarf"], visuals.transform, false);
            CreatePrimitiveChild("Tail", PrimitiveType.Capsule, new Vector3(0f, 0.55f, -0.5f), new Vector3(0.18f, 0.38f, 0.18f), mats["catOrange"], visuals.transform, false)
                .transform.localRotation = Quaternion.Euler(-48f, 0f, 0f);
            var baton = CreatePrimitiveChild("ConductorBaton", PrimitiveType.Cylinder, new Vector3(0.45f, 0.95f, 0.45f), new Vector3(0.08f, 0.45f, 0.08f), mats["baton"], visuals.transform, false);
            baton.transform.localRotation = Quaternion.Euler(55f, 0f, -15f);

            var pc = root.AddComponent<PlayerController>();
            return pc;
        }

        private static void BuildCourtyardProps(Dictionary<string, Material> mats, Transform parent)
        {
            // 4 warm corner lanterns guiding toward each wing
            BuildLantern(new Vector3(-7.5f, 0f, -2.5f), mats["stone"], mats["lanternWarm"], parent);
            BuildLantern(new Vector3(7.5f, 0f, 2.5f), mats["stone"], mats["lanternWarm"], parent);
            BuildLantern(new Vector3(-2.5f, 0f, -7.5f), mats["stone"], mats["lanternWarm"], parent);
            BuildLantern(new Vector3(2.8f, 0f, 7.5f), mats["stone"], mats["lanternWarm"], parent);
            BuildCherryTree(new Vector3(-7.5f, 0f, 7.5f), mats["trunk"], mats["cherryBlossom"], parent);
            BuildCherryTree(new Vector3(7.5f, 0f, -7.5f), mats["trunk"], mats["cherryBlossom"], parent);
        }

        private static void BuildCherryTree(Vector3 pos, Material trunkMat, Material canopyMat, Transform parent)
        {
            var tree = new GameObject("SeasonalTree");
            tree.transform.SetParent(parent);
            tree.transform.position = pos;
            CreatePrimitiveChild("Trunk", PrimitiveType.Cylinder, new Vector3(0f, 1.3f, 0f), new Vector3(0.55f, 1.3f, 0.55f), trunkMat, tree.transform, true);
            CreatePrimitiveChild("CanopyMain", PrimitiveType.Sphere, new Vector3(0f, 3.1f, 0f), new Vector3(2.8f, 2.2f, 2.8f), canopyMat, tree.transform, false);
            CreatePrimitiveChild("CanopySide", PrimitiveType.Sphere, new Vector3(0.9f, 2.7f, 0.6f), new Vector3(1.9f, 1.6f, 1.9f), canopyMat, tree.transform, false);
        }

        private static void BuildLantern(Vector3 pos, Material stoneMat, Material glowMat, Transform parent)
        {
            var lantern = new GameObject("SanctuaryLantern");
            lantern.transform.SetParent(parent);
            lantern.transform.position = pos;
            CreatePrimitiveChild("Post", PrimitiveType.Cylinder, new Vector3(0f, 0.7f, 0f), new Vector3(0.32f, 0.7f, 0.32f), stoneMat, lantern.transform, true);
            CreatePrimitiveChild("Glow", PrimitiveType.Cube, new Vector3(0f, 1.55f, 0f), new Vector3(0.48f, 0.48f, 0.48f), glowMat, lantern.transform, false);
            CreatePrimitiveChild("Cap", PrimitiveType.Cube, new Vector3(0f, 1.9f, 0f), new Vector3(0.68f, 0.16f, 0.68f), stoneMat, lantern.transform, false);
        }

        private static void BuildPavilion(Vector3 pos, Material stoneMat, Material roofMat, Transform parent)
        {
            var pav = new GameObject("WinterPavilion");
            pav.transform.SetParent(parent);
            pav.transform.position = pos;
            float offset = 2.6f;
            CreatePrimitiveChild("Pillar_NW", PrimitiveType.Cylinder, new Vector3(-offset, 1.8f, offset), new Vector3(0.4f, 1.8f, 0.4f), stoneMat, pav.transform, true);
            CreatePrimitiveChild("Pillar_NE", PrimitiveType.Cylinder, new Vector3(offset, 1.8f, offset), new Vector3(0.4f, 1.8f, 0.4f), stoneMat, pav.transform, true);
            CreatePrimitiveChild("Pillar_SW", PrimitiveType.Cylinder, new Vector3(-offset, 1.8f, -offset), new Vector3(0.4f, 1.8f, 0.4f), stoneMat, pav.transform, true);
            CreatePrimitiveChild("Pillar_SE", PrimitiveType.Cylinder, new Vector3(offset, 1.8f, -offset), new Vector3(0.4f, 1.8f, 0.4f), stoneMat, pav.transform, true);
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
            trig.radius = 2.3f;
            trig.center = new Vector3(0f, 0.8f, 0f);

            CreatePrimitiveChild("Pedestal", PrimitiveType.Cylinder, new Vector3(0f, 0.45f, 0f), new Vector3(1.2f, 0.45f, 1.2f), stoneMat, go.transform, true);
            var crystal = CreatePrimitiveChild("Crystal", PrimitiveType.Cube, new Vector3(0f, 1.45f, 0f), new Vector3(0.55f, 0.55f, 0.55f), crystalMat, go.transform, false);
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

        private static void CreateEnemy(string name, EnemyArchetype type, Vector3 pos, Material bodyMat, Material shieldMat, Transform parent)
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
            enemy.Configure(type, body.GetComponent<Renderer>(), shield);
        }

        private static TempleGate CreateTempleGate(Vector3 pos, Material mat, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "TempleGate";
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(6.2f, 4.0f, 0.8f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.AddComponent<TempleGate>();
        }

        private static BossController CreateBoss(Vector3 pos, Material bodyMat, Material shieldMat, Transform parent)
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
            boss.Configure(body.GetComponent<Renderer>(), shield);
            return boss;
        }

        private static ResonanceAltar CreateResonanceAltar(Vector3 pos, Material stoneMat, Transform parent)
        {
            var go = new GameObject("ResonanceAltar");
            go.transform.SetParent(parent);
            go.transform.position = pos;

            var trig = go.AddComponent<BoxCollider>();
            trig.isTrigger = true;
            trig.size = new Vector3(9f, 3f, 4.5f);
            trig.center = new Vector3(0f, 1f, 0f);

            var renderers = new Renderer[4];
            float[] xs = { -3.0f, -1.0f, 1.0f, 3.0f };
            string[] names = { "Pedestal_1_Do", "Pedestal_2_Mi", "Pedestal_3_Sol", "Pedestal_4_Si" };
            for (int i = 0; i < 4; i++)
            {
                var p = CreatePrimitiveChild(names[i], PrimitiveType.Cylinder, new Vector3(xs[i], 0.65f, 0f), new Vector3(0.9f, 0.65f, 0.9f), stoneMat, go.transform, true);
                renderers[i] = p.GetComponent<Renderer>();
            }

            var altar = go.AddComponent<ResonanceAltar>();
            altar.Configure(renderers);
            return altar;
        }

        private static ParticleSystem CreateSeasonParticles(string name, Vector3 pos, Color color, Material particleMat, Transform parent)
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
            emission.rateOverTime = 24f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(16f, 1f, 16f);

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
            // EventSystem using New Input System UI Module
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
            string[] skillNames = { "Slash\nLMB", "Dash\nSpace", "Arc\nRMB", "Smash\nQ" };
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
