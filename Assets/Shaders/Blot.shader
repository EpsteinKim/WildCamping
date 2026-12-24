// The shadows of a shoal on the bed under it (Shoal.Shade in Water.cs): one draw for all of them. A minnow is narrower than one point of the sun's shadow map, so its own shadow is lost there,
// and yet in life it is the shadow gliding over the stones that gives a small fish away. Each square reads what the eye sees through it and darkens what lies behind the fish as the sun comes.
Shader "WildCamping/Blot"
{
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent-250" "RenderType" = "HDUnlitShader" } // before the water is drawn, so that it lies under it
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Cull Off ZWrite Off ZTest Always
            Blend Zero OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch switch2
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/AmbientProbe.hlsl"

            float4 _Blot[16];    // xyz: a fish, w: half its length; as Shoal.Many
            float4 _BlotWay[16]; // xy: where it heads, z: the height of the bed under it
            float4 _BlotSun;     // towards the sun as it stands in the water
            float4 _SunLight;    // Campfire

            struct Mid { float4 at : SV_POSITION; nointerpolation uint n : TEXCOORD0; nointerpolation float dark : TEXCOORD1; };

            Mid Vert(float3 corner : POSITION, float2 which : TEXCOORD0)
            {
                Mid o;
                uint n = (uint)(which.x + 0.5);
                float3 p = _Blot[n].xyz - _BlotSun.xyz * max(_Blot[n].y - _BlotWay[n].z, 0) / _BlotSun.y;
                p.xz += corner.xz * (_Blot[n].w + 0.12); // stones stand up out of the bed
                o.at = TransformWorldToHClip(GetCameraRelativePositionWS(p));
                o.n = n;
                float sun = Luminance(_SunLight.rgb) * _BlotSun.y;
                o.dark = sun / max(sun + Luminance(EvaluateAmbientProbe(float3(0, 1, 0))), 1e-4); // the light of the sky still falls into it
                return o;
            }

            float4 Frag(Mid i) : SV_Target
            {
                float depth = LoadCameraDepth(i.at.xy);
                float3 off = GetAbsolutePositionWS(GetPositionInput(i.at.xy, _ScreenSize.zw, depth, UNITY_MATRIX_I_VP, UNITY_MATRIX_V).positionWS) - _Blot[i.n].xyz;
                float under = -off.y;
                if (under < 0.02) discard; // the fish itself, and all above it
                float2 q = off.xz + _BlotSun.xz * under / _BlotSun.y, way = _BlotWay[i.n].xy;
                float r = length(float2(dot(q, way), dot(q, float2(-way.y, way.x)) * 5.5) / _Blot[i.n].w), soft = 0.15 + 1.5 * under; // ripples blur it the more the deeper it falls
                return float4(0, 0, 0, i.dark * smoothstep(1 + soft, 1 - soft, r) * saturate(1.05 - 0.9 * under));
            }
            ENDHLSL
        }
    }
}
