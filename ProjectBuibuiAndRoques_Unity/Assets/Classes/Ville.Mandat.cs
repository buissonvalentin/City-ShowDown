using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace ProjectRoquesAndBuiBui
{
    public enum TypePrix
    {
        VillePietonne, ZeroBouchon, HarmonieSociale, PleinEmploi, AirPur, VilleCultivee, BonGestionnaire, VilleAccueillante,
        SangFroid, LogementPourTous, ALEcoute, Ponctualite, VilleFluide, Autonomie, Batisseur
    }

    /// <summary>
    /// Un Prix du Jury d'urbanisme : un critère jugé sur la ville telle qu'elle est à la fin du mandat. Trois sont
    /// tirés au sort par partie ; deux sont connus dès le début, le troisième reste secret jusqu'au bilan.
    /// </summary>
    public class Prix
    {
        public TypePrix Type;
        public string Nom;
        public string Critere;
        public int Points;
        /// <summary>Vrai pour le prix que le joueur ne découvre qu'à la fin.</summary>
        public bool Secret;
        /// <summary>Verdict du jury, rendu à la clôture du mandat.</summary>
        public bool Obtenu;
        /// <summary>Ce que le jury a mesuré (« 71 % des trajets vers le travail à pied »).</summary>
        public string Mesure;
    }

    /// <summary>
    /// Ce que les rues ont vu depuis le début de la partie : c'est l'affichage (passants, voitures) qui le compte,
    /// la simulation n'en sait rien. Sans affichage, tout reste à zéro et les prix qui en dépendent ne sont pas décernés.
    /// </summary>
    public class FaitsDesRues
    {
        /// <summary>Trajets du matin vers le travail, à pied et en voiture.</summary>
        public int AuTravailAPied, AuTravailEnVoiture;
        /// <summary>Tous les trajets commencés, et ceux qui n'ont pas pu aller au bout (personne déposée sans trajet visible).</summary>
        public int Trajets, TrajetsBloques;
        /// <summary>Personnes attendues aux pointages du matin, et celles qui étaient en retard.</summary>
        public int Pointages, Retards;

        public int PartAPied
        {
            get { int t = AuTravailAPied + AuTravailEnVoiture; return t > 0 ? (int)Math.Round(100.0 * AuTravailAPied / t) : 0; }
        }

        /// <summary>Part des trajets allés au bout sans blocage, en pourcentage (100 s'il n'y a eu aucun trajet).</summary>
        public int Fluidite
        {
            get { return Trajets > 0 ? (int)Math.Floor(100.0 * Math.Max(0, Trajets - TrajetsBloques) / Trajets) : 100; }
        }
    }

    /// <summary>La première page du journal, à la fin du mandat : rien que des faits de la partie.</summary>
    public class Gazette
    {
        public string Date;
        public string Manchette;
        public string Chapeau;
        public List<string> Breves = new List<string>();
        /// <summary>Le parcours d'un habitant suivi depuis son arrivée.</summary>
        public string TitreDuPortrait, Portrait;
        /// <summary>« Fluidité du réseau » : part des trajets sans blocage.</summary>
        public int Fluidite;
        /// <summary>Aucun trajet bloqué de toute la partie : tampon « Circulation exemplaire ».</summary>
        public bool CirculationExemplaire;
    }

    /// <summary>
    /// La trace d'une partie, mois par mois, gardée dans un petit fichier par mode et par graine : rejouer la même
    /// graine superpose ces courbes à celles de la nouvelle tentative.
    /// </summary>
    public class Fantome
    {
        public int Score;
        public List<float> Population = new List<float>(), Bonheur = new List<float>(), Argent = new List<float>();

        public static string Chemin(string dossier, ModeDeJeu mode, int graine)
        {
            return Path.Combine(dossier, "fantome-" + mode + "-" + graine.ToString(CultureInfo.InvariantCulture) + ".txt");
        }

        public void Sauver(string chemin)
        {
            string dossier = Path.GetDirectoryName(chemin);
            if (!string.IsNullOrEmpty(dossier)) Directory.CreateDirectory(dossier);
            File.WriteAllLines(chemin, new[]
            {
                "score=" + Score.ToString(CultureInfo.InvariantCulture),
                "population=" + Ecrire(Population),
                "bonheur=" + Ecrire(Bonheur),
                "argent=" + Ecrire(Argent),
            });
        }

        /// <summary>La trace enregistrée, ou null s'il n'y en a pas (ou si le fichier est illisible).</summary>
        public static Fantome Charger(string chemin)
        {
            if (string.IsNullOrEmpty(chemin) || !File.Exists(chemin)) return null;
            Fantome f = new Fantome();
            try
            {
                foreach (string ligne in File.ReadAllLines(chemin))
                {
                    int egal = ligne.IndexOf('=');
                    if (egal < 0) continue;
                    string cle = ligne.Substring(0, egal), valeur = ligne.Substring(egal + 1);
                    if (cle == "score") int.TryParse(valeur, NumberStyles.Integer, CultureInfo.InvariantCulture, out f.Score);
                    else if (cle == "population") Lire(valeur, f.Population);
                    else if (cle == "bonheur") Lire(valeur, f.Bonheur);
                    else if (cle == "argent") Lire(valeur, f.Argent);
                }
            }
            catch (IOException)
            {
                return null;
            }
            return f.Population.Count > 0 ? f : null;
        }

        static string Ecrire(List<float> valeurs)
        {
            string[] morceaux = new string[valeurs.Count];
            for (int i = 0; i < valeurs.Count; i++) morceaux[i] = Math.Round(valeurs[i], 1).ToString(CultureInfo.InvariantCulture);
            return string.Join(";", morceaux);
        }

        static void Lire(string texte, List<float> valeurs)
        {
            foreach (string morceau in texte.Split(';'))
            {
                float v;
                if (float.TryParse(morceau, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) valeurs.Add(v);
            }
        }
    }

    public partial class Ville
    {
        /// <summary>Ce que l'affichage a compté dans les rues (voir <see cref="FaitsDesRues"/>).</summary>
        public readonly FaitsDesRues Rues = new FaitsDesRues();

        readonly List<float> histoPopulation = new List<float>(), histoBonheur = new List<float>(), histoArgent = new List<float>();
        readonly List<TypeEvenement> evenementsSubis = new List<TypeEvenement>();
        float bonheurLePlusBas = 100f, sommeDesEmbouteillages;
        int moisDeDecouvert, moisComptes;
        List<Prix> prixDuJury;

        /// <summary>Population, bonheur et caisse à la fin de chaque mois joué.</summary>
        public List<float> HistoriquePopulation { get { return histoPopulation; } }
        public List<float> HistoriqueBonheur { get { return histoBonheur; } }
        public List<float> HistoriqueArgent { get { return histoArgent; } }
        /// <summary>Événements déclenchés depuis le début, dans l'ordre.</summary>
        public List<TypeEvenement> EvenementsSubis { get { return evenementsSubis; } }
        /// <summary>Vrai une fois le mandat clos : le jury a rendu son verdict, le score compte ses prix.</summary>
        public bool MandatClos { get; private set; }

        /// <summary>Appelé à la fin de chaque mois.</summary>
        void TenirLHistorique()
        {
            histoPopulation.Add(population);
            histoBonheur.Add(bonheur);
            histoArgent.Add(argent);
            moisComptes++;
            sommeDesEmbouteillages += embouteillage;
            if (argent < 0f) moisDeDecouvert++;
            // Les premiers mois, la ville est vide : son bonheur ne dit rien.
            if (numeroTour >= 12 && population > 0) bonheurLePlusBas = Math.Min(bonheurLePlusBas, bonheur);
        }

        /// <summary>La mémoire du mandat part dans la sauvegarde : courbes, crises, mois dans le rouge, faits des rues.</summary>
        void CapturerLHistorique(EtatMandat e)
        {
            e.HistoPopulation.AddRange(histoPopulation);
            e.HistoBonheur.AddRange(histoBonheur);
            e.HistoArgent.AddRange(histoArgent);
            foreach (TypeEvenement t in evenementsSubis) e.EvenementsSubis.Add((int)t);
            e.BonheurLePlusBas = bonheurLePlusBas;
            e.SommeDesEmbouteillages = sommeDesEmbouteillages;
            e.MoisDeDecouvert = moisDeDecouvert;
            e.MoisComptes = moisComptes;
            e.LivraisonsRecues = LivraisonsRecues;
            e.MoisDArret = MoisDArret;
            e.AuTravailAPied = Rues.AuTravailAPied; e.AuTravailEnVoiture = Rues.AuTravailEnVoiture;
            e.Trajets = Rues.Trajets; e.TrajetsBloques = Rues.TrajetsBloques;
            e.Pointages = Rues.Pointages; e.Retards = Rues.Retards;
            Registre.Capturer(e);
            foreach (Demande d in demandes)
                e.Demandes.Add(new EtatDemande2 { Qui = d.Qui != null ? Registre.Habitants.IndexOf(d.Qui) : -1, Type = (int)d.Type, Echeance = d.Echeance, Etat = (int)d.Etat, Texte = d.Texte });
        }

        void RestaurerLHistorique(EtatMandat e)
        {
            // Une sauvegarde d'avant cette mémoire n'a rien retenu : on garde alors les valeurs de départ.
            if (e.MoisComptes == 0 && e.HistoPopulation.Count == 0 && e.EvenementsSubis.Count == 0 && e.Habitants.Count == 0) return;
            histoPopulation.Clear(); histoPopulation.AddRange(e.HistoPopulation);
            histoBonheur.Clear(); histoBonheur.AddRange(e.HistoBonheur);
            histoArgent.Clear(); histoArgent.AddRange(e.HistoArgent);
            evenementsSubis.Clear();
            foreach (int t in e.EvenementsSubis) evenementsSubis.Add((TypeEvenement)t);
            bonheurLePlusBas = e.BonheurLePlusBas;
            sommeDesEmbouteillages = e.SommeDesEmbouteillages;
            moisDeDecouvert = e.MoisDeDecouvert;
            moisComptes = e.MoisComptes;
            LivraisonsRecues = e.LivraisonsRecues;
            MoisDArret = e.MoisDArret;
            Rues.AuTravailAPied = e.AuTravailAPied; Rues.AuTravailEnVoiture = e.AuTravailEnVoiture;
            Rues.Trajets = e.Trajets; Rues.TrajetsBloques = e.TrajetsBloques;
            Rues.Pointages = e.Pointages; Rues.Retards = e.Retards;
            Registre.Restaurer(e, this);
            demandes.Clear();
            foreach (EtatDemande2 d in e.Demandes)
                demandes.Add(new Demande { Qui = d.Qui >= 0 && d.Qui < Registre.Habitants.Count ? Registre.Habitants[d.Qui] : null, Type = (TypeDemande)d.Type, Echeance = d.Echeance, Etat = (EtatDemande)d.Etat, Texte = d.Texte });
        }

        /// <summary>Appelé quand un événement commence : la gazette et le registre s'en souviennent.</summary>
        void NoterLEvenement(TypeEvenement type)
        {
            evenementsSubis.Add(type);
            foreach (Habitant h in Registre.Habitants)
            {
                h.Evenements++;
                if (type == TypeEvenement.Greve) h.Greves++;
            }
        }

        static List<Prix> TousLesPrix()
        {
            return new List<Prix>
            {
                new Prix { Type = TypePrix.VillePietonne, Nom = "Prix de la Ville Piétonne", Critere = "Plus de 65 % des trajets vers le travail se font à pied", Points = 450 },
                new Prix { Type = TypePrix.ZeroBouchon, Nom = "Prix Zéro Bouchon", Critere = "Aucun bâtiment à l'arrêt faute de camion, de tout le mandat", Points = 400 },
                new Prix { Type = TypePrix.HarmonieSociale, Nom = "Prix de l'Harmonie Sociale", Critere = "Moins de 5 points d'écart de bonheur entre ouvriers et aisés", Points = 450 },
                new Prix { Type = TypePrix.PleinEmploi, Nom = "Prix du Plein Emploi", Critere = "Moins de 3 % de chômage", Points = 400 },
                new Prix { Type = TypePrix.AirPur, Nom = "Prix de l'Air Pur", Critere = "Pollution sous 10", Points = 400 },
                new Prix { Type = TypePrix.VilleCultivee, Nom = "Prix de la Ville Cultivée", Critere = "Culture à 85 % ou plus", Points = 400 },
                new Prix { Type = TypePrix.BonGestionnaire, Nom = "Prix du Bon Gestionnaire", Critere = "Jamais de caisse dans le rouge, et un revenu positif à la fin", Points = 350 },
                new Prix { Type = TypePrix.VilleAccueillante, Nom = "Prix de la Ville Accueillante", Critere = "Finir à son record de population (à 3 % près)", Points = 350 },
                new Prix { Type = TypePrix.SangFroid, Nom = "Prix du Sang-Froid", Critere = "Deux crises traversées sans que le bonheur passe sous 55 %", Points = 450 },
                new Prix { Type = TypePrix.LogementPourTous, Nom = "Prix du Logement pour Tous", Critere = "Aucun ouvrier chassé par l'embourgeoisement", Points = 400 },
                new Prix { Type = TypePrix.ALEcoute, Nom = "Prix de l'Écoute", Critere = "Deux demandes d'habitants tenues", Points = 450 },
                new Prix { Type = TypePrix.Ponctualite, Nom = "Prix de la Ponctualité", Critere = "Moins de 5 % de retards aux pointages du matin", Points = 450 },
                new Prix { Type = TypePrix.VilleFluide, Nom = "Prix de la Ville Fluide", Critere = "Moins de 3 % du trafic pris dans les bouchons, en moyenne sur le mandat", Points = 400 },
                new Prix { Type = TypePrix.Autonomie, Nom = "Prix de l'Autonomie", Critere = "Eau, électricité et nourriture couvertes à la fin", Points = 350 },
                new Prix { Type = TypePrix.Batisseur, Nom = "Prix du Bâtisseur", Critere = "Cinq défis remportés", Points = 500 },
            };
        }

        /// <summary>
        /// Les trois prix de cette partie, tirés d'après la graine (une même graine redonne les mêmes) : les deux
        /// premiers sont affichés dès le début, le troisième est secret. Liste vide si l'option est éteinte.
        /// </summary>
        public List<Prix> PrixDuJury
        {
            get
            {
                if (prixDuJury != null) return prixDuJury;
                prixDuJury = new List<Prix>();
                if (!options.Jury) return prixDuJury;
                List<Prix> tous = TousLesPrix();
                for (int k = 0; k < 3; k++)
                {
                    int i = Hasard(9001 + k, tous.Count);
                    prixDuJury.Add(tous[i]);
                    tous.RemoveAt(i);
                }
                prixDuJury[2].Secret = true;
                return prixDuJury;
            }
        }

        /// <summary>Impose les prix de la partie (tests, captures).</summary>
        public void ImposerLesPrix(params TypePrix[] types)
        {
            prixDuJury = new List<Prix>();
            foreach (TypePrix type in types) prixDuJury.Add(TousLesPrix().Find(p => p.Type == type));
            if (prixDuJury.Count > 0) prixDuJury[prixDuJury.Count - 1].Secret = prixDuJury.Count >= 3;
        }

        const int PopulationPourEtreJugee = 500;

        /// <summary>Le critère du prix est-il rempli en ce moment ? « mesure » dit ce que le jury regarde.</summary>
        public bool Merite(Prix p, out string mesure)
        {
            bool assezGrande = population >= PopulationPourEtreJugee;
            string tropPetite = assezGrande ? "" : " (il faut au moins " + PopulationPourEtreJugee + " habitants)";
            switch (p.Type)
            {
                case TypePrix.VillePietonne:
                {
                    int trajets = Rues.AuTravailAPied + Rues.AuTravailEnVoiture;
                    mesure = trajets > 0 ? Rues.PartAPied + " % des " + trajets + " trajets vers le travail à pied" : "aucun trajet vers le travail observé";
                    return trajets >= 20 && Rues.PartAPied > 65;
                }
                case TypePrix.ZeroBouchon:
                    mesure = LivraisonsRecues + " livraisons, " + MoisDArret + " mois d'arrêt faute de camion";
                    return LivraisonsRecues > 0 && MoisDArret == 0;
                case TypePrix.HarmonieSociale:
                {
                    float ecart = Math.Abs(bonheurOuvriere - bonheurAisee);
                    mesure = populationOuvriere > 0 && populationAisee > 0 ? "ouvriers " + Texte.Pourcent(bonheurOuvriere) + ", aisés " + Texte.Pourcent(bonheurAisee) : "il faut des ouvriers et des aisés";
                    return populationOuvriere > 0 && populationAisee > 0 && ecart < 5f;
                }
                case TypePrix.PleinEmploi:
                    mesure = (population > 0 ? Math.Round(100.0 * personneChomage / population, 1) : 0) + " % de chômage" + tropPetite;
                    return assezGrande && personneChomage * 100 < population * 3;
                case TypePrix.AirPur:
                    mesure = "pollution " + Texte.Nombre(pollution) + tropPetite;
                    return assezGrande && pollution < 10f;
                case TypePrix.VilleCultivee:
                    mesure = "culture " + Texte.Pourcent(culture) + tropPetite;
                    return assezGrande && culture >= 85f;
                case TypePrix.BonGestionnaire:
                    mesure = moisDeDecouvert + " mois dans le rouge, revenu " + Texte.NombreSigne(revenu);
                    return moisComptes > 0 && moisDeDecouvert == 0 && revenu > 0f;
                case TypePrix.VilleAccueillante:
                    mesure = Texte.Nombre(population) + " habitants pour un record de " + Texte.Nombre(populationMax) + tropPetite;
                    return assezGrande && population >= populationMax * 0.97f;
                case TypePrix.SangFroid:
                    mesure = evenementsSubis.Count + (evenementsSubis.Count > 1 ? " crises" : " crise") + ", bonheur au plus bas " + Texte.Pourcent(bonheurLePlusBas);
                    return evenementsSubis.Count >= 2 && bonheurLePlusBas >= 55f;
                case TypePrix.LogementPourTous:
                    mesure = Registre.Evictions + " ouvriers chassés, " + Texte.Nombre(populationOuvriere) + " ouvriers logés";
                    return populationOuvriere >= 200 && Registre.Evictions == 0;
                case TypePrix.ALEcoute:
                    mesure = DemandesTenues + (DemandesTenues > 1 ? " demandes tenues sur " : " demande tenue sur ") + Demandes.Count;
                    return DemandesTenues >= 2;
                case TypePrix.Ponctualite:
                    mesure = Rues.Pointages > 0 ? Rues.Retards + " retards sur " + Rues.Pointages + " pointages" + (Rues.Pointages < 50 ? " (50 au minimum)" : "") : "aucun pointage observé";
                    return Rues.Pointages >= 50 && Rues.Retards * 100 < Rues.Pointages * 5;
                case TypePrix.VilleFluide:
                {
                    float moyenne = moisComptes > 0 ? sommeDesEmbouteillages / moisComptes : 0f;
                    mesure = Math.Round(moyenne, 1) + " % du trafic dans les bouchons, en moyenne" + tropPetite;
                    return assezGrande && moyenne < 3f;
                }
                case TypePrix.Autonomie:
                    mesure = (eauProduite >= eauConsomme ? "eau couverte" : "eau insuffisante") + ", " + (energieProduite >= energieConsomme ? "électricité couverte" : "électricité insuffisante")
                        + ", " + (nourritureProduite >= nourritureConsomme ? "nourriture couverte" : "nourriture insuffisante") + tropPetite;
                    return assezGrande && eauProduite >= eauConsomme && energieProduite >= energieConsomme && nourritureProduite >= nourritureConsomme;
                case TypePrix.Batisseur:
                    mesure = NombreDefisRemportes + " défis remportés";
                    return NombreDefisRemportes >= 5;
                default:
                    mesure = "";
                    return false;
            }
        }

        /// <summary>
        /// Fin du mandat : le jury rend son verdict sur les trois prix, et le score les compte. Sans effet la
        /// deuxième fois.
        /// </summary>
        public void CloreLeMandat()
        {
            if (MandatClos) return;
            MandatClos = true;
            SolderLaDette();
            foreach (Prix p in PrixDuJury) p.Obtenu = Merite(p, out p.Mesure);
        }

        /// <summary>Points des prix décernés (0 tant que le mandat n'est pas clos).</summary>
        public int PointsDuJury
        {
            get
            {
                int total = 0;
                if (MandatClos) foreach (Prix p in PrixDuJury) if (p.Obtenu) total += p.Points;
                return total;
            }
        }

        public int PrixObtenus
        {
            get
            {
                int n = 0;
                if (MandatClos) foreach (Prix p in PrixDuJury) if (p.Obtenu) n++;
                return n;
            }
        }

        /// <summary>La trace de cette partie, à garder pour la prochaine tentative sur la même graine.</summary>
        public Fantome Trace(int score)
        {
            Fantome f = new Fantome { Score = score };
            f.Population.AddRange(histoPopulation);
            f.Bonheur.AddRange(histoBonheur);
            f.Argent.AddRange(histoArgent);
            return f;
        }

        static string NomDe(TypeEvenement type)
        {
            switch (type)
            {
                case TypeEvenement.Canicule: return "canicule";
                case TypeEvenement.Greve: return "grève générale";
                case TypeEvenement.Incendie: return "incendie";
                case TypeEvenement.VisiteOfficielle: return "visite officielle";
                case TypeEvenement.Festival: return "festival";
                default: return type.ToString().ToLowerInvariant();
            }
        }

        static string Pluriel(int n, string un, string plusieurs)
        {
            return n + " " + (n > 1 ? plusieurs : un);
        }

        /// <summary>L'habitant suivi dont la vie a été la plus mouvementée (à défaut, le plus ancien), ou null.</summary>
        public Habitant HabitantMarquant()
        {
            Habitant choisi = null;
            int meilleur = -1;
            foreach (Habitant h in Registre.Habitants)
            {
                int note = h.Demenagements * 3 + h.EmploisPerdus * 3 + h.Greves * 2 + h.Evenements + Math.Max(0, numeroTour - h.Arrivee) / 20;
                if (note > meilleur || (note == meilleur && choisi != null && h.Numero < choisi.Numero))
                {
                    meilleur = note;
                    choisi = h;
                }
            }
            return choisi;
        }

        /// <summary>Écrit la Une de fin de mandat à partir de ce qui s'est réellement passé.</summary>
        public Gazette RedigerLaGazette()
        {
            Gazette g = new Gazette();
            g.Date = "Édition du mois " + numeroTour + "  ·  fin de mandat";
            if (population <= 0) g.Manchette = "Une ville sans habitants";
            else if (bonheur >= 80f) g.Manchette = Texte.Nombre(population) + " habitants, et le sourire";
            else if (bonheur >= 60f) g.Manchette = "Le maire rend une ville de " + Texte.Nombre(population) + " habitants";
            else if (bonheur >= 45f) g.Manchette = "Mandat en demi-teinte pour " + Texte.Nombre(population) + " habitants";
            else g.Manchette = "Fin de mandat sous les huées";
            g.Chapeau = "Au terme de " + numeroTour + " mois, la ville compte " + Texte.Nombre(population) + " habitants" + (populationMax > population * 1.03f ? " (record : " + Texte.Nombre(populationMax) + ")" : "") + ", un bonheur de "
                + Texte.Pourcent(bonheur) + " et " + Texte.Nombre(argent) + " en caisse.";

            // Les crises traversées, regroupées par sorte.
            if (evenementsSubis.Count > 0)
            {
                Dictionary<TypeEvenement, int> parType = new Dictionary<TypeEvenement, int>();
                List<TypeEvenement> ordre = new List<TypeEvenement>();
                foreach (TypeEvenement e in evenementsSubis)
                {
                    if (!parType.ContainsKey(e)) { parType[e] = 0; ordre.Add(e); }
                    parType[e]++;
                }
                List<string> morceaux = new List<string>();
                foreach (TypeEvenement e in ordre) morceaux.Add(parType[e] > 1 ? parType[e] + " × " + NomDe(e) : NomDe(e));
                g.Breves.Add("<b>Les temps forts.</b> " + Pluriel(evenementsSubis.Count, "événement a", "événements ont") + " marqué le mandat : " + string.Join(", ", morceaux.ToArray())
                    + ". Le bonheur n'est jamais descendu sous " + Texte.Pourcent(Math.Min(bonheurLePlusBas, bonheur)) + ".");
            }
            else g.Breves.Add("<b>Un mandat sans histoire.</b> Ni canicule, ni grève, ni incendie : rien n'est venu troubler la ville.");

            if (bilans.Count > 0)
            {
                List<string> tampons = new List<string>();
                foreach (BilanDeTrimestre b in bilans) tampons.Add(b.Tampon == TamponDeTrimestre.Florissant ? "florissant" : "sous tension");
                List<string> cartes = new List<string>();
                foreach (TypeCarte c in cartesRetenues) cartes.Add("« " + Modele(c).Nom + " »");
                int trahies = 0;
                foreach (Promesse p in promesses) if (p.Etat == EtatPromesse.Trahie) trahies++;
                g.Breves.Add("<b>Le mandat, trimestre après trimestre.</b> " + string.Join(", puis ", tampons.ToArray()) + "."
                    + (cartes.Count > 0 ? " Cartes de l'UE retenues : " + string.Join(", ", cartes.ToArray()) + "." : " Aucune carte de l'UE retenue.")
                    + (PromessesTenues + trahies > 0 ? " " + Pluriel(PromessesTenues, "promesse tenue", "promesses tenues") + ", " + Pluriel(trahies, "trahie", "trahies") + "." : ""));
            }

            Registre r = Registre;
            g.Breves.Add("<b>Carnet de la ville.</b> " + Pluriel(r.Arrivees, "arrivée suivie", "arrivées suivies") + ", " + Pluriel(r.Demenagements, "déménagement", "déménagements") + ", "
                + Pluriel(r.Embauches, "embauche", "embauches") + ", " + Pluriel(r.EmploisPerdus, "emploi perdu", "emplois perdus")
                + (r.Evictions > 0 ? ", " + Pluriel(r.Evictions, "ouvrier chassé", "ouvriers chassés") + " par l'embourgeoisement" : "")
                + (Demandes.Count > 0 ? ". " + DemandesTenues + " des " + Pluriel(Demandes.Count, "demande d'habitant tenue", "demandes d'habitants tenues") : "") + ".");

            g.Breves.Add("<b>Commerce et industrie.</b> " + Pluriel(LivraisonsRecues, "camion est arrivé", "camions sont arrivés") + " à bon port"
                + (MoisDArret > 0 ? " ; des bâtiments ont passé " + Pluriel(MoisDArret, "mois", "mois") + " à l'arrêt faute de livraison." : " ; aucun bâtiment n'a manqué de livraison.")
                + " " + NombreDefisRemportes + " des " + Defis.Count + " défis sont remportés.");

            g.Fluidite = Rues.Fluidite;
            g.CirculationExemplaire = Rues.Trajets > 0 && Rues.TrajetsBloques == 0;

            Habitant h = HabitantMarquant();
            if (h != null)
            {
                g.TitreDuPortrait = h.Nom + ", " + (h.Classe == ClasseSocial.ouvriere ? "classe ouvrière" : h.Classe == ClasseSocial.aisee ? "classe aisée" : "classe moyenne");
                List<string> vie = new List<string>();
                if (h.Demenagements > 0) vie.Add(Pluriel(h.Demenagements, "déménagement", "déménagements"));
                if (h.Greves > 0) vie.Add(Pluriel(h.Greves, "grève", "grèves"));
                if (h.EmploisPerdus > 0) vie.Add(Pluriel(h.EmploisPerdus, "emploi perdu", "emplois perdus"));
                int autres = h.Evenements - h.Greves;
                if (autres > 0) vie.Add(Pluriel(autres, "autre événement", "autres événements"));
                g.Portrait = "En ville depuis le mois " + h.Arrivee + ", " + h.Nom + " a traversé "
                    + (vie.Count > 0 ? string.Join(", ", vie.ToArray()) : "le mandat sans encombre") + ". "
                    + (h.Emploi != null ? "Aujourd'hui à « " + h.Emploi.Nom.Trim() + " »" : "Aujourd'hui sans emploi")
                    + (h.Logement != null ? ", loge à « " + h.Logement.Nom.Trim() + " »." : ".")
                    + (string.IsNullOrEmpty(h.Histoire) ? "" : " Dernière nouvelle : " + h.Histoire + ".");
            }
            return g;
        }
    }
}
