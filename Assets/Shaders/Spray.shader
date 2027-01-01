// Water thrown by a fish: drops stretched along their flight (_Foam = 0), or white water (_Foam = 1): the lacy patch that lies on the surface (red of the particle 1) and the torn sheets thrown up (red 0).
// Foam's particle colour carries no colour: green and blue make each one different, alpha runs from 1 to 0 with its age and the lace is eaten away by it.
// Lit by the sky and the sun the way Smoke is (_SunLight, _SunWay from Campfire); a drop is clear, with a dark rim and one bright point, and flashes when the sun is behind it.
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
            #include "Assets/Shaders/SkyShare.hlsl"

            CBUFFER_START(UnityPerMaterial) float _Foam; CBUFFER_END // its one material value, where the SRP Batcher looks for it (BatcherCheck)
            float4 _SunLight;
            float4 _SunWay;
            float4 _Hearth, _HearthTint; // the fire's place and candela, its colour (Campfire)
            float4 _Lantern, _LanternFlame; // Lantern.cs: its beam's place and candela, its flame
            float _SprayLit; // Rings.Light: 0 in the shade of the mountain or the wood

            struct In { float3 p : POSITION; float4 colour : COLOR; float2 uv : TEXCOORD0; };
            struct Mid { float4 at : SV_POSITION; float4 colour : COLOR; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            Mid Vert(In i)
            {
                Mid o;
                o.world = TransformObjectToWorld(i.p);
                if (_Foam > 0 && i.colour.r > 0.5) o.world *= 1 - 0.1 / max(length(o.world), 0.5); // 10 cm nearer along the line of sight: the same place in the picture, but the waves do not cut the flat patch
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
                float a, veil = 0, grain = 1;
                if (_Foam > 0)
                {
                    // Threads of bubbles with holes between them, open from the start; soon strings only, which drift apart, then crumbs.
                    float age = 1 - i.colour.a, lies = step(0.5, i.colour.r);
                    float2 q = c * 3 + i.colour.gb * 61;
                    float low = Noise(q * 0.6 + 7);
                    q += low * (1.6 + age);
                    float lace = (1 - abs(Noise(q) * 2 - 1)) * 0.45 + (1 - abs(Noise(q * 2.7) * 2 - 1)) * 0.3 + (grain = Noise(q * 8)) * 0.25;
                    float rim = saturate((1.25 - r2 - 1.5 * low) * lerp(2.5, 1.6, lies)) * saturate((1 - r2) * 5);
                    // Threads finer than a pixel vanish: there a sheet is closed and white. By how large the pattern is on the screen, not by distance alone: the low sheets of
                    // a small fish's splash (Rings.Sheet), 20 px across at 6 m, averaged their threads away into a grey smudge (w0104). fwidth of c before the noise.
                    float fine = length(fwidth(c)); // 2 / the card's width in pixels
                    float off = 0.75 * max(smoothstep(6, 14, length(i.world)), smoothstep(0.03, 0.09, fine)); // never quite closed: fully it was a flat pale blob with no inner form at dusk (m0101)
                    float churned = lies * saturate((1 - i.colour.r) * 4); // red 0.75: water beaten by oars and hull, thick with air, white for half its life
                    float gone = lerp(0.48 + 0.36 * age - 0.3 * off, lerp(0.47 + 0.4 * pow(age, 0.75), 0.42 + 0.45 * age * age, churned) + 0.25 * (1 - rim), lies);
                    a = smoothstep(gone, gone + lerp(0.42, 0.36, lies), lace) * rim * lerp(0.95 - 0.78 * smoothstep(0.3, 0.85, rim), 0.75, lies); // a sheet is white only where it tears: its torn rim, the clear water inside dark, as small or far as it is (a crown, not one white patch at 0.1 s, m0101)
                    // A fish's churned patch opens in the middle first: dark water in a ring of white, thin and bright at its edge, filling as it ages (it was one white patch at 0.1 s, m0101).
                    a *= lerp(1, 0.12 + 0.88 * smoothstep(0.12, 0.45, r2), churned * saturate(1.4 - 1.6 * age));
                    veil = lerp(0.16 * i.colour.a, 0.1 * i.colour.a * i.colour.a, lies) * rim; // the clear water of a sheet, or the small bubbles under the lace
                }
                else a = saturate(1 - r2) * saturate(1.6 - r2 * 1.6); // a streak, firm in the middle
                if (_Foam <= 0) a *= i.colour.a;
                if (max(a, veil) < 0.003) discard;

                float3 v = -GetWorldSpaceNormalizeViewDir(i.world), up = float3(0, 1, 0);
                float3 sky = EvaluateAmbientProbe(up) * 0.75 + EvaluateAmbientProbe(-up) * 0.25;
                sky = lerp(sky, Luminance(sky), 0.5); // the probe of the dusk is violet, white water mirrors the pale sky too
                float ahead = saturate(dot(v, _SunWay.xyz) * 0.5 + 0.5);
                float dim = clamp(2.2 / max(_IndirectDiffuseLightingMultiplier, 0.01), 0.24, 1); // Day.cs raises the sky's light by night (Swarm.shader)
                // Foam is grey-white and scatters the sun all ways, less of it when the sun is low. The probe comes without Day's raise, which the lake and its own foam get:
                // left out, foam was darker than the water at dusk and by night; with all of it as bright as the foam on the shore, so by night it gets the root of SkyShare.
                // And the light round it: the fire's and the lantern's, warm, as the stones beside it take it (by the lantern at 22.5 it stayed grey while they were warm, m0101).
                float3 toFire = i.world - GetCameraRelativePositionWS(_Hearth.xyz), toLamp = i.world - GetCameraRelativePositionWS(_Lantern.xyz), toFlame = i.world - GetCameraRelativePositionWS(_LanternFlame.xyz);
                float3 near = _HearthTint.rgb * _Hearth.w / (dot(toFire, toFire) + 0.5) * 0.05
                    + float3(1, 0.62, 0.32) * (_Lantern.w > 0 ? (_Lantern.w / max(dot(toLamp, toLamp), 0.3) + 2.3 * _LanternFlame.w / max(dot(toFlame, toFlame), 0.3)) * 0.02 : 0);
                // Day's raise taken back as the wet stones take it (BlueHour, OpenNight: SkyShare.hlsl, as shore's FoamLane), a little whiter than they: with the root of it, at 19:30 it was 2.4 times as bright as the pebbles beside it (m0101).
                if (_Foam > 0) return float4((0.45 + 0.25 * grain) * (sky * _IndirectDiffuseLightingMultiplier * BlueHour() * OpenNight(1.1) * 1.3 + _SunLight.rgb * _SprayLit * (0.25 + 0.5 * saturate(_SunWay.y) + 0.3 * pow(ahead, 4)) + near) * GetCurrentExposureMultiplier() * (a + 0.4 * veil * (1 - a)), max(a, veil));
                // A clear drop lets most of the sun through and flashes when it lies between eye and sun.
                float3 sun = _SunLight.rgb * _SprayLit * (0.12 + 1.4 * pow(ahead, 8));
                float3 body = float3(0.75, 0.82, 0.85);
                float4 far = float4(body * i.colour.rgb * (sky + sun) * GetCurrentExposureMultiplier() * a, a);
                float close = 1 - smoothstep(1.5, 3, length(i.world));
                if (close <= 0) return far;
                // Before the eye a drop is clear: what lies behind shows through, the rim is a little darker, and there is one bright point, drawn out along the streak as it falls.
                float2 off = c - float2(0.2, 0.3);
                float3 to = i.world - GetCameraRelativePositionWS(_Hearth.xyz);
                float edge = saturate(4 - r2 * 4) * i.colour.a, spot = exp(-dot(off, off) * 30) * edge, thin = lerp(0.12, 0.35, smoothstep(0.3, 0.95, r2)) * edge;
                sky *= dim;
                float3 fire = _HearthTint.rgb * _Hearth.w / (dot(to, to) + 0.5) * 0.02 * GetCurrentExposureMultiplier();
                fire /= 1 + fire.r / 0.5; // the eye is wide open there: unbounded, every drop was a candle flame
                float3 lit = (sky * (0.5 * thin + 2.5 * spot) + _SunLight.rgb * _SprayLit * (0.8 * spot + 1.4 * pow(ahead, 8) * edge)) * GetCurrentExposureMultiplier() + fire * spot;
                return lerp(far, float4(lit, thin), close);
            }
            ENDHLSL
        }
    }
}
