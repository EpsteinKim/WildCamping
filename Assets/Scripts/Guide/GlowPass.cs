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

    static readonly int Colour = Shader.PropertyToID("_GlowColour"), Ring = Shader.PropertyToID("_GlowRing"), Cut = Shader.PropertyToID("_GlowCut"), Picture = Shader.PropertyToID("_GlowShapes"), Box = Shader.PropertyToID("_GlowBox"), Through = Shader.PropertyToID("_GlowThrough"),
        Land = Shader.PropertyToID("_GlowLand"), LandAt = Shader.PropertyToID("_GlowLandAt"), LandHigh = Shader.PropertyToID("_GlowLandHigh");

    protected override bool executeInSceneView => false;

    protected override void Setup(ScriptableRenderContext context, CommandBuffer cmd)
    {
        paint = CoreUtils.CreateEngineMaterial(shader);
        shapes = RTHandles.Alloc(Vector2.one * 0.5f, TextureXR.slices, dimension: TextureXR.dimension, colorFormat: GraphicsFormat.R8G8B8A8_UNorm, useDynamicScale: true, name: "Glow shapes");
    }

    /// For the check of its cost: drawn so many times over, since once is less than the noise of the machine.
    public static int Times = 1;

    protected override void Execute(CustomPassContext ctx) { for (int i = 0; i < Times; i++) Paint(ctx); }

    void Paint(CustomPassContext ctx)
    {
        if (Glow.Shapes.Count == 0) return;
        float pulse = 0.82f + 0.18f * Mathf.Sin(Time.time * 3);
        ctx.cmd.SetGlobalFloat(Through, Glow.Through);
        if (Glow.Ground)
        {
            var (data, at) = (Glow.Ground.terrainData, Glow.Ground.transform.position);
            float n = data.heightmapResolution, half = 0.5f / n, share = (n - 1) / n; // the first and last height stand on the rim, half a dot inside the picture
            ctx.cmd.SetGlobalTexture(Land, data.heightmapTexture);
            ctx.cmd.SetGlobalVector(LandAt, new Vector4(share / data.size.x, share / data.size.z, half - at.x * share / data.size.x, half - at.z * share / data.size.z));
            ctx.cmd.SetGlobalVector(LandHigh, new Vector4(data.size.y * 65535f / 32766f, at.y)); // half of the 16 bits hold the whole height
        }
        CoreUtils.SetRenderTarget(ctx.cmd, shapes, ClearFlag.Color, Color.clear);
        bool any = false;
        var box = new Vector4(1, 1, -1, -1); // left, bottom, right and top of all of them in the picture, from -1 to 1
        var project = ctx.hdCamera.camera.projectionMatrix * ctx.hdCamera.camera.worldToCameraMatrix;
        foreach (var s in Glow.Shapes)
        {
            if (!s.look || !s.look.enabled || !s.look.gameObject.activeInHierarchy) continue;
            any = true;
            Widen(ref box, s.look.bounds, project);
            ctx.cmd.SetGlobalVector(Colour, Shade(s, pulse));
            ctx.cmd.SetGlobalTexture(Cut, s.cut ? s.cut : Texture2D.whiteTexture);
            for (int i = 0; i < s.parts; i++) ctx.cmd.DrawRenderer(s.look, paint, i, 0);
        }
        CoreUtils.SetRenderTarget(ctx.cmd, ctx.cameraColorBuffer, ClearFlag.None);
        if (any)
        {
            ctx.propertyBlock.SetTexture(Picture, shapes);
            ctx.propertyBlock.SetVector(Box, box + new Vector4(-0.02f, -0.02f, 0.02f, 0.02f)); // and the width of the line
            ctx.cmd.DrawProcedural(Matrix4x4.identity, paint, 1, MeshTopology.Triangles, 6, 1, ctx.propertyBlock);
        }
        foreach (var s in Glow.Shapes)
        {
            if (s.parts > 0) continue;
            ctx.cmd.SetGlobalVector(Colour, Shade(s, pulse));
            ctx.cmd.SetGlobalVector(Ring, new Vector4(s.at.x, s.at.y, s.at.z, s.radius));
            ctx.cmd.DrawProcedural(Matrix4x4.identity, paint, 2, MeshTopology.Triangles, 6);
        }
    }

    static void Widen(ref Vector4 box, Bounds b, Matrix4x4 project)
    {
        for (int i = 0; i < 8; i++)
        {
            var at = b.center + Vector3.Scale(b.extents, new Vector3(i & 1, i >> 1 & 1, i >> 2) * 2 - Vector3.one);
            var p = project * new Vector4(at.x, at.y, at.z, 1);
            if (p.w < 0.05f) { box = new Vector4(-1, -1, 1, 1); return; } // it reaches behind the eye
            box = new Vector4(Mathf.Min(box.x, p.x / p.w), Mathf.Min(box.y, p.y / p.w), Mathf.Max(box.z, p.x / p.w), Mathf.Max(box.w, p.y / p.w));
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
