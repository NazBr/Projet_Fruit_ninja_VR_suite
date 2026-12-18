Shader "FruitNinjaVR/BombReadable"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1,1,1,1)
        [HDR] _RimColor ("Rim Color", Color) = (1,0.35,0.1,1)
        _RimPower ("Rim Power", Range(0.5,8)) = 3
        _RimIntensity ("Rim Intensity", Range(0,5)) = 2
        _RimFloor ("Rim Floor", Range(0,1)) = 0.3
        _NearDistance ("Near Distance", Float) = 1.5
        _FarDistance ("Far Distance", Float) = 4.5
        _PulseSpeed ("Pulse Speed", Range(0,3)) = 0.8
        _PulseMin ("Pulse Min", Range(0,1)) = 0.6
        _PulseMax ("Pulse Max", Range(0,2)) = 1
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
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _RimColor;
                half _RimPower;
                half _RimIntensity;
                half _RimFloor;
                half _NearDistance;
                half _FarDistance;
                half _PulseSpeed;
                half _PulseMin;
                half _PulseMax;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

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
                half4 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                half3 normalWS = normalize(input.normalWS);
                half3 viewDir = normalize(GetCameraPositionWS() - input.positionWS);
                Light mainLight = GetMainLight();
                half diffuse = 0.22h + saturate(dot(normalWS, mainLight.direction)) * mainLight.shadowAttenuation * 0.78h;
                baseColor.rgb *= diffuse;
                half fresnel = pow(1.0h - saturate(dot(normalWS, viewDir)), max(0.5h, _RimPower));
                half distanceToView = distance(GetCameraPositionWS(), input.positionWS);
                half proximity = 1.0h - smoothstep(_NearDistance, max(_NearDistance + 0.01h, _FarDistance), distanceToView);
                half pulse = lerp(_PulseMin, _PulseMax, 0.5h + 0.5h * sin(_Time.y * _PulseSpeed));
                half rim = max(_RimFloor, fresnel * proximity * pulse * _RimIntensity);
                baseColor.rgb += _RimColor.rgb * rim;
                return baseColor;
            }
            ENDHLSL
        }
    }
}
