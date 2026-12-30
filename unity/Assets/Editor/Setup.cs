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
            File.Copy(Path.Combine(Application.dataPath, "../../data/design/ranch.json"), "Assets/Resources/ranch.json", true);
            AssetDatabase.ImportAsset("Assets/Resources/ranch.json");
        }

        [MenuItem("Westward/Собрать сцену заново")]
        public static void MakeScene()
        {
            CopyData();
            var paint = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            paint.SetFloat("_Smoothness", 0.06f);
            Save(paint, "Assets/Resources/Paint.mat");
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
            var bloom = Effect<Bloom>(); bloom.threshold.value = 1.1f; bloom.intensity.value = 0.25f;
            var colour = Effect<ColorAdjustments>(); colour.saturation.value = -4; colour.contrast.value = 8; colour.postExposure.value = 0.1f;
            EditorUtility.SetDirty(look);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Opening a scene unloads assets nobody holds, so take them again.
            panel = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/Panel.asset");
            look = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/RanchLook.asset");
            var sun = new GameObject("Солнце").AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.75f;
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
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.52f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.34f, 0.26f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = cam.backgroundColor;
            RenderSettings.fogStartDistance = 50; RenderSettings.fogEndDistance = 125;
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
