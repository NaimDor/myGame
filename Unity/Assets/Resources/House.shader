// Walls, furniture and garden. Colour is per vertex; its alpha says how it takes light: 1 matte, down to 0.5 glossy, below that it glows. The first texture coordinate is baked shade.
Shader "RaccoonRush/House"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        CGPROGRAM
        #pragma surface surf Toy fullforwardshadows vertex:vert
        #pragma target 3.0
        #include "HouseLight.cginc"
        struct Input { half4 paint; half shade; float3 worldPos; half3 worldNormal; float3 viewDir; };
        void vert (inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input, o); o.paint = half4(GammaToLinearSpace(v.color.rgb), v.color.a); o.shade = v.texcoord.x; }

        half4 LightingToy (SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half d = dot(s.Normal, lightDir), soft = saturate((d + 0.25) / 1.25);
            half spec = pow(saturate(dot(s.Normal, normalize(lightDir + viewDir))), lerp(12, 110, s.Gloss)) * s.Gloss * 0.55 * saturate(d * 4);
            half4 c; c.rgb = _LightColor0.rgb * atten * (s.Albedo * soft + spec); c.a = 1; return c;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            half a = IN.paint.a, glow = a < 0.495 ? 1 - a / 0.49 : 0, gloss = a < 0.495 ? 0 : saturate((1 - a) / 0.45); half3 n = IN.worldNormal;
            half4 cell = HouseCell(IN.worldPos, n); half open = lerp(cell.a, 1, saturate(IN.worldPos.y * 2.2 + 0.05)) * IN.shade; half3 lamp = cell.rgb * _HouseLamps;
            o.Albedo = IN.paint.rgb * open * (1 - glow * _HouseLamps); o.Gloss = gloss; o.Alpha = 1;
            half edge = 1 - saturate(dot(normalize(IN.viewDir), n)); edge = edge * edge * edge;
            lamp /= 1 + 0.55 * max(lamp.r, max(lamp.g, lamp.b));   // right beside a lamp stays coloured instead of burning out
            o.Emission = IN.paint.rgb * lamp * (0.35 + 0.65 * IN.shade) * (0.72 + 0.28 * n.y) + IN.paint.rgb * (glow * _HouseLamps * 1.25)
                + half3(0.20, 0.28, 0.55) * edge * (0.10 + 0.35 * gloss) * open + lamp * edge * gloss * 0.35;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
