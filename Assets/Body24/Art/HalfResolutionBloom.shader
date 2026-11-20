Shader "Hidden/Body24/HalfResolutionBloom"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        float _Threshold;
        float _Intensity;
        float4 _BloomStep;
        half3 SampleBloom(float2 uv)
        {
            return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
        }
        half4 Extract(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            half3 color = min(SampleBloom(input.texcoord), 65504.0);
            half brightness = max(max(color.r, color.g), color.b);
            // A soft knee avoids flickering as pixels cross the threshold.
            float knee = max(_Threshold * 0.5, 0.0001);
            float soft = clamp(brightness - _Threshold + knee, 0.0, 2.0 * knee);
            soft = soft * soft / (4.0 * knee);
            float contribution = max(brightness - _Threshold, soft) / max(brightness, 0.0001);
            return half4(color * contribution, 0);
        }
        half4 Blur(float2 uv, float2 stepUV)
        {
            half3 sum = SampleBloom(uv) * 0.227027;
            sum += (SampleBloom(uv + stepUV * 1.384615) + SampleBloom(uv - stepUV * 1.384615)) * 0.316216;
            sum += (SampleBloom(uv + stepUV * 3.230769) + SampleBloom(uv - stepUV * 3.230769)) * 0.070270;
            return half4(sum, 0);
        }
        half4 Horizontal(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            return Blur(input.texcoord, float2(_BloomStep.x, 0));
        }
        half4 Vertical(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            return Blur(input.texcoord, float2(0, _BloomStep.y));
        }
        half4 Composite(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            return half4(SampleBloom(input.texcoord) * _Intensity, 0);
        }
        ENDHLSL
        Pass
        {
            Name "Bright Extract"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Extract
            ENDHLSL
        }
        Pass
        {
            Name "Horizontal Blur"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Horizontal
            ENDHLSL
        }
        Pass
        {
            Name "Vertical Blur"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Vertical
            ENDHLSL
        }
        Pass
        {
            Name "Add Bloom"
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Composite
            ENDHLSL
        }
    }
}
