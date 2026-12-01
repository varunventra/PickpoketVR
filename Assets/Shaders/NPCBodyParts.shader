Shader "Custom/NPCBodyParts"
{
    Properties
    {
        _SkinColor ("Skin Color", Color) = (0.87, 0.75, 0.65, 1)
        _ShirtColor ("Shirt Color", Color) = (0.3, 0.4, 0.7, 1)
        _PantsColor ("Pants Color", Color) = (0.25, 0.25, 0.3, 1)
        _ShoeColor ("Shoe Color", Color) = (0.15, 0.12, 0.1, 1)
        _BaseMap ("Albedo Texture", 2D) = "white" {}
        _FaceTex ("Face Texture", 2D) = "white" {}
        _ShirtBoundary ("Shirt/Pants Boundary Y", Float) = 0.62
        _ShoeBoundary ("Pants/Shoe Boundary Y", Float) = 0.12
        _NeckBoundary ("Neck/Shirt Boundary Y", Float) = 1.38
        _Smoothness ("Smoothness", Range(0,1)) = 0.2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float  objectY : TEXCOORD3;
                float  fogFactor : TEXCOORD4;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_FaceTex);
            SAMPLER(sampler_FaceTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _SkinColor;
                float4 _ShirtColor;
                float4 _PantsColor;
                float4 _ShoeColor;
                float _ShirtBoundary;
                float _ShoeBoundary;
                float _NeckBoundary;
                float _Smoothness;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.objectY = input.positionOS.y;
                output.fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float y = input.objectY;

                // Flat color per body region — PBR lighting provides shading from mesh normals
                half4 bodyColor;
                if (y > _NeckBoundary)
                {
                    // Head — use face texture × skin color for facial detail
                    half4 faceColor = SAMPLE_TEXTURE2D(_FaceTex, sampler_FaceTex, input.uv);
                    bodyColor = faceColor * _SkinColor;
                }
                else if (y > _ShirtBoundary)
                {
                    bodyColor = _ShirtColor;
                }
                else if (y > _ShoeBoundary)
                {
                    bodyColor = _PantsColor;
                }
                else
                {
                    bodyColor = _ShoeColor;
                }
                bodyColor.a = 1;

                // Simple lighting
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalize(input.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = bodyColor.rgb;
                surfaceData.alpha = 1;
                surfaceData.smoothness = _Smoothness;
                surfaceData.metallic = 0;
                surfaceData.occlusion = 1;

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, input.fogFactor);
                return color;
            }
            ENDHLSL
        }

        // Shadow caster pass
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}