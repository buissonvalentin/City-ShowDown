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
                // Rangée à sa place : la voiture reste là, garée. Sans place, elle s'efface.
                if (v.place != null)
                {
                    v.place.t = v.t;
                    v.place.depuis = Time.time;
                    garees.Add(v.place);
                    if (Pietons.Instance != null && Pietons.Instance.Rapport != null)
                        Pietons.Instance.Rapport.maxGarees = Mathf.Max(Pietons.Instance.Rapport.maxGarees, garees.Count);
                }
                else Destroy(v.t.gameObject);
                voitures.RemoveAt(i);
                // Le conducteur est arrivé : la suite lui appartient (entrer au travail, rentrer chez lui).
                if (v.aLArrivee != null) v.aLArrivee();
            }
        }
        if (dt > 0f && Pietons.Instance != null && Pietons.Instance.Rapport != null) Controler(ville, Pietons.Instance.Rapport, dt * pas);
    }

    #region Qui roule

    /// <summary>Activités reliées, avec leur porte sur la rue et le trafic que la simulation leur compte ; arrêts de car.</summary>
    void Recenser(Ville ville)
    {
        activites.Clear();
        arretsDeCar.Clear();
        RangerLesGarees(ville);
        Barres.Clear();   // les interdictions ont pu changer : on réessaie
        traficTotal = 0f;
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
            Vector2Int place = Placement.Case(sienne.t.position);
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
        Lancer(ville, arrive ? sortie : choisie.porte, arrive ? choisie.porte : sortie, genre, usage, genre == "camion" ? Random.Range(11f, 14f) : Random.Range(14f, 20f));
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

        // La tournée : jusqu'à trois arrêts pris au hasard, puis retour au dépôt.
        List<Vector2Int> etapes = new List<Vector2Int>();
        List<Vector2Int> candidats = new List<Vector2Int>(arretsDeCar);
        for (int i = 0; i < 3 && candidats.Count > 0; i++)
        {
            int k = Random.Range(0, candidats.Count);
            if (candidats[k] != porte) etapes.Add(candidats[k]);
            candidats.RemoveAt(k);
        }
        if (etapes.Count == 0) return;
        etapes.Add(porte);

        List<Vector2Int> chemin = new List<Vector2Int>();
        HashSet<int> arrets = new HashSet<int>();
        Vector2Int ici = porte;
        foreach (Vector2Int etape in etapes)
        {
            List<Vector2Int> morceau = Itineraire(ville, ici, etape);
            if (morceau == null || morceau.Count < 2) continue;
            if (chemin.Count > 0) morceau.RemoveAt(0);
            chemin.AddRange(morceau);
            if (etape != porte) arrets.Add(chemin.Count - 1);
            ici = etape;
        }
        Voiture v = LancerSur(chemin, Random.value < 0.25f ? "scolaire" : "car", Usage.Car, Random.Range(11f, 14f));
        if (v != null) v.arrets = arrets;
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

    Voiture LancerSur(List<Vector2Int> chemin, string genre, Usage usage, float vitesse, Garee depuis = null)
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
        if (garee)
        {
            Vector3 sens = (Centre(chemin[1]) - Centre(chemin[0])).normalized;
            float le = Mathf.Clamp(Vector3.Dot(depuis.t.position - Centre(chemin[0]), sens) + 2f, -4.5f, 4.5f);
            insertion = Centre(chemin[0]) + sens * le + Droite(sens) * DecalageVoie;
        }
        // On ne sort pas sur la chaussée au nez d'un autre véhicule (les pompiers, si) : cinq unités de marge
        // entre les deux carrosseries.
        Vector2 gabarit = garee ? new Vector2(depuis.large, depuis.demi) : Gabarit(modele);
        if (usage != Usage.Pompiers)
            foreach (Voiture autre in voitures)
            {
                float marge = 5f + gabarit.y + autre.demi;
                if ((!autre.arrivee || autre.disparition > 0f) && (autre.t.position - insertion).sqrMagnitude < marge * marge) return null;
            }

        GameObject go;
        if (garee)
        {
            // La voiture garée quitte sa place : c'est le même véhicule, il part d'où il est.
            go = depuis.t.gameObject;
            points[0] = go.transform.position;
            points.Insert(1, insertion);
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
        if (depuis != null) v.age = 0.3f;
        if (garee) v.decalage = 1;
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
    void Reserver(Voiture v, Ville ville)
    {
        if ((v.usage != Usage.Habitant && v.usage != Usage.Visiteur) || garees.Count >= MaxGarees || v.cases == null) return;
        if (v.fin.x == Ville.SortieX && v.fin.y == Ville.SortieY) return;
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
                Vector3 aCote = hauteur + cote * DecalageVoie;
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
                // Le trajet s'arrête à la hauteur de la place.
                int garde = k == 0 ? rang + 1 : rang;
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
        placesPrises.Remove(v.place.cle);
        v.place = null;
    }

    void Liberer(Garee g, bool detruire)
    {
        placesPrises.Remove(g.cle);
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
            Vector2Int ici = Placement.Case(g.t.position);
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
            bool perdue = g.t == null || !Stationnable(ville, Placement.Case(g.position), out selonX);
            bool oubliee = Time.time - g.depuis > (g.visiteur ? 400f : 900f);
            if (perdue || oubliee) Liberer(g, true);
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
            // Elle a une place : on la voit s'y ranger, puis elle y reste.
            if (v.place != null)
            {
                v.t.localScale = Vector3.one * EchelleVehicule;
                v.t.position = Vector3.MoveTowards(v.t.position, v.place.position, 4f * dt);
                v.t.rotation = Quaternion.RotateTowards(v.t.rotation, v.place.orientation, 220f * dt);
                if ((v.t.position - v.place.position).sqrMagnitude < 0.01f) v.disparition = 0f;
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

        float saturation = ville.SaturationEn(v.ici.x, v.ici.y);
        float fluidite = v.usage == Usage.Pompiers ? 1f : saturation > 1f ? 0.3f : saturation > 0.8f ? 0.65f : 1f;
        float cible = v.vitesse * Ralentissement(v, ville, dt) * fluidite;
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

        // Un piéton sur la chaussée, droit devant : on le laisse traverser.
        if (courtois && Pietons.Instance != null)
            foreach (Vector3 pieton in Pietons.Instance.PositionsVisibles)
            {
                Vector3 ecart = pieton - v.t.position;
                float devant = Vector3.Dot(ecart, avant);
                if (devant <= 0.5f || devant > 7f || Mathf.Abs(Vector3.Dot(ecart, droite)) > 1.2f) continue;
                facteur = Mathf.Min(facteur, Mathf.Clamp01((devant - 3f) / 4f));
                cede = true;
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
            if (!dansLaCarte || !Reseau.EstRoute(ville.Map, c.x, c.y))
            {
                // Une route démolie sous les roues n'est pas une anomalie : le trajet s'arrête à l'image suivante.
                if (dansLaCarte && !Reseau.EstRoute(ville.Map, v.vers.x, v.vers.y)) continue;
                v.signalee = true;
                r.Noter("véhicule hors de la route", v.usage + " en " + c);
                continue;
            }
            if (v.age > 400f + v.cases.Count * 4f)
            {
                v.signalee = true;
                r.Noter("trajet de véhicule interminable", v.usage + " en " + c + ", " + v.cases.Count + " cases");
            }
        }
    }

    #endregion
}
