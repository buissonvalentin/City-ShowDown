using System;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// Score final d'une partie, détaillé par composante. Chaque composante est ramenée
    /// à un ordre de grandeur comparable : sans cela l'argent, compté en millions,
    /// écraserait la population, le bonheur et les défis.
    /// </summary>
    public class Score
    {
        public int PointsPopulation { get; private set; }
        public int PointsArgent { get; private set; }
        public int PointsRevenu { get; private set; }
        public int PointsBonheur { get; private set; }
        public int PointsDefis { get; private set; }
        public int DefisRemportes { get; private set; }
        /// <summary>Demandes d'habitants tenues dans les temps.</summary>
        public int DemandesTenues { get; private set; }
        public int PointsDemandes { get; private set; }
        /// <summary>Prix du Jury décernés à la clôture du mandat (rien avant).</summary>
        public int PrixObtenus { get; private set; }
        public int PointsJury { get; private set; }
        /// <summary>Promesses tenues devant une crise annoncée.</summary>
        public int PromessesTenues { get; private set; }
        public int PointsPromesses { get; private set; }
        /// <summary>Jalons raflés en duel.</summary>
        public int PointsJalons { get; private set; }

        public int Total
        {
            get { return Math.Max(0, PointsPopulation + PointsArgent + PointsRevenu + PointsBonheur + PointsDefis + PointsDemandes + PointsJury + PointsPromesses + PointsJalons); }
        }

        public static Score Calculer(Ville v)
        {
            Score s = new Score();
            s.PointsPopulation = (int)Math.Round(v.Population * Equilibrage.PointsParHabitant);
            // Une ville endettée ou déficitaire perd des points : l'argent et le revenu peuvent être négatifs.
            // Au-delà de la cagnotte tolérée, l'argent qui dort ne vaut plus rien : mieux vaut l'avoir investi.
            s.PointsArgent = (int)Math.Round(Math.Min(v.Argent, Equilibrage.CagnotteToleree) / Equilibrage.EurosParPointArgent);
            s.PointsRevenu = (int)Math.Round(v.Revenu / Equilibrage.EurosParPointRevenu);
            // Le bonheur compte en proportion de la taille de la ville, jusqu'à un seuil :
            // une ville vide n'a rien à faire valoir, un hameau heureux pas grand-chose.
            float taille = Math.Min(1f, (float)v.Population / Equilibrage.PopulationPourBonheurComplet);
            s.PointsBonheur = (int)Math.Round(v.Bonheur * Equilibrage.PointsParPointDeBonheur * Math.Max(0f, taille));
            s.DefisRemportes = v.NombreDefisRemportes;
            s.PointsDefis = (int)Math.Round(s.DefisRemportes * Equilibrage.PointsParDefi);
            s.DemandesTenues = v.DemandesTenues;
            s.PointsDemandes = (int)Math.Round(s.DemandesTenues * Equilibrage.PointsParDemande);
            s.PrixObtenus = v.PrixObtenus;
            s.PointsJury = v.PointsDuJury;
            s.PromessesTenues = v.PromessesTenues;
            s.PointsJalons = (int)Math.Round(v.JalonsRemportes * Equilibrage.PointsParJalon);
            s.PointsPromesses = (int)Math.Round(s.PromessesTenues * Equilibrage.PointsParPromesse);
            return s;
        }
    }
}
