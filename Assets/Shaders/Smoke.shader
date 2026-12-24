// Soft particles: smoke and steam lit by the sky, the sun and the fire below, or sparks (_Spark = 1).
Shader "WildCamping/Smoke"
{
    Properties { _Spark("Spark", Float) = 0 _Ribbon("Ribbon", Float) = 0 }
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
            float _Ribbon;    // 1: a ribbon of smoke off the hot stone (StoneSmoke, a LineRenderer): uv.x up it, uv.y across
            float4 _SunLight; // radiance of white smoke in the sun
            float4 _SunWay;   // towards the sun
            float4 _Hearth;   // xyz: fire, w: candela
            float4 _HungPot;  // a pot over the fire (Pot): xyz its bottom, w its reach; 0 for none
            float _Small;     // 1 the whole fire, below it one just lit: its smoke is a thread from the twigs, seen from the foot up (Campfire)
            float4 _Held;     // a fish held in the fire (Camper): xyz its middle, w its reach; 0 for none
            float4 _HearthTint; // the colour of the fire's light now, linear (Campfire.LightSmoke): 2900 K in flame, 2200 K on coals, 1850 K grilling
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
                float young = saturate((1 - _Small) * 1.5);
                float a = round * round * saturate((puff - 0.42 + round * 0.25) * 3 + young);
                UNITY_BRANCH if (_Ribbon > 0)
                {
                    // Smoke off a pan: no line in it thinner than a centimetre. Soft edges over a third of the width, a smooth even band for the first
                    // 15 cm (uv.x up to 0.2), then one low noise of about one cell across, bent by a second slow one and drifting upward, of low
                    // contrast; thinning to nothing at the top. Gone where it is seen end on (uv.x then changes fast from pixel to pixel). The branch
                    // is the same for the whole draw, so the derivatives hold.
                    float bent = Grain(float3(i.uv.x * 1.5 - _FireTime * 0.12, 0.3, i.colour.g * 7)) - 0.5;
                    // Higher up the band wanders inside its ribbon and parts into two, so its edge is never one straight line (a rod of glass).
                    float up = smoothstep(0.2, 0.8, i.uv.x), side = i.uv.y * 2 - 1 - bent * 0.9 * up;
                    float across = saturate(abs(abs(side) - 0.45 * up) / lerp(1, 0.55, up));
                    float body = Grain(float3(i.uv.y * 1.2 + bent * 1.5, i.uv.x * 3 - _FireTime * 0.35, 4.1));
                    float broken = lerp(1, smoothstep(0.25, 0.75, body + (1 - i.uv.x) * 0.35), smoothstep(0.15, 0.45, i.uv.x)); // it breaks up as it rises
                    float endOn = 1 - smoothstep(0.012, 0.05, length(float2(ddx(i.uv.x), ddy(i.uv.x))));
                    a = (1 - smoothstep(0.33, 1, across)) * smoothstep(0, 0.06, i.uv.x) * (1 - smoothstep(0.4, 1, i.uv.x)) * saturate(broken) * endOn;
                }
                // Steam is one torn veil, not balls: the noise, stretched upward into wisps, eats the edge of each disc, and it is gone half a metre up.
                // (The noise is looked up at its own scale, never at one that changes from place to place: that drew fine combs and a straight edge.)
                // Steam and breath (white, a touch blue: Pot, Flask, Warmth) take the torn look anywhere, not only over the pot: a cup's steam drifted off as balls.
                float bySlab = _Slab.w > 0 ? smoothstep(_Slab.w * 1.6, _Slab.w, length(p - _Slab.xyz)) : 0;
                float steamy = (1 - _Ribbon) * max(max(overPot, bySlab), saturate((i.colour.b - i.colour.r) * 40) * step(0.7, i.colour.r)); // vertex colours come linear: 0.92 is 0.83; off the stone too: fish smoke rises in wisps, not balls
                UNITY_BRANCH if (steamy > 0)
                {
                    float3 w = (p - float3(0, _FireTime * 0.3, 0)) * float3(2.6, 0.9, 2.6);
                    float wisp = Grain(w) * 0.7 + Grain(w * 2.1 + 1.7) * 0.3;
                    float steam = saturate((wisp - 0.6 + round * 0.4) * 1.6) * round * (overPot > 0 ? 1 - smoothstep(0.2, 0.65, pot.y) : 1);
                    a = lerp(a, steam, steamy);
                }
                a *= i.colour.a;
                // Nor the smoke off the hot stone at the fire's edge: by night it is all that shows a piece burning underneath, and it rises straight
                // at the kneeling cook from a hand over the stone, so it may not wait for the stone's depth to fall behind before it shows.
                a *= saturate(behind * lerp(2.5, 15, max(young, bySlab))) * saturate(i.at.w * 3 - 0.3); // steam stands between the cook's eye (half a metre off) and the pot: it fades only within a hand of the eye
                // Down among the logs the soft edge leaves smoke only in the gaps between them, where it shows as pale panels: it rises clear of the wood first.
                float3 low = p - _Hearth.xyz;
                // Nor the smoke of a fish held in the fire: low among the logs, but it is how one sees the side below burn.
                float byFish = _Held.w > 0 ? smoothstep(_Held.w * 2.5, _Held.w * 1.2, length(p - _Held.xyz)) : 0;
                a *= lerp(lerp(1, smoothstep(0.3, 0.55, low.y), saturate(1.5 - length(low.xz) * 2)), 1, max(max(young, _Ribbon), max(overPot, max(byFish, bySlab))));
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
                fire /= 1 + fire.r / (lerp(0.35, 0.8, max(overPot, bySlab)) * lerp(1, 3, _Ribbon)); // a ribbon a metre from the fire glows orange-grey before the black ground // lit from below: an orange haze; the steam over a pot brighter than the broth under it, or it only dims it
                // Steam is marked white-blue only to be told from smoke (above): it is grey water, lit by what is round it, not blue.
                return float4(lerp(i.colour.rgb, i.colour.rrr, steamy) * ((sky + sun) * GetCurrentExposureMultiplier() + fire) * a, a);
            }
            ENDHLSL
        }
    }
}
