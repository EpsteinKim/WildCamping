// Rain seen from afar, as one layer over the picture: the curtain that crosses the lake, the haze inside it, the rainbow in it, and steam over the woods after it.
Shader "WildCamping/Veil"
{
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent-60" "RenderType" = "HDUnlitShader" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Cull Off ZWrite Off ZTest Always
            Blend One OneMinusSrcAlpha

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
            #include "Assets/Shaders/Fire.hlsl"
            #include "Assets/Shaders/Land.hlsl"

            float4 _Spell; // hours since it reached the camp, its length, its strength, steam
            float4 _Wind, _SunLight, _SunWay, _Rain;

            static const float CampAlong = 1090, Pace = 1000, Ceiling = 1900, Base = 500, Thick = 1 / 1000.0;

            float4 Vert(uint id : SV_VertexID) : SV_POSITION { return GetFullScreenTriangleVertexPosition(id, UNITY_RAW_FAR_CLIP_VALUE); }

            float Ease(float from, float to, float x) { x = saturate((x - from) / (to - from)); return x * x * (3 - 2 * x); }

            // How far the front runs ahead of a straight line at a place across the wind.
            float Tongue(float b) { return (Grain(float3(b / 5200, 0.6, 0.1)) - 0.5) * 1100 + (Grain(float3(b / 1500, 0.2, 0.8)) - 0.5) * 350; }

            // The curve of Weather.Fall where the eye is. `soft`: further off it sets in and ends over more hours, or the front is a wall whose edge cuts the sky in two when one looks along it.
            float Fall(float t, float soft)
            {
                float l = _Spell.y;
                return Ease(0, 0.12 + soft, t) * Ease(0, 0.15 + soft, l - t) * (0.25 + 0.6 * (1 - Ease(0.12, 0.4, t)) + 0.75 * Ease(l * 0.15, l * 0.35, t) * Ease(l * 0.08, l * 0.25, l - t)) * _Spell.z;
            }

            float4 Frag(float4 at : SV_POSITION) : SV_Target
            {
                float depth = LoadCameraDepth(at.xy);
                float3 to = ComputeWorldSpacePosition(at.xy * _ScreenSize.zw, depth, UNITY_MATRIX_I_VP);
                float len = length(to);
                float3 v = to / len, eye = _WorldSpaceCameraPos;
                if (depth == UNITY_RAW_FAR_CLIP_VALUE) len = 40000;
                // The depth does not know the lake.
                float lake = v.y < 0 && eye.y > 0 ? eye.y / -v.y : 1e6;
                bool onLake = lake < len;
                len = min(len, lake);
                float noise = InterleavedGradientNoise(at.xy, _FrameCount & 7);

                // Where the line of sight runs through the rain.
                float along = dot(eye.xz, _Wind.xy), step_ = dot(v.xz, _Wind.xy), front = CampAlong + Pace * _Spell.x, back = front - Pace * _Spell.y;
                step_ = abs(step_) < 1e-4 ? 1e-4 : step_;
                float2 cut = float2(back - 1000 - along, front + 1000 - along) / step_; // room for the tongues
                float from = max(0, min(cut.x, cut.y)), until = min(len, max(cut.x, cut.y));
                float within = saturate(2 * _Rain.x), comes = Ease(-3, -2.3, _Spell.x); // drawn from three hours before, and it must not be there at once
                if (v.y > 0) until = min(until, (lerp(Base, Ceiling, within) - eye.y) / v.y);
                until = min(until, from + 7000);
                float rain = 0, here = Tongue(dot(eye.xz, float2(-_Wind.y, _Wind.x)));
                if (until > from)
                {
                    const int steps = 9;
                    float before = 0;
                    for (int i = 0; i < steps; i++)
                    {
                        float u = (i + noise) / steps, next = (i + 1.0) / steps;
                        float s = from + (until - from) * u * u;
                        next = next * next;
                        float3 p = eye + v * s;
                        float a = dot(p.xz, _Wind.xy), b = dot(p.xz, float2(-_Wind.y, _Wind.x));
                        // Shafts lean with the wind, thicker and thinner side by side.
                        float lean = (a + p.y * 0.35) / Pace;
                        float shaft = Grain(float3(lean * 1.3 - _Spell.x * 1.3, b / 1700, 0.3)) * 0.65 + Grain(float3(lean * 5 - _Spell.x * 5, b / 330, 0.7)) * 0.35;
                        rain += Fall(_Spell.x - (a + p.y * 0.35 - CampAlong - (Tongue(b) - here) * saturate(s / 600)) / Pace, 0.6 * saturate(s / 2500)) * (0.05 + 1.9 * shaft) * (next - before) * (until - from);
                        before = next;
                    }
                }
                // Whoever stands in the rain sees neither shafts nor how far it has come: they were upright bands in the sky.
                rain = lerp(rain * 1.5 * comes, _Rain.x * max(0, until - from), within);
                float thin = exp(-rain * Thick);
                float3 up = EvaluateAmbientProbe(float3(0, 1, 0)), down = EvaluateAmbientProbe(float3(0, -1, 0));
                float ahead = dot(v, _SunWay.xyz);
                // Rain has the cool grey of its cloud; the light thrown up by the ground made it beige against a blue-grey sky. A night sky is bluer than that grey: there it keeps the sky's own colour.
                float3 around = up * 0.4 + down * 0.25;
                float3 grey = lerp(Luminance(around) * float3(0.9, 1, 1.13), around, saturate(around.b / max(around.r, 1e-6) - 1.26)), lit = _SunLight.rgb * (0.04 + 0.3 * pow(saturate(ahead), 8));
                // Over the ridges the cloud is seen edge on into the light beyond, and the lake mirrors that band, until drops break its mirror.
                if (onLake || depth == UNITY_RAW_FAR_CLIP_VALUE) grey *= 1 + 0.4 * exp(-6 * abs(v.y)) * (onLake ? 1 - saturate(_Rain.x) : 1);
                // The cloud that rains has a low dark base with a torn edge, seen over the hills long before the first drop. What falls under it hangs paler, but in its shade.
                // Over that base its body stands up to 2 km high, paler towards the top: without it the base ended against the bright sky like a far hill.
                // The lake mirrors it. Whoever stands in the rain has one grey above, thicker in places.
                bool open = depth == UNITY_RAW_FAR_CLIP_VALUE, sky = open && !onLake, clouds = open || onLake;
                float2 above = eye.xz + v.xz * (clouds ? lerp(Base, Ceiling, within) / max(abs(v.y), 0.05) : len);
                float since = _Spell.x - (dot(above, _Wind.xy) - CampAlong) / Pace, face = (front - along) / step_; // the way to the body's face
                float rise = clouds && since < 0 && face > 0 ? max(0, abs(v.y) * face - Base) / 1000 : 0;
                if (rise > 0) above = eye.xz + v.xz * face;
                // Longer along the wind: evenly lumpy, it was streaks of smoke one over the other when seen from far.
                float2 spread = above / lerp(4500, 9000, within);
                spread -= _Wind.xy * dot(spread, _Wind.xy) * 0.65 * (1 - within);
                float lump = 0;
                // Two finer ones for its torn edge and the grain of its base: with the large alone it was rubbed ink.
                UNITY_BRANCH if (clouds) lump = Grain(float3(spread - _Spell.x * 0.15, 0.4 + 0.5 * rise)) - 0.5 + 0.5 * (Grain(float3(above / 1800 - _Spell.x * 0.4, 0.7 + 1.2 * rise)) - 0.5) + 0.3 * (Grain(float3(above / 650 - _Spell.x, 0.2 + 3 * rise)) - 0.5);
                // Its far end is seen only once half the rain is over: before, a white gap over the pass said that it cleared up just where the rain came from.
                float dark = max(Ease(-0.4, -0.05, since + 0.1 * lump), rise > 0 ? Ease(1.25, 0.8, rise - 2 * lump) : 0) * Ease(-0.2, 0.5, _Spell.y - since + 1.5 * lump + 20 * saturate(1 - 2 * _Spell.x / _Spell.y)) * comes * (1 - within) * saturate(2 * _Spell.z);
                grey += lit * (1 - 0.8 * dark);
                grey *= (1 - 0.22 * smoothstep(0.05, 0.4, v.y) * lump * within) * (1 - 0.35 * dark) * (1 - 0.45 * dark * exp(-6 * abs(v.y))); // darkest where it comes from
                float4 sum = sky ? float4(Luminance(grey) * float3(0.88, 1, 1.17) * (0.72 - 0.6 * lump) * (1 + 0.9 * saturate(rise)), 1) * lerp(0.97, 0.92, saturate(5 * v.y)) * dark : onLake ? float4(0, 0, 0, (0.55 - 0.7 * lump) * dark * Pow4(1 + v.y) * Ease(0.06, 0.25, -v.y)) : 0; // lower down the water mirrors the hills: there the far end of the cloud drew a line across the lake
                sum = float4(grey * (1 - thin), 1 - thin) + sum * thin;
                // Water beaten by drops is dull: far off it has the grey of the rain above it, where its mirror (Rings.hlsl) knows only the brown cloud without this curtain.
                float dull = onLake ? 0.5 * sqrt(saturate(_Rain.x)) * smoothstep(8, 24, len) : 0;
                sum += float4(grey * 0.55, 1) * dull * thin; // rough water sends back about half of the sky

                // The bow stands around the point opposite the sun; the second one is faint and turned about.
                float off = acos(clamp(-ahead, -1, 1)) * 57.2958;
                UNITY_BRANCH if (off < 56 && off > 20 && _SunLight.g > 1 && rain > 0)
                {
                    float3 one = (off - float3(42.2, 41.3, 40.4)) / 0.62, two = (off - float3(50.4, 51.7, 53.2)) / 0.95;
                    float3 bow = exp(-one * one) + exp(-two * two) * 0.22 + 0.16 * saturate((41.5 - off) / 2) * saturate((off - 20) / 18);
                    sum.rgb += _SunLight.rgb * bow * 0.085 * (1 - exp(-rain / 900));
                }

                UNITY_BRANCH if (_Spell.w > 0.01)
                {
                    // The layer is thin and lies on the ground, so half of the steps crowd in front of the eye and half in front of what is seen.
                    // Nothing is jittered, because grain in so faint a thing stays visible: what falls off with height is summed exactly along each
                    // step, and shapes smaller than a step blur into their mean.
                    const int half_ = 10;
                    const float Falls = 26;
                    float end = min(len, 4500), mid = end * 0.5, steam = 0;
                    float first = min(12, mid * 0.5), last = min(3, mid * 0.5);
                    float2 grow = pow(mid / float2(first, last), 1.0 / half_);
                    float3 drift = float3(-_Wind.x * 0.5, -0.5, -_Wind.y * 0.5) * _FireTime;
                    float thin_ = lerp(0.76, 0.6, _Spell.w); // the shreds shrink as they thin
                    float start = 0, above = eye.y - Land(eye.xz);
                    for (int i = 0; i < half_ * 2; i++)
                    {
                        bool behind = i >= half_;
                        float stop = i == half_ * 2 - 1 ? end : behind ? end - last * pow(grow.y, half_ * 2 - 2 - i) : first * pow(grow.x, i + 1);
                        float3 p = eye + v * stop;
                        float land = Land(p.xz), high = p.y - land, wide = stop - start;
                        float3 q = eye + v * (start + stop) * 0.5 + drift;
                        start = stop;
                        float low = max(min(above, high), 0), top = max(max(above, high), 0);
                        above = high;
                        // Out of the woods: up to the tree line, and not over the water.
                        float wood = smoothstep(1, 5, land) * (1 - smoothstep(330, 470, land));
                        if (wood == 0 || low > 110) continue;
                        float layer = top - low > 0.5 ? (exp(-low / Falls) - exp(-top / Falls)) * Falls / (top - low) : exp(-low / Falls);
                        float3 seen = saturate(1.4 - wide / float3(230, 80, 30));
                        float puff = 0.5 + dot(float3(Grain(q / float3(260, 130, 260)), Grain(q / float3(83, 47, 83)), Grain(q / float3(29, 19, 29))) - 0.5, float3(0.58, 0.3, 0.12) * seen);
                        // A blurred puff never reaches the edge of a shred, so it counts by the share of shreds in it.
                        float shred = lerp(0.12 * _Spell.w, smoothstep(thin_, thin_ + 0.24, puff + 0.1 * exp(-low / 9)), seen.x);
                        steam += shred * layer * wood * wide;
                    }
                    float a = 1 - exp(-steam * _Spell.w / 85);
                    float3 white = up * 0.75 + down * 0.35 + _SunLight.rgb * (0.16 + 0.8 * pow(saturate(ahead * 0.5 + 0.5), 5));
                    sum = float4(white * a + sum.rgb * (1 - a), a + sum.a * (1 - a));
                }
                return float4(sum.rgb * GetCurrentExposureMultiplier(), sum.a);
            }
            ENDHLSL
        }
    }
}
