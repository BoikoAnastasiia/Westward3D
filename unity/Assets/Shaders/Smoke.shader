// A soft puff that always faces the camera. The bigger it has grown, the thinner it is.
Shader "Westward/Smoke"
{
    Properties { _Tone ("Colour, how thick", Color) = (0.82, 0.76, 0.7, 0.42) _Ragged ("Curls", Range(0, 1)) = 0 }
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
            CBUFFER_START(UnityPerMaterial)
                half4 _Tone; half _Ragged;
            CBUFFER_END
            struct Drawn { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; half thin : TEXCOORD1; float2 own : TEXCOORD2; };
            float Rnd(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5); }
            float Puffy(float2 p) { float2 c = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Rnd(c), Rnd(c + float2(1, 0)), f.x), lerp(Rnd(c + float2(0, 1)), Rnd(c + 1), f.x), f.y); }
            Drawn Vert(float4 v : POSITION)
            {
                Drawn o; float size = length(GetObjectToWorldMatrix()._m00_m10_m20);
                float3 view = TransformWorldToView(GetObjectToWorldMatrix()._m03_m13_m23) + float3(v.xy * size, 0);
                o.clip = TransformWViewToHClip(view); o.uv = v.xy * 2; float3 mid = GetObjectToWorldMatrix()._m03_m13_m23; o.own = float2(mid.x + mid.z * 0.7, size * 0.9); o.thin = saturate(size * 3) * saturate(1.15 - size / lerp(2.4, 7.5, _Ragged));
                return o;
            }
            half4 Frag(Drawn i) : SV_Target
            {
                half r = length(i.uv) + 0.12 * sin(i.uv.x * 5 + i.uv.y * 3) + 0.08 * sin(i.uv.y * 9);
                if (_Ragged > 0.01)
                {
                    // Coal smoke rolls in curls: dark in the middle, a little lighter on the upper side.
                    float2 q = i.uv * 2.1 + i.own; float a = Puffy(q), b = Puffy(q * 2.3 + 4), curl = a * 0.65 + b * 0.35; r = length(i.uv) + (0.5 - curl) * 0.95;
                    return half4(_Tone.rgb * (0.55 + curl * 0.9 + i.uv.y * 0.3), smoothstep(0.95, 0.35, r) * _Tone.a * i.thin);
                }
                return half4(_Tone.rgb, smoothstep(1, 0.1, r) * _Tone.a * i.thin);
            }
            ENDHLSL
        }
    }
}
