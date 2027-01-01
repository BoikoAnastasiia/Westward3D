// The glowing line around what the mouse points at. Pass 0 paints the mask of an unseen shape, pass 1 draws the line by the mask.
Shader "Westward/Outline"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        ENDHLSL
        Pass
        {
            Name "Shape"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 v : POSITION) : SV_POSITION { return TransformObjectToHClip(v.xyz); }
            half4 Frag() : SV_Target { return half4(1, 1, 0, 1); }
            ENDHLSL
        }
        Pass
        {
            Name "Line"
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            half4 _OutlineColour;
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord, px = _ScreenParams.zw - 1; float size = max(1, _ScreenParams.y / 900);
                half2 here = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rg; half near = 0, far = 0;
                for (int k = 0; k < 16; k++)
                {
                    float2 way; sincos(k * 0.3927, way.y, way.x);
                    near = max(near, SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + way * px * size * 1.9).r);
                    far += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + way * px * size * 4.5).r + SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + way * px * size * 8).r;
                }
                half outside = 1 - here.r, edge = near * outside, glow = saturate(far / 20) * outside * 0.45;
                // What will be built is seen as a faint shape, a real thing only gets a little warmer.
                half inside = here.r * (0.05 + here.g * 0.1);
                half a = saturate(max(edge, glow) + inside);
                return half4(_OutlineColour.rgb * a, a * lerp(0.9, 0.55, here.r));
            }
            ENDHLSL
        }
    }
}
