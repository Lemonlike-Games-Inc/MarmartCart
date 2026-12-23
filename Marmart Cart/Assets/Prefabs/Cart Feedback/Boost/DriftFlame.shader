// Fire on a rear wheel during the drift burst and Speed Up. One quad: the vertex shader stretches it along the object's
// forward axis and turns it to the camera; the fragment shader draws the fire in three flat tones with a soft
// rim. CartWheelFlames sets size and colours per renderer. Drawn by MarmartFXPostFXFeature, after post-processing.
Shader "Marmart/Cart Feedback/Drift Flame"
{
    Properties
    {
        _Rim ("Soft Rim", Range(0, 1)) = 0.45
        _Pull ("Pull To Camera (m)", Float) = 0.8
        [HideInInspector] _FlameSize ("Length, Width", Vector) = (2, 1, 0, 0)
        [HideInInspector] _HotColor ("Hot Color", Color) = (1, 0.96, 0.78, 1)
        [HideInInspector] _FlameColor ("Color", Color) = (1, 0.4, 0, 1)
        [HideInInspector] _FlameMix ("Mix", Color) = (1, 0.6, 0.1, 1)
        [HideInInspector] _FlamePhase ("Phase", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+15" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "DriftFlame"
            Tags { "LightMode" = "MarmartFXOverlay" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _HotColor;
                half4 _FlameColor;
                half4 _FlameMix;
                float4 _FlameSize;
                float _FlamePhase;
                float _Pull;
                half _Rim;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float along = v.positionOS.y + 0.5;
                float across = v.positionOS.x * 2;

                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                float3 axis = normalize(TransformObjectToWorldDir(float3(0, 0, 1)));
                float3 view = UNITY_MATRIX_V[2].xyz;
                float3 side = normalize(cross(axis, view));

                // A little of the fire sits in front of the wheel, so it wraps around it.
                float3 positionWS = origin + axis * ((along - 0.1) * _FlameSize.x) + side * (across * 0.5 * _FlameSize.y) + view * _Pull;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = float2(across, along);
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float y = i.uv.y;
                float big = Noise(float2(i.uv.x * 1.2 + _FlamePhase * 0.3, y * 2.2 - _FlamePhase)) - 0.5;
                float small = Noise(float2(i.uv.x * 3.5, y * 5 - _FlamePhase * 1.7) + 9.3) - 0.5;

                // Round at the wheel, pointed at the end, and it sways more toward the end.
                float x = i.uv.x + big * 0.9 * y;
                float shape = sqrt(saturate(y / 0.2)) * pow(saturate(1 - y), 0.75) * 0.72;
                float f = shape - abs(x) + (small * 0.7 + big * 0.3) * y * 0.8;
                f *= step(0.001, shape);

                half body = smoothstep(0.0, 0.05, f);
                half mid = smoothstep(0.16, 0.22, f);
                half hot = smoothstep(0.34, 0.42, f);
                half rim = smoothstep(-0.3, 0.0, f) * _Rim * (1 - body) * smoothstep(1.0, 0.75, abs(i.uv.x)) * smoothstep(0.0, 0.08, y) * smoothstep(1.0, 0.85, y);

                half3 color = lerp(lerp(_FlameColor.rgb, _FlameMix.rgb, mid), _HotColor.rgb, hot);
                return half4(color * body + _FlameColor.rgb * rim, body + rim * 0.5);
            }
            ENDHLSL
        }
    }
}
