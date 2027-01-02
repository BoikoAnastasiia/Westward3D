// Everything in the yard: a painted detail texture over the vertex colour. The same texture gives relief, so light plays on every board and stone.
Shader "Westward/Painted"
{
    Properties
    {
        [NoScaleOffset] _Detail ("Detail", 2D) = "gray" {}
        [NoScaleOffset] _Photo ("Photo of the surface", 2D) = "gray" {}
        [NoScaleOffset] _Bumps ("Its normals", 2D) = "bump" {}
        [NoScaleOffset] _Gloss ("Its shade, roughness and metal", 2D) = "white" {}
        [NoScaleOffset] _Sand ("Dust over the ground", 2D) = "gray" {}
        [NoScaleOffset] _SandBumps ("Its normals", 2D) = "bump" {}
        [NoScaleOffset] _Deep ("Folds, cracks or moss: slope, shade, mask", 2D) = "gray" {}
        _DeepTile ("Metres in one tile of them, shift", Vector) = (1, 1, 0, 0)
        _Deepness ("How deep they are", Range(0, 2)) = 1
        _Aged ("How much paint is gone, how stained is the cloth", Range(0, 1)) = 0.3
        _Mean ("Mean colour of the photo, linear", Vector) = (0.2, 0.2, 0.2, 1)
        _Tint ("Keep our colour", Range(0, 1)) = 0
        _Grime ("Dirt and streaks", Range(0, 1)) = 0
        _Corner ("Photo ground: x, z, radius, soft edge", Vector) = (0, 0, 0, 1)
        _Tile ("Metres in one tile", Vector) = (2, 2, 0, 0)
        _Strength ("Detail strength", Range(0, 1.5)) = 0.8
        _Mortar ("Mortar colour", Color) = (0.7, 0.62, 0.52, 1)
        _Wrap ("Soft light", Range(0, 1)) = 0.2
        _Relief ("Relief in metres", Range(0, 0.1)) = 0.004
        _Rough ("Roughness", Range(0.05, 1)) = 0.8
        _Metal ("Metal", Range(0, 1)) = 0
        _Through ("Light through the leaf", Range(0, 1)) = 0
        _Glow ("Glow", Range(0, 3)) = 0
        _Sway ("Wind", Range(0, 1)) = 0
        _Foot ("Earthy foot", Range(0, 1)) = 1
        _Moss ("Moss on old boards", Range(0, 1)) = 0.25
        [NoScaleOffset] _Cobble ("Stones of the market: slope, tone, height", 2D) = "gray" {}
        _Worn ("Rubbed edges of leather and cloth", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _Surface ("Surface", Float) = 0
        _Mask ("Cut by the picture", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #pragma target 3.5
        #pragma shader_feature_local _ _SURFACE_GROUND _SURFACE_FACE _SURFACE_HAIR
        #pragma shader_feature_local _ _PHOTO _ROCK _FUR _SPRIG _TIPS
        #pragma shader_feature_local _ _DEEP _AGED _SIGN _ROT _WEAR
        #if defined(_TIPS)
            #define _FUR 1
        #endif
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
        #include "Air.hlsl"

        TEXTURE2D(_Detail); SAMPLER(sampler_Detail);
        TEXTURE2D(_Photo); SAMPLER(sampler_Photo); TEXTURE2D(_Bumps); SAMPLER(sampler_Bumps); TEXTURE2D(_Gloss); SAMPLER(sampler_Gloss); TEXTURE2D(_Sand); TEXTURE2D(_SandBumps); TEXTURE2D(_Deep); TEXTURE2D(_Cobble);
        CBUFFER_START(UnityPerMaterial)
            float4 _Tile, _Mean, _Corner, _DeepTile; half4 _Mortar; float _Tint, _Grime, _Strength, _Wrap, _Relief, _Rough, _Metal, _Through, _Glow, _Sway, _Foot, _Cull, _Surface, _Mask, _Worn, _Deepness, _Aged, _Moss;
        CBUFFER_END

        struct Input
        {
            float4 position : POSITION; float3 normal : NORMAL; half4 color : COLOR;
            float2 uv : TEXCOORD0; float4 land : TEXCOORD1;
        };
        struct Drawn
        {
            float4 clip : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float2 uv : TEXCOORD2;
            half4 color : COLOR; float4 land : TEXCOORD3;
        };

        float3 Wind(float3 p, half bend)
        {
            float t = _Time.y;
            float gust = sin(p.x * 0.35 + p.z * 0.22 + t * 1.3) + 0.5 * sin(p.x * 1.7 - p.z * 1.1 + t * 2.9);
            p += float3(0.09, 0, 0.05) * gust * bend * _Sway;
            #if defined(_SPRIG)
                // every twig also nods by itself, quicker in a gust
                float3 q = p * 5.3; p += float3(sin(q.x + q.y * 1.3 + t * 3.1), 0.7 * sin(q.z + q.x * 0.9 + t * 3.7), sin(q.y + q.z * 1.2 + t * 2.7)) * 0.035 * saturate(bend * 2) * (0.6 + 0.4 * abs(gust)) * _Sway;
            #endif
            return p;
        }
        /// The leaves tremble inside the picture of a twig, neighbours go different ways. Only the upper half of the sheet: trees and bushes, the flowers below stay whole.
        float2 Tremble(float2 uv, float3 world, half bend)
        {
            float t = _Time.y, gust = 0.55 + 0.45 * sin(world.x * 0.35 + world.z * 0.22 + t * 1.3); float2 w = world.xz * 2.1;
            return uv + float2(sin(uv.y * 210 + w.x + t * 6.3) + 0.6 * sin(uv.x * 260 - t * 8.1 + w.y), sin(uv.x * 190 + w.y + t * 7.1)) * 0.0017 * gust * saturate(bend * 2.2) * step(0.5, uv.y) * _Sway;
        }

        // Forearms and hands of this person: two points and a thickness each.
        float4 _Press[10];

        /// The cloth gives way under a hand and gathers in folds around it. Returns how close the hand is.
        float Dent(inout float3 p, inout float3 n, float3 belongs)
        {
            float near = 0;
            #if !defined(_SURFACE_GROUND) && !defined(_SURFACE_FACE) && !defined(_FUR)
            // All layers of the clothes move the same way, straight to the spine: none of them comes through another.
            float3 spine = _Press[9].xyz - _Press[8].xyz, o = p - _Press[8].xyz; o -= spine * dot(o, spine) / max(1e-4, dot(spine, spine));
            o = normalize(lerp(n, normalize(o + 1e-5), step(0.5, belongs.x))); float face = dot(n, o) < 0 ? -1 : 1;
            for (int i = 0; i < 4; i++)
            {
                float ball = _Press[i * 2].w, soft = saturate(belongs.x + (i < 2 ? belongs.z : belongs.y));
                if (ball < 0.001 || soft < 0.05) continue;
                float3 a = _Press[i * 2].xyz, b = _Press[i * 2 + 1].xyz - a, d = p - a; d -= b * saturate(dot(d, b) / dot(b, b));
                float far = length(d), out1 = dot(d, o);
                if (far > ball * 2.6 || out1 < -ball * 1.6 && far > ball) continue;
                float aside2 = max(0, far * far - out1 * out1), under = aside2 < ball * ball ? out1 + sqrt(ball * ball - aside2) : 0; // down to the lower side of the arm
                under = clamp(under, 0, ball * 1.1) * 0.75; // the upper cloth stays above the lower one
                float ring = far / ball, fold = smoothstep(2.6, 1.5, ring) * smoothstep(0.9, 1.5, ring);
                float3 away = (d - o * out1) / max(1e-4, sqrt(aside2));
                float wave = 0.6 + 0.4 * sin(dot(p, normalize(b)) * 95 + ring * 3);
                p += o * (fold * wave * 0.009 - under) * soft;
                n = normalize(n + away * face * (fold * (ring - 1.7) * 0.9 - step(0.001, under) * 0.5) * soft);
                near = max(near, smoothstep(2.1, 1, ring) * soft);
            }
            #endif
            return near;
        }

        Drawn Vert(Input v)
        {
            Drawn o;
            o.world = Wind(TransformObjectToWorld(v.position.xyz), v.color.a);
            float3 n = TransformObjectToWorldNormal(v.normal); float near = Dent(o.world, n, v.land.xyz);
            o.clip = TransformWorldToHClip(o.world);
            o.normal = n;
            o.uv = v.uv; o.color = v.color; o.land = v.land;
            #if !defined(_SURFACE_GROUND) && !defined(_FUR)
                o.land.w = near;
            #endif
            return o;
        }

        half4 Tex(float2 uv) { return SAMPLE_TEXTURE2D(_Detail, sampler_Detail, uv); }
        half3 S(half r, half g, half b) { return pow(half3(r, g, b) / 255, 2.2); }
        /// Nothing is drawn between the leaves.
        /// The shaft of the well in the town.
        void Hole(float3 world)
        {
            #if defined(_SURFACE_GROUND)
                float2 d = world.xz - float2(14.2, 587.5); clip(dot(d, d) - 0.72);
            #endif
        }
        /// How much hair is here: a lock is thinner to its sides and ends in single hairs of different length. Above zero there is a hair.
        float Lock(float2 uv)
        {
            float across = abs(frac(uv.x / 0.037) * 0.037 / 0.012 - 1), along = uv.y / 0.3; float2 at = uv / _Tile.xy * float2(2.3, 1); float one = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, at).g * 0.65 + SAMPLE_TEXTURE2D(_Detail, sampler_Detail, at * float2(0.43, 0.6)).g * 0.35;
            return one + 0.12 - smoothstep(0.14, 0, along) * 0.45 - smoothstep(0.2, 1.0, along) * 0.72 - smoothstep(0.25, 1, across) * (0.3 + 0.3 * along);
        }
        /// The same for a sheet of a mane or a tail: whole almost to the end, there it parts into soft tufts of single hairs.
        float Sheet(float2 uv)
        {
            float fine = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, float2(uv.x / 0.03, uv.y * 0.9)).g, tuft = SAMPLE_TEXTURE2D(_Detail, sampler_Detail, float2(uv.x / 0.11, uv.y * 0.5)).g;
            return fine * 0.6 + tuft * 0.4 + 0.06 - smoothstep(0.68 + 0.12 * tuft, 1.02, uv.y / 0.3);
        }
        void Cut(float2 uv)
        {
            #if defined(_SPRIG)
                clip(SAMPLE_TEXTURE2D(_Photo, sampler_Photo, uv).a - 0.45);
            #elif defined(_SIGN)
                clip(Tex(uv).a - 0.5);
            #elif defined(_SURFACE_HAIR)
                // A lock: uv.x is its number and the place across it, uv.y goes from the root to the tip. It ends in single hairs.
                if (uv.x > 400) clip(Sheet(uv));
                else if (uv.y > -1) clip(Lock(uv) + 0.03);
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask [_Mask]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION

            /// Turns the normal by the slope of the relief, which is given at this pixel and one pixel to the right and up.
            half3 Bump(float3 world, half3 n, half here, half right, half above, float metres)
            {
                float3 x = ddx(world), y = ddy(world), a = cross(y, n), b = cross(n, x); float size = dot(x, a);
                float3 slope = sign(size) * ((right - here) * a + (above - here) * b) * metres;
                return normalize(abs(size) * n - slope);
            }
            /// Turns the normal by a normal map laid along uv.
            half3 Turned(float3 world, half3 n, float2 uv, half3 map)
            {
                float3 x = ddx(world), y = ddy(world), a = cross(y, n), b = cross(n, x); float2 u = ddx(uv), v = ddy(uv); float size = dot(x, a);
                float3 t = sign(size) * (a * u.x + b * v.x), s = sign(size) * (a * u.y + b * v.y); float big = max(dot(t, t), dot(s, s));
                return big < 1e-20 ? n : normalize((t * map.x + s * map.y) * rsqrt(big) + n * map.z);
            }
            half3 Normals(float2 uv, half k) { half3 m = SAMPLE_TEXTURE2D(_Bumps, sampler_Bumps, uv).xyz * 2 - 1; m.xy *= k; return m; }
            /// The deep layer of the surface: folds of the cloth, cracks of the paint, moss. It lies along uv, so it moves with the thing.
            half4 Deep(float3 world, inout half3 n, float2 uv, half much)
            {
                half4 d = SAMPLE_TEXTURE2D(_Deep, sampler_Photo, uv / _DeepTile.xy + _DeepTile.zw); n = Turned(world, n, uv, half3((d.rg * 2 - 1) * _Deepness * much, 1)); return d;
            }
            half Height(half4 d) { return d.r - d.g * 0.9; }
            half Soil(float2 p) { return Tex(p / 3.1).r * 0.55 + Tex(p.yx / 1.07).r * 0.45; }

            half4 Frag(Drawn i, bool front : SV_IsFrontFace) : SV_Target
            {
                Hole(i.world);
                half3 n = SafeNormalize(i.normal); half oil = 0;
                #if defined(_SURFACE_HAIR)
                    if (!front && (i.uv.y < -1 || i.uv.x > 400)) n = -n; // a lock of a man is lit as a part of the whole head
                #else
                    if (!front && _Surface > 0.5) n = -n;
                #endif
                half3 strand = half3(0, -1, 0);
                half3 paint; half rough = _Rough, hollow = 1, cover = 1, pool = 0;
                float3 px = ddx(i.world), py = ddy(i.world);
                #if defined(_SURFACE_GROUND)
                    // land: distance to a path, to the stream, to the edge of the yard, thickness of the grass
                    half big = Tex(i.world.xz / 23).r, mid = Tex(i.world.zx / 8.3).r, fine = Tex(i.world.xz / 3.1).r;
                    float edge = (big - 0.5) * 3.4 + (mid - 0.5) * 3 + (fine - 0.5) * 1.6;
                    half path = 1 - smoothstep(-0.35, 0.75, abs(i.land.x) - 1.15 + edge * 0.45);
                    half dirt = max(path, 1 - smoothstep(-0.9, 1.1, i.land.z + edge));
                    half green = saturate(smoothstep(0.32, 0.62, i.land.w + edge * 0.16)) * (1 - dirt);
                    half3 bare = lerp(S(176, 138, 98), S(202, 166, 122), big * 0.6 + mid * 0.4);
                    bare = lerp(bare, S(208, 170, 124), dirt * 0.6);
                    half3 grass = lerp(S(134, 128, 72), S(98, 110, 58), smoothstep(0.35, 0.65, mid));
                    grass = lerp(grass, S(170, 146, 86), smoothstep(0.52, 0.75, big));
                    paint = lerp(bare, grass, green * 0.88);
                    paint *= lerp(1, 0.55 + fine * 0.9, 0.55) * lerp(1, 0.75 + mid * 0.5, 0.6);
                    // two wheel ruts along the path
                    // They wander, come together and apart, get lost under dust and are deeper where the earth was wet.
                    float2 g = i.world.xz; half worn = Tex(g / 6.1 + 0.77).r; float drift = 0.16 * sin(g.x * 0.55 + g.y * 0.43) + 0.1 * sin(g.x * 1.1 - g.y * 0.9 + 2), drift2 = 0.13 * sin(g.x * 0.8 + g.y * 0.6 + 4) + 0.06 * sin(g.y * 2.3 + g.x * 1.9);
                    float side1 = i.land.x + drift, rut = abs(abs(side1) - 0.6 + drift2 * (side1 > 0 ? 1 : -0.7)) * (1 + 2.2 * drift2) + (fine - 0.5) * 0.12;
                    half press = smoothstep(0.36, 0.58, worn) * (side1 > 0 ? 1 : 0.35 + 0.65 * smoothstep(0.4, 0.6, mid));
                    paint *= 1 - 0.3 * path * smoothstep(-1.5, 2.5, i.land.z) * (1 - smoothstep(0.06, 0.34, rut)) * press * smoothstep(0.3, 0.55, fine + 0.12);
                    half bank = 1 - smoothstep(2.5, 4.3, i.land.y + edge * 0.35), wet = 1 - smoothstep(2.1, 2.9, i.land.y + edge * 0.12);
                    paint = lerp(paint, S(158, 108, 80) * (0.7 + fine * 0.6), bank * 0.85);
                    paint = lerp(paint, S(96, 62, 46) * (0.8 + fine * 0.4), wet);
                    // trodden earth, small stones, damp shine by the water
                    half grain = Tex(i.world.xz / 1.07).r, stone = smoothstep(0.66, 0.74, Tex(i.world.zx / 0.83).r) * smoothstep(0.5, 0.62, mid) * (1 - green);
                    paint *= lerp(1, 0.62 + grain * 0.76, 0.6); paint = lerp(paint, S(196, 178, 152) * (0.7 + grain * 0.6), stone * 0.6);
                    n = Bump(i.world, n, Soil(i.world.xz), Soil(i.world.xz + px.xz), Soil(i.world.xz + py.xz), 0.03);
                    rough = lerp(0.9, 0.3, wet);
                    #if defined(_PHOTO)
                        // The trial corner: real dry earth under the same colours.
                        half dry0 = (1 - smoothstep(_Corner.z - _Corner.w, _Corner.z, distance(i.world.xz, _Corner.xy) + edge)) * (1 - wet);
                        // Every patch of the ground takes its own piece of the picture, turned its own way: no piece is seen twice.
                        float2 p = i.world.xz / _Tile.xy;
                        float zone = (Tex(i.world.xz / 13.7 + 0.13).r + Tex(i.world.zx / 31).r) * 14;
                        float k = floor(zone), share = frac(zone);
                        float4 t1, t2; sincos(k * 2.4, t1.x, t1.y); sincos(k * 2.4 + 2.4, t2.x, t2.y); t1.zw = frac(float2(k * 0.37, k * 0.71)); t2.zw = frac(float2((k + 1) * 0.37, (k + 1) * 0.71));
                        float2 p1 = float2(p.x * t1.y - p.y * t1.x, p.x * t1.x + p.y * t1.y) + t1.zw, p2 = float2(p.x * t2.y - p.y * t2.x, p.x * t2.x + p.y * t2.y) + t2.zw, dx = ddx(p), dy = ddy(p);
                        #define TURNED(map, smp, q, t) SAMPLE_TEXTURE2D_GRAD(map, smp, q, float2(dx.x * t.y - dx.y * t.x, dx.x * t.x + dx.y * t.y), float2(dy.x * t.y - dy.y * t.x, dy.x * t.x + dy.y * t.y))
                        half3 e1 = TURNED(_Photo, sampler_Photo, p1, t1).rgb, e2 = TURNED(_Photo, sampler_Photo, p2, t2).rgb; half mix1 = smoothstep(0.25, 0.75, share + dot(e2 - e1, half3(1, 1, 1)) * 0.25);
                        half3 b1 = TURNED(_Bumps, sampler_Bumps, p1, t1).xyz * 2 - 1, b2 = TURNED(_Bumps, sampler_Bumps, p2, t2).xyz * 2 - 1; half3 arm = lerp(TURNED(_Gloss, sampler_Gloss, p1, t1).rgb, TURNED(_Gloss, sampler_Gloss, p2, t2).rgb, mix1);
                        half2 m = lerp(half2(b1.x * t1.y + b1.y * t1.x, b1.y * t1.y - b1.x * t1.x), half2(b2.x * t2.y + b2.y * t2.x, b2.y * t2.y - b2.x * t2.x), mix1) * 1.1, m2 = 0;
                        half3 earth = lerp(e1, e2, mix1);
                        // Dust trodden smooth lies over the rough earth in spots.
                        half dust = smoothstep(0.47, 0.6, Tex(i.world.xz / 5.3 + 0.4).r * 0.5 + Tex(i.world.zx / 17).r * 0.35 + fine * 0.15 + dirt * 0.05) * (1 - green) * 0.85; float2 ps = i.world.xz / 2.9;
                        half3 sand = SAMPLE_TEXTURE2D(_Sand, sampler_Photo, ps).rgb / half3(0.16, 0.13, 0.095) * _Mean.rgb; earth = lerp(earth, sand, dust); m = lerp(m, (SAMPLE_TEXTURE2D(_SandBumps, sampler_Bumps, ps).xy * 2 - 1) * 0.8, dust); arm = lerp(arm, half3(1, 0.9, 0), dust);
                        half3 under = lerp(S(184, 148, 108), S(208, 172, 130), big * 0.6 + mid * 0.4); under = lerp(under, S(118, 122, 62), green * 0.95); under *= lerp(1, 1.22, path);
                        under = lerp(under, S(176, 122, 86), smoothstep(0.5, 0.68, Tex(i.world.xz / 41 + 0.7).r) * 0.5 * (1 - green)); float deep = path * (1 - smoothstep(0.06, 0.34, rut)) * press; under *= 1 - 0.4 * deep;
                        earth = lerp(earth, earth / _Mean.rgb * under, _Tint) * lerp(0.78, 1.14, smoothstep(0.35, 0.65, mid)) * lerp(0.7, 1.1, arm.r);
                        paint = lerp(paint, earth, dry0); rough = lerp(rough, max(0.6, arm.g), dry0);
                        half3 flat2 = SafeNormalize(i.normal), dented = normalize(flat2 + half3(m.x + m2.y * 0.5, 0, m.y - m2.x * 0.5) * 1.1); n = normalize(lerp(n, dented, dry0));
                        n = Bump(i.world, n, -deep, -deep - ddx(deep), -deep - ddy(deep), i.world.z > 300 ? 0.02 : 0.07); n.y = max(n.y, 0.72); n = normalize(n);
                        if (i.world.z > 300)
                        {
                            // The street of the town: red clay, cut by many wheels and hoofs. The low places are still wet after the rain.
                            float middle = abs(i.land.x), wander = (mid - 0.5) * 1.6; half road = 1 - smoothstep(2.2, 3.9, middle + wander + (fine - 0.5)), low = Tex(g / 9.7 + 0.31).r * 0.6 + Tex(g.yx / 4.1).r * 0.4;
                            half3 clay = lerp(S(140, 94, 66), S(178, 128, 92), big * 0.5 + mid * 0.5) * lerp(0.8, 1.15, fine); clay = lerp(clay, clay * dot(e1 + e2, half3(0.5, 0.5, 0.5)) / dot(_Mean.rgb, half3(1, 1, 1)), 0.7) * lerp(0.75, 1.1, arm.r);
                            float w1 = middle + drift * 1.3, r1 = abs(w1 - 0.66 - drift2), r2 = abs(w1 - 1.72 + drift2 * 1.6);
                            float cut = max(max(1 - smoothstep(0.05, 0.23, r1), 0.4 * (1 - smoothstep(0.04, 0.2, r2)) * smoothstep(0.48, 0.6, big)), 0) * road * smoothstep(0.3, 0.5, worn + 0.06);
                            float lip = (smoothstep(0.17, 0.27, r1) * (1 - smoothstep(0.27, 0.42, r1)) ) * road;
                            float2 hoof = g * 2.3, cell = floor(hoof), off = frac(hoof) - 0.5 - (float2(Hash(cell), Hash(cell + 7)) - 0.5) * 0.5; float dent = step(0.4, Hash(cell + 3)) * (1 - smoothstep(0.1, 0.24, length(off * float2(1, 1.3)))) * road;
                            half wetc = road * smoothstep(0.46, 0.56, low + cut * 0.1); float low1 = cut * 0.62 + smoothstep(0.5, 0.64, low) * 0.5 * road + dent * 0.18 + (fine - 0.5) * 0.3;
                            paint = lerp(paint, clay, 1 - green * 0.75); paint *= 1 - 0.32 * cut - 0.18 * dent; paint *= 1 + 0.2 * lip; paint = lerp(paint, S(88, 56, 40) * (0.7 + fine * 0.6), wetc * 0.85); rough = lerp(rough, 0.5, wetc);
                            float h1 = lip * 0.3 - low1; half3 steep = Bump(i.world, n, h1, h1 + ddx(h1), h1 + ddy(h1), 0.04); steep.y = max(steep.y, 0.84); n = normalize(steep); // a steep spot would mirror the blue sky
                            pool = smoothstep(0.66, 0.76, low1 - (fine - 0.5) * 0.22) * smoothstep(0.47, 0.54, low) * wetc; paint = lerp(paint, S(74, 50, 36), pool); rough = lerp(rough, 0.1, pool);
                            // The market was once laid with flat stones. Carts and feet have pressed them in: here they lie close, there the earth has covered them, some lie higher than their neighbours.
                            float2 yard = abs(g - float2(-6.5, 586)) - float2(15.2, 6.4); float from0 = max(yard.x, yard.y);
                            UNITY_BRANCH if (from0 < 3)
                            {
                                float bare1 = 0.5 - from0 * 0.16 + (big - 0.5) * 1.1 + (mid - 0.5) * 1.3; bare1 = smoothstep(0.28, 0.95, bare1) * smoothstep(3, 0.5, from0);
                                float2 pc = g / 3.1 + (Tex(g / 9).r - 0.5) * 0.08; half4 st = SAMPLE_TEXTURE2D(_Cobble, sampler_Photo, pc);
                                half out1 = smoothstep(0, 0.16, st.a - (1 - bare1) * 0.95 + 0.03) * step(0.02, bare1); // sand lies between the stones and drowns the low ones first
                                half3 stone1 = lerp(S(150, 128, 106), S(176, 160, 140), smoothstep(0.35, 0.65, Tex(g / 1.9 + 0.2).r)) * (st.b * 1.55) * lerp(0.86, 1.1, fine); stone1 = lerp(stone1, stone1 * S(222, 178, 142) * 1.5, 0.35 * smoothstep(0.4, 0.6, mid));
                                half joint = smoothstep(0.3, 0.02, st.a) * bare1 * 0.45; paint = lerp(paint * (1 - joint), stone1, out1 * 0.94);
                                half2 tip = (st.rg * 2 - 1) * out1; n = normalize(n + half3(tip.x, 0, tip.y) * 0.75); rough = lerp(rough, 0.72, out1); pool *= 1 - out1;
                            }
                            n = normalize(lerp(n, half3(0.012 * sin(g.x * 9 + _Time.y * 1.7), 1, 0.012 * sin(g.y * 11 - _Time.y * 1.3)), pool));
                        }
                    #endif
                #elif defined(_SURFACE_FACE)
                    // the face is a picture, the vertex colour turns it to the skin of this person
                    half4 d = Tex(i.uv); paint = d.rgb * i.color.rgb;
                    // Over the photo: blood in the cheeks, the nose and the ears, stubble, hollows, sunburn with freckles. How much of each, every person has his own.
                    half4 live = SAMPLE_TEXTURE2D_BIAS(_Photo, sampler_Photo, i.uv, -0.5);
                    paint *= lerp(1, half3(1.13, 0.80, 0.74), live.r * _Worn); paint *= lerp(1, half3(0.90, 0.72, 0.58), live.a * _Grime);
                    paint *= 1 - live.b * half3(0.42, 0.52, 0.56) * 0.7;
                    // Hairs one by one in the colour of his hair: brows, the edge of the hair, a short beard. The rim of the lids is dark from the lashes.
                    half4 fur = SAMPLE_TEXTURE2D_BIAS(_Gloss, sampler_Gloss, i.uv, -1.2); half3 tuft = _Mortar.rgb; half brow = smoothstep(_Mean.w, _Mean.w + 0.62, fur.r) * _Mean.x, hairy = saturate(live.g * 0.35 + fur.a * 0.75) * _Aged;
                    // under a moustache or a goatee the skin is thick with short hairs
                    float off1 = abs(i.uv.y - 0.4835); half lip1 = smoothstep(0.890, 0.895, i.uv.x) * smoothstep(0.907, 0.903, i.uv.x) * smoothstep(0.040, 0.030, off1), chin1 = smoothstep(0.916, 0.922, i.uv.x) * smoothstep(0.034, 0.024, off1); hairy = max(hairy, saturate(fur.a * 1.5 + live.g * 0.4) * (lip1 * _Corner.x + chin1 * _Corner.y));
                    paint *= 1 - fur.b * half3(0.62, 0.72, 0.76); paint = lerp(paint, paint * 0.3 + tuft * 0.45, hairy * 0.85); paint = lerp(paint, tuft * 0.85, brow); paint = lerp(paint, tuft * 0.9, fur.g * _Mean.y); rough = lerp(rough, 0.72, max(hairy, brow));
                    // The skin is oily on the nose, the forehead, the cheekbones and the lips, dry on the neck. Eye sockets, the folds by the nose and the neck under the jaw lie deeper: less sky comes there.
                    half bare = 1 - max(hairy, brow); oil = bare * saturate(0.3 + live.r * 0.9) * (1 - live.b * 0.7); rough = lerp(rough, 0.47, oil); hollow = 1 - 0.55 * live.b;
                    half4 pore = Deep(i.world, n, i.uv, 1); oil *= lerp(0.55, 1.35, pore.a);
                    n = Bump(i.world, n, d.g, Tex(i.uv + ddx(i.uv)).g, Tex(i.uv + ddy(i.uv)).g, _Relief);
                #elif defined(_SPRIG)
                    // Painted branches, leaves and flowers: the sheet gives the shape and the colour.
                    half4 leaf = SAMPLE_TEXTURE2D_BIAS(_Photo, sampler_Photo, Tremble(i.uv, i.world, i.color.a), i.uv.y > 0.5 ? -1 : 0); clip(leaf.a - 0.2); cover = saturate((leaf.a - 0.5) / max(fwidth(leaf.a), 0.001) + 0.5);
                    paint = leaf.rgb * i.color.rgb * lerp(0.86, 1.14, Tex(i.world.xz / 9).r); hollow = lerp(0.6, 1, saturate(i.color.g));
                #elif defined(_ROCK)
                    // The stone lies over the rock from three sides by its place in the world, red layers go through all rocks at the same height.
                    half3 w = pow(abs(n), 4); w /= w.x + w.y + w.z; float3 p = i.world / _Tile.x; float2 sx = p.zy, sy = p.xz, sz = p.xy;
                    half3 photo = SAMPLE_TEXTURE2D(_Photo, sampler_Photo, sx).rgb * w.x + SAMPLE_TEXTURE2D(_Photo, sampler_Photo, sy).rgb * w.y + SAMPLE_TEXTURE2D(_Photo, sampler_Photo, sz).rgb * w.z;
                    half3 arm = SAMPLE_TEXTURE2D(_Gloss, sampler_Gloss, sx).rgb * w.x + SAMPLE_TEXTURE2D(_Gloss, sampler_Gloss, sy).rgb * w.y + SAMPLE_TEXTURE2D(_Gloss, sampler_Gloss, sz).rgb * w.z;
                    half3 mx = Normals(sx, _Relief), my = Normals(sy, _Relief), mz = Normals(sz, _Relief); half flatness = n.y;
                    n = normalize(n + half3(0, mx.y, mx.x) * w.x + half3(my.x, 0, my.y) * w.y + half3(mz.x, mz.y, 0) * w.z);
                    half wide = Tex(i.world.xz / 19 + i.world.y / 23).r, layer = Tex(float2(i.world.y / 7 + wide * 0.35, 0.37)).r, thin = Tex(float2(i.world.y / 1.9 + wide * 0.8, 0.71)).r;
                    half3 red = lerp(S(150, 82, 56), S(198, 122, 82), smoothstep(0.38, 0.62, layer)); red = lerp(red, S(214, 158, 116), smoothstep(0.56, 0.68, thin) * 0.55); red *= lerp(0.78, 1.18, smoothstep(0.35, 0.65, wide)); red = lerp(red, i.color.rgb, _Grime); // a vein of white stone keeps its own colour
                    paint = lerp(photo, photo / _Mean.rgb * red, _Tint) * lerp(0.6, 1, arm.r); paint = lerp(paint, S(196, 158, 118) * (0.7 + photo.g), smoothstep(0.72, 0.95, flatness) * 0.5 * (1 - _Grime));
                    rough = clamp(arm.g, 0.5, 1); hollow = arm.r;
                #elif defined(_FUR)
                    // land: the place on the resting body and the gloss, uv: the normal there, alpha: a leg, where the hair runs down.
                    #if defined(_TIPS)
                        // One of the thin layers over the skin, its number is hidden in uv.x. Every cell is one hair of its own length, thinner to the tip.
                        float layer = floor((i.uv.x + 5) / 10); i.uv.x -= layer * 10; layer /= 8; float3 grid = i.land.xyz * 300, cell3 = floor(grid), inside = frac(grid) - 0.5; float seed = Hash(cell3.xy * 0.71 + cell3.z * 17.31), tuft = Tex(i.land.xy * 1.9 + i.land.z * 2.3).r;
                        clip(0.12 + seed * 1.05 + (tuft - 0.5) * 0.8 - layer - dot(inside, inside) * layer * 0.9);
                    #endif
                    half3 w = half3(abs(i.uv.x), abs(i.uv.y), 0); w.z = sqrt(saturate(1 - dot(w, w))); w = w * w * w; w /= w.x + w.y + w.z; float3 spot = i.land.xyz / _Tile.x; half gl = i.land.w;
                    float2 f1 = lerp(spot.zy, spot.yz, step(0.5, i.color.a)), f2 = spot.zx + 0.37, f3 = spot.yx + 0.71; float2 d1x = ddx(f1), d1y = ddy(f1), d2x = ddx(f2), d2y = ddy(f2), d3x = ddx(f3), d3y = ddy(f3);
                    #define HAIR(a, b) (Tex(f1 + d1##a * b).r * w.x + Tex(f2 + d2##a * b).r * w.y + Tex(f3 + d3##a * b).r * w.z)
                    half hair = HAIR(x, 0), hx = HAIR(x, 1), hy = HAIR(y, 1); half keep = 1 - smoothstep(0.1, 0.45, gl);
                    n = Bump(i.world, n, hair, hx, hy, _Relief * keep);
                    // Finer hairs between the long ones, and big soft patches: no coat is of one tone.
                    half thin1 = Tex(f1 * 2.7).r * w.x + Tex(f2 * 2.7).r * w.y + Tex(f3 * 2.7).r * w.z, patch2 = Tex(f1 / 4.3 + 0.2).r * w.x + Tex(f2 / 4.3 + 0.6).r * w.y + Tex(f3 / 4.3).r * w.z; hair = hair * 0.62 + thin1 * 0.38;
                    paint = i.color.rgb * lerp(1, 0.25 + hair * 1.5, _Strength * keep) * lerp(1, lerp(0.76, 1.2, smoothstep(0.36, 0.64, patch2)), keep); rough = lerp(_Rough, 0.1, gl);
                    if (_Worn > 0)
                    {
                        // The coat of a horse: dapples on the body, sweat and dust on the legs.
                        half dapple = Tex(f1).g * w.x + Tex(f2).g * w.y + Tex(f3).g * w.z; paint *= lerp(1, lerp(0.7, 1.32, smoothstep(0.1, 0.9, dapple)), _Worn * keep);
                        half dusty = smoothstep(0.75, 0.05, i.land.y + (patch2 - 0.5) * 0.9 + (hair - 0.5) * 0.3) * keep; paint = lerp(paint, S(150, 116, 84) * (0.55 + hair * 0.8), dusty * 0.5); rough = lerp(rough, 0.95, dusty);
                    }
                    #if defined(_TIPS)
                        paint *= lerp(0.62, 1.32, layer) * (0.82 + 0.36 * seed);
                    #endif
                #elif defined(_PHOTO)
                    float2 uv = i.uv / _Tile.xy; half3 arm = SAMPLE_TEXTURE2D(_Gloss, sampler_Gloss, uv).rgb; half3 photo = SAMPLE_TEXTURE2D(_Photo, sampler_Photo, uv).rgb;
                    half3 smooth1 = n; n = Turned(i.world, n, uv, Normals(uv, _Relief));
                    // the photo gives the detail, our colour stays as much as asked
                    paint = photo * lerp(half3(1, 1, 1), i.color.rgb / _Mean.rgb, _Tint) * lerp(0.55, 1, arm.r);
                    rough = clamp(arm.g * _Rough, 0.2, 1); hollow = arm.r * saturate(dot(photo, half3(3, 6, 3)) + 0.15);
                    #if defined(_AGED) || defined(_SIGN)
                        // Old paint on boards: cracks along the grain, chips down to the grey wood, pale where the sun and the hands were.
                        #if defined(_SIGN)
                            half4 sheet = Tex(i.uv); clip(sheet.a - 0.5); half3 colour = sheet.rgb;
                        #else
                            half3 colour = i.color.rgb;
                        #endif
                        half3 before = n; half4 old4 = Deep(i.world, n, i.uv, 1); half lum = dot(photo, half3(0.3, 0.6, 0.1)) / dot(_Mean.rgb, half3(0.3, 0.6, 0.1)), left = old4.a + (lum - 1) * 0.16;
                        half chip = 1 - smoothstep(_Aged - 0.025, _Aged + 0.025, left), thinp = 1 - smoothstep(_Aged, _Aged + 0.4, left); half3 bare = photo / _Mean.rgb * S(142, 122, 100) * lerp(0.7, 1, arm.r);
                        half3 dry = lerp(colour, dot(colour, half3(0.3, 0.6, 0.1)) * half3(1.16, 1.06, 0.92), 0.16 + 0.3 * thinp) * lerp(1, lum, 0.35 + 0.4 * thinp) * lerp(1, old4.b, 0.9); dry = lerp(dry, bare, thinp * 0.28);
                        paint = lerp(dry, bare, chip); paint *= 1 - 0.35 * chip * smoothstep(_Aged - 0.06, _Aged, left); // the shadow under the lip of the paint
                        n = normalize(lerp(normalize(lerp(smooth1, n, 0.6)), before, chip)); n = Bump(i.world, n, -chip, -chip - ddx(chip), -chip - ddy(chip), 0.0012); rough = lerp(0.62, 0.95, max(chip, thinp * 0.6));
                        paint = lerp(paint, S(132, 102, 74) * (0.6 + 0.5 * lum), smoothstep(0.95, 0.15, i.world.y + (old4.a - 0.5) * 1.1) * 0.55 * _Foot);
                    #elif defined(_ROT)
                        // A roof nobody mended: black rot, moss in the damp places, droppings of the birds.
                        half4 wet4 = Deep(i.world, n, i.uv, 0); half up = smoothstep(0.1, 0.55, smooth1.y), moss = smoothstep(0.62, 0.72, wet4.a + (arm.r - 0.7) * 0.2) * up, rot = smoothstep(0.42, 0.16, wet4.a);
                        paint *= lerp(1, 0.34, rot) * lerp(0.8, 1.15, wet4.b); half3 green1 = lerp(S(62, 66, 30), S(128, 128, 58), saturate(wet4.r * 0.6 + wet4.b * 0.6 - 0.1)) * lerp(0.5, 1, wet4.b);
                        paint = lerp(paint, green1, moss * 0.92); n = normalize(lerp(n, Turned(i.world, smooth1, i.uv, half3((wet4.rg * 2 - 1) * 1.1, 1)), moss)); rough = lerp(rough, 1, moss);
                        float2 sp = i.uv / float2(0.34, 0.24), c0 = floor(sp), q0 = (frac(sp) - 0.5 - (float2(Hash(c0), Hash(c0 + 5.3)) - 0.5) * 0.4) * float2(0.34, 0.24); float size0 = Hash(c0 + 9.1), rag = Tex(i.uv / 0.31).r - 0.5;
                        q0.x *= q0.x > 0 ? 0.45 : 1; float far0 = length(q0) + rag * 0.045; half white0 = (1 - smoothstep(0.012, 0.022, far0 - 0.022 * size0)) * step(0.62, size0) * up, core = smoothstep(0.02, 0.0, far0) * step(0.8, size0); // a splash that ran down the board
                        white0 = max(white0, smoothstep(0.69, 0.73, Tex(i.uv / 0.47 + 0.3).r) * up * 0.7); paint = lerp(paint, lerp(S(196, 190, 174), S(122, 114, 92), core), white0 * (0.6 + 0.3 * photo.g / _Mean.g * 0.5));
                    #elif defined(_WEAR)
                        // A house that nobody has painted for years: bare grey wood where the rain beats, black rot at the foot and under the eaves, moss in the damp, rusty streaks. _Worn: a brick wall with soot, salt and moss.
                        half4 wet4 = Deep(i.world, n, i.uv, 0); float high0 = i.world.y - (smoothstep(21.5, 26, i.world.z - 600) * 3 + smoothstep(43, 48, i.world.z - 600) * 2.6 + smoothstep(64, 90, i.world.z - 600) * 5.4), side0 = i.world.x * smooth1.z - i.world.z * smooth1.x; float2 at0 = float2(side0, high0) + i.world.zx * 0.021;
                        half up = smoothstep(0.25, 0.6, smooth1.y), wall0 = 1 - abs(smooth1.y), big0 = Tex(at0 / 5.7 + 0.13).r, mid0 = Tex(at0 / 1.7 + 0.61).r, run0 = Tex(float2(side0 / 0.8, high0 / 6.5)).r, lum = dot(photo, half3(0.3, 0.6, 0.1)) / dot(_Mean.rgb, half3(0.3, 0.6, 0.1));
                        half low0 = exp(-max(0, high0) * 1.15), grain0 = Tex(float2(i.uv.x / 3.7, i.uv.y / 0.8) + 0.37).r, spot0 = lerp(big0 * 0.5 + grain0 * 0.5, big0 * 0.5 + mid0 * 0.5, _Worn), clean0 = lerp(1, saturate(dot(i.color.rgb, half3(1, 1, 1)) * 3.5 - 0.15), _Worn);
                        half gone0 = smoothstep(0.5, 0.6, spot0 + (lum - 1) * 0.03 + low0 * 0.07 + (run0 - 0.5) * 0.2) * _Aged * clean0; half3 bare0 = _Worn > 0.5 ? lerp(paint * 1.2, S(206, 190, 168), 0.42) : photo / _Mean.rgb * S(134, 120, 102) * lerp(0.6, 1, arm.r);
                        paint = lerp(paint, bare0, gone0 * lerp(0.82, 0.6, _Worn)); paint *= 1 - 0.35 * gone0 * (1 - gone0) * 2; // the lip of the paint
                        half rot0 = smoothstep(0.5, 0.68, mid0 * 0.45 + wet4.b * 0.1 + low0 * 0.55 * (0.4 + big0) + run0 * 0.3) * wall0 * saturate(_Aged * 1.3); paint = lerp(paint, paint * half3(0.34, 0.33, 0.3), rot0 * 0.85);
                        half drip0 = smoothstep(0.53, 0.68, run0) * smoothstep(0.38, 0.6, big0) * wall0 * saturate(_Aged * 1.2); paint *= lerp(half3(1, 1, 1), half3(0.5, 0.43, 0.36), drip0 * 0.8);
                        half moss = saturate(_Moss * 5) * smoothstep(0.6 + 0.16 * (1 - _Moss), 0.72 + 0.16 * (1 - _Moss), wet4.a * 0.75 + (arm.r - 0.7) * 0.2 + up * ((big0 - 0.5) * 0.9 + (mid0 - 0.5) * 0.4 + 0.07) + wall0 * (low0 * 0.42 - 0.08 + (mid0 - 0.5) * 0.3)) * max(up, wall0) * clean0;
                        half3 green1 = lerp(S(58, 62, 30), S(122, 122, 58), saturate(wet4.r * 0.6 + wet4.b * 0.6 - 0.1)) * lerp(0.5, 1, wet4.b); paint = lerp(paint, green1, moss * 0.85); UNITY_BRANCH if (moss > 0.03 && distance(i.world, _WorldSpaceCameraPos) < 45) n = normalize(lerp(n, Turned(i.world, smooth1, i.uv, half3((wet4.rg * 2 - 1) * 1.1, 1)), moss * 0.9));
                        half black0 = smoothstep(0.4, 0.2, wet4.a) * (0.12 + 0.88 * up) * saturate(_Aged * 1.2); paint *= lerp(1, 0.42, black0 * 0.8); rough = lerp(rough, 1, max(moss, gone0));
                    #endif
                    // dirt: splashes from the ground, water streaks down the walls, pale dust on what lies flat
                    #if !defined(_SIGN)
                    float side = i.world.x * smooth1.z - i.world.z * smooth1.x;
                    #if defined(_WEAR)
                    half spots = mid0, streak = run0, old = big0; // the same spots serve twice
                    #else
                    half spots = Tex(float2(side, i.world.y) / 2.7 + i.world.xz * 0.03).r, streak = Tex(float2(side / 1.3, i.world.y / 9)).r, old = Tex(float2(side, i.world.y) / 11 + 0.2).r;
                    #endif
                    half wall = 1 - abs(smooth1.y), mud = 1 - smoothstep(0.05, 0.95, i.world.y + (spots - 0.5) * 1.5);
                    paint *= lerp(1, lerp(1, 0.5, smoothstep(0.5, 0.7, streak)) * lerp(1.15, 0.72, smoothstep(0.38, 0.64, old)), _Grime * wall);
                    paint = lerp(paint, S(122, 94, 68) * (0.6 + spots * 0.8), mud * 0.72 * _Grime * _Foot * wall);
                    paint = lerp(paint, S(168, 140, 106) * (0.7 + spots * 0.6), saturate(smooth1.y) * smoothstep(0.42, 0.7, spots) * 0.4 * _Grime);
                    #endif
                #else
                    float2 uv = i.uv / _Tile.xy;
                    #if defined(_SURFACE_HAIR)
                        if (i.uv.y > -1 && i.uv.x <= 400) uv.x *= 2.3;
                    #endif
                    half4 d = Tex(uv);
                    #if defined(_SURFACE_HAIR)
                        d.g = 0; // here it is the cut of the hairs, not a colour
                        if (i.uv.y > -1 && i.uv.x <= 400) { float much = Lock(i.uv), soft1 = max(fwidth(much), 0.02); clip(much + soft1 * 0.5); cover = saturate(much / soft1 + 0.5); }
                        else if (i.uv.y > -1) { float much = Sheet(i.uv), soft1 = max(fwidth(much), 0.02); clip(much + soft1 * 0.5); cover = saturate(much / soft1 + 0.5); }
                        n = Bump(i.world, n, d.r, Tex(uv + ddx(uv)).r, Tex(uv + ddy(uv)).r, _Relief);
                    #else
                        n = Bump(i.world, n, Height(d), Height(Tex(uv + ddx(uv))), Height(Tex(uv + ddy(uv))), _Relief);
                    #endif
                    rough = saturate(_Rough + (0.5 - d.r) * 0.35);
                    half patch = Tex(i.world.xz / 7 + i.world.y / 9).r;
                    #if defined(_DEEP)
                        // Real threads or grain from a photo, and over them folds, stains and worn places, as on things that were used for years.
                        float2 near2 = i.uv / _Corner.x; half thread = dot(SAMPLE_TEXTURE2D(_Photo, sampler_Photo, near2).rgb, half3(0.3, 0.6, 0.1)) / dot(_Mean.rgb, half3(0.3, 0.6, 0.1)); n = Turned(i.world, n, near2, Normals(near2, 1));
                        half4 fold4 = Deep(i.world, n, i.uv, 1); patch = lerp(0.25, 0.75, fold4.a); hollow = lerp(1, fold4.b, 0.8);
                    #endif
                    paint = lerp(i.color.rgb, _Mortar.rgb, d.g);
                    paint *= lerp(1, d.r * 2, _Strength);
                    paint *= lerp(half3(0.93, 0.95, 1.02), half3(1.07, 1.03, 0.95), patch);
                    #if defined(_DEEP)
                        paint *= lerp(1, thread, 0.7) * lerp(1, fold4.b, 0.75) * lerp(1, lerp(0.84, 1.13, fold4.a), saturate(_Deepness * 1.2));
                        if (!front && _Worn > 0) paint *= half3(0.45, 0.36, 0.28); // inside a coat it is dark, the sky does not shine there
                                half stain = smoothstep(0.72, 0.86, fold4.a + (d.r - 0.5) * 0.25) * (1 - smoothstep(0.9, 1.06, fold4.a) * 0.55); paint *= lerp(half3(1, 1, 1), half3(0.66, 0.53, 0.38), stain * _Aged);
                    #endif
                    #if defined(_SURFACE_HAIR)
                        // Which way the hairs run here, for their gloss. Every lock has its own tone.
                        float2 ux = ddx(i.uv), uy = ddy(i.uv); float3 run = (ux.x * py - uy.x * px) * sign(ux.x * uy.y - ux.y * uy.x); strand = dot(run, run) > 1e-16 ? normalize(run) : strand;
                        if (i.uv.y > -1) { float lock1 = floor(i.uv.x / 0.037); paint *= i.uv.x > 400 ? 0.3 + 0.5 * Tex(float2(i.uv.x * 2.1, i.uv.y * 0.3)).r + 0.4 * Tex(float2(i.uv.x * 0.5 + 0.3, i.uv.y * 0.15)).r + 0.5 * smoothstep(0.3, 0.7, Tex(float2(i.uv.x * 7.3, i.uv.y * 0.5)).r) : 0.88 + 0.24 * frac(sin(lock1 * 12.9898) * 43758.5); paint *= lerp(0.62, 1.12, saturate(i.uv.y / 0.17)); }
                    #else
                        if (_Worn > 0)
                        {
                            // Leather and cloth are rubbed pale where they stick out (alpha), dark and greasy in the hollows.
                            half rub = smoothstep(0.5, 0.82, i.color.a + (d.r - 0.5) * 0.7 + (patch - 0.5) * 0.35), grease = smoothstep(0.5, 0.2, i.color.a + (patch - 0.5) * 0.3);
                            half grey1 = dot(paint, half3(0.3, 0.6, 0.1)); paint = lerp(paint, lerp(paint, half3(1.12, 0.95, 0.74) * grey1, 0.45) * 1.75 + 0.012, rub * _Worn); paint *= 1 - 0.38 * grease * _Worn; rough = saturate(rough + 0.25 * rub * _Worn - 0.1 * grease * _Worn);
                        }
                    #endif
                    // Things grow out of the ground: a little darker and earthier at the foot.
                    paint *= 1 - 0.3 * i.land.w; // the shadow under a hand
                    half foot = 1 - smoothstep(0, 0.7, i.world.y);
                    if (_Glow < 0.01) paint *= lerp(half3(1, 1, 1), half3(0.74, 0.66, 0.58), foot * 0.7 * _Foot);
                #endif

                half ao = hollow;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.clip));
                    ao *= f.indirectAmbientOcclusion;
                #endif
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world), i.world, half4(1, 1, 1, 1));
                half shade = sun.shadowAttenuation * CloudShade(i.world, sun.direction), facing = dot(n, sun.direction);
                half3 eye = normalize(GetWorldSpaceViewDir(i.world)), sky = SampleSH(n) * ao;
                half rim = pow(1 - saturate(dot(n, eye)), 4);
                #if defined(_SURFACE_FACE)
                    // blood under the skin: the edge of the shadow is red
                    half3 soft = half3(0.30, 0.17, 0.12), lit = saturate((facing + soft) / (1 + soft)) * shade;
                #else
                    half lit = saturate(facing * (1 - _Wrap) + _Wrap) * shade;
                #endif
                half3 c = paint * (sun.color * lit * lerp(1, ao, 0.35) + sky);
                // sunlight through leaves and grass
                c += paint * sun.color * shade * _Through * (saturate(-facing) * 0.7 + pow(saturate(dot(-eye, sun.direction)), 3) * 0.8) * half3(1.1, 1, 0.55);
                // the gloss of the sun and of the sky
                half3 halfway = normalize(sun.direction + eye), base = lerp(0.04, paint, _Metal);
                half rr = rough * rough, nh = saturate(dot(n, halfway)), lh = saturate(dot(sun.direction, halfway)), q = nh * nh * (rr * rr - 1) + 1.0001;
                half3 gloss = base * min(rr * rr / (q * q * max(0.1, lh * lh) * (rough * 4 + 2)), 24) * saturate(facing) * shade;
                #if defined(_SURFACE_FACE)
                    // A second, sharper light lies on the oil of the skin. The sky and the warm ground are mirrored at the edge of the cheek and of the nose.
                    half r2 = 0.33 * 0.33, q2 = nh * nh * (r2 * r2 - 1) + 1.0001; gloss = gloss * 1.25 + 0.04 * min(r2 * r2 / (q2 * q2 * max(0.1, lh * lh) * 3.3), 10) * saturate(facing) * shade * oil * 0.75;
                    c += SampleSH(reflect(-eye, n)) * (0.035 + 0.42 * pow(1 - saturate(dot(n, eye)), 4)) * (0.35 + 0.9 * oil) * ao;
                #endif
                #if defined(_SURFACE_HAIR)
                    // Two streaks of light across the hairs: a pale one on top and a wider one in the colour of the hair (Kajiya and Kay, Scheuermann).
                    half slip = d.r - 0.5; half3 t1 = normalize(strand + n * (0.12 + slip * 0.5)), t2 = normalize(strand + n * (-0.16 + slip * 0.5));
                    half s1 = dot(t1, halfway), s2 = dot(t2, halfway); s1 = pow(max(0, 1 - s1 * s1), 60); s2 = pow(max(0, 1 - s2 * s2), 14);
                    half one = smoothstep(0.35, 0.8, d.r); // single hairs shine, never a whole lock
                    gloss = (s1 * (0.015 + paint * 0.7) * one + s2 * paint * 0.5) * saturate(facing * 0.7 + 0.3) * shade * (0.4 + d.r);
                #endif
                c += sun.color * gloss;
                half bright = saturate(dot(paint, half3(0.6, 0.8, 0.6)) * 4 + 0.15); // black hair must not turn blue
                #if defined(_SURFACE_HAIR)
                    bright *= 0.3; // a mane in the shade is not blue
                #endif
                c += _SkyTop.rgb * bright * (base * (1 - rough) * 1.2 + rim * (1 - rough * 0.6) * 0.16 * saturate(1 - _Through * 3)) * ao;
                c += paint * _Glow;
                #if defined(_SURFACE_GROUND)
                    c = lerp(c, Air(reflect(-eye, n), sun.direction) * (0.55 + 0.45 * shade), pool * (0.16 + 0.84 * pow(1 - saturate(dot(n, eye)), 2.2)));
                #endif
                return half4(Haze(c + paint * Lamp(i.world, n), i.world, sun.direction), cover);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Shadow"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex VertShadow
            #pragma fragment FragNone
            float3 _LightDirection;
            struct Cast { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            Cast VertShadow(Input v)
            {
                float3 p = Wind(TransformObjectToWorld(v.position.xyz), v.color.a);
                float4 c = TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(v.normal), _LightDirection));
                #if UNITY_REVERSED_Z
                    c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                Cast o; o.clip = c; o.uv = v.uv; return o;
            }
            half4 FragNone(Cast i) : SV_Target { Cut(i.uv); return 0; }
            ENDHLSL
        }

        Pass
        {
            // The shape for the glowing line, see Outline.cs
            Name "Mask"
            Tags { "LightMode" = "Mask" }
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragMask
            half4 FragMask(Drawn i) : SV_Target { Cut(i.uv); Hole(i.world); return half4(1, 0, 0, 1); }
            ENDHLSL
        }

        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth
            half4 FragDepth(Drawn i) : SV_Target { Cut(i.uv); Hole(i.world); return i.clip.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragNormal
            half4 FragNormal(Drawn i) : SV_Target { Cut(i.uv); Hole(i.world); return half4(PackNormalWSToTexture(SafeNormalize(i.normal)), 0); }
            ENDHLSL
        }
    }
}
