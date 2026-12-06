using System;
using System.Collections.Generic;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>Les lignes du budget mensuel, recettes d'abord, dépenses ensuite.</summary>
    public enum PosteBudget
    {
        ImpotsDesMenages,
        ImpotsDesEntreprises,
        Bureaux,
        Commerces,
        Tourisme,
        Ressources,
        Transports,
        BanqueEtBourse,
        Lois,
        Aides,
        Entretien,
        ServicesMunicipaux
    }

    public partial class Ville
    {
        static readonly int nombreDePostes = Enum.GetValues(typeof(PosteBudget)).Length;
        readonly float[] budget = new float[nombreDePostes];

        /// <summary>Ce qu'un poste a rapporté (positif) ou coûté (négatif) au dernier calcul du revenu.</summary>
        public float Budget(PosteBudget poste) { return budget[(int)poste]; }

        public static string NomDuPoste(PosteBudget poste)
        {
            switch (poste)
            {
                case PosteBudget.ImpotsDesMenages: return "Impôts des ménages";
                case PosteBudget.ImpotsDesEntreprises: return "Impôts des entreprises";
                case PosteBudget.Bureaux: return "Loyers et impôts des bureaux";
                case PosteBudget.Commerces: return "Ventes des commerces";
                case PosteBudget.Tourisme: return "Tourisme";
                case PosteBudget.Ressources: return "Eau, électricité, nourriture";
                case PosteBudget.Transports: return "Transports en commun";
                case PosteBudget.BanqueEtBourse: return "Banque et bourse";
                case PosteBudget.Lois: return "Lois";
                case PosteBudget.Aides: return "Aides reçues";
                case PosteBudget.Entretien: return "Entretien des bâtiments";
                default: return "Services municipaux";
            }
        }

        /// <summary>Les postes non nuls du dernier mois, du plus gros gain à la plus grosse dépense.</summary>
        public List<KeyValuePair<PosteBudget, float>> DetailDuBudget()
        {
            List<KeyValuePair<PosteBudget, float>> lignes = new List<KeyValuePair<PosteBudget, float>>();
            for (int i = 0; i < nombreDePostes; i++)
                if (Math.Abs(budget[i]) >= 0.5f) lignes.Add(new KeyValuePair<PosteBudget, float>((PosteBudget)i, budget[i]));
            lignes.Sort((a, b) => b.Value.CompareTo(a.Value));
            return lignes;
        }

        /// <summary>Total des recettes du dernier mois (postes positifs).</summary>
        public float RecettesDuMois
        {
            get { float s = 0f; foreach (float f in budget) if (f > 0f) s += f; return s; }
        }

        /// <summary>Total des dépenses du dernier mois (postes négatifs), en valeur positive.</summary>
        public float DepensesDuMois
        {
            get { float s = 0f; foreach (float f in budget) if (f < 0f) s -= f; return s; }
        }

        /// <summary>
        /// Points de bonheur perdus parce que la caisse déborde : au-delà de la cagnotte tolérée, les habitants
        /// ne comprennent pas qu'on les impose pour entasser. Rien en bac à sable, où l'argent ne compte pas.
        /// </summary>
        public float MalusDeCagnotte
        {
            get
            {
                if (Mode == ModeDeJeu.BacASable) return 0f;
                float exces = argent - Equilibrage.CagnotteToleree;
                if (exces <= 0f) return 0f;
                return Math.Min(Equilibrage.BonheurPerduCagnotteMax, exces / Equilibrage.EurosParPointDeGrogne);
            }
        }
    }
}
