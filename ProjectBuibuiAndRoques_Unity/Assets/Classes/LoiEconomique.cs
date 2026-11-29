using System.Globalization;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// Effet en argent par habitant concerné et par tour.
    /// En effet positif c'est une recette, en contrepartie c'est une dépense.
    /// </summary>
    class LoiEconomique : Loi
    {
        ClasseSocial impacter;

        public LoiEconomique(float coef, ClasseSocial impacter) : base(coef)
        {
            this.impacter = impacter;
        }

        public ClasseSocial Impacter { get { return impacter; } }

        /// <summary>Montant par tour.</summary>
        /// <param name="population">{ population totale, aisée, moyenne, ouvrière }</param>
        public float CoutLoi(int[] population)
        {
            if (impacter == ClasseSocial.aisee) return population[1] * Coef;
            if (impacter == ClasseSocial.moyenne) return population[2] * Coef;
            if (impacter == ClasseSocial.ouvriere) return population[3] * Coef;
            return population[0] * Coef;
        }

        public override string Decrire(bool effetPositif)
        {
            string qui = impacter == ClasseSocial.tous ? "habitant"
                : impacter == ClasseSocial.aisee ? "habitant aisé"
                : impacter == ClasseSocial.moyenne ? "habitant de classe moyenne"
                : "habitant ouvrier";
            return (effetPositif ? "+" : "-") + Coef.ToString("0.#", CultureInfo.GetCultureInfo("fr-FR")) + " € par " + qui + " et par mois";
        }
    }
}
