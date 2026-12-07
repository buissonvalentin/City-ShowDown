using System;
using System.Collections.Generic;

namespace ProjectRoquesAndBuiBui
{
    public enum TamponDeTrimestre { Florissant, SousTension }

    /// <summary>Le bilan rendu à la fin d'un trimestre : un tampon, et ce qui l'a valu.</summary>
    public class BilanDeTrimestre
    {
        /// <summary>1, 2 ou 3 : le trimestre qui vient de s'achever.</summary>
        public int Numero;
        public int Tour;
        public TamponDeTrimestre Tampon;
        /// <summary>Ce qui a coûté le tampon « florissant » (vide s'il est accordé).</summary>
        public List<string> Reproches = new List<string>();
    }

    public enum TypeDecret
    {
        /// <summary>De l'argent tout de suite, remboursé plus cher sur un an.</summary>
        EmpruntDUrgence,
        /// <summary>Eau, nourriture et électricité couvertes quelques mois, contre une facture.</summary>
        Ravitaillement,
        /// <summary>Du bonheur pour tous et la fin d'une grève, contre une part de l'impôt sur le revenu.</summary>
        TreveSociale
    }

    public class Decret
    {
        public TypeDecret Type;
        public string Nom;
        public string Effet;
        public string Contrepartie;
    }

    public enum TypeCarte
    {
        GrandEvenement,
        ReformeDeLEcole,
        FiletBudgetaire,
        FondsDeCohesion,
        RessourcesGaranties,
        PlanMobilite,
        PacteVert,
        FondsSocial,
        ZoneFranche,
        EntretienMutualise
    }

    /// <summary>Une carte de l'Union européenne : un coup de pouce qui dure un trimestre.</summary>
    public class Carte
    {
        public TypeCarte Type;
        public string Nom;
        public string Effet;
        /// <summary>Pourquoi elle est proposée à cette ville-ci, ou null si elle complète simplement le tirage.</summary>
        public string Pourquoi;
        internal float Urgence;
    }

    public enum EtatPromesse { Proposee, Engagee, Tenue, Trahie, Declinee }

    /// <summary>Un pari du maire devant une crise annoncée : s'y préparer à temps l'annule, échouer la double.</summary>
    public class Promesse
    {
        public TypeEvenement Crise;
        public string Texte;
        /// <summary>Le mois où la crise est attendue : c'est ce jour-là que la promesse est jugée.</summary>
        public int Echeance;
        public EtatPromesse Etat;
        /// <summary>Points de bonheur perdus en plus, pendant la crise, si la promesse est trahie.</summary>
        public float Sanction;
        internal Func<Ville, bool> Tenue;
    }

    /// <summary>
    /// Le mandat découpé en quatre trimestres : à la fin des trois premiers, un bilan tamponne la ville
    /// (« florissant » ou « sous tension ») et l'Union européenne propose trois cartes, dont une seule est retenue.
    /// Les crises annoncées peuvent faire l'objet d'une promesse.
    /// </summary>
    public partial class Ville
    {
        readonly List<BilanDeTrimestre> bilans = new List<BilanDeTrimestre>();
        readonly List<Carte> offre = new List<Carte>();
        readonly List<TypeCarte> cartesRetenues = new List<TypeCarte>();
        readonly List<Promesse> promesses = new List<Promesse>();
        Carte carteActive;
        int moisDeCarte;
        int moisFlorissants;
        bool decretDisponible;
        TypeDecret? decretPris;
        int populationAuDernierBilan;
        float detteDUrgence;
        int moisDeRavitaillement;
        int moisDeTreve;
        float sanctionDePromesse;
        int moisDeSanction;

        /// <summary>Durée d'un trimestre en mois (0 si la partie n'en a pas).</summary>
        public int DureeDuTrimestre { get { return options.Trimestres && options.NombreDeTours >= 8 ? options.NombreDeTours / 4 : 0; } }

        /// <summary>Trimestre en cours, de 1 à 4.</summary>
        public int Trimestre
        {
            get { return DureeDuTrimestre <= 0 ? 1 : Math.Min(4, 1 + Math.Max(0, numeroTour - 1) / DureeDuTrimestre); }
        }

        public List<BilanDeTrimestre> Bilans { get { return bilans; } }
        public BilanDeTrimestre DernierBilan { get { return bilans.Count > 0 ? bilans[bilans.Count - 1] : null; } }
        /// <summary>Mois qui restent avant le prochain bilan (0 s'il n'y en a plus).</summary>
        public int MoisAvantLeBilan
        {
            get
            {
                int t = DureeDuTrimestre;
                if (t <= 0 || bilans.Count >= 3) return 0;
                return Math.Max(0, (bilans.Count + 1) * t - numeroTour);
            }
        }

        /// <summary>Les trois cartes proposées en ce moment (vide hors tirage, ou une fois le choix fait).</summary>
        public List<Carte> CartesProposees { get { return offre; } }
        public Carte CarteActive { get { return carteActive; } }
        public int MoisDeCarteRestants { get { return carteActive != null ? moisDeCarte : 0; } }
        public List<TypeCarte> CartesRetenues { get { return cartesRetenues; } }

        /// <summary>Vrai tant que le trimestre « sous tension » n'a pas utilisé son décret.</summary>
        public bool DecretDisponible { get { return decretDisponible; } }
        public TypeDecret? DecretPris { get { return decretPris; } }
        public float DetteDUrgence { get { return detteDUrgence; } }
        /// <summary>Mois d'immigration favorisée qui restent après un tampon « florissant ».</summary>
        public int MoisFlorissants { get { return moisFlorissants; } }

        public List<Promesse> Promesses { get { return promesses; } }

        /// <summary>La promesse en jeu (proposée ou engagée), ou null.</summary>
        public Promesse PromesseEnCours
        {
            get
            {
                if (promesses.Count == 0) return null;
                Promesse p = promesses[promesses.Count - 1];
                return p.Etat == EtatPromesse.Proposee || p.Etat == EtatPromesse.Engagee ? p : null;
            }
        }

        public int PromessesTenues
        {
            get
            {
                int n = 0;
                foreach (Promesse p in promesses) if (p.Etat == EtatPromesse.Tenue) n++;
                return n;
            }
        }

        bool CarteEnVigueur(TypeCarte type)
        {
            return carteActive != null && carteActive.Type == type;
        }

        /// <summary>Les arrivées d'habitants sont plus nombreuses pendant le trimestre qui suit un tampon « florissant ».</summary>
        float ElanDuMandat { get { return moisFlorissants > 0 ? Equilibrage.ImmigrationFlorissante : 1f; } }

        bool RavitaillementEnCours { get { return moisDeRavitaillement > 0; } }

        /// <summary>Bonheur rendu à tous par la trêve sociale.</summary>
        float BonheurDeLaTreve { get { return moisDeTreve > 0 ? Equilibrage.BonheurDeLaTreve : 0f; } }

        /// <summary>Part de l'impôt sur le revenu qui rentre encore pendant la trêve sociale.</summary>
        float ImpotPendantLaTreve { get { return moisDeTreve > 0 ? 1f - Equilibrage.ImpotCedePourLaTreve : 1f; } }

        /// <summary>Ce qu'une promesse trahie retire en plus au bonheur de tous, tant que dure la crise.</summary>
        float SanctionDePromesse { get { return moisDeSanction > 0 ? sanctionDePromesse : 0f; } }

        #region Bilans de trimestre

        void GererLesTrimestres()
        {
            if (moisFlorissants > 0) moisFlorissants--;
            if (moisDeRavitaillement > 0) moisDeRavitaillement--;
            if (moisDeTreve > 0) moisDeTreve--;
            if (moisDeSanction > 0) moisDeSanction--;
            if (carteActive != null && --moisDeCarte <= 0)
            {
                Annoncer("La carte « " + carteActive.Nom + " » arrive à son terme.");
                carteActive = null;
            }
            if (detteDUrgence > 0f)
            {
                float echeance = Math.Min(detteDUrgence, Equilibrage.RemboursementMensuel);
                detteDUrgence -= echeance;
                argent -= echeance;
                horsBudget -= echeance;
            }

            int t = DureeDuTrimestre;
            if (t <= 0 || bilans.Count >= 3 || numeroTour < (bilans.Count + 1) * t) return;
            RendreLeBilan();
        }

        /// <summary>Rend le bilan du trimestre qui s'achève (aussi utilisé par les tests).</summary>
        public BilanDeTrimestre RendreLeBilan()
        {
            BilanDeTrimestre b = new BilanDeTrimestre { Numero = bilans.Count + 1, Tour = numeroTour };
            if (bonheur < Equilibrage.BonheurFlorissant)
                b.Reproches.Add("bonheur à " + Texte.Pourcent(bonheur) + " (il en faut " + Equilibrage.BonheurFlorissant + " %)");
            if (argent < 0f) b.Reproches.Add("caisse dans le rouge (" + Texte.Euros(argent) + ")");
            else if (revenu < 0f) b.Reproches.Add("budget en déficit (" + Texte.Euros(revenu) + " par mois)");
            if (population <= populationAuDernierBilan)
                b.Reproches.Add(populationAuDernierBilan > 0
                    ? "population en recul (" + Texte.Nombre(population) + " habitants contre " + Texte.Nombre(populationAuDernierBilan) + " au dernier bilan)"
                    : "ville encore vide");
            b.Tampon = b.Reproches.Count == 0 ? TamponDeTrimestre.Florissant : TamponDeTrimestre.SousTension;
            bilans.Add(b);
            populationAuDernierBilan = population;

            int duree = Math.Max(1, DureeDuTrimestre);
            decretPris = null;
            if (b.Tampon == TamponDeTrimestre.Florissant)
            {
                decretDisponible = false;
                moisFlorissants = duree;
                Annoncer("Bilan du trimestre " + b.Numero + " — MANDAT FLORISSANT : la ville fait envie, les arrivées d'habitants augmentent de "
                    + Math.Round((Equilibrage.ImmigrationFlorissante - 1f) * 100f) + " % pendant " + duree + " mois.");
            }
            else
            {
                decretDisponible = true;
                moisFlorissants = 0;
                Annoncer("Bilan du trimestre " + b.Numero + " — MANDAT SOUS TENSION : " + string.Join(", ", b.Reproches.ToArray())
                    + ". Un décret d'urgence, au choix parmi trois, peut être pris une fois d'ici le prochain bilan.");
            }
            TirerLesCartes();
            return b;
        }

        #endregion

        #region Décrets d'urgence

        static readonly Decret[] decrets =
        {
            new Decret
            {
                Type = TypeDecret.EmpruntDUrgence, Nom = "Emprunt d'urgence",
                Effet = "+" + Texte.Euros(Equilibrage.MontantDeLEmprunt) + " en caisse tout de suite.",
                Contrepartie = "Remboursé " + Texte.Euros(Equilibrage.RemboursementMensuel) + " par mois jusqu'à " + Texte.Euros(Equilibrage.MontantDeLEmprunt * Equilibrage.CoutDeLEmprunt)
                    + " ; ce qui reste dû à la fin du mandat est retenu sur la caisse.",
            },
            new Decret
            {
                Type = TypeDecret.Ravitaillement, Nom = "Ravitaillement d'urgence",
                Effet = "Eau, nourriture et électricité couvertes à 100 % pendant " + Equilibrage.MoisDeRavitaillement + " mois.",
                Contrepartie = "Facture de " + Texte.Euros(Equilibrage.CoutDuRavitaillement) + ", payée tout de suite.",
            },
            new Decret
            {
                Type = TypeDecret.TreveSociale, Nom = "Trêve sociale",
                Effet = "+" + Equilibrage.BonheurDeLaTreve + " de bonheur pour toutes les classes pendant " + Equilibrage.MoisDeTreve + " mois ; une grève en cours s'arrête.",
                Contrepartie = "L'impôt sur le revenu rapporte " + Math.Round(Equilibrage.ImpotCedePourLaTreve * 100f) + " % de moins pendant ces " + Equilibrage.MoisDeTreve + " mois.",
            },
        };

        /// <summary>Les trois décrets d'urgence, toujours les mêmes : seul un trimestre « sous tension » permet d'en prendre un.</summary>
        public static Decret[] Decrets { get { return decrets; } }

        public bool Decreter(TypeDecret type)
        {
            if (!decretDisponible) return false;
            decretDisponible = false;
            decretPris = type;
            switch (type)
            {
                case TypeDecret.EmpruntDUrgence:
                    argent += Equilibrage.MontantDeLEmprunt;
                    detteDUrgence += Equilibrage.MontantDeLEmprunt * Equilibrage.CoutDeLEmprunt;
                    Annoncer("Décret — emprunt d'urgence : +" + Texte.Euros(Equilibrage.MontantDeLEmprunt) + " en caisse, à rembourser " + Texte.Euros(Equilibrage.RemboursementMensuel) + " par mois.");
                    break;
                case TypeDecret.Ravitaillement:
                    argent -= Equilibrage.CoutDuRavitaillement;
                    moisDeRavitaillement = Equilibrage.MoisDeRavitaillement;
                    Annoncer("Décret — ravitaillement d'urgence : eau, nourriture et électricité sont assurées pendant " + Equilibrage.MoisDeRavitaillement + " mois, contre " + Texte.Euros(Equilibrage.CoutDuRavitaillement) + ".");
                    break;
                default:
                    moisDeTreve = Equilibrage.MoisDeTreve;
                    bool greve = GreveEnCours;
                    if (greve)
                    {
                        evenement = null;
                        prochainEvenement = numeroTour + 9 + Hasard(numeroTour, 8);
                    }
                    Annoncer("Décret — trêve sociale : +" + Equilibrage.BonheurDeLaTreve + " de bonheur pendant " + Equilibrage.MoisDeTreve + " mois"
                        + (greve ? ", la grève est levée" : "") + ". L'impôt sur le revenu rapporte " + Math.Round(Equilibrage.ImpotCedePourLaTreve * 100f) + " % de moins d'ici là.");
                    break;
            }
            RafraichirLesComptes();
            return true;
        }

        /// <summary>À la clôture du mandat, ce qui reste dû de l'emprunt d'urgence est retenu sur la caisse.</summary>
        void SolderLaDette()
        {
            if (detteDUrgence <= 0f) return;
            argent -= detteDUrgence;
            horsBudget -= detteDUrgence;
            detteDUrgence = 0f;
        }

        #endregion

        #region Cartes de l'Union européenne

        static Carte Modele(TypeCarte type)
        {
            Carte c = new Carte { Type = type };
            switch (type)
            {
                case TypeCarte.GrandEvenement:
                    c.Nom = "The Show"; c.Effet = "Un événement mondialement connu : +20 % d'attractivité."; break;
                case TypeCarte.ReformeDeLEcole:
                    c.Nom = "Réforme de l'école"; c.Effet = "Des programmes scolaires renforcés : +20 % de culture."; break;
                case TypeCarte.FiletBudgetaire:
                    c.Nom = "Filet budgétaire"; c.Effet = "L'UE absorbe les déficits : un mois dans le rouge est ramené à zéro."; break;
                case TypeCarte.FondsDeCohesion:
                    c.Nom = "Fonds de cohésion"; c.Effet = "L'UE verse " + Texte.Euros(Equilibrage.VersementFondsDeCohesion) + " par mois."; break;
                case TypeCarte.RessourcesGaranties:
                    c.Nom = "Ressources garanties"; c.Effet = "Eau, nourriture et électricité sont fournies : plus aucune pénurie."; break;
                case TypeCarte.PlanMobilite:
                    c.Nom = "Plan mobilité"; c.Effet = "Vélos et covoiturage : " + Math.Round(Equilibrage.BouchonsEvitesParLePlan * 100f) + " % d'embouteillages en moins."; break;
                case TypeCarte.PacteVert:
                    c.Nom = "Pacte vert"; c.Effet = "Filtres et normes : " + Math.Round(Equilibrage.PollutionEviteeParLePacte * 100f) + " % de pollution en moins."; break;
                case TypeCarte.FondsSocial:
                    c.Nom = "Fonds social"; c.Effet = "Aides aux foyers modestes : +" + Equilibrage.BonheurDuFondsSocial + " de bonheur pour la classe ouvrière."; break;
                case TypeCarte.ZoneFranche:
                    c.Nom = "Zone franche"; c.Effet = "Les entreprises s'installent plus volontiers : +" + Math.Round((Equilibrage.RecettesEnZoneFranche - 1f) * 100f) + " % d'impôts et de loyers d'entreprises."; break;
                default:
                    c.Nom = "Entretien mutualisé"; c.Effet = "Marchés publics groupés : " + Math.Round(Equilibrage.EntretienEpargne * 100f) + " % d'entretien des bâtiments en moins."; break;
            }
            return c;
        }

        /// <summary>
        /// À quel point la carte répond à la ville telle qu'elle est aujourd'hui : 0 si elle n'a rien de particulier
        /// à y faire, davantage quand le problème qu'elle soulage est aigu. La raison est dite au joueur.
        /// </summary>
        void Evaluer(Carte c)
        {
            c.Urgence = 0f;
            c.Pourquoi = null;
            switch (c.Type)
            {
                case TypeCarte.GrandEvenement:
                    if (attractivite < 50f) { c.Urgence = (50f - attractivite) / 50f; c.Pourquoi = "attractivité à " + Texte.Pourcent(attractivite); }
                    else if (variationPopulation <= 0 && population > 0 && population < capaciteLogement) { c.Urgence = 0.3f; c.Pourquoi = "la ville ne grandit plus alors qu'il reste des logements"; }
                    break;
                case TypeCarte.ReformeDeLEcole:
                    if (culture < 60f) { c.Urgence = (60f - culture) / 60f; c.Pourquoi = "culture à " + Texte.Pourcent(culture); }
                    break;
                case TypeCarte.FiletBudgetaire:
                    if (revenu < 0f) { c.Urgence = 1f + Math.Min(1f, -revenu / 500000f); c.Pourquoi = "budget en déficit de " + Texte.Euros(-revenu) + " par mois"; }
                    break;
                case TypeCarte.FondsDeCohesion:
                    // Jamais à un mandat florissant (sauf caisse dans le rouge) : l'aide va aux villes en difficulté.
                    bool florissant = bilans.Count > 0 && bilans[bilans.Count - 1].Tampon == TamponDeTrimestre.Florissant;
                    if (argent < 0f || (!florissant && argent < Equilibrage.CaissePourLeFondsDeCohesion && revenu < Equilibrage.RevenuPourLeFondsDeCohesion))
                    {
                        c.Urgence = 0.6f + (argent < 0f ? 0.6f : 0f);
                        c.Pourquoi = "caisse à " + Texte.Euros(argent) + ", budget de " + Texte.EurosSigne(revenu) + " par mois";
                    }
                    break;
                case TypeCarte.RessourcesGaranties:
                    float pire = Math.Min(couvEau, Math.Min(couvNourriture, couvEnergie));
                    if (population > 0 && pire < 1f) { c.Urgence = 0.5f + (1f - pire); c.Pourquoi = "une ressource n'est couverte qu'à " + Texte.Pourcent(pire * 100f); }
                    break;
                case TypeCarte.PlanMobilite:
                    if (embouteillage >= 10f) { c.Urgence = 0.3f + embouteillage / 50f; c.Pourquoi = "embouteillages à " + Texte.Pourcent(embouteillage); }
                    break;
                case TypeCarte.PacteVert:
                    if (pollution >= 15f) { c.Urgence = 0.3f + pollution / 50f; c.Pourquoi = "pollution à " + Texte.Nombre(pollution); }
                    break;
                case TypeCarte.FondsSocial:
                    if (populationOuvriere > 0 && bonheurOuvriere < 55f) { c.Urgence = 0.3f + (55f - bonheurOuvriere) / 40f; c.Pourquoi = "bonheur ouvrier à " + Texte.Pourcent(bonheurOuvriere); }
                    break;
                case TypeCarte.EntretienMutualise:
                    if (options.FinDeMandat && bilans.Count >= 3) { c.Urgence = 0.4f; c.Pourquoi = "l'entretien augmente en fin de mandat"; }
                    break;
            }
        }

        /// <summary>
        /// Trois cartes : d'abord celles qui répondent aux problèmes de la ville, les plus aigus en tête, puis de quoi
        /// compléter, tiré au sort par la graine (jamais une carte de secours). Une carte déjà retenue ne revient pas.
        /// </summary>
        void TirerLesCartes()
        {
            offre.Clear();
            List<Carte> utiles = new List<Carte>(), autres = new List<Carte>();
            foreach (TypeCarte type in (TypeCarte[])Enum.GetValues(typeof(TypeCarte)))
            {
                if (cartesRetenues.Contains(type)) continue;
                Carte c = Modele(type);
                Evaluer(c);
                // Les cartes de secours ne vont qu'aux villes qui en ont besoin : elles ne servent pas à compléter
                // l'offre (pas de fonds de cohésion ni de filet budgétaire pour une caisse pleine).
                if (c.Urgence <= 0f && (type == TypeCarte.FondsDeCohesion || type == TypeCarte.FiletBudgetaire)) continue;
                (c.Urgence > 0f ? utiles : autres).Add(c);
            }
            utiles.Sort((a, b) => b.Urgence != a.Urgence ? b.Urgence.CompareTo(a.Urgence) : a.Type.CompareTo(b.Type));
            foreach (Carte c in utiles) if (offre.Count < 3) offre.Add(c);
            int sel = 0;
            while (offre.Count < 3 && autres.Count > 0)
            {
                int i = Hasard(7000 + numeroTour + 31 * sel++, autres.Count);
                offre.Add(autres[i]);
                autres.RemoveAt(i);
            }
            if (offre.Count == 0) return;
            List<string> noms = new List<string>();
            foreach (Carte c in offre) noms.Add("« " + c.Nom + " »");
            Annoncer("L'Union européenne propose trois cartes : " + string.Join(", ", noms.ToArray()) + ". Une seule peut être retenue, pour " + Math.Max(1, DureeDuTrimestre) + " mois.");
        }

        /// <summary>Retient une des cartes proposées : elle remplace celle qui était en vigueur, et les deux autres sont perdues.</summary>
        public bool RetenirLaCarte(TypeCarte type)
        {
            Carte choisie = null;
            foreach (Carte c in offre) if (c.Type == type) choisie = c;
            if (choisie == null) return false;
            offre.Clear();
            carteActive = choisie;
            moisDeCarte = Math.Max(1, DureeDuTrimestre);
            cartesRetenues.Add(type);
            Annoncer("Carte de l'UE retenue : « " + choisie.Nom + " », pour " + moisDeCarte + " mois. " + choisie.Effet);
            RafraichirLesComptes();
            return true;
        }

        /// <summary>Remet une carte en vigueur (sauvegarde, tests).</summary>
        public void ImposerLaCarte(TypeCarte type, int mois)
        {
            carteActive = Modele(type);
            moisDeCarte = Math.Max(1, mois);
            if (!cartesRetenues.Contains(type)) cartesRetenues.Add(type);
        }

        #endregion

        #region Promesses

        /// <summary>
        /// Quand une crise s'annonce, le maire peut promettre que la ville y sera prête. La promesse n'est proposée
        /// que si la ville ne l'est pas encore : il n'y a rien à parier sur un acquis.
        /// </summary>
        public Promesse ProposerUnePromesse(TypeEvenement crise)
        {
            if (!options.Trimestres || PromesseEnCours != null) return null;
            Promesse p = new Promesse { Crise = crise, Echeance = prochainEvenement, Etat = EtatPromesse.Proposee };
            switch (crise)
            {
                case TypeEvenement.Incendie:
                    p.Texte = "une caserne de pompiers reliée à la route";
                    p.Tenue = v => v.AUneCaserne;
                    p.Sanction = Equilibrage.MoralPerduIncendie;
                    break;
                case TypeEvenement.Canicule:
                    p.Texte = "un hôpital relié à la route et de l'eau pour " + Math.Round(Equilibrage.EauPendantCanicule * 100f) + " % des besoins";
                    p.Tenue = v => v.AUnHopital && v.EauProduite >= v.EauConsomme * Equilibrage.EauPendantCanicule;
                    p.Sanction = Equilibrage.MoralPerduCanicule;
                    break;
                case TypeEvenement.Greve:
                    p.Texte = "une gare routière ouverte et un bonheur ouvrier d'au moins " + Equilibrage.BonheurOuvrierPromis + " %";
                    p.Tenue = v => v.AUneGare && v.BonheurOuvriere >= Equilibrage.BonheurOuvrierPromis;
                    p.Sanction = Equilibrage.MoralPerduGreve;
                    break;
                default:
                    return null;
            }
            if (p.Tenue(this)) return null;
            promesses.Add(p);
            Annoncer("Promesse possible — « Avant le mois " + p.Echeance + " : " + p.Texte + ". » Tenue, elle annule la crise et rapporte " + Equilibrage.PointsParPromesse
                + " points ; trahie, la crise coûte " + p.Sanction + " points de bonheur de plus. Rien d'obligatoire : il faut s'engager pour parier.");
            return p;
        }

        /// <summary>Le maire s'engage sur la promesse proposée.</summary>
        public bool Promettre()
        {
            Promesse p = PromesseEnCours;
            if (p == null || p.Etat != EtatPromesse.Proposee) return false;
            p.Etat = EtatPromesse.Engagee;
            Annoncer("Promesse faite : " + p.Texte + " avant le mois " + p.Echeance + ".");
            return true;
        }

        /// <summary>
        /// Le jour de la crise : rend vrai si une promesse tenue l'annule. Une promesse trahie laisse la crise
        /// arriver et arme sa sanction ; une promesse restée sans engagement tombe sans effet.
        /// </summary>
        public bool JugerLaPromesse(TypeEvenement crise)
        {
            Promesse p = PromesseEnCours;
            if (p == null) return false;
            if (p.Etat == EtatPromesse.Proposee || p.Crise != crise)
            {
                p.Etat = EtatPromesse.Declinee;
                return false;
            }
            if (p.Tenue != null && p.Tenue(this))
            {
                p.Etat = EtatPromesse.Tenue;
                Annoncer("Promesse tenue : " + p.Texte + ". La ville était prête, la crise n'a pas lieu. +" + Equilibrage.PointsParPromesse + " points.");
                return true;
            }
            p.Etat = EtatPromesse.Trahie;
            sanctionDePromesse = p.Sanction;
            moisDeSanction = crise == TypeEvenement.Canicule ? 4 : crise == TypeEvenement.Greve ? (options.Societe ? Equilibrage.DureeGreveSansReponse : 3) : 3;
            Annoncer("Promesse trahie : il manquait " + p.Texte + ". La crise arrive, et la colère avec elle : −" + p.Sanction + " de bonheur de plus pendant " + moisDeSanction + " mois.");
            return false;
        }

        #endregion

        #region Sauvegarde

        /// <summary>État du mandat à écrire dans une sauvegarde.</summary>
        internal EtatMandat CapturerLeMandat()
        {
            EtatMandat e = new EtatMandat();
            foreach (BilanDeTrimestre b in bilans) e.Tampons.Add((int)b.Tampon);
            foreach (TypeCarte c in cartesRetenues) e.CartesRetenues.Add((int)c);
            foreach (Carte c in offre) e.Offre.Add((int)c.Type);
            e.CarteActive = carteActive != null ? (int)carteActive.Type : -1;
            e.MoisDeCarte = moisDeCarte;
            e.MoisFlorissants = moisFlorissants;
            e.DecretDisponible = decretDisponible;
            e.DecretPris = decretPris != null ? (int)decretPris.Value : -1;
            e.PopulationAuDernierBilan = populationAuDernierBilan;
            e.Dette = detteDUrgence;
            e.MoisDeRavitaillement = moisDeRavitaillement;
            e.MoisDeTreve = moisDeTreve;
            e.SanctionDePromesse = sanctionDePromesse;
            e.MoisDeSanction = moisDeSanction;
            foreach (Promesse p in promesses)
                if (p.Etat == EtatPromesse.Tenue) e.PromessesTenues++;
                else if (p.Etat == EtatPromesse.Trahie) e.PromessesTrahies++;
            CapturerLHistorique(e);
            return e;
        }

        internal void RestaurerLeMandat(EtatMandat e)
        {
            if (e == null) return;
            bilans.Clear();
            int t = Math.Max(1, DureeDuTrimestre);
            for (int i = 0; i < e.Tampons.Count; i++) bilans.Add(new BilanDeTrimestre { Numero = i + 1, Tour = (i + 1) * t, Tampon = (TamponDeTrimestre)e.Tampons[i] });
            cartesRetenues.Clear();
            foreach (int c in e.CartesRetenues) cartesRetenues.Add((TypeCarte)c);
            offre.Clear();
            foreach (int c in e.Offre)
            {
                Carte carte = Modele((TypeCarte)c);
                Evaluer(carte);
                offre.Add(carte);
            }
            carteActive = e.CarteActive >= 0 ? Modele((TypeCarte)e.CarteActive) : null;
            moisDeCarte = e.MoisDeCarte;
            moisFlorissants = e.MoisFlorissants;
            decretDisponible = e.DecretDisponible;
            decretPris = e.DecretPris >= 0 ? (TypeDecret?)(TypeDecret)e.DecretPris : null;
            populationAuDernierBilan = e.PopulationAuDernierBilan;
            detteDUrgence = e.Dette;
            moisDeRavitaillement = e.MoisDeRavitaillement;
            moisDeTreve = e.MoisDeTreve;
            sanctionDePromesse = e.SanctionDePromesse;
            moisDeSanction = e.MoisDeSanction;
            promesses.Clear();
            for (int i = 0; i < e.PromessesTenues; i++) promesses.Add(new Promesse { Etat = EtatPromesse.Tenue, Texte = "" });
            for (int i = 0; i < e.PromessesTrahies; i++) promesses.Add(new Promesse { Etat = EtatPromesse.Trahie, Texte = "" });
            RestaurerLHistorique(e);
        }

        #endregion
    }

    /// <summary>Ce qu'une sauvegarde retient des trimestres, des cartes, des décrets et des promesses.</summary>
    [Serializable]
    public class EtatMandat
    {
        public List<int> Tampons = new List<int>();
        public List<int> CartesRetenues = new List<int>();
        public List<int> Offre = new List<int>();
        public int CarteActive = -1;
        public int MoisDeCarte;
        public int MoisFlorissants;
        public bool DecretDisponible;
        public int DecretPris = -1;
        public int PopulationAuDernierBilan;
        public float Dette;
        public int MoisDeRavitaillement;
        public int MoisDeTreve;
        public float SanctionDePromesse;
        public int MoisDeSanction;
        public int PromessesTenues;
        public int PromessesTrahies;
        // Mémoire du mandat : sans elle, une partie rechargée oubliait ses crises, ses courbes et ses mois dans le rouge.
        public List<float> HistoPopulation = new List<float>(), HistoBonheur = new List<float>(), HistoArgent = new List<float>();
        public List<int> EvenementsSubis = new List<int>();
        public float BonheurLePlusBas = 100f, SommeDesEmbouteillages;
        public int MoisDeDecouvert, MoisComptes;
        public int LivraisonsRecues, MoisDArret;
        public int AuTravailAPied, AuTravailEnVoiture, Trajets, TrajetsBloques, Pointages, Retards;
        // Les habitants suivis et leurs demandes : rechargés, ils gardent leur nom, leur histoire et leur emploi.
        public List<EtatHabitant> Habitants = new List<EtatHabitant>();
        public int ProchainNumero = 1;
        public int Arrivees, Departs, Demenagements, Embauches, EmploisPerdus, Echanges, Evictions;
        public List<EtatDemande2> Demandes = new List<EtatDemande2>();
    }

    /// <summary>Un habitant suivi, tel que la sauvegarde le retient (logement et emploi repérés par leur case).</summary>
    [Serializable]
    public class EtatHabitant
    {
        public string Nom, Histoire;
        public int Classe, Numero, Arrivee, Demenagements, EmploisPerdus, Greves, Evenements;
        public int LogementX = -1, LogementY = -1, EmploiX = -1, EmploiY = -1;
    }

    /// <summary>Une demande d'habitant dans la sauvegarde ; Qui est le rang de l'habitant dans la liste, ou -1.</summary>
    [Serializable]
    public class EtatDemande2
    {
        public int Qui = -1, Type, Echeance, Etat;
        public string Texte;
    }
}
