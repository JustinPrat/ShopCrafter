Shader "Custom/StrataGrassMask"
{
    Properties
    {
        [NoScaleOffset] _SplatTex ("Splat Texture", 2D) = "black" {}
        _ChannelMask ("Channel Mask (R, G, B, A)", Vector) = (0, 1, 0, 0)
        _Cutoff ("Path Threshold", Range(0.01, 1.0)) = 0.15
        _TerrainBounds ("Terrain MinXZ (XY) & SizeXZ (ZW)", Vector) = (0, 0, 100, 100)
    }
    SubShader
    {
        Pass
        {
            Name "GrassMask"
            Tags { "LightMode" = "GrassMask" }

            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_SplatTex);
            SAMPLER(sampler_SplatTex);
            float4 _ChannelMask;
            float _Cutoff;
            float4 _TerrainBounds;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 worldUV = (input.positionWS.xz - _TerrainBounds.xy) / _TerrainBounds.zw;
                half4 splat = SAMPLE_TEXTURE2D(_SplatTex, sampler_SplatTex, worldUV);
                half pathWeight = dot(splat, _ChannelMask);
                return pathWeight > _Cutoff ? half4(1, 0, 0, 1) : half4(0, 0, 0, 0);
            }
            ENDHLSL
        }
    }
}