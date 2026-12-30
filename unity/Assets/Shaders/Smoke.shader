// A soft puff that always faces the camera. The bigger it has grown, the thinner it is.
Shader "Westward/Smoke"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Drawn { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; half thin : TEXCOORD1; };
            Drawn Vert(float4 v : POSITION)
            {
                Drawn o; float size = length(GetObjectToWorldMatrix()._m00_m10_m20);
                float3 view = TransformWorldToView(GetObjectToWorldMatrix()._m03_m13_m23) + float3(v.xy * size, 0);
                o.clip = TransformWViewToHClip(view); o.uv = v.xy * 2; o.thin = saturate(size * 3) * saturate(1.15 - size / 2.4);
                return o;
            }
            half4 Frag(Drawn i) : SV_Target
            {
                half r = length(i.uv) + 0.12 * sin(i.uv.x * 5 + i.uv.y * 3) + 0.08 * sin(i.uv.y * 9);
                return half4(0.82, 0.76, 0.7, smoothstep(1, 0.1, r) * 0.42 * i.thin);
            }
            ENDHLSL
        }
    }
}
