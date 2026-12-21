Shader "LestingCraft/ProbeSkyK"
{
    Properties { _CloudNoise("Cloud noise",3D)="white"{} }
    SubShader
    {
        Tags {"Queue"="Background" "RenderType"="Background"}
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            V Vert(A i) { V o; o.vertex=TransformObjectToHClip(i.vertex.xyz); o.uv=i.uv; return o; }
            float Acc(float2 uv)
            {
                float a = 0;
                for (int k = 0; k < 3; k++)
                {
                    float2 c = uv * 3.0 + float2(float(k) * 3.7, float(k) * -5.1);
                    a += frac(sin(dot(c, float2(12.9898, 78.233))) * 43758.5453);
                }
                return a;
            }
            half4 Frag(V i):SV_Target { return half4(Acc(i.uv) * .34, 0, 0, 1); }
            ENDHLSL
        }
    }
}
