using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Posé sur le modèle d'un passant : relie ce que l'on voit dans la rue à l'habitant qu'il représente.</summary>
public class Passant : MonoBehaviour
{
    public Habitant habitant;
}

/// <summary>
/// Les habitants dans la ville. Chacun est une personne tirée du <see cref="Recensement"/> : elle a un logement,
/// une classe et un emploi (ou pas). Le matin elle sort par la porte de chez elle, marche jusqu'à son travail en
/// suivant les rues et y entre par la porte ; le soir elle rentre. Si c'est trop loin elle prend sa voiture et on
/// ne la voit pas à pied. Une personne sans emploi sort se promener vers un parc, un commerce ou un lieu de culture.
/// Dans un lieu de plein air (ferme, marché, parc, station...) on la voit s'activer sur place ; dans un bâtiment
/// fermé, la lanterne de l'entrée s'allume tant qu'il y a quelqu'un. Un clic sur une personne dit qui elle est.
/// Après le travail on sort selon ses goûts (culture pour les aisés, commerces pour les ouvriers), moins quand
/// le moral est bas. Et la ville réagit aux événements : pendant une grève on tient le piquet devant son lieu de
/// travail ou on manifeste devant la mairie, on se
/// presse devant les lieux touristiques pendant un festival, on vient voir la délégation d'une visite officielle,
/// on cherche l'ombre des parcs pendant une canicule, on presse le pas quand un incendie éclate.
/// </summary>
public class Pietons : MonoBehaviour
{
    const int MaxVisibles = 220;
    /// <summary>Au-delà de ce nombre de cases de trajet, on ne va plus au travail à pied.</summary>
    public const int MarcheMax = 40;
    const int PromenadeMax = 28;
    /// <summary>Une grève ne dure que trois mois : on ne rejoint à pied qu'un rassemblement proche.</summary>
    const int MarcheDeGreve = 16;
    const float Trottoir = 4.0f;
    const float Hauteur = 0.22f;
    const float Taille = 1.0f;

    enum Etat { ALaMaison, VersLeTravail, AuTravail, VersLaMaison, VersLaPromenade, EnPromenade, RetourDePromenade, VersLeRassemblement, AuRassemblement }

    class Personne
    {
        public Habitant h;
        public Etat etat;
        public float depart, retour;      // heures de la journée (0 à 1) où elle part travailler et où elle en revient
        public bool enVoiture;
        public int casesDuTrajet;
        public Amenagement lieu;          // but de la promenade
        public float pause;               // secondes restantes sur place
        public float prochaineEnvie;      // heure du jeu (Time.time) de la prochaine promenade possible
        public Transform t;
        public Transform jambeG, jambeD, brasG, brasD;
        public List<Vector3> points;
        public int prochain;
        public float vitesse, phase, age;
        public float ecart;               // chacun sa ligne sur le trottoir, pour ne pas marcher les uns dans les autres
        public bool surPlace;             // visible à l'intérieur d'un lieu de plein air
        public Amenagement ou;            // lieu où elle s'active à vue
        public Vector3 but;               // point visé sur place
        public float geste;               // secondes restantes du geste en cours (travail, pause)
        public bool devant;               // sur place, mais dehors : attroupée devant la porte du lieu
        public string motif;              // ce qui l'a fait sortir (festival, visite, canicule), pour sa fiche
    }

    class Lanterne
    {
        public Transform t;
        public MeshRenderer lampe;
        public bool allumee;
    }

    public static Pietons Instance { get; private set; }

    readonly Dictionary<string, Personne> personnes = new Dictionary<string, Personne>();
    readonly List<Personne> liste = new List<Personne>();
    readonly Dictionary<Amenagement, Lanterne> lanternes = new Dictionary<Amenagement, Lanterne>();
    readonly Dictionary<Amenagement, int> presents = new Dictionary<Amenagement, int>();
    Transform racine, racineLanternes;
    int dernierTour = -1, derniersAmenagements = -1;
    int visibles;
    float prochainEclairage;
    Personne suivie;
    RectTransform panneau;
    Text textePanneau;
    Transform repere;
    Material lampeAllumee, lampeEteinte, poteau;
    TypeEvenement evenement = TypeEvenement.Aucun;

    public int NombreRecenses { get { return liste.Count; } }
    public int NombreVisibles { get { return visibles; } }
    /// <summary>Personnes que l'on voit s'activer à l'intérieur d'un lieu de plein air.</summary>
    public int NombreSurPlace
    {
        get
        {
            int n = 0;
            foreach (Personne p in liste) if (p.surPlace) n++;
            return n;
        }
    }
    /// <summary>Personnes attroupées devant un bâtiment (manifestation, festival, visite officielle).</summary>
    public int NombreAttroupes
    {
        get
        {
            int n = 0;
            foreach (Personne p in liste) if (p.surPlace && p.devant) n++;
            return n;
        }
    }
    public int LanternesAllumees
    {
        get
        {
            int n = 0;
            foreach (Lanterne l in lanternes.Values) if (l.allumee) n++;
            return n;
        }
    }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        racine = new GameObject("Passants").transform;
        racine.SetParent(transform.parent, false);
        racineLanternes = new GameObject("Lanternes").transform;
        racineLanternes.SetParent(transform.parent, false);
    }

    void Update()
    {
        Ville ville = GameManager.VilleActive;
        if (ville == null || racine == null) return;

        if (ville.NumeroTour != dernierTour || ville.Amenagements.Count != derniersAmenagements)
        {
            dernierTour = ville.NumeroTour;
            derniersAmenagements = ville.Amenagements.Count;
            Recenser(ville);
        }

        // Un événement commence ou s'achève : chacun y réagit dans les secondes qui suivent, pas tous au même instant.
        TypeEvenement type = ville.EvenementEnCours != null ? ville.EvenementEnCours.Type : TypeEvenement.Aucun;
        if (type != evenement)
        {
            evenement = type;
            foreach (Personne p in liste) p.prochaineEnvie = Time.time + Random.Range(0f, 14f);
        }

        float dt = ville.JeuEnPause ? 0f : Time.deltaTime;
        if (dt > 0f)
        {
            float heure = Ambiance.Heure;
            foreach (Personne p in liste)
            {
                if (p.surPlace) SActiver(p, ville, heure, dt);
                else if (p.t != null) Marcher(p, ville, dt);
                else Decider(p, ville, heure, dt);
            }
        }
        if (Time.unscaledTime >= prochainEclairage)
        {
            prochainEclairage = Time.unscaledTime + 0.5f;
            Eclairer(ville);
        }
        RafraichirLePanneau(ville);
    }

    #region Qui fait quoi

    /// <summary>Met la liste des personnes suivies en accord avec la ville : les mêmes gardent leur place, les partis disparaissent.</summary>
    void Recenser(Ville ville)
    {
        HashSet<string> presentes = new HashSet<string>();
        foreach (Habitant h in Recensement.Echantillon(ville))
        {
            presentes.Add(h.Cle);
            Personne p;
            if (personnes.TryGetValue(h.Cle, out p))
            {
                p.h.Emploi = h.Emploi;
                p.h.Logement = h.Logement;
                continue;
            }
            p = new Personne { h = h };
            // Chacun a ses horaires, toujours les mêmes : ils ne dépendent que de la personne.
            System.Random hasard = new System.Random(h.Cle.GetHashCode());
            p.depart = 0.04f + (float)hasard.NextDouble() * 0.24f;
            p.retour = 0.50f + (float)hasard.NextDouble() * 0.26f;
            p.vitesse = 3.6f + (float)hasard.NextDouble() * 1.4f;
            p.ecart = ((float)hasard.NextDouble() - 0.5f) * 1.1f;
            p.prochaineEnvie = Time.time + (float)hasard.NextDouble() * 25f;
            // Arrivée en cours de journée : elle est déjà là où elle doit être.
            float heure = Ambiance.Heure;
            p.etat = h.Emploi != null && heure >= p.depart && heure < p.retour ? Etat.AuTravail : Etat.ALaMaison;
            personnes[h.Cle] = p;
            liste.Add(p);
            if (p.etat == Etat.AuTravail) SInstaller(p, ville, h.Emploi);
        }
        for (int i = liste.Count - 1; i >= 0; i--)
        {
            Personne p = liste[i];
            // Partie de la ville, ou son lieu de travail à vue a disparu.
            if (presentes.Contains(p.h.Cle))
            {
                if (p.surPlace && !ville.Amenagements.Contains(p.ou)) Retirer(p);
                continue;
            }
            Retirer(p);
            personnes.Remove(p.h.Cle);
            liste.RemoveAt(i);
            if (suivie == p) Cacher();
        }
    }

    /// <summary>Lieux où l'on voit les gens : champs, marché, parc, installations à ciel ouvert.</summary>
    public static bool EstDePleinAir(Amenagement a)
    {
        if (a == null) return false;
        if (a is Primaire || a is FermeSolaire || a is StationEpuration || a is MarcheCouvert || a is GareRoutiere) return true;
        return a is Tourisme && (a.Nom == "Petit parc" || a.Nom == "Foret");
    }

    /// <summary>Une personne qui n'est pas dans la rue décide si elle sort, selon l'heure et sa situation.</summary>
    void Decider(Personne p, Ville ville, float heure, float dt)
    {
        if (p.etat == Etat.EnPromenade)
        {
            p.pause -= dt;
            if (p.pause <= 0f && !Partir(p, ville, p.lieu, p.h.Logement, Etat.RetourDePromenade, PromenadeMax + 10)) p.etat = Etat.ALaMaison;
            return;
        }

        bool greve = evenement == TypeEvenement.Greve;
        if (p.h.Emploi != null && greve)
        {
            // Grève générale : personne ne travaille. Ceux qui étaient à leur poste sortent tenir le piquet devant
            // la porte ; ceux qui étaient chez eux rejoignent la mairie ou leur lieu de travail, s'il n'est pas trop loin.
            if (p.etat == Etat.AuTravail)
            {
                if (!Piquet(p, ville, p.h.Emploi)) p.etat = Etat.ALaMaison;
                return;
            }
            if (p.etat != Etat.ALaMaison || Time.time < p.prochaineEnvie) return;
            p.prochaineEnvie = Time.time + 30f;
            Amenagement mairie = Mairie(ville);
            if (mairie != null && Partir(p, ville, p.h.Logement, mairie, Etat.VersLeRassemblement, MarcheDeGreve)) p.lieu = mairie;
            else if (Partir(p, ville, p.h.Logement, p.h.Emploi, Etat.VersLeRassemblement, MarcheDeGreve)) p.lieu = p.h.Emploi;
            return;
        }

        bool heureDeTravail = p.h.Emploi != null && heure >= p.depart && heure < p.retour;
        if (p.h.Emploi != null)
        {
            if (heureDeTravail && p.etat == Etat.ALaMaison)
            {
                // Trop loin, pas de rue, ou rue déjà pleine de monde : le trajet se fait sans qu'on le voie.
                if (!Partir(p, ville, p.h.Logement, p.h.Emploi, Etat.VersLeTravail, MarcheMax))
                {
                    p.etat = Etat.AuTravail;
                    SInstaller(p, ville, p.h.Emploi);
                }
                return;
            }
            if (!heureDeTravail && p.etat == Etat.AuTravail)
            {
                if (p.enVoiture || !Partir(p, ville, p.h.Emploi, p.h.Logement, Etat.VersLaMaison, MarcheMax)) p.etat = Etat.ALaMaison;
                return;
            }
        }
        else if (p.etat == Etat.AuTravail) p.etat = Etat.ALaMaison;

        // Temps libre : toute la journée sans emploi, le soir après le travail. Pas de sortie en fin de nuit.
        if (p.etat != Etat.ALaMaison || heureDeTravail || heure > 0.88f || Time.time < p.prochaineEnvie) return;
        bool fete = evenement == TypeEvenement.Festival || evenement == TypeEvenement.VisiteOfficielle;
        p.prochaineEnvie = Time.time + (fete ? Random.Range(20f, 45f) : Random.Range(35f, 90f));

        // Une classe au moral bas reste chez elle : les rues se vident.
        float moral = p.h.Classe == ClasseSocial.aisee ? ville.BonheurAisee : p.h.Classe == ClasseSocial.moyenne ? ville.BonheurMoyenne : ville.BonheurOuvriere;
        if (moral < Equilibrage.BonheurDepart && Random.value < 0.75f) return;

        string motif;
        bool attroupement;
        Amenagement lieu = LieuDeSortie(ville, p.h, out motif, out attroupement);
        if (lieu != null && Partir(p, ville, p.h.Logement, lieu, Etat.VersLaPromenade, PromenadeMax))
        {
            p.lieu = lieu;
            p.motif = motif;
            p.devant = attroupement;
        }
    }

    /// <summary>Fait sortir devant la porte de son lieu de travail une personne qui y était : le piquet de grève.</summary>
    bool Piquet(Personne p, Ville ville, Amenagement lieu)
    {
        int[] porte = lieu != null ? ville.PorteSurLaRue(lieu) : null;
        if (porte == null || visibles >= MaxVisibles) return false;
        Vector3 bord, dedans;
        Seuil(lieu, new Vector2Int(porte[0], porte[1]), out bord, out dedans);
        Apparaitre(p);
        p.t.position = dedans;
        p.t.rotation = Quaternion.LookRotation(Horizontal(bord - dedans));
        p.etat = Etat.AuRassemblement;
        p.lieu = lieu;
        return Rester(p, ville, lieu, true);
    }

    static bool EstUnParc(Amenagement a)
    {
        return a is Tourisme && a.Pollution < 0;
    }

    /// <summary>Mairie reliée à la route, ou null.</summary>
    static Amenagement Mairie(Ville ville)
    {
        foreach (Amenagement a in ville.Amenagements)
            if (a is BatimentAdministratif && a.EstConnecte) return a;
        return null;
    }

    /// <summary>
    /// Où sortir, selon l'événement du moment et les goûts de sa classe : les aisés vont vers la culture et les
    /// monuments, les ouvriers vers les commerces et les parcs, la classe moyenne un peu partout.
    /// </summary>
    Amenagement LieuDeSortie(Ville ville, Habitant h, out string motif, out bool attroupement)
    {
        motif = null;
        attroupement = false;
        Amenagement logement = h.Logement;
        // Une délégation en ville : une partie des curieux va l'attendre devant la mairie.
        if (evenement == TypeEvenement.VisiteOfficielle && Random.value < 0.6f)
        {
            Amenagement mairie = Mairie(ville);
            if (mairie != null)
            {
                motif = "voir la délégation officielle";
                attroupement = true;
                return mairie;
            }
        }

        List<Amenagement> proches = new List<Amenagement>();
        foreach (Amenagement a in ville.Amenagements)
        {
            if (!a.EstConnecte) continue;
            bool convient;
            if (evenement == TypeEvenement.Canicule) convient = EstUnParc(a);
            else if (evenement == TypeEvenement.Festival) convient = a is Tourisme && !EstUnParc(a);
            else if (h.Classe == ClasseSocial.aisee) convient = a is Culture || a is Tourisme;
            else if (h.Classe == ClasseSocial.ouvriere) convient = a is Commercant || EstUnParc(a);
            else convient = a is Tourisme || a is Culture || a is Commercant;
            if (!convient) continue;
            int portee = evenement == TypeEvenement.Festival ? PromenadeMax : PromenadeMax / 2;
            if (Ville.Distance(logement.PosX, logement.PosY, logement.Taille, a) <= portee) proches.Add(a);
        }
        if (proches.Count == 0) return null;
        if (evenement == TypeEvenement.Canicule) motif = "chercher la fraîcheur";
        if (evenement == TypeEvenement.Festival)
        {
            motif = "le festival";
            attroupement = true;
        }
        return proches[Random.Range(0, proches.Count)];
    }

    /// <summary>Case de route devant l'entrée d'un bâtiment : sa porte sur la rue.</summary>
    static bool Porte(Ville ville, Amenagement a, out Vector2Int porte)
    {
        porte = default(Vector2Int);
        int[] c = a != null ? ville.PorteSurLaRue(a) : null;
        if (c == null) return false;
        porte = new Vector2Int(c[0], c[1]);
        return true;
    }

    /// <summary>Met la personne dans la rue, de la porte d'un bâtiment à celle d'un autre. Faux si le trajet ne se fait pas à pied.</summary>
    bool Partir(Personne p, Ville ville, Amenagement de, Amenagement vers, Etat etat, int marcheMax)
    {
        p.enVoiture = false;
        Vector2Int depart, arrivee;
        if (!Porte(ville, de, out depart) || !Porte(ville, vers, out arrivee)) return false;
        List<Vector2Int> chemin = depart == arrivee ? new List<Vector2Int> { depart } : Reseau.PlusCourtChemin(ville.Map, depart, arrivee);
        if (chemin == null) return false;
        p.casesDuTrajet = chemin.Count;
        if (chemin.Count > marcheMax)
        {
            p.enVoiture = true;
            return false;
        }
        if (p.t == null && visibles >= MaxVisibles) return false;

        p.points = Trajet(chemin, de, depart, vers, arrivee, Trottoir + p.ecart);
        p.prochain = 1;
        p.etat = etat;
        p.surPlace = false;
        if (etat != Etat.VersLaPromenade) { p.devant = false; p.motif = null; }
        if (p.t == null)
        {
            Apparaitre(p);
            p.t.position = p.points[0];
            p.t.rotation = Quaternion.LookRotation(Horizontal(p.points[1] - p.points[0]));
        }
        else
        {
            // Elle était à vue sur place : elle rejoint la porte à pied avant de prendre la rue.
            p.points.Insert(0, p.t.position);
        }
        return true;
    }

    void Apparaitre(Personne p)
    {
        GameObject go = Silhouette.Creer(p.h, racine);
        go.AddComponent<Passant>().habitant = p.h;
        p.t = go.transform;
        p.jambeG = p.t.Find("JambeG");
        p.jambeD = p.t.Find("JambeD");
        p.brasG = p.t.Find("BrasG");
        p.brasD = p.t.Find("BrasD");
        p.t.localScale = Vector3.zero;
        p.age = 0f;
        visibles++;
    }

    static Vector3 Horizontal(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0.0001f ? v : Vector3.forward;
    }

    static Vector3 Centre(Vector2Int c)
    {
        return new Vector3(c.x * Placement.TailleCase + Placement.TailleCase / 2f, Hauteur, c.y * Placement.TailleCase + Placement.TailleCase / 2f);
    }

    /// <summary>
    /// Les deux points de la porte d'un bâtiment : le bord de la rue devant elle, et un point juste à l'intérieur
    /// de la parcelle, où l'on disparaît en entrant et d'où l'on sort.
    /// </summary>
    public static void Seuil(Amenagement a, Vector2Int porte, out Vector3 bordDeRue, out Vector3 interieur)
    {
        Vector3 centre = Centre(porte);
        float t = Placement.TailleCase;
        Vector3 auPlusPres = new Vector3(Mathf.Clamp(centre.x, a.PosX * t, (a.PosX + a.Taille) * t), Hauteur, Mathf.Clamp(centre.z, a.PosY * t, (a.PosY + a.Taille) * t));
        Vector3 axe = Horizontal(auPlusPres - centre).normalized;
        bordDeRue = centre + axe * (t / 2f - 0.5f);
        interieur = auPlusPres + axe * 2.2f;
    }

    /// <summary>De la porte de départ à la porte d'arrivée, en longeant le trottoir de droite de chaque rue.</summary>
    static List<Vector3> Trajet(List<Vector2Int> chemin, Amenagement de, Vector2Int porteDepart, Amenagement vers, Vector2Int porteArrivee, float trottoir)
    {
        Vector3 bord, dedans;
        Seuil(de, porteDepart, out bord, out dedans);
        List<Vector3> points = new List<Vector3> { dedans, bord };
        for (int i = 0; i < chemin.Count; i++)
        {
            Vector3 centre = Centre(chemin[i]);
            Vector3 avant = i > 0 ? (centre - Centre(chemin[i - 1])).normalized : Vector3.zero;
            Vector3 apres = i < chemin.Count - 1 ? (Centre(chemin[i + 1]) - centre).normalized : Vector3.zero;
            if (avant == Vector3.zero) avant = apres;
            if (apres == Vector3.zero) apres = avant;
            if (avant == Vector3.zero) continue;   // une seule case : on va droit d'une porte à l'autre
            Vector3 decalage = Vector3.Cross(Vector3.up, avant).normalized * trottoir;
            if (Vector3.Dot(avant, apres) < 0.9f) decalage += Vector3.Cross(Vector3.up, apres).normalized * trottoir;
            points.Add(centre + decalage);
        }
        Seuil(vers, porteArrivee, out bord, out dedans);
        points.Add(bord);
        points.Add(dedans);
        return points;
    }

    void Marcher(Personne p, Ville ville, float dt)
    {
        p.age += dt;
        // On grandit en sortant d'une porte, on rapetisse en y entrant : la personne passe le seuil.
        float entree = p.prochain >= p.points.Count - 1 ? Mathf.Clamp01(Vector3.Distance(p.t.position, p.points[p.points.Count - 1]) / 1.6f) : 1f;
        p.t.localScale = Vector3.one * Taille * Mathf.Min(Mathf.Clamp01(p.age / 0.35f), Mathf.Max(0.15f, entree));

        // La rue a pu être démolie sous ses pas (les points des portes, eux, sont sur les parcelles).
        if (p.prochain >= 2 && p.prochain < p.points.Count - 2)
        {
            Vector2Int ici = Placement.Case(p.points[p.prochain]);
            if (!Reseau.EstRoute(ville.Map, ici.x, ici.y))
            {
                Arriver(p, ville);
                return;
            }
        }

        if (Avancer(p, p.points[p.prochain], dt))
        {
            p.prochain++;
            if (p.prochain >= p.points.Count) Arriver(p, ville);
        }
    }

    /// <summary>Un pas vers un point, avec le balancement de la marche. Vrai quand le point est atteint.</summary>
    bool Avancer(Personne p, Vector3 point, float dt)
    {
        Vector3 versPoint = point - p.t.position;
        float distance = versPoint.magnitude;
        float allure = evenement == TypeEvenement.Incendie ? 1.8f : p.etat == Etat.VersLeRassemblement ? 1.6f : 1f;
        float pas = p.vitesse * allure * dt;
        bool atteint = distance <= pas;
        p.t.position = atteint ? point : p.t.position + versPoint / distance * pas;
        if (distance > 0.05f)
            p.t.rotation = Quaternion.RotateTowards(p.t.rotation, Quaternion.LookRotation(Horizontal(versPoint)), 420f * dt);

        p.phase += p.vitesse * allure * dt * 1.7f;
        float balance = Mathf.Sin(p.phase);
        Poser(p, balance * 34f, -balance * 34f, -balance * 26f, balance * 26f);
        return atteint;
    }

    static void Poser(Personne p, float jambeG, float jambeD, float brasG, float brasD)
    {
        if (p.jambeG != null) p.jambeG.localRotation = Quaternion.Euler(jambeG, 0, 0);
        if (p.jambeD != null) p.jambeD.localRotation = Quaternion.Euler(jambeD, 0, 0);
        if (p.brasG != null) p.brasG.localRotation = Quaternion.Euler(brasG, 0, 0);
        if (p.brasD != null) p.brasD.localRotation = Quaternion.Euler(brasD, 0, 0);
    }

    void Arriver(Personne p, Ville ville)
    {
        switch (p.etat)
        {
            case Etat.VersLeTravail:
                p.etat = Etat.AuTravail;
                if (!Rester(p, ville, p.h.Emploi, false)) Retirer(p);
                break;
            case Etat.VersLaPromenade:
                p.etat = Etat.EnPromenade;
                p.pause = p.devant ? Random.Range(18f, 32f) : Random.Range(10f, 24f);
                if (!Rester(p, ville, p.lieu, p.devant)) Retirer(p);
                break;
            case Etat.VersLeRassemblement:
                p.etat = Etat.AuRassemblement;
                if (!Rester(p, ville, p.lieu, true)) { p.etat = Etat.ALaMaison; Retirer(p); }
                break;
            default:
                p.etat = Etat.ALaMaison;
                Retirer(p);
                break;
        }
    }

    /// <summary>
    /// Garde à vue une personne arrivée quelque part : à l'intérieur d'un lieu de plein air, ou devant la porte
    /// de n'importe quel bâtiment quand on s'y attroupe. Faux si elle doit disparaître à l'intérieur.
    /// </summary>
    bool Rester(Personne p, Ville ville, Amenagement lieu, bool devantLaPorte)
    {
        if (lieu == null || p.t == null) return false;
        if (!devantLaPorte && !EstDePleinAir(lieu)) return false;
        if (devantLaPorte && ville.PorteSurLaRue(lieu) == null) return false;
        p.surPlace = true;
        p.devant = devantLaPorte;
        p.ou = lieu;
        p.but = PointSurPlace(p, ville);
        p.geste = 0f;
        p.t.localScale = Vector3.one * Taille;
        return true;
    }

    /// <summary>Prochain point où aller sur place : dans l'emprise du lieu, ou sur le trottoir devant sa porte.</summary>
    Vector3 PointSurPlace(Personne p, Ville ville)
    {
        if (!p.devant) return PointDans(p.ou);
        int[] porte = ville.PorteSurLaRue(p.ou);
        if (porte == null) return p.t.position;
        Vector3 bord, dedans;
        Seuil(p.ou, new Vector2Int(porte[0], porte[1]), out bord, out dedans);
        Vector3 versLaRue = (bord - dedans).normalized;
        Vector3 leLong = Vector3.Cross(Vector3.up, versLaRue);
        return bord + versLaRue * Random.Range(-0.3f, 1.3f) + leLong * Random.Range(-6f, 6f);
    }

    /// <summary>Fait apparaître directement sur place une personne arrivée sans qu'on la voie (en voiture, ou déjà là).</summary>
    void SInstaller(Personne p, Ville ville, Amenagement lieu)
    {
        if (p.t != null || !EstDePleinAir(lieu) || !lieu.EstConnecte || visibles >= MaxVisibles) return;
        Apparaitre(p);
        p.t.position = PointDans(lieu);
        p.t.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        Rester(p, ville, lieu, false);
    }

    static Vector3 PointDans(Amenagement a)
    {
        float t = Placement.TailleCase, marge = 1.6f;
        return new Vector3(Random.Range(a.PosX * t + marge, (a.PosX + a.Taille) * t - marge), Hauteur + 0.1f, Random.Range(a.PosY * t + marge, (a.PosY + a.Taille) * t - marge));
    }

    /// <summary>Sur place, à vue : on va d'un point à un autre et on s'y affaire un moment (ou on y flâne, dans un parc).</summary>
    void SActiver(Personne p, Ville ville, float heure, float dt)
    {
        if (p.t == null || !ville.Amenagements.Contains(p.ou)) { Retirer(p); return; }
        p.age += dt;
        p.t.localScale = Vector3.one * Taille * Mathf.Clamp01(p.age / 0.35f);

        // L'heure de partir : fin de la journée de travail, ou fin de la promenade.
        if (p.etat == Etat.AuTravail)
        {
            if (evenement == TypeEvenement.Greve && p.h.Emploi != null)
            {
                // La grève éclate pendant qu'elle travaille à vue : elle lâche l'ouvrage et va tenir le piquet à la porte.
                p.etat = Etat.AuRassemblement;
                p.lieu = p.ou;
                if (!Rester(p, ville, p.ou, true)) { p.etat = Etat.ALaMaison; Retirer(p); }
                return;
            }
            bool heureDeTravail = p.h.Emploi != null && heure >= p.depart && heure < p.retour;
            if (!heureDeTravail)
            {
                if (p.enVoiture || p.h.Emploi == null || !Partir(p, ville, p.ou, p.h.Logement, Etat.VersLaMaison, MarcheMax))
                {
                    p.etat = Etat.ALaMaison;
                    Retirer(p);
                }
                return;
            }
        }
        else if (p.etat == Etat.AuRassemblement)
        {
            // La manifestation dure tant que dure la grève.
            if (evenement != TypeEvenement.Greve)
            {
                if (!Partir(p, ville, p.ou, p.h.Logement, Etat.VersLaMaison, MarcheMax))
                {
                    p.etat = Etat.ALaMaison;
                    Retirer(p);
                }
                return;
            }
        }
        else if (p.etat == Etat.EnPromenade)
        {
            p.pause -= dt;
            if (p.pause <= 0f)
            {
                if (!Partir(p, ville, p.ou, p.h.Logement, Etat.RetourDePromenade, PromenadeMax + 10))
                {
                    p.etat = Etat.ALaMaison;
                    Retirer(p);
                }
                return;
            }
        }
        else { Retirer(p); return; }

        if (p.geste > 0f)
        {
            p.geste -= dt;
            p.phase += dt * 5f;
            float va = Mathf.Sin(p.phase);
            if (p.etat == Etat.AuTravail)
            {
                // Au travail : penché sur l'ouvrage, les bras qui vont et viennent.
                Poser(p, 0f, 0f, -62f + va * 26f, -62f - va * 26f);
            }
            else if (p.etat == Etat.AuRassemblement)
            {
                // En grève : le poing levé, face au bâtiment.
                Poser(p, 0f, 0f, -165f + va * 18f, -20f);
                Regarder(p, Placement.CentreEmprise(p.ou, Hauteur), dt);
            }
            else if (p.devant)
            {
                // Dans la foule d'un festival ou d'une visite : on applaudit, tourné vers le lieu.
                Poser(p, 0f, 0f, -110f + va * 22f, -110f - va * 22f);
                Regarder(p, Placement.CentreEmprise(p.ou, Hauteur), dt);
            }
            else Poser(p, 0f, 0f, 0f, 0f);
            if (p.geste <= 0f) p.but = PointSurPlace(p, ville);
        }
        else if (Avancer(p, p.but, dt)) p.geste = Random.Range(3f, 7f);
    }

    static void Regarder(Personne p, Vector3 point, float dt)
    {
        Vector3 vers = Horizontal(point - p.t.position);
        p.t.rotation = Quaternion.RotateTowards(p.t.rotation, Quaternion.LookRotation(vers), 240f * dt);
    }

    void Retirer(Personne p)
    {
        p.surPlace = false;
        p.ou = null;
        if (p.t == null) return;
        Destroy(p.t.gameObject);
        p.t = null;
        visibles--;
    }

    #endregion

    #region Lanternes d'entrée

    /// <summary>Bâtiment où se trouve une personne que l'on ne voit pas, ou null.</summary>
    static Amenagement Abri(Personne p)
    {
        if (p.t != null) return null;
        switch (p.etat)
        {
            case Etat.ALaMaison: return p.h.Logement;
            case Etat.AuTravail: return p.h.Emploi;
            case Etat.EnPromenade: return p.lieu;
            default: return null;
        }
    }

    /// <summary>
    /// Une lanterne marque l'entrée de chaque bâtiment relié ; elle est allumée tant qu'une personne suivie
    /// se trouve à l'intérieur : on voit d'un coup d'œil où sont les gens que l'on ne voit pas.
    /// </summary>
    void Eclairer(Ville ville)
    {
        if (lampeAllumee == null)
        {
            lampeAllumee = new Material(Shader.Find("Sprites/Default"));
            lampeAllumee.color = new Color(1f, 0.86f, 0.38f);
            lampeEteinte = Silhouette.Materiau(new Color(0.34f, 0.34f, 0.36f));
            poteau = Silhouette.Materiau(new Color(0.20f, 0.20f, 0.23f));
        }

        presents.Clear();
        foreach (Personne p in liste)
        {
            Amenagement abri = Abri(p);
            if (abri == null) continue;
            int n;
            presents.TryGetValue(abri, out n);
            presents[abri] = n + 1;
        }

        HashSet<Amenagement> vus = new HashSet<Amenagement>();
        foreach (Amenagement a in ville.Amenagements)
        {
            if (a is Route) continue;
            int[] porte = ville.PorteSurLaRue(a);
            if (porte == null) continue;
            vus.Add(a);
            Lanterne l;
            if (!lanternes.TryGetValue(a, out l))
            {
                l = new Lanterne();
                l.t = new GameObject("Lanterne").transform;
                l.t.SetParent(racineLanternes, false);
                Bloc(l.t, new Vector3(0, 1.9f, 0), new Vector3(0.22f, 3.8f, 0.22f), poteau);
                l.lampe = Bloc(l.t, new Vector3(0, 4.25f, 0), new Vector3(0.95f, 0.9f, 0.95f), lampeEteinte);
                Bloc(l.t, new Vector3(0, 4.8f, 0), new Vector3(1.25f, 0.2f, 1.25f), poteau);
                lanternes[a] = l;
            }
            // À droite de la porte en entrant, au ras de la parcelle : elle suit le bâtiment s'il est tourné.
            Vector3 bord, dedans;
            Seuil(a, new Vector2Int(porte[0], porte[1]), out bord, out dedans);
            Vector3 versLInterieur = (dedans - bord).normalized;
            l.t.position = bord + versLInterieur * 0.9f + Vector3.Cross(Vector3.up, versLInterieur) * 1.7f;

            bool allumee = a.EstConnecte && presents.ContainsKey(a);
            if (allumee != l.allumee || l.lampe.sharedMaterial == null)
            {
                l.allumee = allumee;
                l.lampe.sharedMaterial = allumee ? lampeAllumee : lampeEteinte;
            }
        }

        // Bâtiments démolis ou qui n'ont plus de porte sur la rue : leur lanterne s'en va.
        List<Amenagement> partis = null;
        foreach (Amenagement a in lanternes.Keys)
            if (!vus.Contains(a)) (partis ?? (partis = new List<Amenagement>())).Add(a);
        if (partis != null)
            foreach (Amenagement a in partis)
            {
                Destroy(lanternes[a].t.gameObject);
                lanternes.Remove(a);
            }
    }

    static MeshRenderer Bloc(Transform parent, Vector3 centre, Vector3 taille, Material materiau)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.layer = 2;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.transform.localScale = taille;
        MeshRenderer rendu = go.GetComponent<MeshRenderer>();
        rendu.sharedMaterial = materiau;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return rendu;
    }

    #endregion

    #region Fiche d'une personne

    /// <summary>Passant sous la souris, ou null.</summary>
    public static Passant SousLaSouris()
    {
        if (Camera.main == null || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())) return null;
        RaycastHit touche;
        if (!Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out touche, 5000f, ~(1 << 2))) return null;
        return touche.collider.GetComponentInParent<Passant>();
    }

    public void Montrer(Habitant h)
    {
        Personne p;
        if (h == null || !personnes.TryGetValue(h.Cle, out p)) { Cacher(); return; }
        suivie = p;
        if (panneau == null && InterfaceJeu.Instance != null)
        {
            panneau = UiRuntime.CreerPanneau(InterfaceJeu.Instance.Racine, "FichePassant", UiRuntime.Fond, 16);
            UiRuntime.Placer(panneau, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 130), new Vector2(470, 172));
            textePanneau = UiRuntime.CreerTexte(panneau, "Texte", "", 17, TextAnchor.UpperLeft, UiRuntime.Clair);
            UiRuntime.Etirer(textePanneau.rectTransform, 16, 12);
            panneau.GetComponent<Image>().raycastTarget = false;
        }
        if (repere == null)
        {
            // Un petit repère rouge au-dessus de la personne suivie.
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "RepereDuPassant";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(racine, false);
            go.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);
            go.GetComponent<MeshRenderer>().sharedMaterial = Silhouette.Materiau(UiRuntime.Rouge);
            repere = go.transform;
        }
    }

    public void Cacher()
    {
        suivie = null;
        if (panneau != null) panneau.gameObject.SetActive(false);
        if (repere != null) repere.gameObject.SetActive(false);
    }

    /// <summary>
    /// Suit une personne visible (captures automatiques) : de préférence une qui s'active sur place si on le
    /// demande, sinon celle qui a le plus de chemin devant elle.
    /// </summary>
    public Transform SuivreUnPassant(bool surPlace = false)
    {
        Personne choisie = null;
        foreach (Personne p in liste)
        {
            if (p.t == null || p.age < 2f || p.surPlace != surPlace) continue;
            if (surPlace) { choisie = p; break; }
            if (choisie == null || p.points.Count - p.prochain > choisie.points.Count - choisie.prochain) choisie = p;
        }
        if (choisie == null) return null;
        Montrer(choisie.h);
        return choisie.t;
    }

    /// <summary>
    /// Pour les captures automatiques : envoie une personne travailler dans le premier lieu de plein air de la
    /// ville (le temps d'un mois, jusqu'au prochain recensement) et la suit. Null s'il n'y a ni lieu ni personne.
    /// </summary>
    public Transform EssaiDeTravailDehors(Ville ville)
    {
        Amenagement lieu = null;
        foreach (Amenagement a in ville.Amenagements)
            if (a.EstConnecte && a is Primaire) { lieu = a; break; }
        if (lieu == null) return null;
        foreach (Personne p in liste)
        {
            if (p.t != null) continue;
            p.h.Emploi = lieu;
            p.etat = Etat.AuTravail;
            p.enVoiture = false;
            SInstaller(p, ville, lieu);
            if (p.t == null) return null;
            p.age = 2f;
            Montrer(p.h);
            return p.t;
        }
        return null;
    }

    string EnCeMoment(Personne p)
    {
        string presse = evenement == TypeEvenement.Incendie && p.t != null && !p.surPlace ? " en pressant le pas : il y a le feu en ville" : "";
        switch (p.etat)
        {
            case Etat.VersLeTravail: return "va au travail à pied (" + p.casesDuTrajet + " cases)" + presse;
            case Etat.AuTravail:
                if (p.surPlace) return "au travail, on la voit sur place";
                return p.enVoiture ? "au travail, en voiture ce matin : " + p.casesDuTrajet + " cases, trop loin à pied" : "au travail, à l'intérieur";
            case Etat.VersLaMaison: return "rentre à la maison à pied" + presse;
            case Etat.VersLaPromenade: return "sort" + (p.motif != null ? " pour " + p.motif : " se promener") + ", vers « " + p.lieu.Nom.Trim() + " »" + presse;
            case Etat.EnPromenade:
                if (p.devant) return "dans la foule devant « " + p.lieu.Nom.Trim() + " »" + (p.motif != null ? " (" + p.motif + ")" : "");
                return (p.surPlace ? "flâne à « " : "se détend à « ") + p.lieu.Nom.Trim() + " »" + (p.motif != null ? " (" + p.motif + ")" : "");
            case Etat.RetourDePromenade: return "rentre de sa sortie" + presse;
            case Etat.VersLeRassemblement: return p.lieu is BatimentAdministratif ? "en grève : va manifester devant la mairie" : "en grève : rejoint le piquet devant « " + p.lieu.Nom.Trim() + " »";
            case Etat.AuRassemblement: return p.lieu is BatimentAdministratif ? "en grève : manifeste devant la mairie" : "en grève : tient le piquet devant « " + p.lieu.Nom.Trim() + " »";
            default:
                if (evenement == TypeEvenement.Greve && p.h.Emploi != null) return "en grève, à la maison";
                return "à la maison";
        }
    }

    void RafraichirLePanneau(Ville ville)
    {
        if (suivie == null || panneau == null) return;
        Habitant h = suivie.h;
        float bonheur = h.Classe == ClasseSocial.aisee ? ville.BonheurAisee : h.Classe == ClasseSocial.moyenne ? ville.BonheurMoyenne : ville.BonheurOuvriere;
        Logement logement = h.Logement as Logement;
        float agrement = logement != null ? logement.Agrement : 0f;
        Color teinte = bonheur >= 60f ? UiRuntime.Vert : bonheur >= Equilibrage.BonheurDepart ? UiRuntime.Orange : UiRuntime.Rouge;

        textePanneau.text = "<b><size=22>" + h.Nom + "</size></b>   <color=" + UiRuntime.Hex(UiRuntime.Gris) + ">classe " + Fiche.NomClasse(h.Classe) + "</color>\n"
            + "Habite : " + h.Logement.Nom.Trim() + "\n"
            + (h.Emploi != null ? "Travaille : " + h.Emploi.Nom.Trim() : "<color=" + UiRuntime.Hex(UiRuntime.Orange) + ">Sans emploi</color> : aucun poste libre pour sa classe") + "\n"
            + "En ce moment : " + EnCeMoment(suivie) + "\n"
            + "Moral de sa classe : <color=" + UiRuntime.Hex(teinte) + ">" + Texte.Pourcent(bonheur) + "</color>   ·   son quartier : " + (agrement >= 0 ? "+" : "") + agrement.ToString("0") + " (" + Fiche.NomAgrement(agrement) + ")";
        panneau.gameObject.SetActive(true);

        bool visible = suivie.t != null;
        repere.gameObject.SetActive(visible);
        if (visible)
        {
            repere.position = suivie.t.position + Vector3.up * (4.4f + 0.3f * Mathf.Sin(Time.unscaledTime * 3f));
            repere.rotation = Quaternion.Euler(45f, Time.unscaledTime * 90f, 45f);
        }
    }

    #endregion
}

/// <summary>
/// Le modèle d'un passant, fait de quelques boîtes : assez pour lire une silhouette qui marche, dans le
/// style à facettes du jeu. La tenue dit la classe : casque et bleu de travail, chemise de couleur, ou costume.
/// </summary>
public static class Silhouette
{
    static readonly Dictionary<Color, Material> materiaux = new Dictionary<Color, Material>();
    static readonly Color[] peaux = { new Color(0.93f, 0.78f, 0.65f), new Color(0.80f, 0.60f, 0.45f), new Color(0.58f, 0.40f, 0.29f), new Color(0.97f, 0.84f, 0.72f) };
    static readonly Color[] chemises = { new Color(0.80f, 0.30f, 0.25f), new Color(0.25f, 0.50f, 0.70f), new Color(0.90f, 0.72f, 0.28f), new Color(0.38f, 0.62f, 0.40f), new Color(0.88f, 0.86f, 0.80f), new Color(0.62f, 0.38f, 0.62f) };
    static readonly Color[] pantalons = { new Color(0.22f, 0.24f, 0.32f), new Color(0.36f, 0.30f, 0.24f), new Color(0.30f, 0.34f, 0.38f) };

    public static Material Materiau(Color couleur)
    {
        Material m;
        if (materiaux.TryGetValue(couleur, out m) && m != null) return m;
        m = new Material(Shader.Find("Standard"));
        m.color = couleur;
        m.SetFloat("_Glossiness", 0f);
        materiaux[couleur] = m;
        return m;
    }

    static Transform Boite(Transform parent, string nom, Vector3 centre, Vector3 taille, Color couleur)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nom;
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.transform.localScale = taille;
        go.GetComponent<MeshRenderer>().sharedMaterial = Materiau(couleur);
        return go.transform;
    }

    /// <summary>Membre qui pivote à son attache (hanche ou épaule) : un pivot vide, la boîte pend dessous.</summary>
    static Transform Membre(Transform parent, string nom, Vector3 attache, Vector3 taille, Color couleur)
    {
        Transform pivot = new GameObject(nom).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = attache;
        Boite(pivot, "Forme", new Vector3(0, -taille.y / 2f, 0), taille, couleur);
        return pivot;
    }

    public static GameObject Creer(Habitant h, Transform parent)
    {
        System.Random hasard = new System.Random(h.Cle.GetHashCode());
        GameObject racine = new GameObject("Passant " + h.Nom);
        Transform t = racine.transform;
        t.SetParent(parent, false);

        Color peau = peaux[hasard.Next(peaux.Length)];
        Color haut, bas;
        if (h.Classe == ClasseSocial.ouvriere)
        {
            haut = hasard.Next(2) == 0 ? new Color(0.24f, 0.40f, 0.62f) : new Color(0.86f, 0.50f, 0.18f);
            bas = new Color(0.22f, 0.30f, 0.46f);
        }
        else if (h.Classe == ClasseSocial.aisee)
        {
            haut = hasard.Next(2) == 0 ? new Color(0.20f, 0.21f, 0.26f) : new Color(0.34f, 0.30f, 0.36f);
            bas = haut * 0.9f;
            bas.a = 1f;
        }
        else
        {
            haut = chemises[hasard.Next(chemises.Length)];
            bas = pantalons[hasard.Next(pantalons.Length)];
        }

        Membre(t, "JambeG", new Vector3(-0.19f, 0.95f, 0), new Vector3(0.30f, 0.95f, 0.32f), bas);
        Membre(t, "JambeD", new Vector3(0.19f, 0.95f, 0), new Vector3(0.30f, 0.95f, 0.32f), bas);
        Boite(t, "Corps", new Vector3(0, 1.40f, 0), new Vector3(0.76f, 0.92f, 0.44f), haut);
        Transform brasG = Membre(t, "BrasG", new Vector3(-0.49f, 1.80f, 0), new Vector3(0.20f, 0.82f, 0.24f), haut);
        Membre(t, "BrasD", new Vector3(0.49f, 1.80f, 0), new Vector3(0.20f, 0.82f, 0.24f), haut);
        Boite(t, "Tete", new Vector3(0, 2.14f, 0), new Vector3(0.50f, 0.50f, 0.50f), peau);

        if (h.Classe == ClasseSocial.ouvriere)
        {
            Boite(t, "Casque", new Vector3(0, 2.44f, 0), new Vector3(0.58f, 0.16f, 0.58f), new Color(0.92f, 0.76f, 0.22f));
            Boite(t, "Visiere", new Vector3(0, 2.38f, 0.30f), new Vector3(0.46f, 0.06f, 0.18f), new Color(0.92f, 0.76f, 0.22f));
        }
        else
        {
            Color cheveux = new[] { new Color(0.20f, 0.16f, 0.13f), new Color(0.45f, 0.30f, 0.18f), new Color(0.80f, 0.68f, 0.40f), new Color(0.55f, 0.55f, 0.56f) }[hasard.Next(4)];
            Boite(t, "Cheveux", new Vector3(0, 2.42f, -0.03f), new Vector3(0.54f, 0.14f, 0.56f), cheveux);
        }
        if (h.Classe == ClasseSocial.aisee)
            Boite(brasG, "Mallette", new Vector3(0, -0.98f, 0.04f), new Vector3(0.12f, 0.36f, 0.52f), new Color(0.42f, 0.26f, 0.14f));

        // De quoi cliquer dessus sans viser au pixel.
        CapsuleCollider prise = racine.AddComponent<CapsuleCollider>();
        prise.center = new Vector3(0, 1.4f, 0);
        prise.height = 3.2f;
        prise.radius = 1.1f;
        return racine;
    }
}
