using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Westward
{
    /// <summary>A shape nobody sees until the mouse is over it: the wall or the roof that will be put back.</summary>
    public class Ghost : MonoBehaviour
    {
        public Mesh Shape;
        public static Ghost Put(Sculpt s, Transform on) { var g = Shapes.Group("Будет здесь", on, Vector3.zero).gameObject.AddComponent<Ghost>(); g.Shape = s.ToMesh("Будет здесь"); return g; }
    }

    /// <summary>A glowing line around things and people. The shapes are drawn into a mask, the line goes along its edge.</summary>
    public static class Outline
    {
        static readonly Dictionary<Object, (Renderer[] things, Ghost[] ghosts)> lit = new Dictionary<Object, (Renderer[], Ghost[])>();
        static Pass pass;

        public static void Set(Component who, bool on, params Transform[] parts)
        {
            if (!on) { lit.Remove(who); return; }
            var things = new List<Renderer>(); var ghosts = new List<Ghost>();
            foreach (var p in parts.Length > 0 ? parts : new[] { who.transform }) if (p) { things.AddRange(p.GetComponentsInChildren<Renderer>()); ghosts.AddRange(p.GetComponentsInChildren<Ghost>()); }
            lit[who] = (things.ToArray(), ghosts.ToArray());
            if (pass != null) return;
            pass = new Pass(new Material(Resources.Load<Material>("Look/Outline"))); RenderPipelineManager.beginCameraRendering -= Before; RenderPipelineManager.beginCameraRendering += Before;
        }

        public static bool Lit(Object who) => lit.ContainsKey(who);

        static void Before(ScriptableRenderContext _, Camera cam)
        {
            if (lit.Count > 0 && cam.cameraType == CameraType.Game) cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
        }

        class Pass : ScriptableRenderPass
        {
            readonly Material line; readonly Dictionary<Material, int> masks = new Dictionary<Material, int>();
            class Data { public Pass All; }
            class Line { public TextureHandle Mask; public Material With; }

            public Pass(Material m) { line = m; line.SetColor("_OutlineColour", Shapes.Hex("#FFD66B").linear * 1.5f); renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing; }

            int MaskOf(Material m) { if (!masks.TryGetValue(m, out int k)) masks[m] = k = m.FindPass("Mask"); return k; }

            void Draw(RasterCommandBuffer cmd)
            {
                foreach (var (things, ghosts) in lit.Values)
                {
                    foreach (var r in things)
                    {
                        if (!r || !r.enabled || !r.gameObject.activeInHierarchy || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                        var m = r.sharedMaterial; int k = MaskOf(m); if (k >= 0) cmd.DrawRenderer(r, m, 0, k);
                    }
                    foreach (var g in ghosts) if (g) cmd.DrawMesh(g.Shape, g.transform.localToWorldMatrix, line, 0, 0);
                }
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var screen = frame.Get<UniversalResourceData>(); var about = frame.Get<UniversalCameraData>().cameraTargetDescriptor;
                about.graphicsFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8_UNorm; about.depthStencilFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.None; about.msaaSamples = 1;
                var mask = UniversalRenderer.CreateRenderGraphTexture(graph, about, "Маска контура", true, FilterMode.Bilinear);
                using (var b = graph.AddRasterRenderPass<Data>("Маска контура", out var data))
                {
                    data.All = this; b.SetRenderAttachment(mask, 0); b.AllowPassCulling(false);
                    b.SetRenderFunc((Data d, RasterGraphContext c) => d.All.Draw(c.cmd));
                }
                using (var b = graph.AddRasterRenderPass<Line>("Контур", out var data))
                {
                    data.Mask = mask; data.With = line; b.UseTexture(mask); b.SetRenderAttachment(screen.activeColorTexture, 0);
                    b.SetRenderFunc((Line d, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, d.Mask, new Vector4(1, 1, 0, 0), d.With, 1));
                }
            }
        }
    }
}
