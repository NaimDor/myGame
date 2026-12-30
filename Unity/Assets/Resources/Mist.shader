// Smelly mist: puffs that are thick in the middle and fade out at the edge.
Shader "RaccoonRush/Mist"
{
    Properties { _Tint ("Colour and strength", Color) = (0.62, 0.80, 0.26, 0.42) }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Tint; half _HouseLamps;
            struct v2f { float4 pos : SV_POSITION; half3 n : TEXCOORD0; float3 v : TEXCOORD1; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal); o.v = WorldSpaceViewDir(v.vertex); return o; }
            half4 frag (v2f i) : SV_Target
            {
                half3 n = normalize(i.n); half f = saturate(dot(n, normalize(i.v))); half3 light = UNITY_LIGHTMODEL_AMBIENT.rgb * 1.6 + 0.45 * saturate(_HouseLamps + 0.25);
                return half4(_Tint.rgb * light * (0.85 + 0.35 * n.y), _Tint.a * f * f);
            }
            ENDCG
        }
    }
}
