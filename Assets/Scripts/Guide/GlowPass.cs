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

    static readonly int Colour = Shader.PropertyToID("_GlowColour"), Ring = Shader.PropertyToID("_GlowRing"), Tall = Shader.PropertyToID("_GlowTall"), Cut = Shader.PropertyToID("_GlowCut"), Picture = Shader.PropertyToID("_GlowShapes"), Cells = Shader.PropertyToID("_GlowCells"), Through = Shader.PropertyToID("_GlowThrough"),
        Land = Shader.PropertyToID("_GlowLand"), LandAt = Shader.PropertyToID("_GlowLandAt"), LandHigh = Shader.PropertyToID("_GlowLandHigh");

    protected override bool executeInSceneView => false;

    protected override void Setup(ScriptableRenderContext context, CommandBuffer cmd)
    {
        paint = CoreUtils.CreateEngineMaterial(shader);
        // Four samples a dot: one alone gives a slanting rod steps two dots high, and a fine line along them falls into dashes.
        shapes = RTHandles.Alloc(Vector2.one * 0.5f, TextureXR.slices, dimension: TextureXR.dimension, colorFormat: GraphicsFormat.R8G8B8A8_UNorm, useDynamicScale: true, msaaSamples: MSAASamples.MSAA4x, name: "Glow shapes");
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
        Vector4 shaded = default;
        Texture cutter = null;
        filled = 0;
        System.Array.Clear(full, 0, full.Length);
        var project = ctx.hdCamera.camera.projectionMatrix * ctx.hdCamera.camera.worldToCameraMatrix;
        foreach (var s in Glow.Shapes)
        {
            if (!s.look || !s.look.enabled || !s.look.gameObject.activeInHierarchy) continue;
            if (Seen(s.look.bounds, project) is not { } seen || seen.w - seen.y < 0.014f && seen.z - seen.x < 0.008f) continue; // smaller than ten dots an edge is only a blot; its name is there
            Fill(seen);
            // Most of them look alike: only what changes is told.
            var (shade, cut) = (Shade(s, pulse), s.cut ? s.cut : Texture2D.whiteTexture);
            if (!any || shade != shaded) ctx.cmd.SetGlobalVector(Colour, shaded = shade);
            if (!any || cut != cutter) ctx.cmd.SetGlobalTexture(Cut, cutter = cut);
            any = true;
            for (int i = 0; i < s.parts; i++) ctx.cmd.DrawRenderer(s.look, paint, i, 0);
        }
        CoreUtils.SetRenderTarget(ctx.cmd, ctx.cameraColorBuffer, ClearFlag.None);
        if (any && filled > 0)
        {
            ctx.propertyBlock.SetTexture(Picture, shapes);
            ctx.propertyBlock.SetFloatArray(Cells, cells);
            ctx.cmd.DrawProcedural(Matrix4x4.identity, paint, 1, MeshTopology.Triangles, 6 * filled, 1, ctx.propertyBlock);
        }
        foreach (var s in Glow.Shapes)
        {
            if (s.parts > 0) continue;
            ctx.cmd.SetGlobalVector(Colour, Shade(s, pulse));
            ctx.cmd.SetGlobalVector(Ring, new Vector4(s.at.x, s.at.y, s.at.z, s.radius));
            ctx.cmd.SetGlobalFloat(Tall, s.tall);
            ctx.cmd.DrawProcedural(Matrix4x4.identity, paint, 2, MeshTopology.Triangles, 6);
        }
    }

    // The picture in cells: only those with a shape in them are searched for its edge.
    const int Across = 32, Down = 18;
    readonly bool[] full = new bool[Across * Down];
    readonly float[] cells = new float[Across * Down];
    int filled;

    void Fill(Vector4 box)
    {
        const float line = 0.012f; // the width of the line and its dark rim, with room to spare
        int Cell(float p, int of) => Mathf.Clamp(Mathf.FloorToInt((p + 1) / 2 * of), 0, of - 1);
        for (int y = Cell(box.y - line * 16 / 9, Down); y <= Cell(box.w + line * 16 / 9, Down); y++)
            for (int x = Cell(box.x - line, Across); x <= Cell(box.z + line, Across); x++)
                if (!full[y * Across + x]) { full[y * Across + x] = true; cells[filled++] = y * Across + x; }
    }

    /// Left, bottom, right and top in the picture, from -1 to 1; null for what lies outside it.
    static Vector4? Seen(Bounds b, Matrix4x4 project)
    {
        const float eye = 0.05f, line = 0.03f; // where it is cut off before the eye; of one just outside the line may still be seen
        var box = new Vector4(9, 9, -9, -9);
        for (int i = 0; i < 8; i++) corners[i] = project * (Vector4)(b.center + Vector3.Scale(b.extents, new Vector3(i & 1, i >> 1 & 1, i >> 2) * 2 - Vector3.one)) + project.GetColumn(3);
        for (int i = 0; i < 8; i++)
        {
            var p = corners[i];
            if (p.w >= eye) Add(p);
            for (int k = 1; k < 8; k <<= 1) if ((i & k) == 0 && corners[i | k] is var q && p.w < eye != q.w < eye) Add(Vector4.Lerp(p, q, (eye - p.w) / (q.w - p.w)));
        }
        return box.x > 1 + line || box.y > 1 + line || box.z < -1 - line || box.w < -1 - line ? null : box;
        void Add(Vector4 p) => box = new Vector4(Mathf.Min(box.x, p.x / p.w), Mathf.Min(box.y, p.y / p.w), Mathf.Max(box.z, p.x / p.w), Mathf.Max(box.w, p.y / p.w));
    }
    static readonly Vector4[] corners = new Vector4[8];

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
