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
        float _Small;  // 1 the whole fire; below it the same flame drawn smaller about its foot, for the first seconds (Campfire)
        float4 _Held;  // a fish held in the fire (Camper): xyz its middle in the world, w its reach; 0 for none
        float4 _HungPot; // a pot over the fire (Pot): xyz its bottom in the world, w its reach; 0 for none
        TEXTURE2D(_Wood); // where wood burns, 60 cm square about the flame's foot: r how much, g how high over the foot in half metres (Campfire.Map)
        struct Corner { float4 at : SV_POSITION; float3 world : TEXCOORD0; };
        Corner Vert(float3 p : POSITION)
        {
            Corner o;
            o.world = TransformObjectToWorld(p);
            o.at = TransformWorldToHClip(o.world);
            return o;
        }

        // Ray through a box of these half widths and height, in metres from the middle of the coals; near and far are distances along it, wall where something solid ends it.
        bool Enter(Corner i, float3 box, out float3 from, out float3 ray, out float near, out float far, out float wall)
        {
            float3 base = TransformObjectToWorld(float3(0, -0.5, 0));
            float3 eye = GetCurrentViewPosition();
            from = eye - base;
            ray = normalize(i.world - eye);
            float3 low = float3(-box.x, 0, -box.z), high = box;
            float3 a = (low - from) / ray, b = (high - from) / ray;
            float3 first = min(a, b), last = max(a, b);
            near = max(max(first.x, max(first.y, first.z)), 0);
            float depth = LinearEyeDepth(LoadCameraDepth(i.at.xy), _ZBufferParams) / max(dot(ray, GetViewForwardDir()), 1e-3);
            // The way through the sides only, for the steps are reckoned by it: cut off at the ground it changed with every row of the picture and drew ripples on the flames' feet.
            far = min(min(last.x, last.z), near + 1.2);
            wall = min(min(far, last.y), depth);
            return wall > near;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Cull Front ZWrite Off ZTest Always
            Blend One OneMinusSrcAlpha
            // It writes no motion, so the upscaler took its old places for its new ones and left a grid in the fast tongues: ExcludeFromTUAndAA (HDStencilUsage) makes it take what is there now.
            Stencil { WriteMask 2 Ref 2 Comp Always Pass Replace }

            HLSLPROGRAM
            #define SKIN 0.1
            // The lit soot of a flame is a thin skin round burning gas: folds seen edge-on are bright lines, a fold seen flat is clear.
            // Above 0 is inside the flame. Both noises stretch and gather speed with the root of the height, as hot air does, so licks grow long and tear off by themselves.
            float2 Lean(float y, float tall) { return _Fire.zw * y * (0.4 + 0.6 * y / tall); }

            // How the air rolls the flame sideways. Each noise drifts through the other at its own pace, so what comes round again in height is never the same.
            float2 Roll(float3 p, float tall)
            {
                float y = max(p.y, 0);
                p.xz -= Lean(y, tall);
                float3 q = float3(p.x * 0.6 + 0.31, sqrt(y + 0.03) * 0.5 - _FireTime * 0.8, p.z * 0.6);
                return (float2(Grain(q + float3(_FireTime * 0.07, 0, 0)), Grain(q + float3(-0.31, 0.13, 0.52 + _FireTime * 0.05))) - 0.5) * (0.03 + 0.3 * y);
            }

            // Under a hung pot the flames spread along its bottom and lick a hand's breadth up its sides. What stands at p there is read from further in, where it would rise if nothing hung there.
            // pot: xyz the middle of its bottom in the flame's own metres, w 1 while one hangs; less: what the way costs them.
            float3 Spread(float3 p, float4 pot, out float less)
            {
                less = 0;
                if (pot.w <= 0) return p;
                float2 off = p.xz - pot.xz;
                float r = length(off), against = smoothstep(0.14, 0, pot.y - p.y);
                less = 7 * max(p.y - pot.y, 0);
                p.xz = pot.xz + off * lerp(1, (min(r, 0.105) * 0.45 + max(r - 0.105, 0) * 1.2) / max(r, 1e-3), against);
                return p;
            }

            // over: metres above the wood that burns below. From it the flames rise, wherever it lies, and hold to it: a column about the middle left tongues standing on bare ash and in the air.
            float Field(float3 p, float2 roll, float tall, float wide, float2 held, out float over)
            {
                float y = max(p.y, 0), h = y / tall, up = sqrt(y + 0.03);
                p.xz += roll - Lean(y, tall);
                float2 wood = SAMPLE_TEXTURE2D_LOD(_Wood, s_linear_clamp_sampler, p.xz * (1 + 0.7 * saturate(h)) / 0.6 + 0.5, 0).xy; // they draw together as they rise
                float young = smoothstep(1, 0.6, _Small);
                wood = lerp(wood, float2(1 - smoothstep(wide * 0.4, wide * 0.8, length(p.xz)), 0), young); // just lit: one flame where the match was held
                over = y - wood.y * 0.5;
                float away = length(p.xz) / (wide * 1.25 * (1 - 0.5 * saturate(h))), most = 0.25 - 0.9 * away * away - 1.7 * h - 3 * max(h - 0.78, 0) + 0.25 * wood.x * (1 - smoothstep(0, 0.22, over)) - 1.6 * (1 - wood.x) * (1 - smoothstep(0, 0.5, over)) - 4 * max(0.4 - wood.x, 0); // the last: red scraps stood a hand beside the end of a log // the last term: what tears off dies within a hand of the tip, else a dozen red scraps hung in the dark above
                if (most < -1.85) return most; // even the strongest noise lights nothing here
                float big = Grain(float3(p.x * 1.5 + _FireTime * 0.11, up * 0.4 - _FireTime * 0.85, p.z * 1.5)) - 0.5;
                most += big * 1.9;
                most -= 2 * max(0.1 - most, 0) * smoothstep(0.35, 0.6, h); // high up only a broad flame stands: thin strands of the fine noise alone hung there as red loops
                if (most < -0.9) return most;
                float fine = Grain(float3(p.x * 2.6 + 0.4, up * 0.5 - _FireTime * 1.4, p.z * 2.6 + _FireTime * 0.17)) - 0.5; // drawn out upward: it parts them into tongues
                float d = most + fine * 1.6;
                if (_Held.w > 0) d -= 0.7 * (1 - saturate(length(p.xz - held) / 0.3)); // low under and beside a fish that roasts
                return d;
            }

            // (Metal gives no number for tanh of large values.) The light between two points along the ray, summed over all the values the field takes between them and not only at the points: no dots and no rings, however long the stride.
            float Sum(float d) { return SKIN * tanh(clamp(d / SKIN - 1, -9, 9)) + 0.09 * max(d, 0); }

            float4 Frag(Corner i) : SV_Target
            {
                if (_Fire.x < 0.005) discard;
                // While something grills the wood is pushed behind it (Campfire.Clear) and burns there, a little lower. Down to a hand's breadth, as it was, no flame was seen at all, and by night the fire looked out.
                float tall = (0.33 + 0.66 * _Fire.x) * (_Held.w > 0 ? 0.75 : 1);
                float4 pot = float4((_HungPot.xyz - float3(0, 0.06, 0) - GetAbsolutePositionWS(TransformObjectToWorld(float3(0, -0.5, 0)))) / _Small, _HungPot.w);
                float top = min(tall * 1.15, _Box.y), wide = 0.1 + 0.1 * saturate(_Fire.x); // no wider than the wood is long: tongues stood on the bare ash beside it
                float3 from, ray; float near, far, wall;
                if (!Enter(i, float3(wide + 0.09 + abs(_Fire.zw) * top, top).xzy * _Small, from, ray, near, far, wall)) discard;
                // Thirty steps from a seat by the fire, ten from 8 m on, where a tongue is a few points wide.
                int steps = clamp(75 / max(near, 0.1), 10, 30);
                float3 eyeAt = GetAbsolutePositionWS(GetCurrentViewPosition());
                float2 held = (_Held.xyz - (eyeAt - from)).xz / _Small;
                from /= _Small; near /= _Small; far /= _Small; wall /= _Small; // from here on in the flame's own metres
                // The steps are the same whatever stands behind: shortened to end on a log, they shifted with its every curve and drew contour lines on it.
                float stride = (far - near) / steps, t = near, light = 0;
                // The rolling is broad and slow: read every third step and drawn straight between.
                float2 roll = Roll(from + ray * t, tall), next = roll;
                float over, less, was = Field(Spread(from + ray * t, pot, less), roll, tall, wide, held, over) - less;
                for (int n = 0; n < steps; n++)
                {
                    if (n % 3 == 0) { roll = next; next = Roll(from + ray * (t + stride * 3), tall); }
                    float pace = min(stride, wall - t);
                    if (pace <= 0) break;
                    t += pace;
                    float3 p = from + ray * t;
                    float now = Field(Spread(p, pot, less), lerp(roll, next, (n % 3 + pace / stride) / 3), tall, wide, held, over) - less, step_ = now - was, middle = clamp((now + was) * 0.5 / SKIN - 1, -9, 9);
                    float skin = abs(step_) > 0.01 ? (Sum(now) - Sum(was)) / step_ : 1 / (cosh(middle) * cosh(middle)) + (middle > -1 ? 0.09 : 0);
                    skin = max(skin, 0); // rounding in tanh over a short step: light below 0 is no number to pow
                    was = now;
                    // Clear at the root, where the gas has only begun to burn, and gone well below the top of the box.
                    skin *= smoothstep(-0.03, 0.03, over) * (0.5 + 0.5 * smoothstep(0, 0.09, over)) * (1 - smoothstep(top * 0.75, top, p.y));
                    // None inside a hung pot (Pot: xyz 6 cm over its foot, w its reach): low over the fire its tongues rose into it and were seen through the broth.
                    if (_HungPot.w > 0) { float3 inPot = eyeAt + ray * t * _Small - _HungPot.xyz; if (dot(inPot.xz, inPot.xz) < 0.105 * 0.105 && inPot.y > -0.07 && inPot.y < 0.09) skin = 0; }
                    // The flames part round a fish held in them, as they do round anything put into a fire: so it is seen in them.
                    if (_Held.w > 0)
                    {
                        float3 off = eyeAt + ray * t * _Small - _Held.xyz;
                        skin *= smoothstep(0.45, 1.0, length(off) / _Held.w);
                        if (dot(off, ray) < 0 && length(off) < _Held.w * 1.3) skin = 0; // nothing between the eye and the fish
                    }
                    light += skin * pace;
                }
                // As a photograph set for the surroundings shows it: red-orange where thin, yellow where several folds lie behind each other, never white.
                float thick = saturate(1 - exp(-light * 26)); // one pixel that is no number blackens the whole picture
                thick *= smoothstep(0.04, 0.4, thick); // the thinnest is not seen: it hung as red scraps beside the fire
                if (thick < 0.004) discard; // and no mark for the upscaler
                float3 colour = pow(thick, 0.8) * float3(1, 0.04 + 0.54 * pow(thick, 1.5), 0);
                // By daylight (dusk at 19 h is 8 EV, a clear noon 13.6) the thin parts are lost against what is lit behind them: pale yellow-orange, strong only where folds lie together or before dark wood.
                float eye = -log2(1.2 * GetCurrentExposureMultiplier() + 1e-9);
                float bright = smoothstep(9, 12.5, eye) * lerp(0.4, 1, _Small); // the first small flame of bark and twigs is sooty and yellow by day too
                colour = lerp(colour, 1.2 * thick * thick * float3(1, 0.2 + 0.24 * thick, 0.01 + 0.05 * thick), bright);
                // Its brightness hardly follows the eye: always over what it lights, by day pale. By night no more than the curve of the screen still shows as yellow,
                // and it hides some of the wood and ash behind it, which lie so near that added to it they made it white. To an eye open for the dark, from afar, it is the brightest thing there is.
                float night = 1 - smoothstep(6, 9, eye);
                return float4(colour * lerp(1.45 * pow(26000 * GetCurrentExposureMultiplier() + 1e-6, 0.13), lerp(6, 2.4, smoothstep(0, 3, eye)), night), thick * lerp(0.03, 0.6, night)); // by day a flame is light, not a veil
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
                float3 from, ray; float near, far, wall;
                if (!Enter(i, _Box.xyz * float3(0.5, 1, 0.5), from, ray, near, far, wall)) discard;
                // One sample where the ray passes closest to the leaning column.
                float2 flat = normalize(ray.xz + 1e-5);
                float t = clamp(-dot(from.xz, flat) / max(length(ray.xz), 1e-3), near, wall);
                float3 p = from + ray * t;
                p.xz -= _Fire.zw * p.y;
                float strong = saturate(_Fire.x + _Fire.y * 0.6) * saturate(1 - length(p.xz) / (0.2 + 0.16 * p.y)) * smoothstep(0.45, 0.7, p.y) * saturate((_Box.y - p.y) * 1.4) * _Small; // the trembling air only above the wood: lower down it smears the logs into pale panels
                float3 q = float3(p.x * 1.7, p.y * 0.9 - _FireTime * 1.1, p.z * 1.7);
                float2 push = float2(Grain(q * 1.6), Grain(q * 1.6 + 0.43)) - 0.5;
                push *= strong * 0.006 * _ScreenSize.y / max(t, 0.5);
                return float4(push, 1, 0);
            }
            ENDHLSL
        }
    }
}
