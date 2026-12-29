// Polished gold: fake reflections and highlights, so it shines on Quest without reflection probes.
Shader "Branchbound/Gold"
{
    Properties
    {
        _Color ("Color", Color) = (1,0.71,0,1)
        _Shade ("Shade tint", Color) = (0.45,0.32,0.15,1)
        _Sky ("Sky", Color) = (1,0.95,0.65,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Soft fullforwardshadows
        #pragma multi_compile_instancing
        #pragma target 3.0

        fixed4 _Color, _Shade, _Sky;

        struct Input { float3 worldNormal; float3 viewDir; };

        half4 LightingSoft(SurfaceOutput s, half3 lightDir, half atten)
        {
            half ndl = saturate(dot(s.Normal, lightDir) * 0.6 + 0.4);
            return half4(s.Albedo * _LightColor0.rgb * ndl * atten, 1);
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            float3 n = normalize(IN.worldNormal);
            float3 v = normalize(IN.viewDir);   // world space, because the normal is not changed
            float3 r = reflect(-v, n);

            // Dark amber below, pale gold sky above and a bright band at the horizon.
            float3 gold = lerp(_Color.rgb * _Shade.rgb, _Color.rgb, saturate(r.y * 0.9 + 0.65));
            gold = lerp(gold, _Sky.rgb, smoothstep(0.15, 0.9, r.y) * 0.65);
            gold += float3(0.35, 0.28, 0.1) * pow(saturate(1.0 - abs(r.y - 0.08)), 14);

            // Two sharp glints and a light edge.
            float glint = pow(saturate(dot(r, normalize(float3(0.4, 0.6, 0.7)))), 24)
                        + pow(saturate(dot(r, normalize(float3(-0.7, 0.3, -0.5)))), 32) * 0.7;
            float rim = pow(1.0 - saturate(dot(n, v)), 3);

            o.Albedo = _Color.rgb * 0.15;
            o.Emission = gold * 0.85 + float3(1.0, 0.97, 0.8) * glint + float3(1.0, 0.85, 0.4) * rim * 0.45;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
