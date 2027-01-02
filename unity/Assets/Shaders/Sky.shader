// The sky behind the yard: a soft gradient, a glow around the sun, slow clouds and two painted strips, far mountains and near hills.
Shader "Westward/Sky"
{
    Properties
    {
        [NoScaleOffset] _Far ("Mountains, half a circle", 2D) = "black" {}
        [NoScaleOffset] _Hills ("Hills, half a circle", 2D) = "black" {}
    }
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
            half _Dark; TEXTURE2D(_Far); SAMPLER(sampler_Far); TEXTURE2D(_Hills); SAMPLER(sampler_Hills);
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
                // The land behind: painted mountains with red mesas, painted hills before them, a plain under all. Each strip is half a circle and is mirrored behind the back. The higher the eye, the lower the hills.
                float h = d.y / max(1e-3, length(d.xz)), turn = atan2(d.x, d.z) / PI; half3 air = Air(float3(normalize(d.xz), 0.03).xzy, sun.direction), day = sun.color * 0.36 + _SkyLow.rgb * 0.3;
                float2 dx = ddx(d.xz), dy = ddy(d.xz); float one = length(d.xz); float2 side = float2(d.z, -d.x) / max(1e-3, one * one) / PI; float2 gx = float2(-dot(dx, side), ddx(h) / 0.2), gy = float2(-dot(dy, side), ddy(h) / 0.2); // without a seam behind the back
                half4 far = SAMPLE_TEXTURE2D_GRAD(_Far, sampler_Far, float2(0.5 - turn, clamp((h + 0.012) / 0.2, 0.004, 0.996)), gx, gy); far.a *= step(h, 0.185);
                half haze = lerp(0.34, 0.1, saturate(h * 9)); c = lerp(c, lerp(far.rgb * day, air, haze + 0.12), far.a);
                float sink = 0.018 + _WorldSpaceCameraPos.y * 0.0012; half4 hill = SAMPLE_TEXTURE2D_GRAD(_Hills, sampler_Hills, float2((0.5 - turn) * 2 + 0.3, clamp((h + sink + 0.03) / 0.1, 0.02, 0.996)), gx * 2, gy * 2);
                c = lerp(c, lerp(hill.rgb * day, air, 0.3), hill.a * step(h, 0.1 - sink - 0.03));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
