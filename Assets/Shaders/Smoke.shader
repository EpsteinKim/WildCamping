// Soft particles: smoke and steam lit by the sky, the sun and the fire below, or sparks (_Spark = 1).
Shader "WildCamping/Smoke"
{
    Properties { _Spark("Spark", Float) = 0 _Wisp("Wisp", Float) = 0 _Steady("Steady", Float) = 0 }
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

            CBUFFER_START(UnityPerMaterial) // the material's own values, where the SRP Batcher looks for them
            float _Spark;
            float _Steady;    // 1: smoke of its own that the camp fire's state does not reach (the smoker, Drying.Smoker): never the young fire's thread
            float _Wisp;      // 1: the steam and smoke off a roasting fish (FishBend.Wisps): torn threads, never a disc
            CBUFFER_END
            float4 _SunLight; // radiance of white smoke in the sun
            float4 _SunWay;   // towards the sun
            float4 _Hearth;   // xyz: fire, w: candela
            float4 _HungPot;  // a pot over the fire (Pot): xyz its bottom, w its reach; 0 for none
            float _Small;     // 1 the whole fire, below it one just lit: its smoke is a thread from the twigs, seen from the foot up (Campfire)
            float4 _Held;     // a fish held in the fire (Camper): xyz its middle, w its reach; 0 for none
            float4 _HearthTint; // the colour of the fire's light now, linear (Campfire.LightSmoke): 2900 K in flame, 2200 K on coals, 2600 K grilling
            float4 _Slab;     // the hot stone laid at the fire (HotStone): xyz its middle, w its reach; 0 when it is not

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
                // Over a hung pot: its steam, clear of the wood (the fire's light stands just under the pot).
                float3 pot = p - _HungPot.xyz;
                float overPot = _HungPot.w > 0 ? smoothstep(_HungPot.w + 0.15, _HungPot.w + 0.05, length(pot.xz)) * smoothstep(0.03, 0.08, pot.y) : 0;
                float3 q = p * 0.55 - float3(0, _FireTime * 0.22, 0);
                float puff = Grain(q) * 0.6 + Grain(q * 2.7) * 0.4;
                float young = _Steady > 0 ? 0 : saturate((1 - _Small) * 1.5); // a copy of the fire's smoke elsewhere read the fire's _Small and drew solid round discs while it was 0
                float a = round * round * saturate((puff - 0.42 + round * 0.25) * 3 + young);
                // Steam is one torn veil, not balls: the noise, stretched upward into wisps, eats the edge of each disc, and it is gone half a metre up.
                // (The noise is looked up at its own scale, never at one that changes from place to place: that drew fine combs and a straight edge.)
                // Steam and breath (white, a touch blue: Pot, Flask, Warmth) take the torn look anywhere, not only over the pot: a cup's steam drifted off as balls.
                float bySlab = _Slab.w > 0 ? smoothstep(_Slab.w * 1.6, _Slab.w, length(p - _Slab.xyz)) : 0;
                float steamy = max(max(overPot, bySlab), saturate((i.colour.b - i.colour.r) * 40) * step(0.7, i.colour.r)); // vertex colours come linear: 0.92 is 0.83; off the stone too: fish smoke rises in wisps, not balls
                UNITY_BRANCH if (steamy > 0)
                {
                    float3 w = (p - float3(0, _FireTime * 0.3, 0)) * float3(2.6, 0.9, 2.6);
                    float wisp = Grain(w) * 0.7 + Grain(w * 2.1 + 1.7) * 0.3;
                    float steam = saturate((wisp - 0.6 + round * 0.4) * 1.6) * round * (overPot > 0 ? 1 - smoothstep(0.2, 0.65, pot.y) : 1);
                    a = lerp(a, steam, steamy);
                }
                // Off a roasting fish: threads of noise drawn out upward and rising, cut off sharply, under an edge of the quad far softer than
                // they are, so no round outline is ever seen (round puffs beside the fish were the first thing that said game).
                UNITY_BRANCH if (_Wisp > 0)
                {
                    float3 w = (p - float3(0, _FireTime * 0.35, 0)) * float3(11, 2.4, 11);
                    float thread = Grain(w) * 0.65 + Grain(w * 2.3 + 3.1) * 0.35;
                    float soft = smoothstep(0.0, 0.9, round);
                    a = saturate((thread - 0.56) * 3) * soft * soft;
                    steamy = 1;
                }
                // The smoker's own (Drying.Smoker): the camp fire's puffs, 2 m across, came whole or not at all on particles a fraction of that, and the
                // particle's curve did the rest (SmokerCheck 04: nothing seen at 22 m). Noise at the particle's own scale, soft, every particle a share.
                UNITY_BRANCH if (_Steady > 0)
                {
                    // The same scale every way (stretched upward it drew vertical streaks in the build). Whole where it leaves the cloth, eaten by the noise as it thins (its alpha falls with age): it breaks up instead of ending as one cloud.
                    float3 w = (p - float3(0, _FireTime * 0.25, 0)) * 2.2;
                    float n = Grain(w) * 0.65 + Grain(w * 2.2 + 1.3) * 0.35;
                    float aged = saturate(1 - i.colour.a / 0.3);
                    a = round * round * smoothstep(0.3 * aged, 0.65 + 0.15 * aged, n);
                    steamy = 0;
                }
                a *= i.colour.a;
                // Nor the smoke off the hot stone at the fire's edge: by night it is all that shows a piece burning underneath, and it rises straight
                // at the kneeling cook from a hand over the stone, so it may not wait for the stone's depth to fall behind before it shows.
                a *= saturate(behind * (_Wisp > 0 ? 5 : _Steady > 0 ? 6 : lerp(2.5, 15, max(young, bySlab)))) * saturate(i.at.w * 3 - 0.3); // a fish's threads melt into it where they pass before it: they do not veil it // steam stands between the cook's eye (half a metre off) and the pot: it fades only within a hand of the eye
                // Down among the logs the soft edge leaves smoke only in the gaps between them, where it shows as pale panels: it rises clear of the wood first.
                float3 low = p - _Hearth.xyz;
                // Nor the smoke of a fish held in the fire: low among the logs, but it is how one sees the side below burn.
                float byFish = _Held.w > 0 ? smoothstep(_Held.w * 2.5, _Held.w * 1.2, length(p - _Held.xyz)) : 0;
                a *= _Steady > 0 ? 1 : lerp(lerp(1, smoothstep(0.3, 0.55, low.y), saturate(1.5 - length(low.xz) * 2)), 1, max(young, max(overPot, max(byFish, bySlab)))); // the gap among the logs is the hearth's, not the smoker's
                if (a < 0.002) discard;

                float3 v = -GetWorldSpaceNormalizeViewDir(i.world), up = float3(0, 1, 0);
                float3 sky = EvaluateAmbientProbe(up) * 0.6 + EvaluateAmbientProbe(-up) * 0.4;
                float ahead = dot(v, _SunWay.xyz);
                float3 sun = _SunLight.rgb * (0.35 + 1.1 * pow(saturate(ahead * 0.5 + 0.5), 4)) * (0.7 + 0.3 * puff);
                float3 off = p - _Hearth.xyz;
                // Over the pot it is lit as the broth under it is, by the fire and the cook's light (Campfire.Show, 2800 K): orange steam over the paler broth
                // only darkened it, in patches by night.
                // One light with the flames' own (Campfire glow): warm and dim, a little brighter over the pot, never white.
                float3 fire = _HearthTint.rgb * lerp(1, 1.5, overPot) * _Hearth.w / (dot(off, off) + 0.25) * 0.08;
                // Close over a blaze at night it would be a white pillar that hides the camp: it stays orange and under the flame.
                fire *= GetCurrentExposureMultiplier() * (1 + 9 * young); // the first thread stands in its small flame: by night it glows, or it is a dark stripe over the lit stones
                // Smoke between the eye and the fire glows (it scatters forward): the haze over a burning piece on the stone shows against the dark.
                fire *= 0.6 + 2.4 * pow(saturate(dot(normalize(off), -v) * 0.5 + 0.5), 4);
                fire /= 1 + fire.r / lerp(0.35, 0.8, max(overPot, bySlab)); // lit from below: an orange haze; the steam over a pot brighter than the broth under it, or it only dims it
                // Steam is marked white-blue only to be told from smoke (above): it is grey water, lit by what is round it, not blue.
                return float4(lerp(i.colour.rgb, i.colour.rrr, steamy) * ((sky + sun) * GetCurrentExposureMultiplier() + fire) * a, a);
            }
            ENDHLSL
        }
    }
}
