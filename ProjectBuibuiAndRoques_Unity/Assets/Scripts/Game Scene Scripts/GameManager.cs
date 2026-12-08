using System.IO;
using UnityEngine;
using ProjectRoquesAndBuiBui;

/// <summary>
/// Chef d'orchestre d'une partie : crée la ville selon le mode choisi, fait avancer la simulation
/// d'un tour toutes les <see cref="Equilibrage.DureeTourSecondes"/> secondes, tient le chrono
/// et clôt la partie (score, record).
/// </summary>
public class GameManager : MonoBehaviour {

    public Menu menu;
    public Ville ville;

    /// <summary>
    /// Ville de la partie en cours. Les scripts d'interface passent par ici plutôt que de garder
    /// leur propre référence : charger une sauvegarde remplace la ville.
    /// </summary>
    public static Ville VilleActive { get; private set; }

    public ConfigPartie Config { get; private set; }
    public bool PartieTerminee { get; private set; }
    /// <summary>Score calculé à la fin de la partie (nul avant).</summary>
    public Score ScoreFinal { get; private set; }
    public bool NouveauRecord { get; private set; }

    float vitesse = 1f;
    /// <summary>Vitesse du jeu : 1, 2 ou 3. Tout s'accélère ensemble : mois, chrono, voitures, chantiers.</summary>
    public float Vitesse
    {
        get { return vitesse; }
        set { vitesse = Mathf.Max(0.1f, value); }
    }

    float tempsDepuisDernierTour;
    float tempsRestant;
    float tempsEcoule;
    MeilleursScores records;
    InterfaceJeu hud;
    int dernierNombreAmenagements = -1;

    public static string DossierFantomes
    {
        get { return Path.Combine(Application.persistentDataPath, "fantomes"); }
    }

    /// <summary>Vrai pour les parties automatiques : elles ne laissent pas de trace à rejouer.</summary>
    public static bool SansFantome;

    public static string CheminRecords
    {
        get { return Path.Combine(Application.persistentDataPath, "records.txt"); }
    }

    void Awake () {
        records = new MeilleursScores(CheminRecords);
        Config = Manager.ConfigChoisie ?? ConfigPartie.Pour(ModeDeJeu.ContreLaMontre);
        Installer(Ville.NouvellePartie(Config));
        if (PartieDuel.Lancee) ville.EntrerEnDuel(PartieDuel.Session.MonNumero);
        hud = gameObject.AddComponent<InterfaceJeu>();
        gameObject.AddComponent<Circulation>();
        gameObject.AddComponent<Pietons>();
        gameObject.AddComponent<Scenes>();
        gameObject.AddComponent<Ambiance>();
        gameObject.AddComponent<Relief3D>();
        gameObject.AddComponent<TraficDuDecor>();
        gameObject.AddComponent<DecorAuSol>();
        gameObject.AddComponent<Desserte>();
        gameObject.AddComponent<LumieresDeNuit>();
        gameObject.AddComponent<VehiculesDesModeles>();
        gameObject.AddComponent<Retrospective>();
        gameObject.AddComponent<Tutoriel>();
    }

    void Start()
    {
        string consigne = Config.AUneLimiteDeTemps
            ? Config.Nom + " : appuyez sur Lecture pour lancer le chrono."
            : Config.Nom + " : construisez librement, sans chrono.";
        if (PartieDuel.Lancee)
        {
            // En duel, personne n'attend personne : le chrono part pour tous au signal de l'hôte.
            consigne = "Duel : " + PartieDuel.Session.NombreDePresents + " maires sur la même carte. Le chrono est lancé pour tous.";
            ville.Play();
        }
        Notifier(consigne);
    }

    void Installer(Ville v)
    {
        if (ville != null) ville.Actualite -= Chroniquer;
        ville = v;
        VilleActive = v;
        ville.ProductionAutomatique = true;
        ville.Actualite += Chroniquer;
        RelierLaRouteDeSortie();
        tempsRestant = ville.TempsRestant;
        tempsEcoule = ville.TempsEcoule;
        tempsDepuisDernierTour = ville.TempsDansLeMois;
        PartieTerminee = false;
        ScoreFinal = null;
        NouveauRecord = false;
    }

    /// <summary>
    /// La première case de route est posée dans la scène : on lui donne l'aménagement « sortie » de la ville,
    /// pour qu'elle se raccorde aux routes voisines comme les autres.
    /// </summary>
    void RelierLaRouteDeSortie()
    {
        Amenagement sortie = ville.Map.Carte[Ville.SortieY, Ville.SortieX];
        if (sortie == null) return;
        foreach (RouteOrientationManager route in transform.parent.GetComponentsInChildren<RouteOrientationManager>(true))
        {
            if (route.name != "RouteOrigine") continue;
            route.GetComponent<AmenagementPrefab>().Amenagement = sortie;
            // Dans la scène elle était posée à la hauteur du terrain, qui apparaissait à travers elle :
            // elle prend la même hauteur que les autres routes.
            route.transform.position = Placement.CentreCase(Ville.SortieX, Ville.SortieY, Placement.HauteurRoutes);
            // Un petit cube blanc oublié à côté de la route en 2019.
            Transform cube = route.transform.Find("Cube");
            if (cube != null) cube.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("simulation", chrono);
    }

    void Actualiser()
    {
        // Ces trois calculs ne coûtent rien et tiennent l'affichage à jour dès qu'on pose un bâtiment.
        ville.CalculRessourcesConsomme();
        ville.CalculRessourcesProduite();
        ville.CalculLogements();

        if (PartieDuel.Lancee && !PartieTerminee)
        {
            // Ni pause libre ni vitesse à soi : le rythme est celui du salon.
            if (ville.JeuEnPause) ville.Play();
            vitesse = PartieDuel.VitesseDEssai ?? PartieDuel.Session.Vitesse;
            if (PartieDuel.EnPauseTactique)
            {
                Time.timeScale = 0f;
                return;
            }
        }
        Time.timeScale = PartieTerminee || ville.JeuEnPause ? 1f : vitesse;
        if (PartieTerminee || ville.JeuEnPause) return;

        float dt = Time.deltaTime;
        tempsEcoule += dt;
        tempsDepuisDernierTour += dt;
        ville.TempsEcoule = tempsEcoule;
        while (tempsDepuisDernierTour >= Equilibrage.DureeTourSecondes)
        {
            tempsDepuisDernierTour -= Equilibrage.DureeTourSecondes;
            ville.Tour();
            PartieDuel.ApresLeTour(ville);
        }
        ville.TempsDansLeMois = tempsDepuisDernierTour;

        if (Config.AUneLimiteDeTemps)
        {
            tempsRestant -= dt;
            ville.TempsRestant = Mathf.Max(0, Mathf.CeilToInt(tempsRestant));
            if (tempsRestant <= 0) FinDePartie();
        }
    }

    /// <summary>
    /// Repousse la fin du mandat. Réservé aux captures automatiques : une prise de vue qui attend un car ou un
    /// train ne doit pas voir la partie se terminer sous elle.
    /// </summary>
    public void RepousserLaFin(float secondes)
    {
        if (PartieTerminee || !Config.AUneLimiteDeTemps) return;
        tempsRestant = Mathf.Max(tempsRestant, secondes);
        ville.TempsRestant = Mathf.CeilToInt(tempsRestant);
    }

    /// <summary>Secondes à afficher au chrono : le temps restant, ou le temps écoulé en partie libre.</summary>
    public int SecondesAffichees
    {
        get { return Config.AUneLimiteDeTemps ? Mathf.Max(0, Mathf.CeilToInt(tempsRestant)) : Mathf.FloorToInt(tempsEcoule); }
    }

    /// <summary>
    /// En partie chronométrée on ne construit pas pendant la pause : sinon il suffirait
    /// de bâtir toute la ville chrono arrêté.
    /// </summary>
    public bool PeutConstruire
    {
        get { return !PartieTerminee && (!Config.AUneLimiteDeTemps || !ville.JeuEnPause); }
    }

    public int MeilleurScore
    {
        get { return records.Meilleur(Config.Mode); }
    }

    /// <summary>Part du mois en cours déjà écoulée, entre 0 et 1.</summary>
    public float AvancementDuMois
    {
        get { return Mathf.Clamp01(tempsDepuisDernierTour / Equilibrage.DureeTourSecondes); }
    }

    /// <summary>Message de passage (un refus, un rappel) : affiché quelques secondes, sans entrer au journal.</summary>
    public void Notifier(string message)
    {
        if (hud != null) hud.Annoncer(message);
    }

    /// <summary>Nouvelle de la ville : affichée et consignée au journal.</summary>
    void Chroniquer(string message)
    {
        if (hud != null) hud.Annoncer(message, true);
    }

    public void Pause()
    {
        if (PartieDuel.Lancee && !PartieTerminee) return;
        ville.Pause();
    }

    /// <summary>
    /// Le bouton Lecture / Pause et la barre d'espace. En duel il n'y a pas de pause libre : le même geste
    /// joue la pause tactique du maire (une par mandat), ou explique pourquoi elle n'est plus disponible.
    /// </summary>
    public void BasculerLaPause()
    {
        if (PartieDuel.Lancee && !PartieTerminee)
        {
            SessionDuel s = PartieDuel.Session;
            if (PartieDuel.EnPauseTactique) Notifier("Pause tactique en cours : encore " + PartieDuel.SecondesDePause + " secondes.");
            else if (s != null && s.Moi != null && !s.Moi.JokerUtilise && s.Phase == PhaseDeDuel.EnJeu) s.DemanderLaPause();
            else Notifier("En duel, chaque maire n'a qu'une pause de " + Equilibrage.SecondesDePauseTactique + " secondes par mandat : la vôtre est déjà jouée.");
            return;
        }
        if (ville.JeuEnPause) Play(); else Pause();
    }

    public void Play()
    {
        if (!PartieTerminee) ville.Play();
    }

    public void FinDePartie()
    {
        if (PartieTerminee) return;
        PartieTerminee = true;
        ville.Pause();
        // Le jury rend son verdict avant le décompte : ses prix entrent dans le score.
        ville.CloreLeMandat();
        ScoreFinal = ville.CalculerScore();
        // La dernière photo de la rétrospective : la ville telle qu'on la laisse.
        if (Retrospective.Instance != null) Retrospective.Instance.Photographier(ville);
        bool duel = PartieDuel.Lancee;
        // Le score final part vers les autres maires ; un duel ne touche ni aux records ni aux courbes fantômes du solo.
        if (duel) PartieDuel.ApresLeTour(ville);
        int ancienRecord = records.Meilleur(Config.Mode);
        NouveauRecord = !duel && Config.ScoreEnregistre && records.Proposer(Config.Mode, ScoreFinal.Total);
        // La tentative précédente sur cette graine, s'il y en a une ; celle-ci la remplace pour la prochaine fois.
        Fantome precedent = null;
        if (Config.AUneLimiteDeTemps && !SansFantome && !duel)
        {
            string chemin = Fantome.Chemin(DossierFantomes, Config.Mode, ville.Options.Graine);
            precedent = Fantome.Charger(chemin);
            try { ville.Trace(ScoreFinal.Total).Sauver(chemin); }
            catch (IOException) { }
        }
        if (hud != null) hud.AfficherFinDePartie(Config, ScoreFinal, ancienRecord, NouveauRecord, precedent);
    }

    public void LoadGame(Ville v)
    {
        Config = ConfigPartie.Pour(v.Mode);
        Installer(v);
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        if (ville != null) ville.Actualite -= Chroniquer;
    }
}
