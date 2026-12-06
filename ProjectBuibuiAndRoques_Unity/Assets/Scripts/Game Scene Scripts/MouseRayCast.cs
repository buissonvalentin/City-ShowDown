using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using ProjectRoquesAndBuiBui;

/// <summary>
/// Tout ce que le joueur fait à la souris et au clavier sur la carte : poser un bâtiment,
/// tracer une route en glissant, démolir, sélectionner un bâtiment, déplacer la caméra.
/// </summary>
public class MouseRayCast : MonoBehaviour {

    public enum Outil { Aucun, Batiment, Route, Demolition, Amelioration, Deplacement, Tampon }

    // ----- Références posées dans la scène -----
    public Menu menu;
    public GameObject boxPause;
    public Texture2D cursorDeplacementCamera;
    public Texture2D cursorOrientationCamera;
    public Texture2D cursorDestroy;
    public Material indisponibleMat;
    public Material disponibleMat;
    public GameObject boule;        // ancien repère du tracé des routes, plus utilisé
    public GameObject unitOutline;  // ancien contour de sélection, plus utilisé
    public GameObject amenagementSpawner;
    public float Zoomsensitivity = 10f;

    // ----- Couleurs des dalles d'aide -----
    static readonly Color CouleurLibre = new Color(0.80f, 0.92f, 0.80f, 0.40f);
    static readonly Color CouleurBloquee = new Color(0.95f, 0.30f, 0.30f, 0.55f);
    static readonly Color CouleurTrace = new Color(0.40f, 0.72f, 1f, 0.55f);
    static readonly Color CouleurDejaRoute = new Color(1f, 1f, 1f, 0.22f);
    static readonly Color CouleurSelection = new Color(0.72f, 0.60f, 0.93f, 0.50f);

    const float HauteurDalles = 0.3f;
    const float TailleCarte = 1200f;
    const float AltitudeMin = 12f;
    const float AltitudeMax = 320f;

    GameManager gameManager;
    Ville ville;
    Settings settings;
    Transform aides;

    // Outil en main
    Outil outil = Outil.Aucun;
    GameObject modeleChoisi;
    string nomVoie = "Route";
    readonly List<DalleAuSol> dallesZones = new List<DalleAuSol>();
    static readonly Color CouleurNuisance = new Color(0.92f, 0.25f, 0.20f, 0.30f);
    static readonly Color CouleurAgrement = new Color(0.30f, 0.80f, 0.40f, 0.30f);

    /// <summary>Agrément de l'emplacement visé, quand on tient un logement.</summary>
    public float AgrementVise { get; private set; }
    public string NomVoie { get { return nomVoie; } }
    GameObject apercu;
    Amenagement amenagementApercu;
    Vector3 rotation;
    readonly MateriauxProvisoires materiauxApercu = new MateriauxProvisoires();
    DalleAuSol dalleEmprise;
    bool placeLibre;

    // Souris sur la carte
    bool sourisSurCarte;
    Vector2Int caseSouris;

    // Tracé d'une route
    bool traceEnCours;
    Vector2Int departTrace;
    DevisRoute devis;
    readonly List<DalleAuSol> dallesTrace = new List<DalleAuSol>();

    // Démolition et sélection
    AmenagementPrefab cibleDemolition;
    readonly MateriauxProvisoires materiauxDemolition = new MateriauxProvisoires();
    AmenagementPrefab selection;
    DalleAuSol dalleSelection;

    Vector3 origineGlisser;
    bool curseurSpecial;

    public Outil OutilActif { get { return outil; } }
    public Amenagement AmenagementEnMain { get { return amenagementApercu; } }
    public bool TraceEnCours { get { return traceEnCours; } }
    public DevisRoute Devis { get { return devis; } }
    public bool SourisSurCarte { get { return sourisSurCarte; } }
    public Amenagement Selection { get { return selection != null ? selection.Amenagement : null; } }

    // Déplacement d'un bâtiment posé
    AmenagementPrefab enDeplacement;
    /// <summary>Le bâtiment que l'on est en train de déplacer, ou null.</summary>
    public Amenagement EnDeplacement { get { return enDeplacement != null ? enDeplacement.Amenagement : null; } }

    // Bilan de l'emplacement visé, pour la note au crayon qui suit la souris
    Vector3Int cleDuBilan;
    float prochainBilan;
    /// <summary>Ce que le bâtiment tenu en main changerait à l'endroit visé (null hors de la carte).</summary>
    public List<string> BilanVise { get; private set; }
    /// <summary>Pourquoi la pose serait refusée à l'endroit visé, ou null.</summary>
    public string RefusVise { get; private set; }

    void Start () {
        gameManager = FindObjectOfType<GameManager>();
        ville = gameManager.ville;
        UpdateSettings();
        aides = new GameObject("AidesPlacement").transform;
        aides.SetParent(transform.parent, false);
        dalleEmprise = Placement.CreerDalle(aides, "Emprise");
        dalleEmprise.gameObject.SetActive(false);
        dalleSelection = Placement.CreerDalle(aides, "Selection");
        dalleSelection.Couleur(CouleurSelection);
        dalleSelection.gameObject.SetActive(false);
        CadrerSurLaSortie();
    }

    /// <summary>Place la caméra au-dessus de la route de sortie, là où la ville commence.</summary>
    public void CadrerSurLaSortie()
    {
        Vector3 sortie = Placement.CentreCase(Ville.SortieX, Ville.SortieY, 0f);
        transform.position = new Vector3(sortie.x + 150f, 110f, sortie.z);
        transform.rotation = Quaternion.Euler(52f, 270f, 0f);
    }

    /// <summary>Amène la caméra au-dessus d'un bâtiment, sans changer son angle ni sa hauteur, et le sélectionne.</summary>
    public void AllerVoir(Amenagement a)
    {
        if (a == null) return;
        Vector3 cible = Placement.CentreEmprise(a, 0f);
        Vector3 regard = transform.forward;
        float recul = transform.position.y / Mathf.Max(0.2f, -regard.y);
        Vector3 p = cible - regard * recul;
        transform.position = new Vector3(p.x, transform.position.y, p.z);
        Selectionner(a);
    }

    public void UpdateSettings()
    {
        settings = FindObjectOfType<Manager>().Settings;
    }

    void Update ()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("souris", chrono);
    }

    void Actualiser() {
        // Une partie chargée remplace la ville du GameManager.
        ville = gameManager.ville;
        curseurSpecial = false;

        ViserLaCarte();
        Raccourcis();
        if (outil == Outil.Batiment) GererPose();
        else if (outil == Outil.Route) GererTrace();
        else if (outil == Outil.Demolition) GererDemolition();
        else if (outil == Outil.Amelioration) GererAmelioration();
        else if (outil == Outil.Deplacement) GererDeplacement();
        else if (outil == Outil.Tampon) GererTampon();
        else GererSelection();
        GererAnnulation();
        Camera3D();
        SuivreSelection();

        if (!curseurSpecial) Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }

    bool SourisSurInterface
    {
        get { return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(); }
    }

    bool MenuPauseOuvert
    {
        get { return boxPause != null && boxPause.activeInHierarchy; }
    }

    /// <summary>Pour les captures automatiques : la case visée, à la place de la souris.</summary>
    public Vector2Int? CaseForcee;

    /// <summary>Point de l'écran où l'on vise : la souris, ou la case forcée d'une capture.</summary>
    public Vector3 PointVise
    {
        get
        {
            if (!CaseForcee.HasValue || Camera.main == null) return Input.mousePosition;
            return Camera.main.WorldToScreenPoint(Placement.CentreCase(CaseForcee.Value.x, CaseForcee.Value.y, 0f));
        }
    }

    /// <summary>Sélectionne un bâtiment posé, comme un clic dessus.</summary>
    public void Selectionner(Amenagement a)
    {
        AmenagementPrefab lien = a == null || a is Route ? null : AmenagementPrefab.Trouver(a);
        if (lien == null) return;
        selection = lien;
        if (menu != null) menu.AfficheInfoAmenagement(lien.transform);
    }

    /// <summary>Case de la carte sous la souris, par intersection avec le plan du sol.</summary>
    void ViserLaCarte()
    {
        if (CaseForcee.HasValue)
        {
            caseSouris = CaseForcee.Value;
            sourisSurCarte = true;
            return;
        }
        sourisSurCarte = false;
        if (SourisSurInterface || Camera.main == null) return;
        Ray rayon = Camera.main.ScreenPointToRay(Input.mousePosition);
        float distance;
        if (!new Plane(Vector3.up, Vector3.zero).Raycast(rayon, out distance)) return;
        Vector3 point = rayon.GetPoint(distance);
        if (point.x < 0 || point.z < 0 || point.x >= TailleCarte || point.z >= TailleCarte) return;
        caseSouris = Placement.Case(point);
        sourisSurCarte = true;
    }

    #region Choix de l'outil

    /// <summary>Prend en main un bâtiment (ou l'outil route) à poser.</summary>
    public void SetAmenagement(GameObject modele)
    {
        Annuler();
        if (modele == null) return;
        modeleChoisi = modele;
        AmenagementPrefab lien = modele.GetComponent<AmenagementPrefab>();
        bool estRoute = lien != null && (lien.type == Type.Route || lien.nom == "Route");
        outil = estRoute ? Outil.Route : Outil.Batiment;
        nomVoie = "Route";
        Deselectionner();
        if (outil == Outil.Batiment) CreerApercu();
    }

    /// <summary>Prend l'outil de tracé pour une route ou une avenue.</summary>
    public void SetVoie(GameObject modeleRoute, string nom)
    {
        SetAmenagement(modeleRoute);
        nomVoie = nom;
    }

    /// <summary>Prend ou repose le tampon municipal « Interdit aux camions ».</summary>
    public void ToggleTampon()
    {
        bool actif = outil == Outil.Tampon;
        Annuler();
        if (actif) return;
        outil = Outil.Tampon;
        Deselectionner();
    }

    /// <summary>Tronçon que le tampon frapperait d'un clic (cases de rue sous la souris), ou null.</summary>
    public List<Vector2Int> TronconVise { get; private set; }
    /// <summary>Vrai si le clic poserait l'interdiction, faux s'il la lèverait.</summary>
    public bool TamponPoserait { get; private set; }

    void GererTampon()
    {
        TronconVise = null;
        if (!sourisSurCarte || !Reseau.EstRoute(ville.Map, caseSouris.x, caseSouris.y)) return;
        List<Vector2Int> troncon = Reseau.Troncon(ville.Map, caseSouris.x, caseSouris.y);
        if (troncon.Count == 0) return;
        TronconVise = troncon;
        TamponPoserait = !Reseau.SansCamions(ville.Map, caseSouris.x, caseSouris.y);
        if (Input.GetMouseButtonDown(0)) Tamponner(caseSouris);
    }

    /// <summary>Frappe ou rouvre le tronçon de cette case. Rend le nombre de cases changées.</summary>
    public int Tamponner(Vector2Int c)
    {
        bool interdire = !Reseau.SansCamions(ville.Map, c.x, c.y);
        int n = Reseau.InterdireLeTroncon(ville.Map, c.x, c.y, interdire);
        if (n > 0) gameManager.Notifier(interdire
            ? "Tampon posé : " + n + " cases de rue interdites aux camions. Les livraisons feront le tour."
            : "Tampon levé : les camions repassent par ces " + n + " cases.");
        return n;
    }

    public void ToggleDestroyMode()
    {
        bool actif = outil == Outil.Demolition;
        Annuler();
        if (!actif)
        {
            outil = Outil.Demolition;
            Deselectionner();
        }
    }

    /// <summary>Repose l'outil en main, sans rien construire.</summary>
    public void Annuler()
    {
        if (apercu != null) Destroy(apercu);
        apercu = null;
        amenagementApercu = null;
        modeleChoisi = null;
        materiauxApercu.Restaurer();
        dalleEmprise.gameObject.SetActive(false);
        CacherLesZones();
        MontrerLesEntrees(null);
        ArreterTrace();
        LibererCibleDemolition();
        CacherLesAmeliorables();
        InfoAmelioration = null;
        enDeplacement = null;
        TronconVise = null;
        BilanVise = null;
        RefusVise = null;
        outil = Outil.Aucun;
    }

    #endregion

    #region Pose d'un bâtiment

    void CreerApercu()
    {
        apercu = Instantiate(modeleChoisi);
        apercu.name = modeleChoisi.name + " (aperçu)";
        amenagementApercu = apercu.GetComponent<AmenagementPrefab>().Amenagement;
        // L'aperçu ne doit pas intercepter les clics.
        foreach (Collider c in apercu.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        materiauxApercu.Restaurer();
    }

    readonly List<DalleAuSol> dallesEntrees = new List<DalleAuSol>();
    static readonly Color CouleurEntreeDesservie = new Color(0.05f, 0.95f, 0.25f, 1f);
    static readonly Color CouleurEntreeSansRoute = new Color(1.00f, 0.45f, 0.05f, 1f);
    Vector2Int caseDeLOrientation = new Vector2Int(-999, -999);

    /// <summary>
    /// Marque au sol les cases situées devant chaque entrée d'un bâtiment : vertes si une route y passe,
    /// orange sinon. C'est là que la route doit arriver pour qu'il fonctionne.
    /// </summary>
    void MontrerLesEntrees(Amenagement a)
    {
        int n = 0;
        if (a != null && !(a is Route))
        {
            foreach (Cote entree in a.Entrees)
                foreach (int[] c in a.CasesDevant(entree))
                {
                    if (n >= dallesEntrees.Count) dallesEntrees.Add(Placement.CreerDalle(aides, "Entree"));
                    DalleAuSol dalle = dallesEntrees[n++];
                    dalle.gameObject.SetActive(true);
                    dalle.Couvrir(c[0], c[1], 1, HauteurDalles + 0.04f, 2.6f);
                    dalle.Couleur(Reseau.EstRoute(ville.Map, c[0], c[1]) ? CouleurEntreeDesservie : CouleurEntreeSansRoute);
                }
        }
        for (int i = n; i < dallesEntrees.Count; i++) dallesEntrees[i].gameObject.SetActive(false);
    }

    void GererPose()
    {
        if (apercu == null || amenagementApercu == null) return;
        bool tourneALaMain = Input.GetKeyDown(settings.shortcutKeyRotate);
        if (tourneALaMain) rotation += new Vector3(0f, 90f, 0f);

        apercu.SetActive(sourisSurCarte);
        dalleEmprise.gameObject.SetActive(sourisSurCarte);
        if (!sourisSurCarte) { CacherLesZones(); MontrerLesEntrees(null); BilanVise = null; return; }

        // Le bâtiment est centré sur la souris, quelle que soit sa taille.
        int demi = (amenagementApercu.Taille - 1) / 2;
        amenagementApercu.PosX = caseSouris.x - demi;
        amenagementApercu.PosY = caseSouris.y - demi;
        amenagementApercu.Rotation = rotation;
        // En arrivant sur une case, le bâtiment se tourne de lui-même vers la route (au hasard à un carrefour).
        // La touche de rotation reprend la main tant qu'on reste sur la case.
        if (caseSouris != caseDeLOrientation && !tourneALaMain)
        {
            caseDeLOrientation = caseSouris;
            ville.OrienterALaPose(amenagementApercu);
            rotation = amenagementApercu.Rotation;
        }
        MontrerLesEntrees(amenagementApercu);
        string refus = ville.RaisonDuRefus(amenagementApercu);
        placeLibre = refus == null;

        Placement.Poser(apercu, amenagementApercu);
        materiauxApercu.Appliquer(apercu, placeLibre ? disponibleMat : indisponibleMat);
        dalleEmprise.Couvrir(amenagementApercu.PosX, amenagementApercu.PosY, amenagementApercu.Taille, HauteurDalles, 0.4f);
        dalleEmprise.Couleur(placeLibre ? CouleurLibre : CouleurBloquee);
        MontrerLesZones(amenagementApercu);
        NoterLeBilan(amenagementApercu, null, refus);

        if (!Input.GetMouseButtonDown(0)) return;
        if (!gameManager.PeutConstruire)
        {
            gameManager.Notifier("Le jeu est en pause : appuyez sur Lecture (ou Espace) pour construire.");
            return;
        }
        if (refus != null)
        {
            gameManager.Notifier(refus);
            return;
        }
        if (!ville.PlacerUnAmenagement(amenagementApercu)) return;

        // L'aperçu devient le bâtiment ; un nouvel aperçu le remplace sous la souris.
        GameObject pose = apercu;
        Amenagement amenagementPose = amenagementApercu;
        materiauxApercu.Restaurer();
        foreach (Collider c in pose.GetComponentsInChildren<Collider>(true)) c.enabled = true;
        pose.name = amenagementPose.Nom;
        Habillage.Installer(pose, amenagementPose);
        Memoriser(new List<Amenagement> { amenagementPose });
        if (Bulles.Instance != null) Bulles.Instance.Reagir(amenagementPose);
        if (amenagementSpawner != null) amenagementSpawner.GetComponent<AmenagementSpawner>().Spawn(pose.transform);
        if (!amenagementPose.EstConnecte)
            gameManager.Notifier("« " + amenagementPose.NomAffiche + " » n'est pas relié : une route qui mène à la sortie doit passer devant " + (amenagementPose.Entrees.Length > 1 ? "chacune de ses entrées" : "son entrée") + " (cases marquées au sol).");
        caseDeLOrientation = new Vector2Int(-999, -999);
        CreerApercu();
    }

    /// <summary>Refait le bilan de l'emplacement visé quand la case ou l'orientation change, et deux fois par seconde.</summary>
    void NoterLeBilan(Amenagement tenu, Amenagement ignore, string refus)
    {
        RefusVise = refus;
        Vector3Int cle = new Vector3Int(tenu.PosX, tenu.PosY, tenu.QuartsDeTour);
        if (BilanVise != null && cle == cleDuBilan && Time.unscaledTime < prochainBilan) return;
        cleDuBilan = cle;
        prochainBilan = Time.unscaledTime + 0.5f;
        BilanVise = ville.BilanDePose(tenu, ignore);
    }

    #endregion

    #region Pipette et déplacement

    float moletteDepuis;
    Vector3 moletteOrigine;

    /// <summary>Touche de la pipette : Q, ou E si Q sert déjà à déplacer la caméra.</summary>
    public KeyCode TouchePipette
    {
        get
        {
            bool prise = settings != null && (settings.shortcutKeyLeft == KeyCode.Q || settings.shortcutKeyRight == KeyCode.Q || settings.shortcutKeyForward == KeyCode.Q
                || settings.shortcutKeyBackward == KeyCode.Q || settings.shortcutKeyRotate == KeyCode.Q || settings.shortcutKeyDelete == KeyCode.Q);
            return prise ? KeyCode.E : KeyCode.Q;
        }
    }

    /// <summary>Clic de molette bref (sans glisser la carte) ou touche de la pipette : on reprend en main ce qu'on vise.</summary>
    void GererPipette()
    {
        if (Input.GetMouseButtonDown(2)) { moletteDepuis = Time.unscaledTime; moletteOrigine = Input.mousePosition; }
        bool clic = Input.GetMouseButtonUp(2) && Time.unscaledTime - moletteDepuis < 0.3f && (Input.mousePosition - moletteOrigine).sqrMagnitude < 36f;
        if (!clic && !Input.GetKeyDown(TouchePipette)) return;
        AmenagementPrefab vise = BatimentSousLaSouris();
        if (vise == null) { gameManager.Notifier("Pipette : visez un bâtiment ou une route déjà posés."); return; }
        PrendreComme(vise.Amenagement);
    }

    /// <summary>Prend en main le même modèle qu'un aménagement déjà posé, sans passer par les menus.</summary>
    public bool PrendreComme(Amenagement a)
    {
        if (a == null) return false;
        BuildingInventory inventaire = FindObjectOfType<BuildingInventory>();
        if (inventaire == null) return false;
        if (a is Route)
        {
            if (inventaire.route == null) return false;
            SetVoie(inventaire.route, Reseau.EstAvenue(ville.Map, a.PosX, a.PosY) ? "Avenue" : "Route");
            gameManager.Notifier("Pipette : « " + nomVoie + " » en main.");
            return true;
        }
        GameObject prefab = inventaire.GetPrefebBuilding(a.Nom);
        if (prefab == null) return false;
        SetAmenagement(prefab);
        rotation = a.Rotation;
        gameManager.Notifier("Pipette : « " + a.NomAffiche + " » en main.");
        return true;
    }

    /// <summary>Saisit le bâtiment sélectionné pour le reposer ailleurs (bouton de sa fiche).</summary>
    public void DeplacerSelection()
    {
        if (selection == null) return;
        if (!gameManager.PeutConstruire)
        {
            gameManager.Notifier("Le jeu est en pause : appuyez sur Lecture (ou Espace) pour déplacer un bâtiment.");
            return;
        }
        AmenagementPrefab lien = selection;
        BuildingInventory inventaire = FindObjectOfType<BuildingInventory>();
        GameObject prefab = inventaire != null ? inventaire.GetPrefebBuilding(lien.Amenagement.Nom) : null;
        if (prefab == null) return;
        Annuler();
        Deselectionner();
        modeleChoisi = prefab;
        enDeplacement = lien;
        outil = Outil.Deplacement;
        CreerApercu();
        rotation = lien.Amenagement.Rotation;
        caseDeLOrientation = new Vector2Int(-999, -999);
    }

    /// <summary>
    /// Le fantôme du bâtiment suit la souris ; au clic, c'est le bâtiment lui-même qui change de place, avec
    /// tout ce qu'il contient.
    /// </summary>
    void GererDeplacement()
    {
        if (apercu == null || amenagementApercu == null || enDeplacement == null || !ville.Amenagements.Contains(enDeplacement.Amenagement))
        {
            Annuler();
            return;
        }
        Amenagement origine = enDeplacement.Amenagement;
        bool tourneALaMain = Input.GetKeyDown(settings.shortcutKeyRotate);
        if (tourneALaMain) rotation += new Vector3(0f, 90f, 0f);

        apercu.SetActive(sourisSurCarte);
        dalleEmprise.gameObject.SetActive(sourisSurCarte);
        if (!sourisSurCarte) { CacherLesZones(); MontrerLesEntrees(null); BilanVise = null; return; }

        int demi = (amenagementApercu.Taille - 1) / 2;
        amenagementApercu.PosX = caseSouris.x - demi;
        amenagementApercu.PosY = caseSouris.y - demi;
        amenagementApercu.Rotation = rotation;
        if (caseSouris != caseDeLOrientation && !tourneALaMain)
        {
            caseDeLOrientation = caseSouris;
            ville.OrienterALaPose(amenagementApercu);
            rotation = amenagementApercu.Rotation;
        }
        MontrerLesEntrees(amenagementApercu);
        string refus = ville.RaisonDuRefusDeDeplacement(origine, amenagementApercu.PosX, amenagementApercu.PosY, rotation);
        placeLibre = refus == null;

        Placement.Poser(apercu, amenagementApercu);
        materiauxApercu.Appliquer(apercu, placeLibre ? disponibleMat : indisponibleMat);
        dalleEmprise.Couvrir(amenagementApercu.PosX, amenagementApercu.PosY, amenagementApercu.Taille, HauteurDalles, 0.4f);
        dalleEmprise.Couleur(placeLibre ? CouleurLibre : CouleurBloquee);
        MontrerLesZones(amenagementApercu);
        NoterLeBilan(amenagementApercu, origine, refus);

        if (!Input.GetMouseButtonDown(0)) return;
        if (!gameManager.PeutConstruire)
        {
            gameManager.Notifier("Le jeu est en pause : appuyez sur Lecture (ou Espace) pour déplacer un bâtiment.");
            return;
        }
        if (refus != null)
        {
            gameManager.Notifier(refus);
            return;
        }
        DeplacerVers(enDeplacement, amenagementApercu.PosX, amenagementApercu.PosY, rotation);
    }

    /// <summary>Déplace un bâtiment posé et son modèle 3D ; les personnes qu'on y voit le suivent. Vrai si c'est fait.</summary>
    public bool DeplacerVers(AmenagementPrefab lien, int x, int y, Vector3 orientation)
    {
        if (lien == null) return false;
        Amenagement a = lien.Amenagement;
        Vector3 avant = Placement.CentreEmprise(a, 0f);
        float cout = ville.CoutDeDeplacement(a);
        if (!ville.Deplacer(a, x, y, orientation)) return false;
        Placement.Poser(lien.gameObject, a);
        if (Pietons.Instance != null) Pietons.Instance.BatimentDeplace(a, Placement.CentreEmprise(a, 0f) - avant);
        gameManager.Notifier("« " + a.NomAffiche + " » déplacé pour " + Texte.Nombre(cout) + " : habitants, employés et stock ont suivi.");
        Annuler();
        selection = lien;
        if (menu != null) menu.AfficheInfoAmenagement(lien.transform);
        return true;
    }

    #endregion

    #region Tracé d'une route

    void GererTrace()
    {
        if (!traceEnCours)
        {
            // Avant le clic : une dalle montre la case visée.
            dalleEmprise.gameObject.SetActive(sourisSurCarte);
            if (sourisSurCarte)
            {
                bool libre = ville.Map.Carte[caseSouris.y, caseSouris.x] == null || ville.Map.Carte[caseSouris.y, caseSouris.x] is Route;
                dalleEmprise.Couvrir(caseSouris.x, caseSouris.y, 1, HauteurDalles, 0.6f);
                dalleEmprise.Couleur(libre ? CouleurTrace : CouleurBloquee);
            }
            if (Input.GetMouseButtonDown(0) && sourisSurCarte)
            {
                if (!gameManager.PeutConstruire)
                {
                    gameManager.Notifier("Le jeu est en pause : appuyez sur Lecture (ou Espace) pour construire.");
                    return;
                }
                traceEnCours = true;
                departTrace = caseSouris;
                dalleEmprise.gameObject.SetActive(false);
            }
        }

        if (!traceEnCours) return;

        Vector2Int arrivee = sourisSurCarte ? caseSouris : (devis != null && devis.Cases.Count > 0 ? devis.Cases[devis.Cases.Count - 1] : departTrace);
        devis = Reseau.MeilleurTrace(ville, departTrace, arrivee, nomVoie);
        AfficherTrace();

        if (Input.GetMouseButtonUp(0))
        {
            if (devis.Bloquees.Count > 0) gameManager.Notifier("Un bâtiment est sur le tracé.");
            else if (devis.Verrouille) gameManager.Notifier("« " + nomVoie + " » se débloque à " + Texte.Nombre(Catalogue.Creer(nomVoie).PopulationRequise) + " habitants.");
            else if (!devis.Finance) gameManager.Notifier("Pas assez d'argent pour ce tracé (" + Texte.Nombre(devis.Cout) + ").");
            else if (devis.Constructible)
            {
                List<Amenagement> retirees = new List<Amenagement>();
                List<Amenagement> posees = Reseau.Construire(ville, devis, retirees);
                // Les routes remplacées par une avenue perdent leur modèle.
                foreach (Amenagement ancienne in retirees)
                {
                    AmenagementPrefab lien = AmenagementPrefab.Trouver(ancienne);
                    if (lien != null) Destroy(lien.gameObject);
                }
                foreach (Amenagement route in posees)
                {
                    GameObject go = Instantiate(modeleChoisi);
                    go.GetComponent<AmenagementPrefab>().Amenagement = route;
                    Placement.Poser(go, route);
                }
                // Un tracé neuf s'annule d'un geste ; un remplacement par une avenue, non.
                if (retirees.Count == 0) Memoriser(posees);
            }
            ArreterTrace();
        }
    }

    void AfficherTrace()
    {
        while (dallesTrace.Count < devis.Cases.Count) dallesTrace.Add(Placement.CreerDalle(aides, "Trace"));
        HashSet<Vector2Int> bloquees = new HashSet<Vector2Int>(devis.Bloquees);
        HashSet<Vector2Int> nouvelles = new HashSet<Vector2Int>(devis.Nouvelles);
        nouvelles.UnionWith(devis.ARemplacer);
        for (int i = 0; i < dallesTrace.Count; i++)
        {
            DalleAuSol dalle = dallesTrace[i];
            bool visible = i < devis.Cases.Count;
            dalle.gameObject.SetActive(visible);
            if (!visible) continue;
            Vector2Int c = devis.Cases[i];
            dalle.Couvrir(c.x, c.y, 1, HauteurDalles, 0.6f);
            if (bloquees.Contains(c)) dalle.Couleur(CouleurBloquee);
            else if (!nouvelles.Contains(c)) dalle.Couleur(CouleurDejaRoute);
            else dalle.Couleur(devis.Finance ? CouleurTrace : CouleurBloquee);
        }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>Affiche un tracé de route sans la souris, pour les captures automatiques.</summary>
    public void MontrerTracePourCapture(Vector2Int depart, Vector2Int arrivee)
    {
        traceEnCours = true;
        departTrace = depart;
        devis = Reseau.Evaluer(ville, Reseau.TraceEnEquerre(depart, arrivee));
        AfficherTrace();
        enabled = false;
    }

    public void FinDuTracePourCapture()
    {
        ArreterTrace();
        enabled = true;
    }
#endif

    void ArreterTrace()
    {
        traceEnCours = false;
        devis = null;
        foreach (DalleAuSol dalle in dallesTrace) dalle.gameObject.SetActive(false);
    }

    #endregion

    #region Démolition et sélection

    /// <summary>Bâtiment sous la souris : d'abord le modèle touché par le rayon, sinon celui de la case visée.</summary>
    AmenagementPrefab BatimentSousLaSouris()
    {
        if (SourisSurInterface || Camera.main == null) return null;
        Ray rayon = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit touche;
        if (Physics.Raycast(rayon, out touche, 5000f, ~(1 << 2)))
        {
            AmenagementPrefab lien = touche.collider.GetComponentInParent<AmenagementPrefab>();
            if (lien != null && ville.Amenagements.Contains(lien.Amenagement)) return lien;
        }
        if (!sourisSurCarte) return null;
        return AmenagementPrefab.Trouver(ville.Map.Carte[caseSouris.y, caseSouris.x]);
    }

    static bool EstLaSortie(Amenagement a)
    {
        Route r = a as Route;
        return r != null && r.EstSortie;
    }

    void GererDemolition()
    {
        if (cursorDestroy != null)
        {
            Cursor.SetCursor(cursorDestroy, new Vector2(cursorDestroy.width / 2, cursorDestroy.height / 2), CursorMode.Auto);
            curseurSpecial = true;
        }

        AmenagementPrefab vise = BatimentSousLaSouris();
        if (vise != null && EstLaSortie(vise.Amenagement)) vise = null;
        if (vise != cibleDemolition)
        {
            LibererCibleDemolition();
            cibleDemolition = vise;
            if (vise != null) materiauxDemolition.Appliquer(vise.gameObject, indisponibleMat);
        }

        if (cibleDemolition == null || !Input.GetMouseButtonDown(0)) return;
        if (!gameManager.PeutConstruire)
        {
            gameManager.Notifier("Le jeu est en pause : appuyez sur Lecture (ou Espace) pour démolir.");
            return;
        }
        Amenagement a = cibleDemolition.Amenagement;
        GameObject go = cibleDemolition.gameObject;
        materiauxDemolition.Restaurer();
        cibleDemolition = null;
        Demolir(a, go);
    }

    void Demolir(Amenagement a, GameObject go)
    {
        float reprise = ville.Demolir(a);
        Destroy(go);
        if (reprise > 0f && !(a is Route)) gameManager.Notifier("« " + a.NomAffiche + " » démoli : " + Texte.Nombre(reprise) + " récupérés.");
        dernierePose.Remove(a);
    }

    #region Annulation de la dernière pose

    readonly List<Amenagement> dernierePose = new List<Amenagement>();
    int moisDeLaPose = -1;

    void Memoriser(List<Amenagement> poses)
    {
        dernierePose.Clear();
        dernierePose.AddRange(poses);
        moisDeLaPose = ville.NumeroTour;
    }

    /// <summary>Vrai tant que la dernière pose peut être annulée : jusqu'à la fin du mois où elle a été faite.</summary>
    public bool PeutAnnuler
    {
        get { return dernierePose.Count > 0 && moisDeLaPose == ville.NumeroTour; }
    }

    /// <summary>Annule la dernière pose (bâtiment ou tracé de route) et rend tout son prix.</summary>
    public void AnnulerDernierePose()
    {
        if (!PeutAnnuler)
        {
            gameManager.Notifier(dernierePose.Count > 0 ? "Trop tard pour annuler : le mois est passé. Il reste la démolition." : "Rien à annuler.");
            return;
        }
        float rendu = 0f;
        foreach (Amenagement a in dernierePose)
        {
            AmenagementPrefab lien = AmenagementPrefab.Trouver(a);
            if (!ville.AnnulerPose(a)) continue;
            rendu += a.Prix;
            if (lien != null) Destroy(lien.gameObject);
        }
        dernierePose.Clear();
        if (selection != null && !ville.Amenagements.Contains(selection.Amenagement)) Deselectionner();
        gameManager.Notifier("Pose annulée : " + Texte.Nombre(rendu) + " rendus.");
    }

    #endregion

    void LibererCibleDemolition()
    {
        materiauxDemolition.Restaurer();
        cibleDemolition = null;
    }

    void GererSelection()
    {
        if (!Input.GetMouseButtonDown(0) || SourisSurInterface) return;
        // Un passant d'abord : on clique sur une personne pour savoir qui elle est.
        Passant passant = Pietons.SousLaSouris();
        if (Pietons.Instance != null)
        {
            if (passant != null)
            {
                Deselectionner();
                Pietons.Instance.Montrer(passant.habitant);
                return;
            }
            Pietons.Instance.Cacher();
        }
        AmenagementPrefab vise = BatimentSousLaSouris();
        if (vise == null || vise.Amenagement is Route)
        {
            Deselectionner();
            return;
        }
        selection = vise;
        menu.AfficheInfoAmenagement(vise.transform);
    }

    public void Deselectionner()
    {
        selection = null;
        dalleSelection.gameObject.SetActive(false);
        if (outil == Outil.Aucun) { MontrerLesEntrees(null); CacherLesZones(); }
        if (menu != null) menu.CacherInfoAmenagement();
    }

    /// <summary>Démolit le bâtiment sélectionné (bouton de sa fiche).</summary>
    public void DemolirSelection()
    {
        if (selection == null) return;
        if (!gameManager.PeutConstruire)
        {
            gameManager.Notifier("Le jeu est en pause : appuyez sur Lecture (ou Espace) pour démolir.");
            return;
        }
        Amenagement a = selection.Amenagement;
        GameObject go = selection.gameObject;
        Deselectionner();
        Demolir(a, go);
    }

    /// <summary>Construit un devis de voies établi ailleurs (l'alerte d'embouteillage, par exemple) et pose les modèles.</summary>
    public int ConstruireVoies(DevisRoute devisVoies, GameObject modeleRoute)
    {
        if (devisVoies == null || !devisVoies.Constructible || modeleRoute == null) return 0;
        List<Amenagement> retirees = new List<Amenagement>();
        List<Amenagement> posees = Reseau.Construire(ville, devisVoies, retirees);
        foreach (Amenagement ancienne in retirees)
        {
            AmenagementPrefab lien = AmenagementPrefab.Trouver(ancienne);
            if (lien != null) Destroy(lien.gameObject);
        }
        foreach (Amenagement route in posees)
        {
            GameObject go = Instantiate(modeleRoute);
            go.GetComponent<AmenagementPrefab>().Amenagement = route;
            Placement.Poser(go, route);
        }
        // Une route vient de passer : les bâtiments qui lui tournaient le dos se tournent vers elle.
        List<Amenagement> tournes = posees.Count > 0 ? ville.TournerVersLaRoute() : new List<Amenagement>();
        foreach (Amenagement a in tournes)
        {
            AmenagementPrefab lien = AmenagementPrefab.Trouver(a);
            if (lien != null) Placement.Poser(lien.gameObject, a);
        }
        if (tournes.Count > 0) gameManager.Notifier(tournes.Count > 1 ? tournes.Count + " bâtiments se sont tournés vers la nouvelle route." : "« " + tournes[0].NomAffiche + " » s'est tourné vers la nouvelle route.");
        return posees.Count;
    }

    /// <summary>Améliore sur place le bâtiment sélectionné (bouton de sa fiche).</summary>
    public void AmeliorerSelection()
    {
        if (selection == null) return;
        if (!gameManager.PeutConstruire)
        {
            gameManager.Notifier("Le jeu est en pause : appuyez sur Lecture (ou Espace) pour améliorer.");
            return;
        }
        string refus = ville.RaisonDuRefusDAmelioration(selection.Amenagement);
        if (refus != null) { gameManager.Notifier(refus); return; }
        AmenagementPrefab nouveau = AmeliorerBatiment(selection);
        if (nouveau == null) return;
        selection = nouveau;
        menu.AfficheInfoAmenagement(nouveau.transform);
    }

    /// <summary>Remplace un bâtiment par sa version supérieure, modèle 3D compris. Renvoie le nouveau, ou null.</summary>
    AmenagementPrefab AmeliorerBatiment(AmenagementPrefab lien)
    {
        Amenagement nouveau = ville.Ameliorer(lien.Amenagement);
        if (nouveau == null) return null;
        GameObject prefab = FindObjectOfType<BuildingInventory>().GetPrefebBuilding(nouveau.Nom);
        if (prefab == null) return null;
        GameObject go = Instantiate(prefab);
        go.GetComponent<AmenagementPrefab>().Amenagement = nouveau;
        go.name = nouveau.Nom;
        Placement.Poser(go, nouveau);
        Habillage.Installer(go, nouveau);
        if (amenagementSpawner != null) amenagementSpawner.GetComponent<AmenagementSpawner>().Spawn(go.transform);
        Destroy(lien.gameObject);
        return go.GetComponent<AmenagementPrefab>();
    }

    #region Outil d'amélioration

    readonly List<DalleAuSol> dallesAmeliorables = new List<DalleAuSol>();
    readonly HashSet<Amenagement> dejaAmeliores = new HashSet<Amenagement>();
    float prochainReperage;
    static readonly Color CouleurAmeliorable = new Color(1f, 0.92f, 0.25f, 0.85f);   // surligneur jaune
    static readonly Color CouleurAmeliorablePlusTard = new Color(0.92f, 0.92f, 0.92f, 0.55f);

    /// <summary>Ce que ferait un clic à l'endroit visé avec l'outil d'amélioration (pour l'étiquette de la souris), ou null.</summary>
    public string InfoAmelioration { get; private set; }

    /// <summary>Prend ou repose l'outil d'amélioration : un clic améliore, un glissé améliore tout ce qu'il survole.</summary>
    public void ToggleUpgradeMode()
    {
        bool actif = outil == Outil.Amelioration;
        Annuler();
        if (actif) return;
        outil = Outil.Amelioration;
        Deselectionner();
        prochainReperage = 0f;
    }

    void GererAmelioration()
    {
        if (Time.unscaledTime >= prochainReperage)
        {
            prochainReperage = Time.unscaledTime + 0.4f;
            MontrerLesAmeliorables();
        }
        // Un bâtiment tout juste amélioré ne l'est pas une seconde fois pendant le même glissé.
        if (!Input.GetMouseButton(0)) dejaAmeliores.Clear();

        InfoAmelioration = null;
        AmenagementPrefab vise = BatimentSousLaSouris();
        if (vise == null) return;
        Amenagement a = vise.Amenagement;
        bool clic = Input.GetMouseButton(0) && !dejaAmeliores.Contains(a);

        // Une route ordinaire devient une avenue.
        Route route = a as Route;
        if (route != null)
        {
            if (route.EstSortie || route.Nom != "Route") return;
            DevisRoute devisCase = Reseau.Evaluer(ville, new List<Vector2Int> { new Vector2Int(route.PosX, route.PosY) }, "Avenue");
            InfoAmelioration = devisCase.Verrouille ? "Avenue : pas encore débloquée"
                : !devisCase.Finance ? "Avenue : " + Texte.Nombre(devisCase.Cout) + ", trop cher"
                : "Avenue  ·  " + Texte.Nombre(devisCase.Cout);
            if (clic && devisCase.Constructible && PeutAgir())
            {
                BuildingInventory inventaire = FindObjectOfType<BuildingInventory>();
                ConstruireVoies(devisCase, inventaire != null ? inventaire.route : null);
                prochainReperage = 0f;
            }
            return;
        }

        Amenagement suivant = ville.AmeliorationPossible(a);
        if (suivant == null) return;
        string refus = ville.RaisonDuRefusDAmelioration(a);
        InfoAmelioration = refus ?? suivant.NomAffiche + "  ·  " + Texte.Nombre(ville.CoutAmelioration(a));
        if (clic && refus == null && PeutAgir())
        {
            AmenagementPrefab nouveau = AmeliorerBatiment(vise);
            if (nouveau != null) dejaAmeliores.Add(nouveau.Amenagement);
            prochainReperage = 0f;
        }
    }

    bool PeutAgir()
    {
        if (gameManager.PeutConstruire) return true;
        if (Input.GetMouseButtonDown(0)) gameManager.Notifier("Le jeu est en pause : appuyez sur Lecture (ou Espace) pour améliorer.");
        return false;
    }

    /// <summary>Halo vert sous les bâtiments améliorables tout de suite, gris sous ceux qui le seront plus tard (argent ou palier).</summary>
    void MontrerLesAmeliorables()
    {
        int n = 0;
        foreach (Amenagement a in ville.Amenagements)
        {
            if (a is Route || ville.AmeliorationPossible(a) == null) continue;
            if (n >= dallesAmeliorables.Count) dallesAmeliorables.Add(Placement.CreerDalle(aides, "Ameliorable"));
            DalleAuSol dalle = dallesAmeliorables[n++];
            dalle.gameObject.SetActive(true);
            dalle.Couvrir(a.PosX, a.PosY, a.Taille, 0.34f, -2.6f);
            dalle.Couleur(ville.RaisonDuRefusDAmelioration(a) == null ? CouleurAmeliorable : CouleurAmeliorablePlusTard);
        }
        for (int i = n; i < dallesAmeliorables.Count; i++) dallesAmeliorables[i].gameObject.SetActive(false);
    }

    void CacherLesAmeliorables()
    {
        foreach (DalleAuSol dalle in dallesAmeliorables) dalle.gameObject.SetActive(false);
    }

    #endregion

    /// <summary>
    /// Montre au sol les zones d'effet : celle du bâtiment tenu en main (rouge s'il gêne, verte s'il valorise)
    /// et, quand on tient un logement, celles des bâtiments proches qui agiront sur lui.
    /// </summary>
    void MontrerLesZones(Amenagement enMain)
    {
        int n = 0;
        ZoneDe(enMain, ref n);
        if (enMain is Logement)
        {
            foreach (Amenagement b in ville.Amenagements)
            {
                if (b is Route || b is Logement || !b.EstConnecte) continue;
                if (Ville.Distance(enMain.PosX, enMain.PosY, enMain.Taille, b) > 16) continue;
                ZoneDe(b, ref n);
            }
            AgrementVise = ville.AgrementEn(enMain.PosX, enMain.PosY, enMain.Taille);
        }
        else if (Ville.RayonDeNuisance(enMain) > 0 || Ville.RayonDAgrement(enMain) > 0)
        {
            // Les logements que ce bâtiment gênerait (rouge) ou valoriserait (vert) s'il était posé ici.
            foreach (Amenagement b in ville.Amenagements)
            {
                if (!(b is Logement)) continue;
                float effet = Ville.EffetSurVoisin(enMain, b.PosX, b.PosY, b.Taille);
                if (Mathf.Abs(effet) < 1f) continue;
                if (n >= dallesZones.Count) dallesZones.Add(Placement.CreerDalle(aides, "Zone"));
                DalleAuSol dalle = dallesZones[n++];
                dalle.gameObject.SetActive(true);
                dalle.Couvrir(b.PosX, b.PosY, b.Taille, 0.34f, -1.2f);
                dalle.Couleur(effet < 0f ? new Color(0.92f, 0.20f, 0.15f, 0.55f) : new Color(0.25f, 0.75f, 0.35f, 0.55f));
            }
        }
        for (int i = n; i < dallesZones.Count; i++) dallesZones[i].gameObject.SetActive(false);
    }

    void ZoneDe(Amenagement b, ref int n)
    {
        int nuisance = Ville.RayonDeNuisance(b);
        if (nuisance > 0) Zone(b, nuisance, CouleurNuisance, ref n);
        int agrement = Ville.RayonDAgrement(b);
        if (agrement > 0) Zone(b, agrement, CouleurAgrement, ref n);
    }

    void Zone(Amenagement b, int rayon, Color couleur, ref int n)
    {
        if (n >= dallesZones.Count) dallesZones.Add(Placement.CreerDalle(aides, "Zone"));
        DalleAuSol dalle = dallesZones[n++];
        dalle.gameObject.SetActive(true);
        dalle.Couvrir(b.PosX - rayon, b.PosY - rayon, b.Taille + 2 * rayon, 0.24f, 0f);
        dalle.Couleur(couleur);
    }

    void CacherLesZones()
    {
        foreach (DalleAuSol dalle in dallesZones) dalle.gameObject.SetActive(false);
    }

    void SuivreSelection()
    {
        if (selection == null)
        {
            if (dalleSelection.gameObject.activeSelf) Deselectionner();
            return;
        }
        Amenagement a = selection.Amenagement;
        dalleSelection.gameObject.SetActive(true);
        dalleSelection.Couvrir(a.PosX, a.PosY, a.Taille, HauteurDalles, 0.2f);
        // Un bâtiment sélectionné montre ses entrées, et la touche de rotation le fait pivoter sur place.
        if (outil == Outil.Aucun)
        {
            if (Input.GetKeyDown(settings.shortcutKeyRotate)) TournerSelection();
            MontrerLesEntrees(a);
            // Son rayon d'effet au sol, et les logements qu'il gêne (rouge) ou valorise (vert).
            MontrerLesZones(a);
        }
    }

    /// <summary>Fait pivoter d'un quart de tour le bâtiment sélectionné : ses entrées changent de côté.</summary>
    public void TournerSelection()
    {
        if (selection == null) return;
        if (!gameManager.PeutConstruire)
        {
            gameManager.Notifier("Le jeu est en pause : appuyez sur Lecture (ou Espace) pour tourner un bâtiment.");
            return;
        }
        Amenagement a = selection.Amenagement;
        ville.Tourner(a);
        Placement.Poser(selection.gameObject, a);
        if (!a.EstConnecte) gameManager.Notifier("« " + a.NomAffiche + " » n'est plus relié : son entrée ne donne plus sur une route.");
    }

    #endregion

    #region Clavier

    void Raccourcis()
    {
        if (MenuPauseOuvert) return;
        if (Input.GetKeyDown(settings.shortcutKeyDelete)) ToggleDestroyMode();
        GererPipette();
        if (Input.GetKeyDown(Touches.PourLettre('Z')) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))) AnnulerDernierePose();
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) gameManager.Vitesse = 1f;
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) gameManager.Vitesse = 2f;
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) gameManager.Vitesse = 3f;
        if (Input.GetKeyDown(KeyCode.Space))
        {
            gameManager.BasculerLaPause();
        }
    }

    void GererAnnulation()
    {
        // Clic droit bref : repose l'outil. Maintenu, il sert à orienter la caméra.
        if (Input.GetMouseButtonDown(1)) clicDroitDepuis = Time.unscaledTime;
        if (Input.GetMouseButtonUp(1) && Time.unscaledTime - clicDroitDepuis < 0.25f && outil != Outil.Aucun)
        {
            if (traceEnCours) ArreterTrace(); else Annuler();
        }

        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (traceEnCours) ArreterTrace();
        else if (outil != Outil.Aucun) Annuler();
        else if (InterfaceJeu.Instance != null && InterfaceJeu.Instance.FermerPanneaux()) { }
        else if (selection != null) Deselectionner();
        else if (boxPause != null)
        {
            if (boxPause.activeInHierarchy)
            {
                boxPause.GetComponent<PauseBox>().Close();
                boxPause.SetActive(false);
            }
            else boxPause.SetActive(true);
        }
    }

    float clicDroitDepuis;

    #endregion

    #region Caméra

    void Camera3D()
    {
        if (MenuPauseOuvert) return;
        Vector3 avant = transform.forward; avant.y = 0f; avant.Normalize();
        Vector3 droite = transform.right; droite.y = 0f; droite.Normalize();

        // Clavier : déplacement dans le sens du regard, plus rapide quand on est haut.
        float vitesse = settings.moveSensibility * Mathf.Max(40f, transform.position.y * 1.4f) * Time.unscaledDeltaTime;
        Vector3 deplacement = Vector3.zero;
        if (Input.GetKey(settings.shortcutKeyForward) || Input.GetKey(KeyCode.UpArrow)) deplacement += avant;
        if (Input.GetKey(settings.shortcutKeyBackward) || Input.GetKey(KeyCode.DownArrow)) deplacement -= avant;
        if (Input.GetKey(settings.shortcutKeyRight) || Input.GetKey(KeyCode.RightArrow)) deplacement += droite;
        if (Input.GetKey(settings.shortcutKeyLeft) || Input.GetKey(KeyCode.LeftArrow)) deplacement -= droite;
        transform.position += deplacement * vitesse;

        // Molette enfoncée : glisser la carte.
        if (Input.GetMouseButtonDown(2)) origineGlisser = Input.mousePosition;
        if (Input.GetMouseButton(2))
        {
            Vector3 ecart = origineGlisser - Input.mousePosition;
            float echelle = transform.position.y / 500f;
            transform.position += (droite * ecart.x + avant * ecart.y) * echelle;
            origineGlisser = Input.mousePosition;
            if (cursorDeplacementCamera != null) { Cursor.SetCursor(cursorDeplacementCamera, Vector2.zero, CursorMode.Auto); curseurSpecial = true; }
        }

        // Clic droit maintenu : orienter.
        if (Input.GetMouseButtonDown(1)) origineGlisser = Input.mousePosition;
        if (Input.GetMouseButton(1))
        {
            Vector3 ecart = Input.mousePosition - origineGlisser;
            Vector3 angles = transform.eulerAngles;
            angles.y += ecart.x * settings.orientationSensibility / 5f;
            angles.x = Mathf.Clamp(angles.x - ecart.y * settings.orientationSensibility / 5f, 15f, 85f);
            angles.z = 0f;
            transform.eulerAngles = angles;
            origineGlisser = Input.mousePosition;
            if (ecart.sqrMagnitude > 0f && cursorOrientationCamera != null) { Cursor.SetCursor(cursorOrientationCamera, Vector2.zero, CursorMode.Auto); curseurSpecial = true; }
        }

        // Molette : zoom, sauf au-dessus de l'interface où elle fait défiler les listes.
        float molette = Input.GetAxis("Mouse ScrollWheel");
        if (molette != 0f && !SourisSurInterface)
        {
            Vector3 cible = transform.position + transform.forward * (molette * (transform.position.y / 5f) * Zoomsensitivity);
            if (cible.y >= AltitudeMin && cible.y <= AltitudeMax) transform.position = cible;
        }

        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, -100f, TailleCarte + 100f);
        p.z = Mathf.Clamp(p.z, -100f, TailleCarte + 100f);
        p.y = Mathf.Clamp(p.y, AltitudeMin, AltitudeMax);
        transform.position = p;
    }

    #endregion
}
