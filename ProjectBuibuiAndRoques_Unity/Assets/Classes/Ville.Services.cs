using System;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// Services de la ville : ce que changent l'hôpital, l'hôtel, la station d'épuration, le marché couvert,
    /// la gare routière, la médiathèque et la banque. Aucun n'agit s'il n'est pas relié à la route.
    /// </summary>
    public partial class Ville
    {
        float eauRecyclee;
        float bonheurSante;

        int NombreRelies<T>() where T : Amenagement
        {
            int n = 0;
            foreach (Amenagement a in amenagements)
                if (a is T && a.EstConnecte) n++;
            return n;
        }

        /// <summary>Vrai pour un bâtiment dont une ville ne peut avoir qu'un exemplaire.</summary>
        public static bool EstUnique(Amenagement a)
        {
            return a is BatimentAdministratif || a is Caserne || a is Hopital || a is GareRoutiere || a is Banque || a is Aeroport;
        }

        /// <summary>Gares ferroviaires reliées à la route.</summary>
        public int GaresFerroviaires { get { return NombreRelies<GareFerroviaire>(); } }
        public bool AUnAeroport { get { return NombreRelies<Aeroport>() > 0; } }

        /// <summary>Ce que le train et l'avion ajoutent aux arrivées du mois : 1 sans desserte, jusqu'à 2,25.</summary>
        public float Desserte
        {
            get { return 1f + Equilibrage.ArriveesParGare * System.Math.Min(GaresFerroviaires, Equilibrage.GaresComptees) + (AUnAeroport ? Equilibrage.ArriveesAvecAeroport : 0f); }
        }

        /// <summary>
        /// Habitants qui peuvent s'installer en un mois, tous moyens d'arriver confondus : la route seule en amène
        /// peu ; chaque gare reliée et l'aéroport relèvent le plafond.
        /// </summary>
        public int ArriveesMaxParMois
        {
            get
            {
                return Equilibrage.ArriveesMaxParLaRoute
                    + Equilibrage.ArriveesMaxParGare * Math.Min(GaresFerroviaires, Equilibrage.GaresComptees)
                    + (AUnAeroport ? Equilibrage.ArriveesMaxAvecAeroport : 0);
            }
        }

        /// <summary>Ce que le joueur peut construire pour relever le plafond des arrivées, en une phrase.</summary>
        public string ConseilDeDesserte
        {
            get
            {
                bool gare = GaresFerroviaires < Equilibrage.GaresComptees, aeroport = !AUnAeroport;
                if (gare && aeroport) return "Une gare ferroviaire (+" + Equilibrage.ArriveesMaxParGare + ") ou un aéroport (+" + Equilibrage.ArriveesMaxAvecAeroport + ") en ferait venir davantage.";
                if (gare) return "Une gare ferroviaire de plus en ferait venir " + Equilibrage.ArriveesMaxParGare + " de plus.";
                if (aeroport) return "Un aéroport en ferait venir " + Equilibrage.ArriveesMaxAvecAeroport + " de plus.";
                return "La ville est desservie au mieux : route, trois gares et aéroport.";
            }
        }

        /// <summary>
        /// Ce que coûtent chaque mois la voirie, la propreté, la police et l'administration. Un village s'en passe ;
        /// ensuite chaque habitant coûte d'autant plus cher à servir que la ville est grande, jusqu'au plein tarif.
        /// </summary>
        public float ServicesMunicipaux
        {
            get
            {
                int seuil = Equilibrage.PopulationSansServicesMunicipaux;
                if (population <= seuil) return 0f;
                float part = Math.Min(1f, (population - seuil) / (float)(Equilibrage.PopulationServicesComplets - seuil));
                return (float)Math.Round(population * Equilibrage.CoutServicesParHabitant * part);
            }
        }

        /// <summary>Vrai si l'emprise touche le bord est de la carte, que longe la voie ferrée.</summary>
        public bool ToucheLaVoieFerree(Amenagement a)
        {
            return a.PosX + a.Taille == map.Taille;
        }

        public bool AUnHopital { get { return NombreRelies<Hopital>() > 0; } }
        public bool AUnHotel { get { return NombreRelies<Hotel>() > 0; } }
        public bool AUnMarche { get { return NombreRelies<MarcheCouvert>() > 0; } }
        public bool AUneGare { get { return NombreRelies<GareRoutiere>() > 0; } }
        public bool AUneMediatheque { get { return NombreRelies<Mediatheque>() > 0; } }
        public bool AUneBanque { get { return NombreRelies<Banque>() > 0; } }

        /// <summary>Eau rendue à la ville par les stations d'épuration au dernier mois.</summary>
        public float EauRecyclee { get { return eauRecyclee; } }

        /// <summary>Part du trafic qui reste sur les routes : la gare routière en retire une partie.</summary>
        public float PartDuTraficSurLaRoute
        {
            get { return AUneGare ? 1f - Equilibrage.TraficRetireParLaGare : 1f; }
        }

        /// <summary>Intérêts versés ce mois-ci par la banque sur la caisse de la ville (0 sans banque reliée).</summary>
        public float InteretsBancaires
        {
            get
            {
                if (!AUneBanque) return 0f;
                return (float)Math.Round(Math.Min(Equilibrage.InteretsBancairesMax, Math.Max(0f, argent) * Equilibrage.TauxInteretBancaire));
            }
        }

        /// <summary>Prix auquel la nourriture se vend aux habitants : meilleur quand un marché couvert est relié.</summary>
        public float PrixDeLaNourriture
        {
            get { return Equilibrage.PrixNourriture * (AUnMarche ? 1f + Equilibrage.PrimeDuMarcheSurLaNourriture : 1f); }
        }

        /// <summary>Attractivité gagnée pendant un festival.</summary>
        public float AttractiviteDuFestival
        {
            get { return AUnHotel ? Equilibrage.AttractiviteFestivalAvecHotel : Equilibrage.AttractiviteFestival; }
        }

        /// <summary>Retire de la consommation l'eau que les stations d'épuration rendent à la ville.</summary>
        void RecyclerLEau()
        {
            int stations = NombreRelies<StationEpuration>();
            eauRecyclee = Math.Min(eauConsomme * Equilibrage.PartDEauRecyclee, stations * Equilibrage.EauRecycleeMaxParStation);
            eauConsomme -= eauRecyclee;
        }

        /// <summary>
        /// Tourne le bâtiment pour que ses entrées donnent sur une route. S'il y a plusieurs orientations
        /// possibles (un carrefour), l'une d'elles est tirée au sort ; s'il n'y en a aucune, il garde la sienne.
        /// </summary>
        /// <returns>Vrai si toutes ses entrées donnent maintenant sur une route.</returns>
        public bool OrienterVersLaRoute(Amenagement a)
        {
            if (a is Route) return false;
            Vector3Simple origine = new Vector3Simple(a.Rotation.x, a.Rotation.y, a.Rotation.z);
            int meilleur = 0;
            System.Collections.Generic.List<int> candidats = new System.Collections.Generic.List<int>();
            for (int quart = 0; quart < 4; quart++)
            {
                a.Rotation = new UnityEngine.Vector3(origine.X, quart * 90f, origine.Z);
                int n = map.EntreesSurUneRoute(a);
                if (n > meilleur) { meilleur = n; candidats.Clear(); }
                if (n == meilleur && n > 0) candidats.Add(quart);
            }
            if (candidats.Count == 0)
            {
                a.Rotation = new UnityEngine.Vector3(origine.X, origine.Y, origine.Z);
                return false;
            }
            // Tirage reproductible : il ne dépend que de l'emplacement.
            int choix = candidats[new Random(a.PosX * 7919 + a.PosY * 104729 + a.Taille).Next(candidats.Count)];
            // Si l'orientation d'origine convient aussi bien, on la garde : le joueur l'a peut-être choisie.
            int quartDOrigine = (((int)Math.Round(origine.Y / 90f)) % 4 + 4) % 4;
            if (candidats.Contains(quartDOrigine) && !orientationLibre) choix = quartDOrigine;
            a.Rotation = new UnityEngine.Vector3(origine.X, choix * 90f, origine.Z);
            return meilleur == a.Entrees.Length;
        }

        /// <summary>Quand vrai, <see cref="OrienterVersLaRoute"/> tire au sort même si l'orientation actuelle convient.</summary>
        bool orientationLibre;

        /// <summary>Comme <see cref="OrienterVersLaRoute"/>, pour un bâtiment qu'on s'apprête à poser : à un carrefour, le sort décide.</summary>
        public bool OrienterALaPose(Amenagement a)
        {
            orientationLibre = true;
            try { return OrienterVersLaRoute(a); }
            finally { orientationLibre = false; }
        }

        /// <summary>Fait pivoter d'un quart de tour un bâtiment posé (ses entrées changent de côté) et refait les raccordements.</summary>
        public void Tourner(Amenagement a)
        {
            if (a == null || a is Route || !amenagements.Contains(a)) return;
            a.Rotation = new UnityEngine.Vector3(a.Rotation.x, ((a.QuartsDeTour + 1) % 4) * 90f, a.Rotation.z);
            map.RecalculerConnexions(amenagements);
            CalculLogements();
        }

        /// <summary>
        /// Les bâtiments à une seule entrée qui ne donnent sur aucune route se tournent d'eux-mêmes vers celle qui
        /// les longe, s'il y en a une. Rend ceux qui ont pivoté (leur modèle 3D est à reposer).
        /// </summary>
        public System.Collections.Generic.List<Amenagement> TournerVersLaRoute()
        {
            var tournes = new System.Collections.Generic.List<Amenagement>();
            foreach (Amenagement a in amenagements)
            {
                if (a is Route || a.Entrees.Length != 1 || PorteSurLaRue(a) != null) continue;
                UnityEngine.Vector3 depart = a.Rotation;
                bool trouve = false;
                for (int quart = 1; quart < 4 && !trouve; quart++)
                {
                    a.Rotation = new UnityEngine.Vector3(depart.x, ((a.QuartsDeTour + 1) % 4) * 90f, depart.z);
                    trouve = PorteSurLaRue(a) != null;
                }
                if (trouve) tournes.Add(a);
                else a.Rotation = depart;
            }
            if (tournes.Count > 0)
            {
                map.RecalculerConnexions(amenagements);
                CalculLogements();
            }
            return tournes;
        }

        /// <summary>Première case de route devant une entrée du bâtiment (sa porte sur la rue), ou null.</summary>
        public int[] PorteSurLaRue(Amenagement a)
        {
            foreach (Cote entree in a.Entrees)
                foreach (int[] c in a.CasesDevant(entree))
                    if (Reseau.EstRoute(map, c[0], c[1])) return c;
            return null;
        }

        struct Vector3Simple
        {
            public readonly float X, Y, Z;
            public Vector3Simple(float x, float y, float z) { X = x; Y = y; Z = z; }
        }
    
        #region Livraisons

        /// <summary>
        /// Quand la ville est montrée à l'écran, les camions qui roulent dans ses rues font vraiment les livraisons :
        /// un bâtiment que son camion n'atteint pas finit par s'arrêter. Sans affichage (tests, banc d'essai),
        /// l'approvisionnement est tenu pour acquis.
        /// </summary>
        public bool LivraisonsParLaRue;
        /// <summary>Camions arrivés à bon port depuis le début, et mois passés à l'arrêt par des bâtiments.</summary>
        public int LivraisonsRecues, MoisDArret;

        /// <summary>Commerces, usines et fermes : ils reçoivent ou expédient de la marchandise par camion.</summary>
        public static bool TientUnStock(Amenagement a)
        {
            return a is Commercant || a is Usine || a is Primaire;
        }

        /// <summary>À l'arrêt : son camion n'est pas passé depuis trop longtemps.</summary>
        public bool ALArret(Amenagement a)
        {
            return LivraisonsParLaRue && a.EstConnecte && TientUnStock(a) && a.Autonomie <= 0f;
        }

        /// <summary>Il est temps de lui envoyer un camion.</summary>
        public bool AttendUnCamion(Amenagement a)
        {
            return LivraisonsParLaRue && a.EstConnecte && TientUnStock(a) && a.Autonomie <= Equilibrage.SeuilDeCommande;
        }

        /// <summary>Un camion est passé : rayons remplis, entrepôt vidé.</summary>
        public void Livrer(Amenagement a)
        {
            if (a.Autonomie <= 0f) Annoncer("« " + a.NomAffiche + " » a reçu son camion et reprend son activité.");
            a.Autonomie = Equilibrage.AutonomieDeStock;
            LivraisonsRecues++;
        }

        /// <summary>Bâtiments à l'arrêt en ce moment.</summary>
        public int BatimentsALArret
        {
            get
            {
                if (!LivraisonsParLaRue) return 0;
                int n = 0;
                foreach (Amenagement a in amenagements) if (ALArret(a)) n++;
                return n;
            }
        }

        /// <summary>Chaque mois, les stocks baissent d'un mois.</summary>
        void ConsommerLesStocks()
        {
            if (!LivraisonsParLaRue) return;
            foreach (Amenagement a in amenagements)
            {
                if (!a.EstConnecte || !TientUnStock(a)) continue;
                if (a.Autonomie <= 0f) { MoisDArret++; continue; }
                a.Autonomie = Math.Max(0f, a.Autonomie - 1f);
                if (a.Autonomie <= 0f)
                {
                    MoisDArret++;
                    Annoncer("« " + a.NomAffiche + " » est à l'arrêt : son camion n'arrive pas. Dégagez la route qui y mène (avenue, autre accès) ; il ne rapporte plus rien d'ici là.");
                }
            }
        }

        #endregion
}
}
