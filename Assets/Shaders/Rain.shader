// Everything that falls, drawn without meshes: _Kind 0 rain, 1 splashes, 2 drops from branches, 3 drops from roof edges.
Shader "WildCamping/Rain"
{
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "Queue" = "Transparent+20" "RenderType" = "HDUnlitShader" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Cull Off ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            // HDRP's mark for pixels that history must not smooth away: a drop is in a place for one frame only.
            Stencil { Ref 2 WriteMask 2 Pass Replace }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch switch2
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/AmbientProbe.hlsl"
            #include "Assets/Shaders/Hearth.hlsl"
            #include "Assets/Shaders/Rain.hlsl"
            #include "Assets/Shaders/Land.hlsl"

            float _Kind;
            float4x4 _RainBoat; // the boat's place, all 0 without one
            float4 _Eaves[64]; // xyz: where it falls from, w: height it falls to
            float4 _SunLight, _SunWay, _Hearth; // set by Campfire.cs

            struct Mid { float4 at : SV_POSITION; float3 light : COLOR; float4 uv : TEXCOORD0; nointerpolation float3 own : TEXCOORD1; }; // uv.z: age of a splash, uv.w: opacity; own: its chance, a pixel in heights of the splash, 1 on water

            Mid None() { Mid o; o.at = float4(0, 0, -10, 1); o.light = 0; o.uv = 0; o.own = 0; return o; }

            // `clear`: how much of the sky it sends on.
            float3 Light(float3 p, float3 v, float clear)
            {
                float3 sky = EvaluateAmbientProbe(float3(0, 1, 0)) * 0.75 + EvaluateAmbientProbe(float3(0, -1, 0)) * 0.25;
                sky = lerp(Luminance(sky), sky, 0.3); // the ambient probe is brown under low cloud, a drop is clear
                float3 off = p - _Hearth.xyz;
                // Drops between the eye and the light catch it most.
                return (sky * clear + _SunLight.rgb * (0.05 + 0.8 * pow(saturate(dot(v, _SunWay.xyz)), 6)) + float3(1, 0.4, 0.1) * _Hearth.w * HearthLeft(normalize(off).y) / (dot(off, off) + 0.5) * 0.05) * GetCurrentExposureMultiplier();
            }

            // Where rain meets the boat's wood, in the boat's own metres (the lines of Tools/make_boat.py: beam, sheer, section, thwarts), or -9 beside it. The bow before its thwart is steep and gets none.
            float Wood(float2 p)
            {
                float x = abs(p.x), z = p.y;
                float beam = 0.68 * (z > -0.1 ? 1 - pow(abs(z + 0.1) / 2.05, 2.4) : 1 - 0.27 * Sq((-0.1 - z) / 1.8));
                if (z < -1.87 || z > 1.9 || x > beam + 0.03) return -9;
                float sheer = 0.32 + 0.17 * Sq(max(0, z / 1.95)) + 0.07 * Sq(max(0, -z / 1.9));
                if (x > beam - 0.03) return sheer + 0.02;
                if (abs(z + 1.5) < 0.2 || abs(z + 0.15) < 0.13) return 0.194;
                if (abs(z - 1.1) < 0.13) return 0.214;
                if (z > 1.2) return -1;
                float keel = -0.14 + 0.05 * Sq(max(0, -z / 1.9)), lean = pow(x / beam, 1.18);
                return max(max(-0.063, lerp(-0.11, -0.056, _Rain.y)), keel + (sheer - keel) * pow(1 - sqrt(saturate(1 - lean * lean)), 0.92) + 0.02);
            }

            // A thin line from `head` back along `tail`.
            Mid Line(float3 head, float3 tail, float width, float strong, uint corner)
            {
                float3 to = head - _WorldSpaceCameraPos;
                float away = length(to), pixel = 2 * away / (UNITY_MATRIX_P._m11 * _ScreenSize.y);
                pixel = abs(pixel);
                float wide = max(width, pixel * 1.2);
                float2 c = float2(corner == 1 || corner == 2 || corner == 4, corner == 2 || corner == 4 || corner == 5);
                float3 side = normalize(cross(tail, to)) * wide;
                Mid o;
                float3 p = head - tail * c.y + side * (c.x - 0.5);
                o.at = TransformWorldToHClip(GetCameraRelativePositionWS(p));
                o.light = Light(head, to / away, 0.45); // darker than the sky and the grey behind the rain (Veil.shader): it shows before dark boughs only. As bright as they are, it stood white before the wood
                // Over a bright lake the eye closes, and before the dark reeds there they were gone.
                o.uv = float4(c, -1, strong * sqrt(width / wide) * saturate(away * 1.5 - 0.6) * clamp(sqrt(2 / max(Luminance(o.light), 0.01)), 1, 2));
                o.own = 0;
                return o;
            }

            Mid Vert(uint corner : SV_VertexID, uint id : SV_InstanceID)
            {
                corner %= 6;
                float2 a = RainHash(id), b = RainHash(id + 70001), c = RainHash(id + 140009);
                float time = _RainMove.w;
                float3 eye = _RainEye.xyz;

                if (_Kind == 0)
                {
                    // On photographs and film (a palm garden, spruces and a meadow in heavy rain) it is thousands of lines a pixel wide, grey, seen only before something dark. So they stand where one looks,
                    // not behind one's back: the middle of the box lies ahead, and a drop keeps its place in the world while one turns.
                    float3 box = float3(32, 14, 32), ahead = -UNITY_MATRIX_V[2].xyz, mid = ahead * float3(14, 5, 14) + float3(0, 2, 0);
                    float own = 0.85 + 0.3 * c.x;
                    float3 from = (frac((float3(a.x, b.x, a.y) * box + _RainMove.xyz * own - eye - mid) / box) - 0.5) * box + mid;
                    float3 p = eye + from;
                    // Beyond the map nothing holds it off but ground and lake.
                    float4 m = max(abs(from.x), abs(from.z)) < _RainEye.w - 0.5 ? RainMeets(p.xz) : float4(max(Land(p.xz), 0), 0, 0, 0);
                    if (p.y < m.x || c.y < m.y) return None();
                    float away = length(from), far = 1 - smoothstep(16, 28, away);
                    // One that falls right before the eye is wide, blurred and hardly there.
                    return Line(p, _RainFall.xyz * own / 28, 0.0008 + 0.0014 * b.y * b.y + 0.0025 * saturate((3.5 - away) / 2), lerp(0.05, 0.26, smoothstep(2, 9, away)) * (0.35 + frac(b.y * 37.7)) * far, corner); // Line takes back what a pixel is wider than a drop: far off they were gone
                }
                if (_Kind == 1)
                {
                    float life = 0.2 + 0.12 * a.x, t = time / life + a.y * 9;
                    float2 d = RainHash(id * 31 + (uint)t * 7919), e = RainHash(id * 17 + (uint)t * 104729);
                    float r = 0.6 + 11 * d.x, turn = d.y * 6.2832;
                    float3 p = float3(eye.x + cos(turn) * r, 0, eye.z + sin(turn) * r);
                    float4 m = RainMeets(p.xz);
                    float3 aboard = mul(transpose((float3x3)_RainBoat), float3(p.x, _RainBoat._m13, p.z) - _RainBoat._m03_m13_m23);
                    float wood = _RainBoat._m33 > 0 ? Wood(aboard.xz) : -9;
                    if (wood == -1 || wood > -9 && frac(t) > 0.45) return None();
                    if (e.x < m.y || m.x < -900 || m.z == 2 && (_RainFall.w > 0 || eye.y < m.x)) return None();
                    float land = Land(p.xz);
                    p.y = abs(land - m.x) < 0.5 && m.z < 2 ? land : m.x;
                    if (wood > -9) p = mul(_RainBoat, float4(aboard.x, wood, aboard.z, 1)).xyz;
                    // On soaked wood little is thrown up, and it is gone at once.
                    float size = wood > -9 ? 0.012 + 0.022 * e.y * e.y : (m.z == 1 ? 0.045 : m.z == 2 ? 0.035 : m.z == 3 ? 0.045 : 0.025) * (0.6 + 0.8 * e.y);
                    float3 to = p - _WorldSpaceCameraPos;
                    float2 q = float2(corner == 1 || corner == 2 || corner == 4, corner == 2 || corner == 4 || corner == 5);
                    float3 side = normalize(cross(float3(0, 1, 0), to));
                    Mid o;
                    float3 at = p + side * (q.x - 0.5) * size * 1.6 + float3(0, q.y * size, 0);
                    o.at = TransformWorldToHClip(GetCameraRelativePositionWS(at));
                    o.light = Light(p, normalize(to), 1.2) * 0.55; // clear water shows what lies round it: white it was chalk on the lake
                    o.uv = float4(q, wood > -9 ? frac(t) / 0.45 : frac(t), (wood > -9 ? 0.4 : 0.75) * (1 - smoothstep(7, 11.5, r)));
                    o.own = float3(d.x, abs(2 * length(to) / (UNITY_MATRIX_P._m11 * _ScreenSize.y)) / size, wood > -9 ? 2 : m.z == 3);
                    return o;
                }

                // Single drops that let go and fall ever faster.
                float4 from;
                float period;
                if (_Kind == 2)
                {
                    period = 1.15;
                    float t = time / period + a.x * 7;
                    float2 d = RainHash(id * 13 + (uint)t * 7919);
                    from.xz = eye.xz + (d - 0.5) * 20;
                    float4 m = RainMeets(from.xz);
                    if (m.y < 0.12 || b.x > 0.3 + m.y) return None();
                    from.w = m.x;
                    from.y = m.x + 2.2 + 3 * b.y;
                    a.x = frac(t);
                }
                else
                {
                    from = _Eaves[(id / 3) & 63];
                    from.xz += (c - 0.5) * 0.22;
                    period = 0.75 + 1.1 * b.x;
                    a.x = frac(time / period + a.y);
                }
                float fallen = a.x * period, y = from.y - 4.9 * fallen * fallen;
                if (y < from.w) return None();
                return Line(float3(from.x, y, from.z), float3(0, -(0.008 + 9.8 * fallen / 42), 0), 0.0034, _Kind == 2 ? 0.14 : 0.3, corner);
            }

            float4 Frag(Mid i) : SV_Target
            {
                float a;
                if (i.uv.z < 0)
                {
                    float x = i.uv.x * 2 - 1;
                    a = (1 - x * x) * smoothstep(0, 0.3, i.uv.y) * smoothstep(1, 0.6, i.uv.y);
                }
                else
                {
                    // Beads thrown up and out, each its own way: five alike in every splash were a pattern stamped on the water. Of a stone's many are left on water, where a thin jet stands up in the middle instead.
                    float t = i.uv.z, pixel = i.own.y;
                    float2 at = float2((i.uv.x - 0.5) * 1.6, i.uv.y); // in heights of the splash
                    a = 0;
                    for (int k = 0; k < (i.own.z == 1 ? 3 : i.own.z == 2 ? 4 : 6); k++)
                    {
                        float3 h = frac(i.own.x * float3(191.7, 317.3, 523.9) + k * float3(0.618, 0.382, 0.271));
                        h = frac(h * (h.yzx * 41.3 + 17.7)); // evenly stepped alone, the beads of a splash stood in a straight row
                        float up = 0.35 + 0.6 * h.y, r = 0.02 + 0.035 * h.z * h.z, wide = max(r, 0.7 * pixel);
                        float2 bead = float2((h.x - 0.5) * 1.3 * t, 4 * t * (up - t));
                        a += bead.y > 0 ? smoothstep(1.2, 0.5, length(at - bead) / wide) * min(1, r * r / (wide * wide)) : 0;
                    }
                    if (i.own.z == 1)
                    {
                        float high = 3.2 * t * (1 - t) * (0.35 + 0.65 * frac(i.own.x * 77.7)), thin = 0.07 - 0.045 * at.y / max(high, 0.01), wide = max(thin, 0.7 * pixel);
                        a += 0.8 * smoothstep(1.1, 0.4, abs(at.x) / wide) * min(1, thin / wide) * smoothstep(high + 0.03, high - 0.03, at.y);
                    }
                    a += (i.own.z == 2 ? 0 : 0.3) * smoothstep(0.14, 0.03, at.y) * smoothstep(0.16 + 0.5 * t, 0.06 + 0.4 * t, abs(at.x)) * (1 - t) * (1 - t);
                    a = saturate(a) * (1 - t * t);
                }
                a *= i.uv.w;
                if (a < 0.002) discard;
                return float4(i.light * a, a * 0.7);
            }
            ENDHLSL
        }
    }
}
