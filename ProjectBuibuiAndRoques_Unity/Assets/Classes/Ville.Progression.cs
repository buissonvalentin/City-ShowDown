using System;
using System.Collections.Generic;

namespace ProjectRoquesAndBuiBui
{
    public enum TypeEvenement
    {
        Aucun,
        /// <summary>La demande en eau grimpe pendant quelques mois.</summary>
        Canicule,
        /// <summary>Les entreprises ne rapportent plus rien et les habitants grognent.</summary>
        Greve,
        /// <summary>Des dégâts à payer tout de suite, et un moral en berne.</summary>
        Incendie,
        /// <summary>Annoncée à l'avance : une prime si la ville est heureuse et propre le jour venu.</summary>
        VisiteOfficielle,
        /// <summary>Un coup de projecteur sur la ville : attractivité en hausse.</summary>
        Festival
    }

    /// <summary>Un événement en cours dans la ville.</summary>
    public class Evenement
    {
        public TypeEvenement Type;
        public string Nom;
        public string Description;
        public int ToursRestants;
    }

    public enum EtatObjectif { AVenir, EnCours, Reussi, Manque }

    /// <summary>Un objectif intermédiaire : une cible à atteindre avant un mois donné, contre une prime.</summary>
    public class Objectif
    {
        public string Description;
        public int TourLimite;
        public float Prime;
        public EtatObjectif Etat;
        internal Func<Ville, bool> Atteint;
    }

    /// <summary>
    /// Ce qui donne du rythme à une partie : événements, objectifs intermédiaires, fin de mandat plus chère,
    /// bâtiments débloqués par paliers de population, améliorations sur place.
    /// Chaque famille de règles s'active par les <see cref="OptionsPartie"/> de la partie.
    /// </summary>
    public partial class Ville
    {
        OptionsPartie options = new OptionsPartie();
        Evenement evenement;
        int prochainEvenement = -1;
        int populationMax;
        float malusMoral;
        int toursDeMalus;
        bool finDeMandatAnnoncee;
        readonly List<Objectif> objectifs = new List<Objectif>();

        public OptionsPartie Options { get { return options; } }
        /// <summary>Événement en cours, ou null.</summary>
        public Evenement EvenementEnCours { get { return evenement; } }
        public List<Objectif> Objectifs { get { return objectifs; } }
        /// <summary>Plus grande population jamais atteinte : c'est elle qui débloque les bâtiments.</summary>
        public int PopulationMax { get { return populationMax; } set { populationMax = value; } }

        /// <summary>Applique les options d'une partie et prépare ce qui en dépend (objectifs, premier événement).</summary>
        public void AppliquerOptions(OptionsPartie o)
        {
            options = o ?? new OptionsPartie();
            objectifs.Clear();
            if (options.Objectifs && options.NombreDeTours > 0) CreerObjectifs();
            prochainEvenement = options.Evenements ? 10 + Hasard(numeroTour, 6) : -1;
        }

        /// <summary>Tirage reproductible, sans état à sauvegarder : il ne dépend que de la graine de la partie et du mois.</summary>
        int Hasard(int sel, int max)
        {
            return new Random(options.Graine * 7919 + sel * 104729 + 13).Next(max);
        }

        /// <summary>État de la progression à écrire dans une sauvegarde.</summary>
        internal int ProchainEvenement { get { return prochainEvenement; } }

        /// <summary>Remet la progression telle qu'elle était dans une sauvegarde (après <see cref="AppliquerOptions"/>).</summary>
        internal void RestaurerProgression(int popMax, TypeEvenement type, int toursRestants, int prochain, List<int> etatsObjectifs)
        {
            populationMax = popMax;
            prochainEvenement = prochain;
            if (type != TypeEvenement.Aucun && toursRestants > 0)
            {
                // Relance l'événement pour retrouver son nom et son texte, sans rejouer ses effets immédiats.
                float caisse = argent;
                Action<string> abonnes = Actualite;
                Actualite = null;
                DeclencherEvenement(type);
                Actualite = abonnes;
                argent = caisse;
                evenement.ToursRestants = toursRestants;
            }
            if (etatsObjectifs != null)
                for (int i = 0; i < objectifs.Count && i < etatsObjectifs.Count; i++)
                    objectifs[i].Etat = (EtatObjectif)etatsObjectifs[i];
        }

        #region Événements

        int annonceFaitePour = -1;

        /// <summary>Le type du prochain événement est fixé dès que sa date l'est : on peut donc l'annoncer.</summary>
        TypeEvenement TypeDuProchainEvenement { get { return (TypeEvenement)(1 + Hasard(prochainEvenement + 1, 5)); } }

        /// <summary>
        /// Événement qui approche (dans <see cref="Equilibrage.PreavisEvenement"/> mois au plus), ou Aucun :
        /// le joueur a le temps de s'y préparer.
        /// </summary>
        public TypeEvenement EvenementAnnonce
        {
            get
            {
                if (evenement != null || !options.Evenements || prochainEvenement < 0 || population < 50) return TypeEvenement.Aucun;
                if (prochainEvenement - numeroTour > Equilibrage.PreavisEvenement) return TypeEvenement.Aucun;
                if (options.NombreDeTours > 0 && Math.Max(prochainEvenement, numeroTour) > options.NombreDeTours - 6) return TypeEvenement.Aucun;
                return TypeDuProchainEvenement;
            }
        }

        /// <summary>Mois qui restent avant l'événement annoncé.</summary>
        public int MoisAvantLEvenement { get { return Math.Max(1, prochainEvenement - numeroTour); } }

        public string NomDeLAnnonce
        {
            get
            {
                switch (EvenementAnnonce)
                {
                    case TypeEvenement.Canicule: return "canicule";
                    case TypeEvenement.Greve: return "préavis de grève générale";
                    case TypeEvenement.Incendie: return "risque d'incendie";
                    case TypeEvenement.VisiteOfficielle: return "visite officielle";
                    case TypeEvenement.Festival: return "festival";
                    default: return "";
                }
            }
        }

        /// <summary>Ce que le joueur peut faire d'ici là : l'aléa devient un choix.</summary>
        public string ConseilAvantLEvenement
        {
            get
            {
                switch (EvenementAnnonce)
                {
                    case TypeEvenement.Canicule:
                        return "La demande en eau va grimper de " + Math.Round((Equilibrage.EauPendantCanicule - 1f) * 100f) + " % : prévoyez de la marge."
                            + (AUnHopital ? " Votre hôpital protégera le moral." : " Un hôpital éviterait la baisse de moral.");
                    case TypeEvenement.Greve:
                        return "Les entreprises ne paieront plus d'impôts pendant trois mois : gardez de la trésorerie.";
                    case TypeEvenement.Incendie:
                        return AUneCaserne ? "Votre caserne limitera les dégâts ; gardez de quoi payer les réparations."
                            : "Une caserne de pompiers limiterait les dégâts ; gardez de quoi payer les réparations.";
                    case TypeEvenement.VisiteOfficielle:
                        return "La délégation paiera une prime si le bonheur atteint " + Equilibrage.BonheurPourVisite + " % et si la pollution reste sous " + Equilibrage.PollutionMaxPourVisite + "."
                            + (AUnHotel ? "" : " Un hôtel augmenterait la prime.");
                    case TypeEvenement.Festival:
                        return "L'attractivité va monter pendant quatre mois : des lieux touristiques en profiteront" + (AUnHotel ? "." : ", un hôtel aussi.");
                    default: return "";
                }
            }
        }

        bool EvenementActif(TypeEvenement type)
        {
            return evenement != null && evenement.Type == type;
        }

        void GererEvenements()
        {
            if (toursDeMalus > 0 && --toursDeMalus == 0) malusMoral = 0f;

            // La crise sur laquelle portait une promesse a été remise (une autre est passée devant) : le pari tombe.
            Promesse enJeu = PromesseEnCours;
            if (enJeu != null && enJeu.Echeance != prochainEvenement)
            {
                enJeu.Etat = EtatPromesse.Declinee;
                Annoncer("La crise annoncée n'a pas eu lieu : la promesse tombe, sans gain ni sanction.");
            }

            if (evenement != null)
            {
                evenement.ToursRestants--;
                if (GreveDeborde && evenement.ToursRestants == Equilibrage.DureeGreveSansReponse - Equilibrage.MoisAvantQueLaGreveDeborde)
                    Annoncer("La grève s'étend : restés sans réponse, les piquets débordent sur la chaussée, ralentissent les livraisons du quartier et le moral baisse encore. Négocier coûte " + Texte.Nombre(CoutDeNegociation) + " et y met fin tout de suite.");
                if (evenement.ToursRestants <= 0)
                {
                    TerminerEvenement();
                    evenement = null;
                    prochainEvenement = numeroTour + 9 + Hasard(numeroTour, 8);
                }
                return;
            }

            // Le prochain événement s'annonce quelques mois à l'avance, avec ce qu'il y a à préparer.
            if (EvenementAnnonce != TypeEvenement.Aucun && annonceFaitePour != prochainEvenement)
            {
                annonceFaitePour = prochainEvenement;
                Annoncer("Alerte — " + NomDeLAnnonce + " dans " + MoisAvantLEvenement + " mois. " + ConseilAvantLEvenement);
                ProposerUnePromesse(TypeDuProchainEvenement);
            }

            if (!options.Evenements || prochainEvenement < 0 || numeroTour < prochainEvenement || population < 50) return;
            // Pas de nouvel événement dans les derniers mois : il n'aurait pas le temps de se jouer.
            if (options.NombreDeTours > 0 && numeroTour > options.NombreDeTours - 6) return;
            TypeEvenement attendu = TypeDuProchainEvenement;
            if (JugerLaPromesse(attendu))
            {
                // La ville était prête : la crise est évitée, la suivante viendra plus tard.
                prochainEvenement = numeroTour + 9 + Hasard(numeroTour, 8);
                return;
            }
            DeclencherEvenement(attendu);
            NoterLEvenement(evenement.Type);
        }

        /// <summary>Déclenche un événement (aussi utilisé par les tests).</summary>
        public void DeclencherEvenement(TypeEvenement type)
        {
            evenement = new Evenement { Type = type };
            switch (type)
            {
                case TypeEvenement.Canicule:
                    evenement.Nom = "Canicule";
                    evenement.Description = "La demande en eau augmente de " + Math.Round((Equilibrage.EauPendantCanicule - 1f) * 100f) + " %. "
                        + (AUnHopital ? "L'hôpital prend en charge les plus fragiles : le moral tient." : "Sans hôpital, le moral baisse tant qu'elle dure.");
                    evenement.ToursRestants = 4;
                    break;
                case TypeEvenement.Greve:
                    evenement.Nom = "Grève générale";
                    evenement.Description = "Les entreprises ne paient plus d'impôts et le moral baisse.";
                    evenement.ToursRestants = 3;
                    if (options.Societe)
                    {
                        evenement.Description += " Sans réponse au bout de " + Equilibrage.MoisAvantQueLaGreveDeborde + " mois, les piquets débordent sur la chaussée. Négocier (" + Texte.Nombre(CoutDeNegociation) + ") y met fin.";
                        evenement.ToursRestants = Equilibrage.DureeGreveSansReponse;
                    }
                    break;
                case TypeEvenement.Incendie:
                    float degats = (float)Math.Round(Equilibrage.DegatsIncendieFixes + Math.Max(0f, argent) * Equilibrage.DegatsIncendiePart);
                    evenement.Nom = "Incendie";
                    if (AUneCaserne)
                    {
                        // Les pompiers arrivent à temps : le feu ne prend qu'un bâtiment, personne ne s'en émeut.
                        degats = (float)Math.Round(degats * Equilibrage.DegatsIncendieAvecCaserne);
                        argent -= degats;
                        horsBudget -= degats;
                        evenement.Description = "Les pompiers ont contenu le feu : " + Texte.Nombre(degats) + " de réparations seulement.";
                    }
                    else
                    {
                        argent -= degats;
                        horsBudget -= degats;
                        malusMoral = Equilibrage.MoralPerduIncendie;
                        toursDeMalus = 3;
                        evenement.Description = "Un quartier a brûlé : " + Texte.Nombre(degats) + " de réparations, et un moral en berne pour trois mois. Une caserne de pompiers aurait limité les dégâts.";
                    }
                    evenement.ToursRestants = 1;
                    break;
                case TypeEvenement.VisiteOfficielle:
                    evenement.Nom = "Visite officielle";
                    evenement.Description = "Une délégation arrive dans 4 mois. Prime si le bonheur atteint " + Equilibrage.BonheurPourVisite + " % et si la pollution reste sous " + Equilibrage.PollutionMaxPourVisite + ".";
                    evenement.ToursRestants = 4;
                    break;
                default:
                    evenement.Type = TypeEvenement.Festival;
                    evenement.Nom = "Festival";
                    evenement.Description = "La ville fait parler d'elle : attractivité +" + AttractiviteDuFestival + " pendant 4 mois."
                        + (AUnHotel ? "" : " Avec un hôtel, les visiteurs resteraient plus longtemps.");
                    evenement.ToursRestants = 4;
                    break;
            }
            Annoncer(evenement.Nom + " : " + evenement.Description);
        }

        void TerminerEvenement()
        {
            if (evenement.Type != TypeEvenement.VisiteOfficielle) return;
            if (bonheur >= Equilibrage.BonheurPourVisite && pollution < Equilibrage.PollutionMaxPourVisite)
            {
                float prime = Equilibrage.PrimeVisiteFixe + population * Equilibrage.PrimeVisiteParHabitant;
                bool logee = AUnHotel;
                if (logee) prime *= Equilibrage.PrimeVisiteAvecHotel;
                argent += prime;
                horsBudget += prime;
                Annoncer("La délégation repart conquise" + (logee ? ", et bien logée à l'hôtel" : "") + " : prime de " + Texte.Nombre(prime) + ".");
            }
            else Annoncer("La délégation repart déçue : pas de prime cette fois.");
        }

        #endregion

        #region Objectifs intermédiaires

        void CreerObjectifs()
        {
            int n = options.NombreDeTours;
            // Les cibles de population suivent la durée de la partie (une partie courte vise plus petit).
            float echelle = n / 120f;
            Ajouter(0.17f, Arrondi(300 * echelle), 300000f, 0f, false);
            Ajouter(0.33f, Arrondi(1000 * echelle), 600000f, 0f, false);
            Ajouter(0.50f, Arrondi(1500 * echelle), 800000f, 75f, false);
            Ajouter(0.70f, Arrondi(3000 * echelle), 1200000f, 0f, false);
            Ajouter(0.88f, Arrondi(4000 * echelle), 1500000f, 0f, true);
            if (objectifs.Count > 0) objectifs[0].Etat = EtatObjectif.EnCours;
        }

        static int Arrondi(float habitants)
        {
            return Math.Max(50, (int)(Math.Round(habitants / 50f) * 50));
        }

        void Ajouter(float partDuTemps, int habitants, float prime, float bonheurMin, bool propre)
        {
            Objectif o = new Objectif();
            o.TourLimite = Math.Max(2, (int)Math.Round(options.NombreDeTours * partDuTemps));
            o.Prime = prime;
            o.Description = Texte.Nombre(habitants) + " habitants"
                + (bonheurMin > 0 ? " heureux à " + bonheurMin + " %" : "")
                + (propre ? " et une pollution de " + Equilibrage.PollutionMaxObjectif + " au plus" : "")
                + " avant le mois " + o.TourLimite;
            o.Atteint = v => v.Population >= habitants && v.Bonheur >= bonheurMin && (!propre || v.Pollution <= Equilibrage.PollutionMaxObjectif);
            objectifs.Add(o);
        }

        /// <summary>Objectif à poursuivre en ce moment, ou null s'il n'y en a plus.</summary>
        public Objectif ObjectifEnCours
        {
            get
            {
                foreach (Objectif o in objectifs)
                    if (o.Etat == EtatObjectif.EnCours) return o;
                return null;
            }
        }

        void VerifierObjectifs()
        {
            Objectif o = ObjectifEnCours;
            if (o == null) return;
            if (o.Atteint(this))
            {
                o.Etat = EtatObjectif.Reussi;
                argent += o.Prime;
                horsBudget += o.Prime;
                Annoncer("Objectif atteint : " + o.Description + ". Prime de " + Texte.Nombre(o.Prime) + ".");
            }
            else if (numeroTour >= o.TourLimite)
            {
                o.Etat = EtatObjectif.Manque;
                Annoncer("Objectif manqué : " + o.Description + ".");
            }
            else return;

            int suivant = objectifs.IndexOf(o) + 1;
            if (suivant < objectifs.Count) objectifs[suivant].Etat = EtatObjectif.EnCours;
        }

        #endregion

        #region Fin de mandat

        /// <summary>Vrai pendant les derniers mois d'une partie chronométrée, où l'entretien coûte plus cher.</summary>
        public bool FinDeMandat
        {
            get
            {
                if (!options.FinDeMandat || options.NombreDeTours <= 0) return false;
                return numeroTour > options.NombreDeTours * (1f - Equilibrage.PartFinDeMandat);
            }
        }

        float CoefficientEntretien
        {
            get { return (FinDeMandat ? Equilibrage.EntretienFinDeMandat : 1f) * (CarteEnVigueur(TypeCarte.EntretienMutualise) ? 1f - Equilibrage.EntretienEpargne : 1f); }
        }

        void AnnoncerFinDeMandat()
        {
            if (finDeMandatAnnoncee || !FinDeMandat) return;
            finDeMandatAnnoncee = true;
            Annoncer("Fin de mandat : l'entretien des bâtiments coûte " + Math.Round((Equilibrage.EntretienFinDeMandat - 1f) * 100f) + " % de plus jusqu'à la fin.");
        }

        #endregion

        #region Paliers et améliorations

        /// <summary>Vrai si la ville a atteint la population qui débloque cet aménagement.</summary>
        public bool EstDebloque(Amenagement a)
        {
            return !options.Paliers || a.PopulationRequise <= Math.Max(population, populationMax);
        }

        /// <summary>
        /// Aménagement que celui-ci peut devenir, ou null. S'il est plus grand, il lui faudra de la place
        /// autour de l'ancien pour s'agrandir (voir <see cref="RaisonDuRefusDAmelioration"/>).
        /// </summary>
        public Amenagement AmeliorationPossible(Amenagement a)
        {
            string nom = Catalogue.Amelioration(a.Nom);
            if (nom == null) return null;
            return Catalogue.Creer(nom, a.PosX, a.PosY);
        }

        /// <summary>
        /// Place le nouveau bâtiment sur l'ancien. S'il est plus grand, on cherche un emplacement libre
        /// qui recouvre toute l'ancienne emprise, en débordant d'un côté ou de l'autre.
        /// </summary>
        bool TrouverLEmplacement(Amenagement ancien, Amenagement nouveau)
        {
            int ecart = nouveau.Taille - ancien.Taille;
            if (ecart < 0) return false;
            for (int dy = 0; dy <= ecart; dy++)
                for (int dx = 0; dx <= ecart; dx++)
                {
                    nouveau.PosX = ancien.PosX - dx;
                    nouveau.PosY = ancien.PosY - dy;
                    if (map.PlaceLibreEnIgnorant(nouveau, ancien)) return true;
                }
            return false;
        }

        /// <summary>Prix d'une amélioration : celui du nouveau bâtiment, moins une reprise de l'ancien.</summary>
        public float CoutAmelioration(Amenagement a)
        {
            Amenagement suivant = AmeliorationPossible(a);
            if (suivant == null) return 0f;
            return Math.Max(0f, suivant.Prix - a.Prix * Equilibrage.RepriseAmelioration);
        }

        /// <summary>Pourquoi l'amélioration est impossible, en une phrase ; null si elle est possible.</summary>
        public string RaisonDuRefusDAmelioration(Amenagement a)
        {
            Amenagement suivant = AmeliorationPossible(a);
            if (suivant == null || !amenagements.Contains(a)) return "Ce bâtiment ne s'améliore pas.";
            if (!TrouverLEmplacement(a, suivant)) return "Pas la place de s'agrandir : « " + suivant.NomAffiche + " » occupe " + suivant.Taille + " × " + suivant.Taille + " cases, libérez-en autour.";
            if (!EstDebloque(suivant)) return "« " + suivant.NomAffiche + " » se débloque à " + Texte.Nombre(suivant.PopulationRequise) + " habitants.";
            float cout = CoutAmelioration(a);
            if (cout > argent) return "Pas assez d'argent : l'amélioration coûte " + Texte.Nombre(cout) + ".";
            return null;
        }

        /// <summary>
        /// Remplace le bâtiment par sa version supérieure, au même endroit. Les habitants restent.
        /// </summary>
        /// <returns>Le nouveau bâtiment, ou null si l'amélioration est impossible.</returns>
        public Amenagement Ameliorer(Amenagement a)
        {
            if (RaisonDuRefusDAmelioration(a) != null) return null;
            Amenagement suivant = AmeliorationPossible(a);
            TrouverLEmplacement(a, suivant);
            argent -= CoutAmelioration(a);
            suivant.Rotation = a.Rotation;
            Bureau ancien = a as Bureau, nouveau = suivant as Bureau;
            if (ancien != null && nouveau != null) nouveau.PlacesOccupees = Math.Min(nouveau.MaxPlacesDisponible, ancien.PlacesOccupees);
            int index = amenagements.IndexOf(a);
            map.SupprimerBatiment(a);
            // Le nouveau bâtiment n'a pas forcément la même emprise : il se retourne vers sa rue.
            OrienterVersLaRoute(suivant);
            amenagements[index] = suivant;
            map.PlacerUnBatiment(suivant, this);
            return suivant;
        }

        #endregion
    }
}
