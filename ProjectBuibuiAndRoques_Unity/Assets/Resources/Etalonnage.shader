// Étalonnage plein écran de la vue de jeu : couleurs éteintes et chaudes, verts tirés vers l'olive,
// ombres brunes et bords assombris, pour l'ambiance « carnet de croquis ». Voir Etalonnage.cs.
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
            float _Saturation;
            float _Contraste;
            float _VertVersOlive;
            float _Vignette;
            float4 _Teinte;
            float4 _Ombres;

            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float3 col = c.rgb;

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

                float d = distance(i.uv, float2(0.5, 0.5));
                col *= 1.0 - _Vignette * smoothstep(0.38, 0.86, d);
                return fixed4(saturate(col), c.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
