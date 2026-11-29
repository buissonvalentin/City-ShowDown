using System;
using System.Globalization;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>Effet d'une loi. Le sens du coefficient dépend du type d'effet.</summary>
    public class Loi
    {
        float coef;

        public Loi(float coef)
        {
            this.coef = coef;
        }

        public float Coef { get { return coef; } set { coef = value; } }

        /// <summary>Description courte de l'effet, pour l'interface.</summary>
        public virtual string Decrire(bool effetPositif)
        {
            return "";
        }

        protected string Pourcentage(string cible)
        {
            float pct = (coef - 1f) * 100f;
            string signe = pct >= 0 ? "+" : "-";
            return signe + Math.Abs(pct).ToString("0.#", CultureInfo.GetCultureInfo("fr-FR")) + " % " + cible;
        }
    }
}
