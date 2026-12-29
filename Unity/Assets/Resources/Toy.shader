// The look of the raccoons: soft wrapped light like vinyl, a cool moonlit edge, and shine where the texture's alpha asks for it (eyes, nose).
Shader "RaccoonRush/Toy"
{
    Properties
    {
        _MainTex ("Texture (alpha is shine)", 2D) = "white" {}
        _Rim ("Edge light", Color) = (0.42, 0.55, 0.95, 1)
        _Flash ("White flash", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        CGPROGRAM
        #pragma surface surf Toy fullforwardshadows
        #pragma target 3.0
        #include "HouseLight.cginc"
        sampler2D _MainTex; half4 _Rim; half _Flash;
        struct Input { float2 uv_MainTex; float3 viewDir; float3 worldPos; };

        half4 LightingToy (SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half d = dot(s.Normal, lightDir), soft = saturate((d + 0.30) / 1.30);
            half spec = pow(saturate(dot(s.Normal, normalize(lightDir + viewDir))), lerp(14, 160, s.Gloss)) * lerp(0.07, 1.1, s.Gloss) * saturate(d * 4);
            half4 c; c.rgb = _LightColor0.rgb * atten * (s.Albedo * soft + spec); c.a = 1; return c;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 t = tex2D(_MainTex, IN.uv_MainTex); o.Albedo = lerp(t.rgb, 1, _Flash); o.Gloss = t.a; o.Alpha = 1;
            half edge = 1 - saturate(dot(normalize(IN.viewDir), o.Normal));
            o.Emission = _Rim.rgb * (edge * edge * edge) * saturate(o.Normal.y * 0.5 + 0.6) * 0.55 + t.rgb * (0.05 + 0.10 * t.a) + _Flash * 0.4;
            half3 lamp = HouseCell(IN.worldPos, 0).rgb * _HouseLamps; o.Emission += lamp * (o.Albedo * (0.62 + 0.25 * o.Normal.y) + edge * edge * 0.22);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
