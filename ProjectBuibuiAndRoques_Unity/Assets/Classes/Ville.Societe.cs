using System;
using System.Collections.Generic;

namespace ProjectRoquesAndBuiBui
{
    public enum TypeDemande { Emploi, Voisinage, Trajet, Commerce, Culture }
    public enum EtatDemande { EnCours, Tenue, Manquee, Abandonnee }

    /// <summary>Ce qu'un habitant du registre demande à la mairie : facultatif, daté, récompensé.</summary>
    public class Demande
    {
        public Habitant Qui;
        public TypeDemande Type;
        public string Texte;
        /// <summary>Mois auquel elle tombe si rien n'a été fait.</summary>
        public int Echeance;
        public EtatDemande Etat;
    }

    /// <summary>
    /// Ce qui se joue entre les classes sociales et le rythme de la journée :
    /// - ponctualité : un employeur dont le personnel arrive en retard produit et rapporte moins ce jour-là ;
    /// - embourgeoisement : un quartier ouvrier très agréable finit par passer à la classe aisée ;
    /// - grève : restée sans réponse, elle déborde ; la mairie peut négocier ;
    /// - demandes : de temps en temps, un habitant du registre demande quelque chose de précis.
    /// </summary>
    public partial class Ville
    {
        #region Ponctualité et productivité

        /// <summary>
        /// Productivité d'un employeur aujourd'hui, entre <see cref="Equilibrage.ProductiviteMin"/> et 1 : elle suit la
        /// part de son personnel arrivée à l'heure ce matin. Elle pèse sur sa production, ses impôts et ses ventes.
        /// </summary>
        public float Productivite(Amenagement a)
        {
            float ponctualite = Math.Max(0f, Math.Min(1f, a.Ponctualite));
            return Equilibrage.ProductiviteMin + (1f - Equilibrage.ProductiviteMin) * ponctualite;
        }

        /// <summary>La circulation rend son verdict du matin : la part du personnel arrivée à l'heure.</summary>
        public void NoterLaPonctualite(Amenagement a, float aLHeure, int enRetard, int suivis)
        {
            float avant = a.Ponctualite;
            a.Ponctualite = Math.Max(0f, Math.Min(1f, aLHeure));
            if (a.Ponctualite < 0.75f && avant >= 0.75f)
                Annoncer("« " + a.Nom.Trim() + " » : " + enRetard + " des " + suivis + " personnes suivies sont arrivées en retard ce matin, prises dans les bouchons. Sa production et ses recettes baissent de "
                    + Math.Round((1f - Productivite(a)) * 100f) + " % pour la journée.");
        }

        /// <summary>Employeurs dont la productivité est entamée aujourd'hui par les retards.</summary>
        public int EmployeursEnRetard
        {
            get
            {
                int n = 0;
                foreach (Amenagement a in amenagements) if (!(a is Route) && a.Ponctualite < 0.75f) n++;
                return n;
            }
        }

        #endregion

        #region Embourgeoisement

        int prochainEmbourgeoisement;

        /// <summary>Bonheur ressenti dans un logement : celui de sa classe, corrigé par l'agrément de son voisinage.</summary>
        public float BonheurDuLogement(Logement l)
        {
            float b = l.Classe == ClasseSocial.aisee ? bonheurAisee : l.Classe == ClasseSocial.moyenne ? bonheurMoyenne : bonheurOuvriere;
            return Math.Max(0f, Math.Min(100f, b + l.Agrement * 0.3f));
        }

        /// <summary>
        /// Un logement ouvrier dont le voisinage devient très recherché attire la classe aisée : au bout d'un an,
        /// l'immeuble change de mains. Il loge moins de monde, d'une autre classe, et ses habitants ouvriers doivent
        /// trouver une place ailleurs, plus loin. Abîmer le voisinage ou construire d'autres logements ouvriers
        /// à côté ne l'empêche pas : seul un agrément retombé sous le seuil arrête le compteur.
        /// </summary>
        void CalculGentrification()
        {
            if (!options.Societe) return;
            Logement mur = null;
            foreach (Amenagement a in amenagements)
            {
                Logement l = a as Logement;
                if (l == null || l.Gentrifie || l.Classe != ClasseSocial.ouvriere) continue;
                if (l.EstConnecte && l.Agrement >= Equilibrage.AgrementQuiAttire) l.Embourgeoisement++;
                else if (l.Embourgeoisement > 0) l.Embourgeoisement--;
                if (l.Embourgeoisement >= Equilibrage.MoisPourEmbourgeoiser && (mur == null || l.Agrement > mur.Agrement)) mur = l;
            }
            if (mur == null || numeroTour < prochainEmbourgeoisement) return;
            int avant = mur.CapaciteMax;
            ChangerDeMains(mur);
            prochainEmbourgeoisement = numeroTour + Equilibrage.MoisEntreDeuxEmbourgeoisements;
            Embourgeoisements++;
            CalculLogements();
            Annoncer("« " + mur.Nom.Trim() + " » s'est embourgeoisé : le quartier est devenu trop recherché (agrément " + Math.Round(mur.Agrement)
                + "). Ses " + avant + " places ouvrières deviennent " + mur.CapaciteMax + " places aisées ; ses habitants ouvriers doivent se reloger plus loin.");
        }

        /// <summary>Fait passer un logement ouvrier à la classe aisée (aussi utilisé en relisant une sauvegarde).</summary>
        public static void ChangerDeMains(Logement l)
        {
            if (l.Gentrifie) return;
            l.Gentrifie = true;
            l.Classe = ClasseSocial.aisee;
            l.CapaciteMax = Math.Max(10, (int)Math.Round(l.CapaciteMax * Equilibrage.PlacesApresEmbourgeoisement));
            l.MinOccupation = l.CapaciteMax / 4;
        }

        /// <summary>Immeubles passés à la classe aisée depuis le début.</summary>
        public int Embourgeoisements { get; private set; }

        /// <summary>Le logement ouvrier le plus près de changer de mains (au moins à mi-chemin), ou null.</summary>
        public Logement LogementQuiSEmbourgeoise
        {
            get
            {
                Logement choisi = null;
                foreach (Amenagement a in amenagements)
                {
                    Logement l = a as Logement;
                    if (l == null || l.Gentrifie || l.Embourgeoisement < Equilibrage.MoisPourEmbourgeoiser / 2) continue;
                    if (choisi == null || l.Embourgeoisement > choisi.Embourgeoisement) choisi = l;
                }
                return choisi;
            }
        }

        #endregion

        #region Grève

        /// <summary>Vrai quand la grève, restée sans réponse, déborde sur la chaussée.</summary>
        public bool GreveDeborde
        {
            get
            {
                return options.Societe && evenement != null && evenement.Type == TypeEvenement.Greve
                    && evenement.ToursRestants <= Equilibrage.DureeGreveSansReponse - Equilibrage.MoisAvantQueLaGreveDeborde;
            }
        }

        public bool GreveEnCours { get { return evenement != null && evenement.Type == TypeEvenement.Greve; } }

        public float CoutDeNegociation
        {
            get { return (float)Math.Round(Math.Max(Equilibrage.CoutNegociationMin, population * Equilibrage.CoutNegociationParHabitant)); }
        }

        /// <summary>La mairie négocie : la grève s'arrête tout de suite, contre une enveloppe proportionnelle à la ville.</summary>
        public bool NegocierLaGreve()
        {
            if (!GreveEnCours || argent < CoutDeNegociation) return false;
            float cout = CoutDeNegociation;
            argent -= cout;
            evenement = null;
            prochainEvenement = numeroTour + 9 + Hasard(numeroTour, 8);
            Annoncer("Accord trouvé : la grève est levée contre " + Texte.Nombre(cout) + ". Les piquets rentrent, les entreprises paient de nouveau.");
            return true;
        }

        #endregion

        #region Demandes d'habitants

        readonly List<Demande> demandes = new List<Demande>();
        int moisDeBonheurOffert;
        ClasseSocial classeRemerciee;

        public List<Demande> Demandes { get { return demandes; } }

        public Demande DemandeEnCours
        {
            get { return demandes.Count > 0 && demandes[demandes.Count - 1].Etat == EtatDemande.EnCours ? demandes[demandes.Count - 1] : null; }
        }

        public int DemandesTenues
        {
            get
            {
                int n = 0;
                foreach (Demande d in demandes) if (d.Etat == EtatDemande.Tenue) n++;
                return n;
            }
        }

        float BonheurDesDemandes(ClasseSocial classe)
        {
            return moisDeBonheurOffert > 0 && classeRemerciee == classe ? Equilibrage.BonheurParDemandeTenue : 0f;
        }

        static string NomDeClasse(ClasseSocial classe)
        {
            return classe == ClasseSocial.aisee ? "aisée" : classe == ClasseSocial.moyenne ? "moyenne" : "ouvrière";
        }

        /// <summary>Trois demandes par mandat, au quart, à la moitié et aux trois quarts ; une seule à la fois.</summary>
        void GererDemandes()
        {
            if (moisDeBonheurOffert > 0) moisDeBonheurOffert--;
            if (!options.Societe) return;
            Demande d = DemandeEnCours;
            if (d != null) VerifierLaDemande(d);
            if (DureeDuTrimestre > 0)
            {
                // Mandat à trimestres : les demandes tombent entre les bilans (mois 20, 50 et 85 sur 120),
                // pour ne pas se mêler au tirage des cartes. Si personne n'a rien à demander, on réessaie cinq mois.
                int n = options.NombreDeTours;
                int[] prevus = { n * 20 / 120, n * 50 / 120, n * 85 / 120 };
                int rang = 0;
                while (rang < 3 && numeroTour >= prevus[rang]) rang++;
                if (rang > demandesLancees)
                {
                    if (numeroTour - prevus[rang - 1] > 5) demandesLancees = rang;
                    else if (DemandeEnCours == null && population >= 50 && ProposerUneDemande() != null) demandesLancees = rang;
                }
                return;
            }
            int quart = options.NombreDeTours / 4;
            if (DemandeEnCours == null && quart > 0 && numeroTour % quart == 0 && numeroTour < options.NombreDeTours - 3 && population >= 50)
                ProposerUneDemande();
        }

        int demandesLancees;

        bool ACote<T>(Amenagement logement, int rayon) where T : Amenagement
        {
            foreach (Amenagement a in amenagements)
                if (a is T && a.EstConnecte && Distance(logement.PosX, logement.PosY, logement.Taille, a) <= rayon) return true;
            return false;
        }

        const int RayonCommerce = 8, RayonCulture = 12, TrajetSupportable = 40;
        const float VoisinagePenible = -15f;

        bool Concerne(Habitant h, TypeDemande type)
        {
            if (h.Logement == null) return false;
            switch (type)
            {
                case TypeDemande.Emploi: return h.Emploi == null;
                case TypeDemande.Voisinage: return AgrementEn(h.Logement.PosX, h.Logement.PosY, h.Logement.Taille, h.Logement) < VoisinagePenible;
                case TypeDemande.Trajet: return h.Emploi != null && Distance(h.Logement.PosX, h.Logement.PosY, h.Logement.Taille, h.Emploi) > TrajetSupportable;
                case TypeDemande.Commerce: return !ACote<Commercant>(h.Logement, RayonCommerce);
                default: return !ACote<ProjectRoquesAndBuiBui.Culture>(h.Logement, RayonCulture);
            }
        }

        bool Satisfaite(Demande d)
        {
            Habitant h = d.Qui;
            switch (d.Type)
            {
                case TypeDemande.Emploi: return h.Emploi != null;
                case TypeDemande.Voisinage: return AgrementEn(h.Logement.PosX, h.Logement.PosY, h.Logement.Taille, h.Logement) >= 0f;
                case TypeDemande.Trajet: return h.Emploi != null && Distance(h.Logement.PosX, h.Logement.PosY, h.Logement.Taille, h.Emploi) <= TrajetSupportable;
                case TypeDemande.Commerce: return ACote<Commercant>(h.Logement, RayonCommerce);
                default: return ACote<ProjectRoquesAndBuiBui.Culture>(h.Logement, RayonCulture);
            }
        }

        /// <summary>
        /// Un habitant du registre, pris parmi ceux que le problème touche vraiment, adresse une demande à la mairie.
        /// Le type tourne d'une demande à l'autre ; rend null si personne n'a rien à demander.
        /// </summary>
        public Demande ProposerUneDemande(TypeDemande? impose = null)
        {
            if (DemandeEnCours != null) return null;
            Registre.MettreAJour(this);
            List<Habitant> concernes = new List<Habitant>();
            for (int essai = 0; essai < 5; essai++)
            {
                if (impose != null && essai > 0) break;
                TypeDemande type = impose ?? (TypeDemande)((demandes.Count + essai) % 5);
                concernes.Clear();
                foreach (Habitant h in Registre.Habitants) if (Concerne(h, type)) concernes.Add(h);
                if (concernes.Count == 0) continue;
                Habitant qui = concernes[Hasard(numeroTour + 3 * essai, concernes.Count)];
                string chezLui = "« " + qui.Logement.Nom.Trim() + " »";
                Demande d = new Demande { Qui = qui, Type = type, Etat = EtatDemande.EnCours };
                int duree = options.NombreDeTours > 0 ? Math.Min(Equilibrage.MoisPourUneDemande, Math.Max(3, options.NombreDeTours / 4 - 1)) : Equilibrage.MoisPourUneDemande;
                d.Echeance = numeroTour + duree;
                switch (type)
                {
                    case TypeDemande.Emploi:
                        d.Texte = qui.Nom + ", sans emploi, cherche du travail près de " + chezLui + " : un employeur de la classe " + NomDeClasse(qui.Classe) + " à proximité l'embaucherait.";
                        break;
                    case TypeDemande.Voisinage:
                        d.Texte = qui.Nom + " n'en peut plus du voisinage de " + chezLui + " (agrément " + Math.Round(AgrementEn(qui.Logement.PosX, qui.Logement.PosY, qui.Logement.Taille, qui.Logement))
                            + ") : éloignez la nuisance ou posez un parc pour repasser au-dessus de 0.";
                        break;
                    case TypeDemande.Trajet:
                        d.Texte = qui.Nom + " fait " + Distance(qui.Logement.PosX, qui.Logement.PosY, qui.Logement.Taille, qui.Emploi) + " cases pour aller à « " + qui.Emploi.Nom.Trim()
                            + " » : ramenez son trajet à " + TrajetSupportable + " cases (employeur plus proche, logement déplacé).";
                        break;
                    case TypeDemande.Commerce:
                        d.Texte = qui.Nom + " voudrait un commerce à moins de " + RayonCommerce + " cases de " + chezLui + ".";
                        break;
                    default:
                        d.Texte = qui.Nom + " voudrait un lieu de culture à moins de " + RayonCulture + " cases de " + chezLui + ".";
                        break;
                }
                demandes.Add(d);
                Annoncer("Demande d'un habitant — " + d.Texte + " Rien d'obligatoire : " + duree + " mois pour y répondre, +" + Equilibrage.PointsParDemande
                    + " points et un peu de bonheur pour la classe " + NomDeClasse(qui.Classe) + " si c'est fait.");
                return d;
            }
            return null;
        }

        void VerifierLaDemande(Demande d)
        {
            Registre.MettreAJour(this);
            if (!Registre.Habitants.Contains(d.Qui) || d.Qui.Logement == null)
            {
                d.Etat = EtatDemande.Abandonnee;
                Annoncer(d.Qui.Nom + " a quitté la ville : sa demande tombe.");
                return;
            }
            if (Satisfaite(d))
            {
                d.Etat = EtatDemande.Tenue;
                classeRemerciee = d.Qui.Classe;
                moisDeBonheurOffert = Equilibrage.MoisDeBonheurParDemande;
                Annoncer("Demande tenue : " + d.Qui.Nom + " vous remercie. +" + Equilibrage.PointsParDemande + " points au score et +" + Equilibrage.BonheurParDemandeTenue
                    + " de bonheur pour la classe " + NomDeClasse(d.Qui.Classe) + " pendant " + Equilibrage.MoisDeBonheurParDemande + " mois.");
            }
            else if (numeroTour >= d.Echeance)
            {
                d.Etat = EtatDemande.Manquee;
                Annoncer("La demande de " + d.Qui.Nom + " est restée sans réponse. Aucune sanction : elle était facultative.");
            }
        }

        #endregion
    }
}
