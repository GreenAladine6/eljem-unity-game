Shader "El Jem/Archaeological palette"
{
    Properties
    {
        _MainTex ("Blender material palette", 2D) = "white" {}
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
            };

            sampler2D _MainTex;

            Varyings vert(Vertex input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                half3 normal = normalize(UnityObjectToWorldNormal(input.normal));
                half3 sun = normalize(half3(-.43, .82, -.38));
                output.light = .54 + saturate(dot(normal, sun)) * .36 + saturate(normal.y * .5 + .5) * .13;
                UNITY_TRANSFER_FOG(output, output.position);
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, input.uv);
                color.rgb *= input.light;
                UNITY_APPLY_FOG(input.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
