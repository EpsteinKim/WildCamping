// Soft particles: smoke and steam lit by the sky, the sun and the fire below, or sparks (_Spark = 1).
Shader "WildCamping/Smoke"
{
    Properties { _Spark("Spark", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent" "RenderType" = "HDUnlitShader" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch switch2
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/AmbientProbe.hlsl"
            #include "Assets/Shaders/Fire.hlsl"

            float _Spark;
            float4 _SunLight; // radiance of white smoke in the sun
            float4 _SunWay;   // towards the sun
            float4 _Hearth;   // xyz: fire, w: candela
            float4 _HungPot;  // xyz: the middle of a pot hung over the fire, w: its radius; 0 for none (Pot.cs)

            struct In { float3 p : POSITION; float4 colour : COLOR; float2 uv : TEXCOORD0; };
            struct Mid { float4 at : SV_POSITION; float4 colour : COLOR; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            Mid Vert(In i)
            {
                Mid o;
                o.world = TransformObjectToWorld(i.p);
                o.at = TransformWorldToHClip(o.world);
                o.colour = i.colour; o.uv = i.uv;
                return o;
            }

            float4 Frag(Mid i) : SV_Target
            {
                float2 c = i.uv * 2 - 1;
                float round = saturate(1 - dot(c, c));
                float behind = LinearEyeDepth(LoadCameraDepth(i.at.xy), _ZBufferParams) - i.at.w;
                if (_Spark > 0) return float4(Glow(i.colour.r) * Shown(60000) * round * i.colour.a * saturate(behind * 50), 0);

                float3 p = GetAbsolutePositionWS(i.world);
                float3 q = p * 0.55 - float3(0, _FireTime * 0.22, 0);
                float puff = Grain(q) * 0.6 + Grain(q * 2.7) * 0.4;
                float a = round * round * saturate((puff - 0.42 + round * 0.25) * 3) * i.colour.a;
                a *= saturate(behind * 2.5) * saturate(i.at.w * 1.6 - 0.35);
                // Down among the logs the soft edge leaves smoke only in the gaps between them, where it shows as pale panels: it rises clear of the wood first.
                float3 low = p - _Hearth.xyz;
                a *= lerp(1, smoothstep(0.3, 0.55, low.y), saturate(1.5 - length(low.xz) * 2));
                // Smoke goes round a pot hung in it, not through it: none inside its round nor just over its mouth.
                if (_HungPot.w > 0)
                {
                    float3 pot = p - _HungPot.xyz;
                    float round = length(pot.xz) / _HungPot.w;
                    a *= lerp(1, smoothstep(0.75, 1.15, round), step(-0.15, pot.y) * step(pot.y, 0.25));
                }
                if (a < 0.002) discard;

                float3 v = -GetWorldSpaceNormalizeViewDir(i.world), up = float3(0, 1, 0);
                float3 sky = EvaluateAmbientProbe(up) * 0.6 + EvaluateAmbientProbe(-up) * 0.4;
                float ahead = dot(v, _SunWay.xyz);
                float3 sun = _SunLight.rgb * (0.35 + 1.1 * pow(saturate(ahead * 0.5 + 0.5), 4)) * (0.7 + 0.3 * puff);
                float3 off = p - _Hearth.xyz;
                float3 fire = float3(1, 0.4, 0.1) * _Hearth.w / (dot(off, off) + 0.25) * 0.08;
                // Close over a blaze at night it would be a white pillar that hides the camp: it stays orange and under the flame.
                fire *= GetCurrentExposureMultiplier();
                fire /= 1 + fire.r / 0.18; // lit from below it is a faint orange haze, never pale panels between the logs
                return float4(i.colour.rgb * ((sky + sun) * GetCurrentExposureMultiplier() + fire) * a, a);
            }
            ENDHLSL
        }
    }
}
