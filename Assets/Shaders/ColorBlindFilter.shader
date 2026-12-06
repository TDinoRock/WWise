Shader "Hidden/Pandemonium/ColorBlindFilter"
{
    // Whole-screen filter for the game world (optional, the "Also apply to the game world" toggle).
    // It uses the same 9 slider values as the UI colour mixer, so the world and the UI match.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        Pass
        {
            Name "ColorBlindFilter"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // Global values set from C# by ColorBlindSettings.Apply()
            float4 _CM_Row0;  // Red out   = R*x + G*y + B*z
            float4 _CM_Row1;  // Green out = R*x + G*y + B*z
            float4 _CM_Row2;  // Blue out  = R*x + G*y + B*z
            float _CM_World;  // 1 = filter the game world, 0 = leave it alone

            float4 Frag(Varyings input) : SV_Target
            {
                // The picture the camera has rendered so far
                float4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord);

                // Toggle is off: pass the picture through unchanged
                if (_CM_World < 0.5)
                {
                    return col;
                }

                // Each output channel is a mix of the input red, green and blue (the 9 sliders)
                float3 result;
                result.r = dot(_CM_Row0.rgb, col.rgb);
                result.g = dot(_CM_Row1.rgb, col.rgb);
                result.b = dot(_CM_Row2.rgb, col.rgb);

                return float4(saturate(result), col.a);
            }
            ENDHLSL
        }
    }
}
