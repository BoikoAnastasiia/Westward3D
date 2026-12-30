// Everything in the yard: a painted detail texture over the vertex colour, soft light and coloured shadows.
Shader "Westward/Painted"
{
    Properties
    {
        [NoScaleOffset] _Detail ("Detail", 2D) = "gray" {}
        _Tile ("Metres in one tile", Vector) = (2, 2, 0, 0)
        _Strength ("Detail strength", Range(0, 1.5)) = 0.8
        _Mortar ("Mortar colour", Color) = (0.7, 0.62, 0.52, 1)
        _Wrap ("Soft light", Range(0, 1)) = 0.2
        _Shine ("Shine", Range(0, 1)) = 0
        _Glow ("Glow", Range(0, 3)) = 0
        _Sway ("Wind", Range(0, 1)) = 0
        _Foot ("Earthy foot", Range(0, 1)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _Surface ("Surface", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #pragma target 3.5
        #pragma shader_feature_local _ _SURFACE_GROUND _SURFACE_WATER
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

        TEXTURE2D(_Detail); SAMPLER(sampler_Detail);
        CBUFFER_START(UnityPerMaterial)
            float4 _Tile; half4 _Mortar; float _Strength, _Wrap, _Shine, _Glow, _Sway, _Foot, _Cull, _Surface;
        CBUFFER_END

        struct Input
        {
            float4 position : POSITION; float3 normal : NORMAL; half4 color : COLOR;
            float2 uv : TEXCOORD0; float4 land : TEXCOORD1;
        };
        struct Drawn
        {
            float4 clip : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float2 uv : TEXCOORD2;
            half4 color : COLOR; float4 land : TEXCOORD3; half fog : TEXCOORD4;
        };

        float3 Wind(float3 p, half bend)
        {
            float t = _Time.y;
            float gust = sin(p.x * 0.35 + p.z * 0.22 + t * 1.3) + 0.5 * sin(p.x * 1.7 - p.z * 1.1 + t * 2.9);
            return p + float3(0.09, 0, 0.05) * gust * bend * _Sway;
        }

        Drawn Vert(Input v)
        {
            Drawn o;
            o.world = Wind(TransformObjectToWorld(v.position.xyz), v.color.a);
            o.clip = TransformWorldToHClip(o.world);
            o.normal = TransformObjectToWorldNormal(v.normal);
            o.uv = v.uv; o.color = v.color; o.land = v.land;
            o.fog = ComputeFogFactor(o.clip.z);
            return o;
        }

        half4 Tex(float2 uv) { return SAMPLE_TEXTURE2D(_Detail, sampler_Detail, uv); }
        half3 S(half r, half g, half b) { return pow(half3(r, g, b) / 255, 2.2); }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog

            half4 Frag(Drawn i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 n = SafeNormalize(i.normal);
                if (!front && _Surface > 0.5) n = -n;
                half3 paint; half shine = _Shine; half ruts = 1;
                #if defined(_SURFACE_GROUND)
                    // land: distance to a path, to the stream, to the edge of the yard, thickness of the grass
                    half big = Tex(i.world.xz / 23).r, mid = Tex(i.world.zx / 8.3).r, fine = Tex(i.world.xz / 3.1).r;
                    float edge = (big - 0.5) * 3.4 + (mid - 0.5) * 3 + (fine - 0.5) * 1.6;
                    half path = 1 - smoothstep(-0.35, 0.75, abs(i.land.x) - 1.15 + edge * 0.45);
                    half dirt = max(path, 1 - smoothstep(-0.9, 1.1, i.land.z + edge));
                    half green = saturate(smoothstep(0.32, 0.62, i.land.w + edge * 0.16)) * (1 - dirt);
                    half3 bare = lerp(S(176, 138, 98), S(202, 166, 122), big * 0.6 + mid * 0.4);
                    bare = lerp(bare, S(208, 170, 124), dirt * 0.6);
                    half3 grass = lerp(S(134, 128, 72), S(98, 110, 58), smoothstep(0.35, 0.65, mid));
                    grass = lerp(grass, S(170, 146, 86), smoothstep(0.52, 0.75, big));
                    paint = lerp(bare, grass, green * 0.88);
                    paint *= lerp(1, 0.55 + fine * 0.9, 0.55) * lerp(1, 0.75 + mid * 0.5, 0.6);
                    // two wheel ruts along the path
                    float rut = abs(abs(i.land.x) - 0.62 + (mid - 0.5) * 0.25);
                    paint *= 1 - 0.3 * path * smoothstep(-1.5, 2.5, i.land.z) * (1 - smoothstep(0.1, 0.3, rut)) * smoothstep(0.3, 0.55, fine + 0.12);
                    half bank = 1 - smoothstep(2.5, 4.3, i.land.y + edge * 0.35), wet = 1 - smoothstep(2.1, 2.9, i.land.y + edge * 0.12);
                    paint = lerp(paint, S(158, 108, 80) * (0.7 + fine * 0.6), bank * 0.85);
                    paint = lerp(paint, S(96, 62, 46) * (0.8 + fine * 0.4), wet);
                #elif defined(_SURFACE_WATER)
                    float2 flow = float2(i.uv.x - _Time.y * 0.55, i.uv.y);
                    half a = Tex(flow * float2(0.16, 0.42)).r, b = Tex(flow * float2(0.31, 0.7) + float2(_Time.y * 0.05, 0.37)).r;
                    half side = abs(i.color.a * 2 - 1);
                    paint = lerp(S(34, 104, 116), S(104, 164, 150), smoothstep(0.25, 0.95, side + (a - 0.5) * 0.5));
                    half ripple = smoothstep(0.58, 0.72, a * 0.55 + b * 0.5);
                    paint = lerp(paint, S(176, 214, 204), ripple * 0.55);
                    paint = lerp(paint, S(226, 236, 222), smoothstep(0.78, 0.98, side + (b - 0.5) * 0.7 + (a - 0.5) * 0.4) * 0.5);
                    n = normalize(half3((a - 0.5) * 0.7, 1, (b - 0.5) * 0.7));
                #else
                    half4 d = Tex(i.uv / _Tile.xy);
                    half patch = Tex(i.world.xz / 7 + i.world.y / 9).r;
                    paint = lerp(i.color.rgb, _Mortar.rgb, d.g);
                    paint *= lerp(1, d.r * 2, _Strength);
                    paint *= lerp(half3(0.93, 0.95, 1.02), half3(1.07, 1.03, 0.95), patch);
                    // Things grow out of the ground: a little darker and earthier at the foot.
                    half foot = 1 - smoothstep(0, 0.7, i.world.y);
                    if (_Glow < 0.01) paint *= lerp(half3(1, 1, 1), half3(0.74, 0.66, 0.58), foot * 0.7 * _Foot);
                #endif

                half ao = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.clip));
                    ao = f.indirectAmbientOcclusion;
                #endif
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world), i.world, half4(1, 1, 1, 1));
                half lit = saturate(dot(n, sun.direction) * (1 - _Wrap) + _Wrap) * sun.shadowAttenuation;
                half3 c = paint * (sun.color * lit * lerp(1, ao, 0.35) + SampleSH(n) * ao);
                half3 eye = normalize(GetWorldSpaceViewDir(i.world));
                half spark = pow(saturate(dot(n, normalize(sun.direction + eye))), 60);
                c += sun.color * spark * shine * sun.shadowAttenuation;
                c += paint * _Glow;
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Shadow"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertShadow
            #pragma fragment FragNone
            float3 _LightDirection;
            float4 VertShadow(Input v) : SV_POSITION
            {
                float3 p = Wind(TransformObjectToWorld(v.position.xyz), v.color.a);
                float4 c = TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(v.normal), _LightDirection));
                #if UNITY_REVERSED_Z
                    c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return c;
            }
            half4 FragNone() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth
            half4 FragDepth(Drawn i) : SV_Target { return i.clip.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragNormal
            half4 FragNormal(Drawn i) : SV_Target { return half4(PackNormalWSToTexture(SafeNormalize(i.normal)), 0); }
            ENDHLSL
        }
    }
}
