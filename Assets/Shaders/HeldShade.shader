// The shade a hand throws on what it holds, along the fingers: a thin shell round the thing (Tools/hands/shade.py) that only darkens. Its alpha is the light the hand takes away.
Shader "WildCamping/HeldShade"
{
    Properties { _Much("How closed the hand is", Range(0, 1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent-240" "RenderType" = "HDUnlitShader" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Cull Back ZWrite Off ZTest LEqual
            Blend Zero OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch switch2
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

            CBUFFER_START(UnityPerMaterial) // the material's own values, where the SRP Batcher looks for them
            float _Much;
            CBUFFER_END
            struct Mid { float4 at : SV_POSITION; float dark : TEXCOORD0; };

            Mid Vert(float3 p : POSITION, float4 colour : COLOR)
            {
                Mid o;
                o.at = TransformWorldToHClip(TransformObjectToWorld(p));
                o.dark = colour.r;
                return o;
            }

            float4 Frag(Mid i) : SV_Target { return float4(0, 0, 0, i.dark * _Much); }
            ENDHLSL
        }
    }
}
