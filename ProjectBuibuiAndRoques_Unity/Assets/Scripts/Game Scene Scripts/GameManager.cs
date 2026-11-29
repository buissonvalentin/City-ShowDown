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

    float tempsDepuisDernierTour;
    float tempsRestant;
    float tempsEcoule;
    MeilleursScores records;
    HudPartie hud;

    public static string CheminRecords
    {
        get { return Path.Combine(Application.persistentDataPath, "records.txt"); }
    }

    void Awake () {
        records = new MeilleursScores(CheminRecords);
        Config = Manager.ConfigChoisie ?? ConfigPartie.Pour(ModeDeJeu.ContreLaMontre);
        Installer(Ville.NouvellePartie(Config));
        hud = gameObject.AddComponent<HudPartie>();
    }

    void Start()
    {
        string consigne = Config.AUneLimiteDeTemps
            ? Config.Nom + " : appuyez sur Lecture pour lancer le chrono."
            : Config.Nom + " : construisez librement, sans chrono.";
        Notifier(consigne);
    }

    void Installer(Ville v)
    {
        if (ville != null) ville.Actualite -= Notifier;
        ville = v;
        VilleActive = v;
        ville.Actualite += Notifier;
        tempsRestant = ville.TempsRestant;
        tempsEcoule = 0;
        tempsDepuisDernierTour = 0;
        PartieTerminee = false;
        ScoreFinal = null;
        NouveauRecord = false;
    }

    void Update()
    {
        // Ces trois calculs ne coûtent rien et tiennent l'affichage à jour dès qu'on pose un bâtiment.
        ville.CalculRessourcesConsomme();
        ville.CalculRessourcesProduite();
        ville.CalculLogements();
        menu.AfficheInfoVille(ville);
        menu.AfficheInfoPrincipales(ville);

        if (PartieTerminee || ville.JeuEnPause) return;

        float dt = Time.deltaTime;
        tempsEcoule += dt;
        tempsDepuisDernierTour += dt;
        while (tempsDepuisDernierTour >= Equilibrage.DureeTourSecondes)
        {
            tempsDepuisDernierTour -= Equilibrage.DureeTourSecondes;
            ville.Tour();
        }

        if (Config.AUneLimiteDeTemps)
        {
            tempsRestant -= dt;
            ville.TempsRestant = Mathf.Max(0, Mathf.CeilToInt(tempsRestant));
            if (tempsRestant <= 0) FinDePartie();
        }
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

    public void Notifier(string message)
    {
        if (hud != null) hud.Annoncer(message);
        if (menu != null) menu.AjouterNews(message);
    }

    public void Pause()
    {
        ville.Pause();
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
        ScoreFinal = ville.CalculerScore();
        int ancienRecord = records.Meilleur(Config.Mode);
        NouveauRecord = Config.ScoreEnregistre && records.Proposer(Config.Mode, ScoreFinal.Total);
        menu.AfficheBoxFinPartie(ville, ScoreFinal);
        if (hud != null) hud.AfficherFinDePartie(Config, ScoreFinal, ancienRecord, NouveauRecord);
    }

    public void LoadGame(Ville v)
    {
        Config = ConfigPartie.Pour(v.Mode);
        Installer(v);
    }

    void OnDestroy()
    {
        if (ville != null) ville.Actualite -= Notifier;
    }
}
