using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ProjectRoquesAndBuiBui;

/// <summary>
/// Éléments d'interface ajoutés à la partie : bouton et panneau des défis (en haut à gauche),
/// messages d'actualité (sous le chrono) et ligne de record sous l'écran de fin.
/// Tout est construit par le code au lancement de la partie.
/// </summary>
public class HudPartie : MonoBehaviour
{
    const float DureeMessage = 6f;

    GameManager gameManager;
    Text libelleBouton;
    RectTransform panneauDefis;
    readonly List<Text> lignesDefis = new List<Text>();
    RectTransform bandeauMessage;
    Text texteMessage;
    readonly Queue<string> messagesEnAttente = new Queue<string>();
    float finMessage;
    Text texteRecord;

    void Awake()
    {
        gameManager = GetComponent<GameManager>();
        Canvas canvas = UiRuntime.CreerCanvas(transform, "Canvas Partie", 10);
        Transform racine = canvas.transform;

        // Bouton des défis
        Button bouton = UiRuntime.CreerBouton(racine, "BoutonDefis", "Défis", 24, BasculerPanneau);
        UiRuntime.Placer(bouton.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -16), new Vector2(230, 46));
        libelleBouton = bouton.GetComponentInChildren<Text>();

        // Panneau des défis (fermé au départ)
        panneauDefis = UiRuntime.CreerPanneau(racine, "PanneauDefis", UiRuntime.FondSombre);
        panneauDefis.gameObject.SetActive(false);

        // Bandeau de message, sous le chrono
        bandeauMessage = UiRuntime.CreerPanneau(racine, "Message", UiRuntime.FondSombre);
        UiRuntime.Placer(bandeauMessage, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -76), new Vector2(960, 46));
        bandeauMessage.GetComponent<Image>().raycastTarget = false;
        texteMessage = UiRuntime.CreerTexte(bandeauMessage, "Text", "", 22, TextAnchor.MiddleCenter, UiRuntime.Clair);
        UiRuntime.Etirer(texteMessage.rectTransform, 12, 4);
        bandeauMessage.gameObject.SetActive(false);

        // Ligne de record, sous l'écran de fin de partie (boîte de 800 x 500 centrée, décalée de 61 vers le haut)
        RectTransform fondRecord = UiRuntime.CreerPanneau(racine, "Record", UiRuntime.FondSombre);
        UiRuntime.Placer(fondRecord, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(0, 61 - 250 - 8), new Vector2(800, 84));
        fondRecord.GetComponent<Image>().raycastTarget = false;
        texteRecord = UiRuntime.CreerTexte(fondRecord, "Text", "", 22, TextAnchor.MiddleCenter, UiRuntime.Clair);
        UiRuntime.Etirer(texteRecord.rectTransform, 12, 6);
        fondRecord.gameObject.SetActive(false);
    }

    void ConstruireLignes(List<Defi> defis)
    {
        foreach (Text t in lignesDefis) Destroy(t.gameObject);
        lignesDefis.Clear();

        const float hauteurLigne = 58f;
        const float marge = 14f;
        float hauteur = marge * 2 + 40 + defis.Count * hauteurLigne;
        UiRuntime.Placer(panneauDefis, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -70), new Vector2(520, hauteur));

        if (panneauDefis.Find("Titre") == null)
        {
            Text titre = UiRuntime.CreerTexte(panneauDefis, "Titre", "Chaque défi remporté rapporte " + Texte.Nombre(Equilibrage.PointsParDefi) + " points", 20, TextAnchor.MiddleLeft, UiRuntime.Gris);
            UiRuntime.Placer(titre.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(marge, -marge), new Vector2(520 - 2 * marge, 36));
        }

        for (int i = 0; i < defis.Count; i++)
        {
            Text ligne = UiRuntime.CreerTexte(panneauDefis, "Defi" + i, "", 22, TextAnchor.UpperLeft, UiRuntime.Clair);
            UiRuntime.Placer(ligne.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(marge, -marge - 40 - i * hauteurLigne), new Vector2(520 - 2 * marge, hauteurLigne));
            lignesDefis.Add(ligne);
        }
    }

    public void BasculerPanneau()
    {
        panneauDefis.gameObject.SetActive(!panneauDefis.gameObject.activeSelf);
    }

    void Update()
    {
        if (gameManager == null || gameManager.ville == null) return;
        List<Defi> defis = gameManager.ville.Defis;
        if (lignesDefis.Count != defis.Count) ConstruireLignes(defis);

        libelleBouton.text = "Défis  " + gameManager.ville.NombreDefisRemportes + " / " + defis.Count;
        if (panneauDefis.gameObject.activeSelf)
        {
            for (int i = 0; i < defis.Count; i++)
            {
                Defi d = defis[i];
                lignesDefis[i].color = d.Remporte ? UiRuntime.Vert : UiRuntime.Clair;
                lignesDefis[i].text = (d.Remporte ? "[x] " : "[  ] ") + "<b>" + d.Nom + "</b>\n<size=17>" + d.Description + "</size>";
            }
        }

        // Messages : un à la fois, chacun affiché quelques secondes.
        if (bandeauMessage.gameObject.activeSelf && Time.unscaledTime >= finMessage)
            bandeauMessage.gameObject.SetActive(false);
        if (!bandeauMessage.gameObject.activeSelf && messagesEnAttente.Count > 0)
        {
            texteMessage.text = messagesEnAttente.Dequeue();
            finMessage = Time.unscaledTime + DureeMessage;
            bandeauMessage.gameObject.SetActive(true);
        }
    }

    /// <summary>Affiche un message au joueur pendant quelques secondes.</summary>
    public void Annoncer(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        messagesEnAttente.Enqueue(message);
    }

    public void AfficherFinDePartie(ConfigPartie config, Score score, int ancienRecord, bool nouveauRecord)
    {
        string detail = "Population " + Texte.Nombre(score.PointsPopulation)
            + "  ·  Argent " + Texte.Nombre(score.PointsArgent)
            + "  ·  Revenu " + Texte.Nombre(score.PointsRevenu)
            + "  ·  Bonheur " + Texte.Nombre(score.PointsBonheur)
            + "  ·  Défis " + Texte.Nombre(score.PointsDefis);

        string record;
        if (!config.ScoreEnregistre)
        {
            record = "Mode " + config.Nom + " : score non enregistré";
            texteRecord.color = UiRuntime.Clair;
        }
        else if (nouveauRecord)
        {
            record = ancienRecord > 0
                ? "Nouveau record en " + config.Nom + " ! (ancien : " + Texte.Nombre(ancienRecord) + ")"
                : "Premier record en " + config.Nom + " !";
            texteRecord.color = UiRuntime.Or;
        }
        else
        {
            record = "Record à battre en " + config.Nom + " : " + Texte.Nombre(ancienRecord);
            texteRecord.color = UiRuntime.Clair;
        }

        texteRecord.text = record + "\n<size=18>" + detail + "</size>";
        texteRecord.transform.parent.gameObject.SetActive(true);
        panneauDefis.gameObject.SetActive(true);
    }
}
