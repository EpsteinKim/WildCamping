// The falling water. _Kind 0: the sheets (a mesh, see StreamBuilder.Sheets), 1: clumps and drops that leave them, 2: mist, 3: what is thrown up at the foot.
// Nothing scrolls: every bit of water keeps its own face from the lip to the pool and falls ever faster, so clumps stretch and draw apart on the way.
Shader "WildCamping/Fall"
{
    Properties { _Kind("Kind", Float) = 0 [NoScaleOffset] _StreamNoise("Noise", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent+5" "RenderType" = "HDUnlitShader" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            // HDRP's mark for pixels that history must not smooth away.
            Stencil { Ref 2 WriteMask 2 Pass Replace }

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
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Lighting/AtmosphericScattering/AtmosphericScattering.hlsl"
            #include "Assets/Shaders/Rain.hlsl"
            #include "Assets/Shaders/Fire.hlsl"

            TEXTURE2D(_StreamNoise); SAMPLER(sampler_StreamNoise);
            #ifndef SHEETS
            float _Kind;
            #endif
            float4 _Brook;                          // x: how much water comes down, y: seconds
            float4 _FallFoot, _FallRight, _FallFace; // the wall's foot on the pool's level (w: height of the fall); right; out from the wall (w: how far out the water lands)
            float4 _FallSun, _FallWay, _FallShade;  // light of sun or moon on white; the way to it; how much of it reaches lip, middle and foot
            float4 _FallWind;                       // xz: metres the air has moved at the foot

            struct Mid { float4 at : SV_POSITION; float3 p : TEXCOORD0; float4 uv : TEXCOORD1; float4 more : TEXCOORD2; float3 light : COLOR; };

            Mid None() { Mid o; o.at = float4(0, 0, -10, 1); o.p = 0; o.uv = 0; o.more = 0; o.light = 0; return o; }

            static const float Pull = 4.6; // half of what speeds it up, air held off

            // Light scattered by white water at a height above the pool: the sun from any side, strongest through it, and the sky that the hollow lets in.
            float3 Light(float high, float3 v)
            {
                float k = saturate(high / _FallFoot.w), sun = k > 0.5 ? lerp(_FallShade.y, _FallShade.x, k * 2 - 1) : lerp(_FallShade.z, _FallShade.y, k * 2);
                float3 sky = EvaluateAmbientProbe(float3(0, 1, 0)) * lerp(0.42, 0.7, k) + EvaluateAmbientProbe(_FallFace.xyz) * 0.3;
                float ahead = dot(v, _FallWay.xyz);
                return (sky + _FallSun.rgb * sun * (0.5 + 0.35 * pow(saturate(ahead * 0.5 + 0.5), 4))) * GetCurrentExposureMultiplier();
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
                Mid o;
                float3 eye = _WorldSpaceCameraPos;
                float flow = _Brook.x, time = _Brook.y;
                if (_Kind < 0.5)
                {
                    // Thin water is blown about; the whole fall breathes a little.
                    float t = uv.y;
                    float3 p = positionOS + _FallRight.xyz * (sin(time * 0.9 + more.x * 5 + t * 1.6) * 0.05 + sin(time * 2.3 + more.x * 9 + t * 3.1) * 0.03) * t * t * (1.4 - more.y);
                    o.at = TransformWorldToHClip(GetCameraRelativePositionWS(p));
                    o.p = p; o.uv = uv; o.more = more;
                    o.light = Light(p.y - _FallFoot.y, normalize(p - eye));
                    return o;
                }
                corner %= 6;
                float2 c = Corner(corner), a = RainHash(id), b = RainHash(id + 70001), d = RainHash(id + 140009);
                if (_Kind < 1.5)
                {
                    if (a.x > 0.35 + 0.5 * flow) return None();
                    float whole = sqrt(_FallFoot.w / Pull), turn = time / whole + a.y, t = frac(turn) * whole;
                    float2 e = RainHash(id * 31 + (uint)turn * 7919), f = RainHash(id * 17 + (uint)turn * 104729);
                    float side = (e.x + e.y - 1) * 2.1 * (0.75 + 0.35 * flow), spread = (f.x - 0.5) * 0.75 * t;
                    float3 p = _FallFoot.xyz + float3(0, _FallFoot.w - Pull * t * t, 0) + _FallRight.xyz * (side + spread) + _FallFace.xyz * (2.2 + (_FallFace.w - 2.2) * t / whole + (f.y - 0.45) * 0.6 * t);
                    float3 to = p - eye, fall = float3(0, 1, 0), across = normalize(cross(fall, to));
                    float size = lerp(0.025, 0.09, b.x * b.x) * (1 + t * 0.3), tall = size * 1.5 + 2 * Pull * t / 38; // as far as it falls while one looks
                    float far = length(to);
                    float wide = max(size, far * 0.0011);
                    p += across * (c.x - 0.5) * 2 * wide + fall * (c.y - 0.3) * tall;
                    o.at = TransformWorldToHClip(GetCameraRelativePositionWS(p));
                    o.p = p; o.uv = float4(c, 1, 0.6 * size / wide * smoothstep(0.35, 0.9, t)); o.more = float4(a, 0, 0);
                    o.light = Light(p.y - _FallFoot.y, to / far);
                    return o;
                }
                if (_Kind < 2.5)
                {
                    // Mist is pushed out along the water by the air that the fall drags down, rises at the rim and is carried off.
                    float life = lerp(5, 9, a.x), turn = time / life + a.y, t = frac(turn);
                    float2 e = RainHash(id * 13 + (uint)turn * 7919);
                    float round_ = e.x * 6.2832;
                    bool high = id % 5 == 4; // shreds that come off on the way down
                    float out_ = high ? 0.6 + t * 2.5 : 0.8 + 8.5 * t * (0.4 + e.y);
                    float3 p = _FallFoot.xyz + _FallFace.xyz * (_FallFace.w + sin(round_) * out_ + 1.5 * t) + _FallRight.xyz * cos(round_) * out_;
                    p.y += high ? _FallFoot.w * (0.2 + 0.55 * e.y) - 7 * t : 0.5 + (1 + 7 * e.y) * t * t + 1.2 * t;
                    p.xz += _FallWind.xy * life * t * (high ? 0.5 : 0.25 + 0.5 * t);
                    float size = (high ? 1.3 : 1.7) + (high ? 2.4 : 4.6) * t * (0.6 + 0.6 * b.x);
                    float3 to = p - eye;
                    float far = length(to);
                    float3 view = to / far, across = normalize(cross(float3(0, 1, 0), view)), up = cross(view, across);
                    float spin = a.y * 6.28 + (a.x - 0.5) * t * 1.5;
                    float2 q = (c - 0.5) * 2;
                    float2 r = float2(q.x * cos(spin) - q.y * sin(spin), q.x * sin(spin) + q.y * cos(spin));
                    p += (across * r.x + up * r.y) * size;
                    o.at = TransformWorldToHClip(GetCameraRelativePositionWS(p));
                    o.p = p; o.uv = float4(c, 2, (high ? 0.28 : 0.54) * smoothstep(0, 0.12, t) * pow(1 - t, 1.3) * (0.45 + 0.55 * flow) * saturate(far / size - 0.5));
                    o.more = float4(a.y * 7, size, 0, 0);
                    o.light = Light(p.y - _FallFoot.y, view);
                    return o;
                }
                {
                    float life = 0.45 + 0.5 * a.x, turn = time / life + a.y, t = frac(turn) * life;
                    float2 e = RainHash(id * 11 + (uint)turn * 7919), f = RainHash(id * 7 + (uint)turn * 104729);
                    float round_ = e.x * 6.2832, quick = 0.6 + 2.6 * f.x;
                    float3 p = _FallFoot.xyz + _FallFace.xyz * (_FallFace.w + sin(round_) * (0.9 * e.y + quick * t)) + _FallRight.xyz * cos(round_) * (1.9 * e.y + quick * t);
                    p.y += (2.2 + 3.2 * f.y) * t - 4.9 * t * t;
                    if (p.y < _FallFoot.y) return None();
                    float3 to = p - eye;
                    float far = length(to), size = max(0.03 + 0.09 * b.x * b.x, far * 0.001);
                    float3 view = to / far, across = normalize(cross(float3(0, 1, 0), view));
                    p += across * (c.x - 0.5) * 2 * size + float3(0, 1, 0) * (c.y - 0.5) * 2.6 * size;
                    o.at = TransformWorldToHClip(GetCameraRelativePositionWS(p));
                    o.p = p; o.uv = float4(c, 1, 0.6); o.more = 0;
                    o.light = Light(0.5, view);
                    return o;
                }
            }

            float4 Noise(float2 uv) { return SAMPLE_TEXTURE2D(_StreamNoise, sampler_StreamNoise, uv); }

            // Clumps in one row of lanes: round and bright below, where they push through the air, and drawn out to nothing above.
            float Clumps(float x, float left, float lane, float often, float seed, float2 wobble)
            {
                float bent = x / lane + wobble.x, i = floor(bent), f = bent - i - 0.5;
                float2 own = RainHash(asuint((int)i) * 7919u + asuint((int)(seed * 97)));
                float beat = left * often * (0.75 + 0.5 * own.x) + own.y * 17 + f * f * 1.7 - wobble.y, n = floor(beat), c = beat - n;
                float2 now = RainHash(asuint((int)n) * 104729u ^ asuint((int)i) * 31u);
                float wide = lerp(0.5, 0.16, sqrt(c)) * (0.6 + 0.5 * now.x);
                return smoothstep(wide, wide * 0.35, abs(f + (now.y - 0.5) * 0.3)) * smoothstep(0, 0.1, c) * pow(saturate(1 - c), 1.4) * (0.45 + 0.55 * now.x);
            }

            float4 Frag(Mid i) : SV_Target
            {
                float3 to = i.p - _WorldSpaceCameraPos;
                float far = length(to), a, flow = _Brook.x;
                float3 v = to / far, light = i.light;
                if (_Kind < 0.5)
                {
                    float x = i.uv.x, t = i.uv.y, edge = i.uv.z, thick = i.more.y * lerp(0.62, 1.12, saturate(flow - 0.5)), seed = i.more.x;
                    float left = _Brook.y - t; // when this water went over the lip
                    float torn = smoothstep(0.15, 1.5, t);
                    // Threads already drawn at the lip, kept all the way down. Nothing falls quite straight.
                    float4 threads = Noise(float2(x * 0.33 + seed, left * 0.23 + seed)), wisps = Noise(float2(x * 1.1 - seed, left * 0.8 + t * 0.05));
                    x += ((threads.z - 0.5) * 0.7 + (wisps.z - 0.5) * 0.3) * torn;
                    float4 grain = lerp(Noise(float2(x * 1.9 + seed, left * 2.6 + t * 0.12)), Noise(float2(x * 5.3 - seed, left * 6.1 + t * 0.3)), 0.4 * saturate(1.4 - far / 40));
                    float body = threads.z * 0.6 + wisps.z * 0.4;
                    float near = saturate(1.3 - far / 260);
                    float2 wobble = float2((threads.w - 0.45) * 0.8, (grain.w - 0.45) * 0.6);
                    float lumps = max(Clumps(x, left, 0.95, 2.9, seed + 1, wobble), max(Clumps(x + 0.37, left, 0.5, 5.3, seed + 2, wobble), 0.85 * Clumps(x + 0.11, left, 0.24, 9, seed + 3, wobble) * near));
                    lumps *= lerp(1, 0.35 + 1.3 * grain.z, near);
                    float rim = 1 - edge * edge;
                    // The edge billows: here water is thrown out, there drawn in.
                    float ragged = rim + (threads.w - 0.45) * 0.9 * torn + (body - 0.5) * 0.8;
                    float sheet = smoothstep(0.62 - 0.5 * thick, 0.98 - 0.4 * thick, body + 0.28 * rim - 0.1) * lerp(0.75, 0.16 + 0.5 * thick * thick, torn) * lerp(1, 0.55 + 0.9 * grain.z, torn);
                    float broken = saturate(lumps * 1.7) * (0.3 + 0.85 * body) * torn;
                    float spray = 0.26 * smoothstep(0.8, 2.6, t) * thick * (0.4 + 1.2 * wisps.z); // what is too fine to see singly
                    a = saturate(sheet + broken + spray) * smoothstep(0, 0.5, ragged);
                    // Glassy and dark where it bends over the lip, white once air is in it.
                    float glass = 1 - smoothstep(0.1, 0.65, t + 0.3 * (body - 0.5));
                    a *= lerp(1, 0.55, glass);
                    float shade = lerp(0.42, 1.12, saturate(0.15 + 0.9 * broken + 0.35 * grain.z * body)); // gaps between the clumps lie in their shadow
                    light *= lerp(shade, 0.42, glass);
                    a *= smoothstep(_FallFoot.y - 0.1, _FallFoot.y + 0.5, i.p.y);
                }
                else if (_Kind < 1.5 || _Kind > 2.5)
                {
                    float2 q = float2(i.uv.x * 2 - 1, i.uv.y);
                    a = saturate(1 - q.x * q.x) * smoothstep(0, 0.22, q.y) * pow(1 - q.y, _Kind < 1.5 ? 1.6 : 0.6) * i.uv.w * 1.4;
                }
                else
                {
                    float2 q = i.uv.xy * 2 - 1;
                    float ball = saturate(1 - dot(q, q));
                    if (ball <= 0) discard;
                    float3 cloud = i.p / 5.5 - float3(_FallWind.x, 0.35, _FallWind.y) * _Brook.y * 0.11;
                    float puff = Grain(cloud) * 0.65 + Grain(cloud * 2.7 + 0.3) * 0.35;
                    a = ball * ball * smoothstep(0.18, 0.8, puff + ball * 0.2) * i.uv.w;
                    float behind = LinearEyeDepth(LoadCameraDepth(i.at.xy), _ZBufferParams) - i.at.w;
                    a *= saturate(behind / (i.more.y * 0.6)) * saturate((i.at.w - 0.3) / 2);
                    // The bow stands in the mist around the point opposite the sun.
                    float off = acos(clamp(dot(v, -_FallWay.xyz), -1, 1)) * 57.2958;
                    UNITY_BRANCH if (off > 36 && off < 56 && _FallSun.g > 1)
                    {
                        float3 one = (off - float3(42.2, 41.2, 40.2)) / 0.75, two = (off - float3(50.4, 51.8, 53.3)) / 1.1;
                        float3 bow = exp(-one * one) + exp(-two * two) * 0.2;
                        light += _FallSun.rgb * GetCurrentExposureMultiplier() * _FallShade.z * bow * 0.65;
                    }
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
