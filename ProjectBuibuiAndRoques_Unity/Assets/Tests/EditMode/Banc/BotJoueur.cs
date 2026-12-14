using System;
using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using Regles = ProjectRoquesAndBuiBui.Equilibrage;

namespace CityShowdown.Tests.Banc
{
    /// <summary>Façon de jouer d'un joueur simulé.</summary>
    public class ProfilBot
    {
        public string Nom;
        /// <summary>Nombre de bâtiments posés par tour : la limite d'un humain qui clique (les routes ne comptent pas).</summary>
        public int ClicsParTour = 4;
        /// <summary>Ajuste la production des compagnies au besoin, comme un joueur attentif.</summary>
        public bool RegleProduction = true;
        public bool ConstruitCulture = true;
        public bool ConstruitTourisme = true;
        public bool UtiliseLois = false;
        public bool UtiliseBonus = false;
        /// <summary>Préfère les éoliennes au charbon et plante des forêts quand la pollution monte.</summary>
        public bool GerePollution = false;
        /// <summary>Points d'impôt ajoutés aux taux de départ des trois classes.</summary>
        public float SupplementImpots = 0f;
        /// <summary>Construit aussi les services : marché couvert, médiathèque, station d'épuration, hôtel, hôpital, gare routière, banque.</summary>
        public bool ConstruitServices = false;
        /// <summary>Raccorde la ville au train (puis à l'avion) quand la route ne suffit plus à amener les candidats.</summary>
        public bool ConstruitDesserte = false;
        /// <summary>Ne construit rien du tout.</summary>
        public bool Inactif = false;

        public static ProfilBot Inactifs() { return new ProfilBot { Nom = "Ne fait rien", Inactif = true }; }
        public static ProfilBot Debutant() { return new ProfilBot { Nom = "Débutant", ClicsParTour = 2, RegleProduction = false, ConstruitCulture = false, ConstruitTourisme = false }; }
        public static ProfilBot Moyen() { return new ProfilBot { Nom = "Joueur moyen", ClicsParTour = 3, RegleProduction = false }; }
        public static ProfilBot Bon() { return new ProfilBot { Nom = "Bon joueur", ClicsParTour = 5, UtiliseBonus = true, GerePollution = true, ConstruitDesserte = true }; }
        public static ProfilBot Expert() { return new ProfilBot { Nom = "Expert", ClicsParTour = 8, UtiliseBonus = true, UtiliseLois = true, GerePollution = true, SupplementImpots = 2f, ConstruitDesserte = true }; }
        public static ProfilBot ExpertServices() { ProfilBot p = Expert(); p.Nom = "Expert avec services"; p.ConstruitServices = true; return p; }
        public static ProfilBot BonServices() { ProfilBot p = Bon(); p.Nom = "Bon joueur avec services"; p.ConstruitServices = true; return p; }
        public static ProfilBot ImpotsPlus5() { return new ProfilBot { Nom = "Impôts +5 points", ClicsParTour = 5, UtiliseBonus = true, SupplementImpots = 5f, ConstruitDesserte = true }; }
        public static ProfilBot Fiscaliste() { return new ProfilBot { Nom = "Impôts +10 points", ClicsParTour = 5, UtiliseBonus = true, SupplementImpots = 10f }; }
        public static ProfilBot SansServices() { return new ProfilBot { Nom = "Sans culture ni tourisme", ClicsParTour = 5, UtiliseBonus = true, ConstruitCulture = false, ConstruitTourisme = false, ConstruitDesserte = true }; }
    }

    public class PointDeSuivi
    {
        public int Tour;
        public int Population;
        public float Argent;
        public float Revenu;
        public float Bonheur;
    }

    public class ResultatPartie
    {
        public ProfilBot Profil;
        public ConfigPartie Config;
        public Ville Ville;
        public Score Score;
        public int BatimentsConstruits;
        public float ArgentMinimum = float.MaxValue;
        public List<PointDeSuivi> Suivi = new List<PointDeSuivi>();
    }

    /// <summary>
    /// Joueur simulé : il construit une ville rue par rue en suivant des priorités simples
    /// (ressources, emplois, culture, logements). Il sert à mesurer l'équilibrage sans jouer à la main.
    /// Il n'est pas optimal, mais il ressemble à un joueur méthodique limité par sa vitesse de clic.
    /// </summary>
    public class BotJoueur
    {
        const int ProfondeurMax = 10;      // profondeur constructible de chaque côté d'une rue
        const float Reserve = 150000f;     // argent que le bot garde toujours de côté

        class Rangee
        {
            public int Y;
            public int CurseurHaut = 1;
            public int CurseurBas = 1;
            /// <summary>Première colonne qui n'est plus à bâtir de chaque côté : une gare au bout de la rue la réserve.</summary>
            public int FinHaut = Regles.TailleCarte, FinBas = Regles.TailleCarte;
            public bool Construite;
        }

        readonly Ville v;
        readonly ProfilBot profil;
        readonly List<Rangee> rangees = new List<Rangee>();
        int clicsRestants;
        int batimentsConstruits;
        bool mairieConstruite;

        public BotJoueur(Ville ville, ProfilBot profil)
        {
            v = ville;
            this.profil = profil;
            // Rues parallèles espacées de 22 cases, reliées par la colonne x = 0 où se trouve la sortie.
            foreach (int y in new[] { Ville.SortieY, 63, 19, 85, 107 })
                rangees.Add(new Rangee { Y = y });
        }

        public static ResultatPartie Jouer(ConfigPartie config, ProfilBot profil)
        {
            return Jouer(config, profil, config.NombreDeTours);
        }

        public static ResultatPartie Jouer(ConfigPartie config, ProfilBot profil, int nombreDeTours)
        {
            Ville ville = Ville.NouvellePartie(config);
            BotJoueur bot = new BotJoueur(ville, profil);
            ResultatPartie resultat = new ResultatPartie { Profil = profil, Config = config, Ville = ville };

            ville.CoefImpotAisee += profil.SupplementImpots;
            ville.CoefImpotMoyenne += profil.SupplementImpots;
            ville.CoefImpotOuvriere += profil.SupplementImpots;

            for (int tour = 1; tour <= nombreDeTours; tour++)
            {
                if (!profil.Inactif) bot.JouerTour(tour);
                ville.Tour();
                resultat.ArgentMinimum = Math.Min(resultat.ArgentMinimum, ville.Argent);
                if (tour % 10 == 0 || tour == nombreDeTours)
                    resultat.Suivi.Add(new PointDeSuivi { Tour = tour, Population = ville.Population, Argent = ville.Argent, Revenu = ville.Revenu, Bonheur = ville.Bonheur });
            }

            resultat.Score = ville.CalculerScore();
            resultat.BatimentsConstruits = bot.batimentsConstruits;
            return resultat;
        }

        void JouerTour(int tour)
        {
            clicsRestants = profil.ClicsParTour;

            if (profil.UtiliseBonus && tour == 1)
                v.ActiverBonus(Ville.BonusAideVersement);
            if (profil.UtiliseBonus && tour == 60)
            {
                v.ActiverBonus(Ville.BonusTheShow);
                v.ActiverBonus(Ville.BonusEcole);
            }
            if (profil.UtiliseLois && tour == 40)
            {
                // Une ville cultivée et heureuse peut se permettre une loi qui rapporte.
                v.ActiverLegislation("Subventions culturelles");
                v.ActiverLegislation("Travail le dimanche");
            }

            for (int garde = 0; garde < 40 && clicsRestants > 0; garde++)
                if (!UneAction()) break;

            if (profil.RegleProduction) ReglerProduction();
        }

        #region Priorités

        /// <summary>Fait la construction la plus urgente. Faux s'il n'y a rien à faire ou pas assez d'argent.</summary>
        bool UneAction()
        {
            int capacite = v.CapaciteLogement;
            int cible = Math.Max(capacite, 100);
            float partUtile = profil.RegleProduction ? 1f : 0.5f;   // sans réglage, une compagnie tourne à mi-régime

            // 1. Eau, électricité, nourriture pour tous les logements
            float eauMax = 0, energieMax = 0, nourritureMax = 0;
            int postesAises = 0, postesMoyens = 0, postesOuvriers = 0;
            int niveauCulture = 0, niveauTourisme = 0;
            foreach (Amenagement a in v.Amenagements)
            {
                if (a is CompagnieEau) eauMax += (a as CompagnieEau).ProductionMax;
                // Une éolienne ne donne que 55 % par vent nul ; une centrale tourne presque à plein une fois pourvue.
                if (a is CompagnieElectricite) energieMax += (a as CompagnieElectricite).ProductionMax * (a.Pollution > 0 ? 0.9f : Regles.ProductionEolienneMin);
                if (a is Primaire) nourritureMax += (a as Primaire).ProductionMax * 0.85f;
                IEmployable e = a as IEmployable;
                if (e != null)
                {
                    postesAises += e.NbrEmployeMaxAise;
                    postesMoyens += e.NbrEmployeMaxMoyenne;
                    postesOuvriers += e.NbrEmployeMaxOuvriere;
                }
                Bureau b = a as Bureau;
                if (b != null)
                {
                    // Un bureau n'est jamais plein : on compte 80 % de ses places.
                    postesAises += (int)(b.MaxPlacesDisponible * 0.8f) * Regles.EmploisAisesParPlace;
                    postesMoyens += (int)(b.MaxPlacesDisponible * 0.8f) * Regles.EmploisMoyensParPlace;
                }
                if (a is Culture) niveauCulture += (a as Culture).NiveauCulture;
                if (a is Tourisme) niveauTourisme += (a as Tourisme).ImpactTourisme;
            }

            // Les activités consomment aussi de l'eau et de l'électricité (fermes, usines, centrales, postes de travail).
            float eauActivites = 0, energieActivites = 0;
            foreach (Amenagement a in v.Amenagements)
            {
                eauActivites += Ville.EauConsommeePar(a);
                energieActivites += Ville.EnergieConsommeePar(a);
            }
            float besoinEau = cible * Regles.EauParHabitant + eauActivites;
            float besoinEnergie = cible * Regles.EnergieParHabitant + energieActivites;
            float besoinNourriture = cible * Regles.NourritureParHabitant;

            if (eauMax * partUtile < besoinEau) return Construire("Tous Allo");
            if (energieMax * partUtile < besoinEnergie)
            {
                if (profil.GerePollution) return Construire(besoinEnergie > 3000000f && v.Argent > 8000000f ? "Centrale Nucléaire" : "Parc Eolienne");
                return Construire(besoinEnergie > 1000000f && v.Argent > 3000000f ? "Centrale à Charbon" : "Parc Eolienne");
            }
            if (profil.GerePollution && v.Pollution >= 12f) return Construire("Foret");
            if (nourritureMax * partUtile < besoinNourriture)
                return Construire(besoinNourriture > 2500 && v.Argent > 2000000f ? "Ferme t'a Bouc Heu" : "Ferme Bio");

            // 2. Mairie avant le plafond de population
            if (!mairieConstruite && capacite > Regles.PopulationMaxSansMairie * 0.7f)
            {
                if (!Construire("Merry Chrismas")) return false;
                mairieConstruite = true;
                return true;
            }

            // 3. Un emploi pour chaque logement
            if (postesOuvriers < v.CapaciteLogementOuvriere)
                return Construire(v.Argent > 4000000f ? "Usine de Aime ST" : "Usine De recyclage");
            if (postesMoyens < v.CapaciteLogementMoyenne)
                return Construire(v.Argent > 3000000f ? "SuperMarché" : "Caffe");
            if (postesAises < v.CapaciteLogementAisee)
                return Construire(v.Argent > 5000000f ? "Moyen Bureau" : "Petit Bureau");

            // 3 ter. La route ne suffit plus à amener les candidats : une gare contre la voie, puis l'aéroport
            if (profil.ConstruitDesserte && v.ArriveesRefusees > 0)
            {
                if (v.GaresFerroviaires < Regles.GaresComptees && ConstruireGare()) return true;
                if (v.GaresFerroviaires >= Regles.GaresComptees && !v.AUnAeroport && v.Argent > 12000000f && Construire("Aéroport")) return true;
            }

            // 3 bis. Les services, un par un, quand la ville a la taille et la caisse pour eux
            if (profil.ConstruitServices)
            {
                string service = ServiceAConstruire();
                if (service != null) return Construire(service);
            }

            // 4. Culture et tourisme proportionnés à la ville
            if (profil.ConstruitCulture)
            {
                float besoinCulture = (cible + Regles.HabitantsParPointDeCulture) / (float)Regles.HabitantsParPointDeCulture;
                if (niveauCulture < besoinCulture * 0.8f)
                    return Construire(v.Argent > 3000000f ? "Cinéma" : "Ecole");
            }
            if (profil.ConstruitTourisme)
            {
                float besoinTourisme = (cible + Regles.HabitantsParPointDeTourisme) / (float)Regles.HabitantsParPointDeTourisme;
                if (niveauTourisme < besoinTourisme * 0.5f)
                    return Construire(v.Argent > 6000000f ? "Le Buisson" : "Foret");
            }

            // 5. Des logements dès qu'il n'en reste plus assez de libres
            int libres = capacite - v.Population;
            if (libres < Math.Max(80, v.Population * 0.3f))
                return ConstruireLogement();

            return false;
        }

        static readonly string[] services = { "Marché couvert", "Médiathèque", "Station d'épuration", "Palace Hôtel", "Hôpital", "Gare routière", "Banque" };
        static readonly int[] populationPourService = { 300, 500, 600, 800, 1000, 1200, 1000 };

        /// <summary>Premier service que la ville n'a pas encore, si elle est assez grande et garde un million de côté après l'achat.</summary>
        string ServiceAConstruire()
        {
            for (int i = 0; i < services.Length; i++)
            {
                if (v.Population < populationPourService[i]) continue;
                bool present = false;
                foreach (Amenagement a in v.Amenagements)
                    if (a.Nom == services[i]) { present = true; break; }
                if (present) continue;
                if (v.Argent < Catalogue.Creer(services[i]).Prix + 1000000f) continue;
                return services[i];
            }
            return null;
        }

        bool ConstruireLogement()
        {
            int total = v.CapaciteLogement + 50;
            float manqueAises = Regles.PartAisee * total - v.CapaciteLogementAisee;
            float manqueMoyens = Regles.PartMoyenne * total - v.CapaciteLogementMoyenne;
            float manqueOuvriers = Regles.PartOuvriere * total - v.CapaciteLogementOuvriere;
            bool riche = v.Argent > 3000000f;

            if (manqueOuvriers >= manqueMoyens && manqueOuvriers >= manqueAises)
                return Construire(riche ? "Immeuble d'Ouvriers" : "Résidence Ouvrière");
            if (manqueMoyens >= manqueAises)
                return Construire(riche ? "Immeuble Moyenne" : "Résidence Moyenne");
            return Construire(riche ? "Immeuble de Luxe" : "Maison Aisée");
        }

        /// <summary>Cale la production sur le besoin du tour suivant, compagnie après compagnie.</summary>
        void ReglerProduction()
        {
            float populationPrevue = v.Population * 1.25f + 60f;

            // La nourriture d'abord : l'irrigation des fermes pèse ensuite sur le besoin en eau.
            float nourriture = populationPrevue * Regles.NourritureParHabitant;
            foreach (Amenagement a in v.Amenagements)
            {
                Primaire p = a as Primaire;
                if (p == null) continue;
                // Le réglage vise le besoin une fois le rendement appliqué (personnel, eau).
                p.NourritureProduite = (int)Math.Min(p.ProductionMax, Math.Max(0f, nourriture / Math.Max(0.3f, v.Rendement(p))));
                nourriture -= v.ProductionReelle(p);
            }

            float energie = populationPrevue * Regles.EnergieParHabitant;
            foreach (Amenagement a in v.Amenagements) energie += Ville.EnergieConsommeePar(a);
            foreach (Amenagement a in v.Amenagements)
            {
                CompagnieElectricite cel = a as CompagnieElectricite;
                if (cel == null) continue;
                // Marge pour le vent du mois suivant et le personnel manquant.
                cel.EnergieProduite = (int)Math.Min(cel.ProductionMax, Math.Max(0f, energie / Math.Max(0.3f, v.Rendement(cel) * 0.85f)));
                energie -= v.ProductionReelle(cel);
            }

            float eau = populationPrevue * Regles.EauParHabitant;
            foreach (Amenagement a in v.Amenagements) eau += Ville.EauConsommeePar(a);
            foreach (Amenagement a in v.Amenagements)
            {
                CompagnieEau ce = a as CompagnieEau;
                if (ce == null) continue;
                ce.EauProduite = (int)Math.Min(ce.ProductionMax, Math.Max(0f, eau));
                eau -= ce.EauProduite;
            }
        }

        #endregion

        #region Construction

        bool Construire(string nom)
        {
            Amenagement a = Catalogue.Creer(nom);
            if (a.Prix > v.Argent - Reserve) return false;
            if (a.Taille > ProfondeurMax) return false;

            foreach (Rangee r in rangees)
            {
                bool haut = r.CurseurHaut <= r.CurseurBas;
                if ((haut ? r.CurseurHaut : r.CurseurBas) + a.Taille > (haut ? r.FinHaut : r.FinBas)) haut = !haut;
                int curseur = haut ? r.CurseurHaut : r.CurseurBas;
                if (curseur + a.Taille > (haut ? r.FinHaut : r.FinBas)) continue;

                ConstruireRue(r);
                a.PosX = curseur;
                a.PosY = haut ? r.Y - a.Taille : r.Y + 1;
                v.OrienterVersLaRoute(a);
                if (!v.PlacerUnAmenagement(a)) return false;
                if (haut) r.CurseurHaut += a.Taille; else r.CurseurBas += a.Taille;
                clicsRestants--;
                batimentsConstruits++;
                return true;
            }
            return false;   // carte pleine
        }

        /// <summary>Pose une gare au bout d'une rue déjà tracée, contre la voie ferrée du bord est.</summary>
        bool ConstruireGare()
        {
            Amenagement gare = Catalogue.Creer("Gare ferroviaire");
            if (!v.EstDebloque(gare) || gare.Prix > v.Argent - Reserve - 500000f) return false;
            int x = Regles.TailleCarte - gare.Taille;
            foreach (Rangee r in rangees)
            {
                if (!r.Construite) continue;
                foreach (bool haut in new[] { true, false })
                {
                    if ((haut ? r.FinHaut : r.FinBas) < Regles.TailleCarte || (haut ? r.CurseurHaut : r.CurseurBas) > x) continue;
                    gare.PosX = x;
                    gare.PosY = haut ? r.Y - gare.Taille : r.Y + 1;
                    v.OrienterVersLaRoute(gare);
                    if (!v.PlacerUnAmenagement(gare)) continue;
                    if (haut) r.FinHaut = x; else r.FinBas = x;
                    clicsRestants--;
                    batimentsConstruits++;
                    return true;
                }
            }
            return false;
        }

        void ConstruireRue(Rangee r)
        {
            if (r.Construite) return;
            r.Construite = true;
            // Colonne de liaison jusqu'à la sortie, puis la rue elle-même.
            int debut = Math.Min(r.Y, Ville.SortieY);
            int fin = Math.Max(r.Y, Ville.SortieY);
            for (int y = debut; y <= fin; y++) PoserRoute(0, y);
            for (int x = 1; x < Regles.TailleCarte; x++) PoserRoute(x, r.Y);
        }

        void PoserRoute(int x, int y)
        {
            if (v.Map.RecupererAmenagement(y, x) != null) return;
            v.PlacerUnAmenagement(Catalogue.Creer("Route", x, y));
        }

        #endregion
    }
}
