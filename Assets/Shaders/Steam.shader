// Steam of the hot spring. _Kind 0: what lies and drifts low over the basins, 1: the column that rises from them and is seen from the lake.
Shader "WildCamping/Steam"
{
    Properties { _Kind("Kind", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent+5" "RenderType" = "HDUnlitShader" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            Stencil { Ref 2 WriteMask 2 Pass Replace }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch switch2
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/AmbientProbe.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Lighting/AtmosphericScattering/AtmosphericScattering.hlsl"
            #include "Assets/Shaders/Rain.hlsl"
            #include "Assets/Shaders/Fire.hlsl"

            CBUFFER_START(UnityPerMaterial) // the material's own values, where the SRP Batcher looks for them
            float _Kind;
            CBUFFER_END
            float4 _SpringPools[3];  // xyz: middle of the water, w: how far it reaches
            float4 _Steam;           // x: how thick, y: seconds, z: 1 for whoever sits in it
            float4 _SteamWind;       // xy: m/s, zw: metres the air has moved
            float4 _FallSun, _FallWay; // sun or moon on white and the way to it, see Stream.cs
            float4 _SteamShade;        // how much of it reaches the basins (x) and the column (y)

            struct Mid { float4 at : SV_POSITION; float3 p : TEXCOORD0; float4 uv : TEXCOORD1; float level : TEXCOORD2; float3 light : COLOR; };
            Mid None() { Mid o; o.at = float4(0, 0, -10, 1); o.p = 0; o.uv = 0; o.level = 0; o.light = 0; return o; }

            Mid Vert(uint corner : SV_VertexID, uint id : SV_InstanceID)
            {
                corner %= 6;
                float2 c = float2(corner == 1 || corner == 2 || corner == 4, corner == 2 || corner == 4 || corner == 5);
                float2 a = RainHash(id + 331), b = RainHash(id + 70001);
                bool high = _Kind > 0.5;
                float life = high ? lerp(30, 44, a.x) : lerp(5, 10, a.x), turn = _Steam.y / life + a.y, t = frac(turn);
                float2 e = RainHash(id * 13 + (uint)turn * 7919), f = RainHash(id * 29 + (uint)turn * 104729);
                uint k = id % 8 < 5 ? 1 : id % 8 < 7 ? 2 : 0; // last, main, source
                float4 pool = _SpringPools[k];
                float round_ = e.x * 6.2832, out_ = sqrt(e.y) * pool.w;
                float3 p = pool.xyz + float3(cos(round_), 0, sin(round_)) * out_;
                float size, shown;
                if (high)
                {
                    // Hot air gathers over the middle, climbs quickly at first and is then carried off.
                    p = lerp(p, _SpringPools[1].xyz, 0.6);
                    float up = 62 * pow(t, 0.75) * (0.8 + 0.4 * f.x);
                    p.y += 0.8 + up;
                    p.xz += _SteamWind.xy * life * t * t * 0.34 + (f - 0.5) * up * 0.1 + float2(sin(up * 0.13 + _Steam.y * 0.05), cos(up * 0.11)) * up * 0.035;
                    size = 1.8 + 11 * t * (0.7 + 0.6 * f.y);
                    shown = 0.85 * smoothstep(0, 0.06, t) * pow(1 - t, 1.25);
                }
                else
                {
                    p.y += 0.12 + (0.5 + 1.5 * f.x) * t * t + 0.5 * t;
                    p.xz += _SteamWind.xy * life * t * (0.1 + 0.22 * t) + (f - 0.5) * 1.2 * t;
                    size = 0.45 + 1.5 * t * (0.6 + 0.6 * b.x);
                    shown = 0.62 * smoothstep(0, 0.2, t) * pow(1 - t, 1.2);
                }
                float3 to = p - _WorldSpaceCameraPos;
                float far = length(to);
                float3 view = to / far, across = normalize(cross(float3(0, 1, 0), view)), over = cross(view, across);
                // The eye in the middle of it sees little of each cloud, or the view would be lost.
                shown *= _Steam.x * saturate((far / size - 0.9) * 1.2) * (high ? 1 : lerp(1, 0.7, _Steam.z));
                if (shown < 0.004) return None();
                float spin = a.y * 6.28 + (a.x - 0.5) * t * 1.5;
                float2 q = (c - 0.5) * 2, r = float2(q.x * cos(spin) - q.y * sin(spin), q.x * sin(spin) + q.y * cos(spin));
                p += (across * r.x + over * r.y) * size;
                Mid o;
                o.at = TransformWorldToHClip(GetCameraRelativePositionWS(p));
                o.p = p; o.uv = float4(c, size, shown); o.level = pool.y;
                float3 up_ = float3(0, 1, 0), sky = EvaluateAmbientProbe(up_) * (high ? 1.9 : 0.75) + EvaluateAmbientProbe(-up_) * 0.35;
                float ahead = dot(view, _FallWay.xyz), lit = high ? lerp(_SteamShade.x, _SteamShade.y, saturate(t * 4)) : _SteamShade.x;
                o.light = (sky + _FallSun.rgb * lit * (0.42 + 0.6 * pow(saturate(ahead * 0.5 + 0.5), 5))) * GetCurrentExposureMultiplier();
                return o;
            }

            float4 Frag(Mid i) : SV_Target
            {
                float2 q = i.uv.xy * 2 - 1;
                float ball = saturate(1 - dot(q, q));
                if (ball * ball * i.uv.w < 0.006) discard; // its thin rim costs more than it shows
                bool high = _Kind > 0.5;
                float far = length(i.p - _WorldSpaceCameraPos);
                // The same cloud of noise for all of them, carried along, so that neighbours melt into one veil with gaps.
                float3 cloud = (i.p - float3(_SteamWind.z, (high ? 1.1 : 0.22) * _Steam.y, _SteamWind.w) * float3(0.3, 1, 0.3)) / (high ? 13 : 2.6);
                float puff = Grain(cloud) * 0.62 + Grain(cloud * 2.7 + 0.3) * 0.38;
                float a = ball * ball * smoothstep(0.3, 0.8, puff + ball * 0.2) * i.uv.w;
                float behind = LinearEyeDepth(LoadCameraDepth(i.at.xy), _ZBufferParams) - i.at.w;
                // The water's surface is not in the depth that is read here.
                a *= smoothstep(0, 0.45 * i.uv.z, i.p.y - i.level);
                a *= saturate(behind / (i.uv.z * 0.5)) * saturate((i.at.w - 0.25) / 1.4);
                if (a < 0.003) discard;
                float3 colour = i.light * a, fog = 0, veil = 0;
                PositionInputs at = GetPositionInput(i.at.xy, _ScreenSize.zw, i.at.z, UNITY_MATRIX_I_VP, UNITY_MATRIX_V);
                UNITY_BRANCH if (far > 45) EvaluateAtmosphericScattering(at, (_WorldSpaceCameraPos - i.p) / far, fog, veil);
                return float4(colour * (1 - veil) + fog * a, a);
            }
            ENDHLSL
        }
    }
}
