Shader "UI/EnchantedCardShimmer"
{
    Properties
    {
        [PerRendererData] _MainTex ("Card Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _SpriteUVRect ("Sprite UV", Vector) = (0,0,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile __ UNITY_UI_CLIP_RECT
            #pragma multi_compile __ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 localPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            sampler2D _MainTex;
            fixed4 _Color, _TextureSampleAdd;
            float4 _SpriteUVRect, _ClipRect;
            float _EnchantedCardSweepPhase;
            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.localPosition = input.vertex;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.color = input.color * _Color;
                output.uv = input.uv;
                return output;
            }
            float glintHash(float2 cell)
            {
                return frac(sin(dot(cell, float2(127.1,311.7))) * 43758.5453);
            }
            float glintNoise(float2 position)
            {
                float2 cell = floor(position);
                float2 blend = frac(position);
                blend = blend * blend * (3.0 - 2.0 * blend);
                return lerp(lerp(glintHash(cell), glintHash(cell + float2(1,0)), blend.x),
                    lerp(glintHash(cell + float2(0,1)), glintHash(cell + float2(1,1)), blend.x), blend.y);
            }
            // 用多尺度噪声扭曲、截断细纹，避免两层叠成规则的菱形格子。
            float glintPattern(float2 position)
            {
                float2 pixel = floor(frac(position) * 48.0) / 48.0;
                float coarse = glintNoise(pixel * float2(5,4));
                float warp = glintNoise(pixel * float2(3,6) + 17.6);
                float breaks = glintNoise(pixel * float2(9,11) + 7.4);
                float grain = glintHash(floor(pixel * 32.0));
                float coordinate = pixel.x * 3.1 + pixel.y * 0.6 + (coarse - 0.5) * 1.5 + (warp - 0.5) * 0.45;
                float stripe = pow(saturate(0.5 + 0.5 * cos(coordinate * 6.2831853)), 4.0 + grain * 3.0);
                float fragments = smoothstep(0.22,0.72,breaks);
                float patches = smoothstep(0.54,0.84,coarse) * 0.23;
                return saturate(stripe * (0.25 + fragments * 0.75) * (0.45 + warp * 0.55) + patches);
            }
            fixed4 frag(v2f input) : SV_Target
            {
                float2 atlasUV = lerp(_SpriteUVRect.xy, _SpriteUVRect.zw, input.uv);
                fixed4 card = tex2D(_MainTex, atlasUV) + _TextureSampleAdd;
                float2 surface = input.uv * float2(1.0, 1.4);
                float2 layerUV1 = float2(dot(surface, float2(0.82,-0.57)), dot(surface, float2(0.57,0.82)));
                float2 layerUV2 = float2(dot(surface, float2(0.72,0.69)), dot(surface, float2(-0.69,0.72)));
                layerUV1.x -= _EnchantedCardSweepPhase * 2.0;
                layerUV2.x += _EnchantedCardSweepPhase * 3.0;
                layerUV2.y += 0.31;
                float first = glintPattern(layerUV1);
                float second = glintPattern(layerUV2);
                float crossing = first * second;
                float light = saturate(max(first, second) * 0.65 + crossing);
                fixed4 result;
                result.rgb = card.rgb * lerp(fixed3(0.46,0.12,0.86), fixed3(0.84,0.48,1.0), light) * input.color.rgb;
                result.a = card.a * input.color.a * min(0.8, 0.17 + first * 0.35 + second * 0.32 + crossing * 0.15);
                #ifdef UNITY_UI_CLIP_RECT
                result.a *= UnityGet2DClipping(input.localPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(result.a - 0.001);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
