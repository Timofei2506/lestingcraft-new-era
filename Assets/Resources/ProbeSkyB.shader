Shader "LestingCraft/ProbeSkyB"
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
            TEXTURE3D(_CloudNoise); SAMPLER(sampler_CloudNoise);
            struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            V Vert(A i) { V o; o.vertex=TransformObjectToHClip(i.vertex.xyz); o.uv=i.uv; return o; }
            half4 Frag(V i):SV_Target { return half4(SAMPLE_TEXTURE3D(_CloudNoise, sampler_CloudNoise, float3(i.uv, .5)).r, 0, 0, 1); }
            ENDHLSL
        }
    }
}
