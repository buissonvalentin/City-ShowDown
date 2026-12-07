using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// La circulation de la ville. Chaque véhicule a une raison de rouler :
/// - les habitants qui travaillent trop loin pour y aller à pied prennent leur voiture le matin et la reprennent
///   le soir (voir <see cref="Pietons"/>) : on les voit partir de chez eux et se garer devant leur travail ;
/// - les commerces, les usines et les fermes tiennent un stock : quand il baisse, un camion entre en ville, roule
///   jusqu'à leur porte, décharge ou charge, et repart. C'est son arrivée qui remplit le stock : un camion pris
///   dans un bouchon, et le bâtiment finit à l'arrêt ;
/// - clients, visiteurs et techniciens vont et viennent entre la sortie et les activités, à proportion du trafic
///   que la simulation leur compte (taxis pour le tourisme, utilitaires pour les centrales) ; moins la nuit ;
/// - les cars du dépôt (« Parking ») font une tournée d'arrêts devant les grands logements, ceux de la gare
///   routière relient la ville à l'extérieur ;
/// - quand un incendie éclate, un camion de pompiers part de la caserne (ou arrive de l'extérieur s'il n'y en a pas).
/// Tous suivent les cases de route en roulant à droite, gardent leurs distances, cèdent le passage à qui est déjà
/// engagé dans un carrefour et, sinon, à qui s'y présente le premier, freinent pour un piéton qui traverse, et
/// ralentissent dans les rues saturées. L'itinéraire est choisi au départ et ne change plus. Le nombre de véhicules
/// est plafonné : un habitant qui ne trouve pas de place attend chez lui qu'il s'en libère une. Un véhicule
/// immobilisé trop longtemps est retiré de la chaussée (son conducteur arrive quand même) pour ne pas paralyser
/// la ville. Les trajets sont calculés sur la grille de la simulation.
/// </summary>
public class Circulation : MonoBehaviour
{
    const int MaxFlux = 50;            // véhicules des activités, au plus
    const int MaxTrajets = 65;         // voitures d'habitants, au plus
    const float FluxParTrafic = 0.15f; // véhicules visibles par unité de trafic de la simulation
    // Une rue : une file par sens au milieu, une file de stationnement de chaque côté (même chaussée qu'une avenue).
    // La file de roulage fait 2,35 de large, la file de stationnement autant : on roule sans frôler les voitures garées.
    const float DecalageVoie = 1.2f;
    const float FileDeStationnement = 3.55f;
    /// <summary>Distance à laquelle une voiture s'arrête avant sa place, pour s'y glisser en biais.</summary>
    const float AvantLaPlace = 3.2f;
    const int MaxGarees = 180;         // voitures garées à la fois, au plus
    const float StockDUrgence = 12f;    // mois de stock sous lesquels un commerce se fait livrer sans attendre le soir
    /// <summary>Bâtiments que plus aucun camion ne peut atteindre à cause des tronçons interdits aux camions.</summary>
    public readonly HashSet<Amenagement> Barres = new HashSet<Amenagement>();
    // Sur une avenue (même case, chaussée élargie sur les trottoirs) : deux files par sens.
    const float FileDeGauche = 1.2f, FileDeDroite = 3.55f;
    const float HauteurRoute = 0.22f;
    // Les modèles font 3,06 de large à leur taille d'origine : réduits, ils tiennent dans une file de 2,35.
    const float EchelleVehicule = 0.66f;
    // En accéléré, le mouvement est découpé en pas d'au plus 0,05 s : on freine avant de toucher, pas après.
    const float PasDeConduite = 0.05f;
    const float DeblocageApres = 5f;   // secondes à l'arrêt dans un nœud avant que le plus engagé force le passage
    const float DepannageApres = 60f;  // dernier recours : secondes à l'arrêt avant d'être retiré de la chaussée (compté comme anomalie)

    public enum Usage { Habitant, Livraison, Visiteur, Car, Pompiers }
    /// <summary>Ce qu'il advient d'une demande de départ en voiture.</summary>
    public enum Depart { Parti, Plein, Impossible }

    class Voiture
    {
        public Transform t;
        public List<Vector3> points;
        public List<Vector2Int> cases;
        public int prochain;
        public float vitesse, vitesseActuelle, age, disparition;
        public bool arrivee;
        public Usage usage;
        public System.Action aLArrivee;
        public Vector2Int ici, vers;          // case où il se trouve, case qu'il vise
        public float attente;                 // secondes passées à céder le passage
        public float force;                   // secondes pendant lesquelles il ne cède plus (il a assez attendu)
        public HashSet<int> arrets;           // rangs des points où un car s'arrête
        public float pause;                   // secondes d'arrêt restantes (car à un arrêt, pompiers sur place)
        public float arret;                   // secondes passées à l'arrêt, hors arrêts voulus
        public Voiture bloquePar;             // véhicule qui le tient à l'arrêt (devant lui, ou à qui il cède)
        public Voiture ignore;                // véhicule qu'il ne regarde plus pendant qu'il force le passage
        public float passe;                   // secondes pendant lesquelles il force le passage pour défaire un nœud
        public Amenagement client;            // bâtiment que ce camion vient livrer ou vider
        public bool aGauche;                  // sa file sur les avenues, choisie au départ une fois pour toutes
        public int rangDuClient;              // rang du point où il s'arrête devant lui
        public Vector3 dernierePosition;
        public bool signalee;
        public string genre;                  // voiture, taxi, utilitaire... : le même modèle repart de sa place
        public object proprietaire;           // l'habitant à qui elle appartient
        public Garee place;                   // la place où elle se range en arrivant (null : pas de place, elle s'efface)
        public bool cherche;                  // elle a déjà cherché sa place pour ce trajet
        public float demi = 2.1f, large = 1f; // demi-longueur et demi-largeur du modèle
        public int decalage;                  // rang du point de passage moins rang de la case (1 quand elle sort d'une place)
        public Vector2Int fin;                // la case de rue où va son conducteur
        public CarDuDepot car;                // le car garé au dépôt qui fait cette tournée (null : véhicule ordinaire)
        public int retour = int.MaxValue;     // rang du premier point de son retour dans le dépôt
        public Depot depot;                   // le dépôt d'où il vient
        public float auPortail;               // secondes passées au portail à attendre que la rue se libère
        public float enArriere, enTravers, manoeuvre;   // contrôles : secondes à reculer, à glisser de côté, à manœuvrer au dépôt
        public float controleDAffichage = 0.6f;         // âge auquel on vérifie de nouveau qu'il est bien affiché
        public int imagesEnArriere, imagesEnTravers;    // … et nombre d'images de suite (en jeu très accéléré, deux images font déjà plus d'une seconde)
        public float pivotRetenu;                       // secondes passées à attendre qu'un piéton sorte du cercle de son demi-tour
        public bool demiTour;                           // pivote sur place avant de repartir dans l'autre sens
        public bool controlee;                // sa position a déjà été relevée par les contrôles
        public Vector3 dernierCap;            // son cap au dernier contrôle
        public bool engage;                   // il a quitté le dépôt (ou le parking d'un bâtiment) et roule dans la rue
        public Amenagement destination;       // le bâtiment où va son conducteur
        public Parc sortDuParc;               // le parking de bâtiment qu'il est en train de quitter
        public float attenteAuParc, dansLeParc;   // secondes à attendre de pouvoir entrer au parking, puis à y manœuvrer
        public bool rentre;                   // il est revenu à sa place au dépôt
    }

    /// <summary>Un car garé dans le modèle d'un dépôt : c'est lui qui part en tournée, et lui qui revient s'y ranger.</summary>
    class CarDuDepot
    {
        public Transform t, depot;
        public Vector3 position, echelle;     // sa place, dans le repère du dépôt
        public Quaternion rotation;
        public bool sorti, signale;
        public int couche;
    }

    /// <summary>Le bras d'une barrière de dépôt : il se lève quand un car passe.</summary>
    class Barriere
    {
        public Transform bras;
        public Vector3 position, charniere, axe;   // dans le repère du dépôt
        public Vector3 passage;                    // le milieu de la voie qu'il barre, au sol
        public Quaternion rotation;
        public float angle;
        public bool signalee;
    }

    class Depot
    {
        public Transform modele;
        public readonly List<CarDuDepot> cars = new List<CarDuDepot>();
        public readonly List<Barriere> barrieres = new List<Barriere>();
        public Vector3 sortie, entree, dehors;     // les deux portails et le côté de la rue, dans le repère du dépôt
        public bool aDesPortails;
    }

    readonly Dictionary<Amenagement, Depot> depots = new Dictionary<Amenagement, Depot>();

    /// <summary>Cars partis de leur place au dépôt, et cars revenus s'y ranger, depuis le début de la partie.</summary>
    public int CarsSortisDuDepot { get; private set; }
    public int CarsRentresAuDepot { get; private set; }
    /// <summary>Cars garés dans les dépôts en ce moment, et cars de dépôt en tournée.</summary>
    public int CarsAuDepot { get { int n = 0; foreach (Depot d in depots.Values) foreach (CarDuDepot c in d.cars) if (!c.sorti && c.t != null) n++; return n; } }
    public int CarsEnTournee { get { int n = 0; foreach (Depot d in depots.Values) foreach (CarDuDepot c in d.cars) if (c.sorti) n++; return n; } }
    /// <summary>Angle du bras de barrière le plus levé (0 : toutes baissées), pour les contrôles automatiques.</summary>
    public float BarriereLaPlusLevee { get { float a = 0f; foreach (Depot d in depots.Values) foreach (Barriere b in d.barrieres) a = Mathf.Max(a, b.angle); return a; } }

    /// <summary>Pour les rapports automatiques : ce qui fait qu'un car part, ou ne part pas, de son dépôt.</summary>
    public string EtatDesCars(Ville ville)
    {
        int voulus = 0, compagnies = 0, gares = 0;
        Amenagement depot = null;
        foreach (Amenagement a in ville.Amenagements)
        {
            if (!a.EstConnecte) continue;
            CompagnieTransport t = a as CompagnieTransport;
            if (t != null)
            {
                compagnies++;
                if (t.NombreTransport > 0) { depot = a; voulus += Mathf.Clamp(Mathf.CeilToInt(t.NombreTransport / 12f), 1, 3); }
            }
            if (a is GareRoutiere) { gares++; voulus += 1; }
        }
        string s = Nombre(Usage.Car) + " cars en route pour " + voulus + " voulus (" + compagnies + " compagnies reliées, " + gares
            + " gares routières), " + arretsDeCar.Count + " arrêts";
        if (depot == null) return s + ", aucun dépôt en service";
        s += ", dépôt en service : « " + depot.Nom + " » en " + depot.PosX + "," + depot.PosY;
        Depot d = DepotDe(depot);
        if (d == null) return s + ", sans modèle";
        Vector2Int devantLaSortie = Placement.Case(PointDuDepot(d, d.sortie + d.dehors * 6f));
        Vector2Int devantLEntree = Placement.Case(PointDuDepot(d, d.entree + d.dehors * 6f));
        int presents = 0;
        foreach (CarDuDepot c in d.cars) if (!c.sorti && c.t != null) presents++;
        return s + ", portails : " + (d.aDesPortails ? "oui" : "non") + ", " + presents + " cars garés sur " + d.cars.Count
            + ", rue devant la sortie : " + (Reseau.EstRoute(ville.Map, devantLaSortie.x, devantLaSortie.y) ? "oui" : "non")
            + ", devant l'entrée : " + (Reseau.EstRoute(ville.Map, devantLEntree.x, devantLEntree.y) ? "oui" : "non");
    }

    /// <summary>
    /// Les cars garés dans le modèle d'un dépôt, ses deux portails et ses barrières. La première fois, les cars
    /// sont mis au gabarit de ceux qui roulent et tournés le nez vers l'allée : ils n'ont plus qu'à avancer.
    /// </summary>
    Depot DepotDe(Amenagement a)
    {
        Depot d;
        if (depots.TryGetValue(a, out d) && d.modele != null) return d;
        depots.Remove(a);
        AmenagementPrefab lien = AmenagementPrefab.Trouver(a);
        // Tant que le bâtiment sort de terre il n'a pas sa taille : on attend la fin du chantier.
        if (lien == null || AmenagementSpawner.EnChantier(lien.transform)) return null;
        d = new Depot { modele = lien.transform };
        float parent = Mathf.Max(0.001f, d.modele.lossyScale.x);
        List<Transform> socles = new List<Transform>(), gares = new List<Transform>();
        foreach (Transform enfant in d.modele)
        {
            if (enfant.name.StartsWith("Base")) socles.Add(enfant);
            else if (enfant.name.Contains("Vehicle_Land_Static_Bus")) gares.Add(enfant);
            else if (enfant.name == "Barrier")
            {
                // Le bras pivote autour de son origine ; son milieu dit de quel côté il barre le passage.
                Renderer r = enfant.GetComponentInChildren<Renderer>();
                if (r == null) continue;
                Vector3 charniere = enfant.localPosition;
                Vector3 leLong = d.modele.InverseTransformPoint(r.bounds.center) - charniere;
                leLong.y = 0f;
                if (leLong.magnitude < 0.8f) continue;
                Vector3 passage = charniere + leLong;
                passage.y = 0f;
                d.barrieres.Add(new Barriere { bras = enfant, position = enfant.localPosition, rotation = enfant.localRotation, charniere = charniere,
                    axe = Vector3.Cross(leLong.normalized, Vector3.up), passage = passage });
                // Le bras se lève : il ne doit pas être fondu avec les pièces fixes du dépôt.
                PiecesGroupees.Reserver(enfant);
            }
        }
        // Les deux voies du portail : sous chaque bras de barrière ; à défaut, entre les deux poteaux.
        Vector3 p0 = Vector3.zero, p1 = Vector3.zero;
        bool deuxVoies = false;
        if (d.barrieres.Count >= 2)
        {
            p0 = d.barrieres[0].passage;
            p1 = d.barrieres[1].passage;
            deuxVoies = true;
        }
        else if (socles.Count >= 2)
        {
            Vector3 b0 = socles[0].localPosition, b1 = socles[1].localPosition;
            b0.y = 0f; b1.y = 0f;
            p0 = Vector3.Lerp(b0, b1, 0.25f);
            p1 = Vector3.Lerp(b0, b1, 0.75f);
            deuxVoies = true;
        }
        Vector3 milieu = (p0 + p1) / 2f;
        if (deuxVoies && milieu.sqrMagnitude > 1f && (p0 - p1).sqrMagnitude > 4f)
        {
            d.dehors = Mathf.Abs(milieu.x) >= Mathf.Abs(milieu.z) ? new Vector3(Mathf.Sign(milieu.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(milieu.z));
            // On roule à droite : en regardant dehors, la voie de sortie est celle de droite.
            Vector3 droite = Vector3.Cross(Vector3.up, d.dehors);
            d.sortie = Vector3.Dot(p0 - milieu, droite) > 0f ? p0 : p1;
            d.entree = d.sortie == p0 ? p1 : p0;
            d.aDesPortails = true;
            // Les cars garés : au gabarit de ceux qui roulent, le nez vers l'allée centrale.
            foreach (Transform car in gares)
            {
                // Le car partira en tournée : il ne doit pas être fondu avec les pièces fixes du dépôt.
                PiecesGroupees.Reserver(car);
                car.localScale = Vector3.one * (EchelleVehicule / parent);
                Vector3 p = car.localPosition;
                Vector3 depuisLAllee = p - d.dehors * Vector3.Dot(p, d.dehors);
                Vector3 nez = car.localRotation * Vector3.forward;
                if (Vector3.Dot(nez, depuisLAllee) > 0f) car.localRotation = Quaternion.Euler(0f, 180f, 0f) * car.localRotation;
                d.cars.Add(new CarDuDepot { t = car, depot = d.modele, position = p, rotation = car.localRotation, echelle = car.localScale, couche = car.gameObject.layer });
            }
        }
        depots[a] = d;
        return d;
    }

    static Vector3 PointDuDepot(Depot d, Vector3 local)
    {
        Vector3 p = d.modele.TransformPoint(local);
        p.y = HauteurRoute;
        return p;
    }

    /// <summary>Le car retrouve sa place au dépôt (ou disparaît avec lui si le dépôt a été démoli pendant sa tournée).</summary>
    void RentrerAuDepot(Voiture v)
    {
        CarDuDepot c = v.car;
        c.sorti = false;
        if (c.t == null) return;
        if (c.depot == null) { Destroy(c.t.gameObject); return; }
        c.t.SetParent(c.depot, false);
        c.t.localPosition = c.position;
        c.t.localRotation = c.rotation;
        c.t.localScale = c.echelle;
        foreach (Collider col in c.t.GetComponentsInChildren<Collider>(true)) col.enabled = true;
        foreach (Transform t in c.t.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = c.couche;
        if (v.rentre) CarsRentresAuDepot++;
    }

    /// <summary>Vrai si aucun véhicule ne roule près de ce point de la rue.</summary>
    bool RueLibre(Voiture v, Vector3 point)
    {
        foreach (Voiture autre in voitures)
        {
            if (autre == v || autre.t == null || (autre.arrivee && autre.disparition <= 0f)) continue;
            if ((autre.t.position - point).sqrMagnitude < 12f * 12f) return false;
        }
        return true;
    }

    void AnimerLesBarrieres(float dt)
    {
        foreach (Depot d in depots.Values)
        {
            if (d.modele == null) continue;
            foreach (Barriere b in d.barrieres)
            {
                if (b.bras == null) continue;
                Vector3 charniere = d.modele.TransformPoint(b.charniere);
                bool passage = false;
                foreach (CarDuDepot c in d.cars)
                    if (c.sorti && c.t != null && (c.t.position - charniere).sqrMagnitude < 10f * 10f) { passage = true; break; }
                float cible = passage ? 78f : 0f;
                if (Mathf.Approximately(b.angle, cible)) continue;
                b.angle = Mathf.MoveTowards(b.angle, cible, 140f * dt);
                b.bras.localPosition = b.position;
                b.bras.localRotation = b.rotation;
                if (b.angle > 0.01f) b.bras.RotateAround(charniere, d.modele.TransformDirection(b.axe), b.angle);
            }
        }
    }

    /// <summary>Les barrières du parking d'un bâtiment se lèvent devant la voiture qui entre ou qui sort.</summary>
    void AnimerLesBarrieresDesParcs(float dt)
    {
        foreach (Parc p in parcs.Values)
        {
            if (p.modele == null || p.barrieres.Count == 0) continue;
            foreach (Barriere b in p.barrieres)
            {
                if (b.bras == null) continue;
                Vector3 charniere = p.modele.TransformPoint(b.charniere);
                bool passage = false;
                foreach (Voiture v in voitures)
                {
                    bool concerne = (v.sortDuParc == p && v.prochain <= v.decalage) || (v.arrivee && v.place != null && v.place.parc == p);
                    if (concerne && v.t != null && (v.t.position - charniere).sqrMagnitude < 11f * 11f) { passage = true; break; }
                }
                float cible = passage ? 78f : 0f;
                if (Mathf.Approximately(b.angle, cible)) continue;
                b.angle = Mathf.MoveTowards(b.angle, cible, 140f * dt);
                b.bras.localPosition = b.position;
                b.bras.localRotation = b.rotation;
                if (b.angle > 0.01f) b.bras.RotateAround(charniere, p.modele.TransformDirection(b.axe), b.angle);
            }
        }
    }

    /// <summary>Une voiture garée le long d'une rue : elle y reste jusqu'à ce que son conducteur la reprenne.</summary>
    class Garee
    {
        public Transform t;
        public object proprietaire;
        public string genre;
        public long cle;
        public Vector3 position;
        public Quaternion orientation;
        public Vector2Int porte;      // case de rue devant le bâtiment où son conducteur est entré
        public bool visiteur;
        public float depart;          // pour un visiteur : l'heure de repartir
        public float depuis;
        public float demi = 2.1f, large = 1f;
        public Parc parc;             // garée dans le parking d'un bâtiment (null : le long de la rue)
        public int rang;              // … à cette place
        public List<Vector3> acces;   // … par ce chemin, depuis le portail
        public int etape;
    }

    readonly List<Garee> garees = new List<Garee>();
    readonly HashSet<long> placesPrises = new HashSet<long>();

    /// <summary>Voitures garées le long des rues en ce moment.</summary>
    public int NombreDeGarees { get { return garees.Count; } }

    /// <summary>Position d'une voiture garée, pour aller la regarder (captures).</summary>
    public bool UneGaree(out Vector3 position)
    {
        position = Vector3.zero;
        if (garees.Count == 0) return false;
        position = garees[garees.Count / 2].position;
        return true;
    }

    class Activite
    {
        public Amenagement lieu;
        public Vector2Int porte;
        public float trafic;
    }

    public static Circulation Instance { get; private set; }

    readonly List<Voiture> voitures = new List<Voiture>();
    readonly Dictionary<string, List<GameObject>> modeles = new Dictionary<string, List<GameObject>>();
    readonly List<Activite> activites = new List<Activite>();
    readonly List<Vector2Int> arretsDeCar = new List<Vector2Int>();
    /// <summary>Bâtiments vers lesquels un camion est déjà en route.</summary>
    readonly HashSet<Amenagement> servis = new HashSet<Amenagement>();
    const int MaxCamions = 60;
    float traficTotal;
    Transform reserve, racine;
    int dernierNombreAmenagements = -1;
    float prochaineApparition, prochainRecensement, prochainCar;
    TypeEvenement evenement = TypeEvenement.Aucun;

    public int NombreDeVoitures { get { return voitures.Count; } }

    public int Nombre(Usage usage)
    {
        int n = 0;
        foreach (Voiture v in voitures) if (v.usage == usage) n++;
        return n;
    }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        racine = new GameObject("Voitures").transform;
        racine.SetParent(transform.parent, false);

        // Les modèles d'origine portent un agent de navigation et un ancien script de conduite :
        // on en garde une copie nettoyée, rangée dans un objet inactif, qui sert de moule. Ils sont triés par genre.
        reserve = new GameObject("ModelesVoitures").transform;
        reserve.SetParent(racine, false);
        reserve.gameObject.SetActive(false);
        BanqueInterface banque = BanqueInterface.Instance;
        if (banque == null) return;
        foreach (GameObject prefab in banque.voitures)
        {
            if (prefab == null) continue;
            GameObject copie = Instantiate(prefab, reserve);
            foreach (CarBehaviour c in copie.GetComponentsInChildren<CarBehaviour>(true)) DestroyImmediate(c);
            foreach (UnityEngine.AI.NavMeshAgent a in copie.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) DestroyImmediate(a);
            foreach (Collider col in copie.GetComponentsInChildren<Collider>(true)) DestroyImmediate(col);
            string nom = prefab.name;
            string genre = nom.Contains("Fire Truck") ? "pompiers" : nom.Contains("School Bus") ? "scolaire" : nom.Contains("Bus") ? "car"
                : nom.Contains("Taxi") ? "taxi" : nom.Contains("Police") ? "police" : nom.Contains("Pick Up") ? "utilitaire"
                : nom.Contains("Truck") ? "camion" : "voiture";
            List<GameObject> liste;
            if (!modeles.TryGetValue(genre, out liste)) modeles[genre] = liste = new List<GameObject>();
            liste.Add(copie);
        }
    }

    readonly Dictionary<GameObject, Vector2> gabarits = new Dictionary<GameObject, Vector2>();

    /// <summary>Demi-largeur (x) et demi-longueur (y) d'un modèle, mesurées une fois sur ses maillages.</summary>
    Vector2 Gabarit(GameObject modele)
    {
        Vector2 g;
        if (gabarits.TryGetValue(modele, out g)) return g;
        // On mesure la carrosserie : le plus gros maillage du modèle (les roues et accessoires ont des boîtes trop larges).
        float x = 0f, z = 0f, volume = -1f;
        Matrix4x4 versModele = modele.transform.worldToLocalMatrix;
        foreach (MeshFilter f in modele.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.sharedMesh == null) continue;
            Bounds b = f.sharedMesh.bounds;
            Matrix4x4 m = versModele * f.transform.localToWorldMatrix;
            float fx = 0f, fy = 0f, fz = 0f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 coin = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector3 p = m.MultiplyPoint3x4(coin);
                fx = Mathf.Max(fx, Mathf.Abs(p.x));
                fy = Mathf.Max(fy, Mathf.Abs(p.y));
                fz = Mathf.Max(fz, Mathf.Abs(p.z));
            }
            if (fx * fy * fz > volume) { volume = fx * fy * fz; x = fx; z = fz; }
        }
        if (x <= 0f || z <= 0f) { x = 1f; z = 2.1f; }
        g = new Vector2(Mathf.Clamp(x * EchelleVehicule, 0.6f, 1.4f), Mathf.Clamp(z * EchelleVehicule, 1.2f, 7f));
        gabarits[modele] = g;
        return g;
    }

    /// <summary>Un modèle du genre demandé ; à défaut une voiture, à défaut n'importe lequel.</summary>
    GameObject Modele(string genre)
    {
        List<GameObject> liste;
        if (modeles.TryGetValue(genre, out liste) && liste.Count > 0) return liste[Random.Range(0, liste.Count)];
        if (genre != "voiture" && modeles.TryGetValue("voiture", out liste) && liste.Count > 0) return liste[Random.Range(0, liste.Count)];
        foreach (List<GameObject> autre in modeles.Values) if (autre.Count > 0) return autre[0];
        return null;
    }

    void Update()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("véhicules", chrono);
    }

    void Actualiser()
    {
        Ville ville = GameManager.VilleActive;
        if (ville == null || modeles.Count == 0) return;
        // La ville est à l'écran : ce sont les camions que l'on voit qui approvisionnent les bâtiments.
        ville.LivraisonsParLaRue = true;

        if (ville.Amenagements.Count != dernierNombreAmenagements || Time.time >= prochainRecensement)
        {
            dernierNombreAmenagements = ville.Amenagements.Count;
            prochainRecensement = Time.time + 4f;
            Recenser(ville);
        }

        if (!ville.JeuEnPause)
        {
            // Un incendie éclate : les pompiers partent.
            TypeEvenement type = ville.EvenementEnCours != null ? ville.EvenementEnCours.Type : TypeEvenement.Aucun;
            if (type != evenement)
            {
                evenement = type;
                if (type == TypeEvenement.Incendie) EnvoyerLesPompiers(ville);
            }

            if (Time.time >= prochaineApparition)
            {
                prochaineApparition = Time.time + Random.Range(0.3f, 0.8f);
                // Moins de livraisons et de visiteurs la nuit, presque plus pendant une grève.
                float rythme = Ambiance.Heure > 0.82f ? 0.3f : 1f;
                if (evenement == TypeEvenement.Greve) rythme *= 0.3f;
                int cible = ville.Population > 0 ? Mathf.Clamp(Mathf.CeilToInt(traficTotal * FluxParTrafic * rythme), 1, MaxFlux) : 0;
                // Le camion d'abord : il entre par la sortie de la ville, comme les visiteurs, et ne doit pas leur céder sa place.
                EnvoyerUnCamion(ville);
                if (Nombre(Usage.Visiteur) < cible) FaireVenirOuPartir(ville);
                FaireRepartirUnVisiteur(ville);
            }
            if (Time.time >= prochainCar)
            {
                prochainCar = Time.time + Random.Range(5f, 9f);
                if (evenement != TypeEvenement.Greve) FaireRoulerLesCars(ville);
            }
        }

        float dt = ville.JeuEnPause ? 0f : Time.deltaTime;
        int pas = dt > 0f ? Mathf.Clamp(Mathf.CeilToInt(dt / PasDeConduite), 1, 10) : 1;
        dt /= pas;
        for (int k = 0; k < pas && dt > 0f; k++)
        {
            foreach (Voiture v in voitures)
            {
                v.ici = Placement.Case(v.t.position);
                v.vers = v.cases[Mathf.Clamp(v.prochain - v.decalage, 0, v.cases.Count - 1)];
            }
            // Le dernier pas se fait dans la boucle qui suit, avec le retrait des véhicules arrivés.
            if (k < pas - 1) foreach (Voiture v in voitures) Avancer(v, ville, dt);
        }
        for (int i = voitures.Count - 1; i >= 0; i--)
        {
            Voiture v = voitures[i];
            if (dt > 0f) Avancer(v, ville, dt);
            if (v.arrivee && v.disparition <= 0f)
            {
                // Le car d'un dépôt y retrouve sa place. Rangée à sa place, la voiture reste là, garée. Sans place, elle s'efface.
                if (v.car != null) RentrerAuDepot(v);
                else if (v.place != null)
                {
                    v.place.t = v.t;
                    v.place.depuis = Time.time;
                    garees.Add(v.place);
                    if (v.place.parc != null)
                    {
                        EntreesAuParc++;
                        CompterAuParc(v.place.parc, 0);
                        MaxAuParc = Mathf.Max(MaxAuParc, NombreAuParc);
                    }
                    if (Pietons.Instance != null && Pietons.Instance.Rapport != null)
                        Pietons.Instance.Rapport.maxGarees = Mathf.Max(Pietons.Instance.Rapport.maxGarees, garees.Count);
                }
                else Destroy(v.t.gameObject);
                voitures.RemoveAt(i);
                // Le conducteur est arrivé : la suite lui appartient (entrer au travail, rentrer chez lui).
                if (v.aLArrivee != null) v.aLArrivee();
            }
        }
        // Les barrières d'abord : elles réagissent dans l'image même où un car arrive, avant le contrôle.
        AnimerLesBarrieres(Time.deltaTime);
        AnimerLesBarrieresDesParcs(Time.deltaTime);
        if (dt > 0f && Pietons.Instance != null && Pietons.Instance.Rapport != null && !Pietons.Instance.Rapport.sansControle) Controler(ville, Pietons.Instance.Rapport, dt * pas);
    }

    #region Qui roule

    /// <summary>Activités reliées, avec leur porte sur la rue et le trafic que la simulation leur compte ; arrêts de car.</summary>
    void Recenser(Ville ville)
    {
        activites.Clear();
        arretsDeCar.Clear();
        RangerLesGarees(ville);
        // Les seuils des bâtiments : on ne se gare pas devant une porte, les piétons y passent.
        seuils.Clear();
        foreach (Amenagement a in ville.Amenagements)
        {
            int[] porte = a is Route ? null : ville.PorteSurLaRue(a);
            if (porte == null) continue;
            Vector3 bord, dedans, fond;
            Pietons.Seuil(a, new Vector2Int(porte[0], porte[1]), out bord, out dedans, out fond);
            int cle = porte[0] + porte[1] * 4096;
            List<Vector3> liste;
            if (!seuils.TryGetValue(cle, out liste)) seuils[cle] = liste = new List<Vector3>();
            liste.Add(bord);
        }
        RecenserLesParcs(ville);
        // Une porte s'est ouverte derrière une voiture déjà garée : la voiture s'en va.
        for (int i = garees.Count - 1; i >= 0; i--)
        {
            Garee g = garees[i];
            if (g.parc != null) continue;
            Vector3 sens = g.orientation * Vector3.forward;
            if (DevantUnePorte(Placement.Case(g.position), g.position, sens, Droite(sens), g.demi)) Liberer(g, true);
        }
        Barres.Clear();   // les interdictions ont pu changer : on réessaie
        traficTotal = 0f;
        // Dépôts démolis : on les oublie (leurs cars en tournée s'effaceront à l'arrivée). Les nouveaux sont préparés.
        List<Amenagement> demolis = null;
        foreach (KeyValuePair<Amenagement, Depot> paire in depots)
            if (paire.Value.modele == null) { if (demolis == null) demolis = new List<Amenagement>(); demolis.Add(paire.Key); }
        if (demolis != null) foreach (Amenagement demoli in demolis) depots.Remove(demoli);
        foreach (Amenagement depot in ville.Amenagements)
            if (depot is CompagnieTransport) DepotDe(depot);
        List<KeyValuePair<int, Vector2Int>> logements = new List<KeyValuePair<int, Vector2Int>>();
        foreach (Amenagement a in ville.Amenagements)
        {
            Vector2Int c;
            if (a is Route || !Porte(ville, a, out c)) continue;
            Logement l = a as Logement;
            if (l != null)
            {
                // Les habitants ont leurs propres trajets ; leurs immeubles servent d'arrêts aux cars.
                logements.Add(new KeyValuePair<int, Vector2Int>(l.CapaciteMax, c));
                continue;
            }
            float trafic = ville.TraficDe(a);
            if (trafic <= 0f) continue;
            activites.Add(new Activite { lieu = a, porte = c, trafic = trafic });
            traficTotal += trafic;
        }
        // Les arrêts : devant les plus grands logements, pas deux dans le même pâté de maisons.
        logements.Sort((x, y) => y.Key.CompareTo(x.Key));
        foreach (KeyValuePair<int, Vector2Int> l in logements)
        {
            if (arretsDeCar.Count >= 12) break;
            bool proche = false;
            foreach (Vector2Int autre in arretsDeCar)
                if (Mathf.Abs(autre.x - l.Value.x) + Mathf.Abs(autre.y - l.Value.y) < 6) { proche = true; break; }
            if (!proche) arretsDeCar.Add(l.Value);
        }
    }

    static bool Porte(Ville ville, Amenagement a, out Vector2Int porte)
    {
        porte = default(Vector2Int);
        int[] c = a != null && a.EstConnecte ? ville.PorteSurLaRue(a) : null;
        if (c == null) return false;
        porte = new Vector2Int(c[0], c[1]);
        return true;
    }

    /// <summary>
    /// Un habitant prend sa voiture pour aller d'un bâtiment à un autre. « arrivee » est appelé quand la voiture
    /// est arrivée et s'est garée. « Plein » si la chaussée est occupée devant la porte ou s'il y a déjà trop de
    /// voitures : l'habitant attend alors un peu et réessaie. « Impossible » si aucune rue n'y mène.
    /// </summary>
    public Depart Conduire(Ville ville, Amenagement de, Amenagement vers, ClasseSocial classe, System.Action arrivee, object proprietaire = null)
    {
        Vector2Int depart, but;
        if (modeles.Count == 0 || !Porte(ville, de, out depart) || !Porte(ville, vers, out but) || depart == but) return Depart.Impossible;
        // Le bâtiment a son parking, et il y reste une place : on vise son portail plutôt que sa porte.
        Parc parc = ParcLibre(vers);
        if (parc != null && parc.caseEntree != depart) but = parc.caseEntree;
        List<Vector2Int> chemin = Itineraire(ville, depart, but);
        if (chemin == null || chemin.Count < 2) return Depart.Impossible;
        if (Nombre(Usage.Habitant) >= MaxTrajets) return Depart.Plein;
        // Les ouvriers roulent plus souvent en utilitaire.
        // Sa voiture l'attend, garée près de la porte : c'est elle qui repart.
        Garee sienne = null;
        if (proprietaire != null)
            foreach (Garee g in garees)
                if (g.proprietaire == proprietaire && Mathf.Abs(g.porte.x - depart.x) + Mathf.Abs(g.porte.y - depart.y) <= 4) { sienne = g; break; }
        // Elle part de la case où elle est garée, pas de la porte : sinon elle couperait à travers le pâté de
        // maisons (ou la file de stationnement) pour rejoindre le début du trajet.
        if (sienne != null && sienne.t != null)
        {
            Vector2Int place = sienne.parc != null ? sienne.parc.caseSortie : Placement.Case(sienne.t.position);
            List<Vector2Int> depuisLaPlace = place == but ? null : Itineraire(ville, place, but);
            if (depuisLaPlace != null && depuisLaPlace.Count >= 2) chemin = depuisLaPlace;
            else sienne = null;
        }
        string genre = sienne != null ? sienne.genre : classe == ClasseSocial.ouvriere && Random.value < 0.45f ? "utilitaire" : "voiture";
        Voiture v = LancerSur(chemin, genre, Usage.Habitant, Random.Range(14f, 19f), sienne);
        if (v == null) return Depart.Plein;
        if (sienne != null) Liberer(sienne, false);
        v.proprietaire = proprietaire;
        v.aLArrivee = arrivee;
        v.destination = vers;
        return Depart.Parti;
    }

    /// <summary>Un véhicule entre en ville pour une activité, ou en repart : le genre dépend de l'activité.</summary>
    void FaireVenirOuPartir(Ville ville)
    {
        if (activites.Count == 0 || traficTotal <= 0f) return;
        float tirage = Random.value * traficTotal;
        Activite choisie = activites[activites.Count - 1];
        foreach (Activite a in activites)
        {
            tirage -= a.trafic;
            if (tirage <= 0f) { choisie = a; break; }
        }
        Amenagement lieu = choisie.lieu;
        // Les camions de marchandise ont leur propre règle (voir EnvoyerUnCamion) : ici ne roulent que les clients,
        // les visiteurs et les techniciens.
        if (lieu is Usine || lieu is Primaire) return;
        Usage usage = Usage.Visiteur;
        float de = Random.value;
        string genre = lieu is CompagnieElectricite || lieu is CompagnieEau || lieu is StationEpuration ? "utilitaire"
            : lieu is Tourisme && de < 0.3f ? "taxi" : de > 0.97f ? "police" : "voiture";
        Vector2Int sortie = new Vector2Int(Ville.SortieX, Ville.SortieY);
        if (choisie.porte == sortie) return;
        // Devant une rue où l'on peut se garer, le visiteur arrive, se gare, et repartira de sa place.
        bool selonX;
        bool arrive = Random.value < (Stationnable(ville, choisie.porte, out selonX) ? 0.7f : 0.5f);
        // Le lieu a son parking : le visiteur y entre (taxis et voitures de police, eux, déposent à la porte).
        Parc parc = arrive && genre == "voiture" ? ParcLibre(lieu) : null;
        Voiture v = Lancer(ville, arrive ? sortie : choisie.porte, arrive ? (parc != null ? parc.caseEntree : choisie.porte) : sortie, genre, usage, genre == "camion" ? Random.Range(11f, 14f) : Random.Range(14f, 20f));
        if (v != null && arrive) v.destination = lieu;
    }

    /// <summary>
    /// Les livraisons. Un commerce, une usine ou une ferme dont le stock baisse commande un camion : il entre en
    /// ville, roule jusqu'à sa porte, s'y arrête le temps de décharger (ou de charger), puis repart vers la sortie.
    /// C'est son arrivée à la porte qui remplit le stock : s'il est pris dans un bouchon, le bâtiment attend.
    /// Le plus à court est servi le premier.
    /// </summary>
    void EnvoyerUnCamion(Ville ville)
    {
        if (Nombre(Usage.Livraison) >= MaxCamions) return;
        Amenagement client = null;
        // Les commerces se font réapprovisionner en début de soirée (plus tôt seulement si les rayons sont presque vides).
        float heure = Ambiance.Heure;
        bool soiree = heure >= Pietons.DebutDeSoiree && heure < Pietons.FinDeSoiree + 0.06f;
        foreach (Amenagement a in ville.Amenagements)
        {
            if (!ville.AttendUnCamion(a) || servis.Contains(a) || Barres.Contains(a)) continue;
            if (a is Commercant && !soiree && a.Autonomie > StockDUrgence) continue;
            if (client == null || a.Autonomie < client.Autonomie) client = a;
        }
        Vector2Int porte, sortie = new Vector2Int(Ville.SortieX, Ville.SortieY);
        if (client == null || !Porte(ville, client, out porte) || porte == sortie) return;
        // Un camion contourne les tronçons « Interdit aux camions » ; s'il n'y a pas d'autre chemin, il ne vient pas.
        List<Vector2Int> aller = Itineraire(ville, sortie, porte, true);
        if (aller == null && Reseau.PlusCourtChemin(ville.Map, sortie, porte) != null) { Barres.Add(client); return; }
        if (aller == null || aller.Count < 2) return;
        if (client is Commercant && soiree && Pietons.Instance != null && Pietons.Instance.Rapport != null) Pietons.Instance.Rapport.livraisonsDuSoir++;
        List<Vector2Int> chemin = new List<Vector2Int>(aller);
        for (int i = aller.Count - 2; i >= 0; i--) chemin.Add(aller[i]);
        bool gros = client is Usine || client is Primaire || client.Niveau >= 2;
        Voiture v = LancerSur(chemin, gros ? "camion" : "utilitaire", Usage.Livraison, gros ? Random.Range(11f, 14f) : Random.Range(13f, 16f));
        if (v == null) return;
        v.client = client;
        v.rangDuClient = aller.Count - 1;
        v.arrets = new HashSet<int> { v.rangDuClient };
        servis.Add(client);
    }

    /// <summary>
    /// Les cars : chaque dépôt (« Parking ») envoie ses cars faire une tournée de quelques arrêts et revenir ;
    /// la gare routière fait partir et arriver des cars de l'extérieur.
    /// </summary>
    void FaireRoulerLesCars(Ville ville)
    {
        int enRoute = Nombre(Usage.Car), voulus = 0;
        Amenagement depot = null, gare = null;
        foreach (Amenagement a in ville.Amenagements)
        {
            if (!a.EstConnecte) continue;
            CompagnieTransport t = a as CompagnieTransport;
            if (t != null && t.NombreTransport > 0) { depot = a; voulus += Mathf.Clamp(Mathf.CeilToInt(t.NombreTransport / 12f), 1, 3); }
            if (a is GareRoutiere) { gare = a; voulus += 1; }
        }
        if (enRoute >= voulus) return;

        Vector2Int porte;
        Vector2Int sortie = new Vector2Int(Ville.SortieX, Ville.SortieY);
        if (gare != null && Porte(ville, gare, out porte) && (depot == null || Random.value < 0.4f))
        {
            bool part = Random.value < 0.5f;
            Lancer(ville, part ? porte : sortie, part ? sortie : porte, "car", Usage.Car, Random.Range(12f, 15f));
            return;
        }
        if (depot == null || !Porte(ville, depot, out porte) || arretsDeCar.Count == 0) return;

        // C'est un des cars garés au dépôt qui part : il sort par la voie de droite et rentrera par l'autre.
        // Tous en tournée : personne ne part. Portail qui ne donne pas sur une rue : un car vient de la rue, comme avant.
        Depot d = DepotDe(depot);
        CarDuDepot car = null;
        Vector2Int depart = porte, fin = porte;
        if (d != null && d.aDesPortails && d.cars.Count > 0)
        {
            Vector2Int devantLaSortie = Placement.Case(PointDuDepot(d, d.sortie + d.dehors * 6f));
            Vector2Int devantLEntree = Placement.Case(PointDuDepot(d, d.entree + d.dehors * 6f));
            if (Reseau.EstRoute(ville.Map, devantLaSortie.x, devantLaSortie.y) && Reseau.EstRoute(ville.Map, devantLEntree.x, devantLEntree.y))
            {
                List<CarDuDepot> presents = new List<CarDuDepot>();
                foreach (CarDuDepot c in d.cars) if (!c.sorti && c.t != null) presents.Add(c);
                if (presents.Count == 0) return;
                car = presents[Random.Range(0, presents.Count)];
                depart = devantLaSortie;
                fin = devantLEntree;
            }
        }

        // La tournée : jusqu'à trois arrêts pris au hasard, puis retour au dépôt.
        List<Vector2Int> etapes = new List<Vector2Int>();
        List<Vector2Int> candidats = new List<Vector2Int>(arretsDeCar);
        for (int i = 0; i < 3 && candidats.Count > 0; i++)
        {
            int k = Random.Range(0, candidats.Count);
            if (candidats[k] != depart && candidats[k] != fin) etapes.Add(candidats[k]);
            candidats.RemoveAt(k);
        }
        if (etapes.Count == 0) return;
        int nombreDArrets = etapes.Count;
        etapes.Add(fin);

        List<Vector2Int> chemin = new List<Vector2Int>();
        HashSet<int> arrets = new HashSet<int>();
        Vector2Int ici = depart;
        for (int e = 0; e < etapes.Count; e++)
        {
            List<Vector2Int> morceau = Itineraire(ville, ici, etapes[e]);
            if (morceau == null || morceau.Count < 2) continue;
            if (chemin.Count > 0) morceau.RemoveAt(0);
            chemin.AddRange(morceau);
            if (e < nombreDArrets) arrets.Add(chemin.Count - 1);
            ici = etapes[e];
        }
        // Le retour n'a pas abouti : le car ne part pas plutôt que de finir ailleurs que devant son portail.
        if (car != null && (chemin.Count < 2 || chemin[chemin.Count - 1] != fin)) return;
        Voiture v = LancerSur(chemin, car != null ? "car" : Random.value < 0.25f ? "scolaire" : "car", Usage.Car, Random.Range(11f, 14f), null, car != null ? d : null, car);
        if (v == null) return;
        // Les arrêts sont comptés en rangs de points : ceux de la sortie du dépôt passent devant.
        if (v.decalage > 0)
        {
            HashSet<int> decales = new HashSet<int>();
            foreach (int rang in arrets) decales.Add(rang + v.decalage);
            arrets = decales;
        }
        v.arrets = arrets;
    }

    /// <summary>Le camion de pompiers file vers un bâtiment de la ville, depuis la caserne ou depuis l'extérieur.</summary>
    void EnvoyerLesPompiers(Ville ville)
    {
        Vector2Int depart = new Vector2Int(Ville.SortieX, Ville.SortieY);
        List<Vector2Int> cibles = new List<Vector2Int>();
        foreach (Amenagement a in ville.Amenagements)
        {
            Vector2Int porte;
            if (a is Route || !Porte(ville, a, out porte)) continue;
            if (a is Caserne) depart = porte;
            else cibles.Add(porte);
        }
        if (cibles.Count == 0) return;
        Vector2Int sinistre = cibles[Random.Range(0, cibles.Count)];
        if (sinistre == depart) return;
        Voiture v = Lancer(ville, depart, sinistre, "pompiers", Usage.Pompiers, 26f);
        // Sur place, le camion reste le temps de l'intervention.
        if (v != null) v.pause = 12f;
    }

    Voiture Lancer(Ville ville, Vector2Int depart, Vector2Int arrivee, string genre, Usage usage, float vitesse)
    {
        if (depart == arrivee) return null;
        return LancerSur(Itineraire(ville, depart, arrivee), genre, usage, vitesse);
    }

    Voiture LancerSur(List<Vector2Int> chemin, string genre, Usage usage, float vitesse, Garee depuis = null, Depot depot = null, CarDuDepot car = null)
    {
        if (chemin == null || chemin.Count < 2) return null;
        GameObject modele = Modele(genre);
        if (modele == null) return null;
        // Poids lourds et cars tiennent la file de droite ; les autres se répartissent.
        bool aGauche = genre != "camion" && genre != "car" && genre != "scolaire" && Random.value < 0.5f;
        List<Vector3> points = PointsDePassage(chemin, GameManager.VilleActive, aGauche);
        bool garee = depuis != null && depuis.t != null;
        // Une voiture garée s'insère dans la file de roulage à sa hauteur (un peu plus loin, le temps de braquer),
        // du côté où elle va : en face si elle repart dans l'autre sens.
        Vector3 insertion = points[0];
        Parc duParc = garee ? depuis.parc : null;
        // Du parking d'un bâtiment, une seule voiture manœuvre à la fois : les autres attendent leur tour.
        if (duParc != null && (duParc.dissous || Manoeuvre(duParc))) return null;
        if (garee)
        {
            Vector3 sens = (Centre(chemin[1]) - Centre(chemin[0])).normalized;
            float le = Mathf.Clamp(Vector3.Dot((duParc != null ? duParc.sortie : depuis.t.position) - Centre(chemin[0]), sens) + 2f, -4.5f, 4.5f);
            insertion = Centre(chemin[0]) + sens * le + Droite(sens) * DecalageVoie;
        }
        // On ne sort pas sur la chaussée au nez d'un autre véhicule (les pompiers, si) : cinq unités de marge
        // entre les deux carrosseries.
        bool duDepot = depot != null && car != null && car.t != null;
        Vector2 gabarit = garee ? new Vector2(depuis.large, depuis.demi) : duDepot ? Gabarit(car.t.gameObject) : Gabarit(modele);
        // (Le car d'un dépôt, lui, attendra à son portail que la rue soit libre ; la voiture qui sort d'un parking aussi.)
        if (usage != Usage.Pompiers && !duDepot && duParc == null)
            foreach (Voiture autre in voitures)
            {
                float marge = 5f + gabarit.y + autre.demi;
                if ((!autre.arrivee || autre.disparition > 0f) && (autre.t.position - insertion).sqrMagnitude < marge * marge) return null;
            }

        // Une voiture ne déboîte pas sur un piéton, et n'apparaît pas sur lui devant une porte : s'il y en a un contre
        // elle ou là où elle va s'insérer, elle attend.
        if (!duDepot && duParc == null && usage != Usage.Pompiers && Pietons.Instance != null)
        {
            float pres = gabarit.y + 1.2f;
            Vector3 origine = garee ? depuis.t.position : insertion;
            foreach (Vector3 pieton in Pietons.Instance.PositionsVisibles)
            {
                Vector3 a = pieton - origine, b = pieton - insertion;
                a.y = 0f;
                b.y = 0f;
                if (a.sqrMagnitude < pres * pres || b.sqrMagnitude < pres * pres) return null;
            }
        }

        GameObject go;
        int ajoutes = 0, retour = int.MaxValue;
        if (duParc != null)
        {
            // Elle quitte sa place en marche arrière, remonte l'allée, passe le portail et s'insère dans la rue.
            go = depuis.t.gameObject;
            List<Vector3> sortie = CheminDeSortie(duParc, depuis.rang, go.transform.position);
            ajoutes = sortie.Count;
            sortie.Add(insertion);
            for (int i = 1; i < points.Count; i++) sortie.Add(points[i]);
            points = sortie;
            SortiesDuParc++;
            CompterAuParc(duParc, 1);
        }
        else if (garee)
        {
            // La voiture garée quitte sa place : c'est le même véhicule, il part d'où il est.
            go = depuis.t.gameObject;
            points[0] = go.transform.position;
            points.Insert(1, insertion);
        }
        else if (duDepot)
        {
            // Le car garé quitte sa place : l'allée, le portail de sortie, puis la rue. Au retour, le portail
            // d'entrée, l'allée, et il se range en marche arrière.
            go = car.t.gameObject;
            float lelong = Vector3.Dot(car.position, depot.dehors);
            float portail = Vector3.Dot(depot.sortie, depot.dehors);
            Vector3 allee = PointDuDepot(depot, depot.dehors * lelong);
            Vector3 boutDAllee = PointDuDepot(depot, depot.dehors * (portail - 8f));
            List<Vector3> sortie = new List<Vector3>
            {
                go.transform.position,
                allee,
                boutDAllee,
                PointDuDepot(depot, depot.sortie - depot.dehors * 3f),
                PointDuDepot(depot, depot.sortie + depot.dehors * 1.5f),
            };
            ajoutes = sortie.Count;
            sortie.AddRange(points);
            points = sortie;
            retour = points.Count;
            points.Add(PointDuDepot(depot, depot.entree + depot.dehors * 1.5f));
            points.Add(PointDuDepot(depot, depot.entree - depot.dehors * 3f));
            points.Add(boutDAllee);
            points.Add(allee);
            points.Add(go.transform.position);
            go.transform.SetParent(racine, true);
            foreach (Collider col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            car.sorti = true;
            CarsSortisDuDepot++;
        }
        else
        {
            go = Instantiate(modele, racine);
            go.SetActive(true);
            go.transform.position = points[0];
            go.transform.rotation = Quaternion.LookRotation(points[1] - points[0]);
            go.transform.localScale = Vector3.zero;
        }

        Voiture v = new Voiture();
        v.genre = genre;
        if (depuis != null || duDepot) v.age = 0.3f;
        if (garee) v.decalage = 1;
        if (duParc != null) { v.decalage = ajoutes; v.sortDuParc = duParc; }
        if (duDepot) { v.decalage = ajoutes; v.retour = retour; v.car = car; v.depot = depot; }
        v.large = gabarit.x;
        v.demi = gabarit.y;
        v.fin = chemin[chemin.Count - 1];
        v.t = go.transform;
        v.points = points;
        v.cases = chemin;
        v.prochain = 1;
        v.vitesse = vitesse;
        v.usage = usage;
        v.aGauche = aGauche;
        v.ici = chemin[0];
        v.vers = chemin[1];
        v.dernierePosition = points[0];
        voitures.Add(v);
        if (Pietons.Instance != null && Pietons.Instance.Rapport != null)
        {
            RapportEssai r = Pietons.Instance.Rapport;
            RapportEssai.Compter(r.vehicules, usage + " (" + genre + ")");
            r.maxVoitures = Mathf.Max(r.maxVoitures, voitures.Count);
        }
        return v;
    }

    /// <summary>
    /// L'itinéraire d'un véhicule : le moins coûteux compte tenu des rues chargées (<see cref="Reseau.Itineraire"/>),
    /// chaque conducteur l'appréciant un peu à sa façon. Une artère saturée se déleste sur les rues parallèles.
    /// </summary>
    static List<Vector2Int> Itineraire(Ville ville, Vector2Int depart, Vector2Int arrivee, bool camion = false)
    {
        return Reseau.Itineraire(ville, depart, arrivee, camion, Random.Range(1, 1000000));
    }

    /// <summary>
    /// Vrai si l'on peut se garer le long de cette case : une rue droite (ni avenue, ni carrefour, ni virage, ni
    /// la route de sortie). « selonX » dit dans quel sens elle court.
    /// </summary>
    static bool Stationnable(Ville ville, Vector2Int c, out bool selonX)
    {
        selonX = false;
        if (ville == null || !Reseau.EstRoute(ville.Map, c.x, c.y) || Reseau.EstAvenue(ville.Map, c.x, c.y)) return false;
        if (c.x == Ville.SortieX && c.y == Ville.SortieY) return false;
        bool x = Reseau.EstRoute(ville.Map, c.x - 1, c.y) || Reseau.EstRoute(ville.Map, c.x + 1, c.y);
        bool z = Reseau.EstRoute(ville.Map, c.x, c.y - 1) || Reseau.EstRoute(ville.Map, c.x, c.y + 1);
        selonX = x;
        return x != z;
    }

    /// <summary>
    /// À quatre cases de l'arrivée, le véhicule choisit sa place : libre, à droite, devant sa destination ou dans
    /// les trois cases qui la précèdent, et encore devant lui. Son trajet s'arrête alors à la hauteur de la place,
    /// dans la file de roulage : il n'a plus qu'à se ranger de côté, sans reculer ni couper la route à personne.
    /// Pas de place : il va jusqu'au bout et s'efface.
    /// </summary>
    readonly Dictionary<int, List<Vector3>> seuils = new Dictionary<int, List<Vector3>>();

    /// <summary>Vrai si une voiture de cette demi-longueur, rangée là, barrerait la porte d'un bâtiment.</summary>
    bool DevantUnePorte(Vector2Int c, Vector3 place, Vector3 sens, Vector3 cote, float demi)
    {
        List<Vector3> liste;
        if (!seuils.TryGetValue(c.x + c.y * 4096, out liste)) return false;
        foreach (Vector3 seuil in liste)
        {
            Vector3 ecart = seuil - place;
            if (Vector3.Dot(ecart, cote) > 0f && Mathf.Abs(Vector3.Dot(ecart, sens)) < demi + 0.45f) return true;
        }
        return false;
    }

    void Reserver(Voiture v, Ville ville)
    {
        if ((v.usage != Usage.Habitant && v.usage != Usage.Visiteur) || garees.Count >= MaxGarees || v.cases == null) return;
        if (v.fin.x == Ville.SortieX && v.fin.y == Ville.SortieY) return;
        if (ReserverAuParc(v, ville)) return;
        int dernier = v.cases.Count - 1;
        for (int i = dernier; i >= Mathf.Max(1, dernier - 3); i--)
        {
            int rang = i + v.decalage;
            if (rang < v.prochain || rang >= v.points.Count) break;
            Vector2Int c = v.cases[i];
            bool selonX;
            if (!Stationnable(ville, c, out selonX)) continue;
            Vector3 sens = (Centre(c) - Centre(v.cases[i - 1])).normalized;
            if ((Mathf.Abs(sens.x) > 0.5f) != selonX) continue;
            Vector3 cote = Droite(sens);
            int coteId = cote.x + cote.z > 0f ? 1 : 0;
            for (int k = 0; k < 2; k++)
            {
                long cle = ((long)c.x << 24) | ((long)c.y << 8) | (long)(coteId << 1) | (long)k;
                if (placesPrises.Contains(cle)) continue;
                Vector3 hauteur = Centre(c) + sens * (k == 0 ? 2.5f : -2.5f);
                if (DevantUnePorte(c, hauteur + cote * FileDeStationnement, sens, cote, v.demi)) continue;
                if (Pietons.Instance != null && Pietons.Instance.QuelquUnDebout(hauteur + cote * FileDeStationnement, sens, v.demi + 0.4f, v.large + 0.4f)) continue;
                // Elle s'arrête un peu avant la place, pour y entrer en biais, le nez d'abord.
                Vector3 aCote = hauteur - sens * AvantLaPlace + cote * DecalageVoie;
                // Déjà dans cette case : la place doit être encore devant.
                if (rang == v.prochain && Vector3.Dot(aCote - v.t.position, sens) < 1.5f) continue;
                placesPrises.Add(cle);
                v.place = new Garee
                {
                    cle = cle,
                    position = hauteur + cote * FileDeStationnement,
                    orientation = Quaternion.LookRotation(sens),
                    porte = v.fin,
                    genre = v.genre,
                    proprietaire = v.proprietaire,
                    visiteur = v.usage == Usage.Visiteur,
                    depart = Time.time + Random.Range(18f, 48f),
                    demi = v.demi,
                    large = v.large,
                };
                // Le trajet s'arrête un peu avant la place : le point du milieu de la case, plus loin, ne sert plus.
                int garde = rang;
                v.points.RemoveRange(garde, v.points.Count - garde);
                v.points.Add(aCote);
                v.cases.RemoveRange(i + 1, v.cases.Count - (i + 1));
                return;
            }
        }
    }

    /// <summary>Le véhicule n'ira pas jusqu'à la place qu'il avait retenue : elle redevient libre.</summary>
    void LacherLaPlace(Voiture v)
    {
        if (v.place == null) return;
        if (v.place.parc != null) v.place.parc.occupants[v.place.rang] = null;
        else placesPrises.Remove(v.place.cle);
        v.place = null;
    }

    void Liberer(Garee g, bool detruire)
    {
        if (g.parc != null) { if (g.parc.occupants[g.rang] == g) g.parc.occupants[g.rang] = null; }
        else placesPrises.Remove(g.cle);
        garees.Remove(g);
        if (detruire && g.t != null) Destroy(g.t.gameObject);
    }

    /// <summary>Un visiteur garé a fini sa visite : il reprend sa voiture et quitte la ville.</summary>
    void FaireRepartirUnVisiteur(Ville ville)
    {
        Vector2Int sortie = new Vector2Int(Ville.SortieX, Ville.SortieY);
        foreach (Garee g in garees)
        {
            if (!g.visiteur || Time.time < g.depart || g.t == null) continue;
            Vector2Int ici = g.parc != null ? g.parc.caseSortie : Placement.Case(g.t.position);
            List<Vector2Int> chemin = Itineraire(ville, ici, sortie);
            if (chemin == null || chemin.Count < 2) { g.depart = Time.time + 20f; continue; }
            Voiture v = LancerSur(chemin, g.genre, Usage.Visiteur, Random.Range(14f, 20f), g);
            if (v == null) { g.depart = Time.time + 3f; continue; }
            Liberer(g, false);
            return;
        }
    }

    /// <summary>Retire les voitures garées dont la rue a disparu ou changé, et celles que personne n'est venu reprendre.</summary>
    void RangerLesGarees(Ville ville)
    {
        for (int i = garees.Count - 1; i >= 0; i--)
        {
            Garee g = garees[i];
            bool selonX;
            bool perdue = g.t == null || (g.parc != null ? g.parc.dissous : !Stationnable(ville, Placement.Case(g.position), out selonX));
            bool oubliee = Time.time - g.depuis > (g.visiteur ? 400f : 900f);
            if (perdue || oubliee) Liberer(g, true);
        }
    }

    #endregion

    #region Parkings des bâtiments

    /// <summary>
    /// Le parking d'un modèle, relevé sur son plan dans le repère des portes (décalage le long de la façade de la
    /// première entrée, profondeur depuis le bord de la parcelle) : le portail par où l'on entre et celui par où
    /// l'on sort (sur le bord de la parcelle), l'allée que l'on suit depuis le portail, et les places qui la bordent.
    /// </summary>
    class PlanDeParc
    {
        public Vector2 entree, sortie;
        public Vector2[] allee, places;
        public float sol = 0.3f;
    }

    static Vector2[] Rangee(float lateral, float profondeur, float pasLateral, float pasProfondeur, int nombre)
    {
        Vector2[] r = new Vector2[nombre];
        for (int i = 0; i < nombre; i++) r[i] = new Vector2(lateral + pasLateral * i, profondeur + pasProfondeur * i);
        return r;
    }

    static Vector2[] Ensemble(params Vector2[][] rangees)
    {
        List<Vector2> tout = new List<Vector2>();
        foreach (Vector2[] r in rangees) tout.AddRange(r);
        return tout.ToArray();
    }

    static readonly Dictionary<string, PlanDeParc> plansDeParc = new Dictionary<string, PlanDeParc>
    {
        // La cité : onze places devant les tours, on y entre par le bout de la contre-allée.
        { "Poor Dream", new PlanDeParc { entree = new Vector2(24.5f, 0f), sortie = new Vector2(24.5f, 0f),
            allee = new[] { new Vector2(24.5f, 4.8f), new Vector2(-24f, 4.8f) }, places = Rangee(-22f, 9f, 4f, 0f, 11) } },
        // La grande usine : la voie d'accès monte du portail, tourne à gauche et longe les six places du personnel.
        { "Usine A Monsieur Cocktail", new PlanDeParc { entree = new Vector2(29.5f, 0f), sortie = new Vector2(24.5f, 0f),
            allee = new[] { new Vector2(27f, 8f), new Vector2(27f, 26.5f), new Vector2(-30f, 26.5f) }, places = Rangee(-28.5f, 15.2f, 5.1f, 0f, 6) } },
        // Le supermarché : l'entrée des voitures est sur le côté gauche du bâtiment, pas sur la rue de la porte.
        { "SuperMarché", new PlanDeParc { entree = new Vector2(-25f, 27f), sortie = new Vector2(-25f, 23f),
            allee = new[] { new Vector2(-19f, 25f), new Vector2(-3f, 25f), new Vector2(-3f, 8.5f) }, places = Rangee(5.8f, 8.7f, 0f, 4.62f, 5) } },
        // Le stade : le portail de droite, l'allée, et la rangée du bord. (La rangée du milieu reste au décor : c'est par là que passent les spectateurs.)
        { "Groupe Hama Stade", new PlanDeParc { entree = new Vector2(22.1f, 0f), sortie = new Vector2(13.6f, 0f),
            allee = new[] { new Vector2(17.8f, 9f), new Vector2(17.8f, 51f) }, places = Rangee(30f, 10.98f, 0f, 4.38f, 9) } },
        { "Centre 2C Minaire", new PlanDeParc { entree = new Vector2(2.3f, 0f), sortie = new Vector2(-2.3f, 0f),
            allee = new[] { new Vector2(0f, 7f), new Vector2(0f, 19f) }, places = new[] { new Vector2(-9f, 14.3f), new Vector2(-9f, 17.6f), new Vector2(9f, 17.6f), new Vector2(9f, 10.9f) } } },
        { "Centrale à Charbon", new PlanDeParc { entree = new Vector2(-5f, 0f), sortie = new Vector2(-5f, 0f),
            allee = new[] { new Vector2(-5f, 4f), new Vector2(-5f, 14f) }, places = new[] { new Vector2(-14.7f, 3f), new Vector2(-14.7f, 7.6f), new Vector2(-14.6f, 12.5f) } } },
    };

    /// <summary>Le parking d'un bâtiment posé : ses places, son allée et ses portails, dans le monde.</summary>
    class Parc
    {
        public Amenagement lieu;
        public Transform modele;
        public Vector3 entree, sortie, dehorsEntree, dehorsSortie;   // les portails, sur le bord de la parcelle, et le côté de la rue
        public Vector2Int caseEntree, caseSortie, porte;
        public Vector3[] allee, places, acces;       // « acces » : le point de l'allée d'où l'on entre dans chaque place
        public float[] abscisses;                    // … et sa distance au début de l'allée
        public Quaternion[] caps;
        public Garee[] occupants;
        public readonly List<GameObject> caches = new List<GameObject>();
        public readonly List<Barriere> barrieres = new List<Barriere>();
        public int posX, posY, quarts;
        public bool dissous;
    }

    readonly Dictionary<Amenagement, Parc> parcs = new Dictionary<Amenagement, Parc>();

    /// <summary>Voitures entrées se garer dans le parking d'un bâtiment, et sorties, depuis le début de la partie ; le plus grand nombre à la fois.</summary>
    public int EntreesAuParc { get; private set; }
    public int SortiesDuParc { get; private set; }
    public int MaxAuParc { get; private set; }
    public int NombreDeParcs { get { return parcs.Count; } }
    /// <summary>Voitures garées dans les parkings des bâtiments en ce moment.</summary>
    public int NombreAuParc { get { int n = 0; foreach (Garee g in garees) if (g.parc != null) n++; return n; } }

    // Par modèle de bâtiment : voitures entrées, voitures sorties.
    readonly Dictionary<string, int[]> comptesDesParcs = new Dictionary<string, int[]>();

    void CompterAuParc(Parc p, int quoi)
    {
        int[] c;
        if (!comptesDesParcs.TryGetValue(p.lieu.Nom, out c)) comptesDesParcs[p.lieu.Nom] = c = new int[2];
        c[quoi]++;
    }

    /// <summary>Pour les rapports d'essai : modèle par modèle, combien sont posés, combien ont leur parking en service, et ce qui y est passé.</summary>
    public string BilanDesParcs(Ville ville)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (string nom in plansDeParc.Keys)
        {
            int poses = 0, enService = 0, garees = 0;
            foreach (Amenagement a in ville.Amenagements)
            {
                if (a.Nom != nom) continue;
                poses++;
                Parc p;
                if (!parcs.TryGetValue(a, out p)) continue;
                enService++;
                foreach (Garee g in p.occupants) if (g != null && g != Condamnee && g.t != null) garees++;
            }
            int[] c;
            if (!comptesDesParcs.TryGetValue(nom, out c)) c = new int[2];
            sb.AppendLine("  " + nom + " : " + (poses == 0 ? "pas construit" : poses + " posé(s), " + enService + " parking(s) en service, " + c[0] + " entrées, " + c[1] + " sorties, " + garees + " garées à la fin"));
        }
        return sb.ToString();
    }

    /// <summary>Les cases de rue où donnent les portails du parking de ce bâtiment ; faux s'il n'a pas de parking.</summary>
    public static bool CasesDesPortails(Amenagement a, out Vector2Int entree, out Vector2Int sortie)
    {
        entree = sortie = Vector2Int.zero;
        PlanDeParc plan;
        if (!plansDeParc.TryGetValue(a.Nom, out plan)) return false;
        float px, pz, ax, az;
        a.PointDeLaPorte(0, out px, out pz, out ax, out az);
        Vector3 porte = new Vector3(px, 0f, pz), axe = new Vector3(ax, 0f, az), droite = new Vector3(az, 0f, -ax);
        float lateralPorte = a.LateralDeLaPorte(0);
        entree = Placement.Case(porte + droite * (plan.entree.x - lateralPorte) + axe * plan.entree.y + Dehors(a, plan.entree, axe, droite) * 5f);
        sortie = Placement.Case(porte + droite * (plan.sortie.x - lateralPorte) + axe * plan.sortie.y + Dehors(a, plan.sortie, axe, droite) * 5f);
        return true;
    }

    /// <summary>Position d'une voiture garée dans le parking d'un bâtiment, pour aller la regarder (captures).</summary>
    public bool UneGareeAuParc(out Vector3 position)
    {
        position = Vector3.zero;
        foreach (Garee g in garees) if (g.parc != null && g.t != null) { position = g.position; return true; }
        return false;
    }

    /// <summary>Une voiture en train d'entrer dans un parking ou d'en sortir, pour aller la regarder (captures).</summary>
    public Transform UneManoeuvreAuParc(HashSet<string> dejaVus, out string nom)
    {
        nom = null;
        foreach (Voiture v in voitures)
        {
            // Dans l'allée, pas encore au portail : c'est là qu'on voit le mieux la manœuvre.
            Parc p = v.sortDuParc != null && v.prochain > 1 && v.prochain < v.decalage - 1 ? v.sortDuParc : v.arrivee && v.place != null && v.place.parc != null && v.place.etape > 1 ? v.place.parc : null;
            if (p == null || v.t == null || dejaVus.Contains(p.lieu.Nom)) continue;
            nom = p.lieu.Nom;
            return v.t;
        }
        return null;
    }

    static Vector3 Dehors(Amenagement a, Vector2 portail, Vector3 axe, Vector3 droite)
    {
        float demi = a.Taille * 5f;
        if (portail.y <= 0.01f) return -axe;
        if (portail.y >= a.Taille * 10f - 0.01f) return axe;
        return portail.x <= -demi + 0.01f ? -droite : droite;
    }

    /// <summary>
    /// Met les parkings en accord avec la ville. Un bâtiment a le sien tant qu'il est relié et que les rues passent
    /// devant ses portails ; sinon son modèle garde ses voitures de décor. Les voitures de décor posées sur les
    /// places sont retirées : ce sont les vraies qui viendront s'y ranger.
    /// </summary>
    void RecenserLesParcs(Ville ville)
    {
        List<Amenagement> perdus = null;
        foreach (Parc p in parcs.Values)
        {
            bool tient = p.modele != null && ville.Amenagements.Contains(p.lieu) && p.lieu.EstConnecte && p.posX == p.lieu.PosX && p.posY == p.lieu.PosY && p.quarts == p.lieu.QuartsDeTour
                && Reseau.EstRoute(ville.Map, p.caseEntree.x, p.caseEntree.y) && Reseau.EstRoute(ville.Map, p.caseSortie.x, p.caseSortie.y);
            if (tient) continue;
            if (perdus == null) perdus = new List<Amenagement>();
            perdus.Add(p.lieu);
        }
        if (perdus != null)
            foreach (Amenagement a in perdus)
            {
                Parc p = parcs[a];
                p.dissous = true;
                foreach (GameObject cache in p.caches) if (cache != null) cache.SetActive(true);
                foreach (Barriere b in p.barrieres) if (b.bras != null) { b.bras.localPosition = b.position; b.bras.localRotation = b.rotation; }
                for (int i = garees.Count - 1; i >= 0; i--) if (garees[i].parc == p) Liberer(garees[i], true);
                foreach (Voiture v in voitures) if (v.place != null && v.place.parc == p && !v.arrivee) v.place = null;
                parcs.Remove(a);
            }

        foreach (Amenagement a in ville.Amenagements)
        {
            PlanDeParc plan;
            if (!plansDeParc.TryGetValue(a.Nom, out plan) || parcs.ContainsKey(a) || !a.EstConnecte) continue;
            AmenagementPrefab lien = AmenagementPrefab.Trouver(a);
            if (lien == null || AmenagementSpawner.EnChantier(lien.transform)) continue;
            DegagerLeChemin(ville, a, lien.transform);
            float px, pz, ax, az;
            a.PointDeLaPorte(0, out px, out pz, out ax, out az);
            Vector3 porte = new Vector3(px, 0f, pz), axe = new Vector3(ax, 0f, az), droite = new Vector3(az, 0f, -ax);
            float lateralPorte = a.LateralDeLaPorte(0);
            System.Func<Vector2, float, Vector3> point = (c, hauteur) =>
            {
                Vector3 m = porte + droite * (c.x - lateralPorte) + axe * c.y;
                m.y = hauteur;
                return m;
            };
            Parc p = new Parc { lieu = a, modele = lien.transform, posX = a.PosX, posY = a.PosY, quarts = a.QuartsDeTour };
            p.dehorsEntree = Dehors(a, plan.entree, axe, droite);
            p.dehorsSortie = Dehors(a, plan.sortie, axe, droite);
            p.entree = point(plan.entree, HauteurRoute);
            p.sortie = point(plan.sortie, HauteurRoute);
            p.caseEntree = Placement.Case(p.entree + p.dehorsEntree * 5f);
            p.caseSortie = Placement.Case(p.sortie + p.dehorsSortie * 5f);
            // Pas de rue devant le portail : le parking reste un décor.
            if (!Reseau.EstRoute(ville.Map, p.caseEntree.x, p.caseEntree.y) || !Reseau.EstRoute(ville.Map, p.caseSortie.x, p.caseSortie.y)) continue;
            if (p.caseEntree.x == Ville.SortieX && p.caseEntree.y == Ville.SortieY) continue;
            if (!Porte(ville, a, out p.porte)) continue;
            p.allee = new Vector3[plan.allee.Length];
            for (int i = 0; i < plan.allee.Length; i++) p.allee[i] = point(plan.allee[i], plan.sol);
            int n = plan.places.Length;
            p.places = new Vector3[n];
            p.acces = new Vector3[n];
            p.abscisses = new float[n];
            p.caps = new Quaternion[n];
            p.occupants = new Garee[n];
            for (int i = 0; i < n; i++)
            {
                p.places[i] = point(plan.places[i], plan.sol);
                // Le point de l'allée le plus proche de la place : c'est de là que l'on y entre, le nez d'abord.
                float meilleure = float.MaxValue, parcouru = 0f;
                for (int k = 0; k + 1 < p.allee.Length; k++)
                {
                    Vector3 troncon = p.allee[k + 1] - p.allee[k];
                    float t = Mathf.Clamp01(Vector3.Dot(p.places[i] - p.allee[k], troncon) / troncon.sqrMagnitude);
                    Vector3 q = p.allee[k] + troncon * t;
                    float d = (p.places[i] - q).sqrMagnitude;
                    if (d < meilleure) { meilleure = d; p.acces[i] = q; p.abscisses[i] = parcouru + troncon.magnitude * t; }
                    parcouru += troncon.magnitude;
                }
                Vector3 nez = p.places[i] - p.acces[i];
                nez.y = 0f;
                p.caps[i] = Quaternion.LookRotation(nez.sqrMagnitude > 0.01f ? nez : axe);
            }
            foreach (Transform enfant in p.modele)
            {
                Vector3 ici = enfant.position;
                Renderer r = enfant.GetComponentInChildren<Renderer>();
                if (r != null) ici = r.bounds.center;
                ici.y = 0f;
                bool voiture = enfant.name.Contains("Static_Car") || enfant.name.Contains("Static_Muscle") || enfant.name.Contains("Static_Pick Up") || enfant.name.StartsWith("Voiture ");
                if (voiture && enfant.gameObject.activeSelf)
                {
                    // Une voiture de décor sur une place : elle la laisse aux vraies.
                    bool gene = false;
                    foreach (Vector3 place in p.places) if (Horizontale(place - ici) < 3f) gene = true;
                    if (!gene) continue;
                    PiecesGroupees.Reserver(enfant);
                    enfant.gameObject.SetActive(false);
                    p.caches.Add(enfant.gameObject);
                }
                else if (enfant.name == "Barrier" && r != null)
                {
                    Vector3 charniere = enfant.localPosition;
                    Vector3 leLong = p.modele.InverseTransformPoint(r.bounds.center) - charniere;
                    leLong.y = 0f;
                    if (leLong.magnitude < 0.8f) continue;
                    if (Horizontale(ici - p.entree) > 8f && Horizontale(ici - p.sortie) > 8f) continue;
                    p.barrieres.Add(new Barriere { bras = enfant, position = enfant.localPosition, rotation = enfant.localRotation, charniere = charniere, axe = Vector3.Cross(leLong.normalized, Vector3.up), passage = charniere + leLong });
                    PiecesGroupees.Reserver(enfant);
                }
            }
            parcs[a] = p;
        }

        // Les places que les piétons traversent pour gagner la porte restent vides.
        foreach (Parc p in parcs.Values)
        {
            int[] porte = ville.PorteSurLaRue(p.lieu);
            Vector3 bord = Vector3.zero, dedans = Vector3.zero, fond = Vector3.zero;
            bool tourne = porte != null && Pietons.Seuil(p.lieu, new Vector2Int(porte[0], porte[1]), out bord, out dedans, out fond);
            for (int i = 0; i < p.places.Length; i++)
            {
                if (p.occupants[i] != null && p.occupants[i] != Condamnee) continue;
                bool passage = porte != null && (PresDuTroncon(p.places[i], bord, dedans, 3.2f) || (tourne && PresDuTroncon(p.places[i], dedans, fond, 3.2f)));
                p.occupants[i] = passage ? Condamnee : null;
            }
        }

        // On ne se gare pas le long de la rue devant un portail.
        foreach (Parc p in parcs.Values)
            for (int k = 0; k < 2; k++)
            {
                Vector3 portail = k == 0 ? p.entree : p.sortie, dehors = k == 0 ? p.dehorsEntree : p.dehorsSortie;
                Vector2Int c = k == 0 ? p.caseEntree : p.caseSortie;
                Vector3 leLong = Vector3.Cross(Vector3.up, dehors);
                List<Vector3> liste;
                if (!seuils.TryGetValue(c.x + c.y * 4096, out liste)) seuils[c.x + c.y * 4096] = liste = new List<Vector3>();
                for (int j = -1; j <= 1; j++) liste.Add(portail + leLong * (j * 1.3f));
            }
    }

    readonly HashSet<Transform> degages = new HashSet<Transform>();

    static bool EstUnVehiculeDeDecor(Transform enfant)
    {
        return enfant.name.Contains("Vehicle") || enfant.name.Contains("Static_Car") || enfant.name.Contains("Static_Muscle") || enfant.name.Contains("Static_Pick Up") || enfant.name.StartsWith("Voiture ");
    }

    /// <summary>Un véhicule de décor du modèle posé en travers du chemin qui mène à la porte : il s'efface, on ne marche pas au travers.</summary>
    void DegagerLeChemin(Ville ville, Amenagement a, Transform modele)
    {
        if (!degages.Add(modele)) return;
        int[] porte = ville.PorteSurLaRue(a);
        if (porte == null) { degages.Remove(modele); return; }
        Vector3 bord, dedans, fond;
        bool tourne = Pietons.Seuil(a, new Vector2Int(porte[0], porte[1]), out bord, out dedans, out fond);
        foreach (Transform enfant in modele)
        {
            if (!enfant.gameObject.activeSelf || !EstUnVehiculeDeDecor(enfant)) continue;
            Renderer r = enfant.GetComponentInChildren<Renderer>();
            Vector3 ici = r != null ? r.bounds.center : enfant.position;
            if (!PresDuTroncon(ici, bord, dedans, 2.6f) && !(tourne && PresDuTroncon(ici, dedans, fond, 2.6f))) continue;
            PiecesGroupees.Reserver(enfant);
            enfant.gameObject.SetActive(false);
        }
    }

    /// <summary>Marque une place où l'on ne se gare pas : les piétons y passent.</summary>
    static readonly Garee Condamnee = new Garee();

    static bool PresDuTroncon(Vector3 m, Vector3 a, Vector3 b, float distance)
    {
        Vector3 ab = b - a, am = m - a;
        ab.y = 0f;
        am.y = 0f;
        float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(am, ab) / ab.sqrMagnitude) : 0f;
        return (am - ab * t).sqrMagnitude < distance * distance;
    }

    /// <summary>Le parking de ce bâtiment s'il en a un en service et qu'il y reste une place ; sinon null.</summary>
    Parc ParcLibre(Amenagement a)
    {
        Parc p;
        if (a == null || !parcs.TryGetValue(a, out p) || p.dissous || garees.Count >= MaxGarees) return null;
        return System.Array.IndexOf(p.occupants, null) >= 0 ? p : null;
    }

    /// <summary>Vrai si une voiture est en train de manœuvrer dans ce parking (elle y entre, ou elle en sort).</summary>
    bool Manoeuvre(Parc p)
    {
        foreach (Voiture v in voitures)
        {
            if (v.sortDuParc == p && v.prochain < v.decalage) return true;
            if (v.arrivee && v.place != null && v.place.parc == p && v.place.etape > 0) return true;
        }
        return false;
    }

    /// <summary>Vrai si un piéton se tient juste devant le capot (il passe sur le trottoir devant le portail).</summary>
    bool PietonDevant(Voiture v, float portee, float cote = 0.8f)
    {
        if (Pietons.Instance == null) return false;
        foreach (Vector3 pieton in Pietons.Instance.PositionsVisibles)
        {
            Vector3 e = pieton - v.t.position;
            e.y = 0f;
            float devant = Vector3.Dot(e, v.t.forward);
            // Devant le pare-chocs seulement : qui longe le flanc attend, lui, que la voiture ait dégagé (sinon chacun attend l'autre).
            if (devant > v.demi - 0.3f && devant < v.demi + portee && Mathf.Abs(Vector3.Dot(e, v.t.right)) < v.large + cote) return true;
        }
        return false;
    }

    /// <summary>
    /// À l'approche d'un bâtiment qui a son parking, le véhicule y retient une place : son trajet s'arrête alors dans
    /// la rue à la hauteur du portail, et c'est de là qu'il entrera. Faux s'il doit se garer le long de la rue.
    /// </summary>
    bool ReserverAuParc(Voiture v, Ville ville)
    {
        Parc p = ParcLibre(v.destination);
        int dernier = v.cases.Count - 1;
        if (p == null || dernier < 1 || v.cases[dernier] != p.caseEntree || v.genre == "taxi" || v.genre == "police") return false;
        int rang = dernier + v.decalage;
        if (rang < v.prochain || rang >= v.points.Count) return false;
        Vector3 sens = (Centre(v.cases[dernier]) - Centre(v.cases[dernier - 1])).normalized;
        Vector3 centre = Centre(v.cases[dernier]);
        // La rue longe la façade : on s'arrête un peu avant le portail. Elle bute dessus : on s'arrête devant.
        bool longe = Mathf.Abs(Vector3.Dot(sens, p.dehorsEntree)) < 0.5f;
        float le = longe ? Mathf.Clamp(Vector3.Dot(p.entree - centre, sens) - AvantLaPlace, -4.8f, 4.8f) : -3f;
        Vector3 aCote = centre + sens * le + Droite(sens) * DecalageVoie;
        aCote.y = v.points[rang].y;
        if (rang == v.prochain && Vector3.Dot(aCote - v.t.position, sens) < 0.5f) return false;
        List<int> libres = new List<int>();
        for (int i = 0; i < p.occupants.Length; i++) if (p.occupants[i] == null) libres.Add(i);
        int place = libres[Random.Range(0, libres.Count)];
        Garee g = new Garee
        {
            cle = -1,
            position = p.places[place],
            orientation = p.caps[place],
            porte = p.porte,
            genre = v.genre,
            proprietaire = v.proprietaire,
            visiteur = v.usage == Usage.Visiteur,
            depart = Time.time + Random.Range(25f, 60f),
            demi = v.demi,
            large = v.large,
            parc = p,
            rang = place,
            acces = new List<Vector3>(),
        };
        // Le portail, l'allée jusqu'à la hauteur de la place, puis la place.
        g.acces.Add(p.entree + p.dehorsEntree * 0.3f);
        float parcouru = 0f;
        for (int k = 0; k < p.allee.Length; k++)
        {
            if (k > 0) parcouru += (p.allee[k] - p.allee[k - 1]).magnitude;
            if (parcouru < p.abscisses[place] - 0.3f) g.acces.Add(p.allee[k]);
        }
        g.acces.Add(p.acces[place]);
        g.acces.Add(p.places[place]);
        p.occupants[place] = g;
        v.place = g;
        v.points.RemoveRange(rang, v.points.Count - rang);
        v.points.Add(aCote);
        return true;
    }

    /// <summary>De sa place au portail de sortie : en arrière jusqu'à l'allée, l'allée à rebours, puis le portail.</summary>
    List<Vector3> CheminDeSortie(Parc p, int place, Vector3 depuis)
    {
        List<Vector3> chemin = new List<Vector3> { depuis, p.acces[place] };
        float parcouru = 0f;
        List<Vector3> avant = new List<Vector3>();
        for (int k = 0; k < p.allee.Length; k++)
        {
            if (k > 0) parcouru += (p.allee[k] - p.allee[k - 1]).magnitude;
            if (parcouru < p.abscisses[place] - 0.3f) avant.Add(p.allee[k]);
        }
        for (int k = avant.Count - 1; k >= 0; k--) chemin.Add(avant[k]);
        Vector3 dedans = p.sortie - p.dehorsSortie * 2.9f;
        dedans.y = p.allee[0].y;
        chemin.Add(dedans);
        chemin.Add(p.sortie + p.dehorsSortie * 0.8f);
        return chemin;
    }

    /// <summary>
    /// Arrêtée dans la rue à la hauteur du portail, la voiture attend que rien ne vienne en face ni sur le trottoir
    /// (six secondes au plus), puis entre : le portail, l'allée, et sa place, où elle se range le nez d'abord.
    /// </summary>
    void EntrerAuParc(Voiture v, float dt)
    {
        Garee g = v.place;
        v.t.localScale = Vector3.one * EchelleVehicule;
        v.vitesseActuelle = 0f;
        if (g.parc.dissous) { v.place = null; v.disparition = 0.3f; return; }
        if (g.etape == 0 && v.attenteAuParc < 6f)
        {
            bool libre = !Manoeuvre(g.parc) && !PietonDevant(v, 3f);
            // Le portail est de l'autre côté de la rue : on laisse passer ceux qui viennent en face.
            if (libre && Vector3.Dot(g.parc.dehorsEntree, Droite(v.t.forward)) > 0.3f)
                foreach (Voiture autre in voitures)
                {
                    if (autre == v || autre.arrivee || autre.t == null) continue;
                    Vector3 e = autre.t.position - g.acces[0];
                    e.y = 0f;
                    if (e.sqrMagnitude < 13f * 13f && Vector3.Dot(autre.t.forward, v.t.forward) < -0.5f && Vector3.Dot(e, autre.t.forward) < 2f) { libre = false; break; }
                }
            if (!libre) { v.attenteAuParc += dt; return; }
        }
        v.dansLeParc += dt;
        if (g.etape < g.acces.Count)
        {
            Vector3 cible = g.acces[g.etape];
            Vector3 vers = cible - v.t.position;
            float reste = vers.magnitude;
            vers.y = 0f;
            if (v.dansLeParc < 32f && PietonDevant(v, 1.2f)) return;
            if (vers.sqrMagnitude > 0.01f)
            {
                v.t.rotation = Quaternion.RotateTowards(v.t.rotation, Quaternion.LookRotation(vers), 260f * dt);
                float angle = Vector3.Angle(v.t.forward, vers);
                // On avance dans le sens où l'on regarde : on braque d'abord, on roule ensuite.
                float allure = angle < 35f ? 5f : angle < 75f ? 2f : 0f;
                v.t.position = Vector3.MoveTowards(v.t.position, cible, allure * dt);
            }
            if (reste < 0.12f) { v.t.position = cible; g.etape++; }
        }
        else
        {
            v.t.rotation = Quaternion.RotateTowards(v.t.rotation, g.orientation, 200f * dt);
            if (Quaternion.Angle(v.t.rotation, g.orientation) < 2f) v.disparition = 0f;
        }
        // Dernier recours : une manœuvre qui n'en finit pas s'achève d'un coup, et on le compte.
        if (v.dansLeParc > 40f && v.disparition > 0f)
        {
            v.t.position = g.position;
            v.t.rotation = g.orientation;
            v.disparition = 0f;
            if (Pietons.Instance != null && Pietons.Instance.Rapport != null) Pietons.Instance.Rapport.Noter("voiture portée à sa place de parking après 40 s de manœuvre", v.usage + " à " + g.parc.lieu.Nom);
        }
    }

    #endregion

    #region Conduite

    static Vector3 Centre(Vector2Int c)
    {
        return new Vector3(c.x * 10f + 5f, HauteurRoute, c.y * 10f + 5f);
    }

    static Vector3 Droite(Vector3 direction)
    {
        return Vector3.Cross(Vector3.up, direction).normalized;
    }

    /// <summary>
    /// Transforme une suite de cases en points de passage décalés sur la voie de droite.
    /// Dans un virage, le point est décalé selon la voie d'arrivée et la voie de départ à la fois.
    /// Dans une rue, le trajet commence et finit dans la file de roulage : la file de stationnement reste aux voitures garées.
    /// Sur une avenue il y a deux files par sens : chaque véhicule garde la sienne d'un bout à l'autre.
    /// </summary>
    static List<Vector3> PointsDePassage(List<Vector2Int> chemin, Ville ville, bool aGauche)
    {
        List<Vector3> points = new List<Vector3>(chemin.Count);
        for (int i = 0; i < chemin.Count; i++)
        {
            Vector3 centre = Centre(chemin[i]);
            Vector3 avant = i > 0 ? (centre - Centre(chemin[i - 1])).normalized : Vector3.zero;
            Vector3 apres = i < chemin.Count - 1 ? (Centre(chemin[i + 1]) - centre).normalized : Vector3.zero;
            if (avant == Vector3.zero) avant = apres;
            if (apres == Vector3.zero) apres = avant;
            bool bout = i == 0 || i == chemin.Count - 1;
            bool avenue = Reseau.EstAvenue(ville.Map, chemin[i].x, chemin[i].y);
            float voie = avenue ? (aGauche && !bout ? FileDeGauche : FileDeDroite) : DecalageVoie;
            Vector3 decalage = Droite(avant) * voie;
            // Virage : les deux voies comptent. Demi-tour sur place (tournée de car) : on reste sur sa voie d'arrivée.
            float angle = Vector3.Dot(avant, apres);
            if (angle < 0.9f && angle > -0.9f) decalage += Droite(apres) * voie;
            points.Add(centre + decalage);
        }
        return points;
    }

    static bool EstUnCarrefour(Ville ville, Vector2Int c)
    {
        int voies = 0;
        if (Reseau.EstRoute(ville.Map, c.x + 1, c.y)) voies++;
        if (Reseau.EstRoute(ville.Map, c.x - 1, c.y)) voies++;
        if (Reseau.EstRoute(ville.Map, c.x, c.y + 1)) voies++;
        if (Reseau.EstRoute(ville.Map, c.x, c.y - 1)) voies++;
        return voies >= 3;
    }

    void Avancer(Voiture v, Ville ville, float dt)
    {
        v.age += dt;
        if (v.arrivee)
        {
            // Arrêtée à destination (les pompiers restent sur place le temps d'intervenir).
            if (v.pause > 0f) { v.pause -= dt; return; }
            // Le car est revenu à sa place au dépôt : il y reste tel quel.
            if (v.car != null && v.rentre) { v.disparition = 0f; return; }
            // Sa place est dans le parking du bâtiment : elle passe le portail et suit l'allée jusqu'à elle.
            if (v.place != null && v.place.acces != null) { EntrerAuParc(v, dt); return; }
            // Elle a une place : on la voit s'y ranger, puis elle y reste.
            if (v.place != null)
            {
                v.t.localScale = Vector3.one * EchelleVehicule;
                // En biais vers le trottoir, le nez d'abord ; elle se redresse en arrivant.
                Vector3 versLaPlace = v.place.position - v.t.position;
                versLaPlace.y = 0f;
                float resteAFaire = versLaPlace.magnitude;
                Quaternion cap = resteAFaire > 1.3f ? Quaternion.LookRotation(versLaPlace) : v.place.orientation;
                v.t.rotation = Quaternion.RotateTowards(v.t.rotation, cap, 200f * dt);
                Vector3 avant = v.t.position;
                // Quelqu'un passe juste devant le capot : elle le laisse passer (six secondes au plus) avant de se ranger.
                if (v.attenteAuParc < 6f && PietonDevant(v, 0.9f, 0.35f)) { v.attenteAuParc += dt; return; }
                v.t.position = Vector3.MoveTowards(v.t.position, v.place.position, 4f * dt);
                // Contrôle : pendant la manœuvre, elle avance dans le sens où elle regarde (pas de glissade de côté).
                Vector3 fait = v.t.position - avant;
                if (fait.sqrMagnitude > 0.0001f && resteAFaire > 1.3f && Vector3.Dot(fait.normalized, v.t.forward) < 0.5f) v.manoeuvre += dt;
                RapportEssai rapport = Pietons.Instance != null ? Pietons.Instance.Rapport : null;
                if (v.manoeuvre > 0.4f && !v.signalee && rapport != null && !rapport.sansControle)
                {
                    v.signalee = true;
                    rapport.Noter("voiture qui se range en glissant de côté", v.usage + " en " + v.ici);
                }
                if (resteAFaire < 0.1f && Quaternion.Angle(v.t.rotation, v.place.orientation) < 2f) v.disparition = 0f;
                return;
            }
            // Pas de place le long de la rue (avenue, carrefour, rue pleine) : elle s'efface.
            v.disparition -= dt;
            v.t.localScale = Vector3.one * (EchelleVehicule * Mathf.Clamp01(v.disparition / 0.3f));
            return;
        }
        v.t.localScale = Vector3.one * (EchelleVehicule * Mathf.Clamp01(v.age / 0.3f));

        // Un car à son arrêt attend ses voyageurs ; un camion à la porte décharge.
        if (v.pause > 0f && v.usage != Usage.Pompiers)
        {
            v.pause -= dt;
            v.vitesseActuelle = 0f;
            return;
        }

        // Demi-tour : arrêté le nez à l'opposé de sa route (le camion qui repart de la porte où il vient de livrer),
        // le véhicule pivote sur place puis repart droit, au lieu de glisser en travers en tournant.
        if (v.car == null && v.vitesseActuelle < 0.5f && !(v.sortDuParc != null && v.prochain == 1))
        {
            Vector3 route = v.points[v.prochain] - v.t.position;
            route.y = 0f;
            if (route.sqrMagnitude > 0.25f && Vector3.Angle(v.t.forward, route) > (v.demiTour ? 15f : 100f))
            {
                v.demiTour = true;
                v.vitesseActuelle = 0f;
                v.arret = 0f;
                // Un long véhicule balaie la rue en pivotant : il attend (trois secondes au plus) que les piétons s'en écartent.
                if (v.demi > v.large + 0.5f && v.pivotRetenu < 3f && Pietons.Instance != null)
                {
                    float cercle = v.demi + 0.4f;
                    foreach (Vector3 pieton in Pietons.Instance.PositionsVisibles)
                    {
                        Vector3 ecart = pieton - v.t.position;
                        ecart.y = 0f;
                        if (ecart.sqrMagnitude >= cercle * cercle) continue;
                        v.pivotRetenu += dt;
                        return;
                    }
                }
                v.t.rotation = Quaternion.RotateTowards(v.t.rotation, Quaternion.LookRotation(route), 170f * dt);
                v.vitesseActuelle = 0f;
                v.arret = 0f;
                return;
            }
            v.demiTour = false;
            v.pivotRetenu = 0f;
        }

        // À l'approche, on retient sa place le long de la rue.
        if (!v.cherche && v.points.Count - v.prochain <= 4)
        {
            v.cherche = true;
            Reserver(v, ville);
        }

        // La route a pu être détruite sous les roues.
        if (!Reseau.EstRoute(ville.Map, v.vers.x, v.vers.y))
        {
            // On cherche un autre chemin depuis la case où l'on est ; s'il n'y en a pas, le trajet s'arrête là.
            if (Reprendre(v, ville)) return;
            v.pause = 0f;
            Abandonner(v, "rue démolie devant un véhicule, sans autre chemin");
            return;
        }

        // Au portail du dépôt, le car attend que la rue soit libre avant de s'y engager (huit secondes au plus).
        if ((v.car != null || v.sortDuParc != null) && !v.engage && v.prochain == v.decalage - 1)
        {
            v.auPortail += dt;
            if (v.auPortail < 8f && (!RueLibre(v, v.points[v.decalage]) || (v.sortDuParc != null && PietonDevant(v, 4.2f, 1.6f))))
            {
                v.vitesseActuelle = 0f;
                v.arret = 0f;
                return;
            }
            v.engage = true;
        }

        float saturation = ville.SaturationEn(v.ici.x, v.ici.y);
        float fluidite = v.usage == Usage.Pompiers ? 1f : saturation > 1f ? 0.3f : saturation > 0.8f ? 0.65f : 1f;
        float cible = v.vitesse * Ralentissement(v, ville, dt) * fluidite;
        // Dans le dépôt, on manœuvre au pas.
        bool auDepot = (v.car != null && (v.prochain < v.decalage || v.prochain >= v.retour)) || (v.sortDuParc != null && v.prochain < v.decalage);
        if (auDepot) cible = Mathf.Min(cible, 5f);
        // Dans le parking, on ne regarde pas la circulation de la rue : on roule au pas jusqu'au portail.
        if (v.sortDuParc != null && v.prochain < v.decalage - 1) cible = v.prochain > 1 && v.age < 45f && PietonDevant(v, 1.2f) ? 0f : 5f;
        // On freine plus fort qu'on n'accélère.
        v.vitesseActuelle = Mathf.MoveTowards(v.vitesseActuelle, cible, (cible < v.vitesseActuelle ? 60f : 22f) * dt);

        float reste = v.vitesseActuelle * dt;
        while (reste > 0f && !v.arrivee)
        {
            Vector3 versPoint = v.points[v.prochain] - v.t.position;
            float distance = versPoint.magnitude;
            if (distance <= reste)
            {
                v.t.position = v.points[v.prochain];
                reste -= distance;
                if (v.arrets != null && v.arrets.Contains(v.prochain))
                {
                    v.pause = Random.Range(2.5f, 4f);
                    reste = 0f;
                    if (v.client != null && v.prochain == v.rangDuClient)
                    {
                        // Le camion est à la porte : la livraison est faite.
                        if (ville.Amenagements.Contains(v.client)) ville.Livrer(v.client);
                        servis.Remove(v.client);
                        v.client = null;
                    }
                }
                v.prochain++;
                if (v.prochain >= v.points.Count)
                {
                    Terminer(v);
                    if (v.place != null) v.disparition = 1f;
                    if (v.car != null) v.rentre = true;
                }
            }
            else
            {
                v.t.position += versPoint / distance * reste;
                reste = 0f;
            }
        }

        v.arret = v.vitesseActuelle < 0.05f && v.pause <= 0f ? v.arret + Mathf.Min(dt, 0.5f) : 0f;
        // Nœud : des véhicules arrêtés qui s'attendent les uns les autres. Le plus engagé force le passage.
        if (v.arret > DeblocageApres && !v.arrivee && v.passe <= 0f) Denouer(v);
        // Dernier recours, qui ne devrait plus servir : on le retire, et on le compte.
        if (v.arret > DepannageApres && !v.arrivee)
        {
            if (Pietons.Instance != null && Pietons.Instance.Rapport != null)
                Pietons.Instance.Rapport.Noter("véhicule immobilisé plus de " + DepannageApres + " s, retiré de la chaussée", v.usage + " en " + v.ici + ", point " + v.prochain + "/" + v.points.Count
                    + ", attente " + v.attente.ToString("0.0") + ", saturation " + saturation.ToString("0.0"));
            Abandonner(v, "véhicule immobilisé plus de " + DepannageApres + " s, retiré de la chaussée");
        }

        if (!v.arrivee)
        {
            Vector3 direction = v.points[v.prochain] - v.t.position;
            direction.y = 0f;
            // Le car se range en marche arrière : il garde le nez vers l'allée, prêt à repartir.
            if (v.car != null && v.prochain == v.points.Count - 1 && v.prochain >= v.retour) direction = -direction;
            // La voiture sort de sa place de parking en marche arrière.
            if (v.sortDuParc != null && v.prochain == 1) direction = -direction;
            if (direction.sqrMagnitude > 0.01f)
                v.t.rotation = Quaternion.RotateTowards(v.t.rotation, Quaternion.LookRotation(direction), 300f * dt);
        }
    }

    readonly List<Voiture> chaine = new List<Voiture>();

    /// <summary>Passages forcés pour défaire un nœud, depuis le début de la partie.</summary>
    public int Deblocages { get; private set; }

    /// <summary>
    /// Un véhicule est à l'arrêt depuis plus de cinq secondes. On remonte la file de ceux qui le bloquent : si
    /// elle se referme sur elle-même (chacun attend l'autre), le plus engagé — le plus près de la case qu'il
    /// vise — cesse de regarder celui qui le bloque et passe. Personne n'est retiré de la chaussée.
    /// </summary>
    void Denouer(Voiture v)
    {
        chaine.Clear();
        Voiture c = v;
        while (c != null && !c.arrivee && c.arret > 1f && !chaine.Contains(c))
        {
            chaine.Add(c);
            c = c.bloquePar;
        }
        // Pas une boucle : celui qui est en tête de file repartira de lui-même.
        if (c == null || !chaine.Contains(c)) return;
        Voiture choisi = null;
        float plusPres = float.MaxValue;
        for (int i = chaine.IndexOf(c); i < chaine.Count; i++)
        {
            float d = (chaine[i].t.position - Centre(chaine[i].vers)).sqrMagnitude;
            if (d < plusPres) { plusPres = d; choisi = chaine[i]; }
        }
        choisi.ignore = choisi.bloquePar;
        choisi.passe = 4f;
        choisi.force = 4f;
        choisi.arret = 0f;
        Deblocages++;
        if (Pietons.Instance != null && Pietons.Instance.Rapport != null) Pietons.Instance.Rapport.deblocages++;
    }

    public struct Livraison
    {
        public Vector3 position;
        public Amenagement client;
        /// <summary>Vrai si le camion est à l'arrêt dans la circulation ou roule dans une rue saturée.</summary>
        public bool retenu;
    }

    /// <summary>Les camions en route vers un bâtiment qui attend sa livraison.</summary>
    public void Livraisons(List<Livraison> liste)
    {
        liste.Clear();
        Ville ville = GameManager.VilleActive;
        foreach (Voiture v in voitures)
        {
            if (v.arrivee || v.client == null || v.t == null) continue;
            bool retenu = v.arret > 2f || (ville != null && ville.SaturationEn(v.ici.x, v.ici.y) > 1f);
            liste.Add(new Livraison { position = v.t.position, client = v.client, retenu = retenu });
        }
    }

    /// <summary>Un autre chemin vers la même destination, depuis la case où se trouve le véhicule.</summary>
    bool Reprendre(Voiture v, Ville ville)
    {
        if (v.arrets != null || !Reseau.EstRoute(ville.Map, v.ici.x, v.ici.y)) return false;
        List<Vector2Int> chemin = Itineraire(ville, v.ici, v.fin);
        if (chemin == null || chemin.Count < 2) return false;
        LacherLaPlace(v);
        v.cherche = false;
        v.decalage = 0;
        v.cases = chemin;
        v.points = PointsDePassage(chemin, ville, v.aGauche);
        v.points[0] = v.t.position;
        v.prochain = 1;
        v.vers = chemin[1];
        return true;
    }

    /// <summary>
    /// Le trajet ne peut pas aller au bout. Le véhicule est retiré ; s'il portait un habitant, celui-ci est déposé
    /// à destination sans trajet visible, ce que l'on compte. Une livraison, elle, n'arrive pas.
    /// </summary>
    void Abandonner(Voiture v, string cause)
    {
        if (v.usage == Usage.Habitant && Pietons.Instance != null) Pietons.Instance.Secours(cause);
        else
        {
            v.aLArrivee = null;
            if (Pietons.Instance != null && Pietons.Instance.Rapport != null) RapportEssai.Compter(Pietons.Instance.Rapport.vehiculesPerdus, v.usage + " : " + cause);
        }
        LacherLaPlace(v);
        Terminer(v);
    }

    void Terminer(Voiture v)
    {
        // Un camion qui n'a pas atteint son client : la commande reste à faire.
        if (v.client != null) { servis.Remove(v.client); v.client = null; }
        v.arrivee = true;
        v.disparition = 0.3f;
    }

    /// <summary>
    /// De 0 (à l'arrêt) à 1 (rien ne gêne) : on ralentit derrière le véhicule qui précède, on laisse passer celui
    /// qui est déjà dans le carrefour où l'on va entrer et celui qui s'y présente avant soi, et on freine pour un
    /// piéton sur la chaussée. Qui a cédé le passage plus de quatre secondes finit par s'engager : pas de
    /// carrefour bloqué pour toujours.
    /// </summary>
    float Ralentissement(Voiture v, Ville ville, float dt)
    {
        Vector3 avant = v.t.forward;
        Vector3 droite = Droite(avant);
        float facteur = 1f;
        bool cede = false;
        Voiture bloqueur = null;
        if (v.passe > 0f) v.passe -= dt;
        if (v.force > 0f) v.force -= dt;
        bool courtois = v.force <= 0f && v.usage != Usage.Pompiers;
        bool carrefour = courtois && v.ici != v.vers && EstUnCarrefour(ville, v.vers);
        Vector3 centre = Centre(v.vers);

        foreach (Voiture autre in voitures)
        {
            if (autre == v) continue;
            // Arrivé, il gêne encore tant qu'il est sur la chaussée : il se range, ou il s'efface.
            if (autre.arrivee && autre.disparition <= 0f) continue;
            // Il force le passage pour défaire un nœud : il ne regarde plus celui qui le bloquait.
            if (v.passe > 0f && autre == v.ignore) continue;
            Vector3 ecart = autre.t.position - v.t.position;
            float devant = Vector3.Dot(ecart, avant);
            float memeSens = Vector3.Dot(autre.t.forward, avant);
            float aligne = Mathf.Abs(memeSens);
            // Ce que l'autre occupe devant nous et sur le côté, selon qu'il est dans notre axe ou en travers.
            float longueur = Mathf.Lerp(autre.large, autre.demi, aligne), largeur = Mathf.Lerp(autre.demi, autre.large, aligne);
            // Tout véhicule sur notre trajectoire, quel que soit son cap (sauf celui qu'on croise, dans sa file) :
            // on garde un mètre derrière celui qu'on suit, et on ne s'avance pas dans celui qui passe en travers.
            // (Celui qui force le passage pour défaire un nœud ne s'arrête plus que derrière qui le précède.)
            if (devant > 0f && memeSens > -0.7f && (v.passe <= 0f || memeSens >= 0.5f)
                && Mathf.Abs(Vector3.Dot(ecart, droite)) < v.large + largeur - (memeSens >= 0.5f ? 0.1f : 0.3f))
            {
                float libre = devant - v.demi - longueur;
                float f = memeSens >= 0.5f ? Mathf.Clamp01((libre - 1f) / 3f) : Mathf.Clamp01((libre - 0.6f) / 2f);
                if (f < facteur)
                {
                    facteur = f;
                    if (f < 0.05f) bloqueur = autre;
                }
            }
            if (autre.arrivee || !carrefour || aligne >= 0.5f) continue;
            // Priorité à qui est déjà engagé dans le carrefour...
            bool engage = autre.ici == v.vers;
            // ... sinon, premier arrivé, premier servi : on laisse passer qui en est plus près que soi.
            float sienne = (autre.t.position - centre).sqrMagnitude, mienne = (v.t.position - centre).sqrMagnitude;
            bool premier = autre.vers == v.vers && autre.ici != v.vers && mienne < 196f && sienne < mienne - 1f;
            if (engage || premier)
            {
                facteur = 0f;
                cede = true;
                bloqueur = autre;
            }
        }
        v.bloquePar = facteur < 0.05f ? bloqueur : null;

        // Un piéton sur la chaussée, droit devant : on le laisse traverser. Même celui qui force le passage après avoir
        // trop attendu ne roule pas sur quelqu'un : il s'arrête pour qui est juste devant son capot, et repart dès
        // que la voie est libre (les piétons qui n'y sont pas encore engagés, eux, le laissent passer).
        if (v.usage != Usage.Pompiers && Pietons.Instance != null)
            foreach (Vector3 pieton in Pietons.Instance.PositionsVisibles)
            {
                Vector3 ecart = pieton - v.t.position;
                float devant = Vector3.Dot(ecart, avant);
                if (devant <= 0.5f || devant > v.demi + 5.5f || Mathf.Abs(Vector3.Dot(ecart, droite)) > 1.2f) continue;
                if (!courtois && devant > v.demi + 0.8f) continue;
                facteur = Mathf.Min(facteur, Mathf.Clamp01((devant - v.demi - 1f) / 4f));
                if (courtois) cede = true;
            }

        v.attente = cede ? v.attente + dt : Mathf.Max(0f, v.attente - dt);
        if (v.attente > 4f)
        {
            v.attente = 0f;
            v.force = 2.5f;
        }
        return facteur;
    }

    #endregion

    #region Piétons et véhicules

    /// <summary>Ce qu'un piéton peut faire de son prochain pas.</summary>
    public enum Pas { Libre, Attendre, Contourner }

    struct Obstacle
    {
        public Vector3 position, avant;
        public float demi, large;
        public float elan;      // longueur de chaussée qu'il va couvrir devant lui dans la seconde
        public bool gare;
        public bool pivote;     // long véhicule qui tourne sur place : il balaie tout un cercle
        public float marge;     // long véhicule : son arrière chasse dans les virages, on s'en tient plus loin
        public object source;   // le véhicule, pour les rapports d'essai
    }

    const float RayonDuPieton = 0.28f;
    readonly Dictionary<int, List<Obstacle>> obstacles = new Dictionary<int, List<Obstacle>>();
    // Les voitures garées ne bougent pas : elles sont rangées à part, et seulement quand leur nombre change (ou deux fois par seconde).
    readonly Dictionary<int, List<Obstacle>> obstaclesGares = new Dictionary<int, List<Obstacle>>();
    int nombreDeGares = -1;
    float prochainRangementDesGares;
    int imageDesObstacles = -1;

    /// <summary>Range, une fois par image, les véhicules (en route ou garés) par case, pour que les piétons les trouvent vite.</summary>
    void RecenserLesObstacles()
    {
        if (imageDesObstacles == Time.frameCount) return;
        imageDesObstacles = Time.frameCount;
        foreach (List<Obstacle> liste in obstacles.Values) liste.Clear();
        foreach (Voiture v in voitures)
        {
            if (v.t == null || v.t.localScale.x < 0.3f) continue;
            // Arrivé, il est à l'arrêt devant sa place (sa vitesse n'est plus tenue à jour) : on le contourne.
            float elan = v.arrivee ? 0f : Mathf.Max(v.vitesseActuelle * 0.9f, v.force > 0f ? 4f : 0f);
            // La place qu'il a retenue est déjà la sienne : on n'y passe plus, il va s'y ranger.
            if (v.place != null)
                Ranger(new Obstacle { position = v.place.position, avant = v.place.orientation * Vector3.forward, demi = v.place.demi, large = v.place.large, gare = false, source = v });
            // Un camion qui fait demi-tour sur place à la porte de son client balaie la rue d'un trottoir à l'autre.
            bool pivote = false;
            if (v.demi > v.large + 0.5f && !v.arrivee && v.vitesseActuelle < 0.5f && (v.demiTour || v.pause > 0f) && v.prochain < v.points.Count)
            {
                Vector3 route = v.points[v.prochain] - v.t.position;
                route.y = 0f;
                pivote = v.demiTour || (route.sqrMagnitude > 0.25f && Vector3.Angle(v.t.forward, route) > 15f);
            }
            Ranger(new Obstacle { position = v.t.position, avant = v.t.forward, demi = v.demi, large = v.large, elan = elan, gare = false, pivote = pivote, marge = v.demi > 3.5f && !v.arrivee && v.pause <= 0f && v.vitesseActuelle > 0.3f ? 0.7f : 0f, source = v });
        }
        if (garees.Count == nombreDeGares && Time.unscaledTime < prochainRangementDesGares) return;
        nombreDeGares = garees.Count;
        prochainRangementDesGares = Time.unscaledTime + 0.5f;
        foreach (List<Obstacle> liste in obstaclesGares.Values) liste.Clear();
        foreach (Garee g in garees)
            if (g.t != null) Ranger(new Obstacle { position = g.position, avant = g.orientation * Vector3.forward, demi = g.demi, large = g.large, gare = true, source = g });
    }

    void Ranger(Obstacle o)
    {
        float portee = o.demi + o.elan + 1f;
        Vector2Int mini = Placement.Case(o.position - new Vector3(portee, 0f, portee)), maxi = Placement.Case(o.position + new Vector3(portee, 0f, portee));
        for (int x = mini.x; x <= maxi.x; x++)
            for (int y = mini.y; y <= maxi.y; y++)
            {
                int cle = x + y * 4096;
                Dictionary<int, List<Obstacle>> rangement = o.gare ? obstaclesGares : obstacles;
                List<Obstacle> liste;
                if (!rangement.TryGetValue(cle, out liste)) rangement[cle] = liste = new List<Obstacle>();
                liste.Add(o);
            }
    }

    static float Horizontale(Vector3 v)
    {
        return Mathf.Sqrt(v.x * v.x + v.z * v.z);
    }

    /// <summary>
    /// Un piéton va de « ici » à « la », en visant « but ». Libre : il avance. Attendre : un véhicule arrive, il le
    /// laisse passer. Contourner : un véhicule arrêté ou garé lui barre le pas ; « lelong » dit par où le longer.
    /// Qui est déjà engagé devant un véhicule finit de traverser (c'est le véhicule qui s'arrête).
    /// </summary>
    public Pas PasDuPieton(Vector3 ici, Vector3 la, Vector3 but, bool surLeTrottoir, out Vector3 lelong)
    {
        lelong = Vector3.zero;
        RecenserLesObstacles();
        Vector2Int c = Placement.Case(la);
        Pas resultat = Pas.Libre;
        for (int n = surLeTrottoir ? 1 : 0; n < 2; n++)
        {
        List<Obstacle> liste;
        if (!(n == 0 ? obstaclesGares : obstacles).TryGetValue(c.x + c.y * 4096, out liste)) continue;
        for (int i = 0; i < liste.Count; i++)
        {
            Obstacle o = liste[i];
            if (o.pivote)
            {
                // On n'entre pas dans le cercle qu'il balaie ; qui s'y trouve déjà en sort, sans passer au travers.
                float cercle = o.demi + RayonDuPieton;
                float dLa = Horizontale(la - o.position), dIci = Horizontale(ici - o.position);
                if (dLa >= cercle) continue;
                if (dIci >= cercle) return Pas.Attendre;
            }
            // Sur le trottoir, les voitures rangées le long ne gênent pas ; seul compte le véhicule qui déborde dessus.
            float rayon = surLeTrottoir ? 0.05f : RayonDuPieton + o.marge;
            Vector3 droite = Droite(o.avant), ecart = la - o.position;
            float longueur = o.demi + rayon, largeur = o.large + rayon;
            float fl = Vector3.Dot(ecart, o.avant), sl = Vector3.Dot(ecart, droite);
            if (Mathf.Abs(sl) >= largeur || fl <= -longueur || fl >= longueur + o.elan) continue;
            // Le point visé touche ce véhicule : on s'en approche au plus près ; il est dessous : on ne peut que passer.
            ecart = but - o.position;
            float fb = Mathf.Abs(Vector3.Dot(ecart, o.avant)), sb = Mathf.Abs(Vector3.Dot(ecart, droite));
            if (fb < o.demi && sb < o.large) continue;
            if (fb < longueur && sb < largeur)
            {
                longueur = o.demi + 0.02f;
                largeur = o.large + 0.02f;
                if (Mathf.Abs(sl) >= largeur || fl <= -longueur || fl >= longueur + o.elan) continue;
            }
            ecart = ici - o.position;
            float fi = Vector3.Dot(ecart, o.avant), si = Vector3.Dot(ecart, droite);
            // Déjà dans la carrosserie (le véhicule est venu jusqu'à lui) : il s'en dégage, par où il veut.
            float enfonceIci = Mathf.Min(longueur - Mathf.Abs(fi), largeur - Mathf.Abs(si));
            if (enfonceIci > rayon + 0.05f) continue;

            if (Mathf.Abs(fl) < longueur)
            {
                // Il frôle déjà ce véhicule : il peut le longer ou s'en écarter, pas s'y enfoncer.
                float enfonceLa = Mathf.Min(longueur - Mathf.Abs(fl), largeur - Mathf.Abs(sl));
                if (enfonceIci > 0f && enfonceLa <= enfonceIci + 0.0005f) continue;
                // Le pas le mènerait dans la carrosserie.
                if (!o.gare && o.elan >= 0.5f) return Pas.Attendre;
                if (resultat == Pas.Contourner) continue;
                resultat = Pas.Contourner;
                Vector3 versLeBut = but - ici;
                if (longueur - Mathf.Abs(fi) < largeur - Mathf.Abs(si))
                {
                    // Il bute sur un pare-chocs : il passe par le côté.
                    float sens = Vector3.Dot(versLeBut, droite);
                    lelong = droite * (Mathf.Abs(sens) > 0.3f ? Mathf.Sign(sens) : si >= 0f ? 1f : -1f);
                }
                else
                {
                    // Il bute sur un flanc : il passe par l'avant ou par l'arrière.
                    float sens = Vector3.Dot(versLeBut, o.avant);
                    lelong = o.avant * (Mathf.Abs(sens) > 0.3f ? Mathf.Sign(sens) : fi >= 0f ? 1f : -1f);
                }
            }
            else if (Mathf.Abs(si) >= largeur) return Pas.Attendre;   // il entrerait par le côté dans la voie d'un véhicule qui arrive
        }
        }
        return resultat;
    }

    static string Decrire(object source)
    {
        Garee g = source as Garee;
        if (g != null) return "garée depuis " + (Time.time - g.depuis).ToString("0") + " s" + (g.visiteur ? " (visiteur)" : "");
        Voiture v = source as Voiture;
        if (v == null) return "?";
        return v.usage + (v.arrivee ? " arrivé" : "") + (v.place != null ? " avec place" : "") + (v.demiTour ? " en demi-tour" : "") + (v.car != null ? " du dépôt" : "") + (v.pause > 0f ? " en pause" : "")
            + (v.force > 0f ? " qui force" : "") + ", âge " + v.age.ToString("0.0") + ", vitesse " + v.vitesseActuelle.ToString("0.0") + ", point " + v.prochain + "/" + v.points.Count;
    }

    /// <summary>Vrai si l'on peut se tenir debout à cet endroit : aucun véhicule garé ou arrêté n'y est.</summary>
    public bool PlaceLibre(Vector3 point)
    {
        RecenserLesObstacles();
        Vector2Int c = Placement.Case(point);
        for (int n = 0; n < 2; n++)
        {
        List<Obstacle> liste;
        if (!(n == 0 ? obstaclesGares : obstacles).TryGetValue(c.x + c.y * 4096, out liste)) continue;
        for (int i = 0; i < liste.Count; i++)
        {
            Obstacle o = liste[i];
            Vector3 ecart = point - o.position;
            if (Mathf.Abs(Vector3.Dot(ecart, o.avant)) < o.demi + 0.4f && Mathf.Abs(Vector3.Dot(ecart, Droite(o.avant))) < o.large + 0.4f) return false;
        }
        }
        return true;
    }

    /// <summary>Contrôle des essais : 1 si ce point est dans la carrosserie d'un véhicule en route, 2 dans celle d'une voiture garée, 0 sinon.</summary>
    public int VehiculeSur(Vector3 point, out string detail)
    {
        detail = null;
        RecenserLesObstacles();
        Vector2Int c = Placement.Case(point);
        for (int n = 0; n < 2; n++)
        {
        List<Obstacle> liste;
        if (!(n == 0 ? obstaclesGares : obstacles).TryGetValue(c.x + c.y * 4096, out liste)) continue;
        for (int i = 0; i < liste.Count; i++)
        {
            Obstacle o = liste[i];
            Vector3 ecart = point - o.position;
            float f = Vector3.Dot(ecart, o.avant), s = Vector3.Dot(ecart, Droite(o.avant));
            if (Mathf.Abs(f) < o.demi - 0.15f && Mathf.Abs(s) < o.large - 0.15f)
            {
                Vector3 centre = Placement.CentreCase(c.x, c.y, 0f);
                detail = "à " + f.ToString("0.0") + " en long et " + s.ToString("0.0") + " en travers d'un véhicule de " + o.demi.ToString("0.0") + " × " + o.large.ToString("0.0")
                    + (o.gare ? "" : ", élan " + o.elan.ToString("0.0")) + " [" + Decrire(o.source) + "], à (" + (point.x - centre.x).ToString("0.0") + " ; " + (point.z - centre.z).ToString("0.0") + ") du centre de la case";
                return o.gare ? 2 : 1;
            }
        }
        }
        return 0;
    }

    #endregion

    #region Contrôle des essais automatiques

    /// <summary>Vrai si les deux gabarits se recouvrent de plus de 0,3 dans les deux sens.</summary>
    static bool SeChevauchent(Transform a, float demiA, float largeA, Vector3 positionB, Vector3 capB, float demiB, float largeB)
    {
        Vector3 ecart = positionB - a.position;
        if (ecart.sqrMagnitude > 144f) return false;
        Vector3 avant = a.forward;
        float aligne = Mathf.Abs(Vector3.Dot(capB, avant));
        float longueur = Mathf.Lerp(largeB, demiB, aligne), largeur = Mathf.Lerp(demiB, largeB, aligne);
        return Mathf.Abs(Vector3.Dot(ecart, avant)) < demiA + longueur - 0.3f && Mathf.Abs(Vector3.Dot(ecart, Droite(avant))) < largeA + largeur - 0.3f;
    }

    void Controler(Ville ville, RapportEssai r, float dt)
    {
        // Mesure des chevauchements : véhicules en mouvement entre eux, et avec les voitures garées.
        for (int i = 0; i < voitures.Count; i++)
        {
            Voiture a = voitures[i];
            if (a.arrivee || a.age < 0.3f) continue;
            r.secondesDeRoulage += dt;
            bool empilee = false, dansUneGaree = false;
            for (int j = 0; j < voitures.Count && !empilee; j++)
            {
                Voiture b = voitures[j];
                if (b == a || b.age < 0.3f || (b.arrivee && (b.place != null || b.disparition < 0.25f))) continue;
                empilee = SeChevauchent(a.t, a.demi, a.large, b.t.position, b.t.forward, b.demi, b.large);
            }
            // Celle qui vient de quitter sa place en est encore tout près : on ne la compte qu'une fois dans la file.
            if (a.decalage == 0 || a.prochain > 1)
                foreach (Garee g in garees)
                    if (g.t != null && SeChevauchent(a.t, a.demi, a.large, g.position, g.orientation * Vector3.forward, g.demi, g.large)) { dansUneGaree = true; break; }
            if (empilee) r.secondesEmpilees += dt;
            if (dansUneGaree) r.secondesDansUneGaree += dt;
        }
        foreach (Voiture v in voitures)
        {
            if (v.arrivee || v.signalee) continue;
            Vector3 pos = v.t.position;
            Vector2Int c = Placement.Case(pos);
            bool dansLaCarte = c.x >= 0 && c.y >= 0 && c.x < ville.Map.Taille && c.y < ville.Map.Taille;
            string qui = v.usage + (v.car != null ? " du dépôt" : "") + " en " + c;

            // Le mouvement depuis le dernier contrôle : ni saut, ni marche arrière, ni glissade en travers.
            Vector3 pas = pos - v.dernierePosition;
            pas.y = 0f;
            bool premier = !v.controlee;
            Vector3 capMoyen = v.dernierCap + v.t.forward;
            v.dernierePosition = pos;
            v.dernierCap = v.t.forward;
            v.controlee = true;
            if (!premier && v.age > 0.5f)
            {
                float longueur = pas.magnitude;
                if (longueur > v.vitesse * dt * 1.3f + 0.8f)
                {
                    v.signalee = true;
                    r.Noter("véhicule qui saute d'un point à un autre", qui + " : " + longueur.ToString("0.0") + " unités en une image");
                    continue;
                }
                // Au-delà de quatre unités d'un coup (jeu très accéléré), la corde ne dit plus rien du cap.
                // À l'arrêt non plus : un demi-tour après une livraison ne s'ajoute pas au virage qui l'a précédée.
                if (longueur > 4f || longueur <= 0.02f || capMoyen.sqrMagnitude < 0.5f) { v.enArriere = 0f; v.enTravers = 0f; v.imagesEnArriere = 0; v.imagesEnTravers = 0; }
                else
                {
                    float cap = Vector3.Dot(pas / longueur, capMoyen.normalized);
                    // Le car qui se range recule exprès sur son dernier tronçon.
                    bool reculeVoulu = (v.car != null && v.prochain == v.points.Count - 1 && v.prochain >= v.retour) || (v.sortDuParc != null && v.prochain <= 2);
                    v.enArriere = cap < -0.5f && !reculeVoulu ? v.enArriere + dt : 0f;
                    v.enTravers = Mathf.Abs(cap) <= 0.5f ? v.enTravers + dt : 0f;
                    v.imagesEnArriere = v.enArriere > 0f ? v.imagesEnArriere + 1 : 0;
                    v.imagesEnTravers = v.enTravers > 0f ? v.imagesEnTravers + 1 : 0;
                    if (v.enArriere > 1f && v.imagesEnArriere >= 4)
                    {
                        v.signalee = true;
                        r.Noter("véhicule qui roule en marche arrière", qui + ", point " + v.prochain + "/" + v.points.Count);
                        continue;
                    }
                    if (v.enTravers > 1.5f && v.imagesEnTravers >= 4)
                    {
                        v.signalee = true;
                        r.Noter("véhicule qui glisse en travers", qui + ", point " + v.prochain + "/" + v.points.Count);
                        continue;
                    }
                }
            }
            // Un véhicule qui roule doit être à l'écran : vérifié au départ, puis quelques secondes plus tard.
            if (v.age >= v.controleDAffichage)
            {
                v.controleDAffichage = v.controleDAffichage < 4f ? 5f : float.MaxValue;
                if (!Affiche(v.t))
                {
                    v.signalee = true;
                    r.Noter("véhicule qui roule sans être affiché", qui);
                    continue;
                }
            }
            if (Mathf.Abs(pos.y - HauteurRoute) > 0.1f)
            {
                v.signalee = true;
                r.Noter("véhicule qui ne roule pas à la hauteur de la chaussée", qui + " : hauteur " + pos.y.ToString("0.00"));
                continue;
            }
            if (v.t.up.y < 0.995f)
            {
                v.signalee = true;
                r.Noter("véhicule penché", qui);
                continue;
            }
            if (v.age > 0.6f && Mathf.Abs(v.t.lossyScale.x - EchelleVehicule) > 0.03f)
            {
                v.signalee = true;
                r.Noter("véhicule qui n'a pas la taille des autres", qui + " : échelle " + v.t.lossyScale.x.ToString("0.00"));
                continue;
            }

            // La voiture qui entre au parking d'un bâtiment, ou qui en sort : elle est sur sa parcelle ou dans la rue.
            Parc auParc = v.sortDuParc != null && v.prochain <= v.decalage ? v.sortDuParc : v.arrivee && v.place != null ? v.place.parc : null;
            if (auParc != null)
            {
                Amenagement dessous = dansLaCarte ? ville.Map.Carte[c.y, c.x] : null;
                if (!(dessous is Route) && dessous != auParc.lieu && !auParc.dissous)
                {
                    v.signalee = true;
                    r.Noter("voiture hors du parking où elle manœuvre et hors de la rue", qui + ", point " + v.prochain + "/" + v.points.Count);
                }
                continue;
            }

            // Le car d'un dépôt manœuvre dans sa cour, hors de la rue : il doit y rester, lever la barrière, et en finir.
            if (v.car != null && (v.prochain <= v.decalage || v.prochain >= v.retour))
            {
                Amenagement sous = dansLaCarte ? ville.Map.Carte[c.y, c.x] : null;
                if (!(sous is Route) && !(sous is CompagnieTransport))
                {
                    v.signalee = true;
                    r.Noter("car de dépôt hors de sa cour et hors de la rue", qui + ", point " + v.prochain + "/" + v.points.Count);
                    continue;
                }
                v.manoeuvre += dt;
                if (v.manoeuvre > 60f)
                {
                    v.signalee = true;
                    r.Noter("car qui n'en finit pas de manœuvrer dans son dépôt", qui + ", point " + v.prochain + "/" + v.points.Count);
                    continue;
                }
                if (v.depot != null && v.depot.modele != null)
                    foreach (Barriere b in v.depot.barrieres)
                    {
                        Vector3 voie = PointDuDepot(v.depot, b.passage) - pos;
                        voie.y = 0f;
                        if (voie.sqrMagnitude < 1.5f * 1.5f && b.angle < 45f)
                        {
                            v.signalee = true;
                            r.Noter("car qui passe sous une barrière baissée", qui + " : bras levé de " + b.angle.ToString("0") + "°");
                            break;
                        }
                    }
                continue;
            }
            v.manoeuvre = 0f;

            if (!dansLaCarte || !Reseau.EstRoute(ville.Map, c.x, c.y))
            {
                // Une route démolie sous les roues n'est pas une anomalie : le trajet s'arrête à l'image suivante.
                if (dansLaCarte && !Reseau.EstRoute(ville.Map, v.vers.x, v.vers.y)) continue;
                v.signalee = true;
                r.Noter("véhicule hors de la route", qui);
                continue;
            }
            if (v.age > 400f + v.cases.Count * 4f)
            {
                v.signalee = true;
                r.Noter("trajet de véhicule interminable", qui + ", " + v.cases.Count + " cases");
            }
        }
        // Les cars garés au dépôt : à leur place, à leur taille, et affichés ; les bras de barrière aussi.
        bool regarder = Time.frameCount % 40 == 0;
        foreach (Depot d in depots.Values)
        {
            if (d.modele == null) continue;
            foreach (CarDuDepot car in d.cars)
            {
                if (car.sorti || car.t == null || car.signale) continue;
                if (car.t.parent != d.modele || (car.t.localPosition - car.position).sqrMagnitude > 0.01f || (car.t.localScale - car.echelle).sqrMagnitude > 0.0001f)
                {
                    car.signale = true;
                    r.Noter("car garé hors de sa place au dépôt", "à " + Placement.Case(car.t.position));
                }
                else if (regarder && !Affiche(car.t))
                {
                    car.signale = true;
                    r.Noter("car garé au dépôt sans être affiché", "à " + Placement.Case(car.t.position));
                }
            }
            if (regarder)
                foreach (Barriere b in d.barrieres)
                    if (b.bras != null && !b.signalee && !Affiche(b.bras))
                    {
                        b.signalee = true;
                        r.Noter("barrière de dépôt dont le bras n'est pas affiché", "à " + Placement.Case(b.bras.position));
                    }
        }
    }

    /// <summary>Vrai si au moins une pièce de cet objet est affichée.</summary>
    static bool Affiche(Transform t)
    {
        foreach (Renderer rendu in t.GetComponentsInChildren<Renderer>()) if (rendu.enabled) return true;
        return false;
    }

    #endregion
}
