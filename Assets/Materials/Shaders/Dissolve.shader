Shader "FruitNinjaVR/Dissolve"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1,1,1,1)
        _NoiseMap ("Noise Map", 2D) = "gray" {}
        _NoiseScale ("Noise Scale", Float) = 25
        _Dissolve ("Dissolve", Range(0,1.05)) = 0
        _EdgeWidth ("Edge Width", Range(0.001,0.2)) = 0.05
        [HDR] _EdgeColor ("Edge Color", Color) = (3,0.7,0.05,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _EdgeColor;
                half _Dissolve;
                half _EdgeWidth;
                half _NoiseScale;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half noise = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, input.uv * _NoiseScale).r;
                clip(noise - _Dissolve);
                half edgeBand = 1.0h - smoothstep(_Dissolve, _Dissolve + max(0.001h, _EdgeWidth), noise);
                half active = step(0.001h, _Dissolve);
                half3 normalWS = normalize(input.normalWS);
                Light mainLight = GetMainLight();
                half lambert = saturate(dot(normalWS, mainLight.direction)) * mainLight.shadowAttenuation;
                half4 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                baseColor.rgb *= 0.25h + 0.75h * lambert;
                baseColor.rgb += _EdgeColor.rgb * edgeBand * active;
                return baseColor;
            }
            ENDHLSL
        }
    }
}
