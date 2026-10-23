// Edge detection: Roberts-Cross on depth + normal discontinuity.
// Driven by globals set from PS1LookController.
// Runs as a FullScreenPassRendererFeature at BeforeRenderingPostProcessing so edges get
// bloom and PS1-post treatment naturally.
Shader "RockBottom/EdgeDetection"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "EdgeDetection"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            float _PS1_On;
            float _PS1_PixelHeight;
            float _Edge_On;
            float _Edge_DepthThreshold;
            float _Edge_NormalThreshold;
            float _Edge_Thickness;
            float _Edge_Fade;          // lines fade out towards this distance (metres)
            float4 _Edge_Color;

            float GetDepth(float2 uv)
            {
                return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, i.texcoord);
                if (_Edge_On < 0.5) return col;

                float2 uv = i.texcoord;
                // Thickness is in pixels of the PS1 pass's virtual low resolution, so lines survive the downscale without shimmering.
                float2 res = (_PS1_On > 0.5 && _PS1_PixelHeight > 0.5)
                    ? float2(_PS1_PixelHeight * _ScreenParams.x / _ScreenParams.y, _PS1_PixelHeight)
                    : _ScreenParams.xy;
                float2 ts = _Edge_Thickness / res;

                // Roberts Cross on depth — thin, clean lines.
                float d00 = GetDepth(uv + float2(-ts.x, -ts.y));
                float d11 = GetDepth(uv + float2( ts.x,  ts.y));
                float d01 = GetDepth(uv + float2(-ts.x,  ts.y));
                float d10 = GetDepth(uv + float2( ts.x, -ts.y));

                float centerRaw = SampleSceneDepth(uv);
                float centerDepth = max(LinearEyeDepth(centerRaw, _ZBufferParams), 0.001);
                float depthEdge = (abs(d00 - d11) + abs(d01 - d10)) / centerDepth;

                // Normal discontinuity (the main source of clean lines)
                float3 n00 = SampleSceneNormals(uv + float2(-ts.x, -ts.y));
                float3 n11 = SampleSceneNormals(uv + float2( ts.x,  ts.y));
                float3 n01 = SampleSceneNormals(uv + float2(-ts.x,  ts.y));
                float3 n10 = SampleSceneNormals(uv + float2( ts.x, -ts.y));
                float normalEdge = length(n00 - n11) + length(n01 - n10);

                // Surfaces seen at a grazing angle (far floors) have big depth steps between neighbouring pixels
                // without being edges: raise the depth threshold the flatter the view angle is.
                float3 wp = ComputeWorldSpacePosition(uv, centerRaw, UNITY_MATRIX_I_VP);
                float3 vdir = normalize(_WorldSpaceCameraPos - wp);
                float facing = saturate(abs(dot(SampleSceneNormals(uv), vdir)));
                float depthThr = _Edge_DepthThreshold * (1.0 + 10.0 * (1.0 - facing) * (1.0 - facing));

                float edge = saturate(step(depthThr, depthEdge) + step(_Edge_NormalThreshold, normalEdge));
                edge *= 1.0 - smoothstep(0.5 * _Edge_Fade, _Edge_Fade, centerDepth);

                col.rgb = lerp(col.rgb, _Edge_Color.rgb, edge * _Edge_Color.a);
                return col;
            }
            ENDHLSL
        }
    }
}
