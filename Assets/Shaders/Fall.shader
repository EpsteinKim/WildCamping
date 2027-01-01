// The falling water. _Kind 0: the sheets (a mesh, see StreamBuilder.Sheets; how it looks was tried out beside footage of Ontaki, 43 m), 1: clumps and drops that leave them, 2: mist, 3: what is thrown up at the foot.
// A fall of this size (0.2 m2/s over the lip) holds together for some 3.5 m, less than a second. Below that it is ropes, then clumps with veils trailing above them, then drops.
// Nothing scrolls: every bit of water falls at its own, ever greater speed, and as a clump is drawn out it is torn into smaller ones instead of growing long.
Shader "WildCamping/Fall"
{
    Properties { _Kind("Kind", Float) = 0 _Mark("Keep history off", Float) = 2 [NoScaleOffset] _StreamNoise("Noise", 2D) = "gray" {} [NoScaleOffset] _FallWater("Torn water", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent+5" "RenderType" = "HDUnlitShader" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            // HDRP's mark for pixels that history must not smooth away. Not for mist: behind it the rock would lose its history too and show as flat, sharp-edged sheets.
            Stencil { Ref [_Mark] WriteMask 2 Pass Replace }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch switch2
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ SHEETS
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/AmbientProbe.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Lighting/AtmosphericScattering/AtmosphericScattering.hlsl"
            #include "Assets/Shaders/Rain.hlsl"
            #include "Assets/Shaders/Fire.hlsl"
            #include "Assets/Shaders/SkyShare.hlsl"

            TEXTURE2D(_StreamNoise); SAMPLER(sampler_StreamNoise);
            TEXTURE2D(_FallWater); SAMPLER(sampler_FallWater); // made by Tools/make_fall_texture.py. xy: slope, z: share of the picture that holds less water, w: drops
            CBUFFER_START(UnityPerMaterial) // the material's own values, where the SRP Batcher looks for them
            float _Kind; // the sheets have it as 0 by a define below, after this
            CBUFFER_END
            float4 _Brook;                          // x: how much water comes down, y: seconds
            float4 _FallFoot, _FallRight, _FallFace; // the wall's foot on the pool's level (w: height of the fall); right (w: how far below the lip most of it strikes a step); out from the wall (w: how far out the water lands)
            float4 _FallSun, _FallWay, _FallShade;  // light of sun or moon on white (w: 1 the sun, 0 the moon); the way to it; how much of it reaches lip, middle and foot
            float4 _FallWind;                       // xz: metres the air has moved at the foot

            struct Mid { float4 at : SV_POSITION; float3 p : TEXCOORD0; float4 uv : TEXCOORD1; float4 more : TEXCOORD2; float3 light : COLOR; float3 sky : COLOR1; float3 near : TEXCOORD3; };

            Mid None() { Mid o; o.at = float4(0, 0, -10, 1); o.p = 0; o.uv = 0; o.more = 0; o.light = o.sky = o.near = 0; return o; }

            static const float Pull = 4.6; // half of what speeds it up, air held off; less for thin veils (more.w, see StreamBuilder.Sheets)

            // Light scattered by white water at a height above the pool: the sun from any side, strongest through it, and the sky that the hollow lets in.
            float3 Light(float high, float3 v, out float3 sky)
            {
                float k = saturate(high / _FallFoot.w), sun = k > 0.5 ? lerp(_FallShade.y, _FallShade.x, k * 2 - 1) : lerp(_FallShade.z, _FallShade.y, k * 2);
                sky = (EvaluateAmbientProbe(float3(0, 1, 0)) * lerp(0.42, 0.7, k) + EvaluateAmbientProbe(_FallFace.xyz) * 0.3) * GetCurrentExposureMultiplier() * pow(SkyShare(), -0.35); // by night no more raised than the wall behind it: whole, it shone
                float ahead = dot(v, _FallWay.xyz);
                return _FallSun.rgb * sun * (0.5 + 0.35 * pow(saturate(ahead * 0.5 + 0.5), 4)) * GetCurrentExposureMultiplier();
            }

            float2 Corner(uint c) { return float2(c == 1 || c == 2 || c == 4, c == 2 || c == 4 || c == 5); }

            #ifdef SHEETS
            #define _Kind 0
            Mid Vert(float3 positionOS : POSITION, float4 uv : TEXCOORD0, float4 more : TEXCOORD1)
            {
                uint corner = 0, id = 0;
            #else
            Mid Vert(uint corner : SV_VertexID, uint id : SV_InstanceID)
            {
                float3 positionOS = 0; float4 uv = 0, more = 0;
            #endif
                Mid o; o.near = 0;
                float3 eye = _WorldSpaceCameraPos;
                float flow = _Brook.x, time = _Brook.y;
                if (_Kind < 0.5)
                {
                    // What went over the lip together stays together, so a rope that swings there falls as a wave.
                    float t = uv.y, left = time - t, seed = more.x;
                    float3 p = positionOS + (_FallRight.xyz * (sin(left * 2.1 + seed * 9 + uv.x * 0.8) * 0.07 + sin(left * 5.3 + seed * 23 + uv.x * 2) * 0.035) * (1.7 - more.y) + _FallFace.xyz * sin(left * 1.7 + seed * 31) * 0.08) * t
                        + _FallRight.xyz * uv.z * saturate(t - 0.6) * (sin(left * 13 + seed * 19 + uv.z * 2) * 0.16 + sin(left * 7.3 + seed * 5) * 0.14); // its sides bulge and draw in with every clump: they hung like a ruled line
                    more.z = 1.5 * exp2(clamp(floor(log2(distance(eye, _FallFoot.xyz + float3(0, 4, 0)) / 14)), 0, 5)); // metres across the picture: from afar only the great clumps are seen
                    o.at = TransformWorldToHClip(GetCameraRelativePositionWS(p));
                    o.p = p; o.near = p - eye; o.uv = uv; o.more = more;
                    o.light = Light(p.y - _FallFoot.y, normalize(p - eye), o.sky);
                    return o;
                }
                corner %= 6;
                float2 c = Corner(corner), a = RainHash(id), b = RainHash(id + 70001), d = RainHash(id + 140009);
                if (_Kind < 1.5)
                {
                    if (a.x > 0.35 + 0.5 * flow) return None();
                    // Four of five strike the step and fly out from there as a fan (as in StreamBuilder.Sheets).
                    bool struck = id % 5 > 0;
                    float hit = struck ? sqrt(_FallRight.w / Pull) : 99, whole = struck ? hit + (sqrt(20.25 + 4 * Pull * (_FallFoot.w - _FallRight.w)) - 4.5) / (2 * Pull) : sqrt(_FallFoot.w / Pull);
                    float turn = time / whole + a.y, t = frac(turn) * whole, low = min(t, hit), on = t - low, flown = 1 - exp(-2.5 * on);
                    float2 e = RainHash(id * 31 + (uint)turn * 7919), f = RainHash(id * 17 + (uint)turn * 104729);
                    float side = (struck ? -0.2 : 0.8) + (e.x + e.y - 1) * (struck ? 0.8 : 0.45) * (0.75 + 0.35 * flow), spread = (f.x - 0.5) * (0.5 * low + 0.3 * on) + lerp(-1.1, 2.2, f.x) * (1 - exp(-0.35 * on)) / 0.35;
                    float3 p = _FallFoot.xyz + float3(0, _FallFoot.w - Pull * low * low - 4.5 * on - Pull * on * on, 0) + _FallRight.xyz * (side + spread)
                        + _FallFace.xyz * (1.95 + (struck ? 0.55 : 0.95) * low + (f.y - 0.45) * 0.4 * low + flown * (0.9 + 1.7 * d.y));
                    float3 to = p - eye, fall = float3(0, 1, 0), across = normalize(cross(fall, to));
                    float size = lerp(0.003, 0.009, b.x * b.x * b.x) * (1 + t * 0.3), tall = size * 1.5 + (on > 0 ? 4.5 + 2 * Pull * on : 2 * Pull * t) / 45; // as far as it falls while one looks
                    float far = length(to);
                    float wide = max(size, far * 0.0007);
                    p += across * (c.x - 0.5) * 2 * wide + fall * (c.y - 0.3) * tall;
                    o.at = TransformWorldToHClip(GetCameraRelativePositionWS(p));
                    o.p = p; o.uv = float4(c, 1, 0.28 * size / wide * smoothstep(0.35, 0.9, t) * saturate(far - 1)); o.more = float4(a, 0, 0);
                    o.light = Light(p.y - _FallFoot.y, to / far, o.sky);
                    return o;
                }
                if (_Kind < 2.5)
                {
                    // Mist is pushed out along the water by the air that the fall drags down, rises at the rim and is carried off.
                    float life = lerp(5, 9, a.x), turn = time / life + a.y, t = frac(turn);
                    float2 e = RainHash(id * 13 + (uint)turn * 7919);
                    float round_ = e.x * 6.2832;
                    bool high = id % 5 == 4, burst = id % 5 < 2, ledge = id % 5 == 1; // shreds that come off on the way down; what bursts out of the pool where it lands, and from the step above
                    if (burst) { life = lerp(0.9, 1.7, a.x); turn = time / life + a.y; t = frac(turn); e = RainHash(id * 13 + (uint)turn * 7919); round_ = e.x * 6.2832; }
                    float out_ = burst ? 0.3 + 1.6 * b.y + 3.4 * t * (0.3 + e.y) : high ? 0.6 + t * 2.5 : 1.5 + 11 * t * (0.4 + e.y);
                    float3 p = _FallFoot.xyz + _FallFace.xyz * (_FallFace.w + sin(round_) * out_ + 1.5 * t) + _FallRight.xyz * (burst ? 0.5 + cos(round_) * out_ * 2.4 : cos(round_) * out_); // the fan comes down to one side (StreamBuilder.Sheets)
                    p.y += burst ? 0.2 + (1.6 + 3 * e.y * e.y) * t - 1.2 * t * t : high ? _FallFoot.w * (0.2 + 0.55 * e.y) - 7 * t : 0.5 + (1 + 7 * e.y) * t * t + 1.2 * t;
                    if (ledge) p += float3(0, _FallFoot.w - _FallRight.w - 1.2 - 2.5 * t * t, 0) - _FallFace.xyz * (_FallFace.w - 3.2) - _FallRight.xyz * 1.25;
                    p.xz += _FallWind.xy * life * t * (high ? 0.5 : 0.25 + 0.5 * t);
                    float size = burst ? (1.3 + 3 * t) * (ledge ? 0.6 : 1) : (high ? 1.6 : 2.3) + (high ? 3 : 5.6) * t * (0.6 + 0.6 * b.x);
                    float3 to = p - eye;
                    float far = length(to);
                    float3 view = to / far, across = normalize(cross(float3(0, 1, 0), view)), up = cross(view, across);
                    float spin = a.y * 6.28 + (a.x - 0.5) * t * 1.5;
                    float2 q = (c - 0.5) * 2;
                    float2 r = float2(q.x * cos(spin) - q.y * sin(spin), q.x * sin(spin) + q.y * cos(spin));
                    p += (across * r.x + up * r.y) * size;
                    o.at = TransformWorldToHClip(GetCameraRelativePositionWS(p));
                    o.p = p; o.uv = float4(c, 2, (ledge ? 0.13 : burst ? 0.11 : high ? 0.09 : 0.16) * smoothstep(0, 0.12, t) * pow(1 - t, 1.6) * (0.45 + 0.55 * flow) * saturate(far / size - 0.5) * (ledge ? 1 - smoothstep(60, 160, far) : 1)); // from afar a bluish bar across the white thread
                    o.more = float4(a.y * 7, size, burst ? 0.5 : 1.4, 0);
                    // Droplets send most of the light on the way it goes: against the sun the mist glows.
                    o.light = Light(p.y - _FallFoot.y, view, o.sky) * (0.9 + 2.9 * pow(saturate(dot(view, _FallWay.xyz)), 3));
                    if (burst && !ledge) o.sky *= 1 + 0.8 * (1 - t); // still water more than air, and as white as what falls
                    return o;
                }
                {
                    float life = 0.45 + 0.5 * a.x, turn = time / life + a.y, t = frac(turn) * life;
                    float2 e = RainHash(id * 11 + (uint)turn * 7919), f = RainHash(id * 7 + (uint)turn * 104729);
                    float round_ = e.x * 6.2832, quick = 0.6 + 2.6 * f.x;
                    float3 p = _FallFoot.xyz + _FallFace.xyz * (_FallFace.w + sin(round_) * (0.9 * e.y + quick * t)) + _FallRight.xyz * (1 + cos(round_) * (2.6 * e.y + quick * t));
                    p.y += (2.2 + 3.2 * f.y) * t - 4.9 * t * t;
                    if (p.y < _FallFoot.y) return None();
                    bool ledge = id % 3 == 0; // from the step in the wall
                    if (ledge) p += float3(0, _FallFoot.w - _FallRight.w, 0) - _FallFace.xyz * (_FallFace.w - 3.1) - _FallRight.xyz * 1.2;
                    float3 to = p - eye;
                    float far = length(to), size = max(0.004 + 0.018 * b.x * b.x * b.x, far * 0.0007); // no drop is as large as a fist
                    float3 view = to / far, across = normalize(cross(float3(0, 1, 0), view));
                    p += across * (c.x - 0.5) * 2 * size + float3(0, 1, 0) * (c.y - 0.5) * 2.6 * size;
                    o.at = TransformWorldToHClip(GetCameraRelativePositionWS(p));
                    o.p = p; o.uv = float4(c, 1, 0.6 * (1 - smoothstep(60, 160, far))); o.more = 0;
                    o.light = Light(p.y - _FallFoot.y, view, o.sky);
                    return o;
                }
            }

            float4 Noise(float2 uv) { return SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, uv); }

            // The falling water's own picture. Its scale along the fall doubles as the speed does, and a finer one takes over from a coarser one.
            float4 Torn(float x, float left, float speed, float seed, float tile)
            {
                float level = log2(speed / (tile * 1.8)), low = floor(level), w = smoothstep(0.3, 0.7, level - low), many = exp2(low);
                float2 one = float2(x / tile + seed + low * 0.37, left * many + seed * 5), two = float2(x / tile + seed + low * 0.37 + 0.37, left * many * 2 + seed * 5);
                float2 dx = float2(ddx(x) / tile, ddx(left) * many), dy = float2(ddy(x) / tile, ddy(left) * many);
                dy.y = sign(dy.y + 1e-9) * max(abs(dy.y), many / 250); // it falls on while one looks: frozen sharp, its clumps were flakes of torn paper
                float4 c = lerp(SAMPLE_TEXTURE2D_GRAD(_FallWater, sampler_FallWater, one, dx, dy), SAMPLE_TEXTURE2D_GRAD(_FallWater, sampler_FallWater, two, dx, dy), w);
                c.z = saturate(0.5 + (c.z - 0.5) * (1 + 1.6 * w * (1 - w))); // two pictures over each other are flatter than one
                return c;
            }

            float4 Frag(Mid i) : SV_Target
            {
                float3 to = i.p - _WorldSpaceCameraPos;
                float far = length(to), a, flow = _Brook.x;
                float3 v = to / far, light = i.light + i.sky;
                if (_Kind < 0.5)
                {
                    float x = i.uv.x, t = i.uv.y, seed = i.more.x, thick = i.more.y;
                    float left = fmod(_Brook.y, 64) - t; // when this water went over the lip; the picture repeats within 64 seconds at every scale
                    float torn = smoothstep(0.15, 0.85, t), rim = 1 - abs(i.uv.z);
                    x += torn * min(t, 2) * (0.063 * sin(left * 9 + x * 1.9 + seed * 17) + 0.021 * sin(left * 23 - x * 2.7 + seed * 41)); // every lump keeps its own way aside: strings cross and part, where they hung side by side like combed hair
                    float surge = Noise(float2(x * 0.7 + seed, left * 0.21875 + seed)).z; // strings of it, never the same amount for long
                    // Clumps on their way down: narrow and long where it leaves the lip, half a metre wide and no more than twice as long once it is torn. Narrow ones all the way were a string curtain.
                    float clump = lerp(Noise(float2(x * 1.3 + seed * 7, left * 0.546875 + seed)).z, Noise(float2(x * 0.45 + seed * 7 + left * (frac(seed * 2.7) < 0.5 ? 1.5 : -1.5), left * 2.1875 + seed)).z, 0.8 * saturate(t - 0.8)); // on a slant, the other way in the next sheet: on footage the dark rents run aslant through the white, and hanging straight they were a bar code
                    float4 c = Torn(x, left, 0.7 * i.more.w * t + 0.4, seed, i.more.z * 0.5); // drawn out along the fall three times: at its true speed it hung in short flakes
                    float afar = saturate((far - 7) / 25); // there what is too fine to see closes the gaps
                    // How much of the place is water: all of it at the lip, less and less below, and nothing at the edge, which no two moments have in the same place.
                    float edge = smoothstep(0, lerp(0.12, 0.8, torn), rim + (clump - 0.5) * 1.2 * torn * saturate(rim * 3));
                    float cover = lerp(0.99, thick * (0.25 + 1.1 * surge) * (0.15 + 1.35 * smoothstep(0.3, 0.7, clump)) * lerp(1, 0.45 + 0.65 * smoothstep(0, 0.7, rim), saturate(t - 1.5)), torn) * lerp(0.8, 1.15, saturate(flow - 0.5));
                    cover = saturate(cover * (1 + 0.25 * afar) * edge * lerp(1, 0.72, torn * saturate(1.9 - t))); // above the step it has ropes and rents already: whole, it was a ribbon
                    float over = c.z - 1 + cover, deep = saturate(over / max(cover, 0.05));
                    a = smoothstep(0, lerp(0.1, 0.85, torn), over);
                    float drops = saturate(0.2 + 0.7 * torn) * thick * smoothstep(0, 0.35, rim);
                    a = max(a, smoothstep(1 - drops, 1.2 - drops, c.w) * 0.75 * torn);
                    // `near`, from the eye: a kilometre from the world's middle the steps of a float are coarse for a tilt taken from pixel to pixel. The veil of what is too fine to see singly. Where a sheet turns its edge to the eye it would stand there as a pane of glass.
                    float facing = abs(dot(normalize(cross(ddx(i.near), ddy(i.near))), v)), body = saturate(t - 1) * smoothstep(0.15, 0.6, rim); // so full of air that its middle is white from edge to edge, brighter and duller by clumps, not lines with the rock between them
                    a = 1 - (1 - a) * (1 - lerp(0.3 + 0.15 * afar, 0.6, body) * torn * saturate(cover * 1.3) * edge * smoothstep(0.1, 0.7, facing) * lerp(0.5 + c.z, 0.35 + 1.1 * clump, body));
                    // Where it strikes the slab it is broken for a moment: white, and torn at its sides. Without that it bent there like a pipe.
                    float under = _FallFoot.w - i.uv.w - (i.p.y - _FallFoot.y), burst = smoothstep(-1.4, 0.1, under + 1.2 * (c.z - 0.5)) * smoothstep(3.2, 0.4, under);
                    a = lerp(a, smoothstep(0.25, 0.8, rim + 1.6 * (clump - 0.5) + 0.9 * (c.z - 0.5)) * (0.45 + 0.55 * c.z) * saturate(thick), burst * 0.9); // with the sheet's own edge left it hung there like cloth over a peg
                    deep = max(deep, burst * (0.4 + 0.6 * c.z));
                    // Light comes from one side on every rope and clump, through the thin ones. So full of air it is white all through and sends back most of what it gets: four times as bright as the dry rock beside it.
                    float2 slope = c.xy - 0.5;
                    float3 across = normalize(cross(float3(0, 1, 0), v));
                    float side = saturate(0.8 + 1.5 * (slope.x * dot(_FallWay.xyz, across) + slope.y * _FallWay.y));
                    float thin = 1 + 1.4 * (1 - deep) * pow(saturate(dot(v, _FallWay.xyz)), 6), full = saturate(deep * 1.4);
                    light = i.light * side * lerp(0.4, 1, full) * lerp(0.65, 1.1, clump) * thin + i.sky * lerp(0.8, 2.5, full) * (1 + 0.8 * slope.y);
                    light *= lerp(pow(SkyShare(), 0.65), 1, _FallSun.w * saturate(Luminance(i.light) / max(Luminance(i.sky), 1e-6))); // by night it stood there as if lit from within: 76 times the rock behind it, by day 28 times
                    light *= lerp(1, 3, saturate(1.4 * (1 - SkyShare())) * saturate((far - 25) / 40) * step(_FallFoot.y, 20)); // the small land's landmark: by night the eye finds white water long before the rock round it, and from the camp it was lost there. Close by it stays as it is
                    // Glassy and dark where it bends over the lip, white once air is in it.
                    float glass = 1 - smoothstep(0.08, 0.6, t + 0.35 * (c.z - 0.5));
                    a *= lerp(1, 0.55, glass);
                    light *= lerp(1, 0.4, glass);
                    float high = i.p.y - _FallFoot.y;
                    float dust = smoothstep(3, 0.2, high + 2.5 * (clump - 0.5));
                    a = lerp(a, (0.35 + 0.9 * clump) * smoothstep(0, 0.6, rim + 0.8 * (clump - 0.5)), 0.7 * dust) * smoothstep(-0.1, 0.2, high - 0.7 * saturate(clump - 0.35)); // over the last metres it is dust, but white down to the pool: it goes under as a white foot, not into grey
                    light *= 1 + 0.35 * dust;
                    a *= smoothstep(0.1, 0.65, facing); // where a sheet turns its edge it stood as an upright line
                    // Over the lake the eye takes the white of it whole: one thread with the foam that comes down to its lip.
                    float distant = smoothstep(90, 260, far);
                    UNITY_BRANCH if (distant > 0)
                    {
                        // One outline over all strands: a thread at the lip, broken and thrown aside by the step, then wider, thinner, ragged where the wind takes it, and lost in its own spray.
                        float down = 1 - (i.p.y - _FallFoot.y) / _FallFoot.w, below = max(0, down - _FallRight.w / _FallFoot.w), on = saturate(below * 20);
                        float off = dot(i.p - _FallFoot.xyz, _FallRight.xyz) + 0.2 - 1.4 * below; // it drifts to the left of who looks, as the fan does (StreamBuilder.Sheets)
                        float torn_ = Noise(float2(0.37, left * 0.21875)).z + 0.5 * Noise(float2(0.71, left * 0.65625)).z - 0.75; // clumps on their way down, the same in all strands
                        off /= (0.85 + 0.35 * on + 2.4 * below) * (1 + (off < 0 ? 1.6 : 0.5) * torn_ * (0.4 + on));
                        float whole = smoothstep(1.15, 0.35, abs(off)) * lerp(0.95, 0.5, on) * lerp(1, 0.12, smoothstep(0.45, 1, down)) * (1 + 0.9 * torn_ * on);
                        a = lerp(a, (0.3 + 0.7 * saturate(a * 1.6)) * smoothstep(0, 0.6, rim) * (1 - pow(1 - saturate(whole), 0.5)), distant); // two lie over each other
                        light = light * (1 + distant) * lerp(1, pow(SkyShare(), 1.15), distant) + _FallSun.rgb * GetCurrentExposureMultiplier() * 0.2 * distant;
                    }
                }
                else if (_Kind < 1.5 || _Kind > 2.5)
                {
                    float2 q = float2(i.uv.x * 2 - 1, i.uv.y);
                    float tip = (q.y - 0.3) / (q.y < 0.3 ? 0.3 : 0.7); // a drop, round below
                    a = smoothstep(0, 0.7, 1 - q.x * q.x - tip * tip) * i.uv.w * 1.4;
                }
                else
                {
                    float2 q = i.uv.xy * 2 - 1;
                    float ball = saturate(1 - dot(q, q));
                    if (ball <= 0) discard;
                    float3 cloud = i.p / 5.5 - float3(_FallWind.x, 0.35, _FallWind.y) * _Brook.y * 0.11;
                    float puff = Grain(cloud) * 0.6 + Grain(cloud * 3.7 + 0.3) * 0.4;
                    a = ball * ball * (0.65 + 0.5 * puff * puff) * i.uv.w; // one veil, not puffs of smoke; // never quite gone between the swirls, or it has holes with edges
                    float behind = LinearEyeDepth(LoadCameraDepth(i.at.xy), _ZBufferParams) - i.at.w;
                    // The pool is not in that depth: without the second part the mist would end on it in a line.
                    a *= saturate(behind / (i.more.y * 0.6)) * smoothstep(0, i.more.z, i.p.y - _FallFoot.y) * saturate((i.at.w - 0.3) / 2);
                    // Drops send every colour on alike and pass the light among them: white where the sun strikes, only a little warm, and in their own shade the cool light of the sky. As orange and as dark as the rock it was brown dust.
                    light = lerp(i.light, Luminance(i.light), 0.6 * _FallSun.w) * lerp(1, lerp(0.7, 1.6, puff), _FallSun.w) + i.sky * lerp(1, float3(1.45, 1.55, 1.65), _FallSun.w);
                    // The bow stands in the mist around the point opposite the sun: pale, a breath of colour with the rock seen through it, and lost at the pool and where the mist thins out above.
                    float off = acos(clamp(dot(v, -_FallWay.xyz), -1, 1)) * 57.2958;
                    UNITY_BRANCH if (off > 38 && off < 45 && _FallSun.g > 1)
                    {
                        float3 one = (off - float3(42.1, 41.4, 40.7)) / 0.6;
                        float high = i.p.y - _FallFoot.y;
                        light += _FallSun.rgb * GetCurrentExposureMultiplier() * _FallShade.z * exp(-one * one) * 0.3 * smoothstep(0.3, 2, high) * smoothstep(7, 3, high);
                    }
                    // The faintest layers are left out softly. Thinned by a pattern of dots instead, that changed with every frame, they showed it as a grid in the game: where the water falls history is kept off.
                    a *= smoothstep(0.004, 0.022, a);
                }
                if (a < 0.004) discard;
                float3 colour = light * a;
                PositionInputs at = GetPositionInput(i.at.xy, _ScreenSize.zw, i.at.z, UNITY_MATRIX_I_VP, UNITY_MATRIX_V);
                float3 fog = 0, veil = 0;
                UNITY_BRANCH if (far > 45 || _Kind > 1.5 && _Kind < 2.5 && far > 30) EvaluateAtmosphericScattering(at, -v, fog, veil); // nothing to see of it nearer, and it costs on every layer
                return float4(colour * (1 - veil) + fog * a, a);
            }
            ENDHLSL
        }
    }
}
