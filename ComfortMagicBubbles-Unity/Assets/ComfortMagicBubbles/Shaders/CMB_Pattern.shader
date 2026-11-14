// ComfortMagicBubbles - procedural bubble patterns (own work, no third-party textures).
// _Pattern: 0 Stardust (thin shell of stars + lines), 1 Stardust Dense (every star + lines), 2 Clear Sky (stars, no lines), 3 Hex, 4 Cage, 5 Comb,
// 6 Outline only, 7 Glass (the game's bubble below 100 % reflection, 2026-11-14: the background tinted in _Color at _Opacity, rim and reflection;
// no lighting at all, so no highlight points).
// Built-in pipeline. Pass 1 refracts the background (only when _Distortion > 0; 0 = distortion-free),
// pass 2 adds the pattern, the rim and the environment reflection in the player's colour.
Shader "ComfortMagicBubbles/Pattern"
{
    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.3, 0.7, 1, 1)
        _Opacity ("Opacity", Range(0, 1)) = 1
        _Pattern ("Pattern (0 Stardust, 1 Dense, 2 Clear Sky, 3 Hex, 4 Cage, 5 Comb, 6 Outline, 7 Glass)", Range(0, 7)) = 0
        _Strength ("Pattern strength", Range(0, 2)) = 1
        _Speed ("Animation speed", Range(0, 4)) = 1
        _Density ("Pattern density (higher = larger, fewer)", Range(0.25, 4)) = 1
        _RimPower ("Rim power", Range(0.5, 8)) = 3
        _RimStrength ("Rim strength", Range(0, 2)) = 1
        _Reflection ("Reflection", Range(0, 1)) = 0.5
        _Distortion ("Distortion (0 = distortion-free)", Range(0, 0.3)) = 0
        _BackgroundStars ("Background stars", Range(0, 1)) = 1
        _MilkyWay ("Milky way band", Range(0, 1)) = 1
        _Links ("Constellation lines", Range(0, 1)) = 1
        _Twinkle ("Star twinkle", Range(0, 2)) = 1
        _GlassTint ("Glass: how strongly the background takes the colour", Range(0, 1)) = 0.05
        _GlassGlow ("Glass: soft glow in the colour", Range(0, 1)) = 0.4
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        GrabPass { "_CMBGrab" }

        // Pass 1: the refractive layer. Skipped completely while distortion is 0.
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _CMBGrab;
            fixed4 _Color;
            float _Opacity, _Distortion, _Pattern, _GlassTint;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float4 grab : TEXCOORD0; float3 wn : TEXCOORD1; float3 dir : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.grab = ComputeGrabScreenPos(o.pos);
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.dir = normalize(v.vertex.xyz);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                bool glass = _Pattern > 6.5;
                if (!glass) clip(_Distortion - 0.0005);
                float t = _Time.y;
                float2 wave = float2(sin(i.dir.x * 4 + t * 0.9) + sin(i.dir.y * 6 - t * 0.7), cos(i.dir.z * 5 + t * 0.8) + cos(i.dir.x * 7 + t * 0.5)) * 0.25;
                float2 offset = (mul((float3x3)UNITY_MATRIX_V, normalize(i.wn)).xy + wave) * _Distortion;
                float2 uv = i.grab.xy / i.grab.w + offset;
                fixed3 bg = tex2D(_CMBGrab, uv).rgb;
                // Glass: what is behind the bubble, seen through glass of the bubble's colour (multiplied, so it tints and never turns milky).
                if (glass) return fixed4(bg * lerp(fixed3(1, 1, 1), _Color.rgb, _GlassTint), saturate(_Opacity));
                return fixed4(bg, saturate(_Opacity * 0.85));
            }
            ENDCG
        }

        // Pass 2: pattern + rim + reflection, additive.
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
            float _Opacity, _Pattern, _Strength, _Speed, _Density, _RimPower, _RimStrength, _Reflection;
            float _BackgroundStars, _MilkyWay, _Links, _Twinkle, _GlassGlow;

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

            // mode 0 Stardust: stars + constellation lines on the surface, thin shell of stars.
            // mode 1 Dense: the same, every star of the neighbourhood (many more stars).
            // mode 2 Clear Sky: stars only, no constellation lines.
            float stardust(float3 dir, int mode)
            {
                float t = _Time.y;
                float R = 5.0 / _Density;
                float3 p = rotY(dir, t * 0.05 * _Speed) * R;
                float3 d = normalize(p);
                float3 c = floor(p), f = frac(p);
                float star = 0, link = 0;
                for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                for (int z = -1; z <= 1; z++)
                {
                    float3 o = float3(x, y, z), id = c + o;
                    float3 h = hash33(id);
                    float tw = 1 + _Twinkle * 0.45 * sin(t * (1 + h.x * 3) + h.y * 6.2831);
                    float3 h2 = hash33(id + 7.7);
                    float3 axis = h2.y < 0.33 ? float3(1, 0, 0) : (h2.y < 0.66 ? float3(0, 1, 0) : float3(0, 0, 1));
                    float3 nb = id + axis + hash33(id + axis);
                    if (mode == 2)
                    {
                        // Clear Sky: stars in the 3D cells that the surface cuts, calm, no lines
                        star += smoothstep(0.2 * (0.5 + h.z), 0, length(f - (o + h))) * tw * 1.6;
                    }
                    else
                    {
                        // stars are projected onto the sphere so the lines between them lie ON the surface
                        float3 us = normalize(id + h);
                        float shell = mode == 0 ? step(abs(length(id + h) - R), 0.35) : 1.0;
                        star += smoothstep(0.2 * (0.5 + h.z), 0, length(d - us) * R) * tw * 1.6 * shell;
                        if (h2.x < (mode == 0 ? 0.9 : 0.55) && shell > 0)
                        {
                            float3 us2 = normalize(nb);
                            float3 pa = d - us, ba = us2 - us;
                            float hh = saturate(dot(pa, ba) / (dot(ba, ba) + 1e-5));
                            float shell2 = mode == 0 ? step(abs(length(nb) - R), 0.35) : 1.0;
                            link += smoothstep(0.06, 0, length(pa - ba * hh) * R) * 0.8 * shell2;
                        }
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
                float3 n = normalize(i.wn), v = normalize(i.wv);
                float pattern;
                if (_Pattern < 0.5) pattern = stardust(dir, 0);
                else if (_Pattern < 1.5) pattern = stardust(dir, 1);
                else if (_Pattern < 2.5) pattern = stardust(dir, 2);
                else if (_Pattern < 3.5) pattern = hexes(dir);
                else if (_Pattern < 4.5) pattern = cage(dir);
                else if (_Pattern < 5.5) pattern = comb(dir);
                else pattern = 0; // 6 Outline only / 7 Glass: nothing on the surface, just the rim below

                // Outline only (6): a thinner rim and no reflection on the inside, so nothing is left on the surface.
                // Glass (7): the tint is drawn by pass 1; here only a soft rim (the game's bubble edge) and the reflection.
                bool outline = _Pattern > 5.5 && _Pattern < 6.5;
                bool glass = _Pattern > 6.5;
                float fres = pow(1 - saturate(dot(n, v)), outline ? _RimPower * 2.0 : _RimPower);
                float intensity = pattern * _Strength + fres * _RimStrength * (glass ? 0.5 : 1.0) + (glass ? _GlassGlow : 0.0);

                // environment reflection (the game's reflection probe), strongest at the rim
                half4 probe = UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, reflect(-v, n), 1);
                float3 env = DecodeHDR(probe, unity_SpecCube0_HDR);
                float3 reflected = env * ((outline ? 0.0 : 0.15) + 0.85 * fres) * _Reflection;

                float3 col = _Color.rgb * intensity + reflected;
                float alpha = saturate(max(intensity, dot(reflected, 0.33))) * _Opacity * _Color.a;
                return fixed4(col, alpha);
            }
            ENDCG
        }
    }
}
