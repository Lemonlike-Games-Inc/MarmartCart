using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

/// <summary>
/// MarmartFX full-screen style filters (ink outlines, pixelate, oil paint, watercolor, paper,
/// grain, scanlines, misregistration...). Unity 6 / URP 17 Render Graph version of the
/// HadesStyle PostFX feature. Driven by the MarmartFXPostFX volume override.
///
/// Only added to MarmartFX/Settings/FX_Renderer (used by FX_TestScene cameras), never to PC_Renderer.
/// </summary>
public class MarmartFXPostFXFeature : ScriptableRendererFeature
{
    public Shader shader;
    public RenderPassEvent passEvent = RenderPassEvent.BeforeRenderingPostProcessing;
    [Tooltip("Objects on these layers are skipped by the style filter (no stylizing, no ink lines). Default: Cart.")]
    public LayerMask excludeLayers = 1 << 7;

    [Tooltip("Draw passes tagged LightMode=MarmartFXOverlay (player outline) after post-processing, so the style filters, color grading and tonemapping don't touch them.")]
    public bool drawOverlay = true;

    Material m_Material;
    Material m_MaskMaterial;
    MarmartFXPass m_Pass;
    OverlayPass m_Overlay;
    Material m_SpeedBlurMaterial;
    SpeedBlurPass m_SpeedBlur;
    // Same shader, own material: two passes in one camera must not share material values.
    Material m_HitFlashMaterial;
    SpeedBlurPass m_HitFlash;

    /// Per-camera radial speed blur, written each frame by MarmartFXCartJuice while a player boosts:
    /// x = strength, yz = blur centre (viewport 0..1, the player's cart), w = sharp radius.
    public static readonly System.Collections.Generic.Dictionary<Camera, Vector4> SpeedBlur =
        new System.Collections.Generic.Dictionary<Camera, Vector4>();
    /// Per-camera manga speed lines at the edge of the view, drawn in the blur pass. Same writer and centre as SpeedBlur.
    public struct EdgeLines
    {
        public Vector4 color; // rgb, opacity
        public Vector4 shape; // start (0 = cart, 1 = edge), lines around the view, width, shots per second
        public float shades;  // how much lighter the lightest line is
    }
    public static readonly System.Collections.Generic.Dictionary<Camera, EdgeLines> SpeedLines =
        new System.Collections.Generic.Dictionary<Camera, EdgeLines>();
    /// Per-camera hit flash (rgb, amount), e.g. when a player loses carts.
    public static readonly System.Collections.Generic.Dictionary<Camera, Vector4> HitFlash =
        new System.Collections.Generic.Dictionary<Camera, Vector4>();

    public override void Create()
    {
        if (shader == null)
            shader = Shader.Find("Hidden/MarmartFX/PostFX");
        if (shader != null && m_Material == null)
            m_Material = CoreUtils.CreateEngineMaterial(shader);

        m_Pass = new MarmartFXPass { renderPassEvent = passEvent };
        var maskShader = Shader.Find("Hidden/MarmartFX/ExcludeMask");
        if (maskShader != null && m_MaskMaterial == null) m_MaskMaterial = CoreUtils.CreateEngineMaterial(maskShader);
        m_Overlay = new OverlayPass { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing };
        CreateBlurMaterials();
        // The blur comes before the HUD, so only the world smears. The flash still covers everything.
        m_SpeedBlur = new SpeedBlurPass("MarmartFX Speed Blur") { renderPassEvent = HudShapes.HudPass - 1 };
        m_HitFlash = new SpeedBlurPass("MarmartFX Hit Flash") { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing };
    }

    void CreateBlurMaterials()
    {
        if (m_SpeedBlurMaterial != null && m_HitFlashMaterial != null) return;
        var blurShader = Shader.Find("Hidden/MarmartFX/SpeedBlur");
        if (blurShader == null) return;
        if (m_SpeedBlurMaterial == null) m_SpeedBlurMaterial = CoreUtils.CreateEngineMaterial(blurShader);
        if (m_HitFlashMaterial == null) m_HitFlashMaterial = CoreUtils.CreateEngineMaterial(blurShader);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        var camType = renderingData.cameraData.cameraType;
        if (camType == CameraType.Preview || camType == CameraType.Reflection) return;
        if (SpeedBlur.Count > 0 || HitFlash.Count > 0) CreateBlurMaterials();
        var cam = renderingData.cameraData.camera;
        if (m_SpeedBlurMaterial != null && SpeedBlur.TryGetValue(cam, out var sb))
        {
            SpeedLines.TryGetValue(cam, out var lines);
            m_SpeedBlur.Setup(m_SpeedBlurMaterial, sb, Vector4.zero, lines);
            renderer.EnqueuePass(m_SpeedBlur);
        }
        // Flash before the overlay (player outline, trails, sparks), so those stay sharp on top of it.
        if (m_HitFlashMaterial != null && HitFlash.TryGetValue(cam, out var hf) && hf.w > 0.001f)
        {
            m_HitFlash.Setup(m_HitFlashMaterial, Vector4.zero, hf);
            renderer.EnqueuePass(m_HitFlash);
        }
        EnqueueStylePass(renderer, ref renderingData);

        // The overlay normally draws after post-processing. While this camera's view is dark (the game's
        // Blackout, PlayerViewDarkness) it draws before it instead: the darkness layer comes right after
        // HudShapes.HudPass, so it then covers the overlay (loot bubbles, outlines, trails) like the rest
        // of the world. Enqueued after the style pass, so the style filters still do not touch it.
        if (drawOverlay && m_Overlay != null)
        {
            m_Overlay.renderPassEvent = IsViewDark(cam) ? HudShapes.HudPass : RenderPassEvent.AfterRenderingPostProcessing;
            renderer.EnqueuePass(m_Overlay);
        }
    }

    void EnqueueStylePass(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (m_Material == null) return;
        if (!renderingData.cameraData.postProcessEnabled) return;

        var settings = VolumeManager.instance.stack.GetComponent<MarmartFXPostFX>();
        if (settings == null || !settings.IsActive()) return;

        m_Pass.Setup(m_Material, settings);
        m_Pass.SetExclude(m_MaskMaterial, excludeLayers);
        renderer.EnqueuePass(m_Pass);
    }

    static bool IsViewDark(Camera cam)
    {
        return HudShapes.TryGetViewPlayer(cam, out int playerIndex) && PlayerViewDarkness.StrengthFor(playerIndex) > 0f;
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(m_Material);
        m_Material = null;
        CoreUtils.Destroy(m_MaskMaterial);
        m_MaskMaterial = null;
        CoreUtils.Destroy(m_SpeedBlurMaterial);
        m_SpeedBlurMaterial = null;
        CoreUtils.Destroy(m_HitFlashMaterial);
        m_HitFlashMaterial = null;
    }

    class MarmartFXPass : ScriptableRenderPass
    {
        static readonly int s_Intensity = Shader.PropertyToID("_Intensity");
        static readonly int s_OutlineColor = Shader.PropertyToID("_OutlineColor");
        static readonly int s_OutlineParams = Shader.PropertyToID("_OutlineParams");
        static readonly int s_PaintParams = Shader.PropertyToID("_PaintParams");
        static readonly int s_Style0 = Shader.PropertyToID("_StyleParams0");
        static readonly int s_Style1 = Shader.PropertyToID("_StyleParams1");
        static readonly int s_Style2 = Shader.PropertyToID("_StyleParams2");
        static readonly int s_ShadowHue = Shader.PropertyToID("_ShadowHue");

        static readonly int s_ExcludeMask = Shader.PropertyToID("_MarmartFXExcludeMask");
        static readonly int s_ExcludeOn = Shader.PropertyToID("_MarmartFXExcludeOn");
        static readonly ShaderTagId[] s_MaskTags =
        {
            new ShaderTagId("UniversalForward"), new ShaderTagId("UniversalForwardOnly"), new ShaderTagId("SRPDefaultUnlit")
        };

        Material m_Material;
        Material m_MaskMaterial;
        LayerMask m_ExcludeLayers;

        class PassData
        {
            public TextureHandle source;
            public TextureHandle mask;
            public bool hasMask;
            public Material material;
        }

        class MaskPassData { public RendererListHandle list; }

        public void SetExclude(Material maskMaterial, LayerMask layers)
        {
            m_MaskMaterial = maskMaterial;
            m_ExcludeLayers = layers;
        }

        public MarmartFXPass()
        {
            profilingSampler = new ProfilingSampler("MarmartFX PostFX");
            requiresIntermediateTexture = true;
        }

        public void Setup(Material material, MarmartFXPostFX s)
        {
            m_Material = material;
            ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);

            material.SetFloat(s_Intensity, s.intensity.value);
            material.SetColor(s_OutlineColor, s.outlineColor.value);
            material.SetVector(s_OutlineParams, new Vector4(
                s.outlineThickness.value, s.depthThreshold.value, s.normalThreshold.value, s.fadeDistance.value));
            material.SetVector(s_PaintParams, new Vector4(s.posterizeSteps.value, s.shadowHueStrength.value, 0f, 0f));
            material.SetColor(s_ShadowHue, s.shadowHue.value);
            material.SetVector(s_Style0, new Vector4(s.pixelSize.value, s.kuwaharaRadius.value, s.watercolorBleed.value, s.lineWobble.value));
            material.SetVector(s_Style1, new Vector4(s.wobbleFps.value, s.wobbleScale.value, s.paperStrength.value, s.paperScale.value));
            material.SetVector(s_Style2, new Vector4(s.filmGrain.value, s.scanlines.value, s.misregistration.value, s.ditherStrength.value));
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (m_Material == null) return;
            var resourceData = frameData.Get<UniversalResourceData>();
            if (resourceData.isActiveTargetBackBuffer) return;

            TextureHandle source = resourceData.activeColorTexture;
            var desc = renderGraph.GetTextureDesc(source);
            desc.name = "_MarmartFXPostFX";
            desc.clearBuffer = false;
            desc.depthBufferBits = DepthBits.None;
            desc.msaaSamples = MSAASamples.None;
            TextureHandle destination = renderGraph.CreateTexture(desc);

            // Exclude mask: objects on excludeLayers (carts) drawn as 1, depth-tested against the scene.
            TextureHandle mask = TextureHandle.nullHandle;
            bool hasMask = m_MaskMaterial != null && m_ExcludeLayers.value != 0 && resourceData.activeDepthTexture.IsValid();
            if (hasMask)
            {
                var renderingData = frameData.Get<UniversalRenderingData>();
                var cameraData = frameData.Get<UniversalCameraData>();
                var lightData = frameData.Get<UniversalLightData>();
                var maskDesc = desc;
                maskDesc.name = "_MarmartFXExcludeMask";
                maskDesc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8_UNorm;
                maskDesc.clearBuffer = true;
                maskDesc.clearColor = Color.clear;
                mask = renderGraph.CreateTexture(maskDesc);

                var ds = RenderingUtils.CreateDrawingSettings(new System.Collections.Generic.List<ShaderTagId>(s_MaskTags), renderingData, cameraData, lightData, SortingCriteria.None);
                ds.overrideMaterial = m_MaskMaterial;
                ds.overrideMaterialPassIndex = 0;
                var filter = new FilteringSettings(RenderQueueRange.all, m_ExcludeLayers);
                var param = new RendererListParams(renderingData.cullResults, ds, filter);

                using (var mb = renderGraph.AddRasterRenderPass<MaskPassData>("MarmartFX Exclude Mask", out var md, profilingSampler))
                {
                    md.list = renderGraph.CreateRendererList(param);
                    mb.UseRendererList(md.list);
                    mb.SetRenderAttachment(mask, 0);
                    mb.SetRenderAttachmentDepth(resourceData.activeDepthTexture, AccessFlags.Read);
                    mb.SetRenderFunc((MaskPassData d, RasterGraphContext ctx) => ctx.cmd.DrawRendererList(d.list));
                }
            }

            using (var builder = renderGraph.AddRasterRenderPass<PassData>("MarmartFX PostFX", out var data, profilingSampler))
            {
                data.source = source;
                data.material = m_Material;
                data.mask = mask;
                data.hasMask = hasMask;
                if (hasMask) builder.UseTexture(mask);
                builder.UseTexture(source);
                if (resourceData.cameraDepthTexture.IsValid()) builder.UseTexture(resourceData.cameraDepthTexture);
                if (resourceData.cameraNormalsTexture.IsValid()) builder.UseTexture(resourceData.cameraNormalsTexture);
                builder.SetRenderAttachment(destination, 0);
                builder.SetRenderFunc((PassData d, RasterGraphContext ctx) =>
                {
                    if (d.hasMask) d.material.SetTexture(s_ExcludeMask, d.mask);
                    d.material.SetFloat(s_ExcludeOn, d.hasMask ? 1f : 0f);
                    Blitter.BlitTexture(ctx.cmd, d.source, new Vector4(1, 1, 0, 0), d.material, 0);
                });
            }

            resourceData.cameraColor = destination;
        }
    }

    /// Radial zoom blur around the player's cart: the scene stretches outward while boosting.
    /// Also used on its own, with no blur, for the hit flash.
    class SpeedBlurPass : ScriptableRenderPass
    {
        static readonly int s_Params = Shader.PropertyToID("_SpeedBlur");
        static readonly int s_Flash = Shader.PropertyToID("_HitFlash");
        static readonly int s_LineColor = Shader.PropertyToID("_LineColor");
        static readonly int s_LineShape = Shader.PropertyToID("_LineShape");
        static readonly int s_LineShades = Shader.PropertyToID("_LineShades");
        Material m_Mat;
        Vector4 m_Params, m_Flash;
        EdgeLines m_Lines;
        readonly string m_Name;
        class PassData { public TextureHandle source; public Material material; public Vector4 p, f; public EdgeLines lines; }

        public SpeedBlurPass(string name)
        {
            m_Name = name;
            profilingSampler = new ProfilingSampler(name);
            requiresIntermediateTexture = true;
        }

        public void Setup(Material m, Vector4 p, Vector4 f, EdgeLines lines = default) { m_Mat = m; m_Params = p; m_Flash = f; m_Lines = lines; }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (m_Mat == null) return;
            var resourceData = frameData.Get<UniversalResourceData>();
            if (resourceData.isActiveTargetBackBuffer || !resourceData.activeColorTexture.IsValid()) return;
            TextureHandle source = resourceData.activeColorTexture;
            var desc = renderGraph.GetTextureDesc(source);
            desc.name = "_MarmartFXSpeedBlur";
            desc.clearBuffer = false;
            desc.depthBufferBits = DepthBits.None;
            desc.msaaSamples = MSAASamples.None;
            TextureHandle destination = renderGraph.CreateTexture(desc);
            using (var builder = renderGraph.AddRasterRenderPass<PassData>(m_Name, out var data, profilingSampler))
            {
                data.source = source;
                data.material = m_Mat;
                data.p = m_Params;
                data.f = m_Flash;
                data.lines = m_Lines;
                builder.UseTexture(source);
                builder.SetRenderAttachment(destination, 0);
                builder.SetRenderFunc((PassData d, RasterGraphContext ctx) =>
                {
                    d.material.SetVector(s_Params, d.p);
                    d.material.SetVector(s_Flash, d.f);
                    d.material.SetVector(s_LineColor, d.lines.color);
                    d.material.SetVector(s_LineShape, d.lines.shape);
                    d.material.SetFloat(s_LineShades, d.lines.shades);
                    Blitter.BlitTexture(ctx.cmd, d.source, new Vector4(1, 1, 0, 0), d.material, 0);
                });
            }
            resourceData.cameraColor = destination;
        }
    }

    /// Draws renderers whose shader has a LightMode=MarmartFXOverlay pass on top of the final
    /// post-processed image, depth-tested (and stencil-tested) against the scene.
    /// AddRenderPasses moves it before post-processing while the camera's view is dark.
    class OverlayPass : ScriptableRenderPass
    {
        static readonly ShaderTagId s_Tag = new ShaderTagId("MarmartFXOverlay");
        static readonly ShaderTagId s_TagGlow = new ShaderTagId("MarmartFXOverlayGlow");

        class PassData { public RendererListHandle list; }

        public OverlayPass()
        {
            profilingSampler = new ProfilingSampler("MarmartFX Overlay");
            requiresIntermediateTexture = true;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resourceData = frameData.Get<UniversalResourceData>();
            var renderingData = frameData.Get<UniversalRenderingData>();
            var cameraData = frameData.Get<UniversalCameraData>();
            var lightData = frameData.Get<UniversalLightData>();
            if (!resourceData.activeColorTexture.IsValid() || !resourceData.activeDepthTexture.IsValid()) return;

            var drawSettings = RenderingUtils.CreateDrawingSettings(s_Tag, renderingData, cameraData, lightData, SortingCriteria.CommonTransparent);
            drawSettings.SetShaderPassName(1, s_TagGlow);
            var filter = new FilteringSettings(RenderQueueRange.all);
            var param = new RendererListParams(renderingData.cullResults, drawSettings, filter);

            using (var builder = renderGraph.AddRasterRenderPass<PassData>("MarmartFX Overlay", out var data, profilingSampler))
            {
                data.list = renderGraph.CreateRendererList(param);
                builder.UseRendererList(data.list);
                builder.SetRenderAttachment(resourceData.activeColorTexture, 0);
                builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture, AccessFlags.Read);
                builder.SetRenderFunc((PassData d, RasterGraphContext ctx) => ctx.cmd.DrawRendererList(d.list));
            }
        }
    }
}
