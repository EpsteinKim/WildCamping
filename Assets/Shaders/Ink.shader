// Pictures on the screen: the soft dark behind words, the marks of the guide (Ink.cs). Drawn over the finished picture with GL.
Shader "Hidden/WildCamping/Ink"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Point { float4 at : SV_POSITION; float2 uv : TEXCOORD0; fixed4 colour : COLOR; };
            Point Vert(float4 at : POSITION, float2 uv : TEXCOORD0, fixed4 colour : COLOR)
            {
                Point o;
                o.at = UnityObjectToClipPos(at);
                o.uv = uv;
                o.colour = colour;
                return o;
            }
            fixed4 Frag(Point i) : SV_Target { return fixed4(i.colour.rgb, i.colour.a * tex2D(_MainTex, i.uv).a); }
            ENDCG
        }
    }
    Fallback Off
}
