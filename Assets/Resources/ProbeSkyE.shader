Shader "LestingCraft/ProbeSkyE"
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
            struct A { float4 vertex:POSITION; };
            struct V { float4 vertex:SV_POSITION; float3 ray:TEXCOORD0; };
            V Vert(A i) { V o; o.vertex=TransformObjectToHClip(i.vertex.xyz); o.ray=i.vertex.xyz; return o; }
            half4 Frag(V i):SV_Target { return half4(SAMPLE_TEXTURE3D(_CloudNoise, sampler_CloudNoise, i.ray).r, 0, 0, 1); }
            ENDHLSL
        }
    }
}
