using System.Collections.Generic;
using UnityEngine;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>Un aménagement tel qu'il est écrit dans une sauvegarde.</summary>
    public class EtatAmenagement
    {
        public string Nom;
        public int X;
        public int Y;
        public float RotX;
        public float RotY;
        public float RotZ;
        public bool EstSortie;
        /// <summary>Réglages du joueur (production, prix, véhicules...), selon le type de bâtiment.</summary>
        public float[] Reglages;
        /// <summary>Autonomie de stock (commerces, usines, fermes) ; négatif dans une ancienne sauvegarde.</summary>
        public float Stock = -1f;
        /// <summary>Route interdite aux camions ; logement ouvrier passé à la classe aisée.</summary>
        public bool SansCamions, Gentrifie;
    }

    public class EtatBonus
    {
        public string Nom;
        public bool Actif;
        public int DureeRestante;
    }

    public class EtatDefi
    {
        public TypeDefi Type;
        public int TourRemporte;
    }

    /// <summary>
    /// Photographie d'une partie, faite pour être écrite dans un fichier puis relue.
    /// On n'enregistre que ce que le joueur a décidé ou obtenu : les caractéristiques des bâtiments,
    /// des lois et des défis sont toujours reprises du code, ce qui garde les anciennes sauvegardes
    /// cohérentes avec l'équilibrage courant.
    /// </summary>
    public class EtatPartie
    {
        public int Version = 2;
        public ModeDeJeu Mode;
        public int TempsRestant;
        /// <summary>Temps de jeu écoulé (-1 dans une ancienne sauvegarde : on le déduit du nombre de mois).</summary>
        public float TempsEcoule = -1f;
        public float TempsDansLeMois;
        public int NumeroTour;
        public int QuotaPointBonus;
        public float Argent;
        public float Revenu;
        public float ImpotAisee;
        public float ImpotMoyenne;
        public float ImpotOuvriere;
        public float ImpotEntreprise;
        public int PopulationAisee;
        public int PopulationMoyenne;
        public int PopulationOuvriere;
        public float Bonheur;
        public float BonheurAisee;
        public float BonheurMoyenne;
        public float BonheurOuvriere;
        public float Culture;
        public float Attractivite;
        // Règles optionnelles et progression de la partie
        public bool Relief, Evenements, Objectifs, Paliers, FinDeMandat, Societe, Jury, Trimestres;
        /// <summary>Trimestres, cartes, décrets et promesses (null dans une ancienne sauvegarde).</summary>
        public EtatMandat Mandat;
        public int Graine;
        public int NombreDeTours;
        public int PopulationMax;
        public TypeEvenement Evenement;
        public int EvenementToursRestants;
        public int ProchainEvenement = -1;
        public List<int> EtatsObjectifs = new List<int>();

        public List<EtatAmenagement> Amenagements = new List<EtatAmenagement>();
        public List<string> LoisActives = new List<string>();
        public List<EtatBonus> Bonus = new List<EtatBonus>();
        public List<EtatDefi> DefisRemportes = new List<EtatDefi>();

        public static EtatPartie Capturer(Ville v)
        {
            EtatPartie e = new EtatPartie();
            e.Mode = v.Mode;
            e.TempsRestant = v.TempsRestant;
            e.TempsEcoule = v.TempsEcoule;
            e.TempsDansLeMois = v.TempsDansLeMois;
            e.NumeroTour = v.NumeroTour;
            e.QuotaPointBonus = v.QuotaPointBonus;
            e.Argent = v.Argent;
            e.Revenu = v.Revenu;
            e.ImpotAisee = v.CoefImpotAisee;
            e.ImpotMoyenne = v.CoefImpotMoyenne;
            e.ImpotOuvriere = v.CoefImpotOuvriere;
            e.ImpotEntreprise = v.CoefImpotEntreprise;
            e.PopulationAisee = v.PopulationAisee;
            e.PopulationMoyenne = v.PopulationMoyenne;
            e.PopulationOuvriere = v.PopulationOuvriere;
            e.Bonheur = v.Bonheur;
            e.BonheurAisee = v.BonheurAisee;
            e.BonheurMoyenne = v.BonheurMoyenne;
            e.BonheurOuvriere = v.BonheurOuvriere;
            e.Culture = v.Culture;
            e.Attractivite = v.Attractivite;
            OptionsPartie o = v.Options;
            e.Relief = o.Relief; e.Evenements = o.Evenements; e.Objectifs = o.Objectifs; e.Paliers = o.Paliers; e.FinDeMandat = o.FinDeMandat; e.Societe = o.Societe; e.Jury = o.Jury; e.Trimestres = o.Trimestres;
            e.Mandat = v.CapturerLeMandat();
            e.Graine = o.Graine;
            e.NombreDeTours = o.NombreDeTours;
            e.PopulationMax = v.PopulationMax;
            e.Evenement = v.EvenementEnCours != null ? v.EvenementEnCours.Type : TypeEvenement.Aucun;
            e.EvenementToursRestants = v.EvenementEnCours != null ? v.EvenementEnCours.ToursRestants : 0;
            e.ProchainEvenement = v.ProchainEvenement;
            foreach (Objectif objectif in v.Objectifs) e.EtatsObjectifs.Add((int)objectif.Etat);

            foreach (Amenagement a in v.Amenagements)
            {
                EtatAmenagement ea = new EtatAmenagement();
                ea.Nom = a.Nom;
                ea.X = a.PosX;
                ea.Y = a.PosY;
                ea.RotX = a.Rotation.x;
                ea.RotY = a.Rotation.y;
                ea.RotZ = a.Rotation.z;
                ea.EstSortie = a is Route && (a as Route).EstSortie;
                ea.Reglages = LireReglages(a);
                ea.Stock = a.Autonomie;
                ea.SansCamions = a is Route && (a as Route).SansCamions;
                ea.Gentrifie = a is Logement && (a as Logement).Gentrifie;
                e.Amenagements.Add(ea);
            }

            foreach (Legislation l in v.LoisExistantes)
                if (l.Active) e.LoisActives.Add(l.Nom);

            foreach (Bonus b in v.BonusExistant)
                e.Bonus.Add(new EtatBonus { Nom = b.Nom, Actif = b.Active, DureeRestante = b.DureeBonus });

            foreach (Defi d in v.Defis)
                if (d.Remporte) e.DefisRemportes.Add(new EtatDefi { Type = d.Type, TourRemporte = d.TourRemporte });

            return e;
        }

        /// <summary>
        /// Reconstruit la ville. Les aménagements inconnus du catalogue (sauvegarde d'une autre version)
        /// ou qui ne tiennent plus sur la carte sont ignorés.
        /// </summary>
        public Ville Restaurer()
        {
            Ville v = new Ville(Argent, Equilibrage.TailleCarte);
            v.Mode = Mode;
            // Le relief d'abord : les bâtiments reposés ensuite rasent les mêmes bois qu'à l'origine.
            if (Relief) v.Map.GenererRelief(Graine);

            foreach (EtatAmenagement ea in Amenagements)
            {
                Amenagement a;
                // Les sauvegardes d'avant les deux hôtels ne connaissent que « Hôtel » : c'est le palace.
                string nomLu = ea.Nom == "Hôtel" ? "Palace Hôtel" : ea.Nom;
                if (ea.EstSortie)
                    a = new Route("Route", 0, 1, ea.X, ea.Y, true);
                else if (Catalogue.Contient(nomLu))
                    a = Catalogue.Creer(nomLu, ea.X, ea.Y);
                else
                    continue;
                if (!v.Map.VerifierPlace(a)) continue;
                a.Rotation = new Vector3(ea.RotX, ea.RotY, ea.RotZ);
                EcrireReglages(a, ea.Reglages);
                if (ea.Stock >= 0f) a.Autonomie = ea.Stock;
                if (ea.SansCamions && a is Route) (a as Route).SansCamions = true;
                if (ea.Gentrifie && a is Logement) Ville.ChangerDeMains(a as Logement);
                v.Amenagements.Add(a);
                // Pose sans passer par l'achat : la ville a déjà payé ce bâtiment.
                v.Map.PlacerUnBatiment(a, v);
            }

            v.TempsRestant = TempsRestant;
            v.TempsEcoule = TempsEcoule >= 0f ? TempsEcoule : NumeroTour * Equilibrage.DureeTourSecondes;
            v.TempsDansLeMois = Mathf.Clamp(TempsDansLeMois, 0f, Equilibrage.DureeTourSecondes - 0.01f);
            v.NumeroTour = NumeroTour;
            v.AppliquerOptions(new OptionsPartie { Relief = Relief, Evenements = Evenements, Objectifs = Objectifs, Paliers = Paliers, FinDeMandat = FinDeMandat, Societe = Societe, Jury = Jury, Trimestres = Trimestres, Graine = Graine, NombreDeTours = NombreDeTours });
            v.QuotaPointBonus = QuotaPointBonus;
            v.Argent = Argent;
            v.Revenu = Revenu;
            v.CoefImpotAisee = ImpotAisee;
            v.CoefImpotMoyenne = ImpotMoyenne;
            v.CoefImpotOuvriere = ImpotOuvriere;
            v.CoefImpotEntreprise = ImpotEntreprise;
            v.PopulationAisee = PopulationAisee;
            v.PopulationMoyenne = PopulationMoyenne;
            v.PopulationOuvriere = PopulationOuvriere;
            v.Population = PopulationAisee + PopulationMoyenne + PopulationOuvriere;
            v.Bonheur = Bonheur;
            v.BonheurAisee = BonheurAisee;
            v.BonheurMoyenne = BonheurMoyenne;
            v.BonheurOuvriere = BonheurOuvriere;
            v.Culture = Culture;
            v.Attractivite = Attractivite;

            foreach (string nom in LoisActives)
            {
                Legislation l = v.TrouverLoi(nom);
                if (l != null) l.Active = true;
            }

            foreach (EtatBonus eb in Bonus)
            {
                Bonus b = v.TrouverBonus(eb.Nom);
                if (b == null) continue;
                b.Active = eb.Actif;
                b.DureeBonus = eb.DureeRestante;
            }

            foreach (EtatDefi ed in DefisRemportes)
                foreach (Defi d in v.Defis)
                    if (d.Type == ed.Type)
                    {
                        d.Remporte = true;
                        d.TourRemporte = ed.TourRemporte;
                    }

            v.Argent = Argent;
            v.RestaurerProgression(PopulationMax, Evenement, EvenementToursRestants, ProchainEvenement, EtatsObjectifs);
            v.RestaurerLeMandat(Mandat);
            v.CalculLogements();
            v.CalculRessourcesConsomme();
            v.CalculRessourcesProduite();
            return v;
        }

        static float[] LireReglages(Amenagement a)
        {
            if (a is CompagnieEau) return new float[] { (a as CompagnieEau).EauProduite };
            if (a is CompagnieElectricite) return new float[] { (a as CompagnieElectricite).EnergieProduite };
            if (a is Primaire) return new float[] { (a as Primaire).NourritureProduite };
            if (a is Commercant) return new float[] { (a as Commercant).PrixVente };
            if (a is Bureau) return new float[] { (a as Bureau).PlacesOccupees };
            if (a is CompagnieTransport)
            {
                CompagnieTransport t = a as CompagnieTransport;
                return new float[] { t.NombreTransport, t.CapaciteTransport, t.PrixTransport };
            }
            return null;
        }

        static void EcrireReglages(Amenagement a, float[] r)
        {
            if (r == null || r.Length == 0) return;
            if (a is CompagnieEau) (a as CompagnieEau).EauProduite = (int)r[0];
            else if (a is CompagnieElectricite) (a as CompagnieElectricite).EnergieProduite = (int)r[0];
            else if (a is Primaire) (a as Primaire).NourritureProduite = (int)r[0];
            else if (a is Commercant) (a as Commercant).PrixVente = r[0];
            else if (a is Bureau) (a as Bureau).PlacesOccupees = (int)r[0];
            else if (a is CompagnieTransport && r.Length >= 3)
            {
                CompagnieTransport t = a as CompagnieTransport;
                t.NombreTransport = (int)r[0];
                t.CapaciteTransport = (int)r[1];
                t.PrixTransport = r[2];
            }
        }
    }
}
