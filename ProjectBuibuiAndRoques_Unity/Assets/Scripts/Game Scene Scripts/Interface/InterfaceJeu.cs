using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interface de la partie, construite entièrement par le code : bandeau du haut (argent, population,
/// bonheur, chrono, score), alertes, menu de construction par familles, panneaux latéraux (ville et impôts,
/// lois, bonus, défis, journal), fiche du bâtiment sélectionné, messages, infobulles et écran de fin.
/// Ce fichier contient l'ossature ; les panneaux sont dans InterfaceJeu.Panneaux.cs.
/// </summary>
public partial class InterfaceJeu : MonoBehaviour
{
    public static InterfaceJeu Instance { get; private set; }

    const float DureeMessage = 5f;
    static readonly Color Violet = new Color(0.49f, 0.38f, 0.64f, 1f);

    GameManager gameManager;
    MouseRayCast souris;
    Transform racine;
    readonly Dictionary<string, RectTransform> reperes = new Dictionary<string, RectTransform>();
    float prochainRafraichissement;
    int tourDeRafraichissement;
    Manager gestionnaire;

    Ville V { get { return gameManager.ville; } }

    // Bandeau du haut
    Text texteArgent, texteRevenu, textePopulation, texteLogements, texteBonheur, texteCulture, texteAttractivite;
    Image jaugeBonheur, jaugeCulture, jaugeAttractivite, jaugeMois;
    Text texteChrono, texteMois, texteScore, texteRecord, texteDefis;
    Image iconeLecture;
    Text texteVitesse;
    Button boutonAnnuler;
    RectTransform panneauObjectif;
    Text texteObjectif;
    Image fondLecture;

    // Alertes
    RectTransform zoneAlertes;
    readonly List<Button> pucesAlerte = new List<Button>();

    // Menu de construction
    readonly Dictionary<string, Button> boutonsFamille = new Dictionary<string, Button>();
    readonly Dictionary<string, RectTransform> plateaux = new Dictionary<string, RectTransform>();
    readonly List<Carte> cartes = new List<Carte>();
    string familleOuverte;
    GameObject modeleRoute;
    Image fondDemolition;
    Image fondAmelioration;
    Image fondTampon;
    Image fondVues;
    RectTransform encartDemande;
    Text texteDemande;
    RectTransform bandeauAide;
    Text texteAide;
    RectTransform bulleCurseur;
    RectTransform noteCurseur;
    Text texteNoteCurseur;
    RectTransform encartPlaintes;
    Text textePlaintes;
    float prochainesPlaintes;
    Text texteBulleCurseur;

    // Messages et infobulles
    RectTransform bandeauMessage;
    Text texteMessage;
    readonly Queue<string> messagesEnAttente = new Queue<string>();
    float finMessage;
    RectTransform infobulle;
    Text texteInfobulle, piedInfobulle;
    RectTransform chiffresInfobulle;
    readonly List<RectTransform> pucesInfobulle = new List<RectTransform>();
    Infobulle infobulleActive;
    /// <summary>Position imposée à l'infobulle (captures automatiques, où la souris n'est pas pilotée).</summary>
    public Vector2? PositionInfobulleForcee;

    class Carte
    {
        public Amenagement modele;
        public GameObject prefab;
        public Text prix;
        public Image voile;
        public GameObject verrou;
    }

    /// <summary>Élément de l'interface désigné par un nom, pour que le tutoriel puisse le montrer.</summary>
    public RectTransform Repere(string nom)
    {
        RectTransform rt;
        return reperes.TryGetValue(nom, out rt) ? rt : null;
    }

    public string FamilleOuverte { get { return familleOuverte; } }
    public string PanneauOuvert { get { return panneauOuvert; } }
    public Transform Racine { get { return racine; } }

    void Awake()
    {
        Instance = this;
        gameManager = GetComponent<GameManager>();
        souris = FindObjectOfType<MouseRayCast>(true);
        Canvas canvas = UiRuntime.CreerCanvas(transform, "Interface", 10);
        racine = canvas.transform;
        gameObject.AddComponent<Vues>().Installer(racine);
        gameObject.AddComponent<Bulles>().Installer(this, racine);

        ConstruireBandeau();
        ConstruireRessources();
        ConstruireAlertes();
        ConstruirePlaintes();
        ConstruireDuel();
        if (GetComponent<Flux>() == null) gameObject.AddComponent<Flux>();
        if (GetComponent<Facades>() == null) gameObject.AddComponent<Facades>();
        ConstruireMenuConstruction();
        ConstruirePanneaux();
        ConstruireFiche();
        ConstruireMessages();
        ConstruireFin();
        ConstruireInfobulle();
        AdapterMenuPause();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    static Sprite Icone(string nom)
    {
        return BanqueInterface.Sprite(nom);
    }

    #region Bandeau du haut

    /// <summary>Pastille du bandeau : une icône, une valeur, une ligne secondaire.</summary>
    RectTransform CreerPastille(Transform parent, string nom, float x, float largeur, string icone, Color couleurIcone, out Text valeur, out Text detail)
    {
        RectTransform p = UiRuntime.CreerPanneau(parent, nom, UiRuntime.Fond, 16);
        UiRuntime.Placer(p, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -14), new Vector2(largeur, 68));
        Image i = UiRuntime.CreerIcone(p, "Icone", Icone(icone), couleurIcone);
        UiRuntime.Placer(i.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(36, 36));
        valeur = UiRuntime.CreerTexte(p, "Valeur", "", 26, TextAnchor.MiddleLeft, UiRuntime.Clair);
        UiRuntime.Placer(valeur.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -6), new Vector2(largeur - 68, 34));
        valeur.horizontalOverflow = HorizontalWrapMode.Overflow;
        detail = UiRuntime.CreerTexte(p, "Detail", "", 16, TextAnchor.MiddleLeft, UiRuntime.Gris);
        UiRuntime.Placer(detail.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(60, 7), new Vector2(largeur - 68, 22));
        detail.horizontalOverflow = HorizontalWrapMode.Overflow;
        p.GetComponent<Image>().raycastTarget = true;
        reperes[nom] = p;
        return p;
    }

    Image CreerJauge(RectTransform pastille, Color couleur)
    {
        RectTransform fond = UiRuntime.CreerPanneau(pastille, "Jauge", new Color(0, 0, 0, 0.13f), 3);
        fond.anchorMin = new Vector2(0, 0);
        fond.anchorMax = new Vector2(1, 0);
        fond.pivot = new Vector2(0.5f, 0);
        fond.offsetMin = new Vector2(60, 9);
        fond.offsetMax = new Vector2(-14, 15);
        fond.GetComponent<Image>().raycastTarget = false;
        RectTransform plein = UiRuntime.CreerPanneau(fond, "Plein", couleur, 3);
        plein.anchorMin = Vector2.zero;
        plein.anchorMax = new Vector2(0.5f, 1);
        plein.offsetMin = Vector2.zero;
        plein.offsetMax = Vector2.zero;
        Image image = plein.GetComponent<Image>();
        image.raycastTarget = false;
        // Remplissage en hachures de crayon.
        image.sprite = UiRuntime.Hachures;
        image.type = Image.Type.Tiled;
        return image;
    }

    static void Remplir(Image jauge, float part)
    {
        jauge.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(part), 1);
    }

    void ConstruireBandeau()
    {
        Text inutile;
        RectTransform argent = CreerPastille(racine, "Argent", 14, 268, "Coin", UiRuntime.Or, out texteArgent, out texteRevenu);
        Infobulle.Ajouter(argent, () => "<b>Caisse de la ville</b>\nDessous, ce qu'elle gagne ou perd chaque mois.\nScore : 1 point par " + Texte.Euros(Equilibrage.EurosParPointArgent) + " en caisse (" + Texte.Euros(Equilibrage.CagnotteToleree) + " au plus) et par " + Texte.Euros(Equilibrage.EurosParPointRevenu) + " de revenu.");

        RectTransform pop = CreerPastille(racine, "Population", 290, 262, "MultiPlayer", UiRuntime.Bleu, out textePopulation, out texteLogements);
        Infobulle.Ajouter(pop, () => "<b>Population</b>\nOn arrive s'il reste des logements et si le bonheur dépasse " + Equilibrage.BonheurMinPourArriver + " %. Sous " + Equilibrage.BonheurDepart + " %, on repart.\nChômage : " + DetailChomage(V, false) + "." + TexteFreins());

        RectTransform bonheur = CreerPastille(racine, "Bonheur", 560, 190, "SmileyHappy", UiRuntime.Vert, out texteBonheur, out inutile);
        jaugeBonheur = CreerJauge(bonheur, UiRuntime.Vert);
        Infobulle.Ajouter(bonheur, DetailBonheur);

        RectTransform culture = CreerPastille(racine, "Culture", 758, 170, "Culture", UiRuntime.AccentClair, out texteCulture, out inutile);
        jaugeCulture = CreerJauge(culture, UiRuntime.AccentClair);
        Infobulle.Ajouter(culture, "<b>Culture</b>\nUn point de culture couvre " + Equilibrage.HabitantsParPointDeCulture + " habitants.");

        RectTransform attrait = CreerPastille(racine, "Attractivite", 936, 158, "Tourisme", UiRuntime.Orange, out texteAttractivite, out inutile);
        jaugeAttractivite = CreerJauge(attrait, UiRuntime.Orange);
        Infobulle.Ajouter(attrait, "<b>Attractivité</b>\nUn point de tourisme couvre " + Equilibrage.HabitantsParPointDeTourisme + " habitants et rapporte des recettes.");

        // À droite : menu, défis, score, chrono
        RectTransform droite = UiRuntime.CreerVide(racine, "Droite");
        UiRuntime.Placer(droite, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -14), new Vector2(760, 68));

        Button menu = UiRuntime.CreerBoutonIcone(droite, "Menu", Icone("Settings"), OuvrirMenuPause, UiRuntime.FondLeger, 16);
        UiRuntime.Placer(menu.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(68, 68));
        Infobulle.Ajouter(menu, "Menu : sauvegarder, réglages, quitter (Échap)");

        Button defis = UiRuntime.CreerBouton(droite, "Defis", "", 20, () => BasculerPanneau("Defis"), UiRuntime.FondLeger);
        UiRuntime.Placer(defis.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-76, 0), new Vector2(150, 68));
        texteDefis = defis.GetComponentInChildren<Text>();
        Infobulle.Ajouter(defis, "Défis : " + Texte.Nombre(Equilibrage.PointsParDefi) + " points chacun");
        reperes["Defis"] = defis.GetComponent<RectTransform>();

        RectTransform score = UiRuntime.CreerPanneau(droite, "Score", UiRuntime.Fond, 16);
        UiRuntime.Placer(score, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-234, 0), new Vector2(210, 68));
        Image trophee = UiRuntime.CreerIcone(score, "Icone", Icone("Trophy"), UiRuntime.Or);
        UiRuntime.Placer(trophee.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(34, 34));
        texteScore = UiRuntime.CreerTexte(score, "Valeur", "", 26, TextAnchor.MiddleLeft, UiRuntime.Clair);
        UiRuntime.Placer(texteScore.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(58, -6), new Vector2(150, 34));
        texteRecord = UiRuntime.CreerTexte(score, "Detail", "", 16, TextAnchor.MiddleLeft, UiRuntime.Gris);
        UiRuntime.Placer(texteRecord.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(58, 7), new Vector2(150, 22));
        Infobulle.Ajouter(score, () => DetailScore(V.CalculerScore()));
        reperes["Score"] = score;

        RectTransform chrono = UiRuntime.CreerPanneau(droite, "Chrono", UiRuntime.Fond, 16);
        UiRuntime.Placer(chrono, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-452, 0), new Vector2(356, 68));
        Button lecture = UiRuntime.CreerBoutonIcone(chrono, "Lecture", Icone("Play"), BasculerPause, new Color(0.62f, 0.80f, 0.56f), 13);
        UiRuntime.Placer(lecture.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(52, 52));
        iconeLecture = lecture.transform.Find("Icone").GetComponent<Image>();
        fondLecture = lecture.GetComponent<Image>();
        Infobulle.Ajouter(lecture, "Lecture / pause (Espace)");
        reperes["Lecture"] = lecture.GetComponent<RectTransform>();
        texteChrono = UiRuntime.CreerTexte(chrono, "Temps", "", 32, TextAnchor.MiddleLeft, UiRuntime.Clair);
        UiRuntime.Placer(texteChrono.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(74, -4), new Vector2(130, 40));
        texteMois = UiRuntime.CreerTexte(chrono, "Mois", "", 16, TextAnchor.MiddleRight, UiRuntime.Gris);
        UiRuntime.Placer(texteMois.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -10), new Vector2(110, 28));
        jaugeMois = CreerJauge(chrono, UiRuntime.AccentClair);
        jaugeMois.rectTransform.parent.GetComponent<RectTransform>().offsetMin = new Vector2(74, 9);
        jaugeMois.rectTransform.parent.GetComponent<RectTransform>().offsetMax = new Vector2(-84, 15);

        Button vitesse = UiRuntime.CreerBouton(chrono, "Vitesse", "x1", 18, () => gameManager.Vitesse = gameManager.Vitesse >= 3f ? 1f : gameManager.Vitesse + 1f, UiRuntime.FondSurvol);
        UiRuntime.Placer(vitesse.GetComponent<RectTransform>(), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-10, 6), new Vector2(66, 32));
        texteVitesse = vitesse.GetComponentInChildren<Text>();
        Infobulle.Ajouter(vitesse, "Vitesse du jeu : x1, x2, x3 (touches 1, 2, 3).");
        reperes["Vitesse"] = vitesse.GetComponent<RectTransform>();
        Infobulle.Ajouter(chrono, "Un mois passe toutes les " + Equilibrage.DureeTourSecondes + " secondes. La barre montre où il en est.");
        reperes["Chrono"] = chrono;

        // Objectif intermédiaire en cours, sous le bandeau de droite
        panneauObjectif = UiRuntime.CreerPanneau(racine, "Objectif", UiRuntime.Fond, 14);
        UiRuntime.Placer(panneauObjectif, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -88), new Vector2(752, 46));
        Image cible = UiRuntime.CreerIcone(panneauObjectif, "Icone", Icone("Flag"), UiRuntime.Or);
        UiRuntime.Placer(cible.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(22, 22));
        texteObjectif = UiRuntime.CreerTexte(panneauObjectif, "Text", "", 17, TextAnchor.MiddleLeft, UiRuntime.Clair);
        UiRuntime.Etirer(texteObjectif.rectTransform, 48, 2);
        texteObjectif.rectTransform.offsetMax = new Vector2(-10, -2);
        // Un objectif long se resserre, puis passe sur deux lignes : il ne sort jamais de son cartouche.
        texteObjectif.horizontalOverflow = HorizontalWrapMode.Wrap;
        texteObjectif.resizeTextForBestFit = true;
        texteObjectif.resizeTextMinSize = 12;
        texteObjectif.resizeTextMaxSize = 17;
        Infobulle.Ajouter(panneauObjectif, "Objectif : atteignez la cible avant le mois indiqué pour toucher la prime.");
        panneauObjectif.gameObject.SetActive(false);
        reperes["Objectif"] = panneauObjectif;
    }

    /// <summary>Ce qui freine la croissance, en liste pour une infobulle (chaîne vide si rien ne freine).</summary>
    string TexteFreins()
    {
        List<string> freins = V.FreinsCroissance();
        if (freins.Count == 0) return V.Population > 0 ? "\n<color=" + UiRuntime.Hex(UiRuntime.Vert) + ">Rien ne freine la croissance.</color>" : "";
        string texte = "\n<b>Ce qui freine la croissance :</b>";
        foreach (string f in freins) texte += "\n<color=" + UiRuntime.Hex(UiRuntime.Orange) + ">-</color> " + f;
        return texte;
    }

    /// <summary>Qui est au chômage : par classe, en une ligne (alerte) ou en trois (infobulle).</summary>
    static string DetailChomage(Ville v, bool enLignes)
    {
        string[] noms = { "aisés", "moyens", "ouvriers" };
        int[] chomeurs = { v.PersonneChomageAisee, v.PersonneChomageMoyenne, v.PersonneChomageOuvriere };
        int[] population = { v.PopulationAisee, v.PopulationMoyenne, v.PopulationOuvriere };
        List<string> parts = new List<string>();
        for (int i = 0; i < 3; i++)
        {
            if (chomeurs[i] <= 0 && !enLignes) continue;
            string taux = population[i] > 0 ? " (" + Texte.Pourcent(100f * chomeurs[i] / population[i]) + ")" : "";
            parts.Add(enLignes ? "Classe " + (i == 0 ? "aisée" : i == 1 ? "moyenne" : "ouvrière") + " : " + Texte.Nombre(chomeurs[i]) + " sans emploi sur " + Texte.Nombre(population[i]) + taux
                : Texte.Nombre(chomeurs[i]) + " " + noms[i]);
        }
        if (parts.Count == 0) return "personne";
        return string.Join(enLignes ? "\n" : ", ", parts.ToArray());
    }

    string DetailBonheur()
    {
        string texte = "<b>Bonheur : " + Texte.Pourcent(V.Bonheur) + "</b>";
        foreach (Ville.FacteurBonheur f in V.DetailBonheur())
        {
            if (f.Max <= 0 && Mathf.Abs(f.Points) < 0.5f) continue;
            Color c = f.Points < 0 ? UiRuntime.Rouge : f.Max > 0 && f.Points < f.Max * 0.75f ? UiRuntime.Orange : UiRuntime.Vert;
            texte += "\n" + f.Nom + "  <color=" + UiRuntime.Hex(c) + ">" + (f.Points < 0 ? "" : "+") + f.Points.ToString("0") + "</color>" + (f.Max > 0 ? " / " + f.Max.ToString("0") : "");
        }
        texte += "\nAisés " + Texte.Pourcent(V.BonheurAisee) + " · moyens " + Texte.Pourcent(V.BonheurMoyenne) + " · ouvriers " + Texte.Pourcent(V.BonheurOuvriere);
        return texte;
    }

    string DetailScore(Score s)
    {
        return "<b>Score : " + Texte.Nombre(s.Total) + "</b>\n"
            + "Population  " + Texte.Nombre(s.PointsPopulation) + "\n"
            + "Argent  " + Texte.Nombre(s.PointsArgent) + "\n"
            + "Revenu  " + Texte.Nombre(s.PointsRevenu) + "\n"
            + "Bonheur  " + Texte.Nombre(s.PointsBonheur) + "\n"
            + "Défis  " + Texte.Nombre(s.PointsDefis) + "  (" + s.DefisRemportes + " / " + V.Defis.Count + ")";
    }

    void BasculerPause()
    {
        gameManager.BasculerLaPause();
    }

    void OuvrirMenuPause()
    {
        if (souris != null && souris.boxPause != null) souris.boxPause.SetActive(true);
    }

    void RafraichirBandeau()
    {
        Ville v = V;
        texteArgent.text = Texte.Euros(v.Argent);
        texteRevenu.text = Texte.EurosSigne(v.Revenu) + " / mois";
        texteRevenu.color = v.Revenu >= 0 ? UiRuntime.Vert : UiRuntime.Rouge;
        textePopulation.text = Texte.Nombre(v.Population);
        string variation = v.NumeroTour > 0 && v.VariationPopulation != 0 ? "   (" + Texte.NombreSigne(v.VariationPopulation) + ")" : "";
        texteLogements.text = "places : " + Texte.Nombre(v.CapaciteLogement) + variation;
        texteLogements.color = v.VariationPopulation < 0 ? UiRuntime.Rouge : v.CapaciteLogement > 0 && v.Population >= v.CapaciteLogement ? UiRuntime.Orange : UiRuntime.Gris;
        texteBonheur.text = Texte.Pourcent(v.Bonheur);
        Color couleurBonheur = v.Bonheur >= Equilibrage.BonheurMinPourArriver ? UiRuntime.Vert : v.Bonheur >= Equilibrage.BonheurDepart ? UiRuntime.Orange : UiRuntime.Rouge;
        jaugeBonheur.color = couleurBonheur;
        Remplir(jaugeBonheur, v.Bonheur / 100f);
        texteCulture.text = Texte.Pourcent(v.Culture);
        Remplir(jaugeCulture, v.Culture / 100f);
        texteAttractivite.text = Texte.Pourcent(v.Attractivite);
        Remplir(jaugeAttractivite, v.Attractivite / 100f);

        texteChrono.text = Texte.Duree(gameManager.SecondesAffichees);
        texteChrono.color = gameManager.Config.AUneLimiteDeTemps && gameManager.SecondesAffichees <= 60 ? UiRuntime.Rouge : UiRuntime.Clair;
        texteMois.text = v.JeuEnPause ? "en pause" : "mois " + (v.NumeroTour + 1);
        texteVitesse.text = "x" + Mathf.RoundToInt(gameManager.Vitesse);
        texteMois.color = v.JeuEnPause ? UiRuntime.Orange : UiRuntime.Gris;
        Remplir(jaugeMois, gameManager.AvancementDuMois);
        iconeLecture.sprite = Icone(v.JeuEnPause ? "Play" : "Pause");
        iconeLecture.enabled = iconeLecture.sprite != null;
        UiRuntime.Teinter(fondLecture.GetComponent<Button>(), v.JeuEnPause ? new Color(0.62f, 0.80f, 0.56f) : UiRuntime.FondLeger);

        if (gameManager.Config.ScoreEnregistre)
        {
            texteScore.text = Texte.Nombre(v.CalculerScore().Total);
            int record = gameManager.MeilleurScore;
            texteRecord.text = record > 0 ? "record " + Texte.Nombre(record) : "pas de record";
        }
        else
        {
            texteScore.text = "libre";
            texteRecord.text = "sans score";
        }
        texteDefis.text = "Défis " + v.NombreDefisRemportes + "/" + v.Defis.Count;

        RafraichirRessource(texteEau, jaugeEau, v.EauProduite, v.EauConsomme, UiRuntime.Bleu);
        RafraichirRessource(texteEnergie, jaugeEnergie, v.EnergieProduite, v.EnergieConsomme, UiRuntime.Orange);
        RafraichirRessource(texteNourriture, jaugeNourriture, v.NourritureProduite, v.NourritureConsomme, UiRuntime.Vert);
        RafraichirEmploiEtPollution();

        Objectif objectif = v.ObjectifEnCours;
        panneauObjectif.gameObject.SetActive(objectif != null && !gameManager.PartieTerminee);
        if (objectif != null)
        {
            int reste = objectif.TourLimite - v.NumeroTour;
            texteObjectif.text = objectif.Description + "   <color=" + UiRuntime.Hex(UiRuntime.Or) + ">prime " + Texte.Euros(objectif.Prime) + "</color>   <color=" + UiRuntime.Hex(reste <= 3 ? UiRuntime.Rouge : UiRuntime.Gris) + ">reste " + reste + " mois</color>";
        }
    }

    #endregion

    #region Ressources

    Text texteEau, texteEnergie, texteNourriture;
    Image jaugeEau, jaugeEnergie, jaugeNourriture;

    /// <summary>Deuxième ligne du bandeau : eau, électricité, nourriture, chacune avec sa couverture des besoins.</summary>
    void ConstruireRessources()
    {
        PetitePastille("Eau", 14, 236, "Water", UiRuntime.Bleu, out texteEau, out jaugeEau,
            () => "<b>Eau</b>  ·  consommée / produite\nProduite : " + Texte.Nombre(V.EauProduite) + "\nConsommée : " + Texte.Nombre(V.EauConsomme) + "\nLes habitants en consomment " + Equilibrage.EauParHabitant + " chacun ; les fermes, les usines et les centrales aussi.\nLes stations d'eau règlent seules leur production sur les besoins.");
        PetitePastille("Electricite", 256, 236, "Energy", UiRuntime.Orange, out texteEnergie, out jaugeEnergie,
            () => "<b>Électricité</b>  ·  consommée / produite\nProduite : " + Texte.Nombre(V.EnergieProduite) + "\nConsommée : " + Texte.Nombre(V.EnergieConsomme) + "\nVent du mois : " + Texte.Pourcent(100f * V.Vent) + " (les éoliennes donnent entre " + Mathf.Round(Equilibrage.ProductionEolienneMin * 100f) + " et 100 % selon le vent).\nUne centrale a besoin de son personnel pour tourner à plein.");
        PetitePastille("Nourriture", 498, 236, "Leaf", UiRuntime.Vert, out texteNourriture, out jaugeNourriture,
            () => "<b>Nourriture</b>  ·  consommée / produite\nProduite : " + Texte.Nombre(V.NourritureProduite) + "\nConsommée : " + Texte.Nombre(V.NourritureConsomme) + "\nUne ferme récolte moitié moins sans personnel, et moins encore si la ville manque d'eau.");
        Image inutile;
        PetitePastille("Emploi", 740, 206, "Hammer", UiRuntime.Gris, out texteEmploi, out inutile,
            () => "<b>Emploi</b>\n" + (V.PersonneChomage > 0 ? Texte.Nombre(V.PersonneChomage) + " habitants sans emploi :\n" + DetailChomage(V, true) : "Tout le monde travaille.") + "\nChaque classe a ses emplois : les cartes du menu Emplois disent qui chaque bâtiment embauche. Sans emploi, une classe est moins heureuse et ne paie pas d'impôt.");
        inutile.rectTransform.parent.gameObject.SetActive(false);
        PetitePastille("Pollution", 952, 194, "Cloud", UiRuntime.Gris, out textePollution, out jaugePollution,
            () => "<b>Pollution : " + Texte.Nombre(V.Pollution) + " sur 100</b>\nElle retire " + Texte.Nombre(V.Pollution * Equilibrage.BonheurPerduParPointDePollution) + " points de bonheur et " + Texte.Nombre(V.Pollution * Equilibrage.AttractivitePerdueParPointDePollution) + " points d'attractivité.\nCentrale à charbon et usines en sont la cause ; parcs et forêts l'absorbent. Elle se dilue quand la ville grandit.");
    }

    Text texteEmploi, textePollution;
    Image jaugePollution;

    void PetitePastille(string nom, float x, float largeur, string icone, Color couleur, out Text valeur, out Image jauge, System.Func<string> aide)
    {
        RectTransform p = UiRuntime.CreerPanneau(racine, nom, UiRuntime.Fond, 14);
        UiRuntime.Placer(p, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -88), new Vector2(largeur, 52));
        p.GetComponent<Image>().raycastTarget = true;
        Image i = UiRuntime.CreerIcone(p, "Icone", Icone(icone), couleur);
        UiRuntime.Placer(i.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(26, 26));
        valeur = UiRuntime.CreerTexte(p, "Valeur", "", 17, TextAnchor.MiddleLeft, UiRuntime.Clair);
        UiRuntime.Placer(valeur.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -8), new Vector2(largeur - 58, 24));
        valeur.horizontalOverflow = HorizontalWrapMode.Overflow;
        jauge = CreerJauge(p, couleur);
        RectTransform fond = jauge.rectTransform.parent.GetComponent<RectTransform>();
        fond.offsetMin = new Vector2(50, 10);
        fond.offsetMax = new Vector2(-16, 16);
        Infobulle.Ajouter(p, aide);
        reperes[nom] = p;
    }

    void RafraichirEmploiEtPollution()
    {
        Ville v = V;
        int chomeurs = v.PersonneChomage;
        bool grave = chomeurs > v.Population * 0.15f;
        texteEmploi.text = v.Population == 0 ? "—" : chomeurs == 0 ? "plein emploi" : Texte.Nombre(chomeurs) + " sans emploi";
        texteEmploi.color = chomeurs == 0 ? UiRuntime.Vert : grave ? UiRuntime.Rouge : UiRuntime.Clair;
        // Le texte tient toute la hauteur : pas de jauge sous l'emploi.
        texteEmploi.rectTransform.anchoredPosition = new Vector2(50, -14);
        float pollution = v.Pollution;
        textePollution.text = pollution < 1f ? "air pur" : "pollution " + Texte.Nombre(pollution);
        Color c = pollution >= 40f ? UiRuntime.Rouge : pollution >= 15f ? UiRuntime.Orange : UiRuntime.Vert;
        textePollution.color = pollution >= 15f ? c : UiRuntime.Clair;
        jaugePollution.color = c;
        Remplir(jaugePollution, pollution / 100f);
    }

    /// <summary>Grand nombre en abrégé : 1,2 M, 87 k.</summary>
    static string Abrege(float n)
    {
        if (n >= 1000000f) return (n / 1000000f).ToString("0.#").Replace('.', ',') + " M";
        if (n >= 10000f) return Mathf.Round(n / 1000f) + " k";
        return Texte.Nombre(n);
    }

    void RafraichirRessource(Text texte, Image jauge, float produit, float besoin, Color couleur)
    {
        // Consommé sur produit : la jauge montre la part de la production déjà prise. Pleine et rouge, c'est la pénurie.
        bool garanti = V.RessourcesGaranties;
        bool penurie = besoin > produit && !garanti;
        float usage = produit > 0f ? besoin / produit : besoin > 0f ? 1f : 0f;
        // En pénurie, un seul chiffre : ce qui manque. Le détail reste dans l'infobulle.
        texte.text = penurie ? "<color=" + UiRuntime.Hex(UiRuntime.Rouge) + "><b>manque " + Abrege(besoin - produit) + "</b></color>"
            : Abrege(besoin) + " / " + Abrege(produit) + (garanti && besoin > produit ? "  <color=" + UiRuntime.Hex(UiRuntime.Vert) + ">couvert</color>" : "");
        jauge.color = penurie ? UiRuntime.Rouge : usage > 0.9f ? UiRuntime.Orange : couleur;
        Remplir(jauge, Mathf.Clamp01(usage));
    }

    #endregion

    #region Alertes

    void ConstruireAlertes()
    {
        zoneAlertes = UiRuntime.CreerVide(racine, "Alertes");
        UiRuntime.Placer(zoneAlertes, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -148), new Vector2(520, 400));
        VerticalLayoutGroup pile = zoneAlertes.gameObject.AddComponent<VerticalLayoutGroup>();
        pile.spacing = 6;
        pile.childControlHeight = true;
        pile.childControlWidth = false;
        pile.childForceExpandHeight = false;
        pile.childForceExpandWidth = false;
        pile.childAlignment = TextAnchor.UpperLeft;
        reperes["Alertes"] = zoneAlertes;

        enteteAlertes = UiRuntime.CreerBouton(zoneAlertes, "Entete", "", 16, () => { alertesRepliees = !alertesRepliees; RafraichirAlertes(); }, UiRuntime.FondLeger);
        UiRuntime.Hauteur(enteteAlertes, 30);
        enteteAlertes.GetComponent<RectTransform>().sizeDelta = new Vector2(250, 30);
        Infobulle.Ajouter(enteteAlertes, "Replie ou déplie la colonne des alertes. Les plus graves sont en haut ; cliquez une alerte pour agir ou aller voir.");
        puceSuite = UiRuntime.CreerBouton(zoneAlertes, "Suite", "", 16, () => { alertesToutes = !alertesToutes; RafraichirAlertes(); }, UiRuntime.FondLeger);
        UiRuntime.Hauteur(puceSuite, 30);
        puceSuite.GetComponent<RectTransform>().sizeDelta = new Vector2(250, 30);
    }

    const int AlertesMontrees = 5;
    Button enteteAlertes, puceSuite;
    bool alertesRepliees, alertesToutes;

    static int Gravite(Color c)
    {
        return c == UiRuntime.Rouge ? 0 : c == UiRuntime.Orange ? 1 : 2;
    }

    /// <summary>
    /// L'encart en marge du carnet : les trois motifs de plainte les plus répandus parmi les agents suivis
    /// (habitants du registre, camions de livraison), comptés en temps réel.
    /// </summary>
    void ConstruirePlaintes()
    {
        encartPlaintes = UiRuntime.CreerPanneau(racine, "Plaintes", UiRuntime.FondLeger, 10);
        UiRuntime.Placer(encartPlaintes, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -148), new Vector2(350, 120));
        encartPlaintes.localRotation = Quaternion.Euler(0, 0, 1.2f);
        textePlaintes = UiRuntime.CreerTexte(encartPlaintes, "Text", "", 19, TextAnchor.UpperLeft, UiRuntime.Gris);
        textePlaintes.font = UiRuntime.PoliceManuscrite;
        textePlaintes.horizontalOverflow = HorizontalWrapMode.Wrap;
        textePlaintes.verticalOverflow = VerticalWrapMode.Overflow;
        textePlaintes.raycastTarget = false;
        UiRuntime.Etirer(textePlaintes.rectTransform, 16, 10);
        Infobulle.Ajouter(encartPlaintes, "Les trois plaintes les plus répandues en ce moment, comptées sur les habitants suivis (un pour dix) et sur les camions de livraison. Cliquez un bâtiment pour voir d'où viennent ses employés et ses camions.");
        encartPlaintes.gameObject.SetActive(false);
        reperes["Plaintes"] = encartPlaintes;

        encartDemande = UiRuntime.CreerPanneau(racine, "Demande", UiRuntime.FondLeger, 10);
        UiRuntime.Placer(encartDemande, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -280), new Vector2(350, 120));
        encartDemande.localRotation = Quaternion.Euler(0, 0, -1f);
        texteDemande = UiRuntime.CreerTexte(encartDemande, "Text", "", 19, TextAnchor.UpperLeft, UiRuntime.Gris);
        texteDemande.font = UiRuntime.PoliceManuscrite;
        texteDemande.horizontalOverflow = HorizontalWrapMode.Wrap;
        texteDemande.verticalOverflow = VerticalWrapMode.Overflow;
        texteDemande.raycastTarget = false;
        UiRuntime.Etirer(texteDemande.rectTransform, 16, 10);
        encartDemande.GetComponent<Image>().raycastTarget = true;
        Button voirDemande = encartDemande.gameObject.AddComponent<Button>();
        voirDemande.transition = Selectable.Transition.None;
        voirDemande.onClick.AddListener(() => { Demande d = V.DemandeEnCours; if (d != null && d.Qui != null && souris != null) souris.AllerVoir(d.Qui.Logement); });
        Infobulle.Ajouter(encartDemande, "Une demande d'un habitant suivi, deux ou trois fois par mandat. Rien d'obligatoire : si vous y répondez dans les temps, sa classe gagne " + Equilibrage.BonheurParDemandeTenue + " points de bonheur pendant " + Equilibrage.MoisDeBonheurParDemande + " mois et votre score " + Equilibrage.PointsParDemande + " points. Sinon elle tombe, sans sanction.");
        encartDemande.gameObject.SetActive(false);
        reperes["Demande"] = encartDemande;
    }

    bool demandeOuverte;

    /// <summary>Clic sur la bulle d'une demande : la caméra va chez l'habitant et l'encart dit ce qu'il demande.</summary>
    public void MontrerLaDemande()
    {
        Demande d = V.DemandeEnCours;
        if (d == null) return;
        demandeOuverte = !demandeOuverte;
        if (demandeOuverte && d.Qui != null && souris != null) souris.AllerVoir(d.Qui.Logement);
        RafraichirDemande();
    }

    void RafraichirDemande()
    {
        Demande d = V.DemandeEnCours;
        if (d == null) demandeOuverte = false;
        // La demande vit dans sa bulle, sur la carte ; l'encart ne s'ouvre que lorsqu'on clique la bulle.
        bool montree = d != null && demandeOuverte && panneauOuvert == null;
        encartDemande.gameObject.SetActive(montree);
        if (!montree) return;
        int reste = Mathf.Max(0, d.Echeance - V.NumeroTour);
        texteDemande.text = "<color=" + UiRuntime.Hex(UiRuntime.Bleu) + ">Demande d'un habitant :</color>\n" + d.Texte + "\n<i>encore " + reste + " mois  ·  +" + Equilibrage.PointsParDemande + " points  ·  clic : voir où</i>";
        encartDemande.sizeDelta = new Vector2(350, texteDemande.preferredHeight + 24f);
        float y = -148f - (encartPlaintes.gameObject.activeSelf ? encartPlaintes.sizeDelta.y + 14f : 0f);
        encartDemande.anchoredPosition = new Vector2(-14, y);
    }

    void RafraichirPlaintes()
    {
        if (Time.unscaledTime < prochainesPlaintes) return;
        prochainesPlaintes = Time.unscaledTime + 1f;
        SuivreLesBilans();
        RafraichirDuel();
        RafraichirDemande();
        List<Plaintes.Plainte> liste = Plaintes.Calculer(V, 3);
        bool montrees = liste.Count > 0 && panneauOuvert == null;
        encartPlaintes.gameObject.SetActive(montrees);
        if (!montrees) return;
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.Append("<color=").Append(UiRuntime.Hex(UiRuntime.Rouge)).Append(">On se plaint :</color>");
        foreach (Plaintes.Plainte p in liste)
            sb.Append("\n<b>").Append(p.nombre).Append(" ").Append(p.qui).Append(p.nombre > 1 ? "s" : "").Append("</b> : ").Append(p.motif);
        textePlaintes.text = sb.ToString();
        encartPlaintes.sizeDelta = new Vector2(350, textePlaintes.preferredHeight + 24f);
    }

    RectTransform encartDuel;
    Text texteDuel, libelleAccelerer, libellePauseTactique, libelleImporter;
    Button boutonPauseTactique;

    /// <summary>
    /// En duel, tout ce qu'on voit des rivaux tient dans cet encart : les trois jalons, le classement du mois
    /// (chiffres et tampons, jamais leur carte), les prix de la bourse, et les deux seuls réglages du rythme commun.
    /// </summary>
    void ConstruireDuel()
    {
        encartDuel = UiRuntime.CreerPanneau(racine, "Duel", UiRuntime.FondLeger, 10);
        UiRuntime.Placer(encartDuel, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 132), new Vector2(232, 300));
        texteDuel = UiRuntime.CreerTexte(encartDuel, "Texte", "", 15, TextAnchor.UpperLeft, UiRuntime.Clair);
        texteDuel.horizontalOverflow = HorizontalWrapMode.Wrap;
        texteDuel.verticalOverflow = VerticalWrapMode.Overflow;
        texteDuel.raycastTarget = false;
        UiRuntime.Placer(texteDuel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -8), new Vector2(322, 200));
        encartDuel.GetComponent<Image>().raycastTarget = true;
        Infobulle.Ajouter(encartDuel, "<b>Duel</b>\nChaque maire bâtit sa ville de son côté, sur la même carte. Trois choses vous relient :\n"
            + "<b>Jalons</b> : le premier à franchir un cap rafle " + Equilibrage.PointsParJalon + " points et le verrouille pour les autres.\n"
            + "<b>Bourse régionale</b> : vos surplus d'eau, d'électricité et de nourriture se vendent aux villes en pénurie, d'autant plus cher que la demande dépasse l'offre (jusqu'à "
            + Equilibrage.TensionMaxDeLaBourse + " fois le prix en ville). Ce qui vous manque est acheté de même, si vous importez.\n"
            + "<b>Arrivées</b> : les nouveaux habitants vont de préférence vers la ville la plus heureuse et la moins taxée (de ×" + Equilibrage.MigrationMin + " à ×" + Equilibrage.MigrationMax + ").");
        Button accelerer = UiRuntime.CreerBouton(encartDuel, "Accelerer", "", 14, () =>
        {
            SessionDuel s = PartieDuel.Session;
            if (s != null && s.Moi != null) s.Voter(!s.Moi.VeutAccelerer);
        }, UiRuntime.FondSurvol);
        UiRuntime.Placer(accelerer.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(10, 10), new Vector2(104, 34));
        libelleAccelerer = accelerer.GetComponentInChildren<Text>();
        Infobulle.Ajouter(accelerer, "<b>Accélérer ×2</b>\nLa partie ne passe en ×2 que si tous les maires présents le cochent. Il suffit qu'un seul décoche pour revenir en ×1.");
        boutonPauseTactique = UiRuntime.CreerBouton(encartDuel, "PauseTactique", "", 14, () =>
        {
            if (PartieDuel.Session != null) PartieDuel.Session.DemanderLaPause();
        }, UiRuntime.FondSurvol);
        UiRuntime.Placer(boutonPauseTactique.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(120, 10), new Vector2(116, 34));
        libellePauseTactique = boutonPauseTactique.GetComponentInChildren<Text>();
        Infobulle.Ajouter(boutonPauseTactique, "<b>Pause tactique</b>\nUn seul joker par maire et par mandat : " + Equilibrage.SecondesDePauseTactique + " secondes d'arrêt pour tout le salon. On peut construire pendant ce temps.");
        Button importer = UiRuntime.CreerBouton(encartDuel, "Importer", "", 14, () => V.ImporteEnDuel = !V.ImporteEnDuel, UiRuntime.FondSurvol);
        UiRuntime.Placer(importer.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(0, 0), new Vector2(242, 10), new Vector2(94, 34));
        libelleImporter = importer.GetComponentInChildren<Text>();
        Infobulle.Ajouter(importer, "<b>Importer</b>\nQuand la ville manque d'eau, d'électricité ou de nourriture, elle achète à la bourse ce que les autres ont en trop, au prix du marché. Coupez l'import si les prix s'envolent et que vous préférez tenir la pénurie.");
        encartDuel.gameObject.SetActive(false);
    }

    static string NomDeTampon(int tampon)
    {
        return tampon == 0 ? "florissant" : tampon == 1 ? "sous tension" : "";
    }

    void RafraichirDuel()
    {
        SessionDuel s = PartieDuel.Session;
        bool visible = PartieDuel.Lancee && s != null && !FinAffichee;
        encartDuel.gameObject.SetActive(visible);
        if (!visible) return;
        Ville v = V;
        string bleu = UiRuntime.Hex(UiRuntime.Bleu), gris = UiRuntime.Hex(UiRuntime.Gris), vert = UiRuntime.Hex(UiRuntime.Vert), rouge = UiRuntime.Hex(UiRuntime.Rouge);
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        if (PartieDuel.EnPauseTactique)
            sb.Append("<color=").Append(rouge).Append("><b>PAUSE TACTIQUE de ").Append(PartieDuel.AuteurDeLaPause).Append(" : ").Append(PartieDuel.SecondesDePause).Append(" s</b></color>\n");
        else if (s.Phase == PhaseDeDuel.Rompue)
            sb.Append("<color=").Append(rouge).Append(">").Append(s.Motif).Append("</color>\n");
        sb.Append("<color=").Append(bleu).Append("><b>Jalons</b>  (+").Append(Equilibrage.PointsParJalon).Append(" points au premier)</color>");
        VerdictRegional verdict = v.DernierVerdict;
        if (verdict == null) sb.Append("\n<color=").Append(gris).Append(">annoncés à la fin du premier mois</color>");
        else
            foreach (Jalon j in verdict.Jalons)
            {
                sb.Append("\n");
                if (j.Detenteur < 0) sb.Append("○ ").Append(j.Nom);
                else if (j.Detenteur == s.MonNumero) sb.Append("<color=").Append(vert).Append(">● ").Append(j.Nom).Append(" : à vous</color>");
                else sb.Append("<color=").Append(gris).Append(">● ").Append(j.Nom).Append(" : ").Append(j.NomDuDetenteur).Append("</color>");
            }
        sb.Append("\n<color=").Append(bleu).Append("><b>Maires</b></color>");
        int rang = 0;
        foreach (JoueurDeDuel j in s.Classement())
        {
            rang++;
            bool moi = j.Numero == s.MonNumero;
            sb.Append("\n").Append(rang).Append(". ").Append(moi ? "<b>" + j.Nom + " (vous)</b>" : j.Nom);
            if (!j.Present) sb.Append(" <color=").Append(gris).Append(">(parti)</color>");
            if (j.Resume == null) continue;
            sb.Append("  <b>").Append(Texte.Nombre(moi ? v.CalculerScore().Total : j.Resume.Score)).Append("</b>");
            sb.Append("\n     <color=").Append(gris).Append(">").Append(Texte.Nombre(moi ? v.Population : j.Resume.Population)).Append(" hab.  ·  ").Append(Texte.Pourcent(moi ? v.Bonheur : j.Resume.Bonheur));
            string tampon = NomDeTampon(j.Resume.Tampon);
            if (tampon.Length > 0) sb.Append("  ·  ").Append(tampon);
            if (j.Resume.Termine) sb.Append("  ·  mandat clos");
            sb.Append("</color>");
        }
        if (verdict != null)
        {
            string[] noms = { "eau", "élec.", "nourr." };
            float[] enVille = { Equilibrage.PrixEau, Equilibrage.PrixEnergie, Equilibrage.PrixNourriture };
            sb.Append("\n<color=").Append(bleu).Append("><b>Bourse</b></color>  <color=").Append(gris).Append(">prix, en parts du prix en ville</color>\n");
            for (int r = 0; r < 3; r++)
            {
                float coef = verdict.Prix[r] / enVille[r];
                bool tendu = verdict.Demande[r] > 0f;
                sb.Append(r > 0 ? "  ·  " : "").Append(noms[r]).Append(" ");
                sb.Append(tendu ? "<color=" + (coef > 1.5f ? rouge : UiRuntime.Hex(UiRuntime.Orange)) + "><b>×" + coef.ToString("0.0") + "</b></color>" : "<color=" + gris + ">calme</color>");
            }
            sb.Append("\nCe mois : ").Append(v.ArgentDeLaBourse != 0f ? Texte.EurosSigne(v.ArgentDeLaBourse) : "aucun échange")
                .Append("  ·  arrivées <color=").Append(v.PartMigratoire >= 1f ? vert : rouge).Append(">×").Append(v.PartMigratoire.ToString("0.00")).Append("</color>");
        }
        texteDuel.text = sb.ToString();
        float hauteur = texteDuel.preferredHeight + 62f;
        encartDuel.sizeDelta = new Vector2(346, hauteur);
        encartDuel.anchoredPosition = new Vector2(14, fiche != null && fiche.gameObject.activeSelf ? fiche.anchoredPosition.y + fiche.rect.height + 12f : 132f);
        texteDuel.rectTransform.sizeDelta = new Vector2(322, hauteur - 60f);
        int votes = 0, presents = 0;
        foreach (JoueurDeDuel j in s.Joueurs) if (j.Present) { presents++; if (j.VeutAccelerer) votes++; }
        bool jeVote = s.Moi != null && s.Moi.VeutAccelerer;
        libelleAccelerer.text = (jeVote ? "☑" : "☐") + " ×2  (" + votes + "/" + presents + ")";
        bool joker = s.Moi != null && !s.Moi.JokerUtilise && s.Phase == PhaseDeDuel.EnJeu;
        libellePauseTactique.text = joker ? "Pause " + Equilibrage.SecondesDePauseTactique + " s" : "Pause jouée";
        boutonPauseTactique.interactable = joker && !PartieDuel.EnPauseTactique;
        libelleImporter.text = v.ImporteEnDuel ? "Import : oui" : "Import : non";
    }

    int bilansVus = -1;
    RectTransform tamponDeBilan;
    Text texteDuTampon;
    float tamponJusqua;

    /// <summary>Quand un bilan de trimestre tombe : le tampon s'affiche quelques secondes et le panneau Mandat s'ouvre sur les cartes.</summary>
    void SuivreLesBilans()
    {
        if (tamponDeBilan != null && tamponDeBilan.gameObject.activeSelf && Time.unscaledTime > tamponJusqua) tamponDeBilan.gameObject.SetActive(false);
        int n = V.Bilans.Count;
        if (n == bilansVus) return;
        bool auChargement = bilansVus < 0 || n < bilansVus;
        bilansVus = n;
        if (auChargement || n == 0 || FinAffichee) return;
        BilanDeTrimestre b = V.DernierBilan;
        bool florissant = b.Tampon == TamponDeTrimestre.Florissant;
        Color encre = florissant ? UiRuntime.Vert : UiRuntime.Rouge;
        if (tamponDeBilan == null)
        {
            tamponDeBilan = UiRuntime.CreerPanneau(racine, "TamponDeBilan", new Color(0.97f, 0.94f, 0.86f, 0.92f), 0);
            UiRuntime.Placer(tamponDeBilan, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-40, -300), new Vector2(560, 96));
            tamponDeBilan.localRotation = Quaternion.Euler(0, 0, -5f);
            tamponDeBilan.GetComponent<Image>().raycastTarget = false;
            texteDuTampon = UiRuntime.CreerTexte(tamponDeBilan, "Texte", "", 36, TextAnchor.MiddleCenter, encre);
            texteDuTampon.raycastTarget = false;
            UiRuntime.Etirer(texteDuTampon.rectTransform, 8, 4);
            foreach (Vector4 cote in new[] { new Vector4(0, 0, 560, 4), new Vector4(0, -92, 560, 4), new Vector4(0, 0, 4, 96), new Vector4(556, 0, 4, 96) })
            {
                RectTransform trait = UiRuntime.CreerPanneau(tamponDeBilan, "Trait", encre, 0);
                UiRuntime.Placer(trait, new Vector2(0, 1), new Vector2(0, 1), new Vector2(cote.x, cote.y), new Vector2(cote.z, cote.w));
                trait.GetComponent<Image>().raycastTarget = false;
            }
        }
        foreach (Image trait in tamponDeBilan.GetComponentsInChildren<Image>(true))
            if (trait.name == "Trait") trait.color = encre;
        texteDuTampon.color = encre;
        texteDuTampon.text = "<size=18>BILAN DU TRIMESTRE " + b.Numero + "</size>\n<b>" + (florissant ? "MANDAT FLORISSANT" : "MANDAT SOUS TENSION") + "</b>";
        tamponDeBilan.gameObject.SetActive(true);
        tamponDeBilan.SetAsLastSibling();
        tamponJusqua = Time.unscaledTime + 6f;
        OuvrirPanneau("Mandat");
    }

    struct Alerte
    {
        public string texte, aide, famille, panneau;
        /// <summary>Ce que fait un clic sur l'alerte, s'il ne s'agit pas d'ouvrir une famille ou un panneau.</summary>
        public System.Action action;
        public Color couleur;
    }

    List<Alerte> CalculerAlertes()
    {
        List<Alerte> liste = new List<Alerte>();
        Ville v = V;
        List<Amenagement> nonRelies = new List<Amenagement>();
        foreach (Amenagement a in v.Amenagements)
            if (a is Batiment && !a.EstConnecte) nonRelies.Add(a);
        if (nonRelies.Count > 0)
            liste.Add(new Alerte { texte = nonRelies.Count + (nonRelies.Count > 1 ? " bâtiments non reliés" : " bâtiment non relié") + "  ·  clic : voir", aide = "Un bâtiment doit toucher une route qui rejoint la sortie de la ville, sinon il ne sert à rien.\n<b>Cliquez</b> pour aller le voir" + (nonRelies.Count > 1 ? " (un nouveau clic passe au suivant)" : "") + " : les cases où la route doit passer sont marquées au sol.", couleur = UiRuntime.Rouge, action = () => AllerAuSuivant(nonRelies) });
        if (v.Population > 0)
        {
            bool garanti = v.RessourcesGaranties;
            if (v.EauProduite < v.EauConsomme && !garanti)
                liste.Add(new Alerte { texte = "Pénurie d'eau", aide = "La ville consomme " + Texte.Nombre(v.EauConsomme) + " d'eau et n'en produit que " + Texte.Nombre(v.EauProduite) + ". Construisez une compagnie des eaux.", famille = "Ressources", couleur = UiRuntime.Rouge });
            if (v.EnergieProduite < v.EnergieConsomme && !garanti)
                liste.Add(new Alerte { texte = "Pénurie d'électricité", aide = "La ville consomme " + Texte.Nombre(v.EnergieConsomme) + " d'électricité et n'en produit que " + Texte.Nombre(v.EnergieProduite) + ". Construisez des éoliennes ou une centrale.", famille = "Ressources", couleur = UiRuntime.Rouge });
            if (v.NourritureProduite < v.NourritureConsomme && !garanti)
                liste.Add(new Alerte { texte = "Pénurie de nourriture", aide = "La ville consomme " + Texte.Nombre(v.NourritureConsomme) + " de nourriture et n'en produit que " + Texte.Nombre(v.NourritureProduite) + ". Construisez une ferme.", famille = "Ressources", couleur = UiRuntime.Rouge });
            if (v.PersonneChomage > v.Population * 0.15f)
                liste.Add(new Alerte { texte = "Chômage : " + DetailChomage(v, false), aide = "<b>Chômage : " + Texte.Nombre(v.PersonneChomage) + " personnes</b>\n" + DetailChomage(v, true) + "\nChaque classe a ses emplois : les fiches du menu Emplois disent qui chaque bâtiment embauche. Sans emploi, une classe est moins heureuse et ne paie pas d'impôt.", famille = "Emplois", couleur = UiRuntime.Orange });
            if (v.Bonheur < Equilibrage.BonheurMinPourArriver)
                liste.Add(new Alerte { texte = "Habitants mécontents", aide = "Sous " + Equilibrage.BonheurMinPourArriver + " % de bonheur plus personne ne s'installe ; sous " + Equilibrage.BonheurDepart + " % les habitants partent. Cliquez pour voir le détail.", panneau = "Ville", couleur = UiRuntime.Orange });
            if (v.Population >= v.CapaciteLogement)
                liste.Add(new Alerte { texte = "Logements pleins : des candidats attendent", aide = "<b>Logements pleins</b>\nTous les logements sont occupés. La ville plaît, mais personne ne peut plus s'y installer : construisez des logements pour qu'elle reprenne sa croissance.", famille = "Logements", couleur = UiRuntime.Orange });
            if (v.MalusDeCagnotte >= 0.5f)
                liste.Add(new Alerte { texte = "La caisse dort : -" + v.MalusDeCagnotte.ToString("0") + " bonheur", aide = "<b>Caisse qui dort</b>\nLa ville garde " + Texte.Euros(v.Argent) + " en caisse. Au-delà de " + Texte.Euros(Equilibrage.CagnotteToleree) + ", les habitants s'agacent d'être imposés pour rien et cet argent ne compte plus au score. Investissez-le ou baissez les impôts. Cliquez pour voir le budget.", panneau = "Ville", couleur = UiRuntime.Orange });
            if (!v.AUneMairie && v.Population >= Equilibrage.PopulationMaxSansMairie * 0.75f)
                liste.Add(new Alerte { texte = "Il faut une mairie", aide = "Sans mairie, la ville plafonne à " + Texte.Nombre(Equilibrage.PopulationMaxSansMairie) + " habitants.", famille = "Services", couleur = UiRuntime.Orange });
        }
        if (v.Pollution >= 15f)
            liste.Add(new Alerte { texte = "Pollution : " + Texte.Nombre(v.Pollution), aide = "La pollution retire " + Texte.Nombre(v.Pollution * Equilibrage.BonheurPerduParPointDePollution) + " points de bonheur et " + Texte.Nombre(v.Pollution * Equilibrage.AttractivitePerdueParPointDePollution) + " points d'attractivité. Centrale à charbon et usines en sont la cause ; parcs et forêts l'absorbent, les éoliennes n'en émettent pas. Elle se dilue quand la ville grandit.", famille = "Tourisme", couleur = v.Pollution >= 40f ? UiRuntime.Rouge : UiRuntime.Orange });
        if (v.Population > 0 && v.NumeroTour > 1 && v.VariationPopulation <= 0 && !v.JeuEnPause)
        {
            List<string> freins = v.FreinsCroissance();
            // Des logements pleins ont déjà leur alerte : inutile de dire en plus que la ville « ne grandit plus ».
            bool autreChoseQueLesLogements = false;
            foreach (string frein in freins) if (!frein.StartsWith("Logements de la classe")) autreChoseQueLesLogements = true;
            if (freins.Count > 0 && (autreChoseQueLesLogements || v.VariationPopulation < 0))
                liste.Add(new Alerte { texte = v.VariationPopulation < 0 ? "La ville se vide" : "La ville ne grandit plus", aide = "<b>Ce qui freine la croissance :</b>\n- " + string.Join("\n- ", freins.ToArray()), panneau = "Ville", couleur = v.VariationPopulation < 0 ? UiRuntime.Rouge : UiRuntime.Orange });
        }
        int aLArret = v.BatimentsALArret;
        if (aLArret > 0)
            liste.Add(new Alerte { texte = aLArret + (aLArret > 1 ? " bâtiments à l'arrêt" : " bâtiment à l'arrêt") + "  ·  clic : voir", action = () => { List<Amenagement> arretes = new List<Amenagement>(); foreach (Amenagement a in V.Amenagements) if (V.ALArret(a)) arretes.Add(a); AllerAuSuivant(arretes); }, aide = "<b>Livraisons en retard</b>\nCommerces, usines et fermes vivent de leurs camions, que l'on voit rouler entre la sortie de la ville et leur porte. Quand un camion n'arrive pas (bouchon, détour trop long), le bâtiment s'arrête et ne rapporte plus rien. Élargissez les rues saturées ou ouvrez un autre accès.", panneau = "Journal", couleur = UiRuntime.Rouge });
        if (v.CartesProposees.Count > 0)
            liste.Add(new Alerte { texte = "Cartes de l'UE : une à retenir", aide = "<b>Cartes de l'Union européenne</b>\nTrois cartes sont proposées d'après l'état de la ville. Une seule peut être retenue, pour " + v.DureeDuTrimestre + " mois ; l'offre tient jusqu'au prochain bilan. Cliquez pour les voir.", panneau = "Mandat", couleur = UiRuntime.Bleu });
        if (v.DecretDisponible)
            liste.Add(new Alerte { texte = "Mandat sous tension : un décret possible", aide = "<b>Décret d'urgence</b>\nLe dernier bilan a tamponné la ville « sous tension ». Un décret, au choix parmi trois (emprunt, ravitaillement, trêve sociale), peut être pris une fois d'ici le prochain bilan. Cliquez pour les voir.", panneau = "Mandat", couleur = UiRuntime.Orange });
        Promesse promesse = v.PromesseEnCours;
        if (promesse != null)
        {
            int resteAvant = Mathf.Max(0, promesse.Echeance - v.NumeroTour);
            string enjeu = "\n<b>Tenue</b> : la crise n'a pas lieu et le score gagne " + Equilibrage.PointsParPromesse + " points.\n<b>Trahie</b> : la crise arrive et coûte " + promesse.Sanction + " points de bonheur de plus tant qu'elle dure.";
            if (promesse.Etat == EtatPromesse.Proposee)
                liste.Add(new Alerte
                {
                    texte = "Promesse possible  ·  clic : s'engager",
                    aide = "<b>Promettre : " + promesse.Texte + " avant le mois " + promesse.Echeance + "</b> (dans " + resteAvant + " mois)" + enjeu + "\nSans engagement, la crise arrive comme prévu, sans rien de plus. <b>Cliquez ici</b> pour vous engager.",
                    couleur = UiRuntime.Bleu,
                    action = () => V.Promettre(),
                });
            else
                liste.Add(new Alerte
                {
                    texte = "Promesse engagée (" + resteAvant + " mois)",
                    aide = "<b>Promis : " + promesse.Texte + " avant le mois " + promesse.Echeance + "</b>" + enjeu,
                    panneau = "Journal",
                    couleur = UiRuntime.Orange,
                });
        }
        if (v.EvenementAnnonce != TypeEvenement.Aucun)
        {
            string annonce = v.NomDeLAnnonce;
            annonce = char.ToUpper(annonce[0]) + annonce.Substring(1);
            liste.Add(new Alerte { texte = annonce + " dans " + v.MoisAvantLEvenement + " mois", aide = "<b>" + annonce + " dans " + v.MoisAvantLEvenement + " mois</b>\n" + v.ConseilAvantLEvenement, panneau = "Journal", couleur = UiRuntime.Orange });
        }
        if (v.EvenementEnCours != null)
            liste.Add(new Alerte { texte = v.EvenementEnCours.Nom + " (" + v.EvenementEnCours.ToursRestants + " mois)", aide = "<b>" + v.EvenementEnCours.Nom + "</b>\n" + v.EvenementEnCours.Description, panneau = "Journal", couleur = UiRuntime.Bleu });
        if (v.GreveEnCours && v.Options.Societe)
        {
            float cout = v.CoutDeNegociation;
            liste.Add(new Alerte
            {
                texte = (v.GreveDeborde ? "La grève déborde" : "Grève") + "  ·  clic : négocier (" + Texte.Euros(cout) + ")",
                aide = "<b>Négocier avec les grévistes</b>\nSans réponse au bout de " + Equilibrage.MoisAvantQueLaGreveDeborde + " mois, les piquets débordent sur la chaussée : les véhicules doivent les laisser passer, les livraisons du quartier prennent du retard et le moral baisse encore (−" + Equilibrage.MoralPerduGreveQuiDeborde + ").\n<b>Cliquez ici</b> pour y mettre fin tout de suite contre " + Texte.Euros(cout) + ". Sinon elle s'éteint d'elle-même.",
                couleur = v.GreveDeborde ? UiRuntime.Rouge : UiRuntime.Orange,
                action = () => { if (!V.NegocierLaGreve()) Annoncer("Pas assez d'argent pour négocier : il faut " + Texte.Euros(V.CoutDeNegociation) + "."); },
            });
        }
        Logement embourgeoise = v.LogementQuiSEmbourgeoise;
        if (embourgeoise != null)
        {
            int reste = Mathf.Max(0, Equilibrage.MoisPourEmbourgeoiser - embourgeoise.Embourgeoisement);
            liste.Add(new Alerte
            {
                texte = "Un quartier ouvrier s'embourgeoise (" + reste + " mois)",
                aide = "<b>« " + embourgeoise.NomAffiche + " » attire la classe aisée</b>\nSon voisinage est devenu très recherché (agrément " + embourgeoise.Agrement.ToString("0") + ", seuil " + Equilibrage.AgrementQuiAttire + "). Dans " + reste + " mois l'immeuble changera de mains : " + embourgeoise.CapaciteMax + " places ouvrières deviendront " + Mathf.Max(10, Mathf.RoundToInt(embourgeoise.CapaciteMax * Equilibrage.PlacesApresEmbourgeoisement)) + " places aisées, et ses habitants devront se reloger plus loin.\nPrévoyez des logements ouvriers ailleurs, ou déplacez le parc ou le monument qui fait monter le quartier. Cliquez pour voir l'immeuble.",
                couleur = UiRuntime.Orange,
                action = () => souris.Selectionner(embourgeoise),
            });
        }
        int enRetard = v.EmployeursEnRetard;
        if (enRetard > 0)
            liste.Add(new Alerte { texte = "Retards ce matin : " + enRetard + (enRetard > 1 ? " employeurs" : " employeur"), aide = "<b>Personnel arrivé en retard</b>\nTout le monde part travailler en même temps le matin. Quand les bouchons retardent le personnel, l'employeur produit, vend et paie moins d'impôts jusqu'au lendemain (jusqu'à −" + Mathf.Round((1f - Equilibrage.ProductiviteMin) * 100f) + " %). Sa fiche donne le détail ; cliquez-le pour voir d'où viennent ses employés.\nRemèdes : avenues sur le trajet, logements plus près, arrêts de car.", panneau = "Journal", couleur = UiRuntime.Orange });
        int barres = Circulation.Instance != null ? Circulation.Instance.Barres.Count : 0;
        if (barres > 0)
            liste.Add(new Alerte { texte = barres + (barres > 1 ? " bâtiments coupés" : " bâtiment coupé") + " des camions", aide = "<b>Plus aucun camion ne passe</b>\nLes tronçons « Interdit aux camions » ferment tous les chemins vers " + (barres > 1 ? "ces bâtiments" : "ce bâtiment") + " : sans livraison, " + (barres > 1 ? "ils finiront" : "il finira") + " à l'arrêt. Levez un tampon (outil Tampon, second clic) ou ouvrez un autre accès.", couleur = UiRuntime.Rouge });
        if (v.FinDeMandat)
            liste.Add(new Alerte { texte = "Fin de mandat", aide = "Jusqu'à la fin de la partie, l'entretien des bâtiments coûte " + Mathf.Round((Equilibrage.EntretienFinDeMandat - 1f) * 100f) + " % de plus.", panneau = "Ville", couleur = UiRuntime.Orange });
        if (v.Embouteillage >= 8f)
        {
            // Un clic passe en avenue toutes les routes saturées : pas besoin de les retracer une à une.
            DevisRoute devisAvenues = Reseau.DevisDesRoutesSaturees(v);
            string remede = devisAvenues.ARemplacer.Count == 0 ? "" : "  ·  clic : " + devisAvenues.ARemplacer.Count + " cases en avenue (" + Texte.Euros(devisAvenues.Cout) + ")";
            liste.Add(new Alerte
            {
                texte = "Embouteillages : " + Texte.Nombre(v.Embouteillage) + remede,
                aide = "Des routes sont saturées (dalles rouges sur la carte) : le bonheur baisse et les commerces vendent moins.\n<b>Cliquez ici</b> pour passer d'un coup en avenue toutes les routes chargées à plus de 80 %. Vous pouvez aussi tracer une avenue par-dessus une route, ou ouvrir un autre trajet vers la sortie.",
                couleur = v.Embouteillage >= 30f ? UiRuntime.Rouge : UiRuntime.Orange,
                action = PasserLesRoutesSatureesEnAvenues,
            });
        }
        if (v.Population > 0 && v.AgrementMoyen < -15f)
            liste.Add(new Alerte { texte = "Logements mal placés", aide = "Trop de logements sont près d'usines ou de centrales. Éloignez-les, ou posez parcs et lieux de culture à côté : en prenant un logement en main, les zones s'affichent au sol.", famille = "Tourisme", couleur = UiRuntime.Orange });
        if (v.Revenu < 0 && v.NumeroTour > 0)
            liste.Add(new Alerte { texte = "Budget en déficit", aide = "La ville perd " + Texte.Euros(-v.Revenu) + " par mois. Attirez des habitants et des entreprises, ou revoyez les impôts.", panneau = "Ville", couleur = UiRuntime.Orange });
        return liste;
    }

    int tourDeVisite;

    /// <summary>Amène la caméra sur un des bâtiments d'une liste ; chaque clic passe au suivant.</summary>
    void AllerAuSuivant(List<Amenagement> liste)
    {
        if (liste == null || liste.Count == 0 || souris == null) return;
        souris.AllerVoir(liste[tourDeVisite++ % liste.Count]);
    }

    void PasserLesRoutesSatureesEnAvenues()
    {
        if (!gameManager.PeutConstruire) { Annoncer("Le jeu est en pause : appuyez sur Lecture (ou Espace) pour construire."); return; }
        DevisRoute devis = Reseau.DevisDesRoutesSaturees(V);
        if (devis.ARemplacer.Count == 0) { ChoisirFamille("Routes", true); return; }
        if (devis.Verrouille) { Annoncer("L'avenue se débloque à " + Texte.Nombre(Catalogue.Creer("Avenue").PopulationRequise) + " habitants."); return; }
        if (!devis.Finance) { Annoncer("Pas assez d'argent pour passer " + devis.ARemplacer.Count + " cases en avenue (" + Texte.Euros(devis.Cout) + ")."); return; }
        int posees = souris.ConstruireVoies(devis, modeleRoute);
        Annoncer(posees + " cases de route passées en avenue pour " + Texte.Euros(devis.Cout) + ".");
    }

    void RafraichirAlertes()
    {
        List<Alerte> toutes = CalculerAlertes();
        // Les plus graves d'abord ; au-delà de cinq, le reste se déplie à la demande.
        List<Alerte> alertes = new List<Alerte>();
        for (int gravite = 0; gravite < 3; gravite++)
            foreach (Alerte a in toutes) if (Gravite(a.couleur) == gravite) alertes.Add(a);
        int total = alertes.Count;
        int graves = 0;
        foreach (Alerte a in alertes) if (Gravite(a.couleur) == 0) graves++;
        enteteAlertes.gameObject.SetActive(total > 0);
        enteteAlertes.GetComponentInChildren<Text>().text = (total > 1 ? total + " alertes" : "1 alerte")
            + (graves > 0 ? "  <color=" + UiRuntime.Hex(UiRuntime.Rouge) + ">dont " + graves + (graves > 1 ? " graves" : " grave") + "</color>" : "")
            + (alertesRepliees ? "   · déplier" : "   · replier");
        if (alertesRepliees) alertes.Clear();
        else if (!alertesToutes && total > AlertesMontrees) alertes.RemoveRange(AlertesMontrees, total - AlertesMontrees);
        bool suite = !alertesRepliees && total > AlertesMontrees;
        puceSuite.gameObject.SetActive(suite);
        if (suite) puceSuite.GetComponentInChildren<Text>().text = alertesToutes ? "voir moins" : "+ " + (total - AlertesMontrees) + (total - AlertesMontrees > 1 ? " autres alertes" : " autre alerte");
        while (pucesAlerte.Count < alertes.Count)
        {
            Button puce = UiRuntime.CreerBouton(zoneAlertes, "Alerte", "", 18, null, UiRuntime.Fond);
            UiRuntime.Hauteur(puce, 44);
            Text t = puce.GetComponentInChildren<Text>();
            t.font = UiRuntime.PoliceManuscrite;
            t.alignment = TextAnchor.MiddleLeft;
            UiRuntime.Etirer(t.rectTransform, 44, 2);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            Image i = UiRuntime.CreerIcone(puce.transform, "Icone", Icone("Warning"), UiRuntime.Orange);
            UiRuntime.Placer(i.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(22, 22));
            Infobulle.Ajouter(puce, "");
            pucesAlerte.Add(puce);
            puceSuite.transform.SetAsLastSibling();
        }
        for (int i = 0; i < pucesAlerte.Count; i++)
        {
            Button puce = pucesAlerte[i];
            bool visible = i < alertes.Count;
            puce.gameObject.SetActive(visible);
            if (!visible) continue;
            Alerte a = alertes[i];
            Text t = puce.GetComponentInChildren<Text>();
            t.text = a.texte;
            puce.transform.Find("Icone").GetComponent<Image>().color = a.couleur;
            puce.GetComponent<Infobulle>().texte = a.aide;
            RectTransform rt = puce.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(Mathf.Min(820f, 76f + t.preferredWidth), 44);
            puce.onClick.RemoveAllListeners();
            string famille = a.famille, panneau = a.panneau;
            System.Action action = a.action;
            puce.onClick.AddListener(() =>
            {
                if (action != null) action();
                else if (panneau != null) OuvrirPanneau(panneau);
                else if (famille != null) ChoisirFamille(famille, true);
            });
        }
    }

    #endregion

    #region Menu de construction

    void ConstruireMenuConstruction()
    {
        RectTransform barre = UiRuntime.CreerPanneau(racine, "Construction", UiRuntime.Fond, 20);
        UiRuntime.Placer(barre, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-60, 14), new Vector2(1208, 104));
        reperes["Construction"] = barre;

        BanqueInterface banque = BanqueInterface.Instance;
        string[] icones = { "Route", "Home", "Energy", "Usine", "Culture", "Tourisme", "Administration" };
        float x = 18;
        for (int i = 0; i < Fiche.Familles.Length; i++)
        {
            string famille = Fiche.Familles[i];
            Sprite sprite = Icone(icones[i]);
            // Un pictogramme à l'encre sur une pastille de papier.
            bool pictogramme = true;
            RectTransform b = UiRuntime.CreerVide(barre, famille);
            UiRuntime.Placer(b, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(112, 92));
            Image fond = b.gameObject.AddComponent<Image>();
            fond.sprite = UiRuntime.Arrondi(14);
            fond.type = Image.Type.Sliced;
            Button bouton = b.gameObject.AddComponent<Button>();
            UiRuntime.Teinter(bouton, new Color(1, 1, 1, 0.001f));
            Image rond = UiRuntime.CreerIcone(b, "Rond", UiRuntime.Cercle, UiRuntime.FondLeger);
            UiRuntime.Placer(rond.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(54, 54));
            if (pictogramme)
            {
                Image picto = UiRuntime.CreerIcone(rond.transform, "Picto", sprite, UiRuntime.Clair);
                UiRuntime.Etirer(picto.rectTransform, 12, 12);
            }
            Text libelle = UiRuntime.CreerTexte(b, "Libelle", famille, 17, TextAnchor.MiddleCenter, UiRuntime.Clair);
            UiRuntime.Placer(libelle.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(112, 24));
            string choix = famille;
            bouton.onClick.AddListener(() => ChoisirFamille(choix, false));
            Infobulle.Ajouter(bouton, Fiche.DescriptionFamille(famille));
            boutonsFamille[famille] = bouton;
            reperes["Famille:" + famille] = b;
            x += 118;
        }

        // Démolition
        RectTransform separateur = UiRuntime.CreerPanneau(barre, "Separateur", new Color(0, 0, 0, 0.3f), 0);
        UiRuntime.Placer(separateur, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + 6, 0), new Vector2(2, 70));
        Button demolir = UiRuntime.CreerBoutonIcone(barre, "Demolir", Icone("Bulldozer"), () => { FermerPlateau(); souris.ToggleDestroyMode(); }, UiRuntime.FondLeger, 16);
        UiRuntime.Placer(demolir.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + 22, 0), new Vector2(72, 72));
        fondDemolition = demolir.GetComponent<Image>();
        Infobulle.Ajouter(demolir, "<b>Démolir</b>\nCliquez un bâtiment ou une route : " + Mathf.Round(Equilibrage.RemboursementDemolition * 100f) + " % du prix sont rendus.");
        reperes["Demolir"] = demolir.GetComponent<RectTransform>();

        Button ameliorer = UiRuntime.CreerBoutonIcone(barre, "Ameliorer", Icone("ArrowUp"), () => { FermerPlateau(); souris.ToggleUpgradeMode(); }, UiRuntime.FondLeger, 16);
        UiRuntime.Placer(ameliorer.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + 106, 0), new Vector2(72, 72));
        fondAmelioration = ameliorer.GetComponent<Image>();
        Infobulle.Ajouter(ameliorer, "<b>Améliorer</b>\nLes bâtiments améliorables sont surlignés en jaune (en gris s'il manque l'argent ou le palier). Cliquez pour améliorer, ou glissez pour améliorer toute une rue. Sur une route, l'outil la passe en avenue.\nLe bâtiment garde sa place : logements ouvriers, maisons moyennes et bureaux montent ainsi en gamme.");
        reperes["Ameliorer"] = ameliorer.GetComponent<RectTransform>();
        // L'amélioration sur place est retirée du jeu : le bouton reste construit (captures, tutoriel) mais caché.
        ameliorer.gameObject.SetActive(false);

        boutonAnnuler = UiRuntime.CreerBoutonIcone(barre, "Annuler", Icone("Return"), () => souris.AnnulerDernierePose(), UiRuntime.FondLeger, 16);
        UiRuntime.Placer(boutonAnnuler.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + 106, 0), new Vector2(72, 72));
        Infobulle.Ajouter(boutonAnnuler, "<b>Annuler la dernière pose</b> (Ctrl + Z)\nLe prix est rendu en entier, jusqu'à la fin du mois.");
        reperes["Annuler"] = boutonAnnuler.GetComponent<RectTransform>();
        // Rien à annuler : le bouton pâlit, sans virer au gris sombre.
        ColorBlock teintesAnnuler = boutonAnnuler.colors;
        teintesAnnuler.disabledColor = new Color(0.97f, 0.94f, 0.86f, 0.45f);
        boutonAnnuler.colors = teintesAnnuler;

        Button tampon = UiRuntime.CreerBoutonIcone(barre, "Tampon", Icone("Warning"), () => { FermerPlateau(); souris.ToggleTampon(); }, UiRuntime.FondLeger, 16);
        UiRuntime.Placer(tampon.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + 190, 0), new Vector2(72, 72));
        fondTampon = tampon.GetComponent<Image>();
        Infobulle.Ajouter(tampon, "<b>Interdit aux camions</b>\nCliquez une rue : les camions de livraison font le tour. Un second clic la rouvre. Gratuit.");
        reperes["Tampon"] = tampon.GetComponent<RectTransform>();

        Button vues = UiRuntime.CreerBoutonIcone(barre, "Vues", Icone("Visible"), () => { FermerPanneaux(); Vues.Instance.Suivante(); }, UiRuntime.FondLeger, 16);
        UiRuntime.Placer(vues.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + 274, 0), new Vector2(72, 72));
        fondVues = vues.GetComponent<Image>();
        Infobulle.Ajouter(vues, () => "<b>Vues de la carte</b>  ·  en ce moment : " + Vues.Nom(Vues.Instance.Courante) + "\nChaque clic : pollution, voisinage, bonheur, puis carte normale.");
        reperes["Vues"] = vues.GetComponent<RectTransform>();

        // Plateaux de cartes, un par famille
        if (banque != null)
        {
            foreach (BanqueInterface.Batiment entree in banque.batiments)
            {
                if (entree == null || entree.prefab == null) continue;
                AmenagementPrefab lien = entree.prefab.GetComponent<AmenagementPrefab>();
                if (lien == null || !Catalogue.Contient(lien.nom)) continue;
                Amenagement modele = Catalogue.Creer(lien.nom);
                if (modele is Route) { modeleRoute = entree.prefab; continue; }
                CreerCarte(PlateauDe(Fiche.Famille(modele)), modele, entree);
            }
        }

        // Les voies partagent le modèle de la route : une carte pour la route, une pour l'avenue.
        if (modeleRoute != null)
            foreach (string voie in new[] { "Route", "Avenue" })
                CreerCarte(PlateauDe("Routes"), Catalogue.Creer(voie), new BanqueInterface.Batiment { prefab = modeleRoute, photo = null });

        // Bandeau d'aide de l'outil en main
        bandeauAide = UiRuntime.CreerPanneau(racine, "AideOutil", UiRuntime.Fond, 14);
        UiRuntime.Placer(bandeauAide, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 128), new Vector2(1180, 40));
        bandeauAide.GetComponent<Image>().raycastTarget = false;
        texteAide = UiRuntime.CreerTexte(bandeauAide, "Text", "", 18, TextAnchor.MiddleCenter, UiRuntime.Clair);
        texteAide.horizontalOverflow = HorizontalWrapMode.Overflow;
        UiRuntime.Etirer(texteAide.rectTransform, 12, 2);
        bandeauAide.gameObject.SetActive(false);

        // Étiquette qui suit la souris pendant un tracé de route
        bulleCurseur = UiRuntime.CreerPanneau(racine, "BulleCurseur", UiRuntime.Fond, 10);
        bulleCurseur.GetComponent<Image>().raycastTarget = false;
        bulleCurseur.pivot = new Vector2(0, 0);
        bulleCurseur.anchorMin = bulleCurseur.anchorMax = Vector2.zero;
        bulleCurseur.sizeDelta = new Vector2(330, 36);
        texteBulleCurseur = UiRuntime.CreerTexte(bulleCurseur, "Text", "", 18, TextAnchor.MiddleCenter, UiRuntime.Clair);
        UiRuntime.Etirer(texteBulleCurseur.rectTransform, 8, 2);
        bulleCurseur.gameObject.SetActive(false);

        // Note au crayon qui suit la souris avant une pose : ce que le bâtiment changerait à cet endroit.
        noteCurseur = UiRuntime.CreerPanneau(racine, "NoteCurseur", UiRuntime.FondLeger, 8);
        noteCurseur.GetComponent<Image>().raycastTarget = false;
        noteCurseur.pivot = new Vector2(0, 1);
        noteCurseur.anchorMin = noteCurseur.anchorMax = Vector2.zero;
        noteCurseur.localRotation = Quaternion.Euler(0, 0, -1.5f);
        texteNoteCurseur = UiRuntime.CreerTexte(noteCurseur, "Text", "", 20, TextAnchor.UpperLeft, UiRuntime.Gris);
        texteNoteCurseur.font = UiRuntime.PoliceManuscrite;
        texteNoteCurseur.horizontalOverflow = HorizontalWrapMode.Wrap;
        texteNoteCurseur.verticalOverflow = VerticalWrapMode.Overflow;
        texteNoteCurseur.raycastTarget = false;
        UiRuntime.Etirer(texteNoteCurseur.rectTransform, 14, 9);
        noteCurseur.gameObject.SetActive(false);
    }

    RectTransform PlateauDe(string famille)
    {
        RectTransform plateau;
        if (plateaux.TryGetValue(famille, out plateau)) return plateau;

        RectTransform fond = UiRuntime.CreerPanneau(racine, "Plateau " + famille, UiRuntime.Fond, 18);
        UiRuntime.Placer(fond, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 126), new Vector2(200, 222));
        RectTransform zone = UiRuntime.CreerVide(fond, "Zone");
        UiRuntime.Etirer(zone, 12, 12);
        zone.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        zone.gameObject.AddComponent<RectMask2D>();
        RectTransform contenu = UiRuntime.CreerVide(zone, "Contenu");
        contenu.anchorMin = new Vector2(0, 0);
        contenu.anchorMax = new Vector2(0, 1);
        contenu.pivot = new Vector2(0, 0.5f);
        contenu.offsetMin = Vector2.zero;
        contenu.offsetMax = Vector2.zero;
        HorizontalLayoutGroup rangee = contenu.gameObject.AddComponent<HorizontalLayoutGroup>();
        rangee.spacing = 10;
        rangee.childControlWidth = false;
        rangee.childControlHeight = false;
        rangee.childForceExpandWidth = false;
        rangee.childForceExpandHeight = false;
        rangee.childAlignment = TextAnchor.MiddleLeft;
        ContentSizeFitter ajusteur = contenu.gameObject.AddComponent<ContentSizeFitter>();
        ajusteur.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect defilement = zone.gameObject.AddComponent<ScrollRect>();
        defilement.viewport = zone;
        defilement.content = contenu;
        defilement.vertical = false;
        defilement.horizontal = true;
        defilement.movementType = ScrollRect.MovementType.Clamped;
        defilement.scrollSensitivity = 60f;
        fond.gameObject.SetActive(false);
        plateaux[famille] = contenu;
        reperes["Plateau:" + famille] = fond;
        return contenu;
    }

    void CreerCarte(RectTransform plateau, Amenagement modele, BanqueInterface.Batiment entree)
    {
        RectTransform c = UiRuntime.CreerPanneau(plateau, modele.Nom, Color.white, 12);
        c.sizeDelta = new Vector2(168, 198);
        Button bouton = c.gameObject.AddComponent<Button>();
        UiRuntime.Teinter(bouton, UiRuntime.FondLeger);

        RectTransform cadre = UiRuntime.CreerPanneau(c, "Cadre", Color.white, 10);
        UiRuntime.Placer(cadre, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(156, 100));
        cadre.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        cadre.GetComponent<Image>().raycastTarget = false;
        // Teinte sépia : une vieille photo collée dans le carnet.
        // Un croquis au crayon du modèle 3D ; à défaut, l'ancienne photo.
        Sprite croquis = Croquis.De(entree.prefab);
        Image photo = UiRuntime.CreerIcone(cadre, "Photo", croquis != null ? croquis : entree.photo, croquis != null ? Color.white : new Color(0.94f, 0.86f, 0.72f));
        photo.preserveAspect = false;
        UiRuntime.Etirer(photo.rectTransform, 0, 0);

        // La sorte de bâtiment : un pictogramme à l'encre sur une pastille de papier.
        Image logo = UiRuntime.CreerIcone(c, "Logo", UiRuntime.Cercle, UiRuntime.FondLeger);
        UiRuntime.Placer(logo.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-3, -3), new Vector2(36, 36));
        logo.raycastTarget = false;
        Image sorte = UiRuntime.CreerIcone(logo.transform, "Picto", Icone(Fiche.Pictogramme(modele)), Fiche.Teinte(modele));
        UiRuntime.Etirer(sorte.rectTransform, 8, 8);
        sorte.raycastTarget = false;

        // Sous le croquis, l'essentiel en chiffres : ce qu'il apporte, ses emplois, ce qu'il fait au voisinage.
        List<Fiche.Picto> pictos = Fiche.Pictos(modele);
        List<RectTransform> puces = new List<RectTransform>();
        float largeurPuces = 0f;
        foreach (Fiche.Picto picto in pictos)
        {
            RectTransform puce = UiRuntime.CreerVide(c, "Chiffre");
            Image dessin = UiRuntime.CreerIcone(puce, "Icone", Icone(picto.icone), picto.couleur);
            dessin.raycastTarget = false;
            UiRuntime.Placer(dessin.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(17, 17));
            Text chiffre = UiRuntime.CreerTexte(puce, "Valeur", picto.texte, 15, TextAnchor.MiddleLeft, picto.couleur);
            chiffre.horizontalOverflow = HorizontalWrapMode.Overflow;
            chiffre.raycastTarget = false;
            float l = 21f + chiffre.preferredWidth;
            UiRuntime.Placer(chiffre.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(l - 20f, 22));
            puce.sizeDelta = new Vector2(l, 22);
            puces.Add(puce);
            largeurPuces += l;
        }
        float xPuce = -(largeurPuces + 9f * Mathf.Max(0, puces.Count - 1)) / 2f;
        foreach (RectTransform puce in puces)
        {
            float l = puce.sizeDelta.x;
            UiRuntime.Placer(puce, new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(xPuce, 64), new Vector2(l, 22));
            xPuce += l + 9f;
        }

        Text nom = UiRuntime.CreerTexte(c, "Nom", modele.NomAffiche, 15, TextAnchor.MiddleCenter, UiRuntime.Clair);
        UiRuntime.Placer(nom.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 32), new Vector2(160, 30));
        nom.resizeTextForBestFit = true;
        nom.resizeTextMinSize = 10;
        nom.resizeTextMaxSize = 15;
        nom.horizontalOverflow = HorizontalWrapMode.Wrap;
        nom.verticalOverflow = VerticalWrapMode.Truncate;
        Text prix = UiRuntime.CreerTexte(c, "Prix", Texte.Euros(modele.Prix), 18, TextAnchor.MiddleCenter, UiRuntime.Or);
        UiRuntime.Placer(prix.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(160, 26));

        // Trop cher : la carte pâlit, le prix passe au rouge. Verrouillé : hachures sombres et une étiquette.
        RectTransform voile = UiRuntime.CreerPanneau(c, "Voile", new Color(0.97f, 0.94f, 0.86f, 0.62f), 12);
        UiRuntime.Etirer(voile, 0, 0);
        voile.GetComponent<Image>().raycastTarget = false;
        RectTransform verrou = UiRuntime.CreerPanneau(c, "Verrou", new Color(0.17f, 0.16f, 0.19f, 0.45f), 12);
        UiRuntime.Etirer(verrou, 0, 0);
        verrou.GetComponent<Image>().raycastTarget = false;
        RectTransform hachures = UiRuntime.CreerVide(verrou, "Hachures");
        UiRuntime.Etirer(hachures, 4, 4);
        Image trame = hachures.gameObject.AddComponent<Image>();
        trame.sprite = UiRuntime.Hachures;
        trame.type = Image.Type.Tiled;
        trame.color = new Color(0.17f, 0.16f, 0.19f, 0.55f);
        trame.raycastTarget = false;
        RectTransform etiquette = UiRuntime.CreerPanneau(verrou, "Etiquette", UiRuntime.FondLeger, 6);
        UiRuntime.Placer(etiquette, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(140, 30));
        etiquette.localRotation = Quaternion.Euler(0, 0, -6f);
        etiquette.GetComponent<Image>().raycastTarget = false;
        Text motVerrou = UiRuntime.CreerTexte(etiquette, "Texte", "VERROUILLÉ", 15, TextAnchor.MiddleCenter, UiRuntime.Rouge);
        UiRuntime.Etirer(motVerrou.rectTransform, 2, 0);
        motVerrou.raycastTarget = false;

        GameObject prefab = entree.prefab;
        bouton.onClick.AddListener(() =>
        {
            if (modele is Route) souris.SetVoie(prefab, modele.Nom);
            else souris.SetAmenagement(prefab);
        });
        if (entree.photo == null && croquis == null)
        {
            // Pas de photo (les voies) : le pictogramme de la famille à la place.
            Image picto = UiRuntime.CreerIcone(cadre, "Picto", Icone("Map"), UiRuntime.Gris);
            UiRuntime.Etirer(picto.rectTransform, 44, 18);
        }
        Infobulle.Ajouter(bouton, () =>
        {
            Ville v = V;
            string avant = "";
            if (!v.EstDebloque(modele))
                avant = "<color=" + UiRuntime.Hex(UiRuntime.Rouge) + "><b>Verrouillé</b> jusqu'à " + Texte.Nombre(modele.PopulationRequise) + " habitants (la ville en a " + Texte.Nombre(v.Population) + ").</color>\n";
            else if (v.DejaPose(modele))
                avant = "<color=" + UiRuntime.Hex(UiRuntime.Orange) + "><b>Déjà construit</b> : un seul par ville.</color>\n";
            else if (v.Argent < modele.Prix)
                avant = "<color=" + UiRuntime.Hex(UiRuntime.Rouge) + "><b>Trop cher</b> : il manque " + Texte.Euros(modele.Prix - v.Argent) + ".</color>\n";
            return avant + Fiche.Achat(modele);
        });
        Infobulle ficheAchat = bouton.GetComponent<Infobulle>();
        ficheAchat.chiffres = () => Fiche.Chiffres(modele);
        ficheAchat.pied = () => Fiche.Note(modele);
        cartes.Add(new Carte { modele = modele, prefab = prefab, prix = prix, voile = voile.GetComponent<Image>(), verrou = verrou.gameObject });
        reperes["Carte:" + modele.Nom] = c;
    }

    /// <summary>Ouvre le plateau d'une famille (ou le referme s'il est déjà ouvert), ou prend l'outil route.</summary>
    public void ChoisirFamille(string famille, bool forcerOuverture)
    {
        bool dejaOuvert = familleOuverte == famille;
        FermerPlateau();
        if (panneauOuvert != null) FermerPanneaux();
        if (dejaOuvert && !forcerOuverture) return;
        RectTransform contenu;
        if (!plateaux.TryGetValue(famille, out contenu)) return;
        familleOuverte = famille;
        RectTransform fond = reperes["Plateau:" + famille];
        fond.gameObject.SetActive(true);
        // Dix cartes tiennent sur la largeur de référence (1920) ; au-delà, le plateau défile à la molette.
        float largeur = Mathf.Min(1880f, contenu.childCount * 178f + 14f);
        fond.sizeDelta = new Vector2(largeur, 196);
    }

    public void FermerPlateau()
    {
        if (familleOuverte != null) reperes["Plateau:" + familleOuverte].gameObject.SetActive(false);
        familleOuverte = null;
    }

    void RafraichirConstruction()
    {
        Ville v = V;
        foreach (Carte c in cartes)
        {
            bool payable = v.Argent >= c.modele.Prix;
            // La mairie et la caserne sont uniques : leur carte se grise une fois posées.
            bool disponible = !v.DejaPose(c.modele);
            bool debloque = v.EstDebloque(c.modele);
            c.voile.enabled = debloque && (!payable || !disponible);
            c.verrou.SetActive(!debloque);
            // Un bâtiment verrouillé affiche la population qui le débloque à la place de son prix.
            c.prix.text = debloque ? Texte.Euros(c.modele.Prix) : "à " + Texte.Nombre(c.modele.PopulationRequise) + " hab.";
            c.prix.color = !debloque ? UiRuntime.Gris : payable ? UiRuntime.Or : UiRuntime.Rouge;
        }
        foreach (KeyValuePair<string, Button> paire in boutonsFamille)
        {
            bool actif = paire.Key == familleOuverte || (paire.Key == "Routes" && souris.OutilActif == MouseRayCast.Outil.Route);
            UiRuntime.Teinter(paire.Value, actif ? UiRuntime.Selection : new Color(1, 1, 1, 0.001f));
        }
        UiRuntime.Teinter(fondDemolition.GetComponent<Button>(), souris.OutilActif == MouseRayCast.Outil.Demolition ? UiRuntime.Rouge : UiRuntime.FondLeger);
        UiRuntime.Teinter(fondVues.GetComponent<Button>(), Vues.Instance != null && Vues.Instance.Courante != Vues.Vue.Aucune ? new Color(0.62f, 0.74f, 0.86f) : UiRuntime.FondLeger);
        boutonAnnuler.interactable = souris.PeutAnnuler;
        Transform flecheAnnuler = boutonAnnuler.transform.Find("Icone");
        if (flecheAnnuler != null) flecheAnnuler.GetComponent<Image>().color = souris.PeutAnnuler ? UiRuntime.Clair : new Color(0.17f, 0.16f, 0.19f, 0.30f);
        UiRuntime.Teinter(fondAmelioration.GetComponent<Button>(), souris.OutilActif == MouseRayCast.Outil.Amelioration ? new Color(0.62f, 0.80f, 0.56f) : UiRuntime.FondLeger);
        UiRuntime.Teinter(fondTampon.GetComponent<Button>(), souris.OutilActif == MouseRayCast.Outil.Tampon ? new Color(0.90f, 0.62f, 0.56f) : UiRuntime.FondLeger);
    }

    void RafraichirAideOutil()
    {
        string aide = null;
        if (gestionnaire == null) gestionnaire = FindObjectOfType<Manager>();
        string touche = Touches.Nom(gestionnaire.Settings.shortcutKeyRotate);
        switch (souris.OutilActif)
        {
            case MouseRayCast.Outil.Batiment:
                Amenagement a = souris.AmenagementEnMain;
                if (a != null) aide = "<b>" + a.NomAffiche + "</b>  ·  " + Texte.Euros(a.Prix)
                    + (a is Logement ? "  ·  voisinage " + (souris.AgrementVise >= 0 ? "+" : "") + souris.AgrementVise.ToString("0") + " (" + Fiche.NomAgrement(souris.AgrementVise) + ")" : "")
                    + "  ·  clic : poser  ·  " + touche + " : tourner  ·  clic droit : annuler";
                break;
            case MouseRayCast.Outil.Route:
                aide = "<b>" + souris.NomVoie + "</b>  ·  cliquez et glissez pour tracer  ·  clic droit : annuler";
                break;
            case MouseRayCast.Outil.Amelioration:
                aide = "<b>Amélioration</b>  ·  cliquez un bâtiment surligné, ou glissez  ·  clic droit : quitter";
                break;
            case MouseRayCast.Outil.Deplacement:
                Amenagement deplace = souris.EnDeplacement;
                if (deplace != null) aide = "<b>Déplacer " + deplace.NomAffiche + "</b>  ·  " + Texte.Euros(V.CoutDeDeplacement(deplace))
                    + "  ·  clic : reposer ici  ·  " + touche + " : tourner  ·  clic droit : annuler";
                break;
            case MouseRayCast.Outil.Tampon:
                aide = "<b>Tampon « Interdit aux camions »</b>  ·  " + (souris.TronconVise == null ? "cliquez une rue"
                    : souris.TamponPoserait ? "clic : interdire ce tronçon (" + souris.TronconVise.Count + " cases)" : "clic : rouvrir ce tronçon aux camions")
                    + "  ·  clic droit : quitter";
                break;
            case MouseRayCast.Outil.Demolition:
                aide = "<b>Démolition</b>  ·  cliquez un bâtiment ou une route  ·  clic droit : quitter";
                break;
        }
        bandeauAide.gameObject.SetActive(aide != null);
        if (aide != null)
        {
            texteAide.text = aide;
            bandeauAide.sizeDelta = new Vector2(Mathf.Clamp(texteAide.preferredWidth + 44f, 420f, 1500f), 40);
            bandeauAide.anchoredPosition = new Vector2(0, familleOuverte != null ? 330 : 128);
        }

        // Coût du tracé de route, à côté de la souris
        DevisRoute devis = souris.Devis;
        bulleCurseur.gameObject.SetActive(devis != null);
        if (devis != null)
        {
            bulleCurseur.sizeDelta = new Vector2(330, 36);
            if (devis.Bloquees.Count > 0) texteBulleCurseur.text = "<color=" + UiRuntime.Hex(UiRuntime.Rouge) + ">Bâtiment sur le tracé</color>";
            else if (!devis.Finance) texteBulleCurseur.text = "<color=" + UiRuntime.Hex(UiRuntime.Rouge) + ">" + Texte.Euros(devis.Cout) + " : trop cher</color>";
            else if (devis.Verrouille) texteBulleCurseur.text = "<color=" + UiRuntime.Hex(UiRuntime.Rouge) + ">Pas encore débloqué</color>";
            else texteBulleCurseur.text = (devis.Nouvelles.Count + devis.ARemplacer.Count) + " case" + (devis.Nouvelles.Count + devis.ARemplacer.Count > 1 ? "s" : "") + (devis.Ponts > 0 ? " dont " + devis.Ponts + " de pont" : "") + "  ·  <color=" + UiRuntime.Hex(UiRuntime.Or) + ">" + Texte.Euros(devis.Cout) + "</color>";
            bulleCurseur.position = Input.mousePosition + new Vector3(22, 18, 0);
        }
        else if (souris.OutilActif == MouseRayCast.Outil.Amelioration && souris.InfoAmelioration != null)
        {
            // Avec l'outil d'amélioration, l'étiquette annonce ce que ferait le clic et son prix.
            bulleCurseur.gameObject.SetActive(true);
            texteBulleCurseur.text = souris.InfoAmelioration;
            bulleCurseur.sizeDelta = new Vector2(Mathf.Clamp(texteBulleCurseur.preferredWidth + 30f, 200f, 900f), 36);
            bulleCurseur.position = Input.mousePosition + new Vector3(22, 18, 0);
        }
        RafraichirNote();
    }

    /// <summary>
    /// La note au crayon : avant de poser (ou de reposer) un bâtiment, ce qu'il changerait à l'endroit visé —
    /// emplois ou places, effet sur les logements voisins, part de la rue qu'il prendrait.
    /// </summary>
    void RafraichirNote()
    {
        bool outil = souris.OutilActif == MouseRayCast.Outil.Batiment || souris.OutilActif == MouseRayCast.Outil.Deplacement;
        List<string> bilan = outil && souris.SourisSurCarte ? souris.BilanVise : null;
        bool visible = bilan != null && (bilan.Count > 0 || souris.RefusVise != null);
        noteCurseur.gameObject.SetActive(visible);
        if (!visible) return;

        string rouge = UiRuntime.Hex(UiRuntime.Rouge), vert = UiRuntime.Hex(UiRuntime.Vert), ocre = UiRuntime.Hex(UiRuntime.Orange);
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        if (souris.RefusVise != null) sb.Append("<color=").Append(rouge).Append(">").Append(souris.RefusVise).Append("</color>");
        foreach (string ligne in bilan)
        {
            bool mauvais = ligne.Contains("−") || ligne.StartsWith("pas de route") || ligne.Contains("saturée") || ligne.StartsWith("pollution");
            bool moyen = ligne.Contains("presque pleine");
            bool neutre = ligne.StartsWith("trafic") && !mauvais && !moyen;
            if (sb.Length > 0) sb.Append("\n");
            if (neutre) sb.Append(ligne);
            else sb.Append("<color=").Append(mauvais ? rouge : moyen ? ocre : vert).Append(">").Append(ligne).Append("</color>");
        }
        texteNoteCurseur.text = sb.ToString();
        noteCurseur.sizeDelta = new Vector2(340, 40);
        noteCurseur.sizeDelta = new Vector2(340, texteNoteCurseur.preferredHeight + 22f);
        float echelle = noteCurseur.lossyScale.x;
        Vector3 souris2 = souris.PointVise;
        Vector3 position = souris2 + new Vector3(30, -22, 0);
        // La note reste dans l'écran : elle passe à gauche de la souris près du bord droit, au-dessus près du bas.
        if (position.x + 340 * echelle > Screen.width) position.x = souris2.x - 30 - 340 * echelle;
        if (position.y - noteCurseur.sizeDelta.y * echelle < 0) position.y = noteCurseur.sizeDelta.y * echelle + 4;
        noteCurseur.position = position;
    }

    #endregion

    #region Messages et infobulles

    void ConstruireMessages()
    {
        bandeauMessage = UiRuntime.CreerPanneau(racine, "Message", UiRuntime.Fond, 16);
        UiRuntime.Placer(bandeauMessage, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-40, -150), new Vector2(780, 52));
        bandeauMessage.pivot = new Vector2(0.5f, 1f);
        bandeauMessage.GetComponent<Image>().raycastTarget = false;
        texteMessage = UiRuntime.CreerTexte(bandeauMessage, "Text", "", 20, TextAnchor.MiddleCenter, UiRuntime.Rouge);
        texteMessage.font = UiRuntime.PoliceManuscrite;
        texteMessage.horizontalOverflow = HorizontalWrapMode.Wrap;
        texteMessage.verticalOverflow = VerticalWrapMode.Overflow;
        UiRuntime.Etirer(texteMessage.rectTransform, 16, 4);
        bandeauMessage.gameObject.SetActive(false);
    }

    /// <summary>Affiche un message au joueur pendant quelques secondes et le note dans le journal.</summary>
    public void Annoncer(string message)
    {
        Annoncer(message, false);
    }

    /// <param name="auJournal">Vrai pour les nouvelles de la ville ; faux pour les rappels et les refus, qui ne font que passer.</param>
    public void Annoncer(string message, bool auJournal)
    {
        if (string.IsNullOrEmpty(message)) return;
        // Le même message répété (un clic maintenu, par exemple) n'est affiché qu'une fois.
        if (messagesEnAttente.Contains(message) || (bandeauMessage.gameObject.activeSelf && texteMessage.text == message)) return;
        messagesEnAttente.Enqueue(message);
        if (auJournal) AjouterAuJournal(message);
    }

    void RafraichirMessages()
    {
        if (bandeauMessage.gameObject.activeSelf && Time.unscaledTime >= finMessage)
            bandeauMessage.gameObject.SetActive(false);
        if (!bandeauMessage.gameObject.activeSelf && messagesEnAttente.Count > 0)
        {
            texteMessage.text = messagesEnAttente.Dequeue();
            float largeur = Mathf.Clamp(texteMessage.preferredWidth + 80f, 300f, 780f);
            bandeauMessage.sizeDelta = new Vector2(largeur, 52);
            TextGenerationSettings reglages = texteMessage.GetGenerationSettings(new Vector2(largeur - 32f, 0f));
            float hauteur = texteMessage.cachedTextGeneratorForLayout.GetPreferredHeight(texteMessage.text, reglages) / texteMessage.pixelsPerUnit;
            bandeauMessage.sizeDelta = new Vector2(largeur, Mathf.Max(52f, hauteur + 22f));
            // S'il reste des messages, celui-ci passe plus vite.
            finMessage = Time.unscaledTime + (messagesEnAttente.Count > 0 ? 2.5f : DureeMessage);
            bandeauMessage.gameObject.SetActive(true);
        }
    }

    void ConstruireInfobulle()
    {
        infobulle = UiRuntime.CreerPanneau(racine, "Infobulle", UiRuntime.FondLeger, 12);
        infobulle.GetComponent<Image>().raycastTarget = false;
        infobulle.anchorMin = infobulle.anchorMax = Vector2.zero;
        texteInfobulle = UiRuntime.CreerTexte(infobulle, "Text", "", 18, TextAnchor.UpperLeft, UiRuntime.Clair);
        UiRuntime.Etirer(texteInfobulle.rectTransform, 18, 14);
        texteInfobulle.lineSpacing = 1.1f;
        chiffresInfobulle = UiRuntime.CreerVide(infobulle, "Chiffres");
        UiRuntime.Placer(chiffresInfobulle, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -14), new Vector2(10, 10));
        piedInfobulle = UiRuntime.CreerTexte(infobulle, "Pied", "", 16, TextAnchor.UpperLeft, UiRuntime.Gris);
        piedInfobulle.lineSpacing = 1.1f;
        infobulle.gameObject.SetActive(false);
    }

    /// <summary>Range les chiffres à pictogramme en lignes dans l'infobulle ; rend la hauteur occupée.</summary>
    float DisposerLesChiffres(List<Fiche.Picto> chiffres, float largeur)
    {
        const float pas = 32f;
        float x = 0f, y = 0f;
        int n = 0;
        bool ligneVide = true;
        if (chiffres != null)
            foreach (Fiche.Picto p in chiffres)
            {
                if (p.icone == null)
                {
                    if (!ligneVide) { x = 0f; y += pas; ligneVide = true; }
                    continue;
                }
                RectTransform puce;
                if (n < pucesInfobulle.Count) puce = pucesInfobulle[n];
                else
                {
                    puce = UiRuntime.CreerVide(chiffresInfobulle, "Chiffre");
                    Image nouveau = UiRuntime.CreerIcone(puce, "Icone", null, Color.white);
                    UiRuntime.Placer(nouveau.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(26, 26));
                    Text valeur = UiRuntime.CreerTexte(puce, "Valeur", "", 18, TextAnchor.MiddleLeft, UiRuntime.Clair);
                    valeur.horizontalOverflow = HorizontalWrapMode.Overflow;
                    valeur.raycastTarget = false;
                    pucesInfobulle.Add(puce);
                }
                n++;
                Image dessin = puce.GetChild(0).GetComponent<Image>();
                dessin.sprite = Icone(p.icone);
                dessin.color = Color.white;
                dessin.enabled = dessin.sprite != null;
                Text texte = puce.GetChild(1).GetComponent<Text>();
                texte.text = p.texte ?? "";
                texte.color = p.couleur;
                float l = 26f + (string.IsNullOrEmpty(p.texte) ? 0f : 6f + texte.preferredWidth);
                if (x > 0f && x + l > largeur) { x = 0f; y += pas; }
                UiRuntime.Placer(texte.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(32, 0), new Vector2(Mathf.Max(1f, l - 32f), 28));
                UiRuntime.Placer(puce, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(l, 28));
                puce.gameObject.SetActive(true);
                // Le marteau, sans chiffre, annonce les emplois : ce qui suit se serre contre lui.
                x += l + (string.IsNullOrEmpty(p.texte) ? 8f : 22f);
                ligneVide = false;
            }
        for (int i = n; i < pucesInfobulle.Count; i++) pucesInfobulle[i].gameObject.SetActive(false);
        return n == 0 ? 0f : y + (ligneVide ? 0f : pas);
    }

    public void MontrerInfobulle(Infobulle source)
    {
        infobulleActive = source;
    }

    public void CacherInfobulle(Infobulle source)
    {
        if (infobulleActive == source) infobulleActive = null;
    }

    void RafraichirInfobulle()
    {
        string contenu = infobulleActive != null && infobulleActive.isActiveAndEnabled ? infobulleActive.Contenu : null;
        if (string.IsNullOrEmpty(contenu))
        {
            infobulle.gameObject.SetActive(false);
            return;
        }
        infobulle.gameObject.SetActive(true);
        infobulle.SetAsLastSibling();
        texteInfobulle.text = contenu;
        const float largeur = 520f;
        TextGenerationSettings reglages = texteInfobulle.GetGenerationSettings(new Vector2(largeur - 36f, 0f));
        float hauteur = texteInfobulle.cachedTextGeneratorForLayout.GetPreferredHeight(contenu, reglages) / texteInfobulle.pixelsPerUnit + 14f;
        // Fiche d'achat : sous le titre, les chiffres à pictogramme, puis la note.
        float hauteurChiffres = DisposerLesChiffres(infobulleActive.chiffres != null ? infobulleActive.chiffres() : null, largeur - 36f);
        if (hauteurChiffres > 0f)
        {
            chiffresInfobulle.anchoredPosition = new Vector2(18, -(hauteur + 8f));
            hauteur += 8f + hauteurChiffres;
        }
        string pied = infobulleActive.pied != null ? infobulleActive.pied() : null;
        piedInfobulle.gameObject.SetActive(!string.IsNullOrEmpty(pied));
        if (!string.IsNullOrEmpty(pied))
        {
            piedInfobulle.text = pied;
            TextGenerationSettings reglagesPied = piedInfobulle.GetGenerationSettings(new Vector2(largeur - 36f, 0f));
            float h = piedInfobulle.cachedTextGeneratorForLayout.GetPreferredHeight(pied, reglagesPied) / piedInfobulle.pixelsPerUnit;
            UiRuntime.Placer(piedInfobulle.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -(hauteur + 4f)), new Vector2(largeur - 36f, h + 2f));
            hauteur += 4f + h;
        }
        hauteur += 18f;
        infobulle.sizeDelta = new Vector2(largeur, hauteur);

        // À côté de la souris, sans sortir de l'écran.
        float echelle = racine.GetComponent<Canvas>().scaleFactor;
        Vector2 souris = PositionInfobulleForcee ?? (Vector2)Input.mousePosition;
        bool aGauche = souris.x + (largeur + 30f) * echelle > Screen.width;
        bool enBas = souris.y - (hauteur + 20f) * echelle < 0f;
        infobulle.pivot = new Vector2(aGauche ? 1 : 0, enBas ? 0 : 1);
        infobulle.position = souris + new Vector2(aGauche ? -18 : 22, enBas ? 18 : -18);
    }

    #endregion

    void Update()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("interface", chrono);
    }

    void Actualiser()
    {
        if (gameManager == null || gameManager.ville == null) return;
        long chrono = Mesures.Debut();
        RafraichirAideOutil();
        RafraichirMessages();
        RafraichirInfobulle();
        Mesures.Fin("interface : aide, messages, infobulle", chrono);
        if (Time.unscaledTime < prochainRafraichissement) return;
        // Dix fois par seconde, l'interface se remet à jour par morceaux : le bandeau (chrono, caisse) une fois
        // sur deux, et à chaque fois une seule des cinq autres parties, à tour de rôle (chacune deux fois par
        // seconde). Tout refaire d'un coup, cinq fois par seconde, faisait sauter une image à chaque passage.
        prochainRafraichissement = Time.unscaledTime + 0.1f;
        int tour = tourDeRafraichissement++;
        if (tour % 2 == 0)
        {
            chrono = Mesures.Debut();
            RafraichirBandeau();
            Mesures.Fin("interface : bandeau", chrono);
        }
        chrono = Mesures.Debut();
        switch (tour % 5)
        {
            case 0: RafraichirAlertes(); Mesures.Fin("interface : alertes", chrono); break;
            case 1: RafraichirPlaintes(); Mesures.Fin("interface : plaintes", chrono); break;
            case 2: RafraichirConstruction(); Mesures.Fin("interface : menu de construction", chrono); break;
            case 3: RafraichirPanneau(); Mesures.Fin("interface : panneau", chrono); break;
            default: RafraichirFiche(); Mesures.Fin("interface : fiche", chrono); break;
        }
    }
}
