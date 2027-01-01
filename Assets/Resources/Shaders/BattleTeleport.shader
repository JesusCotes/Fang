Shader "Fang/Battle Teleport"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [PerRendererData] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [PerRendererData] _Flip ("Flip", Vector) = (1,1,1,1)
        _Amount ("Dissolve", Range(0,1)) = 0
        _Edge ("Edge", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment TeleportFragment
            #include "UnitySprites.cginc"
            float4 _MainTex_TexelSize;
            float _Amount;
            fixed4 _Edge;
            fixed4 TeleportFragment(v2f input) : SV_Target
            {
                float2 cell = floor(input.texcoord * _MainTex_TexelSize.zw);
                float noise = frac(52.982 * frac(dot(cell, float2(.06711, .005837))));
                clip(noise - _Amount);
                fixed4 c = SampleSpriteTexture(input.texcoord) * input.color;
                c.rgb = lerp(c.rgb, _Edge.rgb, saturate(1 - (noise - _Amount) * 5) * saturate(_Amount * 8));
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
