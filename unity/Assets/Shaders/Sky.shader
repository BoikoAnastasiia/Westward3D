// The sky behind the yard: a soft gradient, a glow around the sun and slow clouds.
Shader "Westward/Sky"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Air.hlsl"
            struct Drawn { float4 clip : SV_POSITION; float3 way : TEXCOORD0; };
            Drawn Vert(float4 v : POSITION) { Drawn o; o.clip = TransformObjectToHClip(v.xyz); o.way = v.xyz; return o; }
            half4 Frag(Drawn i) : SV_Target
            {
                float3 d = normalize(i.way); Light sun = GetMainLight();
                half3 c = Air(float3(d.x, max(d.y, 0), d.z), sun.direction);
                float2 p = d.xz / (max(d.y, 0) + 0.16) * 1.15 + _Time.y * float2(0.006, 0.0025);
                float thick = Clouds(p), over = Clouds(p + sun.direction.xz * 0.16);
                half cloud = smoothstep(0.47, 0.72, thick) * smoothstep(0.01, 0.2, d.y);
                half3 white = lerp(_SkyLow.rgb * 0.82, sun.color * 0.72, saturate(0.55 + (thick - over) * 3.4));
                c = lerp(c, white, cloud * 0.85);
                float near = saturate(dot(d, sun.direction));
                c += sun.color * (pow(near, 900) * 5 + pow(near, 24) * 0.12) * (1 - cloud * 0.7);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
