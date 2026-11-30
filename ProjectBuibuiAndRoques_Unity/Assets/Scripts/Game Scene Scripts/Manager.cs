using Assets.Scripts.Others;
using UnityEngine;
using ProjectRoquesAndBuiBui;

public class Manager : MonoBehaviour {

    public GameObject game;
    Settings settings;

    /// <summary>Mode choisi dans le menu principal, lu par le GameManager au lancement de la partie.</summary>
    public static ConfigPartie ConfigChoisie;

    public void StartGame()
    {
        StartGame(ConfigChoisie ?? ConfigPartie.Pour(ModeDeJeu.ContreLaMontre));
    }

    /// <summary>Graine imposée (captures automatiques) ; sinon chaque partie tire la sienne.</summary>
    public static int? GraineForcee;

    public void StartGame(ConfigPartie config)
    {
        int graine = GraineForcee ?? new System.Random().Next(1, 1000000);
        ConfigChoisie = ConfigPartie.PourJouer(config.Mode, graine);
        // cacher menu
        // afficher game gameobject
        GameObject menuPrincipal = GameObject.Find("MainMenu");
        if (menuPrincipal != null) menuPrincipal.SetActive(false);
        game.SetActive(true);
    }

    void Start()
    {
        // Les captures automatiques imposent leur propre fenêtre.
        string[] arguments = System.Environment.GetCommandLineArgs();
        if (System.Array.IndexOf(arguments, "-captures") < 0 && System.Array.IndexOf(arguments, "-essai") < 0)
            Affichage.Appliquer(Settings.pleinEcran);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F11)) Affichage.Basculer();
    }

    public Settings Settings
    {
        get
        {
            if(settings == null)
            {
                // Premier lancement ou fichier illisible : réglages par défaut.
                settings = SavesManager.LoadSettings() ?? new Settings();
            }
            return settings;
        }
    }
}
