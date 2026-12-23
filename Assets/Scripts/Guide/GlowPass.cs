using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Draws what Glow holds: the models as flat shapes into a small picture, then the edge of those shapes over the scene. One pass for all, and none while nothing glows.
[Serializable]
public class GlowPass : CustomPass
{
    public Shader shader;

    Material paint;
    RTHandle shapes;

    static readonly int Colour = Shader.PropertyToID("_GlowColour"), Ring = Shader.PropertyToID("_GlowRing"), Cut = Shader.PropertyToID("_GlowCut"), Picture = Shader.PropertyToID("_GlowShapes");

    protected override bool executeInSceneView => false;

    protected override void Setup(ScriptableRenderContext context, CommandBuffer cmd)
    {
        paint = CoreUtils.CreateEngineMaterial(shader);
        shapes = RTHandles.Alloc(Vector2.one * 0.5f, TextureXR.slices, dimension: TextureXR.dimension, colorFormat: GraphicsFormat.R8G8B8A8_UNorm, useDynamicScale: true, name: "Glow shapes");
    }

    protected override void Execute(CustomPassContext ctx)
    {
        if (Glow.Shapes.Count == 0) return;
        float pulse = 0.82f + 0.18f * Mathf.Sin(Time.time * 3);
        CoreUtils.SetRenderTarget(ctx.cmd, shapes, ClearFlag.Color, Color.clear);
        bool any = false;
        foreach (var s in Glow.Shapes)
        {
            if (!s.look || !s.look.enabled || !s.look.gameObject.activeInHierarchy) continue;
            any = true;
            ctx.cmd.SetGlobalVector(Colour, Shade(s, pulse));
            ctx.cmd.SetGlobalTexture(Cut, s.cut ? s.cut : Texture2D.whiteTexture);
            for (int i = 0; i < s.parts; i++) ctx.cmd.DrawRenderer(s.look, paint, i, 0);
        }
        CoreUtils.SetRenderTarget(ctx.cmd, ctx.cameraColorBuffer, ClearFlag.None);
        if (any)
        {
            ctx.propertyBlock.SetTexture(Picture, shapes);
            CoreUtils.DrawFullScreen(ctx.cmd, paint, ctx.propertyBlock, 1);
        }
        foreach (var s in Glow.Shapes)
        {
            if (s.parts > 0) continue;
            ctx.cmd.SetGlobalVector(Colour, Shade(s, pulse));
            ctx.cmd.SetGlobalVector(Ring, new Vector4(s.at.x, s.at.y, s.at.z, s.radius));
            ctx.cmd.DrawProcedural(Matrix4x4.identity, paint, 2, MeshTopology.Triangles, 6);
        }
    }

    static Vector4 Shade(Glow.Shape s, float pulse)
    {
        var c = s.colour.linear;
        c.a = s.colour.a * Mathf.SmoothStep(0, 1, s.level) * pulse;
        return c;
    }

    protected override void Cleanup()
    {
        CoreUtils.Destroy(paint);
        shapes?.Release();
    }
}
