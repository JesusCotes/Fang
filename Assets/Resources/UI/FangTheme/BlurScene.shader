Shader "Hidden/Fang/UI/BlurScene"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float4 _RadiusUV;
            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 r = _RadiusUV.xy;
                half4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv) * 4;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(r.x, 0)) * 2;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - float2(r.x, 0)) * 2;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(0, r.y)) * 2;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - float2(0, r.y)) * 2;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + r);
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - r);
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(r.x, -r.y));
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + float2(-r.x, r.y));
                return c / 16;
            }
            ENDHLSL
        }
    }
}
