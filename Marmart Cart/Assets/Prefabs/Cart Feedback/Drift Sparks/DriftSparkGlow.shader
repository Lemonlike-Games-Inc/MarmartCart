// One glowing drift spark: a hot centre, a solid dot in the particle colour and a soft halo around it.
// The halo is painted here because these sparks are drawn after post-processing, where Bloom cannot reach them.
// CartDriftSparks sets the values per renderer from CartDriftSparkProfile.
Shader "Marmart/Cart Feedback/Drift Spark Glow"
{
    Properties
    {
        _DotSize ("Dot Size (share of the sprite)", Range(0.1, 1)) = 1
        _Halo ("Halo Strength", Range(0, 1)) = 0
        _HotCenter ("Hot Center", Range(0, 1)) = 0
        _HotColor ("Hot Color", Color) = (1, 0.96, 0.78, 1)
        _HaloLight ("Halo Light (0 = paint, 1 = light)", Range(0, 1)) = 0.5
        _Pull ("Pull To Camera (m)", Float) = 1.1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "DriftSparkGlow"
            // Drawn by MarmartFXPostFXFeature.
            Tags { "LightMode" = "MarmartFXOverlay" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _HotColor;
                half _DotSize;
                half _Halo;
                half _HotCenter;
                half _HaloLight;
                float _Pull;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                // Closer to the camera without moving on screen (orthographic), so the floor does not cut the halo in half.
                float3 positionVS = TransformWorldToView(TransformObjectToWorld(v.positionOS.xyz));
                positionVS.z += _Pull;
                o.positionCS = TransformWViewToHClip(positionVS);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half r = length(i.uv * 2 - 1);
                half d = r / _DotSize;

                half spark = 1 - smoothstep(0.5h, 1.0h, d);
                half center = (1 - smoothstep(0.0h, 0.75h, d)) * _HotCenter;

                half halo = saturate(1 - r);
                halo *= halo * _Halo * (1 - spark);

                half3 color = lerp(i.color.rgb, _HotColor.rgb, center) * spark + i.color.rgb * halo;
                half alpha = spark + halo * (1 - _HaloLight);
                return half4(color, alpha) * i.color.a;
            }
            ENDHLSL
        }
    }
}
