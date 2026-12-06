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

        // Desserte : le train et l'avion font venir plus de monde chaque mois.
        /// <summary>Arrivées en plus par gare ferroviaire reliée (0,25 = +25 %).</summary>
        public const float ArriveesParGare = 0.25f;
        /// <summary>Au-delà, une gare de plus n'apporte plus d'arrivées (elle reste un lieu attractif).</summary>
        public const int GaresComptees = 3;
        /// <summary>Arrivées en plus avec un aéroport relié.</summary>
        public const float ArriveesAvecAeroport = 0.5f;
        /// <summary>Habitants qui peuvent s'installer chaque mois quand on n'arrive en ville que par la route.</summary>
        public const int ArriveesMaxParLaRoute = 60;
        /// <summary>Ce que chaque gare reliée ajoute à ce plafond (dans la limite de <see cref="GaresComptees"/>).</summary>
        public const int ArriveesMaxParGare = 60;
        /// <summary>Ce qu'un aéroport relié ajoute à ce plafond.</summary>
        public const int ArriveesMaxAvecAeroport = 240;

        // ----- Services municipaux : voirie, propreté, police, administration -----
        /// <summary>Un village s'en passe : rien à payer jusqu'à cette population.</summary>
        public const int PopulationSansServicesMunicipaux = 500;
        /// <summary>Population à laquelle la ville paie tous ses services, au plein tarif par habitant.</summary>
        public const int PopulationServicesComplets = 6000;
        /// <summary>Coût mensuel par habitant d'une grande ville : plus elle grandit, plus chaque habitant coûte cher à servir.</summary>
        public const float CoutServicesParHabitant = 560f;

        // ----- Cagnotte : l'argent qui dort -----
        /// <summary>Caisse au-delà de laquelle l'argent dort : il ne rapporte plus de points et les habitants réclament qu'il serve.</summary>
        public const float CagnotteToleree = 20000000f;
        /// <summary>Chaque tranche de cette somme au-dessus de la cagnotte tolérée coûte un point de bonheur.</summary>
        public const float EurosParPointDeGrogne = 5000000f;
        public const float BonheurPerduCagnotteMax = 12f;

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

        // ----- Voisinage -----
        /// <summary>Rayon minimal, en cases, de la gêne d'un bâtiment polluant ; s'y ajoute un quart de sa pollution.</summary>
        public const int RayonNuisanceDeBase = 3;
        /// <summary>Agrément retiré à un logement collé à un pollueur, par point de pollution.</summary>
        public const float NuisanceParPointDePollution = 2.5f;
        public const float AgrementParCaseDeForet = 1.5f;
        public const float AgrementMaxDesForets = 20f;
        /// <summary>Points de bonheur d'une classe par point d'agrément moyen de ses logements (de -100 à +100).</summary>
        public const float BonheurParPointDAgrement = 0.08f;
        /// <summary>Points de pollution absorbés par chaque case de forêt laissée sur la carte.</summary>
        public const float AbsorptionParCaseDeForet = 0.04f;
        /// <summary>Une route posée sur l'eau est un pont : elle coûte ce multiple du prix normal.</summary>
        public const int MultiplicateurPont = 10;

        // ----- Besoins propres à chaque classe (points de bonheur, centrés sur zéro) -----
        /// <summary>Les aisés veulent de la culture : de -4 sans culture à +4 avec 100 %.</summary>
        public const float BesoinCultureAisee = 8f;
        /// <summary>Les aisés veulent du calme : bonheur perdu par point de pollution, en plus de la règle commune.</summary>
        public const float CalmeAisee = 0.15f;
        /// <summary>Les ouvriers veulent des commerces : de -4 sans commerce à +4 quand ils couvrent la population.</summary>
        public const float BesoinCommercesOuvriere = 8f;
        /// <summary>La classe moyenne veut un peu des deux : de -3 à +3.</summary>
        public const float BesoinsMoyenne = 6f;

        // ----- Rendement des productions -----
        /// <summary>Part de la production assurée sans aucun employé ; le reste dépend du personnel présent.</summary>
        public const float RendementSansPersonnel = 0.5f;
        /// <summary>Part de la récolte assurée sans eau ; le reste dépend de la couverture en eau de la ville.</summary>
        public const float RendementFermeSansEau = 0.6f;
        /// <summary>Production d'un parc éolien par vent nul, en part de sa puissance ; elle monte à 100 % par grand vent.</summary>
        public const float ProductionEolienneMin = 0.55f;

        // ----- Trafic -----
        public const float PersonnesParVehicule = 10f;
        public const float CapaciteRoute = 150f;
        public const float CapaciteAvenue = 900f;
        public const float BonheurPerduParPointDEmbouteillage = 0.22f;
        /// <summary>Part des candidats à l'installation qui renoncent quand toute la ville est bloquée.</summary>
        public const float ArriveesPerduesDansLesBouchons = 0.5f;
        /// <summary>Part des recettes des commerces et du tourisme perdue quand tout est bloqué.</summary>
        public const float RecettesPerduesDansLesBouchons = 0.5f;

        // ----- Événements -----
        public const float EauPendantCanicule = 1.6f;
        public const float MoralPerduGreve = 4f;
        /// <summary>Un événement est annoncé ce nombre de mois à l'avance (huit mois : deux minutes de jeu).</summary>
        public const int PreavisEvenement = 8;

        /// <summary>Mois qu'un commerce, une usine ou une ferme tient entre deux passages de camion.</summary>
        public const float AutonomieDeStock = 30f;
        /// <summary>En dessous de cette autonomie, le bâtiment commande un camion.</summary>
        public const float SeuilDeCommande = 18f;
        /// <summary>Autonomie d'un bâtiment neuf : il commande son premier camion deux mois après la pose.</summary>
        public const float AutonomieALaPose = 20f;
        public const float MoralPerduIncendie = 5f;
        public const float DegatsIncendieFixes = 100000f;
        public const float DegatsIncendiePart = 0.04f;
        /// <summary>Part des dégâts d'un incendie qui reste à payer quand la ville a une caserne reliée.</summary>
        public const float DegatsIncendieAvecCaserne = 0.25f;
        public const float BonheurPourVisite = 70f;
        public const float PollutionMaxPourVisite = 20f;
        public const float PrimeVisiteFixe = 500000f;
        public const float PrimeVisiteParHabitant = 100f;
        public const float AttractiviteFestival = 15f;
        public const float PollutionMaxObjectif = 15f;

        // ----- Services -----
        /// <summary>Points de bonheur apportés à tous par un hôpital relié.</summary>
        public const float BonheurHopital = 3f;
        /// <summary>Moral perdu pendant une canicule quand la ville n'a pas d'hôpital.</summary>
        public const float MoralPerduCanicule = 3f;
        /// <summary>Attractivité gagnée pendant un festival quand la ville a un hôtel.</summary>
        public const float AttractiviteFestivalAvecHotel = 25f;
        /// <summary>Multiplicateur de la prime d'une visite officielle réussie quand la ville a un hôtel.</summary>
        public const float PrimeVisiteAvecHotel = 1.5f;
        /// <summary>Part de l'eau consommée que les stations d'épuration rendent à la ville, et plafond par station.</summary>
        public const float PartDEauRecyclee = 0.25f;
        public const float EauRecycleeMaxParStation = 4000f;
        /// <summary>Supplément sur le prix de la nourriture vendue aux habitants quand un marché couvert est relié.</summary>
        public const float PrimeDuMarcheSurLaNourriture = 0.2f;
        /// <summary>Part des véhicules que la gare routière retire des routes.</summary>
        public const float TraficRetireParLaGare = 0.35f;
        /// <summary>Points de bonheur de la classe moyenne quand une médiathèque est reliée.</summary>
        public const float BonheurMediatheque = 3f;
        /// <summary>Intérêt mensuel versé par la banque sur la caisse, et son plafond.</summary>
        public const float TauxInteretBancaire = 0.004f;
        public const float InteretsBancairesMax = 60000f;

        // ----- Fin de mandat et améliorations -----
        /// <summary>Part finale de la partie pendant laquelle l'entretien coûte plus cher.</summary>
        public const float PartFinDeMandat = 0.15f;
        public const float EntretienFinDeMandat = 1.3f;
        /// <summary>Part du prix de l'ancien bâtiment déduite du prix de son amélioration.</summary>
        public const float RepriseAmelioration = 0.6f;
        /// <summary>Part du prix d'achat rendue quand on démolit un aménagement.</summary>
        public const float RemboursementDemolition = 0.4f;
        /// <summary>Part du prix d'achat que coûte le déplacement d'un bâtiment.</summary>
        public const float PartPrixDeplacement = 0.2f;

        // --- Phase 2 : rythme de la journée et tensions sociales
        /// <summary>Productivité d'un employeur dont tout le personnel est arrivé en retard (1 quand tous sont à l'heure).</summary>
        public const float ProductiviteMin = 0.5f;
        /// <summary>Cases gagnées, à deux, pour qu'un échange de postes vaille la peine.</summary>
        public const int GainMinDeLaBourse = 4;
        /// <summary>Agrément à partir duquel un logement ouvrier attire la classe aisée.</summary>
        public const float AgrementQuiAttire = 30f;
        /// <summary>Mois d'affilée au-dessus de ce seuil avant que l'immeuble ne change de mains.</summary>
        public const int MoisPourEmbourgeoiser = 12;
        /// <summary>Mois entre deux immeubles qui s'embourgeoisent.</summary>
        public const int MoisEntreDeuxEmbourgeoisements = 6;
        /// <summary>Part des places qui restent après l'embourgeoisement : de grands appartements à la place des petits.</summary>
        public const float PlacesApresEmbourgeoisement = 0.3f;
        /// <summary>Durée d'une grève que personne ne négocie, et mois au bout desquels elle déborde sur la chaussée.</summary>
        public const int DureeGreveSansReponse = 5;
        public const int MoisAvantQueLaGreveDeborde = 2;
        public const float MoralPerduGreveQuiDeborde = 3f;
        public const float CoutNegociationParHabitant = 150f;
        public const float CoutNegociationMin = 100000f;
        /// <summary>Demandes d'habitants : délai, récompense au score et bonheur gagné par la classe du demandeur.</summary>
        public const int MoisPourUneDemande = 12;
        public const float PointsParDemande = 300f;
        public const float BonheurParDemandeTenue = 3f;
        public const int MoisDeBonheurParDemande = 12;
        /// <summary>En dessous de ce taux de couverture en eau ou en nourriture, le bonheur est divisé par deux.</summary>
        public const float SeuilPenurieGrave = 0.5f;

        // ----- Lois et bonus -----
        public const float PartPrixAnnulationLoi = 0.5f;
        public const int PointsBonusDepart = 10;
        public const int DureeBonusTours = 16;
        public const float VersementAideUE = 600000f;

        // ----- Trimestres, décrets, cartes de l'UE, promesses -----
        /// <summary>Bonheur qu'il faut au bilan pour un tampon « mandat florissant ».</summary>
        public const int BonheurFlorissant = 60;
        /// <summary>Arrivées d'habitants pendant le trimestre qui suit un tampon « florissant ».</summary>
        public const float ImmigrationFlorissante = 1.15f;
        public const float MontantDeLEmprunt = 1500000f;
        /// <summary>Ce que l'emprunt d'urgence coûte au total, en part de son montant.</summary>
        public const float CoutDeLEmprunt = 1.2f;
        public const float RemboursementMensuel = 150000f;
        public const int MoisDeRavitaillement = 6;
        public const float CoutDuRavitaillement = 300000f;
        public const int MoisDeTreve = 6;
        public const float BonheurDeLaTreve = 8f;
        public const float ImpotCedePourLaTreve = 0.2f;
        public const float VersementFondsDeCohesion = 250000f;
        /// <summary>Le fonds de cohésion n'est proposé qu'aux villes dont la caisse est sous ce seuil.</summary>
        public const float CaissePourLeFondsDeCohesion = 3000000f;
        /// <summary>... et dont le budget rapporte moins que cela par mois : une ville qui s'enrichit n'a rien à demander.</summary>
        public const float RevenuPourLeFondsDeCohesion = 500000f;
        public const float BouchonsEvitesParLePlan = 0.3f;
        public const float PollutionEviteeParLePacte = 0.25f;
        public const float BonheurDuFondsSocial = 6f;
        public const float RecettesEnZoneFranche = 1.15f;
        public const float EntretienEpargne = 0.2f;
        public const int BonheurOuvrierPromis = 60;
        public const float PointsParPromesse = 250f;

        // ----- Duel : bourse régionale, tir à la corde migratoire, jalons -----
        /// <summary>Le prix de marché va de la moitié à deux fois et demie le prix en ville, selon la demande rapportée à l'offre.</summary>
        public const float TensionMinDeLaBourse = 0.5f;
        public const float TensionMaxDeLaBourse = 2.5f;
        /// <summary>Part des arrivées qu'une ville peut perdre ou gagner sur ses rivales.</summary>
        public const float MigrationMin = 0.6f;
        public const float MigrationMax = 1.5f;
        public const float AttraitMin = 5f;
        public const float AttraitPerduParPointDImpot = 1.5f;
        public const float ImpotSansEffetSurLAttrait = 10f;
        public const int PopulationDuJalon = 2000;
        public const int BonheurDuJalon = 80;
        public const float ExcedentDuJalon = 300000f;
        public const float PointsParJalon = 300f;
        /// <summary>Durée de la pause tactique, en secondes : un seul joker par maire et par mandat.</summary>
        public const int SecondesDePauseTactique = 20;
        // Production automatique : marge au-dessus des besoins (en duel, de quoi vendre à la bourse).
        public const float MargeDeProduction = 1.08f;
        public const float MargeDeProductionEnDuel = 1.3f;
        public const int JoueursMaxEnDuel = 4;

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
