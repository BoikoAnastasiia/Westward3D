using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Westward
{
    /// <summary>Makes the scene and the player from code, so both can be rebuilt at any time.</summary>
    public static class Setup
    {
        const string ScenePath = "Assets/Scenes/Ranch.unity";

        [MenuItem("Westward/Обновить данные из design")]
        public static void CopyData()
        {
            foreach (var name in new[] { "ranch.json", "looks.json" })
            {
                File.Copy(Path.Combine(Application.dataPath, "../../data/design", name), "Assets/Resources/" + name, true);
                AssetDatabase.ImportAsset("Assets/Resources/" + name);
            }
        }

        [MenuItem("Westward/Собрать сцену заново")]
        public static void MakeScene()
        {
            CopyData();
            Textures.PaintAll();
            Directory.CreateDirectory("Assets/Resources/Look");
            AssetDatabase.DeleteAsset("Assets/Resources/Paint.mat");
            void Look(Kind kind, string texture, float along, float across, float strength, float wrap, float shine = 0, float glow = 0, float sway = 0, bool bothSides = false, float foot = 1, string mortar = "#C2A88C")
            {
                var m = new Material(Shader.Find("Westward/Painted"));
                m.SetTexture("_Detail", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures.Folder + texture + ".png"));
                m.SetVector("_Tile", new Vector4(along, across, 0, 0));
                m.SetFloat("_Strength", strength); m.SetFloat("_Wrap", wrap); m.SetFloat("_Shine", shine); m.SetFloat("_Glow", glow); m.SetFloat("_Sway", sway);
                m.SetFloat("_Cull", bothSides ? 0 : 2);
                m.SetColor("_Mortar", Shapes.Hex(mortar)); m.SetFloat("_Foot", foot);
                int surface = kind == Kind.Ground ? 1 : kind == Kind.Water ? 2 : 0;
                m.SetFloat("_Surface", surface);
                if (surface > 0) m.EnableKeyword(surface == 1 ? "_SURFACE_GROUND" : "_SURFACE_WATER");
                Save(m, "Assets/Resources/Look/" + kind + ".mat");
            }
            Save(new Material(Shader.Find("Westward/Smoke")), "Assets/Resources/Look/Smoke.mat");
            Look(Kind.Plain, "Brush", 2, 2, 0.35f, 0.25f);
            Look(Kind.Wood, "Wood", 3, 1.1f, 0.95f, 0.15f);
            Look(Kind.Bark, "Bark", 1.8f, 1.2f, 1, 0.15f);
            Look(Kind.Stone, "Stone", 3.2f, 3.2f, 1, 0.12f);
            Look(Kind.Brick, "Brick", 2, 1.6f, 1, 0.12f);
            Look(Kind.Leaf, "Brush", 1.5f, 1.5f, 0.5f, 0.35f, sway: 1, bothSides: true);
            Look(Kind.Cloth, "Cloth", 0.8f, 0.8f, 0.75f, 0.22f, bothSides: true, foot: 0);
            Look(Kind.Soaked, "Drips", 0.8f, 0.8f, 0.9f, 0.18f, 0.22f, bothSides: true, foot: 0, mortar: "#2F4A2A");
            Look(Kind.Leather, "Leather", 0.6f, 0.6f, 0.9f, 0.15f, 0.12f, bothSides: true, foot: 0);
            Look(Kind.Skin, "Brush", 0.6f, 0.6f, 0.16f, 0.34f, foot: 0);
            Look(Kind.Hair, "Bark", 0.3f, 0.16f, 0.75f, 0.28f, bothSides: true, foot: 0);
            Look(Kind.Metal, "Brush", 1.5f, 1.5f, 0.5f, 0.1f, 0.6f);
            Look(Kind.Glow, "Brush", 2, 2, 0.2f, 0.5f, glow: 0.7f);
            Look(Kind.Ground, "Brush", 2, 2, 1, 0.12f);
            Look(Kind.Water, "Brush", 2, 2, 1, 0.3f, 0.35f);
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI/Ranch.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1440, 900);
            panel.match = 0.5f;
            Save(panel, "Assets/UI/Panel.asset");
            var look = ScriptableObject.CreateInstance<VolumeProfile>();
            Save(look, "Assets/Settings/RanchLook.asset");
            T Effect<T>() where T : VolumeComponent
            {
                var e = look.Add<T>(true);
                AssetDatabase.AddObjectToAsset(e, look);
                return e;
            }
            Effect<Tonemapping>().mode.value = TonemappingMode.Neutral;
            var bloom = Effect<Bloom>(); bloom.threshold.value = 1.05f; bloom.intensity.value = 0.3f;
            var colour = Effect<ColorAdjustments>(); colour.saturation.value = -4; colour.contrast.value = 14; colour.postExposure.value = 0.12f;
            var corners = Effect<Vignette>(); corners.intensity.value = 0.2f; corners.smoothness.value = 0.6f;
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Opening a scene unloads assets nobody holds, so take them again.
            panel = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/Panel.asset");
            look = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/RanchLook.asset");
            var sun = new GameObject("Солнце").AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.9f;
            sun.transform.rotation = Quaternion.Euler(50, -45, 0);
            var eye = new GameObject("Камера", typeof(Camera), typeof(AudioListener), typeof(YardCamera));
            eye.tag = "MainCamera";
            var cam = eye.GetComponent<Camera>();
            cam.fieldOfView = 34; cam.farClipPlane = 260; cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.93f, 0.85f, 0.72f);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            cam.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var volume = new GameObject("Цвет").AddComponent<Volume>();
            volume.isGlobal = true; volume.sharedProfile = look;
            var screen = new GameObject("Экран", typeof(UIDocument), typeof(Hud));
            screen.GetComponent<UIDocument>().panelSettings = panel;
            var hud = screen.GetComponent<Hud>();
            hud.Sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Ranch.uss");
            var game = new GameObject("Ранчо").AddComponent<RanchGame>();
            game.Hud = hud; game.Sun = sun; game.Eye = eye.GetComponent<YardCamera>();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.6f, 0.76f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.47f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.4f, 0.31f, 0.24f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = cam.backgroundColor;
            RenderSettings.fogStartDistance = 72; RenderSettings.fogEndDistance = 175;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            var pipe = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            pipe.shadowDistance = 95;
            EditorUtility.SetDirty(pipe);
            PlayerSettings.companyName = "Westward"; PlayerSettings.productName = "Путь на Запад";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.westward.ranch");
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1440; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();
        }

        static void Save(Object asset, string path) { AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(asset, path); }

        public static void BuildMac()
        {
            MakeScene();
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, "Build/Ranch.app", BuildTarget.StandaloneOSX, BuildOptions.None);
            Debug.Log("BUILD " + report.summary.result + " " + report.summary.totalErrors);
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.totalErrors == 0 ? 0 : 1);
        }
    }
}
