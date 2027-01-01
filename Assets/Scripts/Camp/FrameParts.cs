using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// For the stage `hitches`: splits a long frame into what the scripts took, what drawing took on the main thread, and what lay between two frames (waiting for the graphics card or for the machine).
[DefaultExecutionOrder(-32000)]
public class FrameParts : MonoBehaviour
{
    public static readonly List<string> Slow = new();
    public static float Since;
    public static double Began;
    double started, drawing, drawn, ended;
    int collected;

    void OnEnable() { RenderPipelineManager.beginContextRendering += Draws; RenderPipelineManager.endContextRendering += Drew; StartCoroutine(Ends()); }
    void OnDisable() { RenderPipelineManager.beginContextRendering -= Draws; RenderPipelineManager.endContextRendering -= Drew; }
    void Draws(ScriptableRenderContext _, List<Camera> __) { if (drawing < started) drawing = Time.realtimeSinceStartupAsDouble; }
    void Drew(ScriptableRenderContext _, List<Camera> __) => drawn = Time.realtimeSinceStartupAsDouble;
    IEnumerator Ends() { var end = new WaitForEndOfFrame(); while (true) { yield return end; ended = Time.realtimeSinceStartupAsDouble; } }

    void Update()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        int gc = System.GC.CollectionCount(0);
        if (started > 0 && now - started > 0.028)
            Slow.Add($"{started - Since:0.00} s: {(now - started) * 1000:0} ms = scripts {(drawing - started) * 1000:0} + drawing {(drawn - drawing) * 1000:0} + rest of the frame {(ended - drawn) * 1000:0} + between frames {(now - ended) * 1000:0}{(gc > collected ? ", garbage collected" : "")}");
        (started, collected) = (now, gc);
        Began = now;
    }
}
