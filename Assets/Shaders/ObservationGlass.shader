
Shader "Cleaner/Observation Glass"
{
    Properties
    {
        _Tint ("Tint and opacity", Color) = (0.13, 0.18, 0.22, 1)
        _Sheen ("Simulated reflection", Range(0,1)) = 0.4
        [Toggle] _WriteDepth ("Write depth", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            Cull Back
            ZWrite [_WriteDepth]
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex GlassVertex
            #pragma fragment GlassFragment
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _Tint;
            float _Sheen;

            struct GlassMesh
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct GlassVaryings
            {
                float4 clipPosition : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            GlassVaryings GlassVertex(GlassMesh input)
            {
                GlassVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(GlassVaryings, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.clipPosition = UnityObjectToClipPos(input.position);
                output.positionWS = mul(unity_ObjectToWorld, input.position).xyz;
                output.normalWS = UnityObjectToWorldNormal(input.normal);
                return output;
            }

            half4 GlassFragment(GlassVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normal = normalize(input.normalWS);
                half3 view = normalize(_WorldSpaceCameraPos.xyz - input.positionWS);
                half grazing = 1.0h - saturate(dot(normal, view));
                half3 reflected = reflect(-view, normal);
                half overhead = smoothstep(0.20h, 0.88h, reflected.y);
                half reflectedLight = (0.16h + 0.65h * overhead + 0.35h * grazing * grazing) * _Sheen;
                return half4(_Tint.rgb * (1.0h + reflectedLight), _Tint.a);
            }
            ENDCG
        }
    }
    FallBack Off
}
