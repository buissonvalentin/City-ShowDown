using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour {


    public Button nouvellePartie;
    public Button continuer;
    public Button charger;
    public Button parametres;
    public Button quitter;
    public Button partieSolo;
    public Button partieMulti;

    Transform boxGameMode;
    Transform boxMainMenu;
    Transform boxLoadSaves;
    Transform boxSettings;

    // Use this for initialization
    void Start () {
        boxGameMode = transform.Find("BoxGameMode");
        boxMainMenu = transform.Find("BoxMainMenu");
        boxLoadSaves = transform.Find("BoxLoadSaves");
        boxSettings = transform.Find("BoxSettings");
        UiRuntime.AppliquerPolice(transform);
        // Le fond de la page d'accueil : une petite ville animée, à la place de l'ancienne image fixe.
        if (GetComponent<VitrineAccueil>() == null) gameObject.AddComponent<VitrineAccueil>();

        nouvellePartie.onClick.AddListener(() =>
        {
            boxGameMode.gameObject.SetActive(true);
            boxMainMenu.gameObject.SetActive(false);
        });

        partieSolo.onClick.AddListener(() =>
        {
            // Le joueur choisit son mode solo (contre-la-montre, sprint, austérité, bac à sable).
            ChoixModeBox.Ouvrir(transform, boxGameMode.gameObject);
        });

        partieMulti.onClick.AddListener(() =>
        {
            // Le multijoueur est à réécrire : l'ancien matchmaking ne peut plus se connecter.
            if (!FindObjectOfType<ServerManager>().Connect())
            {
                LogBox journal = FindObjectOfType<LogBox>();
                if (journal != null) journal.WriteLog("Le multijoueur n'est pas encore disponible.");
            }
        });

        charger.onClick.AddListener(() =>
        {
            boxLoadSaves.gameObject.SetActive(true);
            boxMainMenu.gameObject.SetActive(false);
        });

        parametres.onClick.AddListener(() =>
        {
            boxSettings.gameObject.SetActive(true);
            boxMainMenu.gameObject.SetActive(false);
        });

        quitter.onClick.AddListener(() =>
        {
            string titre = "Attention";
            string content = "Voulez vous vraiment quitter le jeu ?";
            FindObjectOfType<MainMenu>().transform.Find("Prompt").GetComponent<PromptWindow>().OpenPrompt(LeaveGame, () => { }, titre, content);

        });
    }

    void LeaveGame()
    {
        Application.Quit();
    }
}
