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
            float4 _LineColor; // rgb colour, a opacity
            float4 _LineShape; // x start (0 = cart, 1 = edge of the view), y lines around the view, z width, w shots per second
            float _LineShades; // how much lighter the lightest line is

            float Hash(float n) { return frac(sin(n * 127.1) * 43758.5453); }

            // Manga speed lines: wedges that point at the cart and shoot outward, each at its own moment.
            // x = how much of the line covers this pixel, y = shade of this line.
            half2 EdgeLine(float2 uv, float2 d, float aspect)
            {
                // 0 at the cart, 1 where this direction leaves the view.
                float2 room = d > 0 ? 1 - _SpeedBlur.yz : _SpeedBlur.yz;
                float t = max(abs(d.x) / max(room.x, 0.001), abs(d.y) / max(room.y, 0.001));

                float around = (atan2(d.y, d.x * aspect) / 6.2831853 + 0.5) * _LineShape.y;
                float id = min(floor(around), _LineShape.y - 1);
                float across = abs(frac(around) - 0.5) * 2;

                float shots = _Time.y * _LineShape.w * lerp(0.7, 1.3, Hash(id + 3.7)) + Hash(id) * 10;
                float shot = frac(shots);
                float random = Hash(id * 1.7 + floor(shots) * 13.1);

                // The tip runs from the start to the edge. Some shots stay away, so the ring is uneven.
                float tip = lerp(_LineShape.x + 0.25 * random * (1 - _LineShape.x), 1.0, shot * shot);
                float grow = saturate((t - tip) / max(1 - _LineShape.x, 0.001));
                float width = _LineShape.z * lerp(0.4, 1.0, random) * sqrt(grow);
                float soft = fwidth(around) * 2 + 0.02;
                half a = smoothstep(width + soft, width - soft, across) * step(0.0001, grow);
                return half2(a * smoothstep(0.0, 0.12, shot) * step(0.3, random), Hash(id * 2.3 + 5.1) * _LineShades);
            }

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
                if (_LineColor.a > 0.001)
                {
                    half2 l = EdgeLine(uv, d, aspect);
                    c.rgb = lerp(c.rgb, lerp(_LineColor.rgb, 1, l.y), _LineColor.a * l.x);
                }
                float2 e = i.texcoord * 2.0 - 1.0;
                float edge = saturate(dot(e, e) * 0.5);
                c.rgb = lerp(c.rgb, _HitFlash.rgb, saturate(_HitFlash.a * (0.35 + 0.65 * edge)));
                return c;
            }
            ENDHLSL
        }
    }
}
