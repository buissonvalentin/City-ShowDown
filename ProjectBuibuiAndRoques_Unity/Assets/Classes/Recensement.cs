using System;
using System.Collections.Generic;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>Un habitant de la ville que l'on peut suivre : son logement, sa classe, son emploi.</summary>
    public class Habitant
    {
        /// <summary>Identifiant stable tant que le logement existe : il permet de retrouver la même personne d'un mois à l'autre.</summary>
        public string Cle;
        public string Nom;
        public ClasseSocial Classe;
        public Amenagement Logement;
        /// <summary>Bâtiment où la personne travaille, ou null si elle est au chômage.</summary>
        public Amenagement Emploi;
    }

    /// <summary>
    /// Tire de la ville un échantillon d'habitants à montrer dans les rues : un pour quelques habitants réels,
    /// répartis comme eux entre les logements, les classes, les employeurs et le chômage.
    /// Le tirage est déterministe : la même ville donne les mêmes personnes.
    /// </summary>
    public static class Recensement
    {
        /// <summary>Un habitant suivi pour autant d'habitants réels (davantage dans une grande ville, pour ne pas dépasser le maximum).</summary>
        public const int HabitantsParPersonne = 10;
        public const int Maximum = 240;

        static readonly string[] prenoms =
        {
            "Camille", "Dominique", "Claude", "Sacha", "Alix", "Charlie", "Morgan", "Lou", "Noa", "Andréa",
            "Maxime", "Stéphane", "Yaël", "Eden", "Louison", "Marley", "Swann", "Ange", "Jade", "Léo",
            "Inès", "Hugo", "Nina", "Paul", "Zoé", "Marius", "Rose", "Jules", "Elsa", "Basile",
        };

        public static float Ratio(Ville v)
        {
            return Math.Max(HabitantsParPersonne, v.Population / (float)Maximum);
        }

        public static List<Habitant> Echantillon(Ville v)
        {
            List<Habitant> liste = new List<Habitant>();
            if (v == null || v.Population <= 0) return liste;
            float ratio = Ratio(v);
            Classe(v, ClasseSocial.ouvriere, v.PopulationOuvriere, v.CapaciteLogementOuvriere, v.PersonneChomageOuvriere, ratio, liste);
            Classe(v, ClasseSocial.moyenne, v.PopulationMoyenne, v.CapaciteLogementMoyenne, v.PersonneChomageMoyenne, ratio, liste);
            Classe(v, ClasseSocial.aisee, v.PopulationAisee, v.CapaciteLogementAisee, v.PersonneChomageAisee, ratio, liste);
            return liste;
        }

        /// <summary>Emplois qu'un bâtiment donne en ce moment à une classe.</summary>
        public static int EmploisDe(Amenagement a, ClasseSocial classe)
        {
            if (!a.EstConnecte) return 0;
            IEmployable e = a as IEmployable;
            if (e != null)
                return classe == ClasseSocial.aisee ? e.NbrEmployeActuelAise : classe == ClasseSocial.moyenne ? e.NbrEmployeActuelMoyenne : e.NbrEmployeActuelOuvriere;
            Bureau b = a as Bureau;
            if (b != null) return classe == ClasseSocial.aisee ? b.EmploisAises : classe == ClasseSocial.moyenne ? b.EmploisMoyens : 0;
            return 0;
        }

        static void Classe(Ville v, ClasseSocial classe, int population, int capacite, int chomeurs, float ratio, List<Habitant> liste)
        {
            if (population <= 0 || capacite <= 0) return;

            // Les logements se remplissent tous au même taux : chacun envoie sa part de personnes.
            List<Habitant> membres = new List<Habitant>();
            float occupation = Math.Min(1f, population / (float)capacite);
            float cumul = 0f;
            foreach (Amenagement a in v.Amenagements)
            {
                Logement l = a as Logement;
                if (l == null || !l.EstConnecte || l.Classe != classe) continue;
                cumul += l.CapaciteMax * occupation;
                int rang = 0;
                while (membres.Count < (int)Math.Round(cumul / ratio))
                {
                    Habitant h = new Habitant { Classe = classe, Logement = l, Cle = l.IdAmenagement + ":" + rang };
                    h.Nom = NomDe(l.IdAmenagement, rang);
                    rang++;
                    membres.Add(h);
                }
            }
            if (membres.Count == 0) return;

            // Les postes, employeur par employeur, dans la même proportion.
            List<Amenagement> postes = new List<Amenagement>();
            cumul = 0f;
            foreach (Amenagement a in v.Amenagements)
            {
                int emplois = EmploisDe(a, classe);
                if (emplois <= 0) continue;
                cumul += emplois;
                while (postes.Count < (int)Math.Round(cumul / ratio)) postes.Add(a);
            }

            // Les chômeurs sont répartis entre tous les logements, pas regroupés dans les derniers.
            int n = membres.Count;
            int sansEmploi = Math.Min(n, (int)Math.Round(chomeurs / ratio));
            int poste = 0;
            for (int i = 0; i < n; i++)
            {
                bool chomage = (i + 1) * sansEmploi / n > i * sansEmploi / n;
                if (!chomage && poste < postes.Count) membres[i].Emploi = postes[poste++];
            }
            liste.AddRange(membres);
        }

        static string NomDe(int idLogement, int rang)
        {
            int h = Math.Abs(idLogement * 7919 + rang * 104729 + 31);
            return prenoms[h % prenoms.Length] + " " + (char)('A' + (h / prenoms.Length) % 26) + ".";
        }
    }
}
