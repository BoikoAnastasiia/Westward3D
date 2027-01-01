using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Westward
{
    /// <summary>
    /// Keeps the game smooth on any screen. The world is drawn with fewer points than a Retina screen has and then made sharp again,
    /// the words and the windows always stay in full size. When frames are late, the world gets a little coarser, when there is time, finer.
    /// </summary>
    public class Smooth : MonoBehaviour
    {
        /// <summary>For measuring: nothing is changed by itself.</summary>
        public static bool Free;
        const int Wanted = 60; const float Points = 2.3e6f, Least = 0.42f;
        UniversalRenderPipelineAsset pipe; float sum, scale; int frames, calm, width, height;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() => DontDestroyOnLoad(new GameObject("Плавность").AddComponent<Smooth>().gameObject);

        float Most => Mathf.Clamp(Mathf.Sqrt(Points / (Screen.width * (float)Screen.height)), Least, 1);

        void Awake()
        {
            pipe = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (!pipe || Application.isEditor) { enabled = false; return; }
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = Wanted; pipe.upscalingFilter = UpscalingFilterSelection.FSR; Fit();
        }

        void Fit() { width = Screen.width; height = Screen.height; scale = Most; pipe.renderScale = scale; }

        /// <summary>Close to the ground the eye sees a small place: shadows are drawn only there and come out finer.</summary>
        public static float Shade(float eye) => eye > 88 ? Mathf.Min(eye * 1.45f, 190) : Mathf.Clamp(28 + eye * 1.5f, 34, 95);
        Transform eye; float shade = 95;
        void LateUpdate()
        {
            if (!eye) { if (!Camera.main) return; eye = Camera.main.transform; }
            float want = Shade(eye.position.y / Mathf.Max(0.35f, -eye.forward.y)); if (Mathf.Abs(want - shade) > 1.5f) { pipe.shadowDistance = shade = want; int parts = want < 62 ? 2 : 4; if (pipe.shadowCascadeCount != parts) pipe.shadowCascadeCount = parts; }
        }

        void Update()
        {
            if (Free) { sum = frames = 0; return; }
            if (Screen.width != width || Screen.height != height) Fit();
            if (Time.unscaledDeltaTime > 0.25f) return; // a window was opened or the town was built: not a slow picture
            sum += Time.unscaledDeltaTime; if (++frames < 45) return;
            float mean = sum / frames; sum = frames = 0;
            if (mean > 1.15f / Wanted) { scale = Mathf.Max(Least, scale * 0.9f); calm = 0; }
            else if (mean < 1.03f / Wanted && ++calm > 12) { scale = Mathf.Min(Most, scale * 1.05f); calm = 0; }
            else return;
            if (Mathf.Abs(pipe.renderScale - scale) > 0.01f) pipe.renderScale = scale;
        }
    }
}
