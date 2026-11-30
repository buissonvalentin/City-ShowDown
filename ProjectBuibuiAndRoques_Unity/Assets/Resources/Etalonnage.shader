// Étalonnage plein écran de la vue de jeu : couleurs éteintes et chaudes, verts tirés vers l'olive,
// ombres brunes et bords assombris, puis effet de dessin : contours au crayon (silhouettes par la
// profondeur, arêtes par l'orientation des faces), hachures dans les zones sombres et grain de papier.
// Le même filtre, réglé autrement, sert à dessiner les croquis du menu. Voir Etalonnage.cs.
Shader "Hidden/CityShowdown/Etalonnage"
{
    Properties
    {
        _MainTex ("Image", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            sampler2D_float _CameraDepthTexture;
            sampler2D _CameraDepthNormalsTexture;
            float _Saturation;
            float _Contraste;
            float _VertVersOlive;
            float _Vignette;
            float4 _Teinte;
            float4 _Ombres;
            float _Trait;
            float _Aretes;
            float _Hachures;
            float _Grain;
            float _Lavis;
            float _Estompe;
            float4 _Crayon;

            float hasard(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            float2 uvProfondeur(float2 uv)
            {
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) uv.y = 1.0 - uv.y;
                #endif
                return uv;
            }

            float profondeur(float2 uv)
            {
                return Linear01Depth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uvProfondeur(uv)));
            }

            float3 normale(float2 uv)
            {
                float d;
                float3 n;
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, uvProfondeur(uv)), d, n);
                return n;
            }

            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float3 col = c.rgb;
                float2 pixel = i.uv * _ScreenParams.xy;

                // Les verts vifs glissent vers l'olive : un peu de rouge en plus, un peu de vert en moins.
                float vert = saturate(col.g - max(col.r, col.b));
                col.r += vert * _VertVersOlive;
                col.g -= vert * _VertVersOlive * 0.35;

                float lum = dot(col, float3(0.299, 0.587, 0.114));
                col = lerp(float3(lum, lum, lum), col, _Saturation);
                col *= _Teinte.rgb;
                // Les zones sombres tirent vers un brun chaud plutôt que vers le noir.
                col = lerp(col, _Ombres.rgb, (1.0 - saturate(lum * 1.8)) * _Ombres.a);
                col = (col - 0.5) * _Contraste + 0.5;
                // Lavis : la couleur s'efface vers le blanc du papier (croquis du menu).
                col = lerp(col, float3(1, 1, 1), _Lavis);

                // Hachures de crayon dans les ombres : deux directions, la seconde seulement au plus sombre.
                float sombre = saturate((0.42 - lum) * 3.0);
                float h1 = step(0.55, frac((pixel.x + pixel.y) / 7.0));
                float h2 = step(0.6, frac((pixel.x - pixel.y) / 9.0));
                col *= 1.0 - _Hachures * sombre * (h1 * 0.6 + h2 * saturate(sombre * 2.0 - 1.0) * 0.5);

                // Le trait tremble un peu, comme tracé à la main.
                float2 tremble = (float2(hasard(floor(pixel / 3.0)), hasard(floor(pixel / 3.0) + 17.0)) - 0.5) * 1.2;
                float2 t = _ScreenParams.zw - 1.0;
                float2 uv = i.uv + tremble * t;
                float2 gx = float2(1.3, 0) * t;
                float2 gy = float2(0, 1.3) * t;

                // Silhouettes : là où la profondeur varie bien plus vite que chez les voisins
                // (dérivée seconde : nulle sur un sol en pente régulière, forte sur un bord).
                float d = profondeur(uv);
                float dxm = profondeur(uv - gx) - d, dxp = profondeur(uv + gx) - d;
                float dym = profondeur(uv - gy) - d, dyp = profondeur(uv + gy) - d;
                float courbure = abs(dxm + dxp) + abs(dym + dyp);
                // Sur un sol vu en rasant, vers l'horizon, la profondeur file de plus en plus vite d'un pixel à l'autre :
                // ce n'est pas un bord. On tolère donc une courbure proportionnelle à la pente (le plus petit des deux
                // écarts de chaque axe : sur une pente ils se valent, sur un vrai bord l'un des deux reste petit).
                float pente = min(abs(dxm), abs(dxp)) + min(abs(dym), abs(dyp));
                float seuil = max(d, 0.0005) * 0.0064 + pente * 0.9;
                float bord = saturate((courbure - seuil) / (max(d, 0.0005) * 0.018));

                // Arêtes : là où l'orientation des faces change (angle d'un mur, bord d'un toit).
                float3 n = normale(uv);
                float pli = (1.0 - dot(n, normale(uv - gx))) + (1.0 - dot(n, normale(uv + gx)))
                          + (1.0 - dot(n, normale(uv + gy))) + (1.0 - dot(n, normale(uv - gy)));
                float arete = saturate(pli * 2.2 - 0.25) * _Aretes;
                // Au loin, les arêtes se resserrent en bouillie : on les estompe avec la distance.
                arete *= saturate(1.0 - d * _Estompe);

                float crayon = saturate(max(bord, arete * 0.8));
                col = lerp(col, _Crayon.rgb, crayon * _Trait * (0.75 + 0.25 * hasard(floor(pixel / 2.0))));

                // Grain de papier
                col *= 1.0 - _Grain * (hasard(floor(pixel / 1.5)) - 0.5);

                float dv = distance(i.uv, float2(0.5, 0.5));
                col *= 1.0 - _Vignette * smoothstep(0.38, 0.86, dv);
                return fixed4(saturate(col), c.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
