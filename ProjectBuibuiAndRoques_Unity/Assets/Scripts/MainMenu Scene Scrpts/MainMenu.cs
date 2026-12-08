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
        PoserLeLogo();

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
            // Le multijoueur, c'est le duel : deux à quatre maires, chacun sa ville, par code de salon.
            SalonDuelBox.Ouvrir(transform, boxGameMode.gameObject);
        });

        charger.onClick.AddListener(() =>
        {
            SauvegardesBox.Ouvrir(transform, boxMainMenu.gameObject);
        });

        parametres.onClick.AddListener(() =>
        {
            boxSettings.gameObject.SetActive(true);
            boxMainMenu.gameObject.SetActive(false);
        });

        quitter.onClick.AddListener(() =>
        {
            string titre = "Attention";
            string content = "Voulez-vous vraiment quitter le jeu ?";
            FindObjectOfType<MainMenu>().transform.Find("Prompt").GetComponent<PromptWindow>().OpenPrompt(LeaveGame, () => { }, titre, content);

        });
    }

    /// <summary>
    /// Le titre tapé à la machine laisse la place au logo du jeu : le médaillon ovale en papier vieilli
    /// (Resources/Logo). Sans l'image, le titre d'origine reste affiché.
    /// </summary>
    void PoserLeLogo()
    {
        Texture2D dessin = Resources.Load<Texture2D>("Logo/LogoCityShowDown");
        if (dessin == null) return;
        foreach (Text t in GetComponentsInChildren<Text>(true))
        {
            if (t.text != "City Showdown") continue;
            RectTransform rt = new GameObject("Logo", typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(t.transform.parent, false);
            rt.SetSiblingIndex(t.transform.GetSiblingIndex());
            RawImage image = rt.gameObject.AddComponent<RawImage>();
            image.texture = dessin;
            image.raycastTarget = false;
            float hauteur = 330f;
            UiRuntime.Placer(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f),
                new Vector2(hauteur * dessin.width / dessin.height, hauteur));
            t.gameObject.SetActive(false);
            logo = rt.gameObject;
        }
        // Le mot « MENU » au-dessus des boutons ne dit rien de plus que le logo : il lui laisse la place.
        if (boxMainMenu != null)
            foreach (Text t in boxMainMenu.GetComponentsInChildren<Text>(true))
                if (t.text == "MENU") t.gameObject.SetActive(false);
    }

    GameObject logo;

    void Update()
    {
        // Le logo n'est chez lui que sur la page d'accueil : il laisse la place aux autres fenêtres.
        if (logo != null && boxMainMenu != null && logo.activeSelf != boxMainMenu.gameObject.activeSelf) logo.SetActive(boxMainMenu.gameObject.activeSelf);
    }

    void LeaveGame()
    {
        Application.Quit();
    }
}
