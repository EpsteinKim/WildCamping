// Dancing columns of midges (Midges in Insects.cs): one draw without a mesh for all of them, every speck placed, moved and lit here from its number.
// No wings are seen in life, only points a few millimetres wide that bob on the spot: white where the sun strikes them before a dark bank, dark before the sky.
Shader "WildCamping/Swarm"
{
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent+5" "RenderType" = "HDUnlitShader" } // after the brook's water, which is a transparent mesh and painted over all that flew above it
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            // StencilUsage.ExcludeFromTUAndAA: a point that is elsewhere in the next frame is noise to the upscaler, which would wipe it out.
            Stencil { Ref 2 WriteMask 2 Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch switch2
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/AmbientProbe.hlsl"
            #include "Assets/Shaders/Hearth.hlsl"

            #define EACH 400 // as Midges.Each
            float4 _Swarm[3];     // xyz: the foot of a column, w: how much of it is there
            float4 _SwarmLook[3]; // how tall, how wide (radius), its own number, how much sun reaches it
            float4 _SwarmLean[3]; // xy: how far the whole of it has wandered over the ground, zw: and its top leans with the wind
            float4 _SwarmLand;    // for each of the three, 1 with land behind it and no sun on it
            float4 _SwarmAir;     // x: seconds, y: 1 for mayflies, larger, paler and slower, z: 1 for caddis, a few brown ones fluttering about low over the brook
            float _SwarmByLamp;   // 1: the first of them is the loose cloud close round a lantern
            float _SwarmMark;     // for the checks: one more than the number of the insect drawn red, 0 none
            float4 _SwarmLamp, _SwarmCandela; // xyz: a lit lantern; how strong its flame is, and the wide light round it (Lantern.Spread)
            float4 _SunLight, _SunWay, _Hearth;  // Campfire
            float4 _MoonLight; // Day; w: 1 by night

            struct Mid { float4 at : SV_POSITION; float4 colour : COLOR; float4 spot : TEXCOORD0; float soft : TEXCOORD1; }; // spot: place in it in pixels, half its streak, radius

            float Dice(uint n, uint side) { return GenerateHashedRandomFloat(uint2(n, side)); }

            bool ByLamp(uint c) { return c == 0 && _SwarmByLamp > 0.5; }

            float3 Fly(uint n, uint c, float t)
            {
                float tall = _SwarmLook[c].x, own = _SwarmLook[c].z;
                if (_SwarmAir.z > 0.5)
                {
                    // To and fro over the water without a plan, a hand to a forearm above it, each wing beat felt as a tremble.
                    float pace = 0.45 + 0.5 * Dice(n, 6), from = Dice(n, 7) * TWO_PI, span = _SwarmLook[c].y * (0.5 + 0.6 * Dice(n, 3));
                    float2 way = float2(sin(t * pace + from) + 0.35 * sin(t * pace * 2.7 + from * 2), cos(t * pace * 0.77 + from * 3) + 0.35 * sin(t * pace * 3.1 + from)) * span;
                    way += float2(sin(t * (7 + 4 * pace) + from), cos(t * (6 + 5 * pace) + from * 2)) * 0.05;
                    return _Swarm[c].xyz + float3(way.x, tall * (0.2 + 0.8 * Dice(n, 1)) + 0.09 * sin(t * pace * 3.7 + from) + 0.03 * sin(t * (9 + 5 * pace) + from), way.y);
                }
                float h = (Dice(n, 1) + Dice(n, 2)) * 0.5; // thickest in the middle, thin at both ends
                float round = Dice(n, 3) * TWO_PI, out_ = sqrt(-0.35 * log(max(Dice(n, 4), 0.01)));
                // A few come and go farther out.
                float wide = _SwarmLook[c].y * (0.55 + 0.45 * sin(PI * (0.1 + 0.8 * h))) * (Dice(n, 5) > 0.88 ? 2.4 : 1.05);
                float3 p = float3(cos(round) * out_ * wide, h * tall, sin(round) * out_ * wide);
                // It keeps to its place loosely.
                float slow = 0.35 + 0.6 * Dice(n, 6), turn = Dice(n, 7) * TWO_PI;
                p += float3(sin(t * slow + turn), 0.6 * sin(t * slow * 0.8 + turn * 2), cos(t * slow * 1.23 + turn)) * float3(wide, 0.25, wide) * 0.45;
                p.xz += float2(sin(t * (3.1 + 2 * slow) + turn), cos(t * (2.7 + 2.6 * slow) + turn * 3)) * 0.035;
                // The dance: up quickly on the wings, then sinking back, now high, now low.
                // Mayflies as filmed in 3D (Fabian and others, J Exp Biol 2026, jeb251579): straight up on the wings at 1.07 m/s for 0.58 s, then down on spread wings at 1.06 m/s for 0.62 s. t runs at 0.55 for them.
                float may = _SwarmAir.y, beat = frac(t * lerp(lerp(0.75, 1.3, Dice(n, 8)), lerp(1.2, 2, Dice(n, 8)), may) + Dice(n, 9));
                float lift = may > 0.5 ? (beat < 0.48 ? beat / 0.48 : (1 - beat) / 0.52) : beat < 0.38 ? smoothstep(0, 0.38, beat) : 1 - smoothstep(0.38, 1, beat);
                p.y += lift * lerp(lerp(0.09, 0.26, Dice(n, 10)), lerp(0.64, 1.1, Dice(n, 10)), may) * (0.7 + 0.3 * sin(t * 0.9 + turn)) - 0.3 * may;
                // The whole of it breathes, wanders and leans with the wind, most at its top.
                float high = p.y / tall;
                p.y += 0.07 * sin(t * 1.7 + own);
                p.xz += _SwarmLean[c].xy + _SwarmLean[c].zw * high * high;
                return _Swarm[c].xyz + p;
            }

            float3 Lamp(float3 p, float3 at, float flame, float wide, float near2 = 0.05)
            {
                float3 off = p - at;
                float far2 = dot(off, off) + near2, up = off.y / sqrt(far2);
                wide *= up < 0 ? min(1, 0.015 / max(-up * up * up, 0.0001)) : 1 - smoothstep(0, 0.37, up);
                return float3(1, 0.4, 0.1) * (flame + wide) / far2 * INV_PI;
            }

            // Glassy wings: most of the light goes on forward, and each beat throws some of it to the eye.
            float3 Lit(float3 p, uint c, uint n, float t)
            {
                float3 view = -GetWorldSpaceNormalizeViewDir(GetCameraRelativePositionWS(p));
                float forth = saturate(dot(view, _SunWay.xyz));
                float glint = 1 + 0.6 * sin(t * (17 + 12 * Dice(n, 11)) + n);
                float pale = lerp(0.3, 0.6, _SwarmAir.y);
                float unraised = clamp(2.2 / max(_IndirectDiffuseLightingMultiplier, 0.01), 0.24, 1); // Day.cs raises the sky's light up to sixteenfold by night: with all of it they were bright wire, and grey before a dark sky. As in SkyShare.hlsl
                float3 light = lerp(unraised, 1, _SwarmLand[c]) * (EvaluateAmbientProbe(float3(0, 1, 0)) * 0.6 + EvaluateAmbientProbe(float3(0, -1, 0)) * 0.4) * lerp(lerp(0.15, 0.3, _SwarmAir.y), lerp(1.0, 1.2, _SwarmAir.y), _SwarmLand[c]); // as filmed: black before the sky, pale before a dark wood. After sunset they were dark on dark grass, and nobody found the ones the words spoke of
                // _SunLight fades too little near the horizon for a thing so thin: there the sky behind is the brighter, and they stand dark before it.
                // Bright only close to the sun, where the light comes through the wings: 15 degrees off and more they were clouds of white sparks.
                float sunlit = _SwarmLook[c].w * saturate(_SunWay.y * 3.5);
                light += _SunLight.rgb * sunlit * glint * (0.15 * pale + 0.5 * pow(forth, 40));
                // The sun gone, or behind the wood, a wing here and there still throws the glow of the sky behind it to the eye as it turns: by that one finds them. Less near by, where they looked like snow.
                light += EvaluateAmbientProbe(float3(view.x, 0.1, view.z)) * unraised * pow(1 - sunlit, 3) * step(0.6, Dice(n, 12)) * lerp(lerp(4.5, 2.5, _SwarmAir.y), 7, saturate((length(GetCameraRelativePositionWS(p)) - 4) / 12)) * pow(saturate(sin(t * (2.5 + 4 * Dice(n, 13)) + n)), 6);
                bool close_ = ByLamp(c);
                float3 flames = (Lamp(p, _SwarmLamp.xyz, _SwarmCandela.x, _SwarmCandela.y, close_ ? 0.8 : 0.05) * (close_ ? Dice(n, 14) > 0.88 ? 0.12 : 0.012 : 1) + // round it most are hardly seen, a few flash up
                     Lamp(p, _Hearth.xyz, _Hearth.w * HearthLeft(normalize(p - _Hearth.xyz).y), 0)) * glint * pale;
                light += flames;
                // By the moon they shimmer a little paler than the mist and the hills behind them, a wing flashing here and there: without it they were black dots. It gives way where a flame reaches them: beside the lantern it took their gold away.
                float3 moonlit = _MoonLight.rgb * 0.35;
                light += moonlit * (0.8 + 1.7 * pow(saturate(sin(t * (2.5 + 4 * Dice(n, 13)) + n * 2.4)), 6)) * moonlit.g / (moonlit.g + 4 * flames.g + 1e-6);
                // Caddis are found by their pale brown wings, near and far alike; the throws of light that show a midge made fireflies of them.
                if (_SwarmAir.z > 0.5) light = float3(1, 0.88, 0.7) * ((EvaluateAmbientProbe(float3(0, 1, 0)) * 3 * (0.8 + 0.2 * sin(t * 23 + n))) + (Lamp(p, _SwarmLamp.xyz, _SwarmCandela.x, _SwarmCandela.y) + Lamp(p, _Hearth.xyz, _Hearth.w * HearthLeft(normalize(p - _Hearth.xyz).y), 0)) * 0.6);
                return light;
            }

            Mid Vert(uint id : SV_VertexID)
            {
                static const float2 Corners[6] = { float2(-1, -1), float2(1, -1), float2(1, 1), float2(-1, -1), float2(1, 1), float2(-1, 1) };
                Mid o;
                ZERO_INITIALIZE(Mid, o);
                uint n = id / 6, c = n / EACH, k = n % EACH;
                // Far off no speck can be drawn as small as it is: somewhat fewer of them. With less than half the column fell apart into dots nobody found at 25 m.
                float share = _Swarm[c].w * EACH * lerp(1, 0.85, saturate((length(GetCameraRelativePositionWS(_Swarm[c].xyz)) - 10) / 18)) - k;
                if (share <= 0) return o; // nothing of it is drawn
                float may = _SwarmAir.y, t = _SwarmAir.x * lerp(1, 0.55, may);
                float3 p = Fly(n, c, t);
                float4 now = TransformWorldToHClip(GetCameraRelativePositionWS(p)), was = TransformWorldToHClip(GetCameraRelativePositionWS(Fly(n, c, t - (ByLamp(c) ? 0.02 : lerp(0.012, 0.003, may)))));
                if (min(now.w, was.w) < 0.2) return o;

                // In pixels of the scene's own size: as large as in life, but never less than one or two, and never more than a few. What had to be made larger is thinner for it.
                float2 half_ = _ScreenSize.xy * 0.5, a = now.xy / now.w * half_, b = was.xy / was.w * half_, way = a - b;
                float streak = min(length(way), ByLamp(c) ? 9 : 5);
                way = streak > 0.01 ? normalize(way) : float2(0, 1);
                float moth = _SwarmAir.z, life = lerp(lerp(0.003, 0.008, may), 0.010, moth) * abs(UNITY_MATRIX_P[1][1]) / now.w * half_.y, r = clamp(life, lerp(max(0.95, _ScreenSize.y / 1300) * lerp(1, 0.65, _MoonLight.w), 1.3, moth), lerp(lerp(2, 2.6, may), 3.4, moth)); // pale before a dark wood a midge 5 m off was a grey pixel nobody found
                if (ByLamp(c)) r = clamp(life * 0.3, 0.6, 1.1); // a midge is 2 mm long: at 3 mm to either side they were scraps of paper round the lamp
                o.soft = ByLamp(c) ? 1 : _MoonLight.w;
                float rim = r * (1 + 1.1 * o.soft) + 0.6; // by night a speck fades out over twice its radius: cut off at one it was a square
                float2 at = Corners[id % 6] * float2(streak * 0.5 + rim, rim);
                now.xy = ((a + b) * 0.5 + way * at.x + float2(-way.y, way.x) * at.y) / half_ * now.w;
                o.at = now;
                o.spot = float4(at, streak * 0.5, r);

                o.colour = float4(Lit(p, c, n, t) * GetCurrentExposureMultiplier(), 0.92 * saturate(share) * pow(saturate(life / r), 0.45) * smoothstep(0.3, 1.2, now.w) * (r + 0.6) / (r + 0.6 + 0.25 * streak * (ByLamp(c) ? 1 : 0))); // close before the eye they are out of focus; seen from the camp: at 0.9 one 30 m off was a smear nobody found
                if (n + 1 == (uint)_SwarmMark) o.colour = float4(1, 0, 0, 1);
                return o;
            }

            float4 Frag(Mid i) : SV_Target
            {
                float off = length(float2(max(abs(i.spot.x) - i.spot.z, 0), i.spot.y));
                float a = lerp(saturate(i.spot.w - off + 0.5), exp(-1.2 * off * off / (i.spot.w * i.spot.w)), i.soft) * i.colour.a; // by night soft specks, no discs
                if (a < 0.02) discard;
                return float4(i.colour.rgb * a, a);
            }
            ENDHLSL
        }
    }
}
