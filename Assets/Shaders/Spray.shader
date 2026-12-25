// Water thrown by a fish: drops stretched along their flight (_Foam = 0), or the white burst where it breaks the surface (_Foam = 1).
// Lit by the sky and the sun the way Smoke is (_SunLight, _SunWay from Campfire); a drop glints when the sun is behind it.
Shader "WildCamping/Spray"
{
    Properties { _Foam("Foam", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent+10" "RenderType" = "HDUnlitShader" }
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

            float _Foam;
            float4 _SunLight;
            float4 _SunWay;
            float _SprayLit; // Rings.Light: 0 in the shade of the mountain or the wood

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

            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            float4 Frag(Mid i) : SV_Target
            {
                float2 c = i.uv * 2 - 1;
                float r2 = dot(c, c);
                float a;
                if (_Foam > 0)
                {
                    // A ragged white blot, torn at its rim and thin in places; each particle its own by where it is.
                    float2 q = i.uv * 5 + frac(GetAbsolutePositionWS(i.world).xz * 3.1) * 17;
                    float n = Noise(q) * 0.65 + Noise(q * 2.3) * 0.35;
                    a = saturate((n - 0.75 + (1 - r2) * 0.9) * 3) * saturate(1 - r2);
                }
                else a = saturate(1 - r2) * saturate(1.6 - r2 * 1.6); // a streak, firm in the middle
                a *= i.colour.a;
                if (a < 0.003) discard;

                float3 v = -GetWorldSpaceNormalizeViewDir(i.world), up = float3(0, 1, 0);
                float3 sky = EvaluateAmbientProbe(up) * 0.75 + EvaluateAmbientProbe(-up) * 0.25;
                float ahead = saturate(dot(v, _SunWay.xyz) * 0.5 + 0.5);
                // Foam scatters the sun all ways; a clear drop lets most through and flashes when it lies between eye and sun.
                float3 sun = _SunLight.rgb * _SprayLit * (_Foam > 0 ? 0.8 + 0.4 * ahead : 0.12 + 1.4 * pow(ahead, 8));
                float3 body = _Foam > 0 ? float3(1, 1, 1) : float3(0.75, 0.82, 0.85);
                return float4(body * i.colour.rgb * (sky + sun) * GetCurrentExposureMultiplier() * a, a);
            }
            ENDHLSL
        }
    }
}
