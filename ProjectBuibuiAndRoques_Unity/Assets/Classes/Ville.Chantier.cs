using System;
using System.Collections.Generic;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// Le chantier : déplacer un bâtiment sans le démolir, et dire avant la pose ce qu'un bâtiment changerait
    /// à l'endroit visé (emplois, voisinage, trafic).
    /// </summary>
    public partial class Ville
    {
        #region Déplacement

        /// <summary>Prix d'un déplacement : une part du prix d'achat.</summary>
        public float CoutDeDeplacement(Amenagement a)
        {
            return a == null ? 0f : (float)Math.Round(a.Prix * Equilibrage.PartPrixDeplacement);
        }

        /// <summary>
        /// Pourquoi ce bâtiment ne peut pas être déplacé à cet endroit, en une phrase pour le joueur ; null s'il
        /// peut l'être. Il doit tenir sur des cases libres (les siennes comptent comme libres) et y rester relié
        /// à la sortie : c'est ce qui lui évite de perdre ses habitants, ses employés ou sa production.
        /// </summary>
        public string RaisonDuRefusDeDeplacement(Amenagement a, int x, int y, UnityEngine.Vector3 rotation)
        {
            if (a == null || a is Route || !amenagements.Contains(a)) return "Ce bâtiment ne se déplace pas.";
            int ancienX = a.PosX, ancienY = a.PosY;
            UnityEngine.Vector3 ancienne = a.Rotation;
            if (x == ancienX && y == ancienY && MemeOrientation(rotation, ancienne)) return "« " + a.NomAffiche + " » est déjà à cet endroit.";
            try
            {
                a.PosX = x;
                a.PosY = y;
                a.Rotation = rotation;
                if (!map.PlaceLibreEnIgnorant(a, a)) return SurLEau(a) ? "On ne construit pas sur l'eau : seule une route peut la franchir." : "Emplacement occupé ou hors de la carte.";
                if (!map.SeraitRelie(a)) return "Un bâtiment déplacé doit rester relié : une route qui mène à la sortie doit passer devant " + (a.Entrees.Length > 1 ? "chacune de ses entrées." : "son entrée.");
                if (CoutDeDeplacement(a) > argent) return "Pas assez d'argent : déplacer « " + a.NomAffiche + " » coûte " + Texte.Nombre(CoutDeDeplacement(a)) + ".";
                return null;
            }
            finally
            {
                a.PosX = ancienX;
                a.PosY = ancienY;
                a.Rotation = ancienne;
            }
        }

        static bool MemeOrientation(UnityEngine.Vector3 a, UnityEngine.Vector3 b)
        {
            return (int)Math.Round(a.y / 90f) % 4 == (int)Math.Round(b.y / 90f) % 4;
        }

        /// <summary>
        /// Déplace un bâtiment posé. C'est le même bâtiment qui change de place : ses habitants, ses employés,
        /// son stock et ses réglages le suivent, personne ne déménage et rien ne s'arrête.
        /// </summary>
        /// <returns>Faux si le déplacement est refusé ; rien n'est alors modifié.</returns>
        public bool Deplacer(Amenagement a, int x, int y, UnityEngine.Vector3 rotation)
        {
            if (RaisonDuRefusDeDeplacement(a, x, y, rotation) != null) return false;
            float cout = CoutDeDeplacement(a);
            map.SupprimerBatiment(a);
            a.PosX = x;
            a.PosY = y;
            a.Rotation = rotation;
            map.PlacerUnBatiment(a, this);
            argent -= cout;
            return true;
        }

        #endregion

        #region Bilan avant la pose

        /// <summary>Véhicules par mois qu'un bâtiment enverrait sur sa rue une fois plein.</summary>
        static float TraficAttendu(Amenagement a)
        {
            Logement l = a as Logement;
            if (l != null) return l.CapaciteMax / Equilibrage.PersonnesParVehicule;
            IEmployable e = a as IEmployable;
            if (e != null) return (e.NbrEmployeMaxAise + e.NbrEmployeMaxMoyenne + e.NbrEmployeMaxOuvriere) / Equilibrage.PersonnesParVehicule;
            Bureau b = a as Bureau;
            if (b != null) return b.MaxPlacesDisponible * (Equilibrage.EmploisAisesParPlace + Equilibrage.EmploisMoyensParPlace) / Equilibrage.PersonnesParVehicule;
            Tourisme t = a as Tourisme;
            if (t != null) return t.ImpactTourisme * 2f;
            return 1f;
        }

        static string Signe(float valeur)
        {
            return (valeur >= 0f ? "+" : "−") + Texte.Nombre(Math.Abs((float)Math.Round(valeur)));
        }

        /// <summary>
        /// Ce que changerait un bâtiment posé là où il est tenu (PosX, PosY, Rotation), en quelques notes courtes :
        /// places ou emplois apportés, effet sur les logements voisins, part de la rue qu'il occuperait.
        /// « ignore » : le bâtiment qu'il remplace quand on déplace (il ne compte pas parmi ses propres voisins).
        /// </summary>
        public List<string> BilanDePose(Amenagement a, Amenagement ignore = null)
        {
            List<string> notes = new List<string>();
            if (a == null || a is Route) return notes;

            Logement logement = a as Logement;
            if (logement != null)
            {
                string classe = logement.Classe == ClasseSocial.aisee ? "aisées" : logement.Classe == ClasseSocial.moyenne ? "moyennes" : "ouvrières";
                notes.Add("+" + Texte.Nombre(logement.CapaciteMax) + " places " + classe);
                float agrement = AgrementEn(a.PosX, a.PosY, a.Taille, ignore);
                if (Math.Abs(agrement) >= 1f) notes.Add("voisinage ici : " + Signe(agrement));
            }

            IEmployable e = a as IEmployable;
            Bureau bureau = a as Bureau;
            int ouvriers = e != null ? e.NbrEmployeMaxOuvriere : 0;
            int moyens = e != null ? e.NbrEmployeMaxMoyenne : bureau != null ? bureau.MaxPlacesDisponible * Equilibrage.EmploisMoyensParPlace : 0;
            int aises = e != null ? e.NbrEmployeMaxAise : bureau != null ? bureau.MaxPlacesDisponible * Equilibrage.EmploisAisesParPlace : 0;
            List<string> emplois = new List<string>();
            if (ouvriers > 0) emplois.Add(Texte.Nombre(ouvriers) + " ouvriers");
            if (moyens > 0) emplois.Add(Texte.Nombre(moyens) + " moyens");
            if (aises > 0) emplois.Add(Texte.Nombre(aises) + " aisés");
            if (emplois.Count > 0) notes.Add("emplois : +" + string.Join(", +", emplois.ToArray()) + (bureau != null ? " (une fois loué)" : ""));

            // Les logements que ce bâtiment gênerait ou valoriserait.
            if (logement == null && (RayonDeNuisance(a) > 0 || RayonDAgrement(a) > 0))
            {
                float gene = 0f, valorise = 0f;
                int genes = 0, valorises = 0;
                foreach (Amenagement b in amenagements)
                {
                    if (!(b is Logement) || b == ignore) continue;
                    float effet = EffetSurVoisin(a, b.PosX, b.PosY, b.Taille);
                    if (effet <= -1f) { gene += effet; genes++; }
                    else if (effet >= 1f) { valorise += effet; valorises++; }
                }
                if (genes > 0) notes.Add(Signe(gene / genes) + " de voisinage sur " + genes + (genes > 1 ? " logements" : " logement"));
                if (valorises > 0) notes.Add(Signe(valorise / valorises) + " de voisinage sur " + valorises + (valorises > 1 ? " logements" : " logement"));
            }
            if (a.Pollution > 0) notes.Add("pollution : +" + a.Pollution);

            // La rue devant l'entrée : ce que le bâtiment y ajouterait une fois plein.
            int[] porte = PorteSurLaRue(a);
            if (porte == null) notes.Add("pas de route devant l'entrée");
            else
            {
                float capacite = CapaciteEn(porte[0], porte[1]);
                if (capacite > 0f && capacite < float.MaxValue)
                {
                    float ajout = TraficAttendu(a);
                    float apres = (ChargeEn(porte[0], porte[1]) + ajout) / capacite;
                    notes.Add("trafic : +" + Math.Max(1, (int)Math.Round(ajout / capacite * 100f)) + " % sur cette rue" + (apres > 1f ? " (saturée)" : apres > 0.8f ? " (presque pleine)" : ""));
                }
            }
            return notes;
        }

        #endregion
    }
}
