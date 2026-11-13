// ComfortMagicBubbles - procedural bubble patterns (own work, no third-party textures).
// One shader for every pattern: 0 Stardust, 1 Hex, 2 Cage, 3 Comb. Built-in pipeline, additive, distortion-free.
Shader "ComfortMagicBubbles/Pattern"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.3, 0.7, 1, 1)
        _Opacity ("Opacity", Range(0, 1)) = 1
        _Pattern ("Pattern (0 Stardust, 1 Hex, 2 Cage, 3 Comb)", Range(0, 3)) = 0
        _Strength ("Pattern strength", Range(0, 2)) = 1
        _Speed ("Animation speed", Range(0, 4)) = 1
        _Density ("Pattern density (higher = larger, fewer)", Range(0.25, 4)) = 1
        _RimPower ("Rim power", Range(0.5, 8)) = 3
        _RimStrength ("Rim strength", Range(0, 2)) = 1
        _BackgroundStars ("Background stars", Range(0, 1)) = 1
        _MilkyWay ("Milky way band", Range(0, 1)) = 1
        _Links ("Constellation lines", Range(0, 1)) = 1
        _Twinkle ("Star twinkle", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Opacity, _Pattern, _Strength, _Speed, _Density, _RimPower, _RimStrength;
            float _BackgroundStars, _MilkyWay, _Links, _Twinkle;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;   // direction from the sphere centre (object space)
                float3 wn : TEXCOORD1;
                float3 wv : TEXCOORD2;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = normalize(v.vertex.xyz);
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.wv = WorldSpaceViewDir(v.vertex);
                return o;
            }

            float3 hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float3 rotY(float3 d, float a)
            {
                float s = sin(a), c = cos(a);
                return float3(c * d.x + s * d.z, d.y, -s * d.x + c * d.z);
            }

            // Constellations: one star per cell, lines between neighbouring stars, big stars twinkle.
            float stardust(float3 dir)
            {
                float t = _Time.y;
                float R = 5.0 / _Density;
                float3 p = rotY(dir, t * 0.05 * _Speed) * R;
                float3 d = normalize(p);
                float3 c = floor(p);
                float star = 0, link = 0;
                for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                for (int z = -1; z <= 1; z++)
                {
                    float3 o = float3(x, y, z), id = c + o;
                    float3 h = hash33(id);
                    // every star is projected onto the sphere so lines between stars lie ON the surface
                    float3 us = normalize(id + h);
                    float shell = step(abs(length(id + h) - R), 0.35);
                    float tw = 1 + _Twinkle * 0.45 * sin(t * (1 + h.x * 3) + h.y * 6.2831);
                    star += smoothstep(0.2 * (0.5 + h.z), 0, length(d - us) * R) * tw * 1.6 * shell;
                    float3 h2 = hash33(id + 7.7);
                    if (h2.x < 0.9 && shell > 0)
                    {
                        float3 axis = h2.y < 0.33 ? float3(1, 0, 0) : (h2.y < 0.66 ? float3(0, 1, 0) : float3(0, 0, 1));
                        float3 sp2 = id + axis + hash33(id + axis);
                        float3 us2 = normalize(sp2);
                        float3 pa = d - us, ba = us2 - us;
                        float hh = saturate(dot(pa, ba) / (dot(ba, ba) + 1e-5));
                        link += smoothstep(0.06, 0, length(pa - ba * hh) * R) * 0.8 * step(abs(length(sp2) - R), 0.35);
                    }
                }
                float v = star + link * _Links;

                // tiny background stars
                float3 q = rotY(dir, t * 0.03 * _Speed) * 38.0;
                float3 qc = floor(q);
                float3 qh = hash33(qc);
                float tiny = step(0.78, qh.x) * smoothstep(0.26, 0, length(frac(q) - qh.yzx));
                tiny *= 1 + _Twinkle * 0.5 * sin(t * (2 + qh.z * 5) + qh.y * 40);
                v += tiny * 0.8 * _BackgroundStars;

                // tilted ribbon of clustered stars, soft edged, uneven
                float3 n = normalize(float3(0.35, 1, 0.2));
                float3 r = rotY(dir, t * 0.02 * _Speed);
                float band = exp(-pow(dot(r, n) / 0.22, 2));
                float3 mq = r * 90.0;
                float3 mh = hash33(floor(mq));
                float cluster = hash33(floor(r * 6.0)).x;
                float dust = step(0.55 - 0.3 * cluster, mh.x) * smoothstep(0.2, 0, length(frac(mq) - mh.yzx));
                v += (dust * 0.9 + 0.12 * band) * band * _MilkyWay;
                return v;
            }

            float cage(float3 dir)
            {
                float lon = atan2(dir.x, dir.z) * 0.15915 + 0.5 + _Time.y * 0.01 * _Speed;
                float lat = asin(clamp(dir.y, -1, 1)) * 0.31831 + 0.5;
                float n = 10.0 / _Density;
                float lx = abs(frac(lon * n * 2) - 0.5), ly = abs(frac(lat * n) - 0.5);
                return smoothstep(0.07, 0, min(lx, ly) * 0.5) * (0.7 + 0.3 * sin(_Time.y * _Speed + lat * 20));
            }

            float hexDist(float2 p) { p = abs(p); return max(dot(p, float2(0.5, 0.866)), p.x); }

            float hexes(float3 dir)
            {
                float lon = atan2(dir.x, dir.z) * 0.15915 + 0.5 + _Time.y * 0.01 * _Speed;
                float lat = asin(clamp(dir.y, -1, 1)) * 0.31831 + 0.5;
                float n = 9.0 / _Density;
                float2 uv = float2(lon * n * 2, lat * n);
                float2 r = float2(1, 1.732), h = r * 0.5;
                float2 a = fmod(uv, r) - h, b = fmod(uv - h, r) - h;
                float2 gv = dot(a, a) < dot(b, b) ? a : b;
                float2 id = uv - gv;
                float edge = 0.5 - hexDist(gv);
                float shimmer = 0.55 + 0.45 * sin(_Time.y * _Speed * 1.5 + hash33(float3(id, 1)).x * 6.2831);
                return smoothstep(0.06, 0, edge) * 0.9 + smoothstep(0.5, 0, edge) * 0.12 * shimmer;
            }

            float comb(float3 dir)
            {
                float3 p = rotY(dir, _Time.y * 0.04 * _Speed) * (4.0 / _Density);
                float3 c = floor(p), f = frac(p);
                float d1 = 9, d2 = 9;
                for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                for (int z = -1; z <= 1; z++)
                {
                    float3 o = float3(x, y, z);
                    float3 h = hash33(c + o);
                    float3 mv = 0.5 + 0.5 * sin(_Time.y * _Speed * 0.6 + 6.2831 * h);
                    float d = length(o + mv - f);
                    if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                }
                return smoothstep(0.1, 0, d2 - d1) + 0.1 * smoothstep(0.7, 0, d1);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float pattern;
                if (_Pattern < 0.5) pattern = stardust(dir);
                else if (_Pattern < 1.5) pattern = hexes(dir);
                else if (_Pattern < 2.5) pattern = cage(dir);
                else pattern = comb(dir);

                float fres = pow(1 - saturate(dot(normalize(i.wn), normalize(i.wv))), _RimPower);
                float intensity = pattern * _Strength + fres * _RimStrength;
                return fixed4(_Color.rgb * intensity, saturate(intensity) * _Opacity * _Color.a);
            }
            ENDCG
        }
    }
}
