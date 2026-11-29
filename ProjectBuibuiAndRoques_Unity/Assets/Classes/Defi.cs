using System.Collections.Generic;

namespace ProjectRoquesAndBuiBui
{
    public enum TypeDefi
    {
        Bourgade,
        GrandeVille,
        Metropole,
        PleinEmploi,
        VilleHeureuse,
        TresorPublic,
        CapitaleCulturelle,
        DestinationTouristique,
        Autosuffisance
    }

    /// <summary>
    /// Objectif optionnel qui rapporte des points au score final.
    /// Un défi remporté le reste jusqu'à la fin de la partie.
    /// </summary>
    public class Defi
    {
        public TypeDefi Type { get; set; }
        public string Nom { get; set; }
        public string Description { get; set; }
        public bool Remporte { get; set; }
        /// <summary>Numéro du tour où le défi a été remporté (0 tant qu'il ne l'est pas).</summary>
        public int TourRemporte { get; set; }

        public Defi() { }

        public Defi(TypeDefi type, string nom, string description)
        {
            Type = type;
            Nom = nom;
            Description = description;
        }

        // Seuils des défis
        public const int PopulationBourgade = 1000;
        public const int PopulationGrandeVille = 4000;
        public const int PopulationMetropole = 8000;
        public const int PopulationMinPourQualite = 1000;
        public const int PopulationMinPourRayonnement = 2000;
        public const int PopulationMinAutosuffisance = 3000;
        /// <summary>Le chômage doit être strictement inférieur à ce pourcentage.</summary>
        public const int ChomageMaxPleinEmploiPourcent = 5;
        public const float BonheurVilleHeureuse = 80f;
        public const float ArgentTresorPublic = 40000000f;
        public const float CultureCapitale = 80f;
        public const float AttractiviteDestination = 80f;

        public static List<Defi> CreerListe()
        {
            return new List<Defi>
            {
                new Defi(TypeDefi.Bourgade, "Bourgade", "Atteindre 1 000 habitants"),
                new Defi(TypeDefi.GrandeVille, "Grande ville", "Atteindre 4 000 habitants"),
                new Defi(TypeDefi.Metropole, "Métropole", "Atteindre 8 000 habitants"),
                new Defi(TypeDefi.PleinEmploi, "Plein emploi", "Moins de 5 % de chômage avec au moins 1 000 habitants"),
                new Defi(TypeDefi.VilleHeureuse, "Ville heureuse", "Bonheur de 80 % ou plus avec au moins 1 000 habitants"),
                new Defi(TypeDefi.TresorPublic, "Trésor public", "Avoir 40 millions en caisse"),
                new Defi(TypeDefi.CapitaleCulturelle, "Capitale culturelle", "Culture de 80 % ou plus avec au moins 2 000 habitants"),
                new Defi(TypeDefi.DestinationTouristique, "Destination touristique", "Attractivité de 80 % ou plus avec au moins 2 000 habitants"),
                new Defi(TypeDefi.Autosuffisance, "Autosuffisance", "Couvrir les besoins en eau, électricité et nourriture de 3 000 habitants ou plus"),
            };
        }

        /// <summary>Indique si la ville remplit actuellement la condition du défi.</summary>
        public bool EstRempli(Ville v)
        {
            switch (Type)
            {
                case TypeDefi.Bourgade:
                    return v.Population >= PopulationBourgade;
                case TypeDefi.GrandeVille:
                    return v.Population >= PopulationGrandeVille;
                case TypeDefi.Metropole:
                    return v.Population >= PopulationMetropole;
                case TypeDefi.PleinEmploi:
                    return v.Population >= PopulationMinPourQualite && v.PersonneChomage * 100 < v.Population * ChomageMaxPleinEmploiPourcent;
                case TypeDefi.VilleHeureuse:
                    return v.Population >= PopulationMinPourQualite && v.Bonheur >= BonheurVilleHeureuse;
                case TypeDefi.TresorPublic:
                    return v.Argent >= ArgentTresorPublic;
                case TypeDefi.CapitaleCulturelle:
                    return v.Population >= PopulationMinPourRayonnement && v.Culture >= CultureCapitale;
                case TypeDefi.DestinationTouristique:
                    return v.Population >= PopulationMinPourRayonnement && v.Attractivite >= AttractiviteDestination;
                case TypeDefi.Autosuffisance:
                    return v.Population >= PopulationMinAutosuffisance
                        && v.EauProduite >= v.EauConsomme
                        && v.EnergieProduite >= v.EnergieConsomme
                        && v.NourritureProduite >= v.NourritureConsomme;
                default:
                    return false;
            }
        }
    }
}
