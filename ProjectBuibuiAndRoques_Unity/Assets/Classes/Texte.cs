using System;
using System.Globalization;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>Mise en forme des nombres affichés au joueur.</summary>
    public static class Texte
    {
        static readonly NumberFormatInfo format = CreerFormat();

        static NumberFormatInfo CreerFormat()
        {
            NumberFormatInfo f = (NumberFormatInfo)CultureInfo.InvariantCulture.NumberFormat.Clone();
            f.NumberGroupSeparator = " ";
            f.NumberDecimalSeparator = ",";
            return f;
        }

        /// <summary>Nombre entier avec séparateur de milliers : 1 500 786.</summary>
        public static string Nombre(float valeur)
        {
            return Math.Round(valeur).ToString("N0", format);
        }

        /// <summary>Somme d'argent : 1 500 786 €. Toute somme affichée au joueur passe par ici.</summary>
        public static string Euros(float valeur)
        {
            return Nombre(valeur) + " €";
        }

        /// <summary>Somme d'argent avec son signe : +7 568 € ou -1 200 €.</summary>
        public static string EurosSigne(float valeur)
        {
            return NombreSigne(valeur) + " €";
        }

        /// <summary>Nombre entier avec son signe : +7 568 ou -1 200.</summary>
        public static string NombreSigne(float valeur)
        {
            double arrondi = Math.Round(valeur);
            return (arrondi >= 0 ? "+" : "") + arrondi.ToString("N0", format);
        }

        /// <summary>Pourcentage sans décimale : 68 %.</summary>
        public static string Pourcent(float valeur)
        {
            return Math.Round(valeur).ToString("N0", format) + " %";
        }

        /// <summary>Durée en minutes et secondes : 29:05 (ou 1:02:03 au-delà d'une heure).</summary>
        public static string Duree(int secondes)
        {
            if (secondes < 0) secondes = 0;
            int h = secondes / 3600;
            int m = (secondes % 3600) / 60;
            int s = secondes % 60;
            if (h > 0) return h + ":" + m.ToString("00") + ":" + s.ToString("00");
            return m.ToString("00") + ":" + s.ToString("00");
        }
    }
}
