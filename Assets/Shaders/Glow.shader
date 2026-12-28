// Outlines and rings that draw the eye to a thing (Glow.cs, GlowPass.cs). Drawn before the picture is developed, in its brightness, so they look alike by day and night.
Shader "Hidden/WildCamping/Glow"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers metal d3d11 vulkan
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

    float4 _GlowColour, _GlowRing; // the alpha is its strength; the ring's place and radius
    float _GlowTall; // half the straight side of an upright ring, in metres; below 0 the ring lies flat on the water, below -1.1 filled, at -1.3 hardly, below -1.5 in pieces, raised towards the eye
    float _GlowThrough; // how strongly hidden parts show, 0 but while looking round
    TEXTURE2D(_GlowCut);
    TEXTURE2D(_GlowLand); // the heights of the terrain, how to find a place in them, and how to read them
    float4 _GlowLandAt, _GlowLandHigh;
    TEXTURE2D_X(_GlowShapes);

    // 1 where nothing stands before a point, `hidden` behind something: the ground a block is sunk in, a tree far off.
    float Clear(uint2 pixel, float depth, float slack, float hidden)
    {
        float scene = LinearEyeDepth(LoadCameraDepth(pixel), _ZBufferParams);
        return lerp(1, hidden, saturate((depth - scene - slack) / slack));
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        ZWrite Off ZTest Always

        Pass
        {
            Name "Shape"
            Cull Off
            BlendOp Max
            HLSLPROGRAM
            #pragma vertex ShapeVert
            #pragma fragment ShapeFrag
            struct Corner { float3 at : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Point { float4 at : SV_POSITION; float2 uv : TEXCOORD0; float3 place : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Point ShapeVert(Corner v)
            {
                Point o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 place = TransformObjectToWorld(v.at);
                o.at = TransformWorldToHClip(place);
                // From a few metres on wider by half a dot of this half-sized picture on every side, or a rod thinner than a dot falls between the dots and its line into links.
                float2 way = mul((float3x3)GetWorldToHClipMatrix(), TransformObjectToWorldDir(v.normal, false)).xy * _ScreenSize.xy;
                o.at.xy += way / max(length(way), 1e-4) * 1.2 * saturate(o.at.w / 4) * 2 * _ScreenSize.zw * o.at.w;
                o.place = GetAbsolutePositionWS(place);
                o.uv = v.uv;
                return o;
            }
            float4 ShapeFrag(Point i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_GlowCut, s_linear_repeat_sampler, i.uv).a - 0.35);
                float ground = SAMPLE_TEXTURE2D_LOD(_GlowLand, s_linear_clamp_sampler, i.place.xz * _GlowLandAt.xy + _GlowLandAt.zw, 0).r * _GlowLandHigh.x + _GlowLandHigh.y;
                // Never nothing: the shape goes on there, so no line is drawn along the grass before it.
                float k = _GlowColour.a * Clear(uint2(i.at.xy) * 2, i.at.w, 0.05 + i.at.w * 0.01, i.place.y < ground - 0.02 ? 0.04 : max(_GlowThrough, 0.04));
                k *= lerp(1, 0.45, saturate((i.at.w - 5) / 10)); // weaker is thinner in the next pass: far things get a fine line
                return float4(_GlowColour.rgb / max(max(_GlowColour.r, max(_GlowColour.g, _GlowColour.b)), 1e-4) * k, 1); // the picture is half as wide as the scene
            }
            ENDHLSL
        }

        Pass
        {
            Name "Edge"
            Cull Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex BoxVert
            #pragma fragment EdgeFrag
            #define ACROSS 32 // as in GlowPass
            #define DOWN 18
            float _GlowCells[ACROSS * DOWN]; // where the picture has shapes, y upwards
            Varyings BoxVert(uint id : SV_VertexID)
            {
                static const float2 Corners[6] = { float2(0, 0), float2(1, 0), float2(1, 1), float2(0, 0), float2(1, 1), float2(0, 1) };
                Varyings o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                uint cell = (uint)_GlowCells[id / 6];
                float2 p = (float2(cell % ACROSS, cell / ACROSS) + Corners[id % 6]) / float2(ACROSS, DOWN) * 2 - 1;
                o.positionCS = float4(p.x, p.y * _ProjectionParams.x, UNITY_RAW_FAR_CLIP_VALUE, 1);
                return o;
            }
            static const float2 Ways[8] = { float2(1, 0), float2(0.707, 0.707), float2(0, 1), float2(-0.707, 0.707), float2(-1, 0), float2(-0.707, -0.707), float2(0, -1), float2(0.707, -0.707) };
            float Most(float3 c) { return max(c.r, max(c.g, c.b)); }
            float4 Shape(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_GlowShapes, s_linear_clamp_sampler, uv * _RTHandleScale.xy, 0); }
            float4 EdgeFrag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.positionCS.xy * _ScreenSize.zw;
                float one = _ScreenSize.y / 960; // the line is as wide at any size of the picture
                // Alpha says how much of a dot is covered, the brightest of the three colours how strongly it glows there.
                float4 here = Shape(uv);
                float3 colour = 0;
                float halo = 0, reach = 0, cover = here.a, beside[4], about[4];
                for (int k = 0; k < 4; k++)
                {
                    float4 near = Shape(uv + Ways[k * 2] * 1.3 * one * _ScreenSize.zw), rim = Shape(uv + Ways[k * 2 + 1] * 4.5 * one * _ScreenSize.zw);
                    colour = max(colour, near.rgb / max(near.a, 0.1));
                    reach = max(reach, near.a);
                    halo += Most(rim.rgb);
                    beside[k] = near.a;
                    about[k] = max(rim.a, Shape(uv + Ways[k * 2 + 1] * 9 * one * _ScreenSize.zw).a);
                }
                // What lies between two covered dots is covered too: a fin thinner than a dot leaves holes in it. And what is covered on all four sides,
                // the chinks between the stones of the hearth or between rods, up to some 12 dots of a 1440p picture. Two sides are not enough: that ate the line where a rod crosses the rest.
                cover = max(cover, max(max(min(beside[0], beside[2]), min(beside[1], beside[3])), min(min(about[0], about[1]), min(about[2], about[3]))));
                float strong = Most(colour);
                colour /= max(strong, 1e-4);
                // The rim is where a dot is half covered. Taken where it is covered at all, it followed the steps of the dots and broke the line into dashes.
                float inside = smoothstep(0.3, 0.7, cover);
                // What is hidden is in the picture at 0.04 only to say that the shape goes on: too little for a line.
                float edge = saturate((strong - 0.05) / 0.95) * smoothstep(lerp(0.35, 0.05, strong), lerp(0.95, 0.75, strong), reach) * (1 - inside), dark = saturate((halo / 4 - 0.05) * 1.5) * (1 - inside) * 0.45;
                float fill = Most(here.rgb) * 0.025 * inside;
                // A bright line with a dark rim, so that it holds on sunlit stones as in the night; and a breath of light on the thing itself.
                return float4(colour * (edge * 1.6 + fill), saturate(edge + dark * (1 - edge) + fill * 0.3));
            }
            ENDHLSL
        }

        Pass
        {
            Name "Ring"
            Cull Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex RingVert
            #pragma fragment RingFrag
            struct Point { float4 at : SV_POSITION; float2 p : TEXCOORD0; float side : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Point RingVert(uint id : SV_VertexID)
            {
                static const float2 Corners[6] = { float2(-1, -1), float2(1, -1), float2(1, 1), float2(-1, -1), float2(1, 1), float2(-1, 1) };
                Point o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p = Corners[id] * 1.25;
                float3 mid = GetCameraRelativePositionWS(_GlowRing.xyz);
                float3 right = UNITY_MATRIX_V[0].xyz, up = _GlowTall < 0 ? normalize(cross(right, float3(0, 1, 0))) : UNITY_MATRIX_V[1].xyz;
                // Never so small that it is lost: a hundredth of the picture's height.
                float far = max(0.1, TransformWorldToHClip(mid).w), radius = max(_GlowRing.w, far * 0.012);
                if (_GlowTall < -1.5) up = normalize(up + UNITY_MATRIX_V[1].xyz);
                o.side = max(0, _GlowTall) / radius;
                o.p.y += sign(o.p.y) * o.side;
                o.at = TransformWorldToHClip(mid + (right * o.p.x + up * o.p.y) * radius);
                return o;
            }
            float4 RingFrag(Point i) : SV_Target
            {
                // Told apart by their form as well: the place to throw at is filled, the place to stand has two feet, where the throw comes down has a dot.
                bool feet = _GlowTall < -1.35 && _GlowTall > -1.5;
                float r = length(float2(i.p.x, max(abs(i.p.y) - i.side, 0))), w = max(fwidth(r), 1e-4), off = abs(r - 1);
                float edge = saturate(1.6 - off / w), dark = saturate(1 - off / (w * 5)) * (i.side > 0 ? 0.6 : 0.35), fill = r > 1 ? 0 : feet ? 0.05 : _GlowTall < -1.1 && _GlowTall > -1.5 ? (_GlowTall < -1.28 ? 0.04 : 0.35) : (1 - r) * 0.12;
                float2 q = float2(abs(i.p.x) - 0.3, i.p.y);
                float solid = feet ? min(length((q - float2(0, 0.14)) / float2(0.18, 0.34)), length((q + float2(0, 0.4)) / float2(0.14, 0.17))) : _GlowTall < 0 && _GlowTall > -1.1 ? r / 0.13 : 9;
                edge = max(edge, saturate((1 - solid) / max(fwidth(solid), 1e-4) + 0.5));
                if (feet && r < 1.08) dark = max(dark, 0.65); // on sunlit pebbles
                float k = _GlowColour.a * Clear(uint2(i.at.xy), i.at.w, 0.6, _GlowTall < -1.5 ? 0.7 : _GlowThrough);
                if (_GlowTall < -1.5) k *= smoothstep(0.15, 0.2, abs(frac(atan2(i.p.y, i.p.x) * 1.2732) - 0.5)); // eight pieces
                return float4(_GlowColour.rgb * (edge * 1.15 + fill), saturate(edge + dark * (1 - edge) + fill * 0.3)) * k;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
