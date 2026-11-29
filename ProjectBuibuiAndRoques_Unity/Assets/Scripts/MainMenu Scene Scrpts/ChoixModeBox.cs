using UnityEngine;
using UnityEngine.UI;
using ProjectRoquesAndBuiBui;

/// <summary>
/// Fenêtre de choix du mode solo, construite par le code : une ligne par mode avec sa description
/// et le record du joueur. Elle s'ouvre depuis le bouton « Partie solo » du menu principal.
/// </summary>
public class ChoixModeBox : MonoBehaviour
{
    RectTransform panneau;
    GameObject boiteAReafficher;

    /// <summary>Ouvre la fenêtre par-dessus le canvas du menu principal.</summary>
    /// <param name="canvasMenu">Canvas du menu principal.</param>
    /// <param name="boitePrecedente">Boîte masquée pendant le choix et réaffichée si le joueur revient en arrière.</param>
    public static ChoixModeBox Ouvrir(Transform canvasMenu, GameObject boitePrecedente)
    {
        ChoixModeBox existante = canvasMenu.GetComponentInChildren<ChoixModeBox>(true);
        if (existante == null)
        {
            GameObject go = new GameObject("BoxChoixMode", typeof(RectTransform));
            go.transform.SetParent(canvasMenu, false);
            existante = go.AddComponent<ChoixModeBox>();
            existante.Construire();
        }
        existante.boiteAReafficher = boitePrecedente;
        if (boitePrecedente != null) boitePrecedente.SetActive(false);
        existante.Rafraichir();
        existante.gameObject.SetActive(true);
        return existante;
    }

    void Construire()
    {
        RectTransform racine = GetComponent<RectTransform>();
        UiRuntime.Placer(racine, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(900, 640));

        panneau = UiRuntime.CreerPanneau(racine, "Fond", UiRuntime.FondSombre);
        UiRuntime.Etirer(panneau, 0, 0);

        Text titre = UiRuntime.CreerTexte(panneau, "Titre", "Partie solo : choisissez un mode", 30, TextAnchor.MiddleCenter, UiRuntime.Clair);
        UiRuntime.Placer(titre.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(860, 50));

        Button retour = UiRuntime.CreerBouton(panneau, "Retour", "Retour", 22, Fermer);
        UiRuntime.Placer(retour.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(220, 44));
    }

    void Rafraichir()
    {
        // Les lignes sont reconstruites à chaque ouverture pour afficher les records à jour.
        for (int i = panneau.childCount - 1; i >= 0; i--)
        {
            Transform enfant = panneau.GetChild(i);
            if (enfant.name.StartsWith("Mode")) Destroy(enfant.gameObject);
        }

        MeilleursScores records = new MeilleursScores(GameManager.CheminRecords);
        const float hauteur = 100f;
        float y = -78f;
        foreach (ConfigPartie config in ConfigPartie.Toutes())
        {
            ConfigPartie choix = config;
            Button ligne = UiRuntime.CreerBouton(panneau, "Mode" + config.Mode, "", 22, () => Lancer(choix));
            UiRuntime.Placer(ligne.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(840, hauteur - 10));

            int record = records.Meilleur(config.Mode);
            string ligneRecord = !config.ScoreEnregistre ? "Sans score"
                : record > 0 ? "Record : " + Texte.Nombre(record)
                : "Pas encore de record";
            Text texte = ligne.GetComponentInChildren<Text>();
            texte.alignment = TextAnchor.MiddleLeft;
            texte.text = "<b><size=26>" + config.Nom + "</size></b>\n" + config.Description + "   <color=#FFD140>" + ligneRecord + "</color>";
            UiRuntime.Etirer(texte.rectTransform, 20, 6);
            y -= hauteur;
        }

        // Le tutoriel se joue en bac à sable : pas de chrono, on apprend tranquillement.
        Button tuto = UiRuntime.CreerBouton(panneau, "ModeTutoriel", "Tutoriel : apprendre à jouer, pas à pas (sans chrono)", 22, () =>
        {
            Tutoriel.Demande = true;
            Lancer(ConfigPartie.Pour(ModeDeJeu.BacASable));
        }, UiRuntime.FondSurvol);
        UiRuntime.Placer(tuto.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(840, 60));
    }

    void Lancer(ConfigPartie config)
    {
        gameObject.SetActive(false);
        FindObjectOfType<Manager>().StartGame(config);
    }

    void Fermer()
    {
        gameObject.SetActive(false);
        if (boiteAReafficher != null) boiteAReafficher.SetActive(true);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) Fermer();
    }
}
