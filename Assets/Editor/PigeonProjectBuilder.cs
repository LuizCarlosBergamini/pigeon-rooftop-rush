using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace PigeonRush.EditorTools
{
    /// <summary>
    /// Monta o projeto inteiro de forma reprodutível: materiais, cena Gameplay,
    /// Player Settings (paisagem, Android, IL2CPP/ARM64) e builds (APK, AAB, Windows).
    /// Também pode ser chamado por linha de comando com -executeMethod.
    /// </summary>
    public static class PigeonProjectBuilder
    {
        public const string ScenePath = "Assets/Scenes/Gameplay.unity";
        private const string MaterialsDir = "Assets/Materials";
        private const string InputActionsPath = "Assets/Input/PigeonInputActions.inputactions";
        private const string IconPath = "Assets/Art/AppIcon.png";
        public const string PackageName = "com.benefatec.pigeonrooftoprush";

        // ------------------------------------------------------------------ menu

        [MenuItem("Pigeon Rush/1 - Montar projeto (cena, materiais, settings)")]
        public static void SetupProject()
        {
            RemoveTemplateLeftovers();
            ConfigurePlayerSettings();
            GameMaterials mats = CreateMaterials();
            BuildScene(mats);
            SetBuildScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PigeonRush] Projeto montado com sucesso.");
        }

        [MenuItem("Pigeon Rush/2 - Build Android APK")]
        public static void BuildAndroidApk() => BuildAndroid(false);

        [MenuItem("Pigeon Rush/3 - Build Android AAB (Google Play)")]
        public static void BuildAndroidAab() => BuildAndroid(true);

        [MenuItem("Pigeon Rush/4 - Build Windows (teste desktop)")]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/PigeonRooftopRush.exe");
        }

        // ------------------------------------------------------------------ limpeza

        private static void RemoveTemplateLeftovers()
        {
            foreach (string path in new[] { "Assets/Scenes/SampleScene.unity", "Assets/TutorialInfo", "Assets/Readme.asset" })
            {
                if (AssetDatabase.LoadMainAssetAtPath(path) != null || AssetDatabase.IsValidFolder(path))
                    AssetDatabase.DeleteAsset(path);
            }
        }

        // ------------------------------------------------------------------ player settings

        public static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "BeneFatec";
            PlayerSettings.productName = "Pigeon Rooftop Rush";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, PackageName);

            // Orientação paisagem fixa: o jogo é controlado inclinando o aparelho, então
            // a rotação automática atrapalharia.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Android: IL2CPP + ARM64 (exigido pela Google Play).
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // Desktop em janela 16:9 para testes.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;

            Texture2D icon = CreateIcon();
            if (icon != null)
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        private static Texture2D CreateIcon()
        {
            Directory.CreateDirectory("Assets/Art");
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.46f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float v = y / (float)size;
                    Color c = Color.Lerp(new Color(1f, 0.62f, 0.3f), new Color(0.35f, 0.62f, 0.95f), v);
                    // silhueta de prédios
                    int column = x / 64;
                    float buildingHeight = 0.18f + 0.12f * ((column * 37) % 5) / 4f;
                    if (v < buildingHeight) c = new Color(0.15f, 0.17f, 0.25f);
                    // corpo do pombo
                    Vector2 p = new Vector2(x, y) - center;
                    float body = (p.x * p.x) / (150f * 150f) + (p.y * p.y) / (95f * 95f);
                    if (body < 1f) c = new Color(0.55f, 0.58f, 0.66f);
                    // asas
                    float wing = Mathf.Abs(p.x) / 230f + Mathf.Abs(p.y - 40f - Mathf.Abs(p.x) * 0.35f) / 35f;
                    if (wing < 1f) c = new Color(0.42f, 0.45f, 0.54f);
                    // cabeça
                    Vector2 h = new Vector2(x, y) - (center + new Vector2(110f, 70f));
                    if (h.sqrMagnitude < 62f * 62f) c = new Color(0.3f, 0.55f, 0.45f);
                    // bico e olho
                    Vector2 b = new Vector2(x, y) - (center + new Vector2(178f, 66f));
                    if (Mathf.Abs(b.y) < 14f - b.x * 0.4f && b.x > -6f && b.x < 34f) c = new Color(1f, 0.6f, 0.15f);
                    Vector2 e = new Vector2(x, y) - (center + new Vector2(125f, 85f));
                    if (e.sqrMagnitude < 12f * 12f) c = Color.black;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            File.WriteAllBytes(IconPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        }

        // ------------------------------------------------------------------ materiais

        private static Material Mat(string name, Color color, float smoothness = 0.15f, float metallic = 0f, bool transparent = false, bool emissive = false, Color? emission = null)
        {
            Directory.CreateDirectory(MaterialsDir);
            string path = $"{MaterialsDir}/{name}.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);

            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetFloat("_Cull", (float)CullMode.Off);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.SetShaderPassEnabled("DepthOnly", false);
                mat.SetShaderPassEnabled("ShadowCaster", false);
            }
            else
            {
                mat.SetFloat("_Surface", 0f);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Opaque");
                mat.renderQueue = -1;
            }

            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission ?? color);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static GameMaterials CreateMaterials()
        {
            const string oldPath = "Assets/Materials/GameMaterials.asset";
            const string path = "Assets/Resources/GameMaterials.asset";
            Directory.CreateDirectory("Assets/Resources");
            if (AssetDatabase.LoadAssetAtPath<GameMaterials>(oldPath) != null)
            {
                AssetDatabase.Refresh();
                AssetDatabase.MoveAsset(oldPath, path);
            }
            var lib = AssetDatabase.LoadAssetAtPath<GameMaterials>(path);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<GameMaterials>();
                AssetDatabase.CreateAsset(lib, path);
            }

            lib.street = Mat("Street", new Color(0.3f, 0.3f, 0.32f));
            lib.laneMark = Mat("LaneMark", new Color(0.95f, 0.9f, 0.6f));
            lib.sidewalk = Mat("Sidewalk", new Color(0.62f, 0.6f, 0.57f));
            lib.building = Mat("Building", Color.white, 0.1f);
            lib.windows = Mat("Windows", new Color(0.45f, 0.6f, 0.75f), 0.8f, 0.2f, false, true, Color.black);
            lib.roof = Mat("Roof", new Color(0.25f, 0.24f, 0.26f));

            lib.pole = Mat("Pole", new Color(0.35f, 0.3f, 0.25f));
            lib.wire = Mat("Wire", new Color(0.08f, 0.08f, 0.08f), 0.5f);
            lib.billboardFrame = Mat("BillboardFrame", new Color(0.2f, 0.22f, 0.25f), 0.3f, 0.5f);
            lib.billboardFace = Mat("BillboardFace", new Color(1f, 0.45f, 0.3f), 0.4f, 0f, false, true, new Color(0.35f, 0.12f, 0.05f));
            lib.antenna = Mat("Antenna", new Color(0.75f, 0.75f, 0.78f), 0.6f, 0.7f);
            lib.redLight = Mat("RedLight", new Color(1f, 0.1f, 0.1f), 0.5f, 0f, false, true, new Color(2f, 0.1f, 0.1f));
            lib.treeTrunk = Mat("TreeTrunk", new Color(0.4f, 0.27f, 0.15f));
            lib.treeLeaves = Mat("TreeLeaves", new Color(0.25f, 0.6f, 0.25f));
            lib.droneBody = Mat("DroneBody", new Color(0.12f, 0.12f, 0.14f), 0.6f, 0.4f);
            lib.droneRotor = Mat("DroneRotor", new Color(0.8f, 0.8f, 0.85f, 0.5f), 0.5f, 0f, true);
            lib.birdBody = Mat("BirdBody", new Color(0.95f, 0.95f, 0.95f));
            lib.birdBeak = Mat("BirdBeak", new Color(1f, 0.75f, 0.1f));

            lib.pigeonBody = Mat("PigeonBody", new Color(0.55f, 0.58f, 0.66f), 0.25f);
            lib.pigeonHead = Mat("PigeonHead", new Color(0.4f, 0.43f, 0.52f), 0.25f);
            lib.pigeonNeck = Mat("PigeonNeck", new Color(0.3f, 0.55f, 0.45f), 0.7f, 0.3f);
            lib.pigeonWing = Mat("PigeonWing", new Color(0.45f, 0.48f, 0.56f), 0.2f);
            lib.beak = Mat("Beak", new Color(1f, 0.6f, 0.2f));
            lib.eye = Mat("Eye", new Color(0.9f, 0.35f, 0.1f), 0.9f);

            lib.food = Mat("Food", new Color(1f, 0.85f, 0.35f), 0.2f, 0f, false, true, new Color(0.5f, 0.35f, 0.05f));
            lib.shieldBubble = Mat("ShieldBubble", new Color(0.3f, 0.85f, 1f, 0.25f), 0.9f, 0f, true);
            lib.powerShield = Mat("PowerShield", new Color(0.3f, 0.85f, 1f, 0.6f), 0.9f, 0f, true, true, new Color(0.1f, 0.5f, 0.8f));
            lib.powerGlider = Mat("PowerGlider", new Color(0.85f, 0.95f, 1f), 0.6f, 0f, false, true, new Color(0.3f, 0.4f, 0.6f));
            lib.powerGolden = Mat("PowerGolden", new Color(1f, 0.78f, 0.15f), 0.9f, 1f, false, true, new Color(0.7f, 0.45f, 0.05f));
            lib.powerMagnet = Mat("PowerMagnet", new Color(0.9f, 0.15f, 0.15f), 0.6f, 0.5f, false, true, new Color(0.4f, 0.05f, 0.05f));
            lib.windUpdraft = Mat("WindUpdraft", new Color(0.3f, 0.6f, 1f, 0.18f), 0.5f, 0f, true, true, new Color(0.05f, 0.15f, 0.4f));
            lib.windTailwind = Mat("WindTailwind", new Color(0.3f, 1f, 0.45f, 0.16f), 0.5f, 0f, true, true, new Color(0.05f, 0.35f, 0.1f));
            lib.windTurbulence = Mat("WindTurbulence", new Color(1f, 0.25f, 0.25f, 0.2f), 0.5f, 0f, true, true, new Color(0.4f, 0.05f, 0.05f));
            lib.streak = Mat("WindStreak", new Color(1f, 1f, 1f, 0.55f), 0.5f, 0f, true, true, new Color(0.6f, 0.6f, 0.6f));

            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return lib;
        }

        // ------------------------------------------------------------------ cena

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[PigeonRush] Campo '{field}' não encontrado em {target.GetType().Name}");
                return;
            }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void BuildScene(GameMaterials mats)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Luz
            var lightGo = new GameObject("Directional Light");
            var sun = lightGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.None;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Câmera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 220f;
            cam.fieldOfView = 62f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.75f, 0.95f);
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 8f, -7.5f);
            var follow = camGo.AddComponent<CameraFollow>();

            // Pombo
            var pigeonGo = new GameObject("Pigeon");
            pigeonGo.transform.position = new Vector3(0f, 6f, 0f);
            var rb = pigeonGo.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var sphere = pigeonGo.AddComponent<SphereCollider>();
            sphere.radius = 0.45f;
            var energy = pigeonGo.AddComponent<EnergySystem>();
            var flight = pigeonGo.AddComponent<PigeonFlightController>();
            var collision = pigeonGo.AddComponent<CollisionHandler>();
            var model = new GameObject("Model");
            model.transform.SetParent(pigeonGo.transform, false);
            WorldFactory.BuildPigeonModel(model.transform, mats, out Transform leftWing, out Transform rightWing);
            var shield = WorldFactory.Part("ShieldBubble", PrimitiveType.Sphere, pigeonGo.transform, Vector3.zero, Vector3.one * 2.4f, mats.shieldBubble);
            shield.SetActive(false);

            // Game Controller com os sistemas
            var gc = new GameObject("Game Controller");
            var gameManager = gc.AddComponent<GameManager>();
            var sensorInput = gc.AddComponent<SensorInput>();
            var difficulty = gc.AddComponent<DifficultyManager>();
            var spawner = gc.AddComponent<SpawnManager>();
            var score = gc.AddComponent<ScoreManager>();
            var powerups = gc.AddComponent<PowerupManager>();

            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (actions == null) Debug.LogError("[PigeonRush] PigeonInputActions não encontrado.");
            Set(sensorInput, "inputActions", actions);

            Set(gameManager, "pigeon", flight);
            Set(gameManager, "spawnManager", spawner);
            Set(gameManager, "scoreManager", score);
            Set(gameManager, "difficultyManager", difficulty);
            Set(gameManager, "powerupManager", powerups);
            Set(gameManager, "sensorInput", sensorInput);

            Set(spawner, "materials", mats);
            Set(spawner, "pigeon", flight);
            Set(spawner, "difficulty", difficulty);

            Set(difficulty, "pigeon", flight);
            Set(difficulty, "sun", sun);
            Set(difficulty, "mainCamera", cam);

            Set(score, "pigeon", flight);
            Set(score, "powerups", powerups);

            Set(powerups, "pigeon", flight);
            Set(powerups, "shieldVisual", shield);

            Set(flight, "sensorInput", sensorInput);
            Set(flight, "energy", energy);
            Set(flight, "difficulty", difficulty);
            Set(flight, "powerups", powerups);
            Set(flight, "model", model.transform);
            Set(flight, "leftWing", leftWing);
            Set(flight, "rightWing", rightWing);

            Set(collision, "flight", flight);
            Set(collision, "powerups", powerups);
            Set(collision, "score", score);

            Set(follow, "target", flight);

            // Interface
            var ui = new GameObject("UI");
            var canvas = ui.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = ui.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            ui.AddComponent<GraphicRaycaster>();
            var hud = ui.AddComponent<HUD>();
            var calibration = ui.AddComponent<CalibrationUI>();
            Set(hud, "score", score);
            Set(hud, "powerups", powerups);
            Set(calibration, "sensorInput", sensorInput);
            Set(calibration, "score", score);

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // Ambiente
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 150f;
            RenderSettings.fogColor = new Color(0.7f, 0.82f, 0.95f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.5f, 0.6f);
            RenderSettings.skybox = null;

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);

            var check = new SerializedObject(spawner).FindProperty("materials").objectReferenceValue;
            Debug.Log("[PigeonRush] SpawnManager.materials = " + (check != null ? AssetDatabase.GetAssetPath(check) : "NULO"));
        }

        private static void SetBuildScenes()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        // ------------------------------------------------------------------ builds

        private static void BuildAndroid(bool appBundle)
        {
            EditorUserBuildSettings.buildAppBundle = appBundle;
            string path = appBundle ? "Builds/Android/PigeonRooftopRush.aab" : "Builds/Android/PigeonRooftopRush.apk";
            Build(BuildTarget.Android, path);
        }

        private static void Build(BuildTarget target, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[PigeonRush] Build {target}: {summary.result}, {summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalSeconds:0}s, erros: {summary.totalErrors} -> {path}");
            if (summary.result != BuildResult.Succeeded && Application.isBatchMode)
                throw new BuildFailedException($"Build {target} falhou: {summary.result}");
        }
    }
}
