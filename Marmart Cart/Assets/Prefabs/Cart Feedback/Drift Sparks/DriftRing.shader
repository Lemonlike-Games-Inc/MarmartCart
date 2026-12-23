// Drift ring: one greyscale texture, two-tone colour. The particle colour fills the shape and the bright
// middle of the texture turns into a light, hot core. Solid rather than glowing, so the colour holds on a
// bright floor. Drawn by MarmartFXPostFXFeature after post-processing, like the sparks.
Shader "Marmart/Cart Feedback/Drift Ring"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Shape (greyscale)", 2D) = "black" {}
        _Edge ("Edge (lower = fuller shape)", Range(0.02, 1)) = 0.3
        _CoreStart ("Core Start (lower = bigger core)", Range(0, 1)) = 0.55
        _CoreLight ("Core Light", Range(0, 1)) = 0.62
        _Glow ("Glow", Range(0, 1)) = 0.2
        _Pull ("Pull To Camera (m)", Float) = 0.7
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "DriftRing"
            Tags { "LightMode" = "MarmartFXOverlay" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Edge;
                half _CoreStart;
                half _CoreLight;
                half _Glow;
                float _Pull;
            CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                // Closer to the camera without moving on screen (orthographic), so the floor does not cut sprites in half.
                float3 positionVS = TransformWorldToView(TransformObjectToWorld(v.positionOS.xyz));
                positionVS.z += _Pull;
                o.positionCS = TransformWViewToHClip(positionVS);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half shape = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).r;
                half alpha = smoothstep(0.02h, _Edge, shape) * i.color.a;
                half core = smoothstep(_CoreStart, 1.0h, shape);
                half3 color = lerp(i.color.rgb, saturate(i.color.rgb + _CoreLight), core);
                return half4(color * alpha, alpha * (1.0h - _Glow));
            }
            ENDHLSL
        }
    }
}
