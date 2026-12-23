// Outlines and rings that draw the eye to a thing (Glow.cs, GlowPass.cs). Drawn before the picture is developed, in its brightness, so they look alike by day and night.
Shader "Hidden/WildCamping/Glow"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers metal d3d11 vulkan
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

    float4 _GlowColour, _GlowRing; // the alpha is its strength; the ring's place and radius
    TEXTURE2D(_GlowCut);
    TEXTURE2D_X(_GlowShapes);

    // 1 where nothing stands before a point, less behind something: a hand before the thing, a tree far off.
    float Clear(uint2 pixel, float depth, float slack)
    {
        float scene = LinearEyeDepth(LoadCameraDepth(pixel), _ZBufferParams);
        return lerp(1, 0.3, saturate((depth - scene - slack) / slack));
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        ZWrite Off ZTest Always

        Pass
        {
            Name "Shape"
            Cull Off
            BlendOp Max
            HLSLPROGRAM
            #pragma vertex ShapeVert
            #pragma fragment ShapeFrag
            struct Corner { float3 at : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Point { float4 at : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Point ShapeVert(Corner v)
            {
                Point o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.at = TransformWorldToHClip(TransformObjectToWorld(v.at));
                o.uv = v.uv;
                return o;
            }
            float4 ShapeFrag(Point i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_GlowCut, s_linear_repeat_sampler, i.uv).a - 0.35);
                float k = _GlowColour.a * Clear(uint2(i.at.xy) * 2, i.at.w, 0.15);
                return float4(_GlowColour.rgb * k, k); // the picture is half as wide as the scene
            }
            ENDHLSL
        }

        Pass
        {
            Name "Edge"
            Cull Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex BoxVert
            #pragma fragment EdgeFrag
            float4 _GlowBox; // of all the shapes in the picture, from -1 to 1, y upwards
            Varyings BoxVert(uint id : SV_VertexID)
            {
                static const float2 Corners[6] = { float2(0, 0), float2(1, 0), float2(1, 1), float2(0, 0), float2(1, 1), float2(0, 1) };
                Varyings o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float2 p = clamp(lerp(_GlowBox.xy, _GlowBox.zw, Corners[id]), -1, 1);
                o.positionCS = float4(p.x, p.y * _ProjectionParams.x, UNITY_RAW_FAR_CLIP_VALUE, 1);
                return o;
            }
            static const float2 Ways[8] = { float2(1, 0), float2(0.707, 0.707), float2(0, 1), float2(-0.707, 0.707), float2(-1, 0), float2(-0.707, -0.707), float2(0, -1), float2(0.707, -0.707) };
            float4 Shape(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_GlowShapes, s_linear_clamp_sampler, uv * _RTHandleScale.xy, 0); }
            float4 EdgeFrag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.positionCS.xy * _ScreenSize.zw;
                float one = _ScreenSize.y / 960; // the line is as wide at any size of the picture
                float4 here = Shape(uv), line_ = 0;
                float halo = 0;
                for (int k = 0; k < 8; k++)
                {
                    line_ = max(line_, Shape(uv + Ways[k] * 1.9 * one * _ScreenSize.zw));
                    if (k & 1) halo += Shape(uv + Ways[k] * 4.5 * one * _ScreenSize.zw).a;
                }
                float inside = saturate(here.a * 8);
                float3 colour = line_.rgb / max(line_.a, 1e-4);
                float edge = line_.a * (1 - inside), dark = saturate(halo / 4 * 1.4) * (1 - inside) * 0.45;
                float fill = here.a * 0.025 * inside;
                // A bright line with a dark rim, so that it holds on sunlit stones as in the night; and a breath of light on the thing itself.
                return float4(colour * (edge * 1.6 + fill), saturate(edge + dark * (1 - edge) + fill * 0.3));
            }
            ENDHLSL
        }

        Pass
        {
            Name "Ring"
            Cull Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex RingVert
            #pragma fragment RingFrag
            struct Point { float4 at : SV_POSITION; float2 p : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Point RingVert(uint id : SV_VertexID)
            {
                static const float2 Corners[6] = { float2(-1, -1), float2(1, -1), float2(1, 1), float2(-1, -1), float2(1, 1), float2(-1, 1) };
                Point o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p = Corners[id] * 1.25;
                float3 mid = GetCameraRelativePositionWS(_GlowRing.xyz);
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                // Never so small that it is lost: a hundredth of the picture's height.
                float far = max(0.1, TransformWorldToHClip(mid).w), radius = max(_GlowRing.w, far * 0.012);
                o.at = TransformWorldToHClip(mid + (right * o.p.x + up * o.p.y) * radius);
                return o;
            }
            float4 RingFrag(Point i) : SV_Target
            {
                float r = length(i.p), w = max(fwidth(r), 1e-4), off = abs(r - 1);
                float edge = saturate(1.6 - off / w), dark = saturate(1 - off / (w * 5)) * 0.35, fill = saturate(1 - r) * 0.12;
                float k = _GlowColour.a * Clear(uint2(i.at.xy), i.at.w, 0.6);
                return float4(_GlowColour.rgb * (edge * 1.15 + fill), saturate(edge + dark * (1 - edge) + fill * 0.3)) * k;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
