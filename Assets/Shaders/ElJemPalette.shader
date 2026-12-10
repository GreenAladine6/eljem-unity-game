Shader "El Jem/Archaeological palette"
{
    Properties
    {
        _MainTex ("Blender material palette", 2D) = "white" {}
        _PresentPhoto ("Present-day photographic texture", 2D) = "white" {}
        _PhotoCenter ("Photo projection center", Vector) = (0, 0, 0, 0)
        _PhotoRight ("Photo projection right", Vector) = (1, 0, 0, 0)
        _PhotoUp ("Photo projection up", Vector) = (0, 1, 0, 0)
        _PhotoNormal ("Photo projection normal", Vector) = (0, 0, 1, 0)
        _PhotoSize ("Photo projection size", Vector) = (1, 1, 0, 0)
        _PhotoCrop ("Photo crop", Vector) = (0, 0, 1, 1)
        _PhotoTiling ("Photo texture tiling", Vector) = (1, 1, 0, 0)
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
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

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
                half light : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
                half3 normalWS : TEXCOORD4;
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

                half3 normal = normalize(normInputs.normalWS);
                output.normalWS = normal;
                half3 sun = normalize(half3(-0.43h, 0.82h, -0.38h));
                output.light = 0.54h + saturate(dot(normal, sun)) * 0.36h + saturate(normal.y * 0.5h + 0.5h) * 0.13h;
                output.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                // Slots 0–8 are the ancient reconstruction; later slots are
                // surviving/restored present-day stone. Give both states
                // block-scale mineral variation, with separate weathering.
                half romanStone = 1.0h - step(0.281h, input.uv.x);
                half presentStone = step(0.281h, input.uv.x);
                float broadMottle = StoneNoise(input.positionWS * 0.36);
                float fineGrain = StoneNoise(input.positionWS * 3.2);
                half stoneVariation = lerp(0.91h, 1.09h, broadMottle) * lerp(0.97h, 1.025h, fineGrain);
                color.rgb *= lerp(1.0h, stoneVariation, romanStone);
                half weatheredVariation = lerp(0.94h, 1.055h, broadMottle) * lerp(0.98h, 1.025h, fineGrain);
                color.rgb *= lerp(1.0h, weatheredVariation, presentStone);
                color.rgb *= lerp(half3(1.0h, 1.0h, 1.0h), half3(1.02h, 1.0h, 0.97h), presentStone);
                float slot = floor(input.uv.x * 32.0);
                half exposedMasonry = presentStone * (
                    step(8.5, slot) * (1.0h - step(16.5, slot)) +
                    step(17.5, slot) * (1.0h - step(19.5, slot)) +
                    step(21.5, slot) * (1.0h - step(24.5, slot)));
                float lowerCourse = 1.0 - smoothstep(0.15, 4.5, input.positionWS.y);
                float mineralStain = 1.0 - StoneNoise(input.positionWS * 1.65);
                half grime = exposedMasonry * lowerCourse * (0.025h + mineralStain * 0.12h);
                color.rgb *= lerp(half3(1.0h, 1.0h, 1.0h), half3(0.74h, 0.72h, 0.66h), grime);

                float photoScale = max(_PhotoTiling.x, 0.001);
                float3 photoWeights = pow(abs(normalize(input.normalWS)), 4.0);
                photoWeights /= max(photoWeights.x + photoWeights.y + photoWeights.z, 0.001);
                float2 photoUVX = MirrorPhotoUV(input.positionWS.zy * photoScale + _PhotoOffset.xy);
                float2 photoUVY = MirrorPhotoUV(input.positionWS.xz * photoScale + _PhotoOffset.xy);
                float2 photoUVZ = MirrorPhotoUV(input.positionWS.xy * photoScale + _PhotoOffset.xy);
                float2 tileUVX = _PhotoCrop.xy + photoUVX * _PhotoCrop.zw;
                float2 tileUVY = _PhotoCrop.xy + photoUVY * _PhotoCrop.zw;
                float2 tileUVZ = _PhotoCrop.xy + photoUVZ * _PhotoCrop.zw;
                half3 tiledPhoto =
                    SAMPLE_TEXTURE2D(_PresentPhoto, sampler_PresentPhoto, tileUVX).rgb * photoWeights.x +
                    SAMPLE_TEXTURE2D(_PresentPhoto, sampler_PresentPhoto, tileUVY).rgb * photoWeights.y +
                    SAMPLE_TEXTURE2D(_PresentPhoto, sampler_PresentPhoto, tileUVZ).rgb * photoWeights.z;
                float3 projectedPosition = input.positionWS - _PhotoCenter.xyz;
                float2 projectedUV = float2(dot(projectedPosition, _PhotoRight.xyz),
                                            dot(projectedPosition, _PhotoUp.xyz)) / max(_PhotoSize.xy, 0.001) + 0.5;
                float inPhoto = step(0.0, projectedUV.x) * step(projectedUV.x, 1.0) *
                               step(0.0, projectedUV.y) * step(projectedUV.y, 1.0);
                float edgeDistance = min(min(projectedUV.x, 1.0 - projectedUV.x),
                                         min(projectedUV.y, 1.0 - projectedUV.y));
                float edgeFade = smoothstep(0.0, 0.035, edgeDistance);
                float facing = smoothstep(-0.15, 0.45, dot(normalize(input.normalWS), _PhotoNormal.xyz));
                float projectionMask = inPhoto * edgeFade * lerp(1.0, facing, saturate(_PhotoFacing));
                float2 projectedPhotoUV = _PhotoCrop.xy + saturate(projectedUV) * _PhotoCrop.zw;
                half3 projectedPhoto = SAMPLE_TEXTURE2D(_PresentPhoto, sampler_PresentPhoto, projectedPhotoUV).rgb;
                half useProjection = step(0.5, _PhotoMode);
                half photoMask = saturate(_PhotoStrength) * lerp(1.0h, projectionMask, useProjection);
                half3 photographicColor = lerp(tiledPhoto, projectedPhoto, useProjection);
                color.rgb *= input.light;
                color.rgb = MixFog(color.rgb, input.fogCoord);
                color.rgb = lerp(color.rgb, photographicColor, photoMask);
                return color;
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

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS(1)
                half light : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
                half3 normalWS : TEXCOORD4;
            };

            sampler2D _MainTex;
            sampler2D _PresentPhoto;
            float4 _PhotoCenter, _PhotoRight, _PhotoUp, _PhotoNormal, _PhotoSize, _PhotoCrop, _PhotoTiling;
            float4 _PhotoOffset;
            float _PhotoDepth, _PhotoMode, _PhotoFacing, _PhotoStrength;

            float2 MirrorPhotoUV(float2 uv)
            {
                float2 period = frac(uv * 0.5) * 2.0;
                return 1.0 - abs(period - 1.0);
            }

            Varyings vert(Vertex input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.positionWS = mul(unity_ObjectToWorld, input.position).xyz;
                half3 normal = normalize(UnityObjectToWorldNormal(input.normal));
                output.normalWS = normal;
                half3 sun = normalize(half3(-.43, .82, -.38));
                output.light = .54 + saturate(dot(normal, sun)) * .36 + saturate(normal.y * .5 + .5) * .13;
                UNITY_TRANSFER_FOG(output, output.position);
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, input.uv);
                float photoScale = max(_PhotoTiling.x, .001);
                float3 photoWeights = pow(abs(normalize(input.normalWS)), 4.0);
                photoWeights /= max(photoWeights.x + photoWeights.y + photoWeights.z, .001);
                float2 photoUVX = MirrorPhotoUV(input.positionWS.zy * photoScale + _PhotoOffset.xy);
                float2 photoUVY = MirrorPhotoUV(input.positionWS.xz * photoScale + _PhotoOffset.xy);
                float2 photoUVZ = MirrorPhotoUV(input.positionWS.xy * photoScale + _PhotoOffset.xy);
                float2 tileUVX = _PhotoCrop.xy + photoUVX * _PhotoCrop.zw;
                float2 tileUVY = _PhotoCrop.xy + photoUVY * _PhotoCrop.zw;
                float2 tileUVZ = _PhotoCrop.xy + photoUVZ * _PhotoCrop.zw;
                fixed3 tiledPhoto =
                    tex2D(_PresentPhoto, tileUVX).rgb * photoWeights.x +
                    tex2D(_PresentPhoto, tileUVY).rgb * photoWeights.y +
                    tex2D(_PresentPhoto, tileUVZ).rgb * photoWeights.z;
                float3 projectedPosition = input.positionWS - _PhotoCenter.xyz;
                float2 projectedUV = float2(dot(projectedPosition, _PhotoRight.xyz),
                                            dot(projectedPosition, _PhotoUp.xyz)) / max(_PhotoSize.xy, .001) + .5;
                float inPhoto = step(0.0, projectedUV.x) * step(projectedUV.x, 1.0) *
                               step(0.0, projectedUV.y) * step(projectedUV.y, 1.0);
                float edgeDistance = min(min(projectedUV.x, 1.0 - projectedUV.x),
                                         min(projectedUV.y, 1.0 - projectedUV.y));
                float edgeFade = smoothstep(0.0, .035, edgeDistance);
                float facing = smoothstep(-.15, .45, dot(normalize(input.normalWS), _PhotoNormal.xyz));
                float projectionMask = inPhoto * edgeFade * lerp(1.0, facing, saturate(_PhotoFacing));
                float2 projectedPhotoUV = _PhotoCrop.xy + saturate(projectedUV) * _PhotoCrop.zw;
                fixed3 projectedPhoto = tex2D(_PresentPhoto, projectedPhotoUV).rgb;
                half useProjection = step(.5, _PhotoMode);
                half photoMask = saturate(_PhotoStrength) * lerp(1.0h, projectionMask, useProjection);
                fixed3 photoColor = lerp(tiledPhoto, projectedPhoto, useProjection);
                color.rgb *= input.light;
                UNITY_APPLY_FOG(input.fogCoord, color);
                color.rgb = lerp(color.rgb, photoColor, photoMask);
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
