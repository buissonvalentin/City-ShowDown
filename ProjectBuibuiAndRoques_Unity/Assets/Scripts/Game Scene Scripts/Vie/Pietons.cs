using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Posé sur le modèle d'un passant : relie ce que l'on voit dans la rue à l'habitant qu'il représente.</summary>
public class Passant : MonoBehaviour
{
    public Habitant habitant;
}

/// <summary>
/// Relevé fait pendant une partie d'essai automatique : ce que les habitants ont fait, et tout ce qui a paru
/// anormal (bloqué, hors de la rue, état incohérent...). Chaque anomalie est comptée sous un libellé.
/// </summary>
public class RapportEssai
{
    public readonly Dictionary<string, int> anomalies = new Dictionary<string, int>();
    public readonly Dictionary<string, string> exemples = new Dictionary<string, string>();
    /// <summary>Nombre d'entrées à pied par type de bâtiment.</summary>
    public readonly Dictionary<string, int> entrees = new Dictionary<string, int>();
    /// <summary>Plus grand attroupement vu pendant chaque type d'événement.</summary>
    public readonly Dictionary<string, int> foules = new Dictionary<string, int>();
    public readonly Dictionary<string, int> sorties = new Dictionary<string, int>();
    public int maxSuivis, maxVisibles, maxSurPlace, trajets, enVoiture, refusFauteDePlace;
    /// <summary>Vrai pendant la mesure de fluidité : les contrôles, qui n'existent pas en jeu normal, sont suspendus.</summary>
    public bool sansControle;
    /// <summary>Véhicules mis en circulation, par usage et par genre ; trajets d'habitants vus en voiture.</summary>
    public readonly Dictionary<string, int> vehicules = new Dictionary<string, int>();
    public int maxVoitures, trajetsEnVoiture, deblocages, maxGarees;
    /// <summary>Secondes de véhicule passées à rouler, à chevaucher un autre véhicule en mouvement, à chevaucher une voiture garée.</summary>
    public float secondesDeRoulage, secondesEmpilees, secondesDansUneGaree;
    public float secondesDeMarche, secondesDePietonDansUnVehicule;
    public int pietonsQuiOntAttendu, pietonsPasses;
    /// <summary>Phase 2 : pointages du matin (personnes suivies, retards, employeurs pénalisés) et sorties du soir.</summary>
    public int pointages, retards, employeursPenalises, matins, sortiesDuSoir, sortiesDuSoirEnVoiture, livraisonsDuSoir;
    /// <summary>Déplacements faits sans trajet visible, par cause : l'objectif est qu'il n'y en ait aucun.</summary>
    public readonly Dictionary<string, int> secours = new Dictionary<string, int>();
    /// <summary>Attentes commencées faute de pouvoir partir, par cause.</summary>
    public readonly Dictionary<string, int> attentes = new Dictionary<string, int>();
    /// <summary>Véhicules sans habitant à bord retirés avant d'arriver, par cause.</summary>
    public readonly Dictionary<string, int> vehiculesPerdus = new Dictionary<string, int>();

    /// <summary>Chaque piéton vu dans un véhicule (les soixante premiers), pour comprendre d'où ils viennent.</summary>
    public readonly List<string> traversees = new List<string>();

    public void Noter(string libelle, string exemple)
    {
        if (libelle.StartsWith("piéton qui traverse") && traversees.Count < 60) traversees.Add(exemple);
        int n;
        anomalies.TryGetValue(libelle, out n);
        anomalies[libelle] = n + 1;
        if (!exemples.ContainsKey(libelle)) exemples[libelle] = exemple;
    }

    public static void Compter(Dictionary<string, int> d, string cle)
    {
        int n;
        d.TryGetValue(cle, out n);
        d[cle] = n + 1;
    }
}

/// <summary>
/// Les habitants dans la ville. Chacun est une personne tirée du <see cref="Recensement"/> : elle a un logement,
/// une classe et un emploi (ou pas). Le matin elle sort par la porte de chez elle, marche jusqu'à son travail en
/// suivant les rues et y entre par la porte ; le soir elle rentre. Si c'est trop loin elle prend sa voiture et on
/// ne la voit pas à pied. Une personne sans emploi sort se promener vers un parc, un commerce ou un lieu de culture.
/// Dans un lieu de plein air (ferme, marché, parc, station...) on la voit s'activer sur place ; dans un bâtiment
/// fermé, la lanterne de l'entrée s'allume tant qu'il y a quelqu'un. Un clic sur une personne dit qui elle est.
/// Après le travail on sort selon ses goûts (culture pour les aisés, commerces pour les ouvriers), moins quand
/// le moral est bas. Et la ville réagit aux événements : pendant une grève on tient le piquet devant son lieu de
/// travail ou on manifeste devant la mairie, on se
/// presse devant les lieux touristiques pendant un festival, on vient voir la délégation d'une visite officielle,
/// on cherche l'ombre des parcs pendant une canicule, on presse le pas quand un incendie éclate.
/// </summary>
public class Pietons : MonoBehaviour
{
    const int MaxVisibles = 220;
    /// <summary>Au-delà de ce nombre de cases de trajet, on ne va plus au travail à pied.</summary>
    public const int MarcheMax = 40;
    const int PromenadeMax = 28;
    /// <summary>Une grève ne dure que trois mois : on ne rejoint à pied qu'un rassemblement proche.</summary>
    const int MarcheDeGreve = 16;
    /// <summary>La pointe du matin (heures de la journée, de 0 à 1) et l'heure où chaque employeur fait ses comptes.</summary>
    public const float DebutDeLaPointe = 0.22f, DureeDeLaPointe = 0.07f, HeureDuPointage = 0.50f;
    /// <summary>Le soir : sorties culturelles des classes moyenne et aisée, tournées de réapprovisionnement des commerces.</summary>
    public const float DebutDeSoiree = 0.68f, FinDeSoiree = 0.80f;
    int jour, pointageDu = -1;
    float heurePrecedente;
    /// <summary>Numéro de la journée en cours (elle change au lever du jour).</summary>
    public int Jour { get { return jour; } }
    const float Trottoir = 4.0f;
    /// <summary>Le long d'une avenue le trottoir est plus étroit : on marche au ras des façades.</summary>
    const float TrottoirDAvenue = 4.88f;
    const float Hauteur = 0.22f;
    const float Taille = 1.0f;
    /// <summary>Secondes qu'un piéton accorde à un véhicule avant de passer quand même.</summary>
    const float PatienceDevantUnVehicule = 4f;

    enum Etat { ALaMaison, VersLeTravail, AuTravail, VersLaMaison, VersLaPromenade, EnPromenade, RetourDePromenade, VersLeRassemblement, AuRassemblement, EnVoitureVersLeTravail, EnVoitureVersLaMaison, VersSaVoiture, EnVoitureVersLaSortie }
    enum Refus { Aucun, Loin, Plein, Impossible }

    class Personne
    {
        public Habitant h;
        public Etat etat;
        public float depart, retour;      // heures de la journée (0 à 1) où elle part travailler et où elle en revient
        public int jourDeTravail = -1;    // jour où elle est partie travailler pour la dernière fois
        public float limite;              // heure du jeu (Time.time) après laquelle elle est en retard
        public int ponctuel;              // 0 : pas encore arrivée, 1 : à l'heure, 2 : en retard
        public int soireeDu = -1;         // jour de sa dernière sortie culturelle du soir
        public bool enVoiture;
        public int casesDuTrajet;
        public Amenagement lieu;          // but de la promenade
        public float pause;               // secondes restantes sur place
        public float prochaineEnvie;      // heure du jeu (Time.time) de la prochaine promenade possible
        public Transform t;
        public Transform jambeG, jambeD, brasG, brasD;
        public List<Vector3> points;
        public int prochain;
        public float vitesse, phase, age;
        public float ecart;               // chacun sa ligne sur le trottoir, pour ne pas marcher les uns dans les autres
        public bool surPlace;             // visible à l'intérieur d'un lieu de plein air
        public Amenagement ou;            // lieu où elle s'active à vue
        public Vector3 but;               // point visé sur place
        public float geste;               // secondes restantes du geste en cours (travail, pause)
        public Amenagement de, vers;      // d'où elle vient et où elle va quand elle marche
        public string trace;              // dernier traitement reçu (essais automatiques)
        public float surPlaceDepuis;      // secondes passées sans avancer pendant une marche
        public float patience;            // secondes passées à laisser passer un véhicule
        public Vector3 glisse;            // sens dans lequel elle longe le véhicule qui lui barre le pas
        public float glisseEncore;        // secondes pendant lesquelles elle garde ce sens
        public float dansUnVehicule;      // contrôle : secondes passées dans la carrosserie d'un véhicule
        public bool signaleeDansUnVehicule;
        public int bordDArrivee;          // rang, dans son trajet, du point où elle quitte la rue pour entrer
        public float dureeDeMarche, immobile, incoherence;   // suivi des essais automatiques
        public Vector3 dernierePosition;
        public bool signalee;
        public bool devant;               // sur place, mais dehors : attroupée devant la porte du lieu
        public string motif;              // ce qui l'a fait sortir (festival, visite, canicule), pour sa fiche
        public float auVolant;            // secondes passées en voiture pendant le trajet en cours
        public float prochainEssai;       // heure du jeu où elle retentera de partir
        public Amenagement dans;          // bâtiment où elle se trouve quand elle n'est ni dans la rue ni au volant
        public Refus refus;               // pourquoi son dernier départ à pied n'a pas eu lieu
        public string attend;             // ce qu'elle attend pour partir, pour sa fiche
        public bool partie;               // a quitté la ville : elle finit son trajet puis disparaît
    }

    class Lanterne
    {
        public Transform t;
        public MeshRenderer lampe;
        public bool allumee;
        // Avec les lots : la lanterne n'a pas d'objets à elle, ses blocs sont dessinés avec ceux du quartier.
        public bool enLot, posee;
        public readonly object cleDeLaLampe = new object();
    }

    public static Pietons Instance { get; private set; }

    /// <summary>Quand il est fourni (parties d'essai automatiques), les habitants sont contrôlés à chaque image.</summary>
    public RapportEssai Rapport;

    readonly Dictionary<string, Personne> personnes = new Dictionary<string, Personne>();
    readonly List<Personne> liste = new List<Personne>();
    readonly Dictionary<Amenagement, Lanterne> lanternes = new Dictionary<Amenagement, Lanterne>();
    readonly Dictionary<Amenagement, int> presents = new Dictionary<Amenagement, int>();
    Transform racine, racineLanternes;
    int dernierTour = -1, derniersAmenagements = -1;
    int visibles;
    float prochainEclairage;
    Personne suivie;
    RectTransform panneau;
    Text textePanneau;
    Transform repere;
    Material lampeAllumee, lampeEteinte, poteau;
    TypeEvenement evenement = TypeEvenement.Aucun;
    Ville villeSuivie;
    bool desParties;

    /// <summary>
    /// Déplacements faits sans trajet visible depuis le début de la partie (bâtiment démoli sous quelqu'un, rue
    /// coupée en route, véhicule retiré de la chaussée...). La règle du jeu est qu'il n'y en ait pas.
    /// </summary>
    public int TeleportationsDeSecours { get; private set; }

    public void Secours(string cause)
    {
        TeleportationsDeSecours++;
        if (GameManager.VilleActive != null) GameManager.VilleActive.Rues.TrajetsBloques++;
        if (Rapport != null) RapportEssai.Compter(Rapport.secours, cause);
    }

    readonly List<Vector3> positionsVisibles = new List<Vector3>();
    /// <summary>Où sont les personnes qui marchent en ce moment : les voitures freinent pour celles qui traversent.</summary>
    public List<Vector3> PositionsVisibles { get { return positionsVisibles; } }

    public int NombreRecenses { get { return liste.Count; } }
    public int NombreVisibles { get { return visibles; } }
    /// <summary>Personnes que l'on voit s'activer à l'intérieur d'un lieu de plein air.</summary>
    public int NombreSurPlace
    {
        get
        {
            int n = 0;
            foreach (Personne p in liste) if (p.surPlace) n++;
            return n;
        }
    }
    /// <summary>Personnes attroupées devant un bâtiment (manifestation, festival, visite officielle).</summary>
    public int NombreAttroupes
    {
        get
        {
            int n = 0;
            foreach (Personne p in liste) if (p.surPlace && p.devant) n++;
            return n;
        }
    }
    public int LanternesAllumees
    {
        get
        {
            int n = 0;
            foreach (Lanterne l in lanternes.Values) if (l.allumee) n++;
            return n;
        }
    }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        racine = new GameObject("Passants").transform;
        racine.SetParent(transform.parent, false);
        racineLanternes = new GameObject("Lanternes").transform;
        racineLanternes.SetParent(transform.parent, false);
    }

    void Update()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("habitants à pied", chrono);
    }

    void Actualiser()
    {
        Ville ville = GameManager.VilleActive;
        if (ville == null || racine == null) return;

        if (ville.NumeroTour != dernierTour || ville.Amenagements.Count != derniersAmenagements)
        {
            dernierTour = ville.NumeroTour;
            derniersAmenagements = ville.Amenagements.Count;
            Recenser(ville);
        }

        // Un événement commence ou s'achève : chacun y réagit dans les secondes qui suivent, pas tous au même instant.
        TypeEvenement type = ville.EvenementEnCours != null ? ville.EvenementEnCours.Type : TypeEvenement.Aucun;
        if (type != evenement)
        {
            evenement = type;
            foreach (Personne p in liste) p.prochaineEnvie = Time.time + Random.Range(0f, 14f);
        }

        float dt = ville.JeuEnPause ? 0f : Time.deltaTime;
        if (dt > 0f)
        {
            float heure = Ambiance.Heure;
            if (heure < heurePrecedente - 0.5f) jour++;
            heurePrecedente = heure;
            if (heure >= HeureDuPointage && pointageDu != jour)
            {
                pointageDu = jour;
                Pointer(ville);
            }
            foreach (Personne p in liste)
            {
                if (p.surPlace) { p.trace = "SActiver"; SActiver(p, ville, heure, dt); }
                else if (p.t != null) { p.trace = "Marcher"; Marcher(p, ville, dt); }
                else { p.trace = "Decider"; Decider(p, ville, heure, dt); }
            }
            if (desParties)
            {
                // Celles qui ont quitté la ville et ont fini leur trajet.
                desParties = false;
                for (int i = liste.Count - 1; i >= 0; i--)
                {
                    if (!liste[i].partie) continue;
                    if (liste[i].t != null) { desParties = true; continue; }
                    Oublier(i);
                }
            }
            if (Rapport != null && !Rapport.sansControle) Controler(ville, heure, dt);
            positionsVisibles.Clear();
            foreach (Personne p in liste) if (p.t != null && !p.surPlace) positionsVisibles.Add(p.t.position);
        }
        if (Time.unscaledTime >= prochainEclairage)
        {
            prochainEclairage = Time.unscaledTime + 0.5f;
            Eclairer(ville);
        }
        RafraichirLePanneau(ville);
    }

    #region Qui fait quoi

    /// <summary>
    /// Met les personnes suivies en accord avec le registre de la ville : ce sont les mêmes d'un mois à l'autre.
    /// Une nouvelle venue commence chez elle ; qui a quitté la ville finit son trajet puis disparaît.
    /// </summary>
    void Recenser(Ville ville)
    {
        // Une autre partie : on repart de zéro. Au chargement, en pleine journée, chacun est déjà à son poste.
        bool premier = ville != villeSuivie;
        if (premier)
        {
            for (int i = liste.Count - 1; i >= 0; i--) Oublier(i);
            villeSuivie = ville;
        }
        HashSet<Habitant> presents = new HashSet<Habitant>();
        HashSet<Amenagement> debout = new HashSet<Amenagement>(ville.Amenagements);
        float heure = Ambiance.Heure;
        foreach (Habitant h in ville.Registre.MettreAJour(ville))
        {
            presents.Add(h);
            if (personnes.ContainsKey(h.Cle)) continue;
            Personne p = new Personne { h = h };
            // Chacun a ses horaires, toujours les mêmes : ils ne dépendent que de la personne.
            System.Random hasard = new System.Random(h.Cle.GetHashCode());
            // La pointe du matin : tout le monde part dans la même demi-minute ; le retour s'étale un peu plus.
            p.depart = DebutDeLaPointe + (float)hasard.NextDouble() * DureeDeLaPointe;
            p.retour = 0.60f + (float)hasard.NextDouble() * 0.07f;
            p.vitesse = 3.6f + (float)hasard.NextDouble() * 1.4f;
            p.ecart = ((float)hasard.NextDouble() - 0.5f) * 1.1f;
            p.prochaineEnvie = Time.time + (float)hasard.NextDouble() * 25f;
            p.etat = Etat.ALaMaison;
            p.dans = h.Logement;
            bool auPoste = premier && h.Emploi != null && heure >= p.depart && heure < p.retour && evenement != TypeEvenement.Greve;
            if (auPoste)
            {
                p.etat = Etat.AuTravail;
                p.dans = h.Emploi;
            }
            personnes[h.Cle] = p;
            liste.Add(p);
            if (auPoste) SInstaller(p, ville, h.Emploi, false);
        }
        for (int i = liste.Count - 1; i >= 0; i--)
        {
            Personne p = liste[i];
            if (!presents.Contains(p.h))
            {
                // Elle a quitté la ville. Dans la rue, elle finit son trajet avant de disparaître.
                if (p.t != null && !p.surPlace) { p.partie = true; desParties = true; }
                else Oublier(i);
                continue;
            }
            if (p.dans == null || (debout.Contains(p.dans) && p.dans.EstConnecte)) continue;
            if (p.t != null && !p.surPlace) continue;   // dans la rue : elle n'est plus dans ce bâtiment
            if (p.etat == Etat.EnVoitureVersLeTravail || p.etat == Etat.EnVoitureVersLaMaison || p.etat == Etat.EnVoitureVersLaSortie) continue;
            // Le bâtiment où elle se trouvait a été démoli ou coupé de la route : aucun trajet n'en sort.
            // Son ancien logement : elle a déménagé (c'est écrit dans son histoire). Sinon on la ramène chez elle, et on le compte.
            if (p.etat != Etat.ALaMaison) Secours(debout.Contains(p.dans) ? "le bâtiment où se trouvait quelqu'un a été coupé de la route" : "le bâtiment où se trouvait quelqu'un a été démoli");
            Retirer(p);
            p.etat = Etat.ALaMaison;
            p.dans = p.h.Logement;
            p.attend = null;
        }
    }

    void Oublier(int rang)
    {
        Personne p = liste[rang];
        Retirer(p);
        personnes.Remove(p.h.Cle);
        liste.RemoveAt(rang);
        if (suivie == p) Cacher();
    }

    /// <summary>Lieux où l'on voit les gens : champs, marché, parc, installations à ciel ouvert.</summary>
    public static bool EstDePleinAir(Amenagement a)
    {
        if (a == null) return false;
        if (a is Primaire || a is FermeSolaire || a is StationEpuration || a is MarcheCouvert || a is GareRoutiere) return true;
        return a is Tourisme && (a.Nom == "Petit parc" || a.Nom == "Foret");
    }

    /// <summary>
    /// Une personne qui n'est pas dans la rue décide si elle sort, selon l'heure et sa situation. Elle ne change
    /// de lieu que par un trajet que l'on voit, à pied ou en voiture : si elle ne peut pas partir, elle attend là
    /// où elle est et réessaie.
    /// </summary>
    void Decider(Personne p, Ville ville, float heure, float dt)
    {
        if (p.partie) return;
        if (p.etat == Etat.EnVoitureVersLeTravail || p.etat == Etat.EnVoitureVersLaMaison || p.etat == Etat.EnVoitureVersLaSortie)
        {
            // Au volant : sa voiture la préviendra à l'arrivée.
            p.auVolant += dt;
            if (p.auVolant > 300f)
            {
                Secours("voiture jamais arrivée au bout de 300 s");
                DescendreDeVoiture(p);
            }
            return;
        }
        if (p.etat == Etat.EnPromenade && p.pause > 0f) p.pause -= dt;
        if (Time.time < p.prochainEssai) return;
        p.attend = null;

        Amenagement logement = p.h.Logement;
        if (p.dans == null) p.dans = logement;
        Amenagement ici = p.dans;
        bool greve = evenement == TypeEvenement.Greve;
        bool heureDeTravail = p.h.Emploi != null && heure >= p.depart && heure < p.retour;

        if (ici != logement)
        {
            // Ailleurs que chez elle : au travail, en sortie, ou dans un lieu qu'il est temps de quitter.
            if (ici == p.h.Emploi && p.etat == Etat.AuTravail)
            {
                // Grève générale : celles qui étaient à leur poste sortent tenir le piquet devant la porte.
                if (greve) { if (Piquet(p, ville, ici)) return; }
                else if (heureDeTravail) return;
            }
            else if (p.etat == Etat.EnPromenade && p.pause > 0f) return;
            Aller(p, ville, ici, logement, p.etat == Etat.EnPromenade ? Etat.RetourDePromenade : Etat.VersLaMaison, Etat.EnVoitureVersLaMaison, MarcheMax);
            return;
        }

        p.etat = Etat.ALaMaison;
        if (p.h.Emploi != null && greve)
        {
            // Celles qui étaient chez elles rejoignent la mairie ou leur lieu de travail, s'il n'est pas trop loin.
            if (Time.time < p.prochaineEnvie) return;
            p.prochaineEnvie = Time.time + 30f;
            Amenagement mairie = Mairie(ville);
            if (mairie != null && Partir(p, ville, logement, mairie, Etat.VersLeRassemblement, MarcheDeGreve)) p.lieu = mairie;
            else if (Partir(p, ville, logement, p.h.Emploi, Etat.VersLeRassemblement, MarcheDeGreve)) p.lieu = p.h.Emploi;
            return;
        }

        // Trop tard pour y aller aujourd'hui : elle n'arriverait qu'à l'heure de repartir.
        if (heureDeTravail && p.retour - heure > 0.05f)
        {
            // Trop loin, ou plus assez de temps pour y aller à pied (au retour d'une sortie, par exemple) :
            // le trajet se fait en voiture, que l'on voit rouler jusqu'à la porte.
            int casesAPied = Mathf.Min(MarcheMax, Mathf.FloorToInt((p.retour - heure - 0.09f) * Ambiance.DureeJournee * p.vitesse * 0.85f / Placement.TailleCase));
            if (p.jourDeTravail != jour && heure < HeureDuPointage)
            {
                // Elle se met en route : son employeur l'attend dans un délai qui dépend de la distance, pas des bouchons.
                p.jourDeTravail = jour;
                p.ponctuel = 0;
                int cases = Ville.Distance(logement.PosX, logement.PosY, logement.Taille, p.h.Emploi);
                float normal = cases * Placement.TailleCase / (cases <= MarcheMax ? p.vitesse : 16f);
                p.limite = Time.time + normal * 1.6f + 20f;
            }
            Aller(p, ville, logement, p.h.Emploi, Etat.VersLeTravail, Etat.EnVoitureVersLeTravail, Mathf.Max(1, casesAPied));
            return;
        }

        // Début de soirée : les classes moyenne et aisée sortent au cinéma, au théâtre, à la salle de sport —
        // à l'heure où les commerces se font livrer.
        if (heure >= DebutDeSoiree && heure < FinDeSoiree && p.h.Emploi != null && p.h.Classe != ClasseSocial.ouvriere && p.soireeDu != jour && evenement != TypeEvenement.Greve)
        {
            p.soireeDu = jour;
            if (SortirLeSoir(p, ville, logement)) return;
        }

        // Temps libre : toute la journée sans emploi, le soir après le travail. Pas de sortie en fin de nuit.
        if (heure > 0.88f || Time.time < p.prochaineEnvie) return;
        bool fete = evenement == TypeEvenement.Festival || evenement == TypeEvenement.VisiteOfficielle;
        p.prochaineEnvie = Time.time + (fete ? Random.Range(20f, 45f) : Random.Range(35f, 90f));

        // Une classe au moral bas reste chez elle : les rues se vident.
        float moral = p.h.Classe == ClasseSocial.aisee ? ville.BonheurAisee : p.h.Classe == ClasseSocial.moyenne ? ville.BonheurMoyenne : ville.BonheurOuvriere;
        if (moral < Equilibrage.BonheurDepart && Random.value < 0.75f) return;

        string motif;
        bool attroupement;
        Amenagement lieu = LieuDeSortie(ville, p.h, out motif, out attroupement);
        if (lieu != null && Partir(p, ville, logement, lieu, Etat.VersLaPromenade, PromenadeMax))
        {
            p.lieu = lieu;
            p.motif = motif;
            p.devant = attroupement;
            if (Rapport != null) RapportEssai.Compter(Rapport.sorties, (motif ?? "promenade") + " (" + Fiche.NomClasse(p.h.Classe) + ")");
        }
    }

    /// <summary>La sortie culturelle du soir : à pied si la salle est près, sinon en voiture, que l'on gare devant.</summary>
    bool SortirLeSoir(Personne p, Ville ville, Amenagement logement)
    {
        List<Amenagement> salles = new List<Amenagement>();
        foreach (Amenagement a in ville.Amenagements)
            if (a is Culture && a.EstConnecte && Ville.Distance(logement.PosX, logement.PosY, logement.Taille, a) <= 60) salles.Add(a);
        if (salles.Count == 0) return false;
        Amenagement salle = salles[Random.Range(0, salles.Count)];
        if (Partir(p, ville, logement, salle, Etat.VersLaPromenade, PromenadeMax))
        {
            p.lieu = salle;
            p.motif = "sortie culturelle du soir";
            p.devant = false;
            if (Rapport != null) { Rapport.sortiesDuSoir++; RapportEssai.Compter(Rapport.sorties, p.motif + " (" + Fiche.NomClasse(p.h.Classe) + ")"); }
            return true;
        }
        if (p.refus != Refus.Loin || Circulation.Instance == null) return false;
        if (Circulation.Instance.Conduire(ville, logement, salle, p.h.Classe, () => DescendreDeVoiture(p), p.h) != Circulation.Depart.Parti) return false;
        p.etat = Etat.EnVoitureVersLaSortie;
        p.enVoiture = true;
        p.de = logement;
        p.vers = salle;
        p.lieu = salle;
        p.motif = "sortie culturelle du soir";
        p.devant = false;
        p.dans = null;
        p.auVolant = 0f;
        if (Rapport != null) { Rapport.sortiesDuSoir++; Rapport.sortiesDuSoirEnVoiture++; Rapport.trajetsEnVoiture++; }
        return true;
    }

    /// <summary>Elle arrive à son poste : à l'heure ou non, c'est noté une fois par jour.</summary>
    void NoterLHeure(Personne p)
    {
        if (p.jourDeTravail == jour && p.ponctuel == 0) p.ponctuel = Time.time <= p.limite ? 1 : 2;
    }

    readonly Dictionary<Amenagement, int> attendus = new Dictionary<Amenagement, int>(), enRetard = new Dictionary<Amenagement, int>();

    /// <summary>
    /// Le pointage du matin : chaque employeur compte, parmi les personnes suivies parties travailler aujourd'hui,
    /// celles qui sont arrivées après leur délai ou qui ne sont toujours pas là. La ville en tire sa productivité
    /// du jour. Un jour de grève, personne ne pointe.
    /// </summary>
    void Pointer(Ville ville)
    {
        attendus.Clear();
        enRetard.Clear();
        if (evenement != TypeEvenement.Greve)
            foreach (Personne p in liste)
            {
                if (p.h.Emploi == null || p.jourDeTravail != jour || p.partie) continue;
                int n;
                attendus.TryGetValue(p.h.Emploi, out n);
                attendus[p.h.Emploi] = n + 1;
                if (p.ponctuel == 2 || (p.ponctuel == 0 && Time.time > p.limite))
                {
                    enRetard.TryGetValue(p.h.Emploi, out n);
                    enRetard[p.h.Emploi] = n + 1;
                }
            }
        if (Rapport != null) Rapport.matins++;
        foreach (Amenagement a in ville.Amenagements)
        {
            if (a is Route) continue;
            int suivis, retard;
            if (!attendus.TryGetValue(a, out suivis)) { a.Ponctualite = 1f; continue; }
            enRetard.TryGetValue(a, out retard);
            ville.NoterLaPonctualite(a, 1f - retard / (float)suivis, retard, suivis);
            ville.Rues.Pointages += suivis;
            ville.Rues.Retards += retard;
            if (Rapport != null)
            {
                Rapport.pointages += suivis;
                Rapport.retards += retard;
                if (a.Ponctualite < 0.75f) Rapport.employeursPenalises++;
            }
        }
    }

    /// <summary>Personnes suivies attendues ce matin chez un employeur et, parmi elles, celles en retard (après le pointage).</summary>
    public bool PointageDe(Amenagement a, out int suivis, out int retard)
    {
        retard = 0;
        if (!attendus.TryGetValue(a, out suivis)) return false;
        enRetard.TryGetValue(a, out retard);
        return true;
    }

    /// <summary>
    /// Un trajet qu'il faut faire (aller travailler, rentrer) : à pied si c'est assez près, sinon en voiture.
    /// Quand ni l'un ni l'autre n'est possible tout de suite (trop de monde dehors, chaussée pleine), la personne
    /// attend là où elle est et réessaie un peu plus tard ; sa fiche dit ce qu'elle attend. Vrai si elle est partie.
    /// </summary>
    bool Aller(Personne p, Ville ville, Amenagement de, Amenagement vers, Etat aPied, Etat enVoiture, int marcheMax)
    {
        if (Partir(p, ville, de, vers, aPied, marcheMax))
        {
            ville.Rues.Trajets++;
            if (aPied == Etat.VersLeTravail) ville.Rues.AuTravailAPied++;
            return true;
        }
        Refus refus = p.refus;
        if (refus == Refus.Loin && Circulation.Instance != null)
        {
            Circulation.Depart depart = Circulation.Instance.Conduire(ville, de, vers, p.h.Classe, () => DescendreDeVoiture(p), p.h);
            if (depart == Circulation.Depart.Parti)
            {
                p.etat = enVoiture;
                p.enVoiture = true;
                p.de = de;
                p.vers = vers;
                p.dans = null;
                p.auVolant = 0f;
                if (Rapport != null) Rapport.trajetsEnVoiture++;
                ville.Rues.Trajets++;
                if (enVoiture == Etat.EnVoitureVersLeTravail) ville.Rues.AuTravailEnVoiture++;
                return true;
            }
            refus = depart == Circulation.Depart.Plein ? Refus.Plein : Refus.Impossible;
            if (refus == Refus.Plein) { Attendre(p, "attend qu'une place se libère sur la chaussée pour sortir sa voiture", 3f); return false; }
        }
        if (refus == Refus.Plein) Attendre(p, "attend que la rue se dégage pour sortir", 3f);
        else Attendre(p, "ne peut pas partir : aucune rue ne mène à « " + vers.NomAffiche + " »", 10f);
        return false;
    }

    void Attendre(Personne p, string quoi, float secondes)
    {
        if (Rapport != null && p.attend == null && p.prochainEssai < Time.time - 1f) RapportEssai.Compter(Rapport.attentes, quoi.StartsWith("ne peut pas") ? "aucune rue ne mène à destination" : quoi);
        p.attend = quoi;
        p.prochainEssai = Time.time + secondes;
    }

    /// <summary>La voiture est arrivée et garée : la personne entre là où elle allait.</summary>
    void DescendreDeVoiture(Personne p)
    {
        Personne connue;
        if (!personnes.TryGetValue(p.h.Cle, out connue) || connue != p) return;
        if (p.etat == Etat.EnVoitureVersLaSortie)
        {
            // Garée devant la salle : elle y passe un moment, puis reprendra sa voiture pour rentrer.
            p.dans = p.vers ?? p.h.Logement;
            p.etat = Etat.EnPromenade;
            p.pause = Random.Range(20f, 35f);
            return;
        }
        if (p.etat != Etat.EnVoitureVersLeTravail && p.etat != Etat.EnVoitureVersLaMaison) return;
        Ville ville = GameManager.VilleActive;
        bool auTravail = p.etat == Etat.EnVoitureVersLeTravail;
        if (auTravail) NoterLHeure(p);
        p.dans = p.vers ?? p.h.Logement;
        p.etat = auTravail ? Etat.AuTravail : Etat.ALaMaison;
        // Arrivée devant un lieu de plein air : on la voit passer la porte et rejoindre son poste.
        if (auTravail && ville != null && p.dans == p.h.Emploi && evenement != TypeEvenement.Greve) SInstaller(p, ville, p.dans, true);
    }

    /// <summary>Fait sortir devant la porte de son lieu de travail une personne qui y était : le piquet de grève.</summary>
    bool Piquet(Personne p, Ville ville, Amenagement lieu)
    {
        int[] porte = lieu != null ? ville.PorteSurLaRue(lieu) : null;
        if (porte == null || visibles >= MaxVisibles) return false;
        Vector3 bord, dedans;
        Seuil(lieu, new Vector2Int(porte[0], porte[1]), out bord, out dedans);
        Apparaitre(p);
        p.t.position = bord;
        p.t.rotation = Quaternion.LookRotation(Horizontal(bord - dedans));
        p.etat = Etat.AuRassemblement;
        p.lieu = lieu;
        return Rester(p, ville, lieu, true);
    }

    /// <summary>
    /// Une personne que l'on voit sur place rejoint à pied la porte du lieu : c'est de là qu'elle prendra sa voiture.
    /// </summary>
    void VersLaPorte(Personne p, Ville ville)
    {
        Amenagement lieu = p.ou;
        int[] porte = lieu != null ? ville.PorteSurLaRue(lieu) : null;
        p.dans = lieu;
        if (porte == null || p.t == null) { Retirer(p); return; }
        Vector3 bord, dedans;
        Seuil(lieu, new Vector2Int(porte[0], porte[1]), out bord, out dedans);
        p.points = new List<Vector3> { p.t.position, dedans, bord };
        p.prochain = 1;
        p.bordDArrivee = 2;
        p.de = lieu;
        p.vers = lieu;
        p.surPlace = false;
        p.devant = false;
        p.ou = null;
        p.etat = Etat.VersSaVoiture;
        p.dureeDeMarche = 0f;
        p.immobile = 0f;
        p.signalee = false;
        p.signaleeDansUnVehicule = false;
        p.patience = 0f;
        p.glisse = Vector3.zero;
    }

    static bool EstUnParc(Amenagement a)
    {
        return a is Tourisme && a.Pollution < 0;
    }

    /// <summary>Mairie reliée à la route, ou null.</summary>
    static Amenagement Mairie(Ville ville)
    {
        foreach (Amenagement a in ville.Amenagements)
            if (a is BatimentAdministratif && a.EstConnecte) return a;
        return null;
    }

    /// <summary>
    /// Où sortir, selon l'événement du moment et les goûts de sa classe : les aisés vont vers la culture et les
    /// monuments, les ouvriers vers les commerces et les parcs, la classe moyenne un peu partout.
    /// </summary>
    Amenagement LieuDeSortie(Ville ville, Habitant h, out string motif, out bool attroupement)
    {
        motif = null;
        attroupement = false;
        Amenagement logement = h.Logement;
        // Une délégation en ville : les curieux qui habitent près de la mairie vont l'attendre devant.
        if (evenement == TypeEvenement.VisiteOfficielle && Random.value < 0.7f)
        {
            Amenagement mairie = Mairie(ville);
            if (mairie != null && Ville.Distance(logement.PosX, logement.PosY, logement.Taille, mairie) <= PromenadeMax / 2)
            {
                motif = "voir la délégation officielle";
                attroupement = true;
                return mairie;
            }
        }

        // De temps en temps, une démarche : la banque, la mairie, une consultation à l'hôpital, un car à prendre.
        bool demarche = evenement == TypeEvenement.Aucun && Random.value < 0.22f;

        List<Amenagement> proches = new List<Amenagement>();
        Amenagement plusProche = null;
        int distanceMin = int.MaxValue;
        foreach (Amenagement a in ville.Amenagements)
        {
            if (!a.EstConnecte) continue;
            bool convient;
            if (evenement == TypeEvenement.Canicule) convient = EstUnParc(a);
            else if (evenement == TypeEvenement.Festival) convient = a is Tourisme;
            else if (demarche) convient = a is Banque || a is Hopital || a is GareRoutiere || a is BatimentAdministratif;
            else if (h.Classe == ClasseSocial.aisee) convient = a is Culture || a is Tourisme;
            else if (h.Classe == ClasseSocial.ouvriere) convient = a is Commercant || EstUnParc(a);
            else convient = a is Tourisme || a is Culture || a is Commercant;
            if (!convient) continue;
            int distance = Ville.Distance(logement.PosX, logement.PosY, logement.Taille, a);
            if (distance <= (demarche ? PromenadeMax - 6 : PromenadeMax / 2)) proches.Add(a);
            // Pendant un festival, on préfère un monument à un parc, et le plus proche.
            int rang = distance + (evenement == TypeEvenement.Festival && EstUnParc(a) ? 8 : 0);
            if (rang < distanceMin) { distanceMin = rang; plusProche = a; }
        }
        if (evenement == TypeEvenement.Festival)
        {
            if (plusProche == null || distanceMin > PromenadeMax - 4) return null;
            motif = "le festival";
            attroupement = true;
            return plusProche;
        }
        if (proches.Count == 0) return null;
        Amenagement choisi = proches[Random.Range(0, proches.Count)];
        if (evenement == TypeEvenement.Canicule) motif = "chercher la fraîcheur";
        else if (demarche) motif = choisi is Banque ? "une démarche à la banque" : choisi is Hopital ? "une consultation" : choisi is GareRoutiere ? "prendre le car" : "une démarche à la mairie";
        return choisi;
    }

    /// <summary>Case de route devant l'entrée d'un bâtiment : sa porte sur la rue.</summary>
    static bool Porte(Ville ville, Amenagement a, out Vector2Int porte)
    {
        porte = default(Vector2Int);
        int[] c = a != null ? ville.PorteSurLaRue(a) : null;
        if (c == null) return false;
        porte = new Vector2Int(c[0], c[1]);
        return true;
    }

    /// <summary>Met la personne dans la rue, de la porte d'un bâtiment à celle d'un autre. Faux si le trajet ne se fait pas à pied.</summary>
    bool Partir(Personne p, Ville ville, Amenagement de, Amenagement vers, Etat etat, int marcheMax)
    {
        p.enVoiture = false;
        p.refus = Refus.Impossible;
        Vector2Int depart, arrivee;
        if (!Porte(ville, de, out depart) || !Porte(ville, vers, out arrivee)) return false;
        List<Vector2Int> chemin = depart == arrivee ? new List<Vector2Int> { depart } : Reseau.PlusCourtChemin(ville.Map, depart, arrivee);
        if (chemin == null) return false;
        p.casesDuTrajet = chemin.Count;
        if (chemin.Count > marcheMax)
        {
            p.enVoiture = true;
            p.refus = Refus.Loin;
            if (Rapport != null) Rapport.enVoiture++;
            return false;
        }
        if (p.t == null && visibles >= MaxVisibles)
        {
            p.refus = Refus.Plein;
            if (Rapport != null) Rapport.refusFauteDePlace++;
            return false;
        }
        p.refus = Refus.Aucun;
        p.attend = null;
        p.dans = null;
        p.de = de;
        p.vers = vers;
        p.dureeDeMarche = 0f;
        p.immobile = 0f;
        p.signalee = false;
        p.signaleeDansUnVehicule = false;
        p.patience = 0f;
        p.glisse = Vector3.zero;
        if (Rapport != null) Rapport.trajets++;

        p.points = Trajet(ville, chemin, de, depart, vers, arrivee, p.ecart, out p.bordDArrivee);
        p.prochain = 1;
        p.etat = etat;
        p.surPlace = false;
        if (etat != Etat.VersLaPromenade) { p.devant = false; p.motif = null; }
        if (p.t == null)
        {
            Apparaitre(p);
            p.t.position = p.points[0];
            p.t.rotation = Quaternion.LookRotation(Horizontal(p.points[1] - p.points[0]));
        }
        else
        {
            // Elle était à vue sur place : elle rejoint la porte à pied avant de prendre la rue.
            p.points.Insert(0, p.t.position);
            p.bordDArrivee++;
        }
        return true;
    }

    void Apparaitre(Personne p)
    {
        GameObject go = Silhouette.Creer(p.h, racine);
        go.AddComponent<Passant>().habitant = p.h;
        p.t = go.transform;
        p.jambeG = p.t.Find("JambeG");
        p.jambeD = p.t.Find("JambeD");
        p.brasG = p.t.Find("BrasG");
        p.brasD = p.t.Find("BrasD");
        p.t.localScale = Vector3.zero;
        p.age = 0f;
        visibles++;
    }

    static Vector3 Horizontal(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0.0001f ? v : Vector3.forward;
    }

    static Vector3 Centre(Vector2Int c)
    {
        return new Vector3(c.x * Placement.TailleCase + Placement.TailleCase / 2f, Hauteur, c.y * Placement.TailleCase + Placement.TailleCase / 2f);
    }

    /// <summary>
    /// Les deux points de la porte d'un bâtiment : le bord de la rue devant elle, et la porte elle-même, à
    /// l'intérieur de la parcelle, où l'on disparaît en entrant et d'où l'on sort. La porte est placée là où le
    /// modèle 3D a la sienne (voir <see cref="Amenagement.PlacerLaPorte"/>).
    /// </summary>
    public static void Seuil(Amenagement a, Vector2Int porte, out Vector3 bordDeRue, out Vector3 interieur)
    {
        Vector3 fond;
        Seuil(a, porte, out bordDeRue, out interieur, out fond);
    }

    /// <summary>
    /// Comme ci-dessus, avec le fond de l'allée : la porte elle-même quand l'allée tourne (école, mairie...).
    /// Vrai si ce troisième point existe ; sinon il vaut le point intérieur.
    /// </summary>
    public static bool Seuil(Amenagement a, Vector2Int porte, out Vector3 bordDeRue, out Vector3 interieur, out Vector3 fond)
    {
        int entree = Mathf.Max(0, a.EntreeDevant(porte.x, porte.y));
        float px, pz, ax, az;
        a.PointDeLaPorte(entree, out px, out pz, out ax, out az);
        Vector3 axe = new Vector3(ax, 0f, az);
        Vector3 point = new Vector3(px, Hauteur, pz);
        // Le bord de rue reste sur la case de route de la porte, même si la porte est à cheval sur deux cases.
        Vector3 centre = Centre(porte);
        float demi = Placement.TailleCase / 2f - 0.6f;
        if (ax == 0f) point.x = Mathf.Clamp(point.x, centre.x - demi, centre.x + demi);
        else point.z = Mathf.Clamp(point.z, centre.z - demi, centre.z + demi);
        bordDeRue = point - axe * 0.5f;
        interieur = point + axe * a.ProfondeurDeLaPorte(entree);
        fond = interieur;
        float lateral, profondeur;
        if (!a.FondDeLaPorte(entree, out lateral, out profondeur)) return false;
        float x, z;
        a.PointRelatif(entree, lateral, profondeur, out x, out z);
        fond = new Vector3(x, Hauteur, z);
        return true;
    }

    /// <summary>De la porte de départ à la porte d'arrivée, en longeant le trottoir de droite de chaque rue.</summary>
    static List<Vector3> Trajet(Ville ville, List<Vector2Int> chemin, Amenagement de, Vector2Int porteDepart, Amenagement vers, Vector2Int porteArrivee, float ecart, out int bordDArrivee)
    {
        Vector3 bord, dedans, fond;
        List<Vector3> points = new List<Vector3>();
        if (de != null)
        {
            if (Seuil(de, porteDepart, out bord, out dedans, out fond)) points.Add(fond);
            points.Add(dedans);
            points.Add(bord);
        }
        for (int i = 0; i < chemin.Count; i++)
        {
            Vector3 centre = Centre(chemin[i]);
            Vector3 avant = i > 0 ? (centre - Centre(chemin[i - 1])).normalized : Vector3.zero;
            Vector3 apres = i < chemin.Count - 1 ? (Centre(chemin[i + 1]) - centre).normalized : Vector3.zero;
            if (avant == Vector3.zero) avant = apres;
            if (apres == Vector3.zero) apres = avant;
            if (avant == Vector3.zero) continue;   // une seule case : on va droit d'une porte à l'autre
            // Rues et avenues ont la même chaussée élargie (stationnement ou files) : le trottoir est le même.
            float trottoir = TrottoirDAvenue + ecart * 0.18f;
            Vector3 decalage = Vector3.Cross(Vector3.up, avant).normalized * trottoir;
            if (Vector3.Dot(avant, apres) < 0.9f) decalage += Vector3.Cross(Vector3.up, apres).normalized * trottoir;
            points.Add(centre + decalage);
        }
        bool tourne = Seuil(vers, porteArrivee, out bord, out dedans, out fond);
        bordDArrivee = points.Count;
        points.Add(bord);
        points.Add(dedans);
        if (tourne) points.Add(fond);
        return points;
    }

    void Marcher(Personne p, Ville ville, float dt)
    {
        p.age += dt;
        // On grandit en sortant d'une porte, on rapetisse en y entrant : la personne passe le seuil.
        bool entre = !(p.etat == Etat.VersLeRassemblement || (p.etat == Etat.VersLaPromenade && p.devant));
        float entree = entre && p.prochain >= p.points.Count - 1 ? Mathf.Clamp01(Vector3.Distance(p.t.position, p.points[p.points.Count - 1]) / 1.6f) : 1f;
        p.t.localScale = Vector3.one * Taille * Mathf.Min(Mathf.Clamp01(p.age / 0.35f), Mathf.Max(0.15f, entree));

        // La rue a pu être démolie sous ses pas : le prochain point doit être sur une route, ou chez l'un des deux bâtiments.
        Vector2Int ici = Placement.Case(p.points[p.prochain]);
        bool dansLaCarte = ici.x >= 0 && ici.y >= 0 && ici.x < ville.Map.Taille && ici.y < ville.Map.Taille;
        Amenagement sous = dansLaCarte ? ville.Map.Carte[ici.y, ici.x] : null;
        if (!(sous is Route) && (sous == null || (sous != p.de && sous != p.vers)))
        {
            // Elle cherche un autre chemin depuis là où elle est ; s'il n'y en a pas, on la porte à destination, et on le compte.
            if (Reprendre(p, ville)) return;
            Secours("rue démolie sous les pas d'un piéton, sans autre chemin");
            Arriver(p, ville);
            return;
        }

        // Sécurité : quoi qu'il arrive, personne ne reste planté dans la rue ; au bout de huit secondes sans avancer, on est arrivé.
        float avant = (p.t.position - p.points[p.prochain]).sqrMagnitude;
        bool atteint = Avancer(p, p.points[p.prochain], dt);
        p.trace = "Marcher/avance " + (p.t.position - p.points[p.prochain]).magnitude.ToString("0.00") + " (avant " + Mathf.Sqrt(avant).ToString("0.00") + ")";
        p.surPlaceDepuis = !atteint && Mathf.Abs((p.t.position - p.points[p.prochain]).sqrMagnitude - avant) < 0.0001f ? p.surPlaceDepuis + Mathf.Min(dt, 0.5f) : 0f;
        if (p.surPlaceDepuis > 8f)
        {
            p.surPlaceDepuis = 0f;
            p.prochain = p.points.Count;
            Secours("piéton figé plus de 8 s");
            Arriver(p, ville);
            return;
        }
        if (atteint)
        {
            p.prochain++;
            // Qui vient s'attrouper devant un bâtiment s'arrête au bord de la rue : il n'entre pas.
            bool resteDehors = p.etat == Etat.VersLeRassemblement || (p.etat == Etat.VersLaPromenade && p.devant);
            if (p.prochain >= (resteDehors ? p.bordDArrivee + 1 : p.points.Count)) Arriver(p, ville);
        }
    }

    /// <summary>La rue a été démolie devant elle : un autre chemin vers la même porte, depuis la case où elle se trouve.</summary>
    bool Reprendre(Personne p, Ville ville)
    {
        Vector2Int ici = Placement.Case(p.t.position), arrivee;
        if (p.vers == null || !Reseau.EstRoute(ville.Map, ici.x, ici.y) || !Porte(ville, p.vers, out arrivee)) return false;
        List<Vector2Int> chemin = ici == arrivee ? new List<Vector2Int> { ici } : Reseau.PlusCourtChemin(ville.Map, ici, arrivee);
        if (chemin == null) return false;
        p.points = Trajet(ville, chemin, null, ici, p.vers, arrivee, p.ecart, out p.bordDArrivee);
        p.points.Insert(0, p.t.position);
        p.bordDArrivee++;
        p.prochain = 1;
        p.de = null;
        return true;
    }

    /// <summary>Vrai si quelqu'un se tient debout (attroupé devant une porte) dans ce rectangle, ou va s'y tenir.</summary>
    public bool QuelquUnDebout(Vector3 centre, Vector3 sens, float demi, float large)
    {
        Vector3 cote = Vector3.Cross(Vector3.up, sens);
        foreach (Personne p in liste)
        {
            if (!p.surPlace || !p.devant || p.t == null) continue;
            Vector3 ecart = p.t.position - centre;
            if (Mathf.Abs(Vector3.Dot(ecart, sens)) < demi && Mathf.Abs(Vector3.Dot(ecart, cote)) < large) return true;
            ecart = p.but - centre;
            if (Mathf.Abs(Vector3.Dot(ecart, sens)) < demi && Mathf.Abs(Vector3.Dot(ecart, cote)) < large) return true;
        }
        return false;
    }

    static bool SurUneRue(Ville ville, Vector3 point)
    {
        Vector2Int c = Placement.Case(point);
        return Reseau.EstRoute(ville.Map, c.x, c.y);
    }

    /// <summary>
    /// Avance d'un pas vers « point » en tenant compte des véhicules : tout droit si la voie est libre, sinon à petits
    /// pas, en longeant ce qui barre le passage. « bloque » : elle n'a pas pu bouger (un véhicule arrive).
    /// </summary>
    Vector3 Cheminer(Personne p, Vector3 point, float pas, ref Vector3 cap, out bool atteint, out bool bloque)
    {
        Vector3 depart = p.t.position, ici = depart;
        Ville ville = GameManager.VilleActive;
        atteint = false;
        float reste = pas;
        bool petit = false;
        for (int k = 0; k < 16 && reste > 0.0005f; k++)
        {
            Vector3 vers = point - ici;
            float d = vers.magnitude;
            if (d < 0.0005f) { atteint = true; break; }
            float l = Mathf.Min(reste, d);
            if (petit) l = Mathf.Min(l, 0.4f);
            Vector3 direction = vers / d, la = ici + direction * l, lelong, autre;
            // Écartée de sa ligne par un contournement, elle ne coupe pas pour autant par une parcelle : elle longe la rue.
            if (ville != null && !SurUneRue(ville, la) && SurUneRue(ville, ici) && SurUneRue(ville, point))
            {
                Vector3 selonX = ici + new Vector3(Mathf.Sign(vers.x) * Mathf.Min(l, Mathf.Abs(vers.x)), 0f, 0f);
                Vector3 selonZ = ici + new Vector3(0f, 0f, Mathf.Sign(vers.z) * Mathf.Min(l, Mathf.Abs(vers.z)));
                bool parX = Mathf.Abs(vers.x) > 0.01f && SurUneRue(ville, selonX), parZ = Mathf.Abs(vers.z) > 0.01f && SurUneRue(ville, selonZ);
                if (parX && (!parZ || Mathf.Abs(vers.x) >= Mathf.Abs(vers.z))) la = selonX;
                else if (parZ) la = selonZ;
                direction = (la - ici).sqrMagnitude > 0.000001f ? (la - ici).normalized : direction;
            }
            Circulation.Pas quoi = Circulation.Instance.PasDuPieton(ici, la, point, SurLeTrottoir(la), out lelong);
            if (quoi == Circulation.Pas.Libre)
            {
                ici = la;
                reste -= l;
                cap = direction;
                if ((point - ici).sqrMagnitude < 0.000001f) { atteint = true; break; }
                continue;
            }
            // Un grand pas (jeu accéléré) : on reprend à petits pas, pour se glisser entre deux voitures.
            if (!petit && l > 0.4f) { petit = true; continue; }
            if (quoi != Circulation.Pas.Contourner) break;
            // Elle garde le sens déjà pris, pour ne pas hésiter entre deux voitures.
            if (p.glisse != Vector3.zero && Mathf.Abs(Vector3.Dot(lelong, p.glisse)) > 0.7f) lelong = p.glisse;
            bool passe = false;
            for (int sens = 0; sens < 2 && !passe; sens++)
            {
                Vector3 deCote = ici + lelong * l;
                Vector2Int c = Placement.Case(deCote);
                // De côté, on reste dans la rue — ou sur la case où l'on est déjà (la cour d'un bâtiment, son parking).
                if (ville != null && (Reseau.EstRoute(ville.Map, c.x, c.y) || c == Placement.Case(ici))
                    && Circulation.Instance.PasDuPieton(ici, deCote, point, SurLeTrottoir(deCote), out autre) == Circulation.Pas.Libre)
                {
                    ici = deCote;
                    reste -= l;
                    cap = lelong;
                    p.glisse = lelong;
                    p.glisseEncore = 0.6f;
                    passe = true;
                }
                else lelong = -lelong;
            }
            if (!passe) break;
        }
        bloque = !atteint && (ici - depart).sqrMagnitude < 0.000001f;
        return ici;
    }

    /// <summary>
    /// Vrai si ce point est sur le trottoir : la bande qui longe un bord de case sans rue de l'autre côté, ou le coin
    /// d'un carrefour. Là, aucun véhicule ne gêne le passage.
    /// </summary>
    static bool SurLeTrottoir(Vector3 point)
    {
        Ville ville = GameManager.VilleActive;
        if (ville == null) return false;
        Vector2Int c = Placement.Case(point);
        Vector3 centre = Centre(c);
        float dx = point.x - centre.x, dz = point.z - centre.z;
        const float bord = Placement.TailleCase / 2f - 0.3f;
        bool auBordX = Mathf.Abs(dx) > bord, auBordZ = Mathf.Abs(dz) > bord;
        if (auBordX && auBordZ) return true;
        if (auBordX) return !Reseau.EstRoute(ville.Map, c.x + (dx > 0f ? 1 : -1), c.y);
        if (auBordZ) return !Reseau.EstRoute(ville.Map, c.x, c.y + (dz > 0f ? 1 : -1));
        return false;
    }

    /// <summary>Un pas vers un point, avec le balancement de la marche. Vrai quand le point est atteint.</summary>
    bool Avancer(Personne p, Vector3 point, float dt)
    {
        Vector3 versPoint = point - p.t.position;
        float distance = versPoint.magnitude;
        float allure = evenement == TypeEvenement.Incendie ? 1.8f : p.etat == Etat.VersLeRassemblement ? 1.6f : 1f;
        float pas = p.vitesse * allure * dt;
        bool atteint = distance <= pas;
        Vector3 suivant = atteint ? point : p.t.position + versPoint / distance * pas;

        // Les véhicules : on laisse passer celui qui arrive, on contourne celui qui est arrêté ou garé.
        if (p.glisseEncore > 0f) { p.glisseEncore -= dt; if (p.glisseEncore <= 0f) p.glisse = Vector3.zero; }
        if (Circulation.Instance != null && pas > 0f && distance > 0.001f && !p.surPlace)
        {
            bool arrive, bloque;
            Vector3 cap = versPoint;
            Vector3 ou = Cheminer(p, point, pas, ref cap, out arrive, out bloque);
            if (bloque && p.patience < PatienceDevantUnVehicule)
            {
                if (p.patience == 0f && Rapport != null) Rapport.pietonsQuiOntAttendu++;
                p.patience += Mathf.Min(dt, 0.5f);
                if (p.patience >= PatienceDevantUnVehicule && Rapport != null) Rapport.pietonsPasses++;
                Poser(p, 0f, 0f, 0f, 0f);
                return false;
            }
            if (!bloque)
            {
                p.patience = 0f;
                suivant = ou;
                atteint = arrive;
                versPoint = cap;
            }
        }
        p.t.position = suivant;
        if (distance > 0.05f)
            p.t.rotation = Quaternion.RotateTowards(p.t.rotation, Quaternion.LookRotation(Horizontal(versPoint)), 420f * dt);

        p.phase += p.vitesse * allure * dt * 1.7f;
        float balance = Mathf.Sin(p.phase);
        Poser(p, balance * 34f, -balance * 34f, -balance * 26f, balance * 26f);
        return atteint;
    }

    static void Poser(Personne p, float jambeG, float jambeD, float brasG, float brasD)
    {
        if (p.jambeG != null) p.jambeG.localRotation = Quaternion.Euler(jambeG, 0, 0);
        if (p.jambeD != null) p.jambeD.localRotation = Quaternion.Euler(jambeD, 0, 0);
        if (p.brasG != null) p.brasG.localRotation = Quaternion.Euler(brasG, 0, 0);
        if (p.brasD != null) p.brasD.localRotation = Quaternion.Euler(brasD, 0, 0);
    }

    void Arriver(Personne p, Ville ville)
    {
        if (Rapport != null) NoterLArrivee(p, ville);
        if (p.partie) { Retirer(p); return; }
        switch (p.etat)
        {
            case Etat.VersLeTravail:
                NoterLHeure(p);
                p.etat = Etat.AuTravail;
                p.dans = p.vers ?? p.h.Emploi;
                if (!Rester(p, ville, p.dans, false)) Retirer(p);
                break;
            case Etat.VersLaPromenade:
                p.etat = Etat.EnPromenade;
                p.dans = p.lieu;
                p.pause = p.devant ? Random.Range(18f, 32f) : Random.Range(10f, 24f);
                if (!Rester(p, ville, p.lieu, p.devant)) Retirer(p);
                break;
            case Etat.VersLeRassemblement:
                p.etat = Etat.AuRassemblement;
                p.dans = p.lieu;
                // Pas de place devant la porte : elle entre, et rentrera chez elle par le même chemin.
                if (!Rester(p, ville, p.lieu, true)) Retirer(p);
                break;
            case Etat.VersSaVoiture:
                // À la porte de son travail : elle y prend sa voiture.
                p.etat = Etat.AuTravail;
                p.dans = p.vers;
                Retirer(p);
                break;
            default:
                // Chez elle. (Si elle a déménagé pendant le trajet, elle repartira de là vers sa nouvelle adresse.)
                p.etat = Etat.ALaMaison;
                p.dans = p.vers ?? p.h.Logement;
                Retirer(p);
                break;
        }
    }

    /// <summary>
    /// Garde à vue une personne arrivée quelque part : à l'intérieur d'un lieu de plein air, ou devant la porte
    /// de n'importe quel bâtiment quand on s'y attroupe. Faux si elle doit disparaître à l'intérieur.
    /// </summary>
    bool Rester(Personne p, Ville ville, Amenagement lieu, bool devantLaPorte)
    {
        if (lieu == null || p.t == null) return false;
        if (!devantLaPorte && !EstDePleinAir(lieu)) return false;
        if (devantLaPorte && ville.PorteSurLaRue(lieu) == null) return false;
        p.surPlace = true;
        p.devant = devantLaPorte;
        p.ou = lieu;
        p.but = PointSurPlace(p, ville);
        p.geste = 0f;
        p.t.localScale = Vector3.one * Taille;
        return true;
    }

    /// <summary>Prochain point où aller sur place : dans l'emprise du lieu, ou sur le trottoir devant sa porte.</summary>
    Vector3 PointSurPlace(Personne p, Ville ville)
    {
        if (!p.devant) return PointDans(p.ou);
        int[] porte = ville.PorteSurLaRue(p.ou);
        if (porte == null) return p.t.position;
        Vector3 bord, dedans;
        Seuil(p.ou, new Vector2Int(porte[0], porte[1]), out bord, out dedans);
        Vector3 versLaRue = (bord - dedans).normalized;
        Vector3 leLong = Vector3.Cross(Vector3.up, versLaRue);
        // Une grève restée sans réponse : le piquet déborde sur la chaussée, les véhicules doivent le laisser passer.
        bool deborde = ville.GreveDeborde && p.etat == Etat.AuRassemblement && !(p.ou is BatimentAdministratif);
        // On ne se plante pas dans une voiture garée : quelques essais, puis le trottoir, où il n'y en a jamais.
        for (int essai = 0; essai < 8; essai++)
        {
            Vector3 point = deborde ? bord + versLaRue * Random.Range(1.2f, 6.5f) + leLong * Random.Range(-7f, 7f)
                : bord + versLaRue * Random.Range(-0.3f, 1.3f) + leLong * Random.Range(-6f, 6f);
            if (Circulation.Instance == null || Circulation.Instance.PlaceLibre(point)) return point;
        }
        return bord + versLaRue * Random.Range(-0.45f, -0.1f) + leLong * Random.Range(-6f, 6f);
    }

    /// <summary>
    /// Met à vue, dans un lieu de plein air, une personne qui s'y trouve déjà. « parLaPorte » : elle vient d'arriver
    /// (en voiture), on la voit passer la porte et rejoindre son poste à pied.
    /// </summary>
    void SInstaller(Personne p, Ville ville, Amenagement lieu, bool parLaPorte)
    {
        if (p.t != null || !EstDePleinAir(lieu) || !lieu.EstConnecte || visibles >= MaxVisibles) return;
        int[] porte = parLaPorte ? ville.PorteSurLaRue(lieu) : null;
        Apparaitre(p);
        if (porte != null)
        {
            Vector3 bord, dedans;
            Seuil(lieu, new Vector2Int(porte[0], porte[1]), out bord, out dedans);
            p.t.position = bord;
            p.t.rotation = Quaternion.LookRotation(Horizontal(dedans - bord));
        }
        else
        {
            p.t.position = PointDans(lieu);
            p.t.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }
        Rester(p, ville, lieu, false);
    }

    /// <summary>Le point de la parcelle le plus proche de « pos » (lui-même s'il est dedans), à une marge du bord.</summary>
    static Vector3 DansLEmprise(Amenagement a, Vector3 pos)
    {
        float t = Placement.TailleCase, marge = 0.45f;
        pos.x = Mathf.Clamp(pos.x, a.PosX * t + marge, (a.PosX + a.Taille) * t - marge);
        pos.z = Mathf.Clamp(pos.z, a.PosY * t + marge, (a.PosY + a.Taille) * t - marge);
        return pos;
    }

    /// <summary>
    /// Un bâtiment vient d'être déplacé : ceux qu'on voit s'y activer le suivent, ceux qui marchaient vers lui
    /// reprennent leur chemin vers sa nouvelle porte.
    /// </summary>
    public void BatimentDeplace(Amenagement a, Vector3 delta)
    {
        Ville ville = GameManager.VilleActive;
        if (ville == null) return;
        foreach (Personne p in personnes.Values)
        {
            if (p.t == null) continue;
            if (p.surPlace && p.ou == a)
            {
                p.t.position = p.devant ? p.t.position + delta : DansLEmprise(a, p.t.position + delta);
                p.but = PointSurPlace(p, ville);
                p.geste = 0f;
            }
            else if (!p.surPlace && p.vers == a && p.points != null) Reprendre(p, ville);
        }
    }

    /// <summary>À l'intérieur d'un bâtiment, hors de vue et libre de son temps : chez elle, ou en sortie dans un lieu fermé.</summary>
    static bool Dedans(Personne p)
    {
        return p.t == null && !p.partie && p.dans != null && (p.etat == Etat.ALaMaison || (p.etat == Etat.EnPromenade && p.pause > 0f));
    }

    /// <summary>Vrai tant que cette personne se trouve dans ce bâtiment, hors de vue (voir <see cref="Scenes"/>).</summary>
    public bool EstDedans(Habitant h, Amenagement a)
    {
        Personne p;
        return h != null && a != null && personnes.TryGetValue(h.Cle, out p) && p.dans == a && Dedans(p);
    }

    /// <summary>Les personnes qui se trouvent dans chaque bâtiment, hors de vue : ce sont elles que l'on verra dans sa cour ou sa piscine.</summary>
    public void Interieurs(Dictionary<Amenagement, List<Habitant>> sortie)
    {
        foreach (List<Habitant> l in sortie.Values) l.Clear();
        foreach (Personne p in liste)
        {
            if (!Dedans(p) || !Scenes.AUnPlan(p.dans)) continue;
            List<Habitant> l;
            if (!sortie.TryGetValue(p.dans, out l)) sortie[p.dans] = l = new List<Habitant>();
            l.Add(p.h);
        }
    }

    /// <summary>Ce que les personnes suivies attendent en ce moment pour pouvoir partir, par motif.</summary>
    public void CompterLesAttentes(Dictionary<string, int> compte)
    {
        foreach (Personne p in personnes.Values)
        {
            if (p.attend == null) continue;
            int n;
            compte.TryGetValue(p.attend, out n);
            compte[p.attend] = n + 1;
        }
    }

    static Vector3 PointDans(Amenagement a)
    {
        if (a.AUneZone)
        {
            float x, z;
            a.PointRelatif(0, Random.Range(a.ZoneLateralMin, a.ZoneLateralMax), Random.Range(a.ZoneProfondeurMin, a.ZoneProfondeurMax), out x, out z);
            return new Vector3(x, Hauteur + 0.1f, z);
        }
        float t = Placement.TailleCase, marge = 1.6f;
        return new Vector3(Random.Range(a.PosX * t + marge, (a.PosX + a.Taille) * t - marge), Hauteur + 0.1f, Random.Range(a.PosY * t + marge, (a.PosY + a.Taille) * t - marge));
    }

    /// <summary>Sur place, à vue : on va d'un point à un autre et on s'y affaire un moment (ou on y flâne, dans un parc).</summary>
    void SActiver(Personne p, Ville ville, float heure, float dt)
    {
        if (p.t == null || !ville.Amenagements.Contains(p.ou)) { Retirer(p); return; }
        // Qui s'active dans un lieu reste sur sa parcelle : jamais un pied sur la case voisine.
        if (!p.devant) p.t.position = DansLEmprise(p.ou, p.t.position);
        p.age += dt;
        p.t.localScale = Vector3.one * Taille * Mathf.Clamp01(p.age / 0.35f);

        // L'heure de partir : fin de la journée de travail, de la grève ou de la promenade. Si elle ne peut pas
        // partir tout de suite, elle reste là où on la voit et réessaie quelques secondes plus tard.
        bool peutEssayer = Time.time >= p.prochainEssai;
        if (p.etat == Etat.AuTravail)
        {
            if (evenement == TypeEvenement.Greve && p.h.Emploi != null)
            {
                // La grève éclate pendant qu'elle travaille à vue : elle lâche l'ouvrage et va tenir le piquet à la porte.
                p.etat = Etat.AuRassemblement;
                p.lieu = p.ou;
                if (!Rester(p, ville, p.ou, true)) { p.etat = Etat.AuTravail; Retirer(p); }
                return;
            }
            bool heureDeTravail = p.h.Emploi == p.ou && heure >= p.depart && heure < p.retour;
            if (!heureDeTravail && peutEssayer)
            {
                if (Partir(p, ville, p.ou, p.h.Logement, Etat.VersLaMaison, MarcheMax)) return;
                // Trop loin pour rentrer à pied : elle rejoint la porte, où elle prendra sa voiture.
                if (p.refus == Refus.Loin) { VersLaPorte(p, ville); return; }
                p.prochainEssai = Time.time + 3f;
            }
        }
        else if (p.etat == Etat.AuRassemblement)
        {
            // La manifestation dure tant que dure la grève.
            if (evenement != TypeEvenement.Greve && peutEssayer)
            {
                if (Partir(p, ville, p.ou, p.h.Logement, Etat.VersLaMaison, MarcheMax)) return;
                if (p.refus == Refus.Loin) { p.dans = p.ou; Retirer(p); return; }
                p.prochainEssai = Time.time + 3f;
            }
        }
        else if (p.etat == Etat.EnPromenade)
        {
            p.pause -= dt;
            if (p.pause <= 0f && peutEssayer)
            {
                if (Partir(p, ville, p.ou, p.h.Logement, Etat.RetourDePromenade, PromenadeMax + 10)) return;
                if (p.refus == Refus.Loin)
                {
                    if (p.devant) { p.dans = p.ou; Retirer(p); }
                    else { VersLaPorte(p, ville); p.etat = Etat.VersSaVoiture; }
                    return;
                }
                p.prochainEssai = Time.time + 3f;
            }
        }
        else { Retirer(p); return; }

        if (p.geste > 0f)
        {
            p.geste -= dt;
            p.phase += dt * 5f;
            float va = Mathf.Sin(p.phase);
            if (p.etat == Etat.AuTravail)
            {
                // Au travail : penché sur l'ouvrage, les bras qui vont et viennent.
                Poser(p, 0f, 0f, -62f + va * 26f, -62f - va * 26f);
            }
            else if (p.etat == Etat.AuRassemblement)
            {
                // En grève : le poing levé, face au bâtiment.
                Poser(p, 0f, 0f, -165f + va * 18f, -20f);
                Regarder(p, Placement.CentreEmprise(p.ou, Hauteur), dt);
            }
            else if (p.devant)
            {
                // Dans la foule d'un festival ou d'une visite : on applaudit, tourné vers le lieu.
                Poser(p, 0f, 0f, -110f + va * 22f, -110f - va * 22f);
                Regarder(p, Placement.CentreEmprise(p.ou, Hauteur), dt);
            }
            else Poser(p, 0f, 0f, 0f, 0f);
            if (p.geste <= 0f) p.but = PointSurPlace(p, ville);
        }
        else if (Avancer(p, p.but, dt)) p.geste = Random.Range(3f, 7f);
    }

    static void Regarder(Personne p, Vector3 point, float dt)
    {
        Vector3 vers = Horizontal(point - p.t.position);
        p.t.rotation = Quaternion.RotateTowards(p.t.rotation, Quaternion.LookRotation(vers), 240f * dt);
    }

    void Retirer(Personne p)
    {
        p.surPlace = false;
        p.ou = null;
        if (p.t == null) return;
        Destroy(p.t.gameObject);
        p.t = null;
        visibles--;
    }

    #endregion

    #region Contrôle des essais automatiques

    static string Ou(Personne p)
    {
        return p.h.Nom + " (" + p.etat + (p.t != null ? ", en " + Placement.Case(p.t.position) : "") + ")";
    }

    /// <summary>Au moment d'entrer quelque part : on compte l'entrée et on regarde si elle a un sens.</summary>
    void NoterLArrivee(Personne p, Ville ville)
    {
        if (p.vers == null || p.t == null || p.etat == Etat.VersSaVoiture) return;
        // Arrivée normale : au bout du trajet. Sinon la rue a été démolie en route.
        bool auBout = p.prochain > p.bordDArrivee;
        if (!auBout) { Rapport.Noter("trajet interrompu : la rue a disparu en route", Ou(p)); return; }
        RapportEssai.Compter(Rapport.entrees, p.vers.NomAffiche);

        float heure = Ambiance.Heure;
        if (p.etat == Etat.VersLeTravail && !(heure >= p.depart && heure < p.retour))
            Rapport.Noter("arrive au travail après la fin de sa journée (trajet de " + (p.casesDuTrajet / 10 * 10) + " cases et plus)", Ou(p) + " vers " + p.vers.NomAffiche);

        // Un obstacle du modèle juste devant la porte (clôture, mur) ?
        if (p.bordDArrivee + 1 < p.points.Count && p.prochain >= p.points.Count)
        {
            Vector3 bord = p.points[p.bordDArrivee], dedans = p.points[p.bordDArrivee + 1];
            AmenagementPrefab modele = AmenagementPrefab.Trouver(p.vers);
            RaycastHit touche;
            Vector3 direction = (dedans - bord).normalized;
            // On ne signale que ce qui barre le chemin nettement avant la porte (les volumes de collision des vieux
            // modèles sont grossiers et englobent perrons et auvents) : s'arrêter contre la façade, c'est entrer.
            float jusquALaPorte = Vector3.Distance(bord, dedans) + 0.3f;
            if (modele != null && Physics.Raycast(bord + Vector3.up * 1.0f - direction * 0.3f, direction, out touche, Mathf.Max(0.1f, jusquALaPorte - 2.6f), ~(1 << 2))
                && touche.collider.GetComponentInParent<AmenagementPrefab>() == modele && touche.collider.GetComponentInParent<Passant>() == null)
                Rapport.Noter("obstacle du modèle devant l'entrée de « " + p.vers.NomAffiche + " »", "pièce « " + touche.collider.name + " » à " + touche.distance.ToString("0.0") + " du bord de la rue");
        }
    }

    /// <summary>Passe tous les habitants en revue et note ce qui ne devrait pas arriver.</summary>
    void Controler(Ville ville, float heure, float dt)
    {
        RapportEssai r = Rapport;
        r.maxSuivis = Mathf.Max(r.maxSuivis, liste.Count);
        r.maxVisibles = Mathf.Max(r.maxVisibles, visibles);
        int surPlace = 0, attroupes = 0, comptes = 0;
        foreach (Personne p in liste)
        {
            if (p.t != null) comptes++;
            if (p.surPlace) { surPlace++; if (p.devant) attroupes++; }

            if (p.t != null)
            {
                Vector3 pos = p.t.position;
                if (float.IsNaN(pos.x) || float.IsNaN(pos.z)) { r.Noter("position invalide", Ou(p)); continue; }
                Vector2Int c = Placement.Case(pos);
                bool dansLaCarte = c.x >= 0 && c.y >= 0 && c.x < ville.Map.Taille && c.y < ville.Map.Taille;
                Amenagement sous = dansLaCarte ? ville.Map.Carte[c.y, c.x] : null;

                if (!p.surPlace && Circulation.Instance != null)
                {
                    // En marche : jamais dans la carrosserie d'un véhicule, qu'il roule ou qu'il soit garé.
                    r.secondesDeMarche += dt;
                    string detail;
                    int vehicule = Circulation.Instance.VehiculeSur(pos, out detail);
                    p.dansUnVehicule = vehicule != 0 ? p.dansUnVehicule + Mathf.Min(dt, 0.5f) : 0f;
                    if (vehicule != 0) r.secondesDePietonDansUnVehicule += dt;
                    if (p.dansUnVehicule > 0.3f && !p.signaleeDansUnVehicule)
                    {
                        p.signaleeDansUnVehicule = true;
                        r.Noter(vehicule == 2 ? "piéton qui traverse une voiture garée" : "piéton qui traverse un véhicule en route", Ou(p) + ", point " + p.prochain + "/" + p.points.Count + ", " + detail
                            + ", patience " + p.patience.ToString("0.0") + ", glisse " + p.glisse + ", pas de " + (pos - p.dernierePosition).magnitude.ToString("0.00") + ", vers " + (p.prochain < p.points.Count ? (p.points[p.prochain] - pos).ToString() : "-")
                            + ", de « " + (p.de != null ? p.de.Nom : "-") + " » à « " + (p.vers != null ? p.vers.Nom : "-") + " », départ " + (p.points.Count > 0 ? p.points[0].ToString("0") : "-") + ", âge " + p.age.ToString("0.0"));
                    }
                }
                if (!p.surPlace)
                {
                    // En marche : elle doit avancer, rester sur la rue ou sur les parcelles de départ et d'arrivée, et finir par arriver.
                    p.dureeDeMarche += dt;
                    // Une image très longue (le jeu qui hoquette) ne doit pas compter pour plusieurs secondes d'immobilité.
                    p.immobile = Vector3.Distance(pos, p.dernierePosition) < 0.02f ? p.immobile + Mathf.Min(dt, 0.5f) : 0f;
                    if (!p.signalee)
                    {
                        if (p.immobile > 5f)
                        {
                            p.signalee = true;
                            r.Noter("bloqué en marchant", Ou(p) + " de " + (p.de != null ? p.de.NomAffiche : "?") + " vers " + (p.vers != null ? p.vers.NomAffiche : "?")
                                + ", point " + p.prochain + "/" + p.points.Count + " (arrivée au rang " + p.bordDArrivee + "), à " + (p.prochain < p.points.Count ? Vector3.Distance(pos, p.points[p.prochain]).ToString("0.00") : "?")
                                + " du point, vitesse " + p.vitesse.ToString("0.0") + ", devant " + p.devant + ", événement " + evenement
                                + ", trace " + p.trace + ", dt " + dt.ToString("0.000") + ", échelle " + p.t.localScale.x.ToString("0.00") + ", âge " + p.age.ToString("0.0") + ", surPlaceDepuis " + p.surPlaceDepuis.ToString("0.0") + ", actif " + p.t.gameObject.activeInHierarchy);
                        }
                        else if (p.dureeDeMarche > 170f) { p.signalee = true; r.Noter("trajet interminable (plus de 170 s)", Ou(p) + ", " + p.casesDuTrajet + " cases"); }
                        else if (!dansLaCarte) { p.signalee = true; r.Noter("sort de la carte", Ou(p)); }
                        else if (!(sous is Route) && sous != p.de && sous != p.vers)
                        {
                            p.signalee = true;
                            r.Noter(sous == null ? "marche hors de la rue, sur le terrain nu" : "traverse le bâtiment « " + sous.NomAffiche + " »",
                                Ou(p) + " de " + (p.de != null ? p.de.NomAffiche : "?") + " vers " + (p.vers != null ? p.vers.NomAffiche : "?") + ", point " + p.prochain + "/" + p.points.Count);
                        }
                    }
                }
                else if (p.ou != null && !p.signalee)
                {
                    if (p.devant)
                    {
                        if (!(sous is Route) && sous != p.ou) { p.signalee = true; r.Noter(sous == null ? "attroupé hors de la rue, sur le terrain nu" : "attroupé dans le bâtiment « " + sous.NomAffiche + " »", Ou(p) + " devant " + p.ou.NomAffiche); }
                    }
                    else if (sous != p.ou) { p.signalee = true; r.Noter("s'active hors de l'emprise de son lieu", Ou(p) + " à " + p.ou.NomAffiche); }
                }
                p.dernierePosition = pos;
            }

            // États qui n'ont pas de sens s'ils durent.
            bool incoherent = false;
            string quoi = null;
            Amenagement abri = Abri(p);
            if (abri != null && !ville.Amenagements.Contains(abri)) { incoherent = true; quoi = "à l'intérieur d'un bâtiment démoli"; }
            else if (abri != null && !abri.EstConnecte) { incoherent = true; quoi = "à l'intérieur d'un bâtiment qui n'est plus relié (« " + abri.NomAffiche + " »)"; }
            else if (p.attend != null) { }
            else if (evenement == TypeEvenement.Greve && p.etat == Etat.AuTravail && p.h.Emploi != null) { incoherent = true; quoi = "au travail en pleine grève"; }
            else if (p.surPlace && p.t == null) { incoherent = true; quoi = "à vue sur place sans modèle"; }
            else if (p.etat == Etat.AuTravail && p.h.Emploi == null) { incoherent = true; quoi = "au travail sans emploi"; }
            p.incoherence = incoherent ? p.incoherence + dt : 0f;
            // Un recensement par mois remet les choses d'aplomb : on ne signale que ce qui dure plus d'un mois et demi.
            if (p.incoherence > 23f) { p.incoherence = -400f; r.Noter(quoi, Ou(p)); }
        }
        if (comptes != visibles) r.Noter("le compte des personnes visibles est faux", comptes + " modèles pour " + visibles + " comptés");
        r.maxSurPlace = Mathf.Max(r.maxSurPlace, surPlace);
        if (evenement != TypeEvenement.Aucun)
        {
            string nom = evenement.ToString();
            int deja;
            r.foules.TryGetValue(nom, out deja);
            r.foules[nom] = Mathf.Max(deja, attroupes);
        }
        foreach (KeyValuePair<Amenagement, Lanterne> l in lanternes)
            if (l.Value.allumee && !l.Key.EstConnecte) r.Noter("lanterne allumée sur un bâtiment non relié", l.Key.NomAffiche);

        // Tournée d'essai : de temps en temps, quelqu'un qui est chez lui va visiter un type de bâtiment où personne
        // n'est encore entré à pied, pour que toutes les portes de la ville soient essayées pendant la partie.
        if (Time.time < prochaineTournee) return;
        prochaineTournee = Time.time + 2.5f;
        foreach (Amenagement a in ville.Amenagements)
        {
            if (a is Route || !a.EstConnecte || r.entrees.ContainsKey(a.NomAffiche) || tournee.Contains(a)) continue;
            foreach (Personne p in liste)
            {
                if (p.etat != Etat.ALaMaison || p.t != null || p.h.Logement == a) continue;
                if (p.h.Emploi != null && heure >= p.depart - 0.2f && heure < p.retour) continue;
                if (Ville.Distance(p.h.Logement.PosX, p.h.Logement.PosY, p.h.Logement.Taille, a) > MarcheMax / 2) continue;
                if (!Partir(p, ville, p.h.Logement, a, Etat.VersLaPromenade, MarcheMax)) continue;
                p.lieu = a;
                p.motif = "une visite";
                p.devant = false;
                tournee.Add(a);
                RapportEssai.Compter(r.sorties, "une visite d'essai (" + Fiche.NomClasse(p.h.Classe) + ")");
                return;
            }
        }
    }

    float prochaineTournee;
    readonly HashSet<Amenagement> tournee = new HashSet<Amenagement>();

    /// <summary>Une personne visible prise au hasard, pour une capture (ou null).</summary>
    public Transform UnePersonneVisible(bool attroupee)
    {
        Transform choisie = null;
        int vus = 0;
        foreach (Personne p in liste)
        {
            if (p.t == null || p.age < 1.5f || (attroupee && !(p.surPlace && p.devant))) continue;
            if (Random.Range(0, ++vus) == 0) choisie = p.t;
        }
        return choisie;
    }

    #endregion

    #region Lanternes d'entrée

    /// <summary>Bâtiment où se trouve une personne que l'on ne voit pas, ou null.</summary>
    static Amenagement Abri(Personne p)
    {
        if (p.t != null || p.partie) return null;
        if (p.etat == Etat.EnVoitureVersLeTravail || p.etat == Etat.EnVoitureVersLaMaison || p.etat == Etat.EnVoitureVersLaSortie) return null;
        return p.dans;
    }

    /// <summary>
    /// Une lanterne marque l'entrée de chaque bâtiment relié ; elle est allumée tant qu'une personne suivie
    /// se trouve à l'intérieur : on voit d'un coup d'œil où sont les gens que l'on ne voit pas.
    /// </summary>
    void Eclairer(Ville ville)
    {
        if (lampeAllumee == null)
        {
            lampeAllumee = new Material(Shader.Find("Sprites/Default"));
            lampeAllumee.color = new Color(1f, 0.86f, 0.38f);
            lampeEteinte = Silhouette.Materiau(new Color(0.34f, 0.34f, 0.36f));
            poteau = Silhouette.Materiau(new Color(0.20f, 0.20f, 0.23f));
        }

        presents.Clear();
        foreach (Personne p in liste)
        {
            Amenagement abri = Abri(p);
            if (abri == null) continue;
            int n;
            presents.TryGetValue(abri, out n);
            presents[abri] = n + 1;
        }

        HashSet<Amenagement> vus = new HashSet<Amenagement>();
        foreach (Amenagement a in ville.Amenagements)
        {
            if (a is Route) continue;
            int[] porte = ville.PorteSurLaRue(a);
            if (porte == null) continue;
            vus.Add(a);
            Lanterne l;
            if (!lanternes.TryGetValue(a, out l))
            {
                l = new Lanterne();
                l.t = new GameObject("Lanterne").transform;
                l.t.SetParent(racineLanternes, false);
                l.enLot = Lots.Actif;
                if (!l.enLot)
                {
                    Bloc(l.t, new Vector3(0, 1.9f, 0), new Vector3(0.22f, 3.8f, 0.22f), poteau);
                    l.lampe = Bloc(l.t, new Vector3(0, 4.25f, 0), new Vector3(0.95f, 0.9f, 0.95f), lampeEteinte);
                    Bloc(l.t, new Vector3(0, 4.8f, 0), new Vector3(1.25f, 0.2f, 1.25f), poteau);
                }
                lanternes[a] = l;
            }
            // À droite de la porte en entrant, au ras de la parcelle : elle suit le bâtiment s'il est tourné.
            Vector3 bord, dedans;
            Seuil(a, new Vector2Int(porte[0], porte[1]), out bord, out dedans);
            Vector3 versLInterieur = (dedans - bord).normalized;
            Vector3 place = bord + versLInterieur * 0.9f + Vector3.Cross(Vector3.up, versLInterieur) * 1.7f;
            bool allumee = a.EstConnecte && presents.ContainsKey(a);
            if (l.enLot)
            {
                // Le poteau et son chapeau ne sont reposés que si la lanterne bouge ; la lampe, que si elle change d'état.
                bool deplacee = !l.posee || (place - l.t.position).sqrMagnitude > 0.0001f;
                if (deplacee)
                {
                    l.t.position = place;
                    Lots.Retirer(l);
                    Lots.Poser(l, poteau, Lots.Cube, Matrix4x4.TRS(place + new Vector3(0, 1.9f, 0), Quaternion.identity, new Vector3(0.22f, 3.8f, 0.22f)));
                    Lots.Poser(l, poteau, Lots.Cube, Matrix4x4.TRS(place + new Vector3(0, 4.8f, 0), Quaternion.identity, new Vector3(1.25f, 0.2f, 1.25f)));
                }
                if (deplacee || allumee != l.allumee)
                {
                    l.allumee = allumee;
                    Lots.Retirer(l.cleDeLaLampe);
                    Lots.Poser(l.cleDeLaLampe, allumee ? lampeAllumee : lampeEteinte, Lots.Cube, Matrix4x4.TRS(place + new Vector3(0, 4.25f, 0), Quaternion.identity, new Vector3(0.95f, 0.9f, 0.95f)));
                }
                l.posee = true;
                continue;
            }
            l.t.position = place;
            if (allumee != l.allumee || l.lampe.sharedMaterial == null)
            {
                l.allumee = allumee;
                l.lampe.sharedMaterial = allumee ? lampeAllumee : lampeEteinte;
            }
        }

        // Bâtiments démolis ou qui n'ont plus de porte sur la rue : leur lanterne s'en va.
        List<Amenagement> partis = null;
        foreach (Amenagement a in lanternes.Keys)
            if (!vus.Contains(a)) (partis ?? (partis = new List<Amenagement>())).Add(a);
        if (partis != null)
            foreach (Amenagement a in partis)
            {
                Lots.Retirer(lanternes[a]);
                Lots.Retirer(lanternes[a].cleDeLaLampe);
                Destroy(lanternes[a].t.gameObject);
                lanternes.Remove(a);
            }
    }

    static MeshRenderer Bloc(Transform parent, Vector3 centre, Vector3 taille, Material materiau)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.layer = 2;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.transform.localScale = taille;
        MeshRenderer rendu = go.GetComponent<MeshRenderer>();
        rendu.sharedMaterial = materiau;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return rendu;
    }

    #endregion

    #region Fiche d'une personne

    /// <summary>Passant sous la souris, ou null.</summary>
    public static Passant SousLaSouris()
    {
        if (Camera.main == null || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())) return null;
        RaycastHit touche;
        if (!Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out touche, 5000f, ~(1 << 2))) return null;
        return touche.collider.GetComponentInParent<Passant>();
    }

    public void Montrer(Habitant h)
    {
        Personne p;
        if (h == null || !personnes.TryGetValue(h.Cle, out p)) { Cacher(); return; }
        suivie = p;
        if (panneau == null && InterfaceJeu.Instance != null)
        {
            panneau = UiRuntime.CreerPanneau(InterfaceJeu.Instance.Racine, "FichePassant", UiRuntime.Fond, 16);
            UiRuntime.Placer(panneau, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 130), new Vector2(470, 172));
            textePanneau = UiRuntime.CreerTexte(panneau, "Texte", "", 17, TextAnchor.UpperLeft, UiRuntime.Clair);
            UiRuntime.Etirer(textePanneau.rectTransform, 16, 12);
            panneau.GetComponent<Image>().raycastTarget = false;
        }
        if (repere == null)
        {
            // Un petit repère rouge au-dessus de la personne suivie.
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "RepereDuPassant";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(racine, false);
            go.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);
            go.GetComponent<MeshRenderer>().sharedMaterial = Silhouette.Materiau(UiRuntime.Rouge);
            repere = go.transform;
        }
    }

    public void Cacher()
    {
        suivie = null;
        if (panneau != null) panneau.gameObject.SetActive(false);
        if (repere != null) repere.gameObject.SetActive(false);
    }

    /// <summary>
    /// Suit une personne visible (captures automatiques) : de préférence une qui s'active sur place si on le
    /// demande, sinon celle qui a le plus de chemin devant elle.
    /// </summary>
    public Transform SuivreUnPassant(bool surPlace = false)
    {
        Personne choisie = null;
        foreach (Personne p in liste)
        {
            if (p.t == null || p.age < 2f || p.surPlace != surPlace) continue;
            if (surPlace) { choisie = p; break; }
            if (choisie == null || p.points.Count - p.prochain > choisie.points.Count - choisie.prochain) choisie = p;
        }
        if (choisie == null) return null;
        Montrer(choisie.h);
        return choisie.t;
    }

    /// <summary>
    /// Pour les captures automatiques : envoie une personne travailler dans le premier lieu de plein air de la
    /// ville (le temps d'un mois, jusqu'au prochain recensement) et la suit. Null s'il n'y a ni lieu ni personne.
    /// </summary>
    public Transform EssaiDeTravailDehors(Ville ville)
    {
        Amenagement lieu = null;
        foreach (Amenagement a in ville.Amenagements)
            if (a.EstConnecte && a is Primaire) { lieu = a; break; }
        if (lieu == null) return null;
        foreach (Personne p in liste)
        {
            if (p.t != null) continue;
            p.h.Emploi = lieu;
            p.etat = Etat.AuTravail;
            p.enVoiture = false;
            p.dans = lieu;
            SInstaller(p, ville, lieu, false);
            if (p.t == null) return null;
            p.age = 2f;
            Montrer(p.h);
            return p.t;
        }
        return null;
    }

    string EnCeMoment(Personne p)
    {
        string presse = evenement == TypeEvenement.Incendie && p.t != null && !p.surPlace ? " en pressant le pas : il y a le feu en ville" : "";
        string enScene = Scenes.Instance != null ? Scenes.Instance.Occupation(p.h) : null;
        if (enScene != null && p.dans != null) return (p.dans == p.h.Logement ? "chez elle, " : "à « " + p.dans.NomAffiche + " », ") + enScene;
        if (p.attend != null && p.t == null && p.dans != null) return "à « " + p.dans.NomAffiche + " », " + p.attend;
        switch (p.etat)
        {
            case Etat.VersSaVoiture: return "rejoint sa voiture";
            case Etat.VersLeTravail: return "va au travail à pied (" + p.casesDuTrajet + " cases)" + presse;
            case Etat.AuTravail:
                if (p.surPlace) return "au travail, on la voit sur place";
                return p.enVoiture ? "au travail, à l'intérieur ; venue en voiture ce matin" : "au travail, à l'intérieur";
            case Etat.VersLaMaison: return "rentre à la maison à pied" + presse;
            case Etat.EnVoitureVersLeTravail: return "va au travail en voiture (" + p.casesDuTrajet + " cases, trop loin à pied)";
            case Etat.EnVoitureVersLaMaison: return "rentre à la maison en voiture";
            case Etat.EnVoitureVersLaSortie: return "sort ce soir en voiture" + (p.lieu != null ? " : « " + p.lieu.NomAffiche + " »" : "");
            case Etat.VersLaPromenade: return "sort" + (p.motif != null ? " pour " + p.motif : " se promener") + ", vers « " + p.lieu.NomAffiche + " »" + presse;
            case Etat.EnPromenade:
                if (p.devant) return "dans la foule devant « " + p.lieu.NomAffiche + " »" + (p.motif != null ? " (" + p.motif + ")" : "");
                return (p.surPlace ? "flâne à « " : "se détend à « ") + p.lieu.NomAffiche + " »" + (p.motif != null ? " (" + p.motif + ")" : "");
            case Etat.RetourDePromenade: return "rentre de sa sortie" + presse;
            case Etat.VersLeRassemblement: return p.lieu is BatimentAdministratif ? "en grève : va manifester devant la mairie" : "en grève : rejoint le piquet devant « " + p.lieu.NomAffiche + " »";
            case Etat.AuRassemblement: return p.lieu is BatimentAdministratif ? "en grève : manifeste devant la mairie" : "en grève : tient le piquet devant « " + p.lieu.NomAffiche + " »";
            default:
                if (evenement == TypeEvenement.Greve && p.h.Emploi != null) return "en grève, à la maison";
                return "à la maison";
        }
    }

    void RafraichirLePanneau(Ville ville)
    {
        if (suivie == null || panneau == null) return;
        Habitant h = suivie.h;
        float bonheur = h.Classe == ClasseSocial.aisee ? ville.BonheurAisee : h.Classe == ClasseSocial.moyenne ? ville.BonheurMoyenne : ville.BonheurOuvriere;
        Logement logement = h.Logement as Logement;
        float agrement = logement != null ? logement.Agrement : 0f;
        Color teinte = bonheur >= 60f ? UiRuntime.Vert : bonheur >= Equilibrage.BonheurDepart ? UiRuntime.Orange : UiRuntime.Rouge;

        textePanneau.text = "<b><size=22>" + h.Nom + "</size></b>   <color=" + UiRuntime.Hex(UiRuntime.Gris) + ">classe " + Fiche.NomClasse(h.Classe) + "</color>\n"
            + "Habite : " + h.Logement.NomAffiche + "\n"
            + (h.Emploi != null ? "Travaille : " + h.Emploi.NomAffiche : "<color=" + UiRuntime.Hex(UiRuntime.Orange) + ">Sans emploi</color> : aucun poste libre pour sa classe") + "\n"
            + "En ce moment : " + EnCeMoment(suivie) + "\n"
            + (string.IsNullOrEmpty(h.Histoire) ? "" : "Parcours : " + h.Histoire + "\n")
            + "Moral de sa classe : <color=" + UiRuntime.Hex(teinte) + ">" + Texte.Pourcent(bonheur) + "</color>   ·   son quartier : " + (agrement >= 0 ? "+" : "") + agrement.ToString("0") + " (" + Fiche.NomAgrement(agrement) + ")";
        panneau.gameObject.SetActive(true);

        // Dans la rue, ou en scène dans la cour ou la piscine d'un bâtiment.
        Transform vue = suivie.t != null ? suivie.t : Scenes.Instance != null ? Scenes.Instance.Figure(h) : null;
        bool visible = vue != null;
        repere.gameObject.SetActive(visible);
        if (visible)
        {
            repere.position = vue.position + Vector3.up * (4.4f + 0.3f * Mathf.Sin(Time.unscaledTime * 3f));
            repere.rotation = Quaternion.Euler(45f, Time.unscaledTime * 90f, 45f);
        }
    }

    #endregion
}

/// <summary>
/// Le modèle d'un passant, fait de quelques boîtes : assez pour lire une silhouette qui marche, dans le
/// style à facettes du jeu. La tenue dit la classe : casque et bleu de travail, chemise de couleur, ou costume.
/// </summary>
public static class Silhouette
{
    static readonly Dictionary<Color, Material> materiaux = new Dictionary<Color, Material>();
    static readonly Color[] peaux = { new Color(0.93f, 0.78f, 0.65f), new Color(0.80f, 0.60f, 0.45f), new Color(0.58f, 0.40f, 0.29f), new Color(0.97f, 0.84f, 0.72f) };
    static readonly Color[] chemises = { new Color(0.80f, 0.30f, 0.25f), new Color(0.25f, 0.50f, 0.70f), new Color(0.90f, 0.72f, 0.28f), new Color(0.38f, 0.62f, 0.40f), new Color(0.88f, 0.86f, 0.80f), new Color(0.62f, 0.38f, 0.62f) };
    static readonly Color[] pantalons = { new Color(0.22f, 0.24f, 0.32f), new Color(0.36f, 0.30f, 0.24f), new Color(0.30f, 0.34f, 0.38f) };

    public static Material Materiau(Color couleur)
    {
        Material m;
        if (materiaux.TryGetValue(couleur, out m) && m != null) return m;
        m = new Material(Shader.Find("Standard"));
        m.color = couleur;
        m.SetFloat("_Glossiness", 0f);
        materiaux[couleur] = m;
        return m;
    }

    static Transform Boite(Transform parent, string nom, Vector3 centre, Vector3 taille, Color couleur)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nom;
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.transform.localScale = taille;
        go.GetComponent<MeshRenderer>().sharedMaterial = Materiau(couleur);
        return go.transform;
    }

    /// <summary>Membre qui pivote à son attache (hanche ou épaule) : un pivot vide, la boîte pend dessous.</summary>
    static Transform Membre(Transform parent, string nom, Vector3 attache, Vector3 taille, Color couleur)
    {
        Transform pivot = new GameObject(nom).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = attache;
        Boite(pivot, "Forme", new Vector3(0, -taille.y / 2f, 0), taille, couleur);
        return pivot;
    }

    public static GameObject Creer(Habitant h, Transform parent)
    {
        System.Random hasard = new System.Random(h.Cle.GetHashCode());
        GameObject racine = new GameObject("Passant " + h.Nom);
        Transform t = racine.transform;
        t.SetParent(parent, false);

        Color peau = peaux[hasard.Next(peaux.Length)];
        Color haut, bas;
        if (h.Classe == ClasseSocial.ouvriere)
        {
            haut = hasard.Next(2) == 0 ? new Color(0.24f, 0.40f, 0.62f) : new Color(0.86f, 0.50f, 0.18f);
            bas = new Color(0.22f, 0.30f, 0.46f);
        }
        else if (h.Classe == ClasseSocial.aisee)
        {
            haut = hasard.Next(2) == 0 ? new Color(0.20f, 0.21f, 0.26f) : new Color(0.34f, 0.30f, 0.36f);
            bas = haut * 0.9f;
            bas.a = 1f;
        }
        else
        {
            haut = chemises[hasard.Next(chemises.Length)];
            bas = pantalons[hasard.Next(pantalons.Length)];
        }

        Membre(t, "JambeG", new Vector3(-0.19f, 0.95f, 0), new Vector3(0.30f, 0.95f, 0.32f), bas);
        Membre(t, "JambeD", new Vector3(0.19f, 0.95f, 0), new Vector3(0.30f, 0.95f, 0.32f), bas);
        Boite(t, "Corps", new Vector3(0, 1.40f, 0), new Vector3(0.76f, 0.92f, 0.44f), haut);
        Transform brasG = Membre(t, "BrasG", new Vector3(-0.49f, 1.80f, 0), new Vector3(0.20f, 0.82f, 0.24f), haut);
        Membre(t, "BrasD", new Vector3(0.49f, 1.80f, 0), new Vector3(0.20f, 0.82f, 0.24f), haut);
        Boite(t, "Tete", new Vector3(0, 2.14f, 0), new Vector3(0.50f, 0.50f, 0.50f), peau);

        if (h.Classe == ClasseSocial.ouvriere)
        {
            Boite(t, "Casque", new Vector3(0, 2.44f, 0), new Vector3(0.58f, 0.16f, 0.58f), new Color(0.92f, 0.76f, 0.22f));
            Boite(t, "Visiere", new Vector3(0, 2.38f, 0.30f), new Vector3(0.46f, 0.06f, 0.18f), new Color(0.92f, 0.76f, 0.22f));
        }
        else
        {
            Color cheveux = new[] { new Color(0.20f, 0.16f, 0.13f), new Color(0.45f, 0.30f, 0.18f), new Color(0.80f, 0.68f, 0.40f), new Color(0.55f, 0.55f, 0.56f) }[hasard.Next(4)];
            Boite(t, "Cheveux", new Vector3(0, 2.42f, -0.03f), new Vector3(0.54f, 0.14f, 0.56f), cheveux);
        }
        if (h.Classe == ClasseSocial.aisee)
            Boite(brasG, "Mallette", new Vector3(0, -0.98f, 0.04f), new Vector3(0.12f, 0.36f, 0.52f), new Color(0.42f, 0.26f, 0.14f));

        // De quoi cliquer dessus sans viser au pixel.
        CapsuleCollider prise = racine.AddComponent<CapsuleCollider>();
        prise.center = new Vector3(0, 1.4f, 0);
        prise.height = 3.2f;
        prise.radius = 1.1f;
        return racine;
    }
}
