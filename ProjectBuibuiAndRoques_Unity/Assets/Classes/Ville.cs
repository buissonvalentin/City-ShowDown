using System;
using System.Collections.Generic;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// État et règles d'une ville. La simulation avance par tours (un tour = un mois) :
    /// le jeu appelle <see cref="Tour"/> à intervalle régulier, les tests l'appellent directement.
    /// Tous les chiffres viennent de <see cref="Equilibrage"/> et du <see cref="Catalogue"/>.
    /// </summary>
    public partial class Ville
    {
        // Emplacement de la route qui relie la ville au reste du monde.
        public const int SortieX = 0;
        public const int SortieY = 41;

        // Noms des bonus (servent de clé dans l'interface)
        public const string BonusTheShow = "The Show";
        public const string BonusEcole = "Réforme de l'école";
        public const string BonusAideDeficit = "Aide de l'UE";
        public const string BonusAideVersement = "Aide de l'UE 2";
        public const string BonusRessources = "Les ressources ne sont plus un problème";

        float argent;
        float revenu;
        float horsBudget;
        int population;
        int populationAisee;
        int populationMoyenne;
        int populationOuvriere;
        int personneChomage;
        int personneChomageAisee;
        int personneChomageMoyenne;
        int personneChomageOuvriere;
        int capaciteLogement;
        int capaciteLogementAisee;
        int capaciteLogementMoyenne;
        int capaciteLogementOuvriere;
        float attractivite;      // entre 0 et 100
        float culture;           // entre 0 et 100
        float bonheur;           // entre 0 et 100
        float bonheurAisee;
        float bonheurMoyenne;
        float bonheurOuvriere;
        float coefImpotAisee;    // taux en %
        float coefImpotMoyenne;
        float coefImpotOuvriere;
        float coefImpotEntreprise;
        float energieConsomme;
        float eauConsomme;
        int nourritureConsomme;
        float energieProduite;
        float eauProduite;
        float nourritureProduite;
        float bonheurTransports;
        float besoinsAisee, besoinsMoyenne, besoinsOuvriere, malusCommun;
        float pollution;
        float emissions;
        float couvNourriture = 1f, couvEau = 1f, couvEnergie = 1f;
        int variationPopulation;
        int quotaPointBonus;
        int numeroTour;
        int tempsRestant;
        bool jeuEnPause;
        bool plafondMairieAnnonce;
        List<Amenagement> amenagements;
        List<Bonus> bonus;
        List<Legislation> loisExistante;
        List<Defi> defis;
        Terrain map;

        /// <summary>Message destiné au fil d'actualités du joueur (défi remporté, alerte...).</summary>
        public event Action<string> Actualite;

        public Ville(float argent, int taille) : this()
        {
            this.argent = argent;
            map = new Terrain(taille);
        }

        /// <summary>Constructeur sans paramètre, utilisé par le chargement des sauvegardes.</summary>
        public Ville()
        {
            amenagements = new List<Amenagement>();
            bonus = CreerListeBonus();
            loisExistante = CreerListeLois();
            defis = Defi.CreerListe();
            bonheur = 50;
            bonheurAisee = 50;
            bonheurMoyenne = 50;
            bonheurOuvriere = 50;
            coefImpotAisee = Equilibrage.ImpotAiseeDepart;
            coefImpotMoyenne = Equilibrage.ImpotMoyenneDepart;
            coefImpotOuvriere = Equilibrage.ImpotOuvriereDepart;
            coefImpotEntreprise = Equilibrage.ImpotEntrepriseDepart;
            quotaPointBonus = Equilibrage.PointsBonusDepart;
            jeuEnPause = true;
        }

        /// <summary>Crée la ville de départ d'une partie, avec sa route de sortie déjà posée.</summary>
        public static Ville NouvellePartie(ConfigPartie config)
        {
            Ville v = new Ville(config.ArgentDepart, Equilibrage.TailleCarte);
            if (config.Options.Relief) v.map.GenererRelief(config.Options.Graine);
            Route sortie = new Route("Route", 0, 1, SortieX, SortieY, true);
            v.PlacerUnAmenagement(sortie);
            v.tempsRestant = config.DureeSecondes;
            v.Mode = config.Mode;
            v.AppliquerOptions(config.Options);
            return v;
        }

        #region Listes de départ

        static List<Bonus> CreerListeBonus()
        {
            int duree = Equilibrage.DureeBonusTours;
            return new List<Bonus>
            {
                new Bonus(BonusTheShow, duree, "Organisation d'un évènement mondialement connu : +20 % d'attractivité", 2),
                new Bonus(BonusEcole, duree, "Intensification des programmes scolaires : +20 % de culture", 1),
                new Bonus(BonusAideDeficit, duree, "Les déficits sont absorbés par l'UE", 1),
                new Bonus(BonusAideVersement, duree, "L'UE débloque de l'argent pour vous aider à faire vos réformes", 2),
                new Bonus(BonusRessources, duree, "L'UE vous fournit les ressources nécessaires à la survie de votre ville", 2),
            };
        }

        static List<Legislation> CreerListeLois()
        {
            ClasseSocial tous = ClasseSocial.tous;
            return new List<Legislation>
            {
                new Legislation("Tri des déchets", "Collecte sélective et recyclage dans toute la ville.",
                    false, 150000, 3000, new LoiSociale(1.03f), new LoiEconomique(2f, tous)),
                new Legislation("Augmentation de la TVA", "Une taxe de plus sur tout ce qui se vend en ville.",
                    false, 100000, 0, new LoiEconomique(60f, tous), new LoiSociale(0.93f)),
                new Legislation("Transports gratuits", "Bus et tramways gratuits pour tous les habitants.",
                    false, 300000, 8000, new LoiSociale(1.06f), new LoiEconomique(25f, tous)),
                new Legislation("Subventions culturelles", "La ville finance associations, festivals et spectacles.",
                    false, 250000, 10000, new LoiCulturel(1.25f), new LoiEconomique(10f, tous)),
                new Legislation("Campagne touristique", "De la publicité partout pour faire venir les visiteurs.",
                    false, 400000, 12000, new LoiTourisme(1.25f), new LoiCulturel(0.92f)),
                new Legislation("Travail le dimanche", "Les commerces et les usines tournent sept jours sur sept.",
                    false, 80000, 0, new LoiEconomique(40f, tous), new LoiSociale(0.95f)),
                new Legislation("Semaine de quatre jours", "Un jour de repos en plus pour tout le monde.",
                    false, 200000, 0, new LoiSociale(1.08f), new LoiEconomique(45f, tous)),
                new Legislation("Taxe de séjour", "Chaque visiteur paie pour dormir en ville.",
                    false, 60000, 0, new LoiEconomique(20f, tous), new LoiTourisme(0.85f)),
                new Legislation("Programme scolaire renforcé", "Plus d'heures de cours et plus de devoirs.",
                    false, 300000, 15000, new LoiCulturel(1.30f), new LoiSociale(0.98f)),
                new Legislation("Zones piétonnes", "Le centre-ville est rendu aux promeneurs.",
                    false, 350000, 5000, new LoiTourisme(1.12f), new LoiEconomique(6f, tous)),
                new Legislation("Impôt sur la fortune", "Les plus riches contribuent davantage.",
                    false, 120000, 0, new LoiEconomique(300f, ClasseSocial.aisee), new LoiSociale(0.97f)),
            };
        }

        #endregion

        #region Construction et destruction

        /// <summary>
        /// Achète l'aménagement et le pose sur la carte à sa position (PosX, PosY).
        /// </summary>
        /// <returns>Faux si la ville n'a pas assez d'argent ou si la place est prise ; rien n'est alors modifié.</returns>
        public bool PlacerUnAmenagement(Amenagement a)
        {
            if (RaisonDuRefus(a) != null) return false;
            argent -= a.Prix;
            amenagements.Add(a);
            map.PlacerUnBatiment(a, this);
            return true;
        }

        /// <summary>
        /// Pourquoi l'aménagement ne peut pas être posé à sa position, en une phrase pour le joueur ;
        /// null s'il peut l'être.
        /// </summary>
        public string RaisonDuRefus(Amenagement a)
        {
            if (a.Prix > argent) return "Pas assez d'argent : « " + a.NomAffiche + " » coûte " + Texte.Euros(a.Prix) + ".";
            if (!EstDebloque(a)) return "« " + a.NomAffiche + " » se débloque à " + Texte.Nombre(a.PopulationRequise) + " habitants.";
            if (!map.VerifierPlace(a)) return SurLEau(a) ? "On ne construit pas sur l'eau : seule une route peut la franchir." : "Emplacement occupé ou hors de la carte.";
            if (a is BatimentAdministratif && NombreDeMairies > 0) return "La ville a déjà sa mairie : une seule suffit.";
            if (a is GareFerroviaire && !ToucheLaVoieFerree(a)) return "La gare se pose contre la voie ferrée : tout au bord est de la carte, le long des rails.";
            if (DejaPose(a)) return "La ville a déjà ce bâtiment (« " + a.NomAffiche + " ») : un seul suffit.";
            return null;
        }

        bool SurLEau(Amenagement a)
        {
            for (int j = a.PosY; j < a.PosY + a.Taille; j++)
                for (int i = a.PosX; i < a.PosX + a.Taille; i++)
                    if (map.NatureEn(i, j) == Nature.Eau) return true;
            return false;
        }

        /// <summary>Vrai pour un bâtiment unique (mairie, caserne, hôpital...) dont la ville a déjà un exemplaire, relié ou non.</summary>
        public bool DejaPose(Amenagement modele)
        {
            if (!EstUnique(modele)) return false;
            foreach (Amenagement a in amenagements)
                if (a != modele && a.GetType() == modele.GetType()) return true;
            return false;
        }

        /// <summary>Vrai si une caserne de pompiers est reliée à la route.</summary>
        public bool AUneCaserne
        {
            get
            {
                foreach (Amenagement a in amenagements)
                    if (a is Caserne && a.EstConnecte) return true;
                return false;
            }
        }

        /// <summary>Mairies posées sur la carte, reliées ou non.</summary>
        public int NombreDeMairies
        {
            get
            {
                int n = 0;
                foreach (Amenagement a in amenagements)
                    if (a is BatimentAdministratif) n++;
                return n;
            }
        }

        public void SupprimerAmenagement(Amenagement a)
        {
            if (a == null) return;
            map.SupprimerBatiment(a);
            amenagements.Remove(a);
            map.RecalculerConnexions(amenagements);
            CalculLogements();
        }

        /// <summary>Somme rendue si l'on démolit cet aménagement : une part de son prix d'achat.</summary>
        public float ValeurDeReprise(Amenagement a)
        {
            return (float)Math.Round(a.Prix * Equilibrage.RemboursementDemolition);
        }

        /// <summary>Démolit un aménagement et rend une part de son prix. La route de sortie ne se démolit pas.</summary>
        /// <returns>La somme rendue (0 si rien n'a été démoli).</returns>
        public float Demolir(Amenagement a)
        {
            Route route = a as Route;
            if (a == null || !amenagements.Contains(a) || (route != null && route.EstSortie)) return 0f;
            float reprise = ValeurDeReprise(a);
            SupprimerAmenagement(a);
            argent += reprise;
            return reprise;
        }

        /// <summary>Annule une pose : l'aménagement disparaît et son prix est rendu en entier.</summary>
        public bool AnnulerPose(Amenagement a)
        {
            if (a == null || !amenagements.Contains(a)) return false;
            SupprimerAmenagement(a);
            argent += a.Prix;
            return true;
        }

        /// <summary>
        /// Reconstruit la carte à partir de la liste des aménagements (après un chargement).
        /// </summary>
        public void LoadData()
        {
            int taille = map != null && map.Taille > 0 ? map.Taille : Equilibrage.TailleCarte;
            map = new Terrain(taille);
            foreach (Amenagement a in amenagements)
            {
                for (int i = a.PosY; i < a.PosY + a.Taille && i < taille; i++)
                    for (int j = a.PosX; j < a.PosX + a.Taille && j < taille; j++)
                        map.Carte[i, j] = a;
            }
            map.RecalculerConnexions(amenagements);
            // Une sauvegarde d'avant les entrées : les bâtiments qui ne sont plus raccordés se tournent vers leur rue.
            bool tournes = false;
            foreach (Amenagement a in amenagements)
                if (!(a is Route) && !a.EstConnecte && OrienterVersLaRoute(a)) tournes = true;
            if (tournes) map.RecalculerConnexions(amenagements);
            CalculLogements();
        }

        #endregion

        #region Lois et bonus

        /// <returns>Faux si la loi n'existe pas, est déjà active ou si la ville ne peut pas la payer.</returns>
        public bool ActiverLegislation(string nomLoi)
        {
            Legislation l = TrouverLoi(nomLoi);
            if (l == null || l.Active || l.PrixLoi > argent) return false;
            l.Active = true;
            argent -= l.PrixLoi;
            return true;
        }

        /// <returns>Faux si la loi n'existe pas, n'est pas active ou si la ville ne peut pas payer l'annulation.</returns>
        public bool DesactiverLegislation(string nomLoi)
        {
            Legislation l = TrouverLoi(nomLoi);
            if (l == null || !l.Active || l.PrixAnnulation > argent) return false;
            l.Active = false;
            argent -= l.PrixAnnulation;
            return true;
        }

        public Legislation TrouverLoi(string nomLoi)
        {
            foreach (Legislation l in loisExistante)
                if (l.Nom == nomLoi) return l;
            return null;
        }

        public bool ActiverBonus(string nomBonus)
        {
            Bonus b = TrouverBonus(nomBonus);
            // Dans un mandat à trimestres, les coups de pouce passent par les cartes de l'UE.
            if (options.Trimestres) return false;
            if (b == null || b.Active || b.DureeBonus <= 0 || quotaPointBonus < b.CoutBonus) return false;
            b.Active = true;
            quotaPointBonus -= b.CoutBonus;
            return true;
        }

        public Bonus TrouverBonus(string nomBonus)
        {
            foreach (Bonus b in bonus)
                if (b.Nom == nomBonus) return b;
            return null;
        }

        bool BonusActif(string nomBonus)
        {
            Bonus b = TrouverBonus(nomBonus);
            if (b != null && b.Active) return true;
            // Quatre des anciens bonus vivent aussi comme cartes de l'UE (le versement a sa propre carte, moins généreuse).
            switch (nomBonus)
            {
                case BonusTheShow: return CarteEnVigueur(TypeCarte.GrandEvenement);
                case BonusEcole: return CarteEnVigueur(TypeCarte.ReformeDeLEcole);
                case BonusAideDeficit: return CarteEnVigueur(TypeCarte.FiletBudgetaire);
                case BonusRessources: return CarteEnVigueur(TypeCarte.RessourcesGaranties) || RavitaillementEnCours;
                default: return false;
            }
        }

        void DecompterBonus()
        {
            foreach (Bonus b in bonus)
            {
                if (!b.Active) continue;
                b.DureeBonus--;
                if (b.DureeBonus <= 0)
                {
                    b.Active = false;
                    Annoncer("Le bonus « " + b.Nom + " » est terminé.");
                }
            }
        }

        #endregion

        #region Tour de simulation

        /// <summary>
        /// Fait avancer la ville d'un tour (un mois) : population, emploi, ressources,
        /// culture, attractivité, bonheur, puis finances et défis.
        /// </summary>
        public void Tour()
        {
            numeroTour++;
            horsBudget = 0f;
            AppliquerLaRegion();
            GererEvenements();
            map.RecalculerConnexions(amenagements);
            CalculLogements();
            CalculBureaux();
            CalculerPopulation();
            CalculChomage();
            CalculTrafic();
            CalculVoisinage();
            CalculGentrification();
            ReglerLaProduction();
            CalculRessourcesConsomme();
            CalculRessourcesProduite();
            CalculPollution();
            CalculCulture();
            CalculAttractivite();
            CalculBonheur();
            ConsommerLesStocks();
            CalculRevenu();
            argent += revenu;
            DecompterBonus();
            GererLesTrimestres();
            GererDemandes();
            VerifierDefis();
            VerifierObjectifs();
            AnnoncerFinDeMandat();
            populationMax = Math.Max(populationMax, population);
            TenirLHistorique();
        }

        /// <summary>
        /// Quand elle est allumée (le jeu l'allume, les tests non), les fermes et les compagnies des eaux suivent
        /// d'elles-mêmes les besoins de la ville, avec une petite marge : le joueur n'a plus de curseur à tenir.
        /// </summary>
        public bool ProductionAutomatique { get; set; }

        void ReglerLaProduction()
        {
            if (!ProductionAutomatique) return;
            float marge = EnDuel ? Equilibrage.MargeDeProductionEnDuel : Equilibrage.MargeDeProduction;
            float nourriture = (int)(population * Equilibrage.NourritureParHabitant) * marge + 20f;
            foreach (Amenagement a in amenagements)
            {
                Primaire p = a as Primaire;
                if (p == null || !a.EstConnecte) continue;
                float voulu = Math.Max(0f, nourriture) / Math.Max(0.3f, Rendement(p));
                p.NourritureProduite = (int)Math.Max(p.ProductionMin, Math.Min(p.ProductionMax, (float)Math.Ceiling(voulu)));
                nourriture -= ProductionReelle(p);
            }
            // L'eau vient après : l'irrigation des fermes dépend de ce qu'elles récoltent.
            float eau = population * Equilibrage.EauParHabitant;
            if (EvenementActif(TypeEvenement.Canicule)) eau *= Equilibrage.EauPendantCanicule;
            foreach (Amenagement a in amenagements)
                if (a.EstConnecte) eau += EauConsommeePar(a);
            eau = eau * marge + 20f;
            foreach (Amenagement a in amenagements)
            {
                CompagnieEau c = a as CompagnieEau;
                if (c == null || !a.EstConnecte) continue;
                c.EauProduite = (int)Math.Max(c.ProductionMin, Math.Min(c.ProductionMax, (float)Math.Ceiling(Math.Max(0f, eau))));
                eau -= c.EauProduite;
            }
        }

        /// <summary>
        /// Refait les comptes du mois en cours sans faire avancer le temps : après un décret, une carte ou un
        /// changement d'impôt, le joueur voit l'effet tout de suite au lieu d'attendre le mois suivant.
        /// </summary>
        public void RafraichirLesComptes()
        {
            ReglerLaProduction();
            CalculRessourcesConsomme();
            CalculRessourcesProduite();
            CalculBonheur();
            CalculRevenu();
        }

        /// <summary>Vrai quand une carte ou un décret couvre l'eau, l'électricité et la nourriture : aucune pénurie ne compte.</summary>
        public bool RessourcesGaranties { get { return BonusActif(BonusRessources); } }

        /// <summary>Ce que rapporte chaque impôt ce mois-ci : classe aisée, moyenne, ouvrière, entreprises.</summary>
        public float[] RecettesDesImpots()
        {
            float[] r = new float[4];
            r[0] = (populationAisee - personneChomageAisee) * Equilibrage.SalaireAisee * coefImpotAisee / 100f * ImpotPendantLaTreve;
            r[1] = (populationMoyenne - personneChomageMoyenne) * Equilibrage.SalaireMoyenne * coefImpotMoyenne / 100f * ImpotPendantLaTreve;
            r[2] = (populationOuvriere - personneChomageOuvriere) * Equilibrage.SalaireOuvriere * coefImpotOuvriere / 100f * ImpotPendantLaTreve;
            bool greve = EvenementActif(TypeEvenement.Greve);
            float zoneFranche = CarteEnVigueur(TypeCarte.ZoneFranche) ? Equilibrage.RecettesEnZoneFranche : 1f;
            if (!greve)
                foreach (Amenagement a in amenagements)
                {
                    Batiment b = a as Batiment;
                    if (b == null || !b.EstConnecte || ALArret(b)) continue;
                    IEmployable e = b as IEmployable;
                    if (e != null)
                        r[3] += (e.NbrEmployeActuelAise + e.NbrEmployeActuelMoyenne + e.NbrEmployeActuelOuvriere) * Equilibrage.ImpotParEmployeEtParPoint * coefImpotEntreprise * Productivite(b) * zoneFranche;
                    Bureau bureau = b as Bureau;
                    if (bureau != null)
                        r[3] += bureau.PlacesOccupees * Equilibrage.ImpotParPlaceEtParPoint * coefImpotEntreprise * Productivite(b) * zoneFranche;
                }
            return r;
        }

        void Annoncer(string message)
        {
            Action<string> abonne = Actualite;
            if (abonne != null) abonne(message);
        }

        #endregion

        #region Logements et population

        public void CalculLogements()
        {
            capaciteLogementAisee = 0;
            capaciteLogementMoyenne = 0;
            capaciteLogementOuvriere = 0;
            foreach (Amenagement a in amenagements)
            {
                Logement l = a as Logement;
                if (l == null || !l.EstConnecte) continue;
                if (l.Classe == ClasseSocial.ouvriere) capaciteLogementOuvriere += l.CapaciteMax;
                else if (l.Classe == ClasseSocial.moyenne) capaciteLogementMoyenne += l.CapaciteMax;
                else capaciteLogementAisee += l.CapaciteMax;
            }
            capaciteLogement = capaciteLogementAisee + capaciteLogementMoyenne + capaciteLogementOuvriere;
        }

        /// <summary>Conservé pour compatibilité : la capacité est recalculée entièrement.</summary>
        public void AjoutLogement(Logement l)
        {
            CalculLogements();
        }

        /// <summary>Vrai si une mairie reliée à la route administre la ville.</summary>
        public bool AUneMairie
        {
            get
            {
                foreach (Amenagement a in amenagements)
                    if (a is BatimentAdministratif && a.EstConnecte) return true;
                return false;
            }
        }

        void CalculerPopulation()
        {
            int avant = population;
            int candidatsA, candidatsM, candidatsO;
            populationAisee = EvolutionClasse(populationAisee, capaciteLogementAisee, bonheurAisee, Equilibrage.PartAisee, avant, out candidatsA);
            populationMoyenne = EvolutionClasse(populationMoyenne, capaciteLogementMoyenne, bonheurMoyenne, Equilibrage.PartMoyenne, avant, out candidatsM);
            populationOuvriere = EvolutionClasse(populationOuvriere, capaciteLogementOuvriere, bonheurOuvriere, Equilibrage.PartOuvriere, avant, out candidatsO);

            // Deux plafonds sur les arrivées du mois : ce que la route, le train et l'avion peuvent amener, et la
            // place qui reste tant que la ville n'a pas de mairie. S'il faut choisir, chaque classe garde sa part.
            int candidats = candidatsA + candidatsM + candidatsO;
            int plafond = ArriveesMaxParMois;
            if (!AUneMairie) plafond = Math.Min(plafond, Math.Max(0, Equilibrage.PopulationMaxSansMairie - avant));
            arriveesRefusees = 0;
            if (candidats > plafond)
            {
                arriveesRefusees = candidats - Math.Min(candidats, ArriveesMaxParMois);
                Repartition partage = new Repartition(plafond, candidats);
                candidatsA = partage.Prendre(candidatsA);
                candidatsM = partage.Prendre(candidatsM);
                candidatsO = partage.Prendre(candidatsO);
            }
            populationAisee += candidatsA;
            populationMoyenne += candidatsM;
            populationOuvriere += candidatsO;
            population = populationAisee + populationMoyenne + populationOuvriere;
            variationPopulation = population - avant;

            if (!AUneMairie && population >= Equilibrage.PopulationMaxSansMairie && !plafondMairieAnnonce)
            {
                plafondMairieAnnonce = true;
                Annoncer("La ville ne peut plus grandir sans mairie : construisez-en une et reliez-la à la route.");
            }
        }

        int arriveesRefusees;
        /// <summary>Candidats qui n'ont pas pu venir au dernier mois parce que la route, le train et l'avion étaient pleins.</summary>
        public int ArriveesRefusees { get { return arriveesRefusees; } }

        /// <summary>
        /// Partage un nombre limité de places entre plusieurs demandeurs, chacun selon sa demande : le total servi
        /// tombe juste, sans qu'aucun arrondi ne favorise le premier servi.
        /// </summary>
        struct Repartition
        {
            readonly double part;
            double cumul;
            int servis;

            public Repartition(int places, int demande)
            {
                part = demande > 0 ? Math.Min(1.0, Math.Max(0, places) / (double)demande) : 0.0;
                cumul = 0.0;
                servis = 0;
            }

            /// <summary>Ce que reçoit un demandeur qui voulait <paramref name="demande"/> places.</summary>
            public int Prendre(int demande)
            {
                cumul += Math.Max(0, demande) * part;
                int n = Math.Max(0, Math.Min(demande, (int)Math.Round(cumul) - servis));
                servis += n;
                return n;
            }

            public int Servis { get { return servis; } }
        }

        /// <summary>
        /// Population d'une classe une fois les départs faits (malheur, logements disparus), et dans
        /// <paramref name="candidats"/> le nombre de personnes qui voudraient s'y installer ce mois-ci.
        /// </summary>
        int EvolutionClasse(int pop, int capacite, float bonheurClasse, float part, int populationTotale, out int candidats)
        {
            candidats = 0;
            // Plus de logement : les habitants en trop partent tout de suite.
            if (pop > capacite) pop = capacite;

            if (bonheurClasse < Equilibrage.BonheurExode)
                pop -= (int)Math.Ceiling(pop * Equilibrage.TauxExode);
            else if (bonheurClasse < Equilibrage.BonheurDepart)
                pop -= (int)Math.Ceiling(pop * Equilibrage.TauxDepart);
            else if (bonheurClasse >= Equilibrage.BonheurMinPourArriver)
            {
                // L'élan va de 0 (bonheur tout juste suffisant) à 1 (ville très heureuse).
                float elan = Math.Min(1f, (bonheurClasse - Equilibrage.BonheurMinPourArriver) / (Equilibrage.BonheurArriveeMax - Equilibrage.BonheurMinPourArriver));
                // On ne s'installe pas volontiers dans une ville où l'on ne circule plus.
                float fluidite = 1f - Equilibrage.ArriveesPerduesDansLesBouchons * embouteillage / 100f;
                float attrait = (0.75f + attractivite / 200f) * ElanDuMandat * partMigratoire * Desserte * fluidite;
                float flux = Equilibrage.ArriveesDeBase * (0.5f + 0.5f * elan) + populationTotale * Equilibrage.TauxArriveeMax * elan;
                candidats = Math.Max(0, Math.Min((int)(flux * part * attrait), capacite - pop));
            }
            return Math.Max(0, pop);
        }

        #endregion

        #region Bureaux et emploi

        /// <summary>
        /// Les entreprises s'installent dans les bureaux si la ville est heureuse et peu taxée.
        /// </summary>
        void CalculBureaux()
        {
            float envie = 0.5f * bonheur + 0.5f * (100f - 0.1f * coefImpotEntreprise * coefImpotEntreprise);
            envie = Math.Max(0f, Math.Min(100f, envie)) / 100f;
            foreach (Amenagement a in amenagements)
            {
                Bureau b = a as Bureau;
                if (b == null) continue;
                int cible = b.EstConnecte && population > 0 ? (int)Math.Round(b.MaxPlacesDisponible * envie) : 0;
                int ecart = cible - b.PlacesOccupees;
                if (ecart > 0) b.PlacesOccupees += (int)Math.Ceiling(ecart * Equilibrage.VitesseInstallationBureau);
                else if (ecart < 0) b.PlacesOccupees += (int)Math.Floor(ecart * Equilibrage.VitesseInstallationBureau);
                b.PlacesDisponible = b.MaxPlacesDisponible - b.PlacesOccupees;
                b.CoefInstallation = envie;
            }
        }

        /// <summary>Part des postes que les entreprises acceptent d'ouvrir, selon leur taux d'imposition.</summary>
        public float FacteurEmbauche
        {
            get
            {
                float exces = Math.Max(0f, coefImpotEntreprise - Equilibrage.SeuilImpotEntreprise);
                return Math.Max(0f, 1f - exces * Equilibrage.EmbauchePerdueParPointImpot);
            }
        }

        void CalculChomage()
        {
            float embauche = FacteurEmbauche;

            // Postes ouverts dans toute la ville, classe par classe (employeurs reliés et bureaux).
            int postesA = 0, postesM = 0, postesO = 0;
            foreach (Amenagement a in amenagements)
            {
                if (!a.EstConnecte) continue;
                IEmployable e = a as IEmployable;
                if (e != null)
                {
                    postesA += (int)(e.NbrEmployeMaxAise * embauche);
                    postesM += (int)(e.NbrEmployeMaxMoyenne * embauche);
                    postesO += (int)(e.NbrEmployeMaxOuvriere * embauche);
                    continue;
                }
                Bureau b = a as Bureau;
                if (b != null) { postesA += b.EmploisAises; postesM += b.EmploisMoyens; }
            }

            // Quand la main-d'œuvre manque, elle se partage entre tous les employeurs, chacun selon ses postes :
            // aucun ne reste vide pour la seule raison qu'il a été construit le dernier.
            Repartition aises = new Repartition(populationAisee, postesA);
            Repartition moyens = new Repartition(populationMoyenne, postesM);
            Repartition ouvriers = new Repartition(populationOuvriere, postesO);
            foreach (Amenagement a in amenagements)
            {
                IEmployable e = a as IEmployable;
                if (e != null)
                {
                    if (!a.EstConnecte)
                    {
                        e.NbrEmployeActuelAise = 0;
                        e.NbrEmployeActuelMoyenne = 0;
                        e.NbrEmployeActuelOuvriere = 0;
                        e.CoefOccupation = 0;
                        continue;
                    }
                    e.NbrEmployeActuelAise = aises.Prendre((int)(e.NbrEmployeMaxAise * embauche));
                    e.NbrEmployeActuelMoyenne = moyens.Prendre((int)(e.NbrEmployeMaxMoyenne * embauche));
                    e.NbrEmployeActuelOuvriere = ouvriers.Prendre((int)(e.NbrEmployeMaxOuvriere * embauche));
                    int postes = e.NbrEmployeMaxAise + e.NbrEmployeMaxMoyenne + e.NbrEmployeMaxOuvriere;
                    int occupes = e.NbrEmployeActuelAise + e.NbrEmployeActuelMoyenne + e.NbrEmployeActuelOuvriere;
                    e.CoefOccupation = postes > 0 ? (float)occupes / postes : 0f;
                    continue;
                }

                Bureau b = a as Bureau;
                if (b == null) continue;
                if (!b.EstConnecte) { b.PartDesPostesPourvus = 0f; continue; }
                int postesDuBureau = b.EmploisAises + b.EmploisMoyens;
                int pourvus = aises.Prendre(b.EmploisAises) + moyens.Prendre(b.EmploisMoyens);
                b.PartDesPostesPourvus = postesDuBureau > 0 ? (float)pourvus / postesDuBureau : 0f;
            }

            personneChomageAisee = populationAisee - aises.Servis;
            personneChomageMoyenne = populationMoyenne - moyens.Servis;
            personneChomageOuvriere = populationOuvriere - ouvriers.Servis;
            personneChomage = personneChomageAisee + personneChomageMoyenne + personneChomageOuvriere;
        }

        #endregion

        #region Ressources

        public void CalculRessourcesConsomme()
        {
            nourritureConsomme = (int)(population * Equilibrage.NourritureParHabitant);
            energieConsomme = population * Equilibrage.EnergieParHabitant;
            eauConsomme = population * Equilibrage.EauParHabitant;
            if (EvenementActif(TypeEvenement.Canicule)) eauConsomme *= Equilibrage.EauPendantCanicule;
            // Les activités consomment aussi : irrigation des fermes, eau des usines et des centrales, électricité des postes de travail.
            foreach (Amenagement a in amenagements)
            {
                if (!a.EstConnecte) continue;
                eauConsomme += EauConsommeePar(a);
                energieConsomme += EnergieConsommeePar(a);
            }
            RecyclerLEau();
        }

        /// <summary>Eau consommée chaque mois par l'activité d'un aménagement (hors habitants).</summary>
        public static float EauConsommeePar(Amenagement a)
        {
            Primaire ferme = a as Primaire;
            if (ferme != null) return ferme.NourritureProduite * Equilibrage.EauParNourriture;
            Usine usine = a as Usine;
            if (usine != null) return (usine.NbrEmployeMaxAise + usine.NbrEmployeMaxMoyenne + usine.NbrEmployeMaxOuvriere) * Equilibrage.EauParPosteUsine;
            CompagnieElectricite centrale = a as CompagnieElectricite;
            // Les éoliennes n'ont rien à refroidir.
            if (centrale != null && centrale.Pollution > 0) return centrale.EnergieProduite / 1000f * Equilibrage.EauParMillierEnergie;
            return 0f;
        }

        /// <summary>Électricité consommée chaque mois par l'activité d'un aménagement (hors habitants).</summary>
        public static float EnergieConsommeePar(Amenagement a)
        {
            if (a is CompagnieElectricite) return 0f;
            IEmployable e = a as IEmployable;
            if (e != null) return (e.NbrEmployeMaxAise + e.NbrEmployeMaxMoyenne + e.NbrEmployeMaxOuvriere) * Equilibrage.EnergieParPoste;
            Bureau b = a as Bureau;
            if (b != null) return b.MaxPlacesDisponible * (Equilibrage.EmploisAisesParPlace + Equilibrage.EmploisMoyensParPlace) * Equilibrage.EnergieParPoste;
            return 0f;
        }

        /// <summary>
        /// Pollution de la ville, de 0 à 100 : ce qu'émettent les bâtiments reliés, moins ce qu'absorbent parcs et forêts,
        /// le tout dilué par la taille de la ville (une usine pèse plus sur un village que sur une métropole).
        /// </summary>
        void CalculPollution()
        {
            emissions = 0;
            foreach (Amenagement a in amenagements)
                if (a.EstConnecte) emissions += a.Pollution;
            // Chaque case de forêt laissée debout absorbe un peu de pollution.
            emissions -= map.NombreDeForets * Equilibrage.AbsorptionParCaseDeForet;
            float ressentie = emissions / (1f + population / Equilibrage.PopulationDeDilution);
            if (CarteEnVigueur(TypeCarte.PacteVert)) ressentie *= 1f - Equilibrage.PollutionEviteeParLePacte;
            pollution = Math.Max(0f, Math.Min(100f, ressentie));
        }

        public void CalculRessourcesProduite()
        {
            energieProduite = 0;
            eauProduite = 0;
            nourritureProduite = 0;

            foreach (Amenagement a in amenagements)
            {
                if (!a.EstConnecte) continue;
                if (a is CompagnieEau) eauProduite += (a as CompagnieEau).EauProduite;
                else if (a is CompagnieElectricite) energieProduite += ProductionReelle(a);
                else if (a is Primaire) nourritureProduite += ProductionReelle(a);
            }
        }

        /// <summary>Force du vent ce mois-ci, de 0 (calme plat) à 1 (grand vent). Elle change chaque mois.</summary>
        public float Vent
        {
            get { return Hasard(numeroTour + 500, 101) / 100f; }
        }

        static float PartDuPersonnel(IEmployable e)
        {
            int postes = e.NbrEmployeMaxAise + e.NbrEmployeMaxMoyenne + e.NbrEmployeMaxOuvriere;
            int presents = e.NbrEmployeActuelAise + e.NbrEmployeActuelMoyenne + e.NbrEmployeActuelOuvriere;
            return postes > 0 ? Math.Min(1f, (float)presents / postes) : 1f;
        }

        /// <summary>
        /// Rendement d'une ferme ou d'une centrale, entre 0 et 1 : ce que le réglage du joueur donne réellement.
        /// - Ferme et centrale tournent à moitié sans personnel, à plein quand tous les postes sont pourvus.
        /// - Une ferme perd jusqu'à 40 % de sa récolte quand la ville manque d'eau.
        /// - Un parc éolien n'a pas besoin de personnel mais suit le vent, entre 55 % et 100 %.
        /// </summary>
        public float Rendement(Amenagement a)
        {
            Primaire ferme = a as Primaire;
            if (ferme != null)
            {
                float personnel = Equilibrage.RendementSansPersonnel + (1f - Equilibrage.RendementSansPersonnel) * PartDuPersonnel(ferme);
                float eau = Equilibrage.RendementFermeSansEau + (1f - Equilibrage.RendementFermeSansEau) * couvEau;
                return personnel * eau * Productivite(a);
            }
            CompagnieElectricite centrale = a as CompagnieElectricite;
            if (centrale != null)
            {
                // Le soleil se lève tous les jours : ni vent ni équipe à attendre.
                if (centrale is FermeSolaire) return 1f;
                if (centrale.Pollution > 0) return (Equilibrage.RendementSansPersonnel + (1f - Equilibrage.RendementSansPersonnel) * PartDuPersonnel(centrale)) * Productivite(a);
                return Equilibrage.ProductionEolienneMin + (1f - Equilibrage.ProductionEolienneMin) * Vent;
            }
            return 1f;
        }

        /// <summary>Production réelle d'une ferme ou d'une centrale ce mois-ci : son réglage multiplié par son rendement.</summary>
        public float ProductionReelle(Amenagement a)
        {
            Primaire ferme = a as Primaire;
            if (ferme != null) return ferme.NourritureProduite * Rendement(a);
            CompagnieElectricite centrale = a as CompagnieElectricite;
            if (centrale != null) return centrale.EnergieProduite * Rendement(a);
            return 0f;
        }

        /// <summary>Part du besoin couverte par la production, entre 0 et 1 (1 s'il n'y a aucun besoin).</summary>
        static float Couverture(float produit, float besoin)
        {
            if (besoin <= 0) return 1f;
            return Math.Max(0f, Math.Min(1f, produit / besoin));
        }

        /// <summary>
        /// Résultat financier d'une ressource : vente aux habitants, surplus bradé à l'export, moins le coût de production.
        /// </summary>
        static float BilanRessource(float produit, float besoin, float cout, float prix, float export)
        {
            float vendu = Math.Min(produit, besoin);
            float surplus = produit - vendu;
            return vendu * prix + surplus * export - produit * cout;
        }

        #endregion

        #region Culture, attractivité, bonheur

        float CoefficientLois<T>() where T : Loi
        {
            float coef = 1f;
            foreach (Legislation l in loisExistante)
            {
                if (!l.Active) continue;
                if (l.Positive is T) coef *= l.Positive.Coef;
                if (l.Negative is T) coef *= l.Negative.Coef;
            }
            return coef;
        }

        void CalculCulture()
        {
            int niveau = 0;
            foreach (Amenagement a in amenagements)
                if (a is Culture && a.EstConnecte) niveau += (a as Culture).NiveauCulture;

            // Un point de culture couvre un certain nombre d'habitants.
            float besoin = (population + Equilibrage.HabitantsParPointDeCulture) / (float)Equilibrage.HabitantsParPointDeCulture;
            culture = 100f * Math.Min(1f, niveau / besoin);
            culture *= CoefficientLois<LoiCulturel>();
            if (BonusActif(BonusEcole)) culture *= 1.2f;
            culture = Math.Max(0f, Math.Min(100f, culture));
        }

        void CalculAttractivite()
        {
            float sommeCoef = 0;
            int compteur = 0;
            int niveauTourisme = 0;
            foreach (Amenagement a in amenagements)
            {
                Batiment b = a as Batiment;
                if (b == null || !b.EstConnecte) continue;
                // Les bâtiments neutres (logements...) gardent le coefficient par défaut, supérieur à 1.
                if (b.CoefAttractivite <= 1f)
                {
                    sommeCoef += b.CoefAttractivite;
                    compteur++;
                }
                if (b is Tourisme) niveauTourisme += (b as Tourisme).ImpactTourisme;
            }

            // Moitié de la note : l'allure générale de la ville (usines et fermes la tirent vers le bas).
            float allure = compteur > 0 ? sommeCoef / compteur : 0f;
            // Autre moitié : assez de lieux touristiques pour la taille de la ville.
            float besoin = (population + Equilibrage.HabitantsParPointDeTourisme) / (float)Equilibrage.HabitantsParPointDeTourisme;
            float tourisme = Math.Min(1f, niveauTourisme / besoin);

            attractivite = 50f * allure + 50f * tourisme;
            attractivite -= pollution * Equilibrage.AttractivitePerdueParPointDePollution;
            if (EvenementActif(TypeEvenement.Festival)) attractivite += AttractiviteDuFestival;
            attractivite *= CoefficientLois<LoiTourisme>();
            if (BonusActif(BonusTheShow)) attractivite *= 1.2f;
            attractivite = Math.Max(0f, Math.Min(100f, attractivite));
        }

        /// <summary>Fréquentation des transports en commun : recette nette et bonheur apporté.</summary>
        float CalculTransports()
        {
            float bilan = 0;
            float usagersServis = 0;
            float demandeTotale = population * Equilibrage.PartDesHabitantsUsagers;
            float demandeRestante = demandeTotale;
            foreach (Amenagement a in amenagements)
            {
                CompagnieTransport t = a as CompagnieTransport;
                if (t == null) continue;
                t.Frequentation = 0;
                if (!t.EstConnecte) continue;
                float interet = Math.Max(0f, 1f - t.PrixTransport / Equilibrage.PrixTicketMax);
                float capacite = t.NombreTransport * t.CapaciteTransport * Equilibrage.TrajetsParPlaceEtParTour;
                float usagers = Math.Min(capacite, demandeRestante * interet);
                t.Frequentation = (int)usagers;
                demandeRestante -= usagers;
                usagersServis += usagers;
                bilan += usagers * t.PrixTransport - t.NombreTransport * Equilibrage.CoutParVehicule;
            }
            bonheurTransports = demandeTotale > 0 ? Equilibrage.BonheurTransportMax * Math.Min(1f, usagersServis / demandeTotale) : 0f;
            return bilan;
        }

        void CalculBonheur()
        {
            if (population <= 0)
            {
                bonheur = 50;
                bonheurAisee = 50;
                bonheurMoyenne = 50;
                bonheurOuvriere = 50;
                return;
            }

            bool ressourcesOffertes = BonusActif(BonusRessources);
            couvNourriture = ressourcesOffertes ? 1f : Couverture(nourritureProduite + importations[2], nourritureConsomme);
            couvEau = ressourcesOffertes ? 1f : Couverture(eauProduite + importations[0], eauConsomme);
            couvEnergie = ressourcesOffertes ? 1f : Couverture(energieProduite + importations[1], energieConsomme);

            float services = Equilibrage.PoidsNourriture * couvNourriture
                + Equilibrage.PoidsEau * couvEau
                + Equilibrage.PoidsEnergie * couvEnergie
                + Equilibrage.PoidsCulture * culture / 100f
                + Equilibrage.PoidsAttractivite * attractivite / 100f
                + bonheurTransports
                - pollution * Equilibrage.BonheurPerduParPointDePollution;
            bonheurSante = AUnHopital ? Equilibrage.BonheurHopital : 0f;
            services += bonheurSante;
            bool penurieGrave = couvNourriture < Equilibrage.SeuilPenurieGrave || couvEau < Equilibrage.SeuilPenurieGrave;
            float coefLois = CoefficientLois<LoiSociale>();

            // Ce qui touche tout le monde : bouchons, événements.
            malusCommun = embouteillage * Equilibrage.BonheurPerduParPointDEmbouteillage + malusMoral
                + (EvenementActif(TypeEvenement.Greve) ? Equilibrage.MoralPerduGreve : 0f)
                + (GreveDeborde ? Equilibrage.MoralPerduGreveQuiDeborde : 0f)
                + (EvenementActif(TypeEvenement.Canicule) && !AUnHopital ? Equilibrage.MoralPerduCanicule : 0f)
                + SanctionDePromesse - BonheurDeLaTreve + MalusDeCagnotte;

            // Ce que chaque classe attend en propre. Les commerces couvrent la population selon leur niveau.
            int niveauxCommerce = 0;
            foreach (Amenagement a in amenagements)
                if (a is Commercant && a.EstConnecte) niveauxCommerce += Math.Max(1, a.Niveau);
            float commerces = Math.Min(1f, niveauxCommerce * Equilibrage.ClientsMaxParNiveau / (float)population);
            float cultureSur1 = culture / 100f;
            besoinsAisee = Equilibrage.BesoinCultureAisee * (cultureSur1 - 0.5f) - pollution * Equilibrage.CalmeAisee;
            besoinsMoyenne = Equilibrage.BesoinsMoyenne * (0.5f * commerces + 0.5f * cultureSur1 - 0.5f)
                + (AUneMediatheque ? Equilibrage.BonheurMediatheque : 0f);
            besoinsOuvriere = Equilibrage.BesoinCommercesOuvriere * (commerces - 0.5f) + bonheurTransports;
            besoinsAisee += BonheurDesDemandes(ClasseSocial.aisee);
            besoinsMoyenne += BonheurDesDemandes(ClasseSocial.moyenne);
            besoinsOuvriere += BonheurDesDemandes(ClasseSocial.ouvriere);
            if (CarteEnVigueur(TypeCarte.FondsSocial)) besoinsOuvriere += Equilibrage.BonheurDuFondsSocial;

            bonheurAisee = BonheurClasse(services + besoinsAisee + agrementAisee * Equilibrage.BonheurParPointDAgrement - malusCommun, populationAisee, personneChomageAisee, coefImpotAisee, Equilibrage.SeuilImpotAisee, coefLois, penurieGrave);
            bonheurMoyenne = BonheurClasse(services + besoinsMoyenne + agrementMoyenne * Equilibrage.BonheurParPointDAgrement - malusCommun, populationMoyenne, personneChomageMoyenne, coefImpotMoyenne, Equilibrage.SeuilImpotMoyenne, coefLois, penurieGrave);
            bonheurOuvriere = BonheurClasse(services + besoinsOuvriere + agrementOuvriere * Equilibrage.BonheurParPointDAgrement - malusCommun, populationOuvriere, personneChomageOuvriere, coefImpotOuvriere, Equilibrage.SeuilImpotOuvriere, coefLois, penurieGrave);

            bonheur = (populationAisee * bonheurAisee + populationMoyenne * bonheurMoyenne + populationOuvriere * bonheurOuvriere) / population;
        }

        static float BonheurClasse(float services, int pop, int chomeurs, float tauxImpot, float seuilImpot, float coefLois, bool penurieGrave)
        {
            float emploi = pop > 0 ? 1f - (float)chomeurs / pop : 1f;
            float b = services + Equilibrage.PoidsEmploi * emploi;

            if (tauxImpot > seuilImpot)
                b -= (tauxImpot - seuilImpot) * Equilibrage.BonheurPerduParPointImpot;
            else
                b += Math.Min(Equilibrage.BonheurGagneImpotMax, (seuilImpot - tauxImpot) * Equilibrage.BonheurGagneParPointImpot);

            b *= coefLois;
            if (penurieGrave) b *= 0.5f;
            return Math.Max(0f, Math.Min(100f, b));
        }

        /// <summary>Une ligne du détail du bonheur : ce qu'un facteur apporte, sur combien de points possibles.</summary>
        public class FacteurBonheur
        {
            public string Nom;
            public float Points;
            /// <summary>Maximum possible, ou 0 pour un facteur qui ne fait que retirer des points.</summary>
            public float Max;
        }

        /// <summary>Détail du bonheur moyen de la ville, facteur par facteur (valeurs du dernier mois).</summary>
        public List<FacteurBonheur> DetailBonheur()
        {
            List<FacteurBonheur> d = new List<FacteurBonheur>();
            float emploi = population > 0 ? 1f - (float)personneChomage / population : 1f;
            d.Add(new FacteurBonheur { Nom = "Nourriture", Points = Equilibrage.PoidsNourriture * couvNourriture, Max = Equilibrage.PoidsNourriture });
            d.Add(new FacteurBonheur { Nom = "Emploi", Points = Equilibrage.PoidsEmploi * emploi, Max = Equilibrage.PoidsEmploi });
            d.Add(new FacteurBonheur { Nom = "Culture", Points = Equilibrage.PoidsCulture * culture / 100f, Max = Equilibrage.PoidsCulture });
            d.Add(new FacteurBonheur { Nom = "Eau", Points = Equilibrage.PoidsEau * couvEau, Max = Equilibrage.PoidsEau });
            d.Add(new FacteurBonheur { Nom = "Électricité", Points = Equilibrage.PoidsEnergie * couvEnergie, Max = Equilibrage.PoidsEnergie });
            d.Add(new FacteurBonheur { Nom = "Attractivité", Points = Equilibrage.PoidsAttractivite * attractivite / 100f, Max = Equilibrage.PoidsAttractivite });
            d.Add(new FacteurBonheur { Nom = "Transports", Points = bonheurTransports, Max = Equilibrage.BonheurTransportMax });
            d.Add(new FacteurBonheur { Nom = "Santé", Points = bonheurSante, Max = Equilibrage.BonheurHopital });
            d.Add(new FacteurBonheur { Nom = "Pollution", Points = -pollution * Equilibrage.BonheurPerduParPointDePollution, Max = 0 });
            float besoins = population > 0 ? (populationAisee * besoinsAisee + populationMoyenne * besoinsMoyenne + populationOuvriere * besoinsOuvriere) / population : 0f;
            d.Add(new FacteurBonheur { Nom = "Attentes des classes", Points = besoins, Max = besoins > 0 ? 6 : 0 });
            float voisinage = AgrementMoyen * Equilibrage.BonheurParPointDAgrement;
            d.Add(new FacteurBonheur { Nom = "Voisinage", Points = voisinage, Max = voisinage > 0 ? 8 : 0 });
            d.Add(new FacteurBonheur { Nom = "Embouteillages", Points = -embouteillage * Equilibrage.BonheurPerduParPointDEmbouteillage, Max = 0 });
            d.Add(new FacteurBonheur { Nom = "Événements", Points = -(malusCommun - embouteillage * Equilibrage.BonheurPerduParPointDEmbouteillage - MalusDeCagnotte), Max = 0 });
            d.Add(new FacteurBonheur { Nom = "Caisse qui dort", Points = -MalusDeCagnotte, Max = 0 });
            float impots = 0;
            if (population > 0)
                impots = (populationAisee * EffetImpot(coefImpotAisee, Equilibrage.SeuilImpotAisee)
                    + populationMoyenne * EffetImpot(coefImpotMoyenne, Equilibrage.SeuilImpotMoyenne)
                    + populationOuvriere * EffetImpot(coefImpotOuvriere, Equilibrage.SeuilImpotOuvriere)) / population;
            d.Add(new FacteurBonheur { Nom = "Impôts", Points = impots, Max = impots > 0 ? Equilibrage.BonheurGagneImpotMax : 0 });
            return d;
        }

        static float EffetImpot(float taux, float seuil)
        {
            if (taux > seuil) return -(taux - seuil) * Equilibrage.BonheurPerduParPointImpot;
            return Math.Min(Equilibrage.BonheurGagneImpotMax, (seuil - taux) * Equilibrage.BonheurGagneParPointImpot);
        }

        /// <summary>
        /// Ce qui empêche la ville de grandir en ce moment, en phrases pour le joueur.
        /// Liste vide si rien ne freine.
        /// </summary>
        public List<string> FreinsCroissance()
        {
            List<string> freins = new List<string>();
            if (capaciteLogement == 0)
            {
                freins.Add("Aucun logement relié à la route : personne ne peut s'installer.");
                return freins;
            }
            if (!AUneMairie && population >= Equilibrage.PopulationMaxSansMairie)
                freins.Add("Pas de mairie : la ville plafonne à " + Texte.Nombre(Equilibrage.PopulationMaxSansMairie) + " habitants.");

            if (arriveesRefusees > 0)
                freins.Add("Arrivées plafonnées à " + ArriveesMaxParMois + " par mois : " + Texte.Nombre(arriveesRefusees) + " candidats n'ont pas pu venir. " + ConseilDeDesserte);

            FreinDeClasse(freins, "aisée", populationAisee, capaciteLogementAisee, bonheurAisee, coefImpotAisee, Equilibrage.SeuilImpotAisee, personneChomageAisee);
            FreinDeClasse(freins, "moyenne", populationMoyenne, capaciteLogementMoyenne, bonheurMoyenne, coefImpotMoyenne, Equilibrage.SeuilImpotMoyenne, personneChomageMoyenne);
            FreinDeClasse(freins, "ouvrière", populationOuvriere, capaciteLogementOuvriere, bonheurOuvriere, coefImpotOuvriere, Equilibrage.SeuilImpotOuvriere, personneChomageOuvriere);

            if (population > 0 && bonheur < Equilibrage.BonheurArriveeMax)
            {
                // Tant que le bonheur n'est pas au plus haut, les arrivées sont ralenties : voici ce qui lui coûte des points.
                if (couvNourriture < 1f) freins.Add("Pénurie de nourriture : " + Texte.Pourcent(100f * couvNourriture) + " des besoins couverts.");
                if (couvEau < 1f) freins.Add("Pénurie d'eau : " + Texte.Pourcent(100f * couvEau) + " des besoins couverts.");
                if (couvEnergie < 1f) freins.Add("Pénurie d'électricité : " + Texte.Pourcent(100f * couvEnergie) + " des besoins couverts.");
                if (culture < 60f) freins.Add("Culture insuffisante (" + Texte.Pourcent(culture) + ") : il manque des lieux de culture pour cette population.");
                if (pollution >= 15f) freins.Add("Pollution (" + Texte.Nombre(pollution) + ") : elle retire " + Texte.Nombre(pollution * Equilibrage.BonheurPerduParPointDePollution) + " points de bonheur.");
                if (embouteillage >= 10f) freins.Add("Embouteillages (" + Texte.Nombre(embouteillage) + ") : des routes sont saturées, passez-les en avenues ou ouvrez un autre trajet. Ils retirent " + Texte.Nombre(embouteillage * Equilibrage.BonheurPerduParPointDEmbouteillage) + " points de bonheur et font renoncer " + Texte.Pourcent(Equilibrage.ArriveesPerduesDansLesBouchons * embouteillage) + " des candidats.");
                if (AgrementMoyen < -15f) freins.Add("Mauvais voisinage : des logements sont trop près d'usines ou de centrales.");
                if (attractivite < 40f) freins.Add("Ville peu attractive (" + Texte.Pourcent(attractivite) + ") : moins de candidats à l'installation.");
            }
            return freins;
        }

        void FreinDeClasse(List<string> freins, string nom, int pop, int capacite, float bonheurClasse, float impot, float seuil, int chomeurs)
        {
            if (capacite == 0) return;
            if (bonheurClasse < Equilibrage.BonheurMinPourArriver && population > 0)
            {
                string cause = "";
                if (impot > seuil) cause = " Ses impôts dépassent le seuil de " + seuil + " %.";
                else if (pop > 0 && chomeurs > pop * 0.15f) cause = " " + Texte.Nombre(chomeurs) + " de ses membres sont au chômage.";
                freins.Add("Classe " + nom + " mécontente (" + Texte.Pourcent(bonheurClasse) + ") : " + (bonheurClasse < Equilibrage.BonheurDepart ? "ses habitants partent." : "plus personne n'arrive.") + cause);
            }
            else if (pop >= capacite)
                freins.Add("Logements de la classe " + nom + " pleins (" + Texte.Nombre(capacite) + ").");
        }

        #endregion

        #region Finances

        public void CalculRevenu()
        {
            Array.Clear(budget, 0, budget.Length);
            int niveauxCommerce = 0;
            int niveauTourisme = 0;
            foreach (Amenagement a in amenagements)
            {
                if (!a.EstConnecte) continue;
                if (a is Commercant) niveauxCommerce += Math.Max(1, a.Niveau);
                if (a is Tourisme) niveauTourisme += (a as Tourisme).ImpactTourisme;
            }

            bool greve = EvenementActif(TypeEvenement.Greve);
            float zoneFranche = CarteEnVigueur(TypeCarte.ZoneFranche) ? Equilibrage.RecettesEnZoneFranche : 1f;
            foreach (Amenagement a in amenagements)
            {
                Batiment b = a as Batiment;
                if (b == null) continue;

                // L'entretien est dû même si le bâtiment n'est pas relié à la route.
                budget[(int)PosteBudget.Entretien] -= b.CoutMensuel * CoefficientEntretien;
                if (!b.EstConnecte) continue;
                // À l'arrêt faute de camion : ni impôt, ni ventes.
                if (ALArret(b)) continue;

                IEmployable e = b as IEmployable;
                if (e != null && !greve)
                {
                    int employes = e.NbrEmployeActuelAise + e.NbrEmployeActuelMoyenne + e.NbrEmployeActuelOuvriere;
                    budget[(int)PosteBudget.ImpotsDesEntreprises] += employes * Equilibrage.ImpotParEmployeEtParPoint * coefImpotEntreprise * Productivite(b) * zoneFranche;
                }

                // Des bureaux sans salariés ne rapportent rien : loyers et impôts suivent les postes pourvus.
                Bureau bureau = b as Bureau;
                if (bureau != null && !greve)
                    budget[(int)PosteBudget.Bureaux] += bureau.PlacesOccupees * bureau.PartDesPostesPourvus
                        * (Equilibrage.LoyerParPlaceDeBureau + Equilibrage.ImpotParPlaceEtParPoint * coefImpotEntreprise) * Productivite(b) * zoneFranche;

                Commercant commerce = b as Commercant;
                if (commerce != null)
                    budget[(int)PosteBudget.Commerces] += RecetteCommerce(commerce, niveauxCommerce) * FluiditeDesRecettes * Productivite(b);
            }

            // Impôts sur le revenu : seuls les habitants qui travaillent en paient.
            budget[(int)PosteBudget.ImpotsDesMenages] =
                ((populationAisee - personneChomageAisee) * Equilibrage.SalaireAisee * coefImpotAisee
                + (populationMoyenne - personneChomageMoyenne) * Equilibrage.SalaireMoyenne * coefImpotMoyenne
                + (populationOuvriere - personneChomageOuvriere) * Equilibrage.SalaireOuvriere * coefImpotOuvriere) / 100f * ImpotPendantLaTreve;

            // Eau, électricité, nourriture
            budget[(int)PosteBudget.Ressources] =
                BilanRessource(eauProduite, eauConsomme, Equilibrage.CoutEau, Equilibrage.PrixEau, Equilibrage.ExportEau)
                + BilanRessource(energieProduite, energieConsomme, Equilibrage.CoutEnergie, Equilibrage.PrixEnergie, Equilibrage.ExportEnergie)
                + BilanRessource(nourritureProduite, nourritureConsomme, Equilibrage.CoutNourriture, PrixDeLaNourriture, Equilibrage.ExportNourriture);
            budget[(int)PosteBudget.BanqueEtBourse] = InteretsBancaires + argentDeLaBourse;
            budget[(int)PosteBudget.ServicesMunicipaux] = -ServicesMunicipaux;
            budget[(int)PosteBudget.Transports] = CalculTransports();
            budget[(int)PosteBudget.Tourisme] = niveauTourisme * Equilibrage.RecetteParPointDeTourisme * attractivite / 100f * FluiditeDesRecettes;

            // Lois : coût fixe, puis recette ou dépense par habitant
            int[] populations = { population, populationAisee, populationMoyenne, populationOuvriere };
            foreach (Legislation l in loisExistante)
            {
                if (!l.Active) continue;
                budget[(int)PosteBudget.Lois] -= l.CoutMensuel;
                LoiEconomique gain = l.Positive as LoiEconomique;
                if (gain != null) budget[(int)PosteBudget.Lois] += gain.CoutLoi(populations);
                LoiEconomique perte = l.Negative as LoiEconomique;
                if (perte != null) budget[(int)PosteBudget.Lois] -= perte.CoutLoi(populations);
            }

            float total = 0f;
            foreach (float poste in budget) total += poste;
            float aides = 0f;
            if (BonusActif(BonusAideDeficit) && total < 0) aides = -total;
            if (BonusActif(BonusAideVersement)) aides += Equilibrage.VersementAideUE;
            if (CarteEnVigueur(TypeCarte.FondsDeCohesion)) aides += Equilibrage.VersementFondsDeCohesion;
            budget[(int)PosteBudget.Aides] = aides;

            revenu = total + aides;
        }

        /// <summary>Part des recettes des commerces et du tourisme qui arrive malgré les bouchons, entre 0,5 et 1.</summary>
        float FluiditeDesRecettes
        {
            get { return 1f - Equilibrage.RecettesPerduesDansLesBouchons * embouteillage / 100f; }
        }

        float RecetteCommerce(Commercant commerce, int niveauxCommerce)
        {
            if (niveauxCommerce <= 0 || population <= 0)
            {
                commerce.ProduitVendu = 0;
                return 0f;
            }
            int niveau = Math.Max(1, commerce.Niveau);
            // Les clients se répartissent entre les commerces ; un commerce ne peut en servir qu'un nombre limité.
            float clients = Math.Min((float)population * niveau / niveauxCommerce, Equilibrage.ClientsMaxParNiveau * niveau) * bonheur / 100f;
            // Au-delà du prix optimal, les clients se détournent.
            float demande = 1f;
            if (commerce.PrixVente > commerce.PrixOptimal)
                demande = Math.Max(0f, 1f - (commerce.PrixVente - commerce.PrixOptimal) / commerce.PrixOptimal);
            float ventes = clients * demande;
            commerce.ProduitVendu = (int)ventes;
            return ventes * commerce.PrixVente * Equilibrage.PartVilleCommerce;
        }

        #endregion

        #region Défis et score

        void VerifierDefis()
        {
            foreach (Defi d in defis)
            {
                if (d.Remporte || !d.EstRempli(this)) continue;
                d.Remporte = true;
                d.TourRemporte = numeroTour;
                Annoncer("Défi remporté : " + d.Nom + " !");
            }
        }

        public int NombreDefisRemportes
        {
            get
            {
                int n = 0;
                foreach (Defi d in defis)
                    if (d.Remporte) n++;
                return n;
            }
        }

        public Score CalculerScore()
        {
            return Score.Calculer(this);
        }

        #endregion

        public void Play()
        {
            jeuEnPause = false;
        }

        public void Pause()
        {
            jeuEnPause = true;
        }

        public override string ToString()
        {
            return "Argent : " + argent + "\nRevenu : " + revenu + "\nPopulation : " + population
                + "\nPopulation aisée : " + populationAisee + "\nPopulation moyenne : " + populationMoyenne
                + "\nPopulation ouvrière : " + populationOuvriere + "\nCapacité Logement : " + capaciteLogement
                + "\nCulture : " + culture + "\nAttractivité : " + attractivite + "\nBonheur : " + bonheur
                + "\nPersonne chômage : " + personneChomage;
        }

        #region Proprietes

        public Terrain Map { get { return map; } set { map = value; } }
        public List<Amenagement> Amenagements { get { return amenagements; } set { amenagements = value; } }
        public List<Legislation> LoisExistantes { get { return loisExistante; } }
        public List<Bonus> BonusExistant { get { return bonus; } }
        public List<Defi> Defis { get { return defis; } }

        public float Argent { get { return argent; } set { argent = value; } }
        public float Revenu { get { return revenu; } set { revenu = value; } }
        /// <summary>
        /// Ce que la caisse a reçu ou perdu ce mois-ci en dehors du budget : primes d'objectif ou de visite,
        /// dégâts d'incendie, échéance de l'emprunt d'urgence. La caisse bouge chaque mois de Revenu + HorsBudgetDuMois.
        /// </summary>
        public float HorsBudgetDuMois { get { return horsBudget; } }
        public float Attractivite { get { return attractivite; } set { attractivite = value; } }
        public float Culture { get { return culture; } set { culture = value; } }
        public float Bonheur { get { return bonheur; } set { bonheur = value; } }
        /// <summary>Pollution de la ville, de 0 à 100.</summary>
        public float Pollution { get { return pollution; } }
        /// <summary>Somme des émissions des bâtiments reliés, avant dilution par la taille de la ville.</summary>
        public float Emissions { get { return emissions; } }
        /// <summary>Habitants gagnés (ou perdus) au dernier mois.</summary>
        public int VariationPopulation { get { return variationPopulation; } }
        /// <summary>Ce que les attentes propres d'une classe ajoutent ou retirent à son bonheur.</summary>
        public float BesoinsDeClasse(ClasseSocial classe)
        {
            return classe == ClasseSocial.aisee ? besoinsAisee : classe == ClasseSocial.moyenne ? besoinsMoyenne : besoinsOuvriere;
        }

        /// <summary>Bonheur apporté par les transports en commun au dernier mois.</summary>
        public float BonheurTransports { get { return bonheurTransports; } }
        public float BonheurAisee { get { return bonheurAisee; } set { bonheurAisee = value; } }
        public float BonheurMoyenne { get { return bonheurMoyenne; } set { bonheurMoyenne = value; } }
        public float BonheurOuvriere { get { return bonheurOuvriere; } set { bonheurOuvriere = value; } }

        public int Population { get { return population; } set { population = value; } }
        public int PopulationAisee { get { return populationAisee; } set { populationAisee = value; } }
        public int PopulationMoyenne { get { return populationMoyenne; } set { populationMoyenne = value; } }
        public int PopulationOuvriere { get { return populationOuvriere; } set { populationOuvriere = value; } }

        public int PersonneChomage { get { return personneChomage; } set { personneChomage = value; } }
        public int PersonneChomageAisee { get { return personneChomageAisee; } set { personneChomageAisee = value; } }
        public int PersonneChomageMoyenne { get { return personneChomageMoyenne; } set { personneChomageMoyenne = value; } }
        public int PersonneChomageOuvriere { get { return personneChomageOuvriere; } set { personneChomageOuvriere = value; } }

        public int CapaciteLogement { get { return capaciteLogement; } set { capaciteLogement = value; } }
        public int CapaciteLogementAisee { get { return capaciteLogementAisee; } set { capaciteLogementAisee = value; } }
        public int CapaciteLogementMoyenne { get { return capaciteLogementMoyenne; } set { capaciteLogementMoyenne = value; } }
        public int CapaciteLogementOuvriere { get { return capaciteLogementOuvriere; } set { capaciteLogementOuvriere = value; } }

        public float EnergieConsomme { get { return energieConsomme; } set { energieConsomme = value; } }
        public float EauConsomme { get { return eauConsomme; } set { eauConsomme = value; } }
        public int NourritureConsomme { get { return nourritureConsomme; } set { nourritureConsomme = value; } }
        public float EnergieProduite { get { return energieProduite; } set { energieProduite = value; } }
        public float EauProduite { get { return eauProduite; } set { eauProduite = value; } }
        public float NourritureProduite { get { return nourritureProduite; } set { nourritureProduite = value; } }

        /// <summary>Taux d'impôt en pourcentage, borné entre 0 et 100.</summary>
        public float CoefImpotAisee { get { return coefImpotAisee; } set { coefImpotAisee = Borner(value); } }
        public float CoefImpotMoyenne { get { return coefImpotMoyenne; } set { coefImpotMoyenne = Borner(value); } }
        public float CoefImpotOuvriere { get { return coefImpotOuvriere; } set { coefImpotOuvriere = Borner(value); } }
        public float CoefImpotEntreprise { get { return coefImpotEntreprise; } set { coefImpotEntreprise = Borner(value); } }

        static float Borner(float taux)
        {
            return Math.Max(0f, Math.Min(100f, taux));
        }

        /// <summary>Mode de jeu de la partie en cours.</summary>
        public ModeDeJeu Mode { get; set; }
        public bool JeuEnPause { get { return jeuEnPause; } set { jeuEnPause = value; } }
        public int QuotaPointBonus { get { return quotaPointBonus; } set { quotaPointBonus = value; } }
        public int NumeroTour { get { return numeroTour; } set { numeroTour = value; } }
        public int TempsRestant { get { return tempsRestant; } set { tempsRestant = value; } }
        /// <summary>Secondes de jeu écoulées depuis le début de la partie, et depuis le début du mois en cours.</summary>
        public float TempsEcoule { get; set; }
        public float TempsDansLeMois { get; set; }

        #endregion
    }
}
