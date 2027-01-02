Shader "Fang/2D/Battle Magic Unlit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Tint ("Tinte", Color) = (1,1,1,1)
        _Intensity ("Intensidad", Range(0,4)) = 1
        _Saturation ("Saturación", Range(0,2)) = 1
        _Opacity ("Opacidad", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex MagicVertex
            #pragma fragment MagicFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };
            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Intensity;
                half _Saturation;
                half _Opacity;
            CBUFFER_END

            Varyings MagicVertex(Attributes input)
            {
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings output = CommonUnlitVertex(input);
                output.color = input.color * unity_SpriteColor * _Tint;
                return output;
            }

            half4 MagicFragment(Varyings input) : SV_Target
            {
                half4 pixel = CommonUnlitFragment(input, input.color);
                half luminance = dot(pixel.rgb, half3(.2126, .7152, .0722));
                pixel.rgb = max(0, lerp(luminance.xxx, pixel.rgb, _Saturation)) * _Intensity;
                pixel.a *= _Opacity;
                return pixel;
            }
            ENDHLSL
        }
    }
}
