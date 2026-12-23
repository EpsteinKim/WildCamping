// Flame marched through a box, so it has depth from every side, and the trembling air above it.
// The box spans -0.5..0.5 and its size in metres is _Box.
Shader "WildCamping/Flame"
{
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent+10" "RenderType" = "HDUnlitShader" }

        HLSLINCLUDE
        #pragma target 4.5
        #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch switch2
        #pragma vertex Vert
        #pragma fragment Frag
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
        #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
        #include "Assets/Shaders/Fire.hlsl"

        float4 _Box;   // xyz: metres
        float4 _Fire;  // x: flame 0..1.4, y: coals 0..1.2, zw: metres the top leans per metre of height
        float4 _Held;  // a fish held in the fire (Camper): xyz its middle in the world, w its reach; 0 for none
        struct Corner { float4 at : SV_POSITION; float3 world : TEXCOORD0; };
        Corner Vert(float3 p : POSITION)
        {
            Corner o;
            o.world = TransformObjectToWorld(p);
            o.at = TransformWorldToHClip(o.world);
            return o;
        }

        // Ray in metres from the middle of the coals; near and far are distances along it.
        bool Enter(Corner i, float top, out float3 from, out float3 ray, out float near, out float far)
        {
            float3 base = TransformObjectToWorld(float3(0, -0.5, 0));
            float3 eye = GetCurrentViewPosition();
            from = eye - base;
            ray = normalize(i.world - eye);
            float3 low = float3(-_Box.x, 0, -_Box.z) * float3(0.5, 1, 0.5), high = float3(_Box.x * 0.5, top, _Box.z * 0.5);
            float3 a = (low - from) / ray, b = (high - from) / ray;
            float3 first = min(a, b), last = max(a, b);
            near = max(max(first.x, max(first.y, first.z)), 0);
            float depth = LinearEyeDepth(LoadCameraDepth(i.at.xy), _ZBufferParams) / max(dot(ray, GetViewForwardDir()), 1e-3);
            far = min(min(last.x, min(last.y, last.z)), depth);
            return far > near;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Cull Front ZWrite Off ZTest Always
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            float2 Sample(float3 p, float tall, float top)
            {
                float y = p.y / tall;
                p.xz -= _Fire.zw * p.y * (0.4 + 0.6 * y);
                float3 q = float3(p.x, p.y * 0.55 - _FireTime * 0.85, p.z);
                // Air rolls the flame sideways, more the higher it gets.
                float2 roll = float2(Grain(q * 0.95 + 0.31), Grain(q * 0.95 + float3(0.7, 0.13, 0.52))) - 0.5;
                p.xz += roll * (0.07 + 0.5 * p.y);
                float around = length(p.xz);
                // Separate tongues: each patch of the fire reaches its own height, and pulses.
                float tongue = Grain(float3(p.x * 1.15, _FireTime * 0.16, p.z * 1.15));
                float reach = saturate(0.1 + (tongue - 0.3) * 2.1);
                float wide = 0.115 + 0.12 * saturate(_Fire.x);
                float body = 1 - around / (wide * (1.25 - 0.85 * saturate(y))) ;
                float torn = Grain(q * float3(2.6, 1.5, 2.6)) * 0.65 + Grain(q * float3(5.6, 3.1, 5.6) + 0.4) * 0.35;
                float d = min(body * 1.5, 1.15 * reach - y) + (torn - 0.62) * (0.5 + 0.45 * y);
                float dense = saturate(d * 4.5);
                // Burning gas is thin in the middle of a tongue and bright at its skin.
                dense *= 1 - 0.55 * saturate(d * 1.6 - 0.35);
                dense *= smoothstep(0, 0.1, p.y + 0.03);
                // Thinning out well below the top of the box, so no tongue is cut off straight.
                dense *= 1 - smoothstep(top * 0.62, top, p.y); // edges in rising order, as the HLSL spec defines it
                float heat = saturate(0.5 + d * 0.95 - y * 0.42 + (torn - 0.5) * 0.35);
                return float2(dense, heat);
            }

            float4 Frag(Corner i) : SV_Target
            {
                if (_Fire.x < 0.005) discard;
                // Lower while something grills before it (Camper), so it stands behind the fish and not over it.
                float tall = (0.26 + 0.5 * _Fire.x) * (_Held.w > 0 ? 0.72 : 1), top = min(tall * 1.15, _Box.y);
                float3 from, ray; float near, far;
                if (!Enter(i, top, from, ray, near, far)) discard;
                const int steps = 30;
                float stride = (far - near) / steps, t = near + stride * InterleavedGradientNoise(i.at.xy, _FrameCount % 16);
                float3 light = 0; float clear = 1;
                float3 eyeAt = GetAbsolutePositionWS(GetCurrentViewPosition());
                for (int n = 0; n < steps; n++, t += stride)
                {
                    float2 s = Sample(from + ray * t, tall, top);
                    // The flames part round a fish held in them, as they do round anything put into a fire: so it is seen in them.
                    if (_Held.w > 0) s.x *= smoothstep(0.45, 1.0, length(eyeAt + ray * t - _Held.xyz) / _Held.w);
                    float amount = s.x * stride * 7.5 * saturate(_Fire.x * 4);
                    light += clear * amount * Glow(s.y * 0.85);
                    clear *= exp(-amount * 0.35);
                }
                // Bright enough to light the night, not so bright that its heart burns out white: yellow and orange with its tongues still drawn.
                return float4(light * Shown(26000) * (_Held.w > 0 ? 0.5 : 0.7), (1 - clear) * 0.18); // little veil: a flame is light, not smoke
            }
            ENDHLSL
        }

        Pass
        {
            Name "DistortionVectors"
            Tags { "LightMode" = "DistortionVectors" }
            Cull Front ZWrite Off ZTest Always
            Blend One One
            Stencil { WriteMask 4 Ref 4 Comp Always Pass Replace }

            HLSLPROGRAM
            float4 Frag(Corner i) : SV_Target
            {
                float3 from, ray; float near, far;
                if (!Enter(i, _Box.y, from, ray, near, far)) discard;
                // One sample where the ray passes closest to the leaning column.
                float2 flat = normalize(ray.xz + 1e-5);
                float t = clamp(-dot(from.xz, flat) / max(length(ray.xz), 1e-3), near, far);
                float3 p = from + ray * t;
                p.xz -= _Fire.zw * p.y;
                float strong = saturate(_Fire.x + _Fire.y * 0.6) * saturate(1 - length(p.xz) / (0.2 + 0.16 * p.y)) * smoothstep(0.1, 0.4, p.y) * saturate((_Box.y - p.y) * 1.4);
                float3 q = float3(p.x * 1.7, p.y * 0.9 - _FireTime * 1.1, p.z * 1.7);
                float2 push = float2(Grain(q * 1.6), Grain(q * 1.6 + 0.43)) - 0.5;
                push *= strong * 0.006 * _ScreenSize.y / max(t, 0.5);
                return float4(push, 1, 0);
            }
            ENDHLSL
        }
    }
}
