using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Assets.Scripts.Others;

public class SettingsBox : MonoBehaviour
{
    // QUality Settings
    public Text quality;
    public Button upQuality;
    public Button lowerQuality;

    int qualityLevel;
    int maxQuality;
    int minQuality;


    // Musique Settings
    public Slider soundSlider;
    public Text volumeText;
    int musiqueVolume;


    // Noise Settings
    public Slider noiseSlider;
    public Text noiseText;
    int noiseVolume;

    //Move Sensibility Settings
    public Slider moveSensitivitySlider;
    public Text moveSensitivityText;
    float moveSensitivity;


    //Move Sensibility Settings
    public Slider orientationSensitivitySlider;
    public Text orientationSensitivityText;
    float orientationSensitivity;



    // Vsync Settings
    public Toggle vsyncToggle;
    int vsyncValue;

    // Return option
    public Button returnButton;
    public Transform mainMenu;

    // Save option
    public Button apply;

    ///Shortcut option
    //rotation
    public Image rotateShortcutZone;
    public Text rotateShortcutText;
    KeyCode rotateShortcut;
    bool isMouseOverRotateZone;

    //destroy
    public Image destroyShortcutZone;
    public Text destroyShortcutText;
    KeyCode destroyShortcut;
    bool isMouseOverDestroyZone;

    //forward
    public Image forwardShortcutZone;
    public Text forwardShortcutText;
    KeyCode forwardShortcut;
    bool isMouseOverForwardZone;

    //backward
    public Image backwardShortcutZone;
    public Text backwardShortcutText;
    KeyCode backwardShortcut;
    bool isMouseOverBackwardZone;

    //left
    public Image leftShortcutZone;
    public Text leftShortcutText;
    KeyCode leftShortcut;
    bool isMouseOverLeftZone;

    //right
    public Image rightShortcutZone;
    public Text rightShortcutText;
    KeyCode rightShortcut;
    bool isMouseOverRightZone;


    bool initialise;
    RectTransform cadre;
    Text libelleQualite, libellePleinEcran, libelleVsync, libelleLissage;
    readonly Dictionary<string, Text> libellesTouches = new Dictionary<string, Text>();
    /// <summary>Raccourci en attente d'une touche (null si aucun).</summary>
    string enAttente;
    float pret;

    static readonly string[] NomsRaccourcis = { "Avancer", "Reculer", "Gauche", "Droite", "Tourner un bâtiment", "Démolir" };

    Settings Reglages
    {
        get
        {
            Manager manager = FindObjectOfType<Manager>();
            return manager != null ? manager.Settings : new Settings();
        }
    }

    void Start()
    {
        Initialiser();
    }

    /// <summary>
    /// L'écran de 2019 est remplacé par une page du carnet construite par le code : chaque réglage agit tout de
    /// suite, et tout est enregistré en quittant l'écran.
    /// </summary>
    void Initialiser()
    {
        if (initialise) return;
        initialise = true;
        foreach (Transform enfant in transform) enfant.gameObject.SetActive(false);
        Image ancienFond = GetComponent<Image>();
        if (ancienFond != null) ancienFond.enabled = false;

        cadre = UiRuntime.CreerPanneau(transform, "Reglages", UiRuntime.Fond, 20);
        UiRuntime.Placer(cadre, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(860, 800));
        cadre.GetComponent<Image>().raycastTarget = true;
        Text titre = UiRuntime.CreerTexte(cadre, "Titre", "Paramètres", 30, TextAnchor.MiddleCenter, UiRuntime.Clair);
        UiRuntime.Placer(titre.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(800, 46));

        float y = -66f;
        SousTitre("Affichage", ref y);
        libelleQualite = Choix("Qualité graphique", ref y, () => ChangerQualite(-1), () => ChangerQualite(1));
        libellePleinEcran = Bascule("Plein écran (F11)", ref y, () => Affichage.Basculer());
        libelleVsync = Bascule("Synchronisation verticale", ref y, () => { Reglages.vsync = Reglages.vsync != 0 ? 0 : 1; Appliquer(); });
        libelleLissage = Choix("Lissage des contours", ref y, () => ChangerLissage(-1), () => ChangerLissage(1));

        SousTitre("Son et caméra", ref y);
        Curseur("Bruitages", ref y, 0f, 100f, true, () => Reglages.noiseVolume, v => Reglages.noiseVolume = (int)v);
        Curseur("Vitesse de déplacement", ref y, 0.5f, 6f, false, () => Reglages.moveSensibility, v => Reglages.moveSensibility = v);
        Curseur("Vitesse de rotation", ref y, 0.5f, 6f, false, () => Reglages.orientationSensibility, v => Reglages.orientationSensibility = v);

        SousTitre("Touches  ·  cliquez une touche, puis appuyez sur la nouvelle", ref y);
        for (int i = 0; i < NomsRaccourcis.Length; i++)
        {
            string nom = NomsRaccourcis[i];
            float x = i % 2 == 0 ? -205f : 205f;
            Text libelle = UiRuntime.CreerTexte(cadre, "Libelle" + nom, nom, 19, TextAnchor.MiddleLeft, UiRuntime.Clair);
            UiRuntime.Placer(libelle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x - 60, y), new Vector2(250, 40));
            Button touche = UiRuntime.CreerBouton(cadre, "Touche" + nom, "", 19, () => { enAttente = nom; pret = Time.unscaledTime + 0.15f; Afficher(); }, UiRuntime.FondLeger);
            UiRuntime.Placer(touche.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x + 115, y), new Vector2(150, 40));
            libellesTouches[nom] = touche.GetComponentInChildren<Text>();
            if (i % 2 == 1) y -= 46f;
        }
        Text note = UiRuntime.CreerTexte(cadre, "Note", "Les flèches du clavier déplacent toujours la caméra. Molette : zoom. Clic droit maintenu : orienter. Molette enfoncée : glisser la carte.", 16, TextAnchor.UpperCenter, UiRuntime.Gris);
        UiRuntime.Placer(note.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y - 4), new Vector2(780, 44));

        Button retour = UiRuntime.CreerBouton(cadre, "Retour", "Retour", 22, Retour);
        UiRuntime.Placer(retour.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-150, 16), new Vector2(260, 46));
        Button defaut = UiRuntime.CreerBouton(cadre, "Defaut", "Touches par défaut", 20, () =>
        {
            Settings neuf = new Settings(), r = Reglages;
            r.shortcutKeyForward = neuf.shortcutKeyForward; r.shortcutKeyBackward = neuf.shortcutKeyBackward; r.shortcutKeyLeft = neuf.shortcutKeyLeft;
            r.shortcutKeyRight = neuf.shortcutKeyRight; r.shortcutKeyRotate = neuf.shortcutKeyRotate; r.shortcutKeyDelete = neuf.shortcutKeyDelete;
            enAttente = null;
            Afficher();
        }, UiRuntime.FondSurvol);
        UiRuntime.Placer(defaut.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(150, 16), new Vector2(260, 46));
    }

    void SousTitre(string texte, ref float y)
    {
        y -= 6f;
        Text t = UiRuntime.CreerTexte(cadre, "SousTitre", texte, 21, TextAnchor.MiddleLeft, UiRuntime.AccentClair);
        UiRuntime.Placer(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(780, 34));
        y -= 38f;
    }

    Text Libelle(string texte, float y)
    {
        Text t = UiRuntime.CreerTexte(cadre, "Libelle", texte, 19, TextAnchor.MiddleLeft, UiRuntime.Clair);
        UiRuntime.Placer(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-200, y), new Vector2(380, 40));
        return t;
    }

    /// <summary>Une ligne « libellé  ◀ valeur ▶ ».</summary>
    Text Choix(string texte, ref float y, UnityEngine.Events.UnityAction moins, UnityEngine.Events.UnityAction plus)
    {
        Libelle(texte, y);
        Button gauche = UiRuntime.CreerBouton(cadre, "Moins", "<", 22, moins, UiRuntime.Accent);
        UiRuntime.Placer(gauche.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(50, y), new Vector2(44, 38));
        Text valeur = UiRuntime.CreerTexte(cadre, "Valeur", "", 19, TextAnchor.MiddleCenter, UiRuntime.Clair);
        UiRuntime.Placer(valeur.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(200, y), new Vector2(240, 40));
        Button droite = UiRuntime.CreerBouton(cadre, "Plus", ">", 22, plus, UiRuntime.Accent);
        UiRuntime.Placer(droite.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(350, y), new Vector2(44, 38));
        y -= 46f;
        return valeur;
    }

    /// <summary>Une ligne « libellé  [oui / non] ».</summary>
    Text Bascule(string texte, ref float y, System.Action action)
    {
        Libelle(texte, y);
        Button b = UiRuntime.CreerBouton(cadre, "Bascule", "", 19, () => { action(); Afficher(); }, UiRuntime.FondLeger);
        UiRuntime.Placer(b.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(200, y), new Vector2(344, 38));
        y -= 46f;
        return b.GetComponentInChildren<Text>();
    }

    readonly List<System.Action> miseAJourCurseurs = new List<System.Action>();

    void Curseur(string texte, ref float y, float min, float max, bool entier, System.Func<float> lire, System.Action<float> ecrire)
    {
        Libelle(texte, y);
        RectTransform piste = UiRuntime.CreerPanneau(cadre, "Curseur", new Color(0, 0, 0, 0.18f), 4);
        UiRuntime.Placer(piste, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(170, y - 16), new Vector2(280, 8));
        RectTransform zonePleine = UiRuntime.CreerVide(piste, "ZonePleine");
        UiRuntime.Etirer(zonePleine, 0, 0);
        RectTransform plein = UiRuntime.CreerPanneau(zonePleine, "Plein", UiRuntime.AccentClair, 4);
        plein.offsetMin = plein.offsetMax = Vector2.zero;
        RectTransform zonePoignee = UiRuntime.CreerVide(piste, "ZonePoignee");
        UiRuntime.Etirer(zonePoignee, 0, 0);
        RectTransform poignee = UiRuntime.CreerVide(zonePoignee, "Poignee");
        poignee.sizeDelta = new Vector2(24, 0);
        poignee.offsetMin = new Vector2(-12, -9);
        poignee.offsetMax = new Vector2(12, 9);
        Image rond = poignee.gameObject.AddComponent<Image>();
        rond.sprite = UiRuntime.Cercle;
        rond.color = UiRuntime.Clair;
        Slider curseur = piste.gameObject.AddComponent<Slider>();
        curseur.fillRect = plein;
        curseur.handleRect = poignee;
        curseur.targetGraphic = rond;
        curseur.minValue = min;
        curseur.maxValue = max;
        curseur.wholeNumbers = entier;
        Text valeur = UiRuntime.CreerTexte(cadre, "Valeur", "", 19, TextAnchor.MiddleRight, UiRuntime.Gris);
        UiRuntime.Placer(valeur.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(360, y), new Vector2(70, 40));
        System.Action montrer = () => valeur.text = entier ? Mathf.RoundToInt(lire()).ToString() : lire().ToString("0.0");
        curseur.onValueChanged.AddListener(v => { ecrire(v); montrer(); });
        miseAJourCurseurs.Add(() => { curseur.SetValueWithoutNotify(Mathf.Clamp(lire(), min, max)); montrer(); });
        y -= 46f;
    }

    void ChangerQualite(int sens)
    {
        Settings r = Reglages;
        r.quality = Mathf.Clamp(r.quality + sens, 0, QualitySettings.names.Length - 1);
        Appliquer();
    }

    static readonly int[] Lissages = { 0, 2, 4, 8 };

    void ChangerLissage(int sens)
    {
        Settings r = Reglages;
        int i = Mathf.Max(0, System.Array.IndexOf(Lissages, r.lissage));
        r.lissage = Lissages[Mathf.Clamp(i + sens, 0, Lissages.Length - 1)];
        Appliquer();
    }

    void Appliquer()
    {
        Affichage.AppliquerLesReglages(Reglages);
        Afficher();
    }

    KeyCode Lire(string nom)
    {
        Settings r = Reglages;
        switch (nom)
        {
            case "Avancer": return r.shortcutKeyForward;
            case "Reculer": return r.shortcutKeyBackward;
            case "Gauche": return r.shortcutKeyLeft;
            case "Droite": return r.shortcutKeyRight;
            case "Tourner un bâtiment": return r.shortcutKeyRotate;
            default: return r.shortcutKeyDelete;
        }
    }

    void Ecrire(string nom, KeyCode touche)
    {
        Settings r = Reglages;
        // Une touche ne sert qu'à une chose : celle qui la portait prend l'ancienne touche du raccourci modifié.
        KeyCode ancienne = Lire(nom);
        foreach (string autre in NomsRaccourcis)
            if (autre != nom && Lire(autre) == touche) Poser(r, autre, ancienne);
        Poser(r, nom, touche);
    }

    static void Poser(Settings r, string nom, KeyCode touche)
    {
        switch (nom)
        {
            case "Avancer": r.shortcutKeyForward = touche; break;
            case "Reculer": r.shortcutKeyBackward = touche; break;
            case "Gauche": r.shortcutKeyLeft = touche; break;
            case "Droite": r.shortcutKeyRight = touche; break;
            case "Tourner un bâtiment": r.shortcutKeyRotate = touche; break;
            default: r.shortcutKeyDelete = touche; break;
        }
    }

    void Afficher()
    {
        if (cadre == null) return;
        Settings r = Reglages;
        string[] qualites = QualitySettings.names;
        string[] enFrancais = { "Très basse", "Basse", "Moyenne", "Haute", "Très haute", "Ultra" };
        int q = Mathf.Clamp(r.quality, 0, qualites.Length - 1);
        libelleQualite.text = q < enFrancais.Length && qualites.Length == enFrancais.Length ? enFrancais[q] : qualites[q];
        libellePleinEcran.text = Affichage.PleinEcran ? "oui" : "non (fenêtre)";
        libelleVsync.text = r.vsync != 0 ? "oui" : "non (144 images/s au plus)";
        libelleLissage.text = r.lissage == 0 ? "aucun" : "×" + r.lissage;
        foreach (string nom in NomsRaccourcis)
        {
            bool attend = enAttente == nom;
            libellesTouches[nom].text = attend ? "appuyez…" : Touches.Nom(Lire(nom));
            libellesTouches[nom].color = attend ? UiRuntime.Rouge : UiRuntime.Clair;
        }
        foreach (System.Action a in miseAJourCurseurs) a();
    }

    public void Retour()
    {
        enAttente = null;
        SavesManager.SaveSettings();
        MouseRayCast souris = FindObjectOfType<MouseRayCast>();
        if (souris != null) souris.UpdateSettings();
        if (mainMenu != null) mainMenu.gameObject.SetActive(true);
        gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        Initialiser();
        enAttente = null;
        Afficher();
    }

    static readonly KeyCode[] touches = (KeyCode[])System.Enum.GetValues(typeof(KeyCode));

    void Update()
    {
        if (enAttente == null)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Retour();
            else if (Time.frameCount % 15 == 0) Afficher();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape)) { enAttente = null; Afficher(); return; }
        if (Time.unscaledTime < pret || !Input.anyKeyDown) return;
        foreach (KeyCode touche in touches)
        {
            // Ni la souris ni les manettes, ni les touches réservées.
            if (touche >= KeyCode.Mouse0 || touche == KeyCode.None || touche == KeyCode.F11 || touche == KeyCode.Space || !Input.GetKeyDown(touche)) continue;
            Ecrire(enAttente, touche);
            enAttente = null;
            Afficher();
            break;
        }
    }
}
