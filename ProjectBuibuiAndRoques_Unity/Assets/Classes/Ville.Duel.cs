using System;
using System.Collections.Generic;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// Ce que le duel change dans une ville : elle résume son mois pour la région, et reçoit en retour ses échanges
    /// à la bourse, sa part des nouveaux arrivants et les jalons qu'elle a raflés. Sans verdict, rien ne change :
    /// une ville qui perd la liaison continue comme en solo.
    /// </summary>
    public partial class Ville
    {
        VerdictRegional verdictEnAttente;
        VerdictRegional dernierVerdict;
        readonly float[] importations = new float[3];
        float argentDeLaBourse;
        float partMigratoire = 1f;
        int numeroEnDuel = -1;
        int jalonsRemportes;
        bool importeEnDuel = true;
        float cumulDeLaBourse;

        /// <summary>Vrai dès que la ville joue un duel (elle a un numéro de joueur).</summary>
        public bool EnDuel { get { return numeroEnDuel >= 0; } }
        public int NumeroEnDuel { get { return numeroEnDuel; } }
        /// <summary>Le dernier verdict reçu de la région, pour l'affichage (null avant le premier).</summary>
        public VerdictRegional DernierVerdict { get { return dernierVerdict; } }
        public int JalonsRemportes { get { return jalonsRemportes; } }
        /// <summary>La ville achète à la bourse ce qui lui manque (réglable par le joueur).</summary>
        public bool ImporteEnDuel { get { return importeEnDuel; } set { importeEnDuel = value; } }
        /// <summary>Multiplicateur des arrivées ce mois-ci : la part que la ville arrache à ses rivales.</summary>
        public float PartMigratoire { get { return partMigratoire; } }
        /// <summary>Ce que la bourse a rapporté (ou coûté) depuis le début du mandat.</summary>
        public float CumulDeLaBourse { get { return cumulDeLaBourse; } }
        /// <summary>Recette nette de la bourse comptée dans le revenu de ce mois.</summary>
        public float ArgentDeLaBourse { get { return argentDeLaBourse; } }
        /// <summary>Quantité importée ce mois-ci pour une ressource.</summary>
        public float Importation(RessourceRegionale r) { return importations[(int)r]; }

        public void EntrerEnDuel(int numero)
        {
            numeroEnDuel = numero;
        }

        /// <summary>Ce qui attire les arrivants de la région : le bonheur, moins ce que l'impôt prend au-delà de 10 %.</summary>
        public float AttraitMigratoire
        {
            get
            {
                float impot = population > 0
                    ? (populationAisee * coefImpotAisee + populationMoyenne * coefImpotMoyenne + populationOuvriere * coefImpotOuvriere) / population
                    : (coefImpotAisee + coefImpotMoyenne + coefImpotOuvriere) / 3f;
                return Math.Max(Equilibrage.AttraitMin, bonheur - Equilibrage.AttraitPerduParPointDImpot * Math.Max(0f, impot - Equilibrage.ImpotSansEffetSurLAttrait));
            }
        }

        /// <summary>Les caps que la ville a franchis, un bit par <see cref="TypeJalon"/> : c'est la région qui dit qui est premier.</summary>
        public int JalonsFranchis
        {
            get
            {
                int n = options.NombreDeTours;
                int bits = 0;
                if (population >= Region.PopulationDuJalon(n)) bits |= 1 << (int)TypeJalon.Population;
                if (bonheur >= Equilibrage.BonheurDuJalon && population >= Region.PopulationPourLeBonheur(n)) bits |= 1 << (int)TypeJalon.Bonheur;
                if (AUneGare) bits |= 1 << (int)TypeJalon.Gare;
                if (AUnHopital) bits |= 1 << (int)TypeJalon.Hopital;
                if (NombreDefisRemportes >= 3) bits |= 1 << (int)TypeJalon.TroisDefis;
                if (revenu >= Equilibrage.ExcedentDuJalon) bits |= 1 << (int)TypeJalon.Excedent;
                return bits;
            }
        }

        /// <summary>Le résumé du mois, tel qu'il part vers la région.</summary>
        public ResumeMensuel Resumer(int joueur, string nom)
        {
            ResumeMensuel r = new ResumeMensuel
            {
                Joueur = joueur, Nom = Trame.Proteger(nom), Tour = numeroTour,
                PopulationAisee = populationAisee, PopulationMoyenne = populationMoyenne, PopulationOuvriere = populationOuvriere,
                Bonheur = bonheur, Score = CalculerScore().Total, Attrait = AttraitMigratoire, Jalons = JalonsFranchis,
                Tampon = DernierBilan != null ? (int)DernierBilan.Tampon : -1, Importe = importeEnDuel, Termine = MandatClos,
            };
            r.Solde[0] = eauProduite - eauConsomme;
            r.Solde[1] = energieProduite - energieConsomme;
            r.Solde[2] = nourritureProduite - nourritureConsomme;
            return r;
        }

        /// <summary>
        /// Reçoit le verdict de la région. Les échanges et la part migratoire comptent pour le prochain mois ;
        /// les jalons sont acquis tout de suite.
        /// </summary>
        public void RecevoirLeVerdict(VerdictRegional verdict)
        {
            if (verdict == null || numeroEnDuel < 0) return;
            List<Jalon> avant = dernierVerdict != null ? dernierVerdict.Jalons : null;
            verdictEnAttente = verdict;
            dernierVerdict = verdict;
            int n = options.NombreDeTours;
            jalonsRemportes = 0;
            for (int i = 0; i < verdict.Jalons.Count; i++)
            {
                Jalon j = verdict.Jalons[i];
                j.Nom = Region.NomDuJalon(j.Type, n);
                if (j.Detenteur == numeroEnDuel) jalonsRemportes++;
                bool nouveau = j.Detenteur >= 0 && (avant == null || i >= avant.Count || avant[i].Detenteur < 0);
                if (!nouveau) continue;
                if (j.Detenteur == numeroEnDuel) Annoncer("Jalon raflé — « " + j.Nom + " » : +" + Equilibrage.PointsParJalon + " points, et il est verrouillé pour vos rivaux.");
                else Annoncer("Jalon perdu — « " + j.Nom + " » revient à " + j.NomDuDetenteur + ".");
            }
        }

        /// <summary>Au début de chaque mois : le verdict en attente devient celui du mois, et ne sert qu'une fois.</summary>
        void AppliquerLaRegion()
        {
            for (int r = 0; r < 3; r++) importations[r] = 0f;
            argentDeLaBourse = 0f;
            partMigratoire = 1f;
            if (verdictEnAttente == null) return;
            PartRegionale part = verdictEnAttente.PartDe(numeroEnDuel);
            verdictEnAttente = null;
            if (part == null) return;
            for (int r = 0; r < 3; r++) importations[r] = part.Achete[r];
            argentDeLaBourse = part.Argent;
            cumulDeLaBourse += part.Argent;
            partMigratoire = Math.Max(Equilibrage.MigrationMin, Math.Min(Equilibrage.MigrationMax, part.Migration));
        }
    }
}
