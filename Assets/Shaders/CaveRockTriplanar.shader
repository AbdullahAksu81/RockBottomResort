// Cave rock: world-space triplanar painted rock (vertical flow streaks on the sides) with a dust + moss layer on up-facing surfaces.
// No UVs needed, so every rock model shares the same two textures at full resolution.
Shader "RockBottom/CaveRockTriplanar"
{
    Properties
    {
        [MainTexture] _MainTex ("Rock (side) texture", 2D) = "white" {}
        _TopTex ("Top layer texture (dust + moss)", 2D) = "white" {}
        _MainTex2 ("Rock (side) texture, variant B", 2D) = "white" {}
        _TopTex2 ("Top layer texture, variant B", 2D) = "white" {}
        [Normal] _NormalMain ("Rock normal map", 2D) = "bump" {}
        [Normal] _NormalMain2 ("Rock normal map, variant B", 2D) = "bump" {}
        [Normal] _NormalTop ("Top normal map", 2D) = "bump" {}
        [Normal] _NormalTop2 ("Top normal map, variant B", 2D) = "bump" {}
        _NormalStrength ("Normal strength (0 = off)", Range(0, 3)) = 0
        _Contrast ("Albedo contrast", Range(0, 1.5)) = 1
        _Pivot ("Contrast pivot", Range(0, 1)) = 0.3
        _CeilTex ("Ceiling texture", 2D) = "black" {}
        [Normal] _CeilNormal ("Ceiling normal map", 2D) = "bump" {}
        _CeilEnabled ("Ceiling layer (0/1)", Range(0, 1)) = 0
        _CeilStart ("Ceiling coverage (normal.y below this)", Range(-1, 1)) = -0.3
        _CeilSoft ("Ceiling edge softness", Range(0.01, 1)) = 0.5
        _JunctionDark ("Darken where layers blend (AO-like)", Range(0, 1)) = 0
        _HeightBlend ("Wall height (albedo alpha) drives floor/ceiling blend (0 = off)", Range(0, 2)) = 0
        _Stoch ("Stochastic tiling (random offset + 180 rot per tile; 0 = off)", Range(0, 1)) = 0
        _VarScale ("Variant blend noise scale (1/m)", Float) = 0.12
        _VarAmount ("Variant blend amount (0 = off)", Range(0, 1)) = 0
        [MainColor] _Tint ("Rock tint", Color) = (1,1,1,1)
        _TopTint ("Top tint", Color) = (1,1,1,1)
        _MainTile ("Rock texture size (metres per tile)", Float) = 2.0
        _TopTile ("Top texture size (metres per tile)", Float) = 2.5
        _Sharp ("Triplanar blend sharpness", Range(1, 16)) = 6
        _TopStart ("Top layer coverage (normal.y)", Range(-1, 1)) = 0.55
        _TopSoft ("Top layer edge softness", Range(0.01, 1)) = 0.3
        _MaskNoiseScale ("Top mask noise scale", Float) = 1.3
        _MaskNoiseAmount ("Top mask noise amount", Range(0, 1)) = 0.5
        _AntiTile ("Anti tiling strength", Range(0, 1)) = 0.7
        _Brightness ("Brightness", Range(0.4, 2)) = 1.0
        _Saturation ("Saturation", Range(0, 2)) = 1.0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        TEXTURE2D(_TopTex);  SAMPLER(sampler_TopTex);
        TEXTURE2D(_MainTex2); SAMPLER(sampler_MainTex2);
        TEXTURE2D(_TopTex2);  SAMPLER(sampler_TopTex2);
        TEXTURE2D(_NormalMain); SAMPLER(sampler_NormalMain);
        TEXTURE2D(_CeilTex); SAMPLER(sampler_CeilTex);
        TEXTURE2D(_CeilNormal); SAMPLER(sampler_CeilNormal);
        TEXTURE2D(_NormalMain2); SAMPLER(sampler_NormalMain2);
        TEXTURE2D(_NormalTop); SAMPLER(sampler_NormalTop);
        TEXTURE2D(_NormalTop2); SAMPLER(sampler_NormalTop2);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _Tint;
            half4 _TopTint;
            float _MainTile;
            float _TopTile;
            float _Sharp;
            float _TopStart;
            float _TopSoft;
            float _MaskNoiseScale;
            float _MaskNoiseAmount;
            float _AntiTile;
            float _VarScale;
            float _VarAmount;
            float _Stoch;
            float _HeightBlend;
            float _CeilEnabled;
            float _CeilStart;
            float _CeilSoft;
            float _JunctionDark;
            float _NormalStrength;
            float _Contrast;
            float _Pivot;
            float _Brightness;
            float _Saturation;
            float _Smoothness;
        CBUFFER_END

        float Hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        float ValueNoise(float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = Hash21(i), b = Hash21(i + float2(1, 0)), c = Hash21(i + float2(0, 1)), d = Hash21(i + float2(1, 1));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }

        float4 Hash4(float2 p)
        {
            float4 q = float4(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)), dot(p, float2(419.2, 371.9)), dot(p, float2(61.7, 523.1)));
            return frac(sin(q) * 43758.5453);
        }

        // Per-tile random offset + random 180 rotation, 4 neighbouring tiles blended -> no visible repetition.
        half4 StochSample(TEXTURE2D_PARAM(tex, samp), float2 uv, bool isNormal)
        {
            float2 iuv = floor(uv), fuv = frac(uv);
            float2 dx = ddx(uv), dy = ddy(uv);
            float2 w = smoothstep(0.15, 0.85, fuv);
            half4 acc = 0;
            for (int k = 0; k < 4; k++)
            {
                float2 c = float2(k & 1, k >> 1);
                float4 h = Hash4(iuv + c);
                float sgn = h.z > 0.5 ? 1.0 : -1.0;
                float2 uvk = uv * sgn + h.xy * 7.0;
                half4 t = SAMPLE_TEXTURE2D_GRAD(tex, samp, uvk, dx * sgn, dy * sgn);
                if (isNormal)
                {
                    half3 nn = UnpackNormal(t);
                    nn.xy *= sgn;
                    t = half4(nn, 1);
                }
                float wk = (c.x > 0.5 ? w.x : 1.0 - w.x) * (c.y > 0.5 ? w.y : 1.0 - w.y);
                acc += t * wk;
            }
            return acc;
        }

        // Two samples at different scale/rotation blended by low-frequency noise -> hides the tile repetition.
        half4 SampleAntiTile(TEXTURE2D_PARAM(tex, samp), float2 uv, float2 noiseP)
        {
            [branch] if (_Stoch > 0.5) return StochSample(TEXTURE2D_ARGS(tex, samp), uv, false);
            half4 a = SAMPLE_TEXTURE2D(tex, samp, uv);
            [branch] if (_AntiTile < 0.001) return a;
            float2x2 rot = float2x2(0.8, -0.6, 0.6, 0.8);
            float2 uv2 = mul(rot, uv) * 0.37 + float2(0.31, 0.57);
            half4 b = SAMPLE_TEXTURE2D(tex, samp, uv2);
            float m = smoothstep(0.3, 0.7, ValueNoise(noiseP));
            return lerp(a, b, m * _AntiTile);
        }

        // Variant blend: second texture mixed in by very low-frequency world noise (big patches of A / B).
        half4 SampleVar(TEXTURE2D_PARAM(texA, sampA), TEXTURE2D_PARAM(texB, sampB), float2 uv, float2 noiseP, float3 wp)
        {
            half4 a = SampleAntiTile(TEXTURE2D_ARGS(texA, sampA), uv, noiseP);
            [branch] if (_VarAmount > 0.001)
            {
                half4 b = SampleAntiTile(TEXTURE2D_ARGS(texB, sampB), uv + float2(0.37, 0.61), noiseP);
                float v = smoothstep(0.35, 0.65, ValueNoise(float2(wp.x + wp.y * 0.6, wp.z - wp.y * 0.4) * _VarScale + 17.3));
                return lerp(a, b, v * _VarAmount);
            }
            return a;
        }

        half3 SampleNVar(TEXTURE2D_PARAM(texA, sampA), TEXTURE2D_PARAM(texB, sampB), float2 uv, float3 wp)
        {
            [branch] if (_Stoch > 0.5)
            {
                half3 sn = StochSample(TEXTURE2D_ARGS(texA, sampA), uv, true).xyz;
                return normalize(sn);
            }
            half3 a = UnpackNormal(SAMPLE_TEXTURE2D(texA, sampA, uv));
            [branch] if (_VarAmount > 0.001)
            {
                half3 b = UnpackNormal(SAMPLE_TEXTURE2D(texB, sampB, uv + float2(0.37, 0.61)));
                float v = smoothstep(0.35, 0.65, ValueNoise(float2(wp.x + wp.y * 0.6, wp.z - wp.y * 0.4) * _VarScale + 17.3));
                return lerp(a, b, v * _VarAmount);
            }
            return a;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 w = pow(abs(n), _Sharp);
                w /= (w.x + w.y + w.z + 1e-5);
                float3 wp = i.positionWS;

                // Rock texture: side projections keep the flow streaks vertical.
                float2 uvX = float2(wp.z, wp.y) / _MainTile;
                float2 uvZ = float2(wp.x, wp.y) / _MainTile;
                float2 uvY = float2(wp.x, wp.z) / _MainTile;
                float2 nX = uvX * 0.23 + 3.1, nZ = uvZ * 0.23 + 7.7, nY = uvY * 0.23 + 11.3;
                half4 rock4 = SampleVar(TEXTURE2D_ARGS(_MainTex, sampler_MainTex), TEXTURE2D_ARGS(_MainTex2, sampler_MainTex2), uvX, nX, wp) * w.x
                           + SampleVar(TEXTURE2D_ARGS(_MainTex, sampler_MainTex), TEXTURE2D_ARGS(_MainTex2, sampler_MainTex2), uvZ, nZ, wp) * w.z
                           + SampleVar(TEXTURE2D_ARGS(_MainTex, sampler_MainTex), TEXTURE2D_ARGS(_MainTex2, sampler_MainTex2), uvY, nY, wp) * w.y;
                half3 rock = rock4.rgb * _Tint.rgb;
                float hWall = rock4.a;

                // Dust + moss on up-facing surfaces, broken up by noise.
                float2 uvT = float2(wp.x, wp.z) / _TopTile;
                half3 top = SampleVar(TEXTURE2D_ARGS(_TopTex, sampler_TopTex), TEXTURE2D_ARGS(_TopTex2, sampler_TopTex2), uvT, uvT * 0.21 + 5.5, wp).rgb * _TopTint.rgb;
                float nz = ValueNoise(float2(wp.x, wp.z) * _MaskNoiseScale + wp.y * 0.7) - 0.5;
                float hb = (hWall - 0.5) * _HeightBlend;
                float cov = _TopStart - nz * _MaskNoiseAmount + hb;
                float m = smoothstep(cov - _TopSoft * 0.5, cov + _TopSoft * 0.5, n.y);

                float cmask = 0;
                half3 ceilCol = 0;
                [branch] if (_CeilEnabled > 0.5)
                {
                    float cc = _CeilStart + nz * _MaskNoiseAmount - hb;
                    cmask = 1.0 - smoothstep(cc - _CeilSoft * 0.5, cc + _CeilSoft * 0.5, n.y);
                    ceilCol = SampleAntiTile(TEXTURE2D_ARGS(_CeilTex, sampler_CeilTex), uvT, uvT * 0.17 + 9.1).rgb * _Tint.rgb;
                }

                [branch] if (_NormalStrength > 0.001)
                {
                    half3 tx = SampleNVar(TEXTURE2D_ARGS(_NormalMain, sampler_NormalMain), TEXTURE2D_ARGS(_NormalMain2, sampler_NormalMain2), uvX, wp);
                    half3 ty = SampleNVar(TEXTURE2D_ARGS(_NormalMain, sampler_NormalMain), TEXTURE2D_ARGS(_NormalMain2, sampler_NormalMain2), uvY, wp);
                    half3 tz = SampleNVar(TEXTURE2D_ARGS(_NormalMain, sampler_NormalMain), TEXTURE2D_ARGS(_NormalMain2, sampler_NormalMain2), uvZ, wp);
                    half3 tt = SampleNVar(TEXTURE2D_ARGS(_NormalTop, sampler_NormalTop), TEXTURE2D_ARGS(_NormalTop2, sampler_NormalTop2), uvT, wp);
                    tx.xy *= _NormalStrength; ty.xy *= _NormalStrength; tz.xy *= _NormalStrength; tt.xy *= _NormalStrength;
                    tx = half3(tx.xy + n.zy, abs(tx.z) * n.x);
                    ty = half3(ty.xy + n.xz, abs(ty.z) * n.y);
                    tz = half3(tz.xy + n.xy, abs(tz.z) * n.z);
                    tt = half3(tt.xy + n.xz, abs(tt.z) * n.y);
                    half3 rockN = normalize(tx.zyx * w.x + ty.xzy * w.y + tz.xyz * w.z);
                    half3 topN = normalize(tt.xzy);
                    n = normalize(lerp(rockN, topN, m));
                    [branch] if (_CeilEnabled > 0.5)
                    {
                        half3 tc = SampleNVar(TEXTURE2D_ARGS(_CeilNormal, sampler_CeilNormal), TEXTURE2D_ARGS(_CeilNormal, sampler_CeilNormal), uvT, wp);
                        tc.xy *= _NormalStrength;
                        float3 n0 = normalize(i.normalWS);
                        tc = half3(tc.xy + n0.xz, abs(tc.z) * n0.y);
                        half3 ceilN = normalize(tc.xzy);
                        n = normalize(lerp(n, ceilN, cmask));
                    }
                }

                half3 albedo = lerp(rock, top, m);
                albedo = lerp(albedo, ceilCol, cmask);
                float junc = 4.0 * m * (1.0 - m) + 4.0 * cmask * (1.0 - cmask);
                albedo *= 1.0 - saturate(junc) * _JunctionDark;
                albedo = max(0, (albedo - _Pivot) * _Contrast + _Pivot);
                half lum = dot(albedo, half3(0.299, 0.587, 0.114));
                albedo = lerp(lum.xxx, albedo, _Saturation) * _Brightness;

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                inputData.fogCoord = i.fogFactor;
                inputData.vertexLighting = half3(0, 0, 0);
                inputData.bakedGI = SampleSH(n);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo;
                s.metallic = 0;
                s.specular = half3(0, 0, 0);
                s.smoothness = _Smoothness;
                s.occlusion = 1;
                s.normalTS = half3(0, 0, 1);
                s.emission = half3(0, 0, 0);
                s.alpha = 1;

                half4 c = UniversalFragmentPBR(inputData, s);
                c.rgb = MixFog(c.rgb, inputData.fogCoord);
                c.a = 1;
                return c;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = positionCS;
                return o;
            }

            half4 ShadowFrag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings DepthVert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            half DepthFrag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DNVert
            #pragma fragment DNFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

            Varyings DNVert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 DNFrag(Varyings i) : SV_Target
            {
            #if defined(_GBUFFER_NORMALS_OCT)
                float3 n = normalize(i.normalWS);
                float2 oct = PackNormalOctQuadEncode(n);
                float2 remapped = saturate(oct * 0.5 + 0.5);
                half3 packedN = PackFloat2To888(remapped);
                return half4(packedN, 0.0);
            #else
                return half4(NormalizeNormalPerPixel(i.normalWS), 0.0);
            #endif
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
