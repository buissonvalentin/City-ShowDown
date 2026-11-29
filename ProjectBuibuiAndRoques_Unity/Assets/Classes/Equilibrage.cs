namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// Tous les réglages chiffrés de la simulation, regroupés pour pouvoir équilibrer le jeu
    /// sans chercher dans le code. Un « tour » correspond à un mois de la ville.
    /// Les valeurs sont ajustées avec le banc d'essai automatique (Tests/EditMode/Equilibrage).
    /// </summary>
    public static class Equilibrage
    {
        // ----- Rythme -----
        /// <summary>Durée réelle d'un tour, en secondes.</summary>
        public const float DureeTourSecondes = 15f;

        // ----- Partie classique -----
        public const float ArgentDepart = 15000000f;
        public const int TailleCarte = 120;

        // ----- Impôts des particuliers : salaire mensuel × taux (%) -----
        public const float SalaireAisee = 12000f;
        public const float SalaireMoyenne = 6500f;
        public const float SalaireOuvriere = 3000f;
        public const float ImpotAiseeDepart = 15f;
        public const float ImpotMoyenneDepart = 12f;
        public const float ImpotOuvriereDepart = 10f;
        public const float ImpotEntrepriseDepart = 10f;
        /// <summary>Au-dessus de ce taux, chaque point d'impôt coûte du bonheur à la classe.</summary>
        public const float SeuilImpotAisee = 15f;
        public const float SeuilImpotMoyenne = 12f;
        public const float SeuilImpotOuvriere = 10f;
        public const float BonheurPerduParPointImpot = 5f;
        public const float BonheurGagneParPointImpot = 1f;
        public const float BonheurGagneImpotMax = 8f;

        // ----- Entreprises -----
        /// <summary>Impôt par salarié et par point de taux d'impôt sur les entreprises.</summary>
        public const float ImpotParEmployeEtParPoint = 25f;
        /// <summary>Au-dessus de ce taux, les entreprises embauchent moins.</summary>
        public const float SeuilImpotEntreprise = 10f;
        public const float EmbauchePerdueParPointImpot = 0.03f;

        // ----- Bureaux -----
        public const float LoyerParPlaceDeBureau = 3000f;
        public const float ImpotParPlaceEtParPoint = 150f;
        public const int EmploisAisesParPlace = 4;
        public const int EmploisMoyensParPlace = 8;
        /// <summary>Part de l'écart vers l'occupation visée rattrapée à chaque tour.</summary>
        public const float VitesseInstallationBureau = 0.25f;

        // ----- Ressources : consommation par habitant et par tour -----
        public const float EauParHabitant = 4f;
        /// <summary>Eau d'irrigation par unité de nourriture produite : les fermes sont de grosses consommatrices.</summary>
        public const float EauParNourriture = 1f;
        /// <summary>Eau consommée par poste de travail dans une usine.</summary>
        public const float EauParPosteUsine = 3f;
        /// <summary>Eau de refroidissement d'une centrale, par millier d'unités d'électricité produites.</summary>
        public const float EauParMillierEnergie = 1f;
        /// <summary>Électricité consommée par poste de travail (usines, commerces, fermes, bureaux).</summary>
        public const float EnergieParPoste = 150f;
        public const float EnergieParHabitant = 450f;
        public const float NourritureParHabitant = 1f;

        // Coût de production, prix de vente aux habitants, prix à l'export (surplus)
        public const float CoutEau = 1.5f;
        public const float PrixEau = 2f;
        public const float ExportEau = 1.2f;
        public const float CoutEnergie = 0.10f;
        public const float PrixEnergie = 0.14f;
        public const float ExportEnergie = 0.08f;
        public const float CoutNourriture = 20f;
        public const float PrixNourriture = 26f;
        public const float ExportNourriture = 15f;

        // ----- Commerces -----
        public const int ClientsMaxParNiveau = 200;
        /// <summary>Part du chiffre d'affaires d'un commerce qui revient à la ville.</summary>
        public const float PartVilleCommerce = 5f;

        // ----- Tourisme -----
        public const float RecetteParPointDeTourisme = 2500f;
        public const int HabitantsParPointDeTourisme = 200;
        public const int HabitantsParPointDeCulture = 250;

        // ----- Transports -----
        public const float CoutParVehicule = 200f;
        public const float PartDesHabitantsUsagers = 0.3f;
        public const int TrajetsParPlaceEtParTour = 20;
        public const float PrixTicketMax = 10f;
        public const float BonheurTransportMax = 5f;

        // ----- Population -----
        public const float PartAisee = 0.2f;
        public const float PartMoyenne = 0.5f;
        public const float PartOuvriere = 0.3f;
        /// <summary>Candidats à l'installation par tour, quelle que soit la taille de la ville.</summary>
        public const int ArriveesDeBase = 20;
        /// <summary>Part de la population qui s'ajoute chaque tour quand la ville est au sommet de son bonheur.</summary>
        public const float TauxArriveeMax = 0.05f;
        /// <summary>En dessous, personne ne vient ; l'élan grandit ensuite jusqu'à BonheurArriveeMax.</summary>
        public const float BonheurMinPourArriver = 50f;
        public const float BonheurArriveeMax = 90f;
        public const float BonheurDepart = 40f;
        public const float BonheurExode = 25f;
        public const float TauxDepart = 0.05f;
        public const float TauxExode = 0.12f;
        /// <summary>Sans mairie reliée à la route, la ville ne dépasse pas cette population.</summary>
        public const int PopulationMaxSansMairie = 2000;

        // ----- Bonheur : poids des composantes (total 100) -----
        public const float PoidsNourriture = 20f;
        public const float PoidsEau = 15f;
        public const float PoidsEnergie = 10f;
        public const float PoidsCulture = 20f;
        public const float PoidsAttractivite = 10f;
        public const float PoidsEmploi = 20f;
        /// <summary>Points de bonheur perdus par point de pollution (la pollution va de 0 à 100).</summary>
        public const float BonheurPerduParPointDePollution = 0.3f;
        /// <summary>Points d'attractivité perdus par point de pollution.</summary>
        public const float AttractivitePerdueParPointDePollution = 0.4f;
        /// <summary>
        /// Une grande ville dilue ses émissions : la pollution ressentie est la somme des émissions
        /// divisée par (1 + population / cette valeur).
        /// </summary>
        public const float PopulationDeDilution = 1500f;
        /// <summary>En dessous de ce taux de couverture en eau ou en nourriture, le bonheur est divisé par deux.</summary>
        public const float SeuilPenurieGrave = 0.5f;

        // ----- Lois et bonus -----
        public const float PartPrixAnnulationLoi = 0.5f;
        public const int PointsBonusDepart = 10;
        public const int DureeBonusTours = 16;
        public const float VersementAideUE = 600000f;

        // ----- Score -----
        public const float PointsParHabitant = 1f;
        public const float EurosParPointArgent = 20000f;
        public const float EurosParPointRevenu = 2000f;
        public const float PointsParPointDeBonheur = 40f;
        /// <summary>Le bonheur ne compte pleinement qu'à partir de cette population : un hameau heureux ne vaut pas une ville heureuse.</summary>
        public const int PopulationPourBonheurComplet = 2000;
        public const float PointsParDefi = 600f;
    }
}
