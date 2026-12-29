// Floors and grass: a texture every four metres (alpha is shine), soft baked shadows and lamp light.
Shader "RaccoonRush/Floor"
{
    Properties { _MainTex ("Texture (alpha is shine)", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        CGPROGRAM
        #pragma surface surf Toy fullforwardshadows
        #pragma target 3.0
        #include "HouseLight.cginc"
        sampler2D _MainTex; struct Input { float3 worldPos; float3 viewDir; };

        half4 LightingToy (SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half spec = pow(saturate(dot(s.Normal, normalize(lightDir + viewDir))), 40) * s.Gloss * 0.22; half4 c; c.rgb = _LightColor0.rgb * atten * (s.Albedo * saturate(dot(s.Normal, lightDir)) + spec); c.a = 1; return c;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            half4 t = tex2D(_MainTex, IN.worldPos.xz * 0.25), cell = HouseCell(IN.worldPos, 0); half3 lamp = cell.rgb * _HouseLamps; half edge = 1 - saturate(normalize(IN.viewDir).y);
            o.Albedo = t.rgb * cell.a; o.Gloss = t.a * cell.a; o.Alpha = 1; o.Emission = lamp * lerp(cell.a, 1, 0.45) * (t.rgb + t.a * edge * 0.30);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
