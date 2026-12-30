// Smelly mist: puffs that are thick in the middle and fade out at the edge.
Shader "RaccoonRush/Mist"
{
    Properties { _Strength ("Strength", Range(0, 1)) = 0.42 }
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
            half _Strength, _HouseLamps;
            struct v2f { float4 pos : SV_POSITION; half3 n : TEXCOORD0; float3 v : TEXCOORD1; half3 c : COLOR; };
            v2f vert (appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal); o.v = WorldSpaceViewDir(v.vertex); o.c = GammaToLinearSpace(v.color.rgb); return o; }
            half4 frag (v2f i) : SV_Target
            {
                half3 n = normalize(i.n); half f = saturate(dot(n, normalize(i.v))); half3 light = UNITY_LIGHTMODEL_AMBIENT.rgb * 1.6 + 0.45 * saturate(_HouseLamps + 0.25);
                return half4(i.c * light * (0.85 + 0.35 * n.y), _Strength * f * f);
            }
            ENDCG
        }
    }
}
