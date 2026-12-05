Shader "Soul/Resonance Veil"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 objectPos : TEXCOORD0; half fog : TEXCOORD1; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.objectPos = input.positionOS.xyz;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.objectPos.xy;
                float time = _Time.y;
                float eddy = sin(p.y*7.0 - time*.7 + sin(p.x*8.0 + time*.43));
                float swirl = sin(p.x*13.0 + eddy*1.9 + .6*sin(p.y*11.0 + time*.53));
                float threads = pow(saturate(1.0 - abs(swirl)), 5.0);
                float rim = pow(saturate(2.0*max(abs(p.x),abs(p.y))), 10.0);
                half3 color = half3(.017,.042,.063) + half3(.03,.14,.18)*(.5+.5*eddy)
                    + half3(.14,.73,.83)*(threads*.85 + rim);
                return half4(MixFog(color,input.fog),1.0);
            }
            ENDHLSL
        }
    }
}
