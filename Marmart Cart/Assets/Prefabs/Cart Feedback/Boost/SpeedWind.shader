// Wind lines over the leading cart and along its chain during Speed Up. CartSpeedWind builds the lines as one
// mesh (offsets from a path) and sends the path as world points. The vertex shader bends the mesh along the path
// and turns each line to the camera; the fragment shader moves long tapered streaks along it.
// Drawn by MarmartFXPostFXFeature, after post-processing.
Shader "Marmart/Cart Feedback/Speed Wind"
{
    Properties
    {
        [HideInInspector] _WindColor ("Color", Color) = (1, 1, 1, 0)
        [HideInInspector] _WindCore ("White Core", Float) = 0.5
        [HideInInspector] _WindStreak ("Travelled, Per Metre, Length, Width", Vector) = (0, 0.15, 0.5, 0.1)
        [HideInInspector] _WindLength ("Tail, Total", Vector) = (8, 11, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+12" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "SpeedWind"
            Tags { "LightMode" = "MarmartFXOverlay" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Same number as in CartSpeedWind.
            #define PATH_POINTS 24

            CBUFFER_START(UnityPerMaterial)
                half4 _WindColor;
                float4 _WindStreak;
                float4 _WindLength;
                float _WindCore;
            CBUFFER_END

            float4 _WindPath[PATH_POINTS];

            // offset: sideways and up from the path. slope: how fast those change per metre.
            // data: side of the line (-1 or 1), metres on the cart, share of the tail, random number of the line.
            struct Attributes { float4 offset : POSITION; float3 slope : NORMAL; float4 data : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 data : TEXCOORD0; };

            float3 PathPoint(int i) { return _WindPath[clamp(i, 0, PATH_POINTS - 1)].xyz; }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float metres = v.data.y + v.data.z * _WindLength.x;

                // Smooth curve through the path points (Catmull-Rom), with its direction.
                float scaled = metres / _WindLength.y * (PATH_POINTS - 1);
                int i = clamp((int)scaled, 0, PATH_POINTS - 2);
                float t = scaled - i;
                float3 a = PathPoint(i - 1), b = PathPoint(i), c = PathPoint(i + 1), d = PathPoint(i + 2);
                float3 position = 0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
                float3 back = (c - a) + 2 * (2 * a - 5 * b + 4 * c - d) * t + 3 * (3 * b - a - 3 * c + d) * t * t;
                back = normalize(float3(back.x, 0, back.z) + float3(0, 0, 1e-5));

                float3 right = float3(-back.z, 0, back.x);
                position += right * v.offset.x + float3(0, v.offset.y, 0);

                float3 direction = back + right * v.slope.x + float3(0, v.slope.y, 0);
                float3 side = normalize(cross(direction, UNITY_MATRIX_V[2].xyz));
                position += side * (v.data.x * 0.5 * _WindStreak.w * lerp(1.0, 0.6, v.data.z));

                o.positionCS = TransformWorldToHClip(position);
                o.data = float4(v.data.x, metres, v.data.z, v.data.w);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // 0 at the front end of a streak, 1 at its back end.
                float along = frac(i.data.y * _WindStreak.y - _WindStreak.x + i.data.w);
                float streak = saturate((along - (1 - _WindStreak.z)) / _WindStreak.z);

                // Pointed at both ends, widest near the front, like a brush stroke.
                float width = smoothstep(0.0, 0.3, streak) * pow(1 - streak, 0.7);
                float edge = abs(i.data.x);
                float soft = fwidth(i.data.x) + 0.05;
                half alpha = smoothstep(width + soft, width - soft, edge) * step(0.001, streak);

                // Starts right at the head of the cart. Every line ends at its own place.
                float end = lerp(0.75, 1.0, frac(i.data.w * 7.3));
                alpha *= smoothstep(0.0, 0.35, i.data.y) * smoothstep(end, end * 0.7, i.data.z);

                // White core, player colour at the edge, so a line shows on a bright and on a dark floor.
                float core = width * _WindCore;
                half white = smoothstep(core + soft, core - soft, edge);
                return half4(lerp(_WindColor.rgb, 1, white), _WindColor.a * alpha);
            }
            ENDHLSL
        }
    }
}
