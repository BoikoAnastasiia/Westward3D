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
            half _Dark;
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
                // stars
                float2 st = d.xz / (d.y + 0.35) * 90; float2 cell = floor(st); float h1 = Hash(cell); float2 off = frac(st) - 0.5 - (float2(Hash(cell + 7), Hash(cell + 19)) - 0.5) * 0.7;
                c += smoothstep(0.985, 1, h1) * smoothstep(0.14, 0.02, length(off)) * (0.5 + 0.9 * Hash(cell + 3)) * saturate(_Dark * 2 - 1) * (1 - cloud) * saturate(d.y * 6) * (0.75 + 0.25 * sin(_Time.y * 2 + h1 * 900));
                // The plain goes on behind the yard, red mesas stand at its end in two rows. Nothing is seen through.
                float2 a = normalize(d.xz); float h = d.y / max(1e-3, length(d.xz)); half3 air = Air(float3(a.x, 0.03, a.y), sun.direction); half light = 0.72 + 0.28 * saturate(dot(a, -normalize(sun.direction.xz)) * 0.5 + 0.5);
                for (int k = 0; k < 2; k++)
                {
                    float2 q = a * (k == 0 ? 5.5 : 3.6) + (k == 0 ? 11 : 31); float n = Clouds(q), top = (k == 0 ? 0.035 : 0.012) + smoothstep(0.42, 0.5, n) * 0.045 + smoothstep(0.55, 0.6, n) * (k == 0 ? 0.05 : 0.035) + Puff(a * 60) * 0.006;
                    half3 rock = lerp(half3(0.33, 0.13, 0.075), half3(0.5, 0.25, 0.15), smoothstep(0.4, 0.6, Puff(float2(h * 90 + Puff(a * 14) * 2, 3)))) * sun.color * 0.42 * light * (0.8 + 0.4 * Puff(a * 45 + 5));
                    c = lerp(c, lerp(rock, air, k == 0 ? 0.62 : 0.42), smoothstep(0.0025, -0.0025, h - top));
                }
                half3 plain = half3(0.42, 0.28, 0.17) * sun.color * 0.5; c = lerp(c, lerp(plain, air, saturate(0.55 + h * 1.2)), smoothstep(0.004, -0.004, h));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
