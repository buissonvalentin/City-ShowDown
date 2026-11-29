using System;
using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tutoriel de début de partie : une suite d'étapes courtes, chacune validée quand le joueur a fait
/// ce qui est demandé (tracer une route, loger des habitants, fournir l'eau...). L'élément d'interface
/// concerné est entouré. Il se lance tout seul à la première partie, se rejoue depuis le choix du mode,
/// et peut être passé à tout moment.
/// </summary>
public class Tutoriel : MonoBehaviour
{
    const string CleDejaVu = "TutorielVu";

    /// <summary>Mis à vrai par le menu principal pour rejouer le tutoriel à la prochaine partie.</summary>
    public static bool Demande;

    class Etape
    {
        public string titre, texte, repere;
        public Func<bool> validee;
        /// <summary>Étape d'information : elle attend le bouton « Suivant ».</summary>
        public bool manuelle;
    }

    readonly List<Etape> etapes = new List<Etape>();
    int courante = -1;
    float valideeDepuis = -1f;
    GameManager gameManager;
    InterfaceJeu ui;
    RectTransform panneau, cadre;
    Text titre, texte, progression;
    Button suivant;
    Vector3 cameraAuDepart;

    public bool Actif { get { return courante >= 0 && courante < etapes.Count; } }
    public int EtapeCourante { get { return courante; } }
    public int NombreEtapes { get { return etapes.Count; } }

    Ville V { get { return gameManager.ville; } }

    void Start()
    {
        gameManager = GetComponent<GameManager>();
        ui = InterfaceJeu.Instance;
        bool premiereFois = PlayerPrefs.GetInt(CleDejaVu, 0) == 0;
        // Une partie chargée a déjà une ville : pas de tutoriel.
        if (!Demande && (!premiereFois || V.Amenagements.Count > 1)) return;
        Demande = false;
        Construire();
        DefinirEtapes();
        Aller(0);
    }

    int Compter(Func<Amenagement, bool> critere)
    {
        int n = 0;
        foreach (Amenagement a in V.Amenagements) if (critere(a)) n++;
        return n;
    }

    void DefinirEtapes()
    {
        Settings touches = FindObjectOfType<Manager>().Settings;
        string deplacement = touches.shortcutKeyForward + " " + touches.shortcutKeyLeft + " " + touches.shortcutKeyBackward + " " + touches.shortcutKeyRight;

        etapes.Add(new Etape
        {
            titre = "Bienvenue, monsieur ou madame le maire",
            texte = "Vous partez d'un terrain vide, avec une seule route : la sortie de la ville, juste devant vous.\n" +
                    "Déplacez la vue avec <b>" + deplacement + "</b> ou les flèches, zoomez à la <b>molette</b>, orientez en maintenant le <b>clic droit</b>.\n" +
                    "Essayez de bouger la vue.",
            validee = () => Camera.main != null && Vector3.Distance(Camera.main.transform.position, cameraAuDepart) > 25f,
        });
        if (gameManager.Config.AUneLimiteDeTemps)
            etapes.Add(new Etape
            {
                titre = "Lancez le temps",
                texte = "Le chrono est arrêté. En partie chronométrée, on ne construit que quand le temps tourne.\nCliquez sur <b>Lecture</b> (ou appuyez sur <b>Espace</b>).",
                repere = "Lecture",
                validee = () => !V.JeuEnPause,
            });
        etapes.Add(new Etape
        {
            titre = "Tracez une route",
            texte = "Tout part de la route. Ouvrez <b>Routes</b>, choisissez la <b>Route</b>, puis <b>cliquez et glissez</b> depuis la sortie de la ville pour tracer.\nLe coût s'affiche à côté de la souris ; relâchez pour construire. Posez au moins 8 cases.",
            repere = "Famille:Routes",
            validee = () => Compter(a => a is Route && a.EstConnecte) >= 9,
        });
        etapes.Add(new Etape
        {
            titre = "Logez vos habitants",
            texte = "Ouvrez <b>Logements</b> et posez trois habitations <b>contre la route</b>. Un bâtiment qui ne touche pas une route reliée à la sortie ne sert à rien. L'emplacement compte : loin des usines, près des parcs.\nSurvolez une carte pour voir ce que le bâtiment apporte. <b>Clic droit</b> pour reposer l'outil.",
            repere = "Famille:Logements",
            validee = () => Compter(a => a is Logement && a.EstConnecte) >= 3,
        });
        etapes.Add(new Etape
        {
            titre = "Eau, électricité, nourriture",
            texte = "Vos habitants ont besoin des trois. Ouvrez <b>Ressources</b> et construisez une compagnie des eaux, des éoliennes et une ferme, toujours contre la route.\nUne pénurie fait chuter le bonheur.",
            repere = "Famille:Ressources",
            validee = () => Compter(a => a is CompagnieEau && a.EstConnecte) > 0 && Compter(a => a is CompagnieElectricite && a.EstConnecte) > 0 && Compter(a => a is Primaire && a.EstConnecte) > 0,
        });
        etapes.Add(new Etape
        {
            titre = "Donnez du travail",
            texte = "Sans emploi, pas d'impôts et des habitants malheureux. Ouvrez <b>Emplois</b> et construisez une usine, un commerce ou des bureaux.",
            repere = "Famille:Emplois",
            validee = () => Compter(a => (a is Usine || a is Commercant || a is Bureau) && a.EstConnecte) > 0,
        });
        etapes.Add(new Etape
        {
            titre = "Laissez la ville vivre",
            texte = "Un <b>mois</b> passe toutes les " + Equilibrage.DureeTourSecondes + " secondes : la barre sous le chrono montre son avancement.\nÀ chaque mois, des habitants arrivent si la ville est heureuse, et les impôts tombent." +
                    (gameManager.Config.AUneLimiteDeTemps ? "" : "\nCliquez sur <b>Lecture</b> (ou <b>Espace</b>) pour lancer le temps.") + "\nAttendez vos premiers habitants.",
            repere = "Chrono",
            validee = () => V.Population > 0,
        });
        etapes.Add(new Etape
        {
            titre = "Surveillez la ville",
            texte = "En haut : la caisse et le revenu mensuel, la population, le bonheur. Les <b>alertes</b> à gauche signalent ce qui manque : cliquez dessus pour y remédier.\nOuvrez le panneau <b>Ville</b> pour le détail et les <b>impôts</b>.",
            repere = "Bouton:Ville",
            validee = () => ui.PanneauOuvert == "Ville",
        });
        etapes.Add(new Etape
        {
            titre = "Impôts : le bon dosage",
            texte = "Plus d'impôts, c'est plus d'argent, mais au-delà du seuil le bonheur s'effondre et les habitants partent.\nLes <b>Lois</b> et les <b>Bonus</b>, juste à côté, donnent d'autres leviers, chacun avec sa contrepartie.",
            repere = "Panneau",
            manuelle = true,
        });
        etapes.Add(new Etape
        {
            titre = "Le score et les défis",
            texte = "Le score additionne population, argent, revenu, bonheur et <b>défis</b> (" + Texte.Nombre(Equilibrage.PointsParDefi) + " points chacun).\nOuvrez la liste des défis.",
            repere = "Defis",
            validee = () => ui.PanneauOuvert == "Defis",
        });
        etapes.Add(new Etape
        {
            titre = "À vous de jouer",
            texte = "Pensez à la <b>culture</b> et au <b>tourisme</b> quand la ville grandit, et à la <b>mairie</b> avant " + Texte.Nombre(Equilibrage.PopulationMaxSansMairie) + " habitants.\nCliquez sur un bâtiment pour voir son état et ses réglages. Bonne partie !",
            manuelle = true,
        });
    }

    void Construire()
    {
        Transform racine = ui.Racine;
        cadre = UiRuntime.CreerPanneau(racine, "CadreTutoriel", UiRuntime.Rouge, 5);
        Image imageCadre = cadre.GetComponent<Image>();
        imageCadre.raycastTarget = false;
        imageCadre.fillCenter = false;
        cadre.gameObject.SetActive(false);

        panneau = UiRuntime.CreerPanneau(racine, "Tutoriel", UiRuntime.FondLeger, 20);
        UiRuntime.Placer(panneau, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -200), new Vector2(900, 200));
        VerticalLayoutGroup pile = panneau.gameObject.AddComponent<VerticalLayoutGroup>();
        pile.padding = new RectOffset(32, 32, 22, 22);
        pile.spacing = 8;
        pile.childControlHeight = true;
        pile.childControlWidth = true;
        pile.childForceExpandHeight = false;
        panneau.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        RectTransform entete = UiRuntime.CreerVide(panneau, "Entete");
        UiRuntime.Hauteur(entete, 34);
        titre = UiRuntime.CreerTexte(entete, "Titre", "", 24, TextAnchor.MiddleLeft, UiRuntime.Rouge);
        titre.font = UiRuntime.PoliceManuscrite;
        UiRuntime.Etirer(titre.rectTransform, 0, 0);
        progression = UiRuntime.CreerTexte(entete, "Progression", "", 18, TextAnchor.MiddleRight, UiRuntime.Gris);
        UiRuntime.Etirer(progression.rectTransform, 0, 0);

        texte = UiRuntime.CreerTexte(panneau, "Texte", "", 20, TextAnchor.UpperLeft, UiRuntime.Clair);
        texte.lineSpacing = 1.15f;

        RectTransform pied = UiRuntime.CreerVide(panneau, "Pied");
        UiRuntime.Hauteur(pied, 40);
        Button passer = UiRuntime.CreerBouton(pied, "Passer", "Passer le tutoriel", 17, Terminer, UiRuntime.FondSurvol);
        UiRuntime.Placer(passer.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(210, 38));
        suivant = UiRuntime.CreerBouton(pied, "Suivant", "Suivant", 18, Suivant);
        UiRuntime.Placer(suivant.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(170, 38));
    }

    void Aller(int index)
    {
        courante = index;
        valideeDepuis = -1f;
        if (!Actif) { Terminer(); return; }
        Etape e = etapes[courante];
        titre.text = e.titre;
        texte.text = e.texte;
        progression.text = (courante + 1) + " / " + etapes.Count;
        suivant.GetComponentInChildren<Text>().text = courante == etapes.Count - 1 ? "Terminer" : "Suivant";
        if (Camera.main != null) cameraAuDepart = Camera.main.transform.position;
    }

    public void Suivant()
    {
        Aller(courante + 1);
    }

    public void Terminer()
    {
        courante = -1;
        PlayerPrefs.SetInt(CleDejaVu, 1);
        PlayerPrefs.Save();
        if (panneau != null) Destroy(panneau.gameObject);
        if (cadre != null) Destroy(cadre.gameObject);
    }

    void Update()
    {
        if (!Actif || panneau == null) return;
        if (gameManager.PartieTerminee) { Terminer(); return; }
        Etape e = etapes[courante];

        // Une étape réussie laisse un court instant pour voir le résultat avant la suivante.
        bool reussie = !e.manuelle && e.validee != null && e.validee();
        if (reussie && valideeDepuis < 0f)
        {
            valideeDepuis = Time.unscaledTime;
            titre.text = e.titre + "  <color=" + UiRuntime.Hex(UiRuntime.Vert) + ">: c'est fait !</color>";
        }
        if (valideeDepuis >= 0f && Time.unscaledTime - valideeDepuis > 1.4f) { Suivant(); return; }

        // Cadre doré qui pulse autour de l'élément à utiliser.
        RectTransform cible = e.repere != null ? ui.Repere(e.repere) : null;
        bool montrer = cible != null && cible.gameObject.activeInHierarchy && valideeDepuis < 0f;
        cadre.gameObject.SetActive(montrer);
        if (montrer)
        {
            Vector3[] coins = new Vector3[4];
            cible.GetWorldCorners(coins);
            float marge = 8f + 5f * Mathf.Sin(Time.unscaledTime * 5f);
            cadre.anchorMin = cadre.anchorMax = Vector2.zero;
            cadre.pivot = new Vector2(0.5f, 0.5f);
            cadre.position = (coins[0] + coins[2]) / 2f;
            float echelle = cadre.lossyScale.x > 0f ? cadre.lossyScale.x : 1f;
            cadre.sizeDelta = new Vector2((coins[2].x - coins[0].x) / echelle + marge * 2f, (coins[2].y - coins[0].y) / echelle + marge * 2f);
            Color c = UiRuntime.Rouge;
            c.a = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);
            cadre.GetComponent<Image>().color = c;
        }

        // Le panneau se met en bas quand un panneau latéral ou un message occupe le haut de l'écran.
        panneau.SetAsLastSibling();
    }
}
