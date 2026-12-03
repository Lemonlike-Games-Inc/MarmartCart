// MarmartFX speed blur: radial zoom blur centred on the boosting player's cart.
// The cart area stays sharp; the rest of the scene smears outward, like it is rushing past.
Shader "Hidden/MarmartFX/SpeedBlur"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "SpeedBlur"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 _SpeedBlur; // x strength, yz centre (uv), w sharp radius
            float4 _HitFlash;  // rgb colour, a amount (strongest at the screen edges)

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                float2 d = uv - _SpeedBlur.yz;
                float aspect = _ScreenParams.x / max(_ScreenParams.y, 1.0);
                float dist = length(d * float2(aspect, 1.0));
                float m = smoothstep(_SpeedBlur.w, _SpeedBlur.w + 0.4, dist);
                float amt = _SpeedBlur.x * m;
                // Sample back toward the centre: stretches the image outward (zoom blur).
                half4 c = 0;
                const int N = 12;
                [unroll] for (int k = 0; k < N; k++)
                {
                    float t = k / (float)(N - 1);
                    c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv - d * amt * t);
                }
                c /= N;
                float2 e = i.texcoord * 2.0 - 1.0;
                float edge = saturate(dot(e, e) * 0.5);
                c.rgb = lerp(c.rgb, _HitFlash.rgb, saturate(_HitFlash.a * (0.35 + 0.65 * edge)));
                return c;
            }
            ENDHLSL
        }
    }
}
