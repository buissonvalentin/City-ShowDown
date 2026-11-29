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

    public void StartGame(ConfigPartie config)
    {
        ConfigChoisie = config;
        // cacher menu
        // afficher game gameobject
        GameObject menuPrincipal = GameObject.Find("MainMenu");
        if (menuPrincipal != null) menuPrincipal.SetActive(false);
        game.SetActive(true);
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
