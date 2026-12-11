Shader "El Jem/Archaeological palette"
{
    Properties
    {
        _MainTex ("Blender material palette", 2D) = "white" {}
        _PresentPhoto ("Present-day stone/sand detail texture", 2D) = "white" {}
        _PhotoCenter ("Photo projection center", Vector) = (0, 0, 0, 0)
        _PhotoRight ("Photo projection right", Vector) = (1, 0, 0, 0)
        _PhotoUp ("Photo projection up", Vector) = (0, 1, 0, 0)
        _PhotoNormal ("Photo projection normal", Vector) = (0, 0, 1, 0)
        _PhotoSize ("Photo projection size", Vector) = (1, 1, 0, 0)
        _PhotoCrop ("Photo crop", Vector) = (0, 0, 1, 1)
        _PhotoTiling ("Photo texture tiling", Vector) = (0.18, 0.18, 0, 0)
        _PhotoOffset ("Photo texture offset", Vector) = (0, 0, 0, 0)
        _PhotoDepth ("Photo projection depth", Float) = 2.2
        _PhotoMode ("Photo mapping mode", Float) = 0
        _PhotoFacing ("Photo surface-facing mask", Range(0, 1)) = 0
        _PhotoStrength ("Photo texture strength", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fogCoord : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half3 normalWS : TEXCOORD3;
                float4 shadowCoord : TEXCOORD4;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_PresentPhoto);
            SAMPLER(sampler_PresentPhoto);

            float HashStone(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float StoneNoise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = HashStone(i);
                float b = HashStone(i + float3(1, 0, 0));
                float c = HashStone(i + float3(0, 1, 0));
                float d = HashStone(i + float3(1, 1, 0));
                float e = HashStone(i + float3(0, 0, 1));
                float g = HashStone(i + float3(1, 0, 1));
                float h = HashStone(i + float3(0, 1, 1));
                float j = HashStone(i + float3(1, 1, 1));
                float n0 = lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
                float n1 = lerp(lerp(e, g, f.x), lerp(h, j, f.x), f.y);
                return lerp(n0, n1, f.z);
            }

            float2 MirrorPhotoUV(float2 uv)
            {
                float2 period = frac(uv * 0.5) * 2.0;
                return 1.0 - abs(period - 1.0);
            }

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _PhotoCenter;
                float4 _PhotoRight;
                float4 _PhotoUp;
                float4 _PhotoNormal;
                float4 _PhotoSize;
                float4 _PhotoCrop;
                float4 _PhotoTiling;
                float4 _PhotoOffset;
                float _PhotoDepth;
                float _PhotoMode;
                float _PhotoFacing;
                float _PhotoStrength;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                output.positionHCS = posInputs.positionCS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.positionWS = posInputs.positionWS;
                output.normalWS = normalize(normInputs.normalWS);
                output.shadowCoord = GetShadowCoord(posInputs);
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 baseSample = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half3 albedo = baseSample.rgb;

                // Slot partitioning: 0-8 Roman reconstruction, 9+ Present-day weathered limestone & sandstone
                half romanStone = 1.0h - step(0.281h, input.uv.x);
                half presentStone = step(0.281h, input.uv.x);
                float slot = floor(input.uv.x * 32.0);
                half isArenaSand = step(16.5, slot) * (1.0h - step(17.5, slot));

                // Multi-scale stone mineral variation
                float broadMottle = StoneNoise(input.positionWS * 0.24);
                float mediumBlock = StoneNoise(input.positionWS * 0.85);
                float fineGrain = StoneNoise(input.positionWS * 3.6);
                float pore = StoneNoise(input.positionWS * 9.5);

                // Subtle ashlar stone block coursing on vertical & sloped masonry (excluding arena sand)
                float courseY = frac(input.positionWS.y * 1.35);
                float rowId = floor(input.positionWS.y * 1.35);
                float horizCoord = (input.positionWS.x + input.positionWS.z) * 0.68 + rowId * 0.5;
                float jointX = frac(horizCoord);
                float mortarH = 1.0 - smoothstep(0.0, 0.055, min(courseY, 1.0 - courseY));
                float mortarV = 1.0 - smoothstep(0.0, 0.045, min(jointX, 1.0 - jointX));
                float blockHash = HashStone(float3(floor(horizCoord), rowId, floor(input.positionWS.z * 0.25)));
                float verticalWallMask = saturate(1.0 - abs(input.normalWS.y) * 0.85) * (1.0 - isArenaSand);
                float mortar = max(mortarH, mortarV * 0.7) * verticalWallMask;

                // Warm Tunisian golden-beige limestone tinting & weathering
                half romanVar = lerp(0.90h, 1.10h, broadMottle) * lerp(0.95h, 1.04h, fineGrain);
                albedo *= lerp(1.0h, romanVar, romanStone);

                half blockTint = lerp(0.91h, 1.09h, blockHash);
                half weatheredVar = lerp(0.88h, 1.10h, broadMottle) * lerp(0.94h, 1.05h, mediumBlock) * lerp(0.96h, 1.03h, pore);
                albedo *= lerp(1.0h, weatheredVar * lerp(1.0h, blockTint, verticalWallMask * 0.65), presentStone);
                albedo *= lerp(half3(1.0h, 1.0h, 1.0h), half3(1.05h, 0.99h, 0.91h), presentStone * (1.0h - isArenaSand));
                albedo = lerp(albedo, albedo * half3(0.78h, 0.74h, 0.67h), mortar * 0.42h * presentStone);

                // Ground-level moisture & mineral erosion on lower exposed masonry courses
                half exposedMasonry = presentStone * (
                    step(8.5, slot) * (1.0h - step(16.5, slot)) +
                    step(17.5, slot) * (1.0h - step(19.5, slot)) +
                    step(21.5, slot) * (1.0h - step(24.5, slot)));
                float lowerCourse = 1.0 - smoothstep(0.15, 3.8, input.positionWS.y);
                float mineralStain = 1.0 - StoneNoise(input.positionWS * 1.45);
                half grime = exposedMasonry * lowerCourse * (0.04h + mineralStain * 0.14h);
                albedo *= lerp(half3(1.0h, 1.0h, 1.0h), half3(0.78h, 0.74h, 0.66h), grime);

                // Triplanar photographic stone/sand surface detail (blended into albedo BEFORE lighting so real shadows apply!)
                if (_PhotoStrength > 0.001)
                {
                    float photoScale = max(_PhotoTiling.x, 0.001);
                    float3 nAbs = abs(normalize(input.normalWS));
                    float3 photoWeights = pow(nAbs, 4.0);
                    photoWeights /= max(photoWeights.x + photoWeights.y + photoWeights.z, 0.001);

                    float2 uvX = _PhotoCrop.xy + MirrorPhotoUV(input.positionWS.zy * photoScale + _PhotoOffset.xy) * _PhotoCrop.zw;
                    float2 uvY = _PhotoCrop.xy + MirrorPhotoUV(input.positionWS.xz * photoScale + _PhotoOffset.xy) * _PhotoCrop.zw;
                    float2 uvZ = _PhotoCrop.xy + MirrorPhotoUV(input.positionWS.xy * photoScale + _PhotoOffset.xy) * _PhotoCrop.zw;

                    half3 triPhoto =
                        SAMPLE_TEXTURE2D(_PresentPhoto, sampler_PresentPhoto, uvX).rgb * photoWeights.x +
                        SAMPLE_TEXTURE2D(_PresentPhoto, sampler_PresentPhoto, uvY).rgb * photoWeights.y +
                        SAMPLE_TEXTURE2D(_PresentPhoto, sampler_PresentPhoto, uvZ).rgb * photoWeights.z;

                    // Modulate luminance subtly without wiping out stone tone
                    half photoLuma = dot(triPhoto, half3(0.299h, 0.587h, 0.114h));
                    half3 detailTint = lerp(albedo * (0.72h + photoLuma * 0.56h), triPhoto, 0.55h);
                    albedo = lerp(albedo, detailTint, saturate(_PhotoStrength));
                }

                // Real URP Directional Sun + Shadows + Sky Hemisphere Ambient
                Light mainLight = GetMainLight(input.shadowCoord);
                half3 nWS = normalize(input.normalWS);
                half ndotl = saturate(dot(nWS, mainLight.direction));
                half shadow = lerp(0.32h, 1.0h, mainLight.shadowAttenuation);

                // Warm Mediterranean sky/ground ambient bounce + subtle cavity AO
                half skyFactor = nWS.y * 0.5h + 0.5h;
                half3 skyAmbient = SampleSH(nWS) * 0.65h + lerp(half3(0.36h, 0.31h, 0.25h), half3(0.46h, 0.50h, 0.55h), skyFactor) * 0.45h;
                half undergroundDim = smoothstep(-3.8h, -0.2h, input.positionWS.y);
                half ao = lerp(0.76h, 1.0h, undergroundDim * 0.7h + 0.3h) * (1.0h - mortar * 0.12h);

                half3 direct = mainLight.color * (ndotl * mainLight.shadowAttenuation * 0.92h);
                half3 backBounce = mainLight.color * (saturate(dot(nWS, -mainLight.direction)) * 0.10h);
                half3 lit = albedo * (skyAmbient * ao + direct + backBounce * shadow);

                lit = MixFog(lit, input.fogCoord);
                return half4(lit, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_TARGET
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }

            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/Lit"
}
