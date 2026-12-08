// Une fenêtre éclairée, posée sur la vitre du modèle. Le maillage recouvre chaque fenêtre ; la texture du
// bâtiment dit, texel par texel, ce qui est vitre (éclairé) et ce qui est cadre ou croisillon (laissé tel quel).
// Couleur de sommet : R et A = numéro de la fenêtre, G = seuil de clarté de la vitre, B = 1 si la vitre est
// plus sombre que son cadre. Chaque fenêtre s'allume ou s'éteint d'elle-même, de temps en temps.
Shader "CityShowdown/FenetreDeNuit"
{
    Properties
    {
        _MainTex ("Texture du bâtiment", 2D) = "white" {}
        _Decalage ("Décalage du hasard", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Geometry+20" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Pass
        {
            ZWrite Off
            Offset -1, -1
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Decalage;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 c : COLOR;
            };

            v2f vert(appdata_full v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.c = v.color;
                return o;
            }

            float hasard(float n)
            {
                return frac(sin(n * 12.9898) * 43758.5453);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float numero = floor(i.c.r * 255.0 + 0.5) + floor(i.c.a * 255.0 + 0.5) * 256.0 + _Decalage;
                // Chaque fenêtre retire son sort toutes les quarante secondes environ, à son heure à elle.
                float tirage = floor(_Time.y / 40.0 + hasard(numero * 0.731));
                float allumee = step(hasard(numero + tirage * 17.0), 0.55);
                fixed3 t = tex2D(_MainTex, i.uv).rgb;
                float clarte = dot(t, float3(0.299, 0.587, 0.114));
                float vitre = i.c.b > 0.5 ? step(clarte, i.c.g) : step(i.c.g, clarte);
                clip(allumee * vitre - 0.5);
                // Une lumière chaude, un peu plus blanche d'une fenêtre à l'autre.
                float ton = hasard(numero * 1.37 + 5.0);
                fixed3 lumiere = lerp(fixed3(1.0, 0.80, 0.42), fixed3(1.0, 0.92, 0.70), ton);
                return fixed4(lumiere * (0.86 + 0.14 * hasard(numero * 2.11)), 1.0);
            }
            ENDCG
        }
    }
}
