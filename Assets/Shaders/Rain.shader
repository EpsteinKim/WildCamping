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
            #include "Assets/Shaders/Rain.hlsl"
            #include "Assets/Shaders/Land.hlsl"

            float _Kind;
            float4 _Eaves[64]; // xyz: where it falls from, w: height it falls to
            float4 _SunLight, _SunWay, _Hearth; // set by Campfire.cs

            struct Mid { float4 at : SV_POSITION; float3 light : COLOR; float4 uv : TEXCOORD0; nointerpolation float3 own : TEXCOORD1; }; // uv.z: age of a splash, uv.w: opacity; own: its chance, a pixel in heights of the splash, 1 on water

            Mid None() { Mid o; o.at = float4(0, 0, -10, 1); o.light = 0; o.uv = 0; o.own = 0; return o; }

            float3 Light(float3 p, float3 v)
            {
                float3 sky = EvaluateAmbientProbe(float3(0, 1, 0)) * 0.75 + EvaluateAmbientProbe(float3(0, -1, 0)) * 0.25;
                sky = lerp(Luminance(sky), sky, 0.3); // the ambient probe is brown under low cloud, a drop is clear
                float3 off = p - _Hearth.xyz;
                // Drops between the eye and the light catch it most.
                return (sky * 1.7 + _SunLight.rgb * (0.05 + 0.8 * pow(saturate(dot(v, _SunWay.xyz)), 6)) + float3(1, 0.4, 0.1) * _Hearth.w / (dot(off, off) + 0.5) * 0.05) * GetCurrentExposureMultiplier();
            }

            // A thin line from `head` back along `tail`.
            Mid Line(float3 head, float3 tail, float width, float strong, uint corner)
            {
                float3 to = head - _WorldSpaceCameraPos;
                float away = length(to), pixel = 2 * away / (UNITY_MATRIX_P._m11 * _ScreenSize.y);
                pixel = abs(pixel);
                float wide = max(width, pixel * 1.3);
                float2 c = float2(corner == 1 || corner == 2 || corner == 4, corner == 2 || corner == 4 || corner == 5);
                float3 side = normalize(cross(tail, to)) * wide;
                Mid o;
                float3 p = head - tail * c.y + side * (c.x - 0.5);
                o.at = TransformWorldToHClip(GetCameraRelativePositionWS(p));
                o.light = Light(head, to / away);
                o.uv = float4(c, -1, strong * sqrt(width / wide) * saturate(away * 1.5 - 0.6));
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
                    float3 box = float3(24, 15, 24);
                    float own = 0.85 + 0.3 * c.x;
                    float3 from = (frac((float3(a.x, b.x, a.y) * box + _RainMove.xyz * own - eye) / box) - 0.5) * box;
                    float3 p = eye + from;
                    float4 m = RainMeets(p.xz);
                    if (p.y < m.x || c.y < m.y) return None();
                    float far = 1 - smoothstep(7, 12, length(from.xz));
                    // Most drops are fine and hardly seen, a few large ones catch the eye. All alike and white they were bars drawn on the picture.
                    Mid o = Line(p, _RainFall.xyz * own / 42, 0.0014 + 0.002 * b.y, (0.12 + 0.3 * b.y * b.y) * far, corner);
                    o.light *= 0.5; // it flies through the picture and is spread along its line: before a dark wall, where the eye opens, it shone like wire
                    return o;
                }
                if (_Kind == 1)
                {
                    float life = 0.2 + 0.12 * a.x, t = time / life + a.y * 9;
                    float2 d = RainHash(id * 31 + (uint)t * 7919), e = RainHash(id * 17 + (uint)t * 104729);
                    float r = 0.6 + 11 * d.x, turn = d.y * 6.2832;
                    float3 p = float3(eye.x + cos(turn) * r, 0, eye.z + sin(turn) * r);
                    float4 m = RainMeets(p.xz);
                    if (e.x < m.y || m.x < -900 || m.z == 2 && (_RainFall.w > 0 || eye.y < m.x)) return None();
                    float land = Land(p.xz);
                    p.y = abs(land - m.x) < 0.5 && m.z < 2 ? land : m.x;
                    float size = (m.z == 1 ? 0.045 : m.z == 2 ? 0.035 : m.z == 3 ? 0.045 : 0.025) * (0.6 + 0.8 * e.y);
                    float3 to = p - _WorldSpaceCameraPos;
                    float2 q = float2(corner == 1 || corner == 2 || corner == 4, corner == 2 || corner == 4 || corner == 5);
                    float3 side = normalize(cross(float3(0, 1, 0), to));
                    Mid o;
                    float3 at = p + side * (q.x - 0.5) * size * 1.6 + float3(0, q.y * size, 0);
                    o.at = TransformWorldToHClip(GetCameraRelativePositionWS(at));
                    o.light = Light(p, normalize(to)) * 0.55; // clear water shows what lies round it: white it was chalk on the lake
                    o.uv = float4(q, frac(t), 0.75 * (1 - smoothstep(7, 11.5, r)));
                    o.own = float3(d.x, abs(2 * length(to) / (UNITY_MATRIX_P._m11 * _ScreenSize.y)) / size, m.z == 3);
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
                return Line(float3(from.x, y, from.z), float3(0, -(0.008 + 9.8 * fallen / 42), 0), 0.0034, 0.6, corner);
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
                    for (int k = 0; k < (i.own.z ? 3 : 6); k++)
                    {
                        float3 h = frac(i.own.x * float3(191.7, 317.3, 523.9) + k * float3(0.618, 0.382, 0.271));
                        float up = 0.35 + 0.6 * h.y, r = 0.02 + 0.035 * h.z * h.z, wide = max(r, 0.7 * pixel);
                        float2 bead = float2((h.x - 0.5) * 1.3 * t, 4 * t * (up - t));
                        a += bead.y > 0 ? smoothstep(1.2, 0.5, length(at - bead) / wide) * min(1, r * r / (wide * wide)) : 0;
                    }
                    if (i.own.z)
                    {
                        float high = 3.2 * t * (1 - t) * (0.35 + 0.65 * frac(i.own.x * 77.7)), thin = 0.07 - 0.045 * at.y / max(high, 0.01), wide = max(thin, 0.7 * pixel);
                        a += 0.8 * smoothstep(1.1, 0.4, abs(at.x) / wide) * min(1, thin / wide) * smoothstep(high + 0.03, high - 0.03, at.y);
                    }
                    a += 0.3 * smoothstep(0.14, 0.03, at.y) * smoothstep(0.16 + 0.5 * t, 0.06 + 0.4 * t, abs(at.x)) * (1 - t) * (1 - t);
                    a = saturate(a) * (1 - t * t);
                }
                a *= i.uv.w;
                if (a < 0.02) discard;
                return float4(i.light * a, a * 0.7);
            }
            ENDHLSL
        }
    }
}
