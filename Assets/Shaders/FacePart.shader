Shader "RockBottom/FacePart"
{
    // One facial feature (eye, brow, mouth) projected onto the head patch. The patch UV is a planar projection in "cell" units
    // (one atlas cell = 1 x 1). _Off / _Scale / _Rot move, resize and rotate the feature around _Pivot; _Win is the part of the
    // cell that the atlas stores for this feature (x0, yTop, w, h as cell fractions).
    Properties
    {
        _BaseMap ("Atlas", 2D) = "white" {}
        _Grid ("Atlas columns, rows", Vector) = (6, 4, 0, 0)
        _Cell ("Atlas cell (col, row)", Vector) = (0, 0, 0, 0)
        _Win ("Window x0, yTop, w, h", Vector) = (0, 0.05, 0.5625, 0.65)
        _Pivot ("Pivot (cell uv)", Vector) = (0.3, 0.56, 0, 0)
        _Off ("Offset (cell units)", Vector) = (0, 0, 0, 0)
        _Scale ("Scale", Float) = 1
        _Rot ("Rotation (radians)", Float) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Grid, _Cell, _Win, _Pivot, _Off, _Tint;
                float _Scale, _Rot;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 q = i.uv - _Pivot.xy - _Off.xy;
                float s = sin(_Rot), c = cos(_Rot);
                q = float2(c * q.x + s * q.y, -s * q.x + c * q.y); // rotate by -_Rot
                q /= max(_Scale, 0.01);
                float2 a = _Pivot.xy + q;                           // point in art space (cell uv)
                float2 t = float2((a.x - _Win.x) / _Win.z, (a.y - (1.0 - _Win.y - _Win.w)) / _Win.w);
                float inside = step(0.0, t.x) * step(t.x, 1.0) * step(0.0, t.y) * step(t.y, 1.0);
                float2 auv = float2((_Cell.x + t.x) / _Grid.x, 1.0 - (_Cell.y + 1.0 - t.y) / _Grid.y);
                half4 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, auv) * _Tint;
                col.a *= inside;
                return col;
            }
            ENDHLSL
        }
    }
}
