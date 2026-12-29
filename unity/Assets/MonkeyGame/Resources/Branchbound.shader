// Small stylised lit shader (built-in render pipeline). Surface shaders handle stereo instancing and shadows.
Shader "Branchbound/Toon"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Glow ("Glow", Range(0,2)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Soft fullforwardshadows
        #pragma multi_compile_instancing
        #pragma target 3.0

        fixed4 _Color;
        half _Glow;

        struct Input { float3 worldPos; float3 worldNormal; };

        half4 LightingSoft(SurfaceOutput s, half3 lightDir, half atten)
        {
            half ndl = saturate(dot(s.Normal, lightDir) * 0.6 + 0.4);
            return half4(s.Albedo * _LightColor0.rgb * ndl * atten, 1);
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            // Cheap painted look: large soft blotches plus lighter upward faces.
            float n = sin(IN.worldPos.x * 1.7) * sin(IN.worldPos.z * 1.3) * sin(IN.worldPos.y * 2.1);
            float top = saturate(IN.worldNormal.y) * 0.08;
            o.Albedo = _Color.rgb * (0.96 + n * 0.07 + top);
            o.Emission = _Color.rgb * _Glow;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
