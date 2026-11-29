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
            return a is BatimentAdministratif || a is Caserne || a is Hopital || a is GareRoutiere || a is Banque;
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
    }
}
