using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// Une loi votable par le joueur : un prix d'adoption, un coût mensuel,
    /// un effet positif et une contrepartie.
    /// </summary>
    public class Legislation
    {
        string nom;
        string description;
        bool active;
        int prixLoi;
        int prixAnnulation;
        int coutMensuel;
        Loi positive;
        Loi negative;

        public Legislation(string nom, string description, bool active, int prixLoi, int coutMensuel, Loi effetPositif, Loi effetnegatif)
        {
            this.nom = nom;
            this.description = description;
            this.active = active;
            this.prixLoi = prixLoi;
            this.prixAnnulation = (int)(prixLoi * Equilibrage.PartPrixAnnulationLoi);
            this.coutMensuel = coutMensuel;
            this.positive = effetPositif;
            this.negative = effetnegatif;
        }

        public int CoutMensuel { get { return coutMensuel; } set { coutMensuel = value; } }
        public string Nom { get { return nom; } set { nom = value; } }
        public bool Active { get { return active; } set { active = value; } }
        public int PrixLoi { get { return prixLoi; } set { prixLoi = value; } }
        public int PrixAnnulation { get { return prixAnnulation; } set { prixAnnulation = value; } }
        public string Description { get { return description; } set { description = value; } }

        internal Loi Positive { get { return positive; } set { positive = value; } }
        internal Loi Negative { get { return negative; } set { negative = value; } }

        /// <summary>
        /// Texte affiché au joueur : l'idée de la loi puis ses chiffres,
        /// sur le modèle « Prix 150 000 · Coût mensuel 3 000 · Effets : +3 % bonheur ».
        /// </summary>
        public string Resume()
        {
            CultureInfo fr = CultureInfo.GetCultureInfo("fr-FR");
            List<string> morceaux = new List<string>();
            morceaux.Add("Prix " + prixLoi.ToString("N0", fr) + " €");
            if (coutMensuel != 0)
                morceaux.Add("Coût mensuel " + coutMensuel.ToString("N0", fr) + " €");
            string effets = "";
            if (positive != null) effets += positive.Decrire(true);
            if (negative != null) effets += (effets == "" ? "" : ", ") + negative.Decrire(false);
            if (effets != "") morceaux.Add("Effets : " + effets);
            return description + "\n" + string.Join(" · ", morceaux.ToArray());
        }
    }
}
