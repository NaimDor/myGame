// A soft halo around a lamp. Colour per vertex, added to what is behind it.
Shader "RaccoonRush/Glow"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _HouseLamps;
            struct v2f { float4 pos : SV_POSITION; half2 uv : TEXCOORD0; half3 c : COLOR; };
            v2f vert (appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy * 2 - 1; o.c = GammaToLinearSpace(v.color.rgb) * _HouseLamps; return o; }
            half4 frag (v2f i) : SV_Target { half f = saturate(1 - dot(i.uv, i.uv)); return half4(i.c * (f * f * f * 0.34), 0); }
            ENDCG
        }
    }
}
