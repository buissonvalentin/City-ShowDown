using System.Collections.Generic;
using System.Globalization;
using Assets.Scripts.Others;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La liste des parties enregistrées, construite par le code dans le style du carnet : une ligne par partie
/// (la plus récente en haut) avec sa date, son mode, son mois et sa population, un bouton pour la reprendre
/// et un pour la supprimer. Elle remplace l'ancienne boîte de 2019 et s'ouvre depuis « Charger une partie ».
/// </summary>
public class SauvegardesBox : MonoBehaviour
{
    RectTransform liste;
    Text vide;
    GameObject boiteAReafficher;
    Transform canvas;

    public static SauvegardesBox Ouvrir(Transform canvasMenu, GameObject boitePrecedente)
    {
        SauvegardesBox existante = canvasMenu.GetComponentInChildren<SauvegardesBox>(true);
        if (existante == null)
        {
            GameObject go = new GameObject("BoxSauvegardes", typeof(RectTransform));
            go.transform.SetParent(canvasMenu, false);
            existante = go.AddComponent<SauvegardesBox>();
            existante.canvas = canvasMenu;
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
        UiRuntime.Placer(racine, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(900, 700));
        RectTransform panneau = UiRuntime.CreerPanneau(racine, "Fond", UiRuntime.Fond, 14);
        UiRuntime.Etirer(panneau, 0, 0);

        Text titre = UiRuntime.CreerTexte(panneau, "Titre", "Parties enregistrées", 30, TextAnchor.MiddleCenter, UiRuntime.Clair);
        UiRuntime.Placer(titre.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(860, 46));
        RectTransform trait = UiRuntime.CreerPanneau(panneau, "Trait", UiRuntime.Gris);
        UiRuntime.Placer(trait, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -68), new Vector2(820, 2));

        liste = UiRuntime.CreerListe(panneau, 30, 84, 30, 78, 10);
        vide = UiRuntime.CreerTexte(panneau, "Vide", "Aucune partie enregistrée pour l'instant.\nUne partie s'enregistre depuis le menu de pause.", 22, TextAnchor.MiddleCenter, UiRuntime.Gris);
        UiRuntime.Etirer(vide.rectTransform, 40, 120);

        Button retour = UiRuntime.CreerBouton(panneau, "Retour", "Retour", 22, Fermer);
        UiRuntime.Placer(retour.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(260, 44));
    }

    void Rafraichir()
    {
        for (int i = liste.childCount - 1; i >= 0; i--) Destroy(liste.GetChild(i).gameObject);
        List<Save> parties = SavesManager.FetchSaves();
        parties.Sort((a, b) => b.SaveDate.CompareTo(a.SaveDate));
        vide.gameObject.SetActive(parties.Count == 0);
        CultureInfo fr = CultureInfo.GetCultureInfo("fr-FR");
        foreach (Save partie in parties)
        {
            Save choisie = partie;
            RectTransform ligne = UiRuntime.CreerPanneau(liste, "Partie", UiRuntime.FondLeger, 10);
            UiRuntime.Hauteur(ligne, 82);

            string quand = partie.SaveDate.ToString("dddd d MMMM yyyy", fr) + ", " + partie.SaveDate.ToString("HH'h'mm", fr);
            quand = char.ToUpper(quand[0]) + quand.Substring(1);
            string apercu = SavesManager.Apercu(partie.Key);
            Text texte = UiRuntime.CreerTexte(ligne, "Texte", "<b>" + quand + "</b>" + (apercu != "" ? "\n<color=" + UiRuntime.Hex(UiRuntime.Gris) + ">" + apercu + "</color>" : ""),
                20, TextAnchor.MiddleLeft, UiRuntime.Clair);
            texte.horizontalOverflow = HorizontalWrapMode.Wrap;
            texte.resizeTextForBestFit = true;
            texte.resizeTextMinSize = 14;
            texte.resizeTextMaxSize = 20;
            texte.rectTransform.anchorMin = Vector2.zero;
            texte.rectTransform.anchorMax = Vector2.one;
            texte.rectTransform.offsetMin = new Vector2(20, 8);
            texte.rectTransform.offsetMax = new Vector2(-330, -8);

            Button reprendre = UiRuntime.CreerBouton(ligne, "Reprendre", "Reprendre", 20, () => SavesManager.LoadGame(choisie.Key));
            UiRuntime.Placer(reprendre.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-166, 0), new Vector2(150, 44));
            Button supprimer = UiRuntime.CreerBouton(ligne, "Supprimer", "Supprimer", 20, () => Supprimer(choisie), UiRuntime.FondLeger);
            UiRuntime.Placer(supprimer.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(140, 44));
            Text mot = supprimer.GetComponentInChildren<Text>();
            if (mot != null) mot.color = UiRuntime.Rouge;
        }
    }

    void Supprimer(Save partie)
    {
        Transform t = canvas.Find("Prompt");
        PromptWindow question = t != null ? t.GetComponent<PromptWindow>() : null;
        if (question == null) { SavesManager.DeleteSave(partie.Key); Rafraichir(); return; }
        t.SetAsLastSibling();
        question.OpenPrompt(() => { SavesManager.DeleteSave(partie.Key); Rafraichir(); }, () => { }, "Supprimer cette partie ?", "Elle sera effacée pour de bon.");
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
