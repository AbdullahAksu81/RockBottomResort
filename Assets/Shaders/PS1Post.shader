// Full-screen PS1 + Lethal Company look: virtual low resolution, colour quantisation with
// Bayer dither, light posterisation, barrel distortion (visor), depth fog, grain, vignette, tint.
// Driven by globals set from PS1LookController (all 0 / _PS1_On = 0 means the pass is a plain copy).
Shader "RockBottom/PS1Post"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "PS1Post"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            // ── Existing uniforms ──
            float _PS1_On;
            float _PS1_Smooth;        // 0 = hard pixels, 1 = bilinear upscale (Lethal Company)
            float _PS1_PixelHeight;   // virtual vertical resolution, 0 = native
            float _PS1_Levels;        // colour levels per channel, 0/1 = no quantisation
            float _PS1_Dither;        // Bayer dither strength
            float _PS1_Grain;
            float _PS1_Vignette;
            float _PS1_Saturation;
            float4 _PS1_Tint;

            // ── Lethal Company enhancements ──
            float _PS1_Barrel;        // barrel distortion strength (visor effect)
            float _PS1_Exposure;      // brightness multiplier before the light posterisation (0 = 1)
            float _PS1_Visor;         // black helmet bars at the top and bottom (0 = off)
            float _PS1_LightLevels;   // luminance posterisation steps (0 = off)
            float _PS1_FogDensity;    // exponential depth-fog density (0 = off)
            float4 _PS1_FogColor;     // depth-fog colour

            static const float bayer4[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            // Integer (PCG) hash: no directional structure, so the animated grain cannot crawl diagonally.
            float Hash3(uint3 v)
            {
                v = v * 1664525u + 1013904223u;
                v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
                v ^= v >> 16u;
                v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
                return (v.x & 0xFFFFu) / 65535.0;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 uv  = i.texcoord;
                if (_PS1_On < 0.5)
                    return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_PointClamp, uv, 0);

                // ── 0. Helmet frame: black bars top and bottom, thickest in the middle ──
                [branch] if (_PS1_Visor > 0.001)
                {
                    float2 p = uv * 2.0 - 1.0;
                    float thick = _PS1_Visor * (0.55 + 0.45 * (1.0 - p.x * p.x)) * 2.0;
                    if (abs(p.y) > 1.0 - thick) return float4(0, 0, 0, 1);
                }

                // ── 1. Barrel Distortion (visor) ──
                [branch] if (_PS1_Barrel > 0.001)
                {
                    float2 dc = uv - 0.5;
                    float r2 = dot(dc, dc);
                    // Divide by the corner factor so the distorted image still fills the screen (no black side bars);
                    // the black top/bottom bars come from the visor mask above.
                    uv = 0.5 + dc * (1.0 + _PS1_Barrel * r2) / (1.0 + 0.5 * _PS1_Barrel);
                }

                // ── 2. Low-resolution grid ──
                float2 grid = _ScreenParams.xy;
                if (_PS1_PixelHeight > 0.5)
                    grid = float2(_PS1_PixelHeight * _ScreenParams.x / _ScreenParams.y, _PS1_PixelHeight);

                float2 cell = floor(uv * grid);
                float2 suv  = (cell + 0.5) / grid;
                float3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, suv, 0).rgb;

                // ── 3. Bilinear upscale (smooth) ──
                if (_PS1_Smooth > 0.01 && _PS1_PixelHeight > 0.5)
                {
                    // Emulate rendering at the low resolution and bilinear-upscaling it:
                    // blend the 4 nearest low-res texels.
                    float2 q  = uv * grid - 0.5;
                    float2 i0 = floor(q);
                    float2 f  = q - i0;
                    float3 a  = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, (i0 + 0.5)                / grid, 0).rgb;
                    float3 b  = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, (i0 + float2(1.5, 0.5))  / grid, 0).rgb;
                    float3 d2 = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, (i0 + float2(0.5, 1.5))  / grid, 0).rgb;
                    float3 e  = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, (i0 + 1.5)               / grid, 0).rgb;
                    c = lerp(c, lerp(lerp(a, b, f.x), lerp(d2, e, f.x), f.y), _PS1_Smooth);
                }

                // ── 4. Saturation + Tint ──
                float luma = dot(c, float3(0.299, 0.587, 0.114));
                c = lerp(luma.xxx, c, _PS1_Saturation) * _PS1_Tint.rgb;

                // ── 5. Grain ──
                float gn = Hash3(uint3(asuint(int(cell.x)), asuint(int(cell.y)), uint(_Time.y * 12.0))) - 0.5;
                c *= 1.0 + gn * _PS1_Grain * 4.0;   // multiplicative: noise stays in the dark instead of washing it out

                // ── 6. Light Posterisation (hard bands of light, hue preserved) ──
                //    Quantised in sqrt space so dark bands stay readable; exposure lifts the lit areas first.
                c *= (_PS1_Exposure > 0.01 ? _PS1_Exposure : 1.0);
                [branch] if (_PS1_LightLevels > 1.5)
                {
                    float lum   = max(dot(c, float3(0.299, 0.587, 0.114)), 1e-5);
                    float steps = _PS1_LightLevels - 1.0;
                    float q     = floor(sqrt(lum) * steps + 0.5) / steps;
                    c *= (q * q) / lum;
                }

                // ── 7. Colour Quantisation with Bayer dither ──
                if (_PS1_Levels > 1.5)
                {
                    int2 ic = int2(cell);
                    float t = bayer4[(ic.x & 3) + (ic.y & 3) * 4] / 16.0 - 0.5;
                    float l = _PS1_Levels - 1.0;
                    c = floor(saturate(c) * l + t * _PS1_Dither + 0.5) / l;
                }

                // ── 8. Depth Fog ──
                //    Exponential distance fog. Combined with low-res + posterisation this
                //    recreates the thick corridor haze of Lethal Company.
                [branch] if (_PS1_FogDensity > 0.001)
                {
                    float depth     = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                    float fogFactor = 1.0 - exp(-depth * _PS1_FogDensity);
                    c = lerp(c, _PS1_FogColor.rgb, saturate(fogFactor));
                }

                // ── 9. Vignette ──
                float2 d = uv - 0.5;
                c *= 1.0 - _PS1_Vignette * saturate(dot(d, d) * 2.2);

                return float4(saturate(c), 1.0);
            }
            ENDHLSL
        }
    }
}
