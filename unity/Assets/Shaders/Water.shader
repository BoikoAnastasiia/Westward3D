// The stream and the spring: clear at the bank, green in the deep, the bed is seen bent through the ripples, trees and sky are mirrored.
Shader "Westward/Water"
{
    Properties { [NoScaleOffset] _Ripples ("Ripples: slope and crest", 2D) = "bump" {} _Mud ("Silt of the miners: 0 clear, 1 amber", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off Blend One Zero
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Air.hlsl"
            TEXTURE2D(_Ripples); SAMPLER(sampler_Ripples); half _Mud;
            struct Input { float4 position : POSITION; float2 uv : TEXCOORD0; float4 flow : TEXCOORD1; };
            struct Drawn { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; float4 flow : TEXCOORD2; };

            Drawn Vert(Input v) { Drawn o; o.world = TransformObjectToWorld(v.position.xyz); o.clip = TransformWorldToHClip(o.world); o.uv = v.uv; o.flow = v.flow; return o; }

            float3 Bed(float2 screen)
            {
                float raw = SampleSceneDepth(screen);
                #if !UNITY_REVERSED_Z
                    raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
                #endif
                return ComputeWorldSpacePosition(screen, raw, UNITY_MATRIX_I_VP);
            }

            /// Slope and crest of the moving water. Two copies take turns, so the picture never stretches.
            half3 Moving(float2 p, float speed, float size)
            {
                float t = _Time.y * 0.45; float a = frac(t), b = frac(t + 0.5); half mix1 = abs(a * 2 - 1);
                half3 one = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, (p - float2(a * speed / 0.45, 0)) / size + floor(t) * 0.37).xyz;
                half3 two = SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, (p - float2(b * speed / 0.45, 0)) / size + floor(t + 0.5) * 0.37 + 0.5).xyz;
                half3 m = lerp(one, two, mix1); return half3(m.xy * 2 - 1, m.z);
            }

            /// The middle runs quicker than the edges. One picture would be pulled into long stripes in a few minutes, so here too two copies take turns.
            float Silt(float2 p, float speed, float t)
            {
                const float turn = 9; float a = frac(t / turn), b = frac(t / turn + 0.5), sum = 0;
                float2 one = (p - float2((a - 0.5) * turn * speed, 0)) * float2(0.4, 0.75) + fmod(floor(t / turn), 50) * float2(3.7, 1.9), two = (p - float2((b - 0.5) * turn * speed, 0)) * float2(0.4, 0.75) + fmod(floor(t / turn + 0.5), 50) * float2(3.7, 1.9) + 11;
                return lerp(Clouds(one + Puff(one * 1.7 + 5) * 0.9), Clouds(two + Puff(two * 1.7 + 5) * 0.9), smoothstep(0, 1, abs(a * 2 - 1)));
            }

            half4 Frag(Drawn i) : SV_Target
            {
                float2 screen = GetNormalizedScreenSpaceUV(i.clip); float3 eye = _WorldSpaceCameraPos - i.world; float far = length(eye); eye /= far;
                float3 bed = Bed(screen); float deep = max(0, i.world.y - bed.y);
                float speed = i.flow.z * 0.7; float2 f = normalize(i.flow.xy);
                half3 big = Moving(i.uv * float2(0.55, 1), speed, 2.3), small = Moving(i.uv.yx * float2(1, 0.7) + 3, speed * 0.6, 0.9);
                half2 slope = (big.xy * 0.8 + small.yx * 0.5) * (0.35 + 0.65 * i.flow.z) * lerp(1, 0.35, saturate(far / 70));
                half3 n = normalize(half3((f * slope.x + float2(-f.y, f.x) * slope.y) * 0.34, 1).xzy);

                // what lies on the bed is seen through moving water
                float2 bent = screen + n.xz * float2(0.045, 0.06) * saturate(deep * 2.5) * saturate(9 / far + 0.15); float3 bed2 = Bed(bent);
                if (bed2.y > i.world.y) { bent = screen; bed2 = bed; }
                half3 under = SampleSceneColor(bent); float through = distance(bed2, i.world); deep = max(0, i.world.y - bed2.y);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world), i.world, half4(1, 1, 1, 1)); half shade = sun.shadowAttenuation * CloudShade(i.world, sun.direction);
                // light nets on the bed
                float2 c1 = bed2.xz / 1.25; float t = _Time.y;
                half net = min(SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, c1 + float2(t * 0.05, t * 0.03)).b, SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, c1 * 0.83 - float2(t * 0.04, t * 0.06) + 0.4).b);
                under *= 0.8 + pow(net, 5) * lerp(2, 2.6, _Mud) * shade * saturate(deep * 6) * exp(-deep * 1.2) * saturate(sun.color.r);
                // The miners wash their gold higher up: clouds of ochre silt are carried by the current, grains of gold lie on the bed.
                half silt = _Mud * smoothstep(0.36, 0.86, Silt(i.uv, speed * 0.55, t)) * (0.35 + 0.65 * saturate(deep * 3));
                float2 grain = bed2.xz * 9, cell = floor(grain); half fleck = step(0.93, Hash(cell + 0.7)) * smoothstep(0.34, 0.1, length(frac(grain) - 0.5 - (Hash(cell) - 0.5) * 0.5)) * pow(0.5 + 0.5 * sin(t * (1 + 2 * Hash(cell + 3)) + Hash(cell + 9) * 40 + eye.x * 30), 6);
                under += _Mud * fleck * half3(2.6, 1.7, 0.45) * (0.25 + shade) * saturate(sun.color.r) * saturate(1 - far / 60);
                half3 left = exp(-through * lerp(half3(1.5, 0.7, 1.0), half3(0.9, 1.7, 3.6) + silt * 4.5, _Mud)), body = lerp(half3(0.045, 0.115, 0.095), lerp(half3(0.15, 0.09, 0.035), half3(0.42, 0.27, 0.13), silt), _Mud) * (sun.color * 0.55 * (0.35 + 0.65 * shade) + SampleSH(half3(0, 1, 0)) * 0.8);
                half3 c = under * left + body * (1 - left);

                // the mirror: a ray goes over the screen until it meets a tree or a bank, otherwise the sky
                half3 flat1 = normalize(half3(n.x * 0.45, 1, n.z * 0.45)); float3 back = reflect(-eye, flat1); back.y = abs(back.y); half3 mirror = Air(back, sun.direction); float step1 = 0.5; float3 p = i.world;
                for (int k = 0; k < 14; k++)
                {
                    p += back * step1; step1 *= 1.28; float4 q = TransformWorldToHClip(p); float2 s = q.xy / q.w * 0.5 + 0.5;
                    #if UNITY_UV_STARTS_AT_TOP
                        s.y = 1 - s.y;
                    #endif
                    if (any(s < 0.002) || any(s > 0.998)) break;
                    float there = LinearEyeDepth(SampleSceneDepth(s), _ZBufferParams), gap = q.w - there;
                    if (gap > 0 && gap < step1 * 2.2) { half2 edge = saturate((0.5 - abs(s - 0.5)) * 12); mirror = lerp(mirror, SampleSceneColor(s), edge.x * edge.y); break; }
                }
                half facing = saturate(dot(n, eye)); half fresnel = 0.05 + 0.95 * pow(1 - facing, 4);
                c = lerp(c, mirror, saturate(fresnel));
                // sparks of the sun
                half3 half1 = normalize(sun.direction + eye); half3 sharp = normalize(half3(n.x * 1.5, 1, n.z * 1.5));
                c += sun.color * pow(saturate(dot(sharp, half1)), 260) * 3.5 * lerp(1, 1.5, _Mud) * shade;
                // foam by the bank, around stones and a few streaks on the quick water
                half lace = big.z * 0.55 + small.z * 0.45, shore = 1 - smoothstep(0.02, 0.16, i.world.y - bed.y);
                half foam = saturate(shore * smoothstep(0.7, 0.95, lace + shore * 0.1) * (0.25 + 0.75 * i.flow.z) * 0.6 + smoothstep(0.84, 0.97, lace) * i.flow.z * 0.22);
                c = lerp(c, lerp(half3(0.86, 0.9, 0.86), half3(0.78, 0.66, 0.48), _Mud) * (sun.color * 0.45 * shade + SampleSH(half3(0, 1, 0)) * 0.8), foam);
                c = Haze(c + c * 2 * Lamp(i.world, n), i.world, sun.direction);
                return half4(lerp(SampleSceneColor(screen), c, smoothstep(0, 0.035, i.world.y - bed.y)), 1);
            }
            ENDHLSL
        }
    }
}
