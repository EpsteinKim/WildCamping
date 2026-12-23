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
            // A few narrow tongues, each from its own spot on the coals, rising and falling at its own pace, with night between them:
            // near white-yellow at the root and inside, orange to red at the skin and the torn tips.
            float2 Sample(float3 p, float tall, float top, float2 held)
            {
                float y = p.y / tall;
                p.xz -= _Fire.zw * p.y * (0.4 + 0.6 * y);
                float3 q = float3(p.x, p.y * 0.55 - _FireTime * 0.85, p.z);
                // Air rolls the flame sideways, more the higher it gets.
                float2 roll = float2(Grain(q * 0.95 + 0.31), Grain(q * 0.95 + float3(0.7, 0.13, 0.52))) - 0.5;
                p.xz += roll * (0.05 + 0.35 * p.y);
                const float Spot = 0.1; // metres between the roots of the tongues
                float wide = 0.1 + 0.11 * saturate(_Fire.x);
                float2 c = p.xz / Spot, base = floor(c);
                float best = -1, inside = 0;
                for (int a = -1; a <= 1; a++)
                    for (int b = -1; b <= 1; b++)
                    {
                        float2 cell = base + float2(a, b);
                        float2 h = frac(sin(float2(dot(cell, float2(127.1, 311.7)), dot(cell, float2(269.5, 183.3)))) * 43758.5453);
                        float2 root = (cell + 0.5 + (h - 0.5) * 0.7) * Spot;
                        float from = length(root) / wide;
                        if (from > 1) continue;
                        // How high this one reaches now: tall in the middle of the fire, low at its rim, each pulsing.
                        float reach = (1 - 0.5 * from) * (0.7 + 0.3 * sin(_FireTime * (1.7 + 1.9 * h.x) + h.y * 6.28)) * (0.7 + 0.3 * h.y);
                        if (_Held.w > 0) reach *= lerp(0.3, 1, saturate(length(root - held) / 0.3)); // low under and beside a fish that roasts
                        float rise = saturate(y / max(reach, 0.05));
                        // They lean in together as they rise, and run to a point.
                        float radius = (0.022 + 0.016 * h.x) * pow(1 - rise, 0.75) * (0.6 + 0.4 * saturate(_Fire.x));
                        float d = 1 - length(p.xz - root * (1 - 0.45 * rise)) / max(radius, 0.002);
                        d = min(d, (1 - rise) * 8);
                        if (d > best) { best = d; inside = 1 - rise; }
                    }
                // One glowing root for all of them along the coals, low over the whole bed: the tongues rise out of it joined.
                float rootSheet = min(1 - length(p.xz) / wide, ((_Held.w > 0 ? 0.04 : 0.12) - y) * 7); // while grilling the bed glows and the flames are few
                if (rootSheet > best) { best = rootSheet; inside = 1; }
                float torn = Grain(q * float3(3.1, 1.6, 3.1)) * 0.65 + Grain(q * float3(6.2, 3.3, 6.2) + 0.4) * 0.35;
                float d = best + (torn - 0.58) * (0.2 + 0.9 * y); // torn at the tips, now and then a loose wisp above
                float dense = saturate(d * 5);
                dense *= smoothstep(0, 0.06, p.y + 0.02);
                // Thinning out well below the top of the box, so no tongue is cut off straight.
                dense *= 1 - smoothstep(top * 0.62, top, p.y);
                // Near white-yellow only deep in at the root; orange in the body, red at the skin and the tips.
                // The body bright yellow-white and nearly blown out, orange only at the rim, red at the torn tips.
                float heat = saturate(0.08 + saturate(d * 1.5) * 0.5 + inside * 0.35 - y * 0.18);
                return float2(dense, heat);
            }

            float4 Frag(Corner i) : SV_Target
            {
                if (_Fire.x < 0.005) discard;
                // Lower while something grills before it (Camper), so it stands behind the fish and not over it.
                // While something grills before it the flames are down to a hand's breadth or two and the coals give the light (Camper).
                float tall = (0.3 + 0.6 * _Fire.x) * (_Held.w > 0 ? 0.36 : 1), top = min(tall * 1.15, _Box.y);
                float3 from, ray; float near, far;
                if (!Enter(i, top, from, ray, near, far)) discard;
                const int steps = 30;
                float stride = (far - near) / steps, t = near + stride * InterleavedGradientNoise(i.at.xy, _FrameCount % 16);
                float3 light = 0; float clear = 1;
                float3 eyeAt = GetAbsolutePositionWS(GetCurrentViewPosition());
                for (int n = 0; n < steps; n++, t += stride)
                {
                    float2 s = Sample(from + ray * t, tall, top, (_Held.xyz - (eyeAt - from)).xz);
                    // The flames part round a fish held in them, as they do round anything put into a fire: so it is seen in them.
                    if (_Held.w > 0)
                    {
                        float3 off = eyeAt + ray * t - _Held.xyz;
                        s.x *= smoothstep(0.45, 1.0, length(off) / _Held.w);
                        if (dot(off, ray) < 0 && length(off) < _Held.w * 1.3) s.x = 0; // nothing between the eye and the fish
                    }
                    float amount = s.x * stride * 45 * saturate(_Fire.x * 4); // narrow tongues, dense within
                    // Deeper than the colour wanted (far less blue, less green than Glow): the tone curve pulls bright orange towards cream.
                    float h = saturate(s.y);
                    light += clear * amount * float3(1, 0.03 + 0.5 * h * h, 0.002 + 0.1 * h * h * h * h) * h;
                    clear *= exp(-amount * 0.35);
                }
                // Bright enough to light the night, not so bright that its heart burns out white: yellow and orange with its tongues still drawn.
                return float4(light * Shown(26000) * 0.75, (1 - clear) * 0.04); // below the shoulder of the curve, so that only the root goes pale yellow // a flame is light, not a veil over what is behind it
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
                float strong = saturate(_Fire.x + _Fire.y * 0.6) * saturate(1 - length(p.xz) / (0.2 + 0.16 * p.y)) * smoothstep(0.45, 0.7, p.y) * saturate((_Box.y - p.y) * 1.4); // the trembling air only above the wood: lower down it smears the logs into pale panels
                float3 q = float3(p.x * 1.7, p.y * 0.9 - _FireTime * 1.1, p.z * 1.7);
                float2 push = float2(Grain(q * 1.6), Grain(q * 1.6 + 0.43)) - 0.5;
                push *= strong * 0.006 * _ScreenSize.y / max(t, 0.5);
                return float4(push, 1, 0);
            }
            ENDHLSL
        }
    }
}
