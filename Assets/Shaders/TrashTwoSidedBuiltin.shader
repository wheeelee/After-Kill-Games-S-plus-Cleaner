
Shader "Cleaner/Trash Two Sided Built-in"
{
    Properties
    {
        _MainTex ("Base Color", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.16
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull Off
        CGPROGRAM
        #pragma target 3.0
        #pragma surface Surface Standard addshadow exclude_path:deferred
        sampler2D _MainTex;
        half _Glossiness;

        struct Input
        {
            float2 uv_MainTex;
            float facing : VFACE;
        };

        void Surface(Input input, inout SurfaceOutputStandard output)
        {
            output.Albedo = tex2D(_MainTex, input.uv_MainTex).rgb;
            output.Normal = half3(0, 0, input.facing >= 0 ? 1 : -1);
            output.Metallic = 0;
            output.Smoothness = _Glossiness;
            output.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
