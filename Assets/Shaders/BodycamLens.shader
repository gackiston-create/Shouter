Shader "Hidden/Bodycam/Lens"
{
    Properties
    {
        _NoiseTex ("Blue Noise", 2D) = "gray" {}
        _LensBloodTex ("Lens Blood", 2D) = "black" {}
        _K1 ("Distortion K1", Float) = 0.22
        _K2 ("Distortion K2", Float) = 0.06
        _CA ("Chromatic Aberration", Float) = 0.006
        _Vignette ("Vignette", Range(0,1)) = 0.55
        _Grain ("Grain", Float) = 0.07
        _Sharpen ("Sharpen", Float) = 0.4
        _Roll ("Rolling Shutter", Float) = 0
        _LensBlood ("Lens Blood", Float) = 0
        _NoiseOffset ("Noise Offset", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        Pass
        {
            Name "BodycamLens"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);
            TEXTURE2D(_LensBloodTex);
            SAMPLER(sampler_LensBloodTex);

            CBUFFER_START(UnityPerMaterial)
                float _K1, _K2, _CA, _Vignette, _Grain, _Sharpen, _Roll, _LensBlood;
                float4 _NoiseOffset;
            CBUFFER_END

            half3 Src(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 c = i.texcoord - 0.5;
                float2 aspect = float2(_ScreenParams.x / _ScreenParams.y, 1.0);
                float r2 = dot(c * aspect, c * aspect) / dot(0.5 * aspect, 0.5 * aspect);

                // Barrel/fisheye projection, normalized so all four corners remain on-screen.
                float radial = 1.0 + _K1 * r2 + _K2 * r2 * r2;
                float2 uv = 0.5 + c * radial / (1.0 + _K1 + _K2);
                uv.x += _Roll * c.y;

                float2 ca = c * (_CA * r2);
                half3 middle = Src(uv);
                half3 colour = half3(Src(uv + ca).r, middle.g, Src(uv - ca).b);

                // Sensor-style edge sharpening, deliberately modest to preserve mobile readability.
                float2 px = 1.0 / _ScreenParams.xy;
                half neighbours = sqrt(max(Src(uv + float2(px.x, 0)).g, 0)) +
                                  sqrt(max(Src(uv - float2(px.x, 0)).g, 0)) +
                                  sqrt(max(Src(uv + float2(0, px.y)).g, 0)) +
                                  sqrt(max(Src(uv - float2(0, px.y)).g, 0));
                half3 linearColour = sqrt(max(colour, 0));
                linearColour += (sqrt(max(middle.g, 0)) - neighbours * 0.25) * _Sharpen;

                // High-frequency sensor grain is stronger in dark regions.
                float2 noiseUv = i.texcoord * _ScreenParams.xy / 256.0 + _NoiseOffset.xy;
                half noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, noiseUv).r - 0.5;
                half luma = dot(linearColour, half3(0.2126, 0.7152, 0.0722));
                linearColour += noise * _Grain * (1.0 - 0.75 * luma);

                linearColour = saturate(linearColour);
                half3 outputColour = linearColour * linearColour;
                outputColour *= 1.0 - _Vignette * smoothstep(0.3, 1.0, r2);

                half4 blood = SAMPLE_TEXTURE2D(_LensBloodTex, sampler_LensBloodTex, i.texcoord);
                outputColour = lerp(outputColour, blood.rgb, blood.a * _LensBlood);
                return half4(outputColour, 1.0);
            }
            ENDHLSL
        }
    }
}
